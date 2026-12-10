using ACE.Entity.Enum.Properties;
using ACE.Server.Managers;

namespace ACE.Server.WorldObjects
{
    /// <summary>
    /// Project ACX: what a mule can't do (Managers/AcxMules.cs). It can walk, talk, trade, shop, bank, use chests and
    /// vaults, and join an allegiance or a fellowship.
    /// </summary>
    partial class Player
    {
        public const string AcxMuleLine = "You're a mule. You only carry things.";

        public bool IsAcxMule => GetProperty(PropertyBool.AcxMule) ?? false;

        /// <summary>
        /// Refuses the action for a mule, with a line on screen
        /// </summary>
        public bool AcxMuleBlocks(bool sendUseDone = false)
        {
            if (!IsAcxMule)
                return false;

            SendTransientError(AcxMuleLine);
            if (sendUseDone)
                SendUseDoneEvent();
            return true;
        }

        /// <summary>
        /// A mule deals with no one but shopkeepers and the Mule Master: no quest givers, criers, exploration markers or
        /// fishing holes, and no Wheel of Fortune
        /// </summary>
        public bool AcxMuleBlocksUse(WorldObject target)
        {
            if (!IsAcxMule || target == null)
                return false;

            var closed = target.WeenieClassId == AcxFortuneWheel.WheelWcid
                || (target is Creature && target is not Player && target is not Vendor && target.WeenieClassId != AcxMules.MuleMaster);

            return closed && AcxMuleBlocks(true);
        }
    }
}
