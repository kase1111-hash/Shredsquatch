using System;

namespace Shredsquatch.Toys
{
    /// <summary>
    /// What a peel does to everybody but the player (whose fall is WipeoutRules.PlanSlip): riders go round on the seat
    /// and get up again, animals skid once round on their feet, a car goes round once in its lane and drives on, and
    /// the Sasquatch spins into its daze. Only what is seen turns: nobody's way changes. Engine-free.
    /// </summary>
    public static class SlipRules
    {
        // A rider: round and round on the seat, sat a moment, up
        public const float SpinSeconds = 1.15f;
        public const float SitSeconds = 0.75f;
        public const float UpSeconds = 0.6f;
        public const int RiderTurns = 2;

        /// <summary>From the slip until a rider rides on.</summary>
        public const float RiderSeconds = SpinSeconds + SitSeconds + UpSeconds;

        /// <summary>He slides on at this share a second less, about 7 m from 15 m/s, and is still as the spin ends.</summary>
        public const float SlideStopRate = 1.6f;

        private const float DownIn = 0.18f;

        /// <summary>A skid, seconds: an animal's, a car's and the Sasquatch's, all once round but its.</summary>
        public const float AnimalSeconds = 0.7f, CarSeconds = 1.4f, SasquatchSeconds = 1.1f;
        public const int SasquatchTurns = 2;

        /// <summary>The Sasquatch's skid, seconds: over with its daze, however short that is, so it never jumps round at the end.</summary>
        public static float SasquatchSkid(float daze) => Math.Min(SasquatchSeconds, daze);

        /// <summary>How far down in the snow a rider is (0 on the board, 1 on the seat), seconds after the slip.</summary>
        public static float Down(float seconds)
        {
            if (!(seconds > 0f) || seconds >= RiderSeconds) return 0f;
            float up = (seconds - SpinSeconds - SitSeconds) / UpSeconds;
            return up > 0f ? 1f - Smooth(up) : Smooth(seconds / DownIn);
        }

        /// <summary>Degrees round for a rider, + clockwise from above for side 0 or more: whole turns by the end of the spin.</summary>
        public static float Turned(float seconds, int side)
        {
            float t = PeelRules.Clamp01(seconds / SpinSeconds);
            return (side < 0 ? -360f : 360f) * RiderTurns * (1f - (1f - t) * (1f - t));
        }

        /// <summary>A sliding rider's speed after a further dt seconds, seconds after the slip: slowing, and still from the end of the spin.</summary>
        public static float Slide(float speed, float seconds, float dt)
        {
            if (!(seconds < SpinSeconds) || !(speed > 0f)) return 0f;
            float kept = speed * (float)Math.Exp(-SlideStopRate * Math.Max(0f, dt));
            // The last of it goes evenly, so that nobody stops with a jerk
            float left = SpinSeconds - seconds;
            return left < 0.35f ? Math.Min(kept, speed * Math.Max(0f, 1f - Math.Max(0f, dt) / left)) : kept;
        }

        /// <summary>
        /// Degrees a skid has turned something round, seconds after it began, of whole turns over length seconds: off with
        /// a jerk and eased out, 0 before, and nothing again once it is over.
        /// </summary>
        public static float Skid(float seconds, float length, int turns, int side)
        {
            if (!(seconds > 0f) || !(seconds < length)) return 0f;
            float t = seconds / length;
            float round = t * t * (3f - 2f * t);
            round += (1f - (1f - t) * (1f - t) - round) * 0.5f;
            return (side < 0 ? -360f : 360f) * turns * round;
        }

        /// <summary>How hard it is still skidding, 1 to 0: for a body that leans or staggers with it.</summary>
        public static float Stagger(float seconds, float length)
        {
            if (!(seconds >= 0f) || !(seconds < length)) return 0f;
            return 1f - Smooth(seconds / length);
        }

        private static float Smooth(float t)
        {
            t = PeelRules.Clamp01(t);
            return t * t * (3f - 2f * t);
        }
    }
}
