using System;
using Shredsquatch.Npc;

namespace Shredsquatch.Art
{
    /// <summary>
    /// The sledders: what they wear and what they sit on. A sled, a tube and a toboggan are each all on the Board
    /// bone, the snow at its origin, the way ahead +Z (NpcRig has where their riders touch them).
    /// </summary>
    public static partial class NpcArt
    {
        // Royal blue snowsuit, a yellow scarf, a red and white bobble cap and red mittens; a wooden sled on red runners
        private static Outfit SledKid()
        {
            Finish suit = F("Suit", 0.16f, 0.34f, 0.86f, 0.15f);
            Finish red = F("Knit", 0.92f, 0.16f, 0.18f, 0.12f, 0f, 0.08f);
            Finish scarf = F("Scarf", 1.00f, 0.80f, 0.16f, 0.10f, 0f, 0.08f);
            Finish white = F("White", 0.97f, 0.97f, 1.00f, 0.12f);
            Finish dark = F("Dark", 0.13f, 0.11f, 0.13f, 0.25f);
            return new Outfit
            {
                Style = NpcStyle.Sled,
                Top = suit, Bottom = suit, Accent = scarf,
                Skin = F("Skin", 0.90f, 0.66f, 0.50f, 0.25f),
                HairColour = dark,
                Gear = F("Wood", 0.80f, 0.55f, 0.28f, 0.35f), Dark = dark, Gloves = red, Boots = dark, Cuffs = white,
                Poles = red, Grips = dark, Stripe = white, Lens = dark,
                Hat = Hat.BobbleCap, HatColour = red, HatBand = white, Hair = Hair.Tufts, Eyewear = Eyewear.None, Detail = Detail.Scarf,
                Smile = true, Bulk = 1.14f
            };
        }

        // Tangerine puffer, teal trousers, a lilac beanie and shades; a pink tube with white stripes round it
        private static Outfit TubeRider()
        {
            Finish coat = F("Coat", 1.00f, 0.48f, 0.10f, 0.20f, 0f, 0.05f);
            Finish tube = F("Tube", 1.00f, 0.24f, 0.56f, 0.30f, 0f, 0.10f);
            Finish white = F("White", 0.97f, 0.97f, 1.00f, 0.25f);
            Finish dark = F("Dark", 0.11f, 0.11f, 0.14f, 0.25f);
            Finish knit = F("Knit", 0.52f, 0.40f, 0.92f, 0.12f, 0f, 0.06f);
            return new Outfit
            {
                Style = NpcStyle.Tube,
                Top = coat, Bottom = F("Pants", 0.08f, 0.52f, 0.56f, 0.20f), Accent = knit,
                Skin = F("Skin", 0.52f, 0.34f, 0.23f, 0.25f),
                HairColour = dark,
                Gear = tube, Dark = dark, Gloves = knit, Boots = dark, Cuffs = dark,
                Poles = dark, Grips = dark, Stripe = white, Lens = dark,
                Hat = Hat.Beanie, Hair = Hair.Tufts, Eyewear = Eyewear.Shades, Detail = Detail.Puffy,
                Smile = true, Bulk = 1.16f
            };
        }

        // A parent in a forest green jacket and a cream scarf with a big ginger beard, a child in a cherry red
        // snowsuit in front, and a long toboggan of light wood
        private static Outfit TobogganPair()
        {
            Finish jacket = F("Jacket", 0.10f, 0.50f, 0.30f, 0.18f);
            Finish cream = F("Cream", 0.97f, 0.93f, 0.82f, 0.10f);
            Finish cherry = F("Cherry", 0.92f, 0.13f, 0.20f, 0.18f, 0f, 0.08f);
            Finish dark = F("Dark", 0.15f, 0.13f, 0.16f, 0.25f);
            return new Outfit
            {
                Style = NpcStyle.Toboggan,
                Top = jacket, Bottom = F("Pants", 0.36f, 0.30f, 0.44f, 0.15f), Accent = cream,
                Skin = F("Skin", 1.00f, 0.79f, 0.66f, 0.25f),
                HairColour = F("Beard", 0.86f, 0.42f, 0.14f, 0.20f),
                Gear = F("Wood", 0.86f, 0.64f, 0.36f, 0.40f), Dark = dark, Gloves = cherry, Boots = dark, Cuffs = cream,
                Poles = dark, Grips = dark, Stripe = cream, Lens = dark,
                Hat = Hat.BobbleCap, HatColour = cherry, HatBand = cream, Hair = Hair.SideTufts, Eyewear = Eyewear.None, Detail = Detail.Scarf,
                Beard = true, Bulk = 1.12f
            };
        }

        // Two runners curled up in front, three slats on them, a front bar for the boots and a rope
        private static void WoodenSled(ModelBuilder b, Outfit o)
        {
            const float x = NpcRig.SledRunnerX, reach = NpcRig.SledRunnerReach, deck = NpcRig.SledDeck, thick = 0.022f;
            Paint(b, o.Poles);
            for (int side = -1; side <= 1; side += 2)
            {
                // Flat on the snow, then up in a curl that comes back over itself
                b.Push().Translate(side * x, 0.015f, 0f).Box(0.034f, 0.03f, 2f * reach + 0.04f).Pop();
                b.Tube(P(side * x, 0.024f, reach), P(side * x, 0.10f, reach + 0.13f), 0.016f, thick, 4, false, false);
                b.Tube(P(side * x, 0.10f, reach + 0.13f), P(side * x, 0.22f, reach + 0.12f), thick, thick, 4, false, false);
                b.Tube(P(side * x, 0.22f, reach + 0.12f), P(side * x, 0.265f, reach + 0.02f), thick, thick, 4, false, true);
            }

            Paint(b, o.Gear);
            for (int side = -1; side <= 1; side += 2)
            {
                b.Push().Translate(side * x, 0.095f, -0.30f).Box(0.036f, 0.13f, 0.05f).Pop();
                b.Push().Translate(side * x, 0.095f, 0.20f).Box(0.036f, 0.13f, 0.05f).Pop();
                b.Push().Translate(side * 0.155f, deck - 0.014f, -0.09f).Box(0.125f, 0.028f, 0.88f).Pop();
            }
            b.Push().Translate(0f, deck - 0.014f, -0.07f).Box(0.125f, 0.028f, 0.96f).Pop();
            b.Push().Translate(0f, deck - 0.042f, -0.30f).Box(2f * x + 0.05f, 0.028f, 0.06f).Pop();
            b.Push().Translate(0f, deck - 0.042f, 0.20f).Box(2f * x + 0.05f, 0.028f, 0.06f).Pop();
            b.Push().Translate(0f, NpcRig.SledBarY - 0.025f, NpcRig.SledBarZ).Box(2f * x + 0.10f, 0.04f, 0.045f).Pop();

            // The rope: from each end of the bar up to the mittens and slack between them
            Paint(b, o.Dark);
            Vec3 left = P(-NpcRig.SledRopeX, NpcRig.SledRopeY, NpcRig.SledRopeZ), right = P(NpcRig.SledRopeX, NpcRig.SledRopeY, NpcRig.SledRopeZ);
            Vec3 slack = P(0f, NpcRig.SledRopeY - 0.09f, NpcRig.SledRopeZ + 0.05f);
            Rope(b, P(-x, NpcRig.SledBarY, NpcRig.SledBarZ), left);
            Rope(b, P(x, NpcRig.SledBarY, NpcRig.SledBarZ), right);
            Rope(b, left, slack);
            Rope(b, slack, right);
        }

        private static void Rope(ModelBuilder b, Vec3 from, Vec3 to)
        {
            b.Tube(from, to, 0.011f, 0.011f, 3, false, false);
        }

        // A fat ring in two colours by turns, a floor in its hole, a strap handle each side
        private static void InflatableTube(ModelBuilder b, Outfit o)
        {
            const float ring = NpcRig.TubeRing, thick = NpcRig.TubeThick, flat = 0.9f;
            const int around = 16, sides = 7;
            b.Push().Translate(0f, thick * flat, 0f).Scale(1f, flat, 1f);
            for (int i = 0; i < around; i++)
            {
                Paint(b, i % 4 == 0 ? o.Stripe : o.Gear);
                for (int s = 0; s < sides; s++)
                {
                    // A face lies on the snow, not an edge
                    Vec3 p00 = OnTube(ring, thick, i, s, around, sides), p10 = OnTube(ring, thick, i + 1, s, around, sides);
                    Vec3 p01 = OnTube(ring, thick, i, s + 1, around, sides), p11 = OnTube(ring, thick, i + 1, s + 1, around, sides);
                    float a = 2f * MathF.PI * (i + 0.5f) / around;
                    Vec3 outward = (p00 + p11) * 0.5f - P(ring * MathF.Sin(a), 0f, ring * MathF.Cos(a));
                    b.Triangle(p00, p10, p11, outward);
                    b.Triangle(p00, p11, p01, outward);
                }
            }
            b.Pop();

            Paint(b, o.Dark);
            b.Push().Translate(0f, 0.03f, 0f).Cone(ring - 0.08f, ring - 0.08f, 0.03f, 8).Pop();
            for (int side = -1; side <= 1; side += 2)
            {
                float x = side * NpcRig.TubeHandleX, y = NpcRig.TubeHandleY, z = NpcRig.TubeHandleZ;
                b.Tube(P(x, y - 0.08f, z - 0.11f), P(x, y, z - 0.06f), 0.014f, 0.014f, 3, false, false);
                b.Tube(P(x, y, z - 0.06f), P(x, y, z + 0.06f), 0.018f, 0.018f, 4, false, false);
                b.Tube(P(x, y, z + 0.06f), P(x, y - 0.08f, z + 0.11f), 0.014f, 0.014f, 3, false, false);
            }
        }

        // A point of the ring, turned so that one of its flat sides is under it
        private static Vec3 OnTube(float ring, float thick, int i, int s, int around, int sides)
        {
            float a = 2f * MathF.PI * i / around, t = 2f * MathF.PI * (s + 0.5f) / sides - 0.5f * MathF.PI;
            float r = thick / MathF.Cos(MathF.PI / sides), far = ring + r * MathF.Cos(t);
            return P(far * MathF.Sin(a), r * MathF.Sin(t), far * MathF.Cos(a));
        }

        // Four long boards bent up and back over at the nose, cross pieces, a side rail each, the rope and the child
        private static void Toboggan(ModelBuilder b, Outfit o)
        {
            const float half = NpcRig.TobogganHalfWidth, reach = NpcRig.TobogganReach, deck = NpcRig.TobogganDeck;
            const int boards = 4;
            float wide = 2f * half / boards;

            // The curl, from the end of the flat: up, over and back
            Vec3[] curl = { P(0f, 0f, reach), P(0f, 0.035f, reach + 0.14f), P(0f, 0.13f, reach + 0.23f), P(0f, 0.25f, reach + 0.22f), P(0f, 0.31f, reach + 0.13f), P(0f, 0.30f, reach + 0.05f) };
            Paint(b, o.Gear);
            for (int i = 0; i < boards; i++)
            {
                float x = -half + wide * (i + 0.5f);
                b.Push().Translate(x, 0.014f, -0.025f).Box(wide - 0.012f, 0.028f, 2f * reach + 0.05f).Pop();
            }
            for (int i = 0; i + 1 < curl.Length; i++)
            {
                Vec3 along = curl[i + 1] - curl[i], middle = (curl[i] + curl[i + 1]) * 0.5f;
                float angle = MathF.Atan2(along.Y, along.Z) * 180f / MathF.PI;
                b.Push().Translate(0f, middle.Y + 0.014f, middle.Z).RotateX(-angle).Box(2f * half - 0.012f, 0.026f, along.Length + 0.012f).Pop();
            }
            for (int side = -1; side <= 1; side += 2) b.Push().Translate(side * (half - 0.03f), deck + 0.012f, -0.1f).Box(0.028f, 0.03f, 1.34f).Pop();

            // A red cushion to sit on, red cross pieces, and the rope either side of the child
            Paint(b, o.Gloves);
            b.Push().Translate(0f, 0.044f, -0.30f).Box(2f * half - 0.10f, 0.034f, 0.84f).Pop();
            b.Push().Translate(0f, 0.04f, 0.42f).Box(2f * half - 0.01f, 0.025f, 0.05f).Pop();
            b.Push().Translate(0f, 0.04f, 0.70f).Box(2f * half - 0.01f, 0.025f, 0.05f).Pop();
            Paint(b, o.Dark);
            for (int side = -1; side <= 1; side += 2)
            {
                Rope(b, P(side * (half - 0.04f), 0.32f, reach + 0.10f), P(side * NpcRig.TobogganRopeX, NpcRig.TobogganRopeY, NpcRig.TobogganRopeZ));
            }

            Passenger(b, o);
        }

        // The child in front, both arms up, in the parent's colours by turns: one piece with the toboggan, and
        // in few faces, as nobody poses it
        private static void Passenger(ModelBuilder b, Outfit o)
        {
            b.Push().Translate(0f, NpcRig.TobogganDeck, NpcRig.TobogganChildZ);

            // Sat with the knees up, boots out ahead
            Paint(b, o.Gloves);
            b.Push().Translate(0f, 0f, 0f).TaperedBox(0.23f, 0.20f, 0.33f, 0.25f, 0.17f).Pop();
            for (int side = -1; side <= 1; side += 2)
            {
                b.Tube(P(side * 0.07f, 0.075f, 0.04f), P(side * 0.095f, 0.21f, 0.23f), 0.07f, 0.06f, 5, false, true);
                b.Tube(P(side * 0.095f, 0.21f, 0.23f), P(side * 0.09f, 0.075f, 0.40f), 0.06f, 0.055f, 5, true, false);
                b.Tube(P(side * 0.115f, 0.29f, 0f), P(side * 0.215f, 0.43f, 0.03f), 0.052f, 0.046f, 5, false, false);
                b.Tube(P(side * 0.215f, 0.43f, 0.03f), P(side * 0.235f, 0.58f, 0.05f), 0.046f, 0.042f, 5, true, false);
            }

            Paint(b, o.Dark);
            for (int side = -1; side <= 1; side += 2) b.Push().Translate(side * 0.09f, 0.07f, 0.43f).RotateX(-14f).Box(0.085f, 0.15f, 0.12f).Pop();

            Paint(b, o.Accent);
            b.Tube(P(0f, 0.32f, 0.005f), P(0f, 0.385f, 0.005f), 0.095f, 0.08f, 6);
            b.Push().Translate(0.05f, 0.24f, 0.10f).RotateZ(6f).Box(0.06f, 0.18f, 0.02f).Pop();
            for (int side = -1; side <= 1; side += 2) b.Push().Translate(side * 0.238f, 0.62f, 0.055f).Ball(0.05f, 0).Pop();

            // A round face with a wide open grin, a green cap with a cream band and bobble
            b.Push().Translate(0f, 0.47f, 0.01f);
            Paint(b, o.Skin);
            b.Push().Translate(0f, 0f, 0f).Scale(1f, 1f, 0.98f).Ball(0.118f, 1).Pop();
            Paint(b, o.Dark);
            for (int side = -1; side <= 1; side += 2) b.Push().Translate(side * 0.042f, 0.018f, 0.108f).Box(0.024f, 0.036f, 0.016f).Pop();
            b.Push().Translate(0f, -0.045f, 0.105f).Box(0.056f, 0.03f, 0.014f).Pop();
            Paint(b, o.Top);
            b.Push().Translate(0f, 0.04f, 0f).Cone(0.128f, 0.05f, 0.125f, 7).Pop();
            Paint(b, o.Accent);
            b.Tube(P(0f, 0.032f, 0f), P(0f, 0.066f, 0f), 0.133f, 0.130f, 7, false, false);
            b.Push().Translate(0f, 0.185f, 0f).Ball(0.045f, 0).Pop();
            b.Pop();

            b.Pop();
        }
    }
}
