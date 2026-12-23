using System;
using System.Collections.Generic;

namespace Shredsquatch.Terrain
{
    /// <summary>What a snow belt is there for.</summary>
    public enum SnowBeltPlace
    {
        /// <summary>Under every rider's board at the start of a run.</summary>
        Start,

        /// <summary>On the open mountain, below something hard where there is a place for it.</summary>
        Mountain,

        /// <summary>On the snow below the town's last street, before the glacier.</summary>
        Glacier,

        /// <summary>Below the last of the boulders.</summary>
        Boulders,

        /// <summary>On the lake's near bank, for the speed that thin ice asks for.</summary>
        Lake,

        /// <summary>Out of the trees, on the way to the first cliffs.</summary>
        Cliffs,

        /// <summary>Between the trick park's entrance and its first jump.</summary>
        TrickPark,

        /// <summary>Below the Alpine Lodge's terrace.</summary>
        Lodge
    }

    /// <summary>
    /// A snow belt: a moving walkway laid on the snow that runs straight down the course and brings whoever stands on it up to speed.
    /// Its own frame is a metres across (+ toward +x) and b metres down from the top of the moving part.
    /// </summary>
    public struct SnowBelt : IEquatable<SnowBelt>
    {
        /// <summary>The moving part's length and half its width (m).</summary>
        public const double Length = 32, HalfWidth = 2.2;

        /// <summary>The moving part lies at least this far over the snow under it (m).</summary>
        public const double Rise = 0.10;

        /// <summary>The plates that lead onto it and off it, and the slopes down to the snow along its sides (m).</summary>
        public const double Lead = 2.4, Skirt = 1.4;

        /// <summary>The arch: its posts from the middle of the belt and how thick they are, and how far down it stands (at the start: before the rider, not over them).</summary>
        public const double PostAcross = 3.9, PostHalf = 0.3, ArchDown = 1.2, StartArchDown = 14;

        /// <summary>The motor cabin: its middle from the belt's, and half its sides (m).</summary>
        public const double CabinAcross = 6.4, CabinHalf = 0.85;

        /// <summary>The middle of the top of the moving part on the course.</summary>
        public double X, Z;

        /// <summary>The side its motor cabin stands on: 1 toward +x, -1 toward -x.</summary>
        public int Side;

        public SnowBeltPlace Place;

        /// <summary>A number of its own, for its little differences.</summary>
        public int Id;

        /// <summary>Metres down the belt to its arch.</summary>
        public double Arch => Place == SnowBeltPlace.Start ? StartArchDown : ArchDown;

        /// <summary>Metres down the belt to its cabin's middle.</summary>
        public double Cabin => Arch + 1.6;

        /// <summary>True on it (its plates and side slopes too) or at its cabin, or within so many metres: to a side, up the hill of it, down the hill of it.</summary>
        public bool Near(double x, double z, double beside, double above, double below)
        {
            double a = Math.Abs(x - X), b = z - Z;
            if (a <= HalfWidth + Skirt + beside && b >= -Lead - above && b <= Length + Lead + below) return true;
            double cabin = (x - X) * Side - CabinAcross;
            return Math.Abs(cabin) <= CabinHalf + beside && b >= Cabin - CabinHalf - Math.Min(above, 6) && b <= Cabin + CabinHalf + beside;
        }

        /// <summary>True in its cabin or in one of the arch's posts, or within margin of them: all of it that is run into.</summary>
        public bool Solid(double x, double z, double margin)
        {
            double a = (x - X) * Side - CabinAcross, b = z - Z - Cabin;
            if (Math.Abs(a) <= CabinHalf + margin && Math.Abs(b) <= CabinHalf + margin) return true;
            a = Math.Abs(x - X) - PostAcross;
            b = z - Z - Arch;
            return a * a + b * b <= (PostHalf + margin) * (PostHalf + margin);
        }

        /// <summary>The corners of the ground it takes, its cabin too (x0, z0, x1, z1, ...).</summary>
        public double[] Outline()
        {
            const double near = HalfWidth + Skirt, far = CabinAcross + CabinHalf;
            double left = X - (Side < 0 ? far : near), right = X + (Side > 0 ? far : near), top = Z - Lead, bottom = Z + Length + Lead;
            return new[] { left, top, right, top, right, bottom, left, bottom };
        }

        public bool Equals(SnowBelt o) => X == o.X && Z == o.Z && Side == o.Side && Place == o.Place && Id == o.Id;
        public override bool Equals(object obj) => obj is SnowBelt o && Equals(o);
        public override int GetHashCode() => unchecked(X.GetHashCode() * 397 ^ Z.GetHashCode());
    }

    /// <summary>
    /// Where the snow belts lie: one under the rider at every start, one here and there across the mountain in rows (below a drop,
    /// a crag, a cabin's roof or a long rail where there is room), and in the high country where a rider needs speed back: after the
    /// town, below the boulders, on the lake's near bank, before the cliffs, at the trick park's entrance and below the lodge.
    ///
    /// Placed after every other layout, each of them asked one by one; only the scattered things (TerrainFeatures.IsReserved,
    /// BlocksPark) give way to a belt, and it must not ask those two. A pure function of the seed, the settings and
    /// the place on the course, worked out once to a cell and kept.
    /// </summary>
    public static class SnowBeltLayout
    {
        /// <summary>One belt at the most to this many metres across the mountain, and to this many down it.</summary>
        public const double Pitch = 144, RowPitch = 640;

        /// <summary>The first row on the mountain, and the last the high country leaves room for (m down the course).</summary>
        public const double FirstRow = 1050, LastRow = 8300;

        /// <summary>The top of the belt at the start: the rider is put down a little way onto it.</summary>
        public const double StartZ = -4;

        /// <summary>Scattered things keep this far off to the sides, above and below (IsReserved), and park lines this far (BlocksPark) (m).</summary>
        public const double KeepBeside = 4, KeepAbove = 12, KeepBelow = 18, ParkBeside = 9, ParkAbove = 40, ParkBelow = 30;

        /// <summary>The way onto a belt and off it that nothing else may stand in: above and below (m).</summary>
        public const double RunIn = 14, RunOut = 30;

        /// <summary>It is looked for this far below something hard: from and to (m).</summary>
        public const double HelpFrom = 24, HelpTo = 150;

        /// <summary>The ground without its rolling hills falls at least this along a belt, and no more than this across it.</summary>
        public const double LeastFall = 0.03, MostCross = 0.16, MostBend = 0.10;

        public const int SaltPlace = 495, SaltDown = 496, SaltLook = 497;

        private const int Tries = 32, MemoLimit = 20000, MemoCount = 4;

        // The hashes' second number starts here for the high country's rows
        private const int HighRow = 1 << 20;

        private sealed class Memo
        {
            public LayoutKey Of;
            public readonly Dictionary<long, SnowBelt?> Cells = new Dictionary<long, SnowBelt?>();
        }

        private static readonly object Gate = new object();
        private static readonly List<Memo> Memos = new List<Memo>();

        /// <summary>Whether the settings have snow belts.</summary>
        public static bool Enabled(TerrainFeatureSettings s) => s != null && s.Enabled && s.SnowBelts;

        /// <summary>Adds the belts whose top lies in the course rectangle [minX, maxX) x [minZ, maxZ) to output (not cleared first).</summary>
        public static void InRect(int seed, TerrainFeatureSettings s, double minX, double minZ, double maxX, double maxZ, List<SnowBelt> output)
        {
            if (output == null || !Enabled(s) || !(maxX > minX) || !(maxZ > minZ)) return;
            if (maxX - minX > 1e5 || maxZ - minZ > 1e5 || Math.Abs(minX) > 1e7 || Math.Abs(minZ) > 1e7) return;

            lock (Gate)
            {
                Memo memo = null;
                for (int row = 0; TryNextRow(s, minZ, maxZ, ref row, out Row r); row++)
                {
                    if (memo == null) memo = MemoFor(seed, s);
                    r.Columns(minX, maxX, out int first, out int last);
                    for (int column = first; column <= last; column++)
                    {
                        if (!(At(memo, seed, s, in r, column) is SnowBelt b)) continue;
                        if (b.X >= minX && b.X < maxX && b.Z >= minZ && b.Z < maxZ) output.Add(b);
                    }
                }
            }
        }

        /// <summary>True where scattered things must not stand: on a belt, beside it, and on the way onto it and off it. Part of TerrainFeatures.IsReserved.</summary>
        public static bool IsReserved(int seed, TerrainFeatureSettings s, double x, double z) => TryNear(seed, s, x, z, KeepBeside, KeepAbove, KeepBelow, out _);

        /// <summary>IsReserved with more room: park lines keep off. Part of TerrainFeatures.BlocksPark.</summary>
        public static bool BlocksPark(int seed, TerrainFeatureSettings s, double x, double z) => TryNear(seed, s, x, z, ParkBeside, ParkAbove, ParkBelow, out _);

        /// <summary>The belt at (x, z), or that lies within so many metres of it (at most 100): to a side, down the hill of it, up the hill of it (SnowBelt.Near).</summary>
        public static bool TryNear(int seed, TerrainFeatureSettings s, double x, double z, double beside, double above, double below, out SnowBelt belt)
        {
            belt = default;
            if (!Enabled(s) || !(Math.Abs(x) < 1e7) || !(z > -200) || !(z < 1e7)) return false;

            beside = Math.Max(0, Math.Min(100, beside));
            above = Math.Max(0, Math.Min(100, above));
            below = Math.Max(0, Math.Min(100, below));
            const double across = SnowBelt.CabinAcross + SnowBelt.CabinHalf;
            double from = z - SnowBelt.Length - SnowBelt.Lead - below, to = z + SnowBelt.Lead + above;
            int row = 0;
            if (!TryNextRow(s, from, to, ref row, out Row r)) return false;
            lock (Gate)
            {
                Memo memo = MemoFor(seed, s);
                do
                {
                    r.Columns(x - across - beside, x + across + beside, out int first, out int last);
                    for (int column = first; column <= last; column++)
                    {
                        if (!(At(memo, seed, s, in r, column) is SnowBelt b) || !b.Near(x, z, beside, above, below)) continue;
                        belt = b;
                        return true;
                    }
                    row++;
                }
                while (TryNextRow(s, from, to, ref row, out r));
            }
            return false;
        }

        /// <summary>True at a belt's cabin or in a post of its arch, or within margin of them (at most 40): what keeps riders and creatures out of them asks this. The belt itself blocks nobody.</summary>
        public static bool Blocks(int seed, TerrainFeatureSettings s, double x, double z, double margin)
        {
            margin = Math.Max(0, Math.Min(40, margin));
            const double posts = SnowBelt.PostAcross + SnowBelt.PostHalf - SnowBelt.HalfWidth - SnowBelt.Skirt;     // they stand beside the way
            return TryNear(seed, s, x, z, margin + posts, margin, margin, out SnowBelt belt) && belt.Solid(x, z, margin);
        }

        /// <summary>How far over the snow a belt's deck is at (x, z), its plates and side slopes too (m); 0 where there is none: for whoever rides there without a body to stand on it.</summary>
        public static double RiseAt(int seed, TerrainFeatureSettings s, double x, double z)
        {
            if (!TryNear(seed, s, x, z, 0, 0, 0, out SnowBelt belt)) return 0;
            double a = Math.Abs(x - belt.X) - SnowBelt.HalfWidth, b = z - belt.Z, end = Math.Max(-b, b - SnowBelt.Length);
            double on = Math.Min(1 - a / SnowBelt.Skirt, 1 - end / SnowBelt.Lead);
            return SnowBelt.Rise * Math.Max(0, Math.Min(1, on));
        }

        /// <summary>True when the convex polygon (course x0, z0, x1, z1, ...) comes within margin of a belt: a park kicker tests its whole landing.</summary>
        public static bool Meets(int seed, TerrainFeatureSettings s, double[] polygon, double margin)
        {
            if (!Enabled(s) || polygon == null || polygon.Length < 6) return false;

            double minX = double.MaxValue, minZ = double.MaxValue, maxX = double.MinValue, maxZ = double.MinValue;
            for (int k = 0; k + 1 < polygon.Length; k += 2)
            {
                minX = Math.Min(minX, polygon[k]);
                maxX = Math.Max(maxX, polygon[k]);
                minZ = Math.Min(minZ, polygon[k + 1]);
                maxZ = Math.Max(maxZ, polygon[k + 1]);
            }
            const double across = SnowBelt.CabinAcross + SnowBelt.CabinHalf, run = SnowBelt.Length + SnowBelt.Lead;
            var found = new List<SnowBelt>();
            InRect(seed, s, minX - across - margin, minZ - run - margin, maxX + across + margin, maxZ + SnowBelt.Lead + margin, found);
            foreach (SnowBelt belt in found)
            {
                double[] outline = belt.Outline();
                if (!Crag.Parted(outline, polygon, margin) && !Crag.Parted(polygon, outline, margin)) return true;
            }
            return false;
        }

        #region Rows

        // One row of belts across the course
        private struct Row
        {
            public SnowBeltPlace Place;
            public int Id;

            // The middle of its tops and how far from it they may be, and the same across from the middle of a column
            public double Z, Down, Pitch, Across;

            // Before the middle of column 0
            public double Offset;

            public void Columns(double minX, double maxX, out int first, out int last)
            {
                if (Place == SnowBeltPlace.Start)
                {
                    first = 0;
                    last = minX <= Across && maxX >= -Across ? 0 : -1;
                    return;
                }
                first = (int)Math.Ceiling((minX - Offset - Across - 1) / Pitch);
                last = (int)Math.Floor((maxX - Offset + Across + 1) / Pitch);
            }
        }

        private static readonly int MountainRows = 1 + (int)((LastRow - FirstRow) / RowPitch);

        // The high country's rows, by their place in the section: v, down, pitch, across
        private static readonly (SnowBeltPlace Place, CourseSection Section, double V, double Down, double Pitch, double Across)[] High =
        {
            (SnowBeltPlace.Glacier, CourseSection.Glacier, 22, 14, Pitch, 50),
            (SnowBeltPlace.Boulders, CourseSection.Boulders, 912, 10, Pitch, 50),
            (SnowBeltPlace.Lake, CourseSection.Lake, 50, 0, CourseMap.LodgeLanePitch, 8),
            (SnowBeltPlace.Cliffs, CourseSection.Cliffs, 26, 14, Pitch, 50),
            (SnowBeltPlace.TrickPark, CourseSection.TrickPark, 62, 4, CourseMap.LodgeLanePitch, 4),
            (SnowBeltPlace.Lodge, CourseSection.Lodge, 662, 4, CourseMap.LodgeLanePitch, 6)
        };

        // The first row from row on whose tops can lie between minZ and maxZ, and which it is
        private static bool TryNextRow(TerrainFeatureSettings s, double minZ, double maxZ, ref int row, out Row r)
        {
            for (; ; row++)
            {
                if (!TryRow(s, row, maxZ, out r)) return false;
                if (r.Id >= 0 && r.Z - r.Down - 1 <= maxZ && r.Z + r.Down + 1 >= minZ) return true;

                // Whole cycles of the high country above the rectangle
                int past = row - 1 - MountainRows;
                if (past < 0 || past % High.Length != 0) continue;
                int cycle = CourseMap.CycleOf(minZ - 400);
                if (cycle > past / High.Length) row = 1 + MountainRows + cycle * High.Length - 1;
            }
        }

        // Row by row down the course: the start, the mountain's, then the high country's of every cycle. False past maxZ
        private static bool TryRow(TerrainFeatureSettings s, int row, double maxZ, out Row r)
        {
            r = new Row { Id = row, Pitch = Pitch };
            if (row == 0)
            {
                r.Place = SnowBeltPlace.Start;
                r.Z = StartZ;
                return true;
            }
            if (row <= MountainRows)
            {
                r.Place = SnowBeltPlace.Mountain;
                r.Z = FirstRow + (row - 1) * RowPitch;
                r.Down = 110;
                r.Across = 50;
                return r.Z - r.Down <= maxZ;
            }
            if (!s.Sections) return false;

            int cycle = (row - 1 - MountainRows) / High.Length, k = (row - 1 - MountainRows) % High.Length;
            if (cycle > 100000) return false;
            r.Place = High[k].Place;
            r.Id = HighRow + cycle * High.Length + k;
            r.Z = CourseMap.SectionStart(High[k].Section, cycle) + High[k].V;
            r.Down = High[k].Down;
            r.Pitch = High[k].Pitch;
            r.Across = High[k].Across;
            return r.Z - r.Down <= maxZ;
        }

        #endregion

        #region Placing

        // The belt of a row's column, if there is room for one. Under Gate
        private static SnowBelt? At(Memo memo, int seed, TerrainFeatureSettings s, in Row r, int column)
        {
            if (Math.Abs(column) > 80000) return null;
            long key = ((long)column << 32) | (uint)r.Id;
            if (memo.Cells.TryGetValue(key, out SnowBelt? belt)) return belt;

            belt = Find(seed, s, in r, column);
            if (memo.Cells.Count >= MemoLimit) memo.Cells.Clear();
            memo.Cells[key] = belt;
            return belt;
        }

        private static SnowBelt? Find(int seed, TerrainFeatureSettings s, in Row r, int column)
        {
            uint look = TerrainFeatures.Hash(seed, column, r.Id, SaltLook);
            var belt = new SnowBelt { Place = r.Place, Id = unchecked((int)(look >> 1)), Side = (look & 1) == 0 ? -1 : 1 };
            if (r.Place == SnowBeltPlace.Start)
            {
                belt.Z = r.Z;
                return belt;
            }

            double middle = r.Offset + column * r.Pitch;
            if (r.Place == SnowBeltPlace.Lake)
            {
                if (!LakeLayout.On(s) || !LakeLayout.TryArea(seed, CourseMap.CycleOf(r.Z), column, LakeAreaKind.Walkway, 0, out LakeArea area)) return null;
                belt.X = area.CentreX;
                belt.Z = area.StartZ;
                return Fits(seed, s, ref belt) ? belt : (SnowBelt?)null;
            }

            SnowBelt? spare = null;
            for (int t = 0; t < Tries; t++)
            {
                belt.X = Math.Round(middle + r.Across * (2 * TerrainFeatures.U01(seed, column, r.Id + (t << 24), SaltPlace) - 1));
                belt.Z = Math.Round(r.Z + r.Down * (2 * TerrainFeatures.U01(seed, column, r.Id + (t << 24), SaltDown) - 1));

                // On the open mountain one below something hard is better than the first that fits
                bool helps = r.Place != SnowBeltPlace.Mountain || BelowSomethingHard(seed, s, belt.X, belt.Z);
                if ((!helps && spare != null) || !Fits(seed, s, ref belt)) continue;
                if (helps) return belt;
                spare = belt;
            }
            return spare;
        }

        /// <summary>True when a rider who comes straight down to (x, z) has just passed a drop, a crag, a cabin with its roof or the end of a long rail: where riders fall.</summary>
        public static bool BelowSomethingHard(int seed, TerrainFeatureSettings s, double x, double z)
        {
            for (double up = HelpFrom; up <= HelpTo; up += 14)
            {
                if (CragLayout.IsReserved(seed, s, x, z - up) || StructureLayout.IsReserved(seed, s, x, z - up)
                    || RailLineLayout.IsReserved(seed, s, x, z - up) || TerrainFeatures.IsReservedByTerrain(seed, s, x, z - up))
                {
                    return true;
                }
            }
            return false;
        }

        // Is the ground it lies on free, with the way onto it and off it, and even enough? Its cabin goes to the other side where the first is taken
        private static bool Fits(int seed, TerrainFeatureSettings s, ref SnowBelt belt)
        {
            const double half = SnowBelt.HalfWidth + SnowBelt.Skirt + 0.6, run = SnowBelt.Length + SnowBelt.Lead;

            // In the trick park it lies between the entrance's arch and the first jump's gate, both ridden through
            bool park = belt.Place == SnowBeltPlace.TrickPark;
            double before = double.NaN, end = run + (park ? 8 : RunOut);
            for (double b = park ? -6 : -RunIn; b <= end; b += 4)
            {
                for (int k = -2; k <= 2; k++) if (!Free(seed, s, belt.Place, belt.X + k * 0.5 * half, belt.Z + b)) return false;
                if (b < -SnowBelt.Lead - 4 || b > run + 4) continue;
                double fall = (Snow(seed, s, belt.X, belt.Z + b) - Snow(seed, s, belt.X, belt.Z + b + 4)) / 4;
                double cross = (Snow(seed, s, belt.X + half, belt.Z + b) - Snow(seed, s, belt.X - half, belt.Z + b)) / (2 * half);
                if (fall < LeastFall || Math.Abs(cross) > MostCross || Math.Abs(fall - before) > MostBend) return false;
                before = fall;
            }
            for (int turn = 0; turn < 2; turn++)
            {
                if (CabinFits(seed, s, in belt)) return true;
                belt.Side = -belt.Side;
            }
            return false;
        }

        private static bool CabinFits(int seed, TerrainFeatureSettings s, in SnowBelt belt)
        {
            for (double a = -1.6; a <= 1.6; a += 1.6)
            {
                for (double b = -2; b <= 2; b += 2) if (!Free(seed, s, belt.Place, belt.X + belt.Side * (SnowBelt.CabinAcross + a), belt.Z + belt.Cabin + b)) return false;
            }
            return true;
        }

        // The snow without its rolling hills, which only the terrain knows
        private static double Snow(int seed, TerrainFeatureSettings s, double x, double z) => TerrainFeatures.HeightOffset(seed, s, x, z) - CourseMap.Drop(z);

        // Everything else the course has, asked one by one
        private static bool Free(int seed, TerrainFeatureSettings s, SnowBeltPlace place, double x, double z)
        {
            if (TerrainFeatures.IsReservedByTerrain(seed, s, x, z) || StructureLayout.IsReserved(seed, s, x, z)
                || TownLayout.IsReserved(seed, s, x, z) || LiftLayout.IsReserved(seed, s, x, z)
                || SlalomLayout.IsReserved(seed, s, x, z) || RailLineLayout.IsReserved(seed, s, x, z)
                || RunLayout.ClearsTrees(seed, s, x, z) || AFrameLayout.IsReserved(seed, s, x, z)
                || CragLayout.IsReserved(seed, s, x, z))
            {
                return false;
            }

            // The lake, the park and the lodge keep all their ground from scattered things: there, whatever stands on it
            switch (place)
            {
                case SnowBeltPlace.Lake: return !LakeLayout.Blocks(seed, s, x, z);
                case SnowBeltPlace.TrickPark: return !TrickParkLayout.Blocks(seed, s, x, z) && !TrickParkLayout.BlocksRider(seed, s, x, z);
                case SnowBeltPlace.Lodge: return !LodgeLayout.BlocksRider(seed, s, x, z);
                default: return !SectionLayouts.IsReserved(seed, s, x, z);
            }
        }

        #endregion

        // The answers for this seed and these settings: the few asked for last are kept. Under Gate
        private static Memo MemoFor(int seed, TerrainFeatureSettings s)
        {
            LayoutKey key = LayoutKey.For(seed, s);
            for (int i = Memos.Count - 1; i >= 0; i--)
            {
                if (Memos[i].Of.Equals(key)) return Memos[i];
            }

            if (Memos.Count >= MemoCount) Memos.RemoveAt(0);
            var memo = new Memo { Of = key };
            Memos.Add(memo);
            return memo;
        }
    }
}
