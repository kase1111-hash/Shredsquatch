using System;

namespace Shredsquatch.Player
{
    /// <summary>
    /// What happens when the board meets a LodgeWall, engine-free: only the speed into the wall counts.
    /// A hard square hit is a wipeout, a firm one costs a little speed, and a glancing one costs
    /// nothing; while the board pushes on the wall its nose swings round to run along it, toward the
    /// way that leads on downhill, so the rider slides past instead of standing against it.
    /// Headings are degrees from straight downhill (+z), + toward +x.
    /// </summary>
    public static class WallRules
    {
        /// <summary>km/h straight into the wall: faster than this is a wipeout.</summary>
        public const float CrashKmh = 40f;
        /// <summary>km/h straight into the wall: slower than this costs no speed at all.</summary>
        public const float FreeKmh = 20f;
        /// <summary>km/h a knock always leaves (a slower rider keeps what they have).</summary>
        public const float KeepKmh = 14f;
        /// <summary>Degrees a second the nose swings round to run along the wall.</summary>
        public const float SwingRate = 360f;
        /// <summary>The nose never swings further than this from straight downhill.</summary>
        public const float MaxHeading = 80f;
        /// <summary>A contact whose normal points up (or down) more than this is a top, a tread or a ceiling, not a face.</summary>
        public const float FaceUp = 0.5f;
        /// <summary>A normal flatter than this is off an upright side, not off the top edge of something low.</summary>
        public const float Upright = 0.1f;

        // m off a face for a step along it, so that the face does not catch it again
        private const float OffFace = 0.005f;

        // Within this share (sine) of square on, the open end decides the side, not the lean
        private const float Square = 0.26f;

        // A way along the wall that points further round than this leads back up the mountain
        private const float Uphill = 100f;

        /// <summary>
        /// True when a contact is with an upright face, not a top, a ceiling or the edge of a step the
        /// controller climbs. normalUp: the contact normal's y. overFeet: metres from the rider's feet up
        /// to the contact. step: the highest step the controller climbs (m).
        /// </summary>
        public static bool IsFace(float normalUp, float overFeet, float step)
        {
            return Math.Abs(normalUp) <= FaceUp && (normalUp < Upright || overFeet > step);
        }

        /// <summary>
        /// True when a contact is with the top of something: its normal (y) points up more than FaceUp. On
        /// something built (RidableTop) that is a surface to land on, never a hit.
        /// </summary>
        public static bool IsTop(float normalUp) => normalUp > FaceUp;

        /// <summary>A rider slipping off the edge of something ridden meets its rim with the curve of their feet: up this much, and it is still its top. A rider coming at its side meets it upright (0).</summary>
        public const float RimUp = 0.3f;

        /// <summary>IsTop for something whose top may be ridden (RidableTop): its rim counts as well.</summary>
        public static bool IsRidableTop(float normalUp) => normalUp > RimUp;

        /// <summary>
        /// The share of a velocity across the ground that goes into the wall, 0 when moving along it or
        /// away. nx, nz: the wall's normal toward the rider, any length.
        /// </summary>
        public static float Into(float vx, float vz, float nx, float nz)
        {
            float length = (float)Math.Sqrt(nx * nx + nz * nz);
            if (!(length > 1e-4f)) return 0f;
            float into = -(vx * nx + vz * nz) / length;
            return into > 0f ? into : 0f;
        }

        /// <summary>A wipeout at this speed into the wall.</summary>
        public static bool Crashes(float intoKmh) => Crashes(intoKmh, CrashKmh);

        /// <summary>The same for a ride with a limit of its own (RideProfile.WallCrashKmh).</summary>
        public static bool Crashes(float intoKmh, float limitKmh) => intoKmh > limitKmh;

        /// <summary>The board's speed (km/h) after a knock at intoKmh into the wall.</summary>
        public static float SpeedAfter(float kmh, float intoKmh)
        {
            float cost = Math.Min(intoKmh, CrashKmh) - FreeKmh;
            if (!(cost > 0f)) return kmh;
            return Math.Max(kmh - cost, Math.Min(kmh, KeepKmh));
        }

        /// <summary>
        /// True when most of a step along a face was lost: a step of moveX, moveZ that got gotX, gotZ, beside a
        /// face with the normal nx, nz (length 1, toward the rider). alongX, alongZ: what is left of the step's
        /// share along the face, and a hair off it.
        /// </summary>
        public static bool Swallowed(float moveX, float moveZ, float gotX, float gotZ, float nx, float nz, out float alongX, out float alongZ)
        {
            alongX = alongZ = 0f;
            float into = moveX * nx + moveZ * nz;
            if (!(into < 0f)) return false;     // off the face, not on it
            float x = moveX - into * nx, z = moveZ - into * nz;
            float along = x * x + z * z;
            if (!(along > 1e-8f)) return false; // square on: nothing goes along it
            float got = (gotX * x + gotZ * z) / along;
            if (!(got < 0.5f)) return false;
            float left = 1f - Math.Max(0f, got);
            alongX = x * left + nx * OffFace;
            alongZ = z * left + nz * OffFace;
            return true;
        }

        /// <summary>
        /// Degrees to turn the board this step (+ clockwise from above) while it pushes on the wall. It
        /// turns the way it already leans, unless that way leads back uphill and the other does not;
        /// close to square on it takes the side of openX, openZ (from the middle of the wall toward
        /// where it was hit, any length: the nearer end). 0 once it points along the wall or away.
        /// </summary>
        public static float Turn(float heading, float nx, float nz, float openX, float openZ, float dt)
        {
            float length = (float)Math.Sqrt(nx * nx + nz * nz);
            if (!(length > 1e-4f) || !(dt > 0f)) return 0f;
            nx /= length;
            nz /= length;

            double yaw = heading * Math.PI / 180.0;
            float fx = (float)Math.Sin(yaw), fz = (float)Math.Cos(yaw);
            if (fx * nx + fz * nz >= -1e-4f) return 0f;

            // The two ways along the wall; the one the board leans to
            float tx = -nz, tz = nx;
            float along = fx * tx + fz * tz;
            float side = along;
            if (Math.Abs(along) < Square)
            {
                float open = openX * tx + openZ * tz;
                if (Math.Abs(open) > 0.25f) side = open;
                else if (Math.Abs(along) < 1e-3f) side = tx;     // dead square on the middle: the +x side
            }
            if (side < 0f)
            {
                tx = -tx;
                tz = -tz;
            }

            float target = HeadingOf(tx, tz);
            if (Math.Abs(target) > Uphill)
            {
                // The other one leads on
                tx = -tx;
                tz = -tz;
                target = HeadingOf(tx, tz);
            }

            target = Math.Max(-MaxHeading, Math.Min(MaxHeading, target));
            float turn = target - heading;
            float most = SwingRate * dt;
            return Math.Max(-most, Math.Min(most, turn));
        }

        /// <summary>Room the rider needs to get round the end of a face (m).</summary>
        public const float BodyRoom = 1.4f;

        /// <summary>
        /// Which way along a face of built ground (a terrace, a kerb, a deck's side) the board turns: 1 for
        /// the way (-nz, nx), -1 for the other. Each way has how far the face goes on (end, metres) and how far
        /// the rider could go before the next solid (free): one that is shut off before the face ends, or that
        /// leads back up the mountain, is taken only when the other is no better. Then the way the board leans,
        /// and close to square on the nearer end.
        /// </summary>
        public static int OpenWay(float heading, float nx, float nz, float end, float free, float otherEnd, float otherFree)
        {
            float length = (float)Math.Sqrt(nx * nx + nz * nz);
            if (!(length > 1e-4f)) return 1;
            float tx = -nz / length, tz = nx / length;
            double yaw = heading * Math.PI / 180.0;
            float along = (float)(Math.Sin(yaw) * tx + Math.Cos(yaw) * tz);

            bool open = free >= end + BodyRoom && Math.Abs(HeadingOf(tx, tz)) <= Uphill;
            bool otherOpen = otherFree >= otherEnd + BodyRoom && Math.Abs(HeadingOf(-tx, -tz)) <= Uphill;
            if (open != otherOpen) return open ? 1 : -1;
            if (!open && Math.Abs(free - otherFree) > 0.5f) return free > otherFree ? 1 : -1;
            if (Math.Abs(along) >= Square) return along > 0f ? 1 : -1;
            if (Math.Abs(end - otherEnd) > 0.25f) return end < otherEnd ? 1 : -1;
            if (Math.Abs(along) >= 1e-3f) return along > 0f ? 1 : -1;
            return tx > 0f ? 1 : -1;
        }

        /// <summary>
        /// Degrees to turn the board this step to run along a face the given way (OpenWay). 0 once it points
        /// along the face or away from it.
        /// </summary>
        public static float TurnAlong(float heading, float nx, float nz, int way, float dt)
        {
            float length = (float)Math.Sqrt(nx * nx + nz * nz);
            if (!(length > 1e-4f) || !(dt > 0f)) return 0f;
            double yaw = heading * Math.PI / 180.0;
            if ((Math.Sin(yaw) * nx + Math.Cos(yaw) * nz) / length >= -1e-4) return 0f;

            float sign = way < 0 ? -1f : 1f;
            float target = Math.Max(-MaxHeading, Math.Min(MaxHeading, HeadingOf(-nz * sign, nx * sign)));
            float turn = target - heading, most = SwingRate * dt;
            return Math.Max(-most, Math.Min(most, turn));
        }

        private static float HeadingOf(float x, float z) => (float)(Math.Atan2(x, z) * 180.0 / Math.PI);
    }
}
