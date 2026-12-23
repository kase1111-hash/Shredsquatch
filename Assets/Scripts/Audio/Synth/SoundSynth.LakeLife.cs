namespace Shredsquatch.Audio.Synth
{
    // Recipes for the skaters and the hockey game on the lake. The scrape and the tap come often and stay
    // small; the horn is a toy's, nothing that startles.
    public static partial class SoundSynth
    {
        /// <summary>A push of a blade: a crisp hiss over the ice that opens and closes, a little grit in it.</summary>
        private static float[] SkateScrape(ref Rng rng)
        {
            var sound = new float[Samples(0.32f)];
            float[] hiss = NoiseBand(0.32f, ref rng, Pass.Band, 5200f, 2600f, 1.6f);
            Shape(hiss, (0f, 0f), (0.004f, 0.55f), (0.09f, 1f), (0.32f, 0f));
            Mix(sound, hiss, 0f, 0.8f);

            float[] grit = NoiseBand(0.24f, ref rng, Pass.Band, 3400f, 1900f, 2.4f);
            Granulate(grit, ref rng, 220f, 0.003f);
            Shape(grit, (0f, 0f), (0.004f, 0.8f), (0.24f, 0f));
            Mix(sound, grit, 0f, 0.55f);
            return Finish(sound, 0.45f);
        }

        /// <summary>A puck on a stick: a small wooden tock.</summary>
        private static float[] StickTap(ref Rng rng)
        {
            var sound = new float[Samples(0.16f)];
            float[] tock = Modes(0.15f, 620f, 0.028f, Board);
            Mix(sound, tock, 0f, 1f);
            float[] click = NoiseBand(0.02f, ref rng, Pass.High, 3500f, 3500f, 0.8f);
            Perc(click, 0.0003f, 0.005f);
            Mix(sound, click, 0f, 0.5f);
            return Finish(sound, 0.6f);
        }

        /// <summary>A shot, a save, the puck into the snow: the stick's crack and a low knock under it.</summary>
        private static float[] PuckHit(ref Rng rng)
        {
            var sound = new float[Samples(0.3f)];
            float[] crack = Modes(0.2f, 410f, 0.035f, Board);
            Mix(sound, crack, 0f, 1f);
            float[] knock = Tone(0.16f, 170f, 85f, 0.03f, Warm);
            Perc(knock, 0.0008f, 0.05f);
            Mix(sound, knock, 0f, 0.8f);
            float[] snap = NoiseBand(0.05f, ref rng, Pass.High, 4200f, 4200f, 0.8f);
            Perc(snap, 0.0003f, 0.012f);
            Mix(sound, snap, 0f, 0.5f);
            AddReverb(sound, 0.35f, 2600f, 0.18f);
            return Finish(sound, 0.8f);
        }

        /// <summary>A goal: two notes of a small brass horn, the second held, with the lake's echo on it.</summary>
        private static float[] GoalHorn(ref Rng rng)
        {
            var sound = new float[Samples(1.5f)];
            float[] at = { 0f, 0.24f }, length = { 0.19f, 0.75f };
            for (int i = 0; i < at.Length; i++)
            {
                float[] low = PulseTone(length[i], i == 0 ? 262f : 349f, 0.36f), high = PulseTone(length[i], i == 0 ? 330f : 440f, 0.36f);
                for (int s = 0; s < low.Length; s++) low[s] = 0.5f * (low[s] + high[s]);
                LowPass(low, 2100f);
                Shape(low, (0f, 0f), (0.006f, 0.9f), (0.05f, 1f), (length[i] * 0.7f, 0.85f), (length[i], 0f));
                Mix(sound, low, at[i], 1f);
            }

            float[] breath = NoiseBand(0.9f, ref rng, Pass.Band, 1400f, 900f, 1.1f);
            Shape(breath, (0f, 0f), (0.006f, 0.12f), (0.9f, 0f));
            Mix(sound, breath, 0f, 0.3f);
            AddReverb(sound, 0.9f, 2600f, 0.3f);
            Shape(sound, (0f, 1f), (1.1f, 0.9f), (1.5f, 0f));
            return Finish(sound, 0.7f, 0.1f);
        }
    }
}
