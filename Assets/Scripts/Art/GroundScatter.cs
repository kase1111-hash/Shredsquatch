using System;

namespace Shredsquatch.Art
{
    /// <summary>
    /// Small things on the snow: wind-shaped drifts, tufts of dry grass, pebbles and bare twigs.
    /// None of them is an obstacle. They are there because an empty white slope gives the eye
    /// nothing to measure speed or distance against.
    ///
    /// One model per terrain chunk, in the chunk's own space, with everything of one colour in
    /// one part: a handful of meshes however many things there are. Where they go depends only
    /// on the seed and the chunk, so the same chunk always gets the same ground.
    /// </summary>
    public static class GroundScatter
    {
        /// <summary>The ground is divided into squares this size (m) and each holds at most one thing.</summary>
        public const float CellSize = 12.8f;

        /// <summary>Part names, which are also what tells the renderer which is the snow.</summary>
        public const string SnowPart = "Drifts";
        public const string GrassPart = "Grass";
        public const string StonePart = "Pebbles";
        public const string TwigPart = "Twigs";

        /// <summary>Nothing stands taller than this above the snow (m): it is ground cover, not cover.</summary>
        public const float MaxHeight = 1.1f;

        private const float Filled = 0.85f;     // share of the squares that hold something

        private static readonly ArtColor SnowColor = new ArtColor(0.95f, 0.97f, 1.00f);
        private static readonly ArtColor GrassColor = new ArtColor(0.66f, 0.50f, 0.26f);     // dry, warm straw
        private static readonly ArtColor StoneColor = new ArtColor(0.40f, 0.42f, 0.46f);
        private static readonly ArtColor TwigColor = new ArtColor(0.36f, 0.22f, 0.14f);      // red-brown bark

        /// <summary>
        /// Build a chunk's ground cover. x and z run from -chunkSize / 2 to +chunkSize / 2;
        /// height gives the snow's height at a point, and blocked (optional) says where nothing
        /// may be put (park features, landings). The caller releases the model once it is a mesh.
        /// </summary>
        public static ArtModel Build(int seed, int chunkX, int chunkZ, float chunkSize,
            Func<float, float, float> height, Func<float, float, bool> blocked = null)
        {
            var b = new ModelBuilder("Ground_" + chunkX + "_" + chunkZ, true);
            if (height == null || !(chunkSize > 0f)) return b.Build();

            var random = new ArtRandom(unchecked(seed * 73856093 ^ chunkX * 19349663 ^ chunkZ * 83492791));
            int cells = Math.Max(1, (int)MathF.Round(chunkSize / CellSize));
            float cell = chunkSize / cells;
            float half = chunkSize * 0.5f;

            for (int cz = 0; cz < cells; cz++)
            {
                for (int cx = 0; cx < cells; cx++)
                {
                    // Every square draws the same numbers whether or not it is used, so one
                    // blocked square does not reshuffle the rest of the chunk
                    float fill = random.Next();
                    float x = -half + (cx + random.Range(0.1f, 0.9f)) * cell;
                    float z = -half + (cz + random.Range(0.1f, 0.9f)) * cell;
                    float pick = random.Next();
                    int itemSeed = random.Range(1, 1 << 20);

                    if (fill > Filled) continue;
                    if (blocked != null && blocked(x, z)) continue;

                    float y = height(x, z);
                    if (float.IsNaN(y) || float.IsInfinity(y)) continue;

                    var item = new ArtRandom(itemSeed);
                    if (pick < 0.50f) Drift(b, ref item, x, z, height);
                    else if (pick < 0.78f) Tuft(b, ref item, x, y, z);
                    else if (pick < 0.90f) Pebbles(b, ref item, x, y, z);
                    else Twigs(b, ref item, x, y, z);
                }
            }

            return b.Build();
        }

        /// <summary>
        /// A low mound drawn out along the fall line by the wind. Its rim follows the snow under
        /// it, a little below the surface, so it neither floats nor shows an edge.
        /// </summary>
        private static void Drift(ModelBuilder b, ref ArtRandom random, float x, float z, Func<float, float, float> height)
        {
            const int Sides = 7;

            b.Paint(SnowPart, SnowColor, 0.3f);

            float length = random.Range(1.3f, 3.4f);
            float width = length * random.Range(0.35f, 0.6f);
            float rise = random.Range(0.14f, 0.34f);
            float yaw = random.Range(-35f, 35f) * (MathF.PI / 180f);
            float cos = MathF.Cos(yaw), sin = MathF.Sin(yaw);

            // The crest sits toward the windward end, as a drift's does
            float crestAlong = random.Range(-0.25f, 0.05f) * length;
            var crest = Place(crestAlong * sin, crestAlong * cos, x, z, height, rise);

            var shoulder = new Vec3[Sides];
            var rim = new Vec3[Sides];
            for (int i = 0; i < Sides; i++)
            {
                float a = (i + random.Range(-0.2f, 0.2f)) * 2f * MathF.PI / Sides;
                float reach = random.Range(0.85f, 1.15f);
                float along = MathF.Cos(a) * length * 0.5f * reach;
                float across = MathF.Sin(a) * width * 0.5f * reach;

                float rx = across * cos + along * sin;
                float rz = -across * sin + along * cos;
                rim[i] = Place(rx, rz, x, z, height, -0.06f);

                // Halfway in, most of the way up
                float sx = rx * 0.5f + crestAlong * sin * 0.5f;
                float sz = rz * 0.5f + crestAlong * cos * 0.5f;
                shoulder[i] = Place(sx, sz, x, z, height, rise * random.Range(0.6f, 0.8f));
            }

            for (int i = 0; i < Sides; i++)
            {
                int j = (i + 1) % Sides;
                b.Triangle(crest, shoulder[i], shoulder[j], Vec3.Up);
                b.Triangle(shoulder[i], rim[i], rim[j], Vec3.Up);
                b.Triangle(shoulder[i], rim[j], shoulder[j], Vec3.Up);
            }
        }

        private static Vec3 Place(float dx, float dz, float x, float z, Func<float, float, float> height, float above)
        {
            float px = x + dx, pz = z + dz;
            float y = height(px, pz);
            if (float.IsNaN(y) || float.IsInfinity(y)) y = height(x, z);
            return new Vec3(px, y + above, pz);
        }

        /// <summary>
        /// A clump of last year's grass standing out of the snow: six to ten blades up to 85 cm,
        /// big enough to show its straw colour from the run.
        /// </summary>
        private static void Tuft(ModelBuilder b, ref ArtRandom random, float x, float y, float z)
        {
            b.Paint(GrassPart, GrassColor, 0.05f);

            int blades = random.Range(6, 11);
            for (int i = 0; i < blades; i++)
            {
                float a = random.Range(0f, 2f * MathF.PI);
                float spread = random.Range(0.02f, 0.14f);
                float tall = random.Range(0.40f, 0.85f);
                float lean = random.Range(0.06f, 0.30f);

                var foot = new Vec3(x + MathF.Cos(a) * spread, y - 0.05f, z + MathF.Sin(a) * spread);
                var tip = new Vec3(foot.X + MathF.Cos(a) * lean, y + tall, foot.Z + MathF.Sin(a) * lean);
                b.Tube(foot, tip, random.Range(0.03f, 0.045f), 0f, 3, false, false);
            }
        }

        /// <summary>One to three stones the snow has not covered.</summary>
        private static void Pebbles(ModelBuilder b, ref ArtRandom random, float x, float y, float z)
        {
            b.Paint(StonePart, StoneColor, 0.15f);

            int stones = random.Range(1, 4);
            for (int i = 0; i < stones; i++)
            {
                float radius = random.Range(0.09f, 0.24f);
                float a = random.Range(0f, 2f * MathF.PI);
                float out_ = i == 0 ? 0f : random.Range(0.25f, 0.6f);

                b.Push()
                    .Translate(x + MathF.Cos(a) * out_, y + radius * 0.15f, z + MathF.Sin(a) * out_)
                    .RotateY(random.Range(0f, 360f))
                    .Scale(1f, random.Range(0.55f, 0.8f), random.Range(0.75f, 1.2f))
                    .Ball(radius, 0, 0.22f, random.Range(1, 9999))
                    .Pop();
            }
        }

        /// <summary>A bare seedling or the top of a buried bush: a few forked twigs.</summary>
        private static void Twigs(ModelBuilder b, ref ArtRandom random, float x, float y, float z)
        {
            b.Paint(TwigPart, TwigColor, 0.05f);

            int stems = random.Range(3, 6);
            for (int i = 0; i < stems; i++)
            {
                float a = (i + random.Range(-0.3f, 0.3f)) * 2f * MathF.PI / stems;
                float tall = random.Range(0.45f, 0.95f);
                float lean = random.Range(0.12f, 0.42f);

                var foot = new Vec3(x, y - 0.05f, z);
                var tip = new Vec3(x + MathF.Cos(a) * lean, y + tall, z + MathF.Sin(a) * lean);
                b.Tube(foot, tip, 0.022f, 0.007f, 3, false, true);

                // A fork partway up, turned a little further out
                float at = random.Range(0.45f, 0.7f);
                Vec3 from = Vec3.Lerp(foot, tip, at);
                float turn = a + random.Range(0.6f, 1.3f) * (random.Next() < 0.5f ? -1f : 1f);
                float reach = random.Range(0.14f, 0.3f);
                var end = new Vec3(from.X + MathF.Cos(turn) * reach, Math.Min(y + MaxHeight - 0.05f, from.Y + reach * 0.9f), from.Z + MathF.Sin(turn) * reach);
                b.Tube(from, end, 0.012f, 0f, 3, false, false);
            }
        }
    }
}
