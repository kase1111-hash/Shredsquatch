using System;

namespace Shredsquatch.Art
{
    /// <summary>
    /// What the snow gauntlet on the ice river is built of, with the light show's paints and bulbs (LightShowPalette), so that all of
    /// it is one material and shines in the dark hour it lies in: the two gates, the teams' forts of snow blocks, what is
    /// left of one that was ridden down, the lanterns and flags along the lane, and the snowballs. Red is the left side as one rides down, blue
    /// the right. Every piece stands with its middle on the ice and is leaned with the hill (fall, metres a metre down +Z), uprights
    /// staying upright, so nothing of it is ever turned. No engine.
    /// </summary>
    public static class YukigassenArt
    {
        /// <summary>The gates' towers stand this far either side of the middle; the cloth between them hangs this high (m).</summary>
        public const float TowerOut = 9.2f, ClothFrom = 5.3f, ClothTo = 7.3f;

        /// <summary>One piece of the lane's edges is so long (m).</summary>
        public const float LanePiece = 32f;

        /// <summary>How large one of their snowballs is (m): half as large again as the rider's, to be seen coming.</summary>
        public const float BallRadius = 0.18f;

        /// <summary>How far a snowball's tail reaches behind it (m), at its own size.</summary>
        public const float TailLength = 1.5f;

        // As the layout has the walls: half their width, and their height (m)
        private const float WallHalf = 1.75f, WallHigh = 0.92f;

        private static readonly ShowLight[] Reds = { ShowLight.Red, ShowLight.Warm }, Blues = { ShowLight.Blue, ShowLight.Ice }, Both = { ShowLight.Red, ShowLight.Warm, ShowLight.Blue, ShowLight.Ice };

        private static ShowPaint Cloth(int side) => side < 0 ? ShowPaint.Red : ShowPaint.Blue;
        private static ShowPaint DarkCloth(int side) => side < 0 ? ShowPaint.DarkRed : ShowPaint.DarkBlue;
        private static ShowLight Glow(int side) => side < 0 ? ShowLight.Red : ShowLight.Blue;
        private static ShowLight[] Bulbs(int side) => side < 0 ? Reds : Blues;

        // Snow blocks are never two alike: most of them white, some in their own shade, a few of clear ice
        private static ShowPaint Snow(ref ArtRandom random)
        {
            float roll = random.Range(0f, 1f);
            return roll < 0.58f ? ShowPaint.Snow : roll < 0.9f ? ShowPaint.SnowShade : ShowPaint.Frost;
        }

        // One cut block, a little out of true, its upper edges worn
        private static void Block(LightShowKit k, ref ArtRandom random, float x, float y, float z, float w, float h, float d, float turn)
        {
            k.Paint(Snow(ref random));
            k.B.Push().Translate(x, y, z).RotateY(turn + random.Range(-3f, 3f)).TaperedBox(w, d, h, w * 0.9f, d * 0.86f);
            k.B.Pop();
        }

        // A cloth that flies from a pole at the origin, out along +x, its tail split
        private static void Flag(LightShowKit k, int side, float high, float w, float h)
        {
            const int folds = 4;
            float Wave(float t) => 0.16f * t * MathF.Sin(t * 5.2f);
            for (int i = 0; i < folds; i++)
            {
                float a = i / (float)folds, b = (i + 1f) / folds, za = Wave(a), zb = Wave(b);
                float ha = h * (1f - 0.18f * a), hb = h * (1f - 0.18f * b), drop = -0.10f * h;
                k.Paint(i == 1 ? ShowPaint.White : i % 2 == 0 ? Cloth(side) : DarkCloth(side));
                var ta = new Vec3(a * w, high + drop * a, za);
                var tb = new Vec3(b * w, high + drop * b, zb);
                Vec3 ba = ta - new Vec3(0f, ha, 0f), bb = tb - new Vec3(0f, hb, 0f);
                for (int face = -1; face <= 1; face += 2)
                {
                    var toward = new Vec3(0f, 0f, face);
                    if (i < folds - 1)
                    {
                        k.B.Triangle(ta, tb, bb, toward);
                        k.B.Triangle(ta, bb, ba, toward);
                        continue;
                    }
                    Vec3 notch = (ta + ba) * 0.5f + new Vec3((b - a) * w * 0.35f, 0f, 0f);
                    k.B.Triangle(ta, tb, notch, toward);
                    k.B.Triangle(ba, bb, notch, toward);
                    k.B.Triangle(ta, notch, ba, toward);
                }
            }
        }

        private static void Pole(LightShowKit k, float height, float r, ShowLight light)
        {
            k.Limb(ShowPaint.Plank, new Vec3(0f, -0.3f, 0f), new Vec3(0f, height, 0f), r, r * 0.8f, 6);
            k.Shine(light, LightShowPalette.Breathe);
            k.B.Push().Translate(0f, height + r * 1.6f, 0f).Ball(r * 2.4f, k.Light ? 0 : 1);
            k.B.Pop();
            k.Lamp(new Vec3(0f, height + r * 1.6f, 0f), 0.9f, light, LightShowPalette.Breathe);
        }

        // Snowballs piled up in layers of three, two and one along a side
        private static void Pile(LightShowKit k, ref ArtRandom random, float x, float z, int side, float r, bool lit)
        {
            for (int layer = 0; layer < side; layer++)
            {
                int n = side - layer;
                for (int i = 0; i < n; i++)
                {
                    for (int j = 0; j < n; j++)
                    {
                        float px = x + (i - (n - 1) * 0.5f) * r * 2f, pz = z + (j - (n - 1) * 0.5f) * r * 2f;
                        k.Paint(random.Range(0f, 1f) < 0.7f ? ShowPaint.Snow : ShowPaint.SnowShade);
                        k.B.Push().Translate(px, r * (0.9f + layer * 1.45f), pz).Ball(r, lit && !k.Light ? 1 : 0, 0.04f, i * 7 + j * 3 + layer);
                        k.B.Pop();
                    }
                }
            }
        }

        // A snow lantern: a ring of snowballs, a smaller one on it, a ball on top, and a light inside
        private static void SnowLantern(LightShowKit k, float x, float z, ShowLight light, float size, int turn)
        {
            float r = 0.13f * size;
            k.B.Push().Translate(x, 0f, z);
            for (int layer = 0; layer < 2; layer++)
            {
                int n = layer == 0 ? 5 : 3;
                float ring = (layer == 0 ? 0.24f : 0.13f) * size;
                for (int i = 0; i < n; i++)
                {
                    float a = (i + layer * 0.5f) * 2f * MathF.PI / n;
                    k.Paint(i % 2 == 0 ? ShowPaint.Snow : ShowPaint.SnowShade);
                    k.B.Push().Translate(ring * MathF.Cos(a), r * (0.7f + layer * 1.6f), ring * MathF.Sin(a)).Ball(r, 0);
                    k.B.Pop();
                }
            }
            k.Shine(light, turn);
            k.B.Push().Translate(0f, r * 1.7f, 0f).Ball(r * 1.35f, 0);
            k.B.Pop();
            k.Paint(ShowPaint.Snow);
            k.B.Push().Translate(0f, r * 3.7f, 0f).Ball(r, 0);
            k.B.Pop();
            k.Lamp(new Vec3(0f, r * 1.9f, 0f), 0.75f * size, light, turn);
            k.Pool(0f, 0f, 1.5f * size, light, turn);
            k.B.Pop();
        }

        #region Forts

        /// <summary>
        /// A fort of one of three shapes for a side (-1 red, +1 blue), its wall's middle at the origin, turned by yaw (radians) toward the lane:
        /// 0 with a heap of snowballs at hand, 1 with a corner tower, 2 with a snowman who keeps them company.
        /// </summary>
        public static LightShowModel Fort(int shape, int side, float yaw, float fall, bool light)
        {
            var k = new LightShowKit("Fort", light);
            var random = new ArtRandom(900 + shape * 17 + side);
            ModelBuilder b = k.B;

            // The wall: courses of blocks in a shallow bow, its ends drawn back round those behind it, the top one with gaps to throw through
            const int courses = 3;
            float high = WallHigh / courses;
            for (int row = 0; row < courses; row++)
            {
                int n = 7 - row % 2;
                float w = 2f * WallHalf / 7f;
                for (int i = 0; i < n; i++)
                {
                    if (row == courses - 1 && (i == 1 || i == 4)) continue;
                    float x = (i - (n - 1) * 0.5f) * w, bow = x / WallHalf;
                    // A foot that goes into the ice: the wall stands on a slope
                    float foot = row == 0 ? 0.45f : 0f;
                    Block(k, ref random, x, row * high - foot, 0.55f * bow * bow, w * 1.02f, high * 1.02f + foot, 0.44f - 0.05f * row, bow * -28f);
                }
            }
            // Snow swept up against its foot
            k.Blob(ShowPaint.Snow, -0.7f, -0.08f, -0.26f, 1.05f, 0.26f, 0.34f, 1, 0.08f, 3);
            k.Blob(ShowPaint.SnowShade, 0.85f, -0.08f, -0.18f, 0.9f, 0.22f, 0.32f, 1, 0.08f, 5);
            // Their colours along the top: a board stuck in the snow with their stripe
            for (int i = -1; i <= 1; i += 2)
            {
                k.Paint(Cloth(side));
                b.Push().Translate(i * 0.92f, 0.50f, -0.10f).RotateY(i * -14f).RotateX(-3f).Box(0.62f, 0.34f, 0.05f);
                b.Pop();
                k.Paint(ShowPaint.White);
                b.Push().Translate(i * 0.92f, 0.50f, -0.132f).RotateY(i * -14f).RotateX(-3f).RotateZ(24f).Box(0.10f, 0.32f, 0.02f);
                b.Pop();
            }

            // The flag, on the side away from the lane, and the lamp that lights them from below
            float away = side * 1.95f;
            b.Push().Translate(away, 0f, 0.75f);
            Pole(k, 3.1f, 0.05f, Glow(side));
            b.Push().RotateY(side < 0 ? 180f + 22f : -22f);
            Flag(k, side, 3.0f, 1.35f, 0.85f);
            b.Pop();
            b.Pop();
            SnowLantern(k, -side * 1.95f, 0.35f, side < 0 ? ShowLight.Orange : ShowLight.Ice, 1.15f, LightShowPalette.Breathe);
            k.Pool(0f, 1.0f, 3.4f, Glow(side), LightShowPalette.Breathe);

            switch (shape)
            {
                case 0:
                    Pile(k, ref random, side * 1.05f, 1.35f, 3, 0.13f, true);
                    Pile(k, ref random, side * -1.2f, 1.0f, 2, 0.13f, false);
                    break;
                case 1:
                    // A round tower at the end away from the lane, with its own string of bulbs
                    for (int row = 0; row < 5; row++)
                    {
                        for (int i = 0; i < 6; i++)
                        {
                            if (row == 4 && i % 2 == 0) continue;
                            float a = (i + row * 0.5f) * MathF.PI / 3f, foot = row == 0 ? 0.6f : 0f;
                            Block(k, ref random, side * 1.55f + 0.52f * MathF.Cos(a), row * 0.31f - foot, -0.15f + 0.52f * MathF.Sin(a), 0.56f, 0.32f + foot, 0.34f, 90f - a * 180f / MathF.PI);
                        }
                    }
                    b.Push().Translate(side * 1.55f, 1.12f, -0.15f);
                    k.WrapTube(new Vec3(0f, 0.12f, 0f), new Vec3(0f, -0.02f, 0f), 0.74f, 0.74f, 1f, 10, 0.05f, Bulbs(side), 5);
                    b.Pop();
                    Pile(k, ref random, side * -0.9f, 1.15f, 2, 0.13f, true);
                    break;
                default:
                    Snowman(k, side, side * 1.45f, 1.15f);
                    Pile(k, ref random, side * -1.15f, 1.05f, 2, 0.13f, true);
                    break;
            }
            return Lay(k.Finish(), yaw, fall);
        }

        // One of the team: a scarf in their colour, a bucket on the head, and a snowball held up high
        private static void Snowman(LightShowKit k, int side, float x, float z)
        {
            ModelBuilder b = k.B;
            b.Push().Translate(x, 0f, z).RotateY(180f + side * 18f);
            k.Blob(ShowPaint.Snow, 0f, 0.36f, 0f, 0.48f, 0.44f, 0.48f, 1, 0.03f, 1);
            k.Blob(ShowPaint.Snow, 0f, 1.0f, 0f, 0.35f, 0.34f, 0.35f, 1, 0.03f, 2);
            k.Blob(ShowPaint.Snow, 0f, 1.5f, 0f, 0.25f, 0.25f, 0.25f, 1, 0.02f, 3);
            k.Paint(Cloth(side));
            b.Tube(new Vec3(0f, 1.24f, 0f), new Vec3(0f, 1.36f, 0f), 0.27f, 0.24f, 8);
            b.Push().Translate(0.14f, 1.12f, 0.26f).RotateZ(-10f).Box(0.13f, 0.34f, 0.06f);
            b.Pop();
            b.Push().Translate(0f, 1.66f, 0f).RotateZ(9f);
            b.Cone(0.24f, 0.17f, 0.28f, 8);
            b.Pop();
            k.Paint(ShowPaint.Black);
            foreach (float eye in new[] { -0.09f, 0.09f }) k.Blob(ShowPaint.Black, eye, 1.55f, 0.22f, 0.035f, 0.04f, 0.03f, 0);
            for (int i = 0; i < 2; i++) k.Blob(ShowPaint.Black, 0f, 0.92f + i * 0.16f, 0.345f, 0.035f, 0.035f, 0.03f, 0);
            k.Limb(ShowPaint.Orange, new Vec3(0f, 1.49f, 0.2f), new Vec3(0f, 1.47f, 0.5f), 0.045f, 0.008f, 5);
            k.Limb(ShowPaint.WoodDark, new Vec3(0.28f, 1.08f, 0f), new Vec3(0.62f, 1.62f, 0.05f), 0.03f, 0.018f, 4);
            k.Limb(ShowPaint.WoodDark, new Vec3(-0.28f, 1.05f, 0f), new Vec3(-0.7f, 0.86f, 0.12f), 0.03f, 0.018f, 4);
            k.Blob(ShowPaint.Snow, 0.65f, 1.74f, 0.05f, 0.13f, 0.13f, 0.13f, 1);
            b.Pop();
        }

        /// <summary>What is left of a fort that somebody rode down: blocks all over the place, and the flag aslant.</summary>
        public static LightShowModel Rubble(int side, float yaw, float fall, bool light)
        {
            var k = new LightShowKit("Rubble", light);
            var random = new ArtRandom(77 + side);
            for (int i = 0; i < 17; i++)
            {
                float x = random.Range(-1.9f, 1.9f), z = random.Range(-0.4f, 1.0f) + (i % 3 == 0 ? random.Range(0.4f, 1.6f) : 0f), h = 0.26f * random.Range(0.6f, 1.1f);
                k.Paint(Snow(ref random));
                k.B.Push().Translate(x, h * 0.32f, z).RotateY(random.Range(0f, 180f)).RotateX(random.Range(-28f, 28f)).RotateZ(random.Range(-24f, 24f))
                    .Box(0.46f * random.Range(0.6f, 1f), h, 0.38f);
                k.B.Pop();
            }
            k.Blob(ShowPaint.Snow, -0.6f, -0.05f, 0.3f, 1.3f, 0.28f, 0.8f, 1, 0.12f, 3);
            k.Blob(ShowPaint.SnowShade, 0.8f, -0.05f, 0.5f, 1.1f, 0.24f, 0.8f, 1, 0.12f, 5);
            k.B.Push().Translate(side * 1.95f, 0f, 0.75f).RotateX(34f).RotateZ(side * -20f);
            Pole(k, 3.1f, 0.05f, Glow(side));
            k.B.Push().RotateY(side < 0 ? 180f + 22f : -22f);
            Flag(k, side, 3.0f, 1.35f, 0.85f);
            k.B.Pop();
            k.B.Pop();
            k.Pool(0f, 1.0f, 3.0f, Glow(side), LightShowPalette.Breathe);
            return Lay(k.Finish(), yaw, fall);
        }

        #endregion

        #region Gates and the lane

        /// <summary>The gate at the start, or the one at the finish: a tower of snow blocks a side, each in its team's colours, and a cloth across with the name on it.</summary>
        public static LightShowModel Gate(bool finish, float fall, bool light)
        {
            var k = new LightShowKit("Gate", light);
            var random = new ArtRandom(finish ? 31 : 13);
            ModelBuilder b = k.B;
            for (int side = -1; side <= 1; side += 2)
            {
                b.Push().Translate(side * TowerOut, 0f, 0f);
                const int rows = 11;
                const float high = 0.6f;
                for (int row = 0; row < rows; row++)
                {
                    float half = 1.35f - 0.045f * row, foot = row == 0 ? 0.8f : 0f;
                    bool top = row == rows - 1;
                    for (int face = 0; face < 4; face++)
                    {
                        for (int i = 0; i < 2; i++)
                        {
                            if (top && i == face % 2) continue;
                            float along = (i - 0.5f + (row % 2 == 0 ? 0.12f : -0.12f)) * half;
                            float a = face * 90f, ra = a * MathF.PI / 180f, cos = MathF.Cos(ra), sin = MathF.Sin(ra), outward = half - 0.24f;
                            Block(k, ref random, along * cos + outward * sin, row * high - foot, -along * sin + outward * cos, half * 1.02f, high * 1.02f + foot, 0.5f, a);
                        }
                    }
                }
                // Inside it is snow, and on top lies the biggest snowball of all
                k.Block(ShowPaint.SnowShade, 0f, 2.9f, 0f, 1.7f, 6.0f, 1.7f);
                k.Blob(ShowPaint.Snow, 0f, 7.05f, 0f, 0.98f, 0.95f, 0.98f, 2, 0.02f, 4);
                b.Push().Translate(0f, 7.05f, 0f);
                k.Wrap(1.0f, 0.97f, 1.0f, 2.5f, 26, 0.07f, Bulbs(side), 4, 0.8f, -0.55f);
                b.Pop();

                // Cloths down the two faces one sees, coming and going, a snowflake of light on each
                for (int face = -1; face <= 1; face += 2)
                {
                    b.Push().Translate(0f, 0f, face * 1.42f);
                    k.Block(Cloth(side), 0f, 3.35f, 0f, 1.55f, 3.6f, 0.06f);
                    k.Block(ShowPaint.White, 0f, 1.62f, 0f, 1.55f, 0.14f, 0.08f);
                    k.Block(ShowPaint.White, 0f, 5.08f, 0f, 1.55f, 0.14f, 0.08f);
                    if (face < 0) k.Snowflake(new Vec3(0f, 3.4f, -0.08f), 0.66f, 0.045f, side < 0 ? ShowLight.Warm : ShowLight.Ice, ShowLight.Ice);
                    b.Pop();
                }
                b.Push().Translate(side * 0.2f, 7.6f, 0.3f);
                Pole(k, 2.6f, 0.06f, Glow(side));
                b.Push().RotateY(side < 0 ? 180f : 0f);
                Flag(k, side, 2.5f, 2.1f, 1.2f);
                b.Pop();
                b.Pop();
                k.Pool(-side * 0.8f, -1.6f, 4.2f, Glow(side), LightShowPalette.Steady);
                b.Pop();
            }

            // The cloth, half red and half blue, hung between two ropes
            const float half2 = TowerOut - 1.3f;
            float mid = (ClothFrom + ClothTo) * 0.5f;
            for (int side = -1; side <= 1; side += 2)
            {
                k.Block(DarkCloth(side), side * half2 * 0.5f, mid, -0.9f, half2, ClothTo - ClothFrom, 0.07f);
                k.Block(Cloth(side), side * half2 * 0.5f, ClothFrom + 0.06f, -0.9f, half2, 0.2f, 0.1f);
                k.Block(Cloth(side), side * half2 * 0.5f, ClothTo - 0.06f, -0.9f, half2, 0.2f, 0.1f);
                // What hangs below it, in both colours by turns, sharp as icicles
                for (int i = 0; i < 6; i++)
                {
                    float x = side * (half2 * (i + 0.5f) / 6f), w = half2 / 12f;
                    k.Paint(i % 2 == 0 ? ShowPaint.White : Cloth(side));
                    for (int face = -1; face <= 1; face += 2)
                    {
                        b.Triangle(new Vec3(x - w, ClothFrom, -0.9f), new Vec3(x + w, ClothFrom, -0.9f), new Vec3(x, ClothFrom - 0.62f, -0.9f), new Vec3(0f, 0f, face));
                    }
                }
            }
            b.Push().Translate(0f, mid, -0.95f);
            k.Letters(finish ? "FINISH" : "SNOW GAUNTLET", finish ? 0.25f : 0.205f, ShowLight.Warm);
            // The other side, for whoever looks back
            b.Push().RotateY(180f).Translate(0f, 0f, -0.1f);
            k.Letters(finish ? "WELL THROWN" : "SNOW GAUNTLET", finish ? 0.22f : 0.205f, ShowLight.Ice, LightShowPalette.Steady, 0);
            b.Pop();
            b.Pop();
            k.Line(new[] { new Vec3(-half2, ClothTo + 0.2f, -0.95f), new Vec3(0f, ClothTo + 0.45f, -0.95f), new Vec3(half2, ClothTo + 0.2f, -0.95f) }, new Vec3(0f, 0.4f, -1f), 0.42f, 0.09f, Both, 0f, 3);
            k.Line(new[] { new Vec3(-half2, ClothFrom + 0.06f, -0.97f), new Vec3(half2, ClothFrom + 0.06f, -0.97f) }, new Vec3(0f, 0f, -1f), 0.5f, 0.06f, Both, 0f, 4);

            // A line in the snow, in blocks of red and blue, and across the finish in squares
            int across = 14;
            for (int i = 0; i < across; i++)
            {
                float w = 13f / across, x = -6.5f + (i + 0.5f) * w;
                for (int row = 0; row < (finish ? 2 : 1); row++)
                {
                    k.Paint(finish ? (i + row) % 2 == 0 ? ShowPaint.Black : ShowPaint.White : x < 0f ? ShowPaint.Red : ShowPaint.Blue);
                    float z0 = row * 0.8f, z1 = z0 + (finish ? 0.8f : 0.45f);
                    Vec3 p0 = new Vec3(x - w * 0.5f, 0.05f, z0), p1 = new Vec3(x + w * 0.5f, 0.05f, z0), p2 = new Vec3(x + w * 0.5f, 0.05f, z1), p3 = new Vec3(x - w * 0.5f, 0.05f, z1);
                    b.Triangle(p0, p1, p2, Vec3.Up);
                    b.Triangle(p0, p2, p3, Vec3.Up);
                }
            }
            return Lay(k.Finish(), 0f, fall);
        }

        /// <summary>LanePiece metres of the lane's two edges, out metres from its middle: a snow lantern every eight, a team flag at each end.</summary>
        public static LightShowModel Lane(float outward, float fall, bool light)
        {
            var k = new LightShowKit("Lane", light);
            for (int side = -1; side <= 1; side += 2)
            {
                for (int i = 0; i < 4; i++)
                {
                    float z = (i + 0.5f) * LanePiece / 4f - LanePiece * 0.5f;
                    if (i % 2 == 0)
                    {
                        SnowLantern(k, side * outward, z, i % 4 == 0 ? Glow(side) : side < 0 ? ShowLight.Orange : ShowLight.Ice, 1f, i);
                        continue;
                    }
                    SnowLantern(k, side * outward, z, Glow(side), 1f, i);
                }
                k.B.Push().Translate(side * (outward + 0.5f), 0f, -LanePiece * 0.5f);
                Pole(k, 2.3f, 0.04f, Glow(side));
                k.B.Push().RotateY(side < 0 ? 180f : 0f);
                Flag(k, side, 2.2f, 0.95f, 0.55f);
                k.B.Pop();
                k.B.Pop();
            }
            return Lay(k.Finish(), 0f, fall);
        }

        #endregion

        #region Snowballs

        /// <summary>One of their snowballs, flying toward +Z: the ball at the origin, and a tail of light behind it in the colour of the side it came from.</summary>
        public static LightShowModel Ball(int side)
        {
            var k = new LightShowKit("Ball", false);
            k.Paint(ShowPaint.Snow);
            k.B.Ball(BallRadius, 1, 0.05f, 2);
            // Wider than the ball where it begins, so that whoever it comes at sees a white dot in a ring of light
            k.Shine(Glow(side), LightShowPalette.Steady);
            k.B.Tube(new Vec3(0f, 0f, -TailLength), new Vec3(0f, 0f, -BallRadius * 0.4f), 0.012f, BallRadius * 1.42f, 8, false, true);
            return k.Finish();
        }

        /// <summary>The shadow under one: a dark round on the snow, a metre across.</summary>
        public static LightShowModel Shadow(float fall)
        {
            var k = new LightShowKit("Shadow", false);
            k.Paint(ShowPaint.DarkBlue);
            const int n = 10;
            for (int i = 0; i < n; i++)
            {
                float a = i * 2f * MathF.PI / n, c = (i + 1) * 2f * MathF.PI / n;
                k.B.Triangle(Vec3.Zero, new Vec3(0.5f * MathF.Cos(a), 0f, 0.5f * MathF.Sin(a)), new Vec3(0.5f * MathF.Cos(c), 0f, 0.5f * MathF.Sin(c)), Vec3.Up);
            }
            return Lay(k.Finish(), 0f, fall);
        }

        /// <summary>
        /// The one somebody holds in a hand before it flies: white, with a band of the side's light round it that is seen from up the hill
        /// when the arm goes back.
        /// </summary>
        public static LightShowModel Held(int side)
        {
            var k = new LightShowKit("Held", false);
            k.Paint(ShowPaint.Snow);
            k.B.Ball(BallRadius * 0.8f, 1, 0.05f, 2);
            k.Shine(Glow(side), LightShowPalette.Steady);
            const float half = BallRadius * 0.22f;
            k.B.Tube(new Vec3(0f, -half, 0f), new Vec3(0f, half, 0f), BallRadius * 0.92f, BallRadius * 0.92f, 8, true, true);
            return k.Finish();
        }

        #endregion

        // Turned, and leaned with the hill: heights follow it, uprights stay upright
        private static LightShowModel Lay(LightShowModel model, float yaw, float fall)
        {
            float cos = MathF.Cos(yaw), sin = MathF.Sin(yaw);
            Vec3 Turn(Vec3 v) => new Vec3(v.X * cos + v.Z * sin, v.Y, v.Z * cos - v.X * sin);
            var min = new Vec3(float.MaxValue, float.MaxValue, float.MaxValue);
            var max = new Vec3(float.MinValue, float.MinValue, float.MinValue);
            for (int i = 0; i < model.Vertices.Length; i++)
            {
                Vec3 v = Turn(model.Vertices[i]), n = Turn(model.Normals[i]);
                v.Y -= fall * v.Z;
                n.Z += fall * n.Y;
                model.Vertices[i] = v;
                model.Normals[i] = n.Normalized();
                min = new Vec3(MathF.Min(min.X, v.X), MathF.Min(min.Y, v.Y), MathF.Min(min.Z, v.Z));
                max = new Vec3(MathF.Max(max.X, v.X), MathF.Max(max.Y, v.Y), MathF.Max(max.Z, v.Z));
            }
            model.Min = min;
            model.Max = max;
            for (int i = 0; i < model.Lamps.Length; i++)
            {
                ShowLamp lamp = model.Lamps[i];
                Vec3 at = Turn(lamp.At);
                at.Y -= fall * at.Z;
                lamp.At = at;
                if (lamp.OnSnow) lamp.SlopeZ = -fall;
                model.Lamps[i] = lamp;
            }
            return model;
        }
    }
}
