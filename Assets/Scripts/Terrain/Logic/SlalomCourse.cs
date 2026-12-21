namespace Shredsquatch.Terrain
{
    /// <summary>
    /// One slalom course, fixed by the seed: a start line, ten gates 30 m apart down a groomed run
    /// segment, alternating sides of the run's centre and alternating red and blue, and a finish
    /// line. Immutable and shared (SlalomLayout's memo hands out the same instance each time).
    /// </summary>
    public sealed class SlalomCourse
    {
        /// <summary>Gates on a course.</summary>
        public const int Gates = SlalomLayout.GateCount;

        private readonly int _seed;
        private readonly double[] _gateX;

        internal SlalomCourse(int seed, int track, int segment, int firstSide, int look)
        {
            _seed = seed;
            Track = track;
            Segment = segment;
            FirstSide = firstSide;
            Look = look;
            _gateX = new double[Gates];
            for (int k = 0; k < Gates; k++) _gateX[k] = CentreX(GateZ(k)) + GateSide(k) * SlalomLayout.GateOffset;
        }

        /// <summary>The run track the course is on.</summary>
        public int Track { get; }

        /// <summary>The run segment the course is in.</summary>
        public int Segment { get; }

        /// <summary>World z of the start line (the segment's top + 40).</summary>
        public double StartZ => Top + SlalomLayout.StartOffset;

        /// <summary>World z of the finish line (the segment's top + 354).</summary>
        public double FinishZ => Top + SlalomLayout.FinishOffset;

        /// <summary>+1: gate 0 stands right of the run's centre (+x); -1: left.</summary>
        public int FirstSide { get; }

        /// <summary>The arches' paint variant, 0 to 3.</summary>
        public int Look { get; }

        private double Top => Segment * RunLayout.SegmentLength;

        /// <summary>Gate k's z (k 0 to 9), 30 m apart from the segment's top + 60.</summary>
        public double GateZ(int k)
        {
            return Top + SlalomLayout.FirstGateOffset + k * SlalomLayout.GateSpacing;
        }

        /// <summary>Gate k's centre x: the run's centre at GateZ(k), 4.5 m to its GateSide. Its poles stand 3.0 m either side.</summary>
        public double GateX(int k)
        {
            return _gateX[k];
        }

        /// <summary>The side of the run's centre gate k stands on: FirstSide for even gates, the other side for odd ones.</summary>
        public int GateSide(int k)
        {
            return (k & 1) == 0 ? FirstSide : -FirstSide;
        }

        /// <summary>Even gates are red, odd ones blue.</summary>
        public bool GateIsRed(int k)
        {
            return (k & 1) == 0;
        }

        /// <summary>The run's centre line at z.</summary>
        public double CentreX(double z)
        {
            return RunLayout.CentreX(_seed, Track, z);
        }

        /// <summary>The par time: (FinishZ - StartZ) at 22 m/s, 14.27 s.</summary>
        public double ParSeconds => (FinishZ - StartZ) / SlalomLayout.ParSpeed;
    }
}
