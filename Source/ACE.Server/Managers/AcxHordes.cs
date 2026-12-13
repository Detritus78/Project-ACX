using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Numerics;
using System.Text;
using System.Text.Json;

using log4net;

using ACE.Common;
using ACE.Entity;
using ACE.Entity.Enum;
using ACE.Entity.Enum.Properties;
using ACE.Server.Entity;
using ACE.Server.Factories;
using ACE.Server.Network.GameMessages.Messages;
using ACE.Server.Physics.Common;
using ACE.Server.WorldObjects;

using Landblock = ACE.Server.Entity.Landblock;
using Position = ACE.Entity.Position;

namespace ACE.Server.Managers
{
    /// <summary>
    /// Project ACX: horde invasions (JJ 2026-12-12, after Eversong's town raids). A town is overrun by acx_horde_centre_size monsters (plus two flanking packs of acx_horde_flank_size, 0 by default)
    /// of one kind spread through it, led by a named elite warlord somewhere among them. While he lives, each fallen horde
    /// monster comes back at its own spot acx_horde_respawn_seconds later. Kill the warlord and the whole horde falls with him;
    /// his corpse carries acx_horde_marks_multiplier times an elite invasion's ACX Marks, one per player. Nobody kills him in
    /// acx_horde_duration_minutes and the horde withdraws. Horde monsters keep their random loot but drop nothing from their
    /// create lists (quest items, shards, fragments, motes: Creature.AcxHordeMember).
    /// Hordes share the elite invasions' timer (AcxInvasions.Tick rolls acx_horde_chance for a horde), one at a time.
    /// Each town's hordes are in Content/invasions/hordes.json (three per town; one is picked at random).
    /// Three world-wide lines per horde (warning, attack, end).
    /// </summary>
    public static class AcxHordes
    {
        private static readonly ILog log = LogManager.GetLogger(System.Reflection.MethodBase.GetCurrentMethod().DeclaringType);

        public class Monster
        {
            public uint Wcid { get; set; }
            public string Name { get; set; }
            public int Level { get; set; }
        }

        public class Warlord
        {
            public uint Wcid { get; set; }
            public string Name { get; set; }
            public string Body { get; set; }
            public int Level { get; set; }
        }

        public class Horde
        {
            public string Name { get; set; }
            public List<Monster> Monsters { get; set; } = new();
            public Warlord Warlord { get; set; }
        }

        public class TownHordes
        {
            public string Town { get; set; }
            public int Tier { get; set; }
            public List<Horde> Hordes { get; set; } = new();
        }

        private class HordeFile
        {
            public List<TownHordes> Towns { get; set; } = new();
        }

        private class Slot
        {
            public uint Wcid;
            public Position Spot;
            public Creature Creature;
            public DateTime? RespawnAt;
        }

        private enum Phase { Idle, Warning, Active }

        private static List<TownHordes> towns;
        private static readonly object loadLock = new();

        private static Phase phase = Phase.Idle;
        private static AcxInvasions.Town town;
        private static Horde horde;
        private static DateTime phaseEnds;
        private static Creature warlord;
        private static readonly List<Slot> slots = new();
        private static readonly Dictionary<Landblock, bool> held = new();   // landblock, was permaloaded

        public static bool IsIdle => phase == Phase.Idle;

        /// <summary>
        /// A warlord is boosted like Martinate Holding's experiments (JJ 2026-12-12: "set up like our experimental tuskers and
        /// virindi in martinate holding"): health x2, skills x1.2, damage x1.3, health regen x1.5, XP x1.5; not an elite
        /// </summary>
        public const float WarlordDamage = 1.3f;

        private static void BoostWarlord(Creature creature)
        {
            creature.Health.StartingValue = (uint)Math.Round(creature.Health.StartingValue + creature.Health.MaxValue * Math.Max(0, PropertyManager.GetDouble("acx_horde_warlord_health").Item - 1));   // health x acx_horde_warlord_health (1.6; was 2, JJ 2026-12-12: Neydisa's 21,000 was "rough")
            creature.Health.Current = creature.Health.MaxValue;
            // skills x1.2, but not the defenses (JJ 2026-12-12: three players "cant hit him consistently" at Neydisa)
            foreach (var (skill, value) in creature.Skills)
                if (skill != Skill.MeleeDefense && skill != Skill.MissileDefense && skill != Skill.MagicDefense)
                    value.InitLevel = (uint)Math.Round(value.InitLevel * 1.2);
            creature.HealthRate = (creature.HealthRate ?? 0) * 1.5;
            if (creature.XpOverride.HasValue)
                creature.XpOverride = (int)Math.Min(int.MaxValue, creature.XpOverride.Value * 1.5);
        }
        public static string TownName => town?.Name;

        private static string FilePath => Path.Combine(PropertyManager.GetString("content_folder").Item, "invasions", "hordes.json");

        public static List<TownHordes> Towns
        {
            get
            {
                if (towns == null)
                    Reload(out _);
                return towns;
            }
        }

        public static bool Reload(out string message)
        {
            lock (loadLock)
            {
                try
                {
                    var file = JsonSerializer.Deserialize<HordeFile>(File.ReadAllText(FilePath), new JsonSerializerOptions { PropertyNameCaseInsensitive = true, ReadCommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true });
                    towns = file.Towns;
                    message = $"Horde towns loaded: {towns.Count} ({towns.Sum(t => t.Hordes.Count)} hordes) from {FilePath}";
                    log.Info(message);
                    return true;
                }
                catch (Exception e)
                {
                    towns ??= new List<TownHordes>();
                    message = $"Hordes could not be loaded from {FilePath}: {e.Message}";
                    log.Error(message);
                    return false;
                }
            }
        }

        /// <summary>
        /// Towns that have hordes and can be invaded, leaving out the one an elite is attacking now
        /// </summary>
        public static List<AcxInvasions.Town> Candidates(string busyTown)
        {
            var names = Towns.Where(t => t.Hordes.Count > 0).Select(t => t.Town).ToHashSet(StringComparer.OrdinalIgnoreCase);
            return AcxInvasions.Towns.Where(t => t.Invasions && names.Contains(t.Name) && !t.Name.Equals(busyTown, StringComparison.OrdinalIgnoreCase)).ToList();
        }

        private static void Broadcast(string message) => PlayerManager.BroadcastToAll(new GameMessageSystemChat(message, ChatMessageType.WorldBroadcast));

        private static List<Position> plannedSpots;
        private static Vector3 plannedCentre;
        private static int plannedGuards;

        /// <summary>
        /// Picks the horde and its ground before anything is announced (JJ 2026-12-12: Tufa announced a horde that then
        /// "turned back" for want of open ground). Returns false, saying nothing, when the town has no room for it.
        /// </summary>
        public static bool Warn(AcxInvasions.Town t, long minutes, string hordeName = null)
        {
            var options = Towns.FirstOrDefault(x => x.Town.Equals(t.Name, StringComparison.OrdinalIgnoreCase))?.Hordes;
            if (options == null || options.Count == 0)
                return false;

            var spots = PlanSpots(t, out var clusterCentre, out var guards);
            if (spots.Count < 10)
            {
                log.Warn($"AcxHordes: {t.Name}: only {spots.Count} open spots, so no horde there");
                return false;
            }
            plannedSpots = spots;
            plannedCentre = clusterCentre;
            plannedGuards = guards;

            horde = (hordeName != null ? options.FirstOrDefault(h => h.Name.StartsWith(hordeName, StringComparison.OrdinalIgnoreCase)) : null)
                ?? options[ThreadSafeRandom.Next(0, options.Count - 1)];
            town = t;
            phase = Phase.Warning;
            phaseEnds = DateTime.UtcNow.AddMinutes(minutes);
            // no warning by default (JJ 2026-12-12: "set both to no warning. and make an announcement at spawn time"): the attack
            // line is the only announcement then
            if (minutes > 0)
                Broadcast($"Scouts report a horde of {horde.Name} massing outside {t.Name}. You have {minutes} minute{(minutes == 1 ? "" : "s")} to prepare.");
            return true;
        }

        /// <summary>
        /// Every 30 seconds on the world thread, from AcxInvasions.Tick
        /// </summary>
        public static void Tick(DateTime now)
        {
            try
            {
                switch (phase)
                {
                    case Phase.Warning:
                        if (now >= phaseEnds)
                            Attack();
                        break;

                    case Phase.Active:
                        if (warlord == null || warlord.IsDestroyed)
                        {
                            log.Warn($"AcxHordes: {town?.Name}: the warlord is gone ({(warlord == null ? "null" : "destroyed")}), so the horde ends");
                            Clear();   // lost with its landblock: nothing to announce
                            End();
                        }
                        else if (now >= phaseEnds && !warlord.IsDead)
                            Withdraw();
                        else if (!warlord.IsDead)
                            Respawn(now);
                        break;
                }
            }
            catch (Exception e)
            {
                log.Error($"AcxHordes.Tick: {e}");
            }
        }

        private static void Attack()
        {
            var spots = plannedSpots ?? PlanSpots(town, out plannedCentre, out plannedGuards);
            var guardCount = plannedGuards;
            var clusterCentre = plannedCentre;
            plannedSpots = null;
            if (spots.Count < 10)
            {
                log.Warn($"AcxHordes: {town.Name}: only {spots.Count} open spots");
                Broadcast($"The horde of {horde.Name} turned back before reaching {town.Name}.");
                End();
                return;
            }

            // the warlord stands in the middle of the pack (JJ 2026-12-12: packed together in town, "almost on top of each other")
            var centre = clusterCentre;
            var warlordSpot = spots.Take(Math.Max(1, guardCount)).OrderBy(s => Vector2.Distance(new Vector2(s.ToGlobal().X, s.ToGlobal().Y), new Vector2(centre.X, centre.Y))).First();

            HoldTownArea(town);
            // the warlord's spot: nearest the middle, else the next nearest guard spot that isn't under cover
            warlord = null;
            foreach (var candidate in spots.Take(Math.Max(1, guardCount)).OrderBy(s => Vector2.Distance(new Vector2(s.ToGlobal().X, s.ToGlobal().Y), new Vector2(centre.X, centre.Y))).Take(6))
            {
                warlord = SpawnWarlord(candidate);
                if (warlord != null)
                {
                    warlordSpot = candidate;
                    break;
                }
            }
            spots.Remove(warlordSpot);
            if (warlord == null)
            {
                Broadcast($"The horde of {horde.Name} turned back before reaching {town.Name}.");
                Clear();
                End();
                return;
            }

            // the honour guard around the warlord: the horde's strongest kinds; the wings: every kind in turn
            var guardKinds = horde.Monsters.OrderByDescending(m => m.Level).Take(Math.Max(1, (horde.Monsters.Count + 1) / 2)).ToList();
            var guardsLeft = Math.Max(0, guardCount - 1);
            slots.Clear();
            for (var i = 0; i < spots.Count; i++)
            {
                var kinds = i < guardsLeft ? guardKinds : horde.Monsters;
                var slot = new Slot { Wcid = kinds[i % kinds.Count].Wcid, Spot = spots[i] };
                slot.Creature = SpawnMember(slot);
                if (slot.Creature == null)
                    slot.RespawnAt = DateTime.UtcNow.AddSeconds(RespawnSeconds);
                slots.Add(slot);
            }

            phase = Phase.Active;
            phaseEnds = DateTime.UtcNow.AddMinutes(PropertyManager.GetLong("acx_horde_duration_minutes").Item);
            // no coordinates (JJ 2026-12-12: "Don't give any coordinates")
            Broadcast($"A horde of {horde.Name} overruns {town.Name}, led by {Article(horde.Warlord.Name)} {horde.Warlord.Name}! Kill the warlord to stop them.");
        }

        private static double RespawnSeconds => Math.Max(10, PropertyManager.GetLong("acx_horde_respawn_seconds").Item);

        /// <summary>
        /// Portals and lifestones in and around the town: where players arrive, kept clear of the horde (JJ 2026-12-12:
        /// "portal in areas need to be free")
        /// </summary>
        private static List<Vector2> ArrivalPoints(AcxInvasions.Town t)
        {
            var points = new List<Vector2>();
            var centre = t.Centre;
            var centreGlobal = centre.ToGlobal();
            var seen = new HashSet<uint>();
            for (var dx = -1; dx <= 1; dx++)
                for (var dy = -1; dy <= 1; dy++)
                {
                    var pos = centre.FromGlobal(centreGlobal + new Vector3(dx * t.Radius, dy * t.Radius, 0));
                    if (!seen.Add(pos.LandblockId.Landblock))
                        continue;
                    var landblock = LandblockManager.GetLandblock(new LandblockId((uint)pos.LandblockId.Landblock << 16 | 0xFFFF), false);
                    foreach (var wo in landblock.GetAllWorldObjectsForDiagnostics())
                        if ((wo.WeenieType == WeenieType.Portal || wo.WeenieType == WeenieType.LifeStone) && wo.Location != null)
                        {
                            var g = wo.Location.ToGlobal();
                            points.Add(new Vector2(g.X, g.Y));
                        }
                }
            // and where players land: portal and recall destinations (towns.json arrivals)
            foreach (var a in t.Arrivals)
            {
                var g = new Position(Convert.ToUInt32(a.Cell, 16), a.X, a.Y, 0, 0, 0, 0, 1).ToGlobal();
                points.Add(new Vector2(g.X, g.Y));
            }
            return points;
        }

        private const float MinGap = 3f;   // metres between horde monsters at spawn

        private static float Clearance => Math.Max(0, PropertyManager.GetLong("acx_horde_portal_clearance").Item);

        /// <summary>
        /// The horde's ground, a battle line facing where players arrive (JJ 2026-12-12: "<horde 30> <horde 19 + boss>
        /// <horde 30>", "think like a military strike on a town"; at Arwic: "a great spot to attack from its the front. You just
        /// need to back the center group up ... by a lot"). The front line, two wings of acx_horde_flank_size, stands
        /// acx_horde_portal_clearance metres (or 60, 75) out from the town's main arrival point, acx_horde_flank_distance
        /// metres to either side; the command post, the warlord and his honour guard of acx_horde_centre_size within
        /// acx_horde_guard_spread metres, stands acx_horde_command_depth metres further back. Twelve directions are tried,
        /// away from the arrival point first. Every spot keeps the clearance from every arrival point, portal and lifestone;
        /// it is never given up (it once was: Arwic's line formed 10 m from the drop). Returns every spot, the guard first;
        /// clusterCentre is the command post.
        /// </summary>
        private static List<Position> PlanSpots(AcxInvasions.Town t, out Vector3 clusterCentre, out int guardCount)
        {
            if (!string.Equals(PropertyManager.GetString("acx_horde_formation").Item, "line", StringComparison.OrdinalIgnoreCase))
                return PlanHub(t, out clusterCentre, out guardCount);

            var centreGlobal = t.Centre.ToGlobal();
            var arrivals = ArrivalPoints(t);
            var guardTotal = (int)Math.Max(1, PropertyManager.GetLong("acx_horde_centre_size").Item) + 1;   // + the warlord
            var flankCount = (int)Math.Max(0, PropertyManager.GetLong("acx_horde_flank_size").Item);
            var flankDistance = (float)Math.Max(10, PropertyManager.GetLong("acx_horde_flank_distance").Item);
            var depth = (float)Math.Max(0, PropertyManager.GetLong("acx_horde_command_depth").Item);
            var spread = (float)Math.Max(5, PropertyManager.GetLong("acx_horde_spread").Item);
            var guardSpread = (float)Math.Max(5, PropertyManager.GetLong("acx_horde_guard_spread").Item);
            var clearance = Clearance;

            // the arrival point the attack faces: the one nearest the town's centre (portals and landing spots alike)
            var centre2 = new Vector2(centreGlobal.X, centreGlobal.Y);
            var front = arrivals.Count > 0 ? arrivals.OrderBy(a => Vector2.DistanceSquared(a, centre2)).First() : centre2;
            var away = Vector2.DistanceSquared(centre2, front) > 1 ? MathF.Atan2(centre2.Y - front.Y, centre2.X - front.X) : 0f;

            var best = new List<Position>();
            clusterCentre = centreGlobal;
            guardCount = 0;
            foreach (var gap in new[] { clearance, clearance + 15, clearance + 30 })
            {
                for (var k = 0; k < 12; k++)
                {
                    // away from the arrival point first, then swinging either side of it
                    var angle = away + (k % 2 == 0 ? 1 : -1) * ((k + 1) / 2) * MathF.PI / 6;
                    var forward = new Vector3(MathF.Cos(angle), MathF.Sin(angle), 0);
                    var side = new Vector3(-forward.Y, forward.X, 0);
                    var line = new Vector3(front.X, front.Y, centreGlobal.Z) + forward * gap;
                    var post = line + forward * depth;

                    var guards = FindSpots(t, post, arrivals, guardTotal, clearance, guardSpread);
                    if (guards.Count < guardTotal * 3 / 4)
                        continue;
                    var left = flankCount > 0 ? FindSpots(t, line - side * flankDistance, arrivals, flankCount, clearance, spread) : new List<Position>();
                    var right = flankCount > 0 ? FindSpots(t, line + side * flankDistance, arrivals, flankCount, clearance, spread) : new List<Position>();
                    var all = guards.Concat(left).Concat(right).ToList();
                    if (all.Count > best.Count)
                    {
                        best = all;
                        clusterCentre = post;
                        guardCount = guards.Count;
                    }
                    if (left.Count >= flankCount * 3 / 4 && right.Count >= flankCount * 3 / 4)
                    {
                        log.Info($"AcxHordes: {t.Name}: line {gap:0} m from the arrival point, command post {gap + depth:0} m, turned {(angle - away) * 180 / MathF.PI:0} degrees");
                        return all;
                    }
                }
            }
            if (best.Count > 0)
                log.Info($"AcxHordes: {t.Name}: no full line fits; using the best found, {best.Count} spots");
            return best;
        }

        /// <summary>
        /// A hub and spoke (JJ 2026-12-12: "break the generators up into a hub and spoke formation"): the hub is the warlord
        /// and his honour guard of acx_horde_centre_size within acx_horde_guard_spread metres; acx_horde_spokes spokes of
        /// acx_horde_flank_size * 2 / spokes monsters each run acx_horde_spoke_length metres out from it, two abreast. The hub
        /// stands far enough from the town's main arrival point that the nearest spoke tip keeps acx_horde_portal_clearance;
        /// twelve directions and three distances are tried, away from the arrival point first. Every spot keeps the clearance
        /// from every arrival point, portal and lifestone.
        /// </summary>
        private static List<Position> PlanHub(AcxInvasions.Town t, out Vector3 clusterCentre, out int guardCount)
        {
            var centreGlobal = t.Centre.ToGlobal();
            var arrivals = ArrivalPoints(t);
            var guardTotal = (int)Math.Max(1, PropertyManager.GetLong("acx_horde_centre_size").Item) + 1;   // + the warlord
            var spokeTotal = (int)Math.Max(0, PropertyManager.GetLong("acx_horde_flank_size").Item) * 2;
            var spokes = (int)Math.Clamp(PropertyManager.GetLong("acx_horde_spokes").Item, 1, 12);
            var length = (float)Math.Max(10, PropertyManager.GetLong("acx_horde_spoke_length").Item);
            var guardSpread = (float)Math.Max(5, PropertyManager.GetLong("acx_horde_guard_spread").Item);
            var clearance = Clearance;
            var perSpoke = spokeTotal / spokes;

            var centre2 = new Vector2(centreGlobal.X, centreGlobal.Y);
            var front = arrivals.Count > 0 ? arrivals.OrderBy(a => Vector2.DistanceSquared(a, centre2)).First() : centre2;
            var away = Vector2.DistanceSquared(centre2, front) > 1 ? MathF.Atan2(centre2.Y - front.Y, centre2.X - front.X) : 0f;

            var best = new List<Position>();
            clusterCentre = centreGlobal;
            guardCount = 0;
            foreach (var extra in new[] { 5f, 20f, 35f })
            {
                var distance = clearance + length + extra;
                for (var k = 0; k < 12; k++)
                {
                    var angle = away + (k % 2 == 0 ? 1 : -1) * ((k + 1) / 2) * MathF.PI / 6;
                    var hub = new Vector3(front.X, front.Y, centreGlobal.Z) + new Vector3(MathF.Cos(angle), MathF.Sin(angle), 0) * distance;

                    var guards = FindSpots(t, hub, arrivals, guardTotal, clearance, guardSpread);
                    if (guards.Count < guardTotal * 3 / 4)
                        continue;

                    // the spokes: the first points straight back at the arrival point, so the direct way in runs into it (JJ
                    // 2026-12-12: walking straight into town reached the warlord quickly, down the lane between two spokes)
                    var spokeSpots = new List<Position>();
                    var taken = new List<Vector2>();
                    for (var sp = 0; sp < spokes; sp++)
                    {
                        var spokeAngle = angle + MathF.PI + sp * 2 * MathF.PI / spokes;
                        var dir = new Vector3(MathF.Cos(spokeAngle), MathF.Sin(spokeAngle), 0);
                        var across = new Vector3(-dir.Y, dir.X, 0);
                        var placed = 0;
                        for (var step = 0; placed < perSpoke && step < perSpoke * 2; step++)
                        {
                            var along = guardSpread + 4 + step * (length - guardSpread - 4) / Math.Max(1, perSpoke / 2);
                            var g = hub + dir * along + across * ((step % 2 == 0) ? 1.6f : -1.6f);
                            var spot = CheckSpot(t, g, arrivals, clearance, taken);
                            if (spot == null)
                                continue;
                            spokeSpots.Add(spot);
                            taken.Add(new Vector2(g.X, g.Y));
                            placed++;
                        }
                    }

                    // the wedges between the spokes get a looser scatter (JJ: "feel free to fill in between the spokes")
                    var fill = (int)Math.Max(0, PropertyManager.GetLong("acx_horde_fill").Item);
                    var fillSpots = new List<Position>();
                    for (var attempt = 0; attempt < fill * 10 && fillSpots.Count < fill; attempt++)
                    {
                        var fa = (float)ThreadSafeRandom.Next(0.0f, 2 * MathF.PI);
                        var fd = (float)ThreadSafeRandom.Next(guardSpread + 4, length * 0.85f);
                        var g = hub + new Vector3(MathF.Cos(fa), MathF.Sin(fa), 0) * fd;
                        var spot = CheckSpot(t, g, arrivals, clearance, taken);
                        if (spot == null)
                            continue;
                        fillSpots.Add(spot);
                        taken.Add(new Vector2(g.X, g.Y));
                    }

                    var all = guards.Concat(spokeSpots).Concat(fillSpots).ToList();
                    if (all.Count > best.Count)
                    {
                        best = all;
                        clusterCentre = hub;
                        guardCount = guards.Count;
                    }
                    if (spokeSpots.Count >= spokeTotal * 3 / 4)
                    {
                        log.Info($"AcxHordes: {t.Name}: hub {distance:0} m from the arrival point, turned {(angle - away) * 180 / MathF.PI:0} degrees, {spokeSpots.Count} on the spokes");
                        return all;
                    }
                }
            }
            if (best.Count > 0)
                log.Info($"AcxHordes: {t.Name}: no full hub and spoke fits; using the best found, {best.Count} spots");
            return best;
        }

        /// <summary>
        /// One spawn spot at a global point, or null: outdoors, walkable, no building, not water, the clearance from every
        /// arrival point, and MinGap from the spots already taken
        /// </summary>
        private static Position CheckSpot(AcxInvasions.Town t, Vector3 global, List<Vector2> arrivals, float clearance, List<Vector2> taken)
        {
            var g2 = new Vector2(global.X, global.Y);
            if (arrivals.Any(a => Vector2.Distance(a, g2) < clearance))
                return null;
            if (taken.Any(o => Vector2.DistanceSquared(o, g2) < MinGap * MinGap))
                return null;
            var pos = t.Centre.FromGlobal(global);
            if (pos.Indoors)
                return null;
            pos.PositionZ = pos.GetTerrainZ();
            if (!pos.IsWalkable() || SpotCovered(pos))
                return null;
            if (LScape.get_landcell(pos.Cell) is not SortCell cell || cell.has_building() || cell.WaterType == LandDefs.WaterType.EntirelyWater)
                return null;
            pos.Rotation = Quaternion.CreateFromAxisAngle(Vector3.UnitZ, (float)ThreadSafeRandom.Next(0.0f, 2 * MathF.PI));
            return pos;
        }

        /// <summary>
        /// Open outdoor ground within acx_horde_spread metres of one point: walkable, no building on the ground square, not
        /// water, and at least clearance metres from every portal and lifestone
        /// </summary>
        private static List<Position> FindSpots(AcxInvasions.Town t, Vector3 clusterCentre, List<Vector2> arrivals, int count, float clearance, float spread)
        {
            var centre = t.Centre;
            float Nearest(Vector3 g) => arrivals.Count == 0 ? float.MaxValue : arrivals.Min(a => Vector2.Distance(a, new Vector2(g.X, g.Y)));

            var spots = new List<Position>();
            var spotsGlobal = new List<Vector2>();
            for (var attempt = 0; attempt < count * 10 && spots.Count < count; attempt++)
            {
                var angle = (float)ThreadSafeRandom.Next(0.0f, 2 * MathF.PI);
                var distance = (float)ThreadSafeRandom.Next(0.0f, spread);
                var global = clusterCentre + new Vector3(MathF.Cos(angle) * distance, MathF.Sin(angle) * distance, 0);
                if (Nearest(global) < clearance)
                    continue;
                // a gap between bodies: monsters spawned overlapping each other can't move and stand frozen (JJ 2026-12-12)
                if (spotsGlobal.Any(o => Vector2.DistanceSquared(o, new Vector2(global.X, global.Y)) < MinGap * MinGap))
                    continue;
                var pos = centre.FromGlobal(global);
                if (pos.Indoors)
                    continue;
                pos.PositionZ = pos.GetTerrainZ();
                if (!pos.IsWalkable() || SpotCovered(pos))
                    continue;
                if (LScape.get_landcell(pos.Cell) is not SortCell cell || cell.has_building() || cell.WaterType == LandDefs.WaterType.EntirelyWater)
                    continue;
                pos.Rotation = Quaternion.CreateFromAxisAngle(Vector3.UnitZ, (float)ThreadSafeRandom.Next(0.0f, 2 * MathF.PI));
                spots.Add(pos);
                spotsGlobal.Add(new Vector2(global.X, global.Y));
            }
            return spots;
        }

        /// <summary>
        /// Horde monsters spawn as plain fighters: no emote scripts at all (JJ 2026-12-12: Al-Jalima's warlord, a Colosseum
        /// Kroktok Lugian, ran its arena scripts and removed itself at full health, ending the horde; quest keys and lines
        /// came the same way). The creature's own list is replaced, never the weenie's shared one.
        /// </summary>
        private static void StripScripts(Creature creature)
        {
            creature.Biota.PropertiesEmote = new List<ACE.Entity.Models.PropertiesEmote>();

            // never rot: ACE decays any dynamic object without a generator 5 minutes after it appears (WorldObject_Decay),
            // which removed warlords at full health 5:20 in and wiped whole hordes that had spawned together (JJ 2026-12-12)
            creature.TimeToRot = -1;
        }

        /// <summary>
        /// True when a just-placed creature has something over it (rock, platform, roof): the line from 25 m straight above
        /// down to it is blocked (JJ 2026-12-12: Cragstone's elite spawned underground). Public for AcxInvasions.
        /// </summary>
        public static bool UnderCover(Creature creature)
        {
            // never used: a sight test from the air rejected every spot on Preview (2026-12-12); SpotCovered replaces it
            return false;
#pragma warning disable CS0162

            if (creature.PhysicsObj == null || creature.Location == null)
                return true;
            var above = new Position(creature.Location);
            above.PositionZ += 25;
            return !creature.IsDirectVisible(above);
#pragma warning restore CS0162
        }

        /// <summary>
        /// True when a spawn spot lies under one of the landblock's static objects (rock, platform, wall, tree): the object's
        /// bounding sphere covers the spot across the ground and its top is above the spot (JJ 2026-12-12: elites spawned
        /// underground at Eastham and Cragstone, inside or beneath scenery standing on the terrain). Buildings are checked
        /// separately (has_building). Off with acx_spawn_cover_check.
        /// </summary>
        public static bool SpotCovered(Position pos)
        {
            if (!PropertyManager.GetBool("acx_spawn_cover_check").Item || pos == null)
                return false;
            var landblock = LScape.get_landblock(pos.LandblockId.Raw);
            if (landblock?.StaticObjects == null)
                return false;
            var p = pos.Pos;
            foreach (var obj in landblock.StaticObjects)
            {
                if (obj?.Position == null)
                    continue;
                var o = obj.Position.Frame.Origin;
                var r = obj.GetRadius();
                if (r < 0.5f)
                    continue;
                var dx = o.X - p.X;
                var dy = o.Y - p.Y;
                if (dx * dx + dy * dy > r * r)
                    continue;
                if (o.Z + obj.GetHeight() > p.Z + 1.5f)
                {
                    CoveredRejects++;
                    return true;
                }
            }
            CoveredPasses++;
            return false;
        }

        public static int CoveredRejects, CoveredPasses;   // shown by /acxinvasion (admin)

        private static Creature SpawnWarlord(Position spot)
        {
            if (WorldObjectFactory.CreateNewWorldObject(horde.Warlord.Wcid) is not Creature creature)
            {
                log.Warn($"AcxHordes: {town.Name}: warlord weenie {horde.Warlord.Wcid} is not a creature");
                return null;
            }

            creature.Location = new Position(spot);
            creature.SetPosition(PositionType.Home, new Position(creature.Location));
            StripScripts(creature);
            creature.Name = horde.Warlord.Name;   // a plain monster, not an elite (JJ 2026-12-12); his corpse still carries the Marks
            creature.AcxHordeMember = true;
            creature.AcxHordeWarlord = true;
            creature.AcxEliteMarkMultiplier = (int)Math.Max(1, PropertyManager.GetLong("acx_horde_marks_multiplier").Item);
            BoostWarlord(creature);
            creature.Attackable = true;
            creature.HomeRadius = town.Radius;

            Hold(creature.Location.LandblockId);
            if (creature.EnterWorld())
            {
                if (!UnderCover(creature))
                    return creature;
                log.Warn($"AcxHordes: {town.Name}: warlord spot {spot.ToLOCString()} is under cover, trying another");
            }

            creature.Destroy();
            return null;
        }

        private static Creature SpawnMember(Slot slot)
        {
            if (WorldObjectFactory.CreateNewWorldObject(slot.Wcid) is not Creature creature)
                return null;

            creature.Location = new Position(slot.Spot);
            creature.SetPosition(PositionType.Home, new Position(creature.Location));
            StripScripts(creature);
            creature.AcxHordeMember = true;
            creature.Attackable = true;
            creature.HomeRadius = town.Radius;   // the whole town: pulled monsters follow (JJ 2026-12-12: "increase the leash")

            Hold(creature.Location.LandblockId);
            if (creature.EnterWorld() && !UnderCover(creature))
                return creature;

            creature.Destroy();   // a spot under cover stays empty (its slot retries on the respawn timer)
            return null;
        }

        private static void Respawn(DateTime now)
        {
            foreach (var slot in slots)
            {
                if (slot.Creature != null && (slot.Creature.IsDestroyed || slot.Creature.CurrentLandblock == null) && slot.RespawnAt == null)
                {
                    slot.Creature = null;   // gone without dying (despawned): back after the usual wait
                    slot.RespawnAt = now.AddSeconds(RespawnSeconds);
                }
                if (slot.Creature == null && slot.RespawnAt != null && now >= slot.RespawnAt)
                {
                    slot.Creature = SpawnMember(slot);
                    slot.RespawnAt = slot.Creature == null ? now.AddSeconds(RespawnSeconds) : null;
                }
            }
        }

        /// <summary>
        /// Keeps each landblock the horde stands on loaded while nobody is there
        /// </summary>
        private static void Hold(LandblockId id)
        {
            var landblock = LandblockManager.GetLandblock(id, false);
            if (landblock == null || held.ContainsKey(landblock))
                return;
            held[landblock] = landblock.Permaload;
            landblock.Permaload = true;
        }

        /// <summary>
        /// Holds every landblock the town reaches (1.5x its radius) for the whole horde: a monster that walks out of the
        /// landblocks it spawned in must not be unloaded with an empty one (JJ 2026-12-12: Al-Jalima's warlord was removed
        /// at full health and the horde ended)
        /// </summary>
        private static void HoldTownArea(AcxInvasions.Town t)
        {
            var centre = t.Centre;
            var g = centre.ToGlobal();
            var reach = t.Radius * 1.5f;
            for (var x = g.X - reach; x <= g.X + reach + 191; x += 192)
                for (var y = g.Y - reach; y <= g.Y + reach + 191; y += 192)
                {
                    var pos = centre.FromGlobal(new Vector3(Math.Min(x, g.X + reach), Math.Min(y, g.Y + reach), g.Z));
                    Hold(pos.LandblockId);
                }
        }

        private static void Release()
        {
            foreach (var (landblock, was) in held)
                if (!was)
                    landblock.Permaload = false;
            held.Clear();
        }

        /// <summary>
        /// Removes every living horde monster (the warlord too, if he still stands)
        /// </summary>
        private static void Clear()
        {
            foreach (var slot in slots)
                if (slot.Creature != null && !slot.Creature.IsDestroyed && !slot.Creature.IsDead)
                    slot.Creature.FadeOutAndDestroy();
            slots.Clear();
            if (warlord != null && !warlord.IsDestroyed && !warlord.IsDead)
                warlord.FadeOutAndDestroy();
        }

        private static void Withdraw()
        {
            Clear();
            Broadcast($"The horde of {horde.Name} withdrew from {town.Name}.");
            End();
        }

        private static void End()
        {
            lastSeen.Clear();
            Release();
            warlord = null;
            horde = null;
            town = null;
            phase = Phase.Idle;
        }

        /// <summary>
        /// Called from Creature.OnDeath: a fallen horde monster comes back later; the warlord's death breaks the horde
        /// </summary>
        public static void OnCreatureDeath(Creature creature)
        {
            if (phase != Phase.Active || !creature.AcxHordeMember)
                return;

            try
            {
                if (creature == warlord)
                {
                    var killers = creature.DamageHistory.TotalDamage.Values
                        .Select(e => e.TryGetAttacker() as Player ?? (e.PetOwner != null ? e.TryGetPetOwner() : null))
                        .Where(p => p != null).Distinct().Take(6).Select(p => p.Name).ToList();
                    var names = killers.Count == 0 ? "" : $" by {string.Join(", ", killers.Take(5))}{(killers.Count > 5 ? " and others" : "")}";
                    Broadcast($"{town.Name} is free: {horde.Warlord.Name} was slain{names}, and the horde breaks.");
                    warlord = null;   // still dying here (IsDead isn't set yet): Clear() must leave him for his corpse
                    Clear();
                    End();
                    return;
                }

                var slot = slots.FirstOrDefault(s => s.Creature == creature);
                if (slot != null)
                {
                    slot.Creature = null;
                    slot.RespawnAt = DateTime.UtcNow.AddSeconds(RespawnSeconds);
                }
            }
            catch (Exception e)
            {
                log.Error($"AcxHordes.OnCreatureDeath: {e}");
            }
        }

        private static string Article(string name) => "AEIOUaeiou".IndexOf(name[0]) >= 0 ? "an" : "a";

        /// <summary>
        /// A horde monster that rolled a spell stops to cast once in range, and casting needs a clear line to the target; in a
        /// packed horde other bodies block it, so it stood frozen in its fight stance (JJ 2026-12-12: "standers", only in the
        /// hordes whose monsters cast). One that hasn't moved or attacked for a heartbeat (~5 s) while out of melee reach drops
        /// the spell and closes in for melee.
        /// </summary>
        private static void UnstickCaster(Creature creature)
        {
            var key = creature.Guid.Full;
            var here = creature.Location.ToGlobal();
            var moved = !lastSeen.TryGetValue(key, out var before) || Vector3.Distance(before, here) > 0.5f;
            lastSeen[key] = here;

            if (moved || creature.AttackTarget == null || creature.IsDead)
                return;
            if (Timers.RunningTime - creature.PrevAttackTime < 5)
                return;
            if (creature.AttackTarget.Location == null || creature.Location.DistanceTo(creature.AttackTarget.Location) <= 3)
                return;

            creature.CurrentAttack = CombatType.Melee;
            creature.MaxRange = creature.GetMaxRange();
            creature.IsTurning = false;
            creature.IsMoving = false;
            stuckFixes++;
        }

        private static int stuckFixes;

        public static bool IsWarlord(Creature creature) => phase == Phase.Active && creature == warlord;

        /// <summary>
        /// From the creature heartbeat: an idle horde monster wakes for any player within acx_invasion_awareness metres, even
        /// one standing still, like an elite invader (monsters otherwise notice players only as those move; JJ 2026-12-12:
        /// "they aren't attacking they are just standing there")
        /// </summary>
        private static readonly Dictionary<uint, Vector3> lastSeen = new();

        public static void OnMemberHeartbeat(Creature creature)
        {
            if (creature.PhysicsObj == null || creature.Location == null)
                return;

            if (creature.IsAwake)
            {
                UnstickCaster(creature);
                return;
            }

            var range = PropertyManager.GetDouble("acx_invasion_awareness").Item;
            var target = creature.PhysicsObj.ObjMaint.GetKnownPlayersValuesAsPlayer()
                .Where(p => p.Attackable && !p.Teleporting && !p.IsDead && !p.IsAcxGhost && p.Location != null && creature.Location.DistanceTo(p.Location) <= range)
                .OrderBy(p => creature.Location.DistanceTo(p.Location))
                .FirstOrDefault();
            target?.AlertMonster(creature);
        }

        public static string Status(bool admin)
        {
            switch (phase)
            {
                case Phase.Warning:
                    return $"A horde of {horde.Name} is massing outside {town.Name}. It attacks in {Minutes(phaseEnds)}.";
                case Phase.Active:
                    var alive = slots.Count(s => s.Creature != null && !s.Creature.IsDead);
                    var health = warlord.Health.MaxValue > 0 ? 100.0 * warlord.Health.Current / warlord.Health.MaxValue : 0;
                    var text = $"A horde of {horde.Name} holds {town.Name}, led by {Article(horde.Warlord.Name)} {horde.Warlord.Name} at {health:0}% health{(admin ? $" ({warlord.Location.GetMapCoordStr()})" : "")}. It withdraws in {Minutes(phaseEnds)}.";
                    if (admin)
                        text += $" {alive}/{slots.Count} horde monsters standing; warlord {warlord.Name}, level {warlord.Level}, health {warlord.Health.Current:N0}/{warlord.Health.MaxValue:N0}.";
                    return text;
                default:
                    return null;
            }
        }

        private static string Minutes(DateTime when)
        {
            var minutes = Math.Max(0, (int)Math.Ceiling((when - DateTime.UtcNow).TotalMinutes));
            return $"{minutes} minute{(minutes == 1 ? "" : "s")}";
        }

        /// <summary>
        /// /acxinvasion horde [town] [horde name] [warning minutes]
        /// </summary>
        public static string AdminStart(string townName, string hordeName, long? warningMinutes)
        {
            if (phase != Phase.Idle)
                return $"A horde is already under way. {Status(true)}";

            var candidates = Candidates(AcxInvasions.ActiveTownName);
            AcxInvasions.Town t;
            if (string.IsNullOrEmpty(townName))
            {
                if (candidates.Count == 0)
                    return "No towns have hordes.";
                t = candidates[ThreadSafeRandom.Next(0, candidates.Count - 1)];
            }
            else
            {
                t = candidates.FirstOrDefault(c => c.Name.Equals(townName, StringComparison.OrdinalIgnoreCase))
                    ?? candidates.FirstOrDefault(c => c.Name.StartsWith(townName, StringComparison.OrdinalIgnoreCase));
                if (t == null)
                    return $"No horde town called {townName}. /acxinvasion hordes lists them.";
            }

            if (!Warn(t, warningMinutes ?? PropertyManager.GetLong("acx_invasion_warning_minutes").Item, hordeName))
                return $"{t.Name} has no open ground for a horde. Nothing was announced.";
            if (phase == Phase.Warning && phaseEnds <= DateTime.UtcNow)
                Attack();
            return Status(true) ?? "The horde could not start.";
        }

        public static string AdminStop()
        {
            switch (phase)
            {
                case Phase.Warning:
                    Broadcast($"The horde of {horde.Name} turned back before reaching {town.Name}.");
                    End();
                    return "Horde called off.";
                case Phase.Active:
                    Withdraw();
                    return "Horde removed.";
                default:
                    return "No horde is under way.";
            }
        }

        /// <summary>
        /// /acxinvasion horde debug: each standing horde monster's state, for finding why they don't fight
        /// </summary>
        public static string AdminDebug()
        {
            if (phase != Phase.Active)
                return "No horde is under way.";
            var sb = new StringBuilder($"Unstuck so far: {stuckFixes}\n");
            var list = new List<Creature> { warlord };
            list.AddRange(slots.Where(s => s.Creature != null && !s.Creature.IsDead).Select(s => s.Creature));
            foreach (var c in list.Where(c => c != null).Take(12))
            {
                var players = c.PhysicsObj?.ObjMaint.GetKnownPlayersValuesAsPlayer().ToList() ?? new List<Player>();
                var nearest = players.Where(p => p.Location != null).OrderBy(p => c.Location.DistanceTo(p.Location)).FirstOrDefault();
                var visibleTargets = c.PhysicsObj?.ObjMaint.GetVisibleTargetsValuesOfTypeCreature().Count ?? -1;
                sb.Append($"{c.Name}: state {c.MonsterState}, awake {c.IsAwake}, attack {c.CurrentAttack?.ToString() ?? "-"}, moving {c.IsMoving}, target {c.AttackTarget?.Name ?? "-"}, attackable {c.Attackable}, tolerance {c.Tolerance}, "
                    + $"physics {(c.PhysicsObj != null)}, landblock {c.CurrentLandblock?.Id.Landblock:X4}, known players {players.Count}, visible targets {visibleTargets}, "
                    + $"nearest {(nearest != null ? $"{nearest.Name} {c.Location.DistanceTo(nearest.Location):0} m" : "-")}, awareness {c.VisualAwarenessRange:0}\n");
            }
            return sb.ToString().TrimEnd();
        }

        public static string AdminKill()
        {
            if (phase != Phase.Active || warlord == null)
                return "No warlord to kill.";
            warlord.Smite(warlord);
            return "Warlord slain.";
        }

        public static string List()
        {
            var sb = new StringBuilder($"{Towns.Count} horde towns:\n");
            foreach (var t in Towns.OrderBy(t => t.Tier).ThenBy(t => t.Town))
                sb.Append($"T{t.Tier} {t.Town}: {string.Join("; ", t.Hordes.Select(h => $"{h.Name} ({h.Warlord.Name})"))}\n");
            return sb.ToString().TrimEnd();
        }
    }
}
