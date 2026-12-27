using NUnit.Framework;
using Shredsquatch.Player;
using Shredsquatch.UI;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// What the hazard panels say: an arrow the one way round a danger is never under the danger's name, and
    /// the crevasses' call is steady from frame to frame (CrevasseCall).
    /// </summary>
    [TestFixture]
    public class HazardWarningTests
    {
        private const float Frame = 1f / 60f;

        [Test]
        public void AnArrowTheOneWay_SaysToGoThatWay_AndAnAlarmNamesTheDanger()
        {
            Assert.AreEqual("GO LEFT", HazardText.Label("CREVASSE", true, false, true));
            Assert.AreEqual("GO RIGHT", HazardText.Label("CREVASSE", false, true, true));
            Assert.AreEqual("CREVASSE", HazardText.Label("CREVASSE", true, false, false));
            Assert.AreEqual("CREVASSE", HazardText.Label("CREVASSE", true, true, false));
            Assert.AreEqual("ROCKFALL", HazardText.Label("ROCKFALL", true, true, true), "either way will do");
        }

        private static CrevasseWarning Ahead() => new CrevasseWarning { OnLine = true, Distance = 20 };
        private static CrevasseWarning Beside(bool left) => new CrevasseWarning { Left = left, Right = !left };

        [Test]
        public void DeadAhead_TheArrowPointsTheQuickerWay()
        {
            var call = new CrevasseCall();
            call.Update(10f, Ahead(), 5);
            Assert.IsTrue(call.Left && !call.Right && call.Arrows, "its middle is to the right: left");
            call.Reset();
            call.Update(10f, Ahead(), -0.5);
            Assert.IsTrue(call.Right && !call.Left && call.Arrows);
        }

        [Test]
        public void Beside_APlainAlarmOnItsSide()
        {
            var call = new CrevasseCall();
            call.Update(10f, Beside(false), 0);
            Assert.IsTrue(call.Right && !call.Left && !call.Arrows);
            call.Update(10f + Frame, new CrevasseWarning(), 0);
            Assert.IsFalse(call.Any);
        }

        [Test]
        public void ALineDownTheMiddle_NeverSwaysTheArrow()
        {
            var call = new CrevasseCall();
            for (int i = 0; i < 300; i++)
            {
                call.Update(5f + i * Frame, Ahead(), i % 2 == 0 ? 1.5 : -1.5);
                Assert.IsTrue(call.Left && !call.Right && call.Arrows, "frame " + i);
            }
        }

        [Test]
        public void ItTurnsForAClearlyQuickerWay_ButNotWithinHalfASecond()
        {
            var call = new CrevasseCall();
            float turnedAt = -1f;
            for (int i = 0; i < 120; i++)
            {
                float now = 5f + i * Frame;
                call.Update(now, Ahead(), i == 0 ? 4 : -9);
                Assert.AreNotEqual(call.Left, call.Right, "one way at a time");
                if (call.Right && turnedAt < 0f) turnedAt = now - 5f;
            }
            Assert.AreEqual(CrevasseCall.HoldSeconds, turnedAt, 2f * Frame);
        }

        [Test]
        public void ArrowAndAlarmTakingTurns_NeverChangeASidesMeaningWithinHalfASecond()
        {
            // A line that grazes one hole's edge with another beside it: dead ahead, beside, dead ahead...
            var call = new CrevasseCall();
            int side = 0;
            float since = -1f;
            for (int i = 0; i < 600; i++)
            {
                float now = 5f + i * Frame;
                bool ahead = i / 4 % 2 == 0;
                call.Update(now, ahead ? Ahead() : Beside(true), ahead ? 3 : 0);
                if (!call.Left) continue;
                int says = call.Arrows ? 1 : -1;
                if (says != side && side != 0) Assert.GreaterOrEqual(now - since, CrevasseCall.HoldSeconds - 2f * Frame, "frame " + i);
                if (says != side) since = now;
                side = says;
            }
            Assert.AreNotEqual(0, side);
        }

        [Test]
        public void TheNextOne_IsCalledAfresh()
        {
            var call = new CrevasseCall();
            call.Update(5f, Ahead(), 4);
            Assert.IsTrue(call.Left);

            // Nothing asked between the ice fields
            call.Update(60f, Ahead(), -1);
            Assert.IsTrue(call.Right && !call.Left, "a small lead is enough for a new one");
            call.Update(120f, Beside(false), 0);
            Assert.IsTrue(call.Right && !call.Arrows, "and its side is alarmed");
        }
    }
}
