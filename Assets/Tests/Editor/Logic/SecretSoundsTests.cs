using System;
using NUnit.Framework;
using Shredsquatch.Audio;
using Shredsquatch.Audio.Synth;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>The jingle climbs and holds, the splat is a slap, the slip whistles upward: measured, since nobody listens here.</summary>
    [TestFixture]
    public class SecretSoundsTests
    {
        /// <summary>The strongest pitch (Hz) in a stretch of a sound.</summary>
        private static double Pitch(float[] samples, float at, float seconds, double low, double high)
        {
            int start = (int)(at * SoundSynth.SampleRate);
            int count = (int)(seconds * SoundSynth.SampleRate);
            double best = 0.0, bestHz = 0.0;
            for (double hz = low; hz <= high; hz *= 1.02)
            {
                double re = 0.0, im = 0.0;
                for (int i = 0; i < count; i++)
                {
                    double window = 0.5 - 0.5 * Math.Cos(2.0 * Math.PI * i / count);
                    double angle = 2.0 * Math.PI * hz * i / SoundSynth.SampleRate;
                    re += window * samples[start + i] * Math.Cos(angle);
                    im += window * samples[start + i] * Math.Sin(angle);
                }
                double power = re * re + im * im;
                if (power <= best) continue;
                best = power;
                bestHz = hz;
            }
            return bestHz;
        }

        private static double Rms(float[] samples, float at, float seconds)
        {
            int start = (int)(at * SoundSynth.SampleRate);
            int count = (int)(seconds * SoundSynth.SampleRate);
            double sum = 0.0;
            for (int i = start; i < start + count; i++) sum += (double)samples[i] * samples[i];
            return Math.Sqrt(sum / count);
        }

        [Test]
        public void OnlyTheirClips_WaitToBeAskedFor()
        {
            for (int i = 0; i < SoundSynth.Count; i++)
            {
                var id = (SoundId)i;
                bool secret = id == SoundId.SecretJingle || id == SoundId.BananaSplat || id == SoundId.PeelSlip;
                Assert.AreEqual(secret, SecretSounds.IsSecretClip(id), id.ToString());
            }
        }

        [Test]
        public void TheJingle_RunsUp_AndHoldsAHighNote()
        {
            float[] jingle = SoundSynth.Render(SoundId.SecretJingle);
            double first = Pitch(jingle, 0f, 0.06f, 500.0, 1400.0);
            double last = Pitch(jingle, 0.45f, 0.06f, 500.0, 1400.0);
            Assert.Greater(last, 1.8 * first, "an octave up in half a second");

            // The note it lands on is still there most of a second later, and no lower
            double held = Pitch(jingle, 0.6f, 0.15f, 1200.0, 2000.0);
            Assert.AreEqual(1568.0, held, 40.0);
            Assert.AreEqual(held, Pitch(jingle, 1.15f, 0.15f, 1200.0, 2000.0), 60.0);
            Assert.Greater(Rms(jingle, 1.1f, 0.2f), 0.02);
        }

        [Test]
        public void TheSplat_IsASlap_WithSomethingWetAfter()
        {
            float[] splat = SoundSynth.Render(SoundId.BananaSplat);
            double slap = Rms(splat, 0f, 0.03f);
            Assert.Greater(slap, 1.4 * Rms(splat, 0.05f, 0.05f), "the slap leads");
            Assert.Greater(Rms(splat, 0.05f, 0.08f), 0.1 * slap, "and something squelches");
        }

        [Test]
        public void TheSlip_WhistlesUp_AndSqueaks()
        {
            float[] slip = SoundSynth.Render(SoundId.PeelSlip);
            double before = 0.0, first = Pitch(slip, 0.02f, 0.05f, 400.0, 2400.0);
            for (int i = 0; i < 6; i++)
            {
                double now = Pitch(slip, 0.02f + 0.06f * i, 0.05f, 400.0, 2400.0);
                Assert.Greater(now, before, "the whistle only goes up");
                before = now;
            }
            Assert.Greater(before, 2.0 * first, "more than an octave of it");

            // A breath between, then the squeak, as loud as the whistle or nearly
            Assert.Greater(Rms(slip, 0.49f, 0.06f), 5.0 * Rms(slip, 0.45f, 0.015f));
        }
    }
}
