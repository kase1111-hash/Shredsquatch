using System;
using Shredsquatch.Core;

namespace Shredsquatch.Art
{
    /// <summary>
    /// The gloves the player can pick: a whole hand each, on the HandLeft and HandRight sockets, in place of the
    /// body's own mittens. What shows of the skin is in it too.
    /// </summary>
    /// <remarks>
    /// The right hand is modelled and the left is its mirror image. The fingers go up +Y, as the forearm does;
    /// the palm faces -Z, which is in towards the rider, with the thumb on its +X side; the middle of the hand is
    /// the origin. The body's forearm ends inside it, as wide as 3.6 cm to y 0, and a sleeve's end closes round
    /// it at y -0.038: a cuff is slimmer than that sleeve's mouth or wide enough to go over any of them.
    /// </remarks>
    public static partial class GloveArt
    {
        /// <summary>The parts by name: the glove, its cuff or strap, and bare fingertips.</summary>
        public const string GlovePart = "Glove", CuffPart = "GloveCuff", SkinPart = "HandSkin";

        /// <summary>Most triangles one hand may have.</summary>
        public const int TriangleBudget = 420;

        private const int PalmSides = 12;

        // Where the four fingers leave the palm, from the little one to the first, and how long they are
        private static readonly float[] FingerX = { -0.0355f, -0.012f, 0.0122f, 0.0355f };
        private static readonly float[] FingerLength = { 0.05f, 0.065f, 0.071f, 0.063f };
        private const float FingersFrom = 0.036f;

        /// <summary>One hand. OutfitsOwn is none of them: an empty model.</summary>
        public static ArtModel Build(GloveStyle style, bool left)
        {
            var b = new ModelBuilder("Glove" + style + (left ? "L" : "R"));
            b.Scale(left ? -1f : 1f, 1f, 1f);
            switch (style)
            {
                case GloveStyle.Mittens: Mittens(b); break;
                case GloveStyle.Gloves: Gloves(b); break;
                case GloveStyle.Gauntlets: Gauntlets(b); break;
                case GloveStyle.Fingerless: Fingerless(b); break;
                case GloveStyle.PipeMitts: PipeMitts(b); break;
            }
            return b.Build();
        }

        // The colours they have where GearLook's materials are not worn: its defaults
        private static void Glove(ModelBuilder b) => b.Paint(GlovePart, new ArtColor(0.125f, 0.141f, 0.173f), 0.25f).Soft(65f).Texture(ArtTexture.Weave);

        private static void Trim(ModelBuilder b) => b.Paint(CuffPart, new ArtColor(0.353f, 0.38f, 0.439f), 0.25f).Soft(65f).Texture(ArtTexture.Rib);

        private static void Skin(ModelBuilder b) => b.Paint(SkinPart, new ArtColor(0.94f, 0.75f, 0.6f), 0.25f).Soft(180f);

        // Fat with down: a paddle that curls in a little, a big thumb, and a ribbed wrist
        private static void Mittens(ModelBuilder b)
        {
            Glove(b);
            SoftSweep.Draw(b, 14, new[]
            {
                Slice(-0.022f, 0.043f, 0.037f), Slice(-0.004f, 0.051f, 0.041f), Slice(0.026f, 0.055f, 0.04f, 0f, -0.001f),
                Slice(0.058f, 0.053f, 0.035f, 0f, -0.007f), Slice(0.084f, 0.043f, 0.027f, 0f, -0.016f), Slice(0.1f, 0.026f, 0.017f, 0f, -0.022f)
            }, null, new Vec3(0f, 0.106f, -0.0255f));
            Thumb(b, 0.0195f, 0.062f, 8);
            Trim(b);
            Wrist(b, 0.004f, 0.0025f, 18);
        }

        // Four fingers, half closed, and a strap round the wrist with its end done up on the back
        private static void Gloves(ModelBuilder b)
        {
            Hand(b, 6);
            Trim(b);
            SoftSweep.Draw(b, PalmSides, new[]
            {
                Slice(-0.046f, 0.0385f, 0.035f), Slice(-0.0285f, 0.0455f, 0.0405f), Slice(-0.011f, 0.0495f, 0.042f), Slice(-0.008f, 0.0445f, 0.0365f)
            });
            Tab(b);
        }

        // The same hand in a long stiff cuff that goes over any sleeve and stands out from it
        private static void Gauntlets(ModelBuilder b)
        {
            Hand(b, 6);
            Trim(b);
            SoftSweep.Draw(b, PalmSides, new[]
            {
                Slice(-0.012f, 0.0435f, 0.0365f), Slice(-0.021f, 0.0495f, 0.0435f), Slice(-0.05f, 0.0585f, 0.055f),
                Slice(-0.142f, 0.0675f, 0.0655f), Slice(-0.092f, 0.036f, 0.033f)
            });
        }

        // Knit to the first joint, and bare from there
        private static void Fingerless(ModelBuilder b)
        {
            Glove(b);
            Palm(b, 0.014f);
            for (int i = 0; i < FingerX.Length; i++)
            {
                SweepRing[] whole = Bent(FingerRoot(i), FingerWay(i), 0.026f, 0.0128f, 0.0122f, 9f, 2);
                SoftSweep.Draw(b, 6, whole, null, whole[1].Middle);
            }
            SweepRing[] stub = Bent(ThumbRoot, ThumbWay, 0.028f, 0.0165f, 0.0142f, 6f, 2);
            SoftSweep.Draw(b, 7, stub, null, stub[1].Middle);

            Skin(b);
            for (int i = 0; i < FingerX.Length; i++) Finger(b, FingerRoot(i), FingerWay(i), FingerLength[i], 0.0101f, 0.0088f, 46f, 5, 3);
            Finger(b, ThumbRoot, ThumbWay, 0.05f, 0.0122f, 0.0105f, 22f, 6, 3);
            Trim(b);
            Wrist(b, 0.001f, 0.002f, 16);
        }

        // Slim and flat, for a hand that is always on something: a finger of its own beside the thumb, the
        // other three in one
        private static void PipeMitts(ModelBuilder b)
        {
            Glove(b);
            Palm(b, 0f);
            SweepRing[] three = Bent(new Vec3(-0.0135f, 0.03f, -0.001f), new Vec3(-0.04f, 1f, -0.06f), 0.066f, 0.0165f, 0.0125f, 36f, 4);
            for (int i = 0; i < three.Length; i++) three[i] = new SweepRing(three[i].Middle, three[i].Across, three[i].Out, 0.0345f - 0.0035f * i - 0.001f * i * i, three[i].B);
            SweepRing last = three[three.Length - 1];
            SoftSweep.Draw(b, 10, three, null, last.Middle + Vec3.Cross(last.Out, last.Across) * 0.01f);
            Finger(b, FingerRoot(3), FingerWay(3), 0.063f, 0.0132f, 0.0112f, 30f, 7);
            Thumb(b, 0.0158f, 0.053f, 7);

            Trim(b);
            SoftSweep.Draw(b, 16, new[]
            {
                Slice(-0.05f, 0.039f, 0.0355f, 0f, 0f, 0.02f), Slice(-0.031f, 0.0415f, 0.037f, 0f, 0f, 0.02f), Slice(-0.021f, 0.0455f, 0.039f, 0f, 0f, 0.02f), Slice(-0.017f, 0.0435f, 0.036f, 0f, 0f, 0.01f)
            });
            // A bar across the back of the knuckles
            RiderGearArt.Patch(b, 6, 2, (s, t) =>
            {
                float side = s * 2f - 1f, up = t * 2f - 1f;
                float round = (1f - side * side * side * side) * (1f - up * up);
                return new Vec3(side * 0.041f, 0.0215f + up * 0.0085f, 0.0335f * MathF.Sqrt(MathF.Max(0f, 1f - side * side * 0.68f)) - 0.004f + 0.0075f * MathF.Sqrt(round));
            });
        }

        // The palm, fingers and thumb of a plain glove
        private static void Hand(ModelBuilder b, int sides)
        {
            Glove(b);
            Palm(b, 0f);
            for (int i = 0; i < FingerX.Length; i++) Finger(b, FingerRoot(i), FingerWay(i), FingerLength[i], 0.0133f, 0.0112f, 48f, sides);
            Thumb(b, 0.0165f, 0.055f, 7);
        }

        // From inside the cuff to between the fingers
        private static void Palm(ModelBuilder b, float flute)
        {
            SoftSweep.Draw(b, PalmSides, new[]
            {
                Slice(-0.02f, 0.0425f, 0.036f, 0f, 0f, flute), Slice(0.004f, 0.049f, 0.0365f, 0f, 0f, flute), Slice(0.028f, 0.0515f, 0.0305f, 0f, 0f, flute),
                Slice(0.044f, 0.0485f, 0.0185f, 0f, -0.001f)
            }, null, new Vec3(0f, 0.05f, -0.002f));
        }

        private static Vec3 FingerRoot(int i) => new Vec3(FingerX[i], FingersFrom, i == 0 ? -0.003f : 0f);

        private static Vec3 FingerWay(int i) => new Vec3(FingerX[i] * 3.2f, 1f, -0.1f);

        private static readonly Vec3 ThumbRoot = new Vec3(0.0335f, -0.012f, -0.0165f);
        private static readonly Vec3 ThumbWay = new Vec3(0.74f, 0.72f, -0.52f);

        private static void Thumb(ModelBuilder b, float radius, float length, int sides)
        {
            Finger(b, ThumbRoot, ThumbWay, length, radius, radius * 0.82f, 24f, sides);
        }

        private static void Finger(ModelBuilder b, Vec3 root, Vec3 way, float length, float thick, float thin, float bend, int sides, int count = 4)
        {
            SweepRing[] rings = Bent(root, way, length, thick, thin, bend, count);
            SweepRing last = rings[rings.Length - 1];
            // Rounded off by one more ring's worth of point
            rings[rings.Length - 1] = new SweepRing(last.Middle, last.Across, last.Out, last.A * 0.86f, last.B * 0.86f);
            SoftSweep.Draw(b, sides, rings, null, last.Middle + Vec3.Cross(last.Out, last.Across) * (thin * 0.75f));
        }

        // Something round from root on, bent by so many degrees on its way towards the palm
        private static SweepRing[] Bent(Vec3 root, Vec3 way, float length, float thick, float thin, float bend, int count)
        {
            var rings = new SweepRing[count];
            Vec3 along = way.Normalized(), across = Vec3.Cross(along, new Vec3(0f, 0f, 1f)).Normalized(), at = root;
            Vec3 back = Vec3.Cross(across, along);                          // out of the back of the finger
            for (int i = 0; i < count; i++)
            {
                float t = (float)i / (count - 1), turn = bend * t * MathF.PI / 180f;
                Vec3 on = along * MathF.Cos(turn) - back * MathF.Sin(turn), outward = back * MathF.Cos(turn) + along * MathF.Sin(turn);
                if (i > 0) at += on * (length / (count - 1));
                float r = thick + (thin - thick) * t;
                rings[i] = new SweepRing(at, across, outward, r, r);
            }
            return rings;
        }

        // Ribbing round the wrist, from inside a sleeve to where the hand begins
        private static void Wrist(ModelBuilder b, float fat, float turn, int sides)
        {
            const float Ribs = 0.028f;
            SoftSweep.Draw(b, sides, new[]
            {
                Slice(-0.05f, 0.039f, 0.0355f, 0f, 0f, Ribs), Slice(-0.031f, 0.041f, 0.0365f, 0f, 0f, Ribs),
                Slice(-0.013f, 0.0465f + fat, 0.0405f + fat, 0f, 0f, Ribs), Slice(-0.006f, 0.0455f + fat - turn, 0.0375f + fat - turn, 0f, 0f, Ribs * 0.5f)
            });
        }

        // The end of a strap, done up on the back of the hand
        private static void Tab(ModelBuilder b)
        {
            RiderGearArt.Patch(b, 4, 2, (s, t) =>
            {
                float side = s * 2f - 1f, up = t * 2f - 1f;
                float round = MathF.Sqrt(MathF.Max(0f, (1f - side * side * side * side) * (1f - up * up)));
                return new Vec3(0.008f + side * 0.019f, -0.022f + up * 0.0125f, 0.039f + 0.0085f * round);
            });
        }

        // One section of the palm: height, half its width and half its thickness, and its middle
        private static SweepRing Slice(float y, float a, float b, float x = 0f, float z = 0f, float flute = 0f)
        {
            return new SweepRing(new Vec3(x, y, z), new Vec3(1f, 0f, 0f), new Vec3(0f, 0f, 1f), a, b, flute);
        }
    }
}
