using System;

namespace Shredsquatch.Audio.Synth
{
    // The snow belt: hopping on, and its motor while the board rides on it.
    public static partial class SoundSynth
    {
        /// <summary>"Boop-boop": two soft notes, the second a fourth higher, and the motor picking up under them.</summary>
        private static float[] BeltOn(ref Rng rng)
        {
            const float length = 0.55f;
            var sound = new float[Samples(length)];
            Struck(sound, 0f, length, 67f, 0.85f, Chime, 0.10f);
            Struck(sound, 0.13f, length - 0.13f, 72f, 1f, Chime, 0.14f);
            float[] whirr = NoiseBand(0.5f, ref rng, Pass.Band, 260f, 900f, 2.2f);
            Shape(whirr, (0f, 0f), (0.12f, 0.7f), (0.3f, 1f), (0.5f, 0f));
            Mix(sound, whirr, 0.03f, 0.5f);
            return Finish(sound, 0.45f, 0.08f);
        }

        /// <summary>A motor humming to itself with the rollers rattling by under the rubber, eight a second.</summary>
        private static float[] BeltLoop(ref Rng rng)
        {
            const int HumCycles = 196, Rollers = 16;    // in the two seconds of the loop

            int length = Samples(2f);
            var rattle = new float[length];
            var hum = new float[length];
            var rubber = new Svf(620f, 1.4f, SampleRate);
            uint seed = rng.NextUInt();
            double rattleEnergy = 0.0, humEnergy = 0.0;

            for (int k = -LoopWarmup; k < length; k++)
            {
                int i = k < 0 ? k + length : k;
                float turn = (float)i / length;

                // Each roller knocks and dies away, a heavy and a light one by turns
                float beat = turn * Rollers;
                int roller = (int)beat;
                beat -= roller;
                float knock = (roller & 1) == 0 ? 1f : 0.65f;
                float gate = 0.22f + knock * MathF.Min(1f, beat * 14f) * MathF.Exp(-5f * beat) * MathF.Min(1f, (1f - beat) * 14f);
                float rough = rubber.BandPass(Rng.NoiseAt(seed, i)) * gate;
                float sway = 1f + 0.12f * Dsp.Sine(Rollers * turn) + 0.06f * Dsp.Sine(3f * turn);
                float tone = (Dsp.Sine(HumCycles * turn) + 0.5f * Dsp.Sine(2 * HumCycles * turn + 0.2f) + 0.22f * Dsp.Sine(3 * HumCycles * turn + 0.6f)) * sway;
                rattle[i] = rough;
                hum[i] = tone;
                if (k < 0) continue;

                rattleEnergy += rough * rough;
                humEnergy += tone * tone;
            }

            MixRelative(rattle, rattleEnergy, hum, humEnergy, 0.8f);
            return FinishLoop(rattle, 0.5f);
        }
    }
}
