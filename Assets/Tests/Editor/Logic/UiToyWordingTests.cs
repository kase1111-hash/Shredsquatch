using System;
using NUnit.Framework;
using Shredsquatch.Core;
using Shredsquatch.Tricks;
using Shredsquatch.UI;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// The words of the toy-box update: the throwing hints, what the results screen calls the end
    /// of a run, and the settings page's rider and colour rows.
    /// </summary>
    [TestFixture]
    public class UiToyWordingTests
    {
        // The HUD's prompt panel holds two lines of its 28 px text
        private const int PromptLineLength = 60;

        [Test]
        public void ThrowHint_TeachesOnlyWhatTheRiderHasNotFound()
        {
            Assert.IsNull(ToyHints.ThrowHint(true, true, true, true), "nothing left to teach");

            string both = ToyHints.ThrowHint(false, false, false, false);
            Assert.AreEqual(ToyHints.ThrowAndAim + "\n" + ToyHints.CrosshairAndView, both);

            Assert.AreEqual(ToyHints.ThrowAndAim, ToyHints.ThrowHint(true, false, true, true), "aim not found yet");
            Assert.AreEqual(ToyHints.ThrowAndAim, ToyHints.ThrowHint(false, true, true, true), "throw not found yet");
            Assert.AreEqual(ToyHints.CrosshairAndView, ToyHints.ThrowHint(true, true, false, true));
            Assert.AreEqual(ToyHints.CrosshairAndView, ToyHints.ThrowHint(true, true, true, false));
        }

        [Test]
        public void Hints_FitThePromptPanel()
        {
            foreach (string line in new[] { ToyHints.ThrowAndAim, ToyHints.CrosshairAndView, ToyHints.Stun, ToyHints.Smooth })
            {
                Assert.LessOrEqual(line.Length, PromptLineLength, line);
                Assert.IsFalse(line.Contains("\n"), line);
            }

            string longest = ToyHints.ThrowHint(false, false, false, false);
            Assert.LessOrEqual(longest.Split('\n').Length, 2);

            // The keys match the controls: throw, aim, crosshair and view, on keyboard and pad
            foreach (string key in new[] { "F", "left click", "RT", "right click", "(Y)" })
            {
                StringAssert.Contains(key, ToyHints.ThrowAndAim);
            }
            StringAssert.Contains("tap short, hold far", ToyHints.ThrowAndAim, "how hard it goes is how long it is held");
            StringAssert.Contains("hold a throw", ToyHints.Stun, "a tap falls short of the Sasquatch");
            foreach (string key in new[] { "C", "R3", "V", "SELECT" })
            {
                StringAssert.Contains(key, ToyHints.CrosshairAndView);
            }
        }

        [Test]
        public void Hints_AreRememberedUnderTheirOwnKeys()
        {
            Assert.AreNotEqual(ToyHints.ThrowSeenKey, ToyHints.StunSeenKey);
            Assert.Greater(ToyHints.ThrowHintKm, 0f);
            Assert.Less(ToyHints.ThrowHintKm, 0.5f, "early in the first run that gets going");
            Assert.Greater(ToyHints.StunHintDelay, 0f);
        }

        [Test]
        public void RunEnd_NamesHowTheRunEnded()
        {
            Assert.AreEqual("SQUATCHED!", RunEndText.Title(RunEndReason.Caught));
            Assert.AreEqual("SQUASHED!", RunEndText.Title(RunEndReason.Crevasse));
            Assert.AreEqual("RUN OVER", RunEndText.Title(RunEndReason.Quit));

            foreach (RunEndReason reason in Enum.GetValues(typeof(RunEndReason)))
            {
                string line = RunEndText.Subtitle(reason, "4.20 km");
                StringAssert.Contains("4.20 km", line, reason.ToString());
                Assert.IsFalse(string.IsNullOrEmpty(RunEndText.Title(reason)), reason.ToString());
            }
            StringAssert.Contains("crevasse", RunEndText.Subtitle(RunEndReason.Crevasse, "1.00 km"));
            StringAssert.Contains("dark", RunEndText.Subtitle(RunEndReason.Crevasse, "1.00 km"));

            // A crevasse ends cold; the others in plain white
            Assert.AreNotEqual(RunEndText.TitleColor(RunEndReason.Caught), RunEndText.TitleColor(RunEndReason.Crevasse));
        }

        [Test]
        public void Settings_ChoiceRowsShowArrowsOnlyWhenThereIsAChoice()
        {
            Assert.AreEqual("<  TOY SOLDIER  >", SettingsText.Choice("Toy Soldier", true));
            Assert.AreEqual("CLASSIC", SettingsText.Choice("Classic", false));
            Assert.AreEqual(string.Empty, SettingsText.Choice(null, false));
        }

        [Test]
        public void Settings_ColourRowNamesTheOutfitsThatHaveOne()
        {
            // Taken from the outfits table, so a second plastic outfit would be named too
            string coloured = SettingsText.ColouredRiders();
            int count = 0;
            foreach (RiderSkinDefinition rider in Cosmetics.RiderSkins)
            {
                if (rider.UsesToyColor)
                {
                    count++;
                    StringAssert.Contains(rider.Name, coloured);
                }
                else
                {
                    Assert.IsFalse(coloured.Contains(rider.Name), rider.Name);
                }
            }
            Assert.Greater(count, 0, "some outfit is made of toy plastic");
            Assert.AreEqual(coloured.ToUpperInvariant() + " ONLY", SettingsText.ColourOnly());

            RiderSkinDefinition soldier = Cosmetics.RiderSkin(RiderSkinType.ToySoldier);
            RiderSkinDefinition classic = Cosmetics.RiderSkin(RiderSkinType.Classic);
            StringAssert.Contains(Cosmetics.ToyColors.Length.ToString(), SettingsText.ColourHint(soldier));
            StringAssert.Contains("pellets", SettingsText.ColourHint(soldier));
            StringAssert.StartsWith("Only the ", SettingsText.ColourHint(classic));
            StringAssert.StartsWith("Only the ", SettingsText.ColourHint(null));
        }

        [Test]
        public void Settings_PreviewSaysWhatTheOutfitThrows()
        {
            RiderSkinDefinition soldier = Cosmetics.RiderSkin(RiderSkinType.ToySoldier);
            RiderSkinDefinition classic = Cosmetics.RiderSkin(RiderSkinType.Classic);

            Assert.AreEqual("FIRES RED PELLETS", SettingsText.Throws(soldier, Cosmetics.Toy(ToyColor.Red)));
            Assert.AreEqual("THROWS SNOWBALLS", SettingsText.Throws(classic, Cosmetics.Toy(ToyColor.Red)));
            Assert.AreEqual("FIRES PELLETS", SettingsText.Throws(soldier, null));
            Assert.AreEqual("THROWS SNOWBALLS", SettingsText.Throws(null, null));
        }

        [Test]
        public void TheSmoothHint_ComesOnce_AfterATurnThatMissedTheBonus()
        {
            StringAssert.Contains(LandingText.Smooth, ToyHints.Smooth, "the word the popup will say");
            Assert.LessOrEqual(ToyHints.Smooth.Length, 58, "on a phone too");

            var early = new LastTrick { Kind = LastTrickKind.Air, Turned = true, Points = 2000, AirTime = 1.6f };
            float at = ToyHints.SmoothMissedAt(early, -1f, 40f);
            Assert.AreEqual(40f, at);
            Assert.IsFalse(ToyHints.SmoothHintDue(false, at, 41f), "its popup is still up");
            Assert.IsTrue(ToyHints.SmoothHintDue(false, at, 40f + ToyHints.SmoothHintDelay));
            Assert.IsFalse(ToyHints.SmoothHintDue(true, at, 60f), "seen, or done");
            Assert.IsFalse(ToyHints.SmoothHintDue(false, -1f, 60f));

            var smooth = early;
            smooth.SmoothPoints = 300;
            var hop = early;
            hop.AirTime = 0.6f;
            var bail = early;
            bail.Kind = LastTrickKind.Bail;
            var grab = early;
            grab.Turned = false;
            foreach (LastTrick other in new[] { smooth, hop, bail, grab })
            {
                Assert.AreEqual(-1f, ToyHints.SmoothMissedAt(other, -1f, 50f));
                Assert.AreEqual(40f, ToyHints.SmoothMissedAt(other, 40f, 50f));
            }
        }
    }
}
