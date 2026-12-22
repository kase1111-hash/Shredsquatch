using System;
using Shredsquatch.Art;

namespace Shredsquatch.Player
{
    /// <summary>
    /// How a pom-pom and a pair of braids are drawn for a given swing: the angles and offsets in the
    /// head's own directions (+X right, +Y up, +Z forward), in Unity's degrees about X and Z.
    /// </summary>
    public static class HatSwing
    {
        /// <summary>From the pom-pom's middle down to where it is sewn on, about: it leans over that point.</summary>
        public const float PomStalk = 0.07f;

        /// <summary>The furthest the braids stream back, hang forward and swing to a side, in degrees.</summary>
        public const float TiesBack = 55f, TiesForward = 25f, TiesAside = 16f;

        private const float LeanPerMetre = 750f;
        private const float StretchPerMetre = 4.5f;

        // Of a swing straight down only this much is seen, as the crown is in the way, and up this much
        private const float Sink = 0.35f, Lift = 0.45f;

        // At this many metres a second the air pushes a braid as hard as its weight pulls it
        private const float WindSpeed = 26f;

        /// <summary>
        /// The pom-pom swung by so many metres: how far it moves from its rest, how it leans (degrees about
        /// X and Z), and how much taller than round it is drawn (1 = round; its width makes up for it).
        /// </summary>
        public static void Pom(Vec3 swing, out Vec3 move, out float pitch, out float roll, out float tall)
        {
            // It leans over the stalk rather than sliding off the hat
            float aside = swing.X * swing.X + swing.Z * swing.Z;
            float dip = aside / (2f * PomStalk);
            move = new Vec3(swing.X, swing.Y * (swing.Y < 0f ? Sink : Lift) - dip, swing.Z);
            pitch = swing.Z * LeanPerMetre;
            roll = -swing.X * LeanPerMetre;
            tall = Math.Clamp(1f + swing.Y * StretchPerMetre, 0.78f, 1.22f);
        }

        /// <summary>
        /// Which way a braid hangs in the world: straight down, and away from the way it is moving.
        /// </summary>
        public static Vec3 Hang(Vec3 speed)
        {
            float fast = speed.Length;
            float push = MathF.Min(fast / WindSpeed, 1f);
            Vec3 down = new Vec3(0f, -1f, 0f);
            return fast < 1e-4f ? down : down - speed * (push / fast);
        }

        /// <summary>How the braids are turned (degrees about X and Z) to hang along a direction of the head's space.</summary>
        public static void Ties(Vec3 along, out float pitch, out float roll)
        {
            const float Degrees = 180f / MathF.PI;
            float down = MathF.Max(-along.Y, 0.25f);    // upside down they still hang over the face, not through it
            pitch = Math.Clamp(MathF.Atan2(-along.Z, down) * Degrees, -TiesForward, TiesBack);
            roll = Math.Clamp(MathF.Atan2(along.X, down) * Degrees, -TiesAside, TiesAside);
        }
    }
}
