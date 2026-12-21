using System;

namespace Shredsquatch.Tracks
{
    /// <summary>
    /// The snow a board throws up, as plain arithmetic: how many bits a second (by speed, how hard
    /// it carves, how deep a deep carve has it, and braking), which side they fly to (the outside of
    /// the turn), and how many are due in a frame. Nothing is thrown on ice, slowly, or in the air.
    /// CarveSpray flies and draws them.
    /// </summary>
    public static class CarveSprayRules
    {
        /// <summary>Bits alive at most (one quad each, in one mesh).</summary>
        public const int Capacity = 48;

        /// <summary>km/h: nothing below MinKmh; the full rate from FullKmh.</summary>
        public const float MinKmh = 20f;
        public const float FullKmh = 100f;

        /// <summary>Bits a second at full speed: a hard carve (by TrackProfile.CarveFactor), a deep carve (by its depth), a brake.</summary>
        public const float CarveRate = 16f;
        public const float DeepRate = 44f;
        public const float BrakeRate = 24f;

        /// <summary>Ice amount (or drawn ice) at which the board throws nothing.</summary>
        public const float IceCutoff = 0.5f;

        /// <summary>The most bits thrown in one frame (a long frame does not throw a clump).</summary>
        public const int MaxPerFrame = 4;

        /// <summary>Seconds a bit lives, metres across, and how it flies (m/s; drag per second).</summary>
        public const float LifeMin = 0.35f;
        public const float LifeMax = 0.6f;
        public const float SizeMin = 0.06f;
        public const float SizeMax = 0.12f;
        public const float OutSpeed = 3f;
        public const float UpSpeed = 2.2f;
        public const float Carry = 0.35f;
        public const float Drag = 1.2f;
        public const float Gravity = 9.8f;

        /// <summary>
        /// Bits a second for a board at speedKmh leaning leanDeg (+ = carving right), a deep carve's
        /// share deep (0..1, SnowboardPhysics.CarveDepth; ignored while braking), braking or not, on
        /// ice of iceAmount (0..1). At most (CarveRate + DeepRate) a second, so Capacity holds every
        /// bit alive at LifeMax.
        /// </summary>
        public static float Rate(float speedKmh, float leanDeg, float deep, bool braking, float iceAmount)
        {
            if (!(iceAmount < IceCutoff) || !(speedKmh >= MinKmh)) return 0f;
            float speed = Clamp01((speedKmh - MinKmh) / (FullKmh - MinKmh));
            // Braking is a skid, never a deep carve (braking lets a deep carve go)
            float rate = CarveRate * TrackProfile.CarveFactor(leanDeg) + (braking ? BrakeRate : DeepRate * Clamp01(deep));
            return rate * speed;
        }

        /// <summary>Which way the bits fly, across the way of travel: -1 left (a right turn), +1 right (a left turn), 0 straight.</summary>
        public static float Side(float leanDeg)
        {
            if (leanDeg > 0f) return -1f;
            return leanDeg < 0f ? 1f : 0f;
        }

        /// <summary>
        /// Whole bits due this frame at rate per second, carrying the fraction over in due; never more
        /// than MaxPerFrame (the rest is dropped, not saved up). A rate of 0 empties due.
        /// </summary>
        public static int Due(ref float due, float rate, float dt)
        {
            if (!(rate > 0f) || !(dt > 0f))
            {
                due = 0f;
                return 0;
            }
            due += rate * dt;
            int count = (int)due;
            due -= count;
            return count > MaxPerFrame ? MaxPerFrame : count;
        }

        private static float Clamp01(float value)
        {
            if (!(value > 0f)) return 0f;
            return value > 1f ? 1f : value;
        }
    }
}
