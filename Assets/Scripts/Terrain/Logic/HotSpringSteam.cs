using System;
using Shredsquatch.Art;
using Shredsquatch.Rendering;

namespace Shredsquatch.Terrain
{
    /// <summary>
    /// The steam over a hot spring: broad pale puffs that lift off the water all over the pool, spread and thin out at about a
    /// storey's height. It is what a rider sees of a spring over the snow before the water itself. As the smoke of ChimneySmokeRules, which
    /// says how near it is drawn, where each puff is follows from the time alone. Engine-free.
    /// </summary>
    public static class HotSpringSteam
    {
        /// <summary>The puffs over one spring.</summary>
        public const int Puffs = 9;

        public const int Vertices = ChimneySmokeRules.Most * Puffs * 4, Indices = ChimneySmokeRules.Most * Puffs * 6;

        /// <summary>How high it goes (m) and how long a puff takes to get there (s).</summary>
        public const float Height = 4f, Seconds = 6.5f;

        /// <summary>How thick a puff is at its thickest, 0 to 1: the way through has to be seen past it.</summary>
        public const float Strength = 0.3f;

        private static readonly ArtColor Pale = SoftMesh.Linear(0.86f, 0.95f, 0.97f);

        /// <summary>
        /// Writes one spring's steam: the snow in its middle at middle, time seconds into the run, id its own number, in wind windX (m/s, + to the
        /// right), lit by light (0 to 1 of full day; the water's own light is always under it), share 0 to 1 of it.
        /// </summary>
        public static void Draw(SoftMesh mesh, in SoftEye eye, Vec3 middle, float time, int id, float windX, float light, float share)
        {
            if (mesh == null || share <= 0f) return;

            float drift = MathF.Max(-3f, MathF.Min(3f, windX)) * 0.4f;
            ArtColor colour = Pale.Scaled(0.45f + 0.55f * MathF.Max(0f, MathF.Min(1f, light)));
            const float every = Seconds / Puffs;
            float at = time + (id & 63) * 0.41f, since = at % every;
            int newest = (int)MathF.Floor(at / every);
            for (int i = Puffs - 1; i >= 0; i--)
            {
                int number = newest - i;
                float old = since + i * every, t = old / Seconds;
                // Each off another part of the water, the steps in turn
                float across = Part(number * 7 + id) * 3.6f, down = Part(number * 11 + id * 3 + 5) * 4.6f;
                var spot = new Vec3(middle.X + across * (1f - 0.25f * t) + drift * old * t,
                    middle.Y - down * (float)CourseMap.ResortGrade + 0.7f + Height * MathF.Pow(t, 0.9f), middle.Z + down);
                float alpha = Strength * share * MathF.Min(1f, t * 5f) * (1f - t);
                ChimneySmokeRules.Puff(mesh, in eye, spot, 0.9f + 1.3f * t, number * 1.7f % 6.2832f, (SoftCell)(number & 3), colour, alpha);
            }
        }

        // -1 to 1, evenly spread over a few numbers in a row
        private static float Part(int number)
        {
            float t = (number & 1023) * 0.618034f;
            return (t - MathF.Floor(t)) * 2f - 1f;
        }
    }
}
