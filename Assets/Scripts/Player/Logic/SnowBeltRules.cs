using System;
using Shredsquatch.Core;

namespace Shredsquatch.Player
{
    /// <summary>
    /// What a snow belt does to the rider on it: it brings them up to three quarters of the highest speed there is (90 km/h), a
    /// little each second, and turns a board that nobody steers straight down the belt. It never slows anybody, never
    /// takes the steering away and lets go at once when the rider brakes. Plain arithmetic, tested without a scene.
    /// </summary>
    public static class SnowBeltRules
    {
        /// <summary>The share of the highest speed a belt brings a rider to.</summary>
        public const float SpeedShare = 0.75f;

        /// <summary>How much faster a belt makes a rider each second (m/s per second): 90 km/h from rest in 2.1 s and 26 m.</summary>
        public const float Push = 12f;

        /// <summary>The push grows over this long after the board comes onto a belt, so that it is felt as a hand in the back and not as a blow (s).</summary>
        public const float EaseIn = 0.25f;

        /// <summary>A board that points this far off the belt's way gets the whole push, and one further off than the second none (degrees).</summary>
        public const float FullWithin = 35f, NoneBeyond = 60f;

        /// <summary>The same on Easy.</summary>
        public const float EasyFullWithin = 50f, EasyNoneBeyond = 75f;

        /// <summary>How fast a board that nobody steers comes round to the belt's way (degrees a second).</summary>
        public const float TurnRate = 45f;

        /// <summary>Steering under this counts as none.</summary>
        public const float SteerDead = 0.05f;

        /// <summary>The speed a belt brings a rider to who can reach topKmh (km/h): 90, and less with a load behind.</summary>
        public static float TargetKmh(float topKmh)
        {
            if (!(topKmh > 0f)) return 0f;
            return SpeedShare * Math.Min(Constants.Speed.TuckMax, topKmh);
        }

        /// <summary>The share of the push (0 to 1) for a board that points headingOff degrees off the belt's way, to either side.</summary>
        public static float Share(float headingOff, bool easy = false)
        {
            float off = Math.Abs(headingOff), full = easy ? EasyFullWithin : FullWithin, none = easy ? EasyNoneBeyond : NoneBeyond;
            if (off <= full) return 1f;
            return off < none ? (none - off) / (none - full) : 0f;
        }

        /// <summary>
        /// The speed (m/s) after dt seconds on a belt. before: the speed the frame began with; after: what the slope and the
        /// board made of it; share: Share; onFor: the seconds since the board came onto the belt. Never less than after.
        /// </summary>
        public static float Speed(float before, float after, float topKmh, float share, float onFor, float dt)
        {
            if (!(share > 0f) || !(dt > 0f)) return after;
            float target = TargetKmh(topKmh) / 3.6f;
            if (!(after < target)) return after;
            float ease = onFor < EaseIn ? Math.Max(0f, onFor) / EaseIn : 1f;
            return Math.Max(after, Math.Min(target, before + Push * Math.Min(1f, share) * ease * dt));
        }

        /// <summary>The degrees a board turns this frame toward the belt's way: 0 when it is steered or on a deep edge. heading, axis: degrees, + to the right.</summary>
        public static float Turn(float heading, float axis, float steer, bool carving, float share, float dt)
        {
            if (carving || !(Math.Abs(steer) < SteerDead) || !(share > 0f) || !(dt > 0f)) return 0f;
            float off = axis - heading;
            off -= 360f * (float)Math.Floor((off + 180f) / 360f);
            float most = TurnRate * dt;
            return Math.Max(-most, Math.Min(most, off));
        }
    }
}
