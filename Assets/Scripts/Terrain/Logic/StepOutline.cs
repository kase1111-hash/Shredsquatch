using System;
using System.Collections.Generic;
using Shredsquatch.Art;

namespace Shredsquatch.Terrain
{
    /// <summary>
    /// Turns a wall that steps down between two rows of the snow's 4 m grid into the outline a rock face
    /// is hung on (RockFaceSpec.Line). The lip row may move by whole cells from column to column; the
    /// outline then turns square corners, always standing in front of every sloping triangle of the snow
    /// (each cell is split from its low corner to its high one, so a jog slopes across a whole cell), and
    /// the cap reaches back behind them all.
    ///
    /// A long wall is shared out among chunks by column: each builds [ownFirst, ownLast) and passes at
    /// least Context columns more at each side where the wall goes on, and the pieces meet exactly.
    /// </summary>
    public static class StepOutline
    {
        /// <summary>Which way a stepped wall of snow faces.</summary>
        public enum Facing
        {
            DownSlope,      // toward +z: the lip of a cliff. Columns run along x, rows along z
            East,           // toward +x: the west wall of a gully. Columns run along z, rows along x
            West            // toward -x: the east wall of a gully. Columns run along z, rows along -x
        }

        /// <summary>One grid line across a stepped wall: where the high ground ends on it, and what the rock does there.</summary>
        public struct Column
        {
            /// <summary>
            /// The last grid row at full height, a multiple of 4 m measured toward the way the wall faces:
            /// a world z for DownSlope, a world x for East, a world -x for West.
            /// </summary>
            public double Lip;

            /// <summary>How high rock may rise above the snow at the lip here (0: snow to the edge, ridden over).</summary>
            public float Crest;

            /// <summary>True in a lane riders use: no rock above the lip and only low rubble below it.</summary>
            public bool Clear;
        }

        /// <summary>Metres between grid lines.</summary>
        public const double Cell = CliffStep.Cell;

        /// <summary>The face stands this far (m) in front of the step's foot row, so the cap's edge overhangs the whole step.</summary>
        public const double Proud = 0.35;

        /// <summary>The cap starts this far (m) up from the lip row, on the snow.</summary>
        public const double CapBack = 1;

        /// <summary>Columns a chunk must pass beyond its own at each side where the wall goes on.</summary>
        public const int Context = 2;

        private const double Chamfer = 1;           // cut off each corner that stands out
        private const double CapLift = 0.03;        // the cap's back edge stands this far over the snow
        private const double SteepestLip = 0.6;     // the table is carried on to the edge no steeper than this

        /// <summary>
        /// Fills spec.Line for grid columns first to last (inclusive), drawing those pieces that start at
        /// a column in [ownFirst, ownLast). cells is how many rows the step takes (1, or 2 for a higher
        /// wall). column gives each grid line's lip. snow is the drawn snow's height at world (x, z), in
        /// the same heights as the space the face is built in; spec.OriginX and OriginZ are that space's
        /// origin and must be set. Turns spec.Flip on for a wall that faces east.
        /// </summary>
        public static void Build(RockFaceSpec spec, Facing facing, int first, int last, int ownFirst, int ownLast, int cells,
            Func<int, Column> column, Func<double, double, double> snow)
        {
            if (spec == null) throw new ArgumentNullException(nameof(spec));
            if (column == null) throw new ArgumentNullException(nameof(column));
            if (snow == null) throw new ArgumentNullException(nameof(snow));
            spec.Line.Clear();
            spec.Flip = facing == Facing.East;
            if (last <= first) return;

            var wall = new Wall
            {
                Spec = spec, Way = facing, First = first, OwnFirst = ownFirst, OwnLast = ownLast, Snow = snow,
                Depth = Math.Max(1, cells) * Cell, Columns = new Column[last - first + 1]
            };
            for (int k = first; k <= last; k++) wall.Columns[k - first] = column(k);

            for (int k = first; k < last; k++)
            {
                double front = wall.Front(k), back = wall.Back(k);
                double a = k * Cell;
                if (k == first)
                {
                    wall.Add(k, a, front, a, back);
                }
                else
                {
                    double before = wall.Front(k - 1), backBefore = wall.Back(k - 1);
                    if (before > front)
                    {
                        // The edge steps back up the slope: a corner that stands out, then a side wall
                        double side = a + Proud;
                        wall.Add(k, side - Chamfer, before, a, backBefore);
                        wall.Add(k, side, before - Chamfer, a, backBefore);
                        for (double b = before - Cell; b > front + 0.5; b -= Cell) wall.Add(k, side, b, a, backBefore);
                        wall.Add(k, side, front, a, backBefore);
                    }
                    else if (before < front)
                    {
                        // The edge steps out down the slope: into the corner, then along the side wall
                        double side = a - Proud;
                        wall.Add(k, side, before, a, backBefore);
                        if (back != backBefore) wall.Add(k, side, before, a, back);
                        for (double b = before + Cell; b < front - 0.5; b += Cell) wall.Add(k, side, b, a, back);
                        wall.Add(k, side, front - Chamfer, a, back);
                        wall.Add(k, side + Chamfer, front, a, back);
                    }
                    else if (!wall.RunsOn(k))
                    {
                        wall.Add(k, a, front, a, backBefore);
                    }
                    if (before >= front && back != backBefore) wall.Repeat(k, a, back);
                }
                if (k == last - 1) wall.Add(k, last * Cell, front, last * Cell, back);
            }

            // The last point starts no piece
            RockFaceSpec.Point end = spec.Line[spec.Line.Count - 1];
            end.Draw = false;
            spec.Line[spec.Line.Count - 1] = end;
        }

        private sealed class Wall
        {
            public RockFaceSpec Spec;
            public Facing Way;
            public int First, OwnFirst, OwnLast;
            public double Depth;
            public Column[] Columns;
            public Func<double, double, double> Snow;

            // The line the face stands on and the line the cap starts from, between columns k and k + 1
            public double Front(int k) => Math.Max(Columns[k - First].Lip, Columns[k + 1 - First].Lip) + Depth + Proud;
            public double Back(int k) => Math.Min(Columns[k - First].Lip, Columns[k + 1 - First].Lip) - CapBack;

            // Wide blocks need no point at an odd column where nothing changes: the piece runs on 8 m. The
            // chunks' own edges are even columns, so neighbours leave out the same points
            public bool RunsOn(int k)
            {
                if (Spec.DrawnBlock < 6f || k % 2 == 0 || k == OwnFirst || k == OwnLast) return false;
                int i = k - First;
                if (i < 1 || i + 1 >= Columns.Length || Back(k) != Back(k - 1)) return false;
                return Columns[i - 1].Clear == Columns[i].Clear && Columns[i + 1].Clear == Columns[i].Clear
                    && Columns[i - 1].Crest > 0f == Columns[i].Crest > 0f && Columns[i + 1].Crest > 0f == Columns[i].Crest > 0f;
            }

            // (a, b): along the wall, and toward the way it faces
            private void World(double a, double b, out double x, out double z)
            {
                if (Way == Facing.DownSlope) { x = a; z = b; }
                else { x = Way == Facing.East ? b : -b; z = a; }
            }

            private double SnowAt(double a, double b)
            {
                World(a, b, out double x, out double z);
                return Snow(x, z);
            }

            // The high ground of column k carried on past its lip, on the slope it has there
            private double TableAt(int k, double b)
            {
                int index = Math.Min(Math.Max(k - First, 0), Columns.Length - 1);
                double lip = Columns[index].Lip, a = (index + First) * Cell;
                double at = SnowAt(a, lip);
                double slope = (at - SnowAt(a, lip - Cell)) / Cell;
                slope = Math.Min(Math.Max(slope, -SteepestLip), SteepestLip);
                return at + slope * (b - lip);
            }

            public void Add(int k, double a, double b, double backA, double backB)
            {
                World(a, b, out double x, out double z);
                World(backA, backB, out double backX, out double backZ);

                int left = (int)Math.Floor(a / Cell + 1e-6);
                double t = Math.Max(0, a / Cell - left);
                double lip = TableAt(left, b);
                if (t > 1e-6) lip += (TableAt(left + 1, b) - lip) * t;

                Column here = Columns[k - First], next = Columns[k + 1 - First];
                Spec.Line.Add(new RockFaceSpec.Point
                {
                    X = (float)(x - Spec.OriginX),
                    Z = (float)(z - Spec.OriginZ),
                    LipY = (float)lip,
                    FootY = (float)SnowAt(a, b),
                    BackX = (float)(backX - Spec.OriginX),
                    BackZ = (float)(backZ - Spec.OriginZ),
                    BackY = (float)(SnowAt(backA, backB) + CapLift),
                    Crest = here.Clear || next.Clear ? 0f : Math.Min(here.Crest, next.Crest),
                    Clear = here.Clear || next.Clear,
                    Draw = k >= OwnFirst && k < OwnLast
                });
            }

            // The same point again with the cap starting from somewhere else
            public void Repeat(int k, double backA, double backB)
            {
                RockFaceSpec.Point p = Spec.Line[Spec.Line.Count - 1];
                World(backA, backB, out double x, out double z);
                p.BackX = (float)(x - Spec.OriginX);
                p.BackZ = (float)(z - Spec.OriginZ);
                p.BackY = (float)(SnowAt(backA, backB) + CapLift);
                Spec.Line.Add(p);
            }
        }
    }
}
