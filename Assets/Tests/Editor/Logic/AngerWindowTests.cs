using System;
using NUnit.Framework;
using Shredsquatch.Core;
using Shredsquatch.Sasquatch;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// The Sasquatch's temper: five seconds from the last hit, never more, never faster than once angry, and
    /// never past what the chase lets it run at that distance.
    /// </summary>
    [TestFixture]
    public class AngerWindowTests
    {
        private const float Frame = 1f / 60f;

        private static void Wait(AngerWindow anger, float seconds)
        {
            for (float t = 0f; t < seconds - 1e-4f; t += Frame) anger.Tick(Frame);
        }

        [Test]
        public void ItLastsFiveSeconds_AndAnotherHitStartsThemOver()
        {
            var anger = new AngerWindow();
            Assert.IsFalse(anger.On);
            Assert.IsTrue(anger.Start(), "it roars");
            Assert.IsTrue(anger.On);
            Wait(anger, 4.9f);
            Assert.IsTrue(anger.On);
            Wait(anger, 0.2f);
            Assert.IsFalse(anger.On);

            anger.Start();
            Wait(anger, 4f);
            anger.Start();
            Assert.AreEqual(AngerWindow.Seconds, anger.Left, 1e-4f, "over again, not on top");
            anger.Start();
            Assert.AreEqual(AngerWindow.Seconds, anger.Left, 1e-4f);
            Wait(anger, 4.9f);
            Assert.IsTrue(anger.On);
            Wait(anger, 0.2f);
            Assert.IsFalse(anger.On);
        }

        [Test]
        public void ManyHits_DoNotMakeItStammer()
        {
            var anger = new AngerWindow();
            int roars = 0;
            for (int i = 0; i < 60 * 10; i++)
            {
                if (i % 12 == 0 && anger.Start()) roars++;
                anger.Tick(Frame);
            }
            Assert.That(roars, Is.InRange(3, 4), "one every " + AngerWindow.RoarEvery + " s");

            anger.Clear();
            Assert.IsFalse(anger.On);
            Assert.IsTrue(anger.Start(), "the next one has its roar at once");
        }

        [Test]
        public void ItsPace_IsATwelfthMore_OnceHoweverOftenHit()
        {
            var anger = new AngerWindow();
            Assert.AreEqual(30f, anger.Hurry(30f, 58f), 1e-4f);
            anger.Start();
            anger.Start();
            Assert.AreEqual(33.6f, anger.Hurry(30f, 58f), 1e-3f);
            Assert.AreEqual(40f, anger.Hurry(38f, 40f), 1e-4f, "held to the most it may run");
            Assert.AreEqual(41f, anger.Hurry(41f, 40f), 1e-4f, "never slower for it");
            Assert.AreEqual(0f, anger.Hurry(0f, 58f));
        }

        [Test]
        public void NoDifficulty_NoDistance_LetsItPastTheChasesOwnTop()
        {
            var anger = new AngerWindow();
            anger.Start();
            foreach (Difficulty difficulty in Enum.GetValues(typeof(Difficulty)))
            {
                ChaseTuning tuning = ChaseTuning.For(difficulty);
                for (float km = 1f; km < 80f; km += 3f)
                {
                    foreach (float gap in new[] { 5f, 60f, 200f, 500f, 900f })
                    {
                        foreach (float grade in new[] { 0.1f, 0.3f, 0.6f })
                        {
                            float pace = ChaseRules.Pace(km, 2, gap, false, grade, tuning);
                            float angry = anger.Hurry(pace, ChaseRules.TopPace(km));
                            Assert.GreaterOrEqual(angry, pace);
                            Assert.LessOrEqual(angry, ChaseRules.MaxPace + 1e-3f);
                            Assert.LessOrEqual(angry, Math.Max(pace, ChaseRules.TopPace(km)) + 1e-3f, difficulty + " at " + km);
                        }
                    }
                }
            }
        }
    }
}
