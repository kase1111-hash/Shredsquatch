using System;
using System.Collections.Generic;
using Shredsquatch.Terrain;

namespace Shredsquatch.Art
{
    /// <summary>
    /// What tells a rider where the ice holds (LakeLayout.PolesInRect, SignsInRect), and the reeds of the shore.
    /// Orange poles with a triangle stand above thin ice, blue ones with a square either side of a way through; the
    /// boards carry the same two shapes over their words, for who cannot read them yet. Colour and shape both say
    /// it, and both glow enough to be read at night. Nothing here is solid. No UnityEngine.
    /// </summary>
    public static class LakeMarkArt
    {
        public const string ThinPart = "LakeOrange", GatePart = "LakeBlue", FacePart = "LakeSignFace", InkPart = "LakeSignInk";
        public const string ReedPart = "LakeReed", ReedHeadPart = "LakeReedHead";

        public const string AheadWords = "THIN ICE AHEAD", ThinWords = "THIN ICE", SpeedWords = "KEEP YOUR SPEED";

        /// <summary>How high a pole stands over the ice (m), and the most triangles a pole and a clump of reeds have.</summary>
        public const float PoleHeight = 2.1f;
        public const int MaxPoleTriangles = 24, MaxReedTriangles = 44;

        /// <summary>How many shapes of reeds there are.</summary>
        public const int ReedVariants = 4;

        private static readonly ArtColor Orange = new ArtColor(1.00f, 0.42f, 0.06f), OrangeGlow = new ArtColor(0.42f, 0.15f, 0.01f);
        private static readonly ArtColor Blue = new ArtColor(0.10f, 0.36f, 0.95f), BlueGlow = new ArtColor(0.03f, 0.13f, 0.42f);
        private static readonly ArtColor Face = new ArtColor(1.00f, 0.93f, 0.62f), FaceGlow = new ArtColor(0.30f, 0.27f, 0.15f);
        private static readonly ArtColor Ink = new ArtColor(0.07f, 0.09f, 0.13f);
        private static readonly ArtColor Reed = new ArtColor(0.76f, 0.62f, 0.34f), ReedHead = new ArtColor(0.36f, 0.22f, 0.13f);

        private const float Cell = 0.115f;          // one square of a letter
        private const float BoardHeight = 0.92f, BoardY = 1.75f;

        private static readonly ArtModel[] Poles = new ArtModel[2];
        private static readonly ArtModel[] Signs = new ArtModel[3];
        private static readonly ArtModel[] Clumps = new ArtModel[ReedVariants];

        /// <summary>A chunk's poles and signs merged, in the space of the chunk centred on (originX, originZ).</summary>
        public static ArtModel Build(List<LakePole> poles, List<LakeSign> signs, double originX, double originZ, Func<float, float, float> ground)
        {
            var into = new ArtModel { Name = "LakeMarks" };
            for (int i = 0; poles != null && i < poles.Count; i++)
            {
                float x = (float)(poles[i].X - originX), z = (float)(poles[i].Z - originZ);
                LakeArtKit.Merge(into, Pole(poles[i].Kind), new Vec3(x, ground(x, z), z), 0f);
            }
            for (int i = 0; signs != null && i < signs.Count; i++)
            {
                float x = (float)(signs[i].X - originX), z = (float)(signs[i].Z - originZ);
                LakeArtKit.Merge(into, Sign(signs[i].Kind), new Vec3(x, ground(x, z), z), 0f);
            }
            return into;
        }

        /// <summary>A chunk's reeds merged. light leaves out the clumps marked Extra.</summary>
        public static ArtModel BuildReeds(List<LakeReeds> reeds, double originX, double originZ, Func<float, float, float> ground, bool light)
        {
            var into = new ArtModel { Name = "LakeReeds" };
            for (int i = 0; reeds != null && i < reeds.Count; i++)
            {
                LakeReeds at = reeds[i];
                if (light && at.Extra) continue;
                float x = (float)(at.X - originX), z = (float)(at.Z - originZ);
                int from = into.Parts.Count == 0 ? 0 : into.Parts[0].Vertices.Count, headsFrom = into.Parts.Count < 2 ? 0 : into.Parts[1].Vertices.Count;
                LakeArtKit.Merge(into, Reeds(at.Variant), Vec3.Zero, at.Yaw);
                var foot = new Vec3(x, ground(x, z), z);
                Grow(into.Parts[0], from, at.Size, foot);
                Grow(into.Parts[1], headsFrom, at.Size, foot);
            }
            return into;
        }

        private static void Grow(ArtPart part, int from, float size, Vec3 foot)
        {
            for (int i = from; i < part.Vertices.Count; i++) part.Vertices[i] = part.Vertices[i] * size + foot;
        }

        /// <summary>One pole, its flag out to +X and seen from both sides: a triangle over thin ice, a square at a gate.</summary>
        public static ArtModel Pole(LakePoleKind kind)
        {
            int index = kind == LakePoleKind.Gate ? 1 : 0;
            if (Poles[index] != null) return Poles[index];

            var b = new ModelBuilder("LakePole" + kind);
            if (index == 0) b.Paint(ThinPart, Orange, OrangeGlow, 0.3f);
            else b.Paint(GatePart, Blue, BlueGlow, 0.3f);
            b.Tube(new Vec3(0f, -0.1f, 0f), new Vec3(0f, PoleHeight, 0f), 0.05f, 0.04f, 5, false, true);
            Vec3 top = new Vec3(0f, PoleHeight - 0.04f, 0f), foot = new Vec3(0f, PoleHeight - 0.70f, 0f);
            for (int side = -1; side <= 1; side += 2)
            {
                var way = new Vec3(0f, 0f, side);
                if (index == 0)
                {
                    b.Triangle(top, foot, new Vec3(0.95f, PoleHeight - 0.37f, 0f), way);
                    continue;
                }
                var out1 = new Vec3(0.68f, 0f, 0f);
                b.Triangle(top, foot, foot + out1, way);
                b.Triangle(top, foot + out1, top + out1, way);
            }
            return Poles[index] = b.Build();
        }

        /// <summary>What a sign says.</summary>
        public static string Words(LakeSignKind kind)
        {
            switch (kind)
            {
                case LakeSignKind.Ahead: return AheadWords;
                case LakeSignKind.KeepSpeed: return SpeedWords;
                default: return ThinWords;
            }
        }

        /// <summary>A sign's board from side to side (m).</summary>
        public static float SignWidth(LakeSignKind kind) => PropArt.TextWidth(Words(kind), Cell) + 0.5f;

        /// <summary>One sign, facing up the hill (-Z): a pale board on two orange or blue posts, and over it the pole's own shape, big.</summary>
        public static ArtModel Sign(LakeSignKind kind)
        {
            int index = Math.Min(Signs.Length - 1, Math.Max(0, (int)kind));
            if (Signs[index] != null) return Signs[index];

            bool speed = kind == LakeSignKind.KeepSpeed;
            float width = SignWidth(kind);
            var b = new ModelBuilder("LakeSign" + kind);
            var uphill = new Vec3(0f, 0f, -1f);

            if (speed) b.Paint(GatePart, Blue, BlueGlow, 0.3f);
            else b.Paint(ThinPart, Orange, OrangeGlow, 0.3f);
            for (int side = -1; side <= 1; side += 2)
            {
                float x = side * (width * 0.5f - 0.28f);
                b.Tube(new Vec3(x, -0.2f, 0.09f), new Vec3(x, BoardY + BoardHeight * 0.5f + 0.12f, 0.09f), 0.065f, 0.065f, 5, false, true);
            }
            b.Push().Translate(0f, BoardY, 0.02f).Box(width + 0.16f, BoardHeight + 0.16f, 0.06f).Pop();

            // The shape over the board: a square with two chevrons on, for speed; a triangle with a mark in it, for thin ice
            float foot = BoardY + BoardHeight * 0.5f + 0.14f;
            const float mark = -0.01f - PropArt.DecalLift;
            if (speed) b.Push().Translate(0f, foot + 0.5f, 0.02f).Box(1f, 1f, 0.06f).Pop();
            else Plate(b, foot, 1.3f, 1.12f, 0.05f, -0.01f);

            b.Paint(FacePart, Face, FaceGlow, 0.3f);
            b.Push().Translate(0f, BoardY, 0f).Box(width, BoardHeight, 0.06f).Pop();
            if (speed)
            {
                for (int i = 0; i < 2; i++)
                {
                    float y = foot + 0.22f + i * 0.34f;
                    for (int side = -1; side <= 1; side += 2)
                    {
                        Vec3 mid = new Vec3(0f, y + 0.27f, mark), wing = new Vec3(side * 0.32f, y, mark), thick = new Vec3(0f, -0.17f, 0f);
                        b.Triangle(mid, wing, wing + thick, uphill);
                        b.Triangle(mid, wing + thick, mid + thick, uphill);
                    }
                }
            }

            b.Paint(InkPart, Ink, 0.3f);
            if (!speed)
            {
                b.Triangle(new Vec3(-0.085f, foot + 0.78f, mark), new Vec3(0.085f, foot + 0.78f, mark), new Vec3(0.045f, foot + 0.36f, mark), uphill);
                b.Triangle(new Vec3(-0.085f, foot + 0.78f, mark), new Vec3(0.045f, foot + 0.36f, mark), new Vec3(-0.045f, foot + 0.36f, mark), uphill);
                b.Push().Translate(0f, foot + 0.2f, mark + 0.015f).Box(0.14f, 0.14f, 0.03f).Pop();
            }
            b.Push().Translate(0f, BoardY, 0f);
            PropArt.BlockText(b, Words(kind), Cell, -0.03f - PropArt.DecalLift);
            b.Pop();
            return Signs[index] = b.Build();
        }

        // A standing triangle, point up, from z to front, both faces and its edges
        private static void Plate(ModelBuilder b, float foot, float width, float height, float back, float front)
        {
            Vec3[] corner = { new Vec3(-width * 0.5f, foot, 0f), new Vec3(width * 0.5f, foot, 0f), new Vec3(0f, foot + height, 0f) };
            Vec3 f = new Vec3(0f, 0f, front), r = new Vec3(0f, 0f, back), middle = new Vec3(0f, foot + height / 3f, 0f);
            b.Triangle(corner[0] + f, corner[1] + f, corner[2] + f, new Vec3(0f, 0f, -1f));
            b.Triangle(corner[0] + r, corner[1] + r, corner[2] + r, new Vec3(0f, 0f, 1f));
            for (int i = 0; i < 3; i++)
            {
                Vec3 p = corner[i], q = corner[(i + 1) % 3], away = (p + q) * 0.5f - middle;
                b.Triangle(p + f, q + f, q + r, away);
                b.Triangle(p + f, q + r, p + r, away);
            }
        }

        /// <summary>A clump of dry reeds sticking out of the snow, two of them with a brown head.</summary>
        public static ArtModel Reeds(int variant)
        {
            variant = ((variant % ReedVariants) + ReedVariants) % ReedVariants;
            if (Clumps[variant] != null) return Clumps[variant];

            var random = new ArtRandom(431 + variant * 53);
            var b = new ModelBuilder("LakeReeds" + variant);
            const int blades = 8;
            for (int i = 0; i < blades; i++)
            {
                float a = MathF.PI * 2f * (i + random.Range(-0.3f, 0.3f)) / blades, out1 = random.Range(0.05f, 0.42f);
                float tall = random.Range(0.8f, 1.5f), lean = random.Range(0.12f, 0.42f);
                var foot = new Vec3(MathF.Sin(a) * out1, -0.08f, MathF.Cos(a) * out1);
                Vec3 top = foot + new Vec3(MathF.Sin(a) * lean, tall, MathF.Cos(a) * lean);
                b.Paint(ReedPart, Reed, 0.1f).Tube(foot, top, 0.045f, 0f, 3, false, false);
                if (i % 4 != 0) continue;
                Vec3 from = Vec3.Lerp(foot, top, 0.72f), to = Vec3.Lerp(foot, top, 0.95f);
                b.Paint(ReedHeadPart, ReedHead, 0.1f).Tube(from, to, 0.07f, 0.06f, 3, false, true);
            }
            return Clumps[variant] = b.Build();
        }
    }
}
