using System;
using System.Collections.Generic;

namespace Shredsquatch.Terrain
{
    /// <summary>
    /// Where the little A-frame cabins stand, always near trees: three beside the start, one or two in about half of
    /// the gaps the forest leaves beside the groomed runs, a small one here and there between the tunnels of the tree
    /// line, and a row on one of each frozen lake's two points. Every one turns its lit gable up the hill and
    /// toward where the riders come by. (The snowed-in A-frames that are ridden as ramps are StructureLayout's.)
    ///
    /// Placed after everything but the crags: a cabin goes only where every other layout leaves the ground free, and
    /// only CragLayout and the scattered things (TerrainFeatures.IsReserved, BlocksPark) give way to it. It must
    /// not ask any of those three. A pure function of the seed, the settings and the place on the course, worked out
    /// once to a cell and kept.
    /// </summary>
    public static class AFrameLayout
    {
        /// <summary>The cells the answers are kept in (m).</summary>
        public const double Cell = 128;

        /// <summary>Scattered things keep this far off (IsReserved), and this much further in front, so that the glass is seen; park lines keep ParkKeepOff (m).</summary>
        public const double KeepOff = 3, FrontKeepOff = 7, ParkKeepOff = 12;

        /// <summary>The free ground a cabin needs round it (m).</summary>
        public const double Room = 2.5;

        /// <summary>The share of the glades that have a cabin, and of those the share that have two.</summary>
        public const double GladeChance = 0.6, PairChance = 0.34;

        /// <summary>From a groomed run's middle to the nearest thing built at a cabin (m): past the things on the run's margin.</summary>
        public const double RunClear = 22.5;

        /// <summary>The share of the tree line's seams (CourseMap.TryGetSeam) that have one.</summary>
        public const double SeamChance = 0.35;

        /// <summary>One cabin of the lake's row to this many metres of its area.</summary>
        public const double LakeRoom = 22;

        /// <summary>The ground under a cabin falls no more than this (m).</summary>
        public const double MostFall = 4.2;

        public const int SaltOn = 475, SaltPlace = 476, SaltLook = 477, SaltTurn = 478;

        // The hashes' second number starts here for each place, so that no two places share a roll
        private const int HamletRow = -100, SeamRow = 1 << 24, LakeRow = 1 << 25;

        private const int MemoLimit = 20000, MemoCount = 4;
        private static readonly AFrameCabin[] None = new AFrameCabin[0];

        private sealed class Memo
        {
            public LayoutKey Of;
            public readonly Dictionary<long, AFrameCabin[]> Cells = new Dictionary<long, AFrameCabin[]>();
        }

        private static readonly object Gate = new object();
        private static readonly List<Memo> Memos = new List<Memo>();
        private static readonly List<AFrameCabin> _found = new List<AFrameCabin>();     // under Gate, as the next
        private static readonly List<LakeArea> _areas = new List<LakeArea>();

        /// <summary>Whether the settings have A-frames.</summary>
        public static bool Enabled(TerrainFeatureSettings s) => s != null && s.Enabled && s.AFrames;

        /// <summary>Adds the cabins whose middle lies in the course rectangle [minX, maxX) x [minZ, maxZ) to output (not cleared first).</summary>
        public static void InRect(int seed, TerrainFeatureSettings s, double minX, double minZ, double maxX, double maxZ, List<AFrameCabin> output)
        {
            if (output == null || !Enabled(s) || !(maxX > minX) || !(maxZ > minZ)) return;
            if (maxX - minX > 1e5 || maxZ - minZ > 1e5 || Math.Abs(minX) > 1e7 || Math.Abs(minZ) > 1e7) return;

            lock (Gate)
            {
                Memo memo = MemoFor(seed, s);
                for (int j = CellOf(minZ); j <= CellOf(maxZ); j++)
                {
                    for (int i = CellOf(minX); i <= CellOf(maxX); i++)
                    {
                        foreach (AFrameCabin c in At(memo, seed, s, i, j))
                        {
                            if (c.X >= minX && c.X < maxX && c.Z >= minZ && c.Z < maxZ) output.Add(c);
                        }
                    }
                }
            }
        }

        /// <summary>True on a cabin with its deck, or within margin of one (at most 40): what keeps riders, creatures and pickups out of them asks this.</summary>
        public static bool Blocks(int seed, TerrainFeatureSettings s, double x, double z, double margin) => Covers(seed, s, x, z, margin, 0);

        /// <summary>True where scattered things must not stand: at a cabin, close round it and before its glass. Part of TerrainFeatures.IsReserved.</summary>
        public static bool IsReserved(int seed, TerrainFeatureSettings s, double x, double z) => Covers(seed, s, x, z, KeepOff, FrontKeepOff);

        /// <summary>IsReserved with more room: park lines keep off. Part of TerrainFeatures.BlocksPark.</summary>
        public static bool BlocksPark(int seed, TerrainFeatureSettings s, double x, double z) => Covers(seed, s, x, z, ParkKeepOff, 0);

        private static bool Covers(int seed, TerrainFeatureSettings s, double x, double z, double margin, double front)
        {
            if (!Enabled(s) || !(Math.Abs(x) < 1e7) || !(z > -100) || !(z < 1e7)) return false;

            margin = Math.Max(0, Math.Min(40, margin));
            double side = MostReach + margin + front;
            lock (Gate)
            {
                Memo memo = MemoFor(seed, s);
                for (int j = CellOf(z - side); j <= CellOf(z + side); j++)
                {
                    for (int i = CellOf(x - side); i <= CellOf(x + side); i++)
                    {
                        AFrameCabin[] cabins = At(memo, seed, s, i, j);
                        for (int k = 0; k < cabins.Length; k++) if (cabins[k].Distance(x, z, front) <= margin) return true;
                    }
                }
            }
            return false;
        }

        /// <summary>From a cabin's middle to its furthest corner, the largest cabin's (m).</summary>
        public static readonly double MostReach = AFrameCabin.ReachOf(AFrameCabin.Sizes - 1);

        /// <summary>True when the convex polygon (course x0, z0, x1, z1, ...) comes within margin of a cabin: a park kicker tests its whole landing.</summary>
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
            if (!(maxX - minX < 2000) || !(maxZ - minZ < 2000) || !(Math.Abs(minX) < 1e7) || !(Math.Abs(minZ) < 1e7)) return false;

            double side = MostReach + margin;
            lock (Gate)
            {
                Memo memo = MemoFor(seed, s);
                for (int j = CellOf(minZ - side); j <= CellOf(maxZ + side); j++)
                {
                    for (int i = CellOf(minX - side); i <= CellOf(maxX + side); i++)
                    {
                        foreach (AFrameCabin c in At(memo, seed, s, i, j))
                        {
                            double[] outline = c.Outline();
                            if (!Crag.Parted(outline, polygon, margin) && !Crag.Parted(polygon, outline, margin)) return true;
                        }
                    }
                }
            }
            return false;
        }

        /// <summary>
        /// Something runs from (fromX, fromZ) for (toX, toZ), any way across the hill, and a cabin stands on the straight line: true with
        /// a place beside it to run for first, on the side that is less far round. False when the way is free, and
        /// for who is at the cabin already or runs for somebody who is.
        /// </summary>
        public static bool TryWayRound(int seed, TerrainFeatureSettings s, double fromX, double fromZ, double toX, double toZ, out double x, out double z)
        {
            x = toX;
            z = toZ;
            double dx = toX - fromX, dz = toZ - fromZ, far = Math.Sqrt(dx * dx + dz * dz);
            if (!Enabled(s) || !(far > 1) || !(Math.Abs(fromX) < 1e7) || !(Math.Abs(fromZ) < 1e7) || !(far < 1e6)) return false;
            dx /= far;
            dz /= far;

            double ahead = Math.Min(far, LookAhead), endX = fromX + dx * ahead, endZ = fromZ + dz * ahead, side = MostReach + WayClear, nearest = double.MaxValue, otherX = toX, otherZ = toZ;
            lock (Gate)
            {
                Memo memo = MemoFor(seed, s);
                for (int j = CellOf(Math.Min(fromZ, endZ) - side); j <= CellOf(Math.Max(fromZ, endZ) + side); j++)
                {
                    for (int i = CellOf(Math.Min(fromX, endX) - side); i <= CellOf(Math.Max(fromX, endX) + side); i++)
                    {
                        AFrameCabin[] cabins = At(memo, seed, s, i, j);
                        for (int k = 0; k < cabins.Length; k++)
                        {
                            AFrameCabin c = cabins[k];
                            double along = (c.X - fromX) * dx + (c.Z - fromZ) * dz, off = (c.X - fromX) * dz - (c.Z - fromZ) * dx, reach = c.Reach;
                            if (along <= 0 || along >= Math.Min(nearest, ahead) || Math.Abs(off) >= reach + Brush) continue;
                            if (c.Distance(toX, toZ) < Brush) continue;
                            nearest = along;

                            // Off to the side of the middle that the line passes on already
                            double way = off > 0 ? -1 : 1;
                            x = c.X + way * dz * (reach + WayClear);
                            z = c.Z - way * dx * (reach + WayClear);
                            otherX = c.X - way * dz * (reach + WayClear);
                            otherZ = c.Z + way * dx * (reach + WayClear);
                        }
                    }
                }
            }
            if (!(nearest < double.MaxValue)) return false;

            // Cabins stand in twos: not that way when a corner or the neighbour is in it, but a little further out on the same side, so that nobody
            // turns back and forth before a corner, or round the other side or, where that is no better, further out
            double outX = Wider * (x - otherX), outZ = Wider * (z - otherZ);
            for (int k = 0; k <= WiderTries; k++)
            {
                if (!Walks(seed, s, fromX, fromZ, x + k * outX, z + k * outZ)) continue;
                x += k * outX;
                z += k * outZ;
                return true;
            }
            if (Walks(seed, s, fromX, fromZ, otherX, otherZ))
            {
                x = otherX;
                z = otherZ;
                return true;
            }
            x += outX;
            z += outZ;
            return true;
        }

        // Is the straight way to a place beside a cabin free?
        private static bool Walks(int seed, TerrainFeatureSettings s, double fromX, double fromZ, double toX, double toZ)
        {
            double dx = toX - fromX, dz = toZ - fromZ;
            int steps = (int)Math.Ceiling(Math.Sqrt(dx * dx + dz * dz) / 1.5);
            for (int k = 1; k <= steps; k++)
            {
                if (Blocks(seed, s, fromX + dx * k / steps, fromZ + dz * k / steps, 0.3)) return false;
            }
            return true;
        }

        // How far ahead TryWayRound looks, how much room it leaves, and how close a line may pass (m)
        private const double LookAhead = 60, WayClear = 2.5, Brush = 1;

        // Round a corner that is in the way both sides, this much of the way across further out
        private const double Wider = 0.25;

        // ...or, with that way free, one or two times as much on the side it is on
        private const int WiderTries = 2;

        private static int CellOf(double at) => (int)Math.Floor(at / Cell);

        #region Placing

        // The cabins whose middle lies in a cell. Under Gate
        private static AFrameCabin[] At(Memo memo, int seed, TerrainFeatureSettings s, int i, int j)
        {
            if (j < 0 || j > 80000 || Math.Abs(i) > 80000) return None;
            long key = ((long)i << 32) | (uint)j;
            if (memo.Cells.TryGetValue(key, out AFrameCabin[] cabins)) return cabins;

            _found.Clear();
            var cell = new Rect { MinX = i * Cell, MinZ = j * Cell };
            Hamlet(seed, s, in cell);
            Glades(seed, s, in cell);
            Seams(seed, s, in cell);
            LakeRows(seed, s, in cell);
            cabins = _found.Count == 0 ? None : _found.ToArray();
            if (memo.Cells.Count >= MemoLimit) memo.Cells.Clear();
            memo.Cells[key] = cabins;
            return cabins;
        }

        private struct Rect
        {
            public double MinX, MinZ;
            public bool Holds(double x, double z) => x >= MinX && x < MinX + Cell && z >= MinZ && z < MinZ + Cell;
        }

        // The three by the start, a size each: the nearest on the left, clear of the start lane
        private static readonly double[] HamletX = { -41, 40, 51 }, HamletZ = { 70, 96, 132 };

        private static void Hamlet(int seed, TerrainFeatureSettings s, in Rect cell)
        {
            if (cell.MinZ >= 256) return;
            int first = Look(seed, 0, HamletRow, 30);
            for (int k = 0; k < HamletX.Length; k++)
            {
                double x = HamletX[k] + 4 * U(seed, 0, HamletRow - k, SaltPlace) - 2, z = HamletZ[k] + 12 * U(seed, 1, HamletRow - k, SaltPlace) - 6;
                if (!cell.Holds(x, z)) continue;
                var c = new AFrameCabin { X = x, Z = z, Size = (first + k) % AFrameCabin.Sizes, Door = (first + 2 * k) % AFrameCabin.Doors, Place = AFramePlace.Hamlet };
                Finish(seed, s, ref c, Toward(x > 0 ? -1 : 1, 40 + 15 * U(seed, 2, HamletRow - k, SaltTurn)), 2, HamletRow - k, in cell);
            }
        }

        private static void Glades(int seed, TerrainFeatureSettings s, in Rect cell)
        {
            if (!RunLayout.Enabled(s) || GlacierLayout.BlocksFeatures(s, cell.MinZ)) return;

            const double block = ForestLayout.GladeBlock;
            double reach = RunLayout.Meander + RunClear + MostReach + 4;
            for (int track = RunLayout.TrackOf(cell.MinX - reach); track <= RunLayout.TrackOf(cell.MinX + Cell + reach); track++)
            {
                for (int n = (int)Math.Floor(cell.MinZ / block); n * block < cell.MinZ + Cell; n++)
                {
                    int index = n / ForestLayout.BlocksPerSide;
                    if (n < 0 || !Groomed(RunLayout.KindOf(seed, s, track, index))) continue;
                    for (int side = -1; side <= 1; side += 2)
                    {
                        int right = side > 0 ? 1 : 0, id = n * 4 + right * 2;
                        if (!ForestLayout.Glade(seed, track, index * 2 + right, n % ForestLayout.BlocksPerSide)) continue;
                        if (U(seed, track, id, SaltOn) >= GladeChance) continue;

                        bool pair = U(seed, track, id + 1, SaltOn) < PairChance;
                        for (int k = 0; k < (pair ? 2 : 1); k++)
                        {
                            // A few places in its gap, and a small one where a larger did not fit
                            int size = SizeOf(seed, track, id + (pair ? 0 : k), pair ? k : 0);
                            for (int t = 0; t < GladeTries; t++)
                            {
                                double along = U(seed, track, id + k + (t << 24), SaltPlace);
                                var c = new AFrameCabin
                                {
                                    Z = (n + 0.5) * block + (pair ? (k == 0 ? -12 : 10) + 4 * along - 1 : 24 * along - 12),
                                    Size = t < GladeTries - 1 ? size : 0, Door = (Look(seed, track, id, 40) + 2 * k) % AFrameCabin.Doors, Place = AFramePlace.Glade
                                };
                                c.X = RunLayout.CentreX(seed, track, c.Z) + side * (RunClear + c.Reach + 4 * U(seed, ~track, id + k + (t << 24), SaltPlace));
                                if (!Finish(seed, s, ref c, Toward(-side, 45 + 15 * U(seed, track, id + k, SaltTurn)), track, id + k, in cell)) continue;
                                break;
                            }
                        }
                    }
                }
            }
        }

        private const int GladeTries = 4;

        private static bool Groomed(RunKind kind) => kind == RunKind.Open || kind == RunKind.Fenced || kind == RunKind.Lit;

        private static void Seams(int seed, TerrainFeatureSettings s, in Rect cell)
        {
            if (!s.Sections || cell.MinZ + Cell < CourseMap.HighCountryZ) return;
            int cycle = CourseMap.CycleOf(cell.MinZ + Cell);
            double start = CourseMap.SectionStart(CourseSection.TreeLine, cycle), length = CourseMap.LengthOf(CourseSection.TreeLine);
            if (start > cell.MinZ + Cell || start + length < cell.MinZ) return;

            int segments = (int)(length / CourseMap.TreeSegmentLength);
            for (int segment = 1; segment < segments; segment++)
            {
                // Close below the clearing, where who crosses it sees the light in the windows
                double z = start + segment * CourseMap.TreeSegmentLength + 0.5 * CourseMap.TreeClearing + CourseMap.SeamClear + 7;
                if (z > cell.MinZ + Cell || z + 30 < cell.MinZ) continue;
                int row = SeamRow + cycle * 16 + segment;
                for (double x = cell.MinX - CourseMap.TreeModuleWidth; x < cell.MinX + Cell + CourseMap.TreeModuleWidth; x += CourseMap.TreeModuleWidth)
                {
                    if (!CourseMap.TryGetSeam(seed, x, z - 6.5, 28, out int module, out double seam) || U(seed, module, row, SaltOn) >= SeamChance) continue;
                    double at = z + 14 * U(seed, module, row, SaltPlace);
                    CourseMap.TryGetSeam(seed, seam, at - 6, 12, out _, out seam);
                    var c = new AFrameCabin { X = seam, Z = at, Size = 0, Door = Look(seed, module, row, AFrameCabin.Doors), Place = AFramePlace.TreeLine };
                    if (!cell.Holds(c.X, c.Z)) continue;
                    Finish(seed, s, ref c, Math.PI + (U(seed, module, row, SaltTurn) - 0.5) * 0.7, module, row, in cell);
                }
            }
        }

        private static void LakeRows(int seed, TerrainFeatureSettings s, in Rect cell)
        {
            if (!LakeLayout.On(s) || !LakeLayout.Reaches(cell.MinZ, cell.MinZ + Cell)) return;
            _areas.Clear();
            LakeLayout.AreasInRect(seed, cell.MinX, cell.MinZ, cell.MinX + Cell, cell.MinZ + Cell, _areas);
            foreach (LakeArea area in _areas)
            {
                if (area.Kind != LakeAreaKind.Cabins) continue;
                int count = (int)Math.Round((area.EndZ - area.StartZ) / LakeRoom), row = LakeRow + area.Cycle * 8, column = area.Lane;
                int first = Look(seed, column, row, 30), side = area.CentreX < LakeLayout.LaneX(area.Lane) ? 1 : -1;
                for (int k = 0; k < count; k++)
                {
                    double x = area.CentreX + 3 * U(seed, column, row + k, SaltPlace) - 1.5, z = area.StartZ + (k + 0.5) * LakeRoom + 3 * U(seed, ~column, row + k, SaltPlace) - 1.5;
                    if (!cell.Holds(x, z)) continue;
                    var c = new AFrameCabin { X = x, Z = z, Size = (first + k) % AFrameCabin.Sizes, Door = (first + 2 * k) % AFrameCabin.Doors, Place = AFramePlace.Lake };
                    Finish(seed, s, ref c, Toward(side, 58 + 14 * U(seed, column, row + k, SaltTurn)), column, row + k, in cell);
                }
            }
        }

        // The way straight up the hill, turned by degrees toward +x (side 1) or -x (-1)
        private static double Toward(int side, double degrees) => Math.PI - side * degrees * (Math.PI / 180);

        private static double U(int seed, int a, int b, int salt) => TerrainFeatures.U01(seed, a, b, salt);

        private static int Look(int seed, int a, int b, int choices) => (int)(TerrainFeatures.Hash(seed, a, b, SaltLook) % (uint)choices);

        // Two of a pair are never of a size
        private static int SizeOf(int seed, int a, int b, int more)
        {
            double u = TerrainFeatures.U01(seed, ~a, b, SaltLook);
            return ((u < 0.45 ? 0 : u < 0.85 ? 1 : 2) + more) % AFrameCabin.Sizes;
        }

        // The rest of a cabin. True if its ground is free; it is this cell's if its middle lies in it
        private static bool Finish(int seed, TerrainFeatureSettings s, ref AFrameCabin c, double yaw, int a, int b, in Rect cell)
        {
            c.Yaw = yaw;
            c.Wood = TerrainFeatures.U01(seed, a, ~b, SaltLook) < 0.65 ? 0 : 1;
            c.Id = unchecked((int)TerrainFeatures.Hash(seed, a, ~b, SaltTurn));
            if (!Fits(seed, s, in c)) return false;
            if (cell.Holds(c.X, c.Z)) _found.Add(c);
            return true;
        }

        // Is all the ground it needs free, and not too steep?
        private static bool Fits(int seed, TerrainFeatureSettings s, in AFrameCabin c)
        {
            double across = 0.5 * c.Width + AFrameCabin.Bank + Room, back = -0.5 * c.Length - AFrameCabin.Bank - Room, front = 0.5 * c.Length + c.Deck + AFrameCabin.Steps + Room;
            const int columns = 4, rows = 6;
            double low = double.MaxValue, high = double.MinValue;
            for (int row = 0; row <= rows; row++)
            {
                for (int column = 0; column <= columns; column++)
                {
                    c.At(across * (2.0 * column / columns - 1), back + (front - back) * row / rows, out double x, out double z);
                    if (!Free(seed, s, c.Place, x, z)) return false;
                    double y = TerrainFeatures.HeightOffset(seed, s, x, z) - CourseMap.Drop(z);
                    low = Math.Min(low, y);
                    high = Math.Max(high, y);
                }
            }
            return high - low <= MostFall + 1;
        }

        // Everything else the course has but the crags, asked one by one, the great rocks with it
        private static bool Free(int seed, TerrainFeatureSettings s, AFramePlace place, double x, double z)
        {
            if (z < 400 && Math.Abs(x) < 24) return false;      // the start lane, and whoever stands beside it
            if (TerrainFeatures.IsReservedByTerrain(seed, s, x, z) || StructureLayout.IsReserved(seed, s, x, z)
                || TownLayout.IsReserved(seed, s, x, z) || LiftLayout.IsReserved(seed, s, x, z)
                || SlalomLayout.IsReserved(seed, s, x, z) || RailLineLayout.IsReserved(seed, s, x, z)
                || RunLayout.ClearsTrees(seed, s, x, z) || GreatRockLayout.IsReserved(seed, s, x, z))
            {
                return false;
            }

            // The lake keeps the row's ground itself
            return place == AFramePlace.Lake || !SectionLayouts.IsReserved(seed, s, x, z);
        }

        #endregion

        // What was worked out for these settings. Under Gate
        private static Memo MemoFor(int seed, TerrainFeatureSettings s)
        {
            LayoutKey key = LayoutKey.For(seed, s);
            for (int k = Memos.Count - 1; k >= 0; k--)
            {
                if (Memos[k].Of.Equals(key)) return Memos[k];
            }
            if (Memos.Count >= MemoCount) Memos.RemoveAt(0);
            var memo = new Memo { Of = key };
            Memos.Add(memo);
            return memo;
        }
    }
}
