using System;
using Shredsquatch.Core;

namespace Shredsquatch.Art
{
    // The outfits' heads. Each is the face, which stays whatever is on the head, and the hat (or big hair,
    // or hood), which comes off for one the player has picked. The three that take the player's things
    // have their eyewear and the hair at the nape as models of their own too, for the same reason, and
    // eyes behind the glass. The chase view looks at the back of a head nearly all of the time, so the
    // nape has as much care as the face.
    public static partial class RiderGearArt
    {
        private const float HeadCrease = 70f;

        private static readonly ArtColor BrownHair = new ArtColor(0.36f, 0.2f, 0.11f);
        private static readonly ArtColor Lips = new ArtColor(0.5f, 0.2f, 0.17f);

        #region Parts of a face

        // A point just over the head's surface: azimuth in degrees (0 is the nose, 90 the right ear), at
        // height y, proud of the skin by that much
        internal static Vec3 OnHead(float azimuth, float y, float proud)
        {
            float a = azimuth * MathF.PI / 180f, r = RiderProportions.HeadRadius;
            float across = MathF.Sqrt(MathF.Max(0f, r * r - y * y)) / r, k = r + proud;
            return new Vec3(MathF.Sin(a) * across * k, y / r * k, MathF.Cos(a) * across * k);
        }

        // A patch of surface over part of the head, across by up quads: at(s, t) is where it is, s from
        // the left as the rider has it (0) to the right (1), t from the bottom to the top
        internal static void Patch(ModelBuilder b, int across, int up, Func<float, float, Vec3> at)
        {
            for (int i = 0; i < across; i++)
            {
                float s0 = (float)i / across, s1 = (float)(i + 1) / across;
                for (int j = 0; j < up; j++)
                {
                    float t0 = (float)j / up, t1 = (float)(j + 1) / up;
                    Vec3 p00 = at(s0, t0), p10 = at(s1, t0), p11 = at(s1, t1), p01 = at(s0, t1);
                    Vec3 outward = p00 + p10 + p11 + p01;
                    if (((i + j) & 1) == 0)
                    {
                        b.Triangle(p00, p10, p11, outward);
                        b.Triangle(p00, p11, p01, outward);
                    }
                    else
                    {
                        b.Triangle(p00, p10, p01, outward);
                        b.Triangle(p10, p11, p01, outward);
                    }
                }
            }
        }

        // 0 at both ends of 0-1 and nearly 1 in between: the round edge of a cushion
        internal static float Cushion(float t, float edge)
        {
            float k = MathF.Min(1f, MathF.Min(t, 1f - t) / edge);
            return MathF.Sqrt(MathF.Max(0f, 1f - (1f - k) * (1f - k)));
        }

        internal static float Blend(float a, float b, float t) => a + (b - a) * t;

        private static void NoseAndEars(ModelBuilder b, bool ears)
        {
            b.Paint(SkinPart, SkinTone, 0.25f).Soft(180f);
            b.Push().Translate(0f, -0.041f, 0.123f).Scale(0.95f, 0.85f, 1.15f).Ball(0.019f, 1).Pop();
            if (!ears) return;
            for (int side = -1; side <= 1; side += 2)
            {
                b.Push().Translate(side * 0.126f, -0.02f, -0.012f).RotateY(side * 24f).Scale(0.36f, 1.1f, 0.78f).Ball(0.027f, 1).Pop();
            }
        }

        private static void Smile(ModelBuilder b)
        {
            b.Paint(LipsPart, Lips, 0.2f).Soft(180f);
            Patch(b, 6, 1, (s, t) =>
            {
                float side = s * 2f - 1f;
                float y = -0.073f + 0.012f * side * side + (t - 0.5f) * 0.007f * (1.15f - side * side);
                return OnHead(side * 17f, y, 0.0015f);
            });
        }

        // Hair showing from under a hat: a cushion of it round the back of the head from ear to ear,
        // ending in locks. low is where the locks end behind, deep how far they reach past one another.
        private static void Nape(ModelBuilder b, ArtColor color, float low, float deep, float thick)
        {
            const int Locks = 7;
            b.Paint("Hair", color, 0.3f).Soft(60f);
            var random = new ArtRandom(5);
            var lengths = new float[Locks * 2 + 1];
            for (int i = 0; i < lengths.Length; i++) lengths[i] = (i & 1) == 1 ? -deep * random.Range(0.5f, 1.2f) : deep * random.Range(0f, 0.4f);
            Patch(b, Locks * 2, 3, (s, t) =>
            {
                float side = s * 2f - 1f;                                       // -1 and 1 are the ears
                int corner = (int)MathF.Round(s * Locks * 2);
                bool tip = (corner & 1) == 1;
                float y = Blend(low + 0.025f * side * side * side * side + lengths[corner], 0.035f, t);

                // The locks lift a little off the neck as they end
                float proud = thick * (tip ? 1.15f : 0.85f) * Cushion(Blend(0.02f, 0.98f, s), 0.12f) * (t <= 0f && !tip ? 0.5f : 1f) + (tip ? 0.004f : 0f) * (1f - t);
                return OnHead(180f - side * 92f, y, proud);
            });
        }

        // A tube of ribbed cloth round the neck, pulled up to the chin
        private static void Gaiter(ModelBuilder b, ArtColor color)
        {
            b.Paint("Gaiter", color, 0.15f).Soft(HeadCrease).Texture(ArtTexture.Rib);
            float[] heights = { -0.142f, -0.118f, -0.096f, -0.08f, -0.074f };
            float[] radii = { 0.078f, 0.092f, 0.109f, 0.113f, 0.098f };
            const int Folds = 20;
            for (int i = 0; i + 1 < heights.Length; i++)
            {
                for (int j = 0; j < Folds; j++)
                {
                    Vec3 p00 = NeckPoint(j, Folds, heights[i], radii[i]), p10 = NeckPoint(j + 1, Folds, heights[i], radii[i]);
                    Vec3 p01 = NeckPoint(j, Folds, heights[i + 1], radii[i + 1]), p11 = NeckPoint(j + 1, Folds, heights[i + 1], radii[i + 1]);
                    float u0 = j * 0.25f + 0.125f, u1 = u0 + 0.25f, v0 = i * 0.25f, v1 = v0 + 0.25f;
                    b.Triangle(p00, p10, p11, new Vec2(u0, v0), new Vec2(u1, v0), new Vec2(u1, v1));
                    b.Triangle(p00, p11, p01, new Vec2(u0, v0), new Vec2(u1, v1), new Vec2(u0, v1));
                }
            }
        }

        // Every other corner of the gaiter is on a fold, and it rides a little higher behind
        private static Vec3 NeckPoint(int j, int folds, float y, float r)
        {
            float a = MathF.PI * 2f * j / folds;
            r += (j & 1) == 0 ? 0.002f : -0.001f;
            float z = MathF.Cos(a);
            return new Vec3(MathF.Sin(a) * r, y - z * 0.008f, z * r);
        }

        private static void Eyes(ModelBuilder b, float z, float y = 0.005f, float spread = 0.042f)
        {
            b.Paint("Eyes", EyeColor, 0.7f).Soft(180f);
            for (int side = -1; side <= 1; side += 2)
            {
                b.Push().Translate(side * spread, y, z).Scale(1f, 1.3f, 0.5f).Ball(0.0165f, 1).Pop();
            }
        }

        // The eyes of a face that wears glasses until the player takes them off: low enough to look out from
        // under a hat, and no taller or prouder than the slimmest pair of glasses covers
        private static void EyesUnderGlass(ModelBuilder b)
        {
            b.Paint("Eyes", EyeColor, 0.7f).Soft(180f);
            const int Sides = 10;
            for (int side = -1; side <= 1; side += 2)
            {
                // The front of a ball let into the face: no one sees round the back of it
                b.Push().Translate(side * 0.041f, 0.0075f, 0.1135f).RotateY(side * 14f).Scale(0.013f, 0.0162f, 0.0068f);
                Vec3 At(int j, float r)
                {
                    float angle = MathF.PI * 2f * j / Sides;
                    return new Vec3(MathF.Sin(angle) * r, MathF.Cos(angle) * r, MathF.Sqrt(MathF.Max(0f, 1f - r * r)));
                }
                var ahead = new Vec3(0f, 0f, 1f);
                for (int j = 0; j < Sides; j++)
                {
                    b.Triangle(ahead, At(j, 0.6f), At(j + 1, 0.6f), ahead);
                    b.Triangle(At(j, 0.6f), At(j, 1f), At(j + 1, 1f), At(j, 1f) + ahead);
                    b.Triangle(At(j, 0.6f), At(j + 1, 1f), At(j + 1, 0.6f), At(j, 1f) + ahead);
                }
                b.Pop();
            }
        }

        // Brows close over those eyes, in whatever paint there is: a part of their own would be a draw of
        // its own. y is how high they are, half is half their height in the middle.
        private static void BrowsUnderGlass(ModelBuilder b, float y, float half)
        {
            for (int side = -1; side <= 1; side += 2)
            {
                int k = side;
                Patch(b, 4, 1, (s, t) =>
                {
                    float along = s * 2f - 1f;                      // -1 and 1 are its ends
                    float at = y - 0.004f * along * along + (t - 0.5f) * 2f * half * (1f - 0.55f * along * along);
                    return OnHead(k * 20f + along * 9.5f, at, 0.003f);
                });
            }
        }

        private static void Brows(ModelBuilder b, ArtColor color, float slant)
        {
            b.Paint("Brows", color, 0.3f);
            for (int side = -1; side <= 1; side += 2)
            {
                b.Push().Translate(side * 0.042f, 0.037f, 0.118f).RotateY(side * 18f).RotateZ(side * slant).Box(0.04f, 0.009f, 0.01f).Pop();
            }
        }

        #endregion

        #region Classic

        // Two eyes, a nose and a smile, and a gaiter round the neck
        private static ArtModel ClassicFace()
        {
            var b = new ModelBuilder("ClassicFace");
            EyesUnderGlass(b);
            BrowsUnderGlass(b, 0.0275f, 0.0032f);
            NoseAndEars(b, true);
            Smile(b);
            Gaiter(b, new ArtColor(0.13f, 0.36f, 0.42f));
            return b.Build();
        }

        // Goggles pulled down over the eyes. Their top follows the line of a hat's brim, so that any hat
        // comes down over them and none is cut by them.
        private static ArtModel ClassicGoggles()
        {
            var b = new ModelBuilder("ClassicGoggles");

            const float Half = 72f;
            b.Paint("Frame", new ArtColor(0.12f, 0.12f, 0.14f), 0.35f).Soft(HeadCrease);
            Patch(b, 14, 4, (s, t) => Goggle(s, t, Half, 0f, 0.027f, 0.2f));
            // The strap, from the frame back to where the hat hides it
            Patch(b, 5, 1, (s, t) => OnHead(Blend(66f, 128f, s), Blend(-0.013f, 0.011f, t) - 0.006f * s, 0.005f));
            Patch(b, 5, 1, (s, t) => OnHead(Blend(-128f, -66f, s), Blend(-0.013f, 0.011f, t) - 0.006f * (1f - s), 0.005f));

            b.Paint("Lens", new ArtColor(0.3f, 0.45f, 0.85f), 0.85f, 0.3f).Soft(HeadCrease);
            Patch(b, 12, 3, (s, t) => Goggle(s, t, Half - 8f, 0.0055f, 0.0305f, 0.16f));
            return b.Build();
        }

        // Hair at the nape, under any hat
        private static ArtModel ClassicHair()
        {
            var b = new ModelBuilder("ClassicHair");
            Nape(b, BrownHair, -0.068f, 0.014f, 0.015f);
            return b.Build();
        }

        // The goggles' surface: a cushion bent round the face, inset from the outline by inset metres and
        // proud of the skin by proud, with a notch for the nose
        private static Vec3 Goggle(float s, float t, float half, float inset, float proud, float edge)
        {
            float side = s * 2f - 1f, end = side * side * side * side;
            float top = Blend(0.036f, 0.013f, side * side) - inset;
            float bottom = -0.034f + 0.017f * end + 0.016f * MathF.Exp(-side * side * 30f) + inset;
            float round = Cushion(s, edge * 0.6f);
            float y = Blend(bottom, top, t);
            y = Blend((top + bottom) * 0.5f, y, 0.45f + 0.55f * round);
            return OnHead(side * half, y, Blend(0.002f, proud, Cushion(t, edge) * MathF.Max(round, 0.05f)));
        }

        private static ArtModel ClassicHat()
        {
            CosmeticColor main = CosmeticColor.FromHex(Gear.HatColors[0].Main), trim = CosmeticColor.FromHex(Gear.HatColors[0].Trim);
            return HatArt.Whole("ClassicHat", HatStyle.Bobble, new ArtColor(main.R, main.G, main.B), new ArtColor(trim.R, trim.G, trim.B));
        }

        #endregion

        #region Toy soldier

        // Moulded with the head: a nose, a brow over two sunk eyes and a square jaw's mouth
        private static ArtModel ToyFace(Finish p, Finish s)
        {
            var b = new ModelBuilder("ToySoldierFace");
            Paint(b, p);
            b.Soft(HeadCrease);
            b.Push().Translate(0f, -0.018f, 0.12f).Scale(0.8f, 1.2f, 1f).Ball(0.02f, 1).Pop();
            b.Push().Translate(0f, -0.075f, 0.078f).Scale(1.5f, 0.7f, 0.9f).Ball(0.036f, 1).Pop();
            Paint(b, s);
            for (int side = -1; side <= 1; side += 2)
            {
                float middle = side * 19f;
                Patch(b, 2, 1, (x, t) => OnHead(middle + (x - 0.5f) * 17f, Blend(-0.006f, 0.01f, t), 0.0025f));
            }
            Patch(b, 4, 1, (x, t) => OnHead((x - 0.5f) * 30f, Blend(-0.053f, -0.046f, t), 0.0025f));
            return b.Build();
        }

        private static ArtModel ToyHelmet(Finish p, Finish s)
        {
            var b = new ModelBuilder("ToySoldierHelmet");

            // Round helmet, its rim just above the eyes at the front and lower at the back
            Paint(b, p);
            b.Soft(50f);
            b.Push().RotateX(-8f);
            Profile(b, 20, 0.015f, 0.165f, 0.035f, 0.156f, 0.07f, 0.146f, 0.105f, 0.122f,
                0.135f, 0.085f, 0.155f, 0.04f, 0.162f, 0f);
            Ring(b, 0.015f, 0.118f, 0.165f, 20, false);
            b.Pop();

            // Chin strap: from under the brim on one side, round under the chin and up the other,
            // in short straight links that hug the head without sinking into it
            Paint(b, s);
            const int StrapLinks = 10;
            const float StrapRadius = 0.127f;
            const float StrapSweep = 190f;
            float link = 2f * StrapRadius * MathF.Sin(StrapSweep / StrapLinks * 0.5f * MathF.PI / 180f);
            for (int i = 0; i < StrapLinks; i++)
            {
                float angle = 5f - StrapSweep * (i + 0.5f) / StrapLinks;
                b.Push().Translate(0f, 0f, 0.03f).RotateZ(angle).Translate(StrapRadius, 0f, 0f)
                    .Box(0.012f, link + 0.004f, 0.022f).Pop();
            }
            return b.Build();
        }

        #endregion

        #region Spiky merc

        private static ArtModel MercFace()
        {
            var b = new ModelBuilder("SpikyMercFace");
            Eyes(b, 0.114f);
            Brows(b, new ArtColor(0.86f, 0.68f, 0.24f), 14f);
            NoseAndEars(b, true);
            return b.Build();
        }

        private static ArtModel MercHair()
        {
            var b = new ModelBuilder("SpikyMercHair");
            b.Paint("Hair", new ArtColor(1f, 0.85f, 0.32f), 0.3f);

            // A cap of hair set back off the face, then tall spikes swept up and back
            b.Push().Translate(0f, 0.03f, -0.028f);
            b.Push().Scale(1f, 0.92f, 1f).Ball(0.138f, 1).Pop();

            // Azimuth (0 = forward, + = right), elevation and length of every spike
            float[] spikes =
            {
                0f, 70f, 0.17f,
                -38f, 55f, 0.17f, 38f, 55f, 0.17f,
                -85f, 38f, 0.15f, 85f, 38f, 0.15f,
                -130f, 30f, 0.18f, 130f, 30f, 0.18f,
                180f, 22f, 0.2f,
                -155f, 52f, 0.22f, 155f, 52f, 0.22f,
                -20f, 84f, 0.25f, 160f, 74f, 0.24f,
                -22f, 12f, 0.11f, 22f, 12f, 0.11f
            };
            for (int i = 0; i < spikes.Length; i += 3)
            {
                b.Push().RotateY(spikes[i]).RotateX(90f - spikes[i + 1]).Translate(0f, 0.085f, 0f)
                    .Cone(0.05f, 0f, spikes[i + 2], 5, false, false).Pop();
            }
            b.Pop();
            return b.Build();
        }

        #endregion

        #region Snow bunny

        private static ArtModel BunnyFace(Finish pink)
        {
            var b = new ModelBuilder("SnowBunnyFace");

            // The face in the hood's opening
            b.Paint("Skin", SkinTone, 0.25f).Soft(HeadCrease);
            b.Push().Translate(0f, -0.01f, 0.098f).Scale(1f, 1.05f, 0.42f).Ball(0.083f, 1).Pop();
            Eyes(b, 0.127f, 0f, 0.032f);
            Paint(b, pink);
            b.Soft(180f);
            b.Push().Translate(0f, -0.026f, 0.131f).Scale(1.3f, 0.9f, 0.7f).Ball(0.013f, 1).Pop();
            return b.Build();
        }

        private static ArtModel BunnyHood(Finish suit, Finish fur)
        {
            var b = new ModelBuilder("SnowBunnyHood");

            // White fluff round the hood's opening
            Paint(b, fur);
            b.Soft(HeadCrease).Texture(ArtTexture.Fleece);
            const int Tufts = 18;
            for (int i = 0; i < Tufts; i++)
            {
                float a = MathF.PI * 2f * i / Tufts, size = (i & 1) == 0 ? 0.021f : 0.018f;
                b.Push().Translate(MathF.Sin(a) * 0.092f, -0.01f + MathF.Cos(a) * 0.096f, 0.096f).Ball(size, 0).Pop();
            }

            // Long upright ears: the hood's pink outside, white fluff inside
            for (int side = -1; side <= 1; side += 2)
            {
                b.Push().Translate(side * 0.052f, 0.085f, -0.02f).RotateZ(-side * 9f).RotateX(-8f);
                Paint(b, suit);
                b.Soft(HeadCrease).Texture(ArtTexture.Fleece);
                b.Push().Scale(1f, 1f, 0.42f);
                Profile(b, 10, 0f, 0.044f, 0.09f, 0.05f, 0.19f, 0.046f, 0.25f, 0.032f, 0.285f, 0f);
                b.Pop();
                Paint(b, fur);
                b.Push().Translate(0f, 0f, 0.014f).Scale(0.6f, 1f, 0.22f);
                Profile(b, 8, 0.03f, 0.042f, 0.1f, 0.048f, 0.19f, 0.042f, 0.255f, 0f);
                b.Pop();
                b.Pop();
            }
            return b.Build();
        }

        #endregion

        #region Lost hiker

        private static ArtModel HikerFace()
        {
            var b = new ModelBuilder("LostHikerFace");
            EyesUnderGlass(b);
            NoseAndEars(b, true);

            // Weeks of beard, from ear to ear and round the mouth he keeps shut in it, and brows to go with it
            b.Paint("Hair", HikerHairColor, 0.3f).Soft(60f);
            BrowsUnderGlass(b, 0.0265f, 0.003f);
            Patch(b, 14, 3, (s, t) =>
            {
                float side = s * 2f - 1f, away = side * side;
                int corner = (int)MathF.Round(s * 14f);
                float bottom = -0.108f + 0.05f * away + ((corner & 1) == 0 ? -0.004f : 0.006f), top = -0.05f + 0.042f * away * away;
                return OnHead(side * 84f, Blend(bottom, top, t), 0.019f * Cushion(Blend(0.12f, 0.88f, t), 0.35f) * Cushion(Blend(0.03f, 0.97f, s), 0.15f));
            });
            return b.Build();
        }

        private static readonly ArtColor HikerHairColor = new ArtColor(0.5f, 0.24f, 0.1f);

        private static ArtModel HikerHair()
        {
            var b = new ModelBuilder("LostHikerHair");
            Nape(b, HikerHairColor, -0.072f, 0.016f, 0.017f);
            return b.Build();
        }

        // Round dark glasses
        private static ArtModel HikerGlasses()
        {
            var b = new ModelBuilder("LostHikerGlasses");
            var lens = new Finish("Lens", new ArtColor(0.06f, 0.06f, 0.08f), 0.92f);
            var frame = new Finish("Frame", new ArtColor(0.12f, 0.09f, 0.08f), 0.5f);
            for (int side = -1; side <= 1; side += 2)
            {
                b.Push().Translate(side * 0.043f, 0.004f, 0.121f).RotateX(90f);
                Paint(b, lens);
                b.Tube(V(0f, -0.004f, 0f), V(0f, 0.004f, 0f), 0.031f, 0.031f, 12, false, true);
                Paint(b, frame);
                Band(b, -0.006f, 0.006f, 0.035f, 0.035f, 12);
                Ring(b, 0.006f, 0.031f, 0.035f, 12, true);
                b.Pop();
                b.Push().Translate(side * 0.122f, 0.006f, 0.065f).Box(0.006f, 0.008f, 0.11f).Pop();
            }
            b.Push().Translate(0f, 0.01f, 0.128f).Box(0.024f, 0.008f, 0.008f).Pop();
            return b.Build();
        }

        // His own bobble hat, knitted in red and white rings
        private static ArtModel HikerHat(Finish red, Finish wool)
        {
            return HatArt.Whole("LostHikerHat", HatStyle.Striped, red.Color, wool.Color);
        }

        #endregion

        #region Neon rad

        private static readonly ArtColor RadHair = new ArtColor(0.42f, 0.24f, 0.12f);

        private static ArtModel NeonFace()
        {
            var b = new ModelBuilder("NeonRadFace");
            EyesUnderGlass(b);
            NoseAndEars(b, true);
            Smile(b);
            return b.Build();
        }

        // Mirrored wraparound shades
        private static ArtModel NeonShades()
        {
            var b = new ModelBuilder("NeonRadShades");
            b.Paint("Shades", new ArtColor(0.8f, 0.88f, 0.98f), new ArtColor(0.04f, 0.12f, 0.16f), 0.92f, 0.5f).Soft(HeadCrease);
            Patch(b, 12, 3, (s, t) =>
            {
                float side = s * 2f - 1f, away = side * side;
                float bottom = -0.012f + 0.013f * away + 0.012f * MathF.Exp(-away * 40f), top = 0.026f - 0.008f * away;
                return OnHead(side * 68f, Blend(bottom, top, t), Blend(0.001f, 0.016f, Cushion(t, 0.3f) * MathF.Max(0.1f, Cushion(s, 0.06f))));
            });
            return b.Build();
        }

        // A mullet that no hat can hide: business round the ears, a party behind
        private static ArtModel NeonMullet()
        {
            var b = new ModelBuilder("NeonRadMullet");
            b.Paint("Hair", RadHair, 0.3f).Soft(60f);
            const int Locks = 8;
            Patch(b, Locks * 2, 4, (s, t) =>
            {
                float side = s * 2f - 1f, away = side * side;
                bool tip = ((int)MathF.Round(s * Locks * 2) & 1) == 1;
                float y = Blend(-0.118f + 0.085f * away * away + (tip ? -0.016f * (1f - away * away) : 0.004f), 0.05f, t);
                float proud = 0.016f * Cushion(Blend(0.02f, 0.98f, s), 0.1f) * (tip ? 1.1f : 0.85f) + 0.045f * (1f - away) * (1f - t) * (1f - t);
                float held = MathF.Max(y, -0.092f);     // past the neck it hangs instead of turning in under the head
                Vec3 p = OnHead(180f - side * 96f, held, proud);
                return new Vec3(p.X, p.Y + (y - held), p.Z);
            });
            return b.Build();
        }

        // Big hair on top and a glowing headband round it
        private static ArtModel NeonHair(Finish yellow)
        {
            var b = new ModelBuilder("NeonRadHair");
            b.Paint("Hair", RadHair, 0.3f).Soft(50f);
            b.Push().Translate(0f, 0.045f, -0.035f).Scale(1.08f, 0.92f, 1.04f).Ball(0.138f, 2, 0.05f, 17).Pop();

            Paint(b, yellow);
            b.Soft(HeadCrease);
            b.Push().Translate(0f, 0f, -0.028f).Scale(1.02f, 1f, 1f);
            Band(b, 0.035f, 0.0525f, 0.154f, 0.157f, 20);
            Band(b, 0.0525f, 0.07f, 0.157f, 0.152f, 20);
            b.Pop();
            return b.Build();
        }

        #endregion
    }
}
