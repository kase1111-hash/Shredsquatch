using System;
using System.Collections.Generic;

namespace Shredsquatch.Audio.Synth
{
    // People and toys: the rider's lines and the other riders' gibberish. Each outfit plays these
    // at its own pitch (RiderVoices) and each NPC at its own (NpcVoices), so one clip serves many voices.
    public static partial class SoundSynth
    {
        /// <summary>One human (or toy) voice line; every curve is (seconds, value) breakpoints.</summary>
        private sealed class VoiceLine
        {
            /// <summary>Pitch of the vocal folds in Hz.</summary>
            public (float time, float value)[] Pitch;

            /// <summary>Formants in Hz, before <see cref="Scale"/>: adult male vowel targets.</summary>
            public (float time, float value)[] F1;
            public (float time, float value)[] F2;
            public (float time, float value)[] F3;

            /// <summary>Loudness, 0..1.</summary>
            public (float time, float value)[] Level;

            /// <summary>1 = voiced buzz, 0 = breath only (h, whisper, gasp). Null means voiced throughout.</summary>
            public (float time, float value)[] Voicing;

            /// <summary>Formant scale: 1 adult male, about 1.17 adult female, 1.3 child or cartoon.</summary>
            public float Scale = 1f;

            /// <summary>Aspiration noise riding on voiced sound.</summary>
            public float Breath = 0.05f;

            public float VibratoHz = 5.5f;

            /// <summary>Vibrato depth as a fraction of the pitch (0.01 = about a sixth of a semitone).</summary>
            public float VibratoDepth = 0.01f;

            /// <summary>Slow random pitch drift, scale of a 4 Hz smoothed noise (1.5 = about 1.5 % RMS).</summary>
            public float Wander = 1.5f;

            /// <summary>Per-cycle period and level variation: roughness. Far below the Sasquatch's 5 % / 30 %.</summary>
            public float Jitter = 0.006f;
            public float Shimmer = 0.05f;

            /// <summary>Low-pass on the buzz: lower is a softer, breathier, falsetto-like voice.</summary>
            public float Brightness = 2200f;

            /// <summary>Peak brought to this before the soft clipper: above 1 the voice is pressed and edgy.</summary>
            public float Drive = 1.3f;
        }

        // Formant bandwidths: narrow enough to make vowels, wide enough not to whistle
        private const float VoiceQ1 = 5f;
        private const float VoiceQ2 = 8f;
        private const float VoiceQ3 = 10f;

        // A young, cartoon-leaning voice; each outfit moves it with its playback pitch
        private const float RiderScale = 1.18f;

        /// <summary>
        /// Source-filter voice for people and toys: a jittered sawtooth buzz with vibrato and
        /// breath, through three moving formants. Unlike <see cref="Vocal"/> it has no
        /// sub-harmonic, no growl pulses, light jitter and a voicing curve for h and gasps.
        /// </summary>
        private static float[] Voice(float seconds, ref Rng rng, VoiceLine v)
        {
            var layer = new float[Samples(seconds)];
            var tilt = new OnePole(v.Brightness, SampleRate);
            var aspirate = new OnePole(500f, SampleRate);
            var f1 = new Svf(v.F1[0].value * v.Scale, VoiceQ1, SampleRate);
            var f2 = new Svf(v.F2[0].value * v.Scale, VoiceQ2, SampleRate);
            var f3 = new Svf(v.F3[0].value * v.Scale, VoiceQ3, SampleRate);
            var drift = new OnePole(4f, SampleRate);

            float phase = 0f;
            float cycleGain = 1f;
            float cycleStretch = 1f;
            float pitch = v.Pitch[0].value;
            float level = 0f;
            float voicing = 1f;

            for (int i = 0; i < layer.Length; i++)
            {
                float wander = drift.LowPass(rng.NextBipolar());
                if (i % ControlInterval == 0)
                {
                    float time = (float)i / SampleRate;
                    float vibrato = 1f + v.VibratoDepth * Dsp.Sine(v.VibratoHz * time);
                    pitch = Dsp.Curve(v.Pitch, time) * vibrato * (1f + v.Wander * wander);
                    level = Dsp.Curve(v.Level, time);
                    voicing = v.Voicing != null ? Dsp.Curve(v.Voicing, time) : 1f;
                    f1.Set(Dsp.Curve(v.F1, time) * v.Scale, VoiceQ1, SampleRate);
                    f2.Set(Dsp.Curve(v.F2, time) * v.Scale, VoiceQ2, SampleRate);
                    f3.Set(Dsp.Curve(v.F3, time) * v.Scale, VoiceQ3, SampleRate);
                }

                float increment = pitch * cycleStretch / SampleRate;
                float buzz = (2f * phase - 1f - Dsp.PolyBlep(phase, increment)) * cycleGain;
                phase += increment;
                if (phase >= 1f)
                {
                    phase -= 1f;
                    cycleGain = 1f + v.Shimmer * rng.NextBipolar();
                    cycleStretch = 1f + v.Jitter * rng.NextBipolar();
                }

                float noise = aspirate.HighPass(rng.NextBipolar());
                float excitation = tilt.LowPass(buzz) * voicing + noise * (v.Breath * voicing + (1f - voicing));
                float value = f1.BandPass(excitation) + 0.8f * f2.BandPass(excitation) + 0.5f * f3.BandPass(excitation);
                layer[i] = value * level;
            }

            Punch(layer, v.Drive);
            return layer;
        }

        #region Rider lines

        /// <summary>"Yeah!": the small cheer, a rise-fall on "eh-a".</summary>
        private static readonly VoiceLine YeahLine = new VoiceLine
        {
            Pitch = new[] { (0f, 260f), (0.06f, 300f), (0.2f, 330f), (0.26f, 350f), (0.42f, 270f) },
            F1 = new[] { (0f, 280f), (0.05f, 330f), (0.12f, 560f), (0.22f, 660f), (0.42f, 600f) },
            F2 = new[] { (0f, 2250f), (0.05f, 2150f), (0.12f, 1850f), (0.22f, 1700f), (0.42f, 1550f) },
            F3 = new[] { (0f, 2900f), (0.12f, 2500f), (0.42f, 2400f) },
            Level = new[] { (0f, 0.4f), (0.02f, 0.8f), (0.08f, 1f), (0.3f, 0.8f), (0.43f, 0f) },
            Scale = RiderScale,
            VibratoHz = 6f,
            VibratoDepth = 0.012f,
            Drive = 1.5f
        };

        /// <summary>"Woo-HOO!": the big cheer. Its peak lands on A4, its first "oo" on E4: in key.</summary>
        private static readonly VoiceLine WooHooLine = new VoiceLine
        {
            Pitch = new[] { (0f, 240f), (0.2f, 300f), (0.26f, 300f), (0.32f, 330f), (0.42f, 440f), (0.6f, 415f), (0.76f, 330f) },
            F1 = new[] { (0f, 300f), (0.06f, 330f), (0.24f, 340f), (0.32f, 350f), (0.5f, 380f), (0.76f, 400f) },
            F2 = new[] { (0f, 650f), (0.06f, 880f), (0.24f, 900f), (0.32f, 900f), (0.5f, 980f), (0.76f, 1000f) },
            F3 = new[] { (0f, 2200f), (0.76f, 2300f) },
            Level = new[] { (0f, 0.4f), (0.04f, 0.9f), (0.2f, 0.85f), (0.25f, 0.3f), (0.31f, 0.35f), (0.36f, 1f), (0.6f, 0.85f), (0.78f, 0f) },
            Voicing = new[] { (0f, 1f), (0.24f, 1f), (0.26f, 0f), (0.31f, 0f), (0.34f, 1f) },
            Scale = RiderScale,
            Breath = 0.06f,
            VibratoHz = 6f,
            VibratoDepth = 0.02f,
            Drive = 1.5f
        };

        /// <summary>Sharp in-breath "hhuh!": breath through an opening mouth, closed by a voiced catch.</summary>
        private static readonly VoiceLine GaspLine = new VoiceLine
        {
            Pitch = new[] { (0f, 300f), (0.2f, 300f), (0.24f, 330f), (0.32f, 300f) },
            F1 = new[] { (0f, 650f), (0.2f, 560f), (0.32f, 600f) },
            F2 = new[] { (0f, 1250f), (0.2f, 1700f), (0.32f, 1500f) },
            F3 = new[] { (0f, 2600f), (0.2f, 2800f), (0.32f, 2700f) },
            Level = new[] { (0f, 0.5f), (0.015f, 1f), (0.12f, 0.9f), (0.2f, 0.7f), (0.215f, 0.3f), (0.24f, 0.55f), (0.33f, 0f) },
            Voicing = new[] { (0f, 0f), (0.2f, 0f), (0.22f, 1f) },
            Scale = RiderScale,
            VibratoDepth = 0f,
            Drive = 1.2f
        };

        /// <summary>"Eep!": a fear yelp that leaps up and trembles.</summary>
        private static readonly VoiceLine YelpLine = new VoiceLine
        {
            Pitch = new[] { (0f, 380f), (0.05f, 700f), (0.16f, 640f), (0.3f, 520f) },
            F1 = new[] { (0f, 300f), (0.15f, 330f), (0.3f, 400f) },
            F2 = new[] { (0f, 2300f), (0.15f, 2250f), (0.3f, 2050f) },
            F3 = new[] { (0f, 3000f), (0.3f, 2900f) },
            Level = new[] { (0f, 0.4f), (0.012f, 1f), (0.18f, 0.8f), (0.31f, 0f) },
            Scale = RiderScale,
            VibratoHz = 9f,
            VibratoDepth = 0.03f,
            Shimmer = 0.08f,
            Drive = 1.7f
        };

        /// <summary>A short "oof" for a wipeout.</summary>
        private static readonly VoiceLine OofLine = new VoiceLine
        {
            Pitch = new[] { (0f, 260f), (0.04f, 230f), (0.2f, 170f) },
            F1 = new[] { (0f, 350f), (0.1f, 380f), (0.2f, 300f) },
            F2 = new[] { (0f, 900f), (0.2f, 800f) },
            F3 = new[] { (0f, 2300f), (0.2f, 2200f) },
            Level = new[] { (0f, 0.6f), (0.01f, 1f), (0.12f, 0.7f), (0.21f, 0f) },
            Scale = RiderScale,
            Breath = 0.15f,
            VibratoDepth = 0f,
            Shimmer = 0.1f,
            Drive = 1.8f
        };

        /// <summary>"Aaaah!" falling away into the crevasse: an open vowel, trembling, sinking and darkening.</summary>
        private static readonly VoiceLine ScreamLine = new VoiceLine
        {
            Pitch = new[] { (0f, 420f), (0.15f, 560f), (0.8f, 500f), (1.5f, 380f) },
            F1 = new[] { (0f, 650f), (0.15f, 730f), (1.5f, 700f) },
            F2 = new[] { (0f, 1300f), (0.15f, 1090f), (1.5f, 1050f) },
            F3 = new[] { (0f, 2600f), (0.15f, 2440f), (1.5f, 2400f) },
            Level = new[] { (0f, 0.5f), (0.02f, 1f), (0.9f, 0.7f), (1.5f, 0f) },
            Scale = RiderScale,
            VibratoHz = 6.5f,
            VibratoDepth = 0.03f,
            Shimmer = 0.08f,
            Drive = 1.8f
        };

        /// <summary>"Phew": a relieved out-breath sliding down, half whispered.</summary>
        private static readonly VoiceLine PhewLine = new VoiceLine
        {
            Pitch = new[] { (0f, 300f), (0.1f, 290f), (0.45f, 200f) },
            F1 = new[] { (0f, 300f), (0.08f, 330f), (0.45f, 320f) },
            F2 = new[] { (0f, 1000f), (0.08f, 1700f), (0.25f, 900f), (0.45f, 850f) },
            F3 = new[] { (0f, 2300f), (0.45f, 2250f) },
            Level = new[] { (0f, 0.5f), (0.02f, 0.9f), (0.1f, 1f), (0.35f, 0.5f), (0.46f, 0f) },
            Voicing = new[] { (0f, 0f), (0.08f, 0f), (0.14f, 0.7f), (0.45f, 0.4f) },
            Scale = RiderScale,
            Breath = 0.3f,
            VibratoDepth = 0f,
            Brightness = 1600f,
            Drive = 1.1f
        };

        /// <summary>Toy soldier's "Hup!": aspirated "huh", lips closing on a p.</summary>
        private static readonly VoiceLine HupLine = new VoiceLine
        {
            Pitch = new[] { (0f, 150f), (0.06f, 165f), (0.16f, 150f) },
            F1 = new[] { (0f, 620f), (0.12f, 640f), (0.16f, 350f) },
            F2 = new[] { (0f, 1200f), (0.12f, 1190f), (0.16f, 900f) },
            F3 = new[] { (0f, 2450f), (0.16f, 2300f) },
            Level = new[] { (0f, 0.6f), (0.03f, 0.7f), (0.05f, 1f), (0.13f, 0.9f), (0.165f, 0f) },
            Voicing = new[] { (0f, 0f), (0.035f, 0f), (0.05f, 1f) },
            Scale = 1f,
            Breath = 0.08f,
            VibratoDepth = 0f,
            Drive = 1.8f
        };

        /// <summary>Toy soldier's "Hoo-AH!": a barked two-part call, falling at the end.</summary>
        private static readonly VoiceLine HooAhLine = new VoiceLine
        {
            Pitch = new[] { (0f, 130f), (0.18f, 150f), (0.24f, 165f), (0.32f, 175f), (0.6f, 128f) },
            F1 = new[] { (0f, 320f), (0.18f, 330f), (0.26f, 700f), (0.6f, 650f) },
            F2 = new[] { (0f, 800f), (0.18f, 820f), (0.26f, 1150f), (0.6f, 1100f) },
            F3 = new[] { (0f, 2250f), (0.26f, 2400f), (0.6f, 2350f) },
            Level = new[] { (0f, 0.5f), (0.03f, 0.6f), (0.06f, 0.85f), (0.17f, 0.8f), (0.22f, 0.55f), (0.27f, 1f), (0.45f, 0.85f), (0.62f, 0f) },
            Voicing = new[] { (0f, 0f), (0.035f, 0f), (0.05f, 1f) },
            Scale = 1f,
            Breath = 0.1f,
            VibratoDepth = 0f,
            Jitter = 0.01f,
            Shimmer = 0.1f,
            Drive = 2.2f
        };

        /// <summary>Lost hiker's "Yoo-HOO!": a yodel break from chest voice up to falsetto, A3 to E5.</summary>
        private static readonly VoiceLine YooHooLine = new VoiceLine
        {
            Pitch = new[] { (0f, 200f), (0.06f, 220f), (0.24f, 220f), (0.27f, 660f), (0.5f, 659f), (0.72f, 587f) },
            F1 = new[] { (0f, 280f), (0.06f, 320f), (0.24f, 330f), (0.27f, 420f), (0.72f, 420f) },
            F2 = new[] { (0f, 2200f), (0.07f, 900f), (0.24f, 880f), (0.27f, 950f), (0.72f, 950f) },
            F3 = new[] { (0f, 2900f), (0.07f, 2300f), (0.72f, 2400f) },
            Level = new[] { (0f, 0.45f), (0.03f, 0.9f), (0.22f, 0.85f), (0.25f, 0.4f), (0.29f, 1f), (0.55f, 0.85f), (0.73f, 0f) },
            Voicing = new[] { (0f, 1f), (0.24f, 1f), (0.25f, 0.4f), (0.27f, 1f) },
            Scale = 1.05f,
            VibratoHz = 5.5f,
            VibratoDepth = 0.018f,
            Brightness = 1600f,
            Drive = 1.3f
        };

        /// <summary>Spiky merc's "Hyah!": short, low and firm.</summary>
        private static readonly VoiceLine HyahLine = new VoiceLine
        {
            Pitch = new[] { (0f, 170f), (0.05f, 230f), (0.12f, 225f), (0.28f, 165f) },
            F1 = new[] { (0f, 300f), (0.05f, 600f), (0.12f, 730f), (0.28f, 680f) },
            F2 = new[] { (0f, 2200f), (0.05f, 1500f), (0.12f, 1100f), (0.28f, 1050f) },
            F3 = new[] { (0f, 2900f), (0.12f, 2450f), (0.28f, 2400f) },
            Level = new[] { (0f, 0.5f), (0.02f, 0.6f), (0.05f, 1f), (0.18f, 0.85f), (0.29f, 0f) },
            Voicing = new[] { (0f, 0f), (0.025f, 0f), (0.045f, 1f) },
            Scale = 1.05f,
            Breath = 0.1f,
            VibratoDepth = 0f,
            Drive = 2f
        };

        /// <summary>
        /// The neon rider's "Whooo!": one breathy whoop sliding up an octave and a half from E4
        /// to C5, held bright with a wide vibrato, then dropping to A4. All in key.
        /// </summary>
        private static readonly VoiceLine WhooLine = new VoiceLine
        {
            Pitch = new[] { (0f, 290f), (0.09f, 330f), (0.22f, 523f), (0.42f, 523f), (0.56f, 440f) },
            F1 = new[] { (0f, 300f), (0.05f, 330f), (0.22f, 380f), (0.56f, 400f) },
            F2 = new[] { (0f, 700f), (0.05f, 860f), (0.22f, 950f), (0.56f, 980f) },
            F3 = new[] { (0f, 2250f), (0.56f, 2350f) },
            Level = new[] { (0f, 0.45f), (0.03f, 0.85f), (0.2f, 1f), (0.44f, 0.9f), (0.58f, 0f) },
            Voicing = new[] { (0f, 0.4f), (0.04f, 1f) },
            Scale = RiderScale,
            Breath = 0.07f,
            VibratoHz = 6.5f,
            VibratoDepth = 0.025f,
            Brightness = 2600f,
            Drive = 1.6f
        };

        private static float[] CheerSmall(ref Rng rng)
        {
            var sound = new float[Samples(0.45f)];
            Mix(sound, Voice(0.43f, ref rng, YeahLine), 0f, 1f);
            return Finish(sound, 0.55f);
        }

        private static float[] CheerBig(ref Rng rng)
        {
            var sound = new float[Samples(0.8f)];
            Mix(sound, Voice(0.78f, ref rng, WooHooLine), 0f, 1f);
            return Finish(sound, 0.65f);
        }

        private static float[] FearGasp(ref Rng rng)
        {
            var sound = new float[Samples(0.35f)];
            Mix(sound, Voice(0.33f, ref rng, GaspLine), 0f, 1f);

            // The turbulence at the teeth that makes an in-breath hiss
            float[] hiss = NoiseBand(0.2f, ref rng, Pass.Band, 3800f, 4600f, 1.2f);
            Shape(hiss, (0f, 0f), (0.012f, 1f), (0.15f, 0.7f), (0.2f, 0f));
            Mix(sound, hiss, 0f, 0.15f);
            return Finish(sound, 0.5f);
        }

        private static float[] FearYelp(ref Rng rng)
        {
            var sound = new float[Samples(0.33f)];
            Mix(sound, Voice(0.31f, ref rng, YelpLine), 0f, 1f);
            return Finish(sound, 0.6f);
        }

        private static float[] Oof(ref Rng rng)
        {
            var sound = new float[Samples(0.22f)];
            Mix(sound, Voice(0.21f, ref rng, OofLine), 0f, 1f);
            return Finish(sound, 0.6f);
        }

        private static float[] FallScream(ref Rng rng)
        {
            var sound = new float[Samples(1.6f)];
            float[] voice = Voice(1.5f, ref rng, ScreamLine);

            // Receding: the treble goes first as the rider drops away between the walls
            Filter(voice, Pass.Low, 6000f, 700f, 0.7f);
            Mix(sound, voice, 0f, 1f);
            AddEcho(sound, 0.17f, 0.45f, 2000f, 0.35f);
            return Finish(sound, 0.7f, 0.1f);
        }

        private static float[] Phew(ref Rng rng)
        {
            var sound = new float[Samples(0.48f)];
            Mix(sound, Voice(0.47f, ref rng, PhewLine), 0f, 1f);
            return Finish(sound, 0.45f);
        }

        /// <summary>Thin "toy speaker" colour for the plastic soldier: no lows, no highs, a little grit.</summary>
        private static void ToySpeaker(float[] layer)
        {
            HighPass(layer, 350f);
            HighPass(layer, 350f);
            LowPass(layer, 3200f);
            LowPass(layer, 3200f);
            Punch(layer, 1.8f);
        }

        private static float[] SoldierHup(ref Rng rng)
        {
            var sound = new float[Samples(0.2f)];
            float[] voice = Voice(0.17f, ref rng, HupLine);
            ToySpeaker(voice);
            Mix(sound, voice, 0f, 1f);

            // The lips parting after the p
            float[] release = NoiseBand(0.02f, ref rng, Pass.Band, 1200f, 1200f, 1f);
            Perc(release, 0.0005f, 0.004f);
            Mix(sound, release, 0.172f, 0.12f);
            return Finish(sound, 0.55f);
        }

        private static float[] SoldierHooAh(ref Rng rng)
        {
            var sound = new float[Samples(0.64f)];
            float[] voice = Voice(0.63f, ref rng, HooAhLine);
            ToySpeaker(voice);
            Mix(sound, voice, 0f, 1f);
            return Finish(sound, 0.65f);
        }

        /// <summary>Rubber squeaky toy: squeezed (rising) then released (falling). Not a voice at all.</summary>
        private static float[] BunnySqueak(ref Rng rng)
        {
            var sound = new float[Samples(0.32f)];
            Mix(sound, Squeak(0.13f, ref rng, 1500f, 2300f), 0f, 1f);
            Mix(sound, Squeak(0.12f, ref rng, 2150f, 1550f), 0.17f, 0.8f);
            return Finish(sound, 0.5f);
        }

        private static float[] HikerYooHoo(ref Rng rng)
        {
            var sound = new float[Samples(0.76f)];
            Mix(sound, Voice(0.74f, ref rng, YooHooLine), 0f, 1f);
            AddEcho(sound, 0.16f, 0.3f, 2500f, 0.25f);   // a little mountain echo
            return Finish(sound, 0.6f, 0.04f);
        }

        private static float[] HeroHyah(ref Rng rng)
        {
            var sound = new float[Samples(0.3f)];
            Mix(sound, Voice(0.29f, ref rng, HyahLine), 0f, 1f);
            return Finish(sound, 0.6f);
        }

        private static float[] NeonWhoo(ref Rng rng)
        {
            var sound = new float[Samples(0.6f)];
            Mix(sound, Voice(0.58f, ref rng, WhooLine), 0f, 1f);
            return Finish(sound, 0.6f);
        }

        /// <summary>One squeak of a rubber toy's reed: a narrow pulse gliding in pitch, through a nasal band, with air.</summary>
        private static float[] Squeak(float seconds, ref Rng rng, float startHz, float endHz)
        {
            var layer = new float[Samples(seconds)];
            var osc = new Osc(0f);
            var nose = new Svf(2600f, 2.5f, SampleRate);
            float step = MathF.Pow(endHz / startHz, 1f / Math.Max(1, layer.Length));
            float hz = startHz;
            for (int i = 0; i < layer.Length; i++)
            {
                float wobble = 1f + 0.015f * Dsp.Sine(23f * i / SampleRate);
                layer[i] = nose.BandPass(osc.Pulse(hz * wobble / SampleRate, 0.18f)) + 0.08f * rng.NextBipolar();
                hz *= step;
            }
            Shape(layer, (0f, 0.4f), (0.01f, 1f), (seconds * 0.75f, 0.85f), (seconds, 0f));
            Dsp.Normalize(layer, 1f);
            return layer;
        }

        #endregion

        #region Babble

        // Adult male vowel formants (Peterson and Barney's averages); VoiceLine.Scale lifts them
        private static readonly (float f1, float f2, float f3)[] Vowels =
        {
            (730f, 1090f, 2440f), // 0 "ah" father
            (530f, 1840f, 2480f), // 1 "eh" bet
            (270f, 2290f, 3010f), // 2 "ee" beet
            (570f, 840f, 2410f),  // 3 "aw" bought
            (300f, 870f, 2240f),  // 4 "oo" boot
            (660f, 1720f, 2410f), // 5 "a"  bat
            (640f, 1190f, 2390f)  // 6 "uh" but
        };

        // Where the formants start as a consonant opens into the vowel
        private static readonly (float f1, float f2, float f3)[] Loci =
        {
            (250f, 800f, 2200f),  // lips: b m w
            (250f, 1700f, 2600f), // tongue tip: d n l
            (250f, 2000f, 2100f), // back: g k
            (270f, 2250f, 2950f)  // glide: y
        };

        private static readonly int[] LowVowels = { 0, 3, 4, 6 };   // ah aw oo uh: "whoa, duuude"
        private static readonly int[] HighVowels = { 1, 2, 5, 0 };  // eh ee a ah: "like, totally"

        // The two NPC voice families: a low "dude" voice and a high "valley" voice
        private const float LowVoiceHz = 150f;
        private const float HighVoiceHz = 240f;
        private const float HighVoiceScale = 1.17f;

        /// <summary>How a line is said: its pitch contour and its voice quality.</summary>
        private enum Tune
        {
            Chatter,    // a friendly exclamation: up, then down
            Cheer,      // bright, climbing, the last word held
            Angry,      // high, flat, bitten off and harsh
            Scared      // fast, trembling, rising to a squeak
        }

        /// <summary>The pitch contour of a line, as a multiple of the voice's pitch, by progress 0..1.</summary>
        private static float TuneAt(Tune tune, float progress)
        {
            switch (tune)
            {
                case Tune.Cheer: return progress < 0.6f ? 1.05f + 0.25f * progress / 0.6f : 1.3f + 0.2f * (progress - 0.6f) / 0.4f;
                case Tune.Angry: return 1.3f - 0.15f * progress;
                case Tune.Scared: return progress < 0.5f ? 1.1f + 0.1f * progress : 1.15f + 0.5f * (progress - 0.5f) / 0.5f;
                default: return progress < 0.3f ? 1.1f + 0.7f * progress : 1.31f - 0.45f * (progress - 0.3f) / 0.7f;
            }
        }

        /// <summary>
        /// Gibberish speech: consonant-vowel syllables drawn from <paramref name="vowelSet"/>, each
        /// opening from a consonant's formant locus, on the pitch contour of <paramref name="tune"/>.
        /// </summary>
        private static VoiceLine Babble(ref Rng rng, int syllables, float syllablesPerSecond, float pitchHz,
            Tune tune, int[] vowelSet, float scale, out float seconds)
        {
            var pitch = new List<(float, float)>();
            var f1 = new List<(float, float)>();
            var f2 = new List<(float, float)>();
            var f3 = new List<(float, float)>();
            var level = new List<(float, float)>();
            var voicing = new List<(float, float)>();
            float t = 0f;

            // Angry syllables are bitten off from above; the others scoop up into the vowel
            float scoop = tune == Tune.Angry ? 1.06f : tune == Tune.Cheer ? 0.9f : tune == Tune.Scared ? 0.95f : 0.96f;
            float held = tune == Tune.Angry ? 1.3f : tune == Tune.Cheer ? 2.2f : tune == Tune.Scared ? 1.5f : 1.6f;

            for (int s = 0; s < syllables; s++)
            {
                bool last = s == syllables - 1;
                float length = rng.Range(0.8f, 1.2f) / syllablesPerSecond;
                if (last) length *= held;
                float progress = syllables > 1 ? (float)s / (syllables - 1) : 0f;
                (float f1, float f2, float f3) vowel = Vowels[vowelSet[(int)(rng.NextFloat() * vowelSet.Length)]];
                int kind = (int)(rng.NextFloat() * (Loci.Length + 1));
                bool aspirated = kind == Loci.Length;
                (float f1, float f2, float f3) locus = aspirated ? vowel : Loci[kind];

                float note = pitchHz * TuneAt(tune, progress) * MathF.Pow(2f, rng.Range(-1.5f, 1.5f) / 12f);
                float tail;
                switch (tune)
                {
                    case Tune.Angry: tail = 0.9f; break;
                    case Tune.Cheer: tail = last ? 0.94f : 1f; break;
                    case Tune.Scared: tail = last ? 1.12f : 1.04f; break;
                    default: tail = 0.98f; break;
                }

                float open = t + 0.3f * length;
                float hold = t + 0.8f * length;

                // Closure at the syllable's start; the very first one already speaks
                float startLevel = s == 0 ? 0.45f : (aspirated ? 0.3f : 0.12f);
                level.Add((t, startLevel));
                level.Add((open, 1f));
                level.Add((hold, tune == Tune.Angry ? 0.9f : 0.8f));

                voicing.Add((t, aspirated ? 0f : 1f));
                voicing.Add((open, 1f));

                pitch.Add((t, note * scoop));
                pitch.Add((open, note));
                pitch.Add((hold, note * tail));

                f1.Add((t, locus.f1));
                f2.Add((t, locus.f2));
                f3.Add((t, locus.f3));
                f1.Add((open, vowel.f1));
                f2.Add((open, vowel.f2));
                f3.Add((open, vowel.f3));
                f1.Add((hold, vowel.f1));
                f2.Add((hold, vowel.f2));
                f3.Add((hold, vowel.f3));

                t += length;
            }

            // Let the last vowel die away
            level.Add((t + 0.05f, 0f));
            seconds = t + 0.08f;

            var line = new VoiceLine
            {
                Pitch = pitch.ToArray(),
                F1 = f1.ToArray(),
                F2 = f2.ToArray(),
                F3 = f3.ToArray(),
                Level = level.ToArray(),
                Voicing = voicing.ToArray(),
                Scale = scale,
                VibratoHz = 6f,
                VibratoDepth = 0.008f,
                Breath = 0.06f,
                Jitter = 0.006f,
                Shimmer = 0.05f,
                Brightness = 2200f,
                Drive = 1.4f
            };

            switch (tune)
            {
                case Tune.Cheer:
                    line.VibratoDepth = 0.025f;
                    line.Breath = 0.05f;
                    line.Brightness = 3400f;
                    line.Drive = 1.7f;
                    break;
                case Tune.Angry:
                    line.Breath = 0.12f;
                    line.Jitter = 0.012f;
                    line.Shimmer = 0.12f;
                    line.Brightness = 3200f;
                    line.Drive = 2.2f;
                    break;
                case Tune.Scared:
                    // A trembling, breathy voice
                    line.VibratoHz = 9f;
                    line.VibratoDepth = 0.03f;
                    line.Breath = 0.15f;
                    line.Jitter = 0.01f;
                    line.Shimmer = 0.1f;
                    line.Brightness = 2000f;
                    break;
            }
            return line;
        }

        /// <summary>
        /// One NPC line in the low or the high voice. Each NPC plays it at its own pitch
        /// (NpcVoices), which moves pitch, formants and pace together.
        /// </summary>
        private static float[] NpcLine(ref Rng rng, Tune tune, bool high)
        {
            int syllables;
            float rate;
            float lift;
            float peak;
            switch (tune)
            {
                case Tune.Cheer:
                    syllables = 4;
                    rate = high ? 8f : 7.5f;
                    lift = 1.15f;
                    peak = 0.6f;
                    break;
                case Tune.Angry:
                    syllables = 5;
                    rate = high ? 11f : 10.5f;
                    lift = 1.13f;
                    peak = 0.7f;
                    break;
                case Tune.Scared:
                    syllables = 5;
                    rate = high ? 10.5f : 10f;
                    lift = 1.2f;
                    peak = 0.6f;
                    break;
                default:
                    syllables = 5;
                    rate = high ? 9.5f : 8.5f;
                    lift = 1f;
                    peak = 0.6f;
                    break;
            }

            float pitchHz = (high ? HighVoiceHz : LowVoiceHz) * lift;
            VoiceLine line = Babble(ref rng, syllables, rate, pitchHz, tune, high ? HighVowels : LowVowels,
                high ? HighVoiceScale : 1f, out float seconds);
            var sound = new float[Samples(seconds + 0.02f)];
            Mix(sound, Voice(seconds, ref rng, line), 0f, 1f);
            return Finish(sound, peak);
        }

        #endregion
    }
}
