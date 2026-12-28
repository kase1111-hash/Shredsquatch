using System;
using Shredsquatch.Terrain;

namespace Shredsquatch.Npc
{
    /// <summary>
    /// Where riders ride in the high country, and the line each section gives them. Riders are glued
    /// to the snow, so a section has them only where such a line runs clean from end to end:
    /// the moguls (open snow), the tree line (down the middle of a module: its tunnels, and the
    /// clear row of its glades), the couloir (down the middle of a gully), the boulder field (down
    /// a frozen creek), the frozen lake (one, down its safe line), the ice river (its banks: never on the ice, nor under it) and the trick park (the two lanes of
    /// plain snow either side of the jumps).
    /// Never on the glacier (crevasses), at the cliffs (drops), at the lodge, or in the town, the
    /// light show or the resort.
    ///
    /// Pure functions of the seed and the course position. Engine-free.
    /// </summary>
    public static class NpcZones
    {
        /// <summary>Riders pull up this far before their section's end, metres.</summary>
        public const float StopShort = 12f;

        /// <summary>
        /// In a gully a rider's line is no further than this from the middle of the floor, and it swings this
        /// far either side of the line: clear of the walls and of the cable that runs down one side of
        /// some gullies (CouloirRails.Offset from the middle).
        /// </summary>
        public const double GullyOffset = 1.5;
        public const float GullySwing = 4f;

        /// <summary>Beside the hood of a snow tunnel there is half the floor, and they swing no wider than this (m).</summary>
        public const float HoodSwing = 1.5f;

        /// <summary>And beside the landing of a jump gap no wider than this (m).</summary>
        public const float LandingSwing = 0.3f;

        /// <summary>Between two rows of trees, or in a creek's bed, a rider swings no further than this from the middle.</summary>
        public const float TreeSwing = 1.2f;
        public const float CreekSwing = 1.6f;

        /// <summary>On the frozen lake a rider swings this far either side of the safe line, well inside its thick ice (LakeLayout.SafeHalf).</summary>
        public const float LakeSwing = 6f;

        /// <summary>
        /// The trick park's plain snow: a lane this far either side of the jump line, between the
        /// jumps' landings and the half pipe's bank (or the rails), with this much swing in it.
        /// </summary>
        public const double ParkLane = 29;
        public const float ParkSwing = 2.5f;

        /// <summary>By the ice river a rider keeps to the bank it is on: this far from the river's middle, with this much swing: between the ice's edge and the first trunks of the wood (IceRiverWood.Shoulder).</summary>
        public const double RiverBank = 50;
        public const float RiverSwing = 3f;

        /// <summary>The player counts as in a zone from this far before it starts, metres: its riders are there when the player is.</summary>
        public const double Approach = 100;

        /// <summary>The zone at course z, if riders ride there.</summary>
        public static bool TryGetZone(double courseZ, out NpcZone zone)
        {
            zone = default;
            if (double.IsNaN(courseZ) || !CourseMap.InHighCountry(courseZ)) return false;

            CourseSpan span = CourseMap.SpanAt(courseZ);
            int count = Count(span.Section);
            if (count == 0) return false;

            zone.Section = span.Section;
            zone.Start = span.Start;
            zone.End = span.End;
            zone.Count = count;
            zone.TopSpeed = TopSpeed(span.Section);
            zone.Overtaking = span.Section == CourseSection.Moguls;
            return true;
        }

        /// <summary>The fastest a rider goes in a section, m/s: as fast as it can follow the line there.</summary>
        public static float TopSpeed(CourseSection section)
        {
            switch (section)
            {
                case CourseSection.Couloir: return 20f;
                case CourseSection.TreeLine: return 26f;
                case CourseSection.Lake: return 60f / 3.6f;
                default: return NpcSteering.MaxSpeed;
            }
        }

        /// <summary>How many riders a section wants at once: 0 where none can ride cleanly.</summary>
        public static int Count(CourseSection section)
        {
            switch (section)
            {
                case CourseSection.Moguls: return 4;
                case CourseSection.TreeLine: return 3;
                case CourseSection.Couloir: return 2;
                case CourseSection.Boulders: return 2;
                case CourseSection.Lake: return 1;
                case CourseSection.IceRiver: return 2;
                case CourseSection.TrickPark: return 2;
                default: return 0;
            }
        }

        // On a snow tunnel's hood, or close to it
        private static bool Hooded(int seed, double x, double z) => SnowTunnelThrough.PastHoods(seed, x, z) != x;

        /// <summary>
        /// The line to ride at aheadZ for a rider now at course (x, z): its middle, and how far either
        /// side of it the rider may swing. False where the snow is open and a rider picks its own
        /// (the moguls, and everywhere outside the zones). With the course's settings it goes round what stands past the jump gaps' ramps.
        /// </summary>
        public static bool TryGetLine(int seed, double x, double z, double aheadZ, out double centreX, out float swing, TerrainFeatureSettings s = null)
        {
            centreX = x;
            swing = 0f;
            if (!TryGetZone(z, out NpcZone zone) || zone.Section == CourseSection.Moguls) return false;

            // Past the zone's end the line runs straight on
            aheadZ = Math.Min(Math.Max(aheadZ, zone.Start), zone.End - 0.01);
            if (!TryGetLineOf(in zone, seed, x, z, aheadZ, ref centreX, ref swing)) return false;
            if (s == null) return true;

            // Close by a landing (JumpGapLanding), and hardly swinging there
            centreX = JumpGapLips.PastLanding(seed, s, centreX, aheadZ, out bool beside);
            if (beside) swing = Math.Min(swing, LandingSwing);
            return true;
        }

        // The section's own line
        private static bool TryGetLineOf(in NpcZone zone, int seed, double x, double z, double aheadZ, ref double centreX, ref float swing)
        {
            switch (zone.Section)
            {
                case CourseSection.TreeLine:
                    // A module keeps its middle from end to end: a tunnel's corridor, or a clear row of a glade
                    if (!CourseMap.TryGetLane(seed, x, z, out TreeLineLane lane)) return false;
                    if (!CourseMap.TryGetLane(seed, lane.CentreX, aheadZ, out TreeLineLane ahead)) return false;
                    centreX = ahead.CentreX;
                    swing = TreeSwing;
                    return true;

                case CourseSection.Couloir:
                    if (!CourseMap.TryGetGully(seed, x, z, out CouloirGully gully)) return false;
                    double offset = Math.Max(-GullyOffset, Math.Min(GullyOffset, x - gully.CentreX));
                    centreX = CourseMap.GullyCentreX(seed, gully.Cycle, gully.Index, aheadZ) + offset;
                    swing = GullySwing;

                    // Past a snow tunnel's hood on its open side, close by
                    double past = SnowTunnelThrough.PastHoods(seed, centreX, aheadZ);
                    if (past != centreX || Hooded(seed, centreX - GullySwing, aheadZ) || Hooded(seed, centreX + GullySwing, aheadZ))
                    {
                        centreX = CourseMap.NearestFloorX(seed, past, aheadZ, HoodSwing + 1);
                        swing = HoodSwing;
                    }
                    return true;

                case CourseSection.Boulders:
                    centreX = BoulderFieldLayout.NearestCreekX(seed, BoulderFieldLayout.NearestCreekX(seed, x, z), aheadZ);
                    swing = CreekSwing;
                    return true;

                case CourseSection.Lake:
                    centreX = LakeLayout.SafeX(seed, x, aheadZ);
                    swing = LakeSwing;
                    return true;

                case CourseSection.IceRiver:
                    int lap = CourseMap.CycleOf(z), river = IceRiverLayout.LaneOf(x);
                    double top = IceRiverLayout.Start(lap);
                    bool left = x < IceRiverLayout.CentreX(seed, lap, river, (float)(z - top));
                    centreX = IceRiverLayout.CentreX(seed, lap, river, (float)(aheadZ - top)) + (left ? -RiverBank : RiverBank);
                    swing = RiverSwing;
                    return true;

                case CourseSection.TrickPark:
                    double middle = CourseMap.LodgeLane(x);
                    centreX = middle + (x < middle ? -ParkLane : ParkLane);
                    swing = ParkSwing;
                    return true;

                default:
                    return false;
            }
        }
    }
}
