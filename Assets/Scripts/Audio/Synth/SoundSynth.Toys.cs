namespace Shredsquatch.Audio.Synth
{
    // Recipes for the toy box: throwing and shooting, the targets that react, the other riders
    // carving past and the glacier's crevasses. Like every one-shot, each speaks on its first
    // sample and is closed by Finish. Frequent sounds sit low in the mix (throw, pop, pellet and
    // score .35-.5); impacts .6-.8; the squash at the bottom of a crevasse .95.
    public static partial class SoundSynth
    {
        // Thin moulded plastic: bright, inharmonic and very short
        private static readonly ModeSet Plastic = new ModeSet(
            new[] { 1f, 1.47f, 2.09f, 2.56f, 3.39f },
            new[] { 1f, 0.7f, 0.5f, 0.35f, 0.2f },
            new[] { 1f, 0.7f, 0.5f, 0.4f, 0.3f });

        #region Throwing and shooting

        private static float[] SnowballThrow(ref Rng rng)
        {
            var sound = new float[Samples(0.22f)];

            // The arm coming over: air rising then falling away with the ball
            float[] swing = NoiseBand(0.2f, ref rng, Pass.Band, 700f, 2600f, 1.6f);
            Shape(swing, (0f, 0f), (0.004f, 0.2f), (0.08f, 1f), (0.2f, 0f));
            Mix(sound, swing, 0f, 0.8f);

            float[] release = NoiseBand(0.06f, ref rng, Pass.Band, 3000f, 1500f, 2f);
            Perc(release, 0.002f, 0.015f);
            Mix(sound, release, 0.07f, 0.3f);

            return Finish(sound, 0.45f);
        }

        /// <summary>The toy soldier's shot: the cork-like "pok" of a pop gun in a plastic body.</summary>
        private static float[] ToyGunPop(ref Rng rng)
        {
            var sound = new float[Samples(0.14f)];

            float[] click = NoiseBand(0.01f, ref rng, Pass.High, 2500f, 2500f, 0.7f);
            Perc(click, 0.0002f, 0.0015f);
            Mix(sound, click, 0f, 0.6f);

            float[] pop = Tone(0.06f, 1100f, 280f, 0.008f, Pure);
            Perc(pop, 0.0005f, 0.018f);
            Mix(sound, pop, 0f, 1f);

            float[] air = NoiseBand(0.05f, ref rng, Pass.Band, 1800f, 1800f, 1.2f);
            Perc(air, 0.0005f, 0.01f);
            Mix(sound, air, 0f, 0.5f);

            float[] body = Modes(0.06f, 1400f, 0.012f, Plastic);
            Mix(sound, body, 0.001f, 0.3f);

            return Finish(sound, 0.5f);
        }

        /// <summary>A snowball bursting: a soft packed crump and a puff of powder.</summary>
        private static float[] SnowballHit(ref Rng rng)
        {
            var sound = new float[Samples(0.3f)];

            float[] thump = Tone(0.1f, 170f, 80f, 0.02f, Pure);
            Perc(thump, 0.002f, 0.025f);
            Mix(sound, thump, 0f, 0.5f);

            float[] pack = NoiseBand(0.14f, ref rng, Pass.Band, 420f, 420f, 0.8f);
            Perc(pack, 0.001f, 0.03f);
            Mix(sound, pack, 0f, 1f);

            float[] crunch = NoiseBand(0.25f, ref rng, Pass.Band, 1700f, 1000f, 0.8f);
            Granulate(crunch, ref rng, 260f, 0.004f);
            Perc(crunch, 0.002f, 0.05f);
            Mix(sound, crunch, 0f, 1.4f);

            float[] powder = NoiseBand(0.3f, ref rng, Pass.Band, 5000f, 5000f, 0.7f);
            Shape(powder, (0f, 0f), (0.01f, 1f), (0.08f, 0.4f), (0.3f, 0f));
            Mix(sound, powder, 0.003f, 0.5f);

            return Finish(sound, 0.6f);
        }

        /// <summary>A plastic pellet ticking off something.</summary>
        private static float[] PelletHit(ref Rng rng)
        {
            var sound = new float[Samples(0.09f)];

            float[] tick = Modes(0.08f, 2200f, 0.008f, Plastic);
            Mix(sound, tick, 0f, 1f);

            float[] click = NoiseBand(0.01f, ref rng, Pass.High, 3000f, 3000f, 0.7f);
            Perc(click, 0.0002f, 0.0012f);
            Mix(sound, click, 0f, 0.5f);

            return Finish(sound, 0.45f);
        }

        /// <summary>
        /// Points popping up over a target. G5 up to C6: a different rising fourth from the
        /// coin's, which PitchLadder.Target climbs along a streak of hits.
        /// </summary>
        private static float[] ScorePop()
        {
            var sound = new float[Samples(0.17f)];
            Note(sound, 0f, 0.055f, 79f, 0.8f, Blip, 0.03f);
            Note(sound, 0.045f, 0.12f, 84f, 1f, Blip, 0.035f);
            return Finish(sound, 0.5f);
        }

        /// <summary>The crosshair coming up: a light two-part plastic click, a toy scope snapping into place.</summary>
        private static float[] AimIn(ref Rng rng)
        {
            var sound = new float[Samples(0.09f)];

            float[] tick = NoiseBand(0.01f, ref rng, Pass.High, 3500f, 3500f, 0.7f);
            Perc(tick, 0.0002f, 0.0012f);
            Mix(sound, tick, 0f, 0.6f);
            Mix(sound, Modes(0.04f, 2600f, 0.004f, Plastic), 0f, 0.5f);

            float[] clack = NoiseBand(0.012f, ref rng, Pass.Band, 1800f, 1800f, 1f);
            Perc(clack, 0.0003f, 0.002f);
            Mix(sound, clack, 0.032f, 0.5f);
            Mix(sound, Modes(0.05f, 1500f, 0.006f, Plastic), 0.032f, 0.6f);

            return Finish(sound, 0.35f);
        }

        /// <summary>The camera changing view: a short, soft swoosh of air.</summary>
        private static float[] ViewSwitch(ref Rng rng)
        {
            var sound = new float[Samples(0.26f)];

            float[] air = NoiseBand(0.25f, ref rng, Pass.Band, 700f, 2600f, 1.3f);
            Shape(air, (0f, 0.15f), (0.1f, 1f), (0.25f, 0f));
            Mix(sound, air, 0f, 1f);

            float[] whisk = NoiseBand(0.25f, ref rng, Pass.High, 4000f, 4000f, 0.7f);
            Shape(whisk, (0f, 0.1f), (0.11f, 0.6f), (0.25f, 0f));
            Mix(sound, whisk, 0f, 0.25f);

            return Finish(sound, 0.35f);
        }

        #endregion

        #region Targets

        private static float[] BalloonPop(ref Rng rng)
        {
            var sound = new float[Samples(0.3f)];

            float[] crack = NoiseBand(0.06f, ref rng, Pass.High, 900f, 900f, 0.7f);
            Perc(crack, 0.0002f, 0.006f);
            Mix(sound, crack, 0f, 1f);

            float[] body = NoiseBand(0.08f, ref rng, Pass.Band, 2400f, 2400f, 0.8f);
            Perc(body, 0.0005f, 0.012f);
            Mix(sound, body, 0f, 0.6f);

            // The puff of air leaving
            float[] boof = Tone(0.06f, 200f, 90f, 0.01f, Pure);
            Perc(boof, 0.001f, 0.02f);
            Mix(sound, boof, 0f, 0.35f);

            // Shreds of rubber flapping
            float[] flap = NoiseBand(0.12f, ref rng, Pass.Band, 1200f, 700f, 2f);
            Tremolo(flap, 45f, 0.6f);
            Shape(flap, (0f, 0f), (0.005f, 0.5f), (0.04f, 1f), (0.12f, 0f));
            Mix(sound, flap, 0.004f, 0.25f);

            AddEcho(sound, 0.07f, 0.25f, 4000f, 0.2f);
            return Finish(sound, 0.8f, 0.03f);
        }

        /// <summary>A snowman going over: the hit, the body tipping with a toy slide whistle, the landing and its head bouncing.</summary>
        private static float[] SnowmanTopple(ref Rng rng)
        {
            var sound = new float[Samples(1.1f)];

            float[] thump = Tone(0.15f, 150f, 60f, 0.03f, Pure);
            Perc(thump, 0.002f, 0.05f);
            Saturate(thump, 1.8f);
            Mix(sound, thump, 0f, 0.6f);

            float[] pack = NoiseBand(0.2f, ref rng, Pass.Band, 300f, 300f, 0.7f);
            Perc(pack, 0.002f, 0.05f);
            Mix(sound, pack, 0f, 1.2f);

            // Snow breaking up as the body tips
            float[] slide = NoiseBand(0.5f, ref rng, Pass.Band, 900f, 500f, 0.9f);
            Granulate(slide, ref rng, 160f, 0.006f);
            Shape(slide, (0f, 0f), (0.1f, 0.6f), (0.35f, 1f), (0.5f, 0f));
            Mix(sound, slide, 0.05f, 1f);

            // Toy slide whistle as it falls: A5 down to E4
            float[] whistle = Slide(0.4f, 880f, 329.63f, Soft);
            Shape(whistle, (0f, 0f), (0.02f, 0.8f), (0.3f, 1f), (0.4f, 0f));
            Mix(sound, whistle, 0.08f, 0.3f);

            // It lands, then the head bounces once
            float[] times = { 0.55f, 0.7f };
            float[] gains = { 1f, 0.45f };
            for (int i = 0; i < times.Length; i++)
            {
                float[] flump = Tone(0.2f, 130f, 55f, 0.04f, Pure);
                Perc(flump, 0.003f, 0.05f);
                Mix(sound, flump, times[i], 0.7f * gains[i]);

                float[] whump = NoiseBand(0.2f, ref rng, Pass.Low, 800f, 300f, 0.7f);
                Perc(whump, 0.002f, 0.04f);
                Mix(sound, whump, times[i], gains[i]);

                float[] crunch = NoiseBand(0.3f, ref rng, Pass.Band, 1500f, 900f, 0.8f);
                Granulate(crunch, ref rng, 220f, 0.004f);
                Perc(crunch, 0.002f, 0.07f);
                Mix(sound, crunch, times[i], 1.2f * gains[i]);
            }

            float[] powder = NoiseBand(0.4f, ref rng, Pass.Band, 5000f, 5000f, 0.7f);
            Shape(powder, (0f, 0f), (0.015f, 1f), (0.12f, 0.4f), (0.4f, 0f));
            Mix(sound, powder, 0.56f, 0.5f);

            Punch(sound, 1.5f);
            return Finish(sound, 0.75f);
        }

        /// <summary>A metal warning sign: a clang, the plate ringing and wobbling on its post.</summary>
        private static float[] SignClang(ref Rng rng)
        {
            var sound = new float[Samples(0.8f)];

            float[] strike = NoiseBand(0.02f, ref rng, Pass.High, 2000f, 2000f, 0.7f);
            Perc(strike, 0.0003f, 0.003f);
            Mix(sound, strike, 0f, 0.6f);

            float[] plate = Modes(0.78f, 520f, 0.12f, Metal);
            Tremolo(plate, 6.5f, 0.5f);
            Mix(sound, plate, 0.0005f, 1f);

            float[] post = Tone(0.1f, 160f, 110f, 0.02f, Pure);
            Perc(post, 0.001f, 0.03f);
            Mix(sound, post, 0f, 0.4f);

            return Finish(sound, 0.65f);
        }

        /// <summary>A wooden trail sign: a dull knock of board and panel.</summary>
        private static float[] SignKnock(ref Rng rng)
        {
            var sound = new float[Samples(0.32f)];

            float[] tok = NoiseBand(0.02f, ref rng, Pass.Band, 1500f, 1500f, 1f);
            Perc(tok, 0.0005f, 0.006f);
            Mix(sound, tok, 0f, 0.4f);

            float[] board = Modes(0.3f, 260f, 0.045f, Board);
            Mix(sound, board, 0f, 1f);

            float[] panel = Modes(0.2f, 610f, 0.025f, Board);
            Mix(sound, panel, 0.001f, 0.5f);

            return Finish(sound, 0.6f);
        }

        /// <summary>A Christmas tree's lights dying: an electrical fizz, bulbs popping, the power sagging away.</summary>
        private static float[] LightsOut(ref Rng rng)
        {
            var sound = new float[Samples(0.75f)];

            // A short fizz, buzzing at mains rate
            float[] fizz = NoiseBand(0.25f, ref rng, Pass.Band, 3500f, 2500f, 1.5f);
            Tremolo(fizz, 120f, 0.9f);
            Shape(fizz, (0f, 0f), (0.003f, 1f), (0.15f, 0.6f), (0.25f, 0f));
            Mix(sound, fizz, 0f, 0.6f);

            // Bulbs popping, tuned to the C major chord
            float[] bulbs = { 96f, 100f, 103f, 108f };
            for (int i = 0; i < 5; i++)
            {
                float at = 0.02f + 0.07f * i + rng.Range(0f, 0.03f);
                Struck(sound, at, 0.08f, bulbs[(int)(rng.NextFloat() * bulbs.Length)], rng.Range(0.12f, 0.2f), Chime, 0.02f);
            }

            // Power-down: A3 sinking two octaves to A1
            float[] sag = Slide(0.55f, 220f, 55f, Warm);
            Shape(sag, (0f, 0f), (0.01f, 1f), (0.4f, 0.6f), (0.55f, 0f));
            Mix(sound, sag, 0.15f, 0.5f);

            return Finish(sound, 0.55f);
        }

        #endregion

        #region Other riders

        /// <summary>Another rider carving past close: an edge swish rising and falling away, and a spray of snow.</summary>
        private static float[] NpcWhoosh(ref Rng rng)
        {
            var sound = new float[Samples(0.5f)];

            float[] pass = NoiseBand(0.5f, ref rng, Pass.Band, 3200f, 800f, 1.8f);
            Shape(pass, (0f, 0f), (0.004f, 0.12f), (0.18f, 1f), (0.3f, 0.4f), (0.5f, 0f));
            Mix(sound, pass, 0f, 0.8f);

            float[] spray = NoiseBand(0.5f, ref rng, Pass.Band, 4500f, 4500f, 0.7f);
            Granulate(spray, ref rng, 200f, 0.005f);
            Shape(spray, (0f, 0f), (0.01f, 0.2f), (0.2f, 1f), (0.35f, 0.3f), (0.5f, 0f));
            Mix(sound, spray, 0f, 0.5f);

            float[] edge = NoiseBand(0.5f, ref rng, Pass.Band, 2000f, 1400f, 1f);
            Shape(edge, (0f, 0f), (0.01f, 0.2f), (0.17f, 1f), (0.32f, 0.2f), (0.5f, 0f));
            Mix(sound, edge, 0f, 0.3f);

            return Finish(sound, 0.55f);
        }

        #endregion

        #region Glacier

        /// <summary>
        /// The glacier groaning near a crevasse: a slow stick-slip creak through the ice, the
        /// sheet flexing low underneath, and small cracks running off through it.
        /// </summary>
        private static float[] CrevasseCreak(ref Rng rng)
        {
            var sound = new float[Samples(1.2f)];

            // A sharp tick as it starts to give
            float[] tick = NoiseBand(0.03f, ref rng, Pass.High, 2600f, 2600f, 0.7f);
            Perc(tick, 0.0002f, 0.004f);
            Mix(sound, tick, 0f, 0.5f);

            // The groan: the ice catching and slipping, slowing, then straining faster
            float[] groan = Creak(1.1f, ref rng,
                new[] { (0f, 38f), (0.3f, 24f), (0.65f, 30f), (0.9f, 52f), (1.1f, 70f) },
                new[] { 340f, 820f, 1900f });
            Shape(groan, (0f, 0.35f), (0.08f, 1f), (0.6f, 0.8f), (0.9f, 1f), (1.1f, 0f));
            Mix(sound, groan, 0.01f, 1f);

            // The sheet flexing under it
            float[] flex = Tone(1f, 62f, 48f, 0.5f, Warm);
            Shape(flex, (0f, 0f), (0.25f, 1f), (0.7f, 0.6f), (1f, 0f));
            Mix(sound, flex, 0.05f, 0.5f);

            // Little cracks running off through the ice
            for (int i = 0; i < 4; i++)
            {
                float at = 0.25f + 0.22f * i + rng.Range(0f, 0.06f);
                float[] crack = NoiseBand(0.02f, ref rng, Pass.High, 3000f, 3000f, 0.7f);
                Perc(crack, 0.0002f, 0.003f);
                Mix(sound, crack, at, rng.Range(0.2f, 0.35f));

                float[] chip = Modes(0.08f, rng.Range(2000f, 3800f), 0.012f, Chime);
                Mix(sound, chip, at + 0.001f, rng.Range(0.08f, 0.15f));
            }

            // Hollow underneath
            AddEcho(sound, 0.12f, 0.3f, 1800f, 0.2f);
            return Finish(sound, 0.7f, 0.05f);
        }

        /// <summary>
        /// Stick-slip friction (a creaking hinge, straining ice): slips at a wandering rate that
        /// follows <paramref name="rate"/> (Hz), each ringing the body's <paramref name="resonances"/>,
        /// the lowest loudest.
        /// </summary>
        private static float[] Creak(float seconds, ref Rng rng, (float time, float value)[] rate, float[] resonances)
        {
            const float Q = 12f;
            var layer = new float[Samples(seconds)];
            var bodies = new Svf[resonances.Length];
            var weights = new float[resonances.Length];
            float weight = 1f;
            for (int r = 0; r < bodies.Length; r++)
            {
                bodies[r] = new Svf(resonances[r], Q, SampleRate);

                // A resonance rings in proportion to its frequency; even that out, then tilt it down
                weights[r] = weight * resonances[0] / resonances[r];
                weight *= 0.7f;
            }

            float phase = 1f;       // the first slip lands on sample 0
            float hz = rate[0].value;
            float stretch = 1f;
            for (int i = 0; i < layer.Length; i++)
            {
                if (i % ControlInterval == 0) hz = Dsp.Curve(rate, (float)i / SampleRate);

                float slip = 0f;
                phase += hz * stretch / SampleRate;
                if (phase >= 1f)
                {
                    phase -= 1f;
                    slip = rng.Range(0.6f, 1.4f);       // no two catches alike
                    stretch = rng.Range(0.85f, 1.15f);  // nor evenly spaced
                }

                float value = 0f;
                for (int r = 0; r < bodies.Length; r++)
                {
                    value += bodies[r].BandPass(slip) * weights[r];
                }
                layer[i] = value;
            }

            Dsp.Normalize(layer, 1f);
            return layer;
        }

        /// <summary>The ice giving way and the long drop between the walls, wind rushing up past.</summary>
        private static float[] CrevasseFall(ref Rng rng)
        {
            var sound = new float[Samples(2f)];

            // The ice giving way: a sharp crack and chips of ice
            float[] crack = NoiseBand(0.05f, ref rng, Pass.High, 2000f, 2000f, 0.7f);
            Perc(crack, 0.0002f, 0.008f);
            Mix(sound, crack, 0f, 0.8f);
            float[] snap = Modes(0.25f, 380f, 0.04f, Rock);
            Mix(sound, snap, 0.001f, 0.6f);
            for (int i = 0; i < 6; i++)
            {
                float[] chip = Modes(0.08f, rng.Range(1800f, 4200f), rng.Range(0.01f, 0.02f), Chime);
                Mix(sound, chip, 0.03f + 0.05f * i + rng.Range(0f, 0.03f), rng.Range(0.15f, 0.3f));
            }

            // Air rushing past, louder and higher the deeper the fall
            float[] rush = NoiseBand(1.7f, ref rng, Pass.Band, 350f, 2200f, 1f);
            Shape(rush, (0f, 0f), (0.05f, 0.3f), (1.2f, 1f), (1.6f, 0.6f), (1.7f, 0f));
            Mix(sound, rush, 0.05f, 0.9f);

            // The cartoon falling whistle, sinking out of sight
            float[] whistle = Slide(1.4f, 1200f, 300f, Soft);
            Shape(whistle, (0f, 0f), (0.1f, 0.6f), (1f, 1f), (1.4f, 0f));
            Mix(sound, whistle, 0.15f, 0.22f);

            // Scrapes off the crevasse walls on the way down
            float[] bumps = { 0.45f, 0.85f, 1.2f };
            for (int i = 0; i < bumps.Length; i++)
            {
                float[] scrape = NoiseBand(0.2f, ref rng, Pass.Band, 1600f, 900f, 0.9f);
                Granulate(scrape, ref rng, 240f, 0.004f);
                Perc(scrape, 0.002f, 0.05f);
                Mix(sound, scrape, bumps[i], 0.7f - 0.15f * i);
            }

            // The walls answer: slapback, then a dark hollow tail
            AddEcho(sound, 0.17f, 0.5f, 2500f, 0.45f);
            return Finish(sound, 0.8f, 0.15f);
        }

        /// <summary>The bottom: a deep crunch, ice shards settling, a squashed squeak, then the dark.</summary>
        private static float[] CrevasseSquash(ref Rng rng)
        {
            var sound = new float[Samples(1f)];

            float[] thud = Tone(0.4f, 120f, 40f, 0.06f, Pure);
            Perc(thud, 0.002f, 0.1f);
            Saturate(thud, 2.2f);
            Mix(sound, thud, 0f, 0.7f);

            float[] slam = NoiseBand(0.2f, ref rng, Pass.Low, 2500f, 400f, 0.7f);
            Perc(slam, 0.001f, 0.05f);
            Mix(sound, slam, 0f, 1.4f);

            float[] crunch = NoiseBand(0.6f, ref rng, Pass.Band, 1400f, 700f, 0.8f);
            Granulate(crunch, ref rng, 300f, 0.004f);
            Shape(crunch, (0f, 0f), (0.004f, 1f), (0.15f, 0.5f), (0.6f, 0f));
            Mix(sound, crunch, 0f, 1.6f);

            float[] ice = Modes(0.3f, 300f, 0.05f, Rock);
            Mix(sound, ice, 0.002f, 0.8f);

            // Glassy shards settling in the dark
            for (int i = 0; i < 8; i++)
            {
                float[] shard = Modes(0.1f, rng.Range(1800f, 4000f), rng.Range(0.01f, 0.025f), Chime);
                Mix(sound, shard, 0.05f + 0.06f * i + rng.Range(0f, 0.03f), rng.Range(0.1f, 0.25f) * (1f - i / 10f));
            }

            // A squeaky toy, squashed
            Mix(sound, Squeak(0.1f, ref rng, 2000f, 1300f), 0.06f, 0.35f);

            Punch(sound, 2f);
            AddEcho(sound, 0.21f, 0.4f, 1200f, 0.3f);
            return Finish(sound, 0.95f, 0.1f);
        }

        #endregion
    }
}
