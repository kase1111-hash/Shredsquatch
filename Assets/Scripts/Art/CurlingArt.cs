using System;

namespace Shredsquatch.Art
{
    /// <summary>
    /// The curling on the lake: the sheet with its rings, boards and bunting, the stones, the brooms, the mat a
    /// rider steps off on and the sign with the big stone on it. The sheet's model runs along +z from the thrower's
    /// end, y 0 being the lake's ice; its measures are the caller's (CurlingRink), so that what is drawn is
    /// what is played on.
    /// </summary>
    public static class CurlingArt
    {
        /// <summary>The parts of a stone: its granite, and the coloured top and handle that say whose it is.</summary>
        public const string GranitePart = "Granite", ColourPart = "Colour";

        /// <summary>The playing ice lies this high over the lake's, clear of it from far away too.</summary>
        public const float SheetHeight = 0.05f;

        /// <summary>How high a stone's body is, and its handle on top of it.</summary>
        public const float StoneHeight = 0.21f, HandleHeight = 0.13f;

        /// <summary>The player's gold and the Keeper's red: told apart by their brightness too.</summary>
        public static readonly ArtColor Gold = new ArtColor(1.00f, 0.79f, 0.16f);
        public static readonly ArtColor Red = new ArtColor(0.82f, 0.13f, 0.15f);

        /// <summary>The outer ring and the inner one.</summary>
        public static readonly ArtColor RingBlue = new ArtColor(0.16f, 0.44f, 0.86f);
        public static readonly ArtColor RingTeal = new ArtColor(0.10f, 0.66f, 0.62f);

        private static readonly ArtColor SheetIce = new ArtColor(0.84f, 0.90f, 0.96f);
        private static readonly ArtColor Wood = new ArtColor(0.62f, 0.41f, 0.23f);
        private static readonly ArtColor Granite = new ArtColor(0.47f, 0.50f, 0.55f);
        private static readonly ArtColor Rubber = new ArtColor(0.13f, 0.14f, 0.17f);
        private static readonly ArtColor Bristle = new ArtColor(0.98f, 0.93f, 0.78f);
        private static readonly ArtColor Cream = new ArtColor(1.00f, 0.96f, 0.85f);
        private static readonly ArtColor MatBlue = new ArtColor(0.13f, 0.35f, 0.72f);

        private const int RingSides = 48;
        private const float BoardWidth = 0.12f, BoardHeight = 0.16f;

        /// <summary>
        /// The sheet: white ice raised a little, the rings in it (cut in, not laid on, so nothing flickers), the
        /// lines, a low board round it and bunting behind the rings.
        /// </summary>
        public static ArtModel Sheet(float length, float halfWidth, float releaseZ, float teeZ, float outer, float second, float third, float button, float hackZ)
        {
            var b = new ModelBuilder("CurlingSheet");
            const float y = SheetHeight;
            float before = teeZ - halfWidth, behind = teeZ + halfWidth;

            b.Paint("Ice", SheetIce, 0.75f);
            Flat(b, -halfWidth, 0f, halfWidth, before, y);
            Flat(b, -halfWidth, behind, halfWidth, length, y);
            for (int i = 0; i < RingSides; i++)
            {
                Rim(i, out float ax, out float az);
                Rim(i + 1, out float bx, out float bz);
                float ka = halfWidth / MathF.Max(MathF.Abs(ax), MathF.Abs(az)), kb = halfWidth / MathF.Max(MathF.Abs(bx), MathF.Abs(bz));
                Quad(b, new Vec3(ax * outer, y, teeZ + az * outer), new Vec3(ax * ka, y, teeZ + az * ka),
                    new Vec3(bx * kb, y, teeZ + bz * kb), new Vec3(bx * outer, y, teeZ + bz * outer));
            }
            Ring(b, teeZ, y, second, third);
            Ring(b, teeZ, y, button, 0f);

            b.Paint("Outer", RingBlue, 0.7f);
            Ring(b, teeZ, y, outer, second);
            // The lines: where a stone is let go, and down the middle to the rings
            const float line = y + 0.008f;
            Flat(b, -halfWidth, releaseZ + 0.30f, halfWidth, releaseZ + 0.40f, line);
            Flat(b, -0.025f, releaseZ + 0.40f, 0.025f, teeZ - outer, line);

            b.Paint("Inner", RingTeal, 0.7f);
            Ring(b, teeZ, y, third, button);

            // What a thrower pushes off from
            b.Paint("Hack", Rubber, 0.2f);
            for (int side = -1; side <= 1; side += 2)
            {
                b.Push().Translate(side * 0.16f, y, hackZ).RotateX(-14f).Translate(0f, 0.04f, 0f).Box(0.13f, 0.08f, 0.26f).Pop();
            }

            b.Paint("Board", Wood, 0.2f).Texture(ArtTexture.Wood);
            for (int side = -1; side <= 1; side += 2)
            {
                b.Push().Translate(side * (halfWidth + BoardWidth * 0.5f), BoardHeight * 0.5f - 0.03f, length * 0.5f)
                    .Box(BoardWidth, BoardHeight + 0.06f, length).Pop();
            }
            b.Push().Translate(0f, BoardHeight * 0.5f - 0.03f, length + BoardWidth * 0.5f).Box(2f * (halfWidth + BoardWidth), BoardHeight + 0.06f, BoardWidth).Pop();

            Bunting(b, halfWidth + 0.35f, length, before - 1f);
            return b.Build();
        }

        // Four poles round the far end with small flags on a string between them, gold and red by turns
        private static void Bunting(ModelBuilder b, float x, float far, float near)
        {
            const float top = 1.75f, sag = 0.34f;
            var feet = new[] { new Vec3(-x, 0f, near), new Vec3(-x, 0f, far + 0.45f), new Vec3(x, 0f, far + 0.45f), new Vec3(x, 0f, near) };
            for (int i = 0; i < feet.Length; i++)
            {
                b.Tube(feet[i] + new Vec3(0f, -0.1f, 0f), feet[i] + new Vec3(0f, top + 0.08f, 0f), 0.035f, 0.03f, 6, false, true);
            }

            for (int span = 0; span + 1 < feet.Length; span++)
            {
                Vec3 from = feet[span], to = feet[span + 1];
                Vec3 along = to - from;
                int flags = Math.Max(4, (int)(along.Length / 0.52f));
                Vec3 face = Vec3.Cross(Vec3.Up, along).Normalized();
                for (int i = 0; i < flags; i++)
                {
                    float t0 = (i + 0.12f) / flags, t1 = (i + 0.88f) / flags, mid = (t0 + t1) * 0.5f;
                    bool gold = (i & 1) == 0;
                    b.Paint(gold ? "FlagGold" : "FlagRed", gold ? Gold : Red, 0.2f);
                    Vec3 a = Hung(from, along, t0, top, sag), c = Hung(from, along, t1, top, sag);
                    Vec3 tip = Hung(from, along, mid, top, sag) + new Vec3(0f, -0.30f, 0f);
                    b.Triangle(a, c, tip, face);
                    b.Triangle(a, c, tip, face * -1f);
                }
            }
        }

        private static Vec3 Hung(Vec3 from, Vec3 along, float t, float top, float sag)
        {
            return from + along * t + new Vec3(0f, top - 4f * sag * t * (1f - t), 0f);
        }

        /// <summary>A stone standing on y 0: a band of granite, its top and handle in its side's colour.</summary>
        public static ArtModel Stone(bool gold, float radius)
        {
            var b = new ModelBuilder(gold ? "CurlingStoneGold" : "CurlingStoneRed");
            AddStone(b, gold ? Gold : Red, radius);
            return b.Build();
        }

        private static void AddStone(ModelBuilder b, ArtColor colour, float r)
        {
            const int sides = 14;
            b.Paint(GranitePart, Granite, 0.55f).Soft(40f);
            b.Tube(new Vec3(0f, 0f, 0f), new Vec3(0f, 0.045f, 0f), r * 0.72f, r * 0.96f, sides, false, false);
            b.Tube(new Vec3(0f, 0.045f, 0f), new Vec3(0f, 0.140f, 0f), r * 0.96f, r, sides, false, false);
            b.Tube(new Vec3(0f, 0.140f, 0f), new Vec3(0f, 0.185f, 0f), r, r * 0.90f, sides, false, false);

            b.Paint(ColourPart, colour, 0.6f).Soft(40f);
            b.Tube(new Vec3(0f, 0.185f, 0f), new Vec3(0f, StoneHeight, 0f), r * 0.90f, r * 0.74f, sides, false, true);

            // The handle: a foot, and a grip that reaches back over the stone
            b.Tube(new Vec3(0f, StoneHeight - 0.01f, 0.05f), new Vec3(0f, StoneHeight + HandleHeight - 0.03f, 0.06f), 0.030f, 0.026f, 6, false, false);
            b.Tube(new Vec3(0f, StoneHeight + HandleHeight - 0.03f, 0.075f), new Vec3(0f, StoneHeight + HandleHeight - 0.015f, -0.13f), 0.030f, 0.026f, 6);
        }

        /// <summary>One of the dots that show the way a stone will go, for its colour: bright on the ice in any light.</summary>
        public static ArtModel WayDot()
        {
            var b = new ModelBuilder("CurlingWay");
            b.Paint("Way", new ArtColor(1f, 0.50f, 0.10f), new ArtColor(0.45f, 0.20f, 0.02f), 0.2f);
            b.Triangle(new Vec3(-0.06f, 0f, 0f), new Vec3(0f, 0f, 0.1f), new Vec3(0.06f, 0f, 0f), Vec3.Up);
            return b.Build();
        }

        /// <summary>
        /// A broom held at the origin: its handle runs along y, below to the head on the ice (below metres
        /// down) and a little above.
        /// </summary>
        public static ArtModel Broom(bool gold, float below)
        {
            var b = new ModelBuilder(gold ? "CurlingBroomGold" : "CurlingBroomRed");
            b.Paint("Handle", gold ? Gold : Red, 0.4f);
            b.Tube(new Vec3(0f, 0.26f, 0f), new Vec3(0f, 0.09f - below, 0f), 0.018f, 0.018f, 6);
            b.Push().Translate(0f, 0.075f - below, 0f).Box(0.30f, 0.05f, 0.10f).Pop();
            b.Paint("Bristles", Bristle, 0.1f);
            b.Push().Translate(0f, -below, 0f).TaperedBox(0.32f, 0.12f, 0.05f, 0.28f, 0.09f).Pop();
            return b.Build();
        }

        /// <summary>
        /// The mat across the way: a blue carpet with a big gold arrow round to the sheet and stones for a border,
        /// from z 0 down to length, the arrow pointing to toX (+1 or -1).
        /// </summary>
        public static ArtModel Mat(float halfWidth, float length, int toX)
        {
            var b = new ModelBuilder("CurlingMat" + (toX < 0 ? "Left" : "Right"));
            const float edge = 0.28f;
            b.Paint("Edge", Cream, 0.1f);
            b.Push().Translate(0f, 0.015f, length * 0.5f).Box(2f * halfWidth, 0.07f, length).Pop();
            b.Paint("Carpet", MatBlue, 0.1f);
            b.Push().Translate(0f, 0.035f, length * 0.5f).Box(2f * (halfWidth - edge), 0.07f, length - 2f * edge).Pop();

            b.Paint("Arrow", Gold, 0.15f);
            const float y = 0.07f + PropArt.DecalLift;
            float mid = length * 0.5f, s = toX < 0 ? -1f : 1f;
            Vec3 P(float x, float z) => new Vec3(s * x, y, mid + z);
            Quad(b, P(-1.9f, -0.38f), P(-1.9f, 0.38f), P(0.6f, 0.38f), P(0.6f, -0.38f));
            b.Triangle(P(0.6f, -1.05f), P(0.6f, 1.05f), P(2.1f, 0f), Vec3.Up);
            return b.Build();
        }

        /// <summary>
        /// The sign over the way in: two timber posts, a red board with the word on both faces, snow on its top
        /// and a stone as big as a barrel standing on it. The word faces -z, up the lake.
        /// </summary>
        public static ArtModel Sign(string word)
        {
            var b = new ModelBuilder("CurlingSign");
            const float cell = 0.15f, boardY = 2.35f, boardHeight = 1.15f, depth = 0.10f;
            float width = PropArt.TextWidth(word, cell) + 0.7f;

            b.Paint("Post", Wood, 0.15f).Texture(ArtTexture.Wood);
            for (int side = -1; side <= 1; side += 2)
            {
                b.Push().Translate(side * (width * 0.5f - 0.3f), 1.25f, 0.09f).Box(0.16f, 3.1f, 0.16f).Pop();
            }

            b.Paint("Board", Red, 0.3f);
            b.Push().Translate(0f, boardY, 0f).Box(width, boardHeight, depth).Pop();

            b.Paint("Letters", Cream, Cream.Scaled(0.15f), 0.3f);
            b.Push().Translate(0f, boardY, 0f);
            PropArt.BlockText(b, word, cell, -depth * 0.5f - PropArt.DecalLift);
            b.RotateY(180f);
            PropArt.BlockText(b, word, cell, -depth * 0.5f - PropArt.DecalLift);
            b.Pop();
            b.Push().Translate(0f, boardY + boardHeight * 0.5f + 0.03f, 0f).Box(width + 0.08f, 0.08f, 0.24f).Pop();

            b.Push().Translate(0f, boardY + boardHeight * 0.5f + 0.07f, 0f).Scale(3.2f);
            AddStone(b, Gold, 0.22f);
            b.Pop();
            return b.Build();
        }

        private static void Rim(int i, out float x, out float z)
        {
            float a = 2f * MathF.PI * i / RingSides;
            x = MathF.Sin(a);
            z = MathF.Cos(a);
        }

        private static void Ring(ModelBuilder b, float teeZ, float y, float outer, float inner)
        {
            for (int i = 0; i < RingSides; i++)
            {
                Rim(i, out float ax, out float az);
                Rim(i + 1, out float bx, out float bz);
                var oa = new Vec3(ax * outer, y, teeZ + az * outer);
                var ob = new Vec3(bx * outer, y, teeZ + bz * outer);
                if (inner <= 0f)
                {
                    b.Triangle(new Vec3(0f, y, teeZ), oa, ob, Vec3.Up);
                    continue;
                }
                Quad(b, new Vec3(ax * inner, y, teeZ + az * inner), oa, ob, new Vec3(bx * inner, y, teeZ + bz * inner));
            }
        }

        private static void Flat(ModelBuilder b, float minX, float minZ, float maxX, float maxZ, float y)
        {
            Quad(b, new Vec3(minX, y, minZ), new Vec3(minX, y, maxZ), new Vec3(maxX, y, maxZ), new Vec3(maxX, y, minZ));
        }

        private static void Quad(ModelBuilder b, Vec3 a, Vec3 c, Vec3 d, Vec3 e)
        {
            b.Triangle(a, c, d, Vec3.Up);
            b.Triangle(a, d, e, Vec3.Up);
        }
    }
}
