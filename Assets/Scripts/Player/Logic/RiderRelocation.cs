using System;

namespace Shredsquatch.Player
{
    /// <summary>
    /// Where a rider who must get up somewhere else is looked for (decision 6), engine-free: the spot
    /// itself, then seven directions (straight downhill, then 30, 60 and 90 degrees either side, never
    /// uphill) at widening distances, nearest first. The rider needs Reach of room round the point
    /// ProbeHeight above the snow. Also the watchdog's rule for a rider held up by something that is
    /// not snow.
    /// </summary>
    public static class RiderRelocation
    {
        /// <summary>Metres from the search's centre, nearest first (ring 0 is the centre itself).</summary>
        public static readonly float[] Rings = { 0f, 2f, 4f, 6f, 9f, 12f, 16f, 20f };

        // Unit directions (x across, z downhill) for 0, +30, -30, +60, -60, +90, -90 degrees: exact, so +-90 is exactly level
        private static readonly float[] DirX = { 0f, 0.5f, -0.5f, 0.8660254f, -0.8660254f, 1f, -1f };
        private static readonly float[] DirZ = { 1f, 0.8660254f, 0.8660254f, 0.5f, 0.5f, 0f, 0f };

        /// <summary>Spots looked at: the centre, then 7 directions on each of the 7 rings past it.</summary>
        public const int Count = 50;

        public const float BodyRadius = 0.5f;          // the rider's CharacterController
        public const float Clearance = 1.0f;           // room left round the body
        public const float Reach = BodyRadius + Clearance;
        public const float ProbeHeight = 1.0f;         // the room is measured round the point this far over the snow
        public const float MinSnowUp = 0.82f;          // the snow's normal at least this upright (35 degrees)
        public const float GullyMargin = 3f;           // couloir: at least this far inside the floor (CourseMap.NearestFloorX)
        public const float TreeClear = 2f;             // tree line: no trunk foot nearer (CourseMap.NearestTree)
        public const float Lift = 0.02f;               // feet this far over the rest gap when put down
        public const float ProbeAbove = 60f;           // the snow is looked for from this far over the rider's height...
        public const float ProbeLength = 160f;         // ...down this far

        public const float HeldUpSeconds = 1.0f;       // watchdog: held up this long...
        public const float HeldUpMove = 0.5f;          // ...having moved less than this across the ground

        public const float SafeEvery = 0.25f;          // seconds between checks of the last open snow ridden over
        public const float SafeMinKmh = 10f;           // only while riding at least this fast

        /// <summary>The offset (dx across, dz downhill, metres) of spot index from the search's centre.</summary>
        public static void Spot(int index, out float dx, out float dz)
        {
            dx = dz = 0f;
            if (index <= 0 || index >= Count) return;
            int ring = 1 + (index - 1) / 7;
            int dir = (index - 1) % 7;
            dx = Rings[ring] * DirX[dir];
            dz = Rings[ring] * DirZ[dir];
        }

        /// <summary>Metres a wipeout slide may be steered past its own length to end on open snow.</summary>
        public const float SteerExtra = 8f;

        /// <summary>
        /// True when a wipeout slide of naturalLength metres may be steered to end dx, dz (metres, z
        /// downhill) from where it starts: never uphill (dz at least -0.5), and no farther than
        /// naturalLength + SteerExtra.
        /// </summary>
        public static bool CanSteer(float naturalLength, float dx, float dz)
        {
            if (float.IsNaN(dx) || float.IsNaN(dz) || dz < -0.5f) return false;
            float reach = Math.Max(0f, float.IsNaN(naturalLength) ? 0f : naturalLength) + SteerExtra;
            return Math.Sqrt(dx * dx + dz * dz) <= reach;
        }

        /// <summary>
        /// The velocity over the ground (m/s) that takes the body from (posX, posZ) to where a slide
        /// from (fromX, fromZ) to (toX, toZ) should be after the next dt seconds, coveredNext being
        /// WipeoutRules.SlideCovered at the tumble's progress then; capped at WipeoutRules.MaxSlideSpeed.
        /// Tracking the planned curve by position, not by an open-loop speed, keeps the body on it when
        /// a collision, the ground or a slow frame nudges it. dt of 0 or less gives zero.
        /// </summary>
        public static void SlideVelocity(float fromX, float fromZ, float toX, float toZ, float coveredNext,
            float posX, float posZ, float dt, out float vx, out float vz)
        {
            vx = 0f;
            vz = 0f;
            if (!(dt > 0f)) return;
            float tx = fromX + (toX - fromX) * coveredNext;
            float tz = fromZ + (toZ - fromZ) * coveredNext;
            vx = (tx - posX) / dt;
            vz = (tz - posZ) / dt;
            float speed = (float)Math.Sqrt(vx * vx + vz * vz);
            if (float.IsNaN(speed))
            {
                vx = 0f;
                vz = 0f;
                return;
            }
            if (speed > WipeoutRules.MaxSlideSpeed)
            {
                vx *= WipeoutRules.MaxSlideSpeed / speed;
                vz *= WipeoutRules.MaxSlideSpeed / speed;
            }
        }

        /// <summary>Held up this long having moved less than HeldUpMove: slide them off onto open snow.</summary>
        public static bool Stuck(float seconds, float moved) => seconds >= HeldUpSeconds && moved < HeldUpMove;
    }
}
