using System;
using System.Collections.Generic;

namespace Shredsquatch.Terrain
{
    /// <summary>
    /// Where the crags stand: broken ridges of rock beside the way down, few and low on the forest slopes and
    /// more and higher towards the glacier, then on the ice between the crevasses, among the moguls and the
    /// boulders, behind the trick park's fences and on the banks beside the Alpine Lodge. The cliff section,
    /// the couloir and the tree line are left as they are, and so is the town.
    ///
    /// Placed last of all: a crag goes only where every other layout leaves the ground free, and none of them
    /// knows of it, so nothing on the mountain moves for one. It asks those layouts one by one and never
    /// TerrainFeatures.IsReserved or BlocksPark, which ask this. Crags keep clear of the groomed runs
    /// and stand well apart, so there is open snow on both sides of every one.
    ///
    /// A pure function of the seed, the settings and the place on the course: at most one crag to a cell,
    /// kept once worked out.
    /// </summary>
    public static class CragLayout
    {
        /// <summary>The cells' size (m). Half a terrain chunk, and chunks begin on a cell's edge, so a crag's point is in one chunk only.</summary>
        public const double Cell = 128;

        /// <summary>No crag above this: the start, the bunny hill and the tutorial's snow.</summary>
        public const double FirstZ = 600;

        /// <summary>None ends below this on the mountain: the glacier's warning signs and the way in to it.</summary>
        public const double MountainEnd = 8760;

        /// <summary>In the sections below, none within this of where one begins and ends: the rows of signs stand there.</summary>
        public const double SectionStart = 60, SectionEnd = 95;

        /// <summary>The ground a crag needs beyond its outline: beside it, above its point and past its lower end (m).</summary>
        public const double RoomAcross = 4, RoomAbove = 10, RoomBelow = 8;

        /// <summary>Metres from a groomed run's middle to the ground a crag needs.</summary>
        public const double RunClear = 40;

        /// <summary>Metres from a crevasse, from the trick park's fence and from the middle of the lodge's lane.</summary>
        public const double CrevasseClear = 12, FenceClear = 12, LodgeClear = 105;

        /// <summary>The least gap between two crags (m).</summary>
        public const double Apart = 14;

        /// <summary>Scattered things keep this far off (IsReserved), park lines this far (BlocksPark).</summary>
        public const double KeepOff = 4, ParkKeepOff = 12;

        /// <summary>The longest, widest and highest any crag is (m).</summary>
        public const double MaxLength = 66, MaxHalfWidth = 8.8, MaxHeight = 22;

        /// <summary>The open snow between a crag and the nearest boulder (m).</summary>
        public const double RockGap = 3;

        public const int SaltOn = 380, SaltSize = 381, SaltX = 382, SaltZ = 383, SaltShape = 384;

        private const int Tries = 5;
        private const int MemoLimit = 20000, MemoCount = 4;

        // Small, middling and large: length, half width and height, each a tenth more or less from crag to crag. Length and
        // width are rolled apart, and the widest of a size must still open and close (Crag's spreads) within its shortest
        private static readonly double[] Lengths = { 35, 46, 60 }, HalfWidths = { 4.6, 6.2, 8.0 }, Heights = { 9.5, 14.5, 20 };

        private sealed class Memo
        {
            public Key Of;
            public readonly Dictionary<long, Crag> Raw = new Dictionary<long, Crag>(), Built = new Dictionary<long, Crag>();
        }

        private static readonly object Gate = new object();
        private static readonly List<Memo> Memos = new List<Memo>();

        /// <summary>Whether the settings have crags.</summary>
        public static bool Enabled(TerrainFeatureSettings s) => s != null && s.Enabled && s.Crags;

        /// <summary>The crag whose point lies in cell (i, j), which holds x from i to i + 1 times Cell and z likewise. False where it has none.</summary>
        public static bool TryGet(int seed, TerrainFeatureSettings s, int i, int j, out Crag crag)
        {
            crag = default;
            if (!Enabled(s) || !InReach(i, j)) return false;
            lock (Gate)
            {
                crag = At(MemoFor(seed, s), seed, s, i, j);
            }
            return crag.Length > 0;
        }

        /// <summary>Adds the crags whose point lies in the course rectangle [minX, maxX) x [minZ, maxZ) to output (not cleared first).</summary>
        public static void InRect(int seed, TerrainFeatureSettings s, double minX, double minZ, double maxX, double maxZ, List<Crag> output)
        {
            if (output == null || !Enabled(s) || !(maxX > minX) || !(maxZ > minZ)) return;
            if (maxX - minX > 1e5 || maxZ - minZ > 1e5 || Math.Abs(minX) > 1e7 || Math.Abs(minZ) > 1e7) return;

            int i0 = CellOf(minX), i1 = CellOf(maxX), j0 = CellOf(minZ), j1 = CellOf(maxZ);
            for (int j = j0; j <= j1; j++)
            {
                for (int i = i0; i <= i1; i++)
                {
                    if (!TryGet(seed, s, i, j, out Crag c)) continue;
                    if (c.X >= minX && c.X < maxX && c.Z >= minZ && c.Z < maxZ) output.Add(c);
                }
            }
        }

        /// <summary>True on a crag or within margin of one (at most 40): what keeps riders, creatures and pickups out of the rock asks this.</summary>
        public static bool Blocks(int seed, TerrainFeatureSettings s, double x, double z, double margin)
        {
            if (!Enabled(s) || !(z > FirstZ - 50) || !(Math.Abs(x) < 1e7) || !(z < 1e7)) return false;

            margin = Math.Max(0, Math.Min(40, margin));
            double side = MaxHalfWidth + margin;
            int i0 = CellOf(x - side), i1 = CellOf(x + side), j0 = CellOf(z - MaxLength - margin), j1 = CellOf(z + margin);
            lock (Gate)
            {
                Memo memo = MemoFor(seed, s);
                for (int j = j0; j <= j1; j++)
                {
                    for (int i = i0; i <= i1; i++)
                    {
                        Crag c = At(memo, seed, s, i, j);
                        if (c.Length > 0 && c.Covers(x, z, margin)) return true;
                    }
                }
            }
            return false;
        }

        /// <summary>True where scattered things must not stand: on a crag and close round it. Part of TerrainFeatures.IsReserved.</summary>
        public static bool IsReserved(int seed, TerrainFeatureSettings s, double x, double z) => Blocks(seed, s, x, z, KeepOff);

        /// <summary>IsReserved with more room: park lines keep off. Part of TerrainFeatures.BlocksPark.</summary>
        public static bool BlocksPark(int seed, TerrainFeatureSettings s, double x, double z) => Blocks(seed, s, x, z, ParkKeepOff);

        /// <summary>True when the convex polygon (course x0, z0, x1, z1, ...) comes within margin of a crag: a park kicker tests its whole landing, whose sampled points a crag could stand between.</summary>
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

            double side = MaxHalfWidth + margin;
            for (int j = CellOf(minZ - MaxLength - margin); j <= CellOf(maxZ + margin); j++)
            {
                for (int i = CellOf(minX - side); i <= CellOf(maxX + side); i++)
                {
                    if (TryGet(seed, s, i, j, out Crag c) && c.Meets(polygon, margin)) return true;
                }
            }
            return false;
        }

        /// <summary>
        /// Takes the boulders that stand in or against a crag out of the list: a rider who slides along a crag must
        /// not meet one that pokes out of it. Done as the boulders are built, so the boulder field's own layout is the
        /// same with crags and without.
        /// </summary>
        public static void ClearRocks(int seed, TerrainFeatureSettings s, List<BoulderRock> rocks)
        {
            if (rocks == null || !Enabled(s)) return;
            for (int k = rocks.Count - 1; k >= 0; k--)
            {
                if (Blocks(seed, s, rocks[k].X, rocks[k].Z, rocks[k].Radius + RockGap)) rocks.RemoveAt(k);
            }
        }

        /// <summary>
        /// Something runs from (fromX, fromZ) for (toX, toZ), down the hill, and a crag stands on the straight line:
        /// true with the place to run for first, just clear of the crag's flank on the side that is less far
        /// round, then of its lower end. False when the way is free, and up the hill, where nothing is steered.
        /// </summary>
        public static bool TryWayRound(int seed, TerrainFeatureSettings s, double fromX, double fromZ, double toX, double toZ, out double x, out double z)
        {
            x = toX;
            z = toZ;
            if (!Enabled(s) || !(toZ > fromZ + 1) || !(toZ < 1e7) || !(Math.Abs(fromX) < 1e7) || !(Math.Abs(toX) < 1e7) || !(fromZ > -1e7)) return false;

            double reach = Math.Min(LookAhead, toZ - fromZ), slant = (toX - fromX) / (toZ - fromZ), nearest = double.MaxValue;
            double left = Math.Min(fromX, fromX + slant * reach) - MaxHalfWidth - WayClear, right = Math.Max(fromX, fromX + slant * reach) + MaxHalfWidth + WayClear;
            if (right - left > 2000) return false;
            for (int j = CellOf(fromZ - MaxLength); j <= CellOf(fromZ + reach); j++)
            {
                for (int i = CellOf(left); i <= CellOf(right); i++)
                {
                    if (!TryGet(seed, s, i, j, out Crag c) || c.Z >= nearest || c.Z + c.Length < fromZ || !Crosses(in c, fromX, fromZ, slant, reach)) continue;
                    nearest = c.Z;

                    // Beside it already, it stays on its side; from above, it takes the side the line passes on
                    double shoulder = c.Z + c.HalfWidth / Crag.NoseSpread, hip = c.Z + c.Length - c.HalfWidth / Crag.TailSpread;
                    double at = fromZ > c.Z - 4 ? fromX : fromX + slant * (shoulder - fromZ);
                    int side = at < c.X ? -1 : 1;
                    if (fromZ < hip - 0.5)
                    {
                        x = c.X + side * (c.HalfWidth + WayClear);
                        z = fromZ < shoulder - 1 ? shoulder : hip;
                    }
                    else
                    {
                        x = c.X + side * WayClear;
                        z = c.Z + c.Length + WayClear;
                    }
                }
            }
            return nearest < double.MaxValue;
        }

        // How far ahead TryWayRound looks, how much room it leaves, and how close a line may pass (m)
        private const double LookAhead = 70, WayClear = 3, Brush = 1.5;

        private static bool Crosses(in Crag c, double fromX, double fromZ, double slant, double reach)
        {
            for (double z = Math.Max(fromZ, c.Z); z <= Math.Min(fromZ + reach, c.Z + c.Length); z += 2)
            {
                if (Math.Abs(fromX + slant * (z - fromZ) - c.X) < c.HalfWidthAt(z - c.Z) + Brush) return true;
            }
            return false;
        }

        private static int CellOf(double at) => (int)Math.Floor(at / Cell);

        private static bool InReach(int i, int j) => j >= (int)(FirstZ / Cell) && j < 100000 && Math.Abs(i) < 100000;

        #region Placing

        // The crag of a cell as built (Length 0 for none): the one it would have, unless it stands too near an earlier
        // cell's. Earlier: the row above, or to the left in the same row. Judged on what those cells would have, built or
        // not, so that one cell's answer never hangs on a chain of others
        private static Crag At(Memo memo, int seed, TerrainFeatureSettings s, int i, int j)
        {
            if (!InReach(i, j)) return default;
            long key = Pack(i, j);
            if (memo.Built.TryGetValue(key, out Crag built)) return built;

            built = Raw(memo, seed, s, i, j);
            if (built.Length > 0)
            {
                for (int k = 0; k < 4; k++)
                {
                    int ni = k == 3 ? i - 1 : i - 1 + k, nj = k == 3 ? j : j - 1;
                    if (!InReach(ni, nj)) continue;
                    Crag other = Raw(memo, seed, s, ni, nj);
                    if (other.Length <= 0 || !TooNear(in built, in other)) continue;
                    built = default;
                    break;
                }
            }
            if (memo.Built.Count >= MemoLimit) memo.Built.Clear();
            memo.Built[key] = built;
            return built;
        }

        private static bool TooNear(in Crag a, in Crag b)
        {
            return Math.Abs(a.X - b.X) < a.HalfWidth + b.HalfWidth + Apart && a.Z < b.Z + b.Length + Apart && b.Z < a.Z + a.Length + Apart;
        }

        // The crag a cell would have if no other did
        private static Crag Raw(Memo memo, int seed, TerrainFeatureSettings s, int i, int j)
        {
            long key = Pack(i, j);
            if (memo.Raw.TryGetValue(key, out Crag crag)) return crag;

            crag = Place(seed, s, i, j);
            if (memo.Raw.Count >= MemoLimit) memo.Raw.Clear();
            memo.Raw[key] = crag;
            return crag;
        }

        private static Crag Place(int seed, TerrainFeatureSettings s, int i, int j)
        {
            double roll = TerrainFeatures.U01(seed, i, j, SaltOn);
            if (roll >= MostChance) return default;

            for (int t = 0; t < Tries; t++)
            {
                double z = (j + TerrainFeatures.U01(seed, i, j * 8 + t, SaltZ)) * Cell;
                if (!TryPlace(s, z, out CragPlace place) || roll >= Chance(place, z)) continue;

                int size = Size(place, z, TerrainFeatures.U01(seed, i, j, SaltSize));
                double shape = TerrainFeatures.U01(seed, i, j, SaltShape), more = TerrainFeatures.U01(seed, ~i, j, SaltShape);
                var crag = new Crag
                {
                    X = (i + TerrainFeatures.U01(seed, i, j * 8 + t, SaltX)) * Cell, Z = z,
                    Length = Lengths[size] * (0.9 + 0.2 * shape), HalfWidth = HalfWidths[size] * (0.9 + 0.2 * more), Height = Heights[size] * (1.1 - 0.2 * shape),
                    Id = unchecked((int)TerrainFeatures.Hash(seed, i, ~j, SaltShape)), Place = place
                };
                if (Fits(seed, s, in crag)) return crag;
            }
            return default;
        }

        /// <summary>No place has a crag in more of its cells than this.</summary>
        public const double MostChance = 0.8;

        // The share of cells that try for a crag. More of them on the high slopes, where the trees thin out
        private static double Chance(CragPlace place, double z)
        {
            switch (place)
            {
                case CragPlace.Mountain: return z < 2000 ? 0.18 : z < 5000 ? 0.36 : 0.60;
                case CragPlace.Glacier: return 0.55;
                case CragPlace.Boulders: return 0.50;
                case CragPlace.Moguls: return 0.45;
                case CragPlace.TrickPark: return MostChance;
                default: return 0.65;
            }
        }

        // 0 small, 1 middling, 2 large
        private static int Size(CragPlace place, double z, double roll)
        {
            switch (place)
            {
                case CragPlace.Mountain:
                    if (z < 2000) return 0;
                    return z < 5000 ? (roll < 0.45 ? 0 : roll < 0.90 ? 1 : 2) : (roll < 0.25 ? 0 : roll < 0.68 ? 1 : 2);
                case CragPlace.Boulders:
                case CragPlace.Moguls:
                    return roll < 0.5 ? 0 : 1;
                default:
                    return roll < 0.55 ? 1 : 2;
            }
        }

        // The place z belongs to; false in the sections that have no crags
        private static bool TryPlace(TerrainFeatureSettings s, double z, out CragPlace place)
        {
            place = CragPlace.Mountain;
            if (z < FirstZ) return false;
            if (z < CourseMap.HighCountryZ) return z < MountainEnd;
            if (!s.Sections) return false;
            switch (CourseMap.SectionAt(z))
            {
                case CourseSection.Glacier: place = CragPlace.Glacier; return true;
                case CourseSection.Boulders: place = CragPlace.Boulders; return true;
                case CourseSection.Moguls: place = CragPlace.Moguls; return true;
                case CourseSection.TrickPark: place = CragPlace.TrickPark; return true;
                case CourseSection.Lodge: place = CragPlace.Lodge; return true;
                default: return false;
            }
        }

        // Is all the ground it needs free?
        private static bool Fits(int seed, TerrainFeatureSettings s, in Crag crag)
        {
            double top = crag.Z - RoomAbove, end = crag.Z + crag.Length + RoomBelow, half = crag.HalfWidth + RoomAcross;
            double sectionStart = 0;
            if (crag.Place == CragPlace.Mountain)
            {
                if (end > MountainEnd) return false;
            }
            else
            {
                CourseSpan span = CourseMap.SpanAt(crag.Z);
                sectionStart = span.Start;
                if (top < span.Start + SectionStart || end > span.End - SectionEnd) return false;
            }

            // Close enough together that a long rail's strip cannot slip between two of them
            int rows = (int)Math.Ceiling((end - top) / 4);
            for (int row = 0; row <= rows; row++)
            {
                double z = top + (end - top) * row / rows;
                for (int column = -3; column <= 3; column++)
                {
                    if (!Free(seed, s, crag.Place, crag.X + column / 3.0 * half, z, z - sectionStart)) return false;
                }
            }
            return true;
        }

        // Everything else the course has, asked one by one. v is how far into its section z is
        private static bool Free(int seed, TerrainFeatureSettings s, CragPlace place, double x, double z, double v)
        {
            if (TerrainFeatures.IsReservedByTerrain(seed, s, x, z) || StructureLayout.IsReserved(seed, s, x, z)
                || TownLayout.IsReserved(seed, s, x, z) || LiftLayout.IsReserved(seed, s, x, z)
                || SlalomLayout.IsReserved(seed, s, x, z) || RailLineLayout.IsReserved(seed, s, x, z))
            {
                return false;
            }

            switch (place)
            {
                case CragPlace.Mountain:
                    return !RunLayout.ClearsTrees(seed, s, x, z) && !ForestLayout.NearGroomedCentre(seed, s, x, z, RunClear)
                        && !NearTreeRun(seed, s, x, z);

                case CragPlace.Glacier:
                    return !GlacierLayout.NearCrevasse(seed, s, x, z, CrevasseClear);

                case CragPlace.Boulders:
                    // The creeks, ramps and lines of logs; the boulders where a crag stands are left out as they are built
                    return BoulderFieldLayout.Clear(seed, CourseMap.CycleOf(z), x, v, 2.5);

                case CragPlace.TrickPark:
                    return !SectionLayouts.IsReserved(seed, s, x, z)
                        && Math.Abs(x - CourseMap.LodgeLane(x)) > TrickParkLayout.FenceHalf(v) + FenceClear;

                case CragPlace.Lodge:
                {
                    double across = Math.Abs(x - CourseMap.LodgeLane(x));
                    return across > LodgeClear && across < CourseMap.LodgeLanePitch * 0.5 - LodgeLayout.CrestHalf;
                }

                default:
                    return !SectionLayouts.IsReserved(seed, s, x, z);
            }
        }

        // In or beside a tree run's corridor, whose way round is the trees'
        private static bool NearTreeRun(int seed, TerrainFeatureSettings s, double x, double z)
        {
            int track = RunLayout.TrackOf(x);
            return RunLayout.KindOf(seed, s, track, RunLayout.SegmentOf(z)) == RunKind.TreeRun
                && Math.Abs(x - RunLayout.TreeRunCentreX(seed, track, z)) < RunLayout.TreeRunHalfWidth + RunLayout.TreeRunClearance + 16;
        }

        #endregion

        #region Memory

        private static long Pack(int i, int j) => ((long)i << 32) | (uint)j;

        // What was worked out for these settings. Under Gate
        private static Memo MemoFor(int seed, TerrainFeatureSettings s)
        {
            Key key = Key.For(seed, s);
            for (int k = Memos.Count - 1; k >= 0; k--)
            {
                if (Memos[k].Of.Equals(key)) return Memos[k];
            }
            if (Memos.Count >= MemoCount) Memos.RemoveAt(0);
            var memo = new Memo { Of = key };
            Memos.Add(memo);
            return memo;
        }

        // All the settings the answer hangs on, as they stand
        private struct Key : IEquatable<Key>
        {
            private int _seed, _flags;
            private float _chute, _dropForest, _dropExtreme, _cliffForest, _cliffExtreme, _park, _cabin, _lodge;

            public static Key For(int seed, TerrainFeatureSettings s)
            {
                return new Key
                {
                    _seed = seed,
                    _flags = (s.Rollers ? 1 : 0) | (s.Chutes ? 2 : 0) | (s.Drops ? 4 : 0) | (s.ParkLines ? 8 : 0) | (s.Cliffs ? 16 : 0)
                        | (s.Runs ? 32 : 0) | (s.Glacier ? 64 : 0) | (s.Structures ? 128 : 0) | (s.Relief ? 256 : 0) | (s.Sections ? 512 : 0)
                        | (s.RollerGrowth ? 1024 : 0) | (s.Lifts ? 2048 : 0) | (s.Slalom ? 4096 : 0) | (s.RailLines ? 8192 : 0),
                    _chute = s.ChuteLaneChance, _dropForest = s.DropChanceForest, _dropExtreme = s.DropChanceExtreme,
                    _cliffForest = s.CliffChanceForest, _cliffExtreme = s.CliffChanceExtreme, _park = s.ParkLineChance,
                    _cabin = s.CabinChance, _lodge = s.LodgeChance
                };
            }

            public bool Equals(Key o)
            {
                return _seed == o._seed && _flags == o._flags && _chute == o._chute && _dropForest == o._dropForest
                    && _dropExtreme == o._dropExtreme && _cliffForest == o._cliffForest && _cliffExtreme == o._cliffExtreme
                    && _park == o._park && _cabin == o._cabin && _lodge == o._lodge;
            }

            public override bool Equals(object obj) => obj is Key o && Equals(o);

            public override int GetHashCode() => unchecked(_seed * 397 ^ _flags);
        }

        #endregion
    }
}
