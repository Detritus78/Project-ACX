using System;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

using ACE.Entity.Enum;
using ACE.Server.Managers;
using ACE.Server.Network;

namespace ACE.Server.Command.Handlers
{
    /// <summary>
    /// Project ACX: /timers lists the quest timers you're waiting on. Ready or never-done quests don't show.
    /// </summary>
    public static class ACXTimerCommands
    {
        [CommandHandler("timers", AccessLevel.Player, CommandHandlerFlag.RequiresWorld, 0,
            "Lists the quest timers you're waiting on, soonest first.", "")]
        public static void HandleTimers(Session session, params string[] parameters)
        {
            var qm = session.Player.QuestManager;

            var waiting = qm.GetQuests()
                .Select(q => (name: q.QuestName, left: qm.GetNextSolveTime(q.QuestName)))
                .Where(t => t.left != TimeSpan.MinValue && t.left != TimeSpan.MaxValue)   // ready now / maxed out / not a world quest
                .OrderBy(t => t.left)
                .ToList();

            if (waiting.Count == 0)
            {
                CommandHandlerHelper.WriteOutputInfo(session, "No timers running.");
                return;
            }

            var sb = new StringBuilder($"Timers ({waiting.Count}):");
            foreach (var t in waiting)
                sb.Append($"\n{Format(t.left),-8} {Spaced(t.name)}");

            CommandHandlerHelper.WriteOutputInfo(session, sb.ToString());
        }

        private static string Format(TimeSpan t)
        {
            if (t.TotalDays >= 1) return $"{(int)t.TotalDays}d {t.Hours}h";
            if (t.TotalHours >= 1) return $"{(int)t.TotalHours}h {t.Minutes}m";
            if (t.TotalMinutes >= 1) return $"{(int)t.TotalMinutes}m";
            return $"{Math.Max(1, (int)t.TotalSeconds)}s";
        }

        // "RynthidSlayersKillTask0809" -> "Rynthid Slayers Kill Task"
        private static string Spaced(string name)
        {
            name = Regex.Replace(name, @"_?\d{4}$", "");   // trailing retail date stamps
            name = Regex.Replace(name, @"(?<=[a-z])(?=[A-Z0-9])|(?<=[0-9])(?=[A-Z])|(?<=[A-Z])(?=[A-Z][a-z])", " ");
            return name.Replace("_", " ").Trim();
        }
    }
}
