using NUnit.Framework;
using Shredsquatch.Tracks;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>What the snow bike writes in the snow: one thin line straight on, a second one inside a turn, and a skid while braking.</summary>
    [TestFixture]
    public class BikeTrackTests
    {
        [Test]
        public void StraightOn_IsOneThinLine()
        {
            TrackLook bike = TrackProfile.Bike(0f, false, false, 0f);
            Assert.AreEqual(TrackKind.Groove, bike.Kind);
            Assert.AreEqual(TrackProfile.BikeWidth, bike.Width);
            Assert.Less(bike.Width, TrackProfile.Board(0f, false, false, 0f).Width);
            Assert.AreEqual(0, TrackProfile.FootSkiSide(0f, false), "both feet are up");
        }

        [Test]
        public void ATurn_PutsTheInsideFootDown()
        {
            Assert.AreEqual(1, TrackProfile.FootSkiSide(30f, false));
            Assert.AreEqual(-1, TrackProfile.FootSkiSide(-30f, false));
            Assert.AreEqual(0, TrackProfile.FootSkiSide(TrackProfile.FootSkiLean - 1f, false));
            Assert.AreNotEqual(0, TrackProfile.FootSkiSide(0f, true), "and braking");
            Assert.AreEqual(0, TrackProfile.FootSkiSide(float.NaN, false));
            Assert.Greater(TrackProfile.FootSkiOut, TrackProfile.BikeWidth, "a line of its own");
        }

        [Test]
        public void ItsKindOfMark_IsTheBoards_AndOnlyTheWidthIsNot()
        {
            foreach (float lean in new[] { 0f, 10f, 25f, -40f, 56f })
            foreach (bool braking in new[] { false, true })
            foreach (bool ice in new[] { false, true })
            {
                TrackLook board = TrackProfile.Board(lean, braking, ice, 0f), bike = TrackProfile.Bike(lean, braking, ice, 0f);
                Assert.AreEqual(board.Kind, bike.Kind);
                Assert.AreEqual(board.Strength, bike.Strength);
                Assert.LessOrEqual(bike.Width, board.Width);
            }
            Assert.AreEqual(TrackProfile.BikeSkidWidth, TrackProfile.Bike(0f, true, false, 0f).Width);
        }

        [Test]
        public void TheFootSkis_LineIsShallowerThanTheBikes_AndAScratchOnIce()
        {
            TrackLook foot = TrackProfile.FootSki(30f, false);
            Assert.AreEqual(TrackProfile.FootSkiWidth, foot.Width);
            Assert.Greater(TrackProfile.FootSki(50f, false).Strength, TrackProfile.FootSki(20f, false).Strength);
            Assert.AreEqual(TrackKind.Scratch, TrackProfile.FootSki(30f, true).Kind);
        }
    }
}
