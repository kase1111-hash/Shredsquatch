namespace Shredsquatch.Tricks
{
    /// <summary>
    /// What a grind is on. The numbers are serialized in prefabs and saved surfaces: add new types at
    /// the end and never renumber one.
    /// </summary>
    public enum RailType
    {
        FallenPine,     // 150 pts/sec
        FenceRail,      // 200 pts/sec
        LogPile,        // 250 pts/sec
        MetalBarrier,   // 300 pts/sec
        CabinRidge,     // 350 pts/sec
        PipeRail,       // 400 pts/sec
        ChairliftCable, // 200-400 pts/sec (no longer placed: lift cables are Cable)
        FunBox,         // 400 pts/sec (park box, ridden on top)
        FlatBox,        // 450 pts/sec
        DownBox,        // 500 pts/sec

        /// <summary>A town bench along a sidewalk, ridden as a grind line (GrindLineRules: points per metre).</summary>
        Bench = 10,

        /// <summary>The coping of a retaining wall in front of a town terrace, ridden as a grind line.</summary>
        Ledge = 11,

        /// <summary>A ski lift's haul cable ("Lift Cable"), ridden as a chain of high grind lines.</summary>
        Cable = 12
    }
}
