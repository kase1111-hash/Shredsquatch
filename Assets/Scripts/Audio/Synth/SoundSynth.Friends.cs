namespace Shredsquatch.Audio.Synth
{
    // The big voice in a good mood, and two hands that meet. Rendered for whoever plays them
    // (SasquatchFilmSounds), and not among the clips that every run has ready.
    public static partial class SoundSynth
    {
        // Ho, ho, ho, ho, ho: a deep belly bouncing, each one a little lower than the last
        private static readonly Utterance LaughVoice = new Utterance
        {
            Pitch = new[]
            {
                (0f, 150f), (0.06f, 196f), (0.2f, 140f), (0.26f, 190f), (0.4f, 134f), (0.46f, 178f), (0.6f, 126f),
                (0.66f, 164f), (0.8f, 116f), (0.86f, 146f), (1.12f, 92f)
            },
            Formant1 = new[] { (0f, 520f), (0.5f, 560f), (1.12f, 440f) },
            Formant2 = new[] { (0f, 960f), (0.5f, 1000f), (1.12f, 820f) },
            Formant3 = 2300f,
            Level = new[]
            {
                (0f, 0f), (0.004f, 0.3f), (0.05f, 1f), (0.12f, 0.7f), (0.18f, 0.04f), (0.21f, 0.06f), (0.25f, 1f), (0.32f, 0.65f),
                (0.38f, 0.04f), (0.41f, 0.06f), (0.45f, 0.95f), (0.52f, 0.6f), (0.58f, 0.04f), (0.61f, 0.05f), (0.65f, 0.85f),
                (0.72f, 0.5f), (0.78f, 0.03f), (0.81f, 0.05f), (0.85f, 0.7f), (0.95f, 0.45f), (1.12f, 0f)
            },
            GrowlHz = 27f,
            GrowlDepth = 0.18f,
            Breath = 0.55f,
            Chest = 0.7f,
            Drive = 1.5f
        };

        // A-rooo: up over a break in the voice, and held, because it is such a good day
        private static readonly Utterance HowlVoice = new Utterance
        {
            Pitch = new[] { (0f, 118f), (0.18f, 150f), (0.34f, 262f), (0.5f, 292f), (1.15f, 286f), (1.5f, 250f), (1.8f, 170f) },
            Formant1 = new[] { (0f, 640f), (0.22f, 600f), (0.5f, 390f), (1.8f, 350f) },
            Formant2 = new[] { (0f, 1080f), (0.22f, 980f), (0.5f, 760f), (1.8f, 700f) },
            Formant3 = 2200f,
            Level = new[] { (0f, 0f), (0.004f, 0.25f), (0.1f, 0.7f), (0.45f, 1f), (1.2f, 0.85f), (1.5f, 0.45f), (1.8f, 0f) },
            GrowlHz = 22f,
            GrowlDepth = 0.1f,
            Breath = 0.3f,
            Chest = 0.45f,
            Drive = 1.4f
        };

        /// <summary>A very large somebody laughing until its belly shakes.</summary>
        public static float[] BigLaugh()
        {
            var rng = new Rng(0x1A06u);
            return Finish(Vocal(1.12f, ref rng, LaughVoice), 0.85f);
        }

        /// <summary>A howl of nothing but joy, and the valley's answer.</summary>
        public static float[] HappyHowl()
        {
            var rng = new Rng(0x4031u);
            var sound = new float[Samples(2.3f)];
            Mix(sound, Vocal(1.8f, ref rng, HowlVoice), 0f, 1f);
            AddEcho(sound, 0.23f, 0.25f, 1800f, 0.2f);
            AddReverb(sound, 1.3f, 3000f, 0.25f);
            return Finish(sound, 0.85f, 0.3f);
        }

        /// <summary>A mitten and a paw, flat against each other at speed.</summary>
        public static float[] HighFive()
        {
            var rng = new Rng(0x0505u);
            var sound = new float[Samples(0.35f)];
            float[] slap = NoiseBand(0.16f, ref rng, Pass.Band, 1500f, 700f, 0.8f);
            Perc(slap, 0.001f, 0.035f);
            Mix(sound, slap, 0f, 1.2f);
            float[] palm = Tone(0.2f, 210f, 90f, 0.03f, Pure);
            Perc(palm, 0.001f, 0.05f);
            Mix(sound, palm, 0f, 0.9f);
            AddReverb(sound, 0.35f, 3500f, 0.12f);
            return Finish(sound, 0.9f);
        }
    }
}
