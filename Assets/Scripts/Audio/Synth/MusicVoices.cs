using System;
using System.Runtime.CompilerServices;

namespace Shredsquatch.Audio.Synth
{
    internal enum Instrument
    {
        Kick,
        Snare,
        HatClosed,
        HatOpen,
        Tom,
        SubBass,
        PulseBass,
        Pluck,
        Bell,
        Pad,
        Lead,
        Stab
    }

    /// <summary>One scheduled note or drum hit of a music track.</summary>
    internal struct NoteEvent
    {
        public Instrument Instrument;

        /// <summary>Samples from the top of the loop.</summary>
        public int Start;

        /// <summary>How long the note is held, in samples. Drums and other struck voices ring for their own length.</summary>
        public int Gate;

        /// <summary>MIDI note number (69 = A4).</summary>
        public float Pitch;

        /// <summary>Linear gain into the dry mix.</summary>
        public float Level;

        /// <summary>Fraction of the note's level that is also fed to the echo and reverb bus.</summary>
        public float Send;
    }

    /// <summary>
    /// The music instruments. Each renders one note at unit level into a scratch buffer; the
    /// renderer places it in the loop. Timbres are deliberately mellow (sines, triangles,
    /// low-passed saws) and every pitched voice is exactly in tune.
    /// </summary>
    internal static class MusicVoices
    {
        private const float KickSeconds = 0.28f;
        private const float SnareSeconds = 0.22f;
        private const float HatClosedSeconds = 0.09f;
        private const float HatOpenSeconds = 0.26f;
        private const float TomSeconds = 0.5f;
        private const float PluckSeconds = 0.45f;
        private const float BellSeconds = 2.2f;
        private const float StabSeconds = 0.3f;

        private const float TomRelease = 0.006f;
        private const float SubBassRelease = 0.03f;
        private const float PulseBassRelease = 0.012f;
        private const float PadRelease = 0.9f;
        private const float LeadRelease = 0.06f;

        // The bell's partials are strictly harmonic: softer than a real bell, but never out of
        // tune with the pad. Higher ones are quieter and die sooner.
        private static readonly float[] BellGains = { 1f, 0.4f, 0.18f, 0.08f };
        private static readonly float[] BellTaus = { 0.4f, 0.25f, 0.15f, 0.1f };

        // The lead is five sine harmonics falling off like a filtered sawtooth. It is built
        // additively because it plays highest, where an edge-corrected oscillator still aliases a little.
        private static readonly float[] LeadGains = { 1f, 0.35f, 0.2f, 0.12f, 0.08f };

        /// <summary>Number of samples <see cref="Render"/> will write for this note.</summary>
        public static int Length(in NoteEvent note, int sampleRate)
        {
            switch (note.Instrument)
            {
                case Instrument.Kick: return Count(KickSeconds, sampleRate);
                case Instrument.Snare: return Count(SnareSeconds, sampleRate);
                case Instrument.HatClosed: return Count(HatClosedSeconds, sampleRate);
                case Instrument.HatOpen: return Count(HatOpenSeconds, sampleRate);
                // A tom is cut off as the next stroke of the fill lands, as a re-struck drum head is
                case Instrument.Tom: return Math.Min(Count(TomSeconds, sampleRate), note.Gate);
                case Instrument.Pluck: return Count(PluckSeconds, sampleRate);
                case Instrument.Bell: return Count(BellSeconds, sampleRate);
                case Instrument.Stab: return Count(StabSeconds, sampleRate);
                case Instrument.SubBass: return note.Gate + Count(SubBassRelease, sampleRate);
                case Instrument.PulseBass: return note.Gate + Count(PulseBassRelease, sampleRate);
                case Instrument.Pad: return note.Gate + Count(PadRelease, sampleRate);
                case Instrument.Lead: return note.Gate + Count(LeadRelease, sampleRate);
                default: throw new ArgumentOutOfRangeException(nameof(note));
            }
        }

        /// <summary>Renders the note into <paramref name="scratch"/> from index 0 and returns the sample count.</summary>
        public static int Render(in NoteEvent note, float[] scratch, int sampleRate)
        {
            int length = Length(note, sampleRate);
            float hz = Dsp.MidiToHz(note.Pitch);

            // Seeded from the note itself: hits differ slightly from each other but never between renders
            var rng = new Rng((uint)note.Start * 31u + (uint)note.Instrument);

            switch (note.Instrument)
            {
                case Instrument.Kick: Kick(scratch, length, sampleRate, ref rng); break;
                case Instrument.Snare: Snare(scratch, length, sampleRate, ref rng); break;
                case Instrument.HatClosed: Hat(scratch, length, sampleRate, ref rng, 0.018f); break;
                case Instrument.HatOpen: Hat(scratch, length, sampleRate, ref rng, 0.07f); break;
                case Instrument.Tom: Tom(scratch, length, sampleRate, hz, ref rng); break;
                case Instrument.SubBass: SubBass(scratch, length, note.Gate, sampleRate, hz); break;
                case Instrument.PulseBass: PulseBass(scratch, length, note.Gate, sampleRate, hz); break;
                case Instrument.Pluck: Pluck(scratch, length, sampleRate, hz); break;
                case Instrument.Bell: Bell(scratch, length, sampleRate, hz); break;
                case Instrument.Pad: Pad(scratch, length, note.Gate, sampleRate, hz); break;
                case Instrument.Lead: Lead(scratch, length, note.Gate, sampleRate, hz); break;
                case Instrument.Stab: Stab(scratch, length, sampleRate, hz); break;
            }
            return length;
        }

        private static int Count(float seconds, int sampleRate)
        {
            return (int)MathF.Round(seconds * sampleRate);
        }

        /// <summary>
        /// Envelope shared by every voice: a linear attack, and a linear fade over the last
        /// <paramref name="release"/> samples so no note can end on a click.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private static float Edge(int i, int length, int attack, int release)
        {
            float gain = i < attack ? (float)i / attack : 1f;
            int remaining = length - 1 - i;
            return remaining < release ? gain * remaining / release : gain;
        }

        #region Drums

        private static void Kick(float[] buffer, int length, int sampleRate, ref Rng rng)
        {
            // A sine dropping from about 175 Hz onto A1, the key note: the sweep is the beater,
            // the tail is the drum
            const float RestHz = 55f;
            float sweep = 120f;
            float sweepDecay = Dsp.DecayRate(0.028f, sampleRate);
            float level = 1f;
            float levelDecay = Dsp.DecayRate(0.09f, sampleRate);
            int attack = Count(0.0015f, sampleRate);
            int release = Count(0.02f, sampleRate);
            float normalise = 1f / Dsp.SoftClip(1.6f);
            float click = 0.3f;
            float clickDecay = Dsp.DecayRate(0.003f, sampleRate);
            float phase = 0f;

            for (int i = 0; i < length; i++)
            {
                // The click is what lets the kick be heard on speakers too small for its body
                float body = Dsp.SoftClip(1.6f * Dsp.Sine(phase)) * normalise;
                buffer[i] = (body * level + rng.NextBipolar() * click) * (1f / 1.15f) * Edge(i, length, attack, release);
                click *= clickDecay;

                phase += (RestHz + sweep) / sampleRate;
                if (phase >= 1f) phase -= 1f;
                sweep *= sweepDecay;
                level *= levelDecay;
            }
        }

        private static void Snare(float[] buffer, int length, int sampleRate, ref Rng rng)
        {
            Biquad wires = Biquad.BandPass(2200f, 0.6f, sampleRate);
            float noiseLevel = 1f;
            float noiseDecay = Dsp.DecayRate(0.075f, sampleRate);
            float toneLevel = 1f;
            float toneDecay = Dsp.DecayRate(0.045f, sampleRate);
            int attack = Count(0.001f, sampleRate);
            int release = Count(0.02f, sampleRate);
            float phase = 0f;

            for (int i = 0; i < length; i++)
            {
                // Shell tuned to A and the E above it, so the drum agrees with every chord in the key
                float shell = Dsp.Sine(phase) + 0.5f * Dsp.Sine(phase * 1.5f);
                float rattle = wires.Process(rng.NextBipolar());
                buffer[i] = (0.85f * rattle * noiseLevel + 0.28f * shell * toneLevel) * Edge(i, length, attack, release);

                phase += 220f / sampleRate;
                noiseLevel *= noiseDecay;
                toneLevel *= toneDecay;
            }
        }

        private static void Hat(float[] buffer, int length, int sampleRate, ref Rng rng, float tau)
        {
            Biquad sizzle = Biquad.HighPass(5500f, 0.8f, sampleRate);
            float level = 1f;
            float decay = Dsp.DecayRate(tau, sampleRate);
            int attack = Count(0.0005f, sampleRate);
            int release = Count(0.005f, sampleRate);

            for (int i = 0; i < length; i++)
            {
                buffer[i] = sizzle.Process(rng.NextBipolar()) * level * Edge(i, length, attack, release);
                level *= decay;
            }
        }

        private static void Tom(float[] buffer, int length, int sampleRate, float hz, ref Rng rng)
        {
            // Pitch falls onto the tuned note as the head relaxes after the stroke
            float bend = 0.8f;
            float bendDecay = Dsp.DecayRate(0.03f, sampleRate);
            float level = 1f;
            float levelDecay = Dsp.DecayRate(0.2f, sampleRate);
            float stick = 0.25f;
            float stickDecay = Dsp.DecayRate(0.004f, sampleRate);
            int attack = Count(0.0015f, sampleRate);
            int release = Count(TomRelease, sampleRate);
            float phase = 0f;

            for (int i = 0; i < length; i++)
            {
                float value = Dsp.Sine(phase) * level + rng.NextBipolar() * stick;
                buffer[i] = value * 0.85f * Edge(i, length, attack, release);

                phase += hz * (1f + bend) / sampleRate;
                if (phase >= 1f) phase -= 1f;
                bend *= bendDecay;
                level *= levelDecay;
                stick *= stickDecay;
            }
        }

        #endregion

        #region Bass

        private static void SubBass(float[] buffer, int length, int gate, int sampleRate, float hz)
        {
            int attack = Count(0.008f, sampleRate);
            int release = length - gate;
            float increment = hz / sampleRate;
            float phase = 0f;

            for (int i = 0; i < length; i++)
            {
                // Second and third harmonics are what phones and laptops actually reproduce
                float value = Dsp.Sine(phase) + 0.3f * Dsp.Sine(2f * phase) + 0.12f * Dsp.Sine(3f * phase);
                buffer[i] = value * (1f / 1.3f) * Edge(i, length, attack, release);

                phase += increment;
                if (phase >= 1f) phase -= 1f;
            }
        }

        private static void PulseBass(float[] buffer, int length, int gate, int sampleRate, float hz)
        {
            var osc = new Osc(0.5f);
            var filter = new Svf(2400f, 1.3f, sampleRate);
            float increment = hz / sampleRate;
            float open = 2200f;
            float openDecay = Dsp.DecayRate(0.05f, sampleRate);
            float accent = 0.3f;
            float accentDecay = Dsp.DecayRate(0.06f, sampleRate);
            int attack = Count(0.002f, sampleRate);
            int release = length - gate;

            for (int i = 0; i < length; i++)
            {
                // The filter snaps shut after each note starts: that is the "pulse"
                if (i % 8 == 0) filter.Set(220f + open, 1.3f, sampleRate);

                float value = filter.LowPass(osc.Saw(increment));
                buffer[i] = value * (0.4f + accent) * Edge(i, length, attack, release);
                open *= openDecay;
                accent *= accentDecay;
            }
        }

        #endregion

        #region Pitched

        private static void Pluck(float[] buffer, int length, int sampleRate, float hz)
        {
            var saw = new Osc(0.5f);
            var triangle = new Osc(0.25f);
            var filter = new Svf(5200f, 1.1f, sampleRate);
            float increment = hz / sampleRate;
            float open = 4500f;
            float openDecay = Dsp.DecayRate(0.09f, sampleRate);
            float level = 1f;
            float levelDecay = Dsp.DecayRate(0.14f, sampleRate);
            int attack = Count(0.002f, sampleRate);
            int release = Count(0.02f, sampleRate);

            for (int i = 0; i < length; i++)
            {
                if (i % 8 == 0) filter.Set(700f + open, 1.1f, sampleRate);

                float value = filter.LowPass(0.6f * saw.Saw(increment) + 0.5f * triangle.Triangle(increment));
                buffer[i] = value * level * Edge(i, length, attack, release);
                open *= openDecay;
                level *= levelDecay;
            }
        }

        private static void Bell(float[] buffer, int length, int sampleRate, float hz)
        {
            int attack = Count(0.003f, sampleRate);
            int release = Count(0.05f, sampleRate);

            Array.Clear(buffer, 0, length);
            for (int partial = 0; partial < BellGains.Length; partial++)
            {
                float increment = hz * (partial + 1) / sampleRate;
                if (increment >= 0.45f) break;

                float level = BellGains[partial] / 1.66f;
                float decay = Dsp.DecayRate(BellTaus[partial], sampleRate);
                float phase = 0f;
                for (int i = 0; i < length; i++)
                {
                    buffer[i] += Dsp.Sine(phase) * level;
                    phase += increment;
                    if (phase >= 1f) phase -= 1f;
                    level *= decay;
                }
            }

            for (int i = 0; i < length; i++)
            {
                buffer[i] *= Edge(i, length, attack, release);
            }
        }

        private static void Pad(float[] buffer, int length, int gate, int sampleRate, float hz)
        {
            var triangle = new Osc(0.25f);
            var octave = new Osc(0f);
            var tone = new OnePole(2000f, sampleRate);
            float increment = hz / sampleRate;
            int attack = Math.Min(Count(0.35f, sampleRate), gate);
            int release = length - gate;

            for (int i = 0; i < length; i++)
            {
                float value = tone.LowPass(triangle.Triangle(increment) + 0.35f * octave.Sine(increment * 2f));

                // Raised-cosine edges: a pad should swell and fade, never start
                float edge = Edge(i, length, attack, release);
                buffer[i] = value * (1f / 1.35f) * edge * edge * (3f - 2f * edge);
            }
        }

        private static void Lead(float[] buffer, int length, int gate, int sampleRate, float hz)
        {
            float increment = hz / sampleRate;
            float bloom = 0.25f;
            float bloomDecay = Dsp.DecayRate(0.15f, sampleRate);
            int attack = Count(0.01f, sampleRate);
            int release = length - gate;
            float phase = 0f;

            int partials = LeadGains.Length;
            while (partials > 1 && increment * partials >= 0.45f)
            {
                partials--;
            }

            for (int i = 0; i < length; i++)
            {
                float value = 0f;
                for (int p = 0; p < partials; p++)
                {
                    value += LeadGains[p] * Dsp.Sine(phase * (p + 1));
                }
                buffer[i] = value * (0.75f + bloom) * (1f / 1.17f) * Edge(i, length, attack, release);

                phase += increment;
                if (phase >= 1f) phase -= 1f;
                bloom *= bloomDecay;
            }
        }

        private static void Stab(float[] buffer, int length, int sampleRate, float hz)
        {
            var saw = new Osc(0.5f);
            var filter = new Svf(4900f, 1f, sampleRate);
            float increment = hz / sampleRate;
            float open = 4200f;
            float openDecay = Dsp.DecayRate(0.06f, sampleRate);
            float level = 1f;
            float levelDecay = Dsp.DecayRate(0.075f, sampleRate);
            int attack = Count(0.002f, sampleRate);
            int release = Count(0.02f, sampleRate);

            for (int i = 0; i < length; i++)
            {
                if (i % 8 == 0) filter.Set(700f + open, 1f, sampleRate);

                buffer[i] = 0.8f * filter.LowPass(saw.Saw(increment)) * level * Edge(i, length, attack, release);
                open *= openDecay;
                level *= levelDecay;
            }
        }

        #endregion
    }
}
