using NUnit.Framework;
using Shredsquatch.UI;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>How the results' news lines are picked: in priority order, nulls skipped, two at most.</summary>
    [TestFixture]
    public class ResultsNewsPickTests
    {
        [Test]
        public void Picks_InOrder_SkippingNulls_TwoAtMost()
        {
            var picked = new string[ResultsNews.MaxNewsLines];
            Assert.AreEqual(2, ResultsNews.Pick(new[] { "chase", null, "slalom", "mug" }, picked));
            Assert.AreEqual(new[] { "chase", "slalom" }, picked);

            Assert.AreEqual(1, ResultsNews.Pick(new string[] { null, null, null, "mug" }, picked));
            Assert.AreEqual("mug", picked[0]);
            Assert.IsNull(picked[1], "what was there before is cleared");

            Assert.AreEqual(0, ResultsNews.Pick(new string[4], picked));
            Assert.AreEqual(0, ResultsNews.Pick(null, picked));
            Assert.AreEqual(0, ResultsNews.Pick(new[] { "a" }, null));
        }

        [Test]
        public void BearsAndMugsAlone_ReadAsBefore()
        {
            var picked = new string[ResultsNews.MaxNewsLines];
            int lines = ResultsNews.Pick(new[] { null, "Tagged a bear!", null, "Mugged the business mogul!" }, picked);
            Assert.AreEqual(2, lines);
            Assert.AreEqual("Tagged a bear!", picked[0]);
            Assert.AreEqual("Mugged the business mogul!", picked[1]);
            Assert.AreEqual(2, ResultsNews.ShownAchievements(lines));
        }

        [Test]
        public void ShownAchievements_NeverUnderTwo()
        {
            var picked = new string[ResultsNews.MaxNewsLines];
            string[] all = { "a", "b", "c", "d" };
            for (int n = 0; n <= all.Length; n++)
            {
                var candidates = new string[4];
                for (int i = 0; i < n; i++) candidates[i] = all[i];
                Assert.GreaterOrEqual(ResultsNews.ShownAchievements(ResultsNews.Pick(candidates, picked)), 2);
            }
        }
    }
}
