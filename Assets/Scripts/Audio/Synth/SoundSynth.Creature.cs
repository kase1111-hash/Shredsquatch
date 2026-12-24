using System;

namespace Shredsquatch.Audio.Synth
{
    // The Sasquatch's voice: a crude source-filter model of a very large throat.
    public static partial class SoundSynth
    {
        /// <summary>One utterance; every curve is a list of (seconds, value) breakpoints.</summary>
        private sealed class Utterance
        {
            /// <summary>Pitch of the vocal folds in Hz.</summary>
            public (float time, float value)[] Pitch;

            /// <summary>First formant in Hz: rises as the jaw opens.</summary>
            public (float time, float value)[] Formant1;

            /// <summary>Second formant in Hz: higher is a tenser, more snarling mouth shape.</summary>
            public (float time, float value)[] Formant2;

            /// <summary>Third formant in Hz, fixed: it adds bite rather than vowel colour.</summary>
            public float Formant3;

            /// <summary>Loudness contour, 0..1. Drives the distortion too, so louder is rougher.</summary>
            public (float time, float value)[] Level;

            /// <summary>Rate in Hz of the rattling amplitude pulses that make a voice a growl.</summary>
            public float GrowlHz;

            /// <summary>How far each growl pulse closes the throat, 0..1.</summary>
            public float GrowlDepth;

            /// <summary>Amount of breath noise mixed into the buzz.</summary>
            public float Breath;

            /// <summary>Level of the unfiltered low end: the size of the body behind the voice.</summary>
            public float Chest;

            /// <summary>Gain into the saturator at full level: how hard the voice is being forced.</summary>
            public float Drive;
        }

        // Formants sit roughly a third below a human's: a vocal tract half as long again
        private static readonly Utterance RoarVoice = new Utterance
        {
            Pitch = new[] { (0f, 88f), (0.25f, 128f), (0.9f, 112f), (1.5f, 86f), (1.95f, 62f) },
            Formant1 = new[] { (0f, 330f), (0.3f, 560f), (1.2f, 520f), (1.95f, 340f) },
            Formant2 = new[] { (0f, 720f), (0.3f, 1050f), (1.2f, 950f), (1.95f, 700f) },
            Formant3 = 2100f,
            Level = new[] { (0f, 0f), (0.004f, 0.3f), (0.12f, 0.9f), (0.35f, 1f), (1.2f, 0.8f), (1.7f, 0.3f), (1.95f, 0f) },
            GrowlHz = 31f,
            GrowlDepth = 0.6f,
            Breath = 0.35f,
            Chest = 0.8f,
            Drive = 2.2f
        };

        private static readonly Utterance GrowlVoice = new Utterance
        {
            Pitch = new[] { (0f, 70f), (0.2f, 84f), (0.6f, 76f), (0.85f, 60f) },
            Formant1 = new[] { (0f, 380f), (0.25f, 460f), (0.85f, 360f) },
            Formant2 = new[] { (0f, 1250f), (0.3f, 1400f), (0.85f, 1150f) },
            Formant3 = 2500f,
            Level = new[] { (0f, 0f), (0.004f, 0.25f), (0.1f, 0.8f), (0.3f, 1f), (0.6f, 0.75f), (0.85f, 0f) },
            GrowlHz = 38f,
            GrowlDepth = 0.75f,
            Breath = 0.6f,
            Chest = 0.35f,
            Drive = 2.6f
        };

        private static readonly Utterance CatchVoice = new Utterance
        {
            Pitch = new[] { (0f, 105f), (0.15f, 150f), (0.6f, 120f), (1.4f, 70f) },
            Formant1 = new[] { (0f, 420f), (0.2f, 640f), (0.9f, 560f), (1.4f, 360f) },
            Formant2 = new[] { (0f, 900f), (0.2f, 1250f), (0.9f, 1100f), (1.4f, 800f) },
            Formant3 = 2300f,
            Level = new[] { (0f, 0f), (0.004f, 0.4f), (0.06f, 1f), (0.5f, 0.95f), (0.95f, 0.6f), (1.4f, 0f) },
            GrowlHz = 34f,
            GrowlDepth = 0.65f,
            Breath = 0.5f,
            Chest = 0.6f,
            Drive = 3f
        };

        private static float[] SasquatchRoar(ref Rng rng)
        {
            var sound = new float[Samples(2.3f)];
            Mix(sound, Vocal(1.95f, ref rng, RoarVoice), 0f, 1f);

            // Heard from up the slope: one soft slap off the far side and a long, dull tail
            AddEcho(sound, 0.19f, 0.3f, 1800f, 0.22f);
            AddReverb(sound, 1.6f, 3000f, 0.35f);
            return Finish(sound, 0.95f, 0.3f);
        }

        private static float[] SasquatchGrowl(ref Rng rng)
        {
            // Close range, so completely dry
            return Finish(Vocal(0.85f, ref rng, GrowlVoice), 0.8f);
        }

        private static float[] SasquatchCatch(ref Rng rng)
        {
            var sound = new float[Samples(1.6f)];
            Mix(sound, Vocal(1.4f, ref rng, CatchVoice), 0f, 0.9f);

            // Two body blows under the roar: the grab, then the rider hitting the snow
            float[] times = { 0f, 0.28f };
            float[] gains = { 1f, 0.6f };
            for (int i = 0; i < times.Length; i++)
            {
                float[] thud = Tone(0.4f, 130f, 45f, 0.05f, Pure);
                Perc(thud, 0.002f, 0.1f);
                Saturate(thud, 2.2f);
                Mix(sound, thud, times[i], gains[i] * 0.8f);

                float[] slam = NoiseBand(0.2f, ref rng, Pass.Low, 3000f, 600f, 0.7f);
                Perc(slam, 0.001f, 0.05f);
                Mix(sound, slam, times[i], gains[i]);

                float[] crunch = NoiseBand(0.5f, ref rng, Pass.Band, 1600f, 800f, 0.8f);
                Granulate(crunch, ref rng, 260f, 0.004f);
                Shape(crunch, (0f, 0f), (0.004f, 1f), (0.12f, 0.6f), (0.5f, 0f));
                Mix(sound, crunch, times[i], gains[i] * 1.2f);
            }

            Punch(sound, 2f);
            AddReverb(sound, 0.8f, 3000f, 0.16f);
            return Finish(sound, 0.98f, 0.15f);
        }

        // Something crisp and hard giving way between the teeth: higher and drier than the board's knock
        private static readonly ModeSet Splinter = new ModeSet(
            new[] { 1f, 1.83f, 3.17f, 4.6f },
            new[] { 1f, 0.8f, 0.55f, 0.35f },
            new[] { 1f, 0.75f, 0.5f, 0.35f });

        /// <summary>
        /// The Sasquatch at its meal (CatchMeal says when it bites and how hard). A bite is a handful
        /// of sharp snaps, never two alike, on a crunch that breaks up as it dies; between the bites
        /// there is next to nothing, so it can be taken neither for breath nor for steps in the snow.
        /// </summary>
        private static float[] SasquatchMunch(ref Rng rng)
        {
            var sound = new float[Samples(CatchMeal.Seconds)];

            for (int i = 0; i < CatchMeal.BiteCount; i++)
            {
                MealBite bite = CatchMeal.Bite(i);

                // The teeth meeting
                float[] jaws = Tone(0.09f, 210f, 95f, 0.014f, Pure);
                Perc(jaws, 0.001f, 0.02f);
                Mix(sound, jaws, bite.At, 0.4f * bite.Force);

                // The snaps: the first with the teeth, the rest tumbling after it at no even step
                float at = 0f;
                int snaps = 2 + (int)(4.99f * bite.Crack);
                for (int s = 0; s < snaps; s++)
                {
                    float level = bite.Crack * (s == 0 ? 1f : rng.Range(0.35f, 0.8f)) * (1f - 0.5f * s / snaps);

                    float[] snap = NoiseBand(0.012f, ref rng, Pass.High, 2600f, 2600f, 0.8f);
                    Perc(snap, 0.0002f, rng.Range(0.0012f, 0.003f));
                    Mix(sound, snap, bite.At + at, 1.5f * level);

                    float[] ring = Modes(0.05f, rng.Range(720f, 1500f), rng.Range(0.006f, 0.013f), Splinter);
                    Mix(sound, ring, bite.At + at, 0.9f * level);

                    at += rng.Range(0.009f, 0.036f);
                }

                // The crunch: grains thinning out as it is ground down
                float length = 0.11f + 0.1f * bite.Crunch;
                float[] crunch = NoiseBand(length, ref rng, Pass.Band, 3200f, 1500f, 0.7f);
                Granulate(crunch, ref rng, 190f, 0.0035f);
                Perc(crunch, 0.002f, length * 0.38f);
                Mix(sound, crunch, bite.At + 0.004f, 1.1f * bite.Crunch);

                // And ground between the teeth: bits of every size, thick at first and then fewer. Each
                // is a crack of its own, with quiet between them: a smooth hiss here would be a breath
                float chew = 0.17f + 0.25f * bite.Crunch;
                int bits = 10 + (int)(24f * bite.Crunch);
                for (int b = 0; b < bits; b++)
                {
                    float when = rng.NextFloat();
                    when = 0.02f + chew * when * MathF.Sqrt(when);
                    float hz = rng.Range(1000f, 3600f);
                    float[] bit = NoiseBand(0.016f, ref rng, Pass.Band, hz, hz * 0.7f, 1.1f);
                    Perc(bit, 0.0005f, rng.Range(0.002f, 0.0045f));
                    Mix(sound, bit, bite.At + when, rng.Range(0.35f, 1f) * (1f - 0.5f * when / chew) * (0.45f + 0.55f * bite.Crunch));
                }
            }

            // A last few crumbs, and then it is over
            float crumb = CatchMeal.Bite(CatchMeal.BiteCount - 1).At + 0.31f;
            for (int i = 0; i < 4; i++)
            {
                float[] tick = Modes(0.03f, rng.Range(1500f, 2600f), 0.004f, Splinter);
                Mix(sound, tick, crumb, 0.13f - 0.025f * i);
                crumb += rng.Range(0.03f, 0.07f);
            }

            Punch(sound, 2.6f);
            return Finish(sound, 0.85f, 0.06f);
        }

        // Dazed: a slack, confused groan that wanders down, with little of the growl's rattle
        private static readonly Utterance DazedVoice = new Utterance
        {
            Pitch = new[] { (0f, 92f), (0.12f, 118f), (0.45f, 96f), (0.8f, 72f) },
            Formant1 = new[] { (0f, 420f), (0.2f, 480f), (0.8f, 330f) },
            Formant2 = new[] { (0f, 900f), (0.2f, 1000f), (0.8f, 700f) },
            Formant3 = 2000f,
            Level = new[] { (0f, 0f), (0.004f, 0.3f), (0.08f, 0.9f), (0.3f, 1f), (0.6f, 0.5f), (0.8f, 0f) },
            GrowlHz = 24f,
            GrowlDepth = 0.35f,
            Breath = 0.45f,
            Chest = 0.6f,
            Drive = 1.8f
        };

        /// <summary>A snowball or pellet to the head: a bonk, a wobbly groan and cartoon birdies circling.</summary>
        private static float[] SasquatchDazed(ref Rng rng)
        {
            var sound = new float[Samples(1.45f)];

            // The bonk on the head
            float[] bonk = Tone(0.12f, 620f, 420f, 0.015f, Hollow);
            Perc(bonk, 0.001f, 0.03f);
            Mix(sound, bonk, 0f, 0.6f);
            float[] knock = Modes(0.15f, 300f, 0.03f, Board);
            Mix(sound, knock, 0f, 0.5f);

            Mix(sound, Vocal(0.8f, ref rng, DazedVoice), 0.06f, 0.9f);

            // Two birds chirping round its head, fading away
            for (int i = 0; i < 9; i++)
            {
                float at = 0.35f + 0.11f * i;
                float lift = i % 2 == 0 ? 1f : 1.12f;
                float[] chirp = Slide(0.07f, 2400f * lift, 3500f * lift, Soft);
                Shape(chirp, (0f, 0f), (0.005f, 1f), (0.05f, 0.6f), (0.07f, 0f));
                Mix(sound, chirp, at, 0.22f * (1f - i / 11f));
            }

            return Finish(sound, 0.85f);
        }

        /// <summary>
        /// Source-filter voice. The source is a sawtooth "glottal" buzz with an octave-down
        /// sub-harmonic, per-cycle jitter and breath noise, chopped by slow growl pulses; the
        /// filter is a chest low-pass plus three resonant formants that move with the mouth.
        /// </summary>
        private static float[] Vocal(float seconds, ref Rng rng, Utterance voice)
        {
            var layer = new float[Samples(seconds)];
            var tilt = new OnePole(1100f, SampleRate);
            var chest = new Svf(170f, 0.7f, SampleRate);
            var formant1 = new Svf(voice.Formant1[0].value, 4f, SampleRate);
            var formant2 = new Svf(voice.Formant2[0].value, 5f, SampleRate);
            var formant3 = new Svf(voice.Formant3, 6f, SampleRate);
            var drift = new OnePole(4f, SampleRate);
            var wobble = new OnePole(7f, SampleRate);

            float phase = 0f;
            float subPhase = 0f;
            float growlPhase = 0f;
            float cycleGain = 1f;
            float cycleStretch = 1f;
            float pitch = voice.Pitch[0].value;
            float growlHz = voice.GrowlHz;
            float level = 0f;

            for (int i = 0; i < layer.Length; i++)
            {
                // Slow random wander keeps pitch and growl rate from sounding machine-steady
                float pitchWander = drift.LowPass(rng.NextBipolar());
                float growlWander = wobble.LowPass(rng.NextBipolar());

                if (i % ControlInterval == 0)
                {
                    float time = (float)i / SampleRate;
                    pitch = Dsp.Curve(voice.Pitch, time) * (1f + 3f * pitchWander);
                    growlHz = voice.GrowlHz * (1f + 14f * growlWander);
                    level = Dsp.Curve(voice.Level, time);
                    formant1.Set(Dsp.Curve(voice.Formant1, time), 4f, SampleRate);
                    formant2.Set(Dsp.Curve(voice.Formant2, time), 5f, SampleRate);
                }

                float increment = pitch * cycleStretch / SampleRate;
                float buzz = (2f * phase - 1f - Dsp.PolyBlep(phase, increment)) * cycleGain;
                phase += increment;
                if (phase >= 1f)
                {
                    // Every cycle differs a little in length and strength: the roughness of a strained voice
                    phase -= 1f;
                    cycleGain = 1f + 0.3f * rng.NextBipolar();
                    cycleStretch = 1f + 0.05f * rng.NextBipolar();
                }

                float subIncrement = increment * 0.5f;
                buzz += 0.6f * (2f * subPhase - 1f - Dsp.PolyBlep(subPhase, subIncrement));
                subPhase += subIncrement;
                if (subPhase >= 1f) subPhase -= 1f;

                growlPhase += growlHz / SampleRate;
                if (growlPhase >= 1f) growlPhase -= 1f;
                float pulse = 0.5f + 0.5f * Dsp.Sine(growlPhase + 0.25f);
                float gate = 1f - voice.GrowlDepth * (1f - pulse * pulse);

                float excitation = tilt.LowPass(buzz) * gate
                    + voice.Breath * rng.NextBipolar() * (0.3f + 0.7f * gate);

                float value = voice.Chest * chest.LowPass(excitation)
                    + 3.5f * formant1.BandPass(excitation)
                    + 3f * formant2.BandPass(excitation)
                    + 2f * formant3.BandPass(excitation);
                layer[i] = Dsp.SoftClip(value * voice.Drive * level);
            }
            return layer;
        }
    }
}
