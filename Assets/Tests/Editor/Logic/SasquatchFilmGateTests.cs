using System;
using NUnit.Framework;
using Shredsquatch.Core;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>When the credits lead on to the hunters' film: every time the game was just finished on Extreme, and never else.</summary>
    [TestFixture]
    public class SasquatchFilmGateTests
    {
        [Test]
        public void ItIsWanted_WheneverTheGameWasJustFinishedOnExtreme_AndNeverElse()
        {
            foreach (Difficulty difficulty in Enum.GetValues(typeof(Difficulty)))
            {
                Assert.IsFalse(SasquatchFilmGate.Wanted(difficulty, false), difficulty + ": nothing was finished just now");
                Assert.AreEqual(difficulty == Difficulty.Extreme, SasquatchFilmGate.Wanted(difficulty, true), difficulty.ToString());
            }
        }
    }
}
