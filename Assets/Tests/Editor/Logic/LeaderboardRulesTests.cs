using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Shredsquatch.Core;
using Shredsquatch.Progression;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>The local boards: a run is ranked, listed and pushed off among those of its own difficulty.</summary>
    [TestFixture]
    public class LeaderboardRulesTests
    {
        private static LeaderboardEntry Run(float score, Difficulty difficulty = Difficulty.Normal)
        {
            return new LeaderboardEntry { Score = score, Difficulty = difficulty };
        }

        private static float[] Scores(List<LeaderboardEntry> entries) => entries.Select(e => e.Score).ToArray();

        [Test]
        public void ARun_IsRankedAmongItsOwnDifficultys()
        {
            var entries = new List<LeaderboardEntry>();
            Assert.AreEqual(1, LeaderboardRules.Add(entries, Run(10f), 100));
            Assert.AreEqual(1, LeaderboardRules.Add(entries, Run(4f, Difficulty.Hard), 100), "the first on Hard, behind Normal's 10");
            Assert.AreEqual(2, LeaderboardRules.Add(entries, Run(7f), 100));
            Assert.AreEqual(1, LeaderboardRules.Add(entries, Run(12f), 100));
            Assert.AreEqual(2, LeaderboardRules.Add(entries, Run(3f, Difficulty.Hard), 100));
            Assert.AreEqual(3, LeaderboardRules.Add(entries, Run(10f), 100), "as good as an older one goes under it");
            CollectionAssert.AreEqual(new[] { 12f, 10f, 10f, 7f, 4f, 3f }, Scores(entries));
        }

        [Test]
        public void Top_ListsOneDifficulty_WithItsRanks()
        {
            var entries = new List<LeaderboardEntry>();
            foreach (float score in new[] { 5f, 9f, 7f }) LeaderboardRules.Add(entries, Run(score), 100);
            foreach (float score in new[] { 6f, 8f }) LeaderboardRules.Add(entries, Run(score, Difficulty.Hard), 100);

            List<LeaderboardEntry> hard = LeaderboardRules.Top(entries, Difficulty.Hard, 5);
            CollectionAssert.AreEqual(new[] { 8f, 6f }, Scores(hard));
            CollectionAssert.AreEqual(new[] { 1, 2 }, hard.Select(e => e.Rank).ToArray());
            CollectionAssert.AreEqual(new[] { 9f, 7f }, Scores(LeaderboardRules.Top(entries, Difficulty.Normal, 2)));
            Assert.AreEqual(0, LeaderboardRules.Top(entries, Difficulty.Easy, 5).Count);
            Assert.AreEqual(0, LeaderboardRules.Top(entries, Difficulty.Normal, 0).Count);
        }

        [Test]
        public void AFullBoard_PushesOffItsOwnWorstOnly()
        {
            var entries = new List<LeaderboardEntry>();
            LeaderboardRules.Add(entries, Run(1f, Difficulty.Hard), 3);
            foreach (float score in new[] { 5f, 9f, 7f }) LeaderboardRules.Add(entries, Run(score), 3);

            Assert.AreEqual(2, LeaderboardRules.Add(entries, Run(8f), 3));
            Assert.AreEqual(0, LeaderboardRules.Add(entries, Run(2f), 3), "not good enough for the board");
            CollectionAssert.AreEqual(new[] { 9f, 8f, 7f }, Scores(LeaderboardRules.Top(entries, Difficulty.Normal, 10)));
            CollectionAssert.AreEqual(new[] { 1f }, Scores(LeaderboardRules.Top(entries, Difficulty.Hard, 10)), "a worse run on Hard keeps its place");
        }

        [Test]
        public void AnEntryFromBeforeTheDifficulties_IsNormals()
        {
            var entries = new List<LeaderboardEntry> { new LeaderboardEntry { Score = 3f } };
            Assert.AreEqual(1, LeaderboardRules.Top(entries, Difficulty.Normal, 5).Count);
        }
    }
}
