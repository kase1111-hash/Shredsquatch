using System;
using NUnit.Framework;
using Shredsquatch.Audio.Synth;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// The coin and combo sounds climb in pitch along a streak; every step has to stay in the
    /// soundtrack's key, and the ladder has to match the notes the synthesizer actually plays.
    /// </summary>
    [TestFixture]
    public class PitchLadderTests
    {
        // A natural minor is the white keys: C D E F G A B
        private static readonly int[] Key = { 0, 2, 4, 5, 7, 9, 11 };

        // A minor pentatonic: A C D E G
        private static readonly int[] Pentatonic = { 9, 0, 2, 4, 7 };

        private static bool In(int[] scale, int pitchClass)
        {
            return Array.IndexOf(scale, ((pitchClass % 12) + 12) % 12) >= 0;
        }

        [Test]
        public void Coin_EveryRungKeepsBothNotesInKey()
        {
            for (int streak = 0; streak < PitchLadder.CoinRungs + 5; streak++)
            {
                int shift = PitchLadder.CoinSemitones(streak);
                foreach (int note in PitchLadder.CoinNotes)
                {
                    Assert.IsTrue(In(Key, note + shift), "coin " + streak + " shifts a note out of A minor");
                }
            }
        }

        [Test]
        public void Combo_EveryRungIsOnThePentatonic()
        {
            for (int combo = 0; combo < PitchLadder.ComboRungs + 8; combo++)
            {
                Assert.IsTrue(In(Pentatonic, PitchLadder.ComboNote + PitchLadder.ComboSemitones(combo)), "combo " + combo);
            }
        }

        [Test]
        public void Ladders_StartUnshiftedClimbEveryRungAndStopAtTheOctave()
        {
            Assert.AreEqual(1f, PitchLadder.Coin(0));
            Assert.AreEqual(1f, PitchLadder.Combo(2), "a combo's first link is its second trick");
            Assert.AreEqual(1f, PitchLadder.Combo(0), "anything lower plays unshifted");
            Assert.AreEqual(1f, PitchLadder.Coin(-3));

            for (int i = 1; i < PitchLadder.CoinRungs; i++)
            {
                Assert.Greater(PitchLadder.Coin(i), PitchLadder.Coin(i - 1), "coin rung " + i);
            }
            for (int i = 1; i < PitchLadder.ComboRungs; i++)
            {
                Assert.Greater(PitchLadder.Combo(i + 2), PitchLadder.Combo(i + 1), "combo rung " + i);
            }

            // AudioManager plays between half and double speed; the ladders stay inside that
            Assert.AreEqual(2f, PitchLadder.Coin(PitchLadder.CoinRungs - 1), 0.0001f);
            Assert.AreEqual(2f, PitchLadder.Coin(1000), 0.0001f);
            Assert.AreEqual(2f, PitchLadder.Combo(PitchLadder.ComboRungs + 1), 0.0001f);
            Assert.AreEqual(2f, PitchLadder.Combo(1000), 0.0001f);
        }

        [Test]
        public void Ratios_AreEqualTemperedSemitones()
        {
            Assert.AreEqual(Math.Pow(2.0, 5.0 / 12.0), PitchLadder.Coin(3), 0.0001);     // a fourth up
            Assert.AreEqual(Math.Pow(2.0, 3.0 / 12.0), PitchLadder.Combo(3), 0.0001);    // a minor third up
        }

        /// <summary>
        /// The ladders assume which notes the clips contain. If the synthesizer's coin or combo
        /// sound is ever retuned, this fails until the ladder is brought back in line with it.
        /// </summary>
        [Test]
        public void TheSynthPlaysTheNotesTheLaddersAssume()
        {
            // The coin is two notes: the first sounds for about 50 ms, then the second takes over
            float[] coin = SoundSynth.Render(SoundId.Coin);
            Assert.AreEqual(PitchLadder.CoinNotes[0], PitchClass(coin, 0.005f, 0.04f), "the coin's first note");
            Assert.AreEqual(PitchLadder.CoinNotes[1], PitchClass(coin, 0.075f, 0.07f), "the coin's second note");

            float[] combo = SoundSynth.Render(SoundId.ComboUp);
            Assert.AreEqual(PitchLadder.ComboNote, PitchClass(combo, 0.02f, 0.1f), "the combo note");
        }

        /// <summary>The pitch class (C = 0) of the strongest periodicity in a stretch of a clip.</summary>
        private static int PitchClass(float[] samples, float startSeconds, float seconds)
        {
            const float minHz = 400f;
            const float maxHz = 2500f;
            int start = (int)(startSeconds * SoundSynth.SampleRate);
            int length = (int)(seconds * SoundSynth.SampleRate);
            Assert.LessOrEqual(start + length, samples.Length, "the clip is shorter than the stretch to measure");
            int minLag = (int)(SoundSynth.SampleRate / maxHz);
            int maxLag = (int)(SoundSynth.SampleRate / minHz);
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
