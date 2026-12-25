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

            Assert.AreEqual(Enum.GetValues(typeof(GoggleStyle)).Length, Gear.Goggles.Length);
            for (int i = 0; i < Gear.Goggles.Length; i++) Assert.AreEqual((GoggleStyle)i, Gear.Goggles[i].Type);
            Assert.AreEqual(Enum.GetValues(typeof(GloveStyle)).Length, Gear.Gloves.Length);
            for (int i = 0; i < Gear.Gloves.Length; i++) Assert.AreEqual((GloveStyle)i, Gear.Gloves[i].Type);
            Assert.AreEqual(Enum.GetValues(typeof(HairStyle)).Length, Gear.Hairs.Length);
            for (int i = 0; i < Gear.Hairs.Length; i++) Assert.AreEqual((HairStyle)i, Gear.Hairs[i].Type);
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
            Check(Gear.Goggles, 12);
            Check(Gear.Gloves, 12);
            Check(Gear.Hairs, 12);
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
            Assert.AreEqual(0, (int)GoggleStyle.OutfitsOwn);
            Assert.AreEqual(1, (int)GoggleStyle.None);
            Assert.AreEqual(6, (int)GoggleStyle.Shades);
            Assert.AreEqual(0, (int)GloveStyle.OutfitsOwn);
            Assert.AreEqual(5, (int)GloveStyle.PipeMitts);
            Assert.AreEqual(0, (int)HairStyle.OutfitsOwn);
            Assert.AreEqual(3, (int)HairStyle.Long);
            Assert.AreEqual(16, (int)GearSlot.Hair);
            Assert.AreEqual(17, (int)GearSlot.Skin);
        }

        [Test]
        public void UnknownNumbers_GiveTheDefault()
        {
            Assert.AreEqual(BoardTop.Sunrise, Gear.Resolve((BoardTop)57));
            Assert.AreEqual(BoardTop.Alibi, Gear.Resolve((BoardTop)0), "a saved nought is what it always was");
            Assert.AreEqual(BoardBase.Alibi, Gear.Resolve((BoardBase)0));
            Assert.AreEqual(BoardTop.Picture, Gear.Resolve(BoardTop.Picture));
            Assert.AreEqual(BoardBase.Racing, Gear.Resolve((BoardBase)(-1)));
            Assert.AreEqual(HatStyle.OutfitsOwn, Gear.Resolve((HatStyle)8));
            Assert.AreEqual(JacketStyle.Classic, Gear.Resolve((JacketStyle)8));
            Assert.AreEqual(JacketStyle.Classic, Gear.Resolve((JacketStyle)(-1)));
            Assert.AreEqual(PantsStyle.Classic, Gear.Resolve((PantsStyle)99));
            Assert.AreEqual(GoggleStyle.OutfitsOwn, Gear.Resolve((GoggleStyle)7));
            Assert.AreEqual(GloveStyle.OutfitsOwn, Gear.Resolve((GloveStyle)(-1)));
            Assert.AreEqual(HairStyle.OutfitsOwn, Gear.Resolve((HairStyle)4));
        }

        // The two faces have the same list, whatever is on it: these are its ends
        private const int First = 1, Picture = 100;

        private static int Last(bool top) => (top ? Gear.Tops.Length : Gear.Bases.Length) - 1;

        private static int Step(bool top, int at, int direction, bool hasPicture, ref int lefts)
        {
            return top ? (int)Gear.Step((BoardTop)at, direction, hasPicture, ref lefts) : (int)Gear.Step((BoardBase)at, direction, hasPicture, ref lefts);
        }

        [Test]
        public void Right_GoesRoundEveryDesignInTheList_AndThePictureOnlyWhenThereIsOne([Values] bool top, [Values] bool hasPicture)
        {
            var seen = new HashSet<int>();
            int at = First, lefts = 0, stops = Last(top) + (hasPicture ? 1 : 0);
            for (int i = 0; i < stops; i++)
            {
                Assert.IsTrue(seen.Add(at), at + " twice");
                at = Step(top, at, 1, hasPicture, ref lefts);
            }
            Assert.AreEqual(First, at, "round again");
            Assert.AreEqual(hasPicture, seen.Contains(Picture));
            Assert.IsFalse(seen.Contains(0), "one is not in the list");
        }

        [Test]
        public void Left_GoesBackToTheFirst_AndStaysThere([Values] bool top, [Values] bool hasPicture)
        {
            int at = hasPicture ? Picture : Last(top), lefts = 0;
            for (int before = hasPicture ? Last(top) + 1 : Last(top); before > First; before--)
            {
                at = Step(top, at, -1, hasPicture, ref lefts);
                Assert.AreEqual(before - 1, at);
                Assert.AreEqual(0, lefts, "none of these count");
            }
            Assert.AreEqual(First, Step(top, at, -1, hasPicture, ref lefts));
            Assert.AreEqual(First, Step(top, at, -1, hasPicture, ref lefts));
        }

        [Test]
        public void TheThirdLeftInARow_AtTheFirst_IsTheOneThatIsNotInTheList([Values] bool top, [Values] bool hasPicture)
        {
            int lefts = 0;
            Step(top, First, -1, hasPicture, ref lefts);
            Step(top, First, -1, hasPicture, ref lefts);
            Assert.AreEqual(0, Step(top, First, -1, hasPicture, ref lefts));
            Assert.AreEqual(0, lefts);

            Assert.AreEqual(First, Step(top, 0, 1, hasPicture, ref lefts), "right of it is the first");
            Assert.AreEqual(hasPicture ? Picture : Last(top), Step(top, 0, -1, hasPicture, ref lefts), "left of it is the last");
        }

        [Test]
        public void AnythingElseBetween_StartsTheCountAgain([Values] bool top)
        {
            int lefts = 0;
            Step(top, First, -1, false, ref lefts);
            Step(top, First, -1, false, ref lefts);
            int at = Step(top, First, 1, false, ref lefts);
            Assert.AreEqual(2, at);
            at = Step(top, at, -1, false, ref lefts);
            Assert.AreEqual(First, at);
            for (int i = 1; i < Gear.LeftsToAlibi; i++) Assert.AreEqual(First, Step(top, at, -1, false, ref lefts), "left " + i);

            // The player looked elsewhere, which only the menu knows
            lefts = 0;
            for (int i = 1; i < Gear.LeftsToAlibi; i++) Assert.AreEqual(First, Step(top, at, -1, false, ref lefts), "left again " + i);
            Assert.AreEqual(0, Step(top, at, -1, false, ref lefts));
        }

        [Test]
        public void Step_LeavesAPictureThatIsGone([Values] bool top)
        {
            int lefts = 0;
            Assert.AreEqual(First, Step(top, Picture, 1, false, ref lefts));
            Assert.AreEqual(Last(top), Step(top, Picture, -1, false, ref lefts));
            Assert.AreEqual(Picture, Step(top, Picture, 0, false, ref lefts), "no step is no step");
            Assert.AreEqual(2, Step(top, 57, 1, false, ref lefts), "from an unknown number as from the default, which is the first");
        }

        [Test]
        public void Next_GoesRoundTheGoggles_TheGloves_AndTheHair()
        {
            Assert.AreEqual(GoggleStyle.None, Gear.Next(GoggleStyle.OutfitsOwn, 1));
            Assert.AreEqual(GoggleStyle.OutfitsOwn, Gear.Next(GoggleStyle.Shades, 1));
            Assert.AreEqual(GoggleStyle.Shades, Gear.Next(GoggleStyle.OutfitsOwn, -1));
            Assert.AreEqual(GloveStyle.Mittens, Gear.Next(GloveStyle.OutfitsOwn, 1));
            Assert.AreEqual(GloveStyle.OutfitsOwn, Gear.Next(GloveStyle.PipeMitts, 1));
            Assert.AreEqual(GloveStyle.PipeMitts, Gear.Next(GloveStyle.OutfitsOwn, -1));
            Assert.AreEqual(HairStyle.Ponytail, Gear.Next(HairStyle.OutfitsOwn, 1));
            Assert.AreEqual(HairStyle.OutfitsOwn, Gear.Next(HairStyle.Long, 1));
            Assert.AreEqual(HairStyle.Long, Gear.Next(HairStyle.OutfitsOwn, -1));
        }

        [Test]
        public void OnlyWhatThePlayerPicked_IsInHisColours()
        {
            foreach (GoggleDefinition d in Gear.Goggles) Assert.AreEqual(d.Type != GoggleStyle.OutfitsOwn && d.Type != GoggleStyle.None, Gear.HasColors(d.Type), d.Name);
            foreach (GloveDefinition d in Gear.Gloves) Assert.AreEqual(d.Type != GloveStyle.OutfitsOwn, Gear.HasColors(d.Type), d.Name);
            foreach (HairDefinition d in Gear.Hairs) Assert.AreEqual(d.Type != HairStyle.OutfitsOwn, Gear.HasColors(d.Type), d.Name);
            Assert.IsFalse(Gear.HasColors((GoggleStyle)70));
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

            Assert.AreEqual(0x20242Cu, Gear.DefaultColor(GearSlot.GoggleFrame));
            Assert.AreEqual(0xFF8A1Eu, Gear.DefaultColor(GearSlot.GoggleLens));
            Assert.AreEqual(0x20242Cu, Gear.DefaultColor(GearSlot.Glove));
            Assert.AreEqual(0x5A6170u, Gear.DefaultColor(GearSlot.GloveTrim));
            Assert.AreEqual(0x6B4226u, Gear.DefaultColor(GearSlot.Hair));
            Assert.AreEqual(0xF0BF99u, Gear.DefaultColor(GearSlot.Skin), "what he always was");
        }

        private static float Light(CosmeticColor c) => 0.3f * c.R + 0.59f * c.G + 0.11f * c.B;

        [Test]
        public void SkinTones_GoFromTheLightestToTheDeepest_InStepsThatShow()
        {
            Assert.AreEqual(8, Gear.SkinTones.Length);
            for (int i = 0; i < Gear.SkinTones.Length; i++)
            {
                CosmeticColor c = CosmeticColor.FromHex(Gear.SkinTones[i]);
                Assert.Greater(c.R, c.G, "tone " + (i + 1));
                Assert.Greater(c.G, c.B, "tone " + (i + 1));
                if (i > 0) Assert.Greater(Light(CosmeticColor.FromHex(Gear.SkinTones[i - 1])) - Light(c), 0.06f, "tone " + (i + 1));

                // His eyes are near black, and are to be seen on every one
                Assert.Greater(Light(c), 0.2f, "tone " + (i + 1));
            }
        }

        [Test]
        public void SkinTones_StepRound_FromAnyColour()
        {
            uint at = Gear.SkinTones[0];
            for (int i = 0; i < Gear.SkinTones.Length; i++)
            {
                Assert.AreEqual(i, Gear.SkinToneIndex(at));
                at = Gear.NextSkinTone(at, 1);
            }
            Assert.AreEqual(Gear.SkinTones[0], at, "round again");
            Assert.AreEqual(Gear.SkinTones[7], Gear.NextSkinTone(at, -1));
            Assert.AreEqual(at, Gear.NextSkinTone(at, 0));

            Assert.AreEqual(-1, Gear.SkinToneIndex(0x00FF00));
            Assert.AreEqual(Gear.SkinTones[Gear.DefaultSkinTone + 1], Gear.NextSkinTone(0x00FF00, 1));
            Assert.AreEqual(Gear.SkinTones[Gear.DefaultSkinTone - 1], Gear.NextSkinTone(0x00FF00, -1));
        }

        [Test]
        public void TheLips_AreAShadeOfTheSkin()
        {
            foreach (uint tone in Gear.SkinTones)
            {
                CosmeticColor skin = CosmeticColor.FromHex(tone), lips = Gear.LipsOf(skin);
                Assert.Less(Light(lips), 0.6f * Light(skin), tone.ToString("X6"));
                Assert.Greater(lips.R / lips.G, skin.R / skin.G, tone.ToString("X6") + ": and redder");
            }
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
