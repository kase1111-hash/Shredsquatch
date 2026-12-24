using System;

namespace Shredsquatch.Terrain
{
    /// <summary>
    /// One crevasse: a hole torn in the ice, on the course grid of 4 m quads. Quad (qa, qb) covers x in
    /// [4 qa, 4 qa + 4) and z in [4 qb, 4 qb + 4). Every row of it is open from one edge to the other, and
    /// each row shares at least a quad with the next. The most common, a slot, runs down the fall line: its
    /// edges wander, and the rows at each end close to a quad or two, so it runs out like a crack. Some kinds
    /// (Kind) are torn open in several of these, side by side or one below the other (Piece).
    /// On some slots, one lip stands higher than the other (LipRise, on HighSide).
    /// </summary>
    public struct Crevasse
    {
        /// <summary>How far down the slope a raised lip takes to rise from the crevasse's ends (m)...</summary>
        public const double LipEaseAlong = 48;

        /// <summary>... and how far across it to fall back to the ice around, past LipShelf of its full height (m).</summary>
        public const double LipEaseAcross = 32;
        public const double LipShelf = 4;

        // The rows either side that a raised lip's shoulder is averaged over, so it does not step with the edge (m)
        private const double ShoulderReach = 16;

        public int Column;      // 96 m column of the grid it belongs to
        public int Row;         // row of the grid it belongs to, counted down every ice field in turn (GlacierLayout.PiecesOf)
        public int Left;        // the first quad across (x) of any of its rows
        public int Right;       // one past the last quad across of any of its rows
        public int Width;       // quads across at its widest: a slot's is 3 to 6 (12 to 24 m), a rung's up to 13
        public int Top;         // first quad down the slope (z)
        public int Bottom;      // one past the last quad down the slope

        /// <summary>How much higher the snow stands at one lip than at the other (m): 0, or 1.5 to 4.</summary>
        public double LipRise;

        /// <summary>The side the higher lip is on: 1 for the right (+x), -1 for the left, 0 for neither.</summary>
        public int HighSide;

        /// <summary>Which hole of its cell it is: some cells are torn open in several (GlacierLayout.PiecesOf).</summary>
        public int Piece;

        /// <summary>What it is, or is part of.</summary>
        public CrevasseKind Kind;

        // The open quads of each row, first and end by turns. Shared by every copy of this crevasse: never written to
        private readonly int[] _spans;

        /// <summary>spans holds the open quads [first, end) of every row from top down, two numbers a row. It is kept, not copied.</summary>
        public Crevasse(int column, int row, int top, int[] spans, double lipRise, int highSide,
            CrevasseKind kind = CrevasseKind.Slot, int piece = 0)
        {
            if (spans == null || spans.Length < 2 || (spans.Length & 1) != 0)
                throw new ArgumentException("Two numbers for every row, and at least one row.", nameof(spans));

            Column = column;
            Row = row;
            Top = top;
            Bottom = top + spans.Length / 2;
            LipRise = lipRise;
            HighSide = highSide;
            Kind = kind;
            Piece = piece;
            _spans = spans;

            Left = int.MaxValue;
            Right = int.MinValue;
            Width = 0;
            for (int i = 0; i < spans.Length; i += 2)
            {
                Left = Math.Min(Left, spans[i]);
                Right = Math.Max(Right, spans[i + 1]);
                Width = Math.Max(Width, spans[i + 1] - spans[i]);
            }
        }

        public double MinX => Left * GlacierLayout.Quad;
        public double MaxX => Right * GlacierLayout.Quad;
        public double MinZ => Top * GlacierLayout.Quad;
        public double MaxZ => Bottom * GlacierLayout.Quad;

        /// <summary>The quads [first, end) across that are open in row qb; false when row qb is not in it.</summary>
        public bool TryGetSpan(int qb, out int first, out int end)
        {
            first = end = 0;
            if (_spans == null || qb < Top || qb >= Bottom) return false;

            int i = (qb - Top) * 2;
            first = _spans[i];
            end = _spans[i + 1];
            return true;
        }

        public bool ContainsQuad(int qa, int qb)
        {
            return TryGetSpan(qb, out int first, out int end) && qa >= first && qa < end;
        }

        /// <summary>
        /// The world x of the left (side -1) or right (side 1) edge furthest out of the rows within reach
        /// metres of z, down the slope or up: what a wand or a sign beside the crevasse there must clear.
        /// </summary>
        public double EdgeX(int side, double z, double reach)
        {
            const double q = GlacierLayout.Quad;
            int from = Math.Max(Top, Math.Min(Bottom - 1, (int)Math.Floor((z - reach) / q)));
            int to = Math.Max(Top, Math.Min(Bottom - 1, (int)Math.Floor((z + reach) / q)));
            int edge = side < 0 ? int.MaxValue : int.MinValue;
            for (int qb = from; qb <= to; qb++)
            {
                TryGetSpan(qb, out int first, out int end);
                edge = side < 0 ? Math.Min(edge, first) : Math.Max(edge, end);
            }
            return edge * q;
        }

        /// <summary>Distance from a point to the nearest open quad (0 over the hole), metres.</summary>
        public double Distance(double x, double z)
        {
            return Nearest(x, z, out _, out _);
        }

        /// <summary>Distance from a point to the nearest open quad (0 over the hole) and the point of it that is nearest.</summary>
        public double Nearest(double x, double z, out double nearX, out double nearZ)
        {
            nearX = x;
            nearZ = z;
            if (_spans == null) return double.MaxValue;

            const double q = GlacierLayout.Quad;
            int start = (int)Math.Floor(z / q);
            start = Math.Max(Top, Math.Min(Bottom - 1, start));

            // Outward from the row beside the point, until the rows themselves are further than the best
            double best = double.MaxValue;
            for (int step = 0; ; step++)
            {
                bool any = false;
                for (int side = 0; side < 2; side++)
                {
                    if (step == 0 && side == 1) break;
                    int qb = side == 0 ? start - step : start + step;
                    if (qb < Top || qb >= Bottom) continue;

                    double pz = Math.Max(qb * q, Math.Min((qb + 1) * q, z));
                    double dz = z - pz;
                    if (dz * dz >= best) continue;
                    any = true;

                    int i = (qb - Top) * 2;
                    double px = Math.Max(_spans[i] * q, Math.Min(_spans[i + 1] * q, x));
                    double dx = x - px, d = dx * dx + dz * dz;
                    if (d >= best) continue;
                    best = d;
                    nearX = px;
                    nearZ = pz;
                }
                if (!any) break;
            }
            return Math.Sqrt(best);
        }

        /// <summary>Metres from a point to the crevasse's bounding box (0 inside it): never more than Distance, and quicker.</summary>
        public double BoxDistance(double x, double z)
        {
            double dx = x < MinX ? MinX - x : (x > MaxX ? x - MaxX : 0);
            double dz = z < MinZ ? MinZ - z : (z > MaxZ ? z - MaxZ : 0);
            return Math.Sqrt(dx * dx + dz * dz);
        }

        /// <summary>
        /// How much the raised lip lifts the ice at (x, z), metres: LipRise at the lip itself,
        /// easing to nothing over LipEaseAlong towards both ends and over LipEaseAcross away from the
        /// hole; 0 on the other side. Over the hole, where there is no snow, it runs from corner to
        /// corner of the open quad as the ground's own grid does, and so evenly from one lip to the other.
        /// </summary>
        public double LipRiseAt(double x, double z)
        {
            if (LipRise <= 0 || HighSide == 0 || _spans == null) return 0;
            if (z <= MinZ || z >= MaxZ || x < MinX - LipShelf - LipEaseAcross || x > MaxX + LipShelf + LipEaseAcross) return 0;

            const double q = GlacierLayout.Quad;
            int qa = (int)Math.Floor(x / q), qb = Math.Min(Bottom - 1, (int)Math.Floor(z / q));
            TryGetSpan(qb, out int first, out int end);
            double tx = x / q - qa, tz = z / q - qb;
            if (tx == 0 && tz == 0) return CornerRise(qa, qb);
            if (qa < first || qa >= end)
            {
                bool high = HighSide > 0 ? qa >= end : qa < first;
                return high ? HighGround(x, z) : 0;
            }

            double near = CornerRise(qa, qb) * (1 - tx) + CornerRise(qa + 1, qb) * tx;
            double far = CornerRise(qa, qb + 1) * (1 - tx) + CornerRise(qa + 1, qb + 1) * tx;
            return near + (far - near) * tz;
        }

        // The rise at a corner of the quad grid. A corner on the hole's rim, above or below it, stands at
        // its own lip's height
        private double CornerRise(int qa, int qb)
        {
            if (qb <= Top || qb >= Bottom) return 0;
            TryGetSpan(qb - 1, out int firstAbove, out int endAbove);
            TryGetSpan(qb, out int first, out int end);
            first = Math.Max(first, firstAbove);
            end = Math.Min(end, endAbove);

            int high = HighSide > 0 ? end : first, low = HighSide > 0 ? first : end;
            const double q = GlacierLayout.Quad;
            if ((qa - high) * HighSide >= 0) return HighGround(qa * q, qb * q);
            if ((qa - low) * HighSide <= 0) return 0;
            return HighGround(high * q, qb * q) * (qa - low) / (high - low);
        }

        // The raised ice at (x, z) on the high side
        private double HighGround(double x, double z)
        {
            double along = TerrainFeatures.Smooth(MinZ, MinZ + LipEaseAlong, z)
                * (1 - TerrainFeatures.Smooth(MaxZ - LipEaseAlong, MaxZ, z));
            return LipRise * along * Fall((x - ShoulderAt(z)) * HighSide);
        }

        private static double Fall(double past)
        {
            return 1 - TerrainFeatures.Smooth(LipShelf, LipShelf + LipEaseAcross, past);
        }

        // The high lip's x at z, averaged down the slope so that it bends where the edge itself steps
        private double ShoulderAt(double z)
        {
            const double q = GlacierLayout.Quad;
            int side = HighSide > 0 ? 1 : 0;
            int from = Math.Max(Top, (int)Math.Floor((z - ShoulderReach) / q)), to = Math.Min(Bottom - 1, (int)Math.Floor((z + ShoulderReach) / q));
            double sum = 0, weight = 0;
            for (int qb = from; qb <= to; qb++)
            {
                double w = 1 - Math.Abs((qb + 0.5) * q - z) / ShoulderReach;
                if (w <= 0) continue;
                sum += w * _spans[(qb - Top) * 2 + side] * q;
                weight += w;
            }
            return sum / weight;
        }
    }
}
