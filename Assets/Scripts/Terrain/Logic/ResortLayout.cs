using System;
using System.Collections.Generic;
using Shredsquatch.Npc;

namespace Shredsquatch.Terrain
{
    /// <summary>
    /// Everything that has a place in the mountain resort (CourseSection.Resort), below the Alpine Lodge, and what
    /// the rest of the mountain asks about it.
    ///
    /// Boulevards run straight down the slope, StreetPitch apart with one on x = 0, crossed by four roads
    /// (ResortStreetPlan drives on both). Going out from a boulevard's middle: two lanes each way, a kerb, a
    /// pavement eight metres wide with nothing on it but the shops' folding signs, then a tall apartment house
    /// seen as an H from above, with a breezeway through its middle bar, or two low houses with a lane behind
    /// them; and halfway to the next boulevard a court of open snow with the hot springs (HotSpringLayout). So
    /// there are always four ways down side by side: the road, the pavement, the breezeways and the springs.
    ///
    /// Course metres in doubles; pure in the seed, so every chunk and every system gets the same answer.
    /// SectionLayouts asks this and the other layouts of the sections, and is part of TerrainFeatures.IsReserved and
    /// BlocksPark, so nothing here may ask those, nor LiftLayout, RailLineLayout or CragLayout. Engine-free, and
    /// for the main thread: a few lists are used over and over.
    /// Salts 560-589 are the resort's, 590-599 its hot springs'.
    /// </summary>
    public static partial class ResortLayout
    {
        /// <summary>
        /// Nothing of the resort may be reserved, blocked or built over its last metres (m): the top station of the gondolas
        /// above the next town stands on the moguls or there (LiftLayout.GondolaZoneAbove), and finds no place on
        /// reserved ground.
        /// </summary>
        public const double LiftRoom = 80;

        /// <summary>Nor over its first metres (m): THE RESORT signs stand there (PropLayout.ResortSignAfter, 8 m either way).</summary>
        public const double SignRoom = 22;

        #region Where

        /// <summary>Is the resort there at all with these settings?</summary>
        public static bool On(TerrainFeatureSettings s) => s != null && s.Enabled && s.Sections;

        /// <summary>True when a resort, of any cycle, lies between minZ and maxZ: the first thing to ask for a chunk.</summary>
        public static bool Reaches(double minZ, double maxZ) => CourseMap.Reaches(CourseSection.Resort, minZ, maxZ);

        /// <summary>The course z where a cycle's resort begins (v = 0).</summary>
        public static double Start(int cycle) => CourseMap.SectionStart(CourseSection.Resort, cycle);

        /// <summary>Which cycle's resort z is in, and v metres into it. False outside the section.</summary>
        public static bool TryGetPlace(double z, out int cycle, out double v)
        {
            cycle = 0;
            v = 0;
            if (!(z >= CourseMap.HighCountryZ + CourseMap.ResortOffset)) return false;
            cycle = CourseMap.CycleOf(z);
            v = z - CourseMap.SectionStart(CourseSection.Resort, cycle);
            return v >= 0 && v < CourseMap.ResortLength;
        }

        #endregion

        #region What the chunks lay

        /// <summary>
        /// The people who belong in the rectangle, added to output, fewer when light. PeopleDirector asks this near
        /// the resort and gives the nearest a body (ResortPeopleLayout).
        /// </summary>
        public static void PeopleInRect(int seed, double minX, double minZ, double maxX, double maxZ, bool light, List<PersonSpot> output)
        {
            ResortPeopleLayout.SpotsInRect(seed, minX, minZ, maxX, maxZ, light, output);
        }

        /// <summary>
        /// The long grind lines whose top end stands in the rectangle, added to output (part of SectionLayouts.RailLines).
        /// None: the resort's handrails are short, and are built with it (ResortItemKind.HandRail).
        /// </summary>
        public static void RailLines(int seed, TerrainFeatureSettings s, double minX, double minZ, double maxX, double maxZ, List<RailLineSpec> output)
        {
        }

        /// <summary>How packed the snow is at (x, z), 0 to 1: the boulevards and roads all of it, the ways through the houses half (GroundTint).</summary>
        public static double Packed(int seed, double x, double z)
        {
            if (!TryGetPlace(z, out _, out double v) || v < StreetFrom || v >= StreetTo) return 0;
            double d = Math.Abs(x - StreetX(StreetOf(x)));
            if (d < HouseD) return 1;
            double edge = Math.Min(1, Math.Min(v - StreetFrom, StreetTo - v) / 12);
            if (InCrossing(v)) return Math.Max(0.8, edge);
            return edge * Math.Max(0.35, 0.8 - 0.12 * Math.Max(0, Math.Abs(d - CourtD) - 2.5));
        }

        #endregion

        #region What the rest of the mountain asks

        /// <summary>
        /// True where scattered things must not stand: over all of the built-up stretch (every tree, rock and ramp of the
        /// resort is planned), but not over its first SignRoom and last LiftRoom metres. Part of TerrainFeatures.IsReserved.
        /// </summary>
        public static bool IsReserved(int seed, TerrainFeatureSettings s, double x, double z)
        {
            return On(s) && TryGetPlace(z, out _, out double v) && v >= StreetFrom && v < StreetTo;
        }

        /// <summary>The whole section: the mountain's own park lines keep off.</summary>
        public static bool BlocksPark(int seed, TerrainFeatureSettings s, double x, double z)
        {
            return On(s) && TryGetPlace(z, out _, out _);
        }

        /// <summary>True where no pickup may go: in a lane, on a road across, in or on anything built, in a spring, at a folding sign.</summary>
        public static bool Blocks(int seed, TerrainFeatureSettings s, double x, double z)
        {
            if (!On(s) || !TryGetPlace(z, out _, out double v) || v < StreetFrom || v >= StreetTo) return false;
            return InCrossing(v) || Taken(seed, x, z, 1.0, 1.0);
        }

        /// <summary>
        /// True where a rider may not be stood up: in a lane, within a body's room of a wall, in a spring, right
        /// above a folding sign. The roads across are StreetPlans.OnCrossRoad's to refuse.
        /// </summary>
        public static bool BlocksRider(int seed, TerrainFeatureSettings s, double x, double z)
        {
            return On(s) && TryGetPlace(z, out _, out double v) && v >= StreetFrom && v < StreetTo && Taken(seed, x, z, RiderRoom, 5.0);
        }

        /// <summary>
        /// True when something solid stands within margin m of (x, z), from the ground up: a boulder breaks on it
        /// (AvalancheDirector). The breezeways are open.
        /// </summary>
        public static bool BlocksStone(int seed, TerrainFeatureSettings s, double x, double z, double margin)
        {
            return On(s) && TryGetPlace(z, out _, out _) && InSolid(seed, x, z, margin);
        }

        /// <summary>Room left round a rider who is stood up: RiderRelocation's reach and a little (m).</summary>
        public const double RiderRoom = 1.6;

        // The ways down a rider may be put on, out from a boulevard's middle: the pavement between the two rows of signs,
        // its kerb, the breezeways' line, the lane behind the low houses, and either side of the springs
        private static readonly double[] OpenLines = { 11, 7.9, 13.3, CourtD, CourtD - 3, CourtD + 3, 43, 51, 53.5, 56, 60, 64 };

        /// <summary>
        /// The x nearest to x at z where a rider may be stood up (BlocksRider), for OpenSnow and SnowAhead to look
        /// round first: x itself on open snow and outside the section.
        /// </summary>
        public static double NearestOpenX(int seed, double x, double z)
        {
            if (!TryGetPlace(z, out _, out double v) || v < StreetFrom || v >= StreetTo || !Taken(seed, x, z, RiderRoom, 5.0)) return x;
            double best = x, nearest = double.PositiveInfinity;
            int k = StreetOf(x);
            for (int street = k - 1; street <= k + 1; street++)
            {
                for (int side = -1; side <= 1; side += 2)
                {
                    for (int i = 0; i < OpenLines.Length; i++)
                    {
                        double at = StreetX(street) + side * OpenLines[i], off = Math.Abs(at - x);
                        if (off >= nearest || Taken(seed, at, z, RiderRoom, 5.0)) continue;
                        nearest = off;
                        best = at;
                    }
                }
            }
            return best;
        }

        // How far ahead TryWayRound looks, how much room it leaves and how close a line may pass (m)
        private const double LookAhead = 90, WayClear = 2.5, Brush = 1.2;
        private static readonly List<ResortSolid> _way = new List<ResortSolid>();

        /// <summary>
        /// Something runs from (fromX, fromZ) for (toX, toZ) and a solid stands on the straight line: true with a place
        /// beside it to run for first (as LakeLayout.TryWayRound, for SasquatchAI): the corners of the shortest way
        /// round it, one after the other. False with (toX, toZ) itself when the way is free, or when it runs for somebody right at that wall.
        /// </summary>
        public static bool TryWayRound(int seed, TerrainFeatureSettings s, double fromX, double fromZ, double toX, double toZ, out double x, out double z)
        {
            x = toX;
            z = toZ;
            double dx = toX - fromX, dz = toZ - fromZ, far = Math.Sqrt(dx * dx + dz * dz);
            if (!On(s) || !(far > 1) || !(far < 1e6) || !Reaches(Math.Min(fromZ, toZ), Math.Max(fromZ, toZ) + 1)) return false;
            double most = Math.Min(1, LookAhead / far), endX = fromX + dx * most, endZ = fromZ + dz * most;

            _way.Clear();
            SolidsInRect(seed, Math.Min(fromX, endX) - 2, Math.Min(fromZ, endZ) - 2, Math.Max(fromX, endX) + 2, Math.Max(fromZ, endZ) + 2, _way);
            double nearest = double.PositiveInfinity;
            bool found = false;
            for (int i = 0; i < _way.Count; i++)
            {
                ResortSolid o = _way[i];
                if (o.Contains(toX, toZ, Brush) || !Crosses(o, fromX, fromZ, endX, endZ, Brush, out double at) || at >= nearest) continue;
                nearest = at;
                found = true;
                Corner(o, fromX, fromZ, toX, toZ, out x, out z);
            }
            _way.Clear();
            return found;
        }

        // The corner of a solid to run for: the first on the shortest way round it, WayClear m out from the wall
        private static void Corner(in ResortSolid o, double fromX, double fromZ, double toX, double toZ, out double x, out double z)
        {
            double grow = o.Contains(fromX, fromZ, Brush) ? 0.1 : Brush, least = double.PositiveInfinity;
            x = toX;
            z = toZ;
            for (int c = 0; c < 4; c++)
            {
                At(o, c, out double cx, out double cz);
                double way = Far(fromX, fromZ, cx, cz);
                // Not the one it is at, and none it would have to go through the wall for (but any, from inside it)
                if (way < 0.7) continue;
                if (Crosses(o, fromX, fromZ, cx, cz, grow, out _)) way += 1000;
                way += Math.Min(Round(o, c, 1, toX, toZ), Round(o, c, 3, toX, toZ));
                if (way >= least) continue;
                least = way;
                x = cx;
                z = cz;
            }
        }

        // From corner c on round the solid, corner by corner one way, until nothing stands between it and the place to go to
        private static double Round(in ResortSolid o, int c, int turn, double toX, double toZ)
        {
            double way = 0;
            At(o, c, out double x, out double z);
            for (int i = 0; i < 3 && Crosses(o, x, z, toX, toZ, Brush, out _); i++)
            {
                c = (c + turn) & 3;
                At(o, c, out double nx, out double nz);
                way += Far(x, z, nx, nz);
                x = nx;
                z = nz;
            }
            return way + Far(x, z, toX, toZ);
        }

        private static void At(in ResortSolid o, int corner, out double x, out double z)
        {
            x = corner == 0 || corner == 3 ? o.X0 - WayClear : o.X1 + WayClear;
            z = corner < 2 ? o.Z0 - WayClear : o.Z1 + WayClear;
        }

        private static double Far(double x0, double z0, double x1, double z1) => Math.Sqrt((x1 - x0) * (x1 - x0) + (z1 - z0) * (z1 - z0));

        // Whether a line comes within grow m of a solid, and how far along it that is (0 to 1)
        private static bool Crosses(in ResortSolid o, double x0, double z0, double x1, double z1, double grow, out double at)
        {
            double from = 0, to = 1;
            at = 0;
            if (!Clip(x0, x1 - x0, o.X0 - grow, o.X1 + grow, ref from, ref to) || !Clip(z0, z1 - z0, o.Z0 - grow, o.Z1 + grow, ref from, ref to)) return false;
            at = from;
            return from < to;
        }

        private static bool Clip(double p, double d, double low, double high, ref double from, ref double to)
        {
            if (Math.Abs(d) < 1e-9) return p > low && p < high;
            double a = (low - p) / d, b = (high - p) / d;
            from = Math.Max(from, Math.Min(a, b));
            to = Math.Min(to, Math.Max(a, b));
            return from < to;
        }

        // In a lane, in or near anything built, in a spring, or up to above m up the slope of a folding sign
        private static bool Taken(int seed, double x, double z, double room, double above)
        {
            if (Math.Abs(x - StreetX(StreetOf(x))) < LaneOuter + 0.6) return true;
            if (InSolid(seed, x, z, room) || HotSpringLayout.Near(seed, x, z, room)) return true;
            _built.Clear();
            ItemsInRect(seed, x - 12, z - 20, x + 12, z + 20, _built);
            for (int i = 0; i < _built.Count; i++)
            {
                ResortItem o = _built[i];
                bool ridden = o.Kind == ResortItemKind.Kicker || o.Kind == ResortItemKind.HandRail || o.Kind == ResortItemKind.Apartments;
                if (!ridden) continue;
                double wide = o.Kind == ResortItemKind.Apartments ? PassHalf : o.Width * 0.5, from = o.MinZ, to = o.MaxZ;
                if (o.Kind == ResortItemKind.Apartments)
                {
                    // Under the bar: what looks for the snow from above finds a roof
                    from += BarFrom;
                    to = from + BarLength;
                }
                if (Math.Abs(x - o.X) < wide + room * 0.5 && z > from - room && z < to + room * 0.5) return true;
            }
            return NearSign(seed, x, z, 0.95, above);
        }

        private static readonly List<ResortItem> _built = new List<ResortItem>();
        private static readonly List<ResortSolid> _solid = new List<ResortSolid>();

        private static bool InSolid(int seed, double x, double z, double margin)
        {
            _solid.Clear();
            SolidsInRect(seed, x - margin, z - margin, x + margin, z + margin, _solid);
            for (int i = 0; i < _solid.Count; i++)
            {
                if (_solid[i].Contains(x, z, margin)) return true;
            }
            return false;
        }

        #endregion
    }
}
