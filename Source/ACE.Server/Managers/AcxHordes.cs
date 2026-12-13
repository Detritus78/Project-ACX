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
            creature.Health.StartingValue = (uint)Math.Round(creature.Health.StartingValue + creature.Health.MaxValue * 1.0);   // health x2
            creature.Health.Current = creature.Health.MaxValue;
            foreach (var skill in creature.Skills.Values)
                skill.InitLevel = (uint)Math.Round(skill.InitLevel * 1.2);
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
            var when = minutes <= 0 ? "It attacks now." : $"You have {minutes} minute{(minutes == 1 ? "" : "s")} to prepare.";
            Broadcast($"Scouts report a horde of {horde.Name} massing outside {t.Name}. {when}");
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
            spots.Remove(warlordSpot);

            warlord = SpawnWarlord(warlordSpot);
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
            Broadcast($"A horde of {horde.Name} overruns {town.Name}, led by {horde.Warlord.Name}! Kill the warlord to break it. {warlord.Location.GetMapCoordStr()}");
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
        /// The horde's ground, a battle line (JJ 2026-12-12: "<horde 30> <horde 19 + boss> <horde 30>", "think like a military
        /// strike on a town"): a command post of the warlord and his honour guard of acx_horde_centre_size packed within
        /// acx_horde_guard_spread metres, and two wings of acx_horde_flank_size acx_horde_flank_distance metres out on either
        /// side, the line facing the nearest portal or lifestone (other angles if there's no room). The centre is the town's, or the nearest open place in town (the inner 40% of its radius,
        /// then 60%), wanting the full portal clearance first, then less (Tufa: buildings on every ground square at its centre;
        /// Samsur: a pack formed outside town). Returns every spot; the warlord takes the one nearest clusterCentre.
        /// </summary>
        private static List<Position> PlanSpots(AcxInvasions.Town t, out Vector3 clusterCentre, out int guardCount)
        {
            var centreGlobal = t.Centre.ToGlobal();
            var arrivals = ArrivalPoints(t);
            var centreCount = (int)Math.Max(1, PropertyManager.GetLong("acx_horde_centre_size").Item) + 1;   // + the warlord
            var flankCount = (int)Math.Max(0, PropertyManager.GetLong("acx_horde_flank_size").Item);
            var flankDistance = (float)Math.Max(10, PropertyManager.GetLong("acx_horde_flank_distance").Item);
            var spread = (float)Math.Max(5, PropertyManager.GetLong("acx_horde_spread").Item);
            var centreSpread = flankCount > 0 ? (float)Math.Max(5, PropertyManager.GetLong("acx_horde_guard_spread").Item) : spread;
            guardCount = 0;

            List<Vector3> Candidates(float reach)
            {
                var list = new List<Vector3> { centreGlobal };
                for (var ring = 10f; ring <= reach; ring += 10f)
                    for (var a = 0; a < 12; a++)
                    {
                        var angle = a * MathF.PI / 6;
                        list.Add(centreGlobal + new Vector3(MathF.Cos(angle) * ring, MathF.Sin(angle) * ring, 0));
                    }
                return list;
            }

            var best = new List<Position>();
            clusterCentre = centreGlobal;
            foreach (var (share, reach) in new[] { (1f, 0.4f), (0.5f, 0.4f), (0f, 0.4f), (0f, 0.6f) })
            {
                var clearance = Clearance * share;
                foreach (var c in Candidates(t.Radius * reach))
                {
                    var centrePack = FindSpots(t, c, arrivals, centreCount, clearance, centreSpread);
                    if (centrePack.Count < centreCount * 3 / 4)
                        continue;
                    if (centrePack.Count > best.Count)
                    {
                        best = centrePack;
                        clusterCentre = c;
                        guardCount = centrePack.Count;
                    }
                    if (flankCount == 0)
                        return centrePack;

                    // the line of battle faces the nearest arrival point: wings at right angles to it first, then other angles
                    var facing = 0f;
                    if (arrivals.Count > 0)
                    {
                        var near = arrivals.OrderBy(a => Vector2.DistanceSquared(a, new Vector2(c.X, c.Y))).First();
                        facing = MathF.Atan2(near.Y - c.Y, near.X - c.X) + MathF.PI / 2;
                    }
                    for (var a = 0; a < 6; a++)
                    {
                        var angle = facing + a * MathF.PI / 6;
                        var axis = new Vector3(MathF.Cos(angle), MathF.Sin(angle), 0) * flankDistance;
                        var left = FindSpots(t, c - axis, arrivals, flankCount, clearance, spread);
                        var right = FindSpots(t, c + axis, arrivals, flankCount, clearance, spread);
                        var all = centrePack.Concat(left).Concat(right).ToList();
                        if (all.Count > best.Count)
                        {
                            best = all;
                            clusterCentre = c;
                            guardCount = centrePack.Count;
                        }
                        if (left.Count >= flankCount * 3 / 4 && right.Count >= flankCount * 3 / 4)
                        {
                            guardCount = centrePack.Count;
                            return all;
                        }
                    }
                }
            }
            return best;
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
                if (!pos.IsWalkable())
                    continue;
                if (LScape.get_landcell(pos.Cell) is not SortCell cell || cell.has_building() || cell.WaterType == LandDefs.WaterType.EntirelyWater)
                    continue;
                pos.Rotation = Quaternion.CreateFromAxisAngle(Vector3.UnitZ, (float)ThreadSafeRandom.Next(0.0f, 2 * MathF.PI));
                spots.Add(pos);
                spotsGlobal.Add(new Vector2(global.X, global.Y));
            }
            return spots;
        }

        private static Creature SpawnWarlord(Position spot)
        {
            if (WorldObjectFactory.CreateNewWorldObject(horde.Warlord.Wcid) is not Creature creature)
            {
                log.Warn($"AcxHordes: {town.Name}: warlord weenie {horde.Warlord.Wcid} is not a creature");
                return null;
            }

            creature.Location = new Position(spot);
            creature.SetPosition(PositionType.Home, new Position(creature.Location));
            creature.Name = horde.Warlord.Name;   // a plain monster, not an elite (JJ 2026-12-12); his corpse still carries the Marks
            creature.AcxHordeMember = true;
            creature.AcxHordeWarlord = true;
            creature.AcxEliteMarkMultiplier = (int)Math.Max(1, PropertyManager.GetLong("acx_horde_marks_multiplier").Item);
            BoostWarlord(creature);
            creature.Attackable = true;
            creature.HomeRadius = town.Radius;

            Hold(creature.Location.LandblockId);
            if (creature.EnterWorld())
                return creature;

            creature.Destroy();
            return null;
        }

        private static Creature SpawnMember(Slot slot)
        {
            if (WorldObjectFactory.CreateNewWorldObject(slot.Wcid) is not Creature creature)
                return null;

            creature.Location = new Position(slot.Spot);
            creature.SetPosition(PositionType.Home, new Position(creature.Location));
            creature.AcxHordeMember = true;
            creature.Attackable = true;
            creature.HomeRadius = town.Radius;   // the whole town: pulled monsters follow (JJ 2026-12-12: "increase the leash")

            Hold(creature.Location.LandblockId);
            if (creature.EnterWorld())
                return creature;

            creature.Destroy();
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

        public static bool IsWarlord(Creature creature) => phase == Phase.Active && creature == warlord;

        /// <summary>
        /// From the creature heartbeat: an idle horde monster wakes for any player within acx_invasion_awareness metres, even
        /// one standing still, like an elite invader (monsters otherwise notice players only as those move; JJ 2026-12-12:
        /// "they aren't attacking they are just standing there")
        /// </summary>
        public static void OnMemberHeartbeat(Creature creature)
        {
            if (creature.IsAwake || creature.PhysicsObj == null || creature.Location == null)
                return;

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
                    var text = $"A horde of {horde.Name} holds {town.Name}. {horde.Warlord.Name} leads it from {warlord.Location.GetMapCoordStr()}, {health:0}% health. It withdraws in {Minutes(phaseEnds)}.";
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
            var sb = new StringBuilder();
            var list = new List<Creature> { warlord };
            list.AddRange(slots.Where(s => s.Creature != null && !s.Creature.IsDead).Select(s => s.Creature));
            foreach (var c in list.Where(c => c != null).Take(12))
            {
                var players = c.PhysicsObj?.ObjMaint.GetKnownPlayersValuesAsPlayer().ToList() ?? new List<Player>();
                var nearest = players.Where(p => p.Location != null).OrderBy(p => c.Location.DistanceTo(p.Location)).FirstOrDefault();
                var visibleTargets = c.PhysicsObj?.ObjMaint.GetVisibleTargetsValuesOfTypeCreature().Count ?? -1;
                sb.Append($"{c.Name}: state {c.MonsterState}, awake {c.IsAwake}, target {c.AttackTarget?.Name ?? "-"}, attackable {c.Attackable}, tolerance {c.Tolerance}, "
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
