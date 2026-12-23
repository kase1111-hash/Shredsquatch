using System;

namespace Shredsquatch.Core
{
    /// <summary>
    /// How far down the mountain a run had come at every moment of it: its pace, and nothing else of it.
    /// The distance is kept every half second (Step) in decimetres, and at the run's end; between those
    /// it is a smooth curve through them, so a rider drawn from it never jerks. It never falls: a run is
    /// as far as its furthest. Made by GhostRecorder, or read back by GhostCodec.
    /// </summary>
    public sealed class GhostTape
    {
        /// <summary>Seconds between two marks.</summary>
        public const double Step = 0.5;

        private const double PerMetre = 10.0;           // marks are decimetres
        private const double ShortestPiece = 0.0005;    // seconds: an end nearer to the last mark than this is on it

        // Two runs that end this near to each other (m) came as far: the mat at the coffee counter, where
        // finished runs end, is 24 m long. Of a short run it is this share
        private const double SameEndMetres = 30.0, SameEndShare = 0.01;
        private const double SameTime = 0.05;           // s: closer than this, neither was quicker

        private readonly int[] _marks;                  // [0] is 0, at the start
        private readonly int _count;
        private readonly int _pieces;                   // stretches of the curve: between marks, and on to the end

        /// <summary>The mode the run was ridden in.</summary>
        public GameMode Mode { get; }

        /// <summary>How far the run came (m).</summary>
        public double Metres { get; }

        /// <summary>How long it took (s).</summary>
        public double Seconds { get; }

        /// <summary>How many marks there are.</summary>
        public int Count => _count;

        /// <param name="marks">Decimetres at 0, Step, 2 * Step...: the first count of them are taken over, not copied.</param>
        /// <param name="milliseconds">When the run ended, at or after the last mark.</param>
        /// <param name="decimetres">Where it ended, no less than the last mark.</param>
        public GhostTape(GameMode mode, int[] marks, int count, long milliseconds, int decimetres)
        {
            if (!IsSound(marks, count, milliseconds, decimetres)) throw new ArgumentException("Not a run", nameof(marks));

            Mode = mode;
            _marks = marks;
            _count = count;
            Seconds = milliseconds / 1000.0;
            Metres = decimetres / PerMetre;
            _pieces = Seconds - (count - 1) * Step > ShortestPiece ? count : count - 1;
        }

        /// <summary>Whether these make a run: at least two moments, starting from nothing and never falling.</summary>
        public static bool IsSound(int[] marks, int count, long milliseconds, int decimetres)
        {
            if (marks == null || count < 1 || count > marks.Length || marks[0] != 0) return false;
            if (milliseconds <= 0 || milliseconds < (count - 1) * (long)(Step * 1000.0)) return false;
            for (int i = 1; i < count; i++)
            {
                if (marks[i] < marks[i - 1]) return false;
            }
            return decimetres >= marks[count - 1] && decimetres > 0;
        }

        /// <summary>The distance at a mark (dm).</summary>
        public int Mark(int index) => _marks[index];

        /// <summary>How far the run had come after this many seconds (m): where it ended, from its end on.</summary>
        public double DistanceAt(double seconds)
        {
            if (!(seconds > 0.0)) return 0.0;
            if (seconds >= Seconds) return Metres;

            int piece = PieceAt(seconds);
            double length = LengthOf(piece);
            double u = (seconds - piece * Step) / length;
            return Curve(piece, length, u);
        }

        /// <summary>How fast it was going then (m/s down the course): 0 before the start and from the end on.</summary>
        public double SpeedAt(double seconds)
        {
            if (!(seconds >= 0.0) || seconds >= Seconds) return 0.0;

            int piece = PieceAt(seconds);
            double length = LengthOf(piece);
            double u = (seconds - piece * Step) / length;
            double rise = Node(piece + 1) - Node(piece);
            double speed = 6.0 * u * (1.0 - u) * rise / length
                + (1.0 + u * (3.0 * u - 4.0)) * Tangent(piece)
                + u * (3.0 * u - 2.0) * Tangent(piece + 1);
            return speed > 0.0 ? speed : 0.0;
        }

        /// <summary>When the run first got this far (s): 0 at the start, never (+Infinity) past where it ended.</summary>
        public double TimeAt(double metres)
        {
            if (!(metres > 0.0)) return 0.0;
            if (metres > Metres) return double.PositiveInfinity;

            // The first piece that ends as far down
            int low = 0, high = _pieces - 1;
            while (low < high)
            {
                int middle = (low + high) / 2;
                if (Node(middle + 1) >= metres) high = middle;
                else low = middle + 1;
            }

            // The curve only rises, so halving finds it
            double length = LengthOf(low);
            double from = 0.0, to = 1.0;
            for (int i = 0; i < 24; i++)
            {
                double middle = 0.5 * (from + to);
                if (Curve(low, length, middle) >= metres) to = middle;
                else from = middle;
            }
            return low * Step + to * length;
        }

        /// <summary>How much further than this one a run has to come to have come further, and not just as far (m).</summary>
        public double SameEnd => Math.Min(SameEndMetres, Metres * SameEndShare);

        /// <summary>
        /// Whether this run is the better one: it came further, or as far (SameEnd) and was quicker to the
        /// last place both of them reached. So of two finished runs the quicker is the better, and not the
        /// one that touched the mat a few metres further on.
        /// </summary>
        public bool Beats(GhostTape other)
        {
            if (other == null) return true;
            double further = Metres - other.Metres;
            if (Math.Abs(further) > Math.Max(SameEnd, other.SameEnd)) return further > 0.0;

            double both = Math.Min(Metres, other.Metres);
            double quicker = other.TimeAt(both) - TimeAt(both);
            return Math.Abs(quicker) > SameTime ? quicker > 0.0 : further > 0.15;
        }

        private int PieceAt(double seconds) => Math.Min((int)(seconds / Step), _pieces - 1);

        private double LengthOf(int piece) => piece < _count - 1 ? Step : Seconds - (_count - 1) * Step;

        // Where a piece starts (m): the marks, and the end after the last of them
        private double Node(int index) => index < _count ? _marks[index] / PerMetre : Metres;

        private double Slope(int piece) => (Node(piece + 1) - Node(piece)) / LengthOf(piece);

        // The speed at a node: between those either side of it (their harmonic mean), and none where one
        // of them stands still. So the curve is smooth, and rises wherever the marks do and nowhere else
        private double Tangent(int node)
        {
            if (node <= 0) return Slope(0);
            if (node >= _pieces) return Slope(_pieces - 1);
            double before = Slope(node - 1), after = Slope(node);
            return before > 0.0 && after > 0.0 ? 2.0 * before * after / (before + after) : 0.0;
        }

        private double Curve(int piece, double length, double u)
        {
            double from = Node(piece), rise = Node(piece + 1) - from;
            double v = 1.0 - u;
            return from + u * u * (3.0 - 2.0 * u) * rise
                + length * u * v * (v * Tangent(piece) - u * Tangent(piece + 1));
        }
    }
}
