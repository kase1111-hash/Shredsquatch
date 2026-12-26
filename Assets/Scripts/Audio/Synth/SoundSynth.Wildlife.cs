using Shredsquatch.Wildlife;

namespace Shredsquatch.Audio.Synth
{
    // The animals: birds bursting out of a tree, the elk herd, the bear the rider chases, the
    // snow fox, the rabbits, the moose and the owls. Toy-sized calls, every one under 1.2 s and nearly all
    // dry, so they can play often out in the world without crowding the toys. Each starts on a
    // transient (a wing clap, a snort, a hoof, a voice's first step) so it speaks at once.
    public static partial class SoundSynth
    {
        #region Birds

        /// <summary>A flock bursting out of a tree: wings clapping open, a whirr of small wings and alarm chirps.</summary>
        private static float[] BirdFlush(ref Rng rng)
        {
            var sound = new float[Samples(0.85f)];

            // The nearest wings clap open at once, the rest of the flock a moment after
            float[] claps = { 0f, 0.03f, 0.075f, 0.13f };
            float[] clapGains = { 0.9f, 0.7f, 0.6f, 0.45f };
            for (int i = 0; i < claps.Length; i++)
            {
                float[] clap = NoiseBand(0.05f, ref rng, Pass.Band, 1900f, 950f, 1.2f);
                Perc(clap, 0.001f, 0.012f);
                Mix(sound, clap, claps[i], clapGains[i]);
            }

            // Many small wings beating about twenty times a second, fading as they climb away,
            // over a slower beat of the bigger birds
            float[] whirr = NoiseBand(0.78f, ref rng, Pass.Band, 1500f, 850f, 1.8f);
            Tremolo(whirr, 21f, 0.8f);
            Shape(whirr, (0f, 0.5f), (0.06f, 1f), (0.4f, 0.65f), (0.78f, 0f));
            Mix(sound, whirr, 0f, 0.75f);

            float[] beat = NoiseBand(0.6f, ref rng, Pass.Band, 1100f, 700f, 1.5f);
            Tremolo(beat, 15f, 0.85f);
            Shape(beat, (0f, 0f), (0.05f, 1f), (0.3f, 0.6f), (0.6f, 0f));
            Mix(sound, beat, 0.05f, 0.45f);

            // Alarm chirps, quicker and higher than the dazed Sasquatch's birdies
            for (int i = 0; i < 6; i++)
            {
                float lift = i % 2 == 0 ? 1f : 1.12f;
                float[] chirp = Slide(0.055f, 3000f * lift, 4200f * lift, Soft);
                Shape(chirp, (0f, 0f), (0.004f, 1f), (0.04f, 0.6f), (0.055f, 0f));
                Mix(sound, chirp, 0.06f + 0.1f * i, 0.3f * (1f - i / 9f));
            }

            return Finish(sound, 0.6f);
        }

        #endregion

        #region Elk

        // The bull's grunt before its whistle: a big chest, a short rough "uh"
        private static readonly Utterance ElkGruntVoice = new Utterance
        {
            Pitch = new[] { (0f, 150f), (0.08f, 165f), (0.22f, 120f) },
            Formant1 = new[] { (0f, 480f), (0.1f, 560f), (0.22f, 450f) },
            Formant2 = new[] { (0f, 1150f), (0.1f, 1300f), (0.22f, 1100f) },
            Formant3 = 2600f,
            Level = new[] { (0f, 0f), (0.004f, 0.4f), (0.04f, 1f), (0.15f, 0.7f), (0.22f, 0f) },
            GrowlHz = 28f,
            GrowlDepth = 0.3f,
            Breath = 0.5f,
            Chest = 0.3f,
            Drive = 1.8f
        };

        // The whistle climbs from A4 to E6, holds and falls to A5: in A minor, like the effects
        private static readonly (float time, float value)[] BugleWhistlePitch =
        {
            (0f, 440f), (0.18f, 1318.5f), (0.62f, 1318.5f), (0.85f, 880f)
        };

        private static readonly (float time, float value)[] BugleWhistleLevel =
        {
            (0f, 0f), (0.04f, 0.6f), (0.18f, 1f), (0.62f, 0.9f), (0.85f, 0f)
        };

        /// <summary>A herd's heads come up: one sharp snort through big nostrils, and a smaller one after it.</summary>
        private static float[] ElkSnort(ref Rng rng)
        {
            var sound = new float[Samples(0.42f)];

            // The nostrils flutter as the air blasts through them
            float[] blast = NoiseBand(0.26f, ref rng, Pass.Band, 950f, 520f, 1.3f);
            Tremolo(blast, 34f, 0.35f);
            Shape(blast, (0f, 0.5f), (0.008f, 1f), (0.07f, 0.6f), (0.26f, 0f));
            Mix(sound, blast, 0f, 1f);

            float[] chest = NoiseBand(0.26f, ref rng, Pass.Low, 380f, 300f, 0.9f);
            Shape(chest, (0f, 0.5f), (0.01f, 1f), (0.08f, 0.5f), (0.26f, 0f));
            Mix(sound, chest, 0f, 0.55f);

            float[] again = NoiseBand(0.15f, ref rng, Pass.Band, 880f, 560f, 1.3f);
            Tremolo(again, 30f, 0.3f);
            Shape(again, (0f, 0f), (0.01f, 1f), (0.05f, 0.5f), (0.15f, 0f));
            Mix(sound, again, 0.25f, 0.5f);

            return Finish(sound, 0.6f);
        }

        /// <summary>The bull's call: a grunt that breaks into a high, breathy whistle, and its echo off the trees.</summary>
        private static float[] ElkBugle(ref Rng rng)
        {
            var sound = new float[Samples(1.15f)];
            Mix(sound, Vocal(0.22f, ref rng, ElkGruntVoice), 0f, 0.7f);
            Mix(sound, Whistle(0.85f, ref rng, BugleWhistlePitch, BugleWhistleLevel), 0.12f, 0.8f);

            AddEcho(sound, 0.21f, 0.3f, 2000f, 0.25f);
            return Finish(sound, 0.7f, 0.1f);
        }

        /// <summary>The herd galloping off: a drum of hooves on packed snow, the last ones further away.</summary>
        private static float[] ElkHooves(ref Rng rng)
        {
            var sound = new float[Samples(0.8f)];

            // Two strides of a gallop (three beats each, the leading foot last), then a straggler
            float[] times = { 0f, 0.08f, 0.17f, 0.36f, 0.44f, 0.53f, 0.68f };
            float[] gains = { 1f, 0.75f, 0.85f, 0.9f, 0.7f, 0.8f, 0.5f };
            for (int i = 0; i < times.Length; i++)
            {
                float lift = 1f + 0.06f * (i % 3);
                Hoof(sound, ref rng, times[i], gains[i], 180f * lift, 70f * lift);
            }

            Punch(sound, 1.3f);
            return Finish(sound, 0.75f);
        }

        #endregion

        #region Bear

        // A toy bear: pitched well above the Sasquatch's voices, so the two never blur
        private static readonly Utterance BearGrowlVoice = new Utterance
        {
            Pitch = new[] { (0f, 95f), (0.15f, 115f), (0.5f, 100f), (0.8f, 80f) },
            Formant1 = new[] { (0f, 420f), (0.2f, 520f), (0.8f, 400f) },
            Formant2 = new[] { (0f, 1100f), (0.25f, 1300f), (0.8f, 1050f) },
            Formant3 = 2600f,
            Level = new[] { (0f, 0f), (0.004f, 0.3f), (0.08f, 0.85f), (0.25f, 1f), (0.55f, 0.7f), (0.8f, 0f) },
            GrowlHz = 42f,
            GrowlDepth = 0.7f,
            Breath = 0.55f,
            Chest = 0.45f,
            Drive = 2.4f
        };

        private static readonly Utterance BearRoarVoice = new Utterance
        {
            Pitch = new[] { (0f, 110f), (0.12f, 150f), (0.55f, 128f), (0.95f, 84f) },
            Formant1 = new[] { (0f, 450f), (0.15f, 650f), (0.6f, 600f), (0.95f, 420f) },
            Formant2 = new[] { (0f, 1000f), (0.15f, 1300f), (0.6f, 1200f), (0.95f, 950f) },
            Formant3 = 2400f,
            Level = new[] { (0f, 0f), (0.004f, 0.35f), (0.08f, 0.9f), (0.25f, 1f), (0.65f, 0.75f), (0.95f, 0f) },
            GrowlHz = 36f,
            GrowlDepth = 0.6f,
            Breath = 0.4f,
            Chest = 0.55f,
            Drive = 2.8f
        };

        // The comic "oof" of a tripped bear: a dark "oo" falling away
        private static readonly Utterance BearOofVoice = new Utterance
        {
            Pitch = new[] { (0f, 160f), (0.06f, 150f), (0.26f, 90f) },
            Formant1 = new[] { (0f, 420f), (0.1f, 400f), (0.26f, 330f) },
            Formant2 = new[] { (0f, 900f), (0.1f, 820f), (0.26f, 700f) },
            Formant3 = 2300f,
            Level = new[] { (0f, 0f), (0.004f, 0.4f), (0.03f, 1f), (0.14f, 0.7f), (0.26f, 0f) },
            GrowlHz = 26f,
            GrowlDepth = 0.3f,
            Breath = 0.5f,
            Chest = 0.5f,
            Drive = 2f
        };

        /// <summary>The running bear's breath: a chuff out through the throat and a quick pull of air back in.</summary>
        private static float[] BearHuff(ref Rng rng)
        {
            var sound = new float[Samples(0.45f)];

            float[] chuff = NoiseBand(0.16f, ref rng, Pass.Band, 750f, 420f, 1.4f);
            Perc(chuff, 0.002f, 0.045f);
            Mix(sound, chuff, 0f, 1f);

            float[] throat = Tone(0.12f, 170f, 95f, 0.03f, Warm);
            Perc(throat, 0.002f, 0.035f);
            Mix(sound, throat, 0f, 0.45f);

            float[] draw = NoiseBand(0.14f, ref rng, Pass.Band, 1100f, 1500f, 1.2f);
            Shape(draw, (0f, 0f), (0.03f, 1f), (0.1f, 0.6f), (0.14f, 0f));
            Mix(sound, draw, 0.22f, 0.45f);

            return Finish(sound, 0.6f);
        }

        /// <summary>The bear grumbling as the rider tags it: close by, so dry.</summary>
        private static float[] BearGrowl(ref Rng rng)
        {
            var sound = new float[Samples(0.85f)];
            Mix(sound, Vocal(0.8f, ref rng, BearGrowlVoice), 0f, 1f);
            return Finish(sound, 0.75f);
        }

        /// <summary>The bear startled into a run: a short toy roar and one slap back off the trees.</summary>
        private static float[] BearRoar(ref Rng rng)
        {
            var sound = new float[Samples(1.1f)];
            Mix(sound, Vocal(0.95f, ref rng, BearRoarVoice), 0f, 1f);

            AddEcho(sound, 0.15f, 0.3f, 2000f, 0.2f);
            return Finish(sound, 0.9f, 0.08f);
        }

        /// <summary>A throw trips the bear: a bonk, a comic "oof", its belly hitting the snow and a short skid.</summary>
        private static float[] BearStumble(ref Rng rng)
        {
            var sound = new float[Samples(0.85f)];

            float[] bonk = Tone(0.12f, 520f, 360f, 0.015f, Hollow);
            Perc(bonk, 0.001f, 0.03f);
            Mix(sound, bonk, 0f, 0.55f);

            Mix(sound, Vocal(0.26f, ref rng, BearOofVoice), 0.04f, 0.9f);

            float[] thump = Tone(0.22f, 120f, 50f, 0.04f, Pure);
            Perc(thump, 0.002f, 0.06f);
            Saturate(thump, 1.8f);
            Mix(sound, thump, 0.28f, 0.8f);

            float[] pack = NoiseBand(0.2f, ref rng, Pass.Band, 320f, 320f, 0.7f);
            Perc(pack, 0.002f, 0.05f);
            Mix(sound, pack, 0.28f, 1f);

            float[] skid = NoiseBand(0.4f, ref rng, Pass.High, 3000f, 3000f, 0.7f);
            Granulate(skid, ref rng, 300f, 0.004f);
            Shape(skid, (0f, 0f), (0.02f, 1f), (0.2f, 0.5f), (0.4f, 0f));
            Mix(sound, skid, 0.3f, 0.35f);

            Punch(sound, 1.3f);
            return Finish(sound, 0.75f);
        }

        #endregion

        #region Fox

        // A small, high, nasal bark
        private static readonly VoiceLine FoxYipLine = new VoiceLine
        {
            Pitch = new[] { (0f, 700f), (0.035f, 1150f), (0.1f, 900f), (0.15f, 650f) },
            F1 = new[] { (0f, 700f), (0.15f, 650f) },
            F2 = new[] { (0f, 1600f), (0.15f, 1500f) },
            F3 = new[] { (0f, 2600f), (0.15f, 2500f) },
            Level = new[] { (0f, 0.45f), (0.008f, 1f), (0.09f, 0.7f), (0.15f, 0f) },
            Scale = 1.2f,
            Breath = 0.15f,
            VibratoDepth = 0f,
            Jitter = 0.012f,
            Shimmer = 0.12f,
            Brightness = 3000f,
            Drive = 1.8f
        };

        /// <summary>A fox sees the rider (or bolts): two quick yips.</summary>
        private static float[] FoxYip(ref Rng rng)
        {
            var sound = new float[Samples(0.36f)];
            Mix(sound, Voice(0.15f, ref rng, FoxYipLine), 0f, 1f);
            Mix(sound, Voice(0.15f, ref rng, FoxYipLine), 0.19f, 0.8f);
            return Finish(sound, 0.5f);
        }

        /// <summary>A fox curling up in the powder: a soft fwump and the crystals it scattered whispering down.</summary>
        private static float[] FoxHide(ref Rng rng)
        {
            var sound = new float[Samples(0.36f)];

            float[] fwump = NoiseBand(0.3f, ref rng, Pass.Low, 1200f, 400f, 0.8f);
            Shape(fwump, (0f, 0.4f), (0.008f, 1f), (0.1f, 0.5f), (0.3f, 0f));
            Mix(sound, fwump, 0f, 1f);

            float[] crystals = NoiseBand(0.34f, ref rng, Pass.High, 5000f, 6500f, 0.7f);
            Granulate(crystals, ref rng, 150f, 0.004f);
            Shape(crystals, (0f, 0.3f), (0.02f, 1f), (0.2f, 0.5f), (0.34f, 0f));
            Mix(sound, crystals, 0f, 0.3f);

            return Finish(sound, 0.4f);
        }

        #endregion

        #region Rabbit

        /// <summary>A rabbit has heard the board: its hind foot drums twice on packed snow.</summary>
        private static float[] RabbitThump(ref Rng rng)
        {
            var sound = new float[Samples(0.24f)];
            for (int i = 0; i < 2; i++)
            {
                float at = 0.11f * i;
                float gain = i == 0 ? 0.85f : 1f;

                float[] knock = Tone(0.1f, 150f, 78f, 0.02f, Pure);
                Perc(knock, 0.001f, 0.024f);
                Mix(sound, knock, at, gain);

                float[] pat = NoiseBand(0.05f, ref rng, Pass.Band, 1300f, 800f, 0.9f);
                Perc(pat, 0.001f, 0.012f);
                Mix(sound, pat, at, 0.35f * gain);
            }
            return Finish(sound, 0.5f);
        }

        /// <summary>Off it goes: five quick soft scuffs in the snow, each lighter and higher than the last, and a small swish.</summary>
        private static float[] RabbitDash(ref Rng rng)
        {
            var sound = new float[Samples(0.36f)];

            float[] swish = NoiseBand(0.34f, ref rng, Pass.Band, 2200f, 4200f, 0.8f);
            Shape(swish, (0f, 0.2f), (0.05f, 1f), (0.34f, 0f));
            Mix(sound, swish, 0f, 0.22f);

            float at = 0f;
            for (int i = 0; i < 5; i++)
            {
                float gain = 1f - 0.13f * i;
                float lift = 1f + 0.12f * i;
                float[] scuff = NoiseBand(0.06f, ref rng, Pass.Band, 1500f * lift, 950f * lift, 1.1f);
                Granulate(scuff, ref rng, 500f, 0.003f);
                Perc(scuff, 0.001f, 0.016f);
                Mix(sound, scuff, at, gain);

                float[] pad = Tone(0.05f, 210f * lift, 120f * lift, 0.012f, Pure);
                Perc(pad, 0.001f, 0.012f);
                Mix(sound, pad, at, 0.4f * gain);
                at += 0.07f - 0.005f * i;
            }
            return Finish(sound, 0.45f);
        }

        #endregion

        #region Moose

        // The grunt under the snort: the lowest voice of any animal but the bear, and short
        private static readonly Utterance MooseGruntVoice = new Utterance
        {
            Pitch = new[] { (0f, 105f), (0.06f, 118f), (0.24f, 82f) },
            Formant1 = new[] { (0f, 380f), (0.08f, 460f), (0.24f, 350f) },
            Formant2 = new[] { (0f, 900f), (0.08f, 1000f), (0.24f, 820f) },
            Formant3 = 2300f,
            Level = new[] { (0f, 0f), (0.004f, 0.4f), (0.03f, 1f), (0.14f, 0.7f), (0.24f, 0f) },
            GrowlHz = 24f,
            GrowlDepth = 0.35f,
            Breath = 0.6f,
            Chest = 0.5f,
            Drive = 1.8f
        };

        /// <summary>
        /// Keep off: a long blast through a big nose with a grunt under it, and then the forefoot, twice, where the
        /// body stamps it (CritterPose.StampSeconds).
        /// </summary>
        private static float[] MooseSnort(ref Rng rng)
        {
            var sound = new float[Samples(1.05f)];

            float[] blast = NoiseBand(0.36f, ref rng, Pass.Band, 640f, 330f, 1.2f);
            Tremolo(blast, 26f, 0.4f);
            Shape(blast, (0f, 0.5f), (0.01f, 1f), (0.1f, 0.65f), (0.36f, 0f));
            Mix(sound, blast, 0f, 1f);
            Mix(sound, Vocal(0.24f, ref rng, MooseGruntVoice), 0f, 0.6f);

            float first = CritterPose.StampSeconds * CritterPose.StampDown;
            HeavyHoof(sound, ref rng, first, 0.8f, 1f);
            HeavyHoof(sound, ref rng, first + CritterPose.StampSeconds, 0.95f, 0.96f);
            return Finish(sound, 0.7f);
        }

        /// <summary>One big animal running through snow: three strides of two beats, slower and heavier than a herd's drumming.</summary>
        private static float[] MooseHooves(ref Rng rng)
        {
            var sound = new float[Samples(1.05f)];
            float[] times = { 0f, 0.11f, 0.33f, 0.44f, 0.66f, 0.77f };
            float[] gains = { 1f, 0.8f, 0.95f, 0.75f, 0.75f, 0.55f };
            for (int i = 0; i < times.Length; i++)
            {
                HeavyHoof(sound, ref rng, times[i], gains[i], i % 2 == 0 ? 1f : 1.1f);
            }

            Punch(sound, 1.25f);
            return Finish(sound, 0.75f);
        }

        /// <summary>It has met the rider: a shoulder into a padded jacket, and the snow that flies.</summary>
        private static float[] MooseHit(ref Rng rng)
        {
            var sound = new float[Samples(0.6f)];

            float[] thump = Tone(0.26f, 135f, 48f, 0.04f, Pure);
            Perc(thump, 0.001f, 0.07f);
            Saturate(thump, 1.8f);
            Mix(sound, thump, 0f, 1f);

            float[] cloth = NoiseBand(0.14f, ref rng, Pass.Band, 520f, 300f, 0.8f);
            Perc(cloth, 0.001f, 0.035f);
            Mix(sound, cloth, 0f, 0.9f);

            float[] spray = NoiseBand(0.5f, ref rng, Pass.High, 2800f, 3600f, 0.7f);
            Granulate(spray, ref rng, 260f, 0.004f);
            Shape(spray, (0f, 0f), (0.03f, 1f), (0.2f, 0.45f), (0.5f, 0f));
            Mix(sound, spray, 0.05f, 0.35f);

            return Finish(sound, 0.8f);
        }

        // A hoof that sinks in: lower and longer than the elk's, with more snow about it
        private static void HeavyHoof(float[] sound, ref Rng rng, float at, float gain, float lift)
        {
            float[] thud = Tone(0.18f, 130f * lift, 48f * lift, 0.03f, Pure);
            Perc(thud, 0.001f, 0.045f);
            Mix(sound, thud, at, gain);

            float[] snow = NoiseBand(0.15f, ref rng, Pass.Band, 1050f * lift, 600f * lift, 0.9f);
            Granulate(snow, ref rng, 350f, 0.004f);
            Shape(snow, (0f, 0f), (0.003f, 1f), (0.05f, 0.5f), (0.15f, 0f));
            Mix(sound, snow, at, gain * 0.6f);
        }

        #endregion

        #region Dog

        // A round, friendly bark from the chest: up quickly, and down again
        private static readonly VoiceLine WoofLine = new VoiceLine
        {
            Pitch = new[] { (0f, 175f), (0.03f, 330f), (0.09f, 290f), (0.2f, 165f) },
            F1 = new[] { (0f, 380f), (0.05f, 720f), (0.2f, 420f) },
            F2 = new[] { (0f, 900f), (0.05f, 1350f), (0.2f, 850f) },
            F3 = new[] { (0f, 2300f), (0.2f, 2200f) },
            Level = new[] { (0f, 0.3f), (0.012f, 1f), (0.09f, 0.8f), (0.2f, 0f) },
            Scale = 1.05f,
            Breath = 0.22f,
            VibratoDepth = 0f,
            Jitter = 0.015f,
            Shimmer = 0.14f,
            Brightness = 2400f,
            Drive = 2f
        };

        /// <summary>"Woof!", and once more for good measure.</summary>
        private static float[] DogBark(ref Rng rng)
        {
            var sound = new float[Samples(0.68f)];
            Mix(sound, Voice(0.2f, ref rng, WoofLine), 0f, 1f);
            Mix(sound, Voice(0.2f, ref rng, WoofLine), 0.34f, 0.85f);
            AddEcho(sound, 0.11f, 0.2f, 1100f, 0.12f);
            return Finish(sound, 0.6f, 0.03f);
        }

        #endregion

        #region Owl

        // Round E4 and a little under it, soft at both ends: a hoot has no edge
        private static readonly (float time, float value)[] HootPitch = { (0f, 318f), (0.07f, 334f), (0.26f, 330f), (0.34f, 312f) };
        private static readonly (float time, float value)[] HootLevel = { (0f, 0f), (0.035f, 0.8f), (0.12f, 1f), (0.24f, 0.8f), (0.34f, 0f) };
        private static readonly (float time, float value)[] HuPitch = { (0f, 322f), (0.08f, 338f) };
        private static readonly (float time, float value)[] HuLevel = { (0f, 0f), (0.02f, 1f), (0.05f, 0.8f), (0.08f, 0f) };
        private static readonly (float time, float value)[] LongHootPitch = { (0f, 324f), (0.06f, 340f), (0.3f, 332f), (0.46f, 300f) };
        private static readonly (float time, float value)[] LongHootLevel = { (0f, 0f), (0.04f, 1f), (0.22f, 0.85f), (0.46f, 0f) };

        /// <summary>A brown owl: "hoo", a breath, and "hu-hoooo" that trembles as it falls. The trees give a little of it back.</summary>
        private static float[] OwlHoot(ref Rng rng)
        {
            var sound = new float[Samples(1.18f)];
            Mix(sound, Hoo(0.34f, ref rng, HootPitch, HootLevel, 0f), 0f, 0.85f);
            Mix(sound, Hoo(0.08f, ref rng, HuPitch, HuLevel, 0f), 0.5f, 0.55f);
            Mix(sound, Hoo(0.46f, ref rng, LongHootPitch, LongHootLevel, 0.35f), 0.62f, 1f);
            AddEcho(sound, 0.13f, 0.25f, 900f, 0.16f);
            return Finish(sound, 0.5f, 0.05f);
        }

        // One hollow note: a whistle with an octave's shade over it and the breath that makes it
        private static float[] Hoo(float seconds, ref Rng rng, (float time, float value)[] pitch, (float time, float value)[] level, float tremble)
        {
            float[] note = Whistle(seconds, ref rng, pitch, level);
            if (tremble > 0f) Tremolo(note, 9f, tremble);

            float[] breath = NoiseBand(seconds, ref rng, Pass.Band, 420f, 340f, 2.5f);
            Shape(breath, (0f, 0f), (0.3f * seconds, 1f), (seconds, 0f));
            Mix(note, breath, 0f, 0.07f);
            return note;
        }

        /// <summary>An owl leaving its bough, which nobody is meant to hear: two slow strokes of soft air.</summary>
        private static float[] OwlWings(ref Rng rng)
        {
            var sound = new float[Samples(0.75f)];
            for (int i = 0; i < 2; i++)
            {
                float[] air = NoiseBand(0.34f, ref rng, Pass.Band, 520f, 260f, 0.8f);
                Shape(air, (0f, 0f), (0.02f, 0.4f), (0.1f, 1f), (0.34f, 0f));
                Mix(sound, air, 0.38f * i, 1f - 0.35f * i);
            }
            return Finish(sound, 0.22f, 0.04f);
        }

        #endregion

        #region Animal layers

        /// <summary>One hoof on packed snow: a dull thump with a squeaky crunch on top.</summary>
        private static void Hoof(float[] sound, ref Rng rng, float at, float gain, float startHz, float endHz)
        {
            float[] thud = Tone(0.12f, startHz, endHz, 0.02f, Pure);
            Perc(thud, 0.001f, 0.03f);
            Mix(sound, thud, at, gain);

            float[] crunch = NoiseBand(0.09f, ref rng, Pass.Band, 1600f, 1100f, 1f);
            Granulate(crunch, ref rng, 400f, 0.003f);
            Shape(crunch, (0f, 0f), (0.003f, 1f), (0.03f, 0.5f), (0.09f, 0f));
            Mix(sound, crunch, at, gain * 0.55f);
        }

        /// <summary>
        /// A breathy whistle that follows a pitch curve and a level curve, (seconds, Hz) and
        /// (seconds, 0..1), with a little vibrato: a nearly pure tone plus breath noise tuned to it.
        /// </summary>
        private static float[] Whistle(float seconds, ref Rng rng, (float time, float value)[] pitch,
            (float time, float value)[] level)
        {
            var layer = new float[Samples(seconds)];
            var breath = new Svf(pitch[0].value, 6f, SampleRate);
            float phase = 0f;
            float hz = pitch[0].value;
            float gain = 0f;

            for (int i = 0; i < layer.Length; i++)
            {
                if (i % ControlInterval == 0)
                {
                    float time = (float)i / SampleRate;
                    hz = Dsp.Curve(pitch, time) * (1f + 0.012f * Dsp.Sine(6f * time));
                    gain = Dsp.Curve(level, time);
                    breath.Set(hz, 6f, SampleRate);
                }

                phase += hz / SampleRate;
                if (phase >= 1f) phase -= 1f;

                float tone = Dsp.Sine(phase) + 0.15f * Dsp.Sine(2f * phase) + 0.05f * Dsp.Sine(3f * phase);
                layer[i] = (tone + 2.5f * breath.BandPass(rng.NextBipolar())) * gain;
            }
            return layer;
        }

        #endregion
    }
}
