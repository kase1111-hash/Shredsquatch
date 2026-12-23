using NUnit.Framework;
using Shredsquatch.Sasquatch;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// The stuck watch: a Sasquatch off the snow, at a position that is not a number, or making
    /// no headway while it should be running is put back behind the rider; never in its first
    /// seconds, never while stunned, and never closer than 250 m (150 m on Hard).
    /// </summary>
    [TestFixture]
    public class SasquatchStuckTests
    {
        private const float Dt = 0.05f;
        private const float Pace = 30f;

        [Test]
        public void Grace_NothingInTheFirstSeconds()
        {
            var watch = new StuckWatch();
            for (float t = Dt; t < StuckWatch.Grace - 0.01f; t += Dt)
            {
                Assert.IsFalse(watch.Tick(Dt, 0f, 300f, 0f, 0f, 0f, Pace), "at " + t + " s, 300 m up");
            }
        }

        [Test]
        public void OffTheSnow_Fires()
        {
            var watch = new StuckWatch();
            Assert.IsFalse(Run(watch, 4f, 24f, Pace * Dt), "24 m up is still on the snow");
            watch.Restart();
            Assert.IsTrue(Run(watch, 4f, 26f, Pace * Dt), "26 m up is off it");
            watch.Restart();
            Assert.IsTrue(Run(watch, 4f, -26f, Pace * Dt), "26 m under it too");
        }

        [Test]
        public void NotANumber_FiresAtOnce()
        {
            var watch = new StuckWatch();
            Assert.IsTrue(watch.Tick(Dt, float.NaN, 0f, 0f, 0f, 0f, Pace));
            Assert.IsTrue(watch.Tick(Dt, 0f, 0f, float.PositiveInfinity, 0f, 0f, Pace));
        }

        [Test]
        public void NoHeadway_Fires_SomeHeadwayDoesNot_StunnedNever()
        {
            var watch = new StuckWatch();
            float fired = FirstFire(watch, 0f, Pace, 20f);
            Assert.AreEqual(StuckWatch.Grace + StuckWatch.Window, fired, 0.06f, "blocked, it is put back at 7 s");

            watch.Restart();
            Assert.AreEqual(-1f, FirstFire(watch, 0.3f * Pace * Dt, Pace, 20f), "30 % headway is running, not stuck");

            watch.Restart();
            Assert.AreEqual(-1f, FirstFire(watch, 0f, 0f, 20f), "stunned, it stands still and is left alone");
            watch.Restart();
            Assert.AreEqual(-1f, FirstFire(watch, 0f, StuckWatch.MinPace - 0.1f, 20f));
        }

        [Test]
        public void AfterAFire_TheNextWaitsForTheGrace()
        {
            var watch = new StuckWatch();
            Assert.IsTrue(watch.Tick(Dt, float.NaN, 0f, 0f, 0f, 0f, Pace));
            for (float t = Dt; t < StuckWatch.Grace - 0.01f; t += Dt)
            {
                Assert.IsFalse(watch.Tick(Dt, 0f, 300f, 0f, 0f, 0f, Pace), "at " + t + " s after a put-back");
            }
        }

        [Test]
        public void PutBackGap_IsHeldToItsRange()
        {
            Assert.AreEqual(250f, StuckWatch.PutBackGap(100f));
            Assert.AreEqual(400f, StuckWatch.PutBackGap(400f));
            Assert.AreEqual(950f, StuckWatch.PutBackGap(2000f));
            Assert.AreEqual(250f, StuckWatch.PutBackGap(float.NaN));
            Assert.Less(StuckWatch.PutBackGap(1e9f), ChaseRules.EscapeGap, "a put-back never counts as an escape");

            Assert.AreEqual(150f, StuckWatch.PutBackGap(100f, ChaseTuning.Hard), "on Hard it runs that close");
            Assert.AreEqual(200f, StuckWatch.PutBackGap(200f, ChaseTuning.Hard));
            Assert.AreEqual(250f, StuckWatch.PutBackGap(100f, ChaseTuning.Easy));
        }

        private static bool Run(StuckWatch watch, float seconds, float height, float moved)
        {
            for (float t = 0f; t < seconds; t += Dt)
            {
                if (watch.Tick(Dt, 0f, height, 0f, 0f, moved, Pace)) return true;
            }
            return false;
        }

        private static float FirstFire(StuckWatch watch, float moved, float pace, float seconds)
        {
            int steps = (int)(seconds / Dt);
            for (int i = 1; i <= steps; i++)
            {
                if (watch.Tick(Dt, 0f, 0f, 0f, 0f, moved, pace)) return i * Dt;
            }
            return -1f;
        }
    }
}
