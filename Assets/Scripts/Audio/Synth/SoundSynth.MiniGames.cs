namespace Shredsquatch.Audio.Synth
{
    // The mini games: darts, ice fishing, marshmallows and the long table. All of it is heard close to and over
    // music that is turned down, so each stays small and dry, and says at once what it is.
    public static partial class SoundSynth
    {
        /// <summary>A dart leaving the hand: a flick of air with the feathers' flutter in it.</summary>
        private static float[] DartThrow(ref Rng rng)
        {
            var sound = new float[Samples(0.17f)];

            float[] air = NoiseBand(0.16f, ref rng, Pass.Band, 1500f, 4600f, 1.7f);
            Tremolo(air, 74f, 0.45f);
            Shape(air, (0f, 0f), (0.003f, 0.35f), (0.05f, 1f), (0.09f, 0.5f), (0.16f, 0f));
            Mix(sound, air, 0f, 1f);

            float[] fingers = NoiseBand(0.012f, ref rng, Pass.Band, 2600f, 2600f, 0.9f);
            Perc(fingers, 0.0004f, 0.003f);
            Mix(sound, fingers, 0f, 0.5f);
            return Finish(sound, 0.35f);
        }

        /// <summary>A dart in a bristle board: the tip's tick, a short dead knock, and the barrel shivering after it.</summary>
        private static float[] DartThud(ref Rng rng)
        {
            var sound = new float[Samples(0.24f)];

            float[] tick = NoiseBand(0.014f, ref rng, Pass.Band, 3400f, 2200f, 0.8f);
            Perc(tick, 0.0002f, 0.0035f);
            Mix(sound, tick, 0f, 1.2f);

            float[] knock = Tone(0.12f, 330f, 165f, 0.014f, Warm);
            Perc(knock, 0.0006f, 0.026f);
            Mix(sound, knock, 0.0005f, 1f);

            float[] board = Modes(0.2f, 390f, 0.022f, Board);
            Mix(sound, board, 0.0005f, 0.75f);

            // The bristles close on it: dull and gone at once
            float[] bristle = NoiseBand(0.05f, ref rng, Pass.Low, 1500f, 500f, 0.7f);
            Perc(bristle, 0.001f, 0.012f);
            Mix(sound, bristle, 0.001f, 0.45f);

            float[] shiver = Modes(0.18f, 1980f, 0.045f, Metal);
            Tremolo(shiver, 46f, 0.8f);
            Mix(sound, shiver, 0.006f, 0.1f);
            return Finish(sound, 0.7f, 0.03f);
        }

        /// <summary>The float goes under with a plop, and the little bell on the rod's tip rings twice.</summary>
        private static float[] FishBite(ref Rng rng)
        {
            var sound = new float[Samples(0.58f)];

            float[] plop = Tone(0.1f, 230f, 620f, 0.045f, Pure);
            Shape(plop, (0f, 0f), (0.004f, 1f), (0.05f, 0.7f), (0.1f, 0f));
            Mix(sound, plop, 0f, 0.8f);

            float[] water = NoiseBand(0.09f, ref rng, Pass.Band, 1400f, 700f, 1.1f);
            Shape(water, (0f, 0f), (0.005f, 1f), (0.09f, 0f));
            Mix(sound, water, 0f, 0.3f);

            // The rod nods: the second ring a little weaker and as high (E7 and E7 again, over the day's A minor)
            Struck(sound, 0.055f, 0.36f, 100f, 0.6f, Chime, 0.075f);
            Struck(sound, 0.085f, 0.3f, 100f, 0.3f, Chime, 0.05f);
            Struck(sound, 0.215f, 0.36f, 100f, 0.5f, Chime, 0.09f);
            Struck(sound, 0.245f, 0.3f, 100f, 0.25f, Chime, 0.05f);
            return Finish(sound, 0.6f, 0.06f);
        }

        /// <summary>One click of the reel: the pawl drops off a tooth and on to the next.</summary>
        private static float[] ReelClick(ref Rng rng)
        {
            var sound = new float[Samples(0.05f)];
            for (int i = 0; i < 2; i++)
            {
                float at = 0.009f * i, gain = i == 0 ? 0.5f : 1f;
                float[] pawl = Modes(0.036f, i == 0 ? 2750f : 2150f, 0.006f, Metal);
                Fade(pawl, 0.0003f, 0.006f);
                Mix(sound, pawl, at, gain);
                float[] tick = NoiseBand(0.006f, ref rng, Pass.High, 3800f, 3800f, 0.8f);
                Perc(tick, 0.0002f, 0.0012f);
                Mix(sound, tick, at, 0.45f * gain);
            }
            float[] handle = Tone(0.04f, 420f, 300f, 0.008f, Pure);
            Perc(handle, 0.0006f, 0.007f);
            Mix(sound, handle, 0.009f, 0.35f);
            return Finish(sound, 0.35f);
        }

        /// <summary>A fish comes up through the hole: the water opens, and the tail slaps the ice three times, each quicker.</summary>
        private static float[] FishSplash(ref Rng rng)
        {
            var sound = new float[Samples(0.9f)];

            float[] up = NoiseBand(0.42f, ref rng, Pass.Band, 800f, 2800f, 0.6f);
            Shape(up, (0f, 0f), (0.012f, 0.55f), (0.07f, 1f), (0.18f, 0.4f), (0.42f, 0f));
            Mix(sound, up, 0f, 1f);
            float[] glug = Tone(0.16f, 150f, 330f, 0.06f, Pure);
            Fade(glug, 0.004f, 0.06f);
            Mix(sound, glug, 0.01f, 0.6f);

            float[] at = { 0.33f, 0.47f, 0.57f };
            for (int i = 0; i < at.Length; i++)
            {
                float gain = 0.95f - 0.2f * i;
                float[] slap = NoiseBand(0.07f, ref rng, Pass.Band, 1900f, 700f, 0.8f);
                Perc(slap, 0.0008f, 0.013f);
                Mix(sound, slap, at[i], 0.9f * gain);
                float[] body = Tone(0.07f, 240f, 130f, 0.015f, Warm);
                Perc(body, 0.001f, 0.02f);
                Mix(sound, body, at[i], 0.55f * gain);
            }

            for (int i = 0; i < 6; i++)
            {
                float hz = rng.Range(900f, 2000f);
                float[] drop = Tone(0.04f, hz, hz * 1.6f, 0.015f, Pure);
                Fade(drop, 0.003f, 0.016f);
                Mix(sound, drop, 0.24f + 0.09f * i + rng.Range(0f, 0.04f), rng.Range(0.08f, 0.17f));
            }
            return Finish(sound, 0.7f, 0.08f);
        }

        /// <summary>The line breaks: a crack, a string's twang whose note drops away, and the loose end whipping past.</summary>
        private static float[] LineSnap(ref Rng rng)
        {
            var sound = new float[Samples(0.5f)];

            float[] crack = NoiseBand(0.02f, ref rng, Pass.High, 2600f, 2600f, 0.7f);
            Perc(crack, 0.0002f, 0.0035f);
            Mix(sound, crack, 0f, 1f);

            float[] twang = Tone(0.42f, 1240f, 196f, 0.05f, Blip);
            Tremolo(twang, 31f, 0.55f);
            Perc(twang, 0.0008f, 0.1f);
            Mix(sound, twang, 0f, 0.8f);

            float[] whip = NoiseBand(0.24f, ref rng, Pass.Band, 5200f, 1300f, 2f);
            Shape(whip, (0f, 0f), (0.05f, 1f), (0.1f, 0.35f), (0.24f, 0f));
            Mix(sound, whip, 0.05f, 0.45f);
            return Finish(sound, 0.6f, 0.05f);
        }

        /// <summary>A marshmallow catches fire: the flame takes hold in one breath, flutters, and spits a little sugar.</summary>
        private static float[] ToastFlare(ref Rng rng)
        {
            var sound = new float[Samples(0.95f)];

            float[] catches = NoiseBand(0.34f, ref rng, Pass.Low, 260f, 1500f, 0.8f);
            Shape(catches, (0f, 0f), (0.008f, 0.25f), (0.1f, 1f), (0.2f, 0.5f), (0.34f, 0f));
            Mix(sound, catches, 0f, 1.1f);
            float[] push = Tone(0.3f, 96f, 170f, 0.09f, Warm);
            Shape(push, (0f, 0f), (0.09f, 1f), (0.3f, 0f));
            Mix(sound, push, 0f, 0.5f);

            float[] flame = NoiseBand(0.85f, ref rng, Pass.Band, 520f, 380f, 0.7f);
            Tremolo(flame, 13f, 0.55f);
            Shape(flame, (0f, 0f), (0.14f, 0.9f), (0.5f, 0.55f), (0.85f, 0f));
            Mix(sound, flame, 0.08f, 0.75f);

            for (int i = 0; i < 9; i++)
            {
                float[] spit = NoiseBand(0.012f, ref rng, Pass.Band, rng.Range(2400f, 5200f), 2600f, 1.6f);
                Perc(spit, 0.0003f, 0.0022f);
                Mix(sound, spit, 0.13f + 0.075f * i + rng.Range(0f, 0.05f), rng.Range(0.25f, 0.6f));
            }
            return Finish(sound, 0.6f, 0.1f);
        }

        /// <summary>A puck let go: it leaves the fingers and hisses off over the sand, the table humming under it.</summary>
        private static float[] PuckSlide(ref Rng rng)
        {
            var sound = new float[Samples(1.15f)];

            float[] sand = NoiseBand(1.1f, ref rng, Pass.Band, 3600f, 1700f, 1.1f);
            Shape(sand, (0f, 0f), (0.02f, 0.9f), (0.12f, 1f), (0.6f, 0.45f), (1.1f, 0f));
            Mix(sound, sand, 0f, 0.6f);

            float[] grains = NoiseBand(1f, ref rng, Pass.High, 4200f, 3200f, 0.8f);
            Granulate(grains, ref rng, 170f, 0.0022f);
            Shape(grains, (0f, 0f), (0.02f, 1f), (0.5f, 0.4f), (1f, 0f));
            Mix(sound, grains, 0f, 0.35f);

            float[] table = NoiseBand(1.05f, ref rng, Pass.Band, 230f, 170f, 2.4f);
            Shape(table, (0f, 0f), (0.03f, 1f), (0.5f, 0.55f), (1.05f, 0f));
            Mix(sound, table, 0f, 0.5f);

            float[] letGo = Modes(0.07f, 300f, 0.014f, Board);
            Mix(sound, letGo, 0f, 0.4f);
            return Finish(sound, 0.4f, 0.1f);
        }

        /// <summary>Two steel pucks meet: a hard bright click that rings a moment, and the long table's knock under it.</summary>
        private static float[] PuckKnock(ref Rng rng)
        {
            var sound = new float[Samples(0.34f)];

            float[] click = NoiseBand(0.012f, ref rng, Pass.High, 3000f, 3000f, 0.7f);
            Perc(click, 0.0002f, 0.002f);
            Mix(sound, click, 0f, 0.6f);

            float[] steel = Modes(0.3f, 1420f, 0.036f, Metal);
            Mix(sound, steel, 0.0003f, 1f);
            float[] other = Modes(0.3f, 1655f, 0.03f, Metal);
            Mix(sound, other, 0.0025f, 0.7f);

            float[] table = Modes(0.2f, 205f, 0.034f, Board);
            Mix(sound, table, 0.001f, 0.6f);
            AddReverb(sound, 0.3f, 3000f, 0.1f);
            return Finish(sound, 0.7f, 0.05f);
        }
    }
}
