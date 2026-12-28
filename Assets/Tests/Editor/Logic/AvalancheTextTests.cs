using System;
using System.Linq;
using NUnit.Framework;
using Shredsquatch.Core;
using Shredsquatch.UI;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>Avalanche Mode's words are right for the difficulty picked: boulders and the Sasquatch on Easy, a wall of snow on the others.</summary>
    [TestFixture]
    public class AvalancheTextTests
    {
        private static readonly Difficulty[] All = (Difficulty[])Enum.GetValues(typeof(Difficulty));

        [Test]
        public void TheModesLine_TellsOfTheWall_WhereThereIsOne()
        {
            foreach (Difficulty d in All)
            {
                string line = AvalancheText.ModeLine(d);
                Assert.AreEqual(GameModes.HasWall(GameMode.Avalanche, d), line.Contains("wall of snow"), d.ToString());
                StringAssert.Contains("oulders", line, "the rocks come on every one");
                Assert.LessOrEqual(line.Length, 77, d.ToString());
            }
            Assert.IsFalse(AvalancheText.ModeLine(Difficulty.Easy).Contains("wall"));
        }

        [Test]
        public void TheDifficultysLine_NamesNoSasquatch_WhereNoneComes()
        {
            foreach (GameMode mode in (GameMode[])Enum.GetValues(typeof(GameMode)))
            foreach (Difficulty d in All)
            {
                string line = AvalancheText.DifficultyLine(mode, d);
                if (GameModes.HasWall(mode, d)) Assert.IsFalse(line.Contains("Sasquatch"), mode + " " + d);
                else Assert.AreEqual(Difficulties.Hint(d), line, mode + " " + d);
            }
        }

        [Test]
        public void EveryLine_IsPlain()
        {
            foreach (string line in All.Select(AvalancheText.ModeLine)
                .Concat(All.Select(d => AvalancheText.DifficultyLine(GameMode.Avalanche, d)))
                .Concat(new[] { AvalancheText.MeterName, AvalancheText.SpawnTitle, AvalancheText.SpawnSubtitle }))
            {
                Assert.IsTrue(line.All(c => c >= ' ' && c <= '~'), line);
                Assert.IsFalse(line.Contains("  "), line);
            }
        }

        [Test]
        public void TheMetersHead_IsAPictureOfItsOwn()
        {
            Assert.Contains(ToySprites.AvalancheHead, ToySprites.All.ToArray());
            SpriteImage wall = ToySprites.Render(ToySprites.AvalancheHead), beast = ToySprites.Render(ToySprites.SquatchHead);
            Assert.IsNotNull(wall);
            Assert.AreEqual(beast.Width, wall.Width);
        }
    }
}
