namespace Shredsquatch.Audio.Synth
{
    // Recipes for this batch: the Sasquatch losing the trail, the landings and takeoffs, the
    // slalom gates and the town. Like every one-shot, each speaks on its first sample and is
    // closed by Finish. The gate sounds come often and sit low (.5-.55); the horn and the stomp
    // are meant to cut through (.8-.9).
    public static partial class SoundSynth
    {
        /// <summary>The Sasquatch's howl from far behind, fading away: it has lost the trail.</summary>
        private static float[] EscapeRoar(ref Rng rng)
        {
            var sound = new float[Samples(2.4f)];
            float[] howl = Vocal(1.6f, ref rng, RoarVoice);
            LowPass(howl, 900f);
            Mix(sound, howl, 0f, 1f);

            // Far off: dull, washed in the valley's echo, and dying away as it gives up
            AddEcho(sound, 0.31f, 0.35f, 1200f, 0.25f);
            AddReverb(sound, 2.0f, 1800f, 0.45f);
            Shape(sound, (0f, 1f), (0.6f, 0.85f), (2.2f, 0f));
            return Finish(sound, 0.7f, 0.2f);
        }

        /// <summary>A stomped landing: a deep board slap on hard snow and a bright snap.</summary>
        private static float[] Stomp(ref Rng rng)
        {
            var sound = new float[Samples(0.35f)];

            float[] thud = Tone(0.16f, 140f, 60f, 0.03f, Warm);
            Perc(thud, 0.001f, 0.06f);
            Saturate(thud, 2.5f);
            Mix(sound, thud, 0f, 1f);

            float[] slap = Modes(0.2f, 260f, 0.04f, Board);
            Mix(sound, slap, 0f, 0.7f);

            float[] snap = NoiseBand(0.04f, ref rng, Pass.High, 6000f, 6000f, 0.8f);
            Perc(snap, 0.0003f, 0.01f);
            Mix(sound, snap, 0f, 0.6f);

            float[] spray = NoiseBand(0.3f, ref rng, Pass.Band, 2400f, 900f, 0.9f);
            Granulate(spray, ref rng, 300f, 0.004f);
            Shape(spray, (0f, 0f), (0.005f, 1f), (0.1f, 0.4f), (0.3f, 0f));
            Mix(sound, spray, 0f, 0.35f);

            return Finish(sound, 0.9f);
        }

        /// <summary>A perfect pop off a kicker's lip: a crisp rising whoop with a blip at the top.</summary>
        private static float[] PerfectPop(ref Rng rng)
        {
            var sound = new float[Samples(0.28f)];

            float[] whoop = Slide(0.22f, 420f, 1250f, Blip);
            Shape(whoop, (0f, 0f), (0.004f, 0.8f), (0.18f, 1f), (0.22f, 0f));
            Mix(sound, whoop, 0f, 0.8f);

            float[] air = NoiseBand(0.2f, ref rng, Pass.Band, 900f, 3500f, 1.4f);
            Shape(air, (0f, 0f), (0.005f, 0.3f), (0.15f, 0.6f), (0.2f, 0f));
            Mix(sound, air, 0f, 0.25f);

            Note(sound, 0.19f, 0.09f, 88f, 0.5f, Soft, 0.03f);
            return Finish(sound, 0.6f);
        }

        /// <summary>A slalom gate: the flag's flap and a bell tick (played pitched up the ladder).</summary>
        private static float[] GatePass(ref Rng rng)
        {
            var sound = new float[Samples(0.22f)];

            float[] flap = NoiseBand(0.08f, ref rng, Pass.Band, 2500f, 2500f, 1.5f);
            Granulate(flap, ref rng, 90f, 0.006f);
            Shape(flap, (0f, 1f), (0.08f, 0f));
            Mix(sound, flap, 0f, 0.5f);

            Struck(sound, 0f, 0.22f, 76f, 0.8f, Chime, 0.06f);
            return Finish(sound, 0.55f);
        }

        /// <summary>A missed gate: a low two-note buzz, falling.</summary>
        private static float[] GateMiss(ref Rng rng)
        {
            var sound = new float[Samples(0.3f)];
            float[] first = PulseTone(0.12f, 220f, 0.3f);
            LowPass(first, 2200f);
            Shape(first, (0f, 0f), (0.003f, 1f), (0.1f, 0.8f), (0.12f, 0f));
            Mix(sound, first, 0f, 1f);

            float[] second = PulseTone(0.12f, 196f, 0.3f);
            LowPass(second, 2000f);
            Shape(second, (0f, 0f), (0.003f, 1f), (0.1f, 0.8f), (0.12f, 0f));
            Mix(sound, second, 0.15f, 1f);

            float[] grit = NoiseBand(0.27f, ref rng, Pass.Band, 800f, 600f, 1.2f);
            Shape(grit, (0f, 0f), (0.003f, 0.2f), (0.27f, 0f));
            Mix(sound, grit, 0f, 0.15f);
            return Finish(sound, 0.5f);
        }

        /// <summary>A car's two-tone toot, heard where it is.</summary>
        private static float[] CarHorn(ref Rng rng)
        {
            var sound = new float[Samples(0.55f)];
            float[] times = { 0f, 0.23f };
            float[] lengths = { 0.18f, 0.25f };
            for (int i = 0; i < times.Length; i++)
            {
                float[] low = PulseTone(lengths[i], 392f, 0.4f);
                float[] high = PulseTone(lengths[i], 494f, 0.4f);
                for (int s = 0; s < low.Length; s++) low[s] = 0.5f * (low[s] + high[s]);
                LowPass(low, 3200f);
                Saturate(low, 1.4f);
                Shape(low, (0f, 0f), (0.004f, 1f), (lengths[i] - 0.02f, 0.9f), (lengths[i], 0f));
                Mix(sound, low, times[i], 1f);
            }

            // A breath of the street around it
            float[] street = NoiseBand(0.5f, ref rng, Pass.Low, 600f, 600f, 0.7f);
            Shape(street, (0f, 0f), (0.004f, 0.08f), (0.5f, 0f));
            Mix(sound, street, 0f, 0.3f);
            return Finish(sound, 0.8f);
        }

        /// <summary>A plow's blade grinding along the road over its engine, heard where it is.</summary>
        private static float[] PlowScrape(ref Rng rng)
        {
            var sound = new float[Samples(1.6f)];

            float[] scrape = NoiseBand(1.6f, ref rng, Pass.Band, 700f, 500f, 2.2f);
            Granulate(scrape, ref rng, 140f, 0.01f);
            Shape(scrape, (0f, 0f), (0.006f, 0.7f), (0.3f, 1f), (1.3f, 0.9f), (1.6f, 0f));
            Mix(sound, scrape, 0f, 1f);

            float[] grind = NoiseBand(1.6f, ref rng, Pass.High, 3500f, 3000f, 0.9f);
            Granulate(grind, ref rng, 60f, 0.006f);
            Shape(grind, (0f, 0f), (0.006f, 0.5f), (1.6f, 0f));
            Mix(sound, grind, 0f, 0.25f);

            float[] engine = SawTone(1.6f, 55f, 52f);
            LowPass(engine, 400f);
            Tremolo(engine, 11f, 0.3f);
            Shape(engine, (0f, 0f), (0.006f, 1f), (1.5f, 0.9f), (1.6f, 0f));
            Mix(sound, engine, 0f, 0.6f);

            return Finish(sound, 0.7f);
        }

        /// <summary>Sleigh bells and a church bell drifting over the town.</summary>
        private static float[] TownBells(ref Rng rng)
        {
            var sound = new float[Samples(2.2f)];

            // The church bell, a long way off
            float[] bell = Harmonic(2.0f, 392f, 392f, 0f, new[] { 1f, 0.5f, 0.35f, 0.2f, 0.12f });
            Perc(bell, 0.002f, 0.9f);
            Mix(sound, bell, 0f, 0.6f);

            // Sleigh bells jingling past, their shakes at uneven moments
            for (int i = 0; i < 6; i++)
            {
                float at = i == 0 ? 0f : 0.08f + rng.NextFloat() * 1.2f;
                float hz = 2600f * (0.9f + 0.2f * rng.NextFloat());
                float[] jingle = Modes(0.35f, hz, 0.07f, Metal);
                Fade(jingle, 0.0005f, 0.05f);
                Mix(sound, jingle, at, 0.35f + 0.2f * rng.NextFloat());
            }

            AddReverb(sound, 1.2f, 4000f, 0.35f);
            return Finish(sound, 0.5f, 0.3f);
        }
    }
}
