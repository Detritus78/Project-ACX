using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Numerics;
using System.Text.Json;

using log4net;

using ACE.Common;
using ACE.Entity;
using ACE.Entity.Enum;
using ACE.Entity.Enum.Properties;
using ACE.Server.Entity;
using ACE.Server.Factories;
using ACE.Server.Network.GameEvent.Events;
using ACE.Server.Network.GameMessages.Messages;
using ACE.Server.WorldObjects;

namespace ACE.Server.Managers
{
    /// <summary>
    /// Project ACX: exploration contracts, redone (JJ 2026-11-12). Each character has 3 contract slots; talking to any Town
    /// Crier fills every free one (no command needed; with none free, the crier insults you). A finished or dropped
    /// contract's slot rests 20 hours before it takes a new one, each slot on its own timer (JJ 2026-11-14, replacing
    /// "3 a day", which allowed 3 before the midnight-UTC reset and 3 more after); a contract that runs out frees its slot. Each sends you to a
    /// dungeon matched to your level (its usual monsters from 10 below to 5 above you), favouring dungeons you haven't
    /// explored, to reach its exploration marker or kill some of one monster that lives there. Each comes with a Contract
    /// Portal Gem to its entrance, kept until the contract ends, so far dungeons (and dying in them) cost no travel;
    /// finishing pays on the spot (experience, pyreals and a full bag of salvage, scaled to the dungeon).
    /// A contract and its gem run out 24 hours after they're handed out.
    /// /contract lists yours; /contract drop gives one up; /sc [number] shares one with your fellowship, the top one by default (see Share).
    /// Escorts (2026-12-10): a fellow above the sharer's level range can't take a copy, so /sc offers them an escort instead:
    /// the gem to get there, no slot used and no reward of their own, and acx_escort_marks ACX Marks when the sharer finishes
    /// while they're in the dungeon together (acx_escort_daily of those in 20 hours). An escort ends with its 24 hours.
    /// The dungeons come from Content/exploration/markers.json.
    /// Leads (JJ 2026-12-12, with a player's backing: "contracts only in dungeons you haven't been"): contracts go to
    /// unexplored dungeons first (explored ones only when too few are left in range), and once a character's three slots are
    /// taken or resting, a Town Crier gives one lead at a time: a gem to a dungeon they haven't explored, down to 40 levels
    /// under them, to reach its marker. A lead pays nothing itself; the marker's own one-time reward is the pay, so leads can't
    /// be farmed and can't level anyone fast. A lead uses no slot, has no rest, and dropping one is free.
    /// </summary>
    public static class AcxContracts
    {
        private static readonly ILog log = LogManager.GetLogger(System.Reflection.MethodBase.GetCurrentMethod().DeclaringType);

        public class Monster
        {
            public uint Wcid { get; set; }
            public string Name { get; set; }
            public int Count { get; set; }
            public int Lockpick { get; set; }   // Lockpick its spawns need from the gem drop (locks.json; 0 = none)
        }

        public class Entrance
        {
            public uint Cell { get; set; }
            public float X { get; set; }
            public float Y { get; set; }
            public float Z { get; set; }
        }

        public class Dungeon
        {
            public string Landblock { get; set; }
            public string Name { get; set; }
            public int Level { get; set; }
            public int Distance { get; set; }
            public Entrance Entrance { get; set; }
            public List<Monster> Monsters { get; set; } = new();
            public int Lockpick { get; set; }   // Lockpick its marker needs from the gem drop (0 = none)
            public bool NoExplore { get; set; }   // its marker is behind a quest key: no exploration contracts or leads

            /// <summary>The Lockpick a contract here needs: its kill target's, or the marker's</summary>
            public int LockpickFor(uint targetWcid) => targetWcid != 0 ? Monsters.FirstOrDefault(m => m.Wcid == targetWcid)?.Lockpick ?? 0 : Lockpick;
        }

        public class Contract
        {
            public string Id { get; set; }
            public string Landblock { get; set; }
            public string Name { get; set; }
            public int Level { get; set; }
            public int Distance { get; set; }
            public uint TargetWcid { get; set; }
            public string TargetName { get; set; }
            public int Needed { get; set; }
            public int Progress { get; set; }
            public double Received { get; set; }
            public bool Started { get; set; }   // used its gem or walked into its dungeon
            public uint EscortOf { get; set; }   // an escort: the character whose contract this is
            public string EscortFor { get; set; }   // and their name
            public int Lockpick { get; set; }   // Lockpick it needs (JJ 2026-12-24: shown on the contract; free swap without the skill)

            public bool IsKill => TargetWcid != 0;
            // a shared contract may replace one with no kills yet, even if its gem was used or its dungeon entered (JJ
            // 2026-11-18, after a buddy couldn't take a share: both had only started contracts with 0 kills left)
            public bool Untouched => Progress == 0;
            public string Task => IsKill ? $"kill {Needed} {TargetName} in {Name}" : $"reach the exploration marker deep in {Name}";
        }

        private class State
        {
            public List<Contract> Active { get; set; } = new();
            public List<double> Cooldowns { get; set; } = new();   // when each resting slot takes a contract again
            public List<Contract> Escorts { get; set; } = new();   // other characters' contracts this one is escorting (no slot)
            public List<double> EscortPaid { get; set; } = new();   // when escort Marks were paid, for acx_escort_daily
            public Contract Lead { get; set; }   // a lead to an unexplored dungeon's marker: no slot, no pay of its own
        }

        private const int Slots = 3;
        private const double SlotCooldown = 72000;   // 20 hours, like ACX's daily quests (JJ 2026-11-14)
        private const double Lifetime = 86400;   // a contract and its gem last 24 hours from receipt (JJ), like Legendary Keys
        internal const uint GemWcid = 900550;

        /// <summary>
        /// Salvage bags a contract can pay out (the retail "Salvaged ..." materials)
        /// </summary>
        public static uint RandomSalvageWcid() => SalvageWcids[ThreadSafeRandom.Next(0, SalvageWcids.Length - 1)];

        private static readonly uint[] SalvageWcids =
        {
            21034, 20980, 21035, 21036, 21037, 20981, 21038, 21039, 21040, 21041, 21042, 20982, 21043, 20983, 21044, 21045, 21046, 21047,
            21048, 21049, 20984, 20985, 21050, 21051, 21052, 21053, 21054, 20986, 21055, 21056, 21057, 21058, 21059, 20987, 20988, 21060,
            21061, 21062, 20989, 21064, 21065, 21066, 20990, 21067, 21068, 21069, 21070, 20991, 21071, 21072, 21073, 21074, 21075, 21076,
            21077, 21078, 20993, 21079, 21080, 21081, 21082, 21083, 20994, 21084, 21085, 21086, 20995, 21087, 21088, 21089,
        };

        private static List<Dungeon> dungeons;

        /// <summary>
        /// Every contract dungeon, in markers.json's order (AcxEntranceTest walks them)
        /// </summary>
        public static IReadOnlyList<Dungeon> AllDungeons => Dungeons;

        private static List<Dungeon> Dungeons
        {
            get
            {
                if (dungeons != null)
                    return dungeons;
                var path = Path.Combine(PropertyManager.GetString("content_folder").Item, "exploration", "markers.json");
                try
                {
                    dungeons = JsonSerializer.Deserialize<List<Dungeon>>(File.ReadAllText(path), new JsonSerializerOptions { PropertyNameCaseInsensitive = true })
                        .Where(d => d.Entrance != null).ToList();
                }
                catch (Exception e)
                {
                    log.Error($"AcxContracts: couldn't read {path}: {e.Message}");
                    dungeons = new();
                }
                return dungeons;
            }
        }

        private static State Load(Player player)
        {
            State state = null;
            var json = player.GetProperty(PropertyString.AcxContracts);
            if (json != null)
            {
                try { state = JsonSerializer.Deserialize<State>(json); }
                catch (Exception e) { log.Warn($"AcxContracts: {player.Name}'s contracts couldn't be read: {e.Message}"); }
            }
            state ??= new State();

            // contracts end 24 hours after they were handed out, along with their gems
            var now = Time.GetUnixTime();
            foreach (var c in state.Active.Where(c => c.Received == 0))
                c.Received = now;
            var expired = state.Active.Where(c => now - c.Received >= Lifetime).ToList();
            foreach (var c in expired)
            {
                state.Active.Remove(c);   // its slot is free at once: it already sat 24 hours
                RemoveGem(player, c);
                player.Session.Network.EnqueueSend(new GameMessageSystemChat($"Your contract has run out: {c.Task}.", ChatMessageType.Broadcast));
            }
            var leadOver = state.Lead != null && now - state.Lead.Received >= Lifetime;
            if (leadOver)
            {
                RemoveGem(player, state.Lead);
                state.Lead = null;
            }
            var escortsOver = state.Escorts.Where(c => now - c.Received >= Lifetime).ToList();
            foreach (var c in escortsOver)
            {
                state.Escorts.Remove(c);
                RemoveGem(player, c);
            }

            // a kill contract for a monster its dungeon no longer lists (2026-11-18: event-only spawns such as Carrion
            // Shrethlets, which never appear while their event is off) asks for one the dungeon does spawn, or becomes an
            // exploration contract when it lists none
            var retargeted = false;
            foreach (var c in state.Active.Where(c => c.IsKill))
            {
                var dungeon = Dungeons.FirstOrDefault(d => d.Landblock == c.Landblock);
                if (dungeon == null || dungeon.Monsters.Any(m => m.Wcid == c.TargetWcid))
                    continue;
                var was = c.Task;
                var m = dungeon.Monsters.FirstOrDefault();
                c.TargetWcid = m?.Wcid ?? 0;
                c.TargetName = m?.Name;
                c.Needed = m != null ? Math.Clamp(m.Count, 5, 10) : 0;
                c.Progress = 0;
                retargeted = true;
                player.Session.Network.EnqueueSend(new GameMessageSystemChat($"Your contract changed: {was} is now {c.Task}.", ChatMessageType.Broadcast));
            }

            // an exploration contract whose marker is now known to be behind a quest key (locks.json, 2026-12-24) can't be
            // done: withdrawn, its slot free at once
            var withdrawn = state.Active.Where(c => !c.IsKill && Dungeons.FirstOrDefault(d => d.Landblock == c.Landblock)?.NoExplore == true).ToList();
            foreach (var c in withdrawn)
            {
                state.Active.Remove(c);
                RemoveGem(player, c);
                retargeted = true;
                player.Session.Network.EnqueueSend(new GameMessageSystemChat($"Your contract was withdrawn (its way needs a quest key): {c.Task}. Talk to a Town Crier for another.", ChatMessageType.Broadcast));
            }

            // the Lockpick each one needs, from the current data (contracts from before 2026-12-24 have none recorded)
            foreach (var c in state.Active.Concat(state.Escorts).Append(state.Lead).Where(c => c != null))
            {
                var need = Dungeons.FirstOrDefault(d => d.Landblock == c.Landblock)?.LockpickFor(c.TargetWcid) ?? c.Lockpick;
                if (need != c.Lockpick) { c.Lockpick = need; retargeted = true; }
            }

            if (state.Cooldowns.RemoveAll(t => t <= now) > 0 || expired.Count > 0 || retargeted || escortsOver.Count > 0 || leadOver)
                Save(player, state);
            return state;
        }

        private static int FreeSlots(State state) => Math.Max(0, Slots - state.Active.Count - state.Cooldowns.Count);

        private static void RestSlot(State state) => state.Cooldowns.Add(Time.GetUnixTime() + SlotCooldown);

        private static string Until(double unixTime)
        {
            var left = TimeSpan.FromSeconds(Math.Max(60, unixTime - Time.GetUnixTime()));
            return $"{(int)left.TotalHours}h {left.Minutes}m";
        }

        private static void Save(Player player, State state) => player.SetProperty(PropertyString.AcxContracts, JsonSerializer.Serialize(state));

        private static bool HasExplored(Player player, Dungeon d) => player.QuestManager.HasQuest($"AcxDungeonMarker_{d.Landblock}");

        /// <summary>
        /// New contracts: dungeons matched to the player's level, unexplored ones first (JJ 2026-12-12; until then unexplored
        /// were only three times as likely); explored ones fill in when too few unexplored are in range
        /// </summary>
        private static List<Contract> MakeContracts(Player player, State state, int count, bool noLockpick = false)
        {
            var level = player.Level ?? 1;
            var busy = state.Active.Select(c => c.Landblock).ToHashSet();
            if (state.Lead != null)
                busy.Add(state.Lead.Landblock);
            // a goal it can offer: its marker (not behind a quest key) or a kill target; noLockpick (a swap for a character
            // without the skill): only goals no lock stands in front of
            bool MarkerOk(Dungeon d) => !d.NoExplore && (!noLockpick || d.Lockpick == 0);
            List<Monster> Targets(Dungeon d) => d.Monsters.Where(m => !noLockpick || m.Lockpick == 0).ToList();
            var pool = Dungeons.Where(d => !busy.Contains(d.Landblock) && (MarkerOk(d) || Targets(d).Count > 0)).ToList();

            // Project ACX: down to 20 levels under the player, so contracts keep sending people to dungeons they haven't
            // explored (JJ 2026-11-16: "lets open that up to some to places that are 10 or 20 levels below.. So they can
            // keep exploring"; was 10 under)
            var matched = pool.Where(d => d.Level >= level - 20 && d.Level <= level + 5).ToList();
            if (matched.Count < count)
                matched = pool.Where(d => d.Level >= level - 30 && d.Level <= level + 10).ToList();
            if (matched.Count < count)
                matched = pool.OrderBy(d => Math.Abs(d.Level - level)).Take(10).ToList();

            var offers = new List<Contract>();
            while (offers.Count < count && matched.Count > 0)
            {
                var unexplored = matched.Where(d => !HasExplored(player, d)).ToList();
                var from = unexplored.Count > 0 ? unexplored : matched;
                var d = from[ThreadSafeRandom.Next(0, from.Count - 1)];
                var i = matched.IndexOf(d);
                matched.RemoveAt(i);

                var contract = new Contract { Id = Guid.NewGuid().ToString("N")[..8], Landblock = d.Landblock, Name = d.Name, Level = d.Level, Distance = d.Distance };
                var targets = Targets(d);
                if (targets.Count > 0 && (!MarkerOk(d) || ThreadSafeRandom.Next(0, 1) == 1))
                {
                    var m = targets[ThreadSafeRandom.Next(0, targets.Count - 1)];
                    contract.TargetWcid = m.Wcid;
                    contract.TargetName = m.Name;
                    contract.Needed = Math.Clamp(m.Count, 5, 10);
                }
                contract.Lockpick = d.LockpickFor(contract.TargetWcid);
                offers.Add(contract);
            }
            return offers;
        }

        /// <summary>
        /// A lead: the reachable marker of a dungeon the player hasn't explored, from 40 levels under them to 5 over, nearest
        /// their level first among a random few; null when they've explored every one in range
        /// </summary>
        private static Contract MakeLead(Player player, State state)
        {
            var level = player.Level ?? 1;
            var busy = state.Active.Select(c => c.Landblock).ToHashSet();
            var open = Dungeons.Where(d => !busy.Contains(d.Landblock) && !d.NoExplore && d.Level >= level - 40 && d.Level <= level + 5 && !HasExplored(player, d)).ToList();
            if (open.Count == 0)
                return null;
            var d = open[ThreadSafeRandom.Next(0, open.Count - 1)];
            return new Contract { Id = Guid.NewGuid().ToString("N")[..8], Landblock = d.Landblock, Name = d.Name, Level = d.Level, Distance = d.Distance, Lockpick = d.Lockpick };
        }

        public static string List(Player player)
        {
            var state = Load(player);
            var lines = new List<string>();
            if (state.Active.Count == 0)
                lines.Add("You don't hold any contracts.");
            else
            {
                lines.Add("Your contracts:");
                for (var i = 0; i < state.Active.Count; i++)
                    lines.Add($"  {i + 1}. {Describe(state.Active[i])}{(state.Active[i].IsKill ? $": {state.Active[i].Progress}/{state.Active[i].Needed}" : "")}");
            }
            if (state.Lead != null)
                lines.Add($"  {state.Active.Count + 1}. Lead: {Describe(state.Lead)}");
            foreach (var e in state.Escorts)
                lines.Add($"  Escorting {e.EscortFor}: {Describe(e)}");
            foreach (var ready in state.Cooldowns.OrderBy(t => t))
                lines.Add($"  Resting slot: takes a new contract in {Until(ready)}.");
            var free = FreeSlots(state);
            if (free > 0)
                lines.Add($"{free} free slot{(free == 1 ? "" : "s")}: talk to a Town Crier.");
            return string.Join("\n", lines);
        }

        /// <summary>
        /// What a Town Crier says when he has nothing left for you (JJ: "he randomly insults you")
        /// </summary>
        private static readonly string[] Insults =
        {
            "You again? Even the drudges have more ambition. Come back tomorrow.",
            "I've no more work for you today. Go and bother a mosswart.",
            "I've met olthoi with better manners. No more work today.",
            "If I had a pyreal for every time you asked, I'd have retired to Arwic by now.",
            "Asheron himself couldn't find more work for the likes of you today.",
            "Go and stand by your lifestone a while. I hear you know the way.",
            "The only contract left today is on your head, and I'm not saying who took it.",
            "Shouldn't you be off dying in a dungeon somewhere?",
            "I'm a Town Crier, not a fountain. Tomorrow.",
            "Even a gromnie knows when to stop asking.",
            "You smell like a banderling's armpit. Come back tomorrow, preferably washed.",
            "Move along, you're blocking my view of the portal.",
            "Out of contracts, and out of patience. Shoo.",
        };

        /// <summary>
        /// Called from Creature.ActOnUse when a player talks to a Town Crier: fills every free contract slot
        /// </summary>
        public static void OnCrierUse(Creature crier, Player player)
        {
            var state = Load(player);

            var free = FreeSlots(state);
            if (free == 0)
            {
                // no slot to fill: a lead to a dungeon they haven't explored, one at a time
                if (state.Lead != null)
                {
                    Tell(crier, player, state.Active.Count >= Slots ? $"You've still got {Slots} contracts and a lead. Finish something before you come begging for more." : Insults[ThreadSafeRandom.Next(0, Insults.Length - 1)]);
                    if (state.Active.Count < Slots)
                        player.SendMessage(NoFreeSlot(state));
                    return;
                }
                var lead = MakeLead(player, state);
                if (lead == null)
                {
                    Tell(crier, player, state.Active.Count >= Slots ? $"You've still got {Slots} contracts. Finish one before you come begging for more." : Insults[ThreadSafeRandom.Next(0, Insults.Length - 1)]);
                    if (state.Active.Count < Slots)
                        player.SendMessage(NoFreeSlot(state));
                    return;
                }
                var leadError = GiveGem(player, lead);
                if (leadError != null)
                {
                    player.Session.Network.EnqueueSend(new GameMessageSystemChat($"{leadError} Then talk to the Town Crier again.", ChatMessageType.Broadcast));
                    return;
                }
                lead.Received = Time.GetUnixTime();
                state.Lead = lead;
                Save(player, state);
                Tell(crier, player, "No paid work for you, but I hear there's a place you've never seen. Go and have a look.");
                player.Session.Network.EnqueueSend(new GameMessageSystemChat($"Lead taken, for the next 24 hours: {Describe(lead)}. It pays nothing itself; the marker pays as usual.", ChatMessageType.Broadcast));
                return;
            }

            var given = new List<Contract>();
            foreach (var contract in MakeContracts(player, state, free))
            {
                var error = GiveGem(player, contract);
                if (error != null)
                {
                    player.Session.Network.EnqueueSend(new GameMessageSystemChat($"{error} Then talk to the Town Crier again.", ChatMessageType.Broadcast));
                    break;
                }
                contract.Received = Time.GetUnixTime();
                state.Active.Add(contract);
                given.Add(contract);
            }
            Save(player, state);

            if (given.Count == 0)
                return;

            Tell(crier, player, given.Count == 1 ? "Here's a job for you. Mind you don't die." : $"Here's {given.Count} jobs for you. Mind you don't die.");
            var lines = new List<string> { "Contracts taken, for the next 24 hours (each Contract Portal Gem takes you to its dungeon's entrance):" };
            lines.AddRange(given.Select(c => $"  {Describe(c)}"));
            player.Session.Network.EnqueueSend(new GameMessageSystemChat(string.Join("\n", lines), ChatMessageType.Broadcast));
        }

        /// <summary>
        /// Puts a contract's portal gem in the player's pack; returns why it couldn't, or null
        /// </summary>
        private static string GiveGem(Player player, Contract contract)
        {
            var gem = WorldObjectFactory.CreateNewWorldObject(GemWcid);
            if (gem == null)
            {
                log.Error("AcxContracts: the contract gems are missing (no weenie 900550)");
                return "The contract gems are missing; tell an admin.";
            }
            gem.SetProperty(PropertyString.AcxContractId, contract.Id);
            gem.LongDesc = $"Takes you to the entrance of {contract.Name}, for your contract there. Use it as often as you like; it crumbles when the contract ends, at the latest 24 hours after you got it.";
            if (!player.TryCreateInInventoryWithNetworking(gem))
            {
                gem.Destroy();
                return "Make room in your pack for the contract gem.";
            }
            return null;
        }

        /// <summary>
        /// /sc: offers your top contract (first on /contract's list) to everyone in your fellowship (JJ 2026-11-14: "so a
        /// buddy and I can plan every night to do our daily together"; one at a time: finish it, then /sc shares the next).
        /// Each fellow gets a yes/no popup saying what the contract is and what it costs them: a free contract slot, or else
        /// it replaces their newest contract with no kills yet (since 2026-11-18 even one whose gem was used). They get their own
        /// gem and their own count from 0 (kills already count for every fellow in the dungeon who holds the same contract),
        /// and each holder is paid once when they finish; finishing together starts both slots' 20-hour rest at the same
        /// moment. Rewards are never split through the fellowship, so sharing can't pay anyone for more than their three
        /// slots allow. Messages are one short chat line each, no banner (JJ): "Contract offered.", then "Contract accepted."
        /// or "Contract rejected." per fellow; a fellow with no free slot gets "No free slots available..." instead of the popup.
        /// </summary>
        public static void Share(Player player, int number = 1)
        {
            var state = Load(player);
            if (state.Lead != null && number == state.Active.Count + 1)
            {
                ShareLead(player, state.Lead);
                return;
            }
            if (state.Active.Count == 0)
            {
                player.SendMessage("You have no contract to share.");
                return;
            }
            if (number < 1 || number > state.Active.Count)
            {
                player.SendMessage($"You have no contract {number}. /contract lists yours.");
                return;
            }
            if (player.Fellowship == null)
            {
                player.SendMessage("You're not in a fellowship.");
                return;
            }

            var contract = state.Active[number - 1];
            var sharer = player.Guid.Full;
            var offered = false;
            foreach (var fellow in player.Fellowship.GetFellowshipMembers().Values.Where(p => p != player))
            {
                switch (CantTake(fellow, contract, player.Level ?? 1))
                {
                    case Refusal.None:
                        var replaced = Replacement(Load(fellow));
                        var cost = replaced == null ? "Taking it uses one of your free contract slots." : $"Taking it replaces your contract to {replaced.Task}.";
                        var prompt = $"{player.Name} shares a contract:\n\n{Describe(contract)}\n\n{cost}\n\nAccept shared contract?";
                        if (fellow.ConfirmationManager.EnqueueSend(new Confirmation_AcxChoice(fellow.Guid, () => Accept(fellow, contract, sharer), () => Answer(sharer, false)), prompt))
                            offered = true;
                        break;

                    case Refusal.NoSlot:
                        fellow.SendMessage(NoFreeSlot(Load(fellow)));
                        Answer(sharer, false);
                        offered = true;
                        break;

                    case Refusal.Level:
                        if (OfferEscort(player, fellow, contract))
                            offered = true;
                        break;

                    // a lower fellow outside the fellowship level rules, or one who already holds it, never sees it
                }
            }

            player.SendMessage(offered ? "Contract offered." : "Nobody in your fellowship can take that contract.");
        }

        /// <summary>
        /// /sc on the lead's number (JJ 2026-12-13: "Leads should be sharable in a fellow"): each fellow, at any level, gets a
        /// yes/no popup for their own copy of the lead (own gem, own 24 hours). It uses no slot, like any lead; one already
        /// holding a lead has it replaced (dropping a lead is free). A lead still pays nothing itself and the marker pays each
        /// character once, so sharing can't be farmed. Mules and fellows already holding this same lead aren't asked.
        /// </summary>
        public static void ShareLead(Player player)
        {
            var lead = Load(player).Lead;
            if (lead == null)
            {
                player.SendMessage("You have no lead to share. A Town Crier gives one once your contract slots are full.");
                return;
            }
            ShareLead(player, lead);
        }

        private static void ShareLead(Player player, Contract lead)
        {
            if (player.Fellowship == null)
            {
                player.SendMessage("You're not in a fellowship.");
                return;
            }
            var sharer = player.Guid.Full;
            var offered = false;
            foreach (var fellow in player.Fellowship.GetFellowshipMembers().Values.Where(p => p != player && !p.IsAcxMule))
            {
                var theirs = Load(fellow).Lead;
                if (theirs != null && theirs.Landblock == lead.Landblock)
                    continue;
                var explored = fellow.QuestManager.HasQuest($"AcxDungeonMarker_{lead.Landblock}");
                var cost = theirs != null ? $"Taking it replaces your lead to {theirs.Task}." : "It uses no contract slot.";
                var pay = explored ? "You've explored it already, so its marker won't pay you again." : "It pays nothing itself; the marker pays as usual.";
                var prompt = $"{player.Name} shares a lead:\n\n{Describe(lead)}\n\n{cost} {pay}\n\nAccept shared lead?";
                if (fellow.ConfirmationManager.EnqueueSend(new Confirmation_AcxChoice(fellow.Guid, () => AcceptLead(fellow, lead, sharer), () => AnswerLead(sharer, false)), prompt))
                    offered = true;
            }
            player.SendMessage(offered ? "Lead offered." : "Nobody in your fellowship can take that lead.");
        }

        private static void AcceptLead(Player fellow, Contract shared, uint sharer)
        {
            var state = Load(fellow);
            if (state.Lead != null && state.Lead.Landblock == shared.Landblock)
                return;
            var copy = new Contract
            {
                Id = Guid.NewGuid().ToString("N")[..8], Landblock = shared.Landblock, Name = shared.Name, Level = shared.Level, Distance = shared.Distance, Lockpick = shared.Lockpick,
                TargetWcid = shared.TargetWcid, TargetName = shared.TargetName, Needed = shared.Needed, Received = Time.GetUnixTime()
            };
            var error = GiveGem(fellow, copy);
            if (error != null)
            {
                fellow.SendMessage(error);
                AnswerLead(sharer, false);
                return;
            }
            var old = state.Lead;
            state.Lead = copy;
            Save(fellow, state);
            if (old != null)
                RemoveGem(fellow, old);
            fellow.SendMessage($"Lead taken, for the next 24 hours: {Describe(copy)}.");
            AnswerLead(sharer, true);
        }

        private static void AnswerLead(uint sharer, bool accepted) => PlayerManager.GetOnlinePlayer(sharer)?.SendMessage(accepted ? "Lead accepted." : "Lead rejected.");

        /// <summary>
        /// A fellow above the sharer's level range is asked to escort the contract instead of taking a copy
        /// </summary>
        private static bool OfferEscort(Player owner, Player fellow, Contract contract)
        {
            var marks = PropertyManager.GetLong("acx_escort_marks").Item;
            if (marks <= 0 || fellow.IsAcxMule || (fellow.Level ?? 1) <= (owner.Level ?? 1))
                return false;
            var ownerGuid = owner.Guid.Full;
            if (Load(fellow).Escorts.Any(e => e.EscortOf == ownerGuid && SameTask(e, contract)))
                return false;

            var prompt = $"{owner.Name} asks you to escort a contract:\n\n{Describe(contract)}\n\nYou get a gem to its entrance, and {(marks == 1 ? "an ACX Mark" : $"{marks} ACX Marks")} "
                + $"when {owner.Name} finishes it with you there.\n\nEscort?";
            return fellow.ConfirmationManager.EnqueueSend(new Confirmation_AcxChoice(fellow.Guid, () => AcceptEscort(fellow, contract, ownerGuid), () => Answer(ownerGuid, false)), prompt);
        }

        private static void AcceptEscort(Player fellow, Contract shared, uint ownerGuid)
        {
            var owner = PlayerManager.GetOnlinePlayer(ownerGuid);
            var state = Load(fellow);
            if (owner == null || state.Escorts.Any(e => e.EscortOf == ownerGuid && SameTask(e, shared)))
                return;

            var copy = new Contract
            {
                Id = Guid.NewGuid().ToString("N")[..8], Landblock = shared.Landblock, Name = shared.Name, Level = shared.Level, Distance = shared.Distance, Lockpick = shared.Lockpick,
                TargetWcid = shared.TargetWcid, TargetName = shared.TargetName, Needed = shared.Needed, Received = Time.GetUnixTime(),
                EscortOf = ownerGuid, EscortFor = owner.Name
            };

            var error = GiveGem(fellow, copy);
            if (error != null)
            {
                fellow.SendMessage(error);
                Answer(ownerGuid, false);
                return;
            }

            state.Escorts.Add(copy);
            Save(fellow, state);
            Answer(ownerGuid, true);
        }

        /// <summary>
        /// The owner finished: each fellow escorting this contract is done with it, and paid if they're in the dungeon too
        /// </summary>
        private static void PayEscorts(Player owner, Contract done)
        {
            if (owner.Fellowship == null)
                return;

            var ownerGuid = owner.Guid.Full;
            foreach (var fellow in owner.Fellowship.GetFellowshipMembers().Values.Where(f => f != owner && f.GetProperty(PropertyString.AcxContracts) != null))
            {
                var state = Load(fellow);
                var escort = state.Escorts.FirstOrDefault(e => e.EscortOf == ownerGuid && SameTask(e, done));
                if (escort == null)
                    continue;

                state.Escorts.Remove(escort);
                RemoveGem(fellow, escort);

                var now = Time.GetUnixTime();
                state.EscortPaid.RemoveAll(t => now - t >= SlotCooldown);
                var marks = (int)Math.Max(0, PropertyManager.GetLong("acx_escort_marks").Item);
                if (fellow.CurrentLandblock != owner.CurrentLandblock)
                    fellow.SendMessage($"{owner.Name} finished the contract without you there: no Mark.");
                else if (state.EscortPaid.Count >= PropertyManager.GetLong("acx_escort_daily").Item)
                    fellow.SendMessage("Escort done. No Mark this time: you've had your escort Marks for now.");
                else if (marks > 0)
                {
                    state.EscortPaid.Add(now);
                    AcxMarks.Give(fellow, "escort", $"escorting {owner.Name}", marks);
                }
                Save(fellow, state);
            }
        }

        private static void Answer(uint sharer, bool accepted) => PlayerManager.GetOnlinePlayer(sharer)?.SendMessage(accepted ? "Contract accepted." : "Contract rejected.");

        /// <summary>
        /// The line for a player with no free contract slot, with when the next one frees if one is resting
        /// </summary>
        private static string NoFreeSlot(State state) =>
            state.Cooldowns.Count > 0 ? $"No free slots available. Next available slot in {Until(state.Cooldowns.Min())}." : "No free slots available.";

        private static bool SameTask(Contract a, Contract b) => a.Landblock == b.Landblock && a.TargetWcid == b.TargetWcid;

        /// <summary>
        /// The contract a shared one would replace: none while they have a free slot, otherwise their newest contract they
        /// haven't started
        /// </summary>
        private static Contract Replacement(State state)
        {
            if (FreeSlots(state) > 0)
                return null;
            return state.Active.Where(c => c.Untouched).OrderByDescending(c => c.Received).FirstOrDefault();
        }

        private enum Refusal { None, Level, AlreadyHas, NoSlot }

        /// <summary>
        /// Whether this player can take a contract shared by someone of sharerLevel: only if the two would share XP under
        /// the fellowship level rules (Fellowship.AcxShareRule; JJ 2026-11-14), so a level 1 never sees a level 200's
        /// contract and a level 200 can't farm a level 1's
        /// </summary>
        private static Refusal CantTake(Player player, Contract shared, int sharerLevel)
        {
            if (player.IsAcxMule)
                return Refusal.Level;

            if (!Fellowship.AcxShareRule(new[] { sharerLevel, player.Level ?? 1 }).share)
                return Refusal.Level;

            var state = Load(player);
            if (state.Active.Any(c => SameTask(c, shared)))
                return Refusal.AlreadyHas;
            if (FreeSlots(state) == 0 && !state.Active.Any(c => c.Untouched))
                return Refusal.NoSlot;
            return Refusal.None;
        }

        private static void Accept(Player player, Contract shared, uint sharer)
        {
            var sharerLevel = PlayerManager.GetOnlinePlayer(sharer)?.Level ?? player.Level ?? 1;
            var refusal = CantTake(player, shared, sharerLevel);
            if (refusal != Refusal.None)
            {
                if (refusal == Refusal.NoSlot)
                    player.SendMessage(NoFreeSlot(Load(player)));
                Answer(sharer, false);
                return;
            }

            var state = Load(player);
            var copy = new Contract
            {
                Id = Guid.NewGuid().ToString("N")[..8], Landblock = shared.Landblock, Name = shared.Name, Level = shared.Level, Distance = shared.Distance, Lockpick = shared.Lockpick,
                TargetWcid = shared.TargetWcid, TargetName = shared.TargetName, Needed = shared.Needed, Received = Time.GetUnixTime()
            };

            var error = GiveGem(player, copy);
            if (error != null)
            {
                player.SendMessage(error);
                Answer(sharer, false);
                return;
            }

            var replaced = Replacement(state);
            if (replaced != null)
            {
                state.Active.Remove(replaced);
                RemoveGem(player, replaced);
            }
            state.Active.Add(copy);
            Save(player, state);

            Answer(sharer, true);
        }

        private static void Tell(WorldObject crier, Player player, string text)
        {
            player.Session.Network.EnqueueSend(new GameEventTell(crier, text, player, ChatMessageType.Tell));
        }

        private static string Describe(Contract c) => $"{char.ToUpper(c.Task[0])}{c.Task[1..]} (level {c.Level}{(c.IsKill ? "" : $", {c.Distance} m in")}{(c.Lockpick > 0 ? $", needs Lockpick {c.Lockpick}" : "")})";

        public static string Drop(Player player, int number)
        {
            var state = Load(player);
            if (state.Lead != null && number == state.Active.Count + 1)
            {
                var dropped = state.Lead;
                state.Lead = null;   // free: a lead pays nothing, so dropping it costs nothing
                Save(player, state);
                RemoveGem(player, dropped);
                return $"Lead dropped: {dropped.Task}.";
            }
            var total = state.Active.Count + (state.Lead != null ? 1 : 0);
            if (number < 1 || number > state.Active.Count)
                return total > 0 ? $"Your contracts are 1 to {total} (see /contract)." : "You don't hold any contracts.";

            var contract = state.Active[number - 1];
            state.Active.RemoveAt(number - 1);
            RemoveGem(player, contract);

            // a contract behind a lock, for a character who hasn't trained Lockpick: swapped at once, no rest (JJ
            // 2026-12-24: "if you don't have lockpick you can switch. If you do you can't switch it")
            if (contract.Lockpick > 0 && !HasLockpick(player))
            {
                var swap = MakeContracts(player, state, 1, noLockpick: true).FirstOrDefault();
                var error = swap != null ? GiveGem(player, swap) : null;
                if (swap != null && error == null)
                {
                    swap.Received = Time.GetUnixTime();
                    state.Active.Insert(number - 1, swap);
                }
                Save(player, state);
                return swap == null ? $"Contract dropped: {contract.Task}. You haven't trained Lockpick, so that slot is free now: talk to a Town Crier."
                    : error != null ? $"Contract dropped: {contract.Task}. {error} Then talk to a Town Crier for a new one."
                    : $"Swapped (you haven't trained Lockpick): {Describe(swap)}.";
            }

            RestSlot(state);   // a dropped contract's slot rests like a finished one, so dropping can't reroll contracts
            Save(player, state);
            return $"Contract dropped: {contract.Task}. That slot takes a new contract in 20 hours.";
        }

        private static bool HasLockpick(Player player) => player.GetCreatureSkill(Skill.Lockpick).AdvancementClass >= SkillAdvancementClass.Trained;

        /// <summary>
        /// Called from Player.GiveObjectToNPC: a contract gem handed to a Town Crier. A Lockpick contract is swapped, as
        /// /contract drop does, when the character hasn't trained Lockpick (JJ 2026-12-24: "allow a turn in and swap on
        /// those"; a player handed his gem over and nothing happened); any other gem he hands back.
        /// </summary>
        public static void OnCrierGive(WorldObject crier, Player player, WorldObject gem)
        {
            player.Session.Network.EnqueueSend(new GameEventInventoryServerSaveFailed(player.Session, gem.Guid.Full, WeenieError.TradeAiRefuseEmote));
            var state = Load(player);
            var id = gem.GetProperty(PropertyString.AcxContractId);
            var i = state.Active.FindIndex(c => c.Id == id);
            if (i < 0)
            {
                Tell(crier, player, "That's no contract of yours I can trade.");
                return;
            }
            var contract = state.Active[i];
            if (contract.Lockpick > 0 && !HasLockpick(player))
            {
                Tell(crier, player, "Locked up tight, is it? Try this one.");
                player.Session.Network.EnqueueSend(new GameMessageSystemChat(Drop(player, i + 1), ChatMessageType.Broadcast));
                return;
            }
            Tell(crier, player, contract.Lockpick > 0 ? "You've the hands to pick that lock. Finish the job." : "Finish the job, or tear it up yourself (/contract drop).");
        }

        private static void RemoveGem(Player player, Contract contract)
        {
            foreach (var gem in player.GetAllPossessions().Where(i => i.GetProperty(PropertyString.AcxContractId) == contract.Id).ToList())
                player.TryConsumeFromInventoryWithNetworking(gem);
        }

        /// <summary>
        /// Called from Gem.UseGem: a contract gem takes the player to its dungeon's entrance. It's kept until the contract
        /// ends, so a player who dies there can come back (JJ 2026-11-12).
        /// </summary>
        public static void UseGem(Gem gem, Player player)
        {
            var id = gem.GetProperty(PropertyString.AcxContractId);
            var gemState = Load(player);
            var contract = gemState.Active.FirstOrDefault(c => c.Id == id) ?? gemState.Escorts.FirstOrDefault(c => c.Id == id)
                ?? (gemState.Lead?.Id == id ? gemState.Lead : null);   // Project ACX: or one it's escorting
            var dungeon = contract != null ? Dungeons.FirstOrDefault(d => d.Landblock == contract.Landblock) : null;

            if (dungeon == null)
            {
                player.Session.Network.EnqueueSend(new GameMessageSystemChat("That contract is over; the gem crumbles.", ChatMessageType.Broadcast));
                player.TryConsumeFromInventoryWithNetworking(gem);
                return;
            }

            if (player.PKTimerActive)
            {
                player.Session.Network.EnqueueSend(new GameMessageSystemChat("You've been in a player fight too recently to use a portal gem.", ChatMessageType.Broadcast));
                return;
            }

            MarkStarted(player, c => c.Id == id);

            var e = dungeon.Entrance;
            player.Teleport(new Position(e.Cell, new Vector3(e.X, e.Y, e.Z), Quaternion.Identity));
        }

        /// <summary>
        /// Called from Landblock when a player enters it: walking into a contract's dungeon starts that contract, so a
        /// shared contract never replaces one the player is in the middle of (marker contracts have no count to show it)
        /// </summary>
        public static void OnEnterLandblock(Player player, Landblock landblock)
        {
            if (!landblock.IsDungeon || player.GetProperty(PropertyString.AcxContracts) == null)
                return;

            var lb = landblock.Id.Landblock.ToString("X4");
            MarkStarted(player, c => c.Landblock == lb);
        }

        private static void MarkStarted(Player player, Func<Contract, bool> which)
        {
            var state = Load(player);
            var changed = false;
            foreach (var contract in state.Active.Where(c => !c.Started && which(c)))
            {
                contract.Started = true;
                changed = true;
            }
            if (changed)
                Save(player, state);
        }

        /// <summary>
        /// Called from AcxExploration.OnMarkerUse: completes any marker contract for this dungeon
        /// </summary>
        public static void OnMarkerReached(Player player, ushort landblock)
        {
            var lb = landblock.ToString("X4");
            var state = Load(player);
            foreach (var contract in state.Active.Where(c => !c.IsKill && c.Landblock == lb).ToList())
                Complete(player, state, contract);
            if (state.Lead?.Landblock == lb)
            {
                var lead = state.Lead;
                state.Lead = null;   // its pay is the marker's own (AcxExploration)
                Save(player, state);
                RemoveGem(player, lead);
            }
        }

        /// <summary>
        /// Called from Creature.OnDeath: counts the kill for the killer and their fellows in the same dungeon
        /// </summary>
        public static void OnCreatureDeath(Creature creature, DamageHistoryInfo lastDamager)
        {
            if (creature is Player || lastDamager?.TryGetAttacker() is not Player killer)
                return;

            var lb = (creature.Location?.LandblockId.Raw >> 16)?.ToString("X4");
            var players = killer.Fellowship != null
                ? killer.Fellowship.GetFellowshipMembers().Values.Where(p => p.CurrentLandblock == killer.CurrentLandblock).ToList()
                : new List<Player> { killer };

            foreach (var player in players)
            {
                var state = player.GetProperty(PropertyString.AcxContracts) != null ? Load(player) : null;
                var contract = state?.Active.FirstOrDefault(c => c.IsKill && c.Landblock == lb && c.TargetWcid == creature.WeenieClassId);
                if (contract == null)
                    continue;

                contract.Progress++;
                if (contract.Progress >= contract.Needed)
                    Complete(player, state, contract);
                else
                {
                    Save(player, state);
                    if (PropertyManager.GetBool("acx_contract_progress_message").Item)   // spamless by default: /contract shows progress
                        player.Session.Network.EnqueueSend(new GameMessageSystemChat($"Contract: {contract.Progress} of {contract.Needed} {contract.TargetName}.", ChatMessageType.Broadcast));
                }
            }
        }

        private static void Complete(Player player, State state, Contract contract)
        {
            state.Active.Remove(contract);
            RestSlot(state);
            Save(player, state);
            RemoveGem(player, contract);

            var level = Math.Max(1, contract.Level);
            var depth = contract.IsKill ? 1.0 : 1.0 + contract.Distance / 1000.0;   // deeper markers pay more
            var pyreals = (int)(level * 150 * depth);

            player.GrantLevelProportionalXp(0.15 * depth, 0, (long)(level * level * 300 * depth));

            var coins = WorldObjectFactory.CreateNewWorldObject((uint)Factories.Enum.WeenieClassName.coinstack);
            coins.SetStackSize(Math.Min(pyreals, (int)(coins.MaxStackSize ?? 25000)));
            if (!player.TryCreateInInventoryWithNetworking(coins))
                coins.Destroy();

            var salvage = WorldObjectFactory.CreateNewWorldObject(SalvageWcids[ThreadSafeRandom.Next(0, SalvageWcids.Length - 1)]);
            if (salvage != null)
            {
                salvage.Structure = 100;   // a full bag (JJ 2026-11-12)
                salvage.MaxStructure = 100;
                salvage.ItemWorkmanship = Math.Clamp(1 + level / 25, 1, 10);
                salvage.SetProperty(PropertyInt.NumItemsInMaterial, 1);
                if (!player.TryCreateInInventoryWithNetworking(salvage))
                    salvage.Destroy();
            }

            // ACX Marks per contract: acx_contract_marks (JJ 2026-11-16: "Maybe for contracts we can bump them to two marks per run"; was one)
            var marks = (int)Math.Max(0, PropertyManager.GetLong("acx_contract_marks").Item);
            if (marks > 0)
                AcxMarks.Give(player, "contract", null, marks);
            var markText = marks == 1 ? "an ACX Mark" : $"{marks} ACX Marks";
            PayEscorts(player, contract);
            player.Session.Network.EnqueueSend(new GameMessageSystemChat($"Contract complete: {contract.Task}! You're paid {pyreals:N0} pyreals, a full bag of salvage, {markText} and some experience.", ChatMessageType.Broadcast));
        }
    }
}
