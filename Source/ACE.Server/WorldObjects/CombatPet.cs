using System;
using System.Collections.Generic;

using ACE.Entity;
using ACE.Entity.Enum;
using ACE.Entity.Models;
using ACE.Server.Managers;
using ACE.Server.Physics.Animation;

namespace ACE.Server.WorldObjects
{
    /// <summary>
    /// Summonable monsters combat AI
    /// </summary>
    public partial class CombatPet : Pet
    {
        /// <summary>
        /// A new biota be created taking all of its values from weenie.
        /// </summary>
        public CombatPet(Weenie weenie, ObjectGuid guid) : base(weenie, guid)
        {
            SetEphemeralValues();
        }

        /// <summary>
        /// Restore a WorldObject from the database.
        /// </summary>
        public CombatPet(Biota biota) : base(biota)
        {
            SetEphemeralValues();
        }

        private void SetEphemeralValues()
        {
        }

        public override bool? Init(Player player, PetDevice petDevice)
        {
            var success = base.Init(player, petDevice);

            if (success == null || !success.Value)
                return success;

            SetCombatMode(CombatMode.Melee);
            MonsterState = State.Awake;
            IsAwake = true;

            // copy ratings from pet device
            DamageRating = petDevice.GearDamage;
            DamageResistRating = petDevice.GearDamageResist;
            CritDamageRating = petDevice.GearCritDamage;
            CritDamageResistRating = petDevice.GearCritDamageResist;
            CritRating = petDevice.GearCrit;
            CritResistRating = petDevice.GearCritResist;

            // are CombatPets supposed to attack monsters that are in the same faction as the pet owner?
            // if not, there are a couple of different approaches to this
            // the easiest way for the code would be to simply set Faction1Bits for the CombatPet to match the pet owner's
            // however, retail pcaps did not contain Faction1Bits for CombatPets

            // doing this the easiest way for the code here, and just removing during appraisal
            Faction1Bits = player.Faction1Bits;

            return true;
        }

        public override void HandleFindTarget()
        {
            var creature = AttackTarget as Creature;

            if (creature == null || creature.IsDead || !IsVisibleTarget(creature))
                FindNextTarget();
        }

        public override bool FindNextTarget()
        {
            var nearbyMonsters = GetNearbyMonsters();
            if (nearbyMonsters.Count == 0)
            {
                //Console.WriteLine($"{Name}.FindNextTarget(): empty");
                return false;
            }

            // get nearest monster
            var nearest = BuildTargetDistance(nearbyMonsters, true);

            if (nearest[0].Distance > VisualAwarenessRangeSq)
            {
                //Console.WriteLine($"{Name}.FindNextTarget(): next object out-of-range (dist: {Math.Round(Math.Sqrt(nearest[0].Distance))})");
                return false;
            }

            AttackTarget = nearest[0].Target;

            //Console.WriteLine($"{Name}.FindNextTarget(): {AttackTarget.Name}");

            return true;
        }

        /// <summary>
        /// Returns a list of attackable monsters in this pet's visible targets
        /// </summary>
        public List<Creature> GetNearbyMonsters()
        {
            var monsters = new List<Creature>();

            foreach (var creature in PhysicsObj.ObjMaint.GetVisibleTargetsValuesOfTypeCreature())
            {
                // why does this need to be in here?
                if (creature.IsDead || !creature.Attackable || creature.Visibility)
                {
                    //Console.WriteLine($"{Name}.GetNearbyMonsters(): refusing to add dead creature {creature.Name} ({creature.Guid})");
                    continue;
                }

                // combat pets do not aggro monsters belonging to the same faction as the pet owner?
                if (SameFaction(creature))
                {
                    // unless the pet owner or the pet is being retaliated against?
                    if (!creature.HasRetaliateTarget(P_PetOwner) && !creature.HasRetaliateTarget(this))
                        continue;
                }

                monsters.Add(creature);
            }

            return monsters;
        }

        // Project ACX (JJ 2026-12-26): a combat pet with nothing to fight follows its owner, as a passive pet does, so it keeps
        // up when the owner walks on (a patrol, the next room) instead of standing where it was summoned until it expires. The
        // monster tick still looks for a target first (HandleFindTarget), so it takes the first monster it sees on the way, and
        // a target ends the follow. It stays behind, as before, from a dead, teleporting or far-off owner (a portal, the
        // lifestone). acx_pet_follow turns it off. Arrival is judged by distance: a combat pet's OnMoveComplete is the empty base.
        private const float AcxFollowStart = 4.0f, AcxFollowStop = 2.0f, AcxFollowMaxRange = 96.0f;
        private bool acxFollowing;

        /// <summary>Monster_Tick with no target: walks after the owner. True when it did (the tick is done).</summary>
        internal bool AcxFollowOwner()
        {
            var owner = P_PetOwner;
            if (!PropertyManager.GetBool("acx_pet_follow").Item || owner?.PhysicsObj == null || owner.IsDead
                || owner.Teleporting || owner.IsAcxGhost || GetCylinderDistance(owner) > AcxFollowMaxRange)
            {
                AcxStopFollow();
                return false;
            }
            var dist = GetCylinderDistance(owner);
            if (acxFollowing)
            {
                UpdatePosition();   // the server's move-to walks it; clients get where it is
                if (dist <= AcxFollowStop)
                    AcxStopFollow();
                return true;
            }
            if (dist > AcxFollowStart)
                AcxStartFollow(owner);
            return true;
        }

        private void AcxStartFollow(Player owner)
        {
            if (MoveSpeed == 0.0f)
                GetMovementSpeed();   // RunRate, as the passive pet's move does
            acxFollowing = true;
            IsMoving = true;
            MoveTo(owner, RunRate);   // broadcast
            var mvp = new MovementParameters { DistanceToObject = AcxFollowStop, WalkRunThreshold = 0.0f };
            PhysicsObj.MoveToObject(owner.PhysicsObj, mvp);
            PhysicsObj.UpdateTime = Physics.Common.PhysicsTimer.CurrentTime;   // no snap forward
        }

        /// <summary>Ends a follow (arrived, a target found, the owner gone): the next move is the monster code's own.</summary>
        internal void AcxStopFollow()
        {
            if (!acxFollowing)
                return;
            acxFollowing = false;
            CancelMoveTo();
        }

        public override void Sleep()
        {
            // pets dont really go to sleep, per say
            // they keep scanning for new targets,
            // which is the reverse of the current ACE jurassic park model

            return;  // empty by default
        }
    }
}
