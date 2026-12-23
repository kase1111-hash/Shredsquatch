using System;
using System.Collections.Generic;
using NUnit.Framework;
using Shredsquatch.Art;
using Shredsquatch.Core;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>The cloth of the jackets and the pants: the same every time, one unlike the other, and in the player's two colours.</summary>
    [TestFixture]
    public class ClothesPaintTests
    {
        private const int Pixels = ClothesPaint.Width * ClothesPaint.Height;

        private static List<(string Name, byte[] Mask, bool Patterned)> All()
        {
            var all = new List<(string, byte[], bool)>();
            foreach (JacketDefinition jacket in Gear.Jackets)
            {
                bool plain = jacket.Type == JacketStyle.Classic;
                all.Add(("jacket " + jacket.Name, ClothesPaint.Paint(jacket.Type), !plain));
            }
            foreach (PantsDefinition pants in Gear.Pants) all.Add(("pants " + pants.Name, ClothesPaint.Paint(pants.Type), Gear.HasTrim(pants.Type)));
            return all;
        }

        [Test]
        public void Cloth_IsTheSameEveryTime_AndHasBothColours()
        {
            List<(string Name, byte[] Mask, bool Patterned)> first = All(), again = All();
            for (int i = 0; i < first.Count; i++)
            {
                Assert.AreEqual(Pixels * ClothesPaint.MaskBytes, first[i].Mask.Length, first[i].Name);
                CollectionAssert.AreEqual(first[i].Mask, again[i].Mask, first[i].Name);
                if (!first[i].Patterned) continue;

                int trim = 0, main = 0;
                for (int p = 0; p < Pixels; p++)
                {
                    if (first[i].Mask[p * 2] > 200) trim++;
                    else if (first[i].Mask[p * 2] < 55) main++;
                    Assert.GreaterOrEqual(first[i].Mask[p * 2 + 1], 60, first[i].Name + ": a fold is no hole");
                }
                Assert.Greater(trim, Pixels / 50, first[i].Name + " shows the trim's colour");
                Assert.Greater(main, Pixels / 5, first[i].Name + " shows its own colour");
            }
        }

        [Test]
        public void NoTwoOfAKind_AreAlike()
        {
            List<(string Name, byte[] Mask, bool Patterned)> all = All();
            for (int i = 0; i < all.Count; i++)
            {
                for (int k = i + 1; k < all.Count; k++)
                {
                    if (i < Gear.Jackets.Length != k < Gear.Jackets.Length) continue;
                    int apart = 0;
                    for (int m = 0; m < all[i].Mask.Length; m++)
                    {
                        if (Math.Abs(all[i].Mask[m] - all[k].Mask[m]) > 12) apart++;
                    }
                    Assert.Greater(apart, all[i].Mask.Length / 100, all[i].Name + " and " + all[k].Name);
                }
            }
        }

        [Test]
        public void ThePattern_MeetsItselfAtTheBack()
        {
            foreach ((string name, byte[] mask, bool _) in All())
            {
                foreach (ClothArea area in Enum.GetValues(typeof(ClothArea)))
                {
                    int torn = 0, rows = 0;
                    for (float y = 0f; y < 0.4f; y += 0.004f)
                    {
                        rows++;
                        int a = At(ClothesPaint.Place(area, -1f, y)), b = At(ClothesPaint.Place(area, 1f, y));
                        if (Math.Abs(mask[a] - mask[b]) > 100) torn++;
                    }
                    // An edge that runs down the seam may be a pixel off
                    Assert.LessOrEqual(torn, rows / 8, name + " on the " + area);
                }
            }
        }

        private static int At(Vec2 uv)
        {
            int x = Math.Min((int)(uv.X * ClothesPaint.Width), ClothesPaint.Width - 1), y = (int)(uv.Y * ClothesPaint.Height);
            return (y * ClothesPaint.Width + x) * ClothesPaint.MaskBytes;
        }

        [Test]
        public void Dye_GivesThePickedColours_AndTheirMixes()
        {
            byte even = ClothesPaint.Even;
            byte[] mask = { 0, even, 255, even, 128, even, 0, (byte)(even / 2), 255, 255 };
            var rgba = new byte[5 * 4];
            ClothesPaint.Dye(mask, 0x204060, 0xE0C0FF, rgba);
            CollectionAssert.AreEqual(new byte[] { 0x20, 0x40, 0x60, 255 }, Pixel(rgba, 0), "the main colour as it was picked");
            CollectionAssert.AreEqual(new byte[] { 0xE0, 0xC0, 0xFF, 255 }, Pixel(rgba, 1), "and the trim's");
            Assert.AreEqual(0x80, Pixel(rgba, 2)[0], 1, "between the two");
            Assert.AreEqual(0x10, Pixel(rgba, 3)[0], 1, "a fold is darker");
            Assert.AreEqual(255, Pixel(rgba, 4)[2], "and nothing goes round past white");
        }

        private static byte[] Pixel(byte[] rgba, int i) => new[] { rgba[i * 4], rgba[i * 4 + 1], rgba[i * 4 + 2], rgba[i * 4 + 3] };

        [Test]
        public void Dye_MakesNothingNew()
        {
            byte[] mask = ClothesPaint.Paint(JacketStyle.Flannel);
            var rgba = new byte[Pixels * 4];
            ClothesPaint.Dye(mask, 1, 2, rgba);
            long before = GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < 20; i++) ClothesPaint.Dye(mask, (uint)i, 0xFFFFFF, rgba);
            Assert.Less(GC.GetAllocatedBytesForCurrentThread() - before, 1000);
        }
    }
}
