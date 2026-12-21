using System;
using Shredsquatch.Terrain;

namespace Shredsquatch.Lifts
{
    /// <summary>
    /// A lift line's cables once the snow under it is known: the height of each support's cable
    /// seat, the sagging cable between them, the carriers going round the loop and the grind lines
    /// along the cables. Supports are seated in order from the top, each once its own snow and its
    /// uphill span's snow are there; a support whose span would sag too near the snow is raised
    /// (only that one: the one above is already fixed). A rider who comes to a long line part way
    /// down finds its top's snow gone: SkipTo starts such a line at a tower instead. Engine-free,
    /// doubles throughout.
    /// </summary>
    public sealed class LiftPath
    {
        /// <summary>A span's sag at its middle, as a share of its length (1.2 m on a 60 m chair span, 2.5 m on a 100 m gondola span).</summary>
        public const double ChairSagRatio = 0.02, GondolaSagRatio = 0.025;
        /// <summary>Chairs: the cable's height on a tower, the most a tower is raised to, on a terminal, and the least clearance under a span.</summary>
        public const double ChairSeat = 9.84, ChairSeatMax = 14.76, ChairTerminalSeat = 5.5, ChairMinClear = 6.5;
        /// <summary>Gondolas: the same.</summary>
        public const double GondolaSeat = 13.0, GondolaSeatMax = 19.0, GondolaTerminalSeat = 7.0, GondolaMinClear = 8.0;
        /// <summary>Metres between the clearance samples along a span.</summary>
        public const double SampleStep = 4;
        /// <summary>The grind lines start this far below the top terminal and stop this far above the bottom one (clear of its housing).</summary>
        public const double TopGap = 2, BottomGap = 6;
        /// <summary>The longest straight piece of a grind line along a cable.</summary>
        public const double MaxPieceLength = 15;
        /// <summary>The most a straight piece may stray from the sagging cable at its middle.</summary>
        public const double MaxChordError = 0.08;

        private readonly double[] _seatY;
        private readonly double[] _groundY;
        private int _first;
        private int _next;

        /// <summary>A path for line, nothing seated yet.</summary>
        public LiftPath(LiftLine line)
        {
            Line = line ?? throw new ArgumentNullException(nameof(line));
            int count = line.SupportZ.Count;
            _seatY = new double[count];
            _groundY = new double[count];

            double length = line.BottomZ - line.TopZ;
            LoopLength = 2 * length + 2 * Math.PI * line.Gauge;
            CarrierCount = Math.Max(1, (int)Math.Round(LoopLength / line.CarrierSpacing));
            CarrierGap = LoopLength / CarrierCount;
        }

        /// <summary>The line this path seats.</summary>
        public LiftLine Line { get; }

        /// <summary>Supports on the line (terminals included).</summary>
        public int SupportCount => _seatY.Length;

        /// <summary>The support the line starts from: 0, the top terminal, unless SkipTo passed it by.</summary>
        public int First => _first;

        /// <summary>The next support to seat. Supports First to Next - 1 have their heights.</summary>
        public int Next => _next;

        /// <summary>How many supports have their heights.</summary>
        public int SeatedCount => _next - _first;

        /// <summary>Every support from First down is seated.</summary>
        public bool Complete => _next == _seatY.Length;

        private bool Gondola => Line.Kind == LiftKind.Gondola;

        /// <summary>The sag of a span as a share of its length.</summary>
        public double SagRatio => Gondola ? GondolaSagRatio : ChairSagRatio;

        /// <summary>The least clearance a span keeps over the snow.</summary>
        public double MinClear => Gondola ? GondolaMinClear : ChairMinClear;

        /// <summary>The cable's height above the snow at a tower, before any raise.</summary>
        public double TowerSeat => Gondola ? GondolaSeat : ChairSeat;

        /// <summary>The most a support is raised to.</summary>
        public double SeatMax => Gondola ? GondolaSeatMax : ChairSeatMax;

        /// <summary>The cable's height above the snow at a terminal, before any raise.</summary>
        public double TerminalSeat => Gondola ? GondolaTerminalSeat : ChairTerminalSeat;

        /// <summary>World y of the cables at support i (seated supports only).</summary>
        public double SeatY(int i) => _seatY[i];

        /// <summary>World y of the snow at support i's foot (seated supports only).</summary>
        public double GroundY(int i) => _groundY[i];

        /// <summary>Support i's cable height above its snow (seated supports only).</summary>
        public double Height(int i) => _seatY[i] - _groundY[i];

        /// <summary>The sag at the middle of span j (between supports j and j + 1).</summary>
        public double Sag(int span)
        {
            return SagRatio * (Line.SupportZ[span + 1] - Line.SupportZ[span]);
        }

        /// <summary>True when support i is a terminal (the first or the last).</summary>
        public bool IsTerminal(int i) => i == 0 || i == _seatY.Length - 1;

        /// <summary>
        /// Start the line at support i, for a line whose top has no snow under it any more. Only
        /// before anything is seated, and never at the bottom terminal: false, changing nothing,
        /// otherwise.
        /// </summary>
        public bool SkipTo(int i)
        {
            if (SeatedCount > 0 || i < 0 || i >= _seatY.Length - 1) return false;
            _first = i;
            _next = i;
            return true;
        }

        /// <summary>
        /// Seat the next support (in order, top to bottom). groundAt gives the snow under any
        /// (x, z). False, changing nothing, while that snow is not loaded or when every support is
        /// seated already.
        /// </summary>
        public bool SeatNext(GroundSampler groundAt)
        {
            if (groundAt == null || _next >= _seatY.Length) return false;

            int i = _next;
            double z = Line.SupportZ[i];
            if (!groundAt(Line.X, z, out double ground)) return false;

            double h = IsTerminal(i) ? TerminalSeat : TowerSeat;
            if (i > _first)
            {
                double z0 = Line.SupportZ[i - 1];
                double y0 = _seatY[i - 1];
                double span = z - z0;
                double sag = SagRatio * span;
                double raise = 0;
                for (double along = SampleStep; along < span; along += SampleStep)
                {
                    double sz = z0 + along;
                    if (!groundAt(Line.UpCableX, sz, out double snowUp) || !groundAt(Line.DownCableX, sz, out double snowDown)) return false;
                    double snow = Math.Max(snowUp, snowDown);

                    // Raising this end by r lifts the cable here by r t: the worst sample sets r
                    double t = along / span;
                    double y = y0 + (ground + h - y0) * t - 4 * sag * t * (1 - t);
                    double need = MinClear - (y - snow);
                    if (need > 0) raise = Math.Max(raise, need / t);
                }
                h = Math.Min(h + raise, Math.Max(h, SeatMax));
            }

            _groundY[i] = ground;
            _seatY[i] = ground + h;
            _next++;
            return true;
        }

        /// <summary>
        /// World y of the cables at z: the parabola y = yA + (yB - yA) t - 4 sag t (1 - t) between
        /// the seated supports round z. NaN outside the seated part. Both cables hang alike.
        /// </summary>
        public double CableY(double z)
        {
            int span = SpanAt(z);
            if (span < 0) return double.NaN;
            double za = Line.SupportZ[span], zb = Line.SupportZ[span + 1];
            double t = (z - za) / (zb - za);
            double sag = SagRatio * (zb - za);
            return _seatY[span] + (_seatY[span + 1] - _seatY[span]) * t - 4 * sag * t * (1 - t);
        }

        /// <summary>CableY for either cable (they hang alike).</summary>
        public double CableY(double z, bool upCable) => CableY(z);

        /// <summary>The seated span (j between supports j and j + 1, both seated) holding z, or -1.</summary>
        public int SpanAt(double z)
        {
            if (SeatedCount < 2 || double.IsNaN(z)) return -1;
            var supports = Line.SupportZ;
            if (z < supports[_first] || z > supports[_next - 1]) return -1;

            int lo = _first, hi = _next - 1;
            while (hi - lo > 1)
            {
                int mid = (lo + hi) >> 1;
                if (supports[mid] <= z) lo = mid;
                else hi = mid;
            }
            return lo;
        }

        #region Carriers

        /// <summary>The length of the cable loop: down one cable, round the bottom wheel, up the other and round the top wheel.</summary>
        public double LoopLength { get; }

        /// <summary>Carriers on the loop: the line's spacing, rounded so they go round evenly.</summary>
        public int CarrierCount { get; }

        /// <summary>The loop distance between carriers (about the line's CarrierSpacing).</summary>
        public double CarrierGap { get; }

        /// <summary>Where carrier k is on the loop at time seconds, from 0 at the top terminal on the down cable.</summary>
        public double CarrierS(int k, double time)
        {
            double s = (Line.CarrierPhase + k) * CarrierGap + Line.CarrierSpeed * time;
            s %= LoopLength;
            if (s < 0) s += LoopLength;
            return s;
        }

        /// <summary>
        /// The z of a carrier at s on the loop, and which cable it rides (up: climbing towards
        /// smaller z). False while it goes round a terminal's wheel (z is then that terminal's).
        /// </summary>
        public bool CarrierAt(double s, out double z, out bool up)
        {
            double top = Line.TopZ, bottom = Line.BottomZ;
            double length = bottom - top;
            double turn = Math.PI * Line.Gauge;
            if (s < 0 || s >= LoopLength || double.IsNaN(s))
            {
                z = top;
                up = false;
                return false;
            }

            if (s < length)
            {
                z = top + s;
                up = false;
                return true;
            }
            s -= length;
            if (s < turn)
            {
                z = bottom;
                up = false;
                return false;
            }
            s -= turn;
            if (s < length)
            {
                z = bottom - s;
                up = true;
                return true;
            }
            z = top;
            up = true;
            return false;
        }

        #endregion

        #region Grind lines

        /// <summary>The most points FillSpanPoints writes for one span.</summary>
        public const int MaxSpanPoints = 32;

        /// <summary>
        /// The grind line along one cable over span j (both its supports seated): straight pieces
        /// of at most MaxPieceLength, short enough to keep within MaxChordError of the sag, from
        /// support j to support j + 1 (TopGap below the top terminal, BottomGap above the bottom
        /// one), lift metres above the cable's centre, in riding order (downhill). xyz receives
        /// x, y, z triples (at least 3 * MaxSpanPoints long). Returns the point count, 0 when the
        /// span is not seated.
        /// </summary>
        public int FillSpanPoints(int span, bool upCable, double lift, double[] xyz)
        {
            if (xyz == null || span < _first || span + 1 >= _next || xyz.Length < 3 * MaxSpanPoints) return 0;

            double za = Line.SupportZ[span], zb = Line.SupportZ[span + 1];
            double length = zb - za;
            if (span == 0) za += TopGap;
            if (span + 1 == _seatY.Length - 1) zb -= BottomGap;
            if (zb - za < 1) return 0;

            // A chord of length h strays sag h^2 / span^2 from a parabola of this sag
            double piece = Math.Min(MaxPieceLength, 0.95 * Math.Sqrt(MaxChordError * length / SagRatio));
            int pieces = Math.Min(MaxSpanPoints - 1, Math.Max(1, (int)Math.Ceiling((zb - za) / piece)));
            double x = upCable ? Line.UpCableX : Line.DownCableX;
            for (int k = 0; k <= pieces; k++)
            {
                double z = za + (zb - za) * k / pieces;
                xyz[3 * k] = x;
                xyz[3 * k + 1] = CableY(z) + lift;
                xyz[3 * k + 2] = z;
            }
            return pieces + 1;
        }

        #endregion
    }
}
