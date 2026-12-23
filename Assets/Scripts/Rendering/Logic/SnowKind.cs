namespace Shredsquatch.Rendering
{
    /// <summary>What falls out of the sky. The shader knows them by these numbers.</summary>
    public enum SnowKind
    {
        /// <summary>A big soft lump of flakes stuck together, half see-through.</summary>
        Clump = 0,

        /// <summary>A six-armed star, turning as it comes down.</summary>
        Classic = 1,

        /// <summary>A small round grain, falling fast: what a storm is made of.</summary>
        Pellet = 2
    }
}
