namespace Shredsquatch.Audio.Synth
{
    // The jump gaps' one sound. It comes with the landing's own thump and the trick's, so it is high, short and quiet
    public static partial class SoundSynth
    {
        /// <summary>A gap is cleared: three glass notes up, a fourth and a third apart.</summary>
        private static float[] GapCleared()
        {
            var sound = new float[Samples(0.75f)];
            Struck(sound, 0f, 0.4f, 81f, 0.6f, Chime, 0.3f);
            Struck(sound, 0.07f, 0.45f, 86f, 0.7f, Chime, 0.3f);
            Struck(sound, 0.14f, 0.6f, 90f, 0.9f, Chime, 0.35f);
            return Finish(sound, 0.4f, 0.1f);
        }
    }
}
