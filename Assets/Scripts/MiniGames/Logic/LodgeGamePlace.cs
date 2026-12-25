using System;
using Shredsquatch.Terrain;

namespace Shredsquatch.MiniGames
{
    /// <summary>
    /// The game corner of an Alpine Lodge's lobby: one mat, on the floor below the stairs and beside the way straight
    /// through, and round it the places of the lodge's three games: the dartboard on the clear piece of the wall
    /// beside the mat, the great hearth, and the long table along the other wall. Written in the plan's own frame (x
    /// from the lane's centre, v metres into the section) and mirrored with it. Engine-free.
    /// </summary>
    public static class LodgeGamePlace
    {
        /// <summary>The rug as it lies there, and how much further round it a rider still counts as on it (m).</summary>
        public const double RugX0 = -5.4, RugX1 = -1.2, RugV0 = 132, RugV1 = 140;
        public const double RugInner = 0.6, RugOuter = 0.7, RugAbove = 3, RugBelow = 2;

        /// <summary>The board hangs in the middle of the wall between two windows, and is thrown at from the oche.</summary>
        public const double BoardV = 137.3, OcheDistance = 2.37;

        /// <summary>The middle of the hearth, and the edge of its stone.</summary>
        public const double HearthX = LodgePlan.DoorHalf, HearthV = 113;

        /// <summary>
        /// Down the hill to the rug, where the rider is told of it: in the forecourt, before the doors, with a long
        /// way to brake, and once more inside them (m into the section).
        /// </summary>
        public const double FirstWordV = 14, SecondWordV = 78;

        /// <summary>The lodge's games, in the order they are on the card.</summary>
        public static readonly MiniGameKind[] Kinds = { MiniGameKind.Darts, MiniGameKind.Marshmallow, MiniGameKind.Shuffleboard };

        /// <summary>
        /// The next lodge's darts and mat at or below course z in the rider's own lane, no more than `ahead` metres off.
        /// The places of the other two games: At.
        /// </summary>
        public static bool TryNext(int seed, TerrainFeatureSettings s, float x, double z, double ahead, out MiniGamePlace place)
        {
            place = default;
            if (s == null || !s.Enabled || !s.Sections || z + ahead < CourseMap.HighCountryZ) return false;

            int cycle = CourseMap.CycleOf(Math.Max(z, CourseMap.HighCountryZ));
            double mat = CourseMap.SectionStart(CourseSection.Lodge, cycle) + RugV1 + RugBelow;
            if (z > mat) mat = CourseMap.SectionStart(CourseSection.Lodge, ++cycle) + RugV1 + RugBelow;
            if (mat - z > ahead) return false;

            place = At(seed, cycle, (int)Math.Round(CourseMap.LodgeLane(x) / CourseMap.LodgeLanePitch), MiniGameKind.Darts);
            return true;
        }

        /// <summary>One game's place in this lodge: where its set stands, and the one mat for them all.</summary>
        public static MiniGamePlace At(int seed, int cycle, int lane, MiniGameKind kind)
        {
            int plan = LodgePlan.SideOf(seed, cycle, lane);
            double centre = lane * CourseMap.LodgeLanePitch, start = CourseMap.SectionStart(CourseSection.Lodge, cycle);
            double x, v, yaw;
            int side;
            switch (kind)
            {
                case MiniGameKind.Marshmallow:
                    x = HearthX;
                    v = HearthV;
                    yaw = 90;
                    side = 1;
                    break;
                case MiniGameKind.Shuffleboard:
                    x = (LodgePlan.TableInner + LodgePlan.TableOuter) * 0.5;
                    v = LodgePlan.TableV0;
                    yaw = 0;
                    side = 1;
                    break;
                default:
                    x = OcheDistance - LodgePlan.HallHalf;
                    v = BoardV;
                    yaw = -90;
                    side = -1;
                    break;
            }

            double a = centre + plan * (RugX0 - RugOuter), b = centre + plan * (RugX1 + RugInner);
            return new MiniGamePlace
            {
                Cycle = cycle, Lane = lane, Side = side * plan, X = (float)(centre + plan * x), Z = start + v, Yaw = (float)(yaw * plan),
                MatFromX = (float)Math.Min(a, b), MatToX = (float)Math.Max(a, b), MatFromZ = start + RugV0 - RugAbove, MatToZ = start + RugV1 + RugBelow
            };
        }

        /// <summary>
        /// Nobody of the lodge's stands here: on the mat, or between a thrower and the board. x and v in the plan's own
        /// frame, unmirrored.
        /// </summary>
        public static bool InTheWay(double x, double v)
        {
            if (x > RugX0 - 1 && x < RugX1 + 1 && v > RugV0 - RugAbove && v < RugV1 + RugBelow) return true;
            return x < RugX0 && Math.Abs(v - BoardV) < 2.6;
        }
    }
}
