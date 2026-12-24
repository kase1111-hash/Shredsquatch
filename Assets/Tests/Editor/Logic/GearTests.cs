using System;
using System.Collections.Generic;
using NUnit.Framework;
using Shredsquatch.Core;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>The boards, hats, clothes and colours there are, their names, and stepping through them.</summary>
    [TestFixture]
    public class GearTests
    {
        [Test]
        public void Tables_FollowTheirEnums()
        {
            Assert.AreEqual(Enum.GetValues(typeof(BoardTop)).Length - 1, Gear.Tops.Length, "every top but the picture");
            Assert.AreEqual(Enum.GetValues(typeof(BoardBase)).Length - 1, Gear.Bases.Length, "every base but the picture");
            for (int i = 0; i < Gear.Tops.Length; i++) Assert.AreEqual(((BoardTop)i).ToString().ToUpperInvariant(), Gear.Tops[i].Name);
            for (int i = 0; i < Gear.Bases.Length; i++) Assert.AreEqual(((BoardBase)i).ToString().ToUpperInvariant(), Gear.Bases[i].Name);

            Assert.AreEqual(Enum.GetValues(typeof(HatStyle)).Length, Gear.Hats.Length);
            for (int i = 0; i < Gear.Hats.Length; i++) Assert.AreEqual((HatStyle)i, Gear.Hats[i].Type);

            Assert.AreEqual(Enum.GetValues(typeof(JacketStyle)).Length, Gear.Jackets.Length);
            for (int i = 0; i < Gear.Jackets.Length; i++) Assert.AreEqual((JacketStyle)i, Gear.Jackets[i].Type);
            Assert.AreEqual(Enum.GetValues(typeof(PantsStyle)).Length, Gear.Pants.Length);
            for (int i = 0; i < Gear.Pants.Length; i++) Assert.AreEqual((PantsStyle)i, Gear.Pants[i].Type);
        }

        [Test]
        public void SixteenBoards_AllFree_NamesShortAndDifferent()
        {
            Assert.AreEqual(16, Gear.Tops.Length);
            Assert.AreEqual(16, Gear.Bases.Length);
            Assert.AreEqual(10, Gear.HatColors.Length);
            Check(Gear.Tops, 10);
            Check(Gear.Bases, 10);
            Check(Gear.Hats, 12);
            Check(Gear.HatColors, 10);
            Assert.AreEqual(8, Gear.Jackets.Length);
            Assert.AreEqual(8, Gear.Pants.Length);
            Check(Gear.Jackets, 10);
            Check(Gear.Pants, 10);
        }

        private static void Check(CosmeticDefinition[] items, int longest)
        {
            var names = new HashSet<string>();
            foreach (CosmeticDefinition item in items)
            {
                Assert.LessOrEqual(item.Name.Length, longest, item.Name);
                Assert.IsTrue(names.Add(item.Name), item.Name + " twice");
                Assert.AreEqual(0f, item.UnlockKm, item.Name + " is free");
            }
        }

        [Test]
        public void SavedNumbers_AreFixed()
        {
            Assert.AreEqual(0, (int)BoardTop.Alibi);
            Assert.AreEqual(9, (int)BoardTop.Hearts);
            Assert.AreEqual(10, (int)BoardTop.Koi);
            Assert.AreEqual(15, (int)BoardTop.Comet);
            Assert.AreEqual(100, (int)BoardTop.Picture);
            Assert.AreEqual(0, (int)BoardBase.Alibi);
            Assert.AreEqual(9, (int)BoardBase.Bolt);
            Assert.AreEqual(10, (int)BoardBase.Swirl);
            Assert.AreEqual(15, (int)BoardBase.Donuts);
            Assert.AreEqual(100, (int)BoardBase.Picture);
            Assert.AreEqual(7, (int)HatStyle.Helmet);
            Assert.AreEqual(0, (int)JacketStyle.Classic);
            Assert.AreEqual(7, (int)JacketStyle.Zigzag);
            Assert.AreEqual(0, (int)PantsStyle.Classic);
            Assert.AreEqual(7, (int)PantsStyle.Plaid);
        }

        [Test]
        public void UnknownNumbers_GiveTheDefault()
        {
            Assert.AreEqual(BoardTop.Alibi, Gear.Resolve((BoardTop)57));
            Assert.AreEqual(BoardTop.Picture, Gear.Resolve(BoardTop.Picture));
            Assert.AreEqual(BoardBase.Alibi, Gear.Resolve((BoardBase)(-1)));
            Assert.AreEqual(HatStyle.OutfitsOwn, Gear.Resolve((HatStyle)8));
            Assert.AreEqual(JacketStyle.Classic, Gear.Resolve((JacketStyle)8));
            Assert.AreEqual(JacketStyle.Classic, Gear.Resolve((JacketStyle)(-1)));
            Assert.AreEqual(PantsStyle.Classic, Gear.Resolve((PantsStyle)99));
        }

        [TestCase(1)]
        [TestCase(-1)]
        public void Next_VisitsEveryTopOnce_AndThePictureOnlyWhenThereIsOne(int direction)
        {
            foreach (bool hasPicture in new[] { false, true })
            {
                var seen = new HashSet<BoardTop>();
                BoardTop at = BoardTop.Alibi;
                int stops = Gear.Tops.Length + (hasPicture ? 1 : 0);
                for (int i = 0; i < stops; i++)
                {
                    Assert.IsTrue(seen.Add(at), at + " twice");
                    at = Gear.Next(at, direction, hasPicture);
                }
                Assert.AreEqual(BoardTop.Alibi, at, "round again");
                Assert.AreEqual(hasPicture, seen.Contains(BoardTop.Picture));
            }
        }

        [Test]
        public void Next_StepsOffAPictureThatIsGone()
        {
            Assert.AreEqual(BoardTop.Alibi, Gear.Next(BoardTop.Picture, 1, false));
            Assert.AreEqual(BoardTop.Comet, Gear.Next(BoardTop.Picture, -1, false));
            Assert.AreEqual(BoardBase.Alibi, Gear.Next(BoardBase.Picture, 1, true));
            Assert.AreEqual(BoardBase.Donuts, Gear.Next(BoardBase.Picture, -1, true));
            Assert.AreEqual(BoardBase.Picture, Gear.Next(BoardBase.Alibi, -1, true));
            Assert.AreEqual(BoardBase.Picture, Gear.Next(BoardBase.Picture, 0, false), "no step is no step");
        }

        [Test]
        public void Next_GoesRoundTheHats()
        {
            Assert.AreEqual(HatStyle.Bobble, Gear.Next(HatStyle.OutfitsOwn, 1));
            Assert.AreEqual(HatStyle.OutfitsOwn, Gear.Next(HatStyle.Helmet, 1));
            Assert.AreEqual(HatStyle.Helmet, Gear.Next(HatStyle.OutfitsOwn, -1));
        }

        [Test]
        public void Next_GoesRoundTheClothes()
        {
            Assert.AreEqual(JacketStyle.Puffer, Gear.Next(JacketStyle.Classic, 1));
            Assert.AreEqual(JacketStyle.Classic, Gear.Next(JacketStyle.Zigzag, 1));
            Assert.AreEqual(JacketStyle.Zigzag, Gear.Next(JacketStyle.Classic, -1));
            Assert.AreEqual(PantsStyle.Baggy, Gear.Next(PantsStyle.Classic, 1));
            Assert.AreEqual(PantsStyle.Plaid, Gear.Next(PantsStyle.Classic, -1));
            foreach (PantsDefinition pants in Gear.Pants) Assert.AreEqual(pants.Type != PantsStyle.Classic, Gear.HasTrim(pants.Type), pants.Name);
        }

        [Test]
        public void HatColors_StepFromAnyColours()
        {
            for (int i = 0; i < Gear.HatColors.Length; i++)
            {
                Assert.AreEqual(i, Gear.HatColorIndex(Gear.HatColors[i].Main, Gear.HatColors[i].Trim));
            }
            Assert.AreEqual(-1, Gear.HatColorIndex(0x123456, 0x654321));
            Assert.AreEqual(0, Gear.NextHatColor(-1, 1));
            Assert.AreEqual(9, Gear.NextHatColor(-1, -1));
            Assert.AreEqual(0, Gear.NextHatColor(9, 1));
            Assert.AreEqual(4, Gear.NextHatColor(5, -1));
        }

        [Test]
        public void DefaultColors_AreTheAgreedOnes()
        {
            Assert.AreEqual(0x23262Eu, Gear.DefaultColor(GearSlot.Bindings));
            Assert.AreEqual(0x3A3F4Bu, Gear.DefaultColor(GearSlot.Straps));
            Assert.AreEqual(Gear.HatColors[0].Main, Gear.DefaultColor(GearSlot.Hat));
            Assert.AreEqual(Gear.HatColors[0].Trim, Gear.DefaultColor(GearSlot.HatTrim));

            // What the Classic outfit has always worn: its finishes, in whole numbers
            Assert.AreEqual(0xF2661Au, Gear.DefaultColor(GearSlot.Jacket));
            Assert.AreEqual(0x1F2640u, Gear.DefaultColor(GearSlot.JacketTrim));
            Assert.AreEqual(0x1F2640u, Gear.DefaultColor(GearSlot.Pants));
        }

        // Black boots and white ones alike: the trim is told from the boot
        [TestCase(0x000000u)]
        [TestCase(0xFFFFFFu)]
        [TestCase(0x33291Fu)]
        [TestCase(0x808080u)]
        [TestCase(0xFF0000u)]
        public void BootTrim_ShowsAgainstTheBoot(uint boot)
        {
            CosmeticColor b = CosmeticColor.FromHex(boot), t = Gear.TrimOf(b);
            float apart = Math.Abs(b.R - t.R) + Math.Abs(b.G - t.G) + Math.Abs(b.B - t.B);
            Assert.Greater(apart, 0.45f);
            foreach (float v in new[] { t.R, t.G, t.B }) Assert.That(v, Is.InRange(0f, 1f));
        }
    }
}
