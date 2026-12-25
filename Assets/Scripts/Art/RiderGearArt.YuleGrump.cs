using System;

namespace Shredsquatch.Art
{
    // The Yule Grump: a mossy, shaggy creature of the woods who cannot stand the holidays, in a red coat
    // with cream fluff that was plainly made for somebody else. Tufted ears that no hat covers, a brow like
    // a hedge, and an underbite with two teeth standing up out of it.
    public static partial class RiderGearArt
    {
        private const float GrumpCoatGirth = 1.12f, GrumpArmGirth = 1.12f, GrumpHandGirth = 1.16f, GrumpThighGirth = 1.14f, GrumpShinGirth = 1.16f;

        private static RiderOutfitArt YuleGrump()
        {
            var coat = new Finish("Coat", new ArtColor(0.72f, 0.09f, 0.11f), 0.15f);
            var moss = new Finish("Fur", new ArtColor(0.36f, 0.4f, 0.2f), 0.1f);
            var fluff = new Finish("Fluff", new ArtColor(0.95f, 0.91f, 0.8f), 0.1f);

            var outfit = new RiderOutfitArt(RiderLook.YuleGrump);
            outfit.Set(RiderSlot.Torso, coat.Surface, GrumpCoatGirth, ArtTexture.Fleece);
            outfit.Set(RiderSlot.Head, moss.Surface, 1f, ArtTexture.Fleece);
            outfit.Set(RiderSlot.UpperArm, coat.Surface, GrumpArmGirth, ArtTexture.Fleece);
            outfit.Set(RiderSlot.Forearm, coat.Surface, GrumpArmGirth, ArtTexture.Fleece);
            outfit.Set(RiderSlot.Hand, moss.Surface, GrumpHandGirth, ArtTexture.Fleece);
            outfit.Set(RiderSlot.Thigh, moss.Surface, GrumpThighGirth, ArtTexture.Fleece);
            outfit.Set(RiderSlot.Shin, moss.Surface, GrumpShinGirth, ArtTexture.Fleece);
            outfit.Set(RiderSlot.Foot, new Finish("Boots", new ArtColor(0.13f, 0.11f, 0.1f), 0.3f).Surface);

            outfit.Add("Rider/YuleGrump/Face", RiderSocket.Head, RiderGearShow.Always, RiderLayer.Face, () => GrumpFace(moss));
            outfit.Add("Rider/YuleGrump/Hat", RiderSocket.Head, RiderGearShow.Always, RiderLayer.Hat, () => GrumpHat(coat, fluff));
            outfit.AddFitted("Rider/YuleGrump/Coat", RiderSocket.Torso, RiderGearShow.Always, () => GrumpCoat(coat, fluff));
            for (int side = 0; side < 2; side++)
            {
                outfit.AddFitted("Rider/YuleGrump/Cuff", side == 0 ? RiderSocket.ForearmLeft : RiderSocket.ForearmRight, RiderGearShow.Always, () => GrumpCuff(fluff));
                outfit.AddFitted("Rider/YuleGrump/Paw", side == 0 ? RiderSocket.HandLeft : RiderSocket.HandRight, RiderGearShow.Always, () => GrumpPaw(moss));
                outfit.AddFitted("Rider/YuleGrump/Thigh", side == 0 ? RiderSocket.ThighLeft : RiderSocket.ThighRight, RiderGearShow.Always, () => GrumpThigh(moss));
                outfit.AddFitted("Rider/YuleGrump/Shin", side == 0 ? RiderSocket.ShinLeft : RiderSocket.ShinRight, RiderGearShow.Always, () => GrumpShin(moss));
            }
            AddSnowball(outfit);
            return outfit;
        }

        private static ArtModel GrumpFace(Finish moss)
        {
            var b = new ModelBuilder("YuleGrumpFace");

            // Jowls all round, longer to the sides, and a ruff at the nape for the camera behind him
            Paint(b, moss);
            b.Soft(HeadCrease).Texture(ArtTexture.Fleece);
            Surface head = OnHead;
            Locks(b, head, 52f, 308f, 13, 0.022f, -0.06f, 0.026f, 3);
            Locks(b, head, 40f, 320f, 12, -0.02f, -0.062f, 0.036f, 4);
            Locks(b, head, 34f, 326f, 11, -0.06f, -0.062f, 0.034f, 5);

            // Ears like a lynx's, out to the sides under the hat
            for (int side = -1; side <= 1; side += 2)
            {
                b.Push().Translate(side * 0.108f, -0.006f, -0.018f).RotateZ(-side * 66f).Scale(1f, 1f, 0.45f);
                Profile(b, 7, 0f, 0.036f, 0.045f, 0.034f, 0.085f, 0.018f, 0.118f, 0f);
                b.Pop();
            }

            // A muzzle of bare skin, the lower jaw further out than the upper
            b.Paint("Skin", new ArtColor(0.6f, 0.6f, 0.36f), 0.2f).Soft(80f);
            b.Push().Translate(0f, -0.034f, 0.102f).Scale(1.3f, 0.62f, 0.85f).Ball(0.046f, 1).Pop();
            b.Push().Translate(0f, -0.083f, 0.097f).Scale(1.42f, 0.6f, 1f).Ball(0.05f, 1).Pop();
            for (int side = -1; side <= 1; side += 2)
            {
                b.Push().Translate(side * 0.142f, 0.012f, -0.006f).RotateZ(-side * 66f).Scale(0.62f, 1f, 0.3f);
                Profile(b, 5, -0.03f, 0.02f, 0.02f, 0.026f, 0.055f, 0f);
                b.Pop();
            }

            // A smirk that goes up on one side only, a wide dark nose and the pupils
            b.Paint("Dark", new ArtColor(0.13f, 0.09f, 0.09f), 0.3f).Soft(180f);
            Patch(b, 8, 1, (s, t) =>
            {
                float side = s * 2f - 1f;
                float y = -0.06f + 0.004f * side + 0.032f * MathF.Max(0f, side) * side + (t - 0.5f) * 0.011f * (1.1f - side * side);
                float ahead = MathF.Sqrt(MathF.Max(0f, 1f - side * side * 0.62f));
                return new Vec3(side * 0.067f, y, 0.085f + 0.066f * ahead);
            });
            b.Push().Translate(0f, -0.014f, 0.143f).Scale(1.45f, 0.85f, 0.8f).Ball(0.019f, 1).Pop();
            for (int side = -1; side <= 1; side += 2)
            {
                b.Push().Translate(side * 0.037f, 0.012f, 0.1375f).Scale(1f, 1.1f, 0.5f).Ball(0.0095f, 0).Pop();
            }

            // Stubs of horns, in front of the ears and out under the edge of the hat
            b.Paint("Teeth", new ArtColor(0.93f, 0.87f, 0.7f), 0.3f).Soft(60f);
            for (int side = -1; side <= 1; side += 2)
            {
                b.Push().Translate(side * 0.082f, 0.04f, 0.078f).RotateZ(-side * 58f).RotateX(18f);
                Profile(b, 6, 0f, 0.021f, 0.034f, 0.017f);
                b.Translate(0f, 0.034f, 0f).RotateZ(side * 34f);
                Profile(b, 6, 0f, 0.017f, 0.022f, 0.011f, 0.04f, 0f);
                b.Pop();
            }

            b.Paint("Eyes", new ArtColor(0.97f, 0.93f, 0.72f), 0.6f).Soft(180f);
            for (int side = -1; side <= 1; side += 2)
            {
                b.Push().Translate(side * 0.042f, 0.013f, 0.109f).Scale(1.05f, 0.95f, 1f).Ball(0.026f, 1).Pop();
            }

            // The brow: a hedge that meets over the nose, so low that he looks out from under it
            b.Paint("Brow", new ArtColor(0.19f, 0.22f, 0.1f), 0.1f).Soft(HeadCrease).Texture(ArtTexture.Fleece);
            for (int side = -1; side <= 1; side += 2)
            {
                b.Push().Translate(side * 0.036f, 0.0365f, 0.123f).RotateY(side * 14f).RotateZ(side * 17f).Scale(1.6f, 0.52f, 0.85f).Ball(0.026f, 1, 0.14f, 6).Pop();
            }

            // Two teeth from below, one of them the bigger
            b.Paint("Teeth", new ArtColor(0.93f, 0.87f, 0.7f), 0.3f).Soft(60f);
            for (int side = -1; side <= 1; side += 2)
            {
                b.Push().Translate(side * 0.034f, -0.07f, 0.14f).RotateZ(side * -7f);
                Profile(b, 5, 0f, 0.0085f, 0.016f, 0.0075f, side > 0 ? 0.034f : 0.028f, 0f);
                b.Pop();
            }
            return b.Build();
        }

        // A nightcap of a hat: the cloth is too long, so it falls over backwards with the ball at its end
        private static ArtModel GrumpHat(Finish coat, Finish fluff)
        {
            var b = new ModelBuilder("YuleGrumpHat");
            Paint(b, coat);
            b.Soft(HeadCrease).Texture(ArtTexture.Fleece);
            b.Push().Translate(0f, 0.012f, -0.008f).RotateX(-11f);
            Bend(b, 14, 0.03f, 0f, 0.134f, 0.075f, -0.002f, 0.129f, 0.115f, -0.016f, 0.111f, 0.145f, -0.046f, 0.088f,
                0.152f, -0.09f, 0.068f, 0.128f, -0.135f, 0.053f, 0.075f, -0.166f, 0.042f, 0.01f, -0.18f, 0.031f, -0.05f, -0.18f, 0.018f);

            // The crown behind the fold, which would else be open where the cloth turns back over it
            Profile(b, 8, 0.07f, 0.122f, 0.112f, 0.082f, 0.126f, 0f);

            Paint(b, fluff);
            b.Soft(HeadCrease).Texture(ArtTexture.Fleece);
            Fluff(b, 16, true, 0.027f, 0.12f, 12, t =>
            {
                float a = t * MathF.PI * 2f;
                return new Vec3(MathF.Sin(a) * 0.13f, 0.047f, MathF.Cos(a) * 0.13f);
            }, FromAxis);
            b.Push().Translate(0f, -0.083f, -0.182f).Ball(0.044f, 1, 0.12f, 9).Pop();
            b.Pop();
            return b.Build();
        }

        // Round a paunch: the fluff up the front and round the hem and the collar, the belt and its buckle
        private static ArtModel GrumpCoat(Finish coat, Finish fluff)
        {
            var b = new ModelBuilder("YuleGrumpCoat");
            Surface torso = OnTorso(GrumpCoatGirth);
            Surface belly = (azimuth, y, proud) =>
            {
                float a = azimuth * MathF.PI / 180f, ahead = MathF.Max(0f, MathF.Cos(a)), up = (y - 0.15f) / 0.17f;
                float paunch = 0.055f * ahead * ahead * MathF.Max(0f, 1f - up * up);
                return torso(azimuth, y, proud + paunch);
            };

            // The coat in front, over the paunch, and the skirt of it under the belt
            Paint(b, coat);
            b.Soft(HeadCrease).Texture(ArtTexture.Fleece);
            Sheet(b, 9, 5, (s, t) => belly((s - 0.5f) * 170f, 0.32f * t - 0.005f, 0.002f), FromAxis);
            Sheet(b, 16, 2, (s, t) => torso(s * 360f, -0.085f + 0.1f * t, 0.018f - 0.014f * t), FromAxis);

            Paint(b, fluff);
            b.Soft(HeadCrease).Texture(ArtTexture.Fleece);
            Fluff(b, 16, true, 0.028f, 0.12f, 21, t => torso(t * 360f, -0.085f, 0.012f), FromAxis);
            Fluff(b, 12, true, 0.032f, 0.12f, 22, t =>
            {
                float a = t * MathF.PI * 2f;
                return new Vec3(MathF.Sin(a) * 0.1f, 0.545f + 0.012f * MathF.Cos(a + MathF.PI), MathF.Cos(a) * 0.092f);
            }, FromAxis);
            Fluff(b, 8, false, 0.022f, 0.12f, 23, t => belly(0f, -0.06f + 0.56f * t, 0.002f), FromAxis);

            b.Paint("Belt", new ArtColor(0.09f, 0.08f, 0.08f), 0.3f).Soft(HeadCrease);
            Sheet(b, 18, 1, (s, t) => belly(s * 360f, 0.062f + 0.052f * t, 0.012f), FromAxis);
            Sheet(b, 18, 1, (s, t) => belly(s * 360f, 0.114f, 0.012f - 0.012f * t), p => Vec3.Up);
            Sheet(b, 18, 1, (s, t) => belly(s * 360f, 0.062f, 0.012f * t), p => Vec3.Up * -1f);

            // It lies over the fluff
            b.Paint("Metal", new ArtColor(0.86f, 0.66f, 0.24f), 0.6f, 0.5f);
            Vec3 buckle = belly(0f, 0.088f, 0.03f);
            b.Push().Translate(0f, buckle.Y, buckle.Z);
            for (int side = -1; side <= 1; side += 2)
            {
                b.Push().Translate(side * 0.036f, 0f, 0f).Box(0.014f, 0.078f, 0.014f).Pop();
                b.Push().Translate(0f, side * 0.032f, 0f).Box(0.062f, 0.014f, 0.014f).Pop();
            }
            b.Push().Translate(0.012f, 0f, 0.002f).Box(0.036f, 0.01f, 0.012f).Pop();
            b.Pop();
            return b.Build();
        }

        private static ArtModel GrumpCuff(Finish fluff)
        {
            var b = new ModelBuilder("YuleGrumpCuff");
            Paint(b, fluff);
            b.Soft(HeadCrease).Texture(ArtTexture.Fleece);
            Surface arm = OnLoft(RiderBodyPiece.Forearm, GrumpArmGirth);
            Fluff(b, 9, true, 0.024f, 0.12f, 31, t => arm(t * 360f, 0.268f, 0.006f), FromAxis);
            return b.Build();
        }

        // The backs of his hands: the fur comes out of the cuff and hangs over the knuckles
        private static ArtModel GrumpPaw(Finish moss)
        {
            var b = new ModelBuilder("YuleGrumpPaw");
            Paint(b, moss);
            b.Soft(HeadCrease).Texture(ArtTexture.Fleece);
            Surface hand = (azimuth, along, proud) =>
            {
                float a = azimuth * MathF.PI / 180f, narrow = along > 0.05f ? 1f - (along - 0.05f) * 6f : 1f;
                return new Vec3(MathF.Sin(a) * (0.055f * narrow + proud), along, MathF.Cos(a) * (0.038f * narrow + proud));
            };
            Locks(b, hand, 0f, 360f, 7, -0.05f, 0.075f, 0.022f, 41);
            Locks(b, hand, -110f, 110f, 5, -0.005f, 0.085f, 0.02f, 42);
            return b.Build();
        }

        private static ArtModel GrumpThigh(Finish moss)
        {
            var b = new ModelBuilder("YuleGrumpThigh");
            Paint(b, moss);
            b.Soft(HeadCrease).Texture(ArtTexture.Fleece);
            Surface leg = OnLoft(RiderBodyPiece.Thigh, GrumpThighGirth);
            Locks(b, leg, 0f, 360f, 9, 0.09f, 0.1f, 0.024f, 51);
            Locks(b, leg, 20f, 380f, 9, 0.18f, 0.1f, 0.026f, 52);
            Locks(b, leg, 0f, 360f, 8, 0.28f, 0.1f, 0.026f, 53);
            return b.Build();
        }

        // Over the tops of his boots, which it hides
        private static ArtModel GrumpShin(Finish moss)
        {
            var b = new ModelBuilder("YuleGrumpShin");
            Paint(b, moss);
            b.Soft(HeadCrease).Texture(ArtTexture.Fleece);
            Surface leg = OnLoft(RiderBodyPiece.Shin, GrumpShinGirth);
            Locks(b, leg, 0f, 360f, 9, 0.1f, 0.1f, 0.022f, 61);
            Locks(b, leg, 20f, 380f, 9, 0.18f, 0.1f, 0.026f, 62);
            Locks(b, leg, 0f, 360f, 9, 0.26f, 0.11f, 0.034f, 63);
            return b.Build();
        }
    }
}
