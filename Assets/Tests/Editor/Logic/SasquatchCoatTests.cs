using System;
using NUnit.Framework;
using Shredsquatch.Art;
using Shredsquatch.Core;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// The Sasquatch's painted coats: each skin its own, told apart at a glance, dark along the back and light on
    /// the chest, and with no seam where the picture meets itself.
    /// </summary>
    [TestFixture]
    public class SasquatchCoatTests
    {
        private static readonly SasquatchSkinType[] Skins = (SasquatchSkinType[])Enum.GetValues(typeof(SasquatchSkinType));

        // The mean colour of a band of the picture, 0 to 255
        private static Vec3 Mean(byte[] coat, float from, float to)
        {
            double r = 0, g = 0, b = 0;
            int n = 0;
            for (int y = 0; y < SasquatchCoat.Height; y++)
            {
                for (int x = (int)(from * SasquatchCoat.Width); x < (int)(to * SasquatchCoat.Width); x++)
                {
                    int at = (y * SasquatchCoat.Width + x) * 4;
                    r += coat[at];
                    g += coat[at + 1];
                    b += coat[at + 2];
                    n++;
                }
            }
            return new Vec3((float)(r / n), (float)(g / n), (float)(b / n));
        }

        private static float Light(Vec3 c) => 0.3f * c.X + 0.59f * c.Y + 0.11f * c.Z;

        [Test]
        public void EveryCoat_IsAWholePicture_TheSameEveryTime()
        {
            foreach (SasquatchSkinType skin in Skins)
            {
                byte[] coat = SasquatchCoat.Of(skin).Paint();
                Assert.AreEqual(SasquatchCoat.Width * SasquatchCoat.Height * 4, coat.Length);
                for (int i = 3; i < coat.Length; i += 4) if (coat[i] != 255) Assert.Fail(skin + " has a hole");
                CollectionAssert.AreEqual(coat, SasquatchCoat.Of(skin).Paint(), skin.ToString());
            }
        }

        [Test]
        public void TheSkins_AreToldApartFromAfar()
        {
            for (int i = 0; i < Skins.Length; i++)
            {
                Vec3 a = Mean(SasquatchCoat.Of(Skins[i]).Paint(), 0f, SasquatchCoat.FurEnd);
                for (int j = i + 1; j < Skins.Length; j++)
                {
                    Vec3 b = Mean(SasquatchCoat.Of(Skins[j]).Paint(), 0f, SasquatchCoat.FurEnd);
                    Assert.Greater((a - b).Length, 60f, Skins[i] + " and " + Skins[j]);
                }
            }
        }

        [Test]
        public void TheChest_IsLighterThanTheBack_AndTheFaceIsNotFur()
        {
            foreach (SasquatchSkinType skin in Skins)
            {
                byte[] coat = SasquatchCoat.Of(skin).Paint();
                float back = Light(Mean(coat, 0f, 0.15f)), chest = Light(Mean(coat, 0.65f, SasquatchCoat.FurEnd));
                Assert.Greater(chest, back + 8f, skin.ToString());        // snow has only so much shade in it
                float face = Light(Mean(coat, SasquatchCoat.HideDark, SasquatchCoat.HideLight));
                Assert.Greater(chest, face + 25f, skin + ": the face shows against the fur round it");
            }
        }

        [Test]
        public void ThePicture_MeetsItselfAboveAndBelow()
        {
            byte[] coat = SasquatchCoat.Of(SasquatchSkinType.Default).Paint();
            int row = SasquatchCoat.Width * 4, last = (SasquatchCoat.Height - 1) * row, middle = SasquatchCoat.Height / 2 * row;
            long seam = 0, inside = 0;
            for (int i = 0; i < row; i++)
            {
                seam += Math.Abs(coat[i] - coat[last + i]);
                inside += Math.Abs(coat[middle + i] - coat[middle + row + i]);
            }
            Assert.Less(seam, 3 * inside + row, "a step where one picture ends and the next begins");
        }

        [Test]
        public void AnEye_IsDarkInTheMiddle_AndBurnsRoundIt()
        {
            byte[] eye = SasquatchCoat.PaintEye();
            int size = SasquatchCoat.EyeSize;
            Assert.AreEqual(size * size * 4, eye.Length);
            byte At(float x, float y) => eye[((int)((y * 0.5f + 0.5f) * size) * size + (int)((x * 0.5f + 0.5f) * size)) * 4];
            Assert.Less(At(0.05f, -0.05f), 60);
            Assert.Greater(At(0.35f, 0f), 200);
            Assert.Greater(At(-0.35f, 0f), 200);
        }
    }
}
