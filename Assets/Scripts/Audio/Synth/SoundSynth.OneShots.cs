namespace Shredsquatch.Audio.Synth
{
    // Recipes for the one-shot effects. Each starts with a layer that speaks at once (so the
    // sound is felt on the frame it is triggered) and is closed by Finish, which sets its peak.
    // Musical effects use notes of A minor / C major so they sit in key with every music track.
    public static partial class SoundSynth
    {
        #region Rider

        private static float[] Jump(ref Rng rng)
        {
            var sound = new float[Samples(0.3f)];

            // The tail of the board snapping off the snow
            float[] pop = Tone(0.1f, 230f, 95f, 0.02f, Pure);
            Perc(pop, 0.0015f, 0.028f);
            Mix(sound, pop, 0f, 0.9f);

            float[] snap = NoiseBand(0.035f, ref rng, Pass.Band, 1900f, 1900f, 1.1f);
            Perc(snap, 0.001f, 0.009f);
            Mix(sound, snap, 0f, 0.4f);

            // Air rushing past as the rider leaves the ground: pitch and level climb together
            float[] air = NoiseBand(0.29f, ref rng, Pass.Band, 450f, 2800f, 1.3f);
            Shape(air, (0f, 0f), (0.004f, 0.25f), (0.06f, 0.5f), (0.16f, 1f), (0.29f, 0f));
            Mix(sound, air, 0.008f, 0.9f);

            return Finish(sound, 0.7f);
        }

        /// <summary>A held jump is fully charged: a binding's soft click, high enough to be heard over the wind.</summary>
        private static float[] ChargeFull(ref Rng rng)
        {
            var sound = new float[Samples(0.07f)];

            float[] tick = Modes(0.07f, 1046.5f, 0.011f, Board);
            Fade(tick, 0.0006f, 0.02f);
            Mix(sound, tick, 0f, 1f);

            float[] click = NoiseBand(0.008f, ref rng, Pass.Band, 3400f, 3400f, 1f);
            Perc(click, 0.0004f, 0.002f);
            Mix(sound, click, 0f, 0.35f);

            return Finish(sound, 0.25f);
        }

        private static float[] LandSoft(ref Rng rng)
        {
            var sound = new float[Samples(0.36f)];

            float[] thump = Tone(0.12f, 190f, 85f, 0.025f, Pure);
            Perc(thump, 0.003f, 0.03f);
            Mix(sound, thump, 0f, 0.6f);

            // The "pmf" of snow compressing: this band, not the thump, is what small speakers play
            float[] body = NoiseBand(0.16f, ref rng, Pass.Band, 350f, 350f, 0.8f);
            Perc(body, 0.002f, 0.04f);
            Mix(sound, body, 0f, 1.1f);

            // Powder thrown up by the board, settling
            float[] powder = NoiseBand(0.34f, ref rng, Pass.Band, 4500f, 4500f, 0.7f);
            Shape(powder, (0f, 0f), (0.01f, 1f), (0.06f, 0.45f), (0.2f, 0.12f), (0.34f, 0f));
            Mix(sound, powder, 0.004f, 0.7f);

            return Finish(sound, 0.75f);
        }

        private static float[] LandHard(ref Rng rng)
        {
            var sound = new float[Samples(0.48f)];

            float[] thud = Tone(0.22f, 180f, 68f, 0.035f, Pure);
            Perc(thud, 0.002f, 0.05f);
            // Overdriving the thud adds the harmonics small speakers need to reproduce it
            Saturate(thud, 2f);
            Mix(sound, thud, 0f, 0.5f);

            float[] body = NoiseBand(0.2f, ref rng, Pass.Band, 300f, 300f, 0.7f);
            Perc(body, 0.002f, 0.045f);
            Mix(sound, body, 0f, 1f);

            float[] slap = Modes(0.12f, 220f, 0.022f, Board);
            Mix(sound, slap, 0.002f, 0.6f);

            float[] crunch = NoiseBand(0.4f, ref rng, Pass.Band, 1500f, 900f, 0.8f);
            Granulate(crunch, ref rng, 220f, 0.004f);
            Perc(crunch, 0.002f, 0.085f);
            Mix(sound, crunch, 0f, 2f);

            float[] spray = NoiseBand(0.42f, ref rng, Pass.Band, 5000f, 5000f, 0.7f);
            Shape(spray, (0f, 0f), (0.015f, 1f), (0.12f, 0.4f), (0.42f, 0f));
            Mix(sound, spray, 0.01f, 0.6f);

            Punch(sound, 1.5f);
            return Finish(sound, 0.9f);
        }

        private static float[] Crash(ref Rng rng)
        {
            var sound = new float[Samples(1.1f)];

            float[] thud = Tone(0.3f, 190f, 60f, 0.04f, Pure);
            Perc(thud, 0.002f, 0.065f);
            Saturate(thud, 2f);
            Mix(sound, thud, 0f, 0.55f);

            float[] slam = NoiseBand(0.2f, ref rng, Pass.Low, 2600f, 700f, 0.7f);
            Perc(slam, 0.001f, 0.045f);
            Mix(sound, slam, 0f, 1.6f);

            float[] clack = Modes(0.2f, 330f, 0.03f, Board);
            Mix(sound, clack, 0.004f, 0.6f);

            float[] crunch = NoiseBand(0.5f, ref rng, Pass.Band, 1800f, 1000f, 0.9f);
            Granulate(crunch, ref rng, 300f, 0.003f);
            Shape(crunch, (0f, 0f), (0.005f, 1f), (0.15f, 0.5f), (0.5f, 0f));
            Mix(sound, crunch, 0f, 1.8f);

            // The rider tumbling on: smaller, duller impacts at an irregular, slowing rhythm
            float[] times = { 0.21f, 0.4f, 0.57f, 0.76f };
            float[] gains = { 0.4f, 0.3f, 0.22f, 0.15f };
            for (int i = 0; i < times.Length; i++)
            {
                float[] bump = Tone(0.15f, 150f - 12f * i, 68f, 0.035f, Pure);
                Perc(bump, 0.003f, 0.045f);
                Saturate(bump, 1.6f);
                Mix(sound, bump, times[i], gains[i]);

                float[] scuff = NoiseBand(0.12f, ref rng, Pass.Low, 1200f, 1200f, 0.7f);
                Perc(scuff, 0.002f, 0.03f);
                Mix(sound, scuff, times[i], gains[i] * 2.4f);

                float[] rattle = Modes(0.1f, 270f + 90f * i, 0.02f, Board);
                Mix(sound, rattle, times[i] + 0.012f, gains[i] * 1.2f);
            }

            float[] debris = NoiseBand(1.05f, ref rng, Pass.Band, 3000f, 4500f, 0.7f);
            Granulate(debris, ref rng, 120f, 0.008f);
            Shape(debris, (0f, 0f), (0.02f, 0.7f), (0.3f, 0.5f), (0.7f, 0.2f), (1.05f, 0f));
            Mix(sound, debris, 0.02f, 0.7f);

            Punch(sound, 2f);
            return Finish(sound, 0.95f);
        }

        private static float[] Recover(ref Rng rng)
        {
            var sound = new float[Samples(0.42f)];

            // Two scuffs of the board being pushed back under the rider
            float[] scuff = NoiseBand(0.12f, ref rng, Pass.Band, 900f, 1500f, 1f);
            Shape(scuff, (0f, 0f), (0.004f, 0.8f), (0.04f, 1f), (0.12f, 0f));
            Mix(sound, scuff, 0f, 0.3f);

            float[] second = NoiseBand(0.14f, ref rng, Pass.Band, 1100f, 1900f, 1f);
            Shape(second, (0f, 0f), (0.01f, 0.8f), (0.05f, 1f), (0.14f, 0f));
            Mix(sound, second, 0.15f, 0.25f);

            // E4 rising a fourth onto A4, the key note: "you're fine, carry on"
            float[] lift = Tone(0.38f, 329.63f, 440f, 0.06f, Warm);
            Shape(lift, (0f, 0f), (0.015f, 0.7f), (0.18f, 1f), (0.38f, 0f));
            Mix(sound, lift, 0.03f, 0.5f);

            return Finish(sound, 0.5f);
        }

        private static float[] NearMiss(ref Rng rng)
        {
            var sound = new float[Samples(0.38f)];

            // Pitch falls through the loudest moment, like something passing the ear at speed
            float[] whoosh = NoiseBand(0.38f, ref rng, Pass.Band, 2800f, 650f, 2.2f);
            Shape(whoosh, (0f, 0f), (0.004f, 0.15f), (0.07f, 0.5f), (0.12f, 1f), (0.2f, 0.4f), (0.38f, 0f));
            Mix(sound, whoosh, 0f, 0.8f);

            float[] buffet = NoiseBand(0.38f, ref rng, Pass.Low, 500f, 250f, 0.7f);
            Shape(buffet, (0f, 0f), (0.05f, 0.3f), (0.13f, 1f), (0.24f, 0.3f), (0.38f, 0f));
            Mix(sound, buffet, 0f, 0.45f);

            return Finish(sound, 0.6f);
        }

        #endregion

        #region Tricks

        private static float[] GrabStart(ref Rng rng)
        {
            var sound = new float[Samples(0.11f)];

            float[] slap = NoiseBand(0.03f, ref rng, Pass.Band, 3000f, 3000f, 0.8f);
            Perc(slap, 0.0005f, 0.006f);
            Mix(sound, slap, 0f, 0.9f);

            float[] knock = Modes(0.1f, 440f, 0.016f, Board);
            Mix(sound, knock, 0f, 0.6f);

            return Finish(sound, 0.5f);
        }

        private static float[] TrickSmall()
        {
            var sound = new float[Samples(0.38f)];

            // G5 C6 E6: a rising C major arpeggio
            Note(sound, 0f, 0.09f, 79f, 0.8f, Blip, 0.05f);
            Note(sound, 0.07f, 0.09f, 84f, 0.9f, Blip, 0.05f);
            Note(sound, 0.14f, 0.24f, 88f, 1f, Blip, 0.05f);

            return Finish(sound, 0.6f);
        }

        private static float[] TrickBig(ref Rng rng)
        {
            var sound = new float[Samples(0.8f)];

            // C5 E5 G5 C6 E6, each doubled an octave down for weight and topped with a chime
            float[] notes = { 72f, 76f, 79f, 84f, 88f };
            for (int i = 0; i < notes.Length; i++)
            {
                float at = 0.075f * i;
                Note(sound, at, 0.3f, notes[i], 0.7f, Blip, 0.09f);
                Note(sound, at, 0.3f, notes[i] - 12f, 0.35f, Warm, 0.09f);
                Struck(sound, at, 0.3f, notes[i] + 12f, 0.22f, Chime, 0.08f);
            }

            // The arpeggio lands on a held C major chord
            Struck(sound, 0.3f, 0.5f, 84f, 0.4f, Chime, 0.16f);
            Struck(sound, 0.3f, 0.5f, 91f, 0.3f, Chime, 0.16f);

            // Sparkle: quiet high chimes scattered over the tail, all from the same chord
            float[] sparkle = { 96f, 100f, 103f, 108f };
            for (int i = 0; i < 7; i++)
            {
                float at = 0.32f + 0.05f * i + rng.Range(0f, 0.02f);
                float note = sparkle[(int)(rng.NextFloat() * sparkle.Length)];
                Struck(sound, at, 0.12f, note, rng.Range(0.07f, 0.14f), Chime, 0.03f);
            }

            AddEcho(sound, 0.11f, 0.35f, 5000f, 0.25f);
            return Finish(sound, 0.7f);
        }

        private static float[] ComboUp(ref Rng rng)
        {
            var sound = new float[Samples(0.2f)];

            // E5: stays clear of harshness even when the game pitches it up an octave
            Struck(sound, 0f, 0.2f, 76f, 1f, Pluck, 0.05f);

            float[] pick = NoiseBand(0.006f, ref rng, Pass.High, 2500f, 2500f, 0.7f);
            Perc(pick, 0.0004f, 0.0015f);
            Mix(sound, pick, 0f, 0.12f);

            return Finish(sound, 0.55f);
        }

        private static float[] GrindStart(ref Rng rng)
        {
            var sound = new float[Samples(0.26f)];

            float[] strike = NoiseBand(0.02f, ref rng, Pass.High, 1500f, 1500f, 0.7f);
            Perc(strike, 0.0005f, 0.004f);
            Mix(sound, strike, 0f, 0.5f);

            float[] thunk = Tone(0.08f, 180f, 115f, 0.02f, Pure);
            Perc(thunk, 0.001f, 0.02f);
            Mix(sound, thunk, 0f, 0.45f);

            // The ring of the steel is what makes this a clank rather than a knock, so it leads
            float[] clang = Modes(0.25f, 812f, 0.06f, Metal);
            Mix(sound, clang, 0.001f, 1.5f);

            return Finish(sound, 0.7f);
        }

        private static float[] GrindEnd(ref Rng rng)
        {
            var sound = new float[Samples(0.3f)];

            // The last of the scrape whipping upward as the board leaves the rail
            float[] scrape = NoiseBand(0.12f, ref rng, Pass.Band, 2400f, 5200f, 1.4f);
            Shape(scrape, (0f, 0f), (0.003f, 1f), (0.05f, 0.55f), (0.12f, 0f));
            Mix(sound, scrape, 0f, 0.6f);

            float[] ring = Modes(0.28f, 1934f, 0.08f, Metal);
            Mix(sound, ring, 0.02f, 0.35f);

            return Finish(sound, 0.55f);
        }

        private static float[] GrindFail(ref Rng rng)
        {
            var sound = new float[Samples(0.42f)];

            float[] clunk = Tone(0.1f, 220f, 120f, 0.02f, Pure);
            Perc(clunk, 0.0015f, 0.035f);
            Mix(sound, clunk, 0f, 0.9f);

            float[] knock = Modes(0.1f, 392f, 0.025f, Board);
            Mix(sound, knock, 0f, 0.4f);

            float[] thud = NoiseBand(0.08f, ref rng, Pass.Low, 700f, 700f, 0.7f);
            Perc(thud, 0.001f, 0.02f);
            Mix(sound, thud, 0f, 0.5f);

            // G5 sliding down to E4. Falling pitch reads as failure; hollow harmonics keep it
            // from sounding like a reward
            float[] droop = Slide(0.3f, 783.99f, 329.63f, Hollow);
            Shape(droop, (0f, 0f), (0.004f, 1f), (0.2f, 0.7f), (0.3f, 0f));
            Mix(sound, droop, 0.1f, 0.5f);

            return Finish(sound, 0.65f);
        }

        #endregion

        #region Pickups

        private static float[] Coin()
        {
            var sound = new float[Samples(0.17f)];

            // B5 then E6, the classic rising fourth; near-sine so hundreds of pickups stay pleasant
            Note(sound, 0f, 0.055f, 83f, 0.8f, Soft, 0.03f);
            Note(sound, 0.05f, 0.12f, 88f, 1f, Soft, 0.028f);

            return Finish(sound, 0.45f);
        }

        private static float[] GoldenBoardOn()
        {
            var sound = new float[Samples(0.85f)];

            // A harp-like run up the A minor pentatonic scale
            float[] run = { 69f, 72f, 74f, 76f, 79f, 81f, 84f, 88f };
            for (int i = 0; i < run.Length; i++)
            {
                Struck(sound, 0.055f * i, 0.42f, run[i], 0.35f + 0.035f * i, Chime, 0.12f);
            }

            // A C major chord swelling underneath gives the warmth
            float[] chord = { 60f, 64f, 67f };
            for (int i = 0; i < chord.Length; i++)
            {
                float hz = Dsp.MidiToHz(chord[i]);
                float[] pad = Tone(0.8f, hz, hz, 1f, Warm);
                Shape(pad, (0f, 0f), (0.01f, 0.2f), (0.4f, 1f), (0.8f, 0f));
                Mix(sound, pad, 0f, 0.2f);
            }

            float[] shimmer = Tone(0.6f, 2093f, 2093f, 1f, Pure);
            Tremolo(shimmer, 14f, 0.8f);
            Shape(shimmer, (0f, 0f), (0.3f, 0.5f), (0.45f, 1f), (0.6f, 0f));
            Mix(sound, shimmer, 0.2f, 0.1f);

            AddReverb(sound, 0.8f, 6000f, 0.35f);
            return Finish(sound, 0.65f, 0.08f);
        }

        private static float[] NitroOn(ref Rng rng)
        {
            var sound = new float[Samples(0.8f)];

            float[] ignite = NoiseBand(0.08f, ref rng, Pass.Low, 3500f, 900f, 0.7f);
            Perc(ignite, 0.001f, 0.02f);
            Mix(sound, ignite, 0f, 0.8f);

            float[] kick = Tone(0.15f, 140f, 55f, 0.03f, Pure);
            Perc(kick, 0.002f, 0.045f);
            Mix(sound, kick, 0f, 0.8f);

            // The jet: a resonant band opening upward, fluttering like a flame
            float[] jet = NoiseBand(0.78f, ref rng, Pass.Band, 350f, 2600f, 1.6f);
            Tremolo(jet, 43f, 0.35f);
            Shape(jet, (0f, 0f), (0.01f, 0.3f), (0.18f, 1f), (0.4f, 0.7f), (0.78f, 0f));
            Mix(sound, jet, 0f, 0.75f);

            float[] roar = NoiseBand(0.78f, ref rng, Pass.Low, 300f, 600f, 0.7f);
            Shape(roar, (0f, 0f), (0.02f, 0.4f), (0.2f, 1f), (0.45f, 0.6f), (0.78f, 0f));
            Mix(sound, roar, 0f, 0.4f);

            float[] rev = SawTone(0.6f, 70f, 210f);
            LowPass(rev, 900f);
            Shape(rev, (0f, 0f), (0.02f, 0.5f), (0.25f, 1f), (0.6f, 0f));
            Mix(sound, rev, 0f, 0.3f);

            Punch(sound, 1.5f);
            return Finish(sound, 0.75f);
        }

        private static float[] RepellentOn(ref Rng rng)
        {
            var sound = new float[Samples(0.65f)];

            float[] puff = NoiseBand(0.04f, ref rng, Pass.Band, 1200f, 1200f, 0.8f);
            Perc(puff, 0.001f, 0.01f);
            Mix(sound, puff, 0f, 0.6f);

            float[] hiss = NoiseBand(0.5f, ref rng, Pass.Band, 5000f, 6000f, 0.9f);
            Shape(hiss, (0f, 0f), (0.004f, 1f), (0.03f, 0.75f), (0.3f, 0.6f), (0.5f, 0f));
            Mix(sound, hiss, 0f, 1f);

            // A slide-whistle fall of two octaves, E6 to E4: the comic "it wilts" under the hiss
            float[] wilt = Slide(0.5f, 1318.51f, 329.63f, Soft);
            Shape(wilt, (0f, 0f), (0.01f, 0.8f), (0.3f, 1f), (0.5f, 0f));
            Mix(sound, wilt, 0.08f, 0.25f);

            return Finish(sound, 0.6f);
        }

        private static float[] PowerupExpire()
        {
            var sound = new float[Samples(0.28f)];

            // A5 dropping a fourth to E5: the mirror image of the pickup sounds
            Note(sound, 0f, 0.11f, 81f, 1f, Blip, 0.045f);
            Note(sound, 0.1f, 0.18f, 76f, 0.9f, Blip, 0.04f);

            return Finish(sound, 0.45f);
        }

        #endregion

        #region Sasquatch footfall and heartbeat

        private static float[] SasquatchFootstep(ref Rng rng)
        {
            var sound = new float[Samples(0.34f)];

            float[] thud = Tone(0.22f, 150f, 58f, 0.03f, Pure);
            Perc(thud, 0.003f, 0.055f);
            Saturate(thud, 2f);
            Mix(sound, thud, 0f, 0.55f);

            float[] weight = NoiseBand(0.18f, ref rng, Pass.Band, 260f, 260f, 0.7f);
            Perc(weight, 0.002f, 0.045f);
            Mix(sound, weight, 0f, 1.3f);

            float[] crunch = NoiseBand(0.3f, ref rng, Pass.Band, 1300f, 800f, 0.8f);
            Granulate(crunch, ref rng, 180f, 0.005f);
            Shape(crunch, (0f, 0f), (0.008f, 1f), (0.08f, 0.5f), (0.3f, 0f));
            Mix(sound, crunch, 0f, 1.8f);

            Punch(sound, 1.5f);
            return Finish(sound, 0.85f);
        }

        private static float[] Heartbeat(ref Rng rng)
        {
            var sound = new float[Samples(0.46f)];

            // "Lub": the lower, longer first beat; a quieter upper layer keeps it audible on small speakers
            float[] lub = Tone(0.2f, 130f, 65f, 0.03f, Pure);
            Perc(lub, 0.004f, 0.045f);
            Mix(sound, lub, 0f, 1f);

            float[] lubKnock = Tone(0.1f, 220f, 160f, 0.02f, Pure);
            Perc(lubKnock, 0.003f, 0.025f);
            Mix(sound, lubKnock, 0f, 0.8f);

            // "Dub": tighter and a little higher
            float[] dub = Tone(0.18f, 150f, 78f, 0.025f, Pure);
            Perc(dub, 0.004f, 0.035f);
            Mix(sound, dub, 0.2f, 0.75f);

            float[] dubKnock = Tone(0.1f, 250f, 180f, 0.02f, Pure);
            Perc(dubKnock, 0.003f, 0.02f);
            Mix(sound, dubKnock, 0.2f, 0.65f);

            // A muffled knock on each beat, as heard through the chest wall
            float[] valves = NoiseBand(0.46f, ref rng, Pass.Band, 420f, 420f, 1f);
            Shape(valves, (0f, 0f), (0.004f, 1f), (0.05f, 0f), (0.2f, 0f), (0.204f, 0.8f), (0.245f, 0f));
            Mix(sound, valves, 0f, 2.2f);

            Punch(sound, 1.5f);
            return Finish(sound, 0.7f);
        }

        #endregion

        #region UI and flow

        private static float[] UiMove(ref Rng rng)
        {
            var sound = new float[Samples(0.045f)];

            float[] tick = Tone(0.045f, 1396.91f, 1396.91f, 1f, Soft);
            Perc(tick, 0.0008f, 0.008f);
            Mix(sound, tick, 0f, 1f);

            float[] click = NoiseBand(0.006f, ref rng, Pass.High, 3000f, 3000f, 0.7f);
            Perc(click, 0.0003f, 0.0015f);
            Mix(sound, click, 0f, 0.25f);

            return Finish(sound, 0.3f);
        }

        private static float[] UiSelect()
        {
            var sound = new float[Samples(0.16f)];

            // E5 up to A5
            Note(sound, 0f, 0.07f, 76f, 0.85f, Soft, 0.03f);
            Note(sound, 0.06f, 0.1f, 81f, 1f, Soft, 0.022f);

            return Finish(sound, 0.45f);
        }

        private static float[] UiBack()
        {
            var sound = new float[Samples(0.14f)];

            // A4 sagging toward G4: lower and falling, the opposite gesture to select
            float[] note = Tone(0.14f, 440f, 392f, 0.05f, Soft);
            Perc(note, 0.002f, 0.028f);
            Mix(sound, note, 0f, 1f);

            return Finish(sound, 0.4f);
        }

        private static float[] UiPause()
        {
            var sound = new float[Samples(0.2f)];

            // G4 swooping up a fifth to D5: no third in it, so it reads as neither good news nor bad
            float[] bloop = Tone(0.2f, 392f, 587.33f, 0.03f, Soft);
            Perc(bloop, 0.004f, 0.04f);
            Mix(sound, bloop, 0f, 1f);

            return Finish(sound, 0.4f);
        }

        private static float[] RunStart(ref Rng rng)
        {
            var sound = new float[Samples(0.88f)];

            // The board's edge biting as the rider tips in; also what makes the sound start at once
            float[] bite = NoiseBand(0.09f, ref rng, Pass.Band, 1400f, 700f, 0.9f);
            Perc(bite, 0.002f, 0.03f);
            Mix(sound, bite, 0f, 0.35f);

            float[] whoosh = NoiseBand(0.52f, ref rng, Pass.Band, 300f, 4200f, 1.5f);
            Shape(whoosh, (0f, 0f), (0.004f, 0.2f), (0.3f, 0.5f), (0.48f, 1f), (0.52f, 0.2f));
            Mix(sound, whoosh, 0f, 0.9f);

            // A3 gliding up two octaves into the hit
            float[] riser = Slide(0.5f, 220f, 880f, Warm);
            Shape(riser, (0f, 0f), (0.01f, 0.15f), (0.45f, 0.8f), (0.5f, 0f));
            Mix(sound, riser, 0f, 0.35f);

            // The hit: open fifths on A, neither major nor minor, over a kick
            const float Hit = 0.5f;
            Struck(sound, Hit, 0.38f, 81f, 0.8f, Chime, 0.12f);
            Struck(sound, Hit, 0.38f, 88f, 0.65f, Chime, 0.12f);
            Struck(sound, Hit, 0.38f, 93f, 0.5f, Chime, 0.1f);

            float[] kick = Tone(0.2f, 165f, 55f, 0.03f, Pure);
            Perc(kick, 0.002f, 0.05f);
            Mix(sound, kick, Hit, 0.6f);

            float[] splash = NoiseBand(0.15f, ref rng, Pass.Band, 6000f, 6000f, 0.8f);
            Perc(splash, 0.001f, 0.04f);
            Mix(sound, splash, Hit, 0.5f);

            Punch(sound, 1.4f);
            AddReverb(sound, 0.7f, 6000f, 0.28f);
            return Finish(sound, 0.7f, 0.06f);
        }

        private static float[] GameOver(ref Rng rng)
        {
            var sound = new float[Samples(1.5f)];

            // E5 D5 C5 A4: down the A minor scale onto the key note, doubled an octave below
            float[] notes = { 76f, 74f, 72f, 69f };
            for (int i = 0; i < notes.Length; i++)
            {
                float length = i == notes.Length - 1 ? 0.62f : 0.24f;
                Brass(sound, 0.2f * i, length, notes[i], 0.8f, 3f);
                Brass(sound, 0.2f * i, length, notes[i] - 12f, 0.6f, 3f);
            }

            // The final note lands with a thud
            const float Landing = 0.6f;
            float[] thud = Tone(0.3f, 120f, 55f, 0.05f, Pure);
            Perc(thud, 0.003f, 0.08f);
            Saturate(thud, 1.6f);
            Mix(sound, thud, Landing, 0.7f);

            float[] weight = NoiseBand(0.2f, ref rng, Pass.Low, 500f, 200f, 0.7f);
            Perc(weight, 0.002f, 0.05f);
            Mix(sound, weight, Landing, 0.5f);

            AddReverb(sound, 1f, 3500f, 0.4f);
            return Finish(sound, 0.75f, 0.2f);
        }

        private static float[] NewBest()
        {
            var sound = new float[Samples(1.15f)];

            // G4 C5 E5 then a held G5 over a full C major chord
            Brass(sound, 0f, 0.13f, 67f, 0.6f, 5f);
            Brass(sound, 0.12f, 0.13f, 72f, 0.65f, 5f);
            Brass(sound, 0.24f, 0.13f, 76f, 0.7f, 5f);

            const float Arrival = 0.36f;
            Brass(sound, Arrival, 0.6f, 79f, 0.7f, 5f);
            Brass(sound, Arrival, 0.6f, 76f, 0.4f, 4f);
            Brass(sound, Arrival, 0.6f, 72f, 0.4f, 4f);
            Brass(sound, Arrival, 0.6f, 60f, 0.4f, 4f);
            Brass(sound, Arrival, 0.6f, 48f, 0.35f, 4f);

            AddReverb(sound, 0.9f, 5000f, 0.3f);
            return Finish(sound, 0.7f, 0.15f);
        }

        private static float[] Achievement()
        {
            var sound = new float[Samples(0.85f)];

            // G5 D6 G6: stacked fifth and fourth, open and bell-like
            Struck(sound, 0f, 0.5f, 79f, 0.8f, Chime, 0.12f);
            Struck(sound, 0.13f, 0.55f, 86f, 0.9f, Chime, 0.13f);
            Struck(sound, 0.26f, 0.58f, 91f, 1f, Chime, 0.14f);

            AddReverb(sound, 0.9f, 7000f, 0.35f);
            return Finish(sound, 0.6f, 0.1f);
        }

        #endregion

        #region Mode hazards

        private static float[] BoulderWarning()
        {
            var sound = new float[Samples(0.4f)];

            // A3 against D#4, a tritone: deliberately the one sound that is not in key
            for (int pulse = 0; pulse < 2; pulse++)
            {
                float at = 0.21f * pulse;

                float[] alarm = PulseTone(0.17f, 220f, 0.35f);
                Mix(alarm, PulseTone(0.17f, 311.13f, 0.35f), 0f, 0.7f);
                Mix(alarm, Tone(0.17f, 110f, 110f, 1f, Pure), 0f, 0.5f);

                Filter(alarm, Pass.Low, 1800f, 1800f, 0.8f);
                Shape(alarm, (0f, 0f), (0.004f, 1f), (0.14f, 1f), (0.17f, 0f));
                Mix(sound, alarm, at, 1f);
            }

            return Finish(sound, 0.7f);
        }

        // Snow, not stone: a thump, then a roar with no edges to it, the hiss of powder over that, and lumps that go on
        // falling after it has passed
        private static float[] AvalancheRush(ref Rng rng)
        {
            var sound = new float[Samples(3f)];

            float[] thump = Tone(0.7f, 78f, 34f, 0.12f, Pure);
            Perc(thump, 0.006f, 0.2f);
            Mix(sound, thump, 0f, 0.8f);

            float[] roar = NoiseBand(3f, ref rng, Pass.Low, 260f, 110f, 0.7f);
            Shape(roar, (0f, 0f), (0.25f, 0.8f), (0.7f, 1f), (1.5f, 0.6f), (3f, 0f));
            Mix(sound, roar, 0f, 1.5f);

            float[] body = NoiseBand(2.6f, ref rng, Pass.Band, 420f, 240f, 0.6f);
            Shape(body, (0f, 0f), (0.35f, 0.9f), (0.8f, 1f), (1.6f, 0.4f), (2.6f, 0f));
            Mix(sound, body, 0.05f, 0.9f);

            float[] powder = NoiseBand(2.7f, ref rng, Pass.Band, 2600f, 1300f, 0.5f);
            Shape(powder, (0f, 0f), (0.4f, 0.8f), (0.9f, 1f), (1.5f, 0.35f), (2.7f, 0f));
            Mix(sound, powder, 0.1f, 0.28f);

            for (int i = 0; i < 12; i++)
            {
                float at = 0.5f + 2.1f * (i + rng.NextFloat()) / 12f;
                float[] lump = Tone(0.16f, rng.Range(90f, 150f), 50f, 0.03f, Pure);
                Perc(lump, 0.004f, 0.04f);
                Mix(sound, lump, at, rng.Range(0.12f, 0.3f) * (1.15f - at / 3f));
            }
            return Finish(sound, 0.9f, 0.3f);
        }

        private static float[] BoulderImpact(ref Rng rng)
        {
            var sound = new float[Samples(1.05f)];

            float[] thud = Tone(0.4f, 150f, 48f, 0.05f, Pure);
            Perc(thud, 0.002f, 0.09f);
            Saturate(thud, 2.2f);
            Mix(sound, thud, 0f, 0.6f);

            float[] crack = NoiseBand(0.15f, ref rng, Pass.Low, 3500f, 500f, 0.7f);
            Perc(crack, 0.0008f, 0.03f);
            Mix(sound, crack, 0f, 1.6f);

            float[] stone = Modes(0.2f, 196f, 0.05f, Rock);
            Mix(sound, stone, 0.001f, 1.2f);

            float[] split = Modes(0.15f, 330f, 0.035f, Rock);
            Mix(sound, split, 0.012f, 0.9f);

            // Fragments knocking against each other as they scatter, thinning out over the tail
            for (int i = 0; i < 14; i++)
            {
                float at = 0.08f + 0.77f * (i + rng.NextFloat()) / 14f;
                float fade = 1f - at / 0.95f;
                float[] chip = Modes(0.06f, rng.Range(500f, 2400f), rng.Range(0.008f, 0.015f), Rock);
                Mix(sound, chip, at, rng.Range(0.4f, 0.8f) * fade);
            }

            float[] rumble = NoiseBand(1f, ref rng, Pass.Low, 320f, 160f, 0.7f);
            Shape(rumble, (0f, 0f), (0.01f, 1f), (0.3f, 0.6f), (1f, 0f));
            Mix(sound, rumble, 0f, 0.8f);

            float[] gravel = NoiseBand(0.9f, ref rng, Pass.Band, 2500f, 1500f, 0.8f);
            Granulate(gravel, ref rng, 150f, 0.006f);
            Shape(gravel, (0f, 0f), (0.02f, 1f), (0.25f, 0.5f), (0.9f, 0f));
            Mix(sound, gravel, 0.02f, 0.9f);

            Punch(sound, 2f);
            return Finish(sound, 0.95f);
        }

        private static float[] GustWarning(ref Rng rng)
        {
            var sound = new float[Samples(0.8f)];

            float[] gust = NoiseBand(0.8f, ref rng, Pass.Band, 380f, 1900f, 1.1f);
            Shape(gust, (0f, 0f), (0.004f, 0.12f), (0.3f, 0.4f), (0.6f, 1f), (0.8f, 0f));
            Mix(sound, gust, 0f, 0.7f);

            float[] air = NoiseBand(0.8f, ref rng, Pass.Band, 3500f, 5500f, 0.7f);
            Shape(air, (0f, 0f), (0.004f, 0.08f), (0.35f, 0.3f), (0.62f, 1f), (0.8f, 0f));
            Mix(sound, air, 0f, 0.3f);

            // A narrow band riding up through the noise gives the gust its rising howl
            float[] howl = NoiseBand(0.8f, ref rng, Pass.Band, 300f, 720f, 8f);
            Shape(howl, (0f, 0f), (0.02f, 0.2f), (0.55f, 1f), (0.8f, 0f));
            Mix(sound, howl, 0f, 0.3f);

            return Finish(sound, 0.6f);
        }

        #endregion
    }
}
