using System;
using System.Collections.Generic;
using Shredsquatch.Npc;
using Shredsquatch.Player;

namespace Shredsquatch.Terrain
{
    /// <summary>What a place on the frozen lake is kept for. Append only.</summary>
    public enum LakeAreaKind
    {
        /// <summary>Open ice for the skaters: index 0 on every lake, index 1 on about half of them.</summary>
        Skating = 0,
        /// <summary>The hockey rink, its long side down the lake, both ends open.</summary>
        Hockey = 1,
        /// <summary>The snow a rider brakes on above the curling, the mat at its foot. Its cells are snow, not ice.</summary>
        CurlingApron = 2,
        /// <summary>The curling sheet.</summary>
        CurlingSheet = 3,
        /// <summary>A fishers' village: index 0 the upper one, 1 the lower one, 2 the one shack that stands alone.</summary>
        Shacks = 4,
        /// <summary>The moving walkway down the near bank, on snow.</summary>
        Walkway = 5,
        /// <summary>One long rail, over the first thin ice.</summary>
        RailSlot = 6,
        /// <summary>A row of A-frame cabins on one of the lane's two points, on snow: 22 m of it to each, gables toward the ice.</summary>
        Cabins = 7,
        /// <summary>The big board on the near bank, on snow.</summary>
        Board = 8,
        /// <summary>One tall rock (CragLayout), on snow, its uphill point at CentreX, StartZ: index 0 the arch on the near bank, the rest down the two points.</summary>
        Rocks = 9,
        /// <summary>The snow a rider brakes on beside the lower village, the ice fishing's mat at its foot. Its cells are snow, not ice.</summary>
        FishingApron = 10,
        /// <summary>The ice fishing's own hole with its stool, windbreak and sign (MiniGames.LakeGamePlace). Nothing solid.</summary>
        FishingSpot = 11
    }

    /// <summary>One place kept on the lake: a rectangle square to the course, in course metres.</summary>
    public struct LakeArea
    {
        public LakeAreaKind Kind;
        public int Cycle, Lane, Index;

        /// <summary>+1 or -1: which way round this lake lies (LakeLayout.Side). Whatever has a left and a right turns with it.</summary>
        public int Side;

        public double CentreX, StartZ, EndZ, HalfWidth;

        public bool Contains(double x, double z, double margin = 0)
        {
            return Math.Abs(x - CentreX) <= HalfWidth + margin && z >= StartZ - margin && z <= EndZ + margin;
        }
    }

    /// <summary>One thin patch: every thin cell between two gates lies inside this, ragged at the edges.</summary>
    public struct LakePatch
    {
        public double MinX, MaxX, StartZ, EndZ;

        /// <summary>The lake's thin field (0, 1) and the row of it (0 the upper, 1 the lower).</summary>
        public int Field, Row;
    }

    /// <summary>One way through a row of thin patches: thick ice from top to bottom.</summary>
    public struct LakeGate
    {
        public double CentreX, HalfWidth, StartZ, EndZ;
        public int Field, Row;

        /// <summary>The wide one, on the safe line.</summary>
        public bool Safe;
    }

    /// <summary>How a fishing shack is built. Append only.</summary>
    public enum LakeShackKind
    {
        Plank = 0,
        RoundTin = 1,
        Tent = 2,
        Tall = 3
    }

    /// <summary>One fishing shack, in course metres.</summary>
    public struct LakeShack
    {
        public double X, Z;

        /// <summary>The way its door faces, radians about +Y from +Z (down the lake) toward +X.</summary>
        public double Yaw;

        public double Width, Length, Height;
        public LakeShackKind Kind;

        /// <summary>0-5: red, mustard, teal, plum, pine, sky. No two neighbours of a village share one.</summary>
        public int Paint;

        /// <summary>Its village (LakeArea.Index of its Shacks area) and its number in it.</summary>
        public int Village, Index;

        /// <summary>Left out where the light build is drawn.</summary>
        public bool Extra;

        /// <summary>From its middle to its corners (m).</summary>
        public double Reach => 0.5 * Math.Sqrt(Width * Width + Length * Length);
    }

    /// <summary>A hole in the thick ice for fishing through, drawn only.</summary>
    public struct LakeHole
    {
        public double X, Z;
        public int Village, Index;

        /// <summary>Nobody sits at it in the light build.</summary>
        public bool Extra;
    }

    /// <summary>What a pole on the lake says. Append only.</summary>
    public enum LakePoleKind
    {
        /// <summary>Orange with a triangle: thin ice starts here.</summary>
        Thin = 0,
        /// <summary>Blue with a square flag: one of the pair either side of a gate.</summary>
        Gate = 1
    }

    /// <summary>One marker pole. Nothing solid.</summary>
    public struct LakePole
    {
        public double X, Z;
        public LakePoleKind Kind;
    }

    /// <summary>What a sign on the lake says. Append only.</summary>
    public enum LakeSignKind
    {
        /// <summary>The big board on the near bank: "THIN ICE AHEAD".</summary>
        Ahead = 0,
        /// <summary>"THIN ICE", 90 m above a field.</summary>
        ThinIce = 1,
        /// <summary>"KEEP YOUR SPEED", 40 m above a field.</summary>
        KeepSpeed = 2
    }

    /// <summary>One sign, facing up the hill.</summary>
    public struct LakeSign
    {
        public double X, Z;
        public LakeSignKind Kind;
    }

    /// <summary>
    /// Everything that has a place on the frozen lake (CourseSection.Lake): the ice and its shore, the thin
    /// patches and the gates through them, the line that is safe from bank to bank, and the areas the skaters,
    /// the hockey, the curling, the fishers, the rail, the walkway and the cabins are built in. Every lane of the slope
    /// (CourseMap.LodgeLane, 512 m apart) has a lake of its own, with a low snowy point between it and the
    /// next, and one lake in two is the mirror image of the other.
    ///
    /// Course metres in doubles; pure in the seed, so every chunk and every system gets the same answer.
    /// What is built on the lake reads its place here and never moves it. SectionLayouts asks this and the other
    /// layouts of the sections, and is part of TerrainFeatures.IsReserved and BlocksPark, so nothing here may
    /// ask those, nor LiftLayout, RailLineLayout or CragLayout. Engine-free. Salts 410-429 are the lake's.
    /// </summary>
    public static partial class LakeLayout
    {
        /// <summary>The ice, metres into the section and either side of the lane's middle; its shore wanders by ShoreRagged, never past the first two.</summary>
        public const double IceFrom = 100, IceTo = 1180, IceHalf = 200;
        public const double ShoreRagged = 14;

        /// <summary>The ice is thick at least this far either side of the safe line, from bank to bank (m).</summary>
        public const double SafeHalf = 14;

        /// <summary>A rider is stood up no closer above thin ice than this (m): room to get the speed that crosses it.</summary>
        public const double Runway = 48;

        /// <summary>Whatever people do on the lake is at least this far from thin ice (m), and no snow lies on the ice this far above it.</summary>
        public const double KeepFromThin = 40;

        /// <summary>The scattered things and the animals keep this far off the ice (m).</summary>
        public const double ShoreClear = 12;

        /// <summary>No patch is longer down the lake than this (m).</summary>
        public const double LongestPatch = 44;

        /// <summary>The thin fields end here (m into the section), and a rider who fell in is stood up WaterClear past that.</summary>
        public const double Field1To = 460, Field2To = 820;
        public const double WaterClear = 10;

        /// <summary>A trail's coins, as the couloir's and the tree line's.</summary>
        public const double CoinSpacing = TerrainFeatures.CoinTrailSpacing;
        public const int CoinCount = TerrainFeatures.CoinTrailLength;

        /// <summary>Sits on a crate by the hole (PersonSpot.SeatHeight, m).</summary>
        public const float CrateHeight = 0.42f;

        #region Where

        /// <summary>Is the lake there at all with these settings?</summary>
        public static bool On(TerrainFeatureSettings s) => s != null && s.Enabled && s.Sections;

        /// <summary>True when a lake, of any cycle, lies between minZ and maxZ: the first thing to ask for a chunk.</summary>
        public static bool Reaches(double minZ, double maxZ)
        {
            CyclesIn(minZ, maxZ, out int first, out int last);
            for (int cycle = first; cycle <= last; cycle++)
            {
                if (CourseMap.SectionStart(CourseSection.Lake, cycle) < maxZ && CourseMap.SectionEnd(CourseSection.Lake, cycle) > minZ) return true;
            }
            return false;
        }

        /// <summary>
        /// Which lake (x, z) is on, and where: u metres across from its lane's middle (-256 to 256), v metres
        /// into the section. False outside the section.
        /// </summary>
        public static bool TryGetPlace(double x, double z, out int cycle, out int lane, out double u, out double v)
        {
            cycle = lane = 0;
            u = v = 0;
            if (!(z >= CourseMap.HighCountryZ + CourseMap.LakeOffset)) return false;
            cycle = CourseMap.CycleOf(z);
            v = z - CourseMap.SectionStart(CourseSection.Lake, cycle);
            if (v < 0 || v >= CourseMap.LakeLength) return false;
            lane = LaneOf(x);
            u = x - LaneX(lane);
            return true;
        }

        /// <summary>The lane x is in, and the course x of a lane's middle.</summary>
        public static int LaneOf(double x) => (int)Math.Round(CourseMap.LodgeLane(x) / CourseMap.LodgeLanePitch);
        public static double LaneX(int lane) => lane * CourseMap.LodgeLanePitch;

        /// <summary>+1 or -1: every plan is drawn for +1, and on a lake of -1 left and right are changed over.</summary>
        public static int Side(int seed, int cycle, int lane)
        {
            return (TerrainFeatures.Hash(seed, lane, cycle, SaltSide) & 1) == 0 ? 1 : -1;
        }

        /// <summary>
        /// The safe line: the course x at z that is in the open and on thick ice, SafeHalf either side, all the way
        /// from bank to bank. It passes beside whatever people are at, and is never more than 22 degrees off
        /// straight down. x says which lane. Outside the section, x itself.
        /// </summary>
        public static double SafeX(int seed, double x, double z)
        {
            if (!TryGetPlace(x, z, out int cycle, out int lane, out _, out double v)) return x;
            return LaneX(lane) + Side(seed, cycle, lane) * SafeAcross(v);
        }

        // The line's corners, metres into the section and metres to the plan's right: level at each, eased between
        private static readonly double[] SafeV = { 100, 280, 330, 460, 540, 596, 690, 820, 900, 1180 };
        private static readonly double[] SafeU = { -6, -6, -14, -14, 0, 4, 24, 24, 18, 10 };

        private static double SafeAcross(double v)
        {
            if (v <= SafeV[0]) return SafeU[0];
            for (int i = 1; i < SafeV.Length; i++)
            {
                if (v < SafeV[i]) return SafeU[i - 1] + (SafeU[i] - SafeU[i - 1]) * TerrainFeatures.Smooth(SafeV[i - 1], SafeV[i], v);
            }
            return SafeU[SafeU.Length - 1];
        }

        #endregion

        #region Ice

        /// <summary>
        /// 1 where the lake is ice at (x, z), thin ice too, 0 where it is snow: one answer to a 4 m cell
        /// (GlacierLayout.Quad), judged at its middle, so the grip and the drawn surface agree. The snow on the lake
        /// is the drifts the wind left, the curling's and the fishing's aprons and the trodden middle of each village.
        /// </summary>
        public static double IceAt(int seed, double x, double z) => CellAt(seed, x, z) == Snow ? 0 : 1;

        /// <summary>True on thin ice. The same cells as IceAt.</summary>
        public static bool ThinAt(int seed, double x, double z) => CellAt(seed, x, z) == Thin;

        private static byte CellAt(int seed, double x, double z)
        {
            if (!TryGetPlace(x, z, out int cycle, out int lane, out double u, out double v)) return Snow;
            return PlanAt(seed, cycle, lane).CellAt(u, v);
        }

        /// <summary>
        /// Is there thin ice at x between z and ahead metres further down? at: where it starts (z itself on thin ice).
        /// </summary>
        public static bool ThinWithin(int seed, double x, double z, double ahead, out double at)
        {
            at = z;
            if (ThinAt(seed, x, z)) return true;
            const double quad = GlacierLayout.Quad;
            for (double edge = (Math.Floor(z / quad) + 1) * quad; edge <= z + ahead; edge += quad)
            {
                if (!ThinAt(seed, x, edge)) continue;
                at = edge;
                return true;
            }
            return false;
        }

        /// <summary>
        /// Metres from (x, z) to the edge of the lake's ice: more than 0 on the snow round it, less than 0 on
        /// the ice (the drifts on it count as ice here). Far from any lake, the distance to the nearest above or below, at least.
        /// </summary>
        public static double Shore(int seed, double x, double z)
        {
            int cycle = Math.Max(0, CourseMap.CycleOf(z));
            double v = z - CourseMap.SectionStart(CourseSection.Lake, cycle);
            int lane = LaneOf(x);
            return ShoreAcross(seed, cycle, lane, x - LaneX(lane), v);
        }

        #endregion

        #region Places

        /// <summary>The place kept for something on one lake. False where that lake has none (a second skating area, only).</summary>
        public static bool TryArea(int seed, int cycle, int lane, LakeAreaKind kind, int index, out LakeArea area)
        {
            area = default;
            if (cycle < 0) return false;
            foreach (LakeArea a in PlanAt(seed, cycle, lane).Areas)
            {
                if (a.Kind != kind || a.Index != index) continue;
                area = a;
                return true;
            }
            return false;
        }

        /// <summary>
        /// Adds the places that reach into the course rectangle [minX, maxX) x [minZ, maxZ) to output (not cleared
        /// first). One that crosses a chunk's edge is told to both chunks.
        /// </summary>
        public static void AreasInRect(int seed, double minX, double minZ, double maxX, double maxZ, List<LakeArea> output)
        {
            if (output == null || !Plans(seed, minX, minZ, maxX, maxZ)) return;
            foreach (LakePlan plan in _found)
            {
                foreach (LakeArea a in plan.Areas)
                {
                    if (a.CentreX - a.HalfWidth < maxX && a.CentreX + a.HalfWidth > minX && a.StartZ < maxZ && a.EndZ > minZ) output.Add(a);
                }
            }
        }

        /// <summary>The thin patches that reach into the rectangle, like AreasInRect.</summary>
        public static void PatchesInRect(int seed, double minX, double minZ, double maxX, double maxZ, List<LakePatch> output)
        {
            if (output == null || !Plans(seed, minX, minZ, maxX, maxZ)) return;
            foreach (LakePlan plan in _found)
            {
                foreach (LakePatch p in plan.Patches) if (p.MinX < maxX && p.MaxX > minX && p.StartZ < maxZ && p.EndZ > minZ) output.Add(p);
            }
        }

        /// <summary>The gates that reach into the rectangle, like AreasInRect.</summary>
        public static void GatesInRect(int seed, double minX, double minZ, double maxX, double maxZ, List<LakeGate> output)
        {
            if (output == null || !Plans(seed, minX, minZ, maxX, maxZ)) return;
            foreach (LakePlan plan in _found)
            {
                foreach (LakeGate g in plan.Gates)
                {
                    if (g.CentreX - g.HalfWidth < maxX && g.CentreX + g.HalfWidth > minX && g.StartZ < maxZ && g.EndZ > minZ) output.Add(g);
                }
            }
        }

        // From here on a thing belongs to the rectangle its middle stands in, [minX, maxX) x [minZ, maxZ), so no two chunks have one

        /// <summary>The fishing shacks that stand in the rectangle, added to output.</summary>
        public static void ShacksInRect(int seed, double minX, double minZ, double maxX, double maxZ, List<LakeShack> output)
        {
            if (output == null || !Plans(seed, minX, minZ, maxX, maxZ)) return;
            foreach (LakePlan plan in _found) foreach (LakeShack o in plan.Shacks) if (In(o.X, o.Z, minX, minZ, maxX, maxZ)) output.Add(o);
        }

        /// <summary>The fishing holes in the rectangle, added to output.</summary>
        public static void HolesInRect(int seed, double minX, double minZ, double maxX, double maxZ, List<LakeHole> output)
        {
            if (output == null || !Plans(seed, minX, minZ, maxX, maxZ)) return;
            foreach (LakePlan plan in _found) foreach (LakeHole o in plan.Holes) if (In(o.X, o.Z, minX, minZ, maxX, maxZ)) output.Add(o);
        }

        /// <summary>
        /// The fishers in the rectangle, added to output: one to a hole, on a crate with the shack behind them, five to
        /// a village (three when light) and one at the shack that stands alone.
        /// </summary>
        public static void Fishers(int seed, double minX, double minZ, double maxX, double maxZ, bool light, List<PersonSpot> output)
        {
            if (output == null || !Plans(seed, minX, minZ, maxX, maxZ)) return;
            foreach (LakePlan plan in _found)
            {
                for (int i = 0; i < plan.Fishers.Count; i++)
                {
                    PersonSpot spot = plan.Fishers[i];
                    if (light && plan.Holes[i].Extra) continue;
                    if (In(spot.X, spot.Z, minX, minZ, maxX, maxZ)) output.Add(spot);
                }
            }
        }

        /// <summary>The marker poles in the rectangle, added to output.</summary>
        public static void PolesInRect(int seed, double minX, double minZ, double maxX, double maxZ, List<LakePole> output)
        {
            if (output == null || !Plans(seed, minX, minZ, maxX, maxZ)) return;
            foreach (LakePlan plan in _found) foreach (LakePole o in plan.Poles) if (In(o.X, o.Z, minX, minZ, maxX, maxZ)) output.Add(o);
        }

        /// <summary>The lake's own signs in the rectangle, added to output. (Its name stands on the row above it, PropLayout.SectionRowZ.)</summary>
        public static void SignsInRect(int seed, double minX, double minZ, double maxX, double maxZ, List<LakeSign> output)
        {
            if (output == null || !Plans(seed, minX, minZ, maxX, maxZ)) return;
            foreach (LakePlan plan in _found) foreach (LakeSign o in plan.Signs) if (In(o.X, o.Z, minX, minZ, maxX, maxZ)) output.Add(o);
        }

        /// <summary>The trees of the points and the near bank that stand in the rectangle, added to output: for TreeLineArt, every one with a trunk.</summary>
        public static void TreesInRect(int seed, double minX, double minZ, double maxX, double maxZ, List<TreeLineTree> output)
        {
            if (output == null || !Plans(seed, minX, minZ, maxX, maxZ)) return;
            foreach (LakePlan plan in _found) foreach (TreeLineTree o in plan.Trees) if (In(o.X, o.Z, minX, minZ, maxX, maxZ)) output.Add(o);
        }

        /// <summary>
        /// The coins in the rectangle, added to output: a trail down a gate of the first thin field, which shows the way
        /// through, and one straight over a patch of the second, for who is fast enough. Part of
        /// TerrainFeatures.CoinTrailsInRect, which lays them.
        /// </summary>
        public static void CoinsInRect(int seed, double minX, double minZ, double maxX, double maxZ, List<TerrainFeatures.TrailCoin> output)
        {
            if (output == null || !Plans(seed, minX, minZ, maxX, maxZ)) return;
            foreach (LakePlan plan in _found) foreach (TerrainFeatures.TrailCoin o in plan.Coins) if (In(o.X, o.Z, minX, minZ, maxX, maxZ)) output.Add(o);
        }

        #endregion

        #region What the rest of the mountain asks

        /// <summary>
        /// True where scattered things must not stand: on the ice and ShoreClear round it, in and just round every
        /// place kept here, by the lake's signs and against its trees. The rest of the banks is left, where the
        /// couloir's warnings stand. Part of TerrainFeatures.IsReserved.
        /// </summary>
        public static bool IsReserved(int seed, TerrainFeatureSettings s, double x, double z)
        {
            if (!On(s) || !TryGetPlace(x, z, out int cycle, out int lane, out double u, out double v)) return false;
            if (ShoreAcross(seed, cycle, lane, u, v) <= ShoreClear) return true;

            LakePlan plan = PlanAt(seed, cycle, lane);
            foreach (LakeArea a in plan.Areas) if (a.Contains(x, z, 2)) return true;
            foreach (LakeSign sign in plan.Signs) if (Near(sign.X, sign.Z, x, z, 4)) return true;
            return plan.NearTree(x, z, 3);
        }

        /// <summary>
        /// True on the strip of snow between the ice (from near metres off it) and ShoreClear where only that strip is
        /// reserved: off every place kept here, the signs and the trunks. Reeds may stand there (PlantLayout).
        /// </summary>
        public static bool OpenShore(int seed, TerrainFeatureSettings s, double x, double z, double near)
        {
            if (!On(s) || !TryGetPlace(x, z, out int cycle, out int lane, out double u, out double v)) return false;
            double shore = ShoreAcross(seed, cycle, lane, u, v);
            if (shore < near || shore > ShoreClear) return false;

            LakePlan plan = PlanAt(seed, cycle, lane);
            foreach (LakeArea a in plan.Areas) if (a.Contains(x, z, 2)) return false;
            foreach (LakeSign sign in plan.Signs) if (Near(sign.X, sign.Z, x, z, 4)) return false;
            return !plan.NearTree(x, z, 1.5);
        }

        /// <summary>The whole section: the mountain's own park lines keep off.</summary>
        public static bool BlocksPark(int seed, TerrainFeatureSettings s, double x, double z)
        {
            return On(s) && TryGetPlace(x, z, out _, out _, out _, out _);
        }

        /// <summary>True where no pickup may go: over thin ice, in or against a shack, on the rink, the curling sheet, at the fishing's hole or under the rail.</summary>
        public static bool Blocks(int seed, TerrainFeatureSettings s, double x, double z)
        {
            if (!On(s) || !TryGetPlace(x, z, out int cycle, out int lane, out double u, out double v)) return false;
            LakePlan plan = PlanAt(seed, cycle, lane);
            if (plan.CellAt(u, v) == Thin || plan.NearShack(x, z, 1.5) || plan.NearTree(x, z, 1.5)) return true;
            foreach (LakeArea a in plan.Areas)
            {
                if ((a.Kind == LakeAreaKind.Hockey || a.Kind == LakeAreaKind.CurlingSheet || a.Kind == LakeAreaKind.RailSlot || a.Kind == LakeAreaKind.FishingSpot) && a.Contains(x, z)) return true;
            }
            return false;
        }

        /// <summary>
        /// True where a rider may not be stood up: in or against a shack or a trunk, on the curling sheet, under the
        /// rail, and on thin ice or in the Runway above it, for they start slowly. The gates are open all the way
        /// up and down, and so is the rink.
        /// </summary>
        public static bool BlocksRider(int seed, TerrainFeatureSettings s, double x, double z)
        {
            return On(s) && TryGetPlace(x, z, out int cycle, out int lane, out _, out _) && KeepsRiderOff(PlanAt(seed, cycle, lane), x, z);
        }

        private static bool KeepsRiderOff(LakePlan plan, double x, double z)
        {
            foreach (LakePatch p in plan.Patches)
            {
                if (x > p.MinX - 1 && x < p.MaxX + 1 && z > p.StartZ - Runway && z < p.EndZ + 1) return true;
            }
            foreach (LakeArea a in plan.Areas)
            {
                if (a.Kind == LakeAreaKind.CurlingSheet && a.Contains(x, z, RiderRelocation.Reach)) return true;
                if (a.Kind == LakeAreaKind.RailSlot && z >= a.StartZ && z <= a.EndZ && Math.Abs(x - a.CentreX) < RiderRelocation.Reach) return true;
            }
            return plan.NearShack(x, z, RiderRelocation.Reach) || plan.NearTree(x, z, RiderRelocation.TreeClear);
        }

        /// <summary>
        /// The x nearest to x at z where a rider may be stood up (BlocksRider): x itself nearly everywhere, and by the
        /// thin ice the nearest gate. The safe line when there is none within 120 m; x itself outside the section.
        /// </summary>
        public static double NearestOpenX(int seed, double x, double z)
        {
            if (!TryGetPlace(x, z, out int cycle, out int lane, out _, out _)) return x;
            LakePlan plan = PlanAt(seed, cycle, lane);
            for (int step = 0; step <= 60; step++)
            {
                if (!KeepsRiderOff(plan, x + step * 2, z)) return x + step * 2;
                if (!KeepsRiderOff(plan, x - step * 2, z)) return x - step * 2;
            }
            return SafeX(seed, x, z);
        }

        /// <summary>
        /// Where somebody who went through the ice at (x, z) is stood up again: straight on down the lake, WaterClear
        /// past the end of that thin field, on thick ice with nothing in the way. Always further down, by less than
        /// 140 m, so nobody goes in twice at the same place. False when (x, z) is not in a thin field.
        /// </summary>
        public static bool TryOutOfWater(int seed, double x, double z, out double outX, out double outZ)
        {
            outX = x;
            outZ = z;
            if (!TryGetPlace(x, z, out int cycle, out int lane, out _, out double v)) return false;
            double to = v >= FieldFrom(0) && v <= Field1To ? Field1To : v >= FieldFrom(1) && v <= Field2To ? Field2To : -1;
            if (to < 0) return false;

            LakePlan plan = PlanAt(seed, cycle, lane);
            outZ = z - v + to + WaterClear;
            for (int step = 0; step <= 30; step++)
            {
                for (int way = -1; way <= 1; way += 2)
                {
                    double across = x + way * step * 2;
                    double u = across - LaneX(lane);
                    if (Math.Abs(u) > IceHalf - ShoreRagged - 2 || KeepsRiderOff(plan, across, outZ) || plan.CellAt(u, to + WaterClear) == Thin) continue;
                    outX = across;
                    return true;
                }
            }
            return false;
        }

        /// <summary>
        /// Something runs from (fromX, fromZ) for (toX, toZ) and a shack stands on the straight line, less than 60 m
        /// ahead: true with a place beside it to run for first, on the side the line passes on already. False when
        /// the way is free, and for who runs for somebody at that shack. AFrameLayout.TryWayRound for the lake.
        /// </summary>
        public static bool TryWayRound(int seed, TerrainFeatureSettings s, double fromX, double fromZ, double toX, double toZ, out double x, out double z)
        {
            const double LookAhead = 60, WayClear = 2.5, Brush = 1;
            x = toX;
            z = toZ;
            double dx = toX - fromX, dz = toZ - fromZ, far = Math.Sqrt(dx * dx + dz * dz);
            if (!On(s) || !(far > 1) || !(far < 1e6) || !TryGetPlace(fromX, fromZ, out int cycle, out int lane, out _, out _)) return false;
            dx /= far;
            dz /= far;

            double nearest = Math.Min(far, LookAhead);
            bool found = false;
            foreach (LakeShack o in PlanAt(seed, cycle, lane).Shacks)
            {
                double along = (o.X - fromX) * dx + (o.Z - fromZ) * dz, off = (o.X - fromX) * dz - (o.Z - fromZ) * dx, reach = o.Reach + Brush;
                if (along <= 0 || along >= nearest || Math.Abs(off) >= reach) continue;
                if ((o.X - toX) * (o.X - toX) + (o.Z - toZ) * (o.Z - toZ) < reach * reach) continue;
                nearest = along;
                found = true;
                double way = off > 0 ? -1 : 1;
                x = o.X + way * dz * (o.Reach + WayClear);
                z = o.Z - way * dx * (o.Reach + WayClear);
            }
            return found;
        }

        /// <summary>
        /// The lake's long grind lines whose top end stands in the rectangle, added to output: one to a lake, a
        /// rope with pennants down the middle of the RailSlot area, from thick ice over the first thin field to
        /// thick ice again.
        /// </summary>
        public static void RailLines(int seed, TerrainFeatureSettings s, double minX, double minZ, double maxX, double maxZ, List<RailLineSpec> output)
        {
            if (!On(s) || output == null) return;
            CyclesIn(minZ, maxZ, out int first, out int last);
            for (int cycle = first; cycle <= last; cycle++)
            {
                double top = CourseMap.SectionStart(CourseSection.Lake, cycle);
                if (minZ >= top + CourseMap.LakeLength || maxZ <= top) continue;
                for (int lane = LaneOf(minX); lane <= LaneOf(maxX); lane++)
                {
                    foreach (LakeArea a in PlanAt(seed, cycle, lane).Areas)
                    {
                        if (a.Kind != LakeAreaKind.RailSlot || !In(a.CentreX, a.StartZ + RailInset, minX, minZ, maxX, maxZ)) continue;
                        RailLineSpec line = RailLineSpec.Straight(RailLineLook.RopeLine, a.CentreX, a.StartZ + RailInset, a.CentreX, a.EndZ - RailInset);
                        LongRailSupers.Dress(ref line, cycle * 31 + lane & 0x7FFF);
                        output.Add(line);
                    }
                }
            }
        }

        // The rail's ends stand this far inside their area
        private const double RailInset = 1;

        #endregion

        #region Shared

        // The cycles whose lakes a stretch of z reaches: none when last is before first
        private static void CyclesIn(double minZ, double maxZ, out int first, out int last)
        {
            first = Math.Max(0, CourseMap.CycleOf(minZ));
            last = maxZ < CourseMap.HighCountryZ ? -1 : CourseMap.CycleOf(maxZ);
        }

        private static bool In(double x, double z, double minX, double minZ, double maxX, double maxZ)
        {
            return x >= minX && x < maxX && z >= minZ && z < maxZ;
        }

        private static bool Near(double ax, double az, double x, double z, double reach)
        {
            double dx = ax - x, dz = az - z;
            return dx * dx + dz * dz < reach * reach;
        }

        // The lakes the last rectangle reached
        private static readonly List<LakePlan> _found = new List<LakePlan>();

        private static bool Plans(int seed, double minX, double minZ, double maxX, double maxZ)
        {
            _found.Clear();
            if (!(maxX > minX) || !(maxZ > minZ) || !Reaches(minZ, maxZ)) return false;

            CyclesIn(minZ, maxZ, out int first, out int last);
            for (int cycle = first; cycle <= last; cycle++)
            {
                if (CourseMap.SectionStart(CourseSection.Lake, cycle) >= maxZ || CourseMap.SectionEnd(CourseSection.Lake, cycle) <= minZ) continue;
                for (int lane = LaneOf(minX); lane <= LaneOf(maxX); lane++) _found.Add(PlanAt(seed, cycle, lane));
            }
            return _found.Count > 0;
        }

        #endregion
    }
}
