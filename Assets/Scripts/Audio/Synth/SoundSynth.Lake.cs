namespace Shredsquatch.Audio.Synth
{
    // The frozen lake's sounds: thin ice groaning, cracking and giving way, and a rider bobbing in the water.
    // Ice on a lake sings more than it creaks: a snap runs off through the sheet as a falling "pew". The splash
    // is a bath's, not a sea's. And the bath's own: a board through one of the resort's hot springs.
    public static partial class SoundSynth
    {
        /// <summary>The sheet sagging a little under the board: a round, low "wow", with a tick as it starts.</summary>
        private static float[] IceGroan(ref Rng rng)
        {
            var sound = new float[Samples(0.9f)];

            float[] tick = NoiseBand(0.02f, ref rng, Pass.High, 3000f, 3000f, 0.7f);
            Perc(tick, 0.0002f, 0.004f);
            Mix(sound, tick, 0f, 0.4f);

            float[] song = Slide(0.86f, 210f, 128f, Warm);
            Tremolo(song, 5.5f, 0.35f);
            Shape(song, (0f, 0f), (0.05f, 1f), (0.35f, 0.7f), (0.55f, 0.85f), (0.86f, 0f));
            Mix(sound, song, 0f, 0.9f);

            float[] strain = Creak(0.7f, ref rng, new[] { (0f, 30f), (0.35f, 46f), (0.7f, 26f) }, new[] { 420f, 980f, 1700f });
            Shape(strain, (0f, 0f), (0.1f, 0.7f), (0.5f, 0.5f), (0.7f, 0f));
            Mix(sound, strain, 0.08f, 0.55f);

            AddEcho(sound, 0.13f, 0.3f, 1400f, 0.25f);
            return Finish(sound, 0.6f, 0.08f);
        }

        /// <summary>One crack in the sheet: a bright snap, and the "pew" of it running away over the lake.</summary>
        private static float[] IceCrack(ref Rng rng)
        {
            var sound = new float[Samples(0.24f)];

            float[] snap = NoiseBand(0.03f, ref rng, Pass.High, 2600f, 2600f, 0.7f);
            Perc(snap, 0.0002f, 0.005f);
            Mix(sound, snap, 0f, 1.2f);

            float[] knock = Modes(0.08f, 640f, 0.012f, Rock);
            Mix(sound, knock, 0f, 0.55f);

            float[] pew = Tone(0.2f, 3400f, 420f, 0.03f, Pure);
            Shape(pew, (0f, 0f), (0.003f, 1f), (0.06f, 0.4f), (0.2f, 0f));
            Mix(sound, pew, 0.004f, 0.5f);

            return Finish(sound, 0.6f);
        }

        /// <summary>The ice gives way: one big crack, a plunge and the water falling back.</summary>
        private static float[] IceBreak(ref Rng rng)
        {
            var sound = new float[Samples(0.8f)];

            float[] snap = NoiseBand(0.05f, ref rng, Pass.High, 1800f, 1800f, 0.7f);
            Perc(snap, 0.0002f, 0.009f);
            Mix(sound, snap, 0f, 1f);
            Mix(sound, Modes(0.14f, 420f, 0.02f, Rock), 0f, 0.6f);

            float[] plunge = Tone(0.2f, 300f, 110f, 0.05f, Pure);
            Perc(plunge, 0.004f, 0.06f);
            Mix(sound, plunge, 0.06f, 0.7f);

            float[] water = NoiseBand(0.62f, ref rng, Pass.Band, 2600f, 900f, 0.6f);
            Shape(water, (0f, 0f), (0.03f, 1f), (0.14f, 0.55f), (0.3f, 0.4f), (0.62f, 0f));
            Mix(sound, water, 0.07f, 1.3f);

            // Drops coming down again
            for (int i = 0; i < 5; i++)
            {
                float hz = rng.Range(700f, 1500f);
                float[] drop = Tone(0.05f, hz, hz * 1.7f, 0.02f, Pure);
                Fade(drop, 0.003f, 0.02f);
                Mix(sound, drop, 0.36f + 0.07f * i + rng.Range(0f, 0.03f), rng.Range(0.12f, 0.22f));
            }

            return Finish(sound, 0.8f, 0.08f);
        }

        /// <summary>A board into knee-deep warm water: a slap, a sheet of water thrown up, and drops and a bubble coming back down.</summary>
        private static float[] SpringSplash(ref Rng rng)
        {
            var sound = new float[Samples(0.62f)];

            float[] slap = NoiseBand(0.06f, ref rng, Pass.Band, 900f, 500f, 0.8f);
            Perc(slap, 0.001f, 0.018f);
            Mix(sound, slap, 0f, 0.9f);

            float[] sheet = NoiseBand(0.5f, ref rng, Pass.Band, 1500f, 3400f, 0.55f);
            Shape(sheet, (0f, 0f), (0.035f, 1f), (0.12f, 0.6f), (0.28f, 0.28f), (0.5f, 0f));
            Mix(sound, sheet, 0.012f, 1.2f);

            float[] bubble = Tone(0.12f, 190f, 380f, 0.05f, Pure);
            Fade(bubble, 0.004f, 0.05f);
            Mix(sound, bubble, 0.1f, 0.45f);

            for (int i = 0; i < 6; i++)
            {
                float hz = rng.Range(800f, 1900f);
                float[] drop = Tone(0.04f, hz, hz * 1.6f, 0.016f, Pure);
                Fade(drop, 0.003f, 0.016f);
                Mix(sound, drop, 0.2f + 0.055f * i + rng.Range(0f, 0.03f), rng.Range(0.08f, 0.18f));
            }

            return Finish(sound, 0.65f, 0.06f);
        }

        /// <summary>Bobbing up and down in the hole: three bloops and a slosh.</summary>
        private static float[] WaterBob(ref Rng rng)
        {
            var sound = new float[Samples(0.8f)];
            for (int i = 0; i < 3; i++)
            {
                float hz = new[] { 262f, 330f, 294f }[i];
                float[] bloop = Tone(0.13f, hz, hz * 2.1f, 0.05f, Pure);
                Fade(bloop, 0.004f, 0.05f);
                Mix(sound, bloop, 0.22f * i, 0.8f - 0.15f * i);
            }

            float[] slosh = NoiseBand(0.76f, ref rng, Pass.Band, 700f, 1300f, 0.9f);
            Shape(slosh, (0f, 0f), (0.15f, 0.6f), (0.32f, 0.15f), (0.5f, 0.5f), (0.76f, 0f));
            Mix(sound, slosh, 0.02f, 0.5f);

            return Finish(sound, 0.5f, 0.08f);
        }
    }
}
