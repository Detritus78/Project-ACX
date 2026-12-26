using System;

using ACE.Common;
using ACE.Database.Models.World;
using ACE.Server.Factories.Enum;
using ACE.Server.Factories.Tables;
using ACE.Server.Managers;
using ACE.Server.WorldObjects;

namespace ACE.Server.Factories
{
    public static partial class LootGenerationFactory
    {
        /// <summary>
        /// Project ACX (JJ 2026-12-26: "lets see if there are any mobs that need their loot tables updated. lets update them
        /// all"): retail put pet essences only into some loot tables (item mixes 8-10, magic mixes 22-23), so 831 monster kinds,
        /// mostly on older tables (Desolation Moarsmen: table 464, last changed 2005), could never drop one while the other
        /// monsters of their tier could. Those corpses get an extra essence roll on top of their normal loot, at the rate the
        /// tier's other monsters already have (the median per corpse in the world DB: 1 in 3, tier 6 1 in 2, tier 7 about 1 in 5).
        /// The essence is made as any other: its level from the tier (PetDeviceChance), its ratings (MutatePetDevice), its value
        /// scaled (AcxScaleLootValue). Monster corpses only (CreateAcxCreatureLoot), not chests. acx_essence_fill turns it off.
        /// </summary>
        private static readonly float[] AcxEssenceChanceByTier = { 0f, 0.30f, 0.30f, 0.30f, 0.30f, 0.30f, 0.50f, 0.19f, 0.30f };

        public static WorldObject AcxRollMissingEssence(TreasureDeath profile)
        {
            if (profile == null || !PropertyManager.GetBool("acx_essence_fill").Item || AcxTableRollsEssences(profile))
                return null;

            var tier = Math.Clamp(profile.Tier, 1, 8);
            if (ThreadSafeRandom.Next(0.0f, 1.0f) >= AcxEssenceChanceByTier[tier])
                return null;

            return CreateRandomLootObjects(profile, TreasureItemCategory.Item, TreasureItemType.PetDevice);
        }

        /// <summary>The table can already drop an essence: an item or magic item mix with pet devices in it.</summary>
        public static bool AcxTableRollsEssences(TreasureDeath profile) =>
            (profile.ItemChance > 0 && TreasureProfile_Item.CanRoll(profile.ItemTreasureTypeSelectionChances, TreasureItemType.PetDevice))
            || (profile.MagicItemChance > 0 && TreasureProfile_MagicItem.CanRoll(profile.MagicItemTreasureTypeSelectionChances, TreasureItemType.PetDevice));
    }
}
