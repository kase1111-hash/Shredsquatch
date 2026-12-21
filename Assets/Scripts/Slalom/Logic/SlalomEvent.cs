namespace Shredsquatch.Slalom
{
    /// <summary>One thing a SlalomJudge step saw.</summary>
    public struct SlalomEvent
    {
        /// <summary>What happened.</summary>
        public SlalomEventKind Kind;
        /// <summary>The gate it is about (0 to 9) for GatePassed and GateMissed; else -1.</summary>
        public int Gate;
        /// <summary>GatePassed: the gate's points; else 0.</summary>
        public int Points;
    }
}
