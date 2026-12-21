namespace Shredsquatch.Terrain
{
    /// <summary>
    /// Hollypine, the ski town at the top of every course cycle (CourseSection.Town): its streets
    /// down the fall line, the shops, terraces, parked cars and benches beside them, the traffic
    /// lanes and the back lanes behind the shops. Everything is a pure function of the seed and the
    /// world position. Workstream G owns this file; until it lands every query answers as if there
    /// were no town (nothing reserved, nothing blocked, everywhere open ground).
    /// </summary>
    public static class TownLayout
    {
        /// <summary>True when z is in a town's built span [start, start + RoadEnd); cycle and v (m from the town's start). Stub: false, cycle -1, v 0.</summary>
        public static bool TryGetTown(double z, out int cycle, out double v)
        {
            cycle = -1;
            v = 0;
            return false;
        }

        /// <summary>World z where a cycle's town begins (CourseMap.SectionStart(Town, cycle)).</summary>
        public static double TownStart(int cycle)
        {
            return CourseMap.SectionStart(CourseSection.Town, cycle);
        }

        /// <summary>
        /// True everywhere in a town's built span when s.Enabled and s.Sections: the town dresses
        /// itself, so trees, rocks, kickers, rails, props and coins keep off. O(1) outside a town.
        /// Part of TerrainFeatures.IsReserved; never calls back into it. Stub: false.
        /// </summary>
        public static bool IsReserved(int seed, TerrainFeatureSettings s, double x, double z)
        {
            return false;
        }

        /// <summary>True inside a shop, a parked car's slot, a lane or a terrace: where no pickup may go (PowerupSpawner). Stub: false.</summary>
        public static bool Blocks(int seed, TerrainFeatureSettings s, double x, double z)
        {
            return false;
        }

        /// <summary>
        /// True on ground a rider may be put down on (a crash's get-up, a relocation): back lanes,
        /// cross streets off the lanes, the plaza, the gate off the road, the tail, sidewalk cells
        /// clear of furniture and empty parking slots; true outside a town. Never a traffic lane.
        /// Stub: true.
        /// </summary>
        public static bool IsOpenGround(int seed, double x, double z)
        {
            return true;
        }

        /// <summary>True within margin m of a traffic lane (|d| &lt; 3.5 + margin) at v &lt; RoadEnd. Stub: false.</summary>
        public static bool InTrafficLane(int seed, double x, double z, double margin)
        {
            return false;
        }

        /// <summary>
        /// The x nearest x where a rider may be put down at z: the nearest sidewalk (a 3-6 m hop),
        /// else the centre of the nearest back lane (open snow, no traffic), within 8 m of every
        /// street cell; x itself outside a town. Stub: x.
        /// </summary>
        public static double NearestSafeX(int seed, double x, double z)
        {
            return x;
        }

        /// <summary>How packed the snow is for GroundTint, 0 to 1: lanes, parking, kerbs, sidewalks and cross streets 1; plaza and gate 0.6; else 0. Stub: 0.</summary>
        public static double Packed(int seed, double x, double z)
        {
            return 0;
        }

        /// <summary>
        /// The station lot the gondola's bottom terminal may use in a cycle's town: the back lane
        /// nearest nearX, v 30-110, half size 14 x 40 (world centre and half sizes in m). The town
        /// keeps it clear. Stub: false, all zero.
        /// </summary>
        public static bool TryGetStationLot(int seed, int cycle, double nearX, out double centreX, out double centreZ, out double halfX, out double halfZ)
        {
            centreX = 0;
            centreZ = 0;
            halfX = 0;
            halfZ = 0;
            return false;
        }
    }
}
