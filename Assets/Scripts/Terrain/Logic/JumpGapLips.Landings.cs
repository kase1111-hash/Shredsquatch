using System;

namespace Shredsquatch.Terrain
{
    // What stands on the far side of the built ramps to land on: which kind, how big, where there is room for it, and who has to go round it
    public static partial class JumpGapLips
    {
        /// <summary>Which kind a lane begins with, and whether a rail lies level or falls.</summary>
        public const int SaltLanding = 773, SaltRailTilt = 774;

        /// <summary>Past the lake's rows of thin ice a landing begins here (m past the lip): the ice that holds begins at 46, and a bank stands on it.</summary>
        public const double LakeRowNear = 49;

        /// <summary>The way out of a landing is kept free this far (m).</summary>
        public const double RunOut = 10;

        // One after another down a lane, from a place in them that the dice name: neighbours are never alike. No house on the ice
        private static readonly JumpGapLandingKind[] Pattern =
        {
            JumpGapLandingKind.Rail, JumpGapLandingKind.House, JumpGapLandingKind.Deck, JumpGapLandingKind.Rail, JumpGapLandingKind.Block
        };
        // Between the trees there is often no room for more than a rail: it is asked for once
        private static readonly JumpGapLandingKind[] TreePattern =
        {
            JumpGapLandingKind.Rail, JumpGapLandingKind.House, JumpGapLandingKind.Deck, JumpGapLandingKind.House, JumpGapLandingKind.Block
        };
        private static readonly JumpGapLandingKind[] LakePattern =
        {
            JumpGapLandingKind.Rail, JumpGapLandingKind.Deck, JumpGapLandingKind.Rail, JumpGapLandingKind.Block, JumpGapLandingKind.Deck
        };

        // A place looked at has this much more to a side than what stands there, and past a solid one there is a way of so much (m)
        private const double Spare = 0.6, WayRound = 2.2, WayOver = 26, WayBack = 16;

        // Looked over so closely, along and across, and both ways among the trees, so that no trunk is overlooked (m)
        private const double StepAlong = 1.5, StepAcross = 1.1, StepAmongTrees = 0.8;

        // Where nothing else has room
        private const double ShortRail = 12;

        #region Finding one

        // The first that has room of the kind whose turn it is and the smaller ones after it. owner: the lane whose dice count
        private static JumpGapLanding FindLanding(int seed, in JumpGapLip lip, int owner, Func<double, double, bool> taken)
        {
            bool lake = lip.Section == CourseSection.Lake;
            int salt = lip.Cycle * 16 + (int)lip.Section;
            JumpGapLandingKind[] pattern = lake ? LakePattern : lip.Section == CourseSection.TreeLine ? TreePattern : Pattern;
            int first = (int)(TerrainFeatures.Hash(seed, owner, salt, SaltLanding) % (uint)pattern.Length);
            bool falls = TerrainFeatures.U01(seed, owner * 8 + lip.Index, salt, SaltRailTilt) < 0.5;

            int side = SideOn(seed, in lip);
            JumpGapLandingKind kind = pattern[(first + lip.Index) % pattern.Length];
            while (true)
            {
                JumpGapLanding landing = Make(in lip, kind, falls);
                if (Fits(in lip, ref landing, side, taken)) return landing;
                if (kind == JumpGapLandingKind.Rail) break;
                kind = kind == JumpGapLandingKind.House ? JumpGapLandingKind.Deck : kind == JumpGapLandingKind.Deck ? JumpGapLandingKind.Block : JumpGapLandingKind.Rail;
            }
            JumpGapLanding shorter = Make(in lip, JumpGapLandingKind.Rail, falls);
            shorter.Far = shorter.TopEnd = shorter.Near + ShortRail;
            return Fits(in lip, ref shorter, side, taken) ? shorter : default;
        }

        // The side the way past it is looked for first (1 or -1): in a gully the one to which it goes on below, round a bend or past the mouth of a snow tunnel
        private static int SideOn(int seed, in JumpGapLip lip)
        {
            if (lip.Section != CourseSection.Couloir || !CourseMap.TryGetGully(seed, lip.X, lip.Z, out CouloirGully gully)) return 1;
            double across = 0;
            for (double along = lip.Gap; along < lip.Gap + 60 && Math.Abs(across) < 2.5; along += 6)
            {
                lip.At(along, 0, out _, out double z);
                across = lip.Across(SnowTunnelThrough.PastHoods(seed, CourseMap.GullyCentreX(seed, gully.Cycle, gully.Index, z), z), z);
            }
            return across < 0 ? -1 : 1;
        }

        private static JumpGapLanding Make(in JumpGapLip lip, JumpGapLandingKind kind, bool falls)
        {
            // In the steep the board comes down flatter to the slope, and higher off it: they are longer there, and a house is higher
            bool steep = lip.Section == CourseSection.Couloir || lip.Section == CourseSection.Cliffs, lake = lip.Section == CourseSection.Lake, row = lake && lip.Gap > LakeLayout.LongestPatch;
            var l = new JumpGapLanding { Kind = kind, Near = row ? LakeRowNear : lip.Gap, WaySide = 1 };
            double length;
            switch (kind)
            {
                case JumpGapLandingKind.House:
                    l.Half = 2.2;
                    l.NearTop = l.FarTop = steep ? 3.4 : 2.6;
                    l.Bank = steep ? 7.5 : 5.8;
                    length = steep ? 16 : 13;
                    break;
                case JumpGapLandingKind.Deck:
                    l.Half = 1.8;
                    l.NearTop = l.FarTop = 1.0;
                    l.Bank = 2.4;
                    length = steep ? 22 : 18;
                    break;
                case JumpGapLandingKind.Block:
                    l.Half = 1.5;
                    l.NearTop = lake ? 1.1 : 1.6;
                    l.FarTop = 0.45;
                    l.Bank = lake ? 2.6 : 4.0;
                    length = steep ? 22 : 18;
                    break;
                default:
                    l.Half = 0.4;
                    l.NearTop = falls ? 1.35 : 0.95;
                    l.FarTop = falls ? 0.6 : 0.95;
                    length = steep ? 22 : 20;
                    break;
            }
            l.Far = l.Near + length;
            l.TopEnd = kind == JumpGapLandingKind.Block ? l.Near + (steep ? 10 : 8) : l.Far;
            return l;
        }

        // Room for it, and past a solid one on one side at least, which it takes down. A rail is passed close by: the freer side is taken
        private static bool Fits(in JumpGapLip lip, ref JumpGapLanding l, int first, Func<double, double, bool> taken)
        {
            // The axis first: most that is in the way is on it
            if (!Free(in lip, l.From, l.Far + 1, 0, 0, taken) || !Free(in lip, l.From, l.Far + 1, -l.Wide - Spare, l.Wide + Spare, taken)) return false;
            l.WaySide = first;
            // In a gully only the side it goes on to will do: from the other one they would be steered through its end
            if (lip.Section == CourseSection.Couloir) return Passable(in lip, in l, first, taken) || l.Far - l.Near <= ShortRail;

            // Riders of the mountain's own take the way at speed: where they get over to it and back again freely, if there is such a side. Past a solid one between trees there has to be
            for (int pass = 0; pass < (l.IsSolid && lip.Section == CourseSection.TreeLine ? 1 : 2); pass++)
            {
                for (int side = first, k = 0; k < 2; side = -side, k++)
                {
                    double far = side * (l.Wide + WayRound);
                    if (!Passable(in lip, in l, side, taken)) continue;
                    if (pass == 0 && !(Free(in lip, l.From - WayOver, l.From, Math.Min(0, far), Math.Max(0, far), taken)
                        && Free(in lip, l.Far, l.Far + WayBack, Math.Min(0, far), Math.Max(0, far), taken))) continue;
                    l.WaySide = side;
                    return true;
                }
            }
            return !l.IsSolid;
        }

        private static bool Passable(in JumpGapLip lip, in JumpGapLanding l, int side, Func<double, double, bool> taken)
        {
            double near = side * (l.Wide + Spare), far = side * (l.Wide + WayRound);
            return Free(in lip, l.From - 1, l.Far + 2, Math.Min(near, far), Math.Max(near, far), taken);
        }

        private static bool Free(in JumpGapLip lip, double from, double to, double left, double right, Func<double, double, bool> taken)
        {
            bool trees = lip.Section == CourseSection.TreeLine;
            int rows = (int)Math.Ceiling((to - from) / (trees ? StepAmongTrees : StepAlong)), columns = (int)Math.Ceiling((right - left) / (trees ? StepAmongTrees : StepAcross));
            for (int i = 0; i <= rows; i++)
            {
                for (int k = 0; k <= columns; k++)
                {
                    lip.At(from + (to - from) * i / rows, columns == 0 ? left : left + (right - left) * k / columns, out double x, out double z);
                    if (taken(x, z)) return false;
                }
            }
            return true;
        }

        #endregion

        #region Who has to know

        /// <summary>True on a landing or within room metres of one: for who puts something or somebody down.</summary>
        public static bool BlocksLanding(int seed, TerrainFeatureSettings s, double x, double z, double room) => TryLanding(seed, s, x, z, room, out _);

        // The ramp whose landing is at (x, z), or within room metres of it
        private static bool TryLanding(int seed, TerrainFeatureSettings s, double x, double z, double room, out JumpGapLip lip)
        {
            lip = default;
            if (!TryLanes(seed, s, x, z, room, out CourseSection section, out int cycle, out int first, out int last)) return false;
            for (int lane = first; lane <= last; lane++)
            {
                foreach (JumpGapLip other in Of(seed, s, section, cycle, lane))
                {
                    if (!other.Landing.Covers(other.Along(x, z), other.Across(x, z), room)) continue;
                    lip = other;
                    return true;
                }
            }
            return false;
        }

        // The lanes whose ramps may have a landing within so many metres of a place. No landing reaches out of its section
        private static bool TryLanes(int seed, TerrainFeatureSettings s, double x, double z, double reach, out CourseSection section, out int cycle, out int first, out int last)
        {
            section = default;
            cycle = first = last = 0;
            if (!Enabled(s) || !(z >= CourseMap.HighCountryZ) || !(z < 1e7) || !(Math.Abs(x) < 1e7)) return false;
            section = CourseMap.SectionAt(z);
            if (!BuildsIn(section)) return false;
            cycle = CourseMap.CycleOf(z);
            LanesIn(seed, section, cycle, x - 14 - reach, x + 14 + reach, out first, out last);
            return true;
        }

        // A rock rolls over the low end of a bank (m)
        private const double StopsFrom = 0.5;

        /// <summary>True where a rolling rock of such a radius runs into a house, a deck or a block. It rolls past a rail.</summary>
        public static bool StopsRock(int seed, TerrainFeatureSettings s, double x, double z, double radius = 0)
        {
            if (!TryLanding(seed, s, x, z, radius, out JumpGapLip lip) || !lip.Landing.IsSolid) return false;
            double along = lip.Along(x, z);
            return along <= lip.Landing.TopEnd && lip.Landing.TopAt(along) >= StopsFrom;
        }

        // Who runs keeps this far off a landing, looks for one this far ahead, and is let up on it when it is after somebody who stands on it (m)
        private const double RunnerRoom = 1.2, LookAhead = 60, StandsOn = 4;

        /// <summary>
        /// Something runs from (fromX, fromZ) for (toX, toZ) and a house, a deck or a block stands between, less than 60 m ahead: true with the corner of it
        /// to run for first. False when the way is free, and for who is after somebody on it. It goes round by the side with room to pass.
        /// </summary>
        public static bool TryWayRound(int seed, TerrainFeatureSettings s, double fromX, double fromZ, double toX, double toZ, out double x, out double z)
        {
            x = toX;
            z = toZ;
            double dx = toX - fromX, dz = toZ - fromZ, far = Math.Sqrt(dx * dx + dz * dz);
            if (!(far > 1) || !(far < 1e6)) return false;
            double look = Math.Min(1, LookAhead / far), aheadX = fromX + dx * look, aheadZ = fromZ + dz * look;

            // Where it is and where it will be: at a section's edge that may be two of them
            for (int end = 0; end < 2; end++)
            {
                double atZ = end == 0 ? fromZ : aheadZ;
                if (!TryLanes(seed, s, 0.5 * (fromX + aheadX), atZ, 0.5 * Math.Abs(aheadX - fromX) + 4, out CourseSection section, out int cycle, out int first, out int last)) continue;
                if (end == 1 && section == CourseMap.SectionAt(fromZ)) break;
                for (int lane = first; lane <= last; lane++)
                {
                    foreach (JumpGapLip lip in Of(seed, s, section, cycle, lane))
                    {
                        if (!lip.Landing.IsSolid || !RoundOne(in lip, fromX, fromZ, aheadX, aheadZ, toX, toZ, ref x, ref z)) continue;
                        return true;
                    }
                }
            }
            return false;
        }

        // Round one landing, in its own frame
        private static bool RoundOne(in JumpGapLip lip, double fromX, double fromZ, double aheadX, double aheadZ, double toX, double toZ, ref double x, ref double z)
        {
            JumpGapLanding l = lip.Landing;
            double a0 = lip.Along(fromX, fromZ), a1 = lip.Along(aheadX, aheadZ);
            if (Math.Max(a0, a1) < l.From - RunnerRoom || Math.Min(a0, a1) > l.Far + RunnerRoom) return false;
            if (l.Covers(lip.Along(toX, toZ), lip.Across(toX, toZ), RunnerRoom)) return false;

            double c0 = lip.Across(fromX, fromZ), c1 = lip.Across(aheadX, aheadZ), side = l.Wide + RunnerRoom;
            Span<StandingBox> box = stackalloc StandingBox[1];
            box[0] = new StandingBox(-side, side, l.From - RunnerRoom, l.Far + RunnerRoom);
            double across = c1, along = a1;
            StandingBox.NextStop(box, StandsOn, c0, a0, ref across, ref along);
            if (across == c1 && along == a1) return false;

            // By the side with room, when it still has the choice
            if (a0 < l.From && Math.Abs(across) > side - 1e-6 && Math.Sign(across) != l.WaySide)
            {
                across = -across;
                along = l.From - RunnerRoom;
            }
            lip.At(along, across, out x, out z);
            return true;
        }

        // A rider of the mountain's own goes over to the side of a landing from so far before it to so far past it, over so many metres, and back again (m)
        private const double SideFrom = 30, SidePast = 18, EaseOver = 10, EaseBack = 8;

        // ...off its side by so much, and by so much in a gully, which has room. Past a rail between the trees there may be no more than was looked for (m)
        private const double SideRoom = 1.1, GullyRoom = 1.6, RailRoom = 0.8;

        /// <summary>
        /// The line down the hill that a rider of the mountain's own would ride at a course z, lineX, moved over past a landing that is on it: that line
        /// itself where there is none. beside: there is one there, and little room to swing.
        /// </summary>
        public static double PastLanding(int seed, TerrainFeatureSettings s, double lineX, double z, out bool beside)
        {
            beside = false;
            if (!TryLanes(seed, s, lineX, z, SideFrom, out CourseSection section, out int cycle, out int first, out int last)) return lineX;
            for (int lane = first; lane <= last; lane++)
            {
                foreach (JumpGapLip lip in Of(seed, s, section, cycle, lane))
                {
                    JumpGapLanding l = lip.Landing;
                    double along = lip.Along(lineX, z), across = lip.Across(lineX, z);
                    double clear = l.Wide + (section == CourseSection.Couloir ? GullyRoom : l.IsSolid ? SideRoom : RailRoom);
                    if (!l.Exists || along <= l.From - SideFrom - 2 || along >= l.Far + SidePast + EaseBack || Math.Abs(across) >= clear + 4) continue;
                    beside = true;
                    if (Math.Abs(across) >= clear) return lineX;

                    // Over at the start and back again at the end, softly
                    double share = Math.Min(1, Math.Max(0, Math.Min((along - (l.From - SideFrom)) / EaseOver, (l.Far + SidePast + EaseBack - along) / EaseBack)));
                    share = share * share * (3 - 2 * share);
                    double to = across + (l.WaySide * clear - across) * share;
                    // The place so far across at the same z
                    double there = (z - lip.Z + to * lip.DirX) / lip.DirZ;
                    return lip.X + there * lip.DirX + to * lip.DirZ;
                }
            }
            return lineX;
        }

        #endregion
    }
}
