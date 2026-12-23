using System;
using System.IO;
using NUnit.Framework;
using Shredsquatch.Core;
using Shredsquatch.Wildlife;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// The race against the ghost opens when the coffee has ended a run, and until then nothing in the
    /// game or its papers lets on that there is one.
    /// </summary>
    [TestFixture]
    public class GhostSecrecyTests
    {
        private static readonly GameMode[] Order = { GameMode.Standard, GameMode.Avalanche, GameMode.Storm, GameMode.Ghost, GameMode.Rescue };

        [Test]
        public void Title_DoesNotNameTheMode_UntilItIsOpen()
        {
            var progress = new PlayerProgress();
            Assert.IsFalse(GameModes.IsListed(GameMode.Ghost, progress));
            Assert.IsFalse(GameModes.IsListed(GameMode.Ghost, null));
            Assert.IsTrue(GameModes.IsListed(GameMode.Storm, progress), "a locked mode of the others is listed");

            foreach (int direction in new[] { 1, -1 })
            {
                GameMode mode = GameMode.Standard;
                for (int i = 0; i < 3 * (Order.Length - 1); i++)
                {
                    mode = GameModes.Next(Order, mode, direction, progress);
                    Assert.AreNotEqual(GameMode.Ghost, mode);
                }
                Assert.AreEqual(GameMode.Standard, mode, "it still goes round");
            }

            progress.GhostModeUnlocked = true;
            Assert.AreEqual(GameMode.Ghost, GameModes.Next(Order, GameMode.Rescue, -1, progress));
            Assert.AreEqual(GameMode.Ghost, GameModes.Next(Order, GameMode.Storm, 1, progress));
            Assert.AreEqual(GameMode.Rescue, GameModes.Next(Order, GameMode.Ghost, 1, progress));
        }

        [Test]
        public void OnlyTheCoffeeOpensIt_AndSaysSoOnce()
        {
            var progress = new PlayerProgress();
            foreach (RunEndReason reason in Enum.GetValues(typeof(RunEndReason)))
            {
                if (reason == RunEndReason.Coffee) continue;
                RunResult result = progress.RecordRun(new RunStats { Distance = 120f, TrickScore = 900000 }, reason);
                Assert.IsFalse(progress.GhostModeUnlocked, reason.ToString());
                foreach (string line in result.Unlocks) StringAssert.DoesNotContain("host", line);
            }

            RunResult won = progress.RecordRun(new RunStats { Distance = 100f }, RunEndReason.Coffee);
            Assert.IsTrue(progress.GhostModeUnlocked);
            CollectionAssert.Contains(won.Unlocks, PlayerProgress.GhostUnlock);
            Assert.IsTrue(progress.IsModeUnlocked(GameMode.Ghost));

            RunResult again = progress.RecordRun(new RunStats { Distance = 101f }, RunEndReason.Coffee);
            CollectionAssert.DoesNotContain(again.Unlocks, PlayerProgress.GhostUnlock);
        }

        [Test]
        public void ModeOfALaterVersion_IsLocked()
        {
            Assert.IsFalse(new PlayerProgress().IsModeUnlocked((GameMode)99));
            Assert.IsTrue(new PlayerProgress().IsModeUnlocked(GameMode.Standard));
        }

        [Test]
        public void Papers_DoNotMentionIt()
        {
            foreach (string name in new[] { "README.md", "CHANGELOG.md" })
            {
                string file = Find(name);
                if (file == null) Assert.Ignore(name + " is not beside the tests");
                StringAssert.DoesNotContain("ghost", File.ReadAllText(file).ToLowerInvariant(), name);
            }
        }

        [Test]
        public void Bears_RunInTheRaceToo_AndNotInAStorm()
        {
            Assert.AreEqual(Call(GameMode.Standard), Call(GameMode.Ghost));
            Assert.AreNotEqual(BearCall.Wait, Call(GameMode.Ghost));
            Assert.AreEqual(BearCall.Wait, Call(GameMode.Storm));
            Assert.AreEqual(BearCall.Wait, Call(GameMode.Avalanche));
        }

        private static BearCall Call(GameMode mode)
        {
            var schedule = new BearSchedule(7);
            return schedule.Check(schedule.NextZ + 1f, mode, float.MaxValue, false, false);
        }

        private static string Find(string name)
        {
            for (var at = new DirectoryInfo(AppContext.BaseDirectory); at != null; at = at.Parent)
            {
                string file = Path.Combine(at.FullName, name);
                if (File.Exists(file) && Directory.Exists(Path.Combine(at.FullName, "Assets"))) return file;
            }
            return null;
        }
    }
}
