using System;
using Shredsquatch.Core;

namespace Shredsquatch.Tricks
{
    /// <summary>
    /// Two rails side by side (GrindSurface.Twin), as in a mine shaft: falling off one toward the other throws the rider
    /// across onto it, and the same grind goes on. How often, and how far over they still are when they land, goes by the
    /// difficulty; the way over is the same everywhere: a small hop that comes down on the other rail whatever the slope,
    /// the wind and the frame rate. Falling the other way is a fall like any other. Engine-free.
    /// </summary>
    public static class TwinRailRules
    {
        /// <summary>One difficulty's second chance.</summary>
        public readonly struct Chance
        {
            /// <summary>Times the other rail catches the rider in one shaft; 0: every time.</summary>
            public readonly int Most;
            /// <summary>Seconds ridden on after a catch that earn it back; 0: never in that shaft.</summary>
            public readonly float BackAfter;
            /// <summary>How far over (0-1) the rider lands, the way they came.</summary>
            public readonly float StartTilt;
            /// <summary>Only a rider who was steering back when they fell is caught.</summary>
            public readonly bool MustSteer;

            public Chance(int most, float backAfter, float startTilt, bool mustSteer)
            {
                Most = most;
                BackAfter = backAfter;
                StartTilt = startTilt;
                MustSteer = mustSteer;
            }
        }

        private static readonly Chance Easy = new Chance(0, 0f, 0f, false);
        private static readonly Chance Normal = new Chance(1, 3f, 0.25f, false);
        private static readonly Chance Hard = new Chance(1, 0f, 0.35f, false);
        private static readonly Chance Extreme = new Chance(1, 0f, 0.45f, true);

        /// <summary>What a difficulty allows.</summary>
        public static Chance Of(Difficulty difficulty)
        {
            switch (difficulty)
            {
                case Difficulty.Easy: return Easy;
                case Difficulty.Hard: return Hard;
                case Difficulty.Extreme: return Extreme;
                default: return Normal;
            }
        }

        /// <summary>Points for being caught, straight onto the score.</summary>
        public const int Points = 250;

        /// <summary>The other rail must run on this far (m) past where the rider would come down on it...</summary>
        public const float LeastLeft = 12f;

        /// <summary>...and lie no further off than this (m).</summary>
        public const float MostAcross = 4f;

        /// <summary>How high the hop goes over a straight line from rail to rail (m).</summary>
        public const float HopRise = 0.6f;

        /// <summary>The fastest a rider is carried sideways (m/s): when a gust or a slow frame has to be made up for.</summary>
        public const float MostSideways = 9f;

        /// <summary>They are over the other rail after this share of the hop: the board touches down a little before its feet would.</summary>
        public const float OverBy = 0.8f;

        /// <summary>Steering back less than this at the fall does not count as steering (GrindFallRules.FightingSteer).</summary>
        public const float Steering = GrindFallRules.FightingSteer;

        /// <summary>
        /// Whether a fall goes toward the other rail. fallSide: GrindFallRules.Side, + right. twinAcross: where the other
        /// rail lies from the one ridden (m, + right).
        /// </summary>
        public static bool Toward(int fallSide, float twinAcross)
        {
            return fallSide * twinAcross > 0f && Math.Abs(twinAcross) <= MostAcross;
        }

        /// <summary>
        /// Whether the other rail catches this fall. used: times it already has in this shaft; since: seconds ridden since the
        /// last. tilt and steering: GrindTilt's, as for GrindFallRules.Wrecks. left: metres of the other rail past the landing.
        /// </summary>
        public static bool Catches(in Chance chance, int used, float since, float tilt, float steering, float left)
        {
            if (left < LeastLeft) return false;
            if (chance.MustSteer && steering * (tilt < 0f ? -1f : 1f) <= Steering) return false;
            return chance.Most <= 0 || used < chance.Most || (chance.BackAfter > 0f && since >= chance.BackAfter);
        }

        /// <summary>Seconds the hop takes under gravity (m/s^2).</summary>
        public static float Seconds(float gravity)
        {
            return 2f * (float)Math.Sqrt(2f * HopRise / Math.Max(1f, gravity));
        }

        /// <summary>The speed upward (m/s, below 0 on a steep slope) that leaves the hop climb metres higher after seconds.</summary>
        public static float Rise(float climb, float seconds, float gravity)
        {
            return climb / Math.Max(1e-3f, seconds) + 0.5f * gravity * seconds;
        }

        /// <summary>
        /// The speed sideways (m/s) over the next frame of dt seconds: what is left to go (m, signed) over the time left till OverBy. Asked
        /// anew every frame, so that whatever pushed the rider is made up for, and once the time is out they stay over the rail.
        /// </summary>
        public static float Sideways(float togo, float secondsLeft, float dt)
        {
            float speed = togo / Math.Max(Math.Max(secondsLeft, dt), 1e-3f);
            return Math.Max(-MostSideways, Math.Min(MostSideways, speed));
        }

        /// <summary>The tilt (GrindTilt.Value) a caught rider lands with: over the way they came.</summary>
        public static float LandingTilt(in Chance chance, int fallSide) => -Math.Sign(fallSide) * chance.StartTilt;
    }
}
