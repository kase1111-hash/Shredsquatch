using System;
using System.Collections.Generic;
using Shredsquatch.Npc;
using Shredsquatch.Player;

namespace Shredsquatch.Terrain
{
    /// <summary>
    /// Everything that has a place in the light show (CourseSection.LightShow), the slope of lights below the
    /// glacier, and what the rest of the mountain asks about it. Every lane of the slope, LanePitch wide, has a
    /// show of its own (LightShowLayout.Plan.cs): one groomed drive that nothing ever stands on, the things to look at
    /// beside it. It is a rest between two hard sections, so there is nothing to be afraid of: the hedges
    /// burst into snow, and only trunks, houses and the pole are solid, all of them off the drive.
    ///
    /// Course metres in doubles; pure in the seed, so every chunk and every system gets the same answer.
    /// SectionLayouts asks this and the other layouts of the sections, and is part of TerrainFeatures.IsReserved and
    /// BlocksPark, so nothing here may ask those, nor LiftLayout, RailLineLayout or CragLayout. Engine-free.
    /// Salts 600-639 are the light show's.
    /// </summary>
    public static partial class LightShowLayout
    {
        /// <summary>One light show to every lane of this width across the slope (m): half a trick park's lane, so nobody passes far from one.</summary>
        public const double LanePitch = 256;

        /// <summary>
        /// Nothing may be reserved, blocked or built over the section's last metres (m): the BOULDER FIELD signs stand
        /// there (PropLayout.BouldersSignBefore, 8 m either way).
        /// </summary>
        public const double SignRoom = 42;

        #region Where

        /// <summary>Is the light show there at all with these settings?</summary>
        public static bool On(TerrainFeatureSettings s) => s != null && s.Enabled && s.Sections;

        /// <summary>True when a light show, of any cycle, lies between minZ and maxZ: the first thing to ask for a chunk.</summary>
        public static bool Reaches(double minZ, double maxZ) => CourseMap.Reaches(CourseSection.LightShow, minZ, maxZ);

        /// <summary>
        /// Which show (x, z) is in, and where: u metres across from its lane's middle (-LanePitch / 2 to
        /// LanePitch / 2), v metres into the section. False outside the section.
        /// </summary>
        public static bool TryGetPlace(double x, double z, out int cycle, out int lane, out double u, out double v)
        {
            cycle = lane = 0;
            u = v = 0;
            if (!(z >= CourseMap.HighCountryZ + CourseMap.LightShowOffset)) return false;
            cycle = CourseMap.CycleOf(z);
            v = z - CourseMap.SectionStart(CourseSection.LightShow, cycle);
            if (v < 0 || v >= CourseMap.LightShowLength) return false;
            lane = LaneOf(x);
            u = x - LaneX(lane);
            return true;
        }

        /// <summary>The lane x is in (the line between two belongs to the one on its right), and the course x of a lane's middle.</summary>
        public static int LaneOf(double x) => (int)Math.Floor(x / LanePitch + 0.5);
        public static double LaneX(int lane) => lane * LanePitch;

        #endregion

        #region What the chunks lay

        /// <summary>
        /// Everything whose middle is in the course rectangle, added to output, without the extras when light. One
        /// thing belongs to one chunk, though it may reach over that chunk's edge.
        /// </summary>
        public static void ItemsInRect(int seed, double minX, double minZ, double maxX, double maxZ, bool light, List<LightShowItem> output)
        {
            if (output == null || !Plans(seed, minX, minZ, maxX, maxZ)) return;
            foreach (Plan plan in _found) foreach (LightShowItem o in plan.Items) if ((!light || !o.Extra) && In(o.X, o.Z, minX, minZ, maxX, maxZ)) output.Add(o);
        }

        /// <summary>
        /// Where the giant tree of a lane stands in the show that comes next at course z: the one one is in, until one is past its tree, or
        /// the one of this lap still to come. False with none to come any more.
        /// </summary>
        public static bool TryGetTree(int seed, TerrainFeatureSettings s, int lane, double z, out double x, out double treeZ)
        {
            x = treeZ = 0;
            int cycle = CourseMap.CycleOf(z);
            if (!On(s) || cycle < 0) return false;
            LightShowItem tree = PlanAt(seed, cycle, lane).Tree;
            x = tree.X;
            treeZ = tree.Z;
            return treeZ > z;
        }

        /// <summary>What there is to ride into in the rectangle, added to output: the trunks of trees that are left out when light are, too.</summary>
        public static void SolidsInRect(int seed, double minX, double minZ, double maxX, double maxZ, bool light, List<LightShowSolid> output)
        {
            if (output == null || !Plans(seed, minX, minZ, maxX, maxZ)) return;
            foreach (Plan plan in _found)
            {
                for (int i = 0; i < plan.Solids.Count; i++)
                {
                    if (light && plan.TreeSolids.TryGetValue(i, out bool extra) && extra) continue;
                    if (In(plan.Solids[i].X, plan.Solids[i].Z, minX, minZ, maxX, maxZ)) output.Add(plan.Solids[i]);
                }
            }
        }

        /// <summary>
        /// The coins that stand in the course rectangle [minX, maxX) x [minZ, maxZ), added to output. Part of
        /// TerrainFeatures.CoinTrailsInRect, which lays them, on reserved ground too: trails that lead down the drives.
        /// </summary>
        public static void CoinsInRect(int seed, double minX, double minZ, double maxX, double maxZ, List<TerrainFeatures.TrailCoin> output)
        {
            if (output == null || !Plans(seed, minX, minZ, maxX, maxZ)) return;
            foreach (Plan plan in _found) foreach (TerrainFeatures.TrailCoin o in plan.Coins) if (In(o.X, o.Z, minX, minZ, maxX, maxZ)) output.Add(o);
        }

        /// <summary>
        /// The people who belong in the rectangle, added to output, fewer when light: families who look at the lights, elves at
        /// work, and one of the elves on the standing sleigh. PeopleDirector asks this near the light show and gives the nearest a body.
        /// </summary>
        public static void PeopleInRect(int seed, double minX, double minZ, double maxX, double maxZ, bool light, List<PersonSpot> output)
        {
            if (output == null || !Plans(seed, minX, minZ, maxX, maxZ)) return;
            foreach (Plan plan in _found)
            {
                for (int i = 0; i < plan.People.Count; i++)
                {
                    if (light && plan.PersonExtra[i]) continue;
                    PersonSpot spot = plan.People[i];
                    if (In(spot.X, spot.Z, minX, minZ, maxX, maxZ)) output.Add(spot);
                }
            }
        }

        /// <summary>The long grind lines whose top end stands in the rectangle, added to output (part of SectionLayouts.RailLines). None: the drive is a rest.</summary>
        public static void RailLines(int seed, TerrainFeatureSettings s, double minX, double minZ, double maxX, double maxZ, List<RailLineSpec> output)
        {
        }

        /// <summary>How packed the snow is at (x, z), 0 to 1: the drives through the lights (GroundTint), from the top of the section to where the show ends.</summary>
        public static double Packed(int seed, double x, double z)
        {
            if (!TryGetPlace(x, z, out int cycle, out int lane, out double u, out double v)) return 0;
            double off = Math.Abs(u - DriveU(seed, cycle, lane, v));
            return (1 - TerrainFeatures.Smooth(DriveHalf - 0.5, DriveHalf + 1.5, off)) * TerrainFeatures.Smooth(10, 40, v)
                * (1 - TerrainFeatures.Smooth(LastV, LastV + 20, v));
        }

        #endregion

        #region What the rest of the mountain asks

        // Scattered things keep this far from the drive's middle, and from everything beyond that (m)
        private const double DriveRoom = 30, ItemRoom = 2.5;

        /// <summary>
        /// True where scattered things must not stand: the drive and what stands beside it, and close round everything further
        /// out. Part of TerrainFeatures.IsReserved.
        /// </summary>
        public static bool IsReserved(int seed, TerrainFeatureSettings s, double x, double z)
        {
            if (!On(s) || !TryGetPlace(x, z, out int cycle, out int lane, out double u, out double v) || v >= LastV) return false;
            return Math.Abs(u - DriveU(seed, cycle, lane, v)) < DriveRoom || Near(PlanAt(seed, cycle, lane), x, z, ItemRoom, true);
        }

        /// <summary>The whole section: the mountain's own park lines keep off.</summary>
        public static bool BlocksPark(int seed, TerrainFeatureSettings s, double x, double z)
        {
            return On(s) && TryGetPlace(x, z, out _, out _, out _, out _);
        }

        /// <summary>True where no pickup may go: in or against a house, a trunk or a hedge. The drive is free all the way down.</summary>
        public static bool Blocks(int seed, TerrainFeatureSettings s, double x, double z)
        {
            return On(s) && TryGetPlace(x, z, out int cycle, out int lane, out _, out double v) && v < LastV && Near(PlanAt(seed, cycle, lane), x, z, 1.5, false);
        }

        /// <summary>True where a rider may not be stood up: in or against a house, a trunk or a hedge.</summary>
        public static bool BlocksRider(int seed, TerrainFeatureSettings s, double x, double z)
        {
            return On(s) && TryGetPlace(x, z, out int cycle, out int lane, out _, out double v) && v < LastV && KeepsRiderOff(PlanAt(seed, cycle, lane), x, z);
        }

        private static bool KeepsRiderOff(Plan plan, double x, double z) => Near(plan, x, z, RiderRelocation.Reach, false);

        // Within room of something solid or something that bursts; of a post, a cane or a fence too when all is on
        private static bool Near(Plan plan, double x, double z, double room, bool all)
        {
            foreach (LightShowSolid o in plan.Solids)
            {
                if (Math.Abs(o.Z - z) < o.Reach + room && o.Distance(x, z) < room) return true;
            }
            foreach (LightShowItem o in plan.Items)
            {
                // Most of a lane is far away, and a reach is dearer to ask for than a z
                if (Math.Abs(o.Z - z) > MostReach + room) continue;
                if (!all && !o.Bursts || o.Kind <= LightShowKind.LastArch || o.Kind == LightShowKind.Workshop) continue;
                double reach = o.Reach + room;
                if (Math.Abs(o.Z - z) > reach || Math.Abs(o.X - x) > reach) continue;
                LightShowItem.Footprint(o.Kind, out float wide, out float deep, out _);
                var box = new LightShowSolid { X = o.X, Z = o.Z, Yaw = o.Yaw, HalfWide = wide * o.Size, HalfLong = deep * o.Size };
                if (box.Distance(x, z) < room) return true;
            }
            return false;
        }

        /// <summary>
        /// The x nearest to x at z where a rider may be stood up (BlocksRider), for OpenSnow and SnowAhead to look
        /// round first: x itself on open snow and outside the section.
        /// </summary>
        public static double NearestOpenX(int seed, double x, double z)
        {
            if (!TryGetPlace(x, z, out int cycle, out int lane, out _, out double v) || v >= LastV) return x;
            for (int step = 0; step <= 60; step++)
            {
                for (int way = -1; way <= 1; way += 2)
                {
                    double at = x + way * step * 2;
                    int there = LaneOf(at);
                    if (!KeepsRiderOff(PlanAt(seed, cycle, there), at, z)) return at;
                }
            }
            return LaneX(lane) + DriveU(seed, cycle, lane, v);
        }

        /// <summary>
        /// Something runs from (fromX, fromZ) for (toX, toZ) and a solid stands on the straight line: true with a place
        /// beside it to run for first (as LakeLayout.TryWayRound, for SasquatchAI). False with (toX, toZ) itself when
        /// the way is free, and for who runs for somebody at that house. Hedges do not count: it goes through them as a rider does.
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
            foreach (LightShowSolid o in PlanAt(seed, cycle, lane).Solids)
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

        #endregion
    }
}
