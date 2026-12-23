using System;

namespace Shredsquatch.Player
{
    /// <summary>
    /// Easy's rule for what the rider runs into during a trick: a tree, a rock, a wall, traffic or a lift
    /// chair met in the air (or on a rail or a box), or within a moment of landing, is a graze and never a
    /// wipeout. Riding into one over the snow still is. CrashHandler keeps one and asks it at every hit;
    /// the Sasquatch, a crevasse and being buried end a run their own way and never ask. Engine-free.
    /// </summary>
    public sealed class AirMercy
    {
        /// <summary>Seconds after a landing in which a hit is still a graze.</summary>
        public const float LandingSeconds = 0.5f;
        /// <summary>A touch that goes on is one hit: the next within this many seconds of a grazed one is a graze too.</summary>
        public const float TouchSeconds = 0.15f;
        /// <summary>m/s sideways a rider in the air is moved past what they hit, or a square hit would hang them on it.</summary>
        public const float PastSpeed = 4f;

        private float _airAt = float.NegativeInfinity;
        private float _touchAt = float.NegativeInfinity;

        /// <summary>Told every frame the rider is in a trick: in the air for tricks, or on a rail or a box.</summary>
        public void InTrick(float now) => _airAt = now;

        /// <summary>A hit at time now: whether it is only a graze. tricksCannotWreck: Difficulties.TricksCannotWreck.</summary>
        public bool Grazes(bool tricksCannotWreck, bool inTrick, float now)
        {
            if (!tricksCannotWreck) return false;
            if (!inTrick && !Within(_airAt, LandingSeconds, now) && !Within(_touchAt, TouchSeconds, now)) return false;
            _touchAt = now;
            return true;
        }

        /// <summary>A new run, or put down elsewhere: whatever air there was is forgotten.</summary>
        public void Clear()
        {
            _airAt = float.NegativeInfinity;
            _touchAt = float.NegativeInfinity;
        }

        /// <summary>
        /// The flat velocity of a rider in the air against something: as it was, but moving past it sideways
        /// at PastSpeed or more, on the side it already goes to (+x when it goes to neither). awayX, awayZ:
        /// from the thing to the rider, any length. Unchanged when the rider is not moving into it.
        /// </summary>
        public static void Past(ref float vx, ref float vz, float awayX, float awayZ)
        {
            float length = (float)Math.Sqrt(awayX * awayX + awayZ * awayZ);
            if (!(length > 1e-4f)) return;
            float ax = awayX / length, az = awayZ / length;
            if (vx * ax + vz * az >= 0f) return;

            // One way along its side, then the one the rider already goes to
            float tx = az, tz = -ax;
            float along = vx * tx + vz * tz;
            if (Math.Abs(along) < 1e-3f ? tx < 0f : along < 0f)
            {
                tx = -tx;
                tz = -tz;
                along = -along;
            }
            float more = PastSpeed - along;
            if (!(more > 0f)) return;
            vx += tx * more;
            vz += tz * more;
        }

        private static bool Within(float then, float seconds, float now) => now >= then && now - then <= seconds;
    }
}
