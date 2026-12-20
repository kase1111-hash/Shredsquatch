using System;
using NUnit.Framework;
using Shredsquatch.Audio;
using Shredsquatch.Audio.Synth;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// Every toy cue has a sound of its own, at a level and spread that suit how often it
    /// plays; the score pop climbs a ladder that stays in the soundtrack's key.
    /// </summary>
    [TestFixture]
    public class AudioToyCueTests
    {
        // A natural minor is the white keys: C D E F G A B
        private static readonly int[] Key = { 0, 2, 4, 5, 7, 9, 11 };

        private static ToyCue[] Cues()
        {
            return (ToyCue[])Enum.GetValues(typeof(ToyCue));
        }

        private static CueSound Sound(ToyCue cue)
        {
            Assert.IsTrue(ToySounds.TryGet(cue, out CueSound sound), cue + " has no sound");
            return sound;
        }

        [Test]
        public void EveryCue_HasASound()
        {
            Assert.AreEqual(Cues().Length, ToySounds.Count);
            foreach (ToyCue cue in Cues())
            {
                Sound(cue);
            }
        }

        [Test]
        public void EveryCue_PlaysTheSoundNamedForIt()
        {
            foreach (ToyCue cue in Cues())
            {
                // The toy soldier's shot is a toy gun's pop
                SoundId expected = cue == ToyCue.PelletShot
                    ? SoundId.ToyGunPop
                    : (SoundId)Enum.Parse(typeof(SoundId), cue.ToString());
                Assert.AreEqual(expected, Sound(cue).Id, cue.ToString());
            }
        }

        [Test]
        public void EveryCue_IsAOneShotThatSuitsHowItIsUsed()
        {
            foreach (ToyCue cue in Cues())
            {
                CueSound sound = Sound(cue);
                string what = cue.ToString();

                Assert.IsTrue((int)sound.Id >= 0 && (int)sound.Id < SoundSynth.Count, what);
                Assert.IsFalse(SoundSynth.IsLoop(sound.Id), what);

                Assert.Greater(sound.Volume, 0f, what);
                Assert.LessOrEqual(sound.Volume, 1f, what);

                // A little spread around the clip as made, never far enough to sound like another sound
                Assert.LessOrEqual(sound.PitchLow, 1f, what);
                Assert.GreaterOrEqual(sound.PitchHigh, 1f, what);
                Assert.GreaterOrEqual(sound.PitchLow, 0.85f, what);
                Assert.LessOrEqual(sound.PitchHigh, 1.2f, what);
                Assert.AreEqual(sound.PitchHigh > sound.PitchLow, sound.Varies, what);

                Assert.Greater(sound.Near, 0f, what);
                Assert.Greater(sound.Far, sound.Near, what);
                Assert.GreaterOrEqual(sound.Gap, 0f, what);
                Assert.Less(sound.Gap, 1f, what);
            }
        }

        [Test]
        public void RapidFire_CanRepeatAsFastAsItFires()
        {
            // Pellets fly every 0.16 s and snowballs every 0.45 s: no shot may be swallowed
            Assert.Less(Sound(ToyCue.PelletShot).Gap, 0.16f);
            Assert.Less(Sound(ToyCue.PelletHit).Gap, 0.16f);
            Assert.Less(Sound(ToyCue.SnowballThrow).Gap, 0.45f);
            Assert.Less(Sound(ToyCue.SnowballHit).Gap, 0.45f);

            // ... and they vary, so a volley never sounds like one clip on repeat
            Assert.IsTrue(Sound(ToyCue.PelletShot).Varies);
            Assert.IsTrue(Sound(ToyCue.PelletHit).Varies);
            Assert.IsTrue(Sound(ToyCue.SnowballThrow).Varies);
            Assert.IsTrue(Sound(ToyCue.SnowballHit).Varies);
        }

        [Test]
        public void TunedAndScriptedSounds_AreNeverDetuned()
        {
            // The score pop is tuned by its ladder; the dazed Sasquatch and the crevasse are moments
            Assert.IsFalse(Sound(ToyCue.ScorePop).Varies);
            Assert.IsFalse(Sound(ToyCue.SasquatchDazed).Varies);
            Assert.IsFalse(Sound(ToyCue.CrevasseFall).Varies);
            Assert.IsFalse(Sound(ToyCue.CrevasseSquash).Varies);
        }

        [Test]
        public void TryGet_RejectsAValueThatIsNoCue()
        {
            Assert.IsFalse(ToySounds.TryGet((ToyCue)(-1), out CueSound before));
            Assert.AreEqual(default(CueSound), before);
            Assert.IsFalse(ToySounds.TryGet((ToyCue)ToySounds.Count, out CueSound after));
            Assert.AreEqual(default(CueSound), after);
        }

        // ------------------------------------------------------------------ the score pop's ladder

        [Test]
        public void TargetLadder_EveryRungKeepsBothNotesInKey()
        {
            for (int streak = 0; streak < PitchLadder.TargetRungs + 5; streak++)
            {
                int shift = PitchLadder.TargetSemitones(streak);
                foreach (int note in PitchLadder.TargetNotes)
                {
                    int pitchClass = ((note + shift) % 12 + 12) % 12;
                    Assert.IsTrue(Array.IndexOf(Key, pitchClass) >= 0, "target " + streak + " shifts a note out of A minor");
                }
            }
        }

        [Test]
        public void TargetLadder_StartsUnshifted_ClimbsEveryRung_AndStopsAtTheOctave()
        {
            Assert.AreEqual(1f, PitchLadder.Target(0));
            Assert.AreEqual(1f, PitchLadder.Target(-4));
            for (int i = 1; i < PitchLadder.TargetRungs; i++)
            {
                Assert.Greater(PitchLadder.Target(i), PitchLadder.Target(i - 1), "rung " + i);
            }

            // AudioManager plays between half and double speed; the ladder stays inside that
            Assert.AreEqual(2f, PitchLadder.Target(PitchLadder.TargetRungs - 1), 0.0001f);
            Assert.AreEqual(2f, PitchLadder.Target(1000), 0.0001f);
            Assert.AreEqual(Math.Pow(2.0, 4.0 / 12.0), PitchLadder.Target(2), 0.0001);
        }

        /// <summary>
        /// The ladder assumes which notes the score pop plays. If the synthesizer's pop is ever
        /// retuned, this fails until the ladder is brought back in line with it.
        /// </summary>
        [Test]
        public void TheScorePop_PlaysTheNotesTheLadderAssumes()
        {
            float[] pop = SoundSynth.Render(SoundId.ScorePop);
            Assert.AreEqual(PitchLadder.TargetNotes[0], PitchClass(pop, 0.005f, 0.04f), "the pop's first note");
            Assert.AreEqual(PitchLadder.TargetNotes[1], PitchClass(pop, 0.075f, 0.07f), "the pop's second note");
        }

        /// <summary>The pitch class (C = 0) of the strongest periodicity in a stretch of a clip.</summary>
        private static int PitchClass(float[] samples, float startSeconds, float seconds)
        {
            const float minHz = 400f;
            const float maxHz = 2500f;
            int start = (int)(startSeconds * SoundSynth.SampleRate);
            int length = (int)(seconds * SoundSynth.SampleRate);
            int minLag = (int)(SoundSynth.SampleRate / maxHz);
            int maxLag = (int)(SoundSynth.SampleRate / minHz);
            Assert.LessOrEqual(start + length, samples.Length, "the clip is shorter than the stretch to measure");
            Assert.Greater(length, 2 * maxLag, "not enough of the clip to measure");

            // Autocorrelation: how well the stretch matches itself shifted by each lag
            var match = new double[maxLag + 2];
            double strongest = 0.0;
            for (int lag = minLag - 1; lag <= maxLag + 1; lag++)
            {
                double sum = 0.0;
                for (int i = start; i < start + length - lag; i++)
                {
                    sum += samples[i] * samples[i + lag];
                }
                match[lag] = sum / (length - lag);
                if (lag >= minLag && lag <= maxLag && match[lag] > strongest) strongest = match[lag];
            }
            Assert.Greater(strongest, 0.0, "no pitch found");

            // The period is the first peak that is nearly as strong as the strongest (its
            // multiples match just as well), refined between samples with a parabola
            double period = 0.0;
            for (int lag = minLag; lag <= maxLag; lag++)
            {
                double before = match[lag - 1], here = match[lag], after = match[lag + 1];
                if (here < 0.85 * strongest || here < before || here < after) continue;

                double curve = before - 2.0 * here + after;
                period = lag + (Math.Abs(curve) > 1e-12 ? 0.5 * (before - after) / curve : 0.0);
                break;
            }
            Assert.Greater(period, 0.0, "no pitch found");

            double hz = SoundSynth.SampleRate / period;
            double midi = 69.0 + 12.0 * Math.Log(hz / 440.0, 2.0);
            int nearest = (int)Math.Round(midi);
            Assert.Less(Math.Abs(midi - nearest), 0.2, "the note is in tune (" + hz.ToString("0.0") + " Hz)");
            return ((nearest % 12) + 12) % 12;
        }
    }
}
