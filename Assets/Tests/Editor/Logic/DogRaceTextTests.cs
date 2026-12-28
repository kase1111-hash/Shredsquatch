using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using NUnit.Framework;
using Shredsquatch.Core;
using Shredsquatch.Modes;
using Shredsquatch.Npc;
using Shredsquatch.Terrain;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>The words of a dogsled race: they fit where they are written, and are plain and kind.</summary>
    [TestFixture]
    public class DogRaceTextTests
    {
        private static IEnumerable<DogRaceNews> News()
        {
            for (int split = 0; split < DogRaceRules.Splits; split++)
            {
                for (int place = 1; place <= 4; place++)
                {
                    foreach (bool compared in new[] { false, true })
                    {
                        yield return new DogRaceNews
                        {
                            Moment = split == DogRaceRules.Splits - 1 ? DogRaceMoment.Lap : DogRaceMoment.Split, Section = DogRaceRules.SplitAt(split), Lap = 12, Place = place,
                            Coins = DogRaceRules.Coins(place), Hundredths = 599999, Behind = -123456, Compared = compared, Best = compared && place == 1
                        };
                    }
                }
            }
        }

        [Test]
        public void Times_AreClocks()
        {
            Assert.AreEqual("16:04.27", DogRaceText.Time(96427));
            Assert.AreEqual("0:00.05", DogRaceText.Time(5));
            Assert.AreEqual("0:59.99", DogRaceText.Time(5999));
            Assert.AreEqual("1:00.00", DogRaceText.Time(6000));
            Assert.AreEqual("0:00.00", DogRaceText.Time(-5));
            Assert.AreEqual("-1.30", DogRaceText.Behind(-130));
            Assert.AreEqual("+0.45", DogRaceText.Behind(45));
            Assert.AreEqual("BEST 15:58.10", DogRaceText.Best(95810));
            Assert.AreEqual("FIRST LAP", DogRaceText.Best(0));
        }

        [Test]
        public void TheStanding_IsAPlace_AndTheNearestRival()
        {
            Assert.AreEqual("1ST OF 4", DogRaceText.Standing(1));
            Assert.AreEqual("4TH OF 4", DogRaceText.Standing(4));
            Assert.AreEqual("LAP 3", DogRaceText.Lap(3));
            Assert.AreEqual("JUNIPER +120 m", DogRaceText.Rival(0, DogRaceText.Gap(123.4)));
            Assert.AreEqual("BRAM -45 m", DogRaceText.Rival(1, DogRaceText.Gap(-45.2)));
            for (int i = 0; i < 3; i++)
            {
                Assert.LessOrEqual(DogRaceText.Rival(i, -99990).Length, 16);
                StringAssert.StartsWith(DogRaceText.HudName(i), DogRaceText.Name(i).ToUpperInvariant());
                for (int j = 0; j < i; j++) Assert.AreNotEqual(DogRaceText.Name(i), DogRaceText.Name(j));
            }
        }

        [Test]
        public void EveryBanner_HasATitleAndALine_ThatFit()
        {
            foreach (DogRaceNews news in News())
            {
                string title = DogRaceText.Title(in news), line = DogRaceText.Line(in news);
                Assert.IsNotEmpty(title);
                Assert.LessOrEqual(title.Length, 24, title);
                Assert.IsNotEmpty(line);
                Assert.LessOrEqual(line.Length, 53, line);
            }
            var none = new DogRaceNews();
            Assert.IsEmpty(DogRaceText.Title(in none) + DogRaceText.Line(in none));
            Assert.LessOrEqual(DogRaceText.StartLine.Length, 53);
            Assert.LessOrEqual(DogRaceText.AskLine.Length, 53);
            Assert.LessOrEqual(DogRaceText.Hint.Length, 80, "the title's line about a mode holds 80");
            Assert.AreEqual(DogRaceText.ModeName, Shredsquatch.UI.DifficultyText.Name(GameMode.DogSled));
            StringAssert.Contains("ends", DogRaceText.AskLine, "taking the sled ends the run, and it says so");
        }

        [Test]
        public void TheResults_SayWhatTheRaceCameTo()
        {
            var run = new RunStats { DogLaps = 2, DogPlace = 2, BestDogLap = 95810 };
            string text = DogRaceText.Results(run, new RunResult { NewBestDogLap = true }, Difficulty.Normal);
            StringAssert.Contains("Laps: 2", text);
            StringAssert.Contains("Last lap: 2nd of 4", text);
            StringAssert.Contains("Quickest lap: 15:58.10", text);
            StringAssert.Contains("first one to beat", text);

            text = DogRaceText.Results(run, new RunResult { NewBestDogLap = true, PreviousBestDogLap = 96000 }, Difficulty.Normal);
            StringAssert.Contains("Your old best was 16:00.00.", text);

            text = DogRaceText.Results(run, new RunResult { PreviousBestDogLap = 90000 }, Difficulty.Hard);
            StringAssert.Contains("Best lap on Hard: 15:00.00", text);

            text = DogRaceText.Results(new RunStats(), new RunResult(), Difficulty.Normal);
            StringAssert.Contains("Laps: 0", text);
            StringAssert.DoesNotContain("0:00", text);
            Assert.IsNotEmpty(DogRaceText.Headline(0, 0));
            Assert.AreEqual("3RD ACROSS THE RIVER", DogRaceText.Headline(2, 3));
        }

        [Test]
        public void WhatIsSaid_FitsABubble_IsPlain_AndNamesNobodysGender()
        {
            var gendered = new Regex(@"\b(he|she|him|her|his|hers|guy|guys|dude|man|girl|boy|lady|sir)\b", RegexOptions.IgnoreCase);
            int lines = 0;
            foreach (string[] pool in DogRaceText.AllLines)
            {
                foreach (string line in pool)
                {
                    lines++;
                    Assert.LessOrEqual(line.Length, NpcLines.MaxLength, line);
                    Assert.IsFalse(gendered.IsMatch(line), line);
                    foreach (char c in line) Assert.IsTrue(c >= ' ' && c <= '~', line);
                }
            }
            Assert.Greater(lines, 25);
            for (int turn = -20; turn < 40; turn++)
            {
                Assert.IsNotEmpty(DogRaceText.Camp(true, turn));
                Assert.IsNotEmpty(DogRaceText.TooFast(turn));
                Assert.IsNotEmpty(DogRaceText.Passing(turn));
                Assert.IsNotEmpty(DogRaceText.BeingPassed(turn));
                foreach (DogRaceSlip slip in Enum.GetValues(typeof(DogRaceSlip))) Assert.AreEqual(slip == DogRaceSlip.None, DogRaceText.Slipped(slip, turn).Length == 0);
            }
        }

        [Test]
        public void TheMushersStory_IsToldInOrder()
        {
            string story = string.Empty;
            for (int i = 0; i < DogRaceText.StoryLines; i++) story += DogRaceText.Camp(false, i) + " ";
            StringAssert.Contains("crash", story);
            Assert.Less(story.IndexOf("lead dog", StringComparison.Ordinal), story.IndexOf("If you had a dog", StringComparison.Ordinal));
            StringAssert.EndsWith("I'd let you use my sled! ", story);
        }
    }
}
