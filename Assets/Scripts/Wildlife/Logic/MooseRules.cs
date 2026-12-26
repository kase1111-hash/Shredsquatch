using System;

namespace Shredsquatch.Wildlife
{
    /// <summary>
    /// The numbers and the plain geometry of a moose's temper: how near a rider's line will pass, when to start
    /// warning, where to run, and whether the two touched. Across the snow everything is in metres with +Z down the
    /// slope and yaws in degrees about +Y from +Z. What changes with the difficulty is MooseLevel's. Engine-free.
    /// </summary>
    public static class MooseRules
    {
        /// <summary>The word for a charge that missed, and what it pays (once a moose).</summary>
        public const string DodgeWord = "MOOSE DODGED";
        public const int DodgePoints = 300;

        /// <summary>The word over the HUD's hazard mark while one is warning or coming.</summary>
        public const string HazardLabel = "MOOSE";

        /// <summary>At most this many out at once, and never a second one placed while one is.</summary>
        public const int MaxAlive = 1;

        // Watching

        /// <summary>Head up and following the rider with its eyes from here on.</summary>
        public const float WatchRange = 65f;

        /// <summary>Whoever will pass within this is worth a warning; further out it only watches.</summary>
        public const float WarnPass = 12f;

        /// <summary>However slowly a rider comes, it starts to warn at least this far off.</summary>
        public const float WarnLeast = 22f;

        /// <summary>Head down again once the rider is past and this far away.</summary>
        public const float CalmRange = 45f;

        /// <summary>
        /// A rider whose line leads past this much wider than TooClose has turned away: it lowers its head again. The
        /// room between the two keeps a wobble on the line from switching it on and off.
        /// </summary>
        public const float TurnedAway = 1.25f;

        /// <summary>...for this long, seconds.</summary>
        public const float TurnedAwaySeconds = 0.3f;

        /// <summary>Slower than this a rider is standing about, not coming (m/s).</summary>
        public const float Standing = 2f;

        /// <summary>It lets a rider who fell get up and get going first, seconds.</summary>
        public const float AfterAFall = 4f;

        /// <summary>It does not run at nobody: over this long after the charge began it is over whatever happened, seconds.</summary>
        public const float ChargeMost = 3f;

        /// <summary>From a stand to full charge, m/s each second.</summary>
        public const float ChargeAccel = 24f;

        /// <summary>The rider this far past it, still going: the charge missed.</summary>
        public const float MissedBy = 3.5f;

        /// <summary>Turning on the spot to face the rider while it warns, degrees a second.</summary>
        public const float FaceRate = 170f;

        // Touching

        /// <summary>The front of it (chest, head and antlers) and its hindquarters, each a round reach about a spot along its body (m).</summary>
        public const float FrontAt = 1.05f;
        public const float FrontReach = 1.2f;
        public const float RearAt = -0.7f;
        public const float RearReach = 0.85f;

        /// <summary>A board this high over the snow it stands on goes clean over it (m): any good jump, but not a hop.</summary>
        public const float JumpOver = 1.8f;

        /// <summary>The rider moving further than this against it in a frame was put there, not ridden.</summary>
        public const float TeleportStep = 12f;

        // Running off

        /// <summary>Its run away: faster than any charge, for this long, seconds, before it falls into a trot.</summary>
        public const float LeaveSpeed = 12.5f;
        public const float LeaveSeconds = 7f;

        /// <summary>A throw this near scares it as one that hits it does (m).</summary>
        public const float NearMissRange = 5f;

        // Browsing

        /// <summary>
        /// Further than this from the rider it wanders toward their line as it browses, no nearer to it than
        /// StandMin and no further from where it was placed than Wander, m/s and m: so that the two do meet now and then.
        /// </summary>
        public const float WanderFrom = 80f;
        public const float Wander = 16f;
        public const float WanderSpeed = 1.5f;

        // Hash salts (TerrainFeatures.Hash/U01): 750-754 are the moose's
        public const int SaltSchedule = 750;
        public const int SaltPlace = 751;
        public const int SaltSide = 752;
        public const int SaltLook = 753;
        public const int SaltStretch = 754;

        /// <summary>
        /// How far off it starts to warn a rider coming at speed m/s: far enough that the whole warning is over before
        /// it is time to come, and so further the faster they are.
        /// </summary>
        public static float WarnRange(MooseLevel level, float speed)
        {
            float s = Finite(speed);
            return Math.Max(WarnLeast, Math.Max(0f, s) * (level.WarnSeconds + level.LaunchSeconds + 0.15f) + 3f);
        }

        /// <summary>
        /// A rider at (dx, dz) from the moose going (vx, vz): how near they will pass if they hold that line, and in how
        /// many seconds (0: they are as near as they will get, or stand).
        /// </summary>
        public static float Passing(float dx, float dz, float vx, float vz, out float seconds)
        {
            seconds = 0f;
            float speed2 = vx * vx + vz * vz;
            if (speed2 > 0.01f) seconds = Math.Max(0f, -(dx * vx + dz * vz) / speed2);
            float x = dx + vx * seconds, z = dz + vz * seconds;
            return MathF.Sqrt(x * x + z * z);
        }

        /// <summary>
        /// The way to run at a rider at (dx, dz) going (vx, vz), degrees: at where they will be by the time the two meet,
        /// as far as lead goes (MooseLevel.Lead).
        /// </summary>
        public static float AimYaw(float dx, float dz, float vx, float vz, float speed, float lead)
        {
            float distance = MathF.Sqrt(dx * dx + dz * dz);
            if (distance < 0.1f) return Yaw(vx, vz);

            // Twice round is enough: the time to a spot, then the time to where that puts them
            float seconds = 0f;
            for (int i = 0; i < 2; i++)
            {
                float x = dx + vx * seconds, z = dz + vz * seconds;
                float closing = Math.Max(4f, speed - (vx * dx + vz * dz) / distance);
                seconds = Math.Min(1.4f, i == 0 ? distance / closing : MathF.Sqrt(x * x + z * z) / Math.Max(4f, speed));
            }
            float t = seconds * lead;
            return Yaw(dx + vx * t, dz + vz * t);
        }

        /// <summary>
        /// Did the rider touch a round reach of it during a frame: from a to b, their place against its own (across the
        /// snow, and the board's height over the snow it stands on), so a fast one cannot step past.
        /// </summary>
        public static bool Touched(float ax, float ay, float az, float bx, float by, float bz, float reach)
        {
            float dx = bx - ax, dz = bz - az, step2 = dx * dx + dz * dz;
            if (!(step2 <= TeleportStep * TeleportStep)) return false;

            float from2 = ax * ax + az * az, r2 = reach * reach, t = 0f;
            if (from2 > r2)
            {
                if (step2 < 1e-10f) return false;
                float along = -(ax * dx + az * dz);
                if (along <= 0f) return false;
                float disc = along * along - step2 * (from2 - r2);
                if (disc < 0f) return false;
                t = (along - MathF.Sqrt(disc)) / step2;
                if (t > 1f) return false;
            }

            float y = ay + (by - ay) * t;
            return y < JumpOver && y > -JumpOver;
        }

        /// <summary>
        /// The way it runs off, degrees: away from the rider, but across or down the slope and never up it, and of two
        /// ways as good the one it faces already.
        /// </summary>
        public static float LeaveYaw(float dx, float dz, float facing)
        {
            float away = ElkRules.AwayYaw(-dx, -dz, facing);
            if (Math.Abs(away) <= ElkRules.UphillLimit) return away;
            float side = Math.Abs(away) > 165f ? Math.Sign(ElkRules.Wrap180(facing)) : Math.Sign(away);
            return (side < 0f ? -1f : 1f) * ElkRules.UphillLimit;
        }

        /// <summary>
        /// The side of the rider the hazard mark goes on for something at (dx, dz) from them as they head (hx, hz):
        /// left, right, or both when it is all but dead ahead.
        /// </summary>
        public static void Sides(float dx, float dz, float hx, float hz, out bool left, out bool right)
        {
            float ahead = dx * hx + dz * hz, aside = dx * hz - dz * hx;
            bool dead = ahead > 0f && Math.Abs(aside) < 0.12f * ahead + 0.5f;
            left = dead || aside < 0f;
            right = dead || aside >= 0f;
        }

        private static float Yaw(float x, float z)
        {
            return (float)(Math.Atan2(x, z) * (180.0 / Math.PI));
        }

        private static float Finite(float v) => float.IsNaN(v) || float.IsInfinity(v) ? 0f : v;
    }
}
