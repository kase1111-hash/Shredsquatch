using System;

namespace Shredsquatch.Audio.Synth
{
    /// <summary>The curling on the lake: granite knocking and sliding, and the broom.</summary>
    public static partial class SoundSynth
    {
        /// <summary>Two stones meet: a round, deep knock with a little ring to it, heard over ice.</summary>
        private static float[] StoneClack(ref Rng rng)
        {
            var sound = new float[Samples(0.42f)];

            float[] knock = NoiseBand(0.02f, ref rng, Pass.Low, 4200f, 1800f, 0.7f);
            Perc(knock, 0.0006f, 0.005f);
            Mix(sound, knock, 0f, 0.7f);

            float[] granite = Modes(0.3f, 392f, 0.05f, Rock);
            Mix(sound, granite, 0.0005f, 1f);
            float[] other = Modes(0.3f, 330f, 0.06f, Rock);
            Mix(sound, other, 0.004f, 0.8f);

            // The ice under them booms
            float[] ice = Tone(0.36f, 150f, 104f, 0.08f, Pure);
            Perc(ice, 0.002f, 0.09f);
            Mix(sound, ice, 0.002f, 0.55f);

            AddReverb(sound, 0.7f, 3200f, 0.18f);
            return Finish(sound, 0.8f, 0.06f);
        }

        /// <summary>A stone let go: it scrapes off the line and sighs away over the ice.</summary>
        private static float[] StonePush(ref Rng rng)
        {
            var sound = new float[Samples(0.6f)];

            float[] scrape = NoiseBand(0.5f, ref rng, Pass.Band, 500f, 1500f, 1.2f);
            Granulate(scrape, ref rng, 260f, 0.004f);
            Shape(scrape, (0f, 0f), (0.05f, 1f), (0.2f, 0.6f), (0.5f, 0f));
            Mix(sound, scrape, 0f, 0.6f);

            float[] sigh = NoiseBand(0.55f, ref rng, Pass.Band, 1300f, 700f, 0.8f);
            Shape(sigh, (0f, 0f), (0.14f, 1f), (0.55f, 0f));
            Mix(sound, sigh, 0.03f, 0.5f);

            float[] weight = Tone(0.4f, 82f, 98f, 0.2f, Pure);
            Shape(weight, (0f, 0f), (0.06f, 1f), (0.4f, 0f));
            Mix(sound, weight, 0f, 0.35f);
            return Finish(sound, 0.5f, 0.05f);
        }

        /// <summary>
        /// A stone sliding: a soft purr as it rides the pebbles frozen into the sheet, over a low hollow hum. Its
        /// pitch and its loudness go down with its pace (the caller's).
        /// </summary>
        private static float[] StoneLoop(ref Rng rng)
        {
            const int PurrCycles = 57, HumCycles = 188;     // 28 and 94 a second; both wrap in the two seconds

            int length = Samples(2f);
            var bed = new float[length];
            var hum = new float[length];
            var low = new Svf(420f, 0.8f, SampleRate);
            var gravel = new Svf(980f, 2.2f, SampleRate);
            uint seed = rng.NextUInt();
            double bedEnergy = 0.0, humEnergy = 0.0;
            float sway = 1f;

            for (int k = -LoopWarmup; k < length; k++)
            {
                int i = k < 0 ? k + length : k;
                float turn = (float)i / length;
                if (i % LoopControlInterval == 0) sway = 1f + 0.14f * Wave(turn, 2, 0.2f) + 0.10f * Wave(turn, 5, 0.6f);

                float white = Rng.NoiseAt(seed, i);
                float purr = 0.62f + 0.38f * Dsp.Sine(PurrCycles * turn);
                float rough = (low.BandPass(white) + 0.45f * gravel.BandPass(white)) * purr * sway;
                float tone = (Dsp.Sine(HumCycles * turn) + 0.35f * Dsp.Sine(2 * HumCycles * turn + 0.3f)) * sway;
                bed[i] = rough;
                hum[i] = tone;
                if (k < 0) continue;

                bedEnergy += rough * rough;
                humEnergy += tone * tone;
            }

            MixRelative(bed, bedEnergy, hum, humEnergy, 0.4f);
            return FinishLoop(bed, 0.5f);
        }

        /// <summary>A broom scrubbing hard: ten strokes to the two seconds, every other one back.</summary>
        private static float[] SweepLoop(ref Rng rng)
        {
            const int Pairs = 5;    // to and fro

            int length = Samples(2f);
            var bed = new float[length];
            var brush = new Svf(2400f, 0.9f, SampleRate);
            uint seed = rng.NextUInt();

            for (int k = -LoopWarmup; k < length; k++)
            {
                int i = k < 0 ? k + length : k;
                float turn = (float)i / length;
                float swing = Dsp.Sine(Pairs * turn);
                if (i % LoopControlInterval == 0) brush.Set(2400f * MathF.Pow(2f, 0.45f * swing), 0.9f, SampleRate);

                // Loud where the broom is quick, in the middle of its stroke, and still at both ends
                float pace = MathF.Abs(Dsp.Sine(Pairs * turn + 0.25f));
                bed[i] = brush.BandPass(Rng.NoiseAt(seed, i)) * (0.05f + 0.95f * pace * pace);
            }
            return FinishLoop(bed, 0.5f);
        }
    }
}
