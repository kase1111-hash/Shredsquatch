using System;

namespace Shredsquatch.Audio.Synth
{
    // Ambience loops. Each is seamless by construction: its noise is a pure function of the
    // sample position, every modulator completes a whole number of cycles per loop, and the
    // filters are first run over the end of the loop so that the kept pass starts in exactly
    // the state it finishes in.
    public static partial class SoundSynth
    {
        // Twenty times longer than any filter here rings (the slowest has a time constant of
        // about 700 samples), so the warm-up is as good as having run the loop round forever
        private const int LoopWarmup = 16384;

        /// <summary>Sine modulator that completes <paramref name="cycles"/> whole cycles per loop.</summary>
        private static float Wave(float turn, int cycles, float phase)
        {
            return MathF.Sin(Dsp.TwoPi * (cycles * turn + phase));
        }

        /// <summary>Smoothstep from 0 at <paramref name="from"/> to 1 at <paramref name="to"/>.</summary>
        private static float Ramp(float x, float from, float to)
        {
            float t = Dsp.Clamp((x - from) / (to - from), 0f, 1f);
            return t * t * (3f - 2f * t);
        }

        /// <summary>
        /// Random grains for a loop: jumps to a random level on about <paramref name="chance"/> of
        /// samples and otherwise dies away, giving steady noise a crackling texture.
        /// </summary>
        private static float Grain(float level, float decay, float chance, uint seed, int index)
        {
            level *= decay;
            if (Rng.UnitAt(seed, 2 * index) < chance)
            {
                level = MathF.Max(level, 0.35f + 0.65f * Rng.UnitAt(seed, 2 * index + 1));
            }
            return level;
        }

        private static float[] WindLoop(ref Rng rng)
        {
            int length = Samples(4f);
            var bed = new float[length];
            var hump = new float[length];
            var pink = new Pinking();
            var lowCut = new OnePole(90f, SampleRate);
            var highCut = new OnePole(3200f, SampleRate);
            var band = new Svf(550f, 0.7f, SampleRate);
            uint seed = rng.NextUInt();
            double bedEnergy = 0.0;
            double humpEnergy = 0.0;
            float swell = 1f;

            for (int k = -LoopWarmup; k < length; k++)
            {
                int i = k < 0 ? k + length : k;
                if (i % LoopControlInterval == 0)
                {
                    float turn = (float)i / length;
                    float sway = 0.6f * Wave(turn, 1, 0.13f) + 0.4f * Wave(turn, 3, 0.71f);
                    float gust = 0.55f * Wave(turn, 2, 0.37f) + 0.45f * Wave(turn, 5, 0.05f);

                    // A very wide band drifting about: movement without any pitch to whistle
                    band.Set(550f * MathF.Pow(2f, 0.45f * sway), 0.7f, SampleRate);
                    swell = 1f + 0.22f * gust;
                }

                float white = Rng.NoiseAt(seed, i);
                float air = highCut.LowPass(lowCut.HighPass(pink.Process(white))) * swell;
                float drift = band.BandPass(white) * swell;
                bed[i] = air;
                hump[i] = drift;
                if (k < 0) continue;

                bedEnergy += air * air;
                humpEnergy += drift * drift;
            }

            MixRelative(bed, bedEnergy, hump, humpEnergy, 0.6f);
            return FinishLoop(bed, 0.5f);
        }

        private static float[] SnowLoop(ref Rng rng)
        {
            int length = Samples(2f);
            var loop = new float[length];
            var hiss = new Svf(1000f, 0.7f, SampleRate);
            var air = new Svf(6500f, 0.7f, SampleRate);
            var edge = new Svf(2400f, 0.9f, SampleRate);
            uint seed = rng.NextUInt();
            uint grainSeed = rng.NextUInt();
            float grainChance = 260f / SampleRate;
            float grainDecay = Dsp.DecayRate(0.003f, SampleRate);
            float grain = 0f;
            float carve = 1f;

            for (int k = -LoopWarmup; k < length; k++)
            {
                int i = k < 0 ? k + length : k;
                if (i % LoopControlInterval == 0)
                {
                    float turn = (float)i / length;
                    edge.Set(2400f * MathF.Pow(2f, 0.2f * Wave(turn, 3, 0.4f)), 0.9f, SampleRate);
                    carve = 1f + 0.18f * Wave(turn, 2, 0.2f) + 0.1f * Wave(turn, 7, 0.6f);
                }

                // Individual ice crystals shearing off, riding on the steady hiss. They are applied
                // before the treble roll-off, which takes the fizz off their edges.
                grain = Grain(grain, grainDecay, grainChance, grainSeed, i);
                float white = Rng.NoiseAt(seed, i);
                float value = 0.6f * hiss.HighPass(white) + 0.9f * edge.BandPass(white);
                loop[i] = air.LowPass(value * (0.45f + 0.55f * grain)) * carve;
            }

            return FinishLoop(loop, 0.5f);
        }

        private static float[] GrindLoop(ref Rng rng)
        {
            // Inharmonic on purpose: related pitches would turn the scrape into a chord
            float[] ringHz = { 1170f, 2260f, 3410f, 4930f };
            float[] ringGain = { 1f, 0.8f, 0.7f, 0.5f };

            // 226 cycles in two seconds: a 113 Hz stick-slip chatter that still wraps exactly
            const int ChatterCycles = 226;

            int length = Samples(2f);
            var scrape = new float[length];
            var ring = new float[length];
            var band = new Svf(3200f, 0.9f, SampleRate);
            var rings = new Biquad[ringHz.Length];
            for (int r = 0; r < rings.Length; r++)
            {
                rings[r] = Biquad.BandPass(ringHz[r], 28f, SampleRate);
            }

            uint seed = rng.NextUInt();
            uint roughSeed = rng.NextUInt();
            float roughChance = 90f / SampleRate;
            float roughDecay = Dsp.DecayRate(0.008f, SampleRate);
            float rough = 0f;
            double scrapeEnergy = 0.0;
            double ringEnergy = 0.0;

            for (int k = -LoopWarmup; k < length; k++)
            {
                int i = k < 0 ? k + length : k;
                float turn = (float)i / length;
                if (i % LoopControlInterval == 0)
                {
                    band.Set(3200f * MathF.Pow(2f, 0.15f * Wave(turn, 3, 0.4f)), 0.9f, SampleRate);
                }

                rough = Grain(rough, roughDecay, roughChance, roughSeed, i);
                float chatter = 1f - 0.35f * (0.5f + 0.5f * Dsp.Sine(ChatterCycles * turn + 0.25f));

                float friction = band.BandPass(Rng.NoiseAt(seed, i)) * (0.3f + 0.7f * rough) * chatter;
                float rung = 0f;
                for (int r = 0; r < rings.Length; r++)
                {
                    rung += rings[r].Process(friction) * ringGain[r];
                }

                scrape[i] = friction;
                ring[i] = rung;
                if (k < 0) continue;

                scrapeEnergy += friction * friction;
                ringEnergy += rung * rung;
            }

            // The ringing sits a little above the raw scrape
            MixRelative(scrape, scrapeEnergy, ring, ringEnergy, 1.33f);
            return FinishLoop(scrape, 0.6f);
        }

        private static float[] BreathLoop(ref Rng rng)
        {
            // Three breaths per loop (75 a minute: an animal at a hard run), no two quite alike
            const int Breaths = 3;
            float[] effort = { 1f, 0.82f, 0.93f };
            float[] throat = { 1f, 1.06f, 0.96f };

            // Whole cycles per loop: the throat rattle (37.5 Hz) and the voiced buzz under it (62.5 Hz)
            const int RattleCycles = 90;
            const int BuzzCycles = 150;
            const float Floor = 0.06f;

            int length = Samples(2.4f);
            var loop = new float[length];
            var inhaleLow = new Svf(700f, 1.6f, SampleRate);
            var inhaleHigh = new Svf(1500f, 2f, SampleRate);
            var exhaleLow = new Svf(380f, 1.8f, SampleRate);
            var exhaleHigh = new Svf(900f, 2.5f, SampleRate);
            var chest = new Svf(220f, 0.7f, SampleRate);
            var buzzTilt = new OnePole(500f, SampleRate);
            var floorTone = new OnePole(500f, SampleRate);
            uint seed = rng.NextUInt();
            float buzzIncrement = (float)BuzzCycles / length;
            float inhale = 0f;
            float exhale = 0f;

            for (int k = -LoopWarmup; k < length; k++)
            {
                int i = k < 0 ? k + length : k;
                float turn = (float)i / length;
                if (i % LoopControlInterval == 0)
                {
                    float cycle = turn * Breaths;
                    int breath = Math.Min((int)cycle, Breaths - 1);
                    float p = cycle - breath;

                    // Each breath: a short airy in-breath, a beat, then a longer, rougher out-breath.
                    // Both are silent for the first and last 7% so the loop point falls in the pause.
                    inhale = Ramp(p, 0.07f, 0.2f) * (1f - Ramp(p, 0.3f, 0.44f)) * (0.85f + 0.15f * effort[breath]);
                    exhale = Ramp(p, 0.5f, 0.57f) * (1f - Ramp(p, 0.64f, 0.93f)) * effort[breath];

                    // The mouth closes through the out-breath, so its resonances sink
                    float sink = 1f - 0.2f * Ramp(p, 0.55f, 0.93f);
                    exhaleLow.Set(380f * throat[breath] * sink, 1.8f, SampleRate);
                    exhaleHigh.Set(900f * throat[breath] * sink, 2.5f, SampleRate);
                }

                float buzzPhase = BuzzCycles * turn;
                buzzPhase -= MathF.Floor(buzzPhase);
                float buzz = buzzTilt.LowPass(2f * buzzPhase - 1f - Dsp.PolyBlep(buzzPhase, buzzIncrement));

                float pulse = 0.5f + 0.5f * Dsp.Sine(RattleCycles * turn + 0.25f);
                float rattle = 1f - 0.55f * (1f - pulse * pulse);

                float white = Rng.NoiseAt(seed, i);
                float air = inhaleLow.BandPass(white) + 0.4f * inhaleHigh.BandPass(white);
                float source = white * rattle + 0.9f * buzz * rattle;
                float wet = exhaleLow.BandPass(source) + 0.45f * exhaleHigh.BandPass(source)
                    + 0.2f * chest.LowPass(source);

                loop[i] = 0.55f * air * inhale + wet * exhale + Floor * floorTone.LowPass(white);
            }

            return FinishLoop(loop, 0.6f);
        }

        private static float[] RumbleLoop(ref Rng rng)
        {
            int length = Samples(3f);
            var loop = new float[length];
            var pink = new Pinking();
            var deep = new Svf(150f, 0.7f, SampleRate);
            var body = new Svf(300f, 0.8f, SampleRate);
            var grit = new Svf(750f, 0.8f, SampleRate);
            uint seed = rng.NextUInt();
            float heave = 1f;

            for (int k = -LoopWarmup; k < length; k++)
            {
                int i = k < 0 ? k + length : k;
                if (i % LoopControlInterval == 0)
                {
                    float turn = (float)i / length;
                    heave = 1f + 0.25f * Wave(turn, 2, 0.45f) + 0.15f * Wave(turn, 5, 0.1f);
                }

                // The bands around 300 and 750 Hz carry the rumble on speakers with no bass
                float rough = pink.Process(Rng.NoiseAt(seed, i));
                loop[i] = (deep.LowPass(rough) + 1.3f * body.BandPass(rough) + 0.6f * grit.BandPass(rough)) * heave;
            }
            LevelRms(loop, NoiseRms);

            // Boulders landing and rocks knocking together inside the slide. None is placed
            // near the loop point, so the wrap falls in plain rumble.
            for (int i = 0; i < 7; i++)
            {
                float at = 0.15f + 2.3f * (i + rng.NextFloat()) / 7f;
                float[] thump = Tone(0.4f, rng.Range(95f, 130f), rng.Range(45f, 60f), 0.05f, Pure);
                Perc(thump, 0.01f, rng.Range(0.07f, 0.11f));
                Mix(loop, thump, at, rng.Range(0.35f, 0.7f));
            }
            for (int i = 0; i < 16; i++)
            {
                float at = 0.15f + 2.6f * (i + rng.NextFloat()) / 16f;
                float[] knock = Modes(0.2f, rng.Range(140f, 520f), rng.Range(0.03f, 0.06f), Rock);
                Fade(knock, 0.001f, 0.02f);
                Mix(loop, knock, at, rng.Range(0.25f, 0.6f));
            }

            return FinishLoop(loop, 0.7f);
        }

        /// <summary>
        /// The board skittering over glacier ice instead of snow: a glassy hiss that judders as
        /// the edge chatters, a faint singing edge and crystal ticks.
        /// </summary>
        private static float[] IceLoop(ref Rng rng)
        {
            const int ChatterCycles = 68;   // a 34 Hz judder that still wraps exactly in two seconds

            int length = Samples(2f);
            var bed = new float[length];
            var sing = new float[length];
            var ticks = new float[length];
            var hiss = new Svf(2600f, 0.7f, SampleRate);
            var edge = new Svf(3300f, 12f, SampleRate);
            var crystal = new Svf(5200f, 1.2f, SampleRate);
            var body = new Svf(240f, 1.5f, SampleRate);
            uint seed = rng.NextUInt();
            uint grainSeed = rng.NextUInt();
            float grainChance = 140f / SampleRate;
            float grainDecay = Dsp.DecayRate(0.002f, SampleRate);
            float grain = 0f;
            float sway = 1f;
            float swell = 0.5f;
            double bedEnergy = 0.0;
            double singEnergy = 0.0;
            double tickEnergy = 0.0;

            for (int k = -LoopWarmup; k < length; k++)
            {
                int i = k < 0 ? k + length : k;
                float turn = (float)i / length;
                if (i % LoopControlInterval == 0)
                {
                    edge.Set(3300f * MathF.Pow(2f, 0.2f * Wave(turn, 2, 0.3f)), 12f, SampleRate);
                    sway = 1f + 0.2f * Wave(turn, 3, 0.15f) + 0.1f * Wave(turn, 7, 0.55f);
                    float s = 0.5f + 0.5f * Wave(turn, 1, 0.7f);
                    swell = 0.2f + 0.8f * s * s;
                }

                grain = Grain(grain, grainDecay, grainChance, grainSeed, i);
                float white = Rng.NoiseAt(seed, i);
                float chatter = 1f - 0.35f * (0.5f + 0.5f * Dsp.Sine(ChatterCycles * turn + 0.25f));

                float glass = (0.8f * hiss.HighPass(white) + 0.5f * body.BandPass(white)) * chatter * sway;
                float singing = edge.BandPass(white) * swell * sway;
                float tick = crystal.BandPass(white) * grain;
                bed[i] = glass;
                sing[i] = singing;
                ticks[i] = tick;
                if (k < 0) continue;

                bedEnergy += glass * glass;
                singEnergy += singing * singing;
                tickEnergy += tick * tick;
            }

            MixRelative(bed, bedEnergy, sing, singEnergy, 0.35f);
            MixRelative(bed, bedEnergy, ticks, tickEnergy, 0.5f);
            return FinishLoop(bed, 0.5f);
        }

        private static float[] StormLoop(ref Rng rng)
        {
            // Three narrow resonances whose pitch and strength drift independently: the moans
            float[] howlHz = { 310f, 520f, 860f };
            float[] howlQ = { 12f, 10f, 10f };
            float[] howlRange = { 0.3f, 0.28f, 0.22f };
            float[] howlMix = { 0.75f, 0.65f, 0.45f };

            int length = Samples(6f);
            var bed = new float[length];
            var howls = new float[howlHz.Length][];
            var filters = new Svf[howlHz.Length];
            var swells = new float[howlHz.Length];
            for (int h = 0; h < howls.Length; h++)
            {
                howls[h] = new float[length];
                filters[h] = new Svf(howlHz[h], howlQ[h], SampleRate);
            }

            var pink = new Pinking();
            var lowCut = new OnePole(200f, SampleRate);
            var highCut = new OnePole(4000f, SampleRate);
            var howlEnergy = new double[howlHz.Length];
            uint seed = rng.NextUInt();
            double bedEnergy = 0.0;
            float gust = 1f;

            for (int k = -LoopWarmup; k < length; k++)
            {
                int i = k < 0 ? k + length : k;
                if (i % LoopControlInterval == 0)
                {
                    float turn = (float)i / length;
                    gust = 1f + 0.35f * (0.6f * Wave(turn, 1, 0.8f) + 0.4f * Wave(turn, 4, 0.25f));

                    for (int h = 0; h < howls.Length; h++)
                    {
                        float glide = 0.65f * Wave(turn, h + 1, 0.1f + 0.23f * h)
                            + 0.35f * Wave(turn, 2 * h + 3, 0.5f + 0.31f * h);
                        filters[h].Set(howlHz[h] * MathF.Pow(2f, howlRange[h] * glide), howlQ[h], SampleRate);

                        float swell = 0.5f + 0.5f * Wave(turn, 2 - h % 2, 0.62f + 0.37f * h);
                        swells[h] = 0.15f + 0.85f * swell * swell;
                    }
                }

                float white = Rng.NoiseAt(seed, i);
                float air = highCut.LowPass(lowCut.HighPass(pink.Process(white))) * gust;
                bed[i] = air;
                if (k >= 0) bedEnergy += air * air;

                for (int h = 0; h < howls.Length; h++)
                {
                    float howl = filters[h].BandPass(white) * swells[h] * gust;
                    howls[h][i] = howl;
                    if (k >= 0) howlEnergy[h] += howl * howl;
                }
            }

            for (int h = 0; h < howls.Length; h++)
            {
                MixRelative(bed, bedEnergy, howls[h], howlEnergy[h], howlMix[h]);
            }
            return FinishLoop(bed, 0.6f);
        }
    }
}
