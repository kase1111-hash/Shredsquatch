using System;
using System.Collections.Generic;
using Shredsquatch.Terrain;

namespace Shredsquatch.Npc
{
    /// <summary>
    /// The people at the busy top of the mountain (SummitLayout), the same on every mountain: the lift attendant beside the belt, the ski
    /// patrol and the ski class further down, and those who queue, stroll, talk and sit about on both sides. None stands on the
    /// belt's way, and all but those with advice only wave. The four on the terrace's stools are part of it (SummitArt).
    /// </summary>
    public static class SummitPeopleLayout
    {
        /// <summary>Their keys are from here up, one apart.</summary>
        public const int KeyFrom = 1 << 28;

        /// <summary>How many there are, and with the light tree line.</summary>
        public const int Count = 16, LightCount = 8;

        /// <summary>The attendant stands this far to the side of the belt, on the side its motor cabin is not on, and this far down (m).</summary>
        public const double AttendantAcross = 5.4, AttendantZ = 22;

        /// <summary>A bench's seat over the snow (m).</summary>
        public const float BenchSeat = 0.45f;

        /// <summary>Appends whoever has their place in the rectangle, course metres. light: only half of them, for phones.</summary>
        public static void PeopleInRect(int seed, TerrainFeatureSettings s, double minX, double minZ, double maxX, double maxZ, bool light, List<PersonSpot> output)
        {
            if (output == null || !SummitLayout.Enabled(s) || !SummitLayout.Reaches(minZ, maxZ)) return;
            for (int i = 0; i < Count; i++)
            {
                if (light && !OnLight(i)) continue;
                PersonSpot spot = At(seed, s, i);
                if (spot.X >= minX && spot.X < maxX && spot.Z >= minZ && spot.Z < maxZ) output.Add(spot);
            }
        }

        // The three stages with both who take turns at them, the two who talk, and one out for a stroll
        private static bool OnLight(int i) => i < 7 || i == 13;

        private static PersonSpot At(int seed, TerrainFeatureSettings s, int i)
        {
            switch (i)
            {
                case 0:
                    // Facing up the hill to whoever comes along the belt
                    int side = SnowBeltLayout.TryNear(seed, s, 0, 0, 0, 0, 0, out SnowBelt belt) ? -belt.Side : -1;
                    return Adviser(i, side * AttendantAcross, AttendantZ, Toward(-0.25 * side, -1), PersonActivity.Keeper, PersonLooks.LiftAttendant, 1, AdviceVoice.Attendant);
                case 1: return Adviser(i, -9.5, 96, Toward(0.2, -1), PersonActivity.Stand, PersonLooks.SkiPatroller, 2, AdviceVoice.Patrol);
                case 2: return Adviser(i, -11, 97, Toward(0.25, -1), PersonActivity.Stand, Guest(4), 2, AdviceVoice.Granny);
                case 3: return Adviser(i, 9.5, 165, Toward(-0.2, -1), PersonActivity.Stand, PersonLooks.SkiTeacher, 3, AdviceVoice.Teacher);
                case 4: return Adviser(i, 11.2, 166.2, Toward(-0.35, -1), PersonActivity.Stand, Child(0), 3, AdviceVoice.Kid);

                // Friends who have met
                case 5: return Someone(i, -12.5, 12, Toward(0.9, 0.8), PersonActivity.Chat, Townie(4));
                case 6: return Someone(i, -11.6, 12.8, Toward(-0.9, -0.8), PersonActivity.Chat, Guest(3));

                // The rest of the ski class
                case 7: return Someone(i, 12.4, 165, Toward(-1, 0), PersonActivity.Stand, Child(1));

                // Waiting at the serving window
                case 8: return Someone(i, -22, 35, Toward(-0.3, 1), PersonActivity.Queue, Townie(2));
                case 9: return Someone(i, -21.2, 34.2, Toward(-0.7, 0.8), PersonActivity.Queue, Guest(0));
                case 10: return Someone(i, -20.4, 33.4, Toward(-0.7, 0.8), PersonActivity.Queue, Child(2));

                // Who waits on the terrace, just inside its open side
                case 11:
                    PersonSpot host = Someone(i, -17, 37.1, Toward(0.4, -1), PersonActivity.Keeper, PersonLooks.Pick(PersonCast.Shopkeeper, 0.1));
                    host.Raised = true;
                    host.RoomLeft = 0.5f;
                    host.RoomRight = 0.4f;
                    return host;

                case 12:
                    PersonSpot sits = Someone(i, 16.6, 28, Toward(-1, 0), PersonActivity.Sit, Guest(5));
                    sits.SeatHeight = BenchSeat;
                    sits.RoomRight = 0;
                    return sits;

                case 13: return Walker(i, -14.6, 27, -11.4, 46, Guest(1));

                // From the lift over to the ski school
                case 14: return Walker(i, 22.5, 38, 15.2, 57, Townie(3));

                // The lift's operator, uphill of its station
                default: return Someone(i, 26.5, 43, Toward(-0.6, -1), PersonActivity.Keeper, Townie(8));
            }
        }

        private static PersonSpot Adviser(int i, double x, double z, float yaw, PersonActivity does, int look, byte stage, AdviceVoice voice)
        {
            PersonSpot spot = Someone(i, x, z, yaw, does, look);
            spot.Advice = stage;
            spot.Voice = voice;
            return spot;
        }

        private static PersonSpot Walker(int i, double x, double z, double toX, double toZ, int look)
        {
            PersonSpot spot = Someone(i, x, z, Toward(toX - x, toZ - z), PersonActivity.Walk, look);
            spot.WalkToX = toX;
            spot.WalkToZ = toZ;
            return spot;
        }

        private static PersonSpot Someone(int i, double x, double z, float yaw, PersonActivity does, int look)
        {
            // Grown-ups from the town have the words of guests: here there is no street to speak of
            PersonCast cast = PersonLooks.Get(look).Cast;
            return new PersonSpot
            {
                X = x, Z = z, Yaw = yaw, Activity = does, Look = look, Cast = cast == PersonCast.Town ? PersonCast.Lodge : cast,
                Summit = true, Key = KeyFrom + i, RoomLeft = 1f, RoomRight = 1f
            };
        }

        // The yaw that looks along (x, z)
        private static float Toward(double x, double z) => (float)Math.Atan2(x, z);

        private static int Guest(int n) => PersonLooks.Pick(PersonCast.Lodge, (n + 0.5) / 6);
        private static int Townie(int n) => PersonLooks.Pick(PersonCast.Town, (n + 0.5) / 11);
        private static int Child(int n) => PersonLooks.Pick(PersonCast.Kid, (n + 0.5) / 4);
    }
}
