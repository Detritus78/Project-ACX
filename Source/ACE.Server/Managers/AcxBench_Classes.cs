using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

using ACE.Database;
using ACE.Entity.Enum;
using ACE.Entity.Enum.Properties;
using ACE.Server.Factories;
using ACE.Server.Physics.Animation;
using ACE.Server.WorldObjects;

using Spell = ACE.Server.Entity.Spell;

namespace ACE.Server.Managers
{
    /// <summary>
    /// Project ACX: the class damage bench (JJ 2027-01-01: "our mage/void bench to check weapon damage vs everything else. Mage and
    /// void I expect to be higher but I dont know how much"). The survival bench's characters (the level's XP, its loot, imbued and
    /// fully tinked, its cantrips and self buffs) each kill monsters of their level, one at a time, while the monster only stands
    /// there and regenerates: the seconds to kill, misses and resists included.
    /// War casts bolts from a rended, Critical Strike or Crippling Blow wand of the element that kills soonest (JJ: "The war doesnt
    /// have to vuln if it has a rended weapon"); "War vuln" first lands the element's vulnerability, for the ceiling.
    /// Void casts bolts, or keeps Destructive Curse or all three damage over time spells up and bolts in between; a damage over time
    /// spell on the monster also lowers its damage resist rating for the bolts, as in the game (Creature.GetDamageResistRating).
    /// The Nether rows are the long sword and a multi-strike knife made nether and the Nether thrown weapons, each with the
    /// imbue that kills soonest: Nether Rending (Onyx), Armor Rending, Critical Strike or Crippling Blow.
    /// "neutral": one target at the band's median health, armor and defenses, 1.0 to every element.
    /// "debuffed": Imperil and every vulnerability of the level already on it. Out: Logs/acxbench/acxclasses-*.csv.
    /// </summary>
    public static partial class AcxBench
    {
        public class ClassOptions
        {
            public List<int> Levels = new() { 120, 200, 275 };
            public int Fights = 8, Mobs = 24;
            public List<string> Only;
            public List<uint> Targets;          // targets=: these monsters, each at the level whose band it is in, not the most common ones
            public bool Debuffed = true;        // debuffed=0: only the plain state
            public int Gear;
            public bool Veteran;
            public double War = 1, Void = 1;   // war= void=: spell damage multipliers to try, in the bench only
        }

        private class ClassDef
        {
            public string Name, Build, Kind;
            public Skill Skill;
            public bool Vuln;                   // war: the wand's vulnerability first
            public bool Nether;                 // the weapon made nether (thrown: the Nether ones); its imbue the best of four
        }

        private static readonly ClassDef[] ClassDefs =
        {
            new() { Name = "Heavy", Build = "melee", Skill = Skill.HeavyWeapons },
            new() { Name = "Light", Build = "melee", Kind = "Light.BroadSwords", Skill = Skill.LightWeapons },
            new() { Name = "Finesse", Build = "melee", Kind = "Finesse.Scimitars", Skill = Skill.FinesseWeapons },
            new() { Name = "Two Handed", Build = "twohand", Skill = Skill.TwoHandedCombat },
            new() { Name = "Dual Wield", Build = "dualwield", Skill = Skill.HeavyWeapons },
            new() { Name = "Bow", Build = "archer", Skill = Skill.MissileWeapons },
            new() { Name = "Atlatl", Build = "atlatl", Skill = Skill.MissileWeapons },
            new() { Name = "Thrown", Build = "thrown", Skill = Skill.MissileWeapons },
            new() { Name = "Alchemist", Build = "alchemist", Skill = Skill.Alchemy },
            new() { Name = "War", Build = "mage", Skill = Skill.WarMagic },
            new() { Name = "War vuln", Build = "mage", Skill = Skill.WarMagic, Vuln = true },
            new() { Name = "Void", Build = "mage", Skill = Skill.VoidMagic },
            // nether weapons against their elemental kin (JJ 2027-01-02): the long sword and a multi-strike knife made nether,
            // and the Nether thrown weapons
            new() { Name = "Nether sword", Build = "melee", Skill = Skill.HeavyWeapons, Nether = true },
            new() { Name = "Knife", Build = "melee", Kind = "Finesse.Knives", Skill = Skill.FinesseWeapons },
            new() { Name = "Nether knife", Build = "melee", Kind = "Finesse.Knives", Skill = Skill.FinesseWeapons, Nether = true },
            new() { Name = "Nether thrown", Build = "thrown", Skill = Skill.MissileWeapons, Nether = true },
        };

        private const uint LegendarySpiritThirst = 6098;
        private static readonly Dictionary<uint, uint> VoidSevenths = new() { { 5356, 5355 }, { 5348, 5347 }, { 5338, 5337 }, { 5394, 5393 }, { 5402, 5401 }, { 5418, 5417 } };

        // war's streak of each element (Incantation); nether's
        private static readonly Dictionary<DamageType, uint> Streaks = new()
        {
            { DamageType.Fire, 4440 }, { DamageType.Cold, 4448 }, { DamageType.Electric, 4452 }, { DamageType.Acid, 4432 },
            { DamageType.Pierce, 4444 }, { DamageType.Slash, 4458 }, { DamageType.Bludgeon, 4456 }, { DamageType.Nether, 5348 },
        };
        private const uint Curse = 5338, Corrosion = 5394, Corruption = 5402;

        // null: the survival bench, as it was
        [ThreadStatic] private static string classRotation;
        [ThreadStatic] private static bool classPassive, classDebuff;
        [ThreadStatic] private static (int Armor, int Melee, int Missile, int Magic)? classNeutral;
        [ThreadStatic] private static ImbuedEffectType classCasterImbue, classWeaponImbue;
        [ThreadStatic] private static Dictionary<uint, double> classDotEnds;
        [ThreadStatic] private static int classCasts, classDotRating;
        [ThreadStatic] private static double classSpellMod;

        /// <summary>
        /// SpellProjectile.DamageTarget's ratings, which CalculateDamage leaves out: damage, heritage and crit damage rating against
        /// the target's resist ratings (a weapon's are inside DamageEvent)
        /// </summary>
        private static float SpellRatingMod(Creature caster, Creature target, bool crit)
        {
            var heritage = caster is Player p && p.GetHeritageBonus(p.GetEquippedWand()) ? 1.05f : 1.0f;
            var mod = Creature.AdditiveCombine(Creature.GetPositiveRatingMod(caster.GetDamageRating()), heritage);
            var bench = classPassive && caster is Player;
            // the caster's nether damage over time spells on the target come off its damage resist rating for direct hits
            // (Creature.GetDamageResistRating: EnchantmentManager.GetNetherDotDamageRating, their damage a tick / 8)
            var resist = bench && classDotRating != 0
                ? Creature.GetNegativeRatingMod(target.GetDamageResistRating(CombatType.Magic) - classDotRating, PropertyManager.GetBool("allow_negative_rating_curve").Item)
                : target.GetDamageResistRatingMod(CombatType.Magic);
            if (crit)
            {
                mod = Creature.AdditiveCombine(mod, Creature.GetPositiveRatingMod(caster.GetCritDamageRating()));
                resist = Creature.AdditiveCombine(resist, Creature.GetNegativeRatingMod(target.GetCritDamageResistRating()));
            }
            var scale = 1.0f;
            if (bench)
            {
                scale = (float)classSpellMod;
            }
            return mod * resist * scale;
        }

        private static void ClassTarget(Player p, Creature m)
        {
            classDotEnds = new Dictionary<uint, double>();
            classDotRating = 0;
            if (classNeutral is var (armor, melee, missile, magic))
            {
                m.Biota.PropertiesBodyPart = m.Biota.PropertiesBodyPart?.ToDictionary(kv => kv.Key, kv => { var part = kv.Value.Clone(); part.BaseArmor = armor; return part; });
                foreach (var prop in new[] { PropertyFloat.ArmorModVsSlash, PropertyFloat.ArmorModVsPierce, PropertyFloat.ArmorModVsBludgeon, PropertyFloat.ArmorModVsFire,
                    PropertyFloat.ArmorModVsCold, PropertyFloat.ArmorModVsAcid, PropertyFloat.ArmorModVsElectric, PropertyFloat.ArmorModVsNether,
                    PropertyFloat.ResistSlash, PropertyFloat.ResistPierce, PropertyFloat.ResistBludgeon, PropertyFloat.ResistFire, PropertyFloat.ResistCold,
                    PropertyFloat.ResistAcid, PropertyFloat.ResistElectric, PropertyFloat.ResistNether })
                    m.SetProperty(prop, 1.0);
                foreach (var (skill, value) in new[] { (Skill.MeleeDefense, melee), (Skill.MissileDefense, missile), (Skill.MagicDefense, magic) })
                {
                    var cs = m.GetCreatureSkill(skill);
                    cs.InitLevel = (uint)Math.Max(0, (int)cs.InitLevel + value - (int)cs.Current);
                }
            }
            if (classDebuff)
            {
                var buff = BuffLevelFor(p.Level ?? 1);
                foreach (var id in VulnSpells.Values.Select(v => v[buff]).Append(ImperilSpells[buff]))
                    m.EnchantmentManager.Add(new Spell(id), p, null);
            }
        }

        /// <summary>
        /// One cast of the rotation: a spell kept up on the monster that has run out (a void damage over time spell, war's
        /// vulnerability), else the bolt or the streak
        /// </summary>
        private static void CastRotation(Fight f, Side side)
        {
            var p = f.P;
            var t = f.T;
            var wand = f.Gear.Weapon;
            var buff = BuffLevelFor(p.Level ?? 1);

            var spell = f.Gear.Bolt;
            uint kept = 0;
            if (classRotation == "streaks")
                spell = new Spell(BuffAt(Streaks[wand.W_DamageType], buff));
            else
                foreach (var id in classRotation == "vuln" ? new[] { VulnSpells[wand.W_DamageType][buff] } : classRotation == "curse" ? new[] { Curse }
                    : classRotation == "dots" ? new[] { Corrosion, Curse, Corruption } : Array.Empty<uint>())
                    if (classDotEnds.GetValueOrDefault(id) <= t)
                    {
                        spell = new Spell(classRotation == "vuln" ? id : BuffAt(id, buff));
                        classDotEnds[id] = double.MaxValue;   // in the air; set when it lands
                        kept = id;
                        break;
                    }

            var cost = p.CalculateManaUsage(p, spell, f.M);
            p.Mana.Current -= Math.Min(p.Mana.Current, cost);
            classCasts++;
            var (cycle, land) = CastTiming(p, spell);
            f.At(t + land, () =>
            {
                if (f.Over)
                    return;
                f.PlayerAttacks++;
                if (kept != 0)
                {
                    // the bench's mage has no Life Magic below level 250 (its credits go elsewhere); a real one's is some 40 under its
                    // War Magic (JJ's level 115 mage, 2026-12-02: War 396, Life 356), so the vulnerability is rolled at that
                    if (classRotation == "vuln" ? WorldObject.MagicDefenseCheck((uint)Math.Max(0, (int)p.GetCreatureSkill(Skill.WarMagic).Current - 40), f.M.GetEffectiveMagicDefense(), out _)
                        : Resisted(p, f.M, spell, null))
                    {
                        classDotEnds[kept] = 0;
                        return;
                    }
                    f.PlayerLands++;
                    if (spell.DotDuration > 0)   // EnchantmentManager.BuildEntry's value, ticked by the survival bench's heartbeat as ApplyDamageTick does
                        f.Dots.Add((f.T + spell.Duration, classSpellMod * PropertyManager.GetDouble("acx_spell_damage_mod").Item * f.M.AcxNetherDotMod() * p.CalculateDotEnchantment_StatModValue(spell, f.M, wand, (float)spell.StatModVal), DamageType.Nether, p, f.M));
                    else
                        f.M.EnchantmentManager.Add(spell, p, null);
                    classDotEnds[kept] = f.T + spell.Duration;
                    return;
                }
                classDotRating = (int)Math.Round(f.Dots.Where(d => d.Target == f.M && d.End >= f.T && d.Type == DamageType.Nether).Sum(d => d.Tick) / 8.0 / (classSpellMod * PropertyManager.GetDouble("acx_spell_damage_mod").Item));
                if (SpellHit(f, p, f.M, spell, 0, wand) > 0)
                    f.PlayerLands++;
            });
            f.At(t + cycle, () => Act(f, side));
        }

        public static string StartClasses(ClassOptions o, Action<string> reply)
        {
            if (running)
                return "A bench is already running.";
            running = true;
            Task.Run(() =>
            {
                try { reply(RunClasses(o)); }
                catch (Exception e)
                {
                    log.Error($"AcxBench classes failed: {e}");
                    reply($"The class bench failed: {e.Message}");
                }
                finally
                {
                    // a pool thread: nothing of the bench may stay on it
                    classPassive = classDebuff = false;
                    classRotation = null;
                    classNeutral = null;
                    classCasterImbue = classWeaponImbue = ImbuedEffectType.Undef;
                    survivalMeleeKind = null;
                    survivalMeleeDamageType = null;
                    survivalVeteran = false;
                    running = false;
                }
            });
            return $"Class bench started: levels {string.Join(",", o.Levels)}, {o.Fights} fights each. Results go to Logs/acxbench/.";
        }

        private static string RunClasses(ClassOptions o)
        {
            var started = DateTime.Now;
            survivalGear = o.Gear;
            survivalAetheria = "defense";
            survivalSetOverride = null;
            survivalTrinket = null;
            survivalPowerLevel = null;
            survivalOnlyWeaponWcid = null;
            survivalLootTier = 0;
            survivalBombImbue = null;
            survivalVeteran = o.Veteran;
            classPassive = true;

            var spawned = SpawnedMonsters();
            var sb = new StringBuilder("Level,State,Target,Wcid,Spots,Health,Class,Seconds,DamagePerSecond,LandedPct,Style,Weapon,AttackSkill,Cycle,Casts,Failed,ReadySeconds\n");
            var notes = new StringBuilder();
            var crits = new[] { ImbuedEffectType.CriticalStrike, ImbuedEffectType.CripplingBlow };

            foreach (var level in o.Levels)
            {
                survivalMeleeKind = null;
                survivalMeleeDamageType = null;
                var band = spawned.Where(m => m.Level > level && m.Level <= level + Math.Max(8, (int)Math.Ceiling(level * 0.15)))
                    .Select(m => { try { return (Info: m, C: MakeMonster(m.Wcid, false)); } catch { return (Info: m, C: null); } })
                    .Where(x => x.C != null && !x.C.Invincible && x.C.Health.MaxValue > 0).ToList();
                if (band.Count == 0)
                {
                    notes.AppendLine($"L{level}: no monsters in the band.");
                    continue;
                }
                double Median(Func<Creature, double> pick)
                {
                    var half = band.Sum(x => x.Info.Spots) / 2.0;
                    var acc = 0.0;
                    foreach (var x in band.OrderBy(x => pick(x.C)))
                        if ((acc += x.Info.Spots) >= half)
                            return pick(x.C);
                    return 0;
                }
                var armor = (int)Median(c => c.Biota.PropertiesBodyPart?.Count > 0 ? c.Biota.PropertiesBodyPart.Values.Average(b => b.BaseArmor) : 0);
                var health = Median(c => c.Health.MaxValue);
                int Def(Skill skill) => (int)Median(c => c.GetCreatureSkill(skill).Current);
                var neutral = (armor, Def(Skill.MeleeDefense), Def(Skill.MissileDefense), Def(Skill.MagicDefense));
                var neutralWcid = band.OrderBy(x => Math.Abs(x.C.Health.MaxValue - health)).First().Info.Wcid;
                notes.AppendLine($"L{level}: {band.Count} monsters, median health {health:0}, armor {armor}, melee / missile / magic defense {neutral.Item2} / {neutral.Item3} / {neutral.Item4}");

                var targets = new List<(uint Wcid, string Name, int Spots, bool Neutral)> { (neutralWcid, "neutral", 0, true) };
                var kinds = band.GroupBy(x => x.Info.Name).Select(g => g.OrderByDescending(x => x.Info.Spots).First());
                if (o.Targets != null && o.Levels.Count == 1)   // one level: the named monsters, whatever their own level
                    targets.AddRange(o.Targets.Select(w => spawned.FirstOrDefault(m => m.Wcid == w)).Where(m => m != null).Select(m => (m.Wcid, m.Name, m.Spots, false)));
                else
                    targets.AddRange((o.Targets != null ? kinds.Where(x => o.Targets.Contains(x.Info.Wcid)) : kinds.OrderByDescending(x => x.Info.Spots).Take(o.Mobs))
                        .Select(x => (x.Info.Wcid, x.Info.Name, x.Info.Spots, false)));

                foreach (var def in ClassDefs)
                {
                    var key = def.Name.Replace(" ", "").ToLowerInvariant();
                    if (o.Only != null && !o.Only.Any(t => t.EndsWith('*') ? key.StartsWith(t.TrimEnd('*')) : key == t))
                        continue;
                    survivalMeleeKind = def.Kind;
                    survivalMeleeDamageType = def.Nether ? DamageType.Nether : null;
                    classSpellMod = def.Skill == Skill.WarMagic ? o.War : def.Skill == Skill.VoidMagic ? o.Void : 1;
                    var gear = RollSurvivalGear(level);
                    if (def.Skill == Skill.VoidMagic)
                    {
                        gear.Casters.Clear();
                        foreach (var wcid in new[] { 43383u, 43382u })   // Nether Staff, Nether Baton
                            if (gear.Casters.Count == 0 && RollWeaponFull(wcid, gear.Tier) is WorldObject nether)
                                gear.Casters.Add(nether);
                    }
                    if (def.Nether && def.Build == "thrown")
                    {
                        gear.Thrown.Clear();
                        for (var wcid = 900845u; wcid <= 900851u; wcid++)   // the Nether thrown weapons, one a family (AcxThrownWcids)
                            if (RollWeaponFull(wcid, gear.Tier) is WorldObject netherThrown)
                                gear.Thrown.Add(netherThrown);
                    }
                    if (def.Nether && gear.Swords.Count > 1)
                        gear.Swords.RemoveRange(1, gear.Swords.Count - 1);   // every version is the same nether sword
                    var build = BuildForSkill(SurvivalBuilds.First(b => b.Name == def.Build), def.Skill);
                    var magic = build.Style == "magic";

                    // how it fights: a mage's spells and imbue, a nether sword's imbue; anyone else one way (the rend)
                    var styles = def.Skill == Skill.WarMagic ? new[] { ImbuedEffectType.Undef }.Concat(crits).Select(i => (Rotation: def.Vuln ? "vuln" : "bolts", Imbue: i)).ToList()
                        : def.Skill == Skill.VoidMagic ? (from r in new[] { "bolts", "curse", "dots" } from i in crits select (Rotation: r, Imbue: i)).ToList()
                        : def.Nether ? crits.Prepend(ImbuedEffectType.NetherRending).Append(ImbuedEffectType.ArmorRending).Select(i => (Rotation: (string)null, Imbue: i)).ToList()
                        : new List<(string Rotation, ImbuedEffectType Imbue)> { (null, ImbuedEffectType.Undef) };

                    void Set((string Rotation, ImbuedEffectType Imbue) style)
                    {
                        classRotation = magic ? style.Rotation : null;
                        classCasterImbue = magic ? style.Imbue : ImbuedEffectType.Undef;
                        classWeaponImbue = magic ? ImbuedEffectType.Undef : style.Imbue;
                    }
                    Set(styles[0]);
                    var probe = DressSurvivor(build, level, -1, gear, 0, out var probeLoadout);
                    notes.AppendLine($"  {def.Name}: {def.Skill} {probe.GetCreatureSkill(def.Skill).Current} (base {probe.GetCreatureSkill(def.Skill).Base}){(magic ? $", Life {probe.GetCreatureSkill(Skill.LifeMagic).Current}" : "")}, damage rating {probe.GetDamageRating()}, {probeLoadout.Name}");

                    foreach (var debuffed in o.Debuffed ? new[] { false, true } : new[] { false })
                    {
                        classDebuff = debuffed;
                        foreach (var target in targets)
                        {
                            classNeutral = target.Neutral ? neutral : null;
                            // ready: the kill and the rest of the attack it came in (the swing's recovery, the reload, the cast's recoil),
                            // when the next monster can be attacked; a kill alone stops the clock at the blow, which for a one-hit kill
                            // is the weapon's first frame against a whole cast
                            double Kill(int version, int fights, out double landed, out int failed, out double dmg, out double casts, out double ready)
                            {
                                double time = 0, hits = 0, tries = 0, dealt = 0;
                                ready = 0;
                                var cycle = Math.Max(0.1, Cycles(DressSurvivor(build, level, -1, gear, version, out var cycleLoadout), build, cycleLoadout).Attack);
                                failed = 0;
                                classCasts = 0;
                                for (var i = 0; i < fights; i++)
                                {
                                    var f = RunFight(build, level, -1, gear, version, target.Wcid, false, 0, false, 900);
                                    if (f == null || double.IsNaN(f.KillTime))
                                    {
                                        failed++;
                                        time += 900;
                                        ready += 900;
                                        continue;
                                    }
                                    time += f.KillTime;
                                    ready += Math.Ceiling((f.KillTime - 1e-6) / cycle) * cycle;
                                    dealt += f.M.Health.MaxValue / f.KillTime;
                                    hits += f.PlayerLands;
                                    tries += f.PlayerAttacks;
                                }
                                landed = tries > 0 ? hits * 100 / tries : 0;
                                dmg = dealt / Math.Max(1, fights - failed);
                                casts = classCasts / (double)fights;
                                ready /= fights;
                                return time / fights;
                            }

                            // the element (and the way of fighting) that kills this one soonest, six fights each to pick
                            var bestStyle = styles[0];
                            var (bestVersion, bestSeconds) = (0, double.MaxValue);
                            foreach (var style in styles)
                            {
                                Set(style);
                                for (var v = 0; v < WeaponVersions(build, gear); v++)
                                {
                                    var seconds = Kill(v, 6, out _, out _, out _, out _, out _);
                                    if (seconds < bestSeconds)
                                        (bestStyle, bestVersion, bestSeconds) = (style, v, seconds);
                                }
                            }
                            Set(bestStyle);
                            var average = Kill(bestVersion, o.Fights, out var land, out var fail, out var dps, out var castCount, out var readySeconds);
                            var p = DressSurvivor(build, level, -1, gear, bestVersion, out var loadout);
                            var imbueName = bestStyle.Imbue == ImbuedEffectType.Undef ? "rend" : bestStyle.Imbue.ToString();
                            var styleName = magic ? $"{bestStyle.Rotation} {imbueName}" : def.Nether ? imbueName : "";
                            var monster = MakeMonster(target.Wcid, false);
                            sb.AppendLine(string.Join(",", level, debuffed ? "debuffed" : "plain", Csv(target.Name), target.Wcid, target.Spots, monster.Health.MaxValue, def.Name, F(average, "0.00"), F(dps, "0.0"),
                                F(land, "0"), styleName, Csv(loadout.Name), p.GetCreatureSkill(def.Skill).Current, F(Cycles(p, build, loadout).Attack, "0.00"), F(castCount, "0.0"), fail, F(readySeconds, "0.00")));
                        }
                    }
                }
            }

            var dir = Path.Combine("Logs", "acxbench");
            Directory.CreateDirectory(dir);
            var file = Path.Combine(dir, $"acxclasses-{string.Join("_", o.Levels)}-{started:yyyyMMdd-HHmmss}.csv");
            File.WriteAllText(file, sb.ToString());
            return $"Class bench done in {(DateTime.Now - started).TotalSeconds:0}s, written to {file}.\n{notes.ToString().TrimEnd()}";
        }
    }
}
