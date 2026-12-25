using System;
using NUnit.Framework;
using Shredsquatch.Core;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>The modes' numbers (they are saved), which of them are the mountain alone, and what opens each.</summary>
    [TestFixture]
    public class GameModesTests
    {
        [Test]
        public void Numbers_AreFixed()
        {
            Assert.AreEqual(0, (int)GameMode.Standard);
            Assert.AreEqual(1, (int)GameMode.Avalanche);
            Assert.AreEqual(2, (int)GameMode.Storm);
            Assert.AreEqual(3, (int)GameMode.Ghost);
            Assert.AreEqual(4, (int)GameMode.Rescue);
            Assert.AreEqual(5, Enum.GetValues(typeof(GameMode)).Length);
        }

        [Test]
        public void Mountain_IsTheModesWithoutAnAvalancheOrAStorm()
        {
            foreach (GameMode mode in Enum.GetValues(typeof(GameMode)))
            {
                Assert.AreEqual(mode == GameMode.Standard || mode == GameMode.Ghost, GameModes.IsMountain(mode), mode.ToString());
            }
        }

        [Test]
        public void Rescue_IsOpenFromTheStart_AndFeedsNoOtherModesBests()
        {
            Assert.IsTrue(new PlayerProgress().IsModeUnlocked(GameMode.Rescue));
            foreach (GameMode mode in Enum.GetValues(typeof(GameMode)))
            {
                Assert.AreEqual(mode != GameMode.Rescue, GameModes.CountsForBests(mode), mode.ToString());
            }
        }

        [Test]
        public void TheSasquatch_LeavesARescueAlone_ExceptFromHardOn()
        {
            foreach (GameMode mode in Enum.GetValues(typeof(GameMode)))
            {
                foreach (Difficulty difficulty in Difficulties.Order)
                {
                    bool hard = difficulty == Difficulty.Hard || difficulty == Difficulty.Extreme;
                    bool chased = mode != GameMode.Rescue || hard;
                    Assert.AreEqual(chased, GameModes.HasSasquatch(mode, difficulty), mode + " " + difficulty);

                    // The couloir's rocks: on the mountain alone, and in a rescue from Hard on
                    bool rocks = GameModes.IsMountain(mode) || (mode == GameMode.Rescue && hard);
                    Assert.AreEqual(rocks, GameModes.HasRockfall(mode, difficulty), mode + " " + difficulty);

                    // The ice river's icicles: everywhere, and in a rescue from Hard on
                    Assert.AreEqual(mode != GameMode.Rescue || hard, GameModes.HasIcicles(mode, difficulty), mode + " " + difficulty);
                }
            }
        }

        [Test]
        public void Ghost_OpensByItsFlagAlone()
        {
            var progress = new PlayerProgress();
            Assert.IsFalse(progress.IsModeUnlocked(GameMode.Ghost));

            // No distance opens it, and no list of rewards names it
            progress.CheckUnlocks(1000f);
            Assert.IsFalse(progress.IsModeUnlocked(GameMode.Ghost));
            foreach (DistanceUnlock unlock in PlayerProgress.Unlocks) StringAssert.DoesNotContain("host", unlock.Description);

            progress.GhostModeUnlocked = true;
            Assert.IsTrue(progress.IsModeUnlocked(GameMode.Ghost));
            Assert.IsTrue(progress.IsModeUnlocked(GameMode.Standard));
        }
    }
}
