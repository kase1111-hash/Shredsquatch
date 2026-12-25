using System;
using Shredsquatch.Art;

namespace Shredsquatch.Player
{
    /// <summary>
    /// The hand that holds a tall hat on: up to the brim when the wind gets strong, down again when it has
    /// dropped well below that, so that a speed about the limit does not have the arm going up and down.
    /// </summary>
    public struct HatHold
    {
        /// <summary>He takes hold at this speed, and lets go under the other (km/h).</summary>
        public const float HoldKmh = 75f, LetGoKmh = 65f;

        private const float UpSeconds = 0.32f, DownSeconds = 0.45f;

        // The hand goes round the face on its way, not through it (metres, at half way)
        private const float Swerve = 0.1f;

        private float _way;     // 0 to 1, evenly in time

        /// <summary>Whether the hand is at the hat, or on its way there.</summary>
        public bool Holding { get; private set; }

        /// <summary>0 the arm does what it was doing, 1 the hand is on the brim; slow at both ends.</summary>
        public float Weight => _way * _way * (3f - 2f * _way);

        /// <summary>One frame. free is false while the hand is wanted elsewhere, or he has let go of everything.</summary>
        public void Step(bool free, float kmh, float dt)
        {
            Holding = free && kmh > (Holding ? LetGoKmh : HoldKmh);
            if (!(dt > 0f)) return;
            _way = Math.Clamp(_way + (Holding ? dt / UpSeconds : -dt / DownSeconds), 0f, 1f);
        }

        /// <summary>The arm does what it was doing, at once: a wipeout, a new run.</summary>
        public void Reset()
        {
            _way = 0f;
            Holding = false;
        }

        /// <summary>
        /// Where the left hand takes the brim, in the head's space: at his left as the shoulders have it,
        /// whichever way the head is turned from them (degrees, + to the right), as far as the arm goes round.
        /// </summary>
        public static Vec3 Grip(float headYaw)
        {
            float azimuth = Math.Clamp(-75f - headYaw, -125f, -20f);
            return RiderGearArt.TopHatBrim(azimuth, 0.012f) + new Vec3(0f, -0.02f, 0f);
        }

        /// <summary>
        /// Where the hand is on its way from one place to the other, both in the torso's space.
        /// </summary>
        public Vec3 Between(Vec3 from, Vec3 brim)
        {
            float w = Weight, round = 4f * w * (1f - w) * Swerve;
            return from + (brim - from) * w + new Vec3(-round, 0f, round * 0.5f);
        }
    }
}
