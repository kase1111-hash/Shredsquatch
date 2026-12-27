using System;
using System.Collections.Generic;

namespace Shredsquatch.Terrain
{
    /// <summary>
    /// The scree of the couloir: fans of small stones that have come off the rock and lie at its foot, three to a gully, now at one wall and now at the
    /// other. The ground's own colour shows them (GroundTint) and loose stones lie on them (MountainTermArt); they ride as snow.
    ///
    /// Each has a place it is meant to be, and moves down from it or up where a tunnel through the wall, a jump gap's ramp or landing or a long rail is in its way; where that does not help either it is left out. Worked out once to a gully and kept.
    /// Only the ground's colour and the art ask this. It may ask neither TerrainFeatures.IsReserved nor BlocksPark.
    /// </summary>
    public static class ScreeLayout
    {
        /// <summary>One fan: the foot of the wall at its middle (course), and which of its gully's walls that is: 1 the right one, -1 the left.</summary>
        public struct Fan
        {
            public double X, Z;
            public int Side;
            public int Gully, Cycle;
        }

        /// <summary>It reaches this far along the wall to both sides and this far out from it (m).</summary>
        public const double HalfLong = 9, Out = 9;

        /// <summary>It keeps this far from tunnels, ramps, landings and rails, and moves this far at a time to find room, so many times at most.</summary>
        public const double Clear = 6, Slide = 6;
        public const int Slides = 4;

        // How far down the couloir the fans are meant to be, and which wall each is at
        private static readonly double[] Down = { 350, 700, 1180 };
        private static readonly int[] Sides = { 1, -1, 1 };

        // The gravel goes on this far up behind the foot of the wall (m)
        private const double Behind = 2;

        // Over so many metres the drift comes up again past a fan's end
        private const double DriftEnds = 4;

        private const int MemoLimit = 4000;

        private struct Place : IEquatable<Place>
        {
            public LayoutKey Of;
            public int Cycle, Gully;
            public bool Gaps, Belts;

            public bool Equals(Place o) => Cycle == o.Cycle && Gully == o.Gully && Gaps == o.Gaps && Belts == o.Belts && Of.Equals(o.Of);
            public override bool Equals(object obj) => obj is Place o && Equals(o);
            public override int GetHashCode() => unchecked((Of.GetHashCode() * 397 ^ Cycle) * 397 ^ Gully);
        }

        private static readonly object Gate = new object();
        private static readonly Dictionary<Place, Fan[]> Known = new Dictionary<Place, Fan[]>();

        public static bool Enabled(TerrainFeatureSettings s) => s != null && s.Enabled && s.Sections;

        /// <summary>The course x of the foot of a gully's wall v metres down the couloir.</summary>
        public static double FootX(int seed, int cycle, int gully, int side, double v)
        {
            int ridge = side < 0 ? gully - 1 : gully;
            return CourseMap.CouloirRidgeX(seed, cycle, ridge, v) - side * CourseMap.CouloirSide(seed, cycle, ridge, -side, v).W(1);
        }

        /// <summary>Adds the fans whose middles lie in the rectangle, the furthest up first in each gully.</summary>
        public static void InRect(int seed, TerrainFeatureSettings s, double minX, double minZ, double maxX, double maxZ, List<Fan> output)
        {
            if (!Enabled(s) || output == null || maxZ < CourseMap.HighCountryZ) return;
            for (int cycle = Math.Max(0, CourseMap.CycleOf(minZ)); cycle <= CourseMap.CycleOf(maxZ); cycle++)
            {
                double start = CourseMap.SectionStart(CourseSection.Couloir, cycle);
                if (maxZ < start + Down[0] - Slides * Slide || minZ > start + Down[Down.Length - 1] + Slides * Slide) continue;

                double spread = CourseMap.CouloirSway + CourseMap.GullyJitter + 0.5 * CourseMap.GullyPitch;
                int last = (int)Math.Ceiling((maxX + spread) / CourseMap.GullyPitch);
                for (int g = (int)Math.Floor((minX - spread) / CourseMap.GullyPitch); g <= last; g++)
                {
                    foreach (Fan fan in Of(seed, s, cycle, g))
                    {
                        if (fan.X >= minX && fan.X < maxX && fan.Z >= minZ && fan.Z < maxZ) output.Add(fan);
                    }
                }
            }
        }

        /// <summary>How much of the snow's drift lies against a gully's wall at a course z, 0 to 1: none where a fan does, and all of it DriftEnds past its end.</summary>
        public static double DriftShare(int seed, TerrainFeatureSettings s, int cycle, int gully, int side, double z)
        {
            if (!Enabled(s)) return 1;
            double share = 1;
            foreach (Fan fan in Of(seed, s, cycle, gully))
            {
                if (fan.Side == side) share = Math.Min(share, Math.Max(0, (Math.Abs(z - fan.Z) - HalfLong) / DriftEnds));
            }
            return share;
        }

        private static Fan[] Of(int seed, TerrainFeatureSettings s, int cycle, int gully)
        {
            var place = new Place { Of = LayoutKey.For(seed, s), Cycle = cycle, Gully = gully, Gaps = s.JumpGaps, Belts = s.SnowBelts };
            lock (Gate)
            {
                if (Known.TryGetValue(place, out Fan[] known)) return known;
            }

            var found = new List<Fan>();
            double start = CourseMap.SectionStart(CourseSection.Couloir, cycle);
            for (int n = 0; n < Down.Length; n++)
            {
                // Where it is meant to be, then further down and further up by turns
                for (int t = 0; t <= 2 * Slides; t++)
                {
                    double v = Down[n] + Slide * ((t + 1) / 2) * ((t & 1) == 1 ? 1 : -1);
                    var fan = new Fan { X = FootX(seed, cycle, gully, Sides[n], v), Z = start + v, Side = Sides[n], Gully = gully, Cycle = cycle };
                    if (!IsClear(seed, s, in fan)) continue;
                    found.Add(fan);
                    break;
                }
            }

            Fan[] fans = found.ToArray();
            lock (Gate)
            {
                if (Known.Count >= MemoLimit) Known.Clear();
                Known[place] = fans;
            }
            return fans;
        }

        private static bool IsClear(int seed, TerrainFeatureSettings s, in Fan fan)
        {
            for (double a = -HalfLong - Clear; a <= HalfLong + Clear; a += 3)
            {
                // A tunnel comes through the wall itself, and its floor is cut into the snow on both sides of it
                for (double o = -9; o <= Out + Clear; o += 3)
                {
                    double x = fan.X - fan.Side * o, z = fan.Z + a;
                    if (SnowTunnelThrough.InSlot(seed, x, z)) return false;
                    if (o >= 0 && (JumpGapLips.IsReserved(seed, s, x, z) || RailLineLayout.IsReserved(seed, s, x, z))) return false;
                }
            }
            return true;
        }

        /// <summary>How thick the gravel lies at (x, z), 0 to 1.</summary>
        public static double Share(int seed, TerrainFeatureSettings s, double x, double z)
        {
            if (!Enabled(s) || CourseMap.SectionAt(z) != CourseSection.Couloir) return 0;
            var near = new List<Fan>();
            InRect(seed, s, x - Out - 1, z - HalfLong, x + Out + 1, z + HalfLong, near);
            double most = 0;
            foreach (Fan fan in near) most = Math.Max(most, Share(seed, in fan, x, z));
            return most;
        }

        /// <summary>As Share, of one fan: a half oval at the wall's foot, whole at its heart and thin at its edge.</summary>
        public static double Share(int seed, in Fan fan, double x, double z)
        {
            double along = (z - fan.Z) / HalfLong;
            if (along <= -1 || along >= 1) return 0;
            double off = fan.Side * (FootX(seed, fan.Cycle, fan.Gully, fan.Side, z - CourseMap.SectionStart(CourseSection.Couloir, fan.Cycle)) - x);
            if (off < -Behind || off >= Out) return 0;
            double o = Math.Max(0, off) / Out;
            return 1 - TerrainFeatures.Smooth(0.5, 1, Math.Sqrt(along * along + o * o));
        }
    }
}
