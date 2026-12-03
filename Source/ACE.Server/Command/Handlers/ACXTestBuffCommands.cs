using System;
using System.Collections.Generic;
using System.Linq;

using ACE.DatLoader;
using ACE.Entity.Enum;
using ACE.Server.Entity;
using ACE.Server.Network;
using ACE.Server.WorldObjects;

namespace ACE.Server.Command.Handlers
{
    /// <summary>
    /// Project ACX test kit: buff yourself fully at one spell level in one go (a test character's
    /// time saver, like /acxlevel). Attributes, the self buff of each trained skill, the protections,
    /// armor and regeneration, the weapon auras, and the banes and Impenetrability (on your worn armor).
    /// </summary>
    public static class ACXTestBuffCommands
    {
        private static readonly string[] Roman = { "I", "II", "III", "IV", "V", "VI" };

        private static readonly string[] Always =
        {
            "Strength Self", "Endurance Self", "Coordination Self", "Quickness Self", "Focus Self", "Willpower Self",
            "Armor Self", "Blade Protection Self", "Piercing Protection Self", "Bludgeoning Protection Self",
            "Fire Protection Self", "Cold Protection Self", "Acid Protection Self", "Lightning Protection Self",
            "Regeneration Self", "Rejuvenation Self", "Mana Renewal Self",
            "Aura of Blood Drinker Self", "Aura of Heart Seeker Self", "Aura of Defender Self", "Aura of Swift Killer Self",
            "Aura of Hermetic Link Self", "Aura of Spirit Drinker Self",
        };

        private static readonly string[] Banes =
        {
            "Impenetrability", "Blade Bane", "Piercing Bane", "Bludgeon Bane", "Flame Bane", "Frost Bane", "Acid Bane", "Lightning Bane",
        };

        private static readonly Dictionary<Skill, string> SkillBuffs = new Dictionary<Skill, string>
        {
            { Skill.HeavyWeapons, "Heavy Weapon Mastery Self" }, { Skill.LightWeapons, "Light Weapon Mastery Self" },
            { Skill.FinesseWeapons, "Finesse Weapon Mastery Self" }, { Skill.TwoHandedCombat, "Two Handed Combat Mastery Self" },
            { Skill.MissileWeapons, "Missile Weapon Mastery Self" }, { Skill.MeleeDefense, "Invulnerability Self" },
            { Skill.MissileDefense, "Impregnability Self" }, { Skill.MagicDefense, "Magic Resistance Self" },
            { Skill.WarMagic, "War Magic Mastery Self" }, { Skill.VoidMagic, "Void Magic Mastery Self" },
            { Skill.LifeMagic, "Life Magic Mastery Self" }, { Skill.CreatureEnchantment, "Creature Enchantment Mastery Self" },
            { Skill.ItemEnchantment, "Item Enchantment Mastery Self" }, { Skill.ManaConversion, "Mana Conversion Mastery Self" },
            { Skill.Healing, "Healing Mastery Self" }, { Skill.ArcaneLore, "Arcane Enlightenment Self" },
            { Skill.Run, "Sprint Self" }, { Skill.Jump, "Jumping Mastery Self" }, { Skill.Shield, "Shield Mastery Self" },
            { Skill.DualWield, "Dual Wield Mastery Self" }, { Skill.Recklessness, "Recklessness Mastery Self" },
            { Skill.SneakAttack, "Sneak Attack Mastery Self" }, { Skill.DirtyFighting, "Dirty Fighting Mastery Self" },
            { Skill.Summoning, "Summoning Mastery Self" }, { Skill.Salvaging, "Arcanum Salvaging Self" },
            { Skill.Leadership, "Leadership Mastery Self" }, { Skill.Loyalty, "Fealty Self" },
            { Skill.Fletching, "Fletching Mastery Self" }, { Skill.Alchemy, "Alchemy Mastery Self" },
            { Skill.Cooking, "Cooking Mastery Self" }, { Skill.Lockpick, "Lockpick Mastery Self" },
            { Skill.WeaponTinkering, "Weapon Tinkering Expertise Self" }, { Skill.ArmorTinkering, "Armor Tinkering Expertise Self" },
            { Skill.ItemTinkering, "Item Tinkering Expertise Self" }, { Skill.MagicItemTinkering, "Magic Item Tinkering Expertise Self" },
        };

        [CommandHandler("acxbuffs", AccessLevel.Developer, CommandHandlerFlag.RequiresWorld, 0,
            "Test kit: casts every self buff at one level on you at once (attributes, trained skills, protections, regen, weapon auras, banes on your armor).",
            "[level 1-6, default 6]")]
        public static void HandleAcxBuffs(Session session, params string[] parameters)
        {
            var player = session.Player;
            int level = 6;
            if (parameters.Length > 0 && (!int.TryParse(parameters[0], out level) || level < 1 || level > 6))
            {
                CommandHandlerHelper.WriteOutputInfo(session, "Usage: /acxbuffs [1-6]");
                return;
            }
            string r = Roman[level - 1];

            var byName = new Dictionary<string, uint>(StringComparer.OrdinalIgnoreCase);
            foreach (var kv in DatManager.PortalDat.SpellTable.Spells)
                if (kv.Value?.Name != null && !byName.ContainsKey(kv.Value.Name)) byName[kv.Value.Name] = kv.Key;

            var self = new List<string>(Always);
            foreach (var kv in SkillBuffs)
            {
                var sk = player.GetCreatureSkill(kv.Key);
                if (sk != null && sk.AdvancementClass >= SkillAdvancementClass.Trained) self.Add(kv.Value);
            }

            int cast = 0;
            var missing = new List<string>();
            foreach (var family in self)
            {
                if (!byName.TryGetValue(family + " " + r, out var id)) { missing.Add(family); continue; }
                player.TryCastSpell(new Spell(id), player, null, tryResist: false);
                cast++;
            }
            foreach (var family in Banes)
            {
                if (!byName.TryGetValue(family + " " + r, out var id)) { missing.Add(family); continue; }
                player.TryCastItemEnchantment_WithRedirects(new Spell(id), player);
                cast++;
            }
            CommandHandlerHelper.WriteOutputInfo(session, $"/acxbuffs: {cast} level {r} buffs cast" + (missing.Count > 0 ? "; not found: " + string.Join(", ", missing) : "") + ".");
        }
    }
}
