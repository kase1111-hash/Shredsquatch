using NUnit.Framework;
using UnityEngine;
using Shredsquatch.Core;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>The gear choices: what they are at first, that they are kept, and when they say they changed.</summary>
    [TestFixture]
    public class GearSettingsTests
    {
        private GearPrefsKeeper _kept;
        private int _changes;

        [SetUp]
        public void SetUp()
        {
            _kept = new GearPrefsKeeper();
            _changes = 0;
            GearSettings.Changed += Count;
        }

        [TearDown]
        public void TearDown()
        {
            GearSettings.Changed -= Count;
            _kept.Restore();
        }

        private void Count() => _changes++;

        [Test]
        public void AtFirst_NothingIsPicked()
        {
            Assert.AreEqual(BoardTop.Sunrise, GearSettings.Top);
            Assert.AreEqual(BoardBase.Racing, GearSettings.Base);
            Assert.AreEqual(HatStyle.OutfitsOwn, GearSettings.Hat);
            Assert.AreEqual(JacketStyle.Classic, GearSettings.Jacket);
            Assert.AreEqual(PantsStyle.Classic, GearSettings.Pants);
            Assert.AreEqual(GoggleStyle.OutfitsOwn, GearSettings.Goggles);
            Assert.AreEqual(GloveStyle.OutfitsOwn, GearSettings.Gloves);
            Assert.AreEqual(HairStyle.OutfitsOwn, GearSettings.Hair);
            foreach (GearSlot slot in System.Enum.GetValues(typeof(GearSlot)))
            {
                Assert.IsFalse(GearSettings.HasColor(slot), slot.ToString());
                Assert.AreEqual(0x112233u, GearSettings.GetColor(slot, 0x112233));
                Assert.AreEqual(Gear.DefaultColor(slot), GearSettings.GetColor(slot));
            }
            Assert.AreEqual(string.Empty, GearSettings.TopFit);
        }

        [Test]
        public void Choices_AreKept()
        {
            GearSettings.Top = BoardTop.Pines;
            GearSettings.Base = BoardBase.Picture;
            GearSettings.Hat = HatStyle.Trapper;
            GearSettings.Jacket = JacketStyle.Flannel;
            GearSettings.Pants = PantsStyle.Bibs;
            GearSettings.Goggles = GoggleStyle.None;
            GearSettings.Gloves = GloveStyle.PipeMitts;
            GearSettings.Hair = HairStyle.Long;
            GearSettings.SetColor(GearSlot.PantsTrim, 0x010203);
            GearSettings.SetColor(GearSlot.Hair, 0x00FFAA);
            GearSettings.SetColor(GearSlot.Skin, Gear.SkinTones[5]);
            GearSettings.SetColor(GearSlot.Boots, 0x000000);
            GearSettings.SetColor(GearSlot.HatTrim, 0xFFFFFF);
            GearSettings.BaseFit = "v1;1.5";
            GearSettings.Reload();

            Assert.AreEqual(BoardTop.Pines, GearSettings.Top);
            Assert.AreEqual(BoardBase.Picture, GearSettings.Base);
            Assert.AreEqual(HatStyle.Trapper, GearSettings.Hat);
            Assert.AreEqual(JacketStyle.Flannel, GearSettings.Jacket);
            Assert.AreEqual(PantsStyle.Bibs, GearSettings.Pants);
            Assert.AreEqual(GoggleStyle.None, GearSettings.Goggles);
            Assert.AreEqual(GloveStyle.PipeMitts, GearSettings.Gloves);
            Assert.AreEqual(HairStyle.Long, GearSettings.Hair);
            Assert.AreEqual(0x010203u, GearSettings.GetColor(GearSlot.PantsTrim));
            Assert.AreEqual(0x00FFAAu, GearSettings.GetColor(GearSlot.Hair));
            Assert.AreEqual(5, Gear.SkinToneIndex(GearSettings.GetColor(GearSlot.Skin)));
            Assert.IsTrue(GearSettings.HasColor(GearSlot.Boots), "black is a colour too");
            Assert.AreEqual(0x000000u, GearSettings.GetColor(GearSlot.Boots, 0x112233));
            Assert.AreEqual(0xFFFFFFu, GearSettings.GetColor(GearSlot.HatTrim));
            Assert.AreEqual("v1;1.5", GearSettings.BaseFit);
        }

        [Test]
        public void Changed_IsRaisedOnceAChange()
        {
            GearSettings.SetColor(GearSlot.Straps, 0x123456);
            GearSettings.SetColor(GearSlot.Straps, 0x123456);
            Assert.AreEqual(1, _changes);
            GearSettings.SetHatColors(0x111111, 0x222222);
            GearSettings.SetHatColors(0x111111, 0x222222);
            Assert.AreEqual(2, _changes);
            GearSettings.ClearColor(GearSlot.Straps);
            GearSettings.ClearColor(GearSlot.Straps);
            Assert.AreEqual(3, _changes);
            GearSettings.Reset();
            GearSettings.Reset();
            Assert.AreEqual(4, _changes);
            Assert.IsFalse(GearSettings.HasColor(GearSlot.Hat));

            GearSettings.Jacket = JacketStyle.Anorak;
            GearSettings.Jacket = JacketStyle.Anorak;
            Assert.AreEqual(5, _changes);
            GearSettings.Pants = PantsStyle.Camo;
            GearSettings.Pants = PantsStyle.Camo;
            Assert.AreEqual(6, _changes);
            GearSettings.Reset();
            Assert.AreEqual(7, _changes);
            Assert.AreEqual(JacketStyle.Classic, GearSettings.Jacket);
            Assert.AreEqual(PantsStyle.Classic, GearSettings.Pants);

            // Each of these alone is something to put back
            GearSettings.Goggles = GoggleStyle.Visor;
            GearSettings.Goggles = GoggleStyle.Visor;
            Assert.AreEqual(8, _changes);
            GearSettings.Reset();
            Assert.AreEqual(9, _changes);
            Assert.AreEqual(GoggleStyle.OutfitsOwn, GearSettings.Goggles);
            GearSettings.Gloves = GloveStyle.Mittens;
            GearSettings.Reset();
            Assert.AreEqual(11, _changes);
            Assert.AreEqual(GloveStyle.OutfitsOwn, GearSettings.Gloves);
            GearSettings.Hair = HairStyle.Ponytail;
            GearSettings.Reset();
            Assert.AreEqual(13, _changes);
            Assert.AreEqual(HairStyle.OutfitsOwn, GearSettings.Hair);
            GearSettings.Reload();
            Assert.AreEqual(HairStyle.OutfitsOwn, GearSettings.Hair, "and not only for now");
        }

        // Whoever picked it, or had it before there was another first design, still has it
        [Test]
        public void ASavedNought_IsStillItsBoard()
        {
            PlayerPrefs.SetInt("GearTop", 0);
            PlayerPrefs.SetInt("GearBase", 0);
            GearSettings.Reload();
            Assert.AreEqual((BoardTop)0, GearSettings.Top);
            Assert.AreEqual((BoardBase)0, GearSettings.Base);
        }

        [Test]
        public void Reset_KeepsHowThePicturesLie()
        {
            GearSettings.TopFit = "v1;2";
            GearSettings.Top = BoardTop.Picture;
            GearSettings.Reset();
            Assert.AreEqual(BoardTop.Sunrise, GearSettings.Top);
            Assert.AreEqual("v1;2", GearSettings.TopFit);
        }

        [Test]
        public void ASaveFromAnotherVersion_GivesTheDefaults()
        {
            PlayerPrefs.SetInt("GearTop", 63);
            PlayerPrefs.SetInt("GearHat", -4);
            PlayerPrefs.SetInt("GearJacket", 8);
            PlayerPrefs.SetInt("GearPants", -1);
            PlayerPrefs.SetInt("GearGoggles", 70);
            PlayerPrefs.SetInt("GearGloves", -2);
            PlayerPrefs.SetInt("GearHair", 44);
            GearSettings.Reload();
            Assert.AreEqual(BoardTop.Sunrise, GearSettings.Top);
            Assert.AreEqual(HatStyle.OutfitsOwn, GearSettings.Hat);
            Assert.AreEqual(JacketStyle.Classic, GearSettings.Jacket);
            Assert.AreEqual(PantsStyle.Classic, GearSettings.Pants);
            Assert.AreEqual(GoggleStyle.OutfitsOwn, GearSettings.Goggles);
            Assert.AreEqual(GloveStyle.OutfitsOwn, GearSettings.Gloves);
            Assert.AreEqual(HairStyle.OutfitsOwn, GearSettings.Hair);
        }
    }
}
