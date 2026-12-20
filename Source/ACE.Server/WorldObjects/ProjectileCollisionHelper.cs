using System;

using ACE.Entity.Enum;
using ACE.Server.Entity;
using ACE.Server.Entity.Actions;
using ACE.Server.Factories.Tables.Wcids;
using ACE.Server.Managers;
using ACE.Server.Network.GameMessages.Messages;

namespace ACE.Server.WorldObjects
{
    /// <summary>
    /// Helper class for arrows / bolts / thrown weapons
    /// outside of the WorldObject hierarchy
    /// </summary>
    public static class ProjectileCollisionHelper
    {
        private static readonly log4net.ILog log = log4net.LogManager.GetLogger(System.Reflection.MethodBase.GetCurrentMethod().DeclaringType);

        /// <summary>
        /// Project ACX (2026-12-18): an Alchemist's bomb that ends without hitting its target logs why and where. Greenspire's
        /// Elite Black Rat took no bomb at all (22 of 22 "hit the environment", from flat ground and up close; melee and the
        /// golem hit it), and the client's line is the same for every way a missile can end: another object touched first,
        /// the ground or a wall, a start point the thrower can't see, a projectile that didn't enter the world.
        /// </summary>
        /// <summary>Project ACX: the [AcxBombMiss] diagnostic is on (acx_bomb_miss_log, off by default).</summary>
        public static bool AcxBombMissLogOn => PropertyManager.GetBool("acx_bomb_miss_log").Item;

        public static void AcxLogBombMiss(WorldObject proj, string what)
        {
            if (!AcxBombMissLogOn || proj == null || !AcxBombWcids.IsBomb(proj.WeenieClassId) || proj.ProjectileSource is not Player player)
                return;
            var target = proj.ProjectileTarget;
            var p = proj.PhysicsObj?.Position?.ACEPosition() ?? proj.Location;
            var t = target?.PhysicsObj?.Position?.ACEPosition() ?? target?.Location;
            var ground = p != null && !p.Indoors ? $", ground z {p.GetTerrainZ():0.00}" : "";
            var gap = p != null && t != null
                ? $"{p.DistanceTo(t):0.00} m from {target.Name} 0x{target.Guid.Full:X8} at {t.ToLOCString()} (dz {p.PositionZ - t.PositionZ:0.00}, its height {target.Height:0.00})"
                : "no target position";
            var from = player.Location != null && p != null ? $", {player.Location.DistanceTo(p):0.00} m from the thrower" : "";
            var flew = proj.AcxBombLaunchedAt != default ? $"after {(DateTime.UtcNow - proj.AcxBombLaunchedAt).TotalSeconds:0.00} s" : "";
            var v = proj.PhysicsObj?.Velocity;
            var vel = v != null ? $", velocity ({v.Value.X:0.00}, {v.Value.Y:0.00}, {v.Value.Z:0.00})" : "";
            log.Info($"[AcxBombMiss] {player.Name}'s {proj.Name}: {what} at {p?.ToLOCString()}{ground}{from} {flew}{vel}; {gap}. Throw: {proj.AcxBombLaunch ?? "?"}");
        }

        public static void OnCollideObject(WorldObject worldObject, WorldObject target)
        {
            if (!worldObject.PhysicsObj.is_active()) return;

            //Console.WriteLine($"Projectile.OnCollideObject - {WorldObject.Name} ({WorldObject.Guid}) -> {target.Name} ({target.Guid})");

            if (worldObject.ProjectileTarget == null || worldObject.ProjectileTarget != target)
            {
                //Console.WriteLine("Unintended projectile target! (should be " + ProjectileTarget.Guid.Full.ToString("X8") + " - " + ProjectileTarget.Name + ")");
                worldObject.AcxBombMissReason = $"touched {target.Name} 0x{target.Guid.Full:X8}, not its target";
                OnCollideEnvironment(worldObject);
                return;
            }

            // take damage
            var sourceCreature = worldObject.ProjectileSource as Creature;
            var sourcePlayer = worldObject.ProjectileSource as Player;
            var targetCreature = target as Creature;

            DamageEvent damageEvent = null;

            if (targetCreature != null && targetCreature.IsAlive)
            {
                // Project ACX: an Alchemist's Healing bomb does no damage; it bursts (Player.AcxHealingBombImpact)
                if (sourcePlayer != null && AcxBombWcids.IsHealingBomb(worldObject.WeenieClassId))
                {
                    if (AcxSameLandblockGroup(worldObject, sourceCreature, targetCreature))
                        sourcePlayer.AcxHealingBombImpact(worldObject, targetCreature);
                }
                else if (sourcePlayer != null)
                {
                    // player damage monster or player
                    damageEvent = sourcePlayer.DamageTarget(targetCreature, worldObject);

                    if (damageEvent != null && damageEvent.HasDamage)
                        worldObject.EnqueueBroadcast(new GameMessageSound(worldObject.Guid, Sound.Collision, 1.0f));
                }
                else if (sourceCreature != null && sourceCreature.AttackTarget != null)
                {
                    // todo: clean this up
                    var targetPlayer = sourceCreature.AttackTarget as Player;

                    damageEvent = DamageEvent.CalculateDamage(sourceCreature, targetCreature, worldObject);

                    if (targetPlayer != null)
                    {
                        // monster damage player
                        if (damageEvent.HasDamage)
                        {
                            targetPlayer.TakeDamage(sourceCreature, damageEvent);

                            // blood splatter?

                            if (damageEvent.ShieldMod != 1.0f)
                            {
                                var shieldSkill = targetPlayer.GetCreatureSkill(Skill.Shield);
                                Proficiency.OnSuccessUse(targetPlayer, shieldSkill, shieldSkill.Current);   // ??
                            }

                            // handle Dirty Fighting
                            if (sourceCreature.GetCreatureSkill(Skill.DirtyFighting).AdvancementClass >= SkillAdvancementClass.Trained)
                                sourceCreature.FightDirty(targetPlayer, damageEvent.Weapon);
                        }
                        else
                            targetPlayer.OnEvade(sourceCreature, CombatType.Missile);
                    }
                    else
                    {
                        // monster damage pet
                        if (damageEvent.HasDamage)
                        {
                            targetCreature.TakeDamage(sourceCreature, damageEvent.DamageType, damageEvent.Damage);

                            // blood splatter?

                            // handle Dirty Fighting
                            if (sourceCreature.GetCreatureSkill(Skill.DirtyFighting).AdvancementClass >= SkillAdvancementClass.Trained)
                                sourceCreature.FightDirty(targetCreature, damageEvent.Weapon);
                        }

                        if (!(targetCreature is CombatPet))
                        {
                            // faction mobs and foetype
                            sourceCreature.MonsterOnAttackMonster(targetCreature);
                        }
                    }
                }

                // handle target procs
                if (damageEvent != null && damageEvent.HasDamage)
                {
                    bool threadSafe = true;

                    if (LandblockManager.CurrentlyTickingLandblockGroupsMultiThreaded)
                    {
                        // Ok... if we got here, we're likely in the parallel landblock physics processing.
                        if (worldObject.CurrentLandblock == null || sourceCreature.CurrentLandblock == null || targetCreature.CurrentLandblock == null || worldObject.CurrentLandblock.CurrentLandblockGroup != sourceCreature.CurrentLandblock.CurrentLandblockGroup || sourceCreature.CurrentLandblock.CurrentLandblockGroup != targetCreature.CurrentLandblock.CurrentLandblockGroup)
                            threadSafe = false;
                    }

                    if (threadSafe)
                        // This can result in spell projectiles being added to either sourceCreature or targetCreature landblock.
                        // worldObject is hitting targetCreature, so they should almost always be in the same landblock
                        worldObject.TryProcEquippedItems(sourceCreature, targetCreature, false, worldObject.ProjectileLauncher);
                    else
                    {
                        // sourceCreature and creatureTarget are now in different landblock groups.
                        // What has likely happened is that sourceCreature sent a projectile toward creatureTarget. Before impact, sourceCreature was teleported away.
                        // To perform this fully thread safe, we would enqueue the work onto worldManager.
                        // WorldManager.EnqueueAction(new ActionEventDelegate(() => sourceCreature.TryProcEquippedItems(targetCreature, false)));
                        // But, to keep it simple, we will just ignore it and not bother with TryProcEquippedItems for this particular impact.
                    }
                }

                // Project ACX: an Alchemist's bomb blasts the monsters around its target and debuffs what it hit, after the hit
                // (hit or miss: each one in the blast rolls its own defense; Player.AcxBombImpact)
                if (sourcePlayer != null && AcxBombWcids.IsDamageBomb(worldObject.WeenieClassId) && AcxSameLandblockGroup(worldObject, sourceCreature, targetCreature))
                    sourcePlayer.AcxBombImpact(worldObject, targetCreature, damageEvent);
            }

            worldObject.CurrentLandblock?.RemoveWorldObject(worldObject.Guid, showError: !worldObject.PhysicsObj.entering_world);
            worldObject.PhysicsObj.set_active(false);

            worldObject.HitMsg = true;
        }

        /// <summary>
        /// Project ACX: whether the projectile, its source and its target are safe to act on together (the proc check above)
        /// </summary>
        private static bool AcxSameLandblockGroup(WorldObject worldObject, Creature sourceCreature, Creature targetCreature)
        {
            if (!LandblockManager.CurrentlyTickingLandblockGroupsMultiThreaded)
                return true;
            return worldObject.CurrentLandblock != null && sourceCreature.CurrentLandblock != null && targetCreature.CurrentLandblock != null
                && worldObject.CurrentLandblock.CurrentLandblockGroup == sourceCreature.CurrentLandblock.CurrentLandblockGroup
                && sourceCreature.CurrentLandblock.CurrentLandblockGroup == targetCreature.CurrentLandblock.CurrentLandblockGroup;
        }

        public static void OnCollideEnvironment(WorldObject worldObject)
        {
            if (!worldObject.PhysicsObj.is_active()) return;

            // do not send 'Your missile attack hit the environment' messages to player,
            // if projectile is still in the process of spawning into world.
            if (worldObject.PhysicsObj.entering_world)
                return;

            //Console.WriteLine($"Projectile.OnCollideEnvironment({WorldObject.Name} - {WorldObject.Guid})");

            AcxLogBombMiss(worldObject, worldObject.AcxBombMissReason ?? "touched the ground or a wall");

            worldObject.CurrentLandblock?.RemoveWorldObject(worldObject.Guid, showError: !worldObject.PhysicsObj.entering_world);
            worldObject.PhysicsObj.set_active(false);

            if (worldObject.ProjectileSource is Player player)
            {
                player.Session.Network.EnqueueSend(new GameMessageSystemChat("Your missile attack hit the environment.", ChatMessageType.Broadcast));
            }
            else if (worldObject.ProjectileSource is Creature creature)
            {
                creature.MonsterProjectile_OnCollideEnvironment();
            }

            worldObject.HitMsg = true;
        }
    }
}
