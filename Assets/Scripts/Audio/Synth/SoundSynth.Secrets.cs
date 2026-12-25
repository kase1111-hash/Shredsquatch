using System;

namespace Shredsquatch.Audio.Synth
{
    // An old games machine's little fanfare, and what slippery things sound like.
    public static partial class SoundSynth
    {
        #region The jingle

        // Midi notes, one a step. Zigzagging up through D minor and E minor to land on C major's fifth
        private static readonly int[] JingleClimb = { 74, 81, 77, 84, 76, 83, 79, 86 };

        /// <summary>
        /// Found something: two square voices run up in quick steps, the second a step behind and
        /// softer, and land on a bright held note with a tick of noise. Dry, with its loudness in
        /// steps, as the sound chips of old did it.
        /// </summary>
        private static float[] SecretJingle(ref Rng rng)
        {
            const float Step = 0.064f;
            const float Landing = Step * 8f + 0.03f;
            const float End = 1.5f;

            var sound = new float[Samples(End)];

            for (int i = 0; i < JingleClimb.Length; i++)
            {
                Chip(sound, Step * i, Step * 0.94f, JingleClimb[i], 0.5f + 0.02f * i, 0.25f, 0f, 0.35f);
                Chip(sound, Step * (i + 1), Step * 0.8f, JingleClimb[i] - 12, 0.2f, 0.125f, 0f, 0.4f);
            }

            // G6 on top, wavering once it has settled, over E and then C an octave and more below
            Chip(sound, Landing, End - Landing - 0.02f, 91, 0.62f, 0.25f, 0.012f, 0.16f);
            Chip(sound, Landing, 0.13f, 76, 0.28f, 0.5f, 0f, 0.6f);
            Chip(sound, Landing + 0.13f, End - Landing - 0.17f, 72, 0.26f, 0.5f, 0f, 0.12f);

            ChipTick(sound, 0f, 0.02f, 3, 0.16f, ref rng);
            ChipTick(sound, Landing, 0.09f, 4, 0.24f, ref rng);
            ChipTick(sound, Landing + 0.13f, 0.03f, 2, 0.16f, ref rng);

            return Finish(sound, 0.5f, 0.03f);
        }

        /// <summary>
        /// One note of a square voice: <paramref name="width"/> of each cycle high, its level falling to
        /// <paramref name="sink"/> of where it began in sixteen steps, and a waver of the pitch
        /// (<paramref name="waver"/>, a fraction of it) that comes in a moment after the note.
        /// </summary>
        private static void Chip(float[] sound, float at, float seconds, int midi, float gain, float width, float waver, float sink)
        {
            var note = new float[Samples(seconds)];
            var osc = new Osc(0f);
            float increment = Dsp.MidiToHz(midi) / SampleRate;

            for (int i = 0; i < note.Length; i++)
            {
                float time = (float)i / SampleRate;
                float way = (float)i / note.Length;
                float level = 1f - (1f - sink) * MathF.Floor(way * 16f) / 15f;
                float bend = waver > 0f && time > 0.16f ? 1f + waver * Dsp.Sine((time - 0.16f) * 6.5f) : 1f;
                note[i] = osc.Pulse(increment * bend, width) * 0.5f * level;
            }

            Fade(note, 0.0004f, 0.003f);
            Mix(sound, note, at, gain);
        }

        /// <summary>A tick of the noise voice: chance held for <paramref name="hold"/> samples at a time, dying in steps.</summary>
        private static void ChipTick(float[] sound, float at, float seconds, int hold, float gain, ref Rng rng)
        {
            var tick = new float[Samples(seconds)];
            float value = 1f;
            for (int i = 0; i < tick.Length; i++)
            {
                if (i % hold == 0) value = rng.NextFloat() < 0.5f ? -1f : 1f;
                float level = 1f - MathF.Floor(8f * i / tick.Length) / 8f;
                tick[i] = value * level * level;
            }
            Fade(tick, 0.0002f, 0.002f);
            Mix(sound, tick, at, gain);
        }

        #endregion

        #region Bananas and peels

        /// <summary>Something ripe and soft at speed: a wet slap, a squelch squeezed out of it, and bits landing.</summary>
        private static float[] BananaSplat(ref Rng rng)
        {
            var sound = new float[Samples(0.31f)];

            // The flat of it
            float[] slap = NoiseBand(0.07f, ref rng, Pass.Band, 1500f, 700f, 0.8f);
            Perc(slap, 0.0008f, 0.014f);
            Mix(sound, slap, 0f, 1.5f);

            float[] body = Tone(0.12f, 260f, 90f, 0.022f, Pure);
            Perc(body, 0.001f, 0.032f);
            Mix(sound, body, 0f, 0.55f);

            // The squelch: a narrow band that is squeezed up and lets go, bubbling as it does
            float[] squeeze = NoiseBand(0.1f, ref rng, Pass.Band, 420f, 1500f, 5f);
            Tremolo(squeeze, 46f, 0.7f);
            Shape(squeeze, (0f, 0f), (0.02f, 1f), (0.07f, 0.8f), (0.1f, 0f));
            Mix(sound, squeeze, 0.016f, 1.5f);

            float[] letGo = NoiseBand(0.11f, ref rng, Pass.Band, 1300f, 480f, 5f);
            Tremolo(letGo, 34f, 0.6f);
            Shape(letGo, (0f, 0f), (0.012f, 0.7f), (0.11f, 0f));
            Mix(sound, letGo, 0.105f, 1.2f);

            // Bits of it coming down
            for (int i = 0; i < 3; i++)
            {
                float hz = rng.Range(420f, 760f);
                float[] bit = Tone(0.035f, hz, hz * 0.55f, 0.01f, Soft);
                Perc(bit, 0.001f, 0.008f);
                Mix(sound, bit, 0.17f + 0.035f * i + rng.Range(0f, 0.01f), 0.26f - 0.06f * i);
            }

            return Finish(sound, 0.65f, 0.03f);
        }

        /// <summary>The feet go: a slide whistle shoots up, and the seat of the trousers squeaks to a stop.</summary>
        private static float[] PeelSlip(ref Rng rng)
        {
            const float Whistle = 0.44f;
            const float Squeak = 0.47f;

            var sound = new float[Samples(0.7f)];

            // The skid that starts it
            float[] skid = NoiseBand(0.05f, ref rng, Pass.Band, 1400f, 2600f, 1.5f);
            Perc(skid, 0.0008f, 0.014f);
            Mix(sound, skid, 0f, 0.6f);

            // Up and up, faster at the end, with the wobble of a plunger pulled by hand and air round the note
            var whistle = new float[Samples(Whistle)];
            var osc = new Osc(0f);
            var over = new Osc(0f);
            for (int i = 0; i < whistle.Length; i++)
            {
                float way = (float)i / whistle.Length;
                float hz = 520f * MathF.Pow(3.4f, MathF.Pow(way, 1.35f));
                hz *= 1f + 0.018f * Dsp.Sine(9f * i / SampleRate) * way;
                float increment = hz / SampleRate;
                whistle[i] = 0.86f * osc.Sine(increment) + 0.14f * over.Sine(increment * 3f);
            }
            Shape(whistle, (0f, 0f), (0.008f, 0.75f), (0.1f, 0.85f), (0.36f, 1f), (Whistle, 0f));
            Mix(sound, whistle, 0f, 0.7f);

            float[] air = NoiseBand(Whistle, ref rng, Pass.Band, 900f, 3000f, 1.6f);
            Shape(air, (0f, 0f), (0.01f, 1f), (0.3f, 0.8f), (Whistle, 0f));
            Mix(sound, air, 0f, 0.09f);

            // The squeak: rubber catching and letting go, in two goes, the second shorter
            for (int s = 0; s < 2; s++)
            {
                float seconds = s == 0 ? 0.12f : 0.075f;
                var rub = new float[Samples(seconds)];
                var tone = new Osc(0f);
                float slip = 0f;
                for (int i = 0; i < rub.Length; i++)
                {
                    float way = (float)i / rub.Length;
                    if (i % 90 == 0) slip = rng.NextBipolar();
                    float hz = (s == 0 ? 1750f : 2150f) * (1f + 0.35f * Dsp.Sine(0.5f * way)) * (1f + 0.02f * slip);
                    rub[i] = tone.Pulse(hz / SampleRate, 0.3f) * 0.5f;
                }
                Filter(rub, Pass.Band, 2500f, 2500f, 0.9f);
                Tremolo(rub, 62f, 0.45f);
                Shape(rub, (0f, 0f), (0.012f, 1f), (seconds * 0.7f, 0.7f), (seconds, 0f));
                Mix(sound, rub, Squeak + 0.135f * s, s == 0 ? 1f : 0.75f);
            }

            return Finish(sound, 0.42f, 0.02f);
        }

        #endregion
    }
}
