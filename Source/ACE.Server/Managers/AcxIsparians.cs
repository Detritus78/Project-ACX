using System;
using System.Collections.Generic;

using ACE.Entity.Enum;
using ACE.Entity.Models;
using ACE.Server.Factories;
using ACE.Server.WorldObjects;

namespace ACE.Server.Managers
{
    /// <summary>
    /// Project ACX: an Isparian keeps its imbue and its spell transfers through stone changes (JJ 2026-12-03: "keep the
    /// imbue through stones"). Every stone (Major, Blackfire, Enhanced, Shadowfire, and the Modifying Tool back to the
    /// plain weapon) swaps the weapon for a new item, which dropped both. Like the Atlans' forged flavor (AcxAtlans),
    /// they're copied onto the new item. A rending imbue only stays while it matches the new weapon's element (acid
    /// rending on a cold or fire sword does nothing): a different element drops it, and the weapon can be imbued again.
    /// </summary>
    public static class AcxIsparians
    {
        private const ImbuedEffectType Rendings = ImbuedEffectType.SlashRending | ImbuedEffectType.PierceRending | ImbuedEffectType.BludgeonRending
            | ImbuedEffectType.AcidRending | ImbuedEffectType.ColdRending | ImbuedEffectType.ElectricRending | ImbuedEffectType.FireRending
            | ImbuedEffectType.NetherRending;

        private static bool IsIsparian(WorldObject wo) =>
            wo != null && (wo.Name ?? "").Contains("Isparian")
            && (wo.WeenieType == WeenieType.MeleeWeapon || wo.WeenieType == WeenieType.MissileLauncher || wo.WeenieType == WeenieType.Caster);

        /// <summary>
        /// Called when a recipe turns one item into another. Returns true if anything was carried over.
        /// </summary>
        public static bool CarryOver(WorldObject from, WorldObject to)
        {
            if (!IsIsparian(from) || !IsIsparian(to))
                return false;

            var changed = false;

            // the imbue: a rending only while it matches the new element
            var imbue = from.ImbuedEffect;
            if (imbue != ImbuedEffectType.Undef)
            {
                var rend = imbue & Rendings;
                var keep = imbue & ~Rendings;
                var matching = to.W_DamageType != DamageType.Undef ? WorldObject.GetRendDamageType(to.W_DamageType) : ImbuedEffectType.Undef;
                if (rend != 0 && matching != ImbuedEffectType.Undef && (rend & matching) != 0)
                    keep |= matching;

                if (keep != 0)
                {
                    to.ImbuedEffect |= keep;
                    if (from.IconUnderlayId != null)
                        to.IconUnderlayId = from.IconUnderlayId;
                    changed = true;
                }
            }

            if (CarryTransfers(from, to))
                changed = true;

            return changed;
        }

        /// <summary>
        /// The spell transfers: the spells, the count, and the item's spellcraft, lore and mana (never lowered).
        /// Also used for Atlans (AcxAtlans.CarryOver). Returns true if there were any.
        /// </summary>
        public static bool CarryTransfers(WorldObject from, WorldObject to)
        {
            var changed = false;
            if ((from.ExtraSpellsCount ?? 0) > 0 || from.ExtraSpellsList != null)
            {
                foreach (var entry in (from.ExtraSpellsList ?? "").Split(',', StringSplitOptions.RemoveEmptyEntries))
                    if (int.TryParse(entry, out var spellId))
                        to.Biota.GetOrAddKnownSpell(spellId, to.BiotaDatabaseLock, out _);

                to.ExtraSpellsList = from.ExtraSpellsList;
                to.ExtraSpellsCount = from.ExtraSpellsCount;
                to.ItemSpellcraft = Math.Max(from.ItemSpellcraft ?? 0, to.ItemSpellcraft ?? 0);
                to.ItemDifficulty = Math.Max(from.ItemDifficulty ?? 0, to.ItemDifficulty ?? 0);
                if ((from.ItemMaxMana ?? 0) > (to.ItemMaxMana ?? 0))
                {
                    to.ItemMaxMana = from.ItemMaxMana;
                    to.ManaRate = from.ManaRate;
                }
                to.ItemCurMana = Math.Clamp(from.ItemCurMana ?? to.ItemCurMana ?? 0, 0, to.ItemMaxMana ?? 0);
                if (!to.UiEffects.HasValue)
                    to.UiEffects = UiEffects.Magical;
                to.LongDesc = LootGenerationFactory.GetLongDesc(to);
                changed = true;
            }

            return changed;
        }
    }
}
