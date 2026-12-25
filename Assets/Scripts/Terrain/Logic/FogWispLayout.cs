using System;
using System.Collections.Generic;

namespace Shredsquatch.Terrain
{
    /// <summary>Where a wisp of fog lies, in the metres of its chunk: on the snow, which runs on from there by RiseX and RiseZ to the metre.</summary>
    public struct FogWispSpot
    {
        public float X, Y, Z, RiseX, RiseZ;

        /// <summary>0-1: how thick it may get. A shallow hollow, a groomed run and the glacier's ice have less.</summary>
        public float Strength;

        /// <summary>Its own number: its size and its time are rolled from it.</summary>
        public int Id;
    }

    /// <summary>
    /// The low places fog gathers in: the hollows of the open mountain and the tree line, the creeks of the boulder field, the
    /// lake's shore, the foot of the couloir's gullies, the lowest hot spring of every court, and here and there the glacier's ice.
    /// Found once for a chunk, on a coarse grid of its own snow. None on ground kept clear for a run-up or a landing, and none in
    /// the other sections, which are built up or raced through.
    /// </summary>
    public static class FogWispLayout
    {
        /// <summary>From one place looked at to the next (m); a hollow is measured against the eight round it.</summary>
        public const float Grid = 32f;

        /// <summary>This far under the snow round it (m) a place begins to gather fog, and from here it holds all it can.</summary>
        public const float Shallow = 0.3f, Deep = 1.6f;

        /// <summary>At least this far from one wisp to the next (m).</summary>
        public const float Apart = 40f;

        public const int HollowsPerChunk = 12, LakePerChunk = 8, IcePerChunk = 6;

        /// <summary>The thick of a wisp reaches this far to either side of its place (m).</summary>
        public const double Broad = 16;

        /// <summary>
        /// No thin ice as far as this from a wisp's place: to either side, which is as far as a puff slides and reaches
        /// (FogWispRules.Reach), up the mountain, and down it, where a rider has to see it over the wisp (m).
        /// </summary>
        public const double ThinAside = 36, ThinAbove = 14, ThinBelow = 62;

        /// <summary>From one wisp to the next along a creek (m).</summary>
        public const double CreekStep = 48;

        /// <summary>Fog lies in the couloir's gullies from here to here (m into the section), one wisp to every GullyStep of each.</summary>
        public const double GullyFrom = 880, GullyTo = CourseMap.CouloirLength - 40, GullyStep = 64;

        /// <summary>The lake's fog lies from this far out on the ice to this far up the shore (m from its edge).</summary>
        public const double LakeOut = -110, LakeUp = 5;

        public const float GroomedShare = 0.6f, IceShare = 0.6f, IceChance = 0.5f, SpringShare = 0.7f;

        // 530-539 are the fog's and the clouds'
        public const int SaltPick = 530;
        public const int SaltCreek = 531;
        public const int SaltGully = 532;
        public const int SaltSpring = 533;

        private enum Low
        {
            None,
            Hollows,
            Ice,
            Creeks,
            Shore,
            Gullies,
            Springs
        }

        // One row for every section there is
        private static readonly (CourseSection section, Low low)[] Sections =
        {
            (CourseSection.Mountain, Low.Hollows),
            (CourseSection.TreeLine, Low.Hollows),
            (CourseSection.TrickPark, Low.Hollows),
            (CourseSection.Glacier, Low.Ice),
            (CourseSection.Boulders, Low.Creeks),
            (CourseSection.Lake, Low.Shore),
            (CourseSection.Couloir, Low.Gullies),
            (CourseSection.Moguls, Low.None),
            (CourseSection.Town, Low.None),
            (CourseSection.Cliffs, Low.None),
            (CourseSection.Lodge, Low.None),
            (CourseSection.LightShow, Low.None),
            (CourseSection.Resort, Low.Springs),
            (CourseSection.IceRiver, Low.None)
        };

        public static int SectionRows => Sections.Length;

        /// <summary>True where a section has low places for fog at all.</summary>
        public static bool Gathers(CourseSection section) => Of(section) != Low.None;

        private static Low Of(CourseSection section)
        {
            foreach ((CourseSection s, Low low) in Sections) if (s == section) return low;
            return Low.None;
        }

        /// <summary>
        /// Adds the wisps of the chunk size metres square centred on (originX, originZ). snow gives its height at a
        /// chunk-local point and a little past its edge. Returns how many.
        /// </summary>
        public static int Plan(int seed, TerrainFeatureSettings s, double originX, double originZ, float size, Func<float, float, float> snow, List<FogWispSpot> output)
        {
            int before = output.Count;
            if (s == null || !s.Enabled || snow == null || !(size > 0f)) return 0;

            int across = Math.Max(1, (int)(size / Grid));
            float half = size * 0.5f;

            // Its own places and one row more on every side
            var heights = new float[(across + 2) * (across + 2)];
            for (int j = 0; j < across + 2; j++)
            {
                for (int i = 0; i < across + 2; i++) heights[j * (across + 2) + i] = snow((i - 0.5f) * Grid - half, (j - 0.5f) * Grid - half);
            }

            var found = new List<(float worth, FogWispSpot spot, Low low)>();
            for (int j = 1; j <= across; j++)
            {
                for (int i = 1; i <= across; i++)
                {
                    float x = (i - 0.5f) * Grid - half, z = (j - 0.5f) * Grid - half;
                    double worldX = originX + x, worldZ = originZ + z;
                    Low low = Of(CourseMap.SectionAt(worldZ));
                    if (low != Low.Hollows && low != Low.Shore && low != Low.Ice) continue;

                    double roll = TerrainFeatures.U01(seed, (int)Math.Floor(worldX / Grid), (int)Math.Floor(worldZ / Grid), SaltPick);
                    float worth, strength;
                    if (low == Low.Shore)
                    {
                        double shore = LakeLayout.Shore(seed, worldX, worldZ);
                        if (shore < LakeOut || shore > LakeUp || NearThinIce(seed, worldX, worldZ)) continue;
                        // Nearest the water's edge first, but not all in a row
                        worth = (float)(2 - Math.Abs(shore) / -LakeOut + roll);
                        strength = 1f;
                    }
                    else if (low == Low.Ice)
                    {
                        if (roll >= IceChance || !(GlacierLayout.IceAmount(seed, s, worldX, worldZ) > 0)) continue;
                        worth = (float)roll;
                        strength = IceShare;
                    }
                    else
                    {
                        worth = Hollow(heights, across + 2, i, j);
                        if (worth < Shallow) continue;
                        strength = 0.55f + 0.45f * Math.Min(1f, (worth - Shallow) / (Deep - Shallow));
                        if (RunLayout.IsOnGroomedRun(seed, s, worldX, worldZ)) strength *= GroomedShare;
                    }

                    // Last, as it costs the most: nobody may ride into fog off a drop or onto a landing
                    if (low != Low.Shore && !Open(seed, s, worldX, worldZ)) continue;
                    found.Add((worth, Spot(snow, half, x, z, strength, (int)(roll * 65536)), low));
                }
            }

            found.Sort((a, b) => a.worth != b.worth ? b.worth.CompareTo(a.worth) : a.spot.Id.CompareTo(b.spot.Id));
            Keep(found, Low.Hollows, HollowsPerChunk, before, output);
            Keep(found, Low.Shore, LakePerChunk, before, output);
            Keep(found, Low.Ice, IcePerChunk, before, output);
            Creeks(seed, originX, originZ, half, snow, output);
            if (s.Sections)
            {
                Gullies(seed, s, originX, originZ, half, snow, output);
                Springs(seed, originX, originZ, half, snow, output);
            }
            return output.Count - before;
        }

        /// <summary>How far a place of the grid lies under the mean of the eight round it (m). An even slope, however steep, has none.</summary>
        private static float Hollow(float[] heights, int row, int i, int j)
        {
            float sum = 0f;
            for (int b = -1; b <= 1; b++)
            {
                for (int a = -1; a <= 1; a++) if (a != 0 || b != 0) sum += heights[(j + b) * row + i + a];
            }
            return sum / 8f - heights[j * row + i];
        }

        // No run-up or landing under the wisp, nor under the thick of it to either side
        private static bool Open(int seed, TerrainFeatureSettings s, double x, double z)
        {
            return !TerrainFeatures.IsReserved(seed, s, x, z) && !TerrainFeatures.IsReserved(seed, s, x - Broad, z) && !TerrainFeatures.IsReserved(seed, s, x + Broad, z);
        }

        [ThreadStatic] private static List<LakePatch> _thin;

        // Thin ice has to be seen in time: no puff slides over it, and none hangs between it and a rider who comes down to it
        private static bool NearThinIce(int seed, double x, double z)
        {
            List<LakePatch> thin = _thin ??= new List<LakePatch>();
            thin.Clear();
            LakeLayout.PatchesInRect(seed, x - ThinAside, z - ThinAbove, x + ThinAside, z + ThinBelow, thin);
            return thin.Count > 0;
        }

        private static FogWispSpot Spot(Func<float, float, float> snow, float half, float x, float z, float strength, int id)
        {
            // As far as its puffs slide: they follow the lie of the land and not one bank
            const float reach = 20f;
            float ax = Math.Max(-half, x - reach), bx = Math.Min(half, x + reach), az = Math.Max(-half, z - reach), bz = Math.Min(half, z + reach);
            return new FogWispSpot
            {
                X = x,
                Y = snow(x, z),
                Z = z,
                RiseX = (snow(bx, z) - snow(ax, z)) / (bx - ax),
                RiseZ = (snow(x, bz) - snow(x, az)) / (bz - az),
                Strength = strength,
                Id = id
            };
        }

        private static void Keep(List<(float worth, FogWispSpot spot, Low low)> found, Low low, int most, int from, List<FogWispSpot> output)
        {
            int kept = 0;
            for (int i = 0; i < found.Count && kept < most; i++)
            {
                if (found[i].low != low) continue;
                FogWispSpot spot = found[i].spot;
                bool room = true;
                for (int k = from; k < output.Count && room; k++)
                {
                    float dx = output[k].X - spot.X, dz = output[k].Z - spot.Z;
                    room = dx * dx + dz * dz >= Apart * Apart;
                }
                if (!room) continue;
                output.Add(spot);
                kept++;
            }
        }

        // Where the couloir's gullies come out: on the middle of their floors
        private static void Gullies(int seed, TerrainFeatureSettings s, double originX, double originZ, float half, Func<float, float, float> snow, List<FogWispSpot> output)
        {
            for (int cycle = Math.Max(0, CourseMap.CycleOf(originZ - half)); cycle <= CourseMap.CycleOf(originZ + half); cycle++)
            {
                double start = CourseMap.SectionStart(CourseSection.Couloir, cycle);
                double from = Math.Max(GullyFrom, originZ - half - start), to = Math.Min(GullyTo, originZ + half - start);
                for (int k = (int)Math.Ceiling(from / GullyStep); k * GullyStep < to; k++)
                {
                    double z = start + k * GullyStep;
                    if (!CourseMap.TryGetGully(seed, originX, z, out CouloirGully here)) continue;
                    int reach = (int)Math.Ceiling(half / CourseMap.GullyPitch) + 1;
                    for (int gully = here.Index - reach; gully <= here.Index + reach; gully++)
                    {
                        double x = CourseMap.GullyCentreX(seed, cycle, gully, z) - originX;
                        if (x < -half || x >= half || TerrainFeatures.IsReserved(seed, s, originX + x, z)) continue;
                        double roll = TerrainFeatures.U01(seed, gully, cycle * 64 + k, SaltGully);
                        if (roll < 0.25) continue;
                        output.Add(Spot(snow, half, (float)x, (float)(z - originZ), 1f, (int)(roll * 65536)));
                    }
                }
            }
        }

        [ThreadStatic] private static List<ResortItem> _built;

        // Round the lowest hot spring of every court of the resort: the houses either side hold it in
        private static void Springs(int seed, double originX, double originZ, float half, Func<float, float, float> snow, List<FogWispSpot> output)
        {
            if (!ResortLayout.Reaches(originZ - half, originZ + half)) return;
            List<ResortItem> built = _built ??= new List<ResortItem>();
            built.Clear();
            ResortLayout.ItemsInRect(seed, originX - half, originZ - half, originX + half, originZ + half, built);
            foreach (ResortItem pool in built)
            {
                if (pool.Kind != ResortItemKind.Pool || pool.Index != HotSpringLayout.PerCourt - 1) continue;
                double roll = TerrainFeatures.U01(seed, pool.Street, pool.Cycle * 16 + pool.Block, SaltSpring);
                output.Add(Spot(snow, half, (float)(pool.X - originX), (float)(pool.Z - originZ), SpringShare, (int)(roll * 65536)));
            }
        }

        // Along every creek of the boulder field that comes through the chunk, in its bed
        private static void Creeks(int seed, double originX, double originZ, float half, Func<float, float, float> snow, List<FogWispSpot> output)
        {
            for (int cycle = Math.Max(0, CourseMap.CycleOf(originZ - half)); cycle <= CourseMap.CycleOf(originZ + half); cycle++)
            {
                double start = CourseMap.SectionStart(CourseSection.Boulders, cycle);
                double from = Math.Max(BoulderCreeks.OpenTo, originZ - half - start), to = Math.Min(BoulderCreeks.CloseFrom, originZ + half - start);
                for (int k = (int)Math.Ceiling(from / CreekStep); k * CreekStep < to; k++)
                {
                    double v = k * CreekStep;
                    int first = BoulderCreeks.NearestCreek(seed, cycle, originX - half, v) - 1, last = BoulderCreeks.NearestCreek(seed, cycle, originX + half, v) + 1;
                    for (int creek = first; creek <= last; creek++)
                    {
                        double x = BoulderCreeks.CreekX(seed, cycle, creek, v) - originX;
                        if (x < -half || x >= half) continue;
                        double roll = TerrainFeatures.U01(seed, creek, cycle * 64 + k, SaltCreek);
                        // Not at every step: a chain of them would mark the creek like a fence
                        if (roll < 0.35) continue;
                        output.Add(Spot(snow, half, (float)x, (float)(start + v - originZ), 1f, (int)(roll * 65536)));
                    }
                }
            }
        }
    }
}
