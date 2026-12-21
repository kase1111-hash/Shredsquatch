using NUnit.Framework;
using Shredsquatch.Player;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// The rules the controls are read by: the left stick counts as forward (tuck) or back (brake)
    /// past half way and near straight, holding a little inside; every source of tuck; and which
    /// bumper is meant.
    /// </summary>
    [TestFixture]
    public class ControlRulesTests
    {
        [Test]
        public void TheStick_TucksPastHalfWay_AndLetsGoALittleInside()
        {
            Assert.IsFalse(ControlRules.StickHold(false, 0.49f, 0f));
            Assert.IsTrue(ControlRules.StickHold(false, 0.51f, 0f));
            Assert.IsTrue(ControlRules.StickHold(true, 0.41f, 0f), "held until under 0.4");
            Assert.IsFalse(ControlRules.StickHold(true, 0.39f, 0f));
            Assert.IsFalse(ControlRules.StickHold(false, 0.45f, 0f), "and it needs the full push to come on again");
            Assert.IsFalse(ControlRules.StickHold(false, -1f, 0f), "back is not forward");
            Assert.IsFalse(ControlRules.StickHold(false, float.NaN, 0f));
        }

        [Test]
        public void AHardCarveWithTheThumbALittleForward_NeitherTucksNorBrakes()
        {
            // Full lock 30 degrees off sideways, forward or back
            float across = 0.866f, along = 0.5f;
            Assert.IsFalse(ControlRules.StickHold(false, along + 0.01f, across), "30 degrees forward of sideways");
            Assert.IsFalse(ControlRules.StickHold(false, along + 0.01f, -across));

            // 45 degrees (a full diagonal) is forward enough
            Assert.IsTrue(ControlRules.StickHold(false, 0.707f, 0.707f));

            // Once on, it holds while the thumb leans out to about 60 degrees from straight
            Assert.IsTrue(ControlRules.StickHold(true, 0.55f, 0.9f));
            Assert.IsFalse(ControlRules.StickHold(true, 0.5f, 0.9f));
        }

        [Test]
        public void Tuck_ComesFromAnySource()
        {
            Assert.AreEqual(TuckSource.None, ControlRules.Tuck(false, false, false, false));
            Assert.AreEqual(TuckSource.Forward, ControlRules.Tuck(true, false, false, false));
            Assert.AreEqual(TuckSource.Button, ControlRules.Tuck(false, true, false, false));
            Assert.AreEqual(TuckSource.Jump, ControlRules.Tuck(false, false, true, false));
            Assert.AreEqual(TuckSource.TouchStick, ControlRules.Tuck(false, false, false, true));
            Assert.AreEqual(TuckSource.Forward | TuckSource.Jump, ControlRules.Tuck(true, false, true, false));
        }

        [Test]
        public void Bumpers_TheLastPressedWinsWhenBothAreDown()
        {
            Assert.AreEqual(0, ControlRules.BumperHeld(false, false, 1));
            Assert.AreEqual(-1, ControlRules.BumperHeld(true, false, 1));
            Assert.AreEqual(1, ControlRules.BumperHeld(false, true, -1));
            Assert.AreEqual(1, ControlRules.BumperHeld(true, true, 1));
            Assert.AreEqual(-1, ControlRules.BumperHeld(true, true, -1));

            Assert.AreEqual(0, ControlRules.BumperPressed(false, false));
            Assert.AreEqual(-1, ControlRules.BumperPressed(true, false));
            Assert.AreEqual(1, ControlRules.BumperPressed(false, true));
            Assert.AreEqual(0, ControlRules.BumperPressed(true, true), "both at once mean no side");
        }
    
        [Test]
        public void TheFlipPush_IsTheTouchSticks()
        {
            Assert.AreEqual(Shredsquatch.UI.TouchPad.FlipPush, ControlRules.FlipPush,
                "the pad, the keys and the touch stick flip at the same push");
        }
    }
}
