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
            Assert.AreEqual(5, (int)GameMode.DogSled);
            Assert.AreEqual(6, Enum.GetValues(typeof(GameMode)).Length);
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
                Assert.AreEqual(mode != GameMode.Rescue && mode != GameMode.DogSled, GameModes.CountsForBests(mode), mode.ToString());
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
                    // An avalanche's wall of snow takes its place, but on Easy; whatever chases can end the run
                    bool wall = mode == GameMode.Avalanche && difficulty != Difficulty.Easy;
                    bool chased = mode != GameMode.DogSled && (mode != GameMode.Rescue || hard);
                    Assert.AreEqual(wall, GameModes.HasWall(mode, difficulty), mode + " " + difficulty);
                    Assert.AreEqual(chased && !wall, GameModes.HasSasquatch(mode, difficulty), mode + " " + difficulty);
                    Assert.AreEqual(chased, GameModes.HasChaser(mode, difficulty), mode + " " + difficulty);

                    // The couloir's rocks: on the mountain alone, and in a rescue from Hard on
                    bool rocks = GameModes.IsMountain(mode) || (mode == GameMode.Rescue && hard);
                    Assert.AreEqual(rocks, GameModes.HasRockfall(mode, difficulty), mode + " " + difficulty);

                    // The ice river's icicles: everywhere, and in a rescue from Hard on
                    Assert.AreEqual(mode != GameMode.DogSled && (mode != GameMode.Rescue || hard), GameModes.HasIcicles(mode, difficulty), mode + " " + difficulty);

                    // Nobody stops for a coffee in a dogsled race, and no car is on its way
                    Assert.AreEqual(mode != GameMode.DogSled, GameModes.HasStops(mode));
                    Assert.AreEqual(mode != GameMode.DogSled, GameModes.HasTraffic(mode));
                }
            }
        }

        [Test]
        public void TheDogsleds_OpenByTheirStoryAlone_OneStepAfterTheOther()
        {
            var progress = new PlayerProgress();
            progress.CheckUnlocks(1000f);
            Assert.IsFalse(progress.IsModeUnlocked(GameMode.DogSled));
            Assert.IsFalse(GameModes.IsListed(GameMode.DogSled, progress), "not named before it is open");
            foreach (DistanceUnlock unlock in PlayerProgress.Unlocks) StringAssert.DoesNotContain("sled", unlock.Description);

            Assert.IsFalse(progress.TellDogStory(DogStorySteps.Found), "nobody has told of it yet");
            Assert.IsTrue(progress.TellDogStory(DogStorySteps.Told));
            Assert.IsFalse(progress.TellDogStory(DogStorySteps.Told));
            Assert.IsFalse(progress.IsModeUnlocked(GameMode.DogSled));
            Assert.IsTrue(progress.TellDogStory(DogStorySteps.Found));
            Assert.IsTrue(progress.IsModeUnlocked(GameMode.DogSled));
            Assert.IsTrue(GameModes.IsListed(GameMode.DogSled, progress));
            Assert.IsFalse(progress.TellDogStory(3));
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
