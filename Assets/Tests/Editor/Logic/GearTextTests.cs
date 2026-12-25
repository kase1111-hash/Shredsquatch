using System;
using System.Collections.Generic;
using NUnit.Framework;
using Shredsquatch.Art;
using Shredsquatch.Core;
using Shredsquatch.UI;
using Shredsquatch.UI.Layout;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// The words of the gear pages fit where they go, in every version of the pages, and say of the
    /// outfits what the models do.
    /// </summary>
    [TestFixture]
    public class GearTextTests
    {
        private const float LabelPadding = 24f;

        private static readonly float[][] Screens =
        {
            new[] { 844f, 390f }, new[] { 640f, 360f }, new[] { 932f, 358f }, new[] { 390f, 844f }, new[] { 360f, 640f }, new[] { 430f, 932f },
            new[] { 1920f, 1080f }, new[] { 1024f, 768f }, new[] { 2560f, 1080f }, new[] { 768f, 1024f }
        };

        private static float Bold(string text, int size) => text.Length * size * 0.62f;

        private delegate void Check(UiScreen screen, Dictionary<string, UiRect> rects, string at);

        private static void Everywhere(Func<UiFormat, bool, UiScreen> build, Check check)
        {
            foreach (float[] size in Screens)
            foreach (bool phone in new[] { false, true })
            {
                UiLayoutSolver.CanvasSize(size[0], size[1], out float w, out float h, out _);
                UiScreen screen = build(UiFormats.For(size[0], size[1]), phone);
                check(screen, UiLayoutSolver.Solve(screen, w, h), screen.Name + (phone ? " (phone)" : "") + " at " + size[0] + "x" + size[1]);
            }
        }

        private static readonly Func<UiFormat, bool, UiScreen>[] Pages =
        {
            MenuLayout.BuildGear, MenuLayout.BuildHat, MenuLayout.BuildTint, MenuLayout.BuildPicture, (f, p) => MenuLayout.BuildPicture(f, p, false),
            MenuLayout.BuildClothes, MenuLayout.BuildRide, MenuLayout.BuildHair, MenuLayout.BuildGoggle, MenuLayout.BuildGlove, MenuLayout.BuildBoots
        };

        private static List<string> AllHints()
        {
            var all = new List<string>(GearText.Hints);
            foreach (BoardDesign d in Gear.Tops) all.Add(d.Blurb);
            foreach (BoardDesign d in Gear.Bases) all.Add(d.Blurb);
            foreach (HatDefinition d in Gear.Hats) all.Add(d.Blurb);
            foreach (JacketDefinition d in Gear.Jackets) all.Add(d.Blurb);
            foreach (PantsDefinition d in Gear.Pants) all.Add(d.Blurb);
            foreach (GoggleDefinition d in Gear.Goggles) all.Add(d.Blurb);
            foreach (GloveDefinition d in Gear.Gloves) all.Add(d.Blurb);
            foreach (HairDefinition d in Gear.Hairs) all.Add(d.Blurb);
            foreach (GearSlot slot in (GearSlot[])Enum.GetValues(typeof(GearSlot)))
            {
                all.Add(GearText.ColourHint(slot, true));
                all.Add(GearText.ColourHint(slot, false));
            }
            all.Add(GearText.TopHint(BoardTop.Picture));
            all.Add(GearText.BaseHint(BoardBase.Picture));
            all.Add(GearText.ColourLine(0x105A20));
            return all;
        }

        [Test]
        public void EveryLine_FitsUnderTheRowsOfEveryPage()
        {
            string[] hints =
            {
                MenuLayout.GearHint, MenuLayout.HatHint, MenuLayout.TintHint, MenuLayout.PicHint, MenuLayout.PicHint, MenuLayout.ClothesHint, MenuLayout.RideHint,
                MenuLayout.HairHint, MenuLayout.GoggleHint, MenuLayout.GloveHint, MenuLayout.BootsHint
            };
            for (int page = 0; page < Pages.Length; page++)
            {
                string id = hints[page];
                Everywhere(Pages[page], (screen, rects, at) =>
                {
                    UiNode node = screen.Find(id);
                    int lines = node.Wrap ? 2 : 1;
                    // Words do not fill a wrapped line to its end
                    float room = rects[id].W * (node.Wrap ? lines * 0.94f : 1f);
                    foreach (string hint in AllHints())
                    {
                        Assert.That(hint.Length, Is.InRange(3, GearText.MaxHint), hint);
                        Assert.LessOrEqual(hint.Length * node.FontSize * 0.5f, room, at + ": " + hint);
                    }
                });
            }
        }

        private static void Apart(UiScreen screen, Dictionary<string, UiRect> rects, string row, string value, string label, float chip, string at)
        {
            UiNode name = screen.Find(row), text = screen.Find(row + MenuLayout.ValueSuffix);
            UiRect box = rects[row], valueBox = rects[row + MenuLayout.ValueSuffix];
            float nameEnd = box.X + LabelPadding + Bold(label ?? name.Text, name.FontSize);
            float valueStart = valueBox.X + valueBox.W - Bold(value, text.FontSize);
            Assert.Less(nameEnd + 6f, valueStart - chip, at + ": " + row + " " + value);
        }

        private static void ColoursApart(UiScreen s, Dictionary<string, UiRect> r, string at, params string[] rows)
        {
            foreach (string row in rows) Apart(s, r, row, "DARK BROWN", null, 0f, at);
        }

        [Test]
        public void NamesAndValues_KeepApart()
        {
            Everywhere(MenuLayout.BuildGear, (s, r, at) =>
            {
                foreach (BoardDesign d in Gear.Tops) Apart(s, r, MenuLayout.GearTop, SettingsText.Choice(d.Name, true), null, 0f, at);
                foreach (BoardDesign d in Gear.Bases) Apart(s, r, MenuLayout.GearBase, SettingsText.Choice(d.Name, true), null, 0f, at);
                Apart(s, r, MenuLayout.GearTop, SettingsText.Choice(GearText.YourPicture, true), null, 0f, at);
            });
            Everywhere(MenuLayout.BuildBoots, (s, r, at) => ColoursApart(s, r, at, MenuLayout.BootsMain, MenuLayout.BootsBindings, MenuLayout.BootsStraps));
            Everywhere(MenuLayout.BuildHair, (s, r, at) =>
            {
                foreach (HairDefinition d in Gear.Hairs) Apart(s, r, MenuLayout.HairStyle, SettingsText.Choice(d.Name, true), null, 0f, at);
                ColoursApart(s, r, at, MenuLayout.HairMain);
                foreach (uint tone in Gear.SkinTones) SkinFits(s, r, at, GearText.SkinTone(tone));
                SkinFits(s, r, at, GearText.YourOwn);
            });
            Everywhere(MenuLayout.BuildGoggle, (s, r, at) =>
            {
                foreach (GoggleDefinition d in Gear.Goggles) Apart(s, r, MenuLayout.GoggleStyle, SettingsText.Choice(d.Name, true), null, 0f, at);
                ColoursApart(s, r, at, MenuLayout.GoggleFrame, MenuLayout.GoggleLens);
            });
            Everywhere(MenuLayout.BuildGlove, (s, r, at) =>
            {
                foreach (GloveDefinition d in Gear.Gloves) Apart(s, r, MenuLayout.GloveStyle, SettingsText.Choice(d.Name, true), null, 0f, at);
                ColoursApart(s, r, at, MenuLayout.GloveMain, MenuLayout.GloveTrim);
            });
            Everywhere(MenuLayout.BuildHat, (s, r, at) =>
            {
                foreach (HatDefinition d in Gear.Hats) Apart(s, r, MenuLayout.HatStyle, SettingsText.Choice(d.Name, true), null, 0f, at);
                foreach (HatColorPair d in Gear.HatColors) Apart(s, r, MenuLayout.HatColours, SettingsText.Choice(d.Name, true), null, 0f, at);
                Apart(s, r, MenuLayout.HatColours, SettingsText.Choice(GearText.YourOwn, true), null, 0f, at);
                foreach (string row in new[] { MenuLayout.HatMain, MenuLayout.HatTrim }) Apart(s, r, row, "DARK BROWN", null, 0f, at);
            });
            Everywhere(MenuLayout.BuildClothes, (s, r, at) =>
            {
                foreach (JacketDefinition d in Gear.Jackets) Apart(s, r, MenuLayout.ClothesJacket, SettingsText.Choice(d.Name, true), null, 0f, at);
                foreach (PantsDefinition d in Gear.Pants) Apart(s, r, MenuLayout.ClothesPants, SettingsText.Choice(d.Name, true), null, 0f, at);
                foreach (string row in new[] { MenuLayout.ClothesJacketMain, MenuLayout.ClothesJacketTrim, MenuLayout.ClothesPantsMain, MenuLayout.ClothesPantsTrim })
                {
                    Apart(s, r, row, "DARK BROWN", null, 0f, at);
                }
            });
            Everywhere(MenuLayout.BuildRide, (s, r, at) =>
            {
                foreach (RideKind ride in (RideKind[])Enum.GetValues(typeof(RideKind)))
                {
                    Apart(s, r, MenuLayout.RideWhat, SettingsText.Choice(BikeShopText.Name(ride), true), null, 0f, at);
                }
                foreach (string row in new[] { MenuLayout.RideFrame, MenuLayout.RideSkis, MenuLayout.RideSeat }) Apart(s, r, row, "DARK BROWN", null, 0f, at);
            });
            Everywhere(MenuLayout.BuildTint, (s, r, at) =>
            {
                Apart(s, r, MenuLayout.TintHue, "359", null, 0f, at);
                Apart(s, r, MenuLayout.TintStrength, "100%", null, 0f, at);
                Apart(s, r, MenuLayout.TintBright, "100%", null, 0f, at);
            });
            Everywhere(MenuLayout.BuildPicture, (s, r, at) =>
            {
                Apart(s, r, MenuLayout.PicZoom, "6.0x", null, 0f, at);
                Apart(s, r, MenuLayout.PicAcross, "100%", null, 0f, at);
                Apart(s, r, MenuLayout.PicAlong, "100%", null, 0f, at);
                // Only a desktop has a folder, and it has the standard page
                if (at.Contains("phone")) return;
                Apart(s, r, MenuLayout.PicPick, SettingsText.Choice(new string('W', GearText.MaxFileName), true), null, 0f, at);
            });
        }

        // Its arrows are the longest a chip's row has beside it: they have to stay in the box a tap is measured by
        private static void SkinFits(UiScreen s, Dictionary<string, UiRect> r, string at, string tone)
        {
            string shown = SettingsText.Choice(tone, true), value = MenuLayout.HairSkin + MenuLayout.ValueSuffix;
            Apart(s, r, MenuLayout.HairSkin, shown, null, 0f, at);
            if (tone != GearText.YourOwn) Assert.LessOrEqual(Bold(shown, s.Find(value).FontSize), r[value].W, at + ": " + shown);
        }

        [Test]
        public void ASkinTone_IsItsNumber()
        {
            Assert.AreEqual("1 OF 8", GearText.SkinTone(Gear.SkinTones[0]));
            Assert.AreEqual("8 OF 8", GearText.SkinTone(Gear.SkinTones[7]));
            Assert.AreEqual(GearText.YourOwn, GearText.SkinTone(0x00FF00));
        }

        [Test]
        public void TheButtonsWords_FitTheirRows()
        {
            var words = new Dictionary<string, string[]>
            {
                { MenuLayout.GearReset, new[] { GearText.Sure, TouchText.ConfirmReset } },
                { MenuLayout.PicPick, new[] { GearText.Choose, GearText.ChooseAgain } }
            };
            Everywhere((f, p) => MenuLayout.BuildGear(f, p), (s, r, at) =>
            {
                FitRow(s, r, MenuLayout.GearReset, words[MenuLayout.GearReset], at);
                foreach (string id in new[] { MenuLayout.GearTopPicture, MenuLayout.GearBasePicture, MenuLayout.GearHat, MenuLayout.GearHair, MenuLayout.GearGoggles,
                    MenuLayout.GearGloves, MenuLayout.GearClothes, MenuLayout.GearBoots })
                {
                    FitRow(s, r, id, new[] { s.Find(id).Text }, at);
                }
            });
            Everywhere((f, p) => MenuLayout.BuildPicture(f, p, false), (s, r, at) => FitRow(s, r, MenuLayout.PicPick, words[MenuLayout.PicPick], at));
        }

        private static void FitRow(UiScreen s, Dictionary<string, UiRect> r, string id, string[] words, string at)
        {
            foreach (string word in words) Assert.LessOrEqual(Bold(word, s.Find(id).FontSize), r[id].W - 2f * LabelPadding, at + ": " + word);
        }

        [Test]
        public void TheTitlesAndCaptions_Fit()
        {
            Everywhere(MenuLayout.BuildTint, (s, r, at) =>
            {
                foreach (GearSlot slot in (GearSlot[])Enum.GetValues(typeof(GearSlot)))
                {
                    Assert.LessOrEqual(Bold(GearText.ColourTitle(slot), s.Find(MenuLayout.TintTitle).FontSize), r[MenuLayout.TintTitle].W, at);
                }
            });
            Everywhere(MenuLayout.BuildGear, (s, r, at) => CaptionsFit(s, r, MenuLayout.GearCaption, at));
            Everywhere(MenuLayout.BuildHat, (s, r, at) => CaptionsFit(s, r, MenuLayout.HatCaption, at));
            Everywhere(MenuLayout.BuildBoots, (s, r, at) => CaptionsFit(s, r, MenuLayout.BootsCaption, at));
            foreach (RiderSkinDefinition rider in Cosmetics.RiderSkins)
            {
                string hair = GearText.ExtrasCaption(rider, GearText.TheHair, GearText.Hair(HairStyle.OutfitsOwn));
                string skin = GearText.ExtrasCaption(rider, GearText.TheSkin, GearText.SkinTone(Gear.SkinTones[0]));
                string goggles = GearText.ExtrasCaption(rider, GearText.TheGoggles, GearText.Goggles(GoggleStyle.OutfitsOwn));
                string gloves = GearText.ExtrasCaption(rider, GearText.TheGloves, GearText.Gloves(GloveStyle.OutfitsOwn));
                Everywhere(MenuLayout.BuildHair, (s, r, at) => CaptionFits(s, r, MenuLayout.HairCaption, hair, at));
                Everywhere(MenuLayout.BuildHair, (s, r, at) => CaptionFits(s, r, MenuLayout.HairCaption, skin, at));
                Everywhere(MenuLayout.BuildGoggle, (s, r, at) => CaptionFits(s, r, MenuLayout.GoggleCaption, goggles, at));
                Everywhere(MenuLayout.BuildGlove, (s, r, at) => CaptionFits(s, r, MenuLayout.GloveCaption, gloves, at));
                Everywhere(MenuLayout.BuildGear, (s, r, at) =>
                {
                    foreach (string caption in new[] { hair, goggles, gloves }) CaptionFits(s, r, MenuLayout.GearCaption, caption, at);
                });
            }
            foreach (bool owned in new[] { false, true })
            foreach (bool bike in new[] { false, true })
            {
                Everywhere(MenuLayout.BuildRide, (s, r, at) => CaptionFits(s, r, MenuLayout.RideCaption, BikeShopText.Caption(bike, owned), at));
                Everywhere(MenuLayout.BuildShop, (s, r, at) => CaptionFits(s, r, MenuLayout.ShopCaption, BikeShopText.Caption(bike, true), at));
            }
            foreach (string page in new[] { MenuLayout.ClothesCaption, MenuLayout.GearCaption })
            {
                Everywhere(page == MenuLayout.GearCaption ? (Func<UiFormat, bool, UiScreen>)MenuLayout.BuildGear : MenuLayout.BuildClothes, (s, r, at) =>
                {
                    foreach (RiderSkinDefinition rider in Cosmetics.RiderSkins)
                    foreach (JacketDefinition jacket in Gear.Jackets)
                    foreach (PantsDefinition pants in Gear.Pants)
                    {
                        CaptionFits(s, r, page, GearText.ClothesCaption(rider, GearText.Clothes(jacket.Type, pants.Type)), at);
                    }
                });
            }
        }

        private static void CaptionFits(UiScreen s, Dictionary<string, UiRect> r, string id, string caption, string at)
        {
            int size = s.Find(id).FontSize;
            string[] lines = caption.Split('\n');
            Assert.LessOrEqual(lines.Length * size * 1.15f, r[id].H + 1f, at);
            foreach (string line in lines) Assert.LessOrEqual(Bold(line, size), r[id].W, at + ": " + line);
        }

        private static void CaptionsFit(UiScreen s, Dictionary<string, UiRect> r, string id, string at)
        {
            foreach (RiderSkinDefinition rider in Cosmetics.RiderSkins)
            foreach (bool hat in new[] { false, true })
            {
                CaptionFits(s, r, id, GearText.Caption(rider, hat, rider.Name.ToUpperInvariant()), at);
            }
        }

        [Test]
        public void TheRidersBoxes_HaveHisPicturesShape()
        {
            string[] boxes =
            {
                MenuLayout.GearPreview, MenuLayout.HatPreview, MenuLayout.TintPreview, MenuLayout.PicPreview, MenuLayout.PicPreview, MenuLayout.ClothesPreview, MenuLayout.RidePreview,
                MenuLayout.HairPreview, MenuLayout.GogglePreview, MenuLayout.GlovePreview, MenuLayout.BootsPreview
            };
            for (int page = 0; page < Pages.Length; page++)
            {
                string id = boxes[page];
                Everywhere(Pages[page], (s, r, at) =>
                {
                    float height = Math.Min(r[id].H, r[id].W / 0.75f);
                    Assert.GreaterOrEqual(height, 250f, at + ": big enough to see a board");
                });
            }
        }

        [Test]
        public void WhereThereIsNoFolder_ItsRowIsGoneAndItsPlaceTaken()
        {
            Everywhere((f, p) => MenuLayout.BuildPicture(f, p, false), (s, r, at) =>
            {
                Assert.IsTrue(s.Find(MenuLayout.PicFolder).Hidden, at);
                UiRect pick = r[MenuLayout.PicPick], folder = r[MenuLayout.PicFolder];
                Assert.LessOrEqual(pick.X, folder.X + 1f, at);
                Assert.LessOrEqual(pick.Y, folder.Y + 1f, at);
                Assert.GreaterOrEqual(pick.X + pick.W, folder.X + folder.W - 1f, at);
                Assert.GreaterOrEqual(pick.Y + pick.H, folder.Y + folder.H - 1f, at);
                foreach (string id in MenuLayout.PictureItems)
                {
                    if (id == MenuLayout.PicFolder || id == MenuLayout.PicPick) continue;
                    UiRect row = r[id];
                    bool apart = row.X + row.W <= pick.X || pick.X + pick.W <= row.X || row.Y + row.H <= pick.Y + 0.5f || pick.Y + pick.H <= row.Y + 0.5f;
                    Assert.IsTrue(apart, at + ": " + id);
                }
            });
        }

        [Test]
        public void WhatIsSaidOfTheOutfits_IsWhatTheModelsDo()
        {
            foreach (RiderSkinDefinition rider in Cosmetics.RiderSkins)
            {
                var grey = new ArtColor(0.5f, 0.5f, 0.5f);
                RiderOutfitArt outfit = RiderGearArt.Outfit((RiderLook)Enum.Parse(typeof(RiderLook), rider.Type.ToString()), grey, grey);
                Assert.AreEqual(outfit.TakesHat, GearText.TakesHat(rider.Type), rider.Name);
                Assert.AreEqual(outfit.OwnHat != HatStyle.OutfitsOwn, GearText.HatTakesColours(rider.Type, HatStyle.OutfitsOwn), rider.Name);
                Assert.IsTrue(GearText.HatTakesColours(rider.Type, HatStyle.Slouch), rider.Name);
                Assert.AreEqual(!outfit.CoveredBoard, GearText.ShowsGear(rider.Type), rider.Name);
                Assert.AreEqual(outfit.TakesHat, GearText.Caption(rider, true, "X") == "X", rider.Name);
                Assert.AreEqual(outfit.TakesExtras, GearText.TakesExtras(rider.Type), rider.Name);
                Assert.AreEqual(outfit.TakesSkin, GearText.TakesSkin(rider.Type), rider.Name);
                Assert.AreEqual(outfit.TakesSkin, GearText.SkinWaitHint.Contains(rider.Name.ToUpperInvariant()), rider.Name + " in the line that names them");
                Assert.AreEqual(outfit.TakesExtras, GearText.ExtrasCaption(rider, GearText.TheGloves, "X") == "X", rider.Name);
            }
        }

        // There is a design that no text may lead to: the line about the first one is its own, like any other's
        [Test]
        public void NothingSaidOnThesePages_NamesTheBoardThatIsNotInTheList()
        {
            string hidden = Gear.Tops[0].Name;
            foreach (string line in GearText.Hints) StringAssert.DoesNotContain(hidden, line.ToUpperInvariant());
            foreach (string line in TouchText.Footers) StringAssert.DoesNotContain(hidden, line.ToUpperInvariant());
            Assert.AreEqual(Gear.Tops[1].Blurb, GearText.TopHint(Gear.DefaultTop));
            Assert.AreEqual(Gear.Bases[1].Blurb, GearText.BaseHint(Gear.DefaultBase));
        }

        [Test]
        public void EverySlot_HasATitleAndALineOfItsOwn()
        {
            var titles = new HashSet<string>();
            var lines = new HashSet<string>();
            foreach (GearSlot slot in (GearSlot[])Enum.GetValues(typeof(GearSlot)))
            {
                Assert.IsTrue(titles.Add(GearText.ColourTitle(slot)), slot.ToString());
                Assert.IsTrue(lines.Add(GearText.ColourHint(slot, true)), slot.ToString());
            }
        }

        [Test]
        public void TheSmallWords()
        {
            Assert.AreEqual("2.5x", GearText.Zoom(2.54f));
            Assert.AreEqual("1.0x", GearText.Zoom(1f));
            Assert.AreEqual("0", GearText.Hue(359.9f));
            Assert.AreEqual("HOLIDAY", GearText.FileName("holiday"));
            Assert.LessOrEqual(GearText.FileName("a very long name indeed").Length, GearText.MaxFileName);
            Assert.AreEqual(string.Empty, GearText.FileName(null));
            foreach (PictureState state in (PictureState[])Enum.GetValues(typeof(PictureState)))
            {
                if (GearText.IsTrouble(state)) Assert.IsNotNull(GearText.State(state), state.ToString());
            }
            Assert.AreEqual(GearText.YourOwn, GearText.HatColours(0x123456, 0x654321));
            Assert.AreEqual(GearText.Original, GearText.Colour(false, 0xFF0000));
        }

        [Test]
        public void ThePagesNumbers_AreTheStatesNumbers()
        {
            // The browser's side (PicturePicker.jslib) has them written out
            Assert.AreEqual(0, (int)PictureState.Idle);
            Assert.AreEqual(1, (int)PictureState.Choosing);
            Assert.AreEqual(2, (int)PictureState.Reading);
            Assert.AreEqual(3, (int)PictureState.Ready);
            Assert.AreEqual(4, (int)PictureState.NotAPicture);
            Assert.AreEqual(5, (int)PictureState.TooBig);
            Assert.AreEqual(6, (int)PictureState.Failed);
            Assert.AreEqual(7, (int)PictureState.CannotOpen);
        }
    }
}
