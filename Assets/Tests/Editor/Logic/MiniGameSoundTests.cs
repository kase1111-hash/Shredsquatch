using System;
using System.Collections.Generic;
using NUnit.Framework;
using Shredsquatch.Audio;
using Shredsquatch.Audio.Synth;
using Shredsquatch.MiniGames;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>The bells trot, the icicle ticks before it snaps, the horn goes up a fifth: measured, since nobody listens here.</summary>
    [TestFixture]
    public class MiniGameSoundTests
    {
        /// <summary>How strong one pitch (Hz) is in a stretch of a sound.</summary>
        private static double Power(float[] samples, float at, float seconds, double hz)
        {
            int start = (int)(at * SoundSynth.SampleRate);
            int count = Math.Min((int)(seconds * SoundSynth.SampleRate), samples.Length - start);
            double re = 0.0, im = 0.0;
            for (int i = 0; i < count; i++)
            {
                double window = 0.5 - 0.5 * Math.Cos(2.0 * Math.PI * i / count);
                double angle = 2.0 * Math.PI * hz * i / SoundSynth.SampleRate;
                re += window * samples[start + i] * Math.Cos(angle);
                im += window * samples[start + i] * Math.Sin(angle);
            }
            return (re * re + im * im) / ((double)count * count);
        }

        private static double Pitch(float[] samples, float at, float seconds, double low, double high)
        {
            double best = 0.0, bestHz = 0.0;
            for (double hz = low; hz <= high; hz *= 1.01)
            {
                double power = Power(samples, at, seconds, hz);
                if (power <= best) continue;
                best = power;
                bestHz = hz;
            }
            return bestHz;
        }

        private static double Rms(float[] samples, float at, float seconds)
        {
            int start = (int)(at * SoundSynth.SampleRate);
            int end = Math.Min(samples.Length, start + (int)(seconds * SoundSynth.SampleRate));
            double sum = 0.0;
            for (int i = start; i < end; i++) sum += (double)samples[i] * samples[i];
            return Math.Sqrt(sum / Math.Max(1, end - start));
        }

        /// <summary>How often a stretch crosses zero a second: about twice its middle pitch.</summary>
        private static double Brightness(float[] samples, float at, float seconds)
        {
            int start = (int)(at * SoundSynth.SampleRate);
            int end = Math.Min(samples.Length, start + (int)(seconds * SoundSynth.SampleRate));
            int crossings = 0;
            for (int i = start + 1; i < end; i++) if (samples[i - 1] < 0f != samples[i] < 0f) crossings++;
            return crossings / seconds;
        }

        [Test]
        public void TheClips_ThatWaitToBeAskedFor_AreInOneListOnly()
        {
            var games = new List<SoundId>();
            var river = new List<SoundId>();
            for (int i = 0; i < SoundSynth.Count; i++)
            {
                var id = (SoundId)i;
                if (MiniGameClips.IsMiniGameClip(id)) games.Add(id);
                if (IceRiverSounds.IsIceRiverClip(id)) river.Add(id);
            }
            CollectionAssert.AreEqual(new[]
            {
                SoundId.DartThrow, SoundId.DartThud, SoundId.FishBite, SoundId.ReelClick, SoundId.FishSplash, SoundId.LineSnap,
                SoundId.ToastFlare, SoundId.PuckSlide, SoundId.PuckKnock
            }, games);
            CollectionAssert.AreEqual(new[] { SoundId.IcicleCrack, SoundId.IcicleShatter, SoundId.GauntletHorn }, river);
        }

        [Test]
        public void EveryClipOfTheGames_IsSomeNewsOfTheirs_AndEveryNewsWithASoundHasOne()
        {
            var heard = new HashSet<SoundId>();
            var news = new HashSet<MiniGameNews>();
            foreach (MiniGameSounds.Row row in MiniGameSounds.Table)
            {
                heard.Add(row.Sound);
                Assert.IsTrue(news.Add(row.News), row.News + " twice");
                Assert.IsFalse(SoundSynth.IsLoop(row.Sound));
                Assert.That(row.Volume, Is.InRange(0.3f, 1f));
                Assert.That(row.VolumeAt(0f), Is.InRange(0.2f, 1f), "a gentle one is still heard");
                Assert.AreEqual(row.Volume, row.VolumeAt(1f), 1e-5f);
                Assert.AreEqual(row.Volume, row.VolumeAt(9f), 1e-5f);
            }
            for (int i = 0; i < SoundSynth.Count; i++)
            {
                if (MiniGameClips.IsMiniGameClip((SoundId)i)) Assert.IsTrue(heard.Contains((SoundId)i), ((SoundId)i).ToString());
            }
            foreach (MiniGameNews one in Enum.GetValues(typeof(MiniGameNews)))
            {
                // Scored goes with one that is heard, and the end has the page's own fanfare
                bool silent = one == MiniGameNews.None || one == MiniGameNews.Scored || one == MiniGameNews.Finished;
                Assert.AreEqual(!silent, news.Contains(one), one.ToString());
            }
        }

        [Test]
        public void TheSleighBells_TrotInFour_AndRunOnFromTheirEnd()
        {
            float[] bells = SoundSynth.Render(SoundId.SleighBells);
            for (int step = 0; step < 4; step++)
            {
                float at = step * SoundSynth.TrotSeconds;
                Assert.Greater(Rms(bells, at, 0.06f), 1.5 * Rms(bells, at + 0.11f, 0.04f), "step " + step);
            }
            Assert.Greater(Rms(bells, 0f, 0.06f), 1.15 * Rms(bells, SoundSynth.TrotSeconds, 0.06f), "every other one is the heavier");
            // Played again after four steps: what is left by then is a tail
            Assert.Less(Rms(bells, 4f * SoundSynth.TrotSeconds, 0.3f), 0.25 * Rms(bells, 0f, 4f * SoundSynth.TrotSeconds));
            Assert.Greater(Brightness(bells, 0f, 1.3f), 3000.0, "small bells");
        }

        [Test]
        public void TheIcicle_TicksFirst_ThenSnaps_AndShattersInSplinters()
        {
            float[] crack = SoundSynth.Render(SoundId.IcicleCrack);
            double snap = Rms(crack, 0.3f, 0.02f);
            Assert.Greater(snap, 1.8 * Rms(crack, 0f, 0.02f));
            Assert.Greater(snap, 1.8 * Rms(crack, 0.11f, 0.02f));
            Assert.Greater(Rms(crack, 0f, 0.02f), 0.02, "but it is heard: the warning is what it is for");
            Assert.Greater(Rms(crack, 0.45f, 0.15f), 0.004, "the vault answers");

            float[] shatter = SoundSynth.Render(SoundId.IcicleShatter);
            Assert.Greater(Rms(shatter, 0f, 0.05f), 2.5 * Rms(shatter, 0.2f, 0.1f), "the crash leads");
            Assert.Greater(Rms(shatter, 0.2f, 0.25f), 0.01, "splinters after it");
            Assert.Greater(Brightness(shatter, 0.1f, 0.4f), 4000.0, "ice, not rock");
        }

        [Test]
        public void TheDart_FliesBrightly_AndSticksWithAKnock()
        {
            float[] flick = SoundSynth.Render(SoundId.DartThrow);
            float[] thud = SoundSynth.Render(SoundId.DartThud);
            Assert.Greater(Brightness(flick, 0f, 0.15f), 3.0 * Brightness(thud, 0.02f, 0.1f));
            Assert.Greater(Rms(thud, 0f, 0.04f), 6.0 * Rms(thud, 0.12f, 0.08f), "it is in, and that is that");
        }

        [Test]
        public void TheBite_RingsTwice_HighOverThePlop()
        {
            float[] bite = SoundSynth.Render(SoundId.FishBite);
            Assert.AreEqual(2637.0, Pitch(bite, 0.06f, 0.12f, 1500.0, 4000.0), 60.0);
            Assert.AreEqual(2637.0, Pitch(bite, 0.215f, 0.12f, 1500.0, 4000.0), 60.0);
            Assert.Greater(Rms(bite, 0.215f, 0.05f), 1.5 * Rms(bite, 0.17f, 0.04f), "a second ring, not a long first one");
        }

        [Test]
        public void TheSplash_ComesUp_AndTheTailSlapsThreeTimes()
        {
            float[] splash = SoundSynth.Render(SoundId.FishSplash);
            foreach (float at in new[] { 0.33f, 0.47f, 0.57f })
            {
                Assert.Greater(Rms(splash, at, 0.025f), 1.3 * Rms(splash, at - 0.03f, 0.025f), "a slap at " + at);
            }
        }

        [Test]
        public void TheLine_TwangsDown()
        {
            float[] snap = SoundSynth.Render(SoundId.LineSnap);
            double early = Pitch(snap, 0.002f, 0.04f, 150.0, 2000.0), late = Pitch(snap, 0.18f, 0.08f, 150.0, 2000.0);
            Assert.Greater(early, 1.8 * late, "an octave or so of it");
        }

        [Test]
        public void TheFlare_TakesABreathToCatch_ThenBurnsDown()
        {
            float[] flare = SoundSynth.Render(SoundId.ToastFlare);
            double catches = Rms(flare, 0.08f, 0.08f);
            Assert.Greater(catches, 2.0 * Rms(flare, 0f, 0.03f));
            Assert.Greater(catches, 1.3 * Rms(flare, 0.35f, 0.1f));
            Assert.Greater(Rms(flare, 0.35f, 0.1f), Rms(flare, 0.75f, 0.1f));
        }

        [Test]
        public void ThePuck_HissesAway_AndKnocksShortAndHard()
        {
            float[] slide = SoundSynth.Render(SoundId.PuckSlide);
            Assert.Greater(Rms(slide, 0.05f, 0.1f), 1.5 * Rms(slide, 0.6f, 0.1f));
            Assert.Greater(Rms(slide, 0.6f, 0.1f), 1.5 * Rms(slide, 0.95f, 0.1f));

            float[] knock = SoundSynth.Render(SoundId.PuckKnock);
            Assert.Greater(Rms(knock, 0f, 0.02f), 5.0 * Rms(knock, 0.12f, 0.05f));
            Assert.Greater(Brightness(knock, 0f, 0.05f), 2000.0, "steel, not stone");
        }

        [Test]
        public void TheReel_IsOneClick_ShortEnoughToRunInto_TheNext()
        {
            float[] click = SoundSynth.Render(SoundId.ReelClick);
            Assert.Less(click.Length, 0.06f * SoundSynth.SampleRate);
            Assert.Greater(Rms(click, 0.009f, 0.006f), 3.0 * Rms(click, 0.03f, 0.015f));
        }

        [Test]
        public void TheHorn_GoesUpAFifth_AndHolds()
        {
            float[] horn = SoundSynth.Render(SoundId.GauntletHorn);
            double low = Pitch(horn, 0.18f, 0.25f, 150.0, 400.0), high = Pitch(horn, 0.65f, 0.4f, 150.0, 400.0);
            Assert.AreEqual(220.0, low, 5.0);
            Assert.AreEqual(1.5, high / low, 0.03);
            Assert.Greater(Rms(horn, 0.65f, 0.4f), 0.2, "it carries over the ice");
        }
    }
}
