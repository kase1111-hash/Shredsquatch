namespace Shredsquatch.Tricks
{
    /// <summary>
    /// The grind lines' rules (benches, ledges, scattered rails and lift cables): when a line's deck
    /// opens under the rider, what a metre of it pays and how much one grind may pay. Pure
    /// arithmetic, no engine. Workstream D owns this file: the constants and the two pay tables
    /// (PointsPerMetre, Cap) are final, the other methods are stubs until it lands.
    /// </summary>
    public static class GrindLineRules
    {
        /// <summary>Half the width (m) a line catches the rider over.</summary>
        public const float CaptureHalfWidth = 0.9f;
        /// <summary>The deck colliders' thickness (m).</summary>
        public const float DeckThickness = 0.25f;
        /// <summary>In the air the feet may be this far below the line and still land on it (m).</summary>
        public const float FromAirMargin = 0.05f;
        /// <summary>On the snow the line's low end may be this far above the feet (m).</summary>
        public const float StepUpHeight = 0.25f;
        /// <summary>The line's ends reach this far along beyond its points (m).</summary>
        public const float AlongMargin = 0.25f;
        /// <summary>Degrees off the line's axis it can be ridden onto (Constants.Box.LockMaxEntryAngle).</summary>
        public const float MaxEntryAngle = 50f;
        /// <summary>Scattered and town lines run within this many degrees of downhill.</summary>
        public const float MaxAxisFromFallLine = 75f;
        /// <summary>Seconds a dropped line stays closed.</summary>
        public const float DropTime = 0.6f;
        /// <summary>Seconds a dropped high line (a cable) stays closed.</summary>
        public const float HighDropTime = 1.5f;
        /// <summary>A dropped line may reopen once the feet are this far below it (m).</summary>
        public const float DropClearBelow = 0.5f;
        /// <summary>A grind shorter than this (m) pays nothing.</summary>
        public const float MinSlideDistance = 1.5f;
        /// <summary>A grind that covers this share of the line earns the clear bonus...</summary>
        public const float ClearShare = 0.75f;
        /// <summary>...when it reaches this share of the way along.</summary>
        public const float ClearEnd = 0.9f;
        /// <summary>A lift cable's cap on one grind's points.</summary>
        public const int CableCap = 4000;
        /// <summary>A bench's cap on one grind's points.</summary>
        public const int BenchCap = 1000;
        /// <summary>A ledge's cap on one grind's points.</summary>
        public const int LedgeCap = 1500;
        /// <summary>How far round the rider GrindLineIndex looks (m).</summary>
        public const float QueryRadius = 24f;
        /// <summary>GrindLineIndex's cell size (m).</summary>
        public const float CellSize = 32f;

        /// <summary>Points a metre of grinding pays on this type: FallenPine 30, FenceRail 40, LogPile 35, MetalBarrier 45, CabinRidge 45, PipeRail 50, ChairliftCable 30, Bench 60, Ledge 45, Cable 30, else 40.</summary>
        public static float PointsPerMetre(RailType t)
        {
            switch (t)
            {
                case RailType.FallenPine: return 30f;
                case RailType.FenceRail: return 40f;
                case RailType.LogPile: return 35f;
                case RailType.MetalBarrier: return 45f;
                case RailType.CabinRidge: return 45f;
                case RailType.PipeRail: return 50f;
                case RailType.ChairliftCable: return 30f;
                case RailType.Bench: return 60f;
                case RailType.Ledge: return 45f;
                case RailType.Cable: return 30f;
                default: return 40f;
            }
        }

        /// <summary>Most points one grind pays: surfaceCap when over 0 (GrindSurface.PointsCap); else Bench 1000, Ledge 1500, Cable and ChairliftCable 4000; else 0 (no cap).</summary>
        public static int Cap(RailType t, int surfaceCap)
        {
            if (surfaceCap > 0) return surfaceCap;
            switch (t)
            {
                case RailType.Bench: return BenchCap;
                case RailType.Ledge: return LedgeCap;
                case RailType.Cable:
                case RailType.ChairliftCable: return CableCap;
                default: return 0;
            }
        }

        /// <summary>A heading off the line's axis folded to 0-90 degrees: riding it switch counts as along. Stub: 0.</summary>
        public static float FoldHeading(float offAxisDeg)
        {
            return 0f;
        }

        /// <summary>Whether a line's deck should be open under the rider (coming down onto it from the air, stepping onto its low end from the snow, or riding it now). Stub: false.</summary>
        public static bool Open(float along, float length, float lateral, float feetAboveLine, bool grounded,
            float headingOffAxisDeg, bool locked, bool grindingThis, bool dropped)
        {
            return false;
        }

        /// <summary>Whether a dropped line may reopen: the feet clear below it by DropClearBelow, or DropTime (HighDropTime when high) has passed. Stub: true.</summary>
        public static bool DropOver(float feetAboveLine, float secondsSinceDrop, bool high)
        {
            return true;
        }

        /// <summary>The grind's duration multiplier: 1, 1.33 after 2 s, 2 after 5 s. Stub: 1.</summary>
        public static float DurationScale(float seconds)
        {
            return 1f;
        }

        /// <summary>Whether a grind from entryProgress to exitProgress (0-1 along) cleared the line (ClearShare covered, ClearEnd reached). Stub: false.</summary>
        public static bool Cleared(float entryProgress, float exitProgress)
        {
            return false;
        }

        /// <summary>Box-like types balance at the boxes' sensitivity: FunBox, FlatBox, DownBox, Bench, Ledge. Stub: false.</summary>
        public static bool BoxLike(RailType t)
        {
            return false;
        }

        /// <summary>The line's height at a along, from its points' along and y (held at the end heights beyond the ends). Stub: 0.</summary>
        public static float HeightAt(float[] along, float[] y, float a)
        {
            return 0f;
        }

        /// <summary>GrindLineIndex's cell key of a world x, z: ((long)floor(x / CellSize) &lt;&lt; 32) ^ (uint)floor(z / CellSize). Stub: 0.</summary>
        public static long CellOf(float x, float z)
        {
            return 0L;
        }
    }
}
