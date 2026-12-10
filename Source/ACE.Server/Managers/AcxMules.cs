using System;
using System.Collections.Generic;
using System.Linq;

using ACE.DatLoader;
using ACE.Entity.Enum;
using ACE.Entity.Enum.Properties;
using ACE.Server.Entity;
using ACE.Server.Entity.Actions;
using ACE.Server.Factories;
using ACE.Server.Network.GameEvent.Events;
using ACE.Server.Network.GameMessages;
using ACE.Server.Network.GameMessages.Messages;
using ACE.Server.WorldObjects;

namespace ACE.Server.Managers
{
    /// <summary>
    /// Project ACX: mules, storage-only characters (2026-12-10). The Mule Master in Concordia (acx/Content/storage/
    /// 20-mule-master.sql) turns a new character into one for good, free and without a limit: level 275, Strength 290, every
    /// burden and pack augmentation and eight ACX Mule Bags (36 slots, a regular pack's 24 and 12 more: 390 items in all). The
    /// bags can't be dropped, traded or stored, but a Town Crier or a garbage barrel takes an empty one, to make room for a
    /// better pack; the Mule Master gives missing ones back. It loses every skill and
    /// credit and can't fight, quest, take jobs or contracts or earn anything (Player_AcxMule.cs, QuestManager.CanSolve,
    /// Player.EarnXP), stays off the leaderboards, and doesn't count toward its patron's pass-up.
    /// </summary>
    public static class AcxMules
    {
        public const uint MuleMaster = 900903, MuleBag = 900867;

        private const int Packs = 8;

        // the eighth bag, owed until the client shows its slot
        private const string LastBagQuest = "AcxMuleLastBag";

        // only a new character, so nobody loses a played one to a wrong click
        private const int MaxLevel = 10;

        // what it keeps, untrained in nothing a body needs to get around
        private static readonly HashSet<Skill> Kept = new() { Skill.Run, Skill.Jump, Skill.Loyalty, Skill.Leadership };

        /// <summary>
        /// A patron's vassals, for how much experience passes up: mules don't count
        /// </summary>
        public static int VassalsWithoutMules(AllegianceNode patron) =>
            patron.Vassals?.Values.Count(v => v.Player?.GetProperty(PropertyBool.AcxMule) != true) ?? 0;

        /// <summary>
        /// Called from Creature.ActOnUse
        /// </summary>
        public static void OnMasterUse(Creature master, Player player)
        {
            if (player.IsOlthoiPlayer)
                return;

            if (player.IsAcxMule)
            {
                if (player.Inventory.Values.Count(i => i.UseBackpackSlot) >= (player.ContainerCapacity ?? Packs))
                    Tell(master, player, "You've got all the bags I can give you. Back to work.");
                else
                    GiveBags(player);
                return;
            }

            if ((player.Level ?? 1) > MaxLevel)
            {
                Tell(master, player, $"You've seen too much of the world to haul for a living. Bring me someone level {MaxLevel} or lower.");
                return;
            }

            Tell(master, player, "Tired of carrying it all yourself? I can make a mule of you. Strong as an ox, and about as clever.");

            if (!SlotsEmpty(master, player))
                return;

            var question = "Become a mule? This character gets level 275, the strength to carry anything and eight Mule Bags. Your bag slots must be empty first, foci too. It gives up every skill, "
                + "and can never fight, quest or earn anything again. This can't be undone.";

            player.ConfirmationManager.EnqueueSend(new Confirmation_Custom(player.Guid, () => MakeMule(master, player)), question);
        }

        /// <summary>
        /// Every bag slot has to be free for the Mule Bags: old bags and foci would keep theirs
        /// </summary>
        private static bool SlotsEmpty(Creature master, Player player)
        {
            if (!player.Inventory.Values.Any(i => i.UseBackpackSlot))
                return true;

            Tell(master, player, "Empty all your bag slots before I make you a mule. That means every bag and all your foci. Then talk to me again.");
            return false;
        }

        /// <summary>
        /// The player said Yes: checked again, since the popup may have waited
        /// </summary>
        private static void MakeMule(Creature master, Player player)
        {
            if (player.IsAcxMule || (player.Level ?? 1) > MaxLevel || !SlotsEmpty(master, player))
                return;

            player.SetProperty(PropertyBool.AcxMule, true);
            player.SetProperty(PropertyBool.AcxTradeSkillsGranted, true);   // no trade skills at the next login either

            var messages = new List<GameMessage>();

            foreach (var skill in player.Skills.Values)
            {
                if (skill.AdvancementClass < SkillAdvancementClass.Trained)
                    continue;
                if (!Kept.Contains(skill.Skill))
                    skill.AdvancementClass = SkillAdvancementClass.Untrained;
                skill.InitLevel = 0;
                skill.Ranks = 0;
                skill.ExperienceSpent = 0;
                messages.Add(new GameMessagePrivateUpdateSkill(player, skill));
            }

            var strength = player.Attributes[PropertyAttribute.Strength];
            strength.StartingValue = 100;
            strength.Ranks = 190;
            strength.ExperienceSpent = DatManager.PortalDat.XpTable.AttributeXpList[190];
            messages.Add(new GameMessagePrivateUpdateAttribute(player, strength));

            player.Level = 275;
            player.TotalExperience = (long)DatManager.PortalDat.XpTable.CharacterLevelXPList[275];
            player.AvailableExperience = 0;
            player.AvailableSkillCredits = 0;
            player.TotalSkillCredits = 0;
            player.AugmentationIncreasedCarryingCapacity = 5;
            if (player.AugmentationExtraPackSlot == 0)
            {
                player.AugmentationExtraPackSlot = 1;
                player.ContainerCapacity = Packs;
            }

            messages.Add(new GameMessagePrivateUpdatePropertyInt(player, PropertyInt.Level, 275));
            messages.Add(new GameMessagePrivateUpdatePropertyInt64(player, PropertyInt64.TotalExperience, player.TotalExperience ?? 0));
            messages.Add(new GameMessagePrivateUpdatePropertyInt64(player, PropertyInt64.AvailableExperience, 0));
            messages.Add(new GameMessagePrivateUpdatePropertyInt(player, PropertyInt.AvailableSkillCredits, 0));
            messages.Add(new GameMessagePrivateUpdatePropertyInt(player, PropertyInt.ContainersCapacity, player.ContainerCapacity ?? Packs));
            messages.Add(new GameMessagePrivateUpdatePropertyInt(player, PropertyInt.AugmentationIncreasedCarryingCapacity, 5));
            messages.Add(new GameMessagePrivateUpdatePropertyInt(player, PropertyInt.EncumbranceCapacity, player.GetEncumbranceCapacity()));
            player.Session.Network.EnqueueSend(messages.ToArray());

            Tell(master, player, "Strong back, empty head. You'll do fine.");
            GiveBags(player, Packs - 1);   // the client only shows the eighth slot after a fresh login (OnLogin gives that one)
            player.SendMessage("You're a mule now. Log out and back in for your last bag.");
            player.SaveCharacterToDatabase();
            player.SavePlayerToDatabase();
        }

        /// <summary>
        /// At a mule's first login: its last bag, a few seconds in once its inventory is loaded
        /// </summary>
        public static void OnLogin(Player player)
        {
            if (!player.IsAcxMule || player.QuestManager.HasQuest(LastBagQuest))
                return;

            var chain = new ActionChain();
            chain.AddDelaySeconds(6);
            chain.AddAction(player, () =>
            {
                if (PlayerManager.GetOnlinePlayer(player.Guid) == null)
                    return;
                player.QuestManager.Stamp(LastBagQuest);
                GiveBags(player);
            });
            chain.EnqueueChain();
        }

        /// <summary>
        /// A Mule Bag handed to someone who'll take it
        /// </summary>
        public static bool TakesMuleBag(WorldObject target, WorldObject item) =>
            item.WeenieClassId == MuleBag && (target.Name == "Town Crier" || target.AiAcceptEverything);

        /// <summary>
        /// What a mule may hand an NPC: trash for a garbage barrel, and a Mule Bag for a Town Crier
        /// </summary>
        public static bool TakesFromMule(WorldObject target, WorldObject item) => target.AiAcceptEverything || TakesMuleBag(target, item);

        /// <summary>
        /// The bag is gone for good, so only an empty one
        /// </summary>
        public static void GiveUpBag(Player player, WorldObject target, Container bag)
        {
            var session = player.Session;
            if (bag.Inventory.Count > 0)
            {
                session.Network.EnqueueSend(new GameEventCommunicationTransientString(session, "Empty the bag first."));
                session.Network.EnqueueSend(new GameEventInventoryServerSaveFailed(session, bag.Guid.Full));
                return;
            }

            if (!player.TryConsumeFromInventoryWithNetworking(bag))
            {
                session.Network.EnqueueSend(new GameEventInventoryServerSaveFailed(session, bag.Guid.Full));
                return;
            }
            player.SendMessage($"You give {target.Name} {bag.Name}.");
        }

        /// <summary>
        /// The bags it's missing, as many as there's room for (another kind of pack in a slot counts as one)
        /// </summary>
        private static void GiveBags(Player player, int upTo = Packs)
        {
            var owned = player.Inventory.Values.Count(i => i.UseBackpackSlot);
            for (; owned < upTo; owned++)
            {
                var pack = WorldObjectFactory.CreateNewWorldObject(MuleBag);
                if (pack == null)
                    return;
                if (!player.TryCreateInInventoryWithNetworking(pack))
                {
                    pack.Destroy();
                    player.SendMessage("You have no room for a Mule Bag. Clear a pack slot and talk to the Mule Master.");
                    return;
                }
            }
        }

        private static void Tell(Creature master, Player player, string text) =>
            player.Session.Network.EnqueueSend(new GameEventTell(master, text, player, ChatMessageType.Tell));
    }
}
