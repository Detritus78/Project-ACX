using System;
using System.Collections.Generic;
using System.Linq;

using ACE.DatLoader;
using ACE.DatLoader.FileTypes;
using ACE.Server.Managers;

namespace ACE.Server.WorldObjects
{
    /// <summary>
    /// Project ACX: nether is an endgame damage type.
    /// A monster with a retail nether resistance (anything other than the placeholder 1.0) keeps it. For the others nether
    /// counts as a share of what the monster's weakest element takes, so it follows the best elemental pick from monster to
    /// monster (JJ 2027-01-01/02, after the class bench at his hunting spots, /acxclasses): acx_nether_spell_share for void
    /// spells (1.2: about level with a war mage's rended wand), acx_nether_weapon_share for nether weapons (0.86: one
    /// weapon for everything, a little behind the right rended elemental one). Rynthid and Obsidian Plains monsters take
    /// acx_nether_resist_endgame (1.25) on top. Nether damage over time, and the debuff it gives, take acx_nether_dot_share
    /// (0.5) of the weakest element.
    /// A share set to 0 gives the flat numbers ACX had before: acx_nether_resist_default (0.86), or
    /// acx_nether_resist_endgame alone for Rynthid and Obsidian Plains monsters.
    /// </summary>
    partial class Creature
    {
        /// <param name="spell">the hit is a spell projectile's (a void bolt), not a weapon's</param>
        public double GetAcxBaseNetherResist(bool spell = false)
        {
            if (this is Player)
                return ResistNether ?? 1.0;

            if (ResistNether.HasValue && Math.Abs(ResistNether.Value - 1.0) > 0.001)
                return ResistNether.Value;

            var endgame = IsAcxNetherEndgame();
            var share = PropertyManager.GetDouble(spell ? "acx_nether_spell_share" : "acx_nether_weapon_share").Item;
            if (share > 0)
                return share * AcxWeakestResist() * (endgame ? PropertyManager.GetDouble("acx_nether_resist_endgame").Item : 1.0);

            return PropertyManager.GetDouble(endgame ? "acx_nether_resist_endgame" : "acx_nether_resist_default").Item;
        }

        /// <summary>
        /// Nether damage over time on a monster, and the debuff it gives against direct hits (Creature.GetDamageResistRating):
        /// acx_nether_dot_share of what the monster's weakest element takes. Retail never resists it (0).
        /// </summary>
        public double AcxNetherDotMod()
        {
            if (this is Player)
                return 1.0;

            var share = PropertyManager.GetDouble("acx_nether_dot_share").Item;
            return share > 0 ? share * AcxWeakestResist() : 1.0;
        }

        /// <summary>The damage multiplier of the element the monster resists least</summary>
        public double AcxWeakestResist() =>
            new[] { ResistSlash ?? 1.0, ResistPierce ?? 1.0, ResistBludgeon ?? 1.0, ResistFire ?? 1.0, ResistCold ?? 1.0, ResistAcid ?? 1.0, ResistElectric ?? 1.0 }.Max();

        private bool IsAcxNetherEndgame()
        {
            if (Name != null && Name.Contains("Rynthid", StringComparison.OrdinalIgnoreCase))
                return true;

            return Location != null && ObsidianPlainsLandblocks.Value.Contains(Location.LandblockId.Landblock);
        }

        /// <summary>
        /// Landblock of the Obsidian Plains portal drop (Obsidian Plains, 2D2F)
        /// </summary>
        private const ushort ObsidianPlainsCenter = 0x2D2F;

        private const int ObsidianPlainTerrainType = 0x6;

        /// <summary>
        /// The Obsidian Plains: the connected patch of landblocks around the portal drop whose ground is mostly Obsidian Plain terrain
        /// (534 landblocks, x 22-3E, y 21-3D). The terrain type alone appears all over the map, so it is grown out from the center.
        /// </summary>
        private static readonly Lazy<HashSet<ushort>> ObsidianPlainsLandblocks = new Lazy<HashSet<ushort>>(() =>
        {
            var region = new HashSet<ushort>();
            var queue = new Queue<ushort>();

            if (IsMostlyObsidianPlain(ObsidianPlainsCenter))
            {
                region.Add(ObsidianPlainsCenter);
                queue.Enqueue(ObsidianPlainsCenter);
            }

            while (queue.Count > 0)
            {
                var landblock = queue.Dequeue();
                int x = landblock >> 8, y = landblock & 0xFF;

                foreach (var (dx, dy) in new[] { (1, 0), (-1, 0), (0, 1), (0, -1) })
                {
                    int nx = x + dx, ny = y + dy;
                    if (nx < 0 || nx > 0xFE || ny < 0 || ny > 0xFE)
                        continue;

                    var neighbor = (ushort)((nx << 8) | ny);
                    if (!region.Contains(neighbor) && IsMostlyObsidianPlain(neighbor))
                    {
                        region.Add(neighbor);
                        queue.Enqueue(neighbor);
                    }
                }
            }

            log.Info($"[ACX] Obsidian Plains: {region.Count} landblocks");
            return region;
        });

        private static bool IsMostlyObsidianPlain(ushort landblock)
        {
            try
            {
                var cellLandblock = DatManager.CellDat.ReadFromDat<CellLandblock>(((uint)landblock << 16) | 0xFFFF);
                var count = 0;
                foreach (var terrain in cellLandblock.Terrain)
                {
                    if (((terrain & CellLandblock.TerrainMask_Type) >> CellLandblock.TerrainShift_Type) == ObsidianPlainTerrainType)
                        count++;
                }
                return count > cellLandblock.Terrain.Count / 2;
            }
            catch
            {
                return false;
            }
        }
    }
}
