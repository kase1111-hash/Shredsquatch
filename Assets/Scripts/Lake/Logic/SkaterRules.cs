using System;
using Shredsquatch.Core;

namespace Shredsquatch.Lake
{
    /// <summary>What running into somebody on skates comes to.</summary>
    public enum SkateHit
    {
        None,
        /// <summary>A slow touch: they spin round on their feet, the rider loses a little speed.</summary>
        Bump,
        /// <summary>Too hard: both go down.</summary>
        Wipeout
    }

    /// <summary>
    /// The numbers of everybody on skates and the questions about them and the rider: did they touch, how hard,
    /// and does it knock the rider down. What counts is how fast the two close along the line between them as
    /// they first touch, so a brush in passing is a bump at any speed and a skater going the same way is met
    /// softly. The same rule for skaters and hockey players. Pure functions, metres and seconds.
    /// </summary>
    public static class SkaterRules
    {
        /// <summary>How near the middles of the two come in a touch, and how high over the ice the board clears them (m).</summary>
        public const float TouchRadius = 0.85f, JumpOver = 1.75f;

        /// <summary>From this closing speed (km/h) running into somebody is a wipeout.</summary>
        public const float WipeoutEasy = 45f, WipeoutNormal = 35f, WipeoutHard = 28f, WipeoutExtreme = 22f;

        /// <summary>With a hurt skier in tow the rider cannot swerve as well: as on Easy, whatever the difficulty.</summary>
        public const float WipeoutTowing = 45f;

        /// <summary>A bump takes this much of the rider's speed (km/h), but never below BumpKeepsKmh.</summary>
        public const float BumpCostKmh = 12f, BumpKeepsKmh = 14f;

        /// <summary>For this long after the rider is back up from a fall, nobody on skates knocks them down again: they only bump (s).</summary>
        public const float GraceSeconds = 4f;

        /// <summary>The same body is not touched twice within this (s).</summary>
        public const float AgainSeconds = 1.2f;

        /// <summary>A step longer than this is no ride (m): the rider was put somewhere else.</summary>
        public const float TeleportStep = 50f;

        /// <summary>From this closing speed (km/h) running into somebody is a wipeout.</summary>
        public static float WipeoutKmh(Difficulty difficulty, bool towing)
        {
            float kmh = WipeoutOf(difficulty);
            return towing ? Math.Max(WipeoutTowing, kmh) : kmh;
        }

        private static float WipeoutOf(Difficulty difficulty)
        {
            switch (difficulty)
            {
                case Difficulty.Easy: return WipeoutEasy;
                case Difficulty.Hard: return WipeoutHard;
                case Difficulty.Extreme: return WipeoutExtreme;
                default: return WipeoutNormal;
            }
        }

        /// <summary>
        /// Did the rider touch them during the step: from a to b, the rider's place against theirs (planar, and the
        /// board's height over their ice), so a fast one cannot step past. closing: how fast the two came
        /// together along the line between them as they first touched, in the units of a step's metres over dt (m/s).
        /// </summary>
        public static bool Touched(float ax, float ay, float az, float bx, float by, float bz, float dt, out float closing)
        {
            closing = 0f;
            float dx = bx - ax, dz = bz - az, step2 = dx * dx + dz * dz;
            if (step2 > TeleportStep * TeleportStep) return false;

            const float r2 = TouchRadius * TouchRadius;
            float from2 = ax * ax + az * az, t = 0f;
            if (from2 > r2)
            {
                // Where the step first comes within reach
                if (step2 < 1e-10f) return false;
                float along = -(ax * dx + az * dz);
                if (along <= 0f) return false;
                float disc = along * along - step2 * (from2 - r2);
                if (disc < 0f) return false;
                t = (along - MathF.Sqrt(disc)) / step2;
                if (t > 1f) return false;
            }

            float y = ay + (by - ay) * t;
            if (y >= JumpOver || y <= -JumpOver) return false;

            float x = ax + dx * t, z = az + dz * t, gap = MathF.Sqrt(x * x + z * z);
            closing = dt > 1e-6f ? (gap > 1e-3f ? Math.Max(0f, -(x * dx + z * dz) / gap) : MathF.Sqrt(step2)) / dt : 0f;
            return true;
        }

        /// <summary>What a touch at this closing speed comes to. fallen: they are down already, so there is nothing to run into but a slide on.</summary>
        public static SkateHit Judge(float closingKmh, float wipeoutKmh, bool inGrace, bool fallen)
        {
            if (fallen) return SkateHit.Bump;
            return closingKmh >= wipeoutKmh && !inGrace ? SkateHit.Wipeout : SkateHit.Bump;
        }

        /// <summary>
        /// A rider at (dx, dz) from somebody, going (vx, vz) m/s over the ice and they (ox, oz): will the rider pass
        /// within half of them before lead seconds are up? miss is how far to the rider's right they stand then.
        /// </summary>
        public static bool ComingMyWay(float dx, float dz, float vx, float vz, float half, float lead, out float miss)
        {
            miss = 0f;
            float speed2 = vx * vx + vz * vz;
            if (speed2 < 9f) return false;
            float t = -(dx * vx + dz * vz) / speed2;
            if (t < 0f || t > lead) return false;
            float speed = MathF.Sqrt(speed2);
            // Right of the way the rider goes is (vz, -vx)
            miss = -(dx * vz - dz * vx) / speed;
            return Math.Abs(miss) < half;
        }

        public static float Clamp(float v, float min, float max) => v < min ? min : v > max ? max : v;

        public static float Clamp01(float v) => v < 0f ? 0f : v > 1f ? 1f : v;

        public static float Smooth(float t)
        {
            t = Clamp01(t);
            return t * t * (3f - 2f * t);
        }

        public static float Toward(float from, float to, float most)
        {
            return from < to ? Math.Min(to, from + most) : Math.Max(to, from - most);
        }

        /// <summary>The same angle between -pi and pi.</summary>
        public static float Wrap(float a)
        {
            const float turn = 2f * MathF.PI;
            a %= turn;
            return a > MathF.PI ? a - turn : a < -MathF.PI ? a + turn : a;
        }

        public static float TurnToward(float from, float to, float most)
        {
            float d = Wrap(to - from);
            return Wrap(from + Clamp(d, -most, most));
        }
    }
}
