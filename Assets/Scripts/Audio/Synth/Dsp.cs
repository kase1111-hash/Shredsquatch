using System;

namespace Shredsquatch.Audio.Synth
{
    /// <summary>
    /// Deterministic xorshift32 noise source. A value type, so every sound owns an
    /// independent stream and no generator state is shared between renders.
    /// </summary>
    internal struct Rng
    {
        private uint _state;

        public Rng(uint seed)
        {
            // Scramble first so neighbouring seeds do not start out correlated;
            // xorshift can never leave zero, so that one state is remapped.
            uint mixed = (seed + 0x9E3779B9u) * 0x85EBCA6Bu;
            mixed ^= mixed >> 15;
            _state = mixed != 0u ? mixed : 0x9E3779B9u;
        }

        public uint NextUInt()
        {
            uint x = _state;
            x ^= x << 13;
            x ^= x >> 17;
            x ^= x << 5;
            _state = x;
            return x;
        }

        /// <summary>Uniform in [0, 1).</summary>
        public float NextFloat()
        {
            return (NextUInt() >> 8) * (1f / 16777216f);
        }

        /// <summary>Uniform in [-1, 1): white noise.</summary>
        public float NextBipolar()
        {
            return (NextUInt() >> 8) * (1f / 8388608f) - 1f;
        }

        public float Range(float min, float max)
        {
            return min + (max - min) * NextFloat();
        }
    }

    /// <summary>Six dB per octave smoother, usable as a low-pass or (input minus low-pass) high-pass.</summary>
    internal struct OnePole
    {
        private float _coefficient;
        private float _state;

        public OnePole(float hz, float sampleRate)
        {
            _coefficient = MathF.Exp(-Dsp.TwoPi * hz / sampleRate);
            _state = 0f;
        }

        public float LowPass(float x)
        {
            _state = x + (_state - x) * _coefficient + Dsp.Tiny;
            return _state;
        }

        public float HighPass(float x)
        {
            return x - LowPass(x);
        }
    }

    /// <summary>
    /// Paul Kellet's economy pinking filter: white noise in, roughly -3 dB/octave noise out.
    /// The coefficients are tuned for 44.1 kHz.
    /// </summary>
    internal struct Pinking
    {
        private float _b0;
        private float _b1;
        private float _b2;

        public float Process(float white)
        {
            _b0 = 0.99765f * _b0 + white * 0.0990460f;
            _b1 = 0.96300f * _b1 + white * 0.2965164f;
            _b2 = 0.57000f * _b2 + white * 1.0526913f;
            return _b0 + _b1 + _b2 + white * 0.1848f;
        }
    }

    /// <summary>
    /// Twelve dB per octave state-variable filter (trapezoidal integrators), which stays
    /// stable while its cutoff is swept every few samples.
    /// </summary>
    internal struct Svf
    {
        private float _a1;
        private float _a2;
        private float _a3;
        private float _k;
        private float _ic1;
        private float _ic2;

        public Svf(float hz, float q, float sampleRate)
        {
            _a1 = _a2 = _a3 = _k = _ic1 = _ic2 = 0f;
            Set(hz, q, sampleRate);
        }

        public void Set(float hz, float q, float sampleRate)
        {
            float g = MathF.Tan(MathF.PI * Dsp.Clamp(hz, 10f, sampleRate * 0.47f) / sampleRate);
            _k = 1f / q;
            _a1 = 1f / (1f + g * (g + _k));
            _a2 = g * _a1;
            _a3 = g * _a2;
        }

        public float LowPass(float x)
        {
            Tick(x, out _, out float low);
            return low;
        }

        /// <summary>Band-pass with unity gain at the centre frequency whatever the Q.</summary>
        public float BandPass(float x)
        {
            Tick(x, out float band, out _);
            return band * _k;
        }

        public float HighPass(float x)
        {
            Tick(x, out float band, out float low);
            return x - _k * band - low;
        }

        private void Tick(float x, out float band, out float low)
        {
            float v3 = x - _ic2;
            band = _a1 * _ic1 + _a2 * v3;
            low = _ic2 + _a2 * _ic1 + _a3 * v3;
            _ic1 = 2f * band - _ic1 + Dsp.Tiny;
            _ic2 = 2f * low - _ic2;
        }
    }

    /// <summary>Fixed-coefficient second-order filter (RBJ cookbook), transposed direct form II.</summary>
    internal struct Biquad
    {
        private float _b0;
        private float _b1;
        private float _b2;
        private float _a1;
        private float _a2;
        private float _z1;
        private float _z2;

        public static Biquad LowPass(float hz, float q, float sampleRate)
        {
            Prepare(hz, q, sampleRate, out float cos, out float alpha);
            return Create((1f - cos) * 0.5f, 1f - cos, (1f - cos) * 0.5f, cos, alpha);
        }

        public static Biquad HighPass(float hz, float q, float sampleRate)
        {
            Prepare(hz, q, sampleRate, out float cos, out float alpha);
            return Create((1f + cos) * 0.5f, -(1f + cos), (1f + cos) * 0.5f, cos, alpha);
        }

        /// <summary>Band-pass with unity gain at the centre frequency.</summary>
        public static Biquad BandPass(float hz, float q, float sampleRate)
        {
            Prepare(hz, q, sampleRate, out float cos, out float alpha);
            return Create(alpha, 0f, -alpha, cos, alpha);
        }

        public float Process(float x)
        {
            float y = _b0 * x + _z1;
            _z1 = _b1 * x - _a1 * y + _z2;
            _z2 = _b2 * x - _a2 * y + Dsp.Tiny;
            return y;
        }

        private static void Prepare(float hz, float q, float sampleRate, out float cos, out float alpha)
        {
            float w = Dsp.TwoPi * Dsp.Clamp(hz, 10f, sampleRate * 0.47f) / sampleRate;
            cos = MathF.Cos(w);
            alpha = MathF.Sin(w) / (2f * q);
        }

        private static Biquad Create(float b0, float b1, float b2, float cos, float alpha)
        {
            float norm = 1f / (1f + alpha);
            return new Biquad
            {
                _b0 = b0 * norm,
                _b1 = b1 * norm,
                _b2 = b2 * norm,
                _a1 = -2f * cos * norm,
                _a2 = (1f - alpha) * norm
            };
        }
    }

    /// <summary>
    /// Phase-accumulating oscillator. Saw and pulse are PolyBLEP corrected and the triangle
    /// PolyBLAMP corrected, so their edges do not alias audibly. Increments are frequency / sample rate.
    /// </summary>
    internal struct Osc
    {
        private float _phase;

        public Osc(float phase)
        {
            _phase = phase - MathF.Floor(phase);
        }

        public float Sine(float increment)
        {
            float value = MathF.Sin(Dsp.TwoPi * _phase);
            Advance(increment);
            return value;
        }

        public float Saw(float increment)
        {
            float value = 2f * _phase - 1f - Dsp.PolyBlep(_phase, increment);
            Advance(increment);
            return value;
        }

        /// <summary>Rectangular wave, high for the first <paramref name="width"/> of each cycle; DC free.</summary>
        public float Pulse(float increment, float width)
        {
            float falling = _phase - width;
            if (falling < 0f) falling += 1f;

            float value = (_phase < width ? 1f : -1f) - (2f * width - 1f);
            value += Dsp.PolyBlep(_phase, increment) - Dsp.PolyBlep(falling, increment);
            Advance(increment);
            return value;
        }

        public float Triangle(float increment)
        {
            float top = _phase + 0.5f;
            if (top >= 1f) top -= 1f;

            // Valley at phase 0, peak at phase 0.5; each corner changes slope by 8 per cycle
            float value = 1f - 4f * MathF.Abs(_phase - 0.5f);
            value += 8f * increment * (Dsp.PolyBlamp(_phase, increment) - Dsp.PolyBlamp(top, increment));
            Advance(increment);
            return value;
        }

        private void Advance(float increment)
        {
            _phase += increment;
            if (_phase >= 1f) _phase -= 1f;
        }
    }

    /// <summary>Feedback echo with a low-pass in the loop, so repeats darken as they fade.</summary>
    internal sealed class Echo
    {
        private readonly float[] _line;
        private readonly float _feedback;
        private OnePole _damping;
        private int _position;

        public Echo(int delaySamples, float feedback, float dampingHz, float sampleRate)
        {
            _line = new float[Math.Max(1, delaySamples)];
            _feedback = feedback;
            _damping = new OnePole(dampingHz, sampleRate);
        }

        /// <summary>Feeds one sample in and returns the echoes only (no dry signal).</summary>
        public float Process(float x)
        {
            float delayed = _line[_position];
            _line[_position] = x + _damping.LowPass(delayed) * _feedback;
            if (++_position == _line.Length) _position = 0;
            return delayed;
        }
    }

    /// <summary>
    /// Schroeder/Freeverb style reverb: eight damped feedback combs in parallel smeared by
    /// four series all-passes. Output is the wet signal only, at roughly the input's level.
    /// </summary>
    internal sealed class Reverb
    {
        // Freeverb's mutually detuned delay lengths, in samples at 44.1 kHz
        private static readonly int[] CombTuning = { 1116, 1188, 1277, 1356, 1422, 1491, 1557, 1617 };
        private static readonly int[] AllPassTuning = { 556, 441, 341, 225 };
        private const float TuningRate = 44100f;
        private const float AllPassGain = 0.5f;

        private readonly float[][] _combs = new float[CombTuning.Length][];
        private readonly float[] _combFeedback = new float[CombTuning.Length];
        private readonly float[] _combFilter = new float[CombTuning.Length];
        private readonly int[] _combPosition = new int[CombTuning.Length];
        private readonly float[][] _allPasses = new float[AllPassTuning.Length][];
        private readonly int[] _allPassPosition = new int[AllPassTuning.Length];
        private readonly float _damping;
        private readonly float _outputGain;

        public Reverb(float sampleRate, float decaySeconds, float dampingHz)
        {
            float scale = sampleRate / TuningRate;
            float energy = 0f;
            for (int i = 0; i < _combs.Length; i++)
            {
                int length = Math.Max(1, (int)MathF.Round(CombTuning[i] * scale));
                _combs[i] = new float[length];

                // Each trip round the comb loses just enough for a 60 dB fall over decaySeconds
                _combFeedback[i] = MathF.Pow(10f, -3f * length / (decaySeconds * sampleRate));
                energy += 1f / (1f - _combFeedback[i] * _combFeedback[i]);
            }
            for (int i = 0; i < _allPasses.Length; i++)
            {
                _allPasses[i] = new float[Math.Max(1, (int)MathF.Round(AllPassTuning[i] * scale))];
            }

            _damping = MathF.Exp(-Dsp.TwoPi * dampingHz / sampleRate);
            // Longer tails ring with more total energy; divide it out so decay does not change loudness
            _outputGain = 1f / MathF.Sqrt(energy);
        }

        public float Process(float x)
        {
            float sum = 0f;
            for (int i = 0; i < _combs.Length; i++)
            {
                float[] line = _combs[i];
                int position = _combPosition[i];
                float delayed = line[position];
                float filtered = delayed + (_combFilter[i] - delayed) * _damping + Dsp.Tiny;
                _combFilter[i] = filtered;
                line[position] = x + filtered * _combFeedback[i];
                _combPosition[i] = position + 1 == line.Length ? 0 : position + 1;
                sum += delayed;
            }

            float y = sum * _outputGain;
            for (int i = 0; i < _allPasses.Length; i++)
            {
                float[] line = _allPasses[i];
                int position = _allPassPosition[i];
                float delayed = line[position];
                line[position] = y + delayed * AllPassGain;
                _allPassPosition[i] = position + 1 == line.Length ? 0 : position + 1;
                y = delayed - y * AllPassGain;
            }
            return y;
        }
    }

    /// <summary>Scalar and whole-buffer helpers shared by the sound effect and music synthesizers.</summary>
    internal static class Dsp
    {
        public const float TwoPi = 6.2831855f;

        /// <summary>Added inside feedback paths so decaying filter states never go denormal (slow on x86 and WebAssembly).</summary>
        public const float Tiny = 1e-20f;

        public static float Clamp(float value, float min, float max)
        {
            return value < min ? min : (value > max ? max : value);
        }

        public static float Lerp(float a, float b, float t)
        {
            return a + (b - a) * t;
        }

        /// <summary>Equal-tempered frequency of a MIDI note number (69 = A4 = 440 Hz).</summary>
        public static float MidiToHz(float note)
        {
            return 440f * MathF.Pow(2f, (note - 69f) / 12f);
        }

        /// <summary>Per-sample multiplier of an exponential decay with time constant <paramref name="tau"/> seconds.</summary>
        public static float DecayRate(float tau, float sampleRate)
        {
            return MathF.Exp(-1f / (tau * sampleRate));
        }

        /// <summary>
        /// Odd-symmetric saturator: the Padé approximant of tanh, clamped where it reaches ±1.
        /// Nearly linear below 0.3 and never exceeds full scale.
        /// </summary>
        public static float SoftClip(float x)
        {
            if (x >= 3f) return 1f;
            if (x <= -3f) return -1f;
            float x2 = x * x;
            return x * (27f + x2) / (27f + 9f * x2);
        }

        /// <summary>
        /// Two-sample polynomial band-limited step residual for a unit-phase oscillator at
        /// phase <paramref name="t"/> advancing <paramref name="dt"/> per sample.
        /// </summary>
        public static float PolyBlep(float t, float dt)
        {
            if (t < dt)
            {
                t /= dt;
                return t + t - t * t - 1f;
            }
            if (t > 1f - dt)
            {
                t = (t - 1f) / dt;
                return t * t + t + t + 1f;
            }
            return 0f;
        }

        /// <summary>Band-limited ramp residual: the integral of <see cref="PolyBlep"/>, for slope corners.</summary>
        public static float PolyBlamp(float t, float dt)
        {
            float x;
            if (t < dt)
            {
                x = 1f - t / dt;
            }
            else if (t > 1f - dt)
            {
                x = 1f - (1f - t) / dt;
            }
            else
            {
                return 0f;
            }
            return x * x * x * (1f / 6f);
        }

        /// <summary>Value at <paramref name="time"/> of the straight-line curve through (time, value) breakpoints.</summary>
        public static float Curve((float time, float value)[] points, float time)
        {
            int last = points.Length - 1;
            if (time <= points[0].time) return points[0].value;

            for (int i = 0; i < last; i++)
            {
                (float time, float value) a = points[i];
                (float time, float value) b = points[i + 1];
                if (time < b.time)
                {
                    return a.value + (b.value - a.value) * (time - a.time) / (b.time - a.time);
                }
            }
            return points[last].value;
        }

        public static float Peak(float[] buffer)
        {
            float peak = 0f;
            for (int i = 0; i < buffer.Length; i++)
            {
                float magnitude = MathF.Abs(buffer[i]);
                if (magnitude > peak) peak = magnitude;
            }
            return peak;
        }

        public static void Scale(float[] buffer, float gain)
        {
            for (int i = 0; i < buffer.Length; i++)
            {
                buffer[i] *= gain;
            }
        }

        /// <summary>Scales the buffer so its largest sample magnitude equals <paramref name="peak"/>.</summary>
        public static void Normalize(float[] buffer, float peak)
        {
            float current = Peak(buffer);
            if (current > 0f) Scale(buffer, peak / current);
        }

        public static void RemoveMean(float[] buffer)
        {
            if (buffer.Length == 0) return;

            double sum = 0.0;
            for (int i = 0; i < buffer.Length; i++)
            {
                sum += buffer[i];
            }

            float mean = (float)(sum / buffer.Length);
            for (int i = 0; i < buffer.Length; i++)
            {
                buffer[i] -= mean;
            }
        }
    }
}
