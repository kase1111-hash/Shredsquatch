using System;
using System.Text.RegularExpressions;
using NUnit.Framework;
using Shredsquatch.Core;
using Shredsquatch.Modes;
using Shredsquatch.Npc;
using Shredsquatch.UI;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>The words of a ski rescue: how far, how close it was, and what is said on the slope.</summary>
    [TestFixture]
    public class RescueTextTests
    {
        [Test]
        public void Metres_AreExactWhenNear_AndRoundWhenFar()
        {
            Assert.AreEqual("SKIER 42 m", RescueText.ToSkier(41.2));
            Assert.AreEqual("SKIER 350 m", RescueText.ToSkier(341.0));
            Assert.AreEqual("LODGE 1.9 km", RescueText.ToLodge(1840.0));
            Assert.AreEqual("LODGE 1.0 km", RescueText.ToLodge(995.0));
            Assert.AreEqual(0, RescueText.Shown(0.0));
            Assert.AreEqual(1, RescueText.Shown(0.01), "0 only when it is over");
            int last = 0;
            for (double m = 0.0; m < 3000.0; m += 0.37)
            {
                int shown = RescueText.Shown(m);
                Assert.GreaterOrEqual(shown, last);
                Assert.GreaterOrEqual(shown, m - 1e-6);
                last = shown;
            }
        }

        [Test]
        public void TheHeadline_IsHowCloseTheyGot()
        {
            Assert.AreEqual("340 m SHORT OF THE LODGE", RescueText.Headline(339.4));
            Assert.AreEqual("340 m short of the lodge", RescueText.Short(340.0));
            Assert.AreEqual("1 m SHORT OF THE LODGE", RescueText.Headline(0.2));
            Assert.AreEqual("1.24 km SHORT OF THE LODGE", RescueText.Headline(1240.0));
        }

        [Test]
        public void TheResults_CountTheSkiers_AndKeepTheBest()
        {
            var run = new RunStats { Rescued = 3, RescueScore = 3830, Towing = true, RescueMetresLeft = 340f };
            var first = new RunResult { NewBestRescue = true };
            string text = RescueText.Results(run, first, RunEndReason.PatientHurt, Difficulty.Normal);
            StringAssert.Contains("Skiers brought in: 3", text);
            StringAssert.Contains("3,830", text);
            StringAssert.DoesNotContain("340 m", text, "the headline has it");

            // Ended by the rider, or caught, half way
            text = RescueText.Results(run, first, RunEndReason.Quit, Difficulty.Normal);
            StringAssert.Contains("340 m short of the lodge", text);

            var beaten = new RunResult { PreviousBestRescueScore = 5120, PreviousBestRescued = 5 };
            text = RescueText.Results(run, beaten, RunEndReason.PatientHurt, Difficulty.Hard);
            StringAssert.Contains("Best on Hard: 5,120 (5 skiers)", text);
        }

        [Test]
        public void EveryMomentWithABanner_HasATitleAndALine_ThatFit()
        {
            foreach (RescueMoment moment in Enum.GetValues(typeof(RescueMoment)))
            {
                foreach (bool flag in new[] { false, true })
                {
                    var news = new RescueNews(moment, 12, 1000, 1850.0, flag, flag);
                    string title = RescueText.Title(in news), line = RescueText.Line(in news);
                    bool silent = moment == RescueMoment.None || moment == RescueMoment.Placed;
                    Assert.AreEqual(silent, title.Length == 0, moment.ToString());
                    Assert.AreEqual(silent, line.Length == 0, moment.ToString());
                    Assert.LessOrEqual(line.Length, 53, line);
                }
            }
            Assert.LessOrEqual(RescueText.StartLine.Length, 53);
            Assert.LessOrEqual(RescueText.Hint.Length, 80, "the title's line about a mode holds 80");
        }

        [Test]
        public void WhatIsSaid_FitsABubble_AndNamesNobodysGender()
        {
            var gendered = new Regex(@"\b(he|she|him|her|his|hers|guy|guys|dude|man|girl|boy|lady|sir)\b", RegexOptions.IgnoreCase);
            int lines = 0;
            foreach (string[] pool in RescueText.AllLines)
            {
                foreach (string line in pool)
                {
                    lines++;
                    Assert.LessOrEqual(line.Length, NpcLines.MaxLength, line);
                    Assert.IsFalse(gendered.IsMatch(line), line);
                    StringAssert.DoesNotContain("host", line);
                }
            }
            Assert.Greater(lines, 35);
            for (int turn = -20; turn < 40; turn++)
            {
                Assert.IsNotEmpty(RescueText.PatientWaiting(turn));
                Assert.IsNotEmpty(RescueText.PatrollerThanks(turn));
            }
        }

        [Test]
        public void TheMode_IsNamedInWords()
        {
            Assert.AreEqual("Ski Rescue", DifficultyText.Mode(GameMode.Rescue, Difficulty.Normal));
            Assert.AreEqual("Ski Rescue, Hard", DifficultyText.Mode(GameMode.Rescue, Difficulty.Hard));
            Assert.AreEqual("RESCUE HARD", DifficultyText.Hud(GameMode.Rescue, Difficulty.Hard));
            Assert.AreEqual("Skiers rescued", CreditsText.LabelOf(ScoreSource.Rescue));
        }

        [Test]
        public void TheBest_OnTheHud_IsSkiers()
        {
            Assert.AreEqual("FIRST RESCUE", RescueText.Best(0, 0));
            Assert.AreEqual("BEST 0 SAVED", RescueText.Best(0, 400));
            Assert.AreEqual("BEST 4 SAVED", RescueText.Best(4, 4100));
        }
    }
}
