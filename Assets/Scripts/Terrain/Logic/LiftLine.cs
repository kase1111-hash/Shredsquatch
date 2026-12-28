using System.Collections.Generic;

namespace Shredsquatch.Terrain
{
    /// <summary>
    /// One lift line, fixed by the seed: a straight line down the fall line at X, from the top
    /// terminal (TopZ, uphill) to the bottom terminal (BottomZ). Its supports and kickers are
    /// placed; their heights are not (they come from the snow, LiftPath). Immutable and shared by
    /// every caller (LiftLayout's memo hands out the same instance each time).
    /// </summary>
    public sealed class LiftLine
    {
        private readonly double[] _supportZ;
        private readonly int[] _kickerSpans;

        /// <summary>The Key of the lift at the start, which SummitLayout lays out: no other line's is below 0.</summary>
        public const int SummitKey = -1;

        /// <summary>The lift at the start, whose chairs carry people.</summary>
        public bool IsSummit => Key == SummitKey;

        public LiftLine(LiftKind kind, int track, int key, int side, double x, double[] supportZ, int[] kickerSpans,
            double carrierPhase, int look)
        {
            Kind = kind;
            Track = track;
            Key = key;
            Side = side;
            X = x;
            _supportZ = supportZ;
            _kickerSpans = kickerSpans;
            CarrierPhase = carrierPhase;
            Look = look;
        }

        /// <summary>Open chairs beside a run, or a gondola's cabins climbing from a town.</summary>
        public LiftKind Kind { get; }

        /// <summary>The run track the line stands beside.</summary>
        public int Track { get; }

        /// <summary>Chairlift: the top run segment of its piece. Gondola: the town cycle it climbs from.</summary>
        public int Key { get; }

        /// <summary>+1 or -1: the side of the run's base x the line stands on.</summary>
        public int Side { get; }

        /// <summary>World x of the line's centre; the cables run at X +- Gauge.</summary>
        public double X { get; }

        /// <summary>World z of the top terminal (the uphill end).</summary>
        public double TopZ => _supportZ[0];

        /// <summary>World z of the bottom terminal.</summary>
        public double BottomZ => _supportZ[_supportZ.Length - 1];

        /// <summary>Its length down the slope (m).</summary>
        public double Length => BottomZ - TopZ;

        /// <summary>Half the distance between the two cables (2.5 chairs, 3.0 gondolas).</summary>
        public double Gauge => Kind == LiftKind.Gondola ? LiftLayout.GondolaGauge : LiftLayout.ChairGauge;

        /// <summary>Support z, increasing: [0] the top terminal, [Count - 1] the bottom terminal, towers between.</summary>
        public IReadOnlyList<double> SupportZ => _supportZ;

        /// <summary>Spans between supports (SupportZ.Count - 1).</summary>
        public int Spans => _supportZ.Length - 1;

        /// <summary>Spans (j, between SupportZ[j] and SupportZ[j + 1]) with a lift kicker; span 0 is the station ramp.</summary>
        public IReadOnlyList<int> KickerSpans => _kickerSpans;

        /// <summary>The cable the carriers climb (towards smaller z): X + Side * Gauge, the side away from the run.</summary>
        public double UpCableX => X + Side * Gauge;

        /// <summary>The cable the carriers come down: X - Side * Gauge, the side towards the run.</summary>
        public double DownCableX => X - Side * Gauge;

        /// <summary>Centre x of the lift kickers: under the up cable, so a grinder meets the chairs head-on.</summary>
        public double KickerX => UpCableX;

        /// <summary>World z of the lip of the kicker on span j (SupportZ[j] + 16 chairs, + 18 gondolas).</summary>
        public double KickerLipZ(int span)
        {
            return _supportZ[span] + (Kind == LiftKind.Gondola ? LiftLayout.GondolaLipAfter : LiftLayout.ChairLipAfter);
        }

        /// <summary>The kickers' entry-to-lip length (a Medium kicker under chairs, a Large one under gondolas).</summary>
        public double KickerZLip => Kind == LiftKind.Gondola ? LiftLayout.LargeZLip : LiftLayout.MedZLip;

        /// <summary>The kickers' body half width across the slope, flares included.</summary>
        public double KickerBodyHalf => Kind == LiftKind.Gondola ? LiftLayout.LargeBodyHalf : LiftLayout.MedBodyHalf;

        /// <summary>Metres between carriers along the cable loop (48 chairs, 80 gondolas).</summary>
        public double CarrierSpacing => Kind == LiftKind.Gondola ? LiftLayout.GondolaCarrierSpacing : LiftLayout.ChairCarrierSpacing;

        /// <summary>Carrier speed along the loop, m/s (2.5 chairs, 5 gondolas).</summary>
        public double CarrierSpeed => Kind == LiftKind.Gondola ? LiftLayout.GondolaCarrierSpeed : LiftLayout.ChairCarrierSpeed;

        /// <summary>Where the carriers start on the loop, 0 to 1 of a spacing.</summary>
        public double CarrierPhase { get; }

        /// <summary>The paint variant, 0 to 3.</summary>
        public int Look { get; }

        /// <summary>True when world (x, z) is on the line's cut, its station pads or its kicker footprints (pads and kickers grown by grow).</summary>
        internal bool Reserves(double x, double z, double pad, double kickerGrow)
        {
            if (z < TopZ - pad || z > BottomZ + pad) return false;
            double ax = x - X;
            if (ax < 0) ax = -ax;
            if (ax <= LiftLayout.CutHalfWidth) return true;
            if (ax <= pad && ((z - TopZ <= pad && TopZ - z <= pad) || (z - BottomZ <= pad && BottomZ - z <= pad))) return true;

            double half = KickerBodyHalf + LiftLayout.KickerMargin + kickerGrow;
            double kx = x - KickerX;
            if (kx < 0) kx = -kx;
            if (kx > half) return false;
            for (int k = 0; k < _kickerSpans.Length; k++)
            {
                double lip = KickerLipZ(_kickerSpans[k]);
                if (z >= lip - KickerZLip - LiftLayout.KickerRunUp - kickerGrow && z <= lip + LiftLayout.KickerLandKeep + kickerGrow) return true;
            }
            return false;
        }
    }
}
