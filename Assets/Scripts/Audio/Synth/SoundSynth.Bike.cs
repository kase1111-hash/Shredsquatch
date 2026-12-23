namespace Shredsquatch.Audio.Synth
{
    // The snow bike's own two sounds.
    public static partial class SoundSynth
    {
        /// <summary>The bell on the bars, rung twice: a high C with the G a fifth over it, each ding clipped by the next.</summary>
        private static float[] BikeBell(ref Rng rng)
        {
            var sound = new float[Samples(0.5f)];
            for (int i = 0; i < 2; i++)
            {
                float at = i * 0.12f, left = 0.5f - at, gain = i == 0 ? 0.8f : 1f;
                Struck(sound, at, left, 96f, gain, Chime, 0.11f);
                Struck(sound, at, left, 103f, gain * 0.55f, Chime, 0.08f);
                // The striker
                Mix(sound, NoiseBand(0.012f, ref rng, Pass.High, 5000f, 5000f, 0.8f), at, 0.12f);
            }
            return Finish(sound, 0.45f, 0.08f);
        }

        /// <summary>The bike down on its side in the snow: the frame's knock, the skis after it, and a bump as it settles.</summary>
        private static float[] BikeClatter(ref Rng rng)
        {
            var sound = new float[Samples(0.45f)];
            Mix(sound, Modes(0.22f, 240f, 0.05f, Metal), 0f, 0.7f);
            Mix(sound, Modes(0.14f, 330f, 0.03f, Board), 0.05f, 0.8f);
            Mix(sound, Modes(0.16f, 290f, 0.04f, Metal), 0.15f, 0.45f);
            Mix(sound, Modes(0.12f, 210f, 0.035f, Board), 0.27f, 0.5f);
            float[] snow = NoiseBand(0.35f, ref rng, Pass.Low, 1600f, 700f, 0.7f);
            Shape(snow, (0f, 0f), (0.02f, 1f), (0.35f, 0f));
            Mix(sound, snow, 0.02f, 0.5f);
            return Finish(sound, 0.55f);
        }
    }
}
