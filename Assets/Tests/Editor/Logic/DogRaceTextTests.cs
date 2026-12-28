using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using NUnit.Framework;
using Shredsquatch.Core;
using Shredsquatch.Modes;
using Shredsquatch.Npc;
using Shredsquatch.Terrain;
using Shredsquatch.UI;
using Shredsquatch.UI.Layout;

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
            Assert.AreEqual("+59.99", DogRaceText.Behind(5999));
            Assert.AreEqual("-1:05.20", DogRaceText.Behind(-6520));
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
        public void TheCount_SaysReadyThenSet_EachForHalfOfIt()
        {
            Assert.AreEqual(DogRaceText.Ready, DogRaceText.Count(3f));
            Assert.AreEqual(DogRaceText.Ready, DogRaceText.Count(1.6f));
            Assert.AreEqual(DogRaceText.Set, DogRaceText.Count(1.4f));
            Assert.AreEqual(DogRaceText.Set, DogRaceText.Count(0f));
            Assert.LessOrEqual(DogRaceText.BeatSeconds, 2f, "gone when the race is on");
        }

        [Test]
        public void ALapQuickerThanEverBefore_SaysSo_AndASplitNever()
        {
            var lap = new DogRaceNews { Moment = DogRaceMoment.Lap, Lap = 1, Place = 2, Hundredths = 95810 };
            Assert.AreEqual(DogRaceText.NewBest, DogRaceText.Title(in lap, true));
            Assert.AreEqual(DogRaceText.Title(in lap), DogRaceText.Title(in lap, false));
            var split = new DogRaceNews { Moment = DogRaceMoment.Split, Section = CourseSection.TreeLine, Lap = 1, Place = 2, Hundredths = 20000 };
            Assert.AreEqual(DogRaceText.Title(in split), DogRaceText.Title(in split, true));
        }

        // As the tutorial's: two lines at the most, 68 characters of the keys' words across and 58 of a finger's
        [Test]
        public void HowToDriveATeam_FitsThePrompt_AndTellsItsOwnControls()
        {
            foreach ((string prompt, int most) in new[]
            {
                (DogRaceText.DriveKeys, 68), (DogRaceText.BrakeKeys, 68), (DogRaceText.DriveTouch, 58), (DogRaceText.BrakeTouch, 58)
            })
            {
                string[] lines = prompt.Split('\n');
                Assert.LessOrEqual(lines.Length, 2, prompt);
                foreach (string line in lines) Assert.LessOrEqual(line.Length, most, line);
            }
            foreach (string touch in new[] { DogRaceText.DriveTouch, DogRaceText.BrakeTouch })
            {
                foreach (string key in new[] { "A / D", "stick up", " LT", "(X)", "S," }) StringAssert.DoesNotContain(key, touch);
            }
        }

        [Test]
        public void EveryDifficulty_HasALineAboutTheOtherTeams()
        {
            var lines = new HashSet<string>();
            foreach (Difficulty difficulty in Difficulties.Order)
            {
                string line = DogRaceText.DifficultyLine(difficulty);
                Assert.LessOrEqual(line.Length, 80, line);
                Assert.IsTrue(lines.Add(line), line);
                StringAssert.Contains("teams", line);
            }
        }

        [Test]
        public void TheTitlesLaps_AreOneForEachDifficultyThatHasOne()
        {
            var progress = new PlayerProgress();
            Assert.AreEqual(DogRaceText.NoLaps, DogRaceText.LapTimes(progress));
            Assert.IsEmpty(DogRaceText.LapNames(progress));
            Assert.AreEqual(0, DogRaceText.QuickestLap(progress));

            progress.BestDogLapNormal = 96427;
            progress.BestDogLapHard = 95810;
            Assert.AreEqual("16:04.27\n15:58.10", DogRaceText.LapTimes(progress));
            Assert.AreEqual("Normal\nHard", DogRaceText.LapNames(progress));
            Assert.AreEqual(95810, DogRaceText.QuickestLap(progress));
        }

        // A lap of a difficulty the title does not list is not given away by its board or the records
        [Test]
        public void ALapOfAnUnlistedDifficulty_IsNotTold()
        {
            var progress = new PlayerProgress { BestDogLapExtreme = 90000 };
            Assert.IsFalse(Difficulties.IsListed(Difficulty.Extreme, progress));
            Assert.AreEqual(DogRaceText.NoLaps, DogRaceText.LapTimes(progress));
            Assert.AreEqual(0, DogRaceText.QuickestLap(progress));
            StringAssert.DoesNotContain(RecordsText.BestLap, RecordsText.Labels(progress));
        }

        [Test]
        public void TheRecords_HaveALineForTheLap_OnlyOnceThereIsOne()
        {
            var progress = new PlayerProgress { BestDistance = 12.5f, BestTrickScore = 4200, BestCombo = 7, TotalRuns = 31, TotalDistance = 188.4f };
            Assert.AreEqual("Best distance\nBest trick score\nBest combo\nRuns\nTotal distance\nCoins saved\nAchievements", RecordsText.Labels(progress));
            StringAssert.DoesNotContain("sled", RecordsText.Labels(progress));
            Assert.AreEqual("12.50 km\n4,200\nx7\n31\n188.4 km\n0\n3 / 40", RecordsText.Values(progress, "3 / 40"));

            progress.BestDogLapEasy = 95810;
            string[] labels = RecordsText.Labels(progress).Split('\n'), values = RecordsText.Values(progress, "3 / 40").Split('\n');
            Assert.AreEqual(RecordsText.Lines, labels.Length);
            Assert.AreEqual(RecordsText.Lines, values.Length);
            Assert.AreEqual("15:58.10", values[Array.IndexOf(labels, RecordsText.BestLap)]);
            Assert.AreEqual("31, 188.4 km", values[Array.IndexOf(labels, "Runs")]);
        }

        [Test]
        public void ThePausePageAndTheCamp_SayHowThingsStand()
        {
            Assert.AreEqual("Lap 2, 3rd of 4", DogRaceText.SoFar(2, 3));
            Assert.AreEqual(DogRaceText.Hint, DogRaceText.AskBest(0, Difficulty.Normal));
            Assert.AreEqual("Your best lap on Hard: 15:58.10", DogRaceText.AskBest(95810, Difficulty.Hard));
            Assert.AreEqual("Your best lap: 15:58.10", DogRaceText.AskBest(95810, Difficulty.Normal));
        }

        [Test]
        public void TwoTeamsSideBySide_AreNotToldOfEveryTimeTheyPass()
        {
            var passing = new DogRacePassing();
            Assert.IsTrue(passing.Tell(0, 0.0), "the first at once");
            Assert.IsFalse(passing.Tell(0, 1.0));
            Assert.IsFalse(passing.Tell(1, 1.0), "nor another on top of it");
            Assert.IsTrue(passing.Tell(1, 3.0));
            Assert.IsFalse(passing.Tell(0, 7.9));
            Assert.IsTrue(passing.Tell(0, 8.1));
            foreach (int nobody in new[] { -1, DogRaceRules.Rivals }) Assert.IsFalse(passing.Tell(nobody, 100.0));
            passing.Reset();
            Assert.IsTrue(passing.Tell(0, 8.2), "a new race has none of the last one's");

            // A rival gone by again and again for a minute is a handful of lines
            int told = 0;
            for (double at = 20; at < 80; at += 0.4) if (passing.Tell(2, at)) told++;
            Assert.LessOrEqual(told, 8);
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
