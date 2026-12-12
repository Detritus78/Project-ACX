using System.Linq;

using ACE.Common;
using ACE.Entity;
using ACE.Entity.Enum;
using ACE.Server.Managers;
using ACE.Server.Network.GameMessages.Messages;

namespace ACE.Server.WorldObjects
{
    /// <summary>
    /// Project ACX: Concordia is an unlimited login zone (JJ 2026-12-12: "no restrictions to how many characters can login").
    /// Connections are no longer capped per address (Config.js MaximumAllowedSessionsPerIPAddress -1); instead at most
    /// acx_world_characters_per_ip characters from one address may be out in the world, outside Concordia (landblock 018A).
    /// Logging in outside it with that many already out lands the character in Concordia; leaving Concordia with that many
    /// out is refused. Admins and addresses in AllowUnlimitedSessionsFromIPAddresses don't count. 0 turns the cap off.
    /// </summary>
    partial class Player
    {
        private const ushort AcxConcordiaLandblock = 0x018A;

        /// <summary>
        /// Concordia's arrival point (retail's Hotel Swank point of interest, acx/Content/concordia/10-concordia-portals.sql)
        /// </summary>
        private static Position AcxConcordiaArrival => new Position(0x018A0273, 120f, -79.9f, 0.005f, 0, 0, 0, 1);

        public static bool AcxInConcordia(Position pos) => pos != null && pos.LandblockId.Landblock == AcxConcordiaLandblock;

        private bool AcxWorldCapExempt()
        {
            if (IsAdmin || Session?.EndPointC2S == null || PropertyManager.GetLong("acx_world_characters_per_ip").Item <= 0)
                return true;
            return ConfigManager.Config.Server.Network.AllowUnlimitedSessionsFromIPAddresses.Contains(Session.EndPointC2S.Address.ToString());
        }

        /// <summary>
        /// Other characters from this player's address that are out in the world
        /// </summary>
        private int AcxOthersOutInWorld()
        {
            var address = Session.EndPointC2S.Address;
            return PlayerManager.GetAllOnline().Count(p => p != this && !p.IsAdmin && p.Session?.EndPointC2S != null
                && p.Session.EndPointC2S.Address.Equals(address) && p.Location != null && !AcxInConcordia(p.Location));
        }

        private bool AcxWorldCapFull() => AcxOthersOutInWorld() >= PropertyManager.GetLong("acx_world_characters_per_ip").Item;

        /// <summary>
        /// Called from WorldManager.DoPlayerEnterWorld before the player is placed: over the cap, they arrive in Concordia
        /// </summary>
        public void AcxWorldCapOnLogin()
        {
            if (AcxWorldCapExempt() || AcxInConcordia(Location) || !AcxWorldCapFull())
                return;

            Location = AcxConcordiaArrival;
            var max = PropertyManager.GetLong("acx_world_characters_per_ip").Item;
            var chain = new ACE.Server.Entity.Actions.ActionChain();
            chain.AddDelaySeconds(5);
            chain.AddAction(this, () => Session?.Network.EnqueueSend(new GameMessageSystemChat($"You already have {max} characters out in the world, so this one waits in Concordia.", ChatMessageType.Broadcast)));
            chain.EnqueueChain();
        }

        /// <summary>
        /// Called from Teleport: leaving Concordia with the cap reached is refused. Returns true when the teleport may go ahead.
        /// </summary>
        private bool AcxWorldCapAllowsTeleport(Position destination)
        {
            if (!AcxInConcordia(Location) || AcxInConcordia(destination) || IsDead || AcxWorldCapExempt() || !AcxWorldCapFull())
                return true;

            var max = PropertyManager.GetLong("acx_world_characters_per_ip").Item;
            Session.Network.EnqueueSend(new GameMessageSystemChat($"You already have {max} characters out in the world. Bring one back to Concordia or log it out first.", ChatMessageType.Broadcast));
            return false;
        }
    }
}
