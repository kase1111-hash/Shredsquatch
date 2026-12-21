namespace Shredsquatch.Player
{
    /// <summary>Where a wipeout is: tumbling, lying still in the snow, getting up, or not down at all (CrashHandler.Phase).</summary>
    public enum WipeoutPhase
    {
        None = 0,
        Tumble = 1,
        Settle = 2,
        GetUp = 3
    }

    /// <summary>What put the rider down (append only).</summary>
    public enum WipeoutCause
    {
        /// <summary>A tree, a rock or another solid obstacle hit at crash speed.</summary>
        Obstacle = 0,
        /// <summary>Knocked down by something that never touches the rider's controller (a boulder, a car, a plow, a lift chair).</summary>
        Knockdown = 1,
        /// <summary>A landing too far off (CrashHandler.LandingCrash).</summary>
        Landing = 2,
        /// <summary>An edge caught on the snow.</summary>
        EdgeCatch = 3
    }
}
