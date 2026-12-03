using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;

using ACE.Common;
using ACE.Database;
using ACE.Entity;
using ACE.Entity.Enum;
using ACE.Entity.Enum.Properties;
using ACE.Entity.Models;
using ACE.Server.Command;
using ACE.Server.Entity;
using ACE.Server.Factories;
using ACE.Server.Factories.Tables;
using ACE.Server.Network;
using ACE.Server.Managers;
using ACE.Server.Physics.Animation;
using ACE.Server.WorldObjects;

using Spell = ACE.Server.Entity.Spell;

namespace ACE.Server.Managers
{
    /// <summary>
    /// Project ACX (temporary, uncommitted, 2026-12-02): data for the EH mage recovery study. Dresses the survival bench's "mage" build at
    /// a level with self buffs of a chosen spell level, then dumps, through the server's own code: the character sheet, vital regen per
    /// heartbeat, and per spell (recovery families + the caster's war bolt, levels I-VIII) the cast time (windup + cast gesture at
    /// CastSpeed, the NPK 1.0 s recoil), FastCast flag, success chance, sampled mana cost (Creature.CalculateManaUsage), boost and
    /// transfer numbers; and incoming damage rates from RunFight against chosen monsters (no healing, no pet).
    /// </summary>
    public static partial class AcxBench
    {
        private static Player DressRecoveryMage(int level, int buffLevel, SurvivalGear gear, out Loadout loadout, Sheet sheet)
        {
            var b = RecoveryMageBuild;
            var p = CreateSurvivor(b, level, -1, sheet);
            var guid = SurvivalGuidBase;
            var worn = new List<WorldObject>();
            foreach (var roll in gear.Armor)
                worn.Add(MakePiece(roll, ++guid, true));
            foreach (var wcid in new[] { Factories.Enum.WeenieClassName.shirtbaggy, Factories.Enum.WeenieClassName.pantsbaggy })
                worn.Add(WorldObjectFactory.CreateWorldObject(DatabaseManager.World.GetCachedWeenie((uint)wcid), new ObjectGuid(++guid)));
            foreach (var item in worn)
                p.TryEquipObject(item, item.ValidLocations ?? EquipMask.None);

            loadout = new Loadout();
            var caster = CloneRolled(gear.Casters[0], WeaponGuid);
            ImbueReal(caster, ImbuedEffectType.Undef);
            for (var i = caster.NumTimesTinkered; i < MaxTinks; i++)
                Entity.Mutations.MutationCache.GetMutation(GreenGarnetMutation).TryMutate(caster);
            loadout.Weapon = caster;
            loadout.Bolt = new Spell(BuffAt(SurvivalBolts.TryGetValue(caster.W_DamageType, out var bolt) ? bolt : 4439u, buffLevel));
            p.TryEquipObject(caster, caster.ValidLocations ?? EquipMask.MeleeWeapon);
            foreach (var spellId in caster.Biota.GetKnownSpellsIds(caster.BiotaDatabaseLock))
            {
                var spell = new Spell((uint)spellId);
                if (spell.NotFound)
                    continue;
                var onWeapon = spell.School == MagicSchool.ItemEnchantment && !spell.HasItemCategory && !spell.IsPortalSpell;
                (onWeapon ? caster : p).EnchantmentManager.Add(spell, caster, caster, true);
            }

            var buffs = new List<uint>(SurvivalCreatureBuffs);
            foreach (var skill in b.Specialized.Concat(b.Trained))
                if (SurvivalMasteries.TryGetValue(skill, out var ids) || DummyMasteries.TryGetValue(skill, out ids))
                    buffs.Add(ids.FirstOrDefault(id => new Spell(id).StatModKey == (uint)skill) is var match && match != 0 ? match : ids[0]);
            buffs.AddRange(SurvivalLifeBuffs);
            buffs.AddRange(SurvivalCasterAuras);
            foreach (var id in buffs)
                p.EnchantmentManager.Add(new Spell(BuffAt(id, buffLevel)), p, null, false);
            foreach (var item in p.EquippedObjects.Values.Where(i => (i.WeenieType == WeenieType.Clothing || i.IsShield) && i.IsEnchantable).ToList())
                foreach (var id in SurvivalArmorBuffs)
                    item.EnchantmentManager.Add(new Spell(BuffAt(id, buffLevel)), p, null, false);

            var cantrips = new List<uint>(VeteranCantripsAll);
            cantrips.AddRange(VeteranCantripsStyle["magic"]);
            cantrips.Add(VeteranAptitudes[Skill.WarMagic]);
            foreach (var id in cantrips.Distinct())
                p.EnchantmentManager.Add(new Spell(BandCantrip(id)), p, null, true);
            sheet.Stats = string.Join(", ", cantrips.Distinct().Select(id => new Spell(BandCantrip(id)).Name));

            SetCombatMode(p, CombatMode.Magic);
            p.CurrentMotionState = new Motion(p.GetCombatStance());
            p.Health.Current = p.Health.MaxValue;
            p.Stamina.Current = p.Stamina.MaxValue;
            p.Mana.Current = p.Mana.MaxValue;
            p.InitPhysicsObj();
            p.PhysicsObj.TransientState |= ACE.Server.Physics.TransientStateFlags.OnWalkable | ACE.Server.Physics.TransientStateFlags.Contact;
            return p;
        }

        // the bench mage's innate spread, every magic school trained (JJ's brief: War, Life, Creature, Item + Mana Conversion); Healing and
        // Summoning trained last, so they drop first when the level's skill credits run out
        private static readonly SurvivalBuild RecoveryMageBuild = new SurvivalBuild
        {
            Name = "mage-allschools", Style = "magic", Source = "bench mage innate 10/100/60/10/100/100, all schools trained",
            Str = 10, End = 100, Coord = 60, Quick = 10, Focus = 100, Self = 100,
            Specialized = new[] { Skill.WarMagic, Skill.MagicDefense, Skill.MeleeDefense },
            Trained = new[] { Skill.LifeMagic, Skill.ManaConversion, Skill.CreatureEnchantment, Skill.ItemEnchantment, Skill.Healing, Skill.Summoning },
            Spend = new[] { "s:WarMagic", "s:MagicDefense", "s:MeleeDefense", "v:Health", "a:Endurance", "a:Self", "a:Focus", "v:Mana", "s:LifeMagic", "s:ManaConversion",
                "a:Coordination", "augs", "s:CreatureEnchantment", "s:ItemEnchantment", "v:Stamina", "a:Quickness", "a:Strength", "s:Healing", "s:Summoning" },
            SkilledAug = Skill.WarMagic,
        };

        private static readonly (string Family, SpellId First)[] RecoveryFamilies =
        {
            ("Heal Self", SpellId.HealSelf1), ("Revitalize Self", SpellId.RevitalizeSelf1), ("Mana Boost Self", SpellId.ManaBoostSelf1),
            ("Stamina to Mana Self", SpellId.StaminaToManaSelf1), ("Stamina to Health Self", SpellId.StaminaToHealthSelf1), ("Mana to Health Self", SpellId.ManaToHealthSelf1),
        };

        public static string RunRecoverySim(int level, int buffLevel, List<uint> mobs, int fights, int samples)
        {
            var sheet = new Sheet();
            var gear = RollSurvivalGear(level);
            var p = DressRecoveryMage(level, buffLevel, gear, out var loadout, sheet);
            var stance = MotionStance.Magic;

            double Anim(MotionCommand c) => MotionTable.GetAnimationLength(p.MotionTableId, stance, c, Player.CastSpeed);

            object SpellRow(string family, int lvl, Spell s)
            {
                var skill = p.GetCreatureSkill(s.School);
                s.Formula.GetMonsterFormula();   // the formula with an empty account name (a bench player has no session); the talisman, which sets the cast gesture, is the same for every account
                var windups = s.Formula.WindupGestures.Where(g => g != MotionCommand.Invalid && (uint)g != 0x80000000u).ToList();
                var fast = s.Flags.HasFlag(SpellFlags.FastCast);
                var windupTime = fast ? 0 : windups.Sum(g => Anim(g));
                var gesture = s.Formula.CastGesture == MotionCommand.Invalid ? MotionCommand.Ready : s.Formula.CastGesture;
                var castTime = Anim(gesture);
                var chance = skill.Current > 0 && skill.Current >= (int)s.Power - 50 ? SkillCheck.GetMagicSkillChance((int)skill.Current, (int)s.Power) : 0;
                var costs = new List<uint>();
                for (var i = 0; i < samples; i++)
                    costs.Add(p.CalculateManaUsage(p, s, p));
                double boostMod = 1;
                if (s.MetaSpellType == SpellType.Boost)
                {
                    var min = Math.Min(s.Boost, s.MaxBoost);
                    var resistType = (ResistanceType)(min > 0 ? BoostResistTypeMethod : DrainResistTypeMethod).Invoke(null, new object[] { s.VitalDamageType });
                    boostMod = p.GetResistanceMod(resistType);
                }
                return new
                {
                    family, level = lvl, id = s.Id, name = s.Name, school = s.School.ToString(), serverLevel = s.Level, formulaLevel = s.Formula.Level,
                    power = s.Power, powerMod = s.PowerMod, baseMana = s.BaseMana, flags = s.Flags.ToString(), fastCast = fast,
                    ignoresManaConv = s.Flags.HasFlag(SpellFlags.IgnoresManaConversion),
                    scarabs = string.Join("/", s.Formula.Scarabs), windups = string.Join("/", windups.Select(g => $"{g}:{Anim(g):0.###}")), windupTime,
                    castGesture = gesture.ToString(), castTime, recoil = 1.0, cycle = windupTime + castTime + 1.0,
                    skill = skill.Current, chance,
                    manaMean = costs.Average(c => (double)c), manaMin = costs.Min(), manaMax = costs.Max(),
                    meta = s.MetaSpellType.ToString(), boost = s.Boost, maxBoost = s.MaxBoost, boostMod, vital = s.VitalDamageType.ToString(),
                    source = s.Source.ToString(), destination = s.Destination.ToString(), proportion = s.Proportion, lossPercent = s.LossPercent, transferCap = s.TransferCap,
                    transferFlags = s.TransferFlags.ToString(), baseIntensity = s.BaseIntensity, variance = s.Variance,
                };
            }

            var spells = new List<object>();
            foreach (var (family, first) in RecoveryFamilies)
            {
                var levels = SpellLevelProgression.GetSpellLevels(first);
                for (var i = 0; i < levels.Count; i++)
                    spells.Add(SpellRow(family, i + 1, new Spell(levels[i])));
            }
            var boltFamily = SpellLevelProgression.GetSpellLevels((SpellId)loadout.Bolt.Id);
            for (var i = 0; i < boltFamily.Count; i++)
                spells.Add(SpellRow("War bolt", i + 1, new Spell(boltFamily[i])));

            object Vital(WorldObjects.Entity.CreatureVital v) => new
            {
                max = v.MaxValue, regenRate = v.RegenRate, attributeMod = p.GetAttributeMod(v), enchantMod = p.EnchantmentManager.GetRegenerationMod(v),
                stanceModCombat = v.Vital == PropertyAttribute2nd.MaxMana ? 1.0 : 0.5,
                perTickCombat = v.RegenRate * p.GetAttributeMod(v) * (v.Vital == PropertyAttribute2nd.MaxMana ? 1.0 : 0.5) * p.EnchantmentManager.GetRegenerationMod(v),
                perTickPeace = v.RegenRate * p.GetAttributeMod(v) * p.EnchantmentManager.GetRegenerationMod(v),
            };
            var end = (int)p.Endurance.Base;
            var saveChance = Math.Clamp(end * end * 0.000005f + end * 0.00124f - 0.07f, 0.0f, 0.75f);
            Skill[] skills = { Skill.WarMagic, Skill.LifeMagic, Skill.CreatureEnchantment, Skill.ItemEnchantment, Skill.ManaConversion, Skill.MeleeDefense, Skill.MissileDefense, Skill.MagicDefense, Skill.Healing, Skill.Summoning };
            var character = new
            {
                level, buffLevel, sheet = sheet.Raised, augs = sheet.Augs, xpLeft = sheet.XpLeft, cantrips = sheet.Stats,
                caster = $"{loadout.Weapon.Name} ManaConversionMod {loadout.Weapon.ManaConversionMod} wield {loadout.Weapon.WieldDifficulty}",
                weaponManaConvMod = WorldObject.GetWeaponManaConversionModifier(p),
                attributes = new[] { p.Strength, p.Endurance, p.Coordination, p.Quickness, p.Focus, p.Self }.Select(a => $"{a.Attribute} base {a.Base} current {a.Current}").ToList(),
                skills = skills.Select(s => $"{s} {p.GetCreatureSkill(s).AdvancementClass} base {p.GetCreatureSkill(s).Base} current {p.GetCreatureSkill(s).Current}").ToList(),
                health = Vital(p.Health), stamina = Vital(p.Stamina), mana = Vital(p.Mana),
                heartbeatInterval = p.HeartbeatInterval ?? 5.0, enduranceBase = end, evadeNoStaminaChance = saveChance,
                gear = gear.Describe.Length > 300 ? gear.Describe[..300] : gear.Describe,
            };

            // incoming damage: the bench's own fight (DressSurvivor: its band's buffs, VII at 126), no healing kits, no pet
            var mage = SurvivalBuilds.First(x => x.Name == "mage");
            var fightRows = new List<object>();
            foreach (var wcid in mobs)
            {
                var list = new List<Fight>();
                for (var i = 0; i < fights; i++)
                {
                    var f = RunFight(mage, level, -1, gear, 0, wcid, false, 0, false, 120);
                    if (f != null)
                        list.Add(f);
                }
                if (list.Count == 0)
                    continue;
                var m = list[0].M;
                double T(Fight f) => double.IsNaN(f.KillTime) ? (double.IsNaN(f.DeathTime) ? f.T : f.DeathTime) : f.KillTime;
                var time = list.Sum(T);
                fightRows.Add(new
                {
                    wcid, name = m.Name, monsterLevel = m.Level, monsterHealth = m.Health.MaxValue, fights = list.Count, seconds = time,
                    mobAttacksPerSec = list.Sum(f => f.MobAttacks) / time, mobSwingsPerSec = list.Sum(f => f.MobSwings) / time,
                    landPct = 100.0 * list.Sum(f => f.MobLands) / Math.Max(1, list.Sum(f => f.MobSwings)),
                    dmgPerSec = list.Sum(f => f.PlayerDamageTaken) / time,
                    dmgPerLand = list.Sum(f => f.PlayerDamageTaken) / Math.Max(1, list.Sum(f => f.MobLands)),
                    melee = list.Sum(f => f.Melee), missile = list.Sum(f => f.Missile), magic = list.Sum(f => f.Magic), drain = list.Sum(f => f.Drain), dot = list.Sum(f => f.Dot),
                    spellsAtPlayer = list.Sum(f => f.SpellsAtPlayer), spellsResisted = list.Sum(f => f.SpellsResisted),
                    killSecMean = list.Where(f => !double.IsNaN(f.KillTime)).Select(f => f.KillTime).DefaultIfEmpty(double.NaN).Average(),
                    deaths = list.Count(f => !double.IsNaN(f.DeathTime)),
                    playerCastsPerSec = list.Sum(f => f.PlayerAttacks) / time, playerLandPct = 100.0 * list.Sum(f => f.PlayerLands) / Math.Max(1, list.Sum(f => f.PlayerAttacks)),
                    boltInFight = list[0].Gear.Bolt.Name, castCycle = list[0].CastCycle,
                });
            }

            var dir = Path.Combine("Logs", "acxbench");
            Directory.CreateDirectory(dir);
            var file = Path.Combine(dir, $"acxrecovery-{level}-b{buffLevel}-{DateTime.Now:yyyyMMdd-HHmmss}.json");
            var json = JsonSerializer.Serialize(new { character, spells, fights = fightRows }, new JsonSerializerOptions
            {
                WriteIndented = true, NumberHandling = System.Text.Json.Serialization.JsonNumberHandling.AllowNamedFloatingPointLiterals,
            });
            File.WriteAllText(file, json);
            return $"Recovery sim data written to {file}";
        }
    }
}

namespace ACE.Server.Command.Handlers
{
    /// <summary>
    /// Project ACX (temporary, uncommitted 2026-12-02): /acxrecoverysim [level=126] [buff=6] [mobs=24495,25873] [fights=6] [samples=4000]
    /// </summary>
    public static class ACXRecoverySimCommands
    {
        [CommandHandler("acxrecoverysim", AccessLevel.Admin, CommandHandlerFlag.None, 0,
            "EH mage recovery study data: cast times, mana costs, success chances, boost/transfer numbers and regen for the bench mage, plus incoming damage rates. Writes JSON to Logs/acxbench.",
            "[level=126] [buff=6] [mobs=24495,25873] [fights=6] [samples=4000]")]
        public static void HandleAcxRecoverySim(Session session, params string[] parameters)
        {
            int level = 126, buff = 6, fights = 6, samples = 4000;
            var mobs = new List<uint> { 24495, 25873 };
            foreach (var kv in parameters.Where(x => x.Contains('=')).Select(x => x.Split('=', 2)))
            {
                switch (kv[0].ToLowerInvariant())
                {
                    case "level": int.TryParse(kv[1], out level); break;
                    case "buff": int.TryParse(kv[1], out buff); break;
                    case "fights": int.TryParse(kv[1], out fights); break;
                    case "samples": int.TryParse(kv[1], out samples); break;
                    case "mobs": mobs = kv[1].Split(',').Select(uint.Parse).ToList(); break;
                }
            }
            Task.Run(() =>
            {
                try
                {
                    CommandHandlerHelper.WriteOutputInfo(session, AcxBench.RunRecoverySim(level, buff, mobs, fights, samples));
                }
                catch (Exception e)
                {
                    CommandHandlerHelper.WriteOutputInfo(session, $"acxrecoverysim failed: {e}");
                }
            });
            CommandHandlerHelper.WriteOutputInfo(session, "acxrecoverysim started; output goes to Logs/acxbench/acxrecovery-*.json");
        }
    }
}
