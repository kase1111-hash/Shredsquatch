using System;
using System.Collections.Generic;
using NUnit.Framework;
using Shredsquatch.Core;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// The pad's rumble (RumbleMixer): a crash is felt over the chase's hum and the hum comes back after it, and a
    /// browser's pad gets few calls, no gaps between them and one stop.
    /// </summary>
    [TestFixture]
    public class RumbleMixerTests
    {
        private const float Dt = 1f / 60f;

        // A browser's pad: each effect takes the place of the last and ends by itself
        private sealed class Pad
        {
            public readonly List<(float Low, float High, float Seconds)> Played = new List<(float, float, float)>();
            public int Stops;
            private float _low, _high, _left;

            public float Low => _left > 1e-4f ? _low : 0f;
            public float High => _left > 1e-4f ? _high : 0f;

            public void Frame(RumbleMixer mixer, float dt)
            {
                _left -= dt;
                RumbleCall call = mixer.NextEffect(out float low, out float high, out float seconds);
                if (call == RumbleCall.None) return;
                (_low, _high, _left) = call == RumbleCall.Play ? (low, high, seconds) : (0f, 0f, 0f);
                if (call == RumbleCall.Stop) Stops++;
                else Played.Add((low, high, seconds));
            }
        }

        [Test]
        public void ACrash_IsFeltOverTheChase_AndTheChaseComesBackAfterIt()
        {
            foreach (float dt in new[] { 1f / 30f, Dt, 1f / 144f })
            {
                var mixer = new RumbleMixer();
                var pad = new Pad();
                int frames = (int)(2f / dt), crash = (int)(0.5f / dt);
                for (int i = 0; i < frames; i++)
                {
                    mixer.Tick(dt);
                    mixer.Chase(0.3f);
                    if (i == crash) mixer.Shoot(0.8f, 1f, 0.5f);
                    pad.Frame(mixer, dt);

                    float since = (i - crash) * dt;
                    bool crashing = i >= crash && since < 0.5f - dt;
                    bool settled = i < crash || since > 0.5f + dt;
                    if (!crashing && !settled) continue;
                    Assert.AreEqual(crashing ? 0.8f : 0.3f, mixer.Low, $"{since} s after the crash");
                    Assert.AreEqual(crashing ? 1f : 0f, mixer.High);
                    Assert.AreEqual(mixer.Low, pad.Low, $"the browser's pad, {since} s after the crash at {1f / dt} frames a second");
                    Assert.AreEqual(mixer.High, pad.High);
                }
                Assert.AreEqual(0, pad.Stops, "no silence in between");
                Assert.AreEqual(1, pad.Played.FindAll(p => p.High == 1f).Count, "a crash is one call");
            }
        }

        [Test]
        public void TheLouderWins_MotorByMotor()
        {
            var mixer = new RumbleMixer();
            mixer.Chase(0.5f);
            mixer.Shoot(0.2f, 0.4f, 0.3f);
            Assert.AreEqual((0.5f, 0.4f), (mixer.Low, mixer.High));
            mixer.Shoot(0.8f, 0.1f, 0.1f);
            Assert.AreEqual((0.8f, 0.4f), (mixer.Low, mixer.High), "a crackle does not cut the one before it short");
            mixer.Tick(0.15f);
            Assert.AreEqual((0.5f, 0.4f), (mixer.Low, mixer.High));
        }

        [Test]
        public void ALongChase_CostsTheBrowserFiveCallsASecond_WithoutAGap()
        {
            var mixer = new RumbleMixer();
            var pad = new Pad();
            for (int i = 0; i < 600; i++)
            {
                mixer.Tick(Dt);
                mixer.Chase(0.1f + 0.4f * i / 600f);      // closing in: another level every frame
                pad.Frame(mixer, Dt);
                Assert.Greater(pad.Low, 0f, "frame " + i);
                Assert.AreEqual(mixer.Low, pad.Low, 0.02f);
            }
            Assert.That(pad.Played.Count, Is.InRange(45, 55));

            // It is gone, and tells nobody
            for (int i = 0; i < 60; i++)
            {
                mixer.Tick(Dt);
                pad.Frame(mixer, Dt);
            }
            Assert.AreEqual(0f, mixer.Low);
            Assert.LessOrEqual(pad.Stops, 1);
            Assert.That(pad.Played.Count, Is.InRange(45, 57));
        }

        [Test]
        public void TheEndOfTheChase_StopsTheHumAtOnce_AndLeavesAShotAlone()
        {
            var mixer = new RumbleMixer();
            var pad = new Pad();
            mixer.Chase(0.5f);
            pad.Frame(mixer, Dt);
            mixer.Chase(0f);
            pad.Frame(mixer, Dt);
            Assert.AreEqual(1, pad.Stops);
            pad.Frame(mixer, Dt);
            Assert.AreEqual(1, pad.Stops, "said once");

            mixer.Chase(0.5f);
            mixer.Shoot(0.2f, 1f, 1f);
            pad.Frame(mixer, Dt);
            Assert.AreEqual((0.5f, 1f), (pad.Low, pad.High));
            mixer.Chase(0f);
            pad.Frame(mixer, Dt);
            Assert.AreEqual((0.2f, 1f), (pad.Low, pad.High), "what is left of it is the shot's own");
        }

        [Test]
        public void AShot_IsOneCall_AndNeedsNoStop()
        {
            var mixer = new RumbleMixer();
            var pad = new Pad();
            mixer.Shoot(1f, 1f, 1f);
            for (int i = 0; i < 90; i++)
            {
                pad.Frame(mixer, Dt);
                mixer.Tick(Dt);
            }
            Assert.AreEqual(1, pad.Played.Count);
            Assert.AreEqual(1f, pad.Played[0].Seconds, 1e-5f);
            Assert.AreEqual(0, pad.Stops, "it ran out by itself");
            Assert.AreEqual(0f, mixer.High);
        }

        [Test]
        public void Clear_StopsWhatRuns_Once()
        {
            var mixer = new RumbleMixer();
            var pad = new Pad();
            mixer.Clear();
            pad.Frame(mixer, Dt);
            Assert.AreEqual(0, pad.Stops, "nothing to stop");
            Assert.IsFalse(mixer.TakeChange(out _, out _), "nothing to tell");

            mixer.Chase(0.4f);
            mixer.Shoot(1f, 1f, 1f);
            pad.Frame(mixer, Dt);
            mixer.Clear();
            for (int i = 0; i < 60; i++)
            {
                pad.Frame(mixer, Dt);
                mixer.Tick(Dt);
            }
            Assert.AreEqual(1, pad.Stops);
            Assert.AreEqual(1, pad.Played.Count);
        }

        [Test]
        public void APadThatRunsOn_IsToldOfChangesOnly_AndAnotherPadFromTheStart()
        {
            var mixer = new RumbleMixer();
            mixer.Shoot(0.8f, 1f, 0.5f);
            Assert.IsTrue(mixer.TakeChange(out float low, out float high));
            Assert.AreEqual((0.8f, 1f), (low, high));
            mixer.Tick(0.2f);
            Assert.IsFalse(mixer.TakeChange(out _, out _));

            mixer.Forget();
            Assert.IsTrue(mixer.TakeChange(out _, out _), "the new pad takes over");
            mixer.Tick(0.4f);
            Assert.IsTrue(mixer.TakeChange(out low, out high));
            Assert.AreEqual((0f, 0f), (low, high), "and is told to stop");
        }

        [Test]
        public void OddNumbers_AreOff_OrFull()
        {
            var mixer = new RumbleMixer();
            mixer.Shoot(float.NaN, -1f, 1f);
            mixer.Shoot(1f, 1f, 0f);
            mixer.Shoot(1f, 1f, float.NaN);
            mixer.Chase(float.NaN);
            mixer.Tick(float.NaN);
            Assert.AreEqual((0f, 0f), (mixer.Low, mixer.High));
            mixer.Shoot(5f, 0.1f, 1f);
            Assert.AreEqual(1f, mixer.Low);

            for (int i = 0; i < 100; i++) mixer.Shoot(0.3f, 0.3f, 0.5f);
            Assert.AreEqual(1f, mixer.Low, "the longest is not the one that makes room");

            // A hitch is not the end of the chase
            mixer.Clear();
            mixer.Chase(0.4f);
            mixer.Tick(2f);
            Assert.AreEqual(0.4f, mixer.Low);
        }
    }
}
