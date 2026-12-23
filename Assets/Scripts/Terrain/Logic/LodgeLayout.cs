using System;
using System.Collections.Generic;
using Shredsquatch.Player;

namespace Shredsquatch.Terrain
{
    /// <summary>
    /// Where the Alpine Lodges stand (CourseSection.Lodge), one to every lane (CourseMap.LodgeLane): LodgePlan
    /// lays one out, this answers for the mountain. Between two lanes a band of tall trees stands on the
    /// valley's crest, from half way down the trick park to the lodge's end, so nobody in one lane
    /// sees the next one's lodge. (StructureLayout's lodges are the small halls beside the groomed runs
    /// higher up.)
    /// Pure functions of the seed, the settings and the course position (metres, doubles), so
    /// every chunk agrees and a rebuilt chunk gets the same ones. Every question is asked for the whole
    /// mountain, so each turns away what is outside the section by z first, and answers for nothing
    /// when the settings are missing or switch the course's sections off.
    ///
    /// SectionLayouts asks all four of these layouts at once and is part of TerrainFeatures.IsReserved
    /// and BlocksPark and of LiftLayout's own clear test: nothing here may ask any of those, nor
    /// the long rails' layout. The terrain's own rules (TerrainFeatures.IsReservedByTerrain), StructureLayout
    /// and TownLayout may be asked.
    /// </summary>
    public static class LodgeLayout
    {
        public const int SaltCrest = 360, SaltCrestAcross = 361, SaltCrestHeight = 362;

        /// <summary>The crest's trees start this far above the lodge section: 400 m into the trick park.</summary>
        public const double CrestAbove = CourseMap.TrickParkLength - 400;

        /// <summary>The band's rows (m from the line between two lanes) and how far apart the trees of a row stand.</summary>
        public static readonly double[] CrestRows = { -13, -8, -3, 3, 8, 13 };
        public const double CrestPitch = 4.5;

        /// <summary>Half the band's width, boughs included.</summary>
        public const double CrestHalf = 16;

        /// <summary>A tree of the crest, in course space.</summary>
        public struct CrestTree
        {
            public double X, Z, Height;
            /// <summary>Its trunk stops a rider: the outer rows, and every other tree inside.</summary>
            public bool Solid;
            public int Variant;
        }

        /// <summary>
        /// How wide an evergreen of the lodge is (its radius, m) so far up from the snow: its boughs start
        /// low and run in to its tip. The art draws this shape and the test of the sight lines trusts it.
        /// </summary>
        public static double Crown(double height, double up)
        {
            double foot = height * CrownFoot;
            if (up < foot || up >= height) return 0;
            return height * CrownRadius * (height - up) / (height - foot);
        }

        /// <summary>The boughs start at this share of a tree's height, this share of it wide.</summary>
        public const double CrownFoot = 0.015, CrownRadius = 0.21;

        private static bool Asked(TerrainFeatureSettings s, double z)
        {
            return s != null && s.Enabled && s.Sections && z >= CourseMap.HighCountryZ;
        }

        /// <summary>Metres into the lodge section at z, below 0 in the park above it. False where neither the lodge nor its trees reach.</summary>
        private static bool Near(double z, out double v)
        {
            v = z - CourseMap.SectionStart(CourseSection.Lodge, CourseMap.CycleOf(z));
            return v >= -CrestAbove && v < CourseMap.LodgeLength;
        }

        private static bool OnCrest(double x, double margin)
        {
            double dx = Math.Abs(x - CourseMap.LodgeLane(x));
            return CourseMap.LodgeLanePitch * 0.5 - dx <= CrestHalf + margin;
        }

        /// <summary>True where scattered things must not stand: the whole of the section (the building, the forecourt, the terrace, the fences and the snow round them), and the trees on the crest. Part of TerrainFeatures.IsReserved.</summary>
        public static bool IsReserved(int seed, TerrainFeatureSettings s, double x, double z)
        {
            return Asked(s, z) && Near(z, out double v) && (v >= 0 || OnCrest(x, 0));
        }

        /// <summary>IsReserved with room round it: the mountain's own park lines keep off.</summary>
        public static bool BlocksPark(int seed, TerrainFeatureSettings s, double x, double z)
        {
            const double room = 20;
            if (!Asked(s, z)) return false;
            double v = z - CourseMap.SectionStart(CourseSection.Lodge, CourseMap.CycleOf(z));
            if (v < -CrestAbove - room || v >= CourseMap.LodgeLength + room) return false;
            return v >= -room || OnCrest(x, room);
        }

        /// <summary>True where no pickup may go: anywhere round the building, whatever is overhead or underfoot, and among the crest's trees.</summary>
        public static bool Blocks(int seed, TerrainFeatureSettings s, double x, double z)
        {
            if (!Asked(s, z) || !Near(z, out double v)) return false;
            if (OnCrest(x, 0)) return true;
            double dx = Math.Abs(x - CourseMap.LodgeLane(x));
            return v >= 0 && dx <= Footprint;
        }

        /// <summary>
        /// True where a rider may not be put down on the snow: within RiderRelocation.Reach of anything the plan
        /// has standing on it (the ramps and roofs included, for there is no snow to stand on under those), or up
        /// against a tree of the crest. The open floor of the forecourt, the halls, the courtyards and the
        /// terrace is a place to stand: a rider who falls there gets up there.
        /// </summary>
        public static bool BlocksRider(int seed, TerrainFeatureSettings s, double x, double z)
        {
            if (!Asked(s, z) || !Near(z, out double v)) return false;
            if (OnCrest(x, RiderRelocation.TreeClear)) return NearCrestTree(seed, s, x, z);
            double lane = CourseMap.LodgeLane(x);
            if (v < 0 || Math.Abs(x - lane) > Footprint) return false;
            return PlanAt(seed, CourseMap.CycleOf(z), (int)Math.Round(lane / CourseMap.LodgeLanePitch)).FloorBlocked(x - lane, v, RiderRelocation.Reach);
        }

        // The plan asked for last: a rider looks for a place to stand many times over in the same lodge
        private static LodgePlan _asked;

        /// <summary>One lodge's plan, kept until another is asked for: whoever looks at the same one often need not build it again.</summary>
        public static LodgePlan PlanAt(int seed, int cycle, int lane)
        {
            LodgePlan plan = _asked;
            if (plan == null || plan.Seed != seed || plan.Cycle != cycle || plan.Lane != lane) _asked = plan = new LodgePlan(seed, cycle, lane);
            return plan;
        }

        private static readonly List<CrestTree> _nearTrees = new List<CrestTree>();

        // Room to stand between the trunks that stop a board; the others only have boughs, but nobody stands inside one
        private static bool NearCrestTree(int seed, TerrainFeatureSettings s, double x, double z)
        {
            const double reach = RiderRelocation.Reach + 0.5, inside = 1;
            _nearTrees.Clear();
            CrestTrees(seed, s, x - reach, z - reach, x + reach, z + reach, _nearTrees);
            for (int i = 0; i < _nearTrees.Count; i++)
            {
                CrestTree tree = _nearTrees[i];
                double dx = tree.X - x, dz = tree.Z - z, room = tree.Solid ? reach : inside;
                if (dx * dx + dz * dz < room * room) return true;
            }
            return false;
        }

        /// <summary>The building, its walls and the trees that stand close round it (m either side of the lane's centre).</summary>
        public const double Footprint = 80;

        /// <summary>The lodges with anything in the course rectangle [minX, maxX) x [minZ, maxZ), added to output.</summary>
        public static void PlansInRect(int seed, TerrainFeatureSettings s, double minX, double minZ, double maxX, double maxZ, List<LodgePlan> output)
        {
            if (output == null || !(maxX > minX) || !(maxZ > minZ) || !Asked(s, maxZ)) return;

            int lane0 = (int)Math.Floor((minX + Footprint) / CourseMap.LodgeLanePitch), lane1 = (int)Math.Ceiling((maxX - Footprint) / CourseMap.LodgeLanePitch);
            for (int cycle = Math.Max(0, CourseMap.CycleOf(minZ)); cycle <= CourseMap.CycleOf(maxZ); cycle++)
            {
                double start = CourseMap.SectionStart(CourseSection.Lodge, cycle);
                if (maxZ <= start || minZ >= start + CourseMap.LodgeLength) continue;
                for (int lane = lane0; lane <= lane1; lane++)
                {
                    double centre = lane * CourseMap.LodgeLanePitch;
                    if (centre + Footprint <= minX || centre - Footprint >= maxX) continue;
                    output.Add(new LodgePlan(seed, cycle, lane));
                }
            }
        }

        /// <summary>The crest's trees in the course rectangle [minX, maxX) x [minZ, maxZ), added to output.</summary>
        public static void CrestTrees(int seed, TerrainFeatureSettings s, double minX, double minZ, double maxX, double maxZ, List<CrestTree> output)
        {
            if (output == null || !(maxX > minX) || !(maxZ > minZ) || !Asked(s, maxZ)) return;

            const double half = CourseMap.LodgeLanePitch * 0.5, along = CrestAbove + CourseMap.LodgeLength;
            int line0 = (int)Math.Floor((minX - half - CrestHalf) / CourseMap.LodgeLanePitch), line1 = (int)Math.Ceiling((maxX - half + CrestHalf) / CourseMap.LodgeLanePitch);
            int places = (int)(along / CrestPitch);
            for (int cycle = Math.Max(0, CourseMap.CycleOf(minZ)); cycle <= CourseMap.CycleOf(maxZ); cycle++)
            {
                double first = CourseMap.SectionStart(CourseSection.Lodge, cycle) - CrestAbove;
                if (maxZ <= first || minZ >= first + along) continue;
                int i0 = Math.Max(0, (int)((minZ - first) / CrestPitch) - 2), i1 = Math.Min(places - 1, (int)((maxZ - first) / CrestPitch) + 1);
                for (int line = line0; line <= line1; line++)
                {
                    double crest = line * CourseMap.LodgeLanePitch + half;
                    if (crest + CrestHalf < minX || crest - CrestHalf >= maxX) continue;
                    for (int row = 0; row < CrestRows.Length; row++)
                    {
                        for (int i = i0; i <= i1; i++)
                        {
                            int key = i * CrestRows.Length + row, place = cycle * 4096 + line;
                            // Every other row is set half a place on, so the gaps of one are filled by the next
                            double z = first + (i + 0.25 + (row % 2) * 0.5 + 0.25 * (TerrainFeatures.U01(seed, place, key, SaltCrest) - 0.5)) * CrestPitch;
                            double x = crest + CrestRows[row] + 1.6 * (TerrainFeatures.U01(seed, place, key, SaltCrestAcross) - 0.5);
                            if (x < minX || x >= maxX || z < minZ || z >= maxZ) continue;
                            double size = TerrainFeatures.U01(seed, place, key, SaltCrestHeight);
                            output.Add(new CrestTree
                            {
                                X = x, Z = z, Height = CrestHeight(z - first - CrestAbove) + 4 * size, Variant = key % 4,
                                Solid = row == 0 || row == CrestRows.Length - 1 || (i + row) % 4 == 0
                            });
                        }
                    }
                }
            }
        }

        // The least height of a crest tree, v metres into the lodge section. Tallest round the lodge's upper half: a rider
        // high in the park looks down over the crest there, for the slope flattens below them
        private static double CrestHeight(double v)
        {
            double near = Math.Max(0, Math.Max(-120 - v, v - 260));
            return 13 + 6 * Math.Max(0, 1 - near / 120);
        }

        /// <summary>
        /// Adds the lodge's long grind lines (a hall's handrail, a roof's ridge) to output
        /// (not cleared first): those whose top end stands in the course rectangle [minX, maxX) x
        /// [minZ, maxZ), so neighbouring chunks never both have one.
        /// </summary>
        public static void RailLines(int seed, TerrainFeatureSettings s, double minX, double minZ, double maxX, double maxZ,
            List<RailLineSpec> output)
        {
            if (output == null || !(maxX > minX) || !(maxZ > minZ) || !Asked(s, maxZ)) return;

            for (int cycle = Math.Max(0, CourseMap.CycleOf(minZ)); cycle <= CourseMap.CycleOf(maxZ); cycle++)
            {
                double z = CourseMap.SectionStart(CourseSection.Lodge, cycle) + LodgePlan.RailV0;
                if (z < minZ || z >= maxZ) continue;
                for (double x = Math.Ceiling(minX / CourseMap.LodgeLanePitch) * CourseMap.LodgeLanePitch; x < maxX; x += CourseMap.LodgeLanePitch)
                {
                    RailLineSpec line = RailLineSpec.Straight(RailLineLook.Handrail, x, z, x, z + LodgePlan.RailV1 - LodgePlan.RailV0);
                    line.Name = "Hall Handrail";
                    output.Add(line);
                }
            }
        }
    }
}
