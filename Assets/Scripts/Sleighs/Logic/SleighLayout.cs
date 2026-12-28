using System;
using Shredsquatch.Terrain;

namespace Shredsquatch.Sleighs
{
    /// <summary>One sleigh's ride: the line, where it sets out and where it pulls up (course z), and who is in it.</summary>
    public struct SleighRide
    {
        /// <summary>Which ride of the slope this is; never 0.</summary>
        public long Key;
        public SleighWay Way;
        public double StartZ, EndZ;

        /// <summary>Santa's, down the light show's drive; else people out for a ride.</summary>
        public bool Santa;

        /// <summary>A dogsled, down a groomed run like the rides.</summary>
        public bool Dogs;

        public SleighKind Kind => Santa ? SleighKind.Santa : Dogs ? SleighKind.Dogs : SleighKind.Ride;

        /// <summary>A roll for who is in it.</summary>
        public int Look;
    }

    /// <summary>
    /// Where the sleighs go: some of the groomed runs have people on a sleigh ride or a dogsled on them, and Santa drives down every light
    /// show. Pure functions of the seed, the settings and the place. Nothing else that is laid on the slope asks this,
    /// so it may ask TerrainFeatures.IsReserved.
    /// </summary>
    public static class SleighLayout
    {
        // 700-709 are the sleighs' and the dog teams'
        public const int SaltRide = 700, SaltSide = 701, SaltLook = 702, SaltDrive = 703, SaltDogs = 704;

        /// <summary>The share of the stretches of groomed run that have a ride on them, where there is room for one.</summary>
        public const double RideShare = 0.9;

        /// <summary>The share of those rides that is a dogsled.</summary>
        public const double DogShare = 0.4;

        /// <summary>A ride keeps this far off a run's middle (m), so that half of the run stays free; nearer where there is no way out there.</summary>
        public const double RunOffset = 8, NearOffset = 4;

        /// <summary>Santa keeps this far off the drive's middle (m): the coins lie nearer to it.</summary>
        public const double DriveOffset = 4.4;

        /// <summary>Santa's way, in metres down the section: from inside the first tunnel's far end to before the last arch.</summary>
        public const double SantaFromV = 150, SantaToV = 936;

        /// <summary>A ride stays this far inside its stretch, above and below (m), and is never shorter than this.</summary>
        public const double InsetTop = 30, InsetBottom = 45, ShortestRide = 200;

        /// <summary>A stretch longer than this (segments) has its ride on the upper part only.</summary>
        public const int MostSegments = 5;
        private const double Sample = 12, SampleSide = 1.6;

        /// <summary>
        /// The next ride to come for a rider at (x, z): the first of those that set out between z + nearest and
        /// z + furthest, no further than aside to the side. False when there is none. With a finder, false as well
        /// while it is not yet through with the runs ahead (SleighFinder.Pending).
        /// </summary>
        public static bool TryNext(int seed, TerrainFeatureSettings s, double x, double z, double nearest, double furthest, double aside, out SleighRide ride, SleighFinder finder = null)
        {
            ride = default;
            if (s == null || !s.Enabled) return false;
            bool found = false;

            double top = z + nearest, bottom = z + furthest;
            if (LightShowLayout.On(s) && bottom >= CourseMap.HighCountryZ)
            {
                int first = CourseMap.CycleOf(Math.Max(top, CourseMap.HighCountryZ)), last = CourseMap.CycleOf(bottom);
                for (int cycle = first; cycle <= last && !found; cycle++)
                {
                    SleighRide santa = Santa(seed, cycle, LightShowLayout.LaneOf(x));
                    if (santa.StartZ < top || santa.StartZ > bottom || Math.Abs(santa.Way.X(santa.StartZ) - x) > aside) continue;
                    ride = santa;
                    found = true;
                }
            }

            if (!RunLayout.Enabled(s)) return found;
            int t0 = RunLayout.TrackOf(x - aside), t1 = RunLayout.TrackOf(x + aside);
            // A ride may set out some way down its stretch, below what stands at the top of it
            int s0 = RunLayout.SegmentOf(top) - MostSegments + 1, s1 = RunLayout.SegmentOf(bottom);
            for (int track = t0; track <= t1; track++)
            {
                for (int segment = s0; segment <= s1; segment++)
                {
                    SleighRide run;
                    if (!(finder != null ? finder.TryRide(seed, s, track, segment, out run) : TryRide(seed, s, track, segment, out run))) continue;
                    if (run.StartZ < top || run.StartZ > bottom || Math.Abs(run.Way.X(run.StartZ) - x) > aside) continue;
                    if (found && run.StartZ >= ride.StartZ) continue;
                    ride = run;
                    found = true;
                }
            }
            return found && (finder == null || !finder.Pending);
        }

        /// <summary>Santa's ride in one lane's show: a different side of the drive from one to the next.</summary>
        public static SleighRide Santa(int seed, int cycle, int lane)
        {
            double start = CourseMap.SectionStart(CourseSection.LightShow, cycle);
            double side = TerrainFeatures.U01(seed, lane, cycle, SaltDrive) < 0.5 ? -1 : 1;
            return new SleighRide
            {
                Key = -(1 + cycle * 100000L + lane + 50000),
                Way = SleighWay.Drive(seed, cycle, lane, side * DriveOffset),
                StartZ = start + SantaFromV,
                EndZ = start + SantaToV,
                Santa = true,
                Look = (int)(TerrainFeatures.U01(seed, lane, cycle, SaltLook) * 1000)
            };
        }

        /// <summary>
        /// The ride on the stretch of groomed run that begins with a segment of a track. False when no stretch begins
        /// there, the roll says no, or something stands in the way before it is long enough.
        /// </summary>
        public static bool TryRide(int seed, TerrainFeatureSettings s, int track, int segment, out SleighRide ride)
        {
            ride = default;
            if (TerrainFeatures.U01(seed, track, segment, SaltRide) >= RideShare) return false;
            RunSegment first = RunLayout.Segment(seed, s, track, segment);
            if (!first.IsGroomed || !first.StartsRun) return false;

            double end = first.EndZ;
            for (int i = 1; i < MostSegments; i++)
            {
                RunSegment next = RunLayout.Segment(seed, s, track, segment + i);
                if (!next.IsGroomed) break;
                end = next.EndZ;
            }

            double side = TerrainFeatures.U01(seed, track, segment, SaltSide) < 0.5 ? -1 : 1;
            // The side the roll says, or the other when that is no good, or nearer the middle
            for (int turn = 0; turn < 4; turn++, side = -side)
            {
                SleighWay way = SleighWay.Run(seed, track, side * (turn < 2 ? RunOffset : NearOffset));
                if (!Clear(seed, s, way, first.StartZ + InsetTop, end - InsetBottom, out double from, out double to)) continue;
                ride = new SleighRide
                {
                    Key = 1 + segment * 100000L + track + 50000,
                    Way = way,
                    StartZ = from,
                    EndZ = to,
                    Dogs = TerrainFeatures.U01(seed, track, segment, SaltDogs) < DogShare,
                    Look = (int)(TerrainFeatures.U01(seed, track, segment, SaltLook) * 1000)
                };
                return true;
            }
            return false;
        }

        // The first piece of the way that is long enough and has nothing of the slope's own on it: no jump, cabin, course or lift
        private static bool Clear(int seed, TerrainFeatureSettings s, in SleighWay way, double top, double bottom, out double from, out double to)
        {
            from = to = top;
            for (double z = top; z <= bottom; z += Sample)
            {
                double x = way.X(z);
                if (!TerrainFeatures.IsReserved(seed, s, x - SampleSide, z) && !TerrainFeatures.IsReserved(seed, s, x + SampleSide, z))
                {
                    to = z;
                    continue;
                }
                if (to - from - Sample >= ShortestRide) break;
                from = to = z + Sample;
            }
            to -= Sample;
            return to - from >= ShortestRide;
        }
    }
}
