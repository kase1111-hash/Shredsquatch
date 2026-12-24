using NUnit.Framework;
using Shredsquatch.Core;

namespace Shredsquatch.Tests.Editor.Logic
{
    /// <summary>The difficulties: their saved numbers, their order on the title and what they change.</summary>
    public class DifficultyTests
    {
        [Test]
        public void Numbers_AreFixed_AndAnOldSaveIsNormal()
        {
            Assert.AreEqual(0, (int)Difficulty.Normal);
            Assert.AreEqual(1, (int)Difficulty.Easy);
            Assert.AreEqual(2, (int)Difficulty.Hard);
            Assert.AreEqual(Difficulty.Normal, default(Difficulty));
        }

        [Test]
        public void Order_ListsEveryDifficulty_EasiestFirst()
        {
            // All but Extreme, which the title does not step to yet
            Assert.AreEqual(System.Enum.GetValues(typeof(Difficulty)).Length - 1, Difficulties.Order.Length);
            CollectionAssert.AreEqual(new[] { Difficulty.Easy, Difficulty.Normal, Difficulty.Hard }, Difficulties.Order);
        }

        [Test]
        public void Next_StepsBothWays_AndWrapsRound()
        {
            Assert.AreEqual(Difficulty.Hard, Difficulties.Next(Difficulty.Normal, 1));
            Assert.AreEqual(Difficulty.Easy, Difficulties.Next(Difficulty.Hard, 1));
            Assert.AreEqual(Difficulty.Easy, Difficulties.Next(Difficulty.Normal, -1));
            Assert.AreEqual(Difficulty.Hard, Difficulties.Next(Difficulty.Easy, -1));
        }

        [TestCase(-1)]
        [TestCase(3)]
        [TestCase(99)]
        public void Resolve_AnUnknownNumber_IsNormal(int saved)
        {
            Assert.AreEqual(Difficulty.Normal, Difficulties.Resolve(saved));
        }

        [Test]
        public void EachHasItsOwnWords_ForTheTitle()
        {
            var said = new System.Collections.Generic.HashSet<string>();
            foreach (Difficulty difficulty in Difficulties.Order)
            {
                Assert.IsTrue(said.Add(Difficulties.Hint(difficulty)), difficulty.ToString());
                Assert.IsTrue(said.Add(Difficulties.Name(difficulty)), difficulty.ToString());
            }
        }

        [Test]
        public void OnlyEasy_ForgivesTricks()
        {
            Assert.IsTrue(Difficulties.TricksCannotWreck(Difficulty.Easy));
            Assert.IsFalse(Difficulties.TricksCannotWreck(Difficulty.Normal));
            Assert.IsFalse(Difficulties.TricksCannotWreck(Difficulty.Hard));
        }
    }
}
