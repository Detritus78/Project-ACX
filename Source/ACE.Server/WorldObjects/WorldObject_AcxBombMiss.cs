namespace ACE.Server.WorldObjects
{
    partial class WorldObject
    {
        /// <summary>
        /// Project ACX: why an Alchemist's bomb is ending without hitting its target, when it isn't the ground or a wall
        /// (another object touched first, a start point the thrower can't see); logged by ProjectileCollisionHelper.AcxLogBombMiss.
        /// </summary>
        public string AcxBombMissReason;

        /// <summary>Project ACX: a bomb's solved throw (Creature.CalculateProjectileVelocity) and when it left the hand.</summary>
        public string AcxBombLaunch;
        public System.DateTime AcxBombLaunchedAt;

        /// <summary>Project ACX: the last throw this creature solved (Creature.CalculateProjectileVelocity).</summary>
        public string AcxLastLaunchTrace;
    }
}
