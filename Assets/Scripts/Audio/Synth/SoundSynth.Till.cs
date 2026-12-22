namespace Shredsquatch.Audio.Synth
{
    // The coffee bar's till. Both are menu sounds, played over the paused run: the print comes once a
    // line, about six times a second, so it is short and quiet.
    public static partial class SoundSynth
    {
        /// <summary>One line of a receipt: the print head's rattle across the paper and the feed's click.</summary>
        private static float[] TillPrint(ref Rng rng)
        {
            var sound = new float[Samples(0.12f)];

            float[] head = NoiseBand(0.1f, ref rng, Pass.Band, 3200f, 2600f, 2.4f);
            Granulate(head, ref rng, 110f, 0.004f);
            Shape(head, (0f, 1f), (0.07f, 0.8f), (0.1f, 0f));
            Mix(sound, head, 0f, 1f);

            float[] motor = PulseTone(0.09f, 330f, 0.3f);
            LowPass(motor, 1800f);
            Shape(motor, (0f, 0f), (0.003f, 1f), (0.07f, 0.8f), (0.09f, 0f));
            Mix(sound, motor, 0f, 0.18f);

            float[] click = Modes(0.04f, 900f, 0.008f, Board);
            Mix(sound, click, 0.075f, 0.6f);
            return Finish(sound, 0.35f);
        }

        /// <summary>The receipt is done: the till's bell, and its drawer rolling out onto the stop.</summary>
        private static float[] TillRing(ref Rng rng)
        {
            var sound = new float[Samples(0.9f)];
            Struck(sound, 0f, 0.85f, 88f, 0.8f, Chime, 0.35f);
            Struck(sound, 0.09f, 0.8f, 93f, 0.7f, Chime, 0.35f);

            float[] roll = NoiseBand(0.16f, ref rng, Pass.Band, 900f, 1400f, 1.4f);
            Granulate(roll, ref rng, 160f, 0.006f);
            Shape(roll, (0f, 0f), (0.02f, 0.6f), (0.14f, 1f), (0.16f, 0f));
            Mix(sound, roll, 0.03f, 0.3f);

            float[] stop = Modes(0.12f, 190f, 0.03f, Board);
            Mix(sound, stop, 0.19f, 0.5f);
            return Finish(sound, 0.5f, 0.1f);
        }
    }
}
