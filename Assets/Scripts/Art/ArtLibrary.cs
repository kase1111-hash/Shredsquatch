using System;

namespace Shredsquatch.Art
{
    /// <summary>What a model is of. The order is serialized on prefabs (ModelArt): add new kinds at the end.</summary>
    public enum ArtKind
    {
        Pine,
        Birch,
        DeadTree,
        FallenLog,
        Rock,
        RockLarge,
        Coin,
        Nitro,
        GoldenBoard,
        Repellent,
        FenceRail,
        PipeRail,
        MetalRail,
        ChairliftTower,
        ChairliftChair
    }

    /// <summary>
    /// The game's models, built from faceted solids instead of authored meshes (the project has
    /// none). Each is sized to the collider of the prefab it dresses: a model changes what a
    /// thing looks like, never what the rider can hit. Variants of a kind differ in shape and
    /// colour and are picked by where the object stands, so a forest is not one tree repeated.
    /// </summary>
    public static class ArtLibrary
    {
        // Palette
        private static readonly ArtColor Snow = new ArtColor(0.95f, 0.97f, 1.00f);
        private static readonly ArtColor Bark = new ArtColor(0.34f, 0.24f, 0.16f);
        private static readonly ArtColor BarkDark = new ArtColor(0.24f, 0.17f, 0.12f);
        private static readonly ArtColor CutWood = new ArtColor(0.78f, 0.62f, 0.42f);
        private static readonly ArtColor BirchBark = new ArtColor(0.90f, 0.88f, 0.83f);
        private static readonly ArtColor BirchMark = new ArtColor(0.17f, 0.15f, 0.14f);
        private static readonly ArtColor DeadWood = new ArtColor(0.42f, 0.31f, 0.22f);    // weathered, still brown
        private static readonly ArtColor Steel = new ArtColor(0.42f, 0.46f, 0.52f);
        private static readonly ArtColor DarkSteel = new ArtColor(0.20f, 0.23f, 0.27f);
        private static readonly ArtColor Marker = new ArtColor(1.00f, 0.48f, 0.10f);     // park-marker orange
        private static readonly ArtColor Concrete = new ArtColor(0.62f, 0.62f, 0.60f);
        private static readonly ArtColor Gold = new ArtColor(1.00f, 0.80f, 0.20f);
        private static readonly ArtColor GoldDeep = new ArtColor(0.95f, 0.62f, 0.10f);

        // The needles' greens: yellow greens (hue 100 to 140 degrees), light enough to still read
        // as green from the run
        private static readonly ArtColor[] PineGreens =
        {
            new ArtColor(0.20f, 0.42f, 0.18f),
            new ArtColor(0.26f, 0.46f, 0.17f),
            new ArtColor(0.15f, 0.37f, 0.21f)
        };

        /// <summary>
        /// Snow lies on each of a pine's tiers from this fraction of the tier's height to its top,
        /// so the lower half of every tier shows green. The birds' perches (BirdPerch) sit on it.
        /// </summary>
        public const float PineSnowLine = 0.5f;

        /// <summary>
        /// The pines' variants: this many green ones built of tiers (BirdPerch knows their numbers), then one
        /// blue spruce and one ponderosa, so each is one scattered evergreen in eight.
        /// </summary>
        public const int TieredPines = 6;
        public const int BlueSprucePine = TieredPines, PonderosaPine = TieredPines + 1;

        /// <summary>How tall those two are (m), inside what the tiered ones are.</summary>
        public const float BlueSpruceHeight = 8.9f, PonderosaHeight = 10.4f;

        /// <summary>No ponderosa stands further down the course than this (m), where the high country begins: the forest's own (ForestLayout) stop there too.</summary>
        public const float PonderosaEnd = 5000f;

        private static readonly ArtColor[] RockGreys =
        {
            new ArtColor(0.56f, 0.57f, 0.61f),
            new ArtColor(0.63f, 0.61f, 0.60f),
            new ArtColor(0.48f, 0.50f, 0.56f)
        };

        /// <summary>How many different-looking versions of a kind there are.</summary>
        public static int VariantCount(ArtKind kind)
        {
            switch (kind)
            {
                case ArtKind.Pine: return TieredPines + 2;
                case ArtKind.Birch: return 3;
                case ArtKind.DeadTree: return 3;
                case ArtKind.FallenLog: return 2;
                case ArtKind.Rock: return 4;
                case ArtKind.RockLarge: return 3;
                default: return 1;
            }
        }

        /// <summary>
        /// Which variant stands at a spot in the world: the same one every time that spot is
        /// built, and unrelated to its neighbours'.
        /// </summary>
        public static int VariantAt(ArtKind kind, float x, float z)
        {
            int count = VariantCount(kind);
            if (count <= 1) return 0;

            unchecked
            {
                int hash = (int)MathF.Floor(x * 3.7f) * 73856093 ^ (int)MathF.Floor(z * 3.7f) * 19349663 ^ (int)kind * 83492791;
                hash ^= hash >> 13;
                hash *= 1274126177;
                hash ^= hash >> 16;
                int variant = (int)((uint)hash % (uint)count);
                if (kind == ArtKind.Pine && variant == PonderosaPine && !(z < PonderosaEnd)) variant = (int)((uint)hash / (uint)count % TieredPines);
                return variant;
            }
        }

        /// <summary>Build a model. Any variant number is accepted and wraps round.</summary>
        public static ArtModel Build(ArtKind kind, int variant)
        {
            int count = VariantCount(kind);
            variant = ((variant % count) + count) % count;

            switch (kind)
            {
                case ArtKind.Pine: return Pine(variant);
                case ArtKind.Birch: return Birch(variant);
                case ArtKind.DeadTree: return DeadTree(variant);
                case ArtKind.FallenLog: return FallenLog(variant);
                case ArtKind.Rock: return Rock(variant);
                case ArtKind.RockLarge: return RockLarge(variant);
                case ArtKind.Coin: return Coin();
                case ArtKind.Nitro: return Nitro();
                case ArtKind.GoldenBoard: return GoldenBoard();
                case ArtKind.Repellent: return Repellent();
                case ArtKind.FenceRail: return RailArt.Build(RailKind.Fence, 0f);
                case ArtKind.PipeRail: return RailArt.Build(RailKind.Pipe, 0f);
                case ArtKind.MetalRail: return RailArt.Build(RailKind.Metal, 0f);
                case ArtKind.ChairliftTower: return ChairliftTower();
                case ArtKind.ChairliftChair: return ChairliftChair();
                default: throw new ArgumentOutOfRangeException(nameof(kind));
            }
        }

        #region Trees

        // The prefab's pine is a 9 m capsule on a half-metre trunk. Tiers of boughs, each with
        // the snow it would be carrying, a dark underside and a bare length of trunk below.
        private static ArtModel Pine(int variant)
        {
            if (variant >= TieredPines) return Evergreen(variant);

            var random = new ArtRandom(101 + variant * 17);
            var b = new ModelBuilder("Pine" + variant);

            float height = 7.6f + 0.45f * variant + random.Range(-0.3f, 0.3f);    // 7.3 to 10.2 m
            float spread = variant % 3 == 1 ? 2.05f : (variant % 3 == 2 ? 1.45f : 1.75f);
            int tiers = 5 + variant % 3;
            int sides = 7 + variant % 3;
            float lean = random.Range(-2.5f, 2.5f);

            ArtColor green = PineGreens[variant % PineGreens.Length];
            ArtColor underside = green.Scaled(0.62f);

            b.RotateZ(lean);

            float trunkTop = height * 0.30f;
            b.Paint("bark", Bark).Texture(ArtTexture.Bark).Tube(Vec3.Zero, new Vec3(0f, trunkTop, 0f), 0.27f, 0.17f, 7, true, false);

            // Tiers overlap by nearly half, and the crown stops short of the full height so the
            // bare leader shows above the last of them
            const float overlap = 0.56f;
            float crownBase = height * 0.15f;
            float crown = height * 0.93f - crownBase;
            float spacing = crown / (tiers - 1 + 1f / overlap);
            float tierHeight = spacing / overlap;

            for (int i = 0; i < tiers; i++)
            {
                float t = (float)i / (tiers - 1);
                float radius = spread * (1f - 0.74f * t) * random.Range(0.94f, 1.06f);
                bool last = i == tiers - 1;
                float topRadius = last ? 0f : radius * 0.3f;
                float y = crownBase + i * spacing;

                b.Push();
                b.Translate(0f, y, 0f);
                b.RotateY(random.Range(0f, 360f));
                b.RotateZ(random.Range(-3f, 3f));

                // The skirt of boughs, and the dark hollow under it
                b.Paint("needles", green).Cone(radius, topRadius, tierHeight, sides, false, false);
                b.Paint("underside", underside).Cone(radius, 0.12f, -tierHeight * 0.12f, sides, false, false);

                // Snow lies on the upper part of each tier, leaving a green fringe below it
                float from = PineSnowLine;
                float snowBase = (radius + (topRadius - radius) * from) * 1.07f + 0.03f;
                float snowTop = last ? 0f : topRadius * 1.07f + 0.03f;
                b.Paint("snow", Snow)
                    .Tube(new Vec3(0f, tierHeight * from, 0f), new Vec3(0f, tierHeight + (last ? 0.05f : 0f), 0f),
                        snowBase, snowTop, sides, false, !last);
                b.Pop();
            }

            // The leader
            b.Paint("needles", green).Tube(new Vec3(0f, height * 0.86f, 0f), new Vec3(0f, height, 0f), 0.07f, 0f, 5, false, false);

            return b.Build();
        }

        // How many boughs the tiers of the scattered blue spruce have, from the ground up, and on how many of them snow lies
        private static readonly int[] BlueBoughs = { 8, 8, 7, 7, 6, 6, 5, 4 };
        private static readonly int[] BlueLoads = { 5, 5, 5, 5, 4, 4, 3, 0 };

        // The blue spruce and the ponderosa: the forest's (EvergreenArt), with more boughs and rounder tufts, to the
        // size of the pines they stand among
        private static ArtModel Evergreen(int variant)
        {
            var random = new ArtRandom(1301 + variant * 19);
            var b = new ModelBuilder("Pine" + variant);
            var parts = new EvergreenArt.Parts { Bark = "bark", Needles = "needles", Snow = "snow", SnowSmoothness = 0.1f, Foot = 0.3f };
            if (variant == BlueSprucePine) EvergreenArt.BlueSpruce(b, ref random, parts, NeedleTone.BlueSilver, BlueSpruceHeight, 2.15f, BlueBoughs, BlueLoads);
            else EvergreenArt.Ponderosa(b, ref random, parts, PonderosaHeight, 2.45f, 7, 0.28f, 6, 7, 2);
            return b.Build();
        }

        // A winter birch: a pale, slightly crooked trunk with dark marks, bare branches and a
        // little snow in the forks. The prefab's trunk is 6 m tall and 25 cm across.
        private static ArtModel Birch(int variant)
        {
            var random = new ArtRandom(211 + variant * 29);
            var b = new ModelBuilder("Birch" + variant);

            float height = 5.6f + 0.5f * variant;
            Vec3[] spine =
            {
                Vec3.Zero,
                new Vec3(random.Range(-0.07f, 0.07f), height * 0.36f, random.Range(-0.05f, 0.05f)),
                new Vec3(random.Range(-0.10f, 0.10f), height * 0.72f, random.Range(-0.08f, 0.08f)),
                new Vec3(random.Range(-0.05f, 0.05f), height, random.Range(-0.05f, 0.05f))
            };
            float[] radii = { 0.14f, 0.115f, 0.08f, 0.03f };

            b.Paint("bark", BirchBark);
            for (int i = 0; i < 3; i++)
            {
                b.Tube(spine[i], spine[i + 1], radii[i], radii[i + 1], 7, i == 0, i == 2);
            }

            // The dark horizontal marks birch bark has
            b.Paint("marks", BirchMark);
            int marks = 7;
            for (int i = 0; i < marks; i++)
            {
                float at = 0.08f + 0.6f * i / marks + random.Range(0f, 0.04f);
                Vec3 p = PointOnSpine(spine, at, out float radius, radii);
                b.Tube(p, p + new Vec3(0f, random.Range(0.04f, 0.09f), 0f), radius * 1.04f, radius * 1.04f, 7, false, false);
            }

            // Branches reach up and out; twigs split off them
            int branches = 6 + variant;
            for (int i = 0; i < branches; i++)
            {
                float at = 0.42f + 0.52f * i / branches;
                Vec3 from = PointOnSpine(spine, at, out float trunkRadius, radii);
                float yaw = i * 137.5f + random.Range(-20f, 20f);
                float reach = (1.5f - 0.9f * (at - 0.42f) / 0.52f) * random.Range(0.8f, 1.15f);
                Vec3 direction = Heading(yaw, random.Range(28f, 48f));
                Vec3 tip = from + direction * reach;

                b.Paint("branch", BirchMark.Scaled(1.7f));
                b.Tube(from, tip, MathF.Max(0.02f, trunkRadius * 0.45f), 0.012f, 5, false, true);

                Vec3 fork = Vec3.Lerp(from, tip, 0.55f);
                Vec3 twig = fork + Heading(yaw + random.Range(35f, 70f), random.Range(40f, 65f)) * (reach * 0.45f);
                b.Tube(fork, twig, 0.018f, 0.008f, 4, false, true);

                if (i % 2 == 0)
                {
                    b.Paint("snow", Snow).Push().Translate(fork.X, fork.Y + 0.05f, fork.Z).Scale(1f, 0.55f, 1f)
                        .Ball(random.Range(0.09f, 0.14f), 0, 0.15f, 300 + i).Pop();
                }
            }

            return b.Build();
        }

        // A dead snag: a grey, broken-topped trunk with a few bare limbs. The prefab is 4 m tall.
        private static ArtModel DeadTree(int variant)
        {
            var random = new ArtRandom(307 + variant * 31);
            var b = new ModelBuilder("DeadTree" + variant);

            float height = 3.5f + 0.4f * variant;
            Vec3 top = new Vec3(random.Range(-0.15f, 0.15f), height, random.Range(-0.1f, 0.1f));

            b.Paint("wood", DeadWood).Texture(ArtTexture.Bark).Tube(Vec3.Zero, top, 0.22f, 0.12f, 7, true, true);

            // The splintered top
            for (int i = 0; i < 3; i++)
            {
                Vec3 at = top + new Vec3(random.Range(-0.06f, 0.06f), -0.05f, random.Range(-0.06f, 0.06f));
                b.Tube(at, at + new Vec3(random.Range(-0.1f, 0.1f), random.Range(0.25f, 0.5f), random.Range(-0.1f, 0.1f)), 0.05f, 0f, 4, false, false);
            }

            int limbs = 3 + variant % 2;
            for (int i = 0; i < limbs; i++)
            {
                float at = 0.45f + 0.4f * i / limbs;
                Vec3 from = Vec3.Lerp(Vec3.Zero, top, at);
                float yaw = i * 150f + random.Range(-30f, 30f);
                Vec3 elbow = from + Heading(yaw, random.Range(10f, 30f)) * random.Range(0.6f, 0.9f);
                Vec3 tip = elbow + Heading(yaw + random.Range(-25f, 25f), random.Range(45f, 70f)) * random.Range(0.4f, 0.8f);

                b.Paint("wood", DeadWood).Texture(ArtTexture.Bark);
                b.Tube(from, elbow, 0.07f, 0.045f, 5, false, false);
                b.Tube(elbow, tip, 0.045f, 0.012f, 5, false, true);

                b.Paint("snow", Snow).Push().Translate(elbow.X, elbow.Y + 0.05f, elbow.Z).Scale(1.3f, 0.45f, 1.3f)
                    .Ball(0.1f, 0, 0.15f, 400 + i).Pop();
            }

            return b.Build();
        }

        // A fallen trunk lying along Z: 8 m long, half a metre through, with its top at 55 cm
        // (the rider grinds it, so nothing may stand proud of that line).
        private static ArtModel FallenLog(int variant)
        {
            var random = new ArtRandom(401 + variant * 37);
            var b = new ModelBuilder("FallenLog" + variant);

            const float y = 0.3f;
            const float half = 4f;
            float butt = 0.27f;
            float crown = 0.21f;

            b.Paint("bark", Bark).Texture(ArtTexture.Bark).Tube(new Vec3(0f, y, -half), new Vec3(0f, y, half), butt, crown, 9, false, false);
            b.Paint("cut", CutWood)
                .Tube(new Vec3(0f, y, -half - 0.01f), new Vec3(0f, y, -half), butt * 0.86f, butt, 9, true, false)
                .Tube(new Vec3(0f, y, half), new Vec3(0f, y, half + 0.01f), crown, crown * 0.86f, 9, false, true);

            // Stubs of broken limbs, out to the sides where a board will not catch them
            int stubs = 3 + variant;
            for (int i = 0; i < stubs; i++)
            {
                float z = -half + 1.2f + (2f * half - 2.4f) * i / (stubs - 1) + random.Range(-0.3f, 0.3f);
                float side = i % 2 == 0 ? 1f : -1f;
                Vec3 from = new Vec3(side * 0.18f, y - 0.02f, z);
                Vec3 tip = from + new Vec3(side * random.Range(0.3f, 0.55f), random.Range(-0.1f, 0.12f), random.Range(-0.15f, 0.15f));
                b.Paint("bark", Bark).Texture(ArtTexture.Bark).Tube(from, tip, 0.06f, 0.03f, 5, false, true);
            }

            // Snow lying along the top
            b.Paint("snow", Snow).Push().Translate(0f, y + butt * 0.62f, 0f).Scale(1f, 0.32f, 1f)
                .Tube(new Vec3(0f, 0f, -half + 0.25f), new Vec3(0f, 0f, half - 0.25f), butt * 0.78f, crown * 0.78f, 6).Pop();

            return b.Build();
        }

        #endregion

        #region Rocks

        // The prefab is a unit sphere scaled (2, 1.5, 2) at the root, with its collider half a
        // unit above the origin. Models are built in the root's space, so they are scaled too.
        private static ArtModel Rock(int variant)
        {
            var b = new ModelBuilder("Rock" + variant);
            ArtColor grey = RockGreys[variant % RockGreys.Length];

            switch (variant)
            {
                case 0:     // one boulder
                    Boulder(b, grey, new Vec3(0f, 0.30f, 0f), 0.5f, 1f, 1f, 11);
                    break;
                case 1:     // a boulder and its chip
                    Boulder(b, grey, new Vec3(-0.06f, 0.30f, 0f), 0.46f, 1f, 1f, 23);
                    Boulder(b, grey.Scaled(0.9f), new Vec3(0.42f, 0.12f, 0.18f), 0.2f, 1f, 1f, 29, "stone2");
                    break;
                case 2:     // a low slab
                    Boulder(b, grey, new Vec3(0f, 0.22f, 0f), 0.5f, 0.62f, 1.1f, 37);
                    break;
                default:    // a tooth of rock
                    Boulder(b, grey, new Vec3(0f, 0.36f, 0f), 0.42f, 1.35f, 0.9f, 41);
                    break;
            }
            return b.Build();
        }

        // The large rock's collider is centred on the origin: a heap that sits half buried.
        private static ArtModel RockLarge(int variant)
        {
            var b = new ModelBuilder("RockLarge" + variant);
            ArtColor grey = RockGreys[(variant + 1) % RockGreys.Length];

            Boulder(b, grey, new Vec3(0f, 0.10f, 0f), 0.52f, 1f + 0.12f * variant, 1f, 53 + variant);
            Boulder(b, grey.Scaled(0.88f), new Vec3(0.44f, -0.08f, 0.2f - 0.2f * variant), 0.27f, 1f, 1f, 59 + variant, "stone2");
            Boulder(b, grey.Scaled(1.08f), new Vec3(-0.40f, -0.12f, -0.26f), 0.22f, 0.9f, 1f, 61 + variant, "stone3");
            return b.Build();
        }

        private static void Boulder(ModelBuilder b, ArtColor grey, Vec3 centre, float radius, float tall, float wide, int seed, string name = "stone")
        {
            b.Push().Translate(centre.X, centre.Y, centre.Z).Scale(wide, tall, wide);
            b.Paint(name, grey).Texture(ArtTexture.Rock).Ball(radius, 1, 0.2f, seed);

            // A hat of snow, a little wider than the rock under its brim
            b.Paint("snow", Snow).Push().Translate(0f, radius * 0.62f, 0f).Scale(1f, 0.5f, 1f)
                .Ball(radius * 0.9f, 1, 0.1f, seed + 1).Pop();
            b.Pop();
        }

        #endregion

        #region Pickups

        // Stands at 0.5 m facing Z, so that spinning about Y shows its faces
        private static ArtModel Coin()
        {
            var b = new ModelBuilder("Coin");
            const float y = 0.5f;

            b.Paint("gold", Gold, Gold.Scaled(0.45f), 0.6f, 0.25f)
                .Tube(new Vec3(0f, y, -0.035f), new Vec3(0f, y, 0.035f), 0.25f, 0.25f, 14);

            // A sunken face with a raised diamond, both sides
            b.Paint("face", GoldDeep, GoldDeep.Scaled(0.3f), 0.5f, 0.25f)
                .Tube(new Vec3(0f, y, -0.045f), new Vec3(0f, y, 0.045f), 0.19f, 0.19f, 14);
            b.Paint("gold", Gold).Push().Translate(0f, y, 0f).RotateZ(45f).Box(0.17f, 0.17f, 0.12f).Pop();
            return b.Build();
        }

        // A pressure bottle on a slant, centred about 0.6 m up
        private static ArtModel Nitro()
        {
            var b = new ModelBuilder("Nitro");
            ArtColor red = new ArtColor(0.92f, 0.20f, 0.10f);

            b.Translate(0f, 0.6f, 0f).RotateZ(-14f).Translate(0f, -0.42f, 0f);
            b.Paint("tank", red, red.Scaled(0.2f), 0.6f, 0.3f)
                .Tube(new Vec3(0f, 0.02f, 0f), new Vec3(0f, 0.62f, 0f), 0.17f, 0.17f, 10)
                .Tube(new Vec3(0f, 0.62f, 0f), new Vec3(0f, 0.76f, 0f), 0.17f, 0.07f, 10, false, false);
            b.Paint("band", new ArtColor(0.96f, 0.96f, 0.94f), 0.4f)
                .Tube(new Vec3(0f, 0.30f, 0f), new Vec3(0f, 0.42f, 0f), 0.176f, 0.176f, 10, false, false);
            b.Paint("valve", Steel, 0.6f, 0.5f)
                .Tube(new Vec3(0f, 0.76f, 0f), new Vec3(0f, 0.86f, 0f), 0.05f, 0.05f, 6)
                .Push().Translate(0f, 0.86f, 0f).Box(0.2f, 0.035f, 0.05f).Pop();

            // The jet
            ArtColor flame = new ArtColor(1f, 0.82f, 0.25f);
            b.Paint("flame", flame, flame, 0.2f)
                .Tube(new Vec3(0f, 0.02f, 0f), new Vec3(0f, -0.17f, 0f), 0.11f, 0f, 6, false, false);
            return b.Build();
        }

        // A golden snowboard held at an angle, about 1.3 m long
        private static ArtModel GoldenBoard()
        {
            var b = new ModelBuilder("GoldenBoard");
            b.Translate(0f, 0.55f, 0f).RotateZ(28f).RotateX(-12f);

            b.Paint("gold", Gold, Gold.Scaled(0.5f), 0.7f, 0.3f);
            b.Box(0.28f, 0.035f, 0.78f);
            for (int end = -1; end <= 1; end += 2)
            {
                // Rounded, upturned tip and tail
                b.Push().Translate(0f, 0f, end * 0.39f).RotateX(-end * 16f).Translate(0f, 0f, end * 0.13f);
                b.Box(0.26f, 0.035f, 0.26f);
                b.Translate(0f, 0f, end * 0.13f).Scale(1f, 1f, 0.45f)
                    .Tube(new Vec3(0f, -0.0175f, 0f), new Vec3(0f, 0.0175f, 0f), 0.13f, 0.13f, 8);
                b.Pop();
            }

            b.Paint("binding", DarkSteel, 0.3f);
            b.Push().Translate(0f, 0.04f, 0.2f).Box(0.2f, 0.05f, 0.1f).Pop();
            b.Push().Translate(0f, 0.04f, -0.2f).Box(0.2f, 0.05f, 0.1f).Pop();
            return b.Build();
        }

        // A spray can in a puff of what it sprays
        private static ArtModel Repellent()
        {
            var b = new ModelBuilder("Repellent");
            ArtColor purple = new ArtColor(0.52f, 0.24f, 0.78f);
            ArtColor mist = new ArtColor(0.80f, 0.62f, 1.00f);

            b.Translate(0f, 0.5f, 0f).RotateZ(12f).Translate(0f, -0.3f, 0f);
            b.Paint("can", purple, purple.Scaled(0.2f), 0.6f, 0.3f)
                .Tube(new Vec3(0f, 0f, 0f), new Vec3(0f, 0.46f, 0f), 0.13f, 0.13f, 10)
                .Tube(new Vec3(0f, 0.46f, 0f), new Vec3(0f, 0.53f, 0f), 0.13f, 0.08f, 10, false, true);
            b.Paint("label", new ArtColor(0.98f, 0.86f, 0.20f), 0.4f)
                .Tube(new Vec3(0f, 0.14f, 0f), new Vec3(0f, 0.30f, 0f), 0.135f, 0.135f, 10, false, false);
            b.Paint("cap", new ArtColor(0.94f, 0.94f, 0.96f), 0.5f)
                .Tube(new Vec3(0f, 0.53f, 0f), new Vec3(0f, 0.61f, 0f), 0.05f, 0.045f, 6);

            b.Paint("mist", mist, mist.Scaled(0.6f), 0.1f);
            b.Push().Translate(0.24f, 0.66f, 0f).Ball(0.10f, 1, 0.12f, 5).Pop();
            b.Push().Translate(0.40f, 0.78f, 0.06f).Ball(0.13f, 1, 0.12f, 6).Pop();
            b.Push().Translate(0.34f, 0.60f, -0.12f).Ball(0.08f, 1, 0.12f, 7).Pop();
            return b.Build();
        }

        #endregion

        #region Rails and lifts

        // A lift tower: a 10 m tapered mast on a concrete footing, a cross-arm and its wheels
        private static ArtModel ChairliftTower()
        {
            var b = new ModelBuilder("ChairliftTower");
            AddChairliftTower(b, 9.84f, 2.5f, 0.3f, 0.19f, 5.6f);
            return b.Build();
        }

        /// <summary>
        /// A lift tower into b, standing on y 0: a tapered mast (mastBase to mastTop radius) on a
        /// concrete footing, rungs up one side, a cross-arm armLength wide and the wheels that carry
        /// the two cables at x = +-halfGauge, their tops at y = seat (the cable's height on the
        /// tower). The mast and its rungs stretch with seat; the footing, arm, wheels and snow cap
        /// keep their sizes. ChairliftTower is (9.84, 2.5, 0.3, 0.19, 5.6); LiftArt.AddTower builds
        /// the lifts' towers with it.
        /// </summary>
        internal static void AddChairliftTower(ModelBuilder b, float seat, float halfGauge, float mastBase, float mastTop, float armLength)
        {
            ArtColor paint = new ArtColor(0.24f, 0.33f, 0.36f);
            float top = seat + 0.16f;       // the mast's top and the arm's centre

            b.Paint("footing", Concrete).Texture(ArtTexture.Asphalt).TaperedBox(1.3f, 1.3f, 0.5f, 1f, 1f);
            b.Paint("mast", paint, 0.4f, 0.3f).Tube(new Vec3(0f, 0.5f, 0f), new Vec3(0f, top, 0f), mastBase, mastTop, 8, false, true);
            b.Paint("marker", Marker, Marker.Scaled(0.15f), 0.4f)
                .Tube(new Vec3(0f, 1.2f, 0f), new Vec3(0f, 1.8f, 0f), MarkerRadius(1.2f, top, mastBase, mastTop),
                    MarkerRadius(1.8f, top, mastBase, mastTop), 8, false, false);

            // Rungs up one side, every 0.6 m from 2.4 m to a metre under the arm
            b.Paint("steel", DarkSteel, 0.4f, 0.3f);
            int rungs = Math.Max(0, (int)MathF.Floor((top - 1f - 2.4f) / 0.6f + 1e-3f) + 1);
            for (int i = 0; i < rungs; i++)
            {
                float y = 2.4f + i * 0.6f;
                b.Push().Translate(0f, y, -0.3f).Box(0.4f, 0.04f, 0.04f).Pop();
            }

            b.Paint("mast", paint).Push().Translate(0f, top, 0f).Box(armLength, 0.26f, 0.3f).Pop();
            b.Paint("snow", Snow).Push().Translate(0f, top + 0.17f, 0f).Box(armLength - 0.1f, 0.08f, 0.34f).Pop();

            for (int side = -1; side <= 1; side += 2)
            {
                float x = side * halfGauge;
                b.Paint("steel", DarkSteel, 0.4f, 0.3f);
                b.Push().Translate(x, seat - 0.12f, 0f).Box(0.12f, 0.3f, 1.5f).Pop();
                b.Paint("wheel", Steel, 0.6f, 0.5f);
                for (int w = -1; w <= 1; w++)
                {
                    b.Tube(new Vec3(x - 0.05f, seat - 0.24f, w * 0.55f), new Vec3(x + 0.05f, seat - 0.24f, w * 0.55f), 0.24f, 0.24f, 10);
                }
            }
        }

        // The marker band's radius at height y: the mast's (tapering evenly from mastBase at 0.5 m
        // to mastTop at its top), rounded up to the millimetre so the band sits just proud of it
        private static float MarkerRadius(float y, float top, float mastBase, float mastTop)
        {
            float mast = mastBase + (mastTop - mastBase) * (y - 0.5f) / (top - 0.5f);
            return MathF.Ceiling(mast * 1000f) / 1000f;
        }

        // A two-seat chair hanging from its grip, with snow on the slats
        private static ArtModel ChairliftChair()
        {
            var b = new ModelBuilder("ChairliftChair");

            b.Paint("steel", DarkSteel, 0.4f, 0.3f);
            b.Tube(new Vec3(0f, 2f, 0f), new Vec3(0f, 0.95f, -0.1f), 0.035f, 0.035f, 6);
            b.Push().Translate(0f, 2f, 0f).Box(0.12f, 0.16f, 0.3f).Pop();

            // The bail: down from the hanger to both ends of the seat back
            for (int side = -1; side <= 1; side += 2)
            {
                b.Tube(new Vec3(0f, 0.95f, -0.1f), new Vec3(side * 0.72f, 0.75f, -0.22f), 0.03f, 0.03f, 5);
                b.Tube(new Vec3(side * 0.72f, 0.75f, -0.22f), new Vec3(side * 0.72f, 0f, -0.22f), 0.03f, 0.03f, 5);
                b.Tube(new Vec3(side * 0.72f, 0f, -0.22f), new Vec3(side * 0.72f, 0f, 0.25f), 0.03f, 0.03f, 5);
                b.Tube(new Vec3(side * 0.6f, 0f, 0.25f), new Vec3(side * 0.6f, -0.5f, 0.34f), 0.025f, 0.025f, 5);
            }
            b.Tube(new Vec3(-0.6f, -0.5f, 0.34f), new Vec3(0.6f, -0.5f, 0.34f), 0.025f, 0.025f, 5);

            ArtColor slat = new ArtColor(0.78f, 0.20f, 0.14f);
            b.Paint("seat", slat, 0.3f);
            b.Push().Translate(0f, 0f, 0.02f).Box(1.44f, 0.07f, 0.5f).Pop();
            b.Push().Translate(0f, 0.36f, -0.24f).RotateX(-8f).Box(1.44f, 0.5f, 0.06f).Pop();

            b.Paint("snow", Snow).Push().Translate(0f, 0.065f, 0.04f).Box(1.36f, 0.06f, 0.42f).Pop();
            return b.Build();
        }

        #endregion

        #region Helpers

        /// <summary>A unit direction at a compass heading, raised by an elevation (degrees).</summary>
        private static Vec3 Heading(float yawDegrees, float elevationDegrees)
        {
            float yaw = yawDegrees * (MathF.PI / 180f);
            float elevation = elevationDegrees * (MathF.PI / 180f);
            float flat = MathF.Cos(elevation);
            return new Vec3(MathF.Sin(yaw) * flat, MathF.Sin(elevation), MathF.Cos(yaw) * flat);
        }

        /// <summary>A point a fraction (0-1) of the way up a jointed trunk, and its radius there.</summary>
        private static Vec3 PointOnSpine(Vec3[] spine, float at, out float radius, float[] radii)
        {
            at = at < 0f ? 0f : (at > 1f ? 1f : at);
            float scaled = at * (spine.Length - 1);
            int index = (int)scaled;
            if (index >= spine.Length - 1) index = spine.Length - 2;
            float t = scaled - index;

            radius = radii[index] + (radii[index + 1] - radii[index]) * t;
            return Vec3.Lerp(spine[index], spine[index + 1], t);
        }

        #endregion
    }
}
