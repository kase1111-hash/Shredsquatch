using System;
using System.Collections.Generic;
using Shredsquatch.Terrain;

namespace Shredsquatch.Art
{
    /// <summary>
    /// The ski lodge that stands beside a groomed run (StructureLayout places it, StructureBuilder
    /// builds it): a log hall under a steep shingled roof with snow on it, a deck with a railing on
    /// the gable that faces the run, warm windows, red shutters and a stone chimney.
    /// Built in the lodge root's space: origin at the centre of the footprint on the floor, +Z
    /// toward the run (the deck and the big gable), symmetric in X, because the yaw turns X up
    /// the slope on one side of the run and down it on the other. The floor is set on the highest
    /// snow and a stone plinth (BuildPlinth, scaled by StructureBuilder) reaches down to the lowest.
    /// </summary>
    public static class LodgeArt
    {
        public const int Variants = StructureLayout.Variants;
        public const string WindowPart = "windows";

        // Hall: 12 m down the slope (X) by 18 m across it (Z), log walls 4.8 m high
        public const float HalfWidth = 6.0f;
        public const float FrontZ = 7.4f;               // the run-facing gable wall
        public const float BackZ = -10.6f;              // the far gable wall
        public const float WallHeight = 4.8f;

        // Roof: 35 degrees, the ridge along Z, eaves 0.8 m past the walls
        public const float RoofPitch = 35f;
        private const float GableSunk = 0.08f;          // the gables end this far under the roof, inside it
        public const float RoofTan = 0.70020754f;       // tan 35
        public const float RidgeY = WallHeight + HalfWidth * RoofTan;    // 9.0
        public const float EaveX = (float)StructureLayout.LodgeHalfAlong;   // 6.8
        public const float RoofFrontZ = 8.2f;
        public const float RoofBackZ = -(float)StructureLayout.LodgeHalfAcross;   // the far eave

        // Deck: 4 m deep in front of the run-facing gable, at floor height, with a 1 m railing
        public const float DeckFrontZ = (float)StructureLayout.LodgeHalfAcross;   // the deck edge
        public const float DeckHalfWidth = 6.4f;
        public const float RailHeight = 1.0f;

        // Chimney: stone, 1.6 m square, through the far gable, its top 11 m above the floor
        public const float ChimneyHalf = 0.8f;
        public const float ChimneyZ = -10.45f;
        public const float ChimneyTop = 11.0f;

        // Seating: the floor 0.15 m above the highest snow of nine samples over the footprint
        // (corners, edge middles and centre), the plinth 0.5 m below the lowest
        public const float SampleHalfX = EaveX;
        public const float SampleHalfZ = DeckFrontZ;
        public const float FloorLift = 0.15f;
        public const float PlinthBelowSnow = 0.5f;
        public const float MinPlinthDepth = 0.3f;

        // Plinth: under the hall, the deck and the chimney; one unit deep (y from -1 to 0), scaled
        public const float PlinthHalfX = DeckHalfWidth;
        public const float PlinthHalfZ = DeckFrontZ;

        /// <summary>
        /// The structures' window glass. No other model uses this colour and glow, so the windows
        /// get a material of their own that can be dimmed or brightened alone.
        /// </summary>
        public static readonly ArtColor WindowColor = new ArtColor(1.00f, 0.80f, 0.45f);
        public static readonly ArtColor WindowGlow = new ArtColor(0.85f, 0.55f, 0.20f);

        /// <summary>The plinths' warm grey stone (the cabin's too).</summary>
        public static readonly ArtColor Stone = new ArtColor(0.50f, 0.48f, 0.46f);

        // Palette
        private static readonly ArtColor Logs = new ArtColor(0.62f, 0.40f, 0.22f);      // PropArt's timber
        private static readonly ArtColor Trim = new ArtColor(0.24f, 0.17f, 0.12f);      // ArtLibrary's dark bark
        private static readonly ArtColor Snow = new ArtColor(0.95f, 0.97f, 1.00f);
        private static readonly ArtColor LodgeGreen = new ArtColor(0.12f, 0.30f, 0.20f);
        private static readonly ArtColor PatrolRed = new ArtColor(0.80f, 0.12f, 0.12f);
        private static readonly ArtColor BarnRed = new ArtColor(0.55f, 0.15f, 0.12f);
        private static readonly ArtColor RoofBrown = new ArtColor(0.36f, 0.22f, 0.14f);

        // Per variant: a green roof with red shutters, a red roof with green shutters, a brown
        // roof with red shutters
        private static readonly ArtColor[] RoofColours = { LodgeGreen, BarnRed, RoofBrown };
        private static readonly ArtColor[] AccentColours = { PatrolRed, LodgeGreen, PatrolRed };

        // Where the windows stand: four along the run-facing gable, four along each side wall
        private static readonly float[] FrontWindowX = { -4.2f, -2.2f, 2.2f, 4.2f };
        private static readonly float[] SideWindowZ = { -7.6f, -3.6f, 0.4f, 4.4f };
        private const float WindowY = 1.7f;             // centre: 0.9 m to 2.5 m above the floor

        private static int Wrap(int variant)
        {
            return ((variant % Variants) + Variants) % Variants;
        }

        /// <summary>The roof planes: their height at x (either side of the ridge).</summary>
        public static float RoofY(float x)
        {
            return RidgeY - Math.Abs(x) * RoofTan;
        }

        /// <summary>
        /// How deep the plinth must reach below the floor: from the floor (set on the highest
        /// snow) to below the lowest snow, both in the same frame. Never less than MinPlinthDepth.
        /// </summary>
        public static float PlinthDepth(float floor, float lowestSnow)
        {
            return Math.Max(MinPlinthDepth, floor - (lowestSnow - PlinthBelowSnow));
        }

        #region Model

        public static ArtModel Build(int variant)
        {
            variant = Wrap(variant);
            var b = new ModelBuilder("Lodge" + variant);
            ArtColor accent = AccentColours[variant];

            Walls(b);
            Windows(b, accent);
            Roof(b, RoofColours[variant]);
            Chimney(b);
            Deck(b);

            return b.Build();
        }

        /// <summary>The plinth, one unit deep (y from -1 to 0) under the whole footprint.</summary>
        public static ArtModel BuildPlinth()
        {
            var b = new ModelBuilder("LodgePlinth");
            b.Paint("stone", Stone).Texture(ArtTexture.Rock);
            Block(b, 0f, -0.5f, 0f, PlinthHalfX * 2f, 1f, PlinthHalfZ * 2f);
            return b.Build();
        }

        private static void Walls(ModelBuilder b)
        {
            float midZ = (FrontZ + BackZ) * 0.5f;
            float length = FrontZ - BackZ;

            // The side walls run the whole length; the gable walls fit between them
            b.Paint("logs", Logs).Texture(ArtTexture.Wood);
            for (int side = -1; side <= 1; side += 2)
            {
                Block(b, side * (HalfWidth - 0.15f), WallHeight * 0.5f, midZ, 0.3f, WallHeight, length);
            }
            Block(b, 0f, WallHeight * 0.5f, FrontZ - 0.15f, HalfWidth * 2f - 0.6f, WallHeight, 0.3f);
            Block(b, 0f, WallHeight * 0.5f, BackZ + 0.15f, HalfWidth * 2f - 0.6f, WallHeight, 0.3f);
            const float gable = HalfWidth - GableSunk / RoofTan;
            Prism(b, new[] { new Vec3(-gable, WallHeight, FrontZ), new Vec3(gable, WallHeight, FrontZ), new Vec3(0f, RidgeY - GableSunk, FrontZ) },
                new Vec3(0f, 0f, -0.3f));
            Prism(b, new[] { new Vec3(-gable, WallHeight, BackZ), new Vec3(gable, WallHeight, BackZ), new Vec3(0f, RidgeY - GableSunk, BackZ) },
                new Vec3(0f, 0f, 0.3f));

            // Dark chinking between the logs, every 0.6 m, and up into the gables
            b.Paint("trim", Trim).Texture(ArtTexture.Wood);
            for (int k = 1; k * 0.6f < WallHeight - 0.1f; k++)
            {
                float y = k * 0.6f;
                Block(b, 0f, y, FrontZ + 0.015f, HalfWidth * 2f - 0.4f, 0.05f, 0.03f);
                Block(b, 0f, y, BackZ - 0.015f, HalfWidth * 2f - 0.4f, 0.05f, 0.03f);
                for (int side = -1; side <= 1; side += 2)
                {
                    Block(b, side * (HalfWidth + 0.015f), y, midZ, 0.03f, 0.05f, length - 0.4f);
                }
            }
            for (int k = 9; k * 0.6f < RidgeY - 0.5f; k++)
            {
                float y = k * 0.6f;
                float half = (RidgeY - y) / RoofTan - 0.35f;
                if (half < 0.3f) continue;
                Block(b, 0f, y, FrontZ + 0.015f, half * 2f, 0.05f, 0.03f);
                Block(b, 0f, y, BackZ - 0.015f, half * 2f, 0.05f, 0.03f);
            }

            // Corner posts
            for (int side = -1; side <= 1; side += 2)
            {
                Block(b, side * (HalfWidth - 0.15f), WallHeight * 0.5f, FrontZ - 0.15f, 0.36f, WallHeight, 0.36f);
                Block(b, side * (HalfWidth - 0.15f), WallHeight * 0.5f, BackZ + 0.15f, 0.36f, WallHeight, 0.36f);
            }
        }

        private static void Windows(ModelBuilder b, ArtColor accent)
        {
            // Run-facing gable: four panes either side of the door, and a triangle up in the gable
            for (int i = 0; i < FrontWindowX.Length; i++)
            {
                float x = FrontWindowX[i];
                b.Paint(WindowPart, WindowColor, WindowGlow);
                Block(b, x, WindowY, FrontZ + 0.025f, 1.2f, 1.6f, 0.05f);
                b.Paint("trim", Trim).Texture(ArtTexture.Wood);
                Block(b, x, WindowY + 0.85f, FrontZ + 0.04f, 1.4f, 0.1f, 0.08f);
                Block(b, x, WindowY - 0.85f, FrontZ + 0.04f, 1.4f, 0.1f, 0.08f);
                Block(b, x - 0.65f, WindowY, FrontZ + 0.04f, 0.1f, 1.8f, 0.08f);
                Block(b, x + 0.65f, WindowY, FrontZ + 0.04f, 0.1f, 1.8f, 0.08f);
                Block(b, x, WindowY, FrontZ + 0.05f, 0.06f, 1.6f, 0.07f);
            }

            b.Paint("accent", accent).Texture(ArtTexture.Wood);
            Block(b, 0f, 1.1f, FrontZ + 0.03f, 1.2f, 2.2f, 0.06f);
            b.Paint("trim", Trim).Texture(ArtTexture.Wood);
            Block(b, 0f, 2.26f, FrontZ + 0.045f, 1.5f, 0.12f, 0.09f);
            Block(b, -0.66f, 1.15f, FrontZ + 0.045f, 0.12f, 2.3f, 0.09f);
            Block(b, 0.66f, 1.15f, FrontZ + 0.045f, 0.12f, 2.3f, 0.09f);

            const float sill = 5.4f;
            const float halfBase = 1.5f;
            float apex = sill + halfBase * RoofTan;
            b.Paint(WindowPart, WindowColor, WindowGlow);
            Prism(b, new[] { new Vec3(-halfBase, sill, FrontZ), new Vec3(halfBase, sill, FrontZ), new Vec3(0f, apex, FrontZ) },
                new Vec3(0f, 0f, 0.05f));
            b.Paint("trim", Trim).Texture(ArtTexture.Wood);
            Block(b, 0f, sill - 0.06f, FrontZ + 0.045f, halfBase * 2f + 0.2f, 0.12f, 0.09f);
            Block(b, 0f, (sill + apex) * 0.5f, FrontZ + 0.06f, 0.07f, apex - sill, 0.07f);
            float bar = MathF.Sqrt(halfBase * halfBase + (apex - sill) * (apex - sill)) + 0.1f;
            for (int side = -1; side <= 1; side += 2)
            {
                b.Push().Translate(side * halfBase * 0.5f, (sill + apex) * 0.5f, FrontZ + 0.045f).RotateZ(-side * RoofPitch)
                    .Box(bar, 0.1f, 0.09f).Pop();
            }

            // Side walls: four shuttered panes each (both sides, since either may face up the slope)
            for (int side = -1; side <= 1; side += 2)
            {
                float face = side * HalfWidth;
                for (int i = 0; i < SideWindowZ.Length; i++)
                {
                    float z = SideWindowZ[i];
                    b.Paint(WindowPart, WindowColor, WindowGlow);
                    Block(b, face + side * 0.025f, WindowY, z, 0.05f, 1.6f, 1.2f);
                    b.Paint("accent", accent).Texture(ArtTexture.Wood);
                    Block(b, face + side * 0.03f, WindowY, z - 0.95f, 0.06f, 1.6f, 0.55f);
                    Block(b, face + side * 0.03f, WindowY, z + 0.95f, 0.06f, 1.6f, 0.55f);
                    b.Paint("trim", Trim).Texture(ArtTexture.Wood);
                    Block(b, face + side * 0.045f, WindowY + 0.85f, z, 0.09f, 0.1f, 1.35f);
                    Block(b, face + side * 0.045f, WindowY - 0.85f, z, 0.09f, 0.1f, 1.35f);
                    Block(b, face + side * 0.05f, WindowY, z, 0.07f, 1.6f, 0.07f);
                }
            }
        }

        private static void Roof(ModelBuilder b, ArtColor shingles)
        {
            float slope = EaveX / MathF.Cos(RoofPitch * (MathF.PI / 180f));
            float midZ = (RoofFrontZ + RoofBackZ) * 0.5f;
            float length = RoofFrontZ - RoofBackZ;

            for (int side = -1; side <= 1; side += 2)
            {
                // In here local X (times side) runs down the roof from the ridge and local Y is the
                // roof's outward normal. Snow lies on the upper part; the shingles show at the eaves.
                b.Push().Translate(0f, RidgeY, midZ).RotateZ(-side * RoofPitch);

                b.Paint("roof", shingles, 0.15f).Texture(ArtTexture.Shingle);
                Block(b, side * slope * 0.5f, -0.1f, 0f, slope, 0.2f, length);

                float snow = slope * SnowShare;
                b.Paint("snow", Snow);
                Block(b, side * snow * 0.5f, SnowDeep * 0.5f, 0f, snow, SnowDeep, length - 0.1f);

                b.Paint("trim", Trim).Texture(ArtTexture.Wood);
                Block(b, side * (slope + 0.03f), -0.15f, 0f, 0.06f, 0.3f, length + 0.12f);
                Block(b, side * slope * 0.5f, -0.15f, length * 0.5f + 0.03f, slope, 0.3f, 0.06f);
                Block(b, side * slope * 0.5f, -0.15f, -length * 0.5f - 0.03f, slope, 0.3f, 0.06f);

                b.Pop();
            }

            // Snow along the ridge, over the seam between the two sides
            b.Paint("snow", Snow);
            Prism(b, new[] { new Vec3(-0.45f, RidgeY - 0.1f, RoofBackZ + 0.05f), new Vec3(0.45f, RidgeY - 0.1f, RoofBackZ + 0.05f),
                new Vec3(0f, RidgeY + 0.38f, RoofBackZ + 0.05f) }, new Vec3(0f, 0f, length - 0.1f));
        }

        private static void Chimney(ModelBuilder b)
        {
            const float cap = 0.25f;
            b.Paint("stone", Stone).Texture(ArtTexture.Brick);
            Block(b, 0f, (ChimneyTop - cap) * 0.5f, ChimneyZ, ChimneyHalf * 2f, ChimneyTop - cap, ChimneyHalf * 2f);
            Block(b, 0f, ChimneyTop - cap * 0.5f, ChimneyZ, ChimneyHalf * 2f + 0.3f, cap, ChimneyHalf * 2f + 0.3f);
            b.Paint("snow", Snow);
            Block(b, 0f, ChimneyTop + 0.05f, ChimneyZ, ChimneyHalf * 2f + 0.2f, 0.1f, ChimneyHalf * 2f + 0.2f);
        }

        private static void Deck(ModelBuilder b)
        {
            const float boards = 0.08f;
            float depth = DeckFrontZ - FrontZ;
            float midZ = (FrontZ + DeckFrontZ) * 0.5f;
            float postZ = DeckFrontZ - 0.1f;
            float postX = DeckHalfWidth - 0.1f;
            float post = RailHeight - boards;

            b.Paint("logs", Logs).Texture(ArtTexture.Wood);
            Block(b, 0f, boards * 0.5f, midZ, DeckHalfWidth * 2f, boards, depth);

            // Railing round the three open sides: posts, a top rail and a middle rail
            b.Paint("trim", Trim).Texture(ArtTexture.Wood);
            for (int i = 0; i <= 6; i++)
            {
                float x = -postX + i * (postX / 3f);
                Block(b, x, boards + post * 0.5f, postZ, 0.14f, post, 0.14f);
            }
            for (int side = -1; side <= 1; side += 2)
            {
                for (int i = 0; i <= 2; i++)
                {
                    Block(b, side * postX, boards + post * 0.5f, FrontZ + 0.07f + i * (postZ - FrontZ - 0.07f) / 3f, 0.14f, post, 0.14f);
                }
                Block(b, side * postX, RailHeight - 0.04f, midZ, 0.1f, 0.08f, depth);
                Block(b, side * postX, boards + post * 0.5f, midZ, 0.08f, 0.08f, depth);
            }
            Block(b, 0f, RailHeight - 0.04f, postZ, DeckHalfWidth * 2f, 0.08f, 0.1f);
            Block(b, 0f, boards + post * 0.5f, postZ, DeckHalfWidth * 2f, 0.08f, 0.08f);

            // Snow on the top rail and drifted along the deck's edge
            b.Paint("snow", Snow);
            Block(b, 0f, RailHeight + 0.025f, postZ, DeckHalfWidth * 2f, 0.05f, 0.14f);
            Block(b, 0f, boards + 0.025f, DeckFrontZ - 0.6f, DeckHalfWidth * 2f - 0.4f, 0.05f, 0.8f);
        }

        #endregion

        #region Solids

        // The solids end this far under the roof that is ridden over them, out of the way of a rider on it
        private const float UnderRoof = 0.4f;
        private const float SlabHalf = 0.2f;

        // The snow on the roof, as Roof draws it: this much of the slope from the ridge down, this deep
        private const float SnowShare = 0.62f, SnowDeep = 0.25f;

        /// <summary>How the snow on the deck's railing falls toward the run (degrees), so that nobody comes to rest on it.</summary>
        public const float DeckFall = 3f;

        /// <summary>
        /// What there is to crash into, in the lodge's own space, as boxes (the plinth is separate, on its
        /// own scaled child): the chimney, then what a roof lies over (Roofs): the hall to the eaves, the
        /// attic and the deck with its railing. StructureBuilder makes each one a BoxCollider tagged Rock on
        /// the Obstacles layer, so riding into the lodge is a crash.
        /// </summary>
        public static void Solids(List<CliffArt.RockCollider> output)
        {
            output.Add(Box(new Vec3(0f, ChimneyTop * 0.5f, ChimneyZ), new Vec3(ChimneyHalf, ChimneyTop * 0.5f, ChimneyHalf)));

            float midZ = (FrontZ + BackZ) * 0.5f;
            float halfLength = (FrontZ - BackZ) * 0.5f;
            const float hall = WallHeight - UnderRoof;
            output.Add(Box(new Vec3(0f, hall * 0.5f, midZ), new Vec3(HalfWidth, hall * 0.5f, halfLength)));

            // The attic as far out as the roof planes allow it over its height
            const float atticHalf = 3.0f;
            float atticTop = RoofY(atticHalf) - UnderRoof;
            output.Add(Box(new Vec3(0f, (hall + atticTop) * 0.5f, midZ), new Vec3(atticHalf, (atticTop - hall) * 0.5f, halfLength)));

            const float rail = RailHeight - UnderRoof;
            output.Add(Box(new Vec3(0f, rail * 0.5f, (FrontZ + DeckFrontZ) * 0.5f),
                new Vec3(DeckHalfWidth, rail * 0.5f, (DeckFrontZ - FrontZ) * 0.5f)));
        }

        /// <summary>
        /// What is ridden, as boxes: a slab under each roof plane from the ridge to the eave, one more for
        /// the snow on the upper part of each, and the top of the deck's railing. StructureBuilder makes
        /// each one a BoxCollider on the Ground layer: the roof is landed on and ridden off its eaves.
        /// </summary>
        public static void Roofs(List<CliffArt.RockCollider> output)
        {
            float slope = EaveX / MathF.Cos(RoofPitch * (MathF.PI / 180f));
            for (int side = -1; side <= 1; side += 2)
            {
                output.Add(Slab(side, slope, 0f));
                output.Add(Slab(side, slope * SnowShare, SnowDeep));
            }

            float fall = DeckFall * (MathF.PI / 180f);
            var up = new Vec3(0f, MathF.Cos(fall), MathF.Sin(fall));
            float half = (DeckFrontZ - FrontZ) * 0.5f;
            output.Add(new CliffArt.RockCollider
            {
                Centre = new Vec3(0f, RailHeight, FrontZ + half) - up * SlabHalf,
                HalfSize = new Vec3(DeckHalfWidth, SlabHalf, half),
                Up = up,
                Forward = new Vec3(0f, -MathF.Sin(fall), MathF.Cos(fall))
            });
        }

        // A slab lying along one roof plane, from the ridge this far down it, its top this far over the shingles
        private static CliffArt.RockCollider Slab(int side, float length, float over)
        {
            float pitch = RoofPitch * (MathF.PI / 180f);
            var up = new Vec3(side * MathF.Sin(pitch), MathF.Cos(pitch), 0f);
            var down = new Vec3(side * MathF.Cos(pitch), -MathF.Sin(pitch), 0f);
            return new CliffArt.RockCollider
            {
                Centre = new Vec3(0f, RidgeY, (RoofFrontZ + RoofBackZ) * 0.5f) + down * (length * 0.5f) + up * (over - SlabHalf),
                HalfSize = new Vec3(length * 0.5f, SlabHalf, (RoofFrontZ - RoofBackZ) * 0.5f),
                Up = up,
                Forward = new Vec3(0f, 0f, 1f)
            };
        }

        /// <summary>The plinth's box at a given depth below the floor.</summary>
        public static CliffArt.RockCollider Plinth(float depth)
        {
            return Box(new Vec3(0f, -depth * 0.5f, 0f), new Vec3(PlinthHalfX, depth * 0.5f, PlinthHalfZ));
        }

        private static CliffArt.RockCollider Box(Vec3 centre, Vec3 halfSize)
        {
            return new CliffArt.RockCollider
            {
                Centre = centre,
                HalfSize = halfSize,
                Up = Vec3.Up,
                Forward = new Vec3(0f, 0f, 1f)
            };
        }

        #endregion

        #region Shapes

        private static void Block(ModelBuilder b, float x, float y, float z, float width, float height, float depth)
        {
            b.Push().Translate(x, y, z).Box(width, height, depth).Pop();
        }

        // A flat-sided solid: a convex outline (in order around it) swept along depth
        private static void Prism(ModelBuilder b, Vec3[] outline, Vec3 depth)
        {
            int n = outline.Length;
            Vec3 centre = Vec3.Zero;
            for (int i = 0; i < n; i++) centre = centre + outline[i];
            centre = centre * (1f / n) + depth * 0.5f;

            for (int i = 1; i < n - 1; i++)
            {
                b.Triangle(outline[0], outline[i], outline[i + 1], depth * -1f);
                b.Triangle(outline[0] + depth, outline[i] + depth, outline[i + 1] + depth, depth);
            }
            for (int i = 0; i < n; i++)
            {
                Vec3 a = outline[i];
                Vec3 c = outline[(i + 1) % n];
                Vec3 outward = (a + c) * 0.5f + depth * 0.5f - centre;
                b.Triangle(a, c, c + depth, outward);
                b.Triangle(a, c + depth, a + depth, outward);
            }
        }

        #endregion
    }
}
