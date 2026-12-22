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
