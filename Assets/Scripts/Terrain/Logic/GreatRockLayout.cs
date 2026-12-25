using System;
using System.Collections.Generic;

namespace Shredsquatch.Terrain
{
    /// <summary>
    /// Where the great rocks stand (GreatRock): at most one to a cell of half a kilometre, in the bare country between the runs, on the ice
    /// between the crevasses and among the moguls. None on the start's slopes, in the cliffs, the couloir, the town, the resort or the light show, and none
    /// in the other sections, which are full.
    ///
    /// Placed after the structures, lifts, slaloms and long rails, whose ground it leaves alone, and before the A-frames, the crags and the snow belts,
    /// which make room for it: the little rocks move out of the way of the big ones. It never asks those three, or they and it would ask each other for ever.
    /// All that has to keep out of rock asks CragLayout, which asks here as well.
    ///
    /// A pure function of the seed, the settings and the place on the course, kept once worked out. No two next to each other are of one kind.
    /// </summary>
    public static class GreatRockLayout
    {
        /// <summary>The cells' size (m).</summary>
        public const double Cell = 512;

        /// <summary>The longest one is, the longest with its landing, and the furthest it reaches across from its middle (m).</summary>
        public const double MaxLength = 124, MaxDown = 168, MaxReach = 34;

        /// <summary>The widest brim (GreatRock.Brim), which MaxReach counts in (m).</summary>
        public const double MaxBrim = 13;

        /// <summary>The least open snow between two of them (m). The crags keep CragLayout.Apart off.</summary>
        public const double Apart = 60;

        /// <summary>The ground one needs beyond its outline: beside it, above its point and past its lower end (m).</summary>
        public const double RoomAcross = 5, RoomAbove = 16, RoomBelow = 12;

        /// <summary>Scattered things keep this far off, park lines this far.</summary>
        public const double KeepOff = 5, ParkKeepOff = 14;

        public const int SaltGreatRockOn = 540, SaltGreatRockKind = 541, SaltGreatRockX = 542, SaltGreatRockZ = 543, SaltGreatRockSize = 544, SaltGreatRockSide = 545;

        private const int Tries = 24, MemoLimit = 4000, MemoCount = 4;

        // The most the snow may stand higher on one side of a ridden one's upper end than on the other (m), and the least it falls beside one with three steps
        private const double MostTilt = 1.6, TableSlope = 0.155;

        private sealed class Memo
        {
            public LayoutKey Of;
            public readonly Dictionary<long, GreatRock> Raw = new Dictionary<long, GreatRock>(), Built = new Dictionary<long, GreatRock>();
        }

        private static readonly object Gate = new object();
        private static readonly List<Memo> Memos = new List<Memo>();

        /// <summary>Whether the settings have great rocks.</summary>
        public static bool Enabled(TerrainFeatureSettings s) => s != null && s.Enabled && s.GreatRocks;

        /// <summary>The share of cells that try for one.</summary>
        public static double Chance(CragPlace place, double z)
        {
            switch (place)
            {
                case CragPlace.Mountain: return z < 2000 ? 0.45 : z < 5000 ? 0.70 : 0.85;
                case CragPlace.Glacier: return 0.60;
                case CragPlace.Moguls: return 0.85;
                default: return 0;
            }
        }

        /// <summary>
        /// The kind that a cell's rock is: all of them in turn down the hill, and three on from one column to the next, so that all eight
        /// cells round one hold other kinds.
        /// </summary>
        public static GreatRockKind KindOf(int seed, int i, int j)
        {
            int first = (int)(TerrainFeatures.U01(seed, 0, 0, SaltGreatRockKind) * GreatRock.Kinds);
            return (GreatRockKind)((((first + 3 * i + j) % GreatRock.Kinds) + GreatRock.Kinds) % GreatRock.Kinds);
        }

        /// <summary>The great rock whose uphill point lies in cell (i, j), which holds x from i to i + 1 times Cell and z likewise. False where it has none.</summary>
        public static bool TryGet(int seed, TerrainFeatureSettings s, int i, int j, out GreatRock rock)
        {
            rock = default;
            if (!Enabled(s) || !InReach(i, j)) return false;
            lock (Gate)
            {
                rock = At(MemoFor(seed, s), seed, s, i, j);
            }
            return rock.Shape.Length > 0;
        }

        /// <summary>The cell a course x or z lies in.</summary>
        public static int CellOf(double at) => (int)Math.Floor(at / Cell);

        /// <summary>Adds the great rocks whose point lies in the course rectangle [minX, maxX) x [minZ, maxZ) to output (not cleared first).</summary>
        public static void InRect(int seed, TerrainFeatureSettings s, double minX, double minZ, double maxX, double maxZ, List<GreatRock> output)
        {
            if (output == null || !Enabled(s) || !(maxX > minX) || !(maxZ > minZ)) return;
            if (maxX - minX > 1e5 || maxZ - minZ > 1e5 || Math.Abs(minX) > 1e7 || Math.Abs(minZ) > 1e7) return;

            for (int j = CellOf(minZ); j <= CellOf(maxZ); j++)
            {
                for (int i = CellOf(minX); i <= CellOf(maxX); i++)
                {
                    if (!TryGet(seed, s, i, j, out GreatRock rock)) continue;
                    if (rock.Shape.X >= minX && rock.Shape.X < maxX && rock.Shape.Z >= minZ && rock.Shape.Z < maxZ) output.Add(rock);
                }
            }
        }

        /// <summary>True on a great rock or within margin of one (at most 40). The way through a pair is free.</summary>
        public static bool Blocks(int seed, TerrainFeatureSettings s, double x, double z, double margin) => Blocks(seed, s, x, z, margin, false, false);

        /// <summary>Blocks, and the way through a pair as well.</summary>
        public static bool BlocksWithGap(int seed, TerrainFeatureSettings s, double x, double z, double margin) => Blocks(seed, s, x, z, margin, true, false);

        /// <summary>True on all the ground one takes, the way in and the landing with it, or within margin of its rock: what the layouts after this one leave free.</summary>
        public static bool Takes(int seed, TerrainFeatureSettings s, double x, double z, double margin) => Blocks(seed, s, x, z, margin, true, true);

        /// <summary>True where scattered things must not stand.</summary>
        public static bool IsReserved(int seed, TerrainFeatureSettings s, double x, double z) => Takes(seed, s, x, z, KeepOff);

        /// <summary>IsReserved with more room, for park lines.</summary>
        public static bool BlocksPark(int seed, TerrainFeatureSettings s, double x, double z) => Takes(seed, s, x, z, ParkKeepOff);

        private static bool Blocks(int seed, TerrainFeatureSettings s, double x, double z, double margin, bool gap, bool ground)
        {
            if (!Enabled(s) || !(z > CragLayout.FirstZ - 50) || !(Math.Abs(x) < 1e7) || !(z < 1e7)) return false;

            margin = Math.Max(0, Math.Min(40, margin));
            double side = MaxReach + margin, above = Math.Max(margin + MaxBrim, Crag.Approach);
            int i0 = CellOf(x - side), i1 = CellOf(x + side), j0 = CellOf(z - (ground ? MaxDown : MaxLength) - margin), j1 = CellOf(z + above);
            lock (Gate)
            {
                Memo memo = MemoFor(seed, s);
                for (int j = j0; j <= j1; j++)
                {
                    for (int i = i0; i <= i1; i++)
                    {
                        if (!InReach(i, j)) continue;
                        GreatRock rock = At(memo, seed, s, i, j);
                        Crag c = rock.Shape;
                        if (c.Length > 0 && (c.Covers(x, z, ground ? margin + rock.Brim : margin) || gap && c.InGap(x, z, margin) || ground && c.OnRide(x, z, 0))) return true;
                    }
                }
            }
            return false;
        }

        /// <summary>True when the convex polygon (course x0, z0, x1, z1, ...) comes within margin of a great rock.</summary>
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

            double side = MaxReach + margin;
            for (int j = CellOf(minZ - MaxLength - margin); j <= CellOf(maxZ + MaxBrim + margin); j++)
            {
                for (int i = CellOf(minX - side); i <= CellOf(maxX + side); i++)
                {
                    if (TryGet(seed, s, i, j, out GreatRock rock) && rock.Shape.Meets(polygon, margin + rock.Brim)) return true;
                }
            }
            return false;
        }

        /// <summary>Adds the coins that lead over, under and through the great rocks and lie in the course rectangle [minX, maxX) x [minZ, maxZ) to output.</summary>
        public static void CoinsInRect(int seed, TerrainFeatureSettings s, double minX, double minZ, double maxX, double maxZ, List<TerrainFeatures.TrailCoin> output)
        {
            if (output == null || !Enabled(s) || !(maxX > minX) || !(maxZ > minZ)) return;
            if (maxX - minX > 1e5 || maxZ - minZ > 1e5 || Math.Abs(minX) > 1e7 || Math.Abs(minZ) > 1e7) return;

            List<(double Across, double Down)> coins = null;
            for (int j = CellOf(minZ - MaxLength); j <= CellOf(maxZ); j++)
            {
                for (int i = CellOf(minX - MaxReach); i <= CellOf(maxX + MaxReach); i++)
                {
                    if (!TryGet(seed, s, i, j, out GreatRock rock)) continue;
                    if (coins == null) coins = new List<(double, double)>();
                    coins.Clear();
                    rock.Coins(coins);
                    foreach ((double across, double down) in coins)
                    {
                        double x = rock.Shape.X + across, z = rock.Shape.Z + down;
                        if (x >= minX && x < maxX && z >= minZ && z < maxZ) output.Add(new TerrainFeatures.TrailCoin { X = x, Z = z });
                    }
                }
            }
        }

        private static bool InReach(int i, int j) => j >= (int)(CragLayout.FirstZ / Cell) && j < 25000 && Math.Abs(i) < 25000;

        #region Placing

        // The rock of a cell as built: the one it would have, unless it stands too near an earlier cell's (the row above, or to the left)
        private static GreatRock At(Memo memo, int seed, TerrainFeatureSettings s, int i, int j)
        {
            if (!InReach(i, j)) return default;
            long key = Pack(i, j);
            if (memo.Built.TryGetValue(key, out GreatRock built)) return built;

            built = Raw(memo, seed, s, i, j);
            if (built.Shape.Length > 0)
            {
                for (int k = 0; k < 4; k++)
                {
                    int ni = k == 3 ? i - 1 : i - 1 + k, nj = k == 3 ? j : j - 1;
                    if (!InReach(ni, nj)) continue;
                    GreatRock other = Raw(memo, seed, s, ni, nj);
                    Crag a = built.Shape, b = other.Shape;
                    if (b.Length <= 0 || Math.Abs(a.X - b.X) >= a.Side + built.Brim + b.Side + other.Brim + Apart || a.Z >= b.Z + b.Down + Apart || b.Z >= a.Z + a.Down + Apart) continue;
                    built = default;
                    break;
                }
            }
            if (memo.Built.Count >= MemoLimit) memo.Built.Clear();
            memo.Built[key] = built;
            return built;
        }

        // The one a cell would have if no other did
        private static GreatRock Raw(Memo memo, int seed, TerrainFeatureSettings s, int i, int j)
        {
            long key = Pack(i, j);
            if (memo.Raw.TryGetValue(key, out GreatRock rock)) return rock;

            rock = Place(seed, s, i, j);
            if (memo.Raw.Count >= MemoLimit) memo.Raw.Clear();
            memo.Raw[key] = rock;
            return rock;
        }

        private static GreatRock Place(int seed, TerrainFeatureSettings s, int i, int j)
        {
            double roll = TerrainFeatures.U01(seed, i, j, SaltGreatRockOn);
            var rock = new GreatRock { Kind = KindOf(seed, i, j), Side = TerrainFeatures.U01(seed, i, j, SaltGreatRockSide) < 0.5 ? -1 : 1 };
            rock.Shape.Id = unchecked((int)TerrainFeatures.Hash(seed, i, ~j, SaltGreatRockSize));
            double size = TerrainFeatures.U01(seed, i, j, SaltGreatRockSize), shape = TerrainFeatures.U01(seed, ~i, j, SaltGreatRockSize), more = TerrainFeatures.U01(seed, ~i, ~j, SaltGreatRockSize);
            for (int t = 0; t < Tries; t++)
            {
                rock.Shape.Z = (j + TerrainFeatures.U01(seed, i, j * 32 + t, SaltGreatRockZ)) * Cell;
                if (!CragLayout.TryPlace(s, rock.Shape.Z, out rock.Shape.Place) || roll >= Chance(rock.Shape.Place, rock.Shape.Z)) continue;

                rock.Shape.X = (i + TerrainFeatures.U01(seed, i, j * 32 + t, SaltGreatRockX)) * Cell;
                rock.Measure(size, shape, more);
                Crag c = rock.Shape;
                if (GreatRock.IsRidden(rock.Kind))
                {
                    if (!CragLayout.RidesWell(seed, s, in c, MostTilt, out double fall)) continue;
                    if (rock.Kind == GreatRockKind.Table && fall < TableSlope * c.Length) continue;
                }

                // A look at the corners and the middle first: most places fail there
                if (Fits(seed, s, in c, rock.Brim, 32, 2) && Fits(seed, s, in c, rock.Brim, 4, (int)Math.Ceiling((c.Reach + rock.Brim) / 4))) return rock;
            }
            return default;
        }

        // Is all the ground it needs free? Asked every step metres down it, and at so many places to each side
        private static bool Fits(int seed, TerrainFeatureSettings s, in Crag c, double brim, double step, int columns)
        {
            double top = c.Z - RoomAbove, end = c.Z + c.Length + RoomBelow, last = Math.Max(end, c.Z + c.Down), start = 0;
            if (c.Place == CragPlace.Mountain)
            {
                if (last > CragLayout.MountainEnd) return false;
            }
            else
            {
                CourseSpan span = CourseMap.SpanAt(c.Z);
                start = span.Start;
                if (top < span.Start + CragLayout.SectionStart || last > span.End - CragLayout.SectionEnd) return false;
            }

            if (!Free(seed, s, c.Place, c.X, top, end, start, step, columns, c.Reach + brim + RoomAcross, 0)) return false;
            return !(c.Landing > 0) || Free(seed, s, c.Place, c.X + c.LandingX, c.Z + c.LandingFrom, last, start, step, columns, c.LandingHalf, Crag.LandingFan);
        }

        private static bool Free(int seed, TerrainFeatureSettings s, CragPlace place, double x, double from, double to, double start, double step, int columns, double half, double fan)
        {
            int rows = Math.Max(1, (int)Math.Ceiling((to - from) / step));
            for (int row = 0; row <= rows; row++)
            {
                double z = from + (to - from) * row / rows, across = half + fan * (z - from);
                for (int column = -columns; column <= columns; column++)
                {
                    if (!CragLayout.FreeOfTheCourse(seed, s, place, x + column / (double)columns * across, z, z - start)) return false;
                }
            }
            return true;
        }

        #endregion

        #region Memory

        private static long Pack(int i, int j) => ((long)i << 32) | (uint)j;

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

        #endregion
    }
}
