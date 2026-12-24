using System;
using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using NUnit.Framework;
using Shredsquatch.Core;
using Shredsquatch.UI;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// The last difficulty opens when the coffee has ended a run on Hard, and until then nothing in the game or
    /// its papers lets on that there is one, nor what finishing on it brings (as GhostSecrecyTests of the race).
    /// </summary>
    [TestFixture]
    public class ExtremeSecrecyTests
    {
        private static readonly PlayerProgress[] Locked =
        {
            null, new PlayerProgress(),
            // Beaten on everything below Hard, or before any of it was kept, which cannot say on what
            new PlayerProgress { GhostModeUnlocked = true, BeatenEasy = true, BeatenNormal = true, BestDistance = 120f, BestDistanceHard = 120f }
        };

        [Test]
        public void Title_DoesNotNameIt_UntilItIsOpen()
        {
            foreach (PlayerProgress progress in Locked)
            {
                Assert.IsFalse(Difficulties.IsListed(Difficulty.Extreme, progress));
                foreach (int direction in new[] { 1, -1 })
                {
                    Difficulty difficulty = Difficulty.Normal;
                    var seen = new HashSet<Difficulty>();
                    for (int i = 0; i < 9; i++) seen.Add(difficulty = Difficulties.Next(difficulty, direction, progress));
                    CollectionAssert.AreEquivalent(new[] { Difficulty.Easy, Difficulty.Normal, Difficulty.Hard }, seen);
                    Assert.AreEqual(Difficulty.Normal, difficulty, "it still goes round, in three steps");
                }
            }
            foreach (Difficulty difficulty in Difficulties.Order)
            {
                Assert.AreEqual(difficulty != Difficulty.Extreme, Difficulties.IsListed(difficulty, new PlayerProgress()), "the others always are");
                Assert.IsTrue(Difficulties.IsListed(difficulty, new PlayerProgress { BeatenHard = true }), difficulty.ToString());
            }
        }

        [Test]
        public void ItIsNotLoaded_WhileItIsLocked()
        {
            foreach (PlayerProgress progress in Locked)
            {
                Assert.AreEqual(Difficulty.Hard, Difficulties.ResolveListed((int)Difficulty.Extreme, progress), "the last choice of a player whose progress is gone");
                foreach (Difficulty difficulty in new[] { Difficulty.Easy, Difficulty.Normal, Difficulty.Hard })
                {
                    Assert.AreEqual(difficulty, Difficulties.ResolveListed((int)difficulty, progress));
                }
                Assert.AreEqual(Difficulty.Normal, Difficulties.ResolveListed(99, progress));
            }
            Assert.AreEqual(Difficulty.Extreme, Difficulties.ResolveListed((int)Difficulty.Extreme, new PlayerProgress { BeatenHard = true }));
            Assert.AreEqual(Difficulty.Extreme, Difficulties.ResolveListed((int)Difficulty.Extreme, new PlayerProgress { BeatenExtreme = true }));
        }

        [Test]
        public void OnlyTheCoffeeOnHardOpensIt_AndSaysSoOnce()
        {
            var progress = new PlayerProgress();
            foreach (RunEndReason reason in Enum.GetValues(typeof(RunEndReason)))
            {
                foreach (Difficulty difficulty in new[] { Difficulty.Easy, Difficulty.Normal, Difficulty.Hard })
                {
                    if (reason == RunEndReason.Coffee && difficulty == Difficulty.Hard) continue;
                    RunResult result = progress.RecordRun(Far(), reason, difficulty);
                    Assert.IsFalse(progress.IsDifficultyUnlocked(Difficulty.Extreme), reason + " " + difficulty);
                    foreach (string line in result.Unlocks) AssertSilent(line);
                }
            }
            Assert.IsTrue(progress.HasBeaten(Difficulty.Easy) && progress.HasBeaten(Difficulty.Normal));
            Assert.IsFalse(progress.HasBeaten(Difficulty.Hard) || progress.HasBeaten(Difficulty.Extreme));

            RunResult won = progress.RecordRun(Far(), RunEndReason.Coffee, Difficulty.Hard);
            Assert.IsTrue(progress.IsDifficultyUnlocked(Difficulty.Extreme));
            CollectionAssert.AreEqual(new[] { PlayerProgress.ExtremeUnlock }, won.Unlocks);
            CollectionAssert.IsEmpty(progress.RecordRun(Far(), RunEndReason.Coffee, Difficulty.Hard).Unlocks);

            // And on it itself there is nothing left to open
            Assert.IsFalse(progress.HasBeaten(Difficulty.Extreme));
            CollectionAssert.IsEmpty(progress.RecordRun(Far(), RunEndReason.Coffee, Difficulty.Extreme).Unlocks);
            Assert.IsTrue(progress.HasBeaten(Difficulty.Extreme));
        }

        [Test]
        public void AFirstFinishOnHard_OpensBoth_TheHarderNewsFirst()
        {
            RunResult won = new PlayerProgress().RecordRun(new RunStats { Distance = 0.5f }, RunEndReason.Coffee, Difficulty.Hard);
            CollectionAssert.AreEqual(new[] { PlayerProgress.ExtremeUnlock, PlayerProgress.GhostUnlock }, won.Unlocks);
        }

        [Test]
        public void WhoFinishedBeforeItWasKeptOnWhat_FindsItLocked_AndEarnsItOnHard()
        {
            var progress = new PlayerProgress { GhostModeUnlocked = true, BestDistance = 104f, BestDistanceHard = 104f };
            Assert.IsFalse(progress.IsDifficultyUnlocked(Difficulty.Extreme));
            CollectionAssert.Contains(progress.RecordRun(Far(), RunEndReason.Coffee, Difficulty.Hard).Unlocks, PlayerProgress.ExtremeUnlock);
            Assert.IsTrue(progress.IsDifficultyUnlocked(Difficulty.Extreme));
        }

        [Test]
        public void NoWordThatShowsBeforeIt_NamesIt()
        {
            foreach (Difficulty difficulty in new[] { Difficulty.Easy, Difficulty.Normal, Difficulty.Hard })
            {
                AssertSilent(Difficulties.Hint(difficulty));
                AssertSilent(DifficultyText.Row(difficulty));
                AssertSilent(DifficultyText.Board(difficulty));
                foreach (string line in CreditsText.NoteFor(difficulty)) AssertSilent(line);
            }
            foreach (var unlock in PlayerProgress.Unlocks) AssertSilent(unlock.Description);
            AssertSilent(PlayerProgress.GhostUnlock);
        }

        /// <summary>The whole game's words at once: its name stands in four places, each of them only reached with it open.</summary>
        [Test]
        public void NowhereElseInTheGame_IsItWritten()
        {
            string root = GameSources.Root();
            if (root == null) Assert.Ignore("the game's code is not beside the tests");

            var allowed = new HashSet<string>
            {
                Difficulties.Name(Difficulty.Extreme), PlayerProgress.ExtremeUnlock,
                "RunTapeExtreme"        // the key its tape is saved under
            };
            int found = 0;
            foreach (string file in Directory.GetFiles(Path.Combine(root, "Assets", "Scripts"), "*.cs", SearchOption.AllDirectories))
            {
                foreach (string line in File.ReadAllLines(file))
                {
                    if (line.TrimStart().StartsWith("//", StringComparison.Ordinal)) continue;
                    foreach (Match text in Regex.Matches(line, "\"((?:[^\"\\\\]|\\\\.)*)\""))
                    {
                        if (text.Value.IndexOf("extreme", StringComparison.OrdinalIgnoreCase) < 0) continue;
                        int comment = line.IndexOf("// ", StringComparison.Ordinal);
                        if (comment >= 0 && comment < text.Index) continue;
                        CollectionAssert.Contains(allowed, text.Groups[1].Value, Path.GetFileName(file));
                        found++;
                    }
                }
            }
            Assert.AreEqual(allowed.Count, found, "each of them once");
        }

        [Test]
        public void Papers_DoNotMentionIt()
        {
            string root = GameSources.Root();
            if (root == null) Assert.Ignore("the papers are not beside the tests");
            foreach (string name in new[] { "README.md", "CHANGELOG.md" })
            {
                // The slope's wild zone past 5 km has had that word all along
                string text = File.ReadAllText(Path.Combine(root, name));
                foreach (string secret in new[]
                {
                    @"\bextreme (mode|difficulty)\b", @"\bon extreme\b", @"difficulty\.extreme", @"\bhard(,| and| or) extreme\b",
                    @"1,000,000", @"1000000", @"SasquatchFilm", @"\bfilm\b"
                })
                {
                    Assert.IsFalse(Regex.IsMatch(text, secret, RegexOptions.IgnoreCase), name + ": " + secret);
                }
            }
        }

        private static RunStats Far() => new RunStats { Distance = 120f, TrickScore = 2000000 };

        private static void AssertSilent(string line)
        {
            Assert.Less(line.IndexOf("extreme", StringComparison.OrdinalIgnoreCase), 0, line);
        }
    }
}
