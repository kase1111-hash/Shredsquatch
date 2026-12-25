namespace Shredsquatch.Audio.Synth
{
    // The sleighs' bells, the icicles under the ice river and the horn that opens the snow gauntlet on top of it.
    public static partial class SoundSynth
    {
        /// <summary>One step of the trot in SleighBells. Played again after four of them the bells run on in step.</summary>
        public const float TrotSeconds = 0.34f;

        // A crotal bell, slit and thin: bright, a little sour, and quickly gone
        private static readonly ModeSet Crotal = new ModeSet(
            new[] { 1f, 1.51f, 2.13f, 2.94f },
            new[] { 1f, 0.6f, 0.42f, 0.2f },
            new[] { 1f, 0.75f, 0.55f, 0.4f });

        // Ice in splinters: high partials that lie far apart
        private static readonly ModeSet IceSplinter = new ModeSet(
            new[] { 1f, 2.32f, 4.25f },
            new[] { 1f, 0.5f, 0.2f },
            new[] { 1f, 0.6f, 0.35f });

        /// <summary>A strap of sleigh bells for four steps of a trot: every bell on it has its own note, and none is quite in time.</summary>
        private static float[] SleighBells(ref Rng rng)
        {
            // Eight bells, small to large, round the notes of A minor
            float[] bells = { 1760f, 2093f, 2349f, 2637f, 3136f, 3520f, 3951f, 4186f };
            var rings = new float[bells.Length][];
            for (int b = 0; b < bells.Length; b++)
            {
                rings[b] = Modes(0.32f, bells[b] * rng.Range(0.985f, 1.015f), 0.052f, Crotal);
                Fade(rings[b], 0.0006f, 0.04f);
            }

            var sound = new float[Samples(4f * TrotSeconds + 0.32f)];
            for (int step = 0; step < 4; step++)
            {
                // The harness swings down hard on every other step, and settles between
                float at = TrotSeconds * step, weight = (step & 1) == 0 ? 1f : 0.62f;
                for (int b = 0; b < bells.Length; b++)
                {
                    float late = b == step ? 0f : rng.Range(0f, 0.034f);
                    Mix(sound, rings[b], at + late, weight * rng.Range(0.45f, 1f) * (b < 3 ? 1f : 0.75f));
                    if ((b + step) % 3 == 0) Mix(sound, rings[b], at + 0.5f * TrotSeconds + rng.Range(-0.02f, 0.03f), 0.28f * weight);
                }

                float[] pellets = NoiseBand(0.07f, ref rng, Pass.High, 6500f, 6500f, 0.8f);
                Granulate(pellets, ref rng, 420f, 0.0016f);
                Perc(pellets, 0.0008f, 0.02f);
                Mix(sound, pellets, at, 0.55f * weight);
            }
            // Many small rings on one instant make a spike: rounded off, the bells are as loud as they look
            Saturate(sound, 1.6f);
            return Finish(sound, 0.5f, 0.1f);
        }

        /// <summary>An icicle about to let go: small ticks, quicker and louder, then the snap, up in the vault.</summary>
        private static float[] IcicleCrack(ref Rng rng)
        {
            const float Snap = 0.3f;
            var sound = new float[Samples(0.85f)];

            float[] at = { 0f, 0.11f, 0.19f, 0.25f };
            for (int i = 0; i < at.Length; i++)
            {
                float gain = 0.42f + 0.12f * i;
                float[] tick = NoiseBand(0.012f, ref rng, Pass.High, 3200f, 3200f, 0.7f);
                Perc(tick, 0.0002f, 0.002f);
                Mix(sound, tick, at[i], 0.8f * gain);
                Mix(sound, Modes(0.06f, rng.Range(1500f, 2100f), 0.009f, Rock), at[i], gain);
            }

            // It strains as it parts
            float[] strain = Creak(0.26f, ref rng, new[] { (0f, 60f), (0.26f, 170f) }, new[] { 900f, 1900f, 3300f });
            Shape(strain, (0f, 0f), (0.05f, 0.4f), (0.24f, 1f), (0.26f, 0f));
            Mix(sound, strain, 0.05f, 0.4f);

            float[] snap = NoiseBand(0.04f, ref rng, Pass.High, 2000f, 2000f, 0.7f);
            Perc(snap, 0.0002f, 0.007f);
            Mix(sound, snap, Snap, 1.3f);
            Mix(sound, Modes(0.12f, 760f, 0.018f, Rock), Snap, 1f);
            float[] weight = Tone(0.12f, 240f, 120f, 0.02f, Pure);
            Perc(weight, 0.0008f, 0.03f);
            Mix(sound, weight, Snap, 0.5f);

            AddReverb(sound, 1.1f, 3800f, 0.3f);
            return Finish(sound, 0.7f, 0.2f);
        }

        /// <summary>It bursts on the floor: a thump, a crash of ice, and the splinters skipping and ringing away.</summary>
        private static float[] IcicleShatter(ref Rng rng)
        {
            var sound = new float[Samples(1.1f)];

            float[] thump = Tone(0.14f, 170f, 74f, 0.025f, Warm);
            Perc(thump, 0.0008f, 0.04f);
            Mix(sound, thump, 0f, 0.8f);

            float[] crash = NoiseBand(0.22f, ref rng, Pass.High, 1700f, 3600f, 0.7f);
            Perc(crash, 0.0004f, 0.032f);
            Mix(sound, crash, 0f, 1.1f);

            // Thick and fast at first, then one here and there, higher as they get smaller
            float when = 0.004f;
            for (int i = 0; i < 22; i++)
            {
                float way = i / 22f;
                float hz = rng.Range(1900f, 3400f) * (1f + 0.6f * way);
                float[] splinter = Modes(0.22f, hz, rng.Range(0.014f, 0.045f), IceSplinter);
                Fade(splinter, 0.0004f, 0.03f);
                Mix(sound, splinter, when, (0.62f - 0.42f * way) * rng.Range(0.6f, 1f));
                when += rng.Range(0.006f, 0.022f) * (1f + 3.2f * way * way);
            }

            float[] crumbs = NoiseBand(0.6f, ref rng, Pass.Band, 4200f, 2600f, 1.1f);
            Granulate(crumbs, ref rng, 130f, 0.003f);
            Shape(crumbs, (0f, 0f), (0.02f, 1f), (0.2f, 0.45f), (0.6f, 0f));
            Mix(sound, crumbs, 0.03f, 0.4f);

            AddReverb(sound, 0.9f, 4200f, 0.22f);
            return Finish(sound, 0.8f, 0.2f);
        }

        /// <summary>A big shell blown over the ice: a low note, then a fifth up, held, with the valley's answer.</summary>
        private static float[] GauntletHorn(ref Rng rng)
        {
            const float Low = 0.46f, High = 0.92f;
            var sound = new float[Samples(1.95f)];

            var horn = new float[Samples(Low + High)];
            var first = new Osc(0.5f);
            var second = new Osc(0.2f);
            var tone = new Svf(700f, 1.1f, SampleRate);
            float seconds = 1f / SampleRate;
            for (int i = 0; i < horn.Length; i++)
            {
                float t = i * seconds, up = t - Low;
                // A lip's scoop into each note, and it wavers once it is held
                float hz = up < 0f ? 220f * (1f - 0.08f * System.MathF.Exp(-t / 0.03f))
                    : 329.63f * (1f - 0.26f * System.MathF.Exp(-up / 0.028f));
                if (up > 0.25f) hz *= 1f + 0.006f * Dsp.Sine(5.2f * (up - 0.25f));
                if (i % ControlInterval == 0)
                {
                    float open = up < 0f ? t / 0.07f : 1.3f + up / 0.12f;
                    tone.Set(520f + 620f * (open < 2.2f ? open : 2.2f), 1.1f, SampleRate);
                }
                float step = hz / SampleRate;
                horn[i] = tone.LowPass(0.6f * first.Saw(step) + 0.4f * second.Pulse(step * 1.004f, 0.42f));
            }
            Saturate(horn, 1.3f);
            Shape(horn, (0f, 0f), (0.008f, 0.35f), (0.06f, 0.8f), (Low - 0.05f, 0.75f), (Low, 0.45f), (Low + 0.05f, 1f),
                (Low + 0.6f, 0.85f), (Low + High, 0f));
            Mix(sound, horn, 0f, 1f);

            float[] breath = NoiseBand(Low + High, ref rng, Pass.Band, 700f, 1100f, 1f);
            Shape(breath, (0f, 0f), (0.004f, 1f), (0.09f, 0.45f), (Low, 0.5f), (Low + 0.08f, 0.8f), (Low + High, 0f));
            Mix(sound, breath, 0f, 0.16f);

            AddEcho(sound, 0.29f, 0.3f, 1500f, 0.2f);
            AddReverb(sound, 1.4f, 2400f, 0.25f);
            return Finish(sound, 0.75f, 0.3f);
        }
    }
}
