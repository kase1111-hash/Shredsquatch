using System;
using System.Collections.Generic;
using Shredsquatch.Terrain;

namespace Shredsquatch.Art
{
    /// <summary>
    /// The snowed-in A-frame under a cabin drift (StructureLayout places it, StructureBuilder
    /// builds it). Its ridge runs across the heading and is the drift's lip, so the uphill half
    /// of the cabin lies buried in the drift. What shows is the downhill half: a 60 degree roof
    /// of snow down to an eave at floor level, two half-gables with a warm window each, a
    /// stovepipe, a woodpile and, below the floor, a stone plinth (BuildPlinth, scaled by
    /// StructureBuilder down to the snow).
    /// Built in the cabin root's space: origin on the drift's entry edge, +Z the launch heading,
    /// the ridge at (0, YLip, ZLip). The solids keep StructureLayout's promise: walls and plinth
    /// stand between the lip and the downhill eave, within RoofHalfWidth, below the roof plane,
    /// so nothing solid rises above the drift or the roof and nothing stands past the eave.
    /// </summary>
    public static class CabinArt
    {
        public const int Variants = StructureLayout.Variants;
        public const string WindowPart = "windows";

        public const float ZLip = (float)StructureLayout.CabinZLip;
        public const float YLip = (float)StructureLayout.CabinYLip;
        public const float Eave = (float)StructureLayout.CabinEave;
        public const float EaveZ = ZLip + Eave;          // the downhill eave
        public const float RoofHalfWidth = (float)StructureLayout.CabinRoofHalfWidth;
        public const float DeckAngle = (float)StructureLayout.CabinAngle;

        // The roof planes fall 60 degrees from the ridge; the downhill eave comes down to the floor
        public const float RoofPitch = 60f;
        public const float RoofTan = 1.7320508f;         // tan 60
        public const float FloorY = YLip - Eave * RoofTan;

        // The half-gables' outer faces stand at the deck's edges
        public const float GableX = (float)(StructureLayout.CabinWidth * 0.5);
        public const float GableThickness = 0.3f;
        private const float GableSunk = 0.12f;          // its edge lies this far under the roof's top, in the snow

        // Solids keep this far under the roof plane. The walls are columns this long down each
        // half-gable, each as high as the roof at its downhill end allows.
        public const float SolidClearance = 0.05f;
        public const float WallStep = 0.5f;

        // The plinth: under the downhill half from the lip to just behind the eave line, its top
        // on the floor, reaching PlinthBelowSnow under the lowest snow along the eave
        public const float PlinthSetBack = 0.2f;
        public const float PlinthLength = Eave - PlinthSetBack;
        public const float PlinthCentreZ = ZLip + PlinthLength * 0.5f;
        public const float PlinthBelowSnow = 0.3f;
        public const float MinPlinthDepth = 0.3f;

        // The roof the rider slides on: a slab whose top lies on the downhill roof plane. It starts
        // a little way down from the ridge so that its uphill end stays under the drift's sides.
        public const float RoofSlabStart = 0.25f;
        public const float RoofSlabThickness = 0.3f;

        // The stovepipe stands beside the 8 m deck, not on it, a metre below the ridge
        public const float StovepipeX = 3.85f;
        public const float StovepipeRadius = 0.12f;

        /// <summary>Across the heading, where the snow is sampled along the downhill eave (at EaveZ).</summary>
        public static readonly float[] EaveSampleX = { -RoofHalfWidth, -RoofHalfWidth * 0.5f, 0f, RoofHalfWidth * 0.5f, RoofHalfWidth };

        // Palette (the window glass and the stone are the lodge's)
        private static readonly ArtColor Timber = new ArtColor(0.62f, 0.40f, 0.22f);    // PropArt's timber
        private static readonly ArtColor Trim = new ArtColor(0.24f, 0.17f, 0.12f);      // ArtLibrary's dark bark
        private static readonly ArtColor Snow = new ArtColor(0.95f, 0.97f, 1.00f);
        private static readonly ArtColor Steel = new ArtColor(0.20f, 0.23f, 0.27f);     // ArtLibrary's dark steel

        private static int Wrap(int variant)
        {
            return ((variant % Variants) + Variants) % Variants;
        }

        /// <summary>The downhill roof plane's height at z (from the ridge at ZLip to the eave at EaveZ).</summary>
        public static float RoofY(float z)
        {
            return YLip - RoofTan * (z - ZLip);
        }

        /// <summary>
        /// How deep the plinth must reach below the floor to stand PlinthBelowSnow under the lowest
        /// snow along the downhill eave (that height in the cabin's frame). Never less than
        /// MinPlinthDepth, so a cabin on a crest still has a plinth, buried.
        /// </summary>
        public static float PlinthDepth(float lowestEaveSnow)
        {
            return Math.Max(MinPlinthDepth, FloorY - (lowestEaveSnow - PlinthBelowSnow));
        }

        #region Model

        public static ArtModel Build(int variant)
        {
            variant = Wrap(variant);
            var b = new ModelBuilder("Cabin" + variant);

            for (int side = -1; side <= 1; side += 2)
            {
                Gable(b, side);
            }

            Roof(b);
            Stovepipe(b, variant == 1 ? -1 : 1);

            // Variant 0 stacks its wood on the left, 1 on the right, 2 on both sides
            if (variant != 1) Woodpile(b, -1);
            if (variant != 0) Woodpile(b, 1);

            return b.Build();
        }

        /// <summary>The plinth, one unit deep (y from -1 to 0), centred on (0, FloorY, PlinthCentreZ) when placed.</summary>
        public static ArtModel BuildPlinth()
        {
            var b = new ModelBuilder("CabinPlinth");
            b.Paint("stone", LodgeArt.Stone).Texture(ArtTexture.Rock);
            Block(b, 0f, -0.5f, 0f, RoofHalfWidth * 2f, 1f, PlinthLength);
            return b.Build();
        }

        // A half-gable: the right triangle under the downhill roof, in timber with dark battens and
        // a window. The gable's top edge runs into the roof's snow, which hides it.
        private static void Gable(ModelBuilder b, int side)
        {
            float x = side * GableX;
            b.Paint("timber", Timber).Texture(ArtTexture.Wood);
            b.Grain(0f, 1f, 0f);        // upright boards, as the battens over them
            Prism(b, new[] { new Vec3(x, FloorY, ZLip), new Vec3(x, YLip - GableSunk, ZLip), new Vec3(x, FloorY, EaveZ - GableSunk / RoofTan) },
                new Vec3(-side * GableThickness, 0f, 0f));
            b.GrainAsDrawn();

            b.Paint("trim", Trim).Texture(ArtTexture.Wood);
            float[] battens = { 0.12f, 1.3f, 1.85f };
            for (int i = 0; i < battens.Length; i++)
            {
                float z = ZLip + battens[i];
                float height = RoofY(z + 0.04f) - 0.72f - FloorY;   // up to the underside of the roof
                if (height < 0.25f) continue;
                Block(b, x + side * 0.02f, FloorY + height * 0.5f, z, 0.04f, height, 0.08f);
            }

            float wy = FloorY + 1.5f;
            float wz = ZLip + 0.7f;
            b.Paint(WindowPart, LodgeArt.WindowColor, LodgeArt.WindowGlow);
            Block(b, x + side * 0.02f, wy, wz, 0.04f, 1.0f, 0.8f);
            b.Paint("trim", Trim).Texture(ArtTexture.Wood);
            Block(b, x + side * 0.04f, wy + 0.54f, wz, 0.06f, 0.08f, 0.96f);
            Block(b, x + side * 0.04f, wy - 0.54f, wz, 0.06f, 0.08f, 0.96f);
            Block(b, x + side * 0.04f, wy, wz + 0.44f, 0.06f, 1.16f, 0.08f);
            Block(b, x + side * 0.04f, wy, wz - 0.44f, 0.06f, 1.16f, 0.08f);
            Block(b, x + side * 0.045f, wy, wz, 0.05f, 1.0f, 0.05f);
            Block(b, x + side * 0.045f, wy, wz, 0.05f, 0.05f, 0.8f);
        }

        // The downhill roof: snow on dark boards from the ridge to the eave, edged with dark boards
        private static void Roof(ModelBuilder b)
        {
            float slope = Eave / MathF.Cos(RoofPitch * (MathF.PI / 180f));

            // In here local Z runs down the roof from the ridge and local Y is its outward normal
            b.Push().Translate(0f, YLip, ZLip).RotateX(RoofPitch);
            b.Paint("snow", Snow);
            Block(b, 0f, -0.125f, slope * 0.5f, RoofHalfWidth * 2f, 0.25f, slope);
            b.Paint("trim", Trim).Texture(ArtTexture.Wood);
            Block(b, 0f, -0.3f, slope * 0.5f, RoofHalfWidth * 2f, 0.1f, slope);
            Block(b, RoofHalfWidth + 0.03f, -0.2f, slope * 0.5f, 0.06f, 0.4f, slope + 0.06f);
            Block(b, -RoofHalfWidth - 0.03f, -0.2f, slope * 0.5f, 0.06f, 0.4f, slope + 0.06f);
            Block(b, 0f, -0.2f, slope + 0.03f, RoofHalfWidth * 2f + 0.12f, 0.4f, 0.06f);
            b.Pop();
        }

        // A stovepipe with a conical hat, rising through the roof beside the deck. Drawn only:
        // StructureBuilder gives it no collider.
        private static void Stovepipe(ModelBuilder b, int side)
        {
            float x = side * StovepipeX;
            float z = ZLip + 1f / RoofTan;
            float y = YLip - 1f;
            b.Paint("steel", Steel);
            b.Tube(new Vec3(x, y - 0.4f, z), new Vec3(x, y + 1.4f, z), StovepipeRadius, StovepipeRadius, 8);
            b.Tube(new Vec3(x, y + 1.4f, z), new Vec3(x, y + 1.62f, z), 0.24f, 0.05f, 8);
        }

        // Split logs stacked on the plinth's ledge beside a gable, under the roof's overhang, with
        // snow on top: dark bark round light cut ends
        private static void Woodpile(ModelBuilder b, int side)
        {
            const float z0 = ZLip + 0.4f;
            const float z1 = ZLip + 1.7f;
            const float r = 0.08f;
            const float rise = 0.155f;

            for (int row = 0; row < 3; row++)
            {
                for (int col = 0; col < 2; col++)
                {
                    float x = side * (GableX + 0.11f + col * 0.17f);
                    float y = FloorY + r + row * rise;
                    float shift = (row + col) % 2 == 0 ? 0f : 0.05f;   // ragged ends
                    b.Paint("trim", Trim).Texture(ArtTexture.Wood).Tube(new Vec3(x, y, z0 + shift + 0.02f), new Vec3(x, y, z1 + shift - 0.02f), r, r, 6, false, false);
                    b.Paint("timber", Timber).Texture(ArtTexture.Wood).Tube(new Vec3(x, y, z0 + shift), new Vec3(x, y, z1 + shift), r * 0.9f, r * 0.9f, 6);
                }
            }

            b.Paint("snow", Snow);
            Block(b, side * (GableX + 0.195f), FloorY + 2f * r + 2f * rise + 0.03f, (z0 + z1) * 0.5f + 0.025f, 0.36f, 0.06f, z1 - z0 - 0.05f);
        }

        #endregion

        #region Solids

        /// <summary>
        /// The walls as boxes in the cabin's space: each half-gable as a row of WallStep columns
        /// from the lip to the plinth's end, each under the roof plane at its downhill end, so
        /// with the roof slab over them they fill the gable to within a third of a metre.
        /// StructureBuilder makes each one a BoxCollider tagged Rock on the Obstacles layer, so
        /// riding into the cabin from the side is a crash. The plinth is separate (Plinth).
        /// </summary>
        public static void Walls(List<CliffArt.RockCollider> output)
        {
            for (int side = -1; side <= 1; side += 2)
            {
                float x = side * (GableX - GableThickness * 0.5f);
                for (int k = 0; k * WallStep < PlinthLength; k++)
                {
                    float z0 = k * WallStep;
                    float z1 = Math.Min(z0 + WallStep, PlinthLength);
                    output.Add(Box(x, GableThickness, FloorY, RoofY(ZLip + z1) - SolidClearance, ZLip + z0, ZLip + z1));
                }
            }
        }

        /// <summary>The plinth's box at a given depth below the floor (Rock on Obstacles, like the walls).</summary>
        public static CliffArt.RockCollider Plinth(float depth)
        {
            return Box(0f, RoofHalfWidth * 2f, FloorY - depth, FloorY, ZLip, ZLip + PlinthLength);
        }

        /// <summary>
        /// The roof the rider slides on (untagged, on the Ground layer): a slab whose top face
        /// lies on the downhill roof plane, from RoofSlabStart below the ridge to the eave. A rider
        /// too slow to launch rolls over the ridge onto it and slides off rather than falling
        /// into the cabin.
        /// </summary>
        public static CliffArt.RockCollider RoofSlab()
        {
            float pitch = RoofPitch * (MathF.PI / 180f);
            var up = new Vec3(0f, MathF.Cos(pitch), MathF.Sin(pitch));
            var down = new Vec3(0f, -MathF.Sin(pitch), MathF.Cos(pitch));
            float length = Eave / MathF.Cos(pitch) - RoofSlabStart;
            var ridge = new Vec3(0f, YLip, ZLip);

            return new CliffArt.RockCollider
            {
                Centre = ridge + down * (RoofSlabStart + length * 0.5f) - up * (RoofSlabThickness * 0.5f),
                HalfSize = new Vec3(RoofHalfWidth, RoofSlabThickness * 0.5f, length * 0.5f),
                Up = up,
                Forward = down
            };
        }

        private static CliffArt.RockCollider Box(float x, float width, float y0, float y1, float z0, float z1)
        {
            return new CliffArt.RockCollider
            {
                Centre = new Vec3(x, (y0 + y1) * 0.5f, (z0 + z1) * 0.5f),
                HalfSize = new Vec3(width * 0.5f, (y1 - y0) * 0.5f, (z1 - z0) * 0.5f),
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
