namespace Shredsquatch.Player
{
    /// <summary>
    /// What kind of tunnel a passage is part of (IndoorZone.Under): the light in it (TunnelShadeRules), the wind and the
    /// rocks kept out of it. None for the way under a house, which is only a bit of shade. Append only.
    /// </summary>
    public enum UnderKind
    {
        None = 0,
        /// <summary>A tube of packed snow: dim and blue.</summary>
        SnowTunnel = 1,
        /// <summary>Under the ice river's sheet: blue, and lighter, for the ice lets the day through.</summary>
        IceTunnel = 2,
        /// <summary>A timbered shaft: dark and warm, lit by its lanterns.</summary>
        Mine = 3
    }
}
