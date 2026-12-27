using NUnit.Framework;
using Shredsquatch.Progression;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>A close call: the rider gets away from a near Sasquatch by riding, not because it holds back.</summary>
    [TestFixture]
    public class CloseCallWatchTests
    {
        [Test]
        public void FromNearToFar_IsOneCloseCall()
        {
            var watch = new CloseCallWatch();
            Assert.IsFalse(watch.Step(320f, false), "never near");
            Assert.IsFalse(watch.Step(140f, false));
            Assert.IsFalse(watch.Step(200f, false));
            Assert.IsFalse(watch.Step(300f, false));
            Assert.IsTrue(watch.Step(301f, false));
            Assert.IsFalse(watch.Step(310f, false), "once");

            watch.Step(100f, false);
            watch.Clear();
            Assert.IsFalse(watch.Step(400f, false), "another run");
        }

        [Test]
        public void AGapItLeavesByItself_IsNone()
        {
            var watch = new CloseCallWatch();
            watch.Step(70f, true);
            for (float gap = 70f; gap < 340f; gap += 2f) Assert.IsFalse(watch.Step(gap, true), "at " + gap);

            // Near again, and this time the rider outran it while it ran all it could
            watch.Step(120f, true);
            for (float gap = 150f; gap <= 300f; gap += 2f) Assert.IsFalse(watch.Step(gap, false));
            Assert.IsTrue(watch.Step(302f, false));
        }
    }
}
