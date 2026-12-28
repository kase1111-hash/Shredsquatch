using System;

namespace Shredsquatch.Npc
{
    /// <summary>
    /// The numbers of the people in the town and the lodge, and the questions they ask of the rider: are you
    /// coming my way, which way do I hop, did you touch me. They are never solid and never cost anything:
    /// no wreck, no points, no penalty. Pure functions, metres and seconds.
    /// </summary>
    public static class PersonRules
    {
        /// <summary>How many are about at once; with the light tree line (a phone, Low quality) fewer.</summary>
        public const int Pool = 16, LightPool = 8;

        /// <summary>They are there from this far ahead of the rider to this far behind, and this far to either side.</summary>
        public const float Ahead = 115f, Behind = 22f, Across = 62f;

        /// <summary>Somebody knocked over stays this far behind, until they are up and have said so (m).</summary>
        public const float BehindDown = 70f;

        /// <summary>One that is near is not sent away for one that is a little nearer: only from this far off (m).</summary>
        public const float KeepWithin = 45f;

        // Out of the way
        /// <summary>They see a rider coming this long before they would meet, somebody sat down a little sooner.</summary>
        public const float HopLead = 1.6f, SatHopLead = 2.1f;
        /// <summary>A rider who would pass this near is coming their way (m); slower than this (m/s) nobody need move.</summary>
        public const float InTheWayHalf = 1.35f, HopFromSpeed = 3f;
        /// <summary>One who is to be stopped by (DogStory) stands still for a rider who is braking for them (m/s).</summary>
        public const float StoryHopFromSpeed = 6f;
        public const float HopSeconds = 0.42f, HopHeight = 0.38f, HopMost = 1.8f, HopLeast = 0.5f;
        /// <summary>They stay aside this long before they go back (s).</summary>
        public const float AsideSeconds = 1.6f;

        // Touched
        public const float TouchRadius = 0.85f, TouchRise = 1.75f, TouchFromSpeed = 1.5f, TeleportStep = 50f;
        /// <summary>One who slips on something underfoot goes over this much further on (m): nothing pushed them but their own walk.</summary>
        public const float SlipCarry = 0.8f;
        /// <summary>The somersault carries them this far on (m), then they sit in the snow and get up.</summary>
        public const float TumbleCarry = 1.5f, DownSeconds = 2.5f, RoadDownSeconds = 0.7f, RiseSeconds = 0.6f;

        // Getting about
        public const float StrollSpeed = 1.15f, CrossSpeed = 2.4f, ReturnSpeed = 1.5f;
        public const float RestLeast = 1.5f, RestMost = 5f;
        /// <summary>Nobody steps off the kerb while a car would come this near within the time it takes, or a rider is this near uphill (m).</summary>
        public const float CrossRiderAhead = 45f;

        /// <summary>A rider at (dx, dz) from somebody, going (vx, vz) m/s: will they pass within reach of them before lead seconds are up? miss is how far to +x of the rider's line they stand.</summary>
        public static bool ComingMyWay(float dx, float dz, float vx, float vz, float lead, out float miss)
        {
            return ComingMyWay(dx, dz, vx, vz, lead, HopFromSpeed, out miss);
        }

        /// <summary>The same for one who only moves for a rider at more than from (m/s).</summary>
        public static bool ComingMyWay(float dx, float dz, float vx, float vz, float lead, float from, out float miss)
        {
            miss = 0f;
            float speed2 = vx * vx + vz * vz;
            if (speed2 < from * from) return false;

            // Where the rider is nearest, from here
            float t = -(dx * vx + dz * vz) / speed2;
            if (t < 0f || t > lead) return false;
            float nx = dx + vx * t, nz = dz + vz * t;
            miss = -nx;
            return nx * nx + nz * nz < InTheWayHalf * InTheWayHalf;
        }

        /// <summary>
        /// How far to hop, toward +x or (negative) -x, with this much room on either side, standing miss
        /// metres to +x of the rider's line: on to the side they are already on when it has the room, else
        /// over to the other when that clears the line better. 0 with nowhere to go.
        /// </summary>
        public static float HopAside(float miss, float roomLeft, float roomRight)
        {
            float left = Math.Min(HopMost, Math.Max(0f, roomLeft)), right = Math.Min(HopMost, Math.Max(0f, roomRight));
            float toLeft = Math.Abs(miss - left), toRight = Math.Abs(miss + right);
            bool goRight = toRight > toLeft || (toRight == toLeft && miss >= 0f);
            float step = goRight ? right : left;
            // As far as it takes, not to the wall every time
            float need = goRight ? InTheWayHalf + 0.25f - miss : InTheWayHalf + 0.25f + miss;
            step = Math.Min(step, Math.Max(HopLeast, need));
            if (step < HopLeast - 1e-4f) return 0f;
            return goRight ? step : -step;
        }

        /// <summary>
        /// True when the rider touched somebody during the frame: from a to b, the rider's place against
        /// theirs (planar, and the board's height over their floor), so a fast one cannot step past.
        /// </summary>
        public static bool Touched(float ax, float ay, float az, float bx, float by, float bz)
        {
            float dx = bx - ax, dz = bz - az, step2 = dx * dx + dz * dz;
            float t = 1f;
            if (step2 > 1e-8f && step2 <= TeleportStep * TeleportStep) t = Clamp01(-(ax * dx + az * dz) / step2);

            float x = ax + dx * t, z = az + dz * t, y = ay + (by - ay) * t;
            return x * x + z * z < TouchRadius * TouchRadius && y < TouchRise && y > -TouchRise;
        }

        /// <summary>
        /// How much somebody at (dx, dz) from the rider (dz down the hill) wants one of the few bodies: the
        /// lower the sooner. Infinite where nobody is needed.
        /// </summary>
        public static float Score(float dx, float dz)
        {
            float across = Math.Abs(dx);
            if (dz > Ahead || dz < -Behind || across > Across) return float.PositiveInfinity;
            return (dz >= 0f ? dz : -3f * dz) + 0.7f * across;
        }

        /// <summary>
        /// True where somebody who was not there a moment ago would be seen to appear out of nothing: near
        /// the rider and anywhere from just behind to ahead. dz to dzEnd is the stretch they may turn up on:
        /// a stroller may be anywhere along the way.
        /// </summary>
        public static bool Sudden(float dx, float dz, float dzEnd)
        {
            return Math.Max(dz, dzEnd) > -SuddenBehind && Math.Min(dz, dzEnd) < SuddenAhead && Math.Abs(dx) < SuddenAcross;
        }

        private const float SuddenBehind = 12f, SuddenAhead = 38f, SuddenAcross = 40f;

        /// <summary>With the light tree line half of the street's places are used: these, four keys (a whole pair) at a time.</summary>
        public static bool KeptWhenLight(int key)
        {
            return ((key >> 2 ^ key >> 9) & 1) == 0;
        }

        public static float Clamp01(float t)
        {
            return t < 0f ? 0f : t > 1f ? 1f : t;
        }

        public static float Smooth(float t)
        {
            t = Clamp01(t);
            return t * t * (3f - 2f * t);
        }

        /// <summary>Toward target by at most step.</summary>
        public static float Toward(float value, float target, float step)
        {
            return value < target ? Math.Min(target, value + step) : Math.Max(target, value - step);
        }

        /// <summary>The shorter way round from one heading to another (radians, -pi to pi).</summary>
        public static float Turn(float from, float to)
        {
            float d = (to - from) % (2f * MathF.PI);
            if (d > MathF.PI) d -= 2f * MathF.PI;
            if (d < -MathF.PI) d += 2f * MathF.PI;
            return d;
        }
    }
}
