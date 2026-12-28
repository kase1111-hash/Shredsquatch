using System;
using System.Collections.Generic;

namespace Shredsquatch.Terrain
{
    /// <summary>
    /// Where the crags stand: tall rock beside the way down, few and low on the forest slopes and
    /// more and higher towards the glacier, then on the ice between the crevasses, among the moguls and the
    /// boulders, behind the trick park's fences, on the banks beside the Alpine Lodge, between the tunnels of the
    /// tree line and on the frozen lake's points, with an arch to ride through on its near bank. What each looks
    /// like is CragMix's. The cliff section and the couloir are left as they are, and so is the town.
    ///
    /// Placed last of all: a crag goes only where every other layout leaves the ground free, and none of them
    /// knows of it, so nothing on the mountain moves for one. It asks those layouts one by one and never
    /// TerrainFeatures.IsReserved or BlocksPark, which ask this. The great rocks (GreatRockLayout) and the A-frames (AFrameLayout) come before it. Crags keep clear of the groomed runs
    /// and stand well apart, so there is open snow on both sides of every one.
    ///
    /// Everything that must keep out of rock asks here and is answered for the great rocks too: Blocks, BlocksWithGap, IsReserved,
    /// BlocksPark, Meets and TryWayRound, whether the settings have crags or not. TryGet, InRect and CoinsInRect are the crags' alone.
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

        /// <summary>The longest, widest (one leg, to one side) and highest any crag is, and the furthest a pair, or a landing, reaches from its middle (m).</summary>
        public const double MaxLength = 66, MaxHalfWidth = 8.8, MaxHeight = 30, MaxReach = 18.1;

        /// <summary>The longest a crag is with the landing below it (Crag.Down). With Apart less than a cell, or two could meet that never ask each other.</summary>
        public const double MaxDown = 96;

        /// <summary>The coins through a pair: how many, and how far apart down its middle (m).</summary>
        public const int GapCoins = 6;
        public const double GapCoinSpacing = 4;

        /// <summary>The open snow between a crag and the nearest boulder (m).</summary>
        public const double RockGap = 3;

        public const int SaltOn = 380, SaltSize = 381, SaltX = 382, SaltZ = 383, SaltShape = 384;

        // A pair, or a ridden rock with its landing, needs three times the room: after this many tries a small ridge stands there instead
        private const int Tries = 8, PairTries = 5;
        private const int MemoLimit = 20000, MemoCount = 4;

        private sealed class Memo
        {
            public LayoutKey Of;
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

        /// <summary>True on a crag or a great rock, or within margin of one (at most 40): what keeps riders, creatures and pickups out of the rock asks this. The way through a pair is free.</summary>
        public static bool Blocks(int seed, TerrainFeatureSettings s, double x, double z, double margin)
        {
            return GreatRockLayout.Blocks(seed, s, x, z, margin) || Blocks(seed, s, x, z, margin, false, false);
        }

        /// <summary>Blocks, and the way through a pair as well: nothing is built there, and nobody is stood up between two walls.</summary>
        public static bool BlocksWithGap(int seed, TerrainFeatureSettings s, double x, double z, double margin)
        {
            return GreatRockLayout.BlocksWithGap(seed, s, x, z, margin) || Blocks(seed, s, x, z, margin, true, false);
        }

        private static bool Blocks(int seed, TerrainFeatureSettings s, double x, double z, double margin, bool gap, bool landing, double rideMargin = 0)
        {
            if (!Enabled(s) || !(z > FirstZ - 50) || !(Math.Abs(x) < 1e7) || !(z < 1e7)) return false;

            margin = Math.Max(0, Math.Min(40, margin));
            double side = MaxReach + margin;
            int i0 = CellOf(x - side), i1 = CellOf(x + side), j0 = CellOf(z - (landing ? MaxDown : MaxLength) - margin), j1 = CellOf(z + (landing ? Math.Max(margin, Crag.Approach + rideMargin) : margin));
            lock (Gate)
            {
                Memo memo = MemoFor(seed, s);
                for (int j = j0; j <= j1; j++)
                {
                    for (int i = i0; i <= i1; i++)
                    {
                        Crag c = At(memo, seed, s, i, j);
                        if (c.Length > 0 && (c.Covers(x, z, margin) || gap && c.InGap(x, z, margin) || landing && c.OnRide(x, z, rideMargin))) return true;
                    }
                }
            }
            return false;
        }

        /// <summary>True where scattered things must not stand: on a crag, close round it, in the way through a pair and on the landing below a ridden one. Part of TerrainFeatures.IsReserved.</summary>
        public static bool IsReserved(int seed, TerrainFeatureSettings s, double x, double z)
        {
            return GreatRockLayout.IsReserved(seed, s, x, z) || Blocks(seed, s, x, z, KeepOff, true, true);
        }

        /// <summary>IsReserved with more room: park lines keep off. Part of TerrainFeatures.BlocksPark.</summary>
        public static bool BlocksPark(int seed, TerrainFeatureSettings s, double x, double z)
        {
            return GreatRockLayout.BlocksPark(seed, s, x, z) || Blocks(seed, s, x, z, ParkKeepOff, true, true);
        }

        /// <summary>True when the convex polygon (course x0, z0, x1, z1, ...) comes within margin of a crag or of the way through one: a park kicker tests its whole landing, whose sampled points a crag could stand between.</summary>
        public static bool Meets(int seed, TerrainFeatureSettings s, double[] polygon, double margin)
        {
            if (polygon == null || polygon.Length < 6) return false;
            if (GreatRockLayout.Meets(seed, s, polygon, margin)) return true;
            if (!Enabled(s)) return false;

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
        /// Takes the boulders that stand in or against a crag, or on the landing below one, out of the list: a rider who slides along a crag must
        /// not meet one that pokes out of it. Done as the boulders are built, so the boulder field's own layout is the
        /// same with crags and without.
        /// </summary>
        public static void ClearRocks(int seed, TerrainFeatureSettings s, List<BoulderRock> rocks)
        {
            if (rocks == null || !Enabled(s)) return;
            for (int k = rocks.Count - 1; k >= 0; k--)
            {
                if (Blocks(seed, s, rocks[k].X, rocks[k].Z, rocks[k].Radius + RockGap, false, true, rocks[k].Radius)) rocks.RemoveAt(k);
            }
        }

        /// <summary>
        /// Something runs from (fromX, fromZ) for (toX, toZ), down the hill, and a crag or a great rock stands on the straight line:
        /// true with the place to run for first, just clear of the rock's flank on the side that is less far
        /// round, then of its lower end. The legs of a pair are asked one by one, so what runs for the way through keeps to it.
        /// Who is on top of a ridden rock is waited for beside it. False when the way is free, and up the hill, where nothing is steered.
        /// </summary>
        public static bool TryWayRound(int seed, TerrainFeatureSettings s, double fromX, double fromZ, double toX, double toZ, out double x, out double z)
        {
            x = toX;
            z = toZ;
            bool great = GreatRockLayout.Enabled(s);
            if (!great && !Enabled(s) || !(toZ < 1e7) || !(Math.Abs(fromX) < 1e7) || !(Math.Abs(toX) < 1e7) || !(fromZ > -1e7) || !(fromZ < 1e7)) return false;
            if (toZ > fromZ - LookAhead && toZ < fromZ + LookAhead && OnTop(seed, s, toX, toZ, out GreatRock ridden, out _))
            {
                Crag under = ridden.Shape;
                // Down along the flank it is on, no further than the one on top has come. From far above it makes for the rock's full width
                // from the start: the flank by that place is still opening out, and it would have to swing out again
                PassBeside(in under, fromX, fromZ, 0, out x, out z);
                double half = toZ - fromZ > FarAbove ? under.HalfWidth : under.HalfWidthAt(Math.Max(0, Math.Min(under.Length, toZ - under.Z)));
                x = under.X + (x < under.X ? -1 : 1) * (half + WayClear);
                z = toZ;
                return true;
            }
            if (!(toZ > fromZ + 1)) return false;

            double reach = Math.Min(LookAhead, toZ - fromZ), slant = (toX - fromX) / (toZ - fromZ), nearest = double.MaxValue, nearestAt = 0;
            double left = Math.Min(fromX, fromX + slant * reach) - WayClear, right = Math.Max(fromX, fromX + slant * reach) + WayClear;
            if (right - left > 2000) return false;
            if (great)
            {
                for (int j = GreatRockLayout.CellOf(fromZ - GreatRockLayout.MaxLength); j <= GreatRockLayout.CellOf(fromZ + reach); j++)
                {
                    for (int i = GreatRockLayout.CellOf(left - GreatRockLayout.MaxReach); i <= GreatRockLayout.CellOf(right + GreatRockLayout.MaxReach); i++)
                    {
                        if (GreatRockLayout.TryGet(seed, s, i, j, out GreatRock rock)) Round(in rock.Shape, fromX, fromZ, slant, reach, ref nearest, ref nearestAt, ref x, ref z);
                    }
                }
            }
            if (!Enabled(s)) return nearest < double.MaxValue;
            for (int j = CellOf(fromZ - MaxLength); j <= CellOf(fromZ + reach); j++)
            {
                for (int i = CellOf(left - MaxReach); i <= CellOf(right + MaxReach); i++)
                {
                    if (TryGet(seed, s, i, j, out Crag crag)) Round(in crag, fromX, fromZ, slant, reach, ref nearest, ref nearestAt, ref x, ref z);
                }
            }
            return nearest < double.MaxValue;
        }

        // One rock on the line, if it is met before the nearest so far: the place beside it
        private static void Round(in Crag crag, double fromX, double fromZ, double slant, double reach, ref double nearest, ref double nearestAt, ref double x, ref double z)
        {
            if (crag.Z > nearest || crag.Z + crag.Length < fromZ) return;
            for (int k = 0; k < crag.Legs; k++)
            {
                // The legs of a pair begin side by side: the one that the line meets first
                Crag c = crag.Leg(k);
                if (!Crosses(in c, fromX, fromZ, slant, reach, out double met) || c.Z >= nearest && met >= nearestAt) continue;
                nearest = c.Z;
                nearestAt = met;
                PassBeside(in c, fromX, fromZ, slant, out x, out z);
            }
        }

        /// <summary>
        /// The deck of the ridden rock at (x, z), a crag's or a great rock's: what stands there on snow, which gives the drawn snow's height at a course (x, z).
        /// at: the rock's point, from which the deck's places are counted. False where there is none.
        /// </summary>
        public static bool TryDeck(int seed, TerrainFeatureSettings s, double x, double z, Func<double, double, double> snow, out CragDeck deck, out Crag at)
        {
            deck = null;
            at = default;
            if (snow == null || !(Math.Abs(x) < 1e7) || !(Math.Abs(z) < 1e7) || !OnTop(seed, s, x, z, out GreatRock rock, out bool great)) return false;
            at = rock.Shape;
            deck = great ? rock.DeckOn(snow) : CragDeck.For(in at, snow);
            return true;
        }

        // The ridden rock that (x, z) is on, if any: a great one, or a crag as the shape of one
        private static bool OnTop(int seed, TerrainFeatureSettings s, double x, double z, out GreatRock rock, out bool great)
        {
            rock = default;
            great = false;
            if (GreatRockLayout.Enabled(s))
            {
                for (int j = GreatRockLayout.CellOf(z - GreatRockLayout.MaxLength); j <= GreatRockLayout.CellOf(z); j++)
                {
                    for (int i = GreatRockLayout.CellOf(x - GreatRockLayout.MaxReach); i <= GreatRockLayout.CellOf(x + GreatRockLayout.MaxReach); i++)
                    {
                        if (GreatRockLayout.TryGet(seed, s, i, j, out rock) && rock.Shape.Landing > 0 && rock.Shape.Covers(x, z, 0)) return great = true;
                    }
                }
                rock = default;
            }
            if (!Enabled(s)) return false;
            for (int j = CellOf(z - MaxLength); j <= CellOf(z); j++)
            {
                for (int i = CellOf(x - MaxHalfWidth); i <= CellOf(x + MaxHalfWidth); i++)
                {
                    if (!TryGet(seed, s, i, j, out Crag crag) || !(crag.Landing > 0) || !crag.Covers(x, z, 0)) continue;
                    rock.Shape = crag;
                    return true;
                }
            }
            return false;
        }

        // How far ahead TryWayRound looks, how much room it leaves, how close a line may pass, and from where on the one on top of a rock is far off (m)
        private const double LookAhead = 70, WayClear = 3, Brush = 1.5, FarAbove = 20;

        // The place to run for on the way past one body of rock
        private static void PassBeside(in Crag c, double fromX, double fromZ, double slant, out double x, out double z)
        {
            // Beside it already, it stays on its side; from above, it takes the side the line passes on
            double shoulder = c.Z + c.Shoulder, hip = c.Z + c.Hip;
            double at = fromZ > c.Z - 4 ? fromX : fromX + slant * (shoulder - fromZ);
            int side = at < c.X ? -1 : 1;
            if (fromZ < hip - 0.5)
            {
                x = c.X + side * (c.HalfWidth + WayClear);
                z = fromZ < shoulder - 1 ? shoulder : hip;
            }
            else
            {
                x = c.X + side * (c.Stern + WayClear);
                z = c.Z + c.Length + WayClear;
            }
        }

        private static bool Crosses(in Crag c, double fromX, double fromZ, double slant, double reach, out double met)
        {
            for (met = Math.Max(fromZ, c.Z); met <= Math.Min(fromZ + reach, c.Z + c.Length); met += 2)
            {
                if (Math.Abs(fromX + slant * (met - fromZ) - c.X) < c.HalfWidthAt(met - c.Z) + Brush) return true;
            }
            return false;
        }

        /// <summary>
        /// Adds the coins that lie in the course rectangle [minX, maxX) x [minZ, maxZ) and lead through the arches, the split boulders and the tunnels
        /// to output, GapCoins of them down the middle of each, and those that lead over the ledges and slabs, every CragDeck.CoinSpacing. Their height over the snow is TryDeck's.
        /// </summary>
        public static void CoinsInRect(int seed, TerrainFeatureSettings s, double minX, double minZ, double maxX, double maxZ,
            List<TerrainFeatures.TrailCoin> output)
        {
            if (output == null || !Enabled(s) || !(maxX > minX) || !(maxZ > minZ)) return;
            if (maxX - minX > 1e5 || maxZ - minZ > 1e5 || Math.Abs(minX) > 1e7 || Math.Abs(minZ) > 1e7) return;

            int j0 = CellOf(minZ - MaxLength), j1 = CellOf(maxZ), i0 = CellOf(minX), i1 = CellOf(maxX);
            for (int j = j0; j <= j1; j++)
            {
                for (int i = i0; i <= i1; i++)
                {
                    if (!TryGet(seed, s, i, j, out Crag c) || c.X < minX || c.X >= maxX) continue;
                    if (c.Landing > 0)
                    {
                        for (double z = c.Z + CragDeck.CoinSpacing; z < c.Z + c.Length - 2; z += CragDeck.CoinSpacing)
                        {
                            if (z >= minZ && z < maxZ) output.Add(new TerrainFeatures.TrailCoin { X = c.X, Z = z });
                        }
                    }
                    if (c.Legs < 2) continue;
                    for (int k = 0; k < GapCoins; k++)
                    {
                        double z = c.Z + 0.5 * c.Length + (k - 0.5 * (GapCoins - 1)) * GapCoinSpacing;
                        if (z >= minZ && z < maxZ) output.Add(new TerrainFeatures.TrailCoin { X = c.X, Z = z });
                    }
                }
            }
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
            return Math.Abs(a.X - b.X) < a.Side + b.Side + Apart && a.Z < b.Z + b.Down + Apart && b.Z < a.Z + a.Down + Apart;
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
            double size = TerrainFeatures.U01(seed, i, j, SaltSize), style = TerrainFeatures.U01(seed, i, j, CragMix.SaltStyle);
            double shape = TerrainFeatures.U01(seed, i, j, SaltShape), more = TerrainFeatures.U01(seed, ~i, j, SaltShape);
            var crag = new Crag { Id = unchecked((int)TerrainFeatures.Hash(seed, i, ~j, SaltShape)) };

            if (TryLakeRock(seed, s, i, j, out LakeArea rocks))
            {
                crag.X = rocks.CentreX;
                crag.Z = rocks.StartZ;
                crag.Place = CragPlace.Lake;
                crag.Style = rocks.Index == 0 ? CragStyle.Arch : CragMix.Pick(CragPlace.Lake, crag.Z, style);
                CragMix.Measure(ref crag, size, shape, more);
                return Fits(seed, s, in crag) ? crag : default;
            }

            double roll = TerrainFeatures.U01(seed, i, j, SaltOn);
            if (roll >= CragMix.MostChance) return default;

            for (int t = 0; t < Tries; t++)
            {
                crag.Z = (j + TerrainFeatures.U01(seed, i, j * 8 + t, SaltZ)) * Cell;
                if (!TryPlace(s, crag.Z, out crag.Place) || roll >= CragMix.Chance(crag.Place, crag.Z)) continue;

                crag.X = (i + TerrainFeatures.U01(seed, i, j * 8 + t, SaltX)) * Cell;
                crag.Style = CragMix.Pick(crag.Place, crag.Z, style);
                if ((CragMix.IsPair(crag.Style) || CragMix.IsRidden(crag.Style)) && t >= PairTries) CragMix.MeasureSmall(ref crag, shape, more);
                else CragMix.Measure(ref crag, size, shape, more);

                // In the tree line only on the line between two tunnels: as wide as a needle, and nobody's way down
                if (crag.Place == CragPlace.TreeLine && (!CourseMap.TryGetSeam(seed, crag.X, crag.Z, crag.Length, out _, out crag.X) || CellOf(crag.X) != i)) continue;
                if (!Fits(seed, s, in crag)) continue;
                if (crag.Landing > 0)
                {
                    if (!RidesWell(seed, s, in crag, MostTilt, out double fall)) continue;
                    crag.Height = CragDeck.EndHeight(in crag, fall);
                }
                return crag;
            }
            return default;
        }

        // The lake keeps places for rock (LakeAreaKind.Rocks), no two of them in one cell
        private static bool TryLakeRock(int seed, TerrainFeatureSettings s, int i, int j, out LakeArea rocks)
        {
            rocks = default;
            if (!LakeLayout.On(s) || !LakeLayout.Reaches(j * Cell, (j + 1) * Cell)) return false;
            _areas.Clear();
            LakeLayout.AreasInRect(seed, i * Cell, j * Cell, (i + 1) * Cell, (j + 1) * Cell, _areas);
            foreach (LakeArea area in _areas)
            {
                if (area.Kind != LakeAreaKind.Rocks || CellOf(area.CentreX) != i || CellOf(area.StartZ) != j) continue;
                rocks = area;
                return true;
            }
            return false;
        }

        // Under Gate
        private static readonly List<LakeArea> _areas = new List<LakeArea>();

        // The place z belongs to; false in the sections that have no crags, and on the lake, which keeps places of its own for them
        internal static bool TryPlace(TerrainFeatureSettings s, double z, out CragPlace place)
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
                case CourseSection.TreeLine: place = CragPlace.TreeLine; return true;
                default: return false;
            }
        }

        // Is all the ground it needs free?
        private static bool Fits(int seed, TerrainFeatureSettings s, in Crag crag)
        {
            double top = crag.Z - RoomAbove, end = crag.Z + crag.Length + RoomBelow, half = crag.Reach + RoomAcross;
            double last = crag.Landing > 0 ? crag.Z + crag.Down : end, sectionStart = 0;
            if (crag.Place == CragPlace.Mountain)
            {
                if (last > MountainEnd) return false;
            }
            else if (crag.Place != CragPlace.Lake)
            {
                CourseSpan span = CourseMap.SpanAt(crag.Z);
                sectionStart = span.Start;
                if (top < span.Start + SectionStart || last > span.End - SectionEnd) return false;
            }

            // Close enough together that a long rail's strip cannot slip between two of them
            int rows = (int)Math.Ceiling((end - top) / 4), columns = crag.Legs > 1 ? 5 : 3;
            for (int row = 0; row <= rows; row++)
            {
                double z = top + (end - top) * row / rows;
                for (int column = -columns; column <= columns; column++)
                {
                    if (!Free(seed, s, crag.Place, crag.X + column / (double)columns * half, z, z - sectionStart)) return false;
                }
            }
            for (double u = RoomBelow; u <= crag.Landing; u += 4)
            {
                double z = crag.Z + crag.LandingFrom + u, across = crag.LandingHalf + Crag.LandingFan * u;
                for (int column = -columns; column <= columns; column++)
                {
                    if (!Free(seed, s, crag.Place, crag.X + crag.LandingX + column / (double)columns * across, z, z - sectionStart)) return false;
                }
            }
            return true;
        }

        // The most the snow may stand higher on one side of a ridden rock's upper end than on the other (m)
        private const double MostTilt = 1.2;

        // A step of ground no longer than this is one of the snow's bumps, not its slope (m)
        private const double SlopeStep = 12;

        /// <summary>
        /// Whether the snow (all of it but the rolling noise, which only the terrain knows) lets a rock be ridden: even across at
        /// its upper end, and falling all the way beside and below it, by enough for the end to stand well clear. fall: from its point to its foot (m).
        /// </summary>
        internal static bool RidesWell(int seed, TerrainFeatureSettings s, in Crag rock, double mostTilt, out double fall)
        {
            double Snow(double x, double z) => TerrainFeatures.HeightOffset(seed, s, x, z) - CourseMap.Drop(z);
            fall = Snow(rock.X, rock.Z) - Snow(rock.X, rock.Z + rock.Length);
            if (fall < LeastSlope * rock.Length) return false;
            for (double u = 0; u <= 12; u += 4) if (Math.Abs(Snow(rock.X + rock.Mouth, rock.Z + u) - Snow(rock.X - rock.Mouth, rock.Z + u)) > mostTilt) return false;
            for (double u = -SlopeStep; u < rock.Down; u += 6)
            {
                double x = rock.X + (u < rock.LandingFrom ? 0 : rock.LandingX), grade = (Snow(x, rock.Z + u) - Snow(x, rock.Z + u + SlopeStep)) / SlopeStep;
                if (grade < 0.05 || grade > 0.42) return false;
            }

            // A hump of snow over the deck would bury it, and the ice on it
            CragDeck deck = CragDeck.For(in rock, Snow);
            for (double u = CragDeck.Blend * 0.5; u < deck.End; u += 1.5) if (Snow(rock.X, rock.Z + u) - deck.At(0, 0, u) > MostOver) return false;
            return true;
        }

        // The most the snow may lie over a ridden rock's deck, below its point (m)
        private const double MostOver = 0.05;

        /// <summary>A rock is ridden where the snow beside it falls by this much a metre or more.</summary>
        internal const double LeastSlope = 0.13;

        // Everything else the course has, asked one by one. v is how far into its section z is
        private static bool Free(int seed, TerrainFeatureSettings s, CragPlace place, double x, double z, double v)
        {
            return FreeOfTheCourse(seed, s, place, x, z, v) && !AFrameLayout.IsReserved(seed, s, x, z) && !GreatRockLayout.Takes(seed, s, x, z, Apart);
        }

        /// <summary>The same apart from the A-frames and the great rocks: what a great rock itself is placed by.</summary>
        internal static bool FreeOfTheCourse(int seed, TerrainFeatureSettings s, CragPlace place, double x, double z, double v)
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
                    return !GlacierLayout.NearCrevasse(seed, s, x, z, CrevasseClear) && !SnowTunnelLayout.IsReserved(seed, s, x, z);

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

                case CragPlace.Lake:
                    return true;        // LakeLayout has seen to it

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
