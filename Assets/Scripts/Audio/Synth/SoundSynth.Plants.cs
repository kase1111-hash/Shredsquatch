namespace Shredsquatch.Audio.Synth
{
    // The small plants: a board running through one.
    public static partial class SoundSynth
    {
        /// <summary>A dry swish with a few twigs ticking in it, and the snow off them coming down.</summary>
        private static float[] PlantRustle(ref Rng rng)
        {
            var sound = new float[Samples(0.3f)];

            float[] leaves = NoiseBand(0.24f, ref rng, Pass.Band, 5200f, 2600f, 0.8f);
            Granulate(leaves, ref rng, 160f, 0.006f);
            Shape(leaves, (0f, 0f), (0.03f, 1f), (0.24f, 0f));
            Mix(sound, leaves, 0f, 1f);

            for (int i = 0; i < 3; i++)
            {
                float[] twig = NoiseBand(0.03f, ref rng, Pass.Band, 2400f + 500f * i, 1700f, 2f);
                Perc(twig, 0.001f, 0.006f);
                Mix(sound, twig, 0.02f + 0.045f * i, 0.5f - 0.1f * i);
            }

            float[] snow = NoiseBand(0.2f, ref rng, Pass.Band, 1200f, 700f, 0.7f);
            Shape(snow, (0f, 0f), (0.06f, 1f), (0.2f, 0f));
            Mix(sound, snow, 0.09f, 0.3f);
            return Finish(sound, 0.4f);
        }
    }
}
