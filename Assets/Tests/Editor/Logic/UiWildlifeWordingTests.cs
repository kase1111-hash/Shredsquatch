using System;
using NUnit.Framework;
using Shredsquatch.Core;
using Shredsquatch.UI;
using Shredsquatch.UI.Layout;
using Shredsquatch.Wildlife;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// The words the animals bring to the HUD and the results: the bear's announcements and who
    /// may cover whom, the one-time bear hint (only while its chase is on), and the results' line
    /// for the bears a run tagged.
    /// </summary>
    [TestFixture]
    public class UiWildlifeWordingTests
    {
        // The HUD's prompt panel holds two lines of its 28 px text (as UiToyWordingTests)
        private const int PromptLineLength = 60;

        // The announcement box: 880 px of 72 px bold capitals; its subtitle 920 px of 30 px
        private const float AnnounceWidth = 880f;
        private const int AnnounceFont = 72;
        private const float SubtitleWidth = 920f;
        private const int SubtitleFont = 30;

        [Test]
        public void BearAnnouncements_SayWhatHappened_AndFitTheirBoxes()
        {
            Assert.AreEqual("BEAR!", WildlifeText.BearTitle);
            Assert.AreEqual("Ride it down. A throw trips it.", WildlifeText.BearSubtitle);
            Assert.AreEqual("BEAR TAGGED!", WildlifeText.TaggedTitle);
            Assert.AreEqual("+2,000", WildlifeText.TaggedSubtitle(Constants.Targets.BearTag));
            Assert.IsNull(WildlifeText.TaggedSubtitle(0), "a tag that paid nothing shows no points");

            foreach (string title in new[] { WildlifeText.BearTitle, WildlifeText.TaggedTitle })
            {
                Assert.LessOrEqual(BoldWidth(title, AnnounceFont), AnnounceWidth, title);
            }
            foreach (string subtitle in new[] { WildlifeText.BearSubtitle, WildlifeText.TaggedSubtitle(Constants.Targets.BearTag) })
            {
                Assert.LessOrEqual(BoldWidth(subtitle, SubtitleFont), SubtitleWidth, subtitle);
            }

            // Long enough to read, short enough not to hold the slot from what comes next
            foreach (float seconds in new[] { WildlifeText.BearSeconds, WildlifeText.TaggedSeconds })
            {
                Assert.GreaterOrEqual(seconds, 2f);
                Assert.LessOrEqual(seconds, 4f);
            }
        }

        [Test]
        public void AnAnimalsLine_NeverCoversTheSasquatchs()
        {
            Assert.IsFalse(AnnounceRules.MayReplace(true, AnnounceSource.Sasquatch, AnnounceSource.Wildlife),
                "the Sasquatch wins");

            // Once the Sasquatch's line is down the slot is free again
            Assert.IsTrue(AnnounceRules.MayReplace(false, AnnounceSource.Sasquatch, AnnounceSource.Wildlife));
        }

        [Test]
        public void OtherwiseTheLastLineWins()
        {
            AnnounceSource[] sources = { AnnounceSource.General, AnnounceSource.Sasquatch, AnnounceSource.Wildlife };
            foreach (AnnounceSource current in sources)
            {
                foreach (AnnounceSource incoming in sources)
                {
                    bool blocked = current == AnnounceSource.Sasquatch && incoming == AnnounceSource.Wildlife;
                    Assert.AreEqual(!blocked, AnnounceRules.MayReplace(true, current, incoming), $"{incoming} over {current}");
                    Assert.IsTrue(AnnounceRules.MayReplace(false, current, incoming), $"{incoming} over nothing");
                }
            }
        }

        [Test]
        public void BearHint_FitsThePromptPanel_UnderItsOwnKey()
        {
            Assert.AreEqual("Catch the bear: ride into it - a throw makes it stumble", ToyHints.Bear);
            Assert.LessOrEqual(ToyHints.Bear.Length, PromptLineLength);
            Assert.IsFalse(ToyHints.Bear.Contains("\n"));

            Assert.AreEqual("HintBearSeen", ToyHints.BearSeenKey);
            Assert.AreNotEqual(ToyHints.ThrowSeenKey, ToyHints.BearSeenKey);
            Assert.AreNotEqual(ToyHints.StunSeenKey, ToyHints.BearSeenKey);
            Assert.GreaterOrEqual(ToyHints.BearHintDelay, WildlifeText.BearSeconds, "after BEAR! has cleared");
            Assert.Less(ToyHints.BearHintDelay, 5f, "while the chase is still on");
        }

        [Test]
        public void TheSnowBeltsHint_FitsThePromptPanel_AndSaysWhatTheSignSays()
        {
            StringAssert.StartsWith(Shredsquatch.Art.SnowBeltArt.Words, ToyHints.Belt);
            Assert.LessOrEqual(ToyHints.Belt.Length, PromptLineLength);
            Assert.IsFalse(ToyHints.Belt.Contains("\n"));
            CollectionAssert.AllItemsAreUnique(new[] { ToyHints.ThrowSeenKey, ToyHints.StunSeenKey, ToyHints.BearSeenKey, ToyHints.BeltSeenKey, ToyHints.SmoothSeenKey, ToyHints.SledSeenKey });
            Assert.Greater(ToyHints.BeltHintFromZ, Shredsquatch.Terrain.SnowBelt.Length, "never for the one under the start");
        }

        [Test]
        public void BearHint_ComesAMomentAfterTheFirstBear_AndOnlyOnce()
        {
            // As TutorialPrompts keeps them: seen ever (PlayerPrefs), and when this run's first
            // bear broke into a run
            bool seen = false;
            float bearAt = -1f;
            int shown = 0;

            for (float now = 0f; now < 120f; now += 0.25f)
            {
                // A bear at 30 s, another at 70 s
                if ((now == 30f || now == 70f) && bearAt < 0f) bearAt = now;

                if (ToyHints.BearHintDue(seen, bearAt, now))
                {
                    Assert.GreaterOrEqual(now, 30f + ToyHints.BearHintDelay, "not before BEAR! has had its moment");
                    shown++;
                    seen = true;
                }
            }
            Assert.AreEqual(1, shown);

            // A new run starts without a bear; one seen once is never due again
            Assert.IsFalse(ToyHints.BearHintDue(false, -1f, 500f), "no bear yet");
            Assert.IsFalse(ToyHints.BearHintDue(true, 0f, 500f), "seen (or a bear already tagged)");
        }

        [Test]
        public void OnlyATagOrAGetaway_EndsTheChaseTheBearHintTeaches()
        {
            foreach (WildlifeMoment moment in (WildlifeMoment[])Enum.GetValues(typeof(WildlifeMoment)))
            {
                bool ends = moment == WildlifeMoment.BearTagged || moment == WildlifeMoment.BearGotAway;
                Assert.AreEqual(ends, ToyHints.EndsBearChase(moment), moment.ToString());
            }
        }

        [Test]
        public void TheBearHintsClock_RunsOnlyWhileTheChaseIsOn()
        {
            Assert.AreEqual(30f, ToyHints.BearAppearedAt(WildlifeMoment.BearAppeared, -1f, 30f));
            Assert.AreEqual(31f, ToyHints.BearAppearedAt(WildlifeMoment.BearAppeared, 30f, 31f), "a new chase restarts it");
            Assert.AreEqual(30f, ToyHints.BearAppearedAt(WildlifeMoment.BearStumbled, 30f, 32f));
            Assert.AreEqual(30f, ToyHints.BearAppearedAt(WildlifeMoment.FlockFlushed, 30f, 32f));
            Assert.AreEqual(-1f, ToyHints.BearAppearedAt(WildlifeMoment.FoxBolted, -1f, 32f), "no bear, no clock");
            Assert.Less(ToyHints.BearAppearedAt(WildlifeMoment.BearTagged, 30f, 32f), 0f);
            Assert.Less(ToyHints.BearAppearedAt(WildlifeMoment.BearGotAway, 30f, 32f), 0f);
        }

        [Test]
        public void BearHint_IsOnlyUpWhileItsChaseIsOn()
        {
            // As TutorialPrompts runs it, a quarter second at a time, the hint up for 5 s unless
            // its chase ends first: a bear at 30 s gets away at 32 s, before its hint is due; the
            // next breaks into a run at 50 s and is tagged at 54 s
            var news = new (float At, WildlifeMoment Moment)[]
            {
                (30f, WildlifeMoment.BearAppeared), (32f, WildlifeMoment.BearGotAway),
                (50f, WildlifeMoment.BearAppeared), (54f, WildlifeMoment.BearTagged)
            };

            bool seen = false;
            float bearAt = -1f;
            float hintUntil = -1f;
            float shownAt = -1f;
            for (float now = 0f; now < 80f; now += 0.25f)
            {
                foreach (var item in news)
                {
                    if (item.At != now) continue;
                    bearAt = ToyHints.BearAppearedAt(item.Moment, bearAt, now);
                    if (item.Moment == WildlifeMoment.BearTagged) seen = true;
                    if (ToyHints.EndsBearChase(item.Moment)) hintUntil = -1f;
                }

                if (ToyHints.BearHintDue(seen, bearAt, now))
                {
                    seen = true;
                    shownAt = now;
                    hintUntil = now + 5f;
                }

                bool chaseOn = (now >= 30f && now < 32f) || (now >= 50f && now < 54f);
                if (now < hintUntil) Assert.IsTrue(chaseOn, "the bear hint is up at " + now + " s with no chase on");
            }

            Assert.AreEqual(50f + ToyHints.BearHintDelay, shownAt, "shown once, for the bear being chased");
        }

        [Test]
        public void Results_NameTheBearsARunTagged()
        {
            Assert.IsNull(WildlifeText.BearsTagged(0));
            Assert.IsNull(WildlifeText.BearsTagged(-1));
            Assert.AreEqual("Tagged a bear!", WildlifeText.BearsTagged(1));
            Assert.AreEqual("Tagged 2 bears!", WildlifeText.BearsTagged(2));
            Assert.AreEqual("Tagged 3 bears!", WildlifeText.BearsTagged(3));
        }

        [Test]
        public void TheBearsColour_IsHoney_AndItsOwn()
        {
            Assert.AreEqual(0xD9A066FFu, LabelStyle.BearColor);
            Assert.AreEqual(LabelStyle.BearColor, LabelStyle.KindColor(ScoreTargetKind.Bear));
            Assert.AreNotEqual(UiColors.Gold, LabelStyle.BearColor, "a bear's colour is not the reward gold");
            Assert.AreNotEqual(UiColors.Ice, LabelStyle.BearColor, "nor the stumble's ice");
        }

        /// <summary>Bold capitals of Unity's built-in font run about 0.62 of the font size wide.</summary>
        private static float BoldWidth(string text, int fontSize)
        {
            return text.Length * fontSize * 0.62f;
        }
    }
}
