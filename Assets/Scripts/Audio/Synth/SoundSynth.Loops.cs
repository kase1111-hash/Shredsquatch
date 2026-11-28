using System;

namespace Shredsquatch.Audio.Synth
{
    // Ambience loops. Each is made seamless by construction: every modulator completes a
    // whole number of cycles per loop, and the noise is rendered twice from the same seed so
    // that on the kept (second) pass every filter starts in exactly the state it ends in.
    public static partial class SoundSynth
    {
        private const int WarmupPasses = 2;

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

        private static float[] WindLoop(ref Rng rng)
        {
            int length = Samples(4f);
            var bed = new float[length];
            var hump = new float[length];
            var pink = new Pinking();
            var lowCut = new OnePole(90f, SampleRate);
            var highCut = new OnePole(3200f, SampleRate);
            var band = new Svf(550f, 0.7f, SampleRate);
            float swell = 1f;

            for (int pass = 0; pass < WarmupPasses; pass++)
            {
                Rng noise = rng;
                for (int i = 0; i < length; i++)
                {
                    if (i % ControlInterval == 0)
                    {
                        float turn = (float)i / length;
                        float sway = 0.6f * Wave(turn, 1, 0.13f) + 0.4f * Wave(turn, 3, 0.71f);
                        float gust = 0.55f * Wave(turn, 2, 0.37f) + 0.45f * Wave(turn, 5, 0.05f);

                        // A very wide band drifting about: movement without any pitch to whistle
                        band.Set(550f * MathF.Pow(2f, 0.45f * sway), 0.7f, SampleRate);
                        swell = 1f + 0.22f * gust;
                    }

                    float white = noise.NextBipolar();
                    bed[i] = highCut.LowPass(lowCut.HighPass(pink.Process(white))) * swell;
                    hump[i] = band.BandPass(white) * swell;
                }
            }

            LevelRms(bed, NoiseRms);
            LevelRms(hump, NoiseRms);
            Mix(bed, hump, 0f, 0.6f);
            return FinishLoop(bed, 0.5f);
        }

        private static float[] SnowLoop(ref Rng rng)
        {
            int length = Samples(2f);
            var loop = new float[length];
            var hiss = new Svf(1000f, 0.7f, SampleRate);
            var air = new Svf(6500f, 0.7f, SampleRate);
            var edge = new Svf(2400f, 0.9f, SampleRate);
            float grainChance = 260f / SampleRate;
            float grainDecay = Dsp.DecayRate(0.003f, SampleRate);
            float grain = 0f;
            float carve = 1f;

            for (int pass = 0; pass < WarmupPasses; pass++)
            {
                Rng noise = rng;
                for (int i = 0; i < length; i++)
                {
                    if (i % ControlInterval == 0)
                    {
                        float turn = (float)i / length;
                        edge.Set(2400f * MathF.Pow(2f, 0.2f * Wave(turn, 3, 0.4f)), 0.9f, SampleRate);
                        carve = 1f + 0.18f * Wave(turn, 2, 0.2f) + 0.1f * Wave(turn, 7, 0.6f);
                    }

                    // Individual ice crystals shearing off: random grains riding on the steady hiss
                    if (noise.NextFloat() < grainChance) grain = MathF.Max(grain, 0.3f + 0.7f * noise.NextFloat());
                    grain *= grainDecay;

                    // The grains are applied before the treble roll-off, which takes the fizz off their edges
                    float white = noise.NextBipolar();
                    float value = 0.6f * hiss.HighPass(white) + 0.9f * edge.BandPass(white);
                    loop[i] = air.LowPass(value * (0.45f + 0.55f * grain)) * carve;
                }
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

            float roughChance = 90f / SampleRate;
            float roughDecay = Dsp.DecayRate(0.008f, SampleRate);
            float rough = 0f;

            for (int pass = 0; pass < WarmupPasses; pass++)
            {
                Rng noise = rng;
                for (int i = 0; i < length; i++)
                {
                    float turn = (float)i / length;
                    if (i % ControlInterval == 0)
                    {
                        band.Set(3200f * MathF.Pow(2f, 0.15f * Wave(turn, 3, 0.4f)), 0.9f, SampleRate);
                    }

                    if (noise.NextFloat() < roughChance) rough = MathF.Max(rough, 0.4f + 0.6f * noise.NextFloat());
                    rough *= roughDecay;
                    float chatter = 1f - 0.35f * (0.5f + 0.5f * MathF.Cos(Dsp.TwoPi * ChatterCycles * turn));

                    float friction = band.BandPass(noise.NextBipolar()) * (0.3f + 0.7f * rough) * chatter;
                    float rung = 0f;
                    for (int r = 0; r < rings.Length; r++)
                    {
                        rung += rings[r].Process(friction) * ringGain[r];
                    }

                    scrape[i] = friction;
                    ring[i] = rung;
                }
            }

            LevelRms(scrape, NoiseRms);
            LevelRms(ring, NoiseRms);
            Dsp.Scale(scrape, 0.6f);
            Mix(scrape, ring, 0f, 0.8f);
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
            float buzzIncrement = (float)BuzzCycles / length;
            float inhale = 0f;
            float exhale = 0f;

            for (int pass = 0; pass < WarmupPasses; pass++)
            {
                Rng noise = rng;
                for (int i = 0; i < length; i++)
                {
                    float turn = (float)i / length;
                    if (i % ControlInterval == 0)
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

                    float pulse = 0.5f + 0.5f * MathF.Cos(Dsp.TwoPi * RattleCycles * turn);
                    float rattle = 1f - 0.55f * (1f - pulse * pulse);

                    float white = noise.NextBipolar();
                    float air = inhaleLow.BandPass(white) + 0.4f * inhaleHigh.BandPass(white);
                    float source = white * rattle + 0.9f * buzz * rattle;
                    float wet = exhaleLow.BandPass(source) + 0.45f * exhaleHigh.BandPass(source)
                        + 0.2f * chest.LowPass(source);

                    loop[i] = 0.55f * air * inhale + wet * exhale + Floor * floorTone.LowPass(white);
                }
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
            float heave = 1f;

            for (int pass = 0; pass < WarmupPasses; pass++)
            {
                Rng noise = rng;
                for (int i = 0; i < length; i++)
                {
                    if (i % ControlInterval == 0)
                    {
                        float turn = (float)i / length;
                        heave = 1f + 0.25f * Wave(turn, 2, 0.45f) + 0.15f * Wave(turn, 5, 0.1f);
                    }

                    // The band around 300 Hz is what carries the rumble on speakers with no bass
                    float rough = pink.Process(noise.NextBipolar());
                    loop[i] = (deep.LowPass(rough) + 1.3f * body.BandPass(rough) + 0.6f * grit.BandPass(rough)) * heave;
                }
            }
            LevelRms(loop, NoiseRms);

            // Boulders landing and rocks knocking together inside the slide. None is placed
            // near the loop point, so the wrap falls in plain rumble.
            var events = new Rng(rng.NextUInt());
            for (int i = 0; i < 7; i++)
            {
                float at = 0.15f + 2.3f * (i + events.NextFloat()) / 7f;
                float[] thump = Tone(0.4f, events.Range(95f, 130f), events.Range(45f, 60f), 0.05f, Pure);
                Perc(thump, 0.01f, events.Range(0.07f, 0.11f));
                Mix(loop, thump, at, events.Range(0.35f, 0.7f));
            }
            for (int i = 0; i < 16; i++)
            {
                float at = 0.15f + 2.6f * (i + events.NextFloat()) / 16f;
                float[] knock = Modes(0.2f, events.Range(140f, 520f), events.Range(0.03f, 0.06f), Rock);
                Fade(knock, 0.001f, 0.02f);
                Mix(loop, knock, at, events.Range(0.25f, 0.6f));
            }

            return FinishLoop(loop, 0.7f);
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
            float gust = 1f;

            for (int pass = 0; pass < WarmupPasses; pass++)
            {
                Rng noise = rng;
                for (int i = 0; i < length; i++)
                {
                    if (i % ControlInterval == 0)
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

                    float white = noise.NextBipolar();
                    bed[i] = highCut.LowPass(lowCut.HighPass(pink.Process(white))) * gust;
                    for (int h = 0; h < howls.Length; h++)
                    {
                        howls[h][i] = filters[h].BandPass(white) * swells[h] * gust;
                    }
                }
            }

            LevelRms(bed, NoiseRms);
            for (int h = 0; h < howls.Length; h++)
            {
                LevelRms(howls[h], NoiseRms);
                Mix(bed, howls[h], 0f, howlMix[h]);
            }
            return FinishLoop(bed, 0.6f);
        }
    }
}
