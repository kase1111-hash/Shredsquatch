using System;

namespace Shredsquatch.Art
{
    // Scrooge: a thin old miser dressed for the counting-house, in a grey tailcoat, striped trousers and a
    // tall black hat, with a cane that has a gold knob and a cape he would not pay to have mended. The cape
    // itself is CapeArt's; what stays on the shoulders when it comes off (its collar) is here.
    public static partial class RiderGearArt
    {
        private const float MiserThighGirth = 0.94f, MiserShinGirth = 0.94f;

        private static readonly ArtColor Whiskers = new ArtColor(0.74f, 0.74f, 0.76f);
        private static readonly ArtColor MiserSkin = new ArtColor(0.93f, 0.76f, 0.66f);

        private static RiderOutfitArt Scrooge()
        {
            var coat = new Finish("Coat", new ArtColor(0.4f, 0.41f, 0.46f), 0.15f);
            var trousers = new Finish("Trousers", new ArtColor(0.5f, 0.5f, 0.53f), 0.15f);
            var stripe = new Finish("Stripe", new ArtColor(0.17f, 0.17f, 0.2f), 0.15f);
            var gloves = new Finish("Gloves", new ArtColor(0.36f, 0.14f, 0.17f), 0.1f);

            var outfit = new RiderOutfitArt(RiderLook.Scrooge) { HoldsHat = true, HasCape = true };
            outfit.Set(RiderSlot.Torso, coat.Surface, 1f, ArtTexture.Weave);
            outfit.Set(RiderSlot.Head, new RiderSurface(MiserSkin, ArtColor.Black, 0.25f, 0f));
            outfit.Set(RiderSlot.UpperArm, coat.Surface, 1f, ArtTexture.Weave);
            outfit.Set(RiderSlot.Forearm, coat.Surface, 1f, ArtTexture.Weave);
            outfit.Set(RiderSlot.Hand, gloves.Surface, 1f, ArtTexture.Knit);
            outfit.Set(RiderSlot.Thigh, trousers.Surface, MiserThighGirth);
            outfit.Set(RiderSlot.Shin, trousers.Surface, MiserShinGirth);
            outfit.Set(RiderSlot.Foot, new Finish("Shoes", new ArtColor(0.1f, 0.09f, 0.1f), 0.3f).Surface);

            outfit.Add("Rider/Scrooge/Face", RiderSocket.Head, RiderGearShow.Always, RiderLayer.Face, ScroogeFace);
            outfit.Add("Rider/Scrooge/Hat", RiderSocket.Head, RiderGearShow.Always, RiderLayer.Hat, TopHat);
            outfit.AddFitted("Rider/Scrooge/Coat", RiderSocket.Torso, RiderGearShow.Always, () => Tailcoat(coat));
            for (int side = 0; side < 2; side++)
            {
                outfit.AddFitted("Rider/Scrooge/Fingers", side == 0 ? RiderSocket.HandLeft : RiderSocket.HandRight, RiderGearShow.Always, BareFingers);
                outfit.AddFitted("Rider/Scrooge/ThighStripes", side == 0 ? RiderSocket.ThighLeft : RiderSocket.ThighRight, RiderGearShow.Always,
                    () => Stripes("ScroogeThighStripes", stripe, RiderBodyPiece.Thigh, MiserThighGirth, 0.02f, 0.4f, 4));
                outfit.AddFitted("Rider/Scrooge/ShinStripes", side == 0 ? RiderSocket.ShinLeft : RiderSocket.ShinRight, RiderGearShow.Always,
                    () => Stripes("ScroogeShinStripes", stripe, RiderBodyPiece.Shin, MiserShinGirth, 0.02f, 0.3f, 3));
            }
            outfit.AddFitted("Rider/Scrooge/CaneHeld", RiderSocket.HandRight, RiderGearShow.InHand, HeldCane);
            outfit.AddFitted("Rider/Scrooge/CaneSlung", RiderSocket.Torso, RiderGearShow.Slung, SlungCane);
            AddSnowball(outfit);
            return outfit;
        }

        private static ArtModel ScroogeFace()
        {
            var b = new ModelBuilder("ScroogeFace");

            // A nose that turns down at its end, and ears
            b.Paint("Skin", MiserSkin, 0.25f).Soft(180f);
            b.Push().Translate(0f, -0.022f, 0.112f).RotateX(112f);
            Profile(b, 7, 0f, 0.021f, 0.03f, 0.019f, 0.052f, 0.014f, 0.066f, 0f);
            b.Pop();
            for (int side = -1; side <= 1; side += 2)
            {
                b.Push().Translate(side * 0.126f, -0.012f, -0.014f).RotateY(side * 24f).Scale(0.36f, 1.15f, 0.8f).Ball(0.028f, 1).Pop();
            }

            // Whiskers that stand off his cheeks, brows that need cutting, and the rest of his hair behind
            b.Paint("Hair", Whiskers, 0.2f).Soft(HeadCrease);
            for (int side = -1; side <= 1; side += 2)
            {
                float turned = side;
                Surface cheek = (azimuth, y, proud) => OnHead(azimuth * turned, y, proud);
                Locks(b, cheek, 44f, 88f, 3, 0.012f, -0.055f, 0.022f, 11);
                Locks(b, cheek, 40f, 96f, 4, -0.02f, -0.06f, 0.034f, 12);
                Locks(b, cheek, 38f, 92f, 4, -0.052f, -0.056f, 0.04f, 13);
                b.Push().Translate(side * 0.045f, 0.044f, 0.118f).RotateY(side * 20f).RotateZ(side * 20f).Scale(1.25f, 0.42f, 0.5f).Ball(0.026f, 0).Pop();
            }
            Locks(b, OnHead, 104f, 256f, 8, 0.03f, -0.09f, 0.02f, 15);
            Locks(b, OnHead, 112f, 248f, 7, -0.03f, -0.07f, 0.03f, 16);

            b.Paint("Eyes", EyeColor, 0.7f).Soft(180f);
            for (int side = -1; side <= 1; side += 2)
            {
                b.Push().Translate(side * 0.043f, 0.005f, 0.115f).Scale(1f, 1.15f, 0.5f).Ball(0.014f, 0).Pop();
            }

            // Small round spectacles pushed down his nose, and a mouth that turns down at both ends
            b.Paint("Frame", new ArtColor(0.2f, 0.17f, 0.13f), 0.4f).Soft(HeadCrease);
            for (int side = -1; side <= 1; side += 2)
            {
                b.Push().Translate(side * 0.043f, -0.001f, 0.134f).RotateY(side * 10f);
                const int Round = 12;
                for (int i = 0; i < Round; i++)
                {
                    float a0 = MathF.PI * 2f * i / Round, a1 = MathF.PI * 2f * (i + 1) / Round;
                    Vec3 d0 = V(MathF.Cos(a0), MathF.Sin(a0), 0f), d1 = V(MathF.Cos(a1), MathF.Sin(a1), 0f), front = V(0f, 0f, 0.003f), back = V(0f, 0f, -0.004f);
                    Quad(b, d0 * 0.025f + front, d0 * 0.031f + front, d1 * 0.031f + front, d1 * 0.025f + front, front);
                    Quad(b, d0 * 0.031f + front, d0 * 0.031f + back, d1 * 0.031f + back, d1 * 0.031f + front, d0 + d1);
                }
                b.Pop();
                b.Tube(V(side * 0.075f, 0.002f, 0.13f), V(side * 0.1265f, 0.008f, 0.02f), 0.0032f, 0.0032f, 4, false, false);
            }
            b.Tube(V(-0.014f, 0.005f, 0.138f), V(0.014f, 0.005f, 0.138f), 0.0032f, 0.0032f, 4, false, false);
            Patch(b, 6, 1, (s, t) =>
            {
                float side = s * 2f - 1f;
                return OnHead(side * 17f, -0.076f - 0.013f * side * side + (t - 0.5f) * 0.008f * (1.15f - side * side), 0.002f);
            });
            return b.Build();
        }

        private const float BrimReach = 0.2f, HatSeat = 0.05f, HatBack = -0.006f, HatTilt = -11f;

        /// <summary>
        /// The edge of the tall hat's brim in Head socket space, or that much beyond it: at an azimuth in
        /// degrees, 0 over the nose and 90 at his right. It is where a hand takes hold of it.
        /// </summary>
        public static Vec3 TopHatBrim(float azimuth, float beyond = 0f)
        {
            float a = azimuth * MathF.PI / 180f, tilt = HatTilt * MathF.PI / 180f;
            Vec3 p = BrimPoint(MathF.Sin(a), MathF.Cos(a), BrimReach, 0f);
            p = new Vec3(p.X * (1f + beyond / BrimReach), p.Y, p.Z * (1f + beyond / BrimReach));
            return new Vec3(p.X, HatSeat + p.Y * MathF.Cos(tilt) - p.Z * MathF.Sin(tilt), HatBack + p.Y * MathF.Sin(tilt) + p.Z * MathF.Cos(tilt));
        }

        // The brim turns up at the sides and down before and behind
        private static Vec3 BrimPoint(float x, float z, float r, float y)
        {
            float out01 = (r - 0.115f) / (BrimReach - 0.115f);
            return new Vec3(x * r, y + (0.036f * x * x - 0.012f * z * z) * out01 * out01, z * r * 1.04f);
        }

        private static ArtModel TopHat()
        {
            var b = new ModelBuilder("ScroogeTopHat");
            b.Push().Translate(0f, HatSeat, HatBack).RotateX(HatTilt);

            b.Paint("Hat", new ArtColor(0.09f, 0.09f, 0.11f), 0.3f).Soft(40f);
            const int Sides = 20;
            Profile(b, Sides, 0.004f, 0.121f, 0.06f, 0.117f, 0.15f, 0.12f, 0.225f, 0.133f);
            b.Tube(V(0f, 0.225f, 0f), V(0f, 0.238f, 0f), 0.133f, 0.128f, Sides, false, true);

            Vec3 Brim(int i, float r, float y)
            {
                float a = MathF.PI * 2f * i / Sides;
                return BrimPoint(MathF.Sin(a), MathF.Cos(a), r, y);
            }
            for (int i = 0; i < Sides; i++)
            {
                Quad(b, Brim(i, 0.115f, 0.006f), Brim(i, 0.16f, 0.006f), Brim(i + 1, 0.16f, 0.006f), Brim(i + 1, 0.115f, 0.006f), Vec3.Up);
                Quad(b, Brim(i, 0.16f, 0.006f), Brim(i, BrimReach, 0.006f), Brim(i + 1, BrimReach, 0.006f), Brim(i + 1, 0.16f, 0.006f), Vec3.Up);
                Quad(b, Brim(i, BrimReach, 0.006f), Brim(i, BrimReach, -0.004f), Brim(i + 1, BrimReach, -0.004f), Brim(i + 1, BrimReach, 0.006f), FromAxis(Brim(i, BrimReach, 0f) + Brim(i + 1, BrimReach, 0f)));
                Quad(b, Brim(i, BrimReach, -0.004f), Brim(i, 0.115f, -0.004f), Brim(i + 1, 0.115f, -0.004f), Brim(i + 1, BrimReach, -0.004f), Vec3.Up * -1f);
            }

            b.Paint("Band", new ArtColor(0.6f, 0.12f, 0.16f), 0.25f).Soft(40f);
            Profile(b, Sides, 0.006f, 0.1235f, 0.052f, 0.121f);
            Ring(b, 0.052f, 0.116f, 0.121f, Sides, true);
            b.Pop();
            return b.Build();
        }

        // A tailcoat cut away over a waistcoat, a cravat, and the cape's collar standing round his neck
        private static ArtModel Tailcoat(Finish coat)
        {
            var b = new ModelBuilder("ScroogeCoat");
            Surface torso = OnTorso(1f);

            b.Paint("Waistcoat", new ArtColor(0.62f, 0.15f, 0.19f), 0.25f).Soft(HeadCrease).Texture(ArtTexture.Weave);
            Sheet(b, 8, 5, (s, t) =>
            {
                // Its foot is cut into two points
                float side = s * 2f - 1f, foot = 0.02f - 0.05f * (1f - MathF.Abs(MathF.Abs(side) - 0.35f) / 0.65f);
                return torso(side * Blend(58f, 34f, t), Blend(foot, 0.475f, t), 0.009f);
            }, FromAxis);

            Paint(b, coat);
            b.Soft(HeadCrease).Texture(ArtTexture.Weave);
            for (int side = -1; side <= 1; side += 2)
            {
                // The front edge with its lapel folded back, wide at the chest
                Sheet(b, 3, 6, (s, t) =>
                {
                    float y = Blend(0.05f, 0.5f, t), lapel = 6f + 30f * Cushion(Blend(0.05f, 0.8f, t), 0.75f);
                    float edge = Blend(56f, 27f, t);
                    return torso(side * (edge + lapel * s), y, 0.013f + 0.012f * (1f - s * s) * Cushion(Blend(0.1f, 0.9f, t), 0.4f));
                }, FromAxis);

                // The tails, from the hips down behind, one either side of the slit
                Sheet(b, 3, 4, (s, t) =>
                {
                    float y = Blend(-0.3f, 0.06f, t);
                    Vec3 hip = torso(180f - side * Blend(4f, 84f, s), MathF.Max(y, -0.02f), 0.01f);
                    float low = MathF.Max(0f, -0.02f - y);
                    return V(hip.X * (1f - low * 0.7f), y + 0.09f * s * (1f - t), hip.Z - low * 0.1f);
                }, FromAxis);
                Sheet(b, 3, 4, (s, t) =>
                {
                    float y = Blend(-0.3f, 0.06f, t);
                    Vec3 hip = torso(180f - side * Blend(4f, 84f, s), MathF.Max(y, -0.02f), 0.005f);
                    float low = MathF.Max(0f, -0.02f - y);
                    return V(hip.X * (1f - low * 0.7f), y + 0.09f * s * (1f - t), hip.Z - low * 0.1f);
                }, p => FromAxis(p) * -1f);
            }

            b.Paint("Cravat", new ArtColor(0.94f, 0.92f, 0.86f), 0.2f).Soft(HeadCrease);
            b.Push().Translate(0f, 0.505f, 0.108f).Scale(1.3f, 0.8f, 0.7f).Ball(0.03f, 1).Pop();
            for (int side = -1; side <= 1; side += 2)
            {
                b.Push().Translate(side * 0.012f, 0.485f, 0.114f).RotateX(164f).RotateZ(side * 9f).Scale(1f, 1f, 0.4f);
                Profile(b, 6, 0f, 0.012f, 0.06f, 0.032f, 0.1f, 0.027f, 0.112f, 0f);
                b.Pop();
            }
            Profile(b, 14, 0.53f, 0.078f, 0.572f, 0.074f);

            // The watch chain hangs in two loops from the middle button to the pockets
            b.Paint("Metal", new ArtColor(0.9f, 0.7f, 0.25f), 0.65f, 0.6f).Soft(HeadCrease);
            for (int i = 0; i < 3; i++)
            {
                Vec3 button = torso(0f, 0.1f + 0.09f * i, 0.008f);
                b.Push().Translate(button.X, button.Y, button.Z).Scale(1f, 1f, 0.6f).Ball(0.0125f, 0).Pop();
            }
            for (int side = -1; side <= 1; side += 2)
            {
                const int Links = 5;
                Vec3 Link(int i)
                {
                    float t = (float)i / Links;
                    return torso(side * 40f * t, 0.19f - 0.055f * (1f - (2f * t - 1f) * (2f * t - 1f)) - 0.03f * t, 0.012f);
                }
                for (int i = 0; i < Links; i++) b.Tube(Link(i), Link(i + 1), 0.0052f, 0.0052f, 4, false, false);
                Vec3 clasp = torso(side * 30f, 0.497f, 0.03f);
                b.Push().Translate(clasp.X, clasp.Y, clasp.Z).Ball(0.02f, 0).Pop();
            }
            b.Tube(torso(-28f, 0.492f, 0.034f), torso(28f, 0.492f, 0.034f), 0.005f, 0.005f, 4, false, false);

            // The cape's yoke over the shoulders, and its collar: open in front, high behind, lined with red
            Vec3 Collar(float s, float t, float inside)
            {
                float side = s * 2f - 1f, a = (180f - side * 142f) * MathF.PI / 180f, behind = 1f - side * side;
                float y, r;
                if (t < 0.5f)
                {
                    float k = t * 2f;
                    y = Blend(0.43f - 0.01f * behind, 0.535f, k);
                    r = Blend(0.205f, 0.098f, MathF.Pow(k, 1.6f));
                }
                else
                {
                    float k = t * 2f - 1f;
                    y = Blend(0.535f, 0.6f + 0.045f * behind, k);
                    r = Blend(0.098f, 0.148f, k);
                }
                r -= inside;
                float deep = t < 0.5f ? Blend(0.8f, 1f, t * 2f) : 1f;
                return V(MathF.Sin(a) * r, y, MathF.Cos(a) * r * deep);
            }
            b.Paint("Cape", CapeArt.Cloth, 0.2f).Soft(50f);
            Sheet(b, 14, 4, (s, t) => Collar(s, t, 0f), FromAxis);
            b.Paint("Lining", CapeArt.Lining, 0.25f).Soft(50f);
            Sheet(b, 14, 2, (s, t) => Collar(s, 0.5f + t * 0.5f, 0.004f), p => FromAxis(p) * -1f);
            return b.Build();
        }

        // Narrow stripes down a trouser leg
        private static ArtModel Stripes(string name, Finish stripe, RiderBodyPiece piece, float girth, float from, float to, int down)
        {
            const int Count = 7;
            const float HalfWidth = 7.5f;
            var b = new ModelBuilder(name);
            Paint(b, stripe);
            b.Soft(HeadCrease);
            Surface leg = OnLoft(piece, girth);
            for (int i = 0; i < Count; i++)
            {
                float middle = (i + 0.5f) * 360f / Count;
                Sheet(b, 1, down, (s, t) => leg(middle + (s * 2f - 1f) * HalfWidth, Blend(from, to, t), 0.0025f), FromAxis);
            }
            return b.Build();
        }

        // His gloves stop at the knuckles: four fingers in the cold, and the end of a thumb
        private static ArtModel BareFingers()
        {
            var b = new ModelBuilder("ScroogeFingers");
            b.Paint("Skin", MiserSkin, 0.25f).Soft(180f);
            for (int i = 0; i < 4; i++)
            {
                float x = (i - 1.5f) * 0.0225f, long1 = i == 1 || i == 2 ? 0.054f : 0.044f;
                b.Push().Translate(x, 0.05f, 0f).RotateZ(-x * 160f).Scale(1f, 1f, 1.5f);
                Profile(b, 6, 0f, 0.0135f, long1 * 0.75f, 0.0125f, long1, 0f);
                b.Pop();
            }
            b.Push().Translate(0f, 0.022f, -0.043f).RotateX(-22f).Scale(0.9f, 1f, 0.9f).Ball(0.018f, 0).Pop();
            return b.Build();
        }

        private const float CaneLength = 0.92f, CaneKnob = 0.03f, CaneTilt = -52f;

        // Up +Y from its foot: the shaft, the ferrule and collar, the knob
        private static void Cane(ModelBuilder b)
        {
            b.Paint("Cane", new ArtColor(0.17f, 0.09f, 0.06f), 0.3f).Soft(HeadCrease);
            b.Tube(V(0f, 0.045f, 0f), V(0f, CaneLength - CaneKnob, 0f), 0.0085f, 0.0125f, 7, false, false);
            b.Paint("Metal", new ArtColor(0.92f, 0.71f, 0.24f), 0.7f, 0.6f).Soft(HeadCrease);
            Profile(b, 7, 0f, 0f, 0.002f, 0.009f, 0.05f, 0.0105f, 0.052f, 0.008f);
            Profile(b, 7, CaneLength - 0.075f, 0.012f, CaneLength - 0.072f, 0.0165f, CaneLength - 0.052f, 0.0165f, CaneLength - 0.049f, 0.012f);
            b.Push().Translate(0f, CaneLength - CaneKnob, 0f).Ball(CaneKnob, 1).Pop();
        }

        // Across the palm, behind the thumb, with the knob a hand's breadth above the fist
        private static ArtModel HeldCane()
        {
            var b = new ModelBuilder("ScroogeCaneHeld");
            b.Push().Translate(0f, 0.012f, -0.046f).RotateZ(CaneTilt - 90f).Translate(0f, 0.14f - CaneLength, 0f);
            Cane(b);
            b.Pop();
            return b.Build();
        }

        // Under the cape, from the left hip to over the right shoulder
        private static ArtModel SlungCane()
        {
            var b = new ModelBuilder("ScroogeCaneSlung");
            b.Push().Translate(0f, 0.2f, -0.143f).RotateX(2.5f).RotateZ(-24f).Translate(0f, -0.42f, 0f);
            Cane(b);
            b.Pop();
            return b.Build();
        }
    }
}
