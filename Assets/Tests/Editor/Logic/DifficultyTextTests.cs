using System;
using NUnit.Framework;
using Shredsquatch.Core;
using Shredsquatch.UI;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>Where a run's difficulty is named, and that Normal goes without saying once the run is on.</summary>
    [TestFixture]
    public class DifficultyTextTests
    {
        [Test]
        public void TheTitle_AlwaysNamesIt()
        {
            Assert.AreEqual("<  NORMAL  >", DifficultyText.Row(Difficulty.Normal));
            Assert.AreEqual("<  HARD  >", DifficultyText.Row(Difficulty.Hard));
            Assert.AreEqual("TOP RUNS: NORMAL", DifficultyText.Board(Difficulty.Normal));
            Assert.AreEqual("TOP RUNS: EASY", DifficultyText.Board(Difficulty.Easy));
        }

        [TestCase(GameMode.Standard, Difficulty.Normal, "")]
        [TestCase(GameMode.Standard, Difficulty.Easy, "EASY")]
        [TestCase(GameMode.Standard, Difficulty.Hard, "HARD")]
        [TestCase(GameMode.Avalanche, Difficulty.Normal, "AVALANCHE MODE")]
        [TestCase(GameMode.Avalanche, Difficulty.Hard, "AVALANCHE HARD")]
        [TestCase(GameMode.Storm, Difficulty.Easy, "STORM EASY")]
        [TestCase(GameMode.Standard, Difficulty.Extreme, "EXTREME")]
        [TestCase(GameMode.Avalanche, Difficulty.Extreme, "AVALANCHE EXTREME")]
        [TestCase(GameMode.Storm, Difficulty.Extreme, "STORM EXTREME")]
        public void TheHudsLabel(GameMode mode, Difficulty difficulty, string words)
        {
            Assert.AreEqual(words, DifficultyText.Hud(mode, difficulty));
        }

        [Test]
        public void EveryOtherMode_HasALabelOnEveryDifficulty()
        {
            foreach (GameMode mode in Enum.GetValues(typeof(GameMode)))
            {
                foreach (Difficulty difficulty in Difficulties.Order)
                {
                    bool plain = mode == GameMode.Standard && difficulty == Difficulty.Normal;
                    Assert.AreEqual(plain, DifficultyText.Hud(mode, difficulty).Length == 0, mode + " " + difficulty);
                }
            }
        }

        [Test]
        public void ThePauseAndTheResults_NameAnythingButNormal()
        {
            Assert.AreEqual("Storm", DifficultyText.Mode(GameMode.Storm, Difficulty.Normal));
            Assert.AreEqual("Standard, Hard", DifficultyText.Mode(GameMode.Standard, Difficulty.Hard));
            Assert.AreEqual("THIS RUN", DifficultyText.Heading("THIS RUN", Difficulty.Normal));
            Assert.AreEqual("THIS RUN: EASY", DifficultyText.Heading("THIS RUN", Difficulty.Easy));
            Assert.AreEqual("Best", DifficultyText.On("Best", Difficulty.Normal));
            Assert.AreEqual("Best on Hard", DifficultyText.On("Best", Difficulty.Hard));
        }
    }
}
