using System;
using System.Collections.Generic;

namespace Shredsquatch.Terrain
{
    /// <summary>
    /// Where the canyons and the mine shafts of the open mountain are (BigRide): what takes a whole strip of slope, hundreds of
    /// metres long, and so has to choose its ground before nearly everything else does. The one planner for all of them, so that no two ever meet.
    ///
    /// The mountain is cut into cells: a lane of the chutes (TerrainFeatures.LanePitch) by Row metres down the slope. A lane that has a
    /// chute has nothing else; in the others a cell holds one big ride at most, about its middle, clear of the groomed
    /// runs either side. The lane under the start has a canyon early on and a mine shaft soon after it, on every
    /// mountain: where a chute runs there, the nearest lane without one to either side has them (IsStartLane).
    ///
    /// It belongs to the terrain's own features: it asks nobody but TerrainFeatures.TryGetChute, and everything else asks it. The
    /// drops and cliffs whose landing would lie on a strip are left out (TryGetDrop), the rollers and the relief fade out
    /// round it (GroundKeep), and through TerrainFeatures.IsReservedByTerrain the cabins, lifts, slaloms, rails, rocks,
    /// trees and the rest keep off.
    ///
    /// Pure in the seed, the settings and the place; the same on any thread. Salts 680-685 are this layout's, 686-691 the
    /// canyons' and 692-699 the mine shafts'. Engine-free.
    /// </summary>
    public static class BigRideLayout
    {
        /// <summary>A cell is this long down the slope, and its lane this wide (m).</summary>
        public const double Row = 1024, LanePitch = TerrainFeatures.LanePitch;

        /// <summary>The first and the last row that may hold one: z 1024 to 8192, above the first town and its fences.</summary>
        public const int FirstSlot = 1, LastSlot = 7;

        /// <summary>A canyon's strip and a mine shaft's (m): the way in, the ride and the way out.</summary>
        public const double CanyonLength = 560, CanyonHalf = 36, ShaftLength = 330, ShaftStripHalf = 56;

        /// <summary>
        /// Inside a mine shaft's strip, the box that everything solid of it stands in: from so far down the strip to so far, and this
        /// far to either side of the middle at most (m); the mountain's own outline is MineMountain.Of. What comes before is its
        /// approach, what comes after its run-out.
        /// </summary>
        public const double ShaftFrom = MineShaftShape.From, ShaftTo = MineShaftShape.To, ShaftHalf = MineMountain.HalfWidth;

        /// <summary>
        /// A canyon's middle line lies no further than this from its lane's, and a mine shaft's no further than ShaftOffset (m): the
        /// strip and the fades beside it stay off the runs either side.
        /// </summary>
        public const double MostOffset = 16, ShaftOffset = 8;

        /// <summary>Snow kept free above a strip and below it (m).</summary>
        public const double RoomAbove = 24, RoomBelow = 40;

        /// <summary>Scattered things keep this far off a strip and its room, park lines this far (m).</summary>
        public const double KeepOff = 6, ParkKeepOff = 16;

        /// <summary>The rollers and the relief are back to all they are this far beside a strip, and above and below it (m).</summary>
        public const double FadeBeside = 48, FadeAlong = 64;

        /// <summary>The share of cells of a free lane that hold one, and of a start lane below its first two.</summary>
        public const double Chance = 0.22, StartLaneChance = 0.55;

        /// <summary>On every mountain a start lane has a canyon that begins between these (m)...</summary>
        public const double FirstCanyonFrom = 1300, FirstCanyonTo = 2480;

        /// <summary>...and a mine shaft in this row, which it is out of by 4,096 m.</summary>
        public const int FirstShaftSlot = 3;

        public const int SaltBigRideOn = 680, SaltBigRideKind = 681, SaltBigRidePlace = 682, SaltBigRideSide = 683;

        private const double Cell = CliffStep.Cell;

        // What was worked out lately, whoever asked: an entry never changes once it is made, so no lock is needed
        // (sixteen lanes side by side with all their rows: more than is ever loaded)
        private static readonly Kept[] Lately = new Kept[16 * 16];

        private sealed class Kept
        {
            public int Seed, Lane, Slot;
            public bool Chutes, Has;
            public float ChuteChance;
            public BigRide Ride;
        }

        #region Where

        /// <summary>Whether the settings have them.</summary>
        public static bool Enabled(TerrainFeatureSettings s) => s != null && s.Enabled && s.BigRides;

        /// <summary>The row a course z is in.</summary>
        public static int SlotOf(double z) => (int)Math.Floor(z / Row);

        /// <summary>The big ride of a cell: a lane (TerrainFeatures.LaneOf) and a row (SlotOf). False where it has none. Its strip and the room above and below it lie inside the cell.</summary>
        public static bool TryGet(int seed, TerrainFeatureSettings s, int lane, int slot, out BigRide ride)
        {
            ride = default;
            if (!Enabled(s) || slot < FirstSlot || slot > LastSlot || lane > 100000 || lane < -100000) return false;

            int at = (lane & 15) * 16 + (slot & 15);
            Kept kept = Lately[at];
            if (kept == null || kept.Seed != seed || kept.Lane != lane || kept.Slot != slot || kept.Chutes != s.Chutes || kept.ChuteChance != s.ChuteLaneChance)
            {
                kept = new Kept { Seed = seed, Lane = lane, Slot = slot, Chutes = s.Chutes, ChuteChance = s.ChuteLaneChance };
                kept.Has = Place(seed, s, lane, slot, out kept.Ride);
                Lately[at] = kept;
            }
            ride = kept.Ride;
            return kept.Has;
        }

        /// <summary>Adds every big ride whose strip meets the course rectangle [minX, maxX) x [minZ, maxZ) to output (not cleared first): a chunk builds the part of it that is its own.</summary>
        public static void InRect(int seed, TerrainFeatureSettings s, double minX, double minZ, double maxX, double maxZ, List<BigRide> output)
        {
            if (output == null || !Enabled(s) || !(maxX > minX) || !(maxZ > minZ) || !(maxX - minX < 1e5) || !(Math.Abs(minX) < 1e7)) return;
            int j0 = SlotOf(Math.Max(minZ, FirstSlot * Row)), j1 = SlotOf(Math.Min(maxZ, (LastSlot + 1) * Row - 1));
            int i0 = TerrainFeatures.LaneOf(minX), i1 = TerrainFeatures.LaneOf(maxX);
            for (int j = j0; j <= j1; j++)
            {
                for (int i = i0; i <= i1; i++)
                {
                    if (!TryGet(seed, s, i, j, out BigRide r)) continue;
                    if (r.X + r.HalfWidth > minX && r.X - r.HalfWidth < maxX && r.End > minZ && r.Z < maxZ) output.Add(r);
                }
            }
        }

        /// <summary>
        /// True for the lanes that have a canyon and a mine shaft early on: the start's own, 0, or where a chute runs down that one the
        /// nearest without a chute to either side of it. Whoever leaves the chute, whichever way, comes to one.
        /// </summary>
        public static bool IsStartLane(int seed, TerrainFeatureSettings s, int lane)
        {
            if (TerrainFeatures.TryGetChute(seed, s, lane, out _, out _)) return false;
            int side = Math.Sign(lane);
            for (int between = 0; between != lane; between += side)
            {
                if (!TerrainFeatures.TryGetChute(seed, s, between, out _, out _)) return false;
            }
            return true;
        }

        private static bool Place(int seed, TerrainFeatureSettings s, int lane, int slot, out BigRide ride)
        {
            ride = default;
            if (TerrainFeatures.TryGetChute(seed, s, lane, out _, out _)) return false;

            // A canyon and a shaft in turn down the lane
            BigRideKind kind = (((slot + (int)(TerrainFeatures.U01(seed, lane, 0, SaltBigRideKind) * 2)) & 1) == 0) ? BigRideKind.Canyon : BigRideKind.MineShaft;
            double from = slot * Row + RoomAbove, to = (slot + 1) * Row - RoomBelow, share = Chance;
            if (IsStartLane(seed, s, lane))
            {
                // A start lane's canyon in one of the first two rows, and a shaft in the third
                int canyon = TerrainFeatures.U01(seed, lane, 1, SaltBigRideKind) < 0.5 ? FirstSlot : FirstSlot + 1;
                if (slot <= FirstShaftSlot)
                {
                    if (slot != canyon && slot != FirstShaftSlot) return false;
                    kind = slot == canyon ? BigRideKind.Canyon : BigRideKind.MineShaft;
                    share = 1;
                    if (slot == canyon)
                    {
                        from = Math.Max(from, FirstCanyonFrom);
                        to = Math.Min(to, FirstCanyonTo + CanyonLength);
                    }
                }
                else
                {
                    kind = ((slot - FirstShaftSlot) & 1) == 1 ? BigRideKind.Canyon : BigRideKind.MineShaft;
                    share = StartLaneChance;
                }
            }
            if (TerrainFeatures.U01(seed, lane, slot, SaltBigRideOn) >= share) return false;

            bool isCanyon = kind == BigRideKind.Canyon;
            ride.Kind = kind;
            ride.Lane = lane;
            ride.Slot = slot;
            ride.Length = isCanyon ? CanyonLength : ShaftLength;
            ride.HalfWidth = isCanyon ? CanyonHalf : ShaftStripHalf;
            ride.X = lane * LanePitch + OnGrid((2 * TerrainFeatures.U01(seed, lane, slot, SaltBigRidePlace) - 1) * (isCanyon ? MostOffset : ShaftOffset));
            ride.Z = Math.Min(OnGrid(from + TerrainFeatures.U01(seed, ~lane, slot, SaltBigRidePlace) * (to - ride.Length - from) + 0.5 * Cell), to - ride.Length);
            ride.Z = Math.Floor(ride.Z / Cell) * Cell;
            ride.Side = TerrainFeatures.U01(seed, lane, slot, SaltBigRideSide) < 0.5 ? -1 : 1;
            ride.Id = unchecked((int)TerrainFeatures.Hash(seed, lane, slot, SaltBigRideSide));
            return true;
        }

        private static double OnGrid(double at) => Math.Floor(at / Cell + 0.5) * Cell;

        // The big ride whose strip, or the room and the margin round it, may hold (x, z). One lane is enough: the strips keep far inside theirs
        internal static bool TryNear(int seed, TerrainFeatureSettings s, double x, double z, double along, out BigRide ride)
        {
            ride = default;
            if (!Enabled(s) || !(z > FirstSlot * Row - along) || !(z < (LastSlot + 1) * Row + along) || !(Math.Abs(x) < 1e7)) return false;
            int lane = TerrainFeatures.LaneOf(x);
            for (int slot = SlotOf(z - along); slot <= SlotOf(z + along); slot++)
            {
                if (TryGet(seed, s, lane, slot, out ride) && z > ride.Z - along && z < ride.End + along) return true;
            }
            return false;
        }

        #endregion

        #region The ground

        /// <summary>Metres that big rides add to the ground at course (x, z): a canyon's cut (CanyonShape.Offset). A mine shaft stands on the snow as it is. Part of TerrainFeatures.HeightOffset.</summary>
        public static double HeightAt(int seed, TerrainFeatureSettings s, double x, double z)
        {
            if (!TryNear(seed, s, x, z, 0, out BigRide r) || r.Kind != BigRideKind.Canyon) return 0;
            double u = r.U(x);
            return Math.Abs(u) >= r.HalfWidth ? 0 : CanyonShape.Offset(in r, u, r.V(z));
        }

        /// <summary>How much of the rollers and the relief there is room for at course (x, z): 0 on a strip, back to 1 FadeBeside beside it and FadeAlong above and below it. Continuous.</summary>
        public static double GroundKeep(int seed, TerrainFeatureSettings s, double x, double z)
        {
            if (!TryNear(seed, s, x, z, FadeAlong, out BigRide r)) return 1;
            double across = Math.Max(0, Math.Abs(r.U(x)) - r.HalfWidth) / FadeBeside;
            double along = Math.Max(0, Math.Max(r.Z - z, z - r.End)) / FadeAlong;
            return across >= 1 ? 1 : TerrainFeatures.Smooth(0, 1, Math.Sqrt(across * across + along * along));
        }

        /// <summary>True on the strip of a big ride, in the room above and below it, or within margin of either (at most 40).</summary>
        public static bool Takes(int seed, TerrainFeatureSettings s, double x, double z, double margin)
        {
            margin = Math.Max(0, Math.Min(40, margin));
            return TryNear(seed, s, x, z, RoomBelow + margin, out BigRide r) && Math.Abs(r.U(x)) < r.HalfWidth + margin
                && z > r.Z - RoomAbove - margin && z < r.End + RoomBelow + margin;
        }

        /// <summary>True where scattered things must not stand. Part of TerrainFeatures.IsReservedByTerrain, which every other layout asks.</summary>
        public static bool IsReserved(int seed, TerrainFeatureSettings s, double x, double z) => Takes(seed, s, x, z, KeepOff);

        /// <summary>IsReserved with more room: park lines keep off. Part of TerrainFeatures.BlocksParkByTerrain.</summary>
        public static bool BlocksPark(int seed, TerrainFeatureSettings s, double x, double z) => Takes(seed, s, x, z, ParkKeepOff);

        /// <summary>
        /// True when the ground a drop or a cliff needs, from its run-up to the end of its run-out with the landing fanning out at 45
        /// degrees, meets a strip: it is left out then, for a rider who flies off it would come down in a canyon or on the mountain over a mine shaft.
        /// </summary>
        public static bool MeetsDrop(int seed, TerrainFeatureSettings s, in DropFeature d)
        {
            if (!Enabled(s)) return false;
            double end = d.Landing + d.Runout, top = d.LipZ - d.RunUp - d.Table - 16, bottom = d.LipZ + end, half = d.Core + d.Shoulder;
            for (int slot = SlotOf(top - RoomBelow); slot <= SlotOf(bottom + RoomAbove); slot++)
            {
                for (int lane = TerrainFeatures.LaneOf(d.LipX - half - end); lane <= TerrainFeatures.LaneOf(d.LipX + half + end); lane++)
                {
                    if (!TryGet(seed, s, lane, slot, out BigRide r)) continue;
                    double last = Math.Min(bottom, r.End + RoomBelow);
                    if (last <= Math.Max(top, r.Z - RoomAbove)) continue;
                    if (Math.Abs(r.X - d.LipX) < r.HalfWidth + KeepOff + half + Math.Max(0, last - d.LipZ)) return true;
                }
            }
            return false;
        }

        #endregion

        #region What stands there

        /// <summary>True within margin of the mountain over a mine shaft, or in its gorges and its tunnel (at most 40): boulders break there, and nobody is stood up beside the rails from outside.</summary>
        public static bool BlocksStone(int seed, TerrainFeatureSettings s, double x, double z, double margin)
        {
            margin = Math.Max(0, Math.Min(40, margin));
            return TryNear(seed, s, x, z, margin, out BigRide r) && r.Kind == BigRideKind.MineShaft && InBox(in r, x, z, margin);
        }

        /// <summary>BlocksStone, and in or within margin of a canyon as well: creatures and other riders do not begin there, and pickups are the ride's own.</summary>
        public static bool Blocks(int seed, TerrainFeatureSettings s, double x, double z, double margin)
        {
            margin = Math.Max(0, Math.Min(40, margin));
            return TryNear(seed, s, x, z, margin, out BigRide r) && InBox(in r, x, z, margin);
        }

        // What there is to keep out of: a shaft's own box, and all of a canyon's strip
        private static void Box(in BigRide r, out double half, out double top, out double bottom)
        {
            bool canyon = r.Kind == BigRideKind.Canyon;
            half = canyon ? r.HalfWidth : ShaftHalf;
            top = canyon ? r.Z : r.Z + ShaftFrom;
            bottom = canyon ? r.End : r.Z + ShaftTo;
        }

        private static bool InBox(in BigRide r, double x, double z, double margin)
        {
            if (r.Kind == BigRideKind.MineShaft) return MineMountain.Of(in r).Covers(x, z, margin);
            Box(in r, out double half, out double top, out double bottom);
            return Math.Abs(r.U(x)) < half + margin && z > top - margin && z < bottom + margin;
        }

        /// <summary>Room left round a rider who is stood up in a canyon, and beside the mountain over a shaft (m).</summary>
        public const double RiderRoom = 1.8, ShaftRoom = 2.2;

        /// <summary>
        /// The x nearest to x at z where a rider may be stood up on the open snow, for OpenSnow and SnowAhead to look round first: beside a
        /// mine shaft, on a canyon's floor clear of its walls, and x itself everywhere else.
        /// </summary>
        public static double NearestOpenX(int seed, TerrainFeatureSettings s, double x, double z)
        {
            if (!TryNear(seed, s, x, z, ShaftRoom, out BigRide r)) return x;
            if (r.Kind == BigRideKind.Canyon) return CanyonLayout.NearestFloorX(seed, s, x, z, RiderRoom);
            if (!InBox(in r, x, z, ShaftRoom)) return x;
            return r.X + (x < r.X ? -1 : 1) * (MineMountain.HalfAt(Math.Max(MineMountain.From, Math.Min(MineMountain.To, r.V(z)))) + 1.3 * ShaftRoom + 0.5);
        }

        // How far ahead TryWayRound looks, how much room it leaves and how close a line may pass (m)
        private const double LookAhead = 90, WayClear = 3, Brush = 1.5, FlankAhead = 24;

        /// <summary>
        /// Something runs from (fromX, fromZ) for (toX, toZ), down the hill, and a mine shaft stands on the straight line: true with the
        /// place to run for first, just clear of the mountain over the shaft, a stretch along its flank at a time and then past its
        /// lower end. For somebody inside the shaft it makes for the mouth from above, and beside it keeps level with them. canyons: go
        /// round the canyons too (those who ride by a line of their own; what hunts a rider follows them down). False when the way is free, and up the hill.
        /// </summary>
        public static bool TryWayRound(int seed, TerrainFeatureSettings s, double fromX, double fromZ, double toX, double toZ, bool canyons, out double x, out double z)
        {
            x = toX;
            z = toZ;
            if (!Enabled(s) || !(toZ > fromZ + 1) || !(Math.Abs(fromX) < 1e7) || !(Math.Abs(toX) < 1e7) || !(fromZ > -1e7) || !(toZ < 1e7)) return false;
            double most = Math.Min(1, LookAhead / (toZ - fromZ)), endX = fromX + (toX - fromX) * most, endZ = fromZ + (toZ - fromZ) * most;
            int i0 = TerrainFeatures.LaneOf(Math.Min(fromX, endX)), i1 = TerrainFeatures.LaneOf(Math.Max(fromX, endX));
            if (i1 - i0 > 8) return false;

            for (int slot = SlotOf(fromZ); slot <= SlotOf(endZ); slot++)
            {
                for (int k = 0; k <= i1 - i0; k++)
                {
                    int lane = fromX <= toX ? i0 + k : i1 - k;
                    if (!TryGet(seed, s, lane, slot, out BigRide r) || r.Kind == BigRideKind.Canyon && !canyons || InBox(in r, fromX, fromZ, 0)) continue;
                    if (Round(in r, fromX, fromZ, toX, toZ, endX, endZ, out x, out z)) return true;
                }
            }
            return false;
        }

        private static bool Round(in BigRide r, double fromX, double fromZ, double toX, double toZ, double endX, double endZ, out double x, out double z)
        {
            x = toX;
            z = toZ;
            if (r.Kind == BigRideKind.MineShaft) return RoundShaft(in r, fromX, fromZ, toX, toZ, endZ, out x, out z);
            Box(in r, out double half, out double top, out double bottom);
            bool above = fromZ < top - 1;

            // Where the line is over the box's length, and whether it is inside it then
            if (fromZ >= bottom || endZ <= top) return false;
            double slant = (endX - fromX) / (endZ - fromZ), first = Math.Max(fromZ, top), last = Math.Min(endZ, bottom);
            double a = r.U(fromX + slant * (first - fromZ)), b = r.U(fromX + slant * (last - fromZ));
            if (Math.Min(a, b) >= half + Brush || Math.Max(a, b) <= -half - Brush) return false;

            x = r.X + ((above ? a : r.U(fromX)) < 0 ? -1 : 1) * (half + WayClear);
            z = above ? top : bottom + WayClear;
            return true;
        }

        // Round the mountain by its own outline, which is hardly wider than the gorge at its upper end
        private static bool RoundShaft(in BigRide r, double fromX, double fromZ, double toX, double toZ, double endZ, out double x, out double z)
        {
            x = toX;
            z = toZ;
            Crag rock = MineMountain.Of(in r);
            double top = rock.Z, bottom = rock.Z + rock.Length;
            bool above = fromZ < top - 1;
            if (InBox(in r, toX, toZ, 0))
            {
                // In at its mouth after them, or level with them beside it
                if (above)
                {
                    x = r.X;
                    z = top;
                }
                else x = r.X + (fromX < r.X ? -1 : 1) * (Math.Max(rock.HalfWidthAt(Math.Max(0, fromZ - top)), rock.HalfWidthAt(toZ - top)) + WayClear);
                return true;
            }

            double slant = (toX - fromX) / (toZ - fromZ), met = Math.Max(fromZ, top);
            bool meets = false;
            for (; met <= Math.Min(endZ, bottom) && !meets; met += 4) meets = Math.Abs(fromX + slant * (met - fromZ) - r.X) < rock.HalfWidthAt(met - top) + Brush;
            if (!meets) return false;

            // Along its flank, as far ahead as it opens out by then
            int side = (above ? fromX + slant * (top - fromZ) : fromX) < r.X ? -1 : 1;
            double shoulder = top + rock.Shoulder, hip = top + rock.Hip;
            if (fromZ < hip - 0.5)
            {
                z = fromZ < shoulder - 1 ? Math.Min(Math.Max(fromZ, top) + FlankAhead, shoulder) : hip;
                x = r.X + side * (rock.HalfWidthAt(z - top) + WayClear);
            }
            else
            {
                x = r.X + side * (rock.Stern + WayClear);
                z = bottom + WayClear;
            }
            return true;
        }

        private const int LeadCoins = 6;
        private const double LeadCoinSpacing = 7;

        /// <summary>
        /// Adds the coins of the big rides that lie in the course rectangle [minX, maxX) x [minZ, maxZ) to output: a line down the
        /// first metres of each strip, to the middle of a canyon and to one rail of a mine shaft, and those on a canyon's floor
        /// (CanyonLayout.CoinsInRect). They lie on the snow.
        /// </summary>
        public static void CoinsInRect(int seed, TerrainFeatureSettings s, double minX, double minZ, double maxX, double maxZ, List<TerrainFeatures.TrailCoin> output)
        {
            if (output == null || !Enabled(s) || !(maxX > minX) || !(maxZ > minZ) || !(maxX - minX < 1e5) || !(Math.Abs(minX) < 1e7)) return;
            int j0 = SlotOf(Math.Max(minZ, FirstSlot * Row)), j1 = SlotOf(Math.Min(maxZ, (LastSlot + 1) * Row - 1));
            for (int j = j0; j <= j1; j++)
            {
                for (int i = TerrainFeatures.LaneOf(minX); i <= TerrainFeatures.LaneOf(maxX); i++)
                {
                    if (!TryGet(seed, s, i, j, out BigRide r)) continue;

                    // Down the middle of a canyon; a shaft's lead onto one of its two rails, and stop where the ramp begins
                    bool canyon = r.Kind == BigRideKind.Canyon;
                    if (canyon) CanyonLayout.CoinsInRect(in r, minX, minZ, maxX, maxZ, output);
                    double x = canyon ? r.X : r.X + r.Side * MineShaftShape.RailAcross;
                    if (x < minX || x >= maxX) continue;
                    for (int n = 0; n < LeadCoins; n++)
                    {
                        double z = r.Z + n * LeadCoinSpacing;
                        if (!canyon && z > r.Z + MineShaftShape.RailFrom - 3) break;
                        if (z >= minZ && z < maxZ) output.Add(new TerrainFeatures.TrailCoin { X = x, Z = z });
                    }
                }
            }
        }

        #endregion
    }
}
