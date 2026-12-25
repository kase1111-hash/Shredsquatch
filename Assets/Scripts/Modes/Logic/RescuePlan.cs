using System;
using Shredsquatch.Terrain;

namespace Shredsquatch.Modes
{
    /// <summary>One rescue: where the injured skier waits and where the sled is to be brought.</summary>
    public struct RescueLeg
    {
        public int Index;

        /// <summary>Course z of the injured skier, before a spot has been looked for on the snow.</summary>
        public double PickupZ;

        /// <summary>Course z of the line to cross with the sled.</summary>
        public double DropZ;

        /// <summary>The line is in front of the real Alpine Lodge. Everywhere else a patrol hut stands by it.</summary>
        public bool AtAlpineLodge;

        public double Length => DropZ - PickupZ;
    }

    /// <summary>
    /// Where the rescues of a run are, down the whole course (course metres): four on the upper mountain,
    /// then three on every lap of the high country, which are the runs a sled can be towed down. Nobody
    /// is picked up on the glacier, in the light show, out on the frozen lake, in the tree line or in the
    /// resort. Also where a spot for a skier is looked for. Engine-free.
    /// </summary>
    public static class RescuePlan
    {
        /// <summary>The rescues above the high country, and on each lap of it.</summary>
        public const int UpperLegs = 4, LegsPerLap = 3;

        /// <summary>A skier who was missed is put this much further on...</summary>
        public const double AgainAfter = 400;

        /// <summary>...while at least this much is left to tow them. After that it is on to the next one.</summary>
        public const double ShortestTow = 500;

        /// <summary>How far either side of the place asked for (m down the course) a spot may be.</summary>
        public const double SpotReach = 60;

        private static readonly double[] UpperPickups = { 500, 1900, 4300, 6500 };
        private static readonly double[] UpperDrops = { 1500, 3300, 5900, 8500 };

        // A spot: across, then down the course. The nearer ones are tried first
        private static readonly float[] Across = { 14f, 20f, 9f, 27f, 34f, 41f };
        private static readonly float[] Along = { 0f, 14f, 28f, -14f, 43f, 58f, -28f };

        /// <summary>How many spots there are to try for one skier (Spot).</summary>
        public static int Spots => Across.Length * Along.Length * 2;

        /// <summary>One of the run's rescues, 0 for the first. There is no last one.</summary>
        public static RescueLeg Leg(int index)
        {
            if (index < 0) index = 0;
            if (index < UpperLegs) return Make(index, UpperPickups[index], UpperDrops[index], false);

            int lap = (index - UpperLegs) / LegsPerLap;
            switch ((index - UpperLegs) % LegsPerLap)
            {
                case 0:
                {
                    // Through the town. After the first lap it begins up in the moguls
                    double town = CourseMap.SectionStart(CourseSection.Town, lap);
                    return Make(index, town - (lap == 0 ? 100 : 1100), CourseMap.SectionEnd(CourseSection.Town, lap), false);
                }
                case 1:
                    // Over the frozen lake and down the couloir, from the lake's near bank to the first trees
                    return Make(index, CourseMap.SectionStart(CourseSection.Lake, lap) + LakePickup,
                        CourseMap.SectionStart(CourseSection.TreeLine, lap) + 20, false);
                default:
                    // Cliffs and trick park, to the Alpine Lodge
                    return Make(index, CourseMap.SectionStart(CourseSection.Cliffs, lap) + 20,
                        CourseMap.SectionStart(CourseSection.Lodge, lap) + 60, true);
            }
        }

        private static RescueLeg Make(int index, double pickup, double drop, bool lodge)
        {
            return new RescueLeg { Index = index, PickupZ = pickup, DropZ = drop, AtAlpineLodge = lodge };
        }

        /// <summary>A skier waits on the frozen lake's near bank, this far into its section (m).</summary>
        public const double LakePickup = 40;

        /// <summary>
        /// The stretches of the lake's section where a skier may lie, on the bank above the ice and past the last
        /// of what stands on it (m into the section): never out on the ice, where a rescuer who stops may go through.
        /// </summary>
        public const double LakeBankTo = 90, LakeFootFrom = 1120;

        /// <summary>
        /// Whether a skier may lie at a course z: not among crevasses, out on the frozen lake, in a gully (which
        /// the rider may be in the wrong one of), between close trees, on the lodge's own ground, among the light
        /// show's crowd, in the resort's streets or by the ice river, which the rider may be on top of or under.
        /// </summary>
        public static bool MayWaitAt(double z)
        {
            CourseSpan span = CourseMap.SpanAt(z);
            switch (span.Section)
            {
                case CourseSection.Glacier: return z >= span.End - 160;     // the last snow, under the crevasses
                case CourseSection.Lake: return z <= span.Start + LakeBankTo || z >= span.Start + LakeFootFrom;
                case CourseSection.Couloir:
                case CourseSection.TreeLine:
                case CourseSection.LightShow:
                case CourseSection.IceRiver:
                case CourseSection.Lodge:
                case CourseSection.Resort: return false;
                default: return true;
            }
        }

        /// <summary>
        /// Where a skier missed at z waits next on the same tow: false when too little of it is left, or
        /// the ground there is no place to lie.
        /// </summary>
        public static bool TryAgain(in RescueLeg leg, double z, out double pickup)
        {
            pickup = z + AgainAfter;
            return leg.DropZ - pickup >= ShortestTow && MayWaitAt(pickup);
        }

        /// <summary>
        /// One of the spots to try, from the rider's line (dx, + to the right) and the place asked for
        /// (dz). side: 1 for the right first, -1 for the left first; the legs take turns.
        /// </summary>
        public static void Spot(int i, int side, out float dx, out float dz)
        {
            i = Math.Max(0, Math.Min(Spots - 1, i));
            int across = i / 2 % Across.Length;
            dx = Across[across] * (i % 2 == 0 ? side : -side);
            dz = Along[i / 2 / Across.Length];
        }
    }
}
