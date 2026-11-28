using System;

namespace Shredsquatch.Audio.Synth
{
    // The building blocks the sound recipes are assembled from. Generators return a new
    // layer at unit level (peaks near 1), processors reshape a layer in place, and Mix adds
    // it to the sound, so a recipe's mix gains read directly as relative loudness.
    public static partial class SoundSynth
    {
        private enum Pass
        {
            Low,
            Band,
            High
        }

        /// <summary>Partials of a struck object: frequency ratios, relative levels and relative ring times.</summary>
        private sealed class ModeSet
        {
            public readonly float[] Ratios;
            public readonly float[] Gains;
            public readonly float[] Decays;

            public ModeSet(float[] ratios, float[] gains, float[] decays)
            {
                Ratios = ratios;
                Gains = gains;
                Decays = decays;
            }
        }

        // Harmonic level tables for Tone and Slide (index 0 is the fundamental)
        private static readonly float[] Pure = { 1f };
        private static readonly float[] Soft = { 1f, 0.12f, 0.04f };
        private static readonly float[] Warm = { 1f, 0.3f, 0.1f };
        private static readonly float[] Blip = { 1f, 0.4f, 0.2f, 0.08f };
        private static readonly float[] Hollow = { 1f, 0f, 0.33f, 0f, 0.2f };

        // Free-bar partials (glockenspiel): clean and bright without sounding out of tune
        private static readonly ModeSet Chime = new ModeSet(
            new[] { 1f, 2.76f, 5.4f, 8.93f },
            new[] { 1f, 0.4f, 0.16f, 0.06f },
            new[] { 1f, 0.5f, 0.28f, 0.15f });

        // Harmonic partials whose upper ones die first: a plucked string
        private static readonly ModeSet Pluck = new ModeSet(
            new[] { 1f, 2f, 3f, 4f, 5f },
            new[] { 1f, 0.7f, 0.45f, 0.25f, 0.12f },
            new[] { 1f, 0.75f, 0.55f, 0.4f, 0.3f });

        // Inharmonic clang of a steel rail or box edge
        private static readonly ModeSet Metal = new ModeSet(
            new[] { 1f, 1.597f, 2.382f, 3.376f, 4.756f, 6.54f },
            new[] { 0.8f, 1f, 0.8f, 0.6f, 0.4f, 0.25f },
            new[] { 1f, 1.2f, 0.9f, 0.7f, 0.5f, 0.35f });

        // Dull knock of the board's wood core
        private static readonly ModeSet Board = new ModeSet(
            new[] { 1f, 2.15f, 3.9f },
            new[] { 1f, 0.5f, 0.2f },
            new[] { 1f, 0.7f, 0.4f });

        // Dense, quickly damped partials of rock
        private static readonly ModeSet Rock = new ModeSet(
            new[] { 1f, 1.63f, 2.74f, 4.58f, 6.3f },
            new[] { 1f, 0.8f, 0.7f, 0.4f, 0.25f },
            new[] { 1f, 0.8f, 0.6f, 0.4f, 0.3f });

        // Filtered noise layers are levelled to this RMS, which puts their peaks near 1
        private const float NoiseRms = 0.25f;

        // Loops meet the soft clipper at this RMS: only the tallest noise peaks get rounded off
        private const float LoopRms = 0.22f;

        // Swept filters retune this often; fast enough to be smooth, cheap next to a per-sample tan()
        private const int ControlInterval = 16;

        // The loops' modulators all move slower than 2 Hz, so they can be updated less often
        private const int LoopControlInterval = 64;

        private const float FadeOutSeconds = 0.012f;

        private static int Samples(float seconds)
        {
            return (int)MathF.Round(seconds * SampleRate);
        }

        #region Generators

        /// <summary>
        /// White noise through a 12 dB/octave filter whose cutoff sweeps geometrically from
        /// <paramref name="startHz"/> to <paramref name="endHz"/>, held at an even level across the sweep.
        /// </summary>
        private static float[] NoiseBand(float seconds, ref Rng rng, Pass pass, float startHz, float endHz, float q)
        {
            var layer = new float[Samples(seconds)];
            var filter = new Svf(startHz, q, SampleRate);
            float ratio = endHz / startHz;
            float centre = MathF.Sqrt(startHz * endHz);
            float nyquist = SampleRate * 0.5f;
            float gain = 1f;

            for (int i = 0; i < layer.Length; i++)
            {
                if (ratio != 1f && i % ControlInterval == 0)
                {
                    float hz = startHz * MathF.Pow(ratio, (float)i / layer.Length);
                    filter.Set(hz, q, SampleRate);

                    // A unity-gain filter passes more noise power the wider it opens; undo that
                    gain = pass == Pass.High
                        ? MathF.Sqrt((nyquist - centre) / MathF.Max(nyquist - hz, 1000f))
                        : MathF.Sqrt(centre / hz);
                }

                float white = rng.NextBipolar();
                float value = pass == Pass.Low ? filter.LowPass(white)
                    : pass == Pass.Band ? filter.BandPass(white)
                    : filter.HighPass(white);
                layer[i] = value * gain;
            }

            LevelRms(layer, NoiseRms);
            return layer;
        }

        /// <summary>
        /// Harmonic tone whose pitch settles exponentially from <paramref name="startHz"/> onto
        /// <paramref name="endHz"/> with time constant <paramref name="tau"/>: struck skins, bloops, held notes.
        /// </summary>
        private static float[] Tone(float seconds, float startHz, float endHz, float tau, float[] gains)
        {
            return Harmonic(seconds, startHz, endHz, tau, gains);
        }

        /// <summary>Harmonic tone gliding geometrically (evenly in pitch) across its whole length.</summary>
        private static float[] Slide(float seconds, float startHz, float endHz, float[] gains)
        {
            return Harmonic(seconds, startHz, endHz, 0f, gains);
        }

        private static float[] Harmonic(float seconds, float startHz, float endHz, float tau, float[] gains)
        {
            var layer = new float[Samples(seconds)];
            float highest = MathF.Max(startHz, endHz);
            float settle = tau > 0f ? Dsp.DecayRate(tau, SampleRate) : 0f;
            float step = MathF.Pow(endHz / startHz, 1f / Math.Max(1, layer.Length));
            float hz = startHz;
            float offset = startHz - endHz;
            float phase = 0f;

            // Harmonics that would pass Nyquist anywhere in the glide are left out rather than aliased
            int count = 0;
            float norm = 0f;
            while (count < gains.Length && highest * (count + 1) < SampleRate * 0.45f)
            {
                norm += MathF.Abs(gains[count]);
                count++;
            }
            if (count == 0) return layer;

            for (int i = 0; i < layer.Length; i++)
            {
                float value = gains[0] * Dsp.Sine(phase);
                for (int h = 1; h < count; h++)
                {
                    if (gains[h] != 0f) value += gains[h] * Dsp.Sine(phase * (h + 1));
                }
                layer[i] = value / norm;

                phase += hz / SampleRate;
                if (phase >= 1f) phase -= 1f;

                if (tau > 0f)
                {
                    offset *= settle;
                    hz = endHz + offset;
                }
                else
                {
                    hz *= step;
                }
            }
            return layer;
        }

        /// <summary>Sum of exponentially damped sine partials: anything struck and left to ring.</summary>
        private static float[] Modes(float seconds, float baseHz, float tau, ModeSet set)
        {
            var layer = new float[Samples(seconds)];
            float norm = 0f;

            for (int m = 0; m < set.Ratios.Length; m++)
            {
                float hz = baseHz * set.Ratios[m];
                if (hz >= SampleRate * 0.45f) continue;

                // A damped sine is the impulse response of a two-pole resonator, so each sample
                // costs two multiplies instead of a sine. Doubles keep low partials in tune.
                double w = 2.0 * Math.PI * hz / SampleRate;
                double r = Math.Exp(-1.0 / (tau * set.Decays[m] * SampleRate));
                double a1 = 2.0 * r * Math.Cos(w);
                double a2 = -r * r;
                double previous = 0.0;
                double current = set.Gains[m] * r * Math.Sin(w);
                norm += set.Gains[m];

                for (int i = 1; i < layer.Length; i++)
                {
                    layer[i] += (float)current;
                    double next = a1 * current + a2 * previous;
                    previous = current;
                    current = next;
                }
            }

            if (norm > 0f) Dsp.Scale(layer, 1f / norm);
            return layer;
        }

        /// <summary>Band-limited sawtooth gliding geometrically from <paramref name="startHz"/> to <paramref name="endHz"/>.</summary>
        private static float[] SawTone(float seconds, float startHz, float endHz)
        {
            var layer = new float[Samples(seconds)];
            var osc = new Osc(0.5f);
            float step = MathF.Pow(endHz / startHz, 1f / Math.Max(1, layer.Length));
            float increment = startHz / SampleRate;

            for (int i = 0; i < layer.Length; i++)
            {
                layer[i] = osc.Saw(increment);
                increment *= step;
            }
            return layer;
        }

        /// <summary>Band-limited pulse wave at a fixed pitch.</summary>
        private static float[] PulseTone(float seconds, float hz, float width)
        {
            var layer = new float[Samples(seconds)];
            var osc = new Osc(0f);
            float increment = hz / SampleRate;

            for (int i = 0; i < layer.Length; i++)
            {
                layer[i] = osc.Pulse(increment, width) * 0.5f;
            }
            return layer;
        }

        #endregion

        #region Processors

        /// <summary>12 dB/octave filter, optionally swept geometrically across the layer.</summary>
        private static void Filter(float[] layer, Pass pass, float startHz, float endHz, float q)
        {
            var filter = new Svf(startHz, q, SampleRate);
            float ratio = endHz / startHz;

            for (int i = 0; i < layer.Length; i++)
            {
                if (ratio != 1f && i % ControlInterval == 0)
                {
                    filter.Set(startHz * MathF.Pow(ratio, (float)i / layer.Length), q, SampleRate);
                }

                float x = layer[i];
                layer[i] = pass == Pass.Low ? filter.LowPass(x)
                    : pass == Pass.Band ? filter.BandPass(x)
                    : filter.HighPass(x);
            }
        }

        /// <summary>Gentle 6 dB/octave treble roll-off.</summary>
        private static void LowPass(float[] layer, float hz)
        {
            var filter = new OnePole(hz, SampleRate);
            for (int i = 0; i < layer.Length; i++)
            {
                layer[i] = filter.LowPass(layer[i]);
            }
        }

        /// <summary>Gentle 6 dB/octave bass roll-off.</summary>
        private static void HighPass(float[] layer, float hz)
        {
            var filter = new OnePole(hz, SampleRate);
            for (int i = 0; i < layer.Length; i++)
            {
                layer[i] = filter.HighPass(layer[i]);
            }
        }

        /// <summary>
        /// Percussive envelope: linear attack, then exponential decay with time constant
        /// <paramref name="tau"/>. The last few milliseconds ramp to zero so a layer shorter
        /// than its own decay still ends cleanly.
        /// </summary>
        private static void Perc(float[] layer, float attack, float tau)
        {
            int attackSamples = Math.Max(1, Samples(attack));
            int releaseSamples = Math.Max(1, Math.Min(layer.Length / 4, Samples(0.003f)));
            float decay = Dsp.DecayRate(tau, SampleRate);
            float level = 1f;

            for (int i = 0; i < layer.Length; i++)
            {
                if (i < attackSamples)
                {
                    layer[i] *= (float)i / attackSamples;
                }
                else
                {
                    layer[i] *= level;
                    level *= decay;
                }

                int remaining = layer.Length - 1 - i;
                if (remaining < releaseSamples) layer[i] *= (float)remaining / releaseSamples;
            }
        }

        /// <summary>Gain envelope drawn through (seconds, level) breakpoints, straight lines between them.</summary>
        private static void Shape(float[] layer, params (float time, float level)[] points)
        {
            int last = points.Length - 1;
            int segment = 0;

            for (int i = 0; i < layer.Length; i++)
            {
                float now = (float)i / SampleRate;
                while (segment < last && now >= points[segment + 1].time)
                {
                    segment++;
                }

                float level = points[segment].level;
                if (segment < last && now > points[segment].time)
                {
                    (float time, float level) a = points[segment];
                    (float time, float level) b = points[segment + 1];
                    level += (b.level - a.level) * (now - a.time) / (b.time - a.time);
                }
                layer[i] *= level;
            }
        }

        /// <summary>Raised-cosine fades at the two ends of a layer, so it can start and stop without a click.</summary>
        private static void Fade(float[] layer, float fadeIn, float fadeOut)
        {
            int inSamples = Math.Min(Samples(fadeIn), layer.Length);
            for (int i = 0; i < inSamples; i++)
            {
                layer[i] *= 0.5f - 0.5f * MathF.Cos(MathF.PI * i / inSamples);
            }

            int outSamples = Math.Min(Samples(fadeOut), layer.Length);
            for (int i = 0; i < outSamples; i++)
            {
                layer[layer.Length - 1 - i] *= 0.5f - 0.5f * MathF.Cos(MathF.PI * i / outSamples);
            }
        }

        /// <summary>
        /// Breaks a layer into randomly timed grains that each die away over <paramref name="tau"/> seconds:
        /// the crunch of compacting snow or sliding gravel.
        /// </summary>
        private static void Granulate(float[] layer, ref Rng rng, float grainsPerSecond, float tau)
        {
            float chance = grainsPerSecond / SampleRate;
            float decay = Dsp.DecayRate(tau, SampleRate);
            float level = 1f;

            for (int i = 0; i < layer.Length; i++)
            {
                if (rng.NextFloat() < chance)
                {
                    level = MathF.Max(level, 0.35f + 0.65f * rng.NextFloat());
                }
                layer[i] *= level;
                level *= decay;
            }

            // Grains are spiky, so this layer is levelled by its peak rather than its RMS
            Dsp.Normalize(layer, 1f);
        }

        /// <summary>Soft saturation; a drive above 1 adds harmonics and squares off peaks.</summary>
        private static void Saturate(float[] layer, float drive)
        {
            for (int i = 0; i < layer.Length; i++)
            {
                layer[i] = Dsp.SoftClip(layer[i] * drive);
            }
        }

        /// <summary>
        /// Saturates a finished mix with its peak brought to <paramref name="drive"/> first, so the
        /// amount of squashing does not depend on how many layers happened to add up.
        /// </summary>
        private static void Punch(float[] sound, float drive)
        {
            Dsp.Normalize(sound, drive);
            Saturate(sound, 1f);
        }

        /// <summary>Sinusoidal amplitude wobble between 1 - depth and 1.</summary>
        private static void Tremolo(float[] layer, float hz, float depth)
        {
            for (int i = 0; i < layer.Length; i++)
            {
                float wobble = 0.5f + 0.5f * Dsp.Sine(hz * i / SampleRate + 0.25f);
                layer[i] *= 1f - depth * wobble;
            }
        }

        /// <summary>Scales a layer to the given RMS level.</summary>
        private static void LevelRms(float[] layer, float rms)
        {
            double energy = 0.0;
            for (int i = 0; i < layer.Length; i++)
            {
                energy += layer[i] * layer[i];
            }
            if (energy > 0.0) Dsp.Scale(layer, rms / (float)Math.Sqrt(energy / layer.Length));
        }

        /// <summary>
        /// Adds <paramref name="layer"/> to <paramref name="bed"/> at <paramref name="level"/> times the
        /// bed's own RMS. The energies (sums of squares) are passed in because the loops that
        /// use this gather them while rendering, which saves a pass over several seconds of audio.
        /// </summary>
        private static void MixRelative(float[] bed, double bedEnergy, float[] layer, double layerEnergy, float level)
        {
            if (layerEnergy <= 0.0) return;

            float gain = level * (float)Math.Sqrt(bedEnergy / layerEnergy);
            for (int i = 0; i < bed.Length; i++)
            {
                bed[i] += layer[i] * gain;
            }
        }

        /// <summary>Adds a layer into the sound starting <paramref name="at"/> seconds in; anything past the end is dropped.</summary>
        private static void Mix(float[] sound, float[] layer, float at, float gain)
        {
            int offset = Samples(at);
            int count = Math.Min(layer.Length, sound.Length - offset);
            for (int i = 0; i < count; i++)
            {
                sound[offset + i] += layer[i] * gain;
            }
        }

        /// <summary>Adds feedback echoes of the whole sound to itself.</summary>
        private static void AddEcho(float[] sound, float delay, float feedback, float dampingHz, float mix)
        {
            var echo = new Echo(Samples(delay), feedback, dampingHz, SampleRate);
            for (int i = 0; i < sound.Length; i++)
            {
                sound[i] += echo.Process(sound[i]) * mix;
            }
        }

        /// <summary>Adds a reverb tail (60 dB decay time <paramref name="decay"/> seconds) of the whole sound to itself.</summary>
        private static void AddReverb(float[] sound, float decay, float dampingHz, float mix)
        {
            var reverb = new Reverb(SampleRate, decay, dampingHz);
            for (int i = 0; i < sound.Length; i++)
            {
                sound[i] += reverb.Process(sound[i]) * mix;
            }
        }

        #endregion

        #region Notes

        /// <summary>One plain note: a harmonic tone with a percussive envelope.</summary>
        private static void Note(float[] sound, float at, float seconds, float midi, float gain, float[] timbre, float tau)
        {
            float hz = Dsp.MidiToHz(midi);
            float[] note = Tone(seconds, hz, hz, 1f, timbre);
            Perc(note, 0.002f, tau);
            Mix(sound, note, at, gain);
        }

        /// <summary>One struck note (chime, pluck) ringing with time constant <paramref name="tau"/>.</summary>
        private static void Struck(float[] sound, float at, float seconds, float midi, float gain, ModeSet set, float tau)
        {
            float[] note = Modes(seconds, Dsp.MidiToHz(midi), tau, set);
            Fade(note, 0.0008f, MathF.Min(0.01f, seconds * 0.25f));
            Mix(sound, note, at, gain);
        }

        /// <summary>
        /// One brass-like note: a sawtooth through a low-pass that opens with the attack.
        /// <paramref name="brightness"/> is the filter's resting cutoff in multiples of the pitch.
        /// </summary>
        private static void Brass(float[] sound, float at, float seconds, float midi, float gain, float brightness)
        {
            float hz = Dsp.MidiToHz(midi);
            float[] note = SawTone(seconds, hz, hz);
            Filter(note, Pass.Low, hz * brightness * 1.8f, hz * brightness, 0.8f);
            Shape(note, (0f, 0f), (0.012f, 1f), (0.07f, 0.75f), (seconds - 0.05f, 0.6f), (seconds, 0f));
            Mix(sound, note, at, gain);
        }

        #endregion

        #region Finishing

        /// <summary>
        /// Last step of every one-shot: strip subsonics, guarantee click-free ends and zero DC,
        /// then set the peak that places the sound in the mix. Sounds that end in a reverb
        /// tail pass a longer <paramref name="fadeOut"/> so the tail closes gently.
        /// </summary>
        private static float[] Finish(float[] sound, float peak, float fadeOut = FadeOutSeconds)
        {
            HighPass(sound, 20f);
            Fade(sound, 0.0003f, MathF.Min(fadeOut, (float)sound.Length / SampleRate * 0.2f));
            Center(sound);
            Dsp.Normalize(sound, peak);
            return sound;
        }

        /// <summary>
        /// Zeroes the mean by subtracting a scaled Hann window instead of a constant, so the
        /// correction itself is zero at both ends and cannot introduce a step.
        /// </summary>
        private static void Center(float[] sound)
        {
            double sum = 0.0;
            for (int i = 0; i < sound.Length; i++)
            {
                sum += sound[i];
            }

            // A Hann window averages one half
            float correction = (float)(sum / (0.5 * sound.Length));
            for (int i = 0; i < sound.Length; i++)
            {
                sound[i] -= correction * (0.5f - 0.5f * Dsp.Sine((i + 0.5f) / sound.Length + 0.25f));
            }
        }

        /// <summary>
        /// Last step of every loop: centre it, soft clip the tallest noise peaks so more of the
        /// peak budget is spent on loudness, and set the final peak. Every operation is
        /// memoryless or exactly periodic, so the seam the loop was built with survives.
        /// </summary>
        private static float[] FinishLoop(float[] loop, float peak)
        {
            int length = loop.Length;
            double sum = 0.0;
            double energy = 0.0;
            for (int i = 0; i < length; i++)
            {
                sum += loop[i];
                energy += loop[i] * loop[i];
            }

            float mean = (float)(sum / length);
            double variance = energy / length - (sum / length) * (sum / length);
            float gain = variance > 0.0 ? LoopRms / (float)Math.Sqrt(variance) : 0f;

            // The clipper can leave a small offset of its own, so the mean is taken out again after it
            sum = 0.0;
            float min = float.MaxValue;
            float max = float.MinValue;
            for (int i = 0; i < length; i++)
            {
                float value = Dsp.SoftClip((loop[i] - mean) * gain);
                loop[i] = value;
                sum += value;
                if (value < min) min = value;
                if (value > max) max = value;
            }

            mean = (float)(sum / length);
            float top = Math.Max(max - mean, mean - min);
            float scale = top > 0f ? peak / top : 0f;
            for (int i = 0; i < length; i++)
            {
                loop[i] = (loop[i] - mean) * scale;
            }
            return loop;
        }

        #endregion
    }
}
