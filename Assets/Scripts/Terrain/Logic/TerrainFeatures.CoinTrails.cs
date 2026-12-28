using System;
using System.Collections.Generic;

namespace Shredsquatch.Terrain
{
    public static partial class TerrainFeatures
    {
        // ---- The course's coin trails ----------------------------------------------------------

        /// <summary>One coin of a course trail: where it stands on the snow (world x and z).</summary>
        public struct TrailCoin
        {
            public double X;
            public double Z;
        }

        /// <summary>A trail's coins stand this far apart down the slope (m), CoinTrailLength of them.</summary>
        public const double CoinTrailSpacing = 10;
        public const int CoinTrailLength = 8;

        /// <summary>
        /// The couloir's trails: world z is cut into stretches this long, and each gully has a trail
        /// in a stretch by CouloirTrailChance, starting 20-60 m into it (so it may end 2 m into the next).
        /// </summary>
        public const double CoinTrailStretch = 128;
        public const double CouloirTrailChance = 0.5;

        /// <summary>A couloir trail's coins keep to where the couloir is at least this present (its walls nearly full height).</summary>
        public const double CoinTrailPresence = 0.9;

        /// <summary>The tree line's trails: each tunnel of a 200 m segment has one by this chance, starting 30-90 m into it.</summary>
        public const double TunnelTrailChance = 0.6;

        // Salts 164-165 (the coin trails')
        public const int SaltCourseCoins = 164;
        public const int SaltCourseCoinPhase = 165;

        // The tree line's segments in a cycle, and how far down a stretch's trail can reach
        private const int TrailSegments = (int)(CourseMap.TreeLineLength / CourseMap.TreeSegmentLength);
        private const double CouloirTrailReach = 60 + (CoinTrailLength - 1) * CoinTrailSpacing;

        /// <summary>
        /// True for the sections whose own layout lays its coins (CoinsInRect): they stand where it puts them, though the
        /// layout reserves the ground there. Every other trail keeps off reserved ground.
        /// </summary>
        public static bool LaysOwnCoins(CourseSection section)
        {
            return section == CourseSection.Lake || section == CourseSection.LightShow || section == CourseSection.Resort
                || section == CourseSection.IceRiver;
        }

        /// <summary>
        /// True where the coin of a trail is left out: on reserved ground, but where a section laid it itself. A jump gap's ramp only takes those
        /// that would stand in it: a trail may lead over the ramp's run-in and down its landing.
        /// </summary>
        public static bool KeepsTrailOff(int seed, TerrainFeatureSettings s, double x, double z)
        {
            return !LaysOwnCoins(CourseMap.SectionAt(z)) && IsReservedApartFromGaps(seed, s, x, z) || JumpGapLips.TryNear(seed, s, x, z, -0.7, 0.5, 0.5, out _)
                || JumpGapLips.BlocksLanding(seed, s, x, z, 0.6);
        }

        /// <summary>
        /// Adds the coins of the course's trails that stand in the world rectangle [minX, maxX) x
        /// [minZ, maxZ) to output (not cleared first) and returns how many it added: down the middle
        /// of the couloir's gully floors (CourseMap.GullyCentreX) and along the tree line's tunnels
        /// (their clear line, TreeLineLane.ClearX), and across the frozen lake, the light show,
        /// the resort and the ice river's bed (CoinsInRect of each layout). Pure: a coin belongs to the rectangle it stands
        /// in, so neighbouring chunks never both have it, and the seeded stream is never drawn from.
        /// </summary>
        public static int CoinTrailsInRect(int seed, double minX, double minZ, double maxX, double maxZ, List<TrailCoin> output)
        {
            if (output == null || !(maxX > minX) || !(maxZ > minZ) || maxZ <= CourseMap.HighCountryZ) return 0;

            int before = output.Count;
            LakeLayout.CoinsInRect(seed, minX, minZ, maxX, maxZ, output);
            LightShowLayout.CoinsInRect(seed, minX, minZ, maxX, maxZ, output);
            ResortLayout.CoinsInRect(seed, minX, minZ, maxX, maxZ, output);
            IceRiverLayout.CoinsInRect(seed, minX, minZ, maxX, maxZ, output);
            int firstCycle = Math.Max(0, CourseMap.CycleOf(minZ));
            int lastCycle = CourseMap.CycleOf(maxZ);
            for (int cycle = firstCycle; cycle <= lastCycle; cycle++)
            {
                AddCouloirTrails(seed, cycle, minX, minZ, maxX, maxZ, output);
                AddTunnelTrails(seed, cycle, minX, minZ, maxX, maxZ, output);
            }
            return output.Count - before;
        }

        // Down the middle of each gully's floor, in about half the stretches
        private static void AddCouloirTrails(int seed, int cycle, double minX, double minZ, double maxX, double maxZ,
            List<TrailCoin> output)
        {
            double from = Math.Max(minZ, CourseMap.SectionStart(CourseSection.Couloir, cycle));
            double to = Math.Min(maxZ, CourseMap.SectionEnd(CourseSection.Couloir, cycle));
            if (from >= to) return;

            // A gully's floor centre lies within GullyJitter of its lattice place, moved by the cycle's
            // offset (0 to GullyPitch) and the sway
            double spread = CourseMap.CouloirSway + CourseMap.GullyJitter;
            int g0 = (int)Math.Floor((minX - CourseMap.GullyPitch - spread) / CourseMap.GullyPitch);
            int g1 = (int)Math.Ceiling((maxX + spread) / CourseMap.GullyPitch);
            int k0 = (int)Math.Floor((from - CouloirTrailReach) / CoinTrailStretch);
            int k1 = (int)Math.Floor(to / CoinTrailStretch);

            for (int k = k0; k <= k1; k++)
            {
                int key = unchecked(k + cycle * 64);
                for (int gully = g0; gully <= g1; gully++)
                {
                    if (U01(seed, gully, key, SaltCourseCoins) >= CouloirTrailChance) continue;

                    double first = k * CoinTrailStretch + 20 + 40 * U01(seed, gully, key, SaltCourseCoinPhase);
                    for (int n = 0; n < CoinTrailLength; n++)
                    {
                        double z = first + n * CoinTrailSpacing;
                        if (z < minZ || z >= maxZ) continue;
                        if (CourseMap.Presence(CourseSection.Couloir, z) < CoinTrailPresence) continue;

                        double x = CourseMap.GullyCentreX(seed, cycle, gully, z);
                        if (x < minX || x >= maxX) continue;
                        if (!SnowTunnelLayout.ClearsCoin(seed, x, z)) output.Add(new TrailCoin { X = x, Z = z });
                    }
                }
            }
        }

        // Along the clear line of the tree line's tunnels, one trail in most tunnels of a segment
        private static void AddTunnelTrails(int seed, int cycle, double minX, double minZ, double maxX, double maxZ,
            List<TrailCoin> output)
        {
            double start = CourseMap.SectionStart(CourseSection.TreeLine, cycle);
            int s0 = Math.Max(0, (int)Math.Floor((minZ - start) / CourseMap.TreeSegmentLength));
            int s1 = Math.Min(TrailSegments - 1, (int)Math.Floor((maxZ - start) / CourseMap.TreeSegmentLength));

            for (int segment = s0; segment <= s1; segment++)
            {
                double top = start + segment * CourseMap.TreeSegmentLength;
                double middle = top + 0.5 * CourseMap.TreeSegmentLength;
                int key = cycle * TrailSegments + segment;

                // Every module whose tunnel can reach the rectangle: a lane sways less than 8 m over
                // the 100 m from the segment's middle to either end, and the samples are a module apart
                int lastModule = int.MinValue;
                for (double x = minX - 64; x <= maxX + 64; x += CourseMap.TreeModuleWidth)
                {
                    if (!CourseMap.TryGetLane(seed, x, middle, out TreeLineLane lane) || lane.Module == lastModule) continue;
                    lastModule = lane.Module;
                    if (lane.Kind != TreeLineLaneKind.Tunnel) continue;
                    if (U01(seed, lane.Module, key, SaltCourseCoins) >= TunnelTrailChance) continue;

                    double first = top + 30 + 60 * U01(seed, lane.Module, key, SaltCourseCoinPhase);
                    for (int n = 0; n < CoinTrailLength; n++)
                    {
                        double z = first + n * CoinTrailSpacing;
                        if (z < minZ || z >= maxZ) continue;

                        // The lane's own middle line at this z: the same tunnel, followed as it sways
                        if (!CourseMap.TryGetLane(seed, lane.CentreX, z, out TreeLineLane here)
                            || here.Kind != TreeLineLaneKind.Tunnel || here.Module != lane.Module)
                        {
                            continue;
                        }
                        if (here.ClearX < minX || here.ClearX >= maxX) continue;
                        output.Add(new TrailCoin { X = here.ClearX, Z = z });
                    }
                }
            }
        }
    }
}
