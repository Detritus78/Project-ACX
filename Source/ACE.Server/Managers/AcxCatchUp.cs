using System;
using System.Linq;

using ACE.Entity.Enum;
using ACE.Entity.Enum.Properties;
using ACE.Server.WorldObjects;

namespace ACE.Server.Managers
{
    /// <summary>
    /// Project ACX: the catch-up bonus (2026-12-10; "based on a percentile of the highest ... so the only one slowed is
    /// those on top"). A character well behind the server's leaders earns extra kill and quest experience, so newcomers
    /// reach the levels the others play at; the leaders themselves earn at the plain rate. The leaders' level is the average
    /// of the acx_catchup_top_count highest characters (never admins or mules). The bonus is whole (acx_catchup_bonus) at
    /// acx_catchup_full_gap levels behind or more, nothing within acx_catchup_none_gap, and grows evenly between: by levels,
    /// not percent, so the gap it leaves stays inside fellowship range at every level. It is applied as experience lands on
    /// a character (Player.GrantXP), after the fellowship split and after allegiance pass-up is worked out, so a patron
    /// never earns from a vassal's bonus. /xph shows it.
    /// </summary>
    public static class AcxCatchUp
    {
        private static double top;
        private static DateTime topAt = DateTime.MinValue;

        /// <summary>
        /// The share of the bonus (0 to 1) for a character this far behind
        /// </summary>
        public static double Fraction(int level, double leaders, long fullGap, long noneGap)
        {
            if (leaders <= 0)
                return 0;
            var gap = leaders - level;
            if (gap <= noneGap)
                return 0;
            if (fullGap <= noneGap || gap >= fullGap)
                return 1;
            return (gap - noneGap) / (fullGap - noneGap);
        }

        /// <summary>
        /// The leaders' level, looked up again every five minutes
        /// </summary>
        public static double Leaders()
        {
            if ((DateTime.UtcNow - topAt).TotalMinutes < 5)
                return top;

            var count = (int)Math.Max(1, PropertyManager.GetLong("acx_catchup_top_count").Item);
            var levels = PlayerManager.GetAllPlayers()
                .Where(p => (p.Account?.AccessLevel ?? 0) == (uint)AccessLevel.Player && p.GetProperty(PropertyBool.AcxMule) != true)
                .Select(p => p.Level ?? 1).OrderByDescending(l => l).Take(count).ToList();
            top = levels.Count > 0 ? levels.Average() : 0;
            topAt = DateTime.UtcNow;
            return top;
        }

        /// <summary>
        /// This character's bonus now: 0.5 = +50%
        /// </summary>
        public static double Bonus(Player player)
        {
            if (!PropertyManager.GetBool("acx_catchup_enabled").Item || player.IsAcxMule)
                return 0;
            return Math.Max(0, PropertyManager.GetDouble("acx_catchup_bonus").Item) * Fraction(player.Level ?? 1, Leaders(),
                PropertyManager.GetLong("acx_catchup_full_gap").Item, PropertyManager.GetLong("acx_catchup_none_gap").Item);
        }

        /// <summary>
        /// Called from Player.GrantXP: kill and quest experience, and a fellow's share of either, with the bonus added
        /// </summary>
        public static long Apply(Player player, long amount, XpType xpType)
        {
            if (amount <= 0 || (xpType != XpType.Kill && xpType != XpType.Quest && xpType != XpType.Fellowship))
                return amount;
            var bonus = Bonus(player);
            return bonus <= 0 ? amount : amount + (long)Math.Round(amount * bonus);
        }

        /// <summary>
        /// A line for /xph, or null with no bonus
        /// </summary>
        public static string Describe(Player player)
        {
            var bonus = Bonus(player);
            return bonus <= 0 ? null : $"Catch-up bonus: +{bonus * 100:0}% experience (the leaders are around level {Leaders():0}).";
        }
    }
}
