using System.Collections.Generic;
using NUnit.Framework;
using Shredsquatch.Core;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// Sasquatch skins and board trails: which exist, what distance unlocks each, and how the
    /// settings rows step through the unlocked ones.
    /// </summary>
    [TestFixture]
    public class CosmeticsTests
    {
        private const SasquatchSkinType Default = SasquatchSkinType.Default;
        private const SasquatchSkinType Yeti = SasquatchSkinType.ClassicYeti;
        private const SasquatchSkinType Abominable = SasquatchSkinType.Abominable;
        private const SasquatchSkinType Golden = SasquatchSkinType.Golden;

        private const BoardTrailType None = BoardTrailType.None;
        private const BoardTrailType Fire = BoardTrailType.Fire;
        private const BoardTrailType Rainbow = BoardTrailType.Rainbow;
        private const BoardTrailType Lightning = BoardTrailType.Lightning;

        [Test]
        public void Tables_AreInEnumOrderWithDistinctNames()
        {
            Assert.AreEqual(System.Enum.GetValues(typeof(SasquatchSkinType)).Length, Cosmetics.Skins.Length);
            Assert.AreEqual(System.Enum.GetValues(typeof(BoardTrailType)).Length, Cosmetics.Trails.Length);

            var names = new HashSet<string>();
            for (int i = 0; i < Cosmetics.Skins.Length; i++)
            {
                Assert.AreEqual((SasquatchSkinType)i, Cosmetics.Skins[i].Type);
                Assert.AreSame(Cosmetics.Skins[i], Cosmetics.Skin((SasquatchSkinType)i));
                Assert.IsFalse(string.IsNullOrEmpty(Cosmetics.Skins[i].Name));
                Assert.IsTrue(names.Add(Cosmetics.Skins[i].Name), Cosmetics.Skins[i].Name);
            }

            names.Clear();
            for (int i = 0; i < Cosmetics.Trails.Length; i++)
            {
                Assert.AreEqual((BoardTrailType)i, Cosmetics.Trails[i].Type);
                Assert.AreSame(Cosmetics.Trails[i], Cosmetics.Trail((BoardTrailType)i));
                Assert.IsFalse(string.IsNullOrEmpty(Cosmetics.Trails[i].Name));
                Assert.IsTrue(names.Add(Cosmetics.Trails[i].Name), Cosmetics.Trails[i].Name);
            }
        }

        [Test]
        public void TheFirstOfEach_IsFree()
        {
            // There is always something to wear, and "no trail" is always a choice
            Assert.AreEqual(0f, Cosmetics.Skin(Default).UnlockKm);
            Assert.AreEqual(0f, Cosmetics.Trail(None).UnlockKm);
            Assert.IsTrue(Cosmetics.IsUnlocked(Default, 0f));
            Assert.IsTrue(Cosmetics.IsUnlocked(None, 0f));
        }

        [Test]
        public void UnlockDistances_AreTheOnesTheGameAnnounces()
        {
            Assert.AreEqual(5f, Cosmetics.Skin(Yeti).UnlockKm);
            Assert.AreEqual(5f, Cosmetics.Skin(Abominable).UnlockKm);
            Assert.AreEqual(30f, Cosmetics.Skin(Golden).UnlockKm);
            Assert.AreEqual(15f, Cosmetics.Trail(Fire).UnlockKm);
            Assert.AreEqual(20f, Cosmetics.Trail(Rainbow).UnlockKm);
            Assert.AreEqual(25f, Cosmetics.Trail(Lightning).UnlockKm);

            // Every one of them is a row of the unlock table the results screen reads from, and
            // that row names it
            var cosmetics = new List<CosmeticDefinition>();
            cosmetics.AddRange(Cosmetics.Skins);
            cosmetics.AddRange(Cosmetics.Trails);
            foreach (CosmeticDefinition cosmetic in cosmetics)
            {
                if (cosmetic.UnlockKm <= 0f) continue;

                string description = null;
                foreach (DistanceUnlock unlock in PlayerProgress.Unlocks)
                {
                    if (unlock.DistanceKm == cosmetic.UnlockKm) description = unlock.Description;
                }
                Assert.IsNotNull(description, cosmetic.Name + " unlocks at a distance the unlock table does not list");
                StringAssert.Contains(cosmetic.Name, description);
            }
        }

        [Test]
        public void Unlocks_HappenAtTheirDistance_NotBefore()
        {
            Assert.IsFalse(Cosmetics.IsUnlocked(Yeti, 4.99f));
            Assert.IsTrue(Cosmetics.IsUnlocked(Yeti, 5f));
            Assert.IsTrue(Cosmetics.IsUnlocked(Abominable, 5f));
            Assert.IsFalse(Cosmetics.IsUnlocked(Golden, 29.9f));
            Assert.IsTrue(Cosmetics.IsUnlocked(Golden, 30f));

            Assert.IsFalse(Cosmetics.IsUnlocked(Fire, 14.99f));
            Assert.IsTrue(Cosmetics.IsUnlocked(Fire, 15f));
            Assert.IsFalse(Cosmetics.IsUnlocked(Rainbow, 19f));
            Assert.IsTrue(Cosmetics.IsUnlocked(Rainbow, 20f));
            Assert.IsFalse(Cosmetics.IsUnlocked(Lightning, 24f));
            Assert.IsTrue(Cosmetics.IsUnlocked(Lightning, 25f));
        }

        [Test]
        public void Unlocks_FollowTheSavedBestDistance()
        {
            var progress = new PlayerProgress();
            Assert.IsFalse(Cosmetics.IsUnlocked(Yeti, progress.BestDistance));

            progress.RecordRun(new RunStats { Distance = 16.2f });
            Assert.IsTrue(Cosmetics.IsUnlocked(Yeti, progress.BestDistance));
            Assert.IsTrue(Cosmetics.IsUnlocked(Fire, progress.BestDistance));
            Assert.IsFalse(Cosmetics.IsUnlocked(Rainbow, progress.BestDistance));

            // A worse run afterwards takes nothing away
            progress.RecordRun(new RunStats { Distance = 2f });
            Assert.IsTrue(Cosmetics.IsUnlocked(Fire, progress.BestDistance));
        }

        [Test]
        public void ValuesThatAreNoCosmetic_AreNeverUnlocked()
        {
            Assert.IsFalse(Cosmetics.IsUnlocked((SasquatchSkinType)99, 100f));
            Assert.IsFalse(Cosmetics.IsUnlocked((SasquatchSkinType)(-1), 100f));
            Assert.IsFalse(Cosmetics.IsUnlocked((BoardTrailType)4, 100f));

            // ...and asking for their definition gives the default rather than throwing
            Assert.AreSame(Cosmetics.Skins[0], Cosmetics.Skin((SasquatchSkinType)99));
            Assert.AreSame(Cosmetics.Trails[0], Cosmetics.Trail((BoardTrailType)(-3)));
        }

        [Test]
        public void ADistanceThatIsNotANumber_UnlocksOnlyWhatIsFree()
        {
            Assert.IsTrue(Cosmetics.IsUnlocked(Default, float.NaN));
            Assert.IsFalse(Cosmetics.IsUnlocked(Yeti, float.NaN));
            Assert.AreEqual(Default, Cosmetics.Next(Default, 1, float.NaN));
        }

        [Test]
        public void Resolve_KeepsAnUnlockedChoice_AndFallsBackFromALockedOne()
        {
            Assert.AreEqual(Yeti, Cosmetics.Resolve(Yeti, 6f));
            Assert.AreEqual(Default, Cosmetics.Resolve(Yeti, 3f));
            Assert.AreEqual(Default, Cosmetics.Resolve(Golden, 29f));
            Assert.AreEqual(Golden, Cosmetics.Resolve(Golden, 31f));
            Assert.AreEqual(Default, Cosmetics.Resolve((SasquatchSkinType)7, 31f));

            Assert.AreEqual(Rainbow, Cosmetics.Resolve(Rainbow, 20f));
            Assert.AreEqual(None, Cosmetics.Resolve(Rainbow, 19.5f));
            Assert.AreEqual(None, Cosmetics.Resolve((BoardTrailType)(-1), 40f));
        }

        [Test]
        public void Next_WithNothingElseUnlocked_StaysPut()
        {
            Assert.AreEqual(Default, Cosmetics.Next(Default, 1, 0f));
            Assert.AreEqual(Default, Cosmetics.Next(Default, -1, 4.9f));
            Assert.AreEqual(None, Cosmetics.Next(None, 1, 14f));
            Assert.AreEqual(None, Cosmetics.Next(None, -1, 14f));
        }

        [Test]
        public void Next_StepsThroughTheUnlockedSkins_SkippingTheLockedOnes()
        {
            // 5 km: the two yetis, not the golden one
            Assert.AreEqual(Yeti, Cosmetics.Next(Default, 1, 5f));
            Assert.AreEqual(Abominable, Cosmetics.Next(Yeti, 1, 5f));
            Assert.AreEqual(Default, Cosmetics.Next(Abominable, 1, 5f));

            Assert.AreEqual(Abominable, Cosmetics.Next(Default, -1, 5f));
            Assert.AreEqual(Yeti, Cosmetics.Next(Abominable, -1, 5f));
            Assert.AreEqual(Default, Cosmetics.Next(Yeti, -1, 5f));

            // 30 km: all four, both ways round
            Assert.AreEqual(Golden, Cosmetics.Next(Abominable, 1, 30f));
            Assert.AreEqual(Default, Cosmetics.Next(Golden, 1, 30f));
            Assert.AreEqual(Golden, Cosmetics.Next(Default, -1, 30f));
        }

        [Test]
        public void Next_StepsThroughTheUnlockedTrails_SkippingTheLockedOnes()
        {
            // 20 km: fire and rainbow, not lightning
            Assert.AreEqual(Fire, Cosmetics.Next(None, 1, 20f));
            Assert.AreEqual(Rainbow, Cosmetics.Next(Fire, 1, 20f));
            Assert.AreEqual(None, Cosmetics.Next(Rainbow, 1, 20f));
            Assert.AreEqual(Rainbow, Cosmetics.Next(None, -1, 20f));

            // 15 km: fire or nothing
            Assert.AreEqual(Fire, Cosmetics.Next(None, 1, 15f));
            Assert.AreEqual(None, Cosmetics.Next(Fire, 1, 15f));
            Assert.AreEqual(Fire, Cosmetics.Next(None, -1, 15f));

            Assert.AreEqual(Lightning, Cosmetics.Next(Rainbow, 1, 25f));
            Assert.AreEqual(Lightning, Cosmetics.Next(None, -1, 25f));
        }

        [Test]
        public void Next_FromALockedOrBrokenChoice_StartsFromTheDefault()
        {
            // A saved Golden with a reset save: the row shows Original, and stepping moves on from it
            Assert.AreEqual(Yeti, Cosmetics.Next(Golden, 1, 6f));
            Assert.AreEqual(Abominable, Cosmetics.Next(Golden, -1, 6f));
            Assert.AreEqual(Fire, Cosmetics.Next((BoardTrailType)12, 1, 16f));
        }

        [Test]
        public void Next_WithNoDirection_ChangesNothing()
        {
            Assert.AreEqual(Yeti, Cosmetics.Next(Yeti, 0, 30f));
            Assert.AreEqual(Fire, Cosmetics.Next(Fire, 0, 30f));
        }

        [Test]
        public void Next_NeverLandsOnSomethingLocked_AndReachesEverythingUnlocked()
        {
            for (float best = 0f; best <= 32f; best += 0.5f)
            {
                // One step per unlocked item is one lap of them
                int unlockedSkins = Cosmetics.UnlockedCount(Cosmetics.Skins, best);
                var skins = new HashSet<SasquatchSkinType>();
                SasquatchSkinType skin = Default;
                for (int i = 0; i < unlockedSkins; i++)
                {
                    skin = Cosmetics.Next(skin, 1, best);
                    Assert.IsTrue(Cosmetics.IsUnlocked(skin, best), skin + " at " + best);
                    skins.Add(skin);
                }
                Assert.AreEqual(Default, skin, "a full lap comes back to the start at " + best);
                Assert.AreEqual(unlockedSkins, skins.Count, "skins reached at " + best);

                int unlockedTrails = Cosmetics.UnlockedCount(Cosmetics.Trails, best);
                var trails = new HashSet<BoardTrailType>();
                BoardTrailType trail = None;
                for (int i = 0; i < unlockedTrails; i++)
                {
                    trail = Cosmetics.Next(trail, -1, best);
                    Assert.IsTrue(Cosmetics.IsUnlocked(trail, best), trail + " at " + best);
                    trails.Add(trail);
                }
                Assert.AreEqual(None, trail, "a full lap backwards comes back to the start at " + best);
                Assert.AreEqual(unlockedTrails, trails.Count, "trails reached at " + best);
            }
        }

        [Test]
        public void Counts_AndTheNextUnlock_FollowTheBestDistance()
        {
            Assert.AreEqual(1, Cosmetics.UnlockedCount(Cosmetics.Skins, 0f));
            Assert.AreEqual(3, Cosmetics.UnlockedCount(Cosmetics.Skins, 5f));
            Assert.AreEqual(3, Cosmetics.UnlockedCount(Cosmetics.Skins, 29f));
            Assert.AreEqual(4, Cosmetics.UnlockedCount(Cosmetics.Skins, 30f));

            Assert.AreEqual(1, Cosmetics.UnlockedCount(Cosmetics.Trails, 14f));
            Assert.AreEqual(2, Cosmetics.UnlockedCount(Cosmetics.Trails, 15f));
            Assert.AreEqual(4, Cosmetics.UnlockedCount(Cosmetics.Trails, 25f));

            Assert.AreEqual(5f, Cosmetics.NextUnlockKm(Cosmetics.Skins, 0f));
            Assert.AreEqual(30f, Cosmetics.NextUnlockKm(Cosmetics.Skins, 5f));
            Assert.AreEqual(0f, Cosmetics.NextUnlockKm(Cosmetics.Skins, 30f));

            Assert.AreEqual(15f, Cosmetics.NextUnlockKm(Cosmetics.Trails, 3f));
            Assert.AreEqual(20f, Cosmetics.NextUnlockKm(Cosmetics.Trails, 15f));
            Assert.AreEqual(25f, Cosmetics.NextUnlockKm(Cosmetics.Trails, 22f));
            Assert.AreEqual(0f, Cosmetics.NextUnlockKm(Cosmetics.Trails, 25f));
        }

        [Test]
        public void Skins_LookDifferentFromEachOther()
        {
            for (int i = 0; i < Cosmetics.Skins.Length; i++)
            {
                SkinDefinition a = Cosmetics.Skins[i];
                AssertIsAColour(a.Fur, a.Name + " fur");
                AssertIsAColour(a.Eyes, a.Name + " eyes");
                Assert.Greater(a.EyeGlow, 0f, a.Name);
                Assert.GreaterOrEqual(a.FurGlow, 0f, a.Name);

                for (int j = i + 1; j < Cosmetics.Skins.Length; j++)
                {
                    SkinDefinition b = Cosmetics.Skins[j];
                    Assert.Greater(Difference(a.Fur, b.Fur), 0.25f, a.Name + " and " + b.Name + " fur look alike");
                }
            }

            // White fur, blue-grey fur, gold fur
            CosmeticColor yeti = Cosmetics.Skin(Yeti).Fur;
            Assert.Greater(System.Math.Min(yeti.R, System.Math.Min(yeti.G, yeti.B)), 0.85f);

            CosmeticColor abominable = Cosmetics.Skin(Abominable).Fur;
            Assert.Greater(abominable.B, abominable.R);

            CosmeticColor golden = Cosmetics.Skin(Golden).Fur;
            Assert.Greater(golden.R, golden.G);
            Assert.Greater(golden.G, golden.B + 0.3f);
        }

        [Test]
        public void Trails_HaveARibbonToDraw()
        {
            for (int i = 1; i < Cosmetics.Trails.Length; i++)
            {
                TrailDefinition trail = Cosmetics.Trails[i];
                AssertIsAColour(trail.Color, trail.Name);
                Assert.Greater(trail.Width, 0.05f, trail.Name);
                Assert.Less(trail.Width, 1f, trail.Name);
                Assert.Greater(trail.Seconds, 0.2f, trail.Name);
                Assert.Less(trail.Seconds, 3f, trail.Name);
                Assert.Greater(trail.Glow, 0f, trail.Name);
            }

            // Fire is orange
            CosmeticColor fire = Cosmetics.Trail(Fire).Color;
            Assert.Greater(fire.R, 0.9f);
            Assert.Greater(fire.G, fire.B + 0.2f);
            Assert.Less(fire.G, 0.6f);

            // Lightning is pale blue-white, and thinner and brighter than the others
            TrailDefinition lightning = Cosmetics.Trail(Lightning);
            Assert.Greater(lightning.Color.B, 0.95f);
            Assert.Greater(lightning.Color.R, 0.7f);
            Assert.Less(lightning.Width, Cosmetics.Trail(Fire).Width * 0.5f);
            Assert.Greater(lightning.Glow, Cosmetics.Trail(Fire).Glow);

            // Only the rainbow runs through the hues
            Assert.IsTrue(Cosmetics.Trail(Rainbow).CyclesHue);
            Assert.IsFalse(Cosmetics.Trail(Fire).CyclesHue);
            Assert.IsFalse(lightning.CyclesHue);
        }

        [Test]
        public void RiderSkinsAndToyColours_AreInEnumOrderWithDistinctNames()
        {
            Assert.AreEqual(System.Enum.GetValues(typeof(RiderSkinType)).Length, Cosmetics.RiderSkins.Length);
            Assert.AreEqual(System.Enum.GetValues(typeof(ToyColor)).Length, Cosmetics.ToyColors.Length);

            var names = new HashSet<string>();
            for (int i = 0; i < Cosmetics.RiderSkins.Length; i++)
            {
                RiderSkinDefinition skin = Cosmetics.RiderSkins[i];
                Assert.AreEqual((RiderSkinType)i, skin.Type);
                Assert.AreSame(skin, Cosmetics.RiderSkin((RiderSkinType)i));
                Assert.IsFalse(string.IsNullOrEmpty(skin.Name));
                Assert.IsFalse(string.IsNullOrEmpty(skin.Blurb), skin.Name);
                Assert.LessOrEqual(skin.Name.Length, 12, skin.Name + " must fit the settings row");
                Assert.IsTrue(names.Add(skin.Name), skin.Name);
            }

            names.Clear();
            for (int i = 0; i < Cosmetics.ToyColors.Length; i++)
            {
                ToyColorDefinition toy = Cosmetics.ToyColors[i];
                Assert.AreEqual((ToyColor)i, toy.Type);
                Assert.AreSame(toy, Cosmetics.Toy((ToyColor)i));
                Assert.IsFalse(string.IsNullOrEmpty(toy.Name));
                Assert.IsTrue(names.Add(toy.Name), toy.Name);
                AssertIsAColour(toy.Plastic, toy.Name);
                AssertIsAColour(toy.Shade, toy.Name);
            }
        }

        [Test]
        public void EveryRiderSkinAndToyColour_IsFreeFromTheStart()
        {
            foreach (RiderSkinDefinition skin in Cosmetics.RiderSkins)
            {
                Assert.AreEqual(0f, skin.UnlockKm, skin.Name);
                Assert.AreEqual(skin.Type, Cosmetics.Resolve(skin.Type, 0f), skin.Name);
            }

            foreach (ToyColorDefinition toy in Cosmetics.ToyColors)
            {
                Assert.AreEqual(0f, toy.UnlockKm, toy.Name);
                Assert.AreEqual(toy.Type, Cosmetics.Resolve(toy.Type), toy.Name);
            }
        }

        [Test]
        public void OnlyTheToySoldier_ShootsPellets_InItsToyColour()
        {
            foreach (RiderSkinDefinition skin in Cosmetics.RiderSkins)
            {
                bool soldier = skin.Type == RiderSkinType.ToySoldier;
                Assert.AreEqual(soldier, skin.ShootsPellets, skin.Name);
                Assert.AreEqual(soldier, skin.UsesToyColor, skin.Name);
            }
        }

        [Test]
        public void ARiderChoiceThatIsNoSkinOrColour_FallsBackToTheFirst()
        {
            Assert.AreEqual(RiderSkinType.Classic, Cosmetics.Resolve((RiderSkinType)99, 1000f));
            Assert.AreEqual(RiderSkinType.Classic, Cosmetics.Resolve((RiderSkinType)(-1), 1000f));
            Assert.AreEqual(ToyColor.Green, Cosmetics.Resolve((ToyColor)99));
            Assert.AreEqual(ToyColor.Green, Cosmetics.Resolve((ToyColor)(-1)));
            Assert.AreSame(Cosmetics.RiderSkins[0], Cosmetics.RiderSkin((RiderSkinType)99));
            Assert.AreSame(Cosmetics.ToyColors[0], Cosmetics.Toy((ToyColor)99));
        }

        [Test]
        public void NextRiderSkinAndToyColour_VisitEveryOne_AndWrapRound()
        {
            var skins = new HashSet<RiderSkinType>();
            RiderSkinType skin = RiderSkinType.Classic;
            for (int i = 0; i < Cosmetics.RiderSkins.Length; i++)
            {
                Assert.IsTrue(skins.Add(skin), skin.ToString());
                skin = Cosmetics.Next(skin, 1, 0f);
            }
            Assert.AreEqual(RiderSkinType.Classic, skin, "forward wraps round to the first");
            Assert.AreEqual(Cosmetics.RiderSkins[Cosmetics.RiderSkins.Length - 1].Type,
                Cosmetics.Next(RiderSkinType.Classic, -1, 0f), "back from the first is the last");

            var colours = new HashSet<ToyColor>();
            ToyColor colour = ToyColor.Green;
            for (int i = 0; i < Cosmetics.ToyColors.Length; i++)
            {
                Assert.IsTrue(colours.Add(colour), colour.ToString());
                colour = Cosmetics.Next(colour, 1);
            }
            Assert.AreEqual(ToyColor.Green, colour, "forward wraps round to the first");
            Assert.AreEqual(Cosmetics.ToyColors[Cosmetics.ToyColors.Length - 1].Type,
                Cosmetics.Next(ToyColor.Green, -1), "back from the first is the last");
        }

        [Test]
        public void ToyColours_LookDifferent_AndEachShadeIsDarker()
        {
            ToyColorDefinition[] toys = Cosmetics.ToyColors;
            for (int i = 0; i < toys.Length; i++)
            {
                Assert.Less(Luma(toys[i].Shade), Luma(toys[i].Plastic), toys[i].Name);
                for (int j = i + 1; j < toys.Length; j++)
                {
                    Assert.Greater(Difference(toys[i].Plastic, toys[j].Plastic), 0.25f, toys[i].Name + " / " + toys[j].Name);
                }
            }

            // Green is green, tan is warm, blue is blue
            CosmeticColor green = Cosmetics.Toy(ToyColor.Green).Plastic;
            Assert.Greater(green.G, green.R);
            Assert.Greater(green.G, green.B);
            CosmeticColor tan = Cosmetics.Toy(ToyColor.Tan).Plastic;
            Assert.Greater(tan.R, tan.B + 0.2f);
            CosmeticColor blue = Cosmetics.Toy(ToyColor.Blue).Plastic;
            Assert.Greater(blue.B, blue.R + 0.2f);
        }

        [Test]
        public void Colours_ComeFromHex()
        {
            CosmeticColor colour = CosmeticColor.FromHex(0xFF8000);
            Assert.AreEqual(1f, colour.R, 0.0001f);
            Assert.AreEqual(128f / 255f, colour.G, 0.0001f);
            Assert.AreEqual(0f, colour.B, 0.0001f);
        }

        private static void AssertIsAColour(CosmeticColor colour, string what)
        {
            Assert.IsTrue(colour.R >= 0f && colour.R <= 1f, what);
            Assert.IsTrue(colour.G >= 0f && colour.G <= 1f, what);
            Assert.IsTrue(colour.B >= 0f && colour.B <= 1f, what);
        }

        private static float Difference(CosmeticColor a, CosmeticColor b)
        {
            return System.Math.Abs(a.R - b.R) + System.Math.Abs(a.G - b.G) + System.Math.Abs(a.B - b.B);
        }

        private static float Luma(CosmeticColor c)
        {
            return 0.2126f * c.R + 0.7152f * c.G + 0.0722f * c.B;
        }
    }
}
