using System;
using System.Collections.Generic;

namespace Shredsquatch.Audio.Synth
{
    /// <summary>A track's tempo, length, mix settings and every note in it.</summary>
    internal sealed class Score
    {
        public const int StepsPerBar = 16;

        public readonly int Bpm;
        public readonly int Bars;
        public readonly int TotalSamples;
        public readonly List<NoteEvent> Notes = new List<NoteEvent>();

        /// <summary>Peak of the finished loop.</summary>
        public float Peak;

        /// <summary>
        /// Level the loudest sample of the mix is brought to before the master soft clipper.
        /// At 1 only the very top of the biggest hits is rounded; higher trades dynamics for loudness.
        /// </summary>
        public float Drive = 1f;

        /// <summary>Echo time in sixteenth notes, so repeats always land on the grid.</summary>
        public float EchoSteps = 3f;

        public float EchoFeedback = 0.3f;
        public float EchoMix = 0.4f;
        public float ReverbSeconds = 1.2f;
        public float ReverbMix = 0.3f;

        private readonly double _samplesPerStep;

        public Score(int bpm, int bars, int sampleRate)
        {
            Bpm = bpm;
            Bars = bars;

            double exact = bars * 4 * 60.0 / bpm * sampleRate;
            TotalSamples = (int)Math.Round(exact);
            _samplesPerStep = exact / (bars * StepsPerBar);
        }

        public int StepToSamples(double steps)
        {
            return (int)Math.Round(steps * _samplesPerStep);
        }

        /// <summary>Adds a note starting <paramref name="step"/> sixteenths into <paramref name="bar"/> (both zero-based).</summary>
        public void Add(Instrument instrument, int bar, float step, float steps, float pitch, float level, float send)
        {
            Notes.Add(new NoteEvent
            {
                Instrument = instrument,
                Start = StepToSamples(bar * StepsPerBar + step) % TotalSamples,
                Gate = Math.Max(1, StepToSamples(steps)),
                Pitch = pitch,
                Level = level,
                Send = send
            });
        }
    }

    /// <summary>
    /// The three compositions. All are in A minor on a strict sixteenth-note grid, built from
    /// chord tones and the A minor pentatonic scale, so they are consonant by construction and
    /// can be crossfaded into one another at any point.
    /// </summary>
    internal static class MusicScores
    {
        // MIDI note numbers used below
        private const int E2 = 40, F2 = 41, G2 = 43, A2 = 45, B2 = 47, C3 = 48, D3 = 50, E3 = 52;
        private const int F3 = 53, G3 = 55, Gs3 = 56, A3 = 57, B3 = 59;
        private const int C4 = 60, D4 = 62, E4 = 64, F4 = 65, G4 = 67, A4 = 69, B4 = 71;
        private const int C5 = 72, D5 = 74, E5 = 76, F5 = 77, G5 = 79, Gs5 = 80, A5 = 81, B5 = 83;
        private const int C6 = 84, D6 = 86;
        private const int Rest = 0;

        public static Score Build(MusicTrack track, int sampleRate)
        {
            switch (track)
            {
                case MusicTrack.Menu: return Menu(sampleRate);
                case MusicTrack.Ride: return Ride(sampleRate);
                case MusicTrack.Chase: return Chase(sampleRate);
                default: throw new ArgumentOutOfRangeException(nameof(track));
            }
        }

        // ------------------------------------------------------------------ menu

        /// <summary>90 BPM, 8 bars. Am - F - C - G, two bars each: a pad, a soft bass and a bell figure.</summary>
        private static Score Menu(int sampleRate)
        {
            var score = new Score(90, 8, sampleRate)
            {
                Peak = 0.6f,
                Drive = 0.8f,
                EchoSteps = 3f,
                EchoFeedback = 0.35f,
                EchoMix = 0.5f,
                ReverbSeconds = 2.4f,
                ReverbMix = 0.6f
            };

            // Voiced so each chord keeps two notes of the one before it
            int[][] chords =
            {
                new[] { A3, C4, E4 },
                new[] { A3, C4, F4 },
                new[] { G3, C4, E4 },
                new[] { G3, B3, D4 }
            };
            int[] roots = { A2, F2, C3, G2 };

            // One bar each, rising through the first bar of a chord and falling through the
            // second. Every note is a chord tone or its ninth. The figure answers the bass
            // rather than doubling it: it enters after the downbeat, then lands on beats 3 and 4.
            int[][] bells =
            {
                new[] { E5, A5, C6 }, new[] { B5, A5, E5 },
                new[] { F5, A5, C6 }, new[] { A5, G5, F5 },
                new[] { E5, G5, C6 }, new[] { D6, C6, G5 },
                new[] { D5, G5, B5 }, new[] { A5, G5, B4 }
            };
            int[] bellSteps = { 2, 8, 12 };

            // The top of each rising bar is leaned on, the answering bar is played evenly
            float[][] bellLevels =
            {
                new[] { 0.26f, 0.3f, 0.38f },
                new[] { 0.32f, 0.28f, 0.26f }
            };

            for (int bar = 0; bar < score.Bars; bar++)
            {
                int chord = bar / 2;
                if (bar % 2 == 0)
                {
                    foreach (int note in chords[chord])
                    {
                        score.Add(Instrument.Pad, bar, 0f, 32f, note, 0.04f, 0.5f);
                    }
                }

                // Half notes on the root: the only pulse the track has
                score.Add(Instrument.SubBass, bar, 0f, 8f, roots[chord], 0.085f, 0f);
                score.Add(Instrument.SubBass, bar, 8f, 8f, roots[chord], 0.06f, 0f);

                for (int i = 0; i < bellSteps.Length; i++)
                {
                    score.Add(Instrument.Bell, bar, bellSteps[i], 4f, bells[bar][i], bellLevels[bar % 2][i], 0.6f);
                }
            }

            // Pickup into the repeat: B4 - D5 leads back up to the opening E5
            score.Add(Instrument.Bell, score.Bars - 1, 14f, 2f, D5, 0.28f, 0.6f);
            return score;
        }

        // ------------------------------------------------------------------ ride

        /// <summary>
        /// 124 BPM, 16 bars. Am - F - C - G, a bar each: four-on-the-floor drums, off-beat bass,
        /// an eighth-note arpeggio, and a pentatonic lead over the second eight bars.
        /// </summary>
        private static Score Ride(int sampleRate)
        {
            var score = new Score(124, 16, sampleRate)
            {
                Peak = 0.7f,
                Drive = 1f,
                EchoSteps = 3f,
                EchoFeedback = 0.3f,
                EchoMix = 0.5f,
                ReverbSeconds = 1.2f,
                ReverbMix = 0.35f
            };

            int[] roots = { A2, F2, C3, G2 };
            int[][] arpeggios =
            {
                new[] { A3, E4, A4, E4, C5, E4, A4, E4 },
                new[] { F3, C4, F4, C4, A4, C4, F4, C4 },
                new[] { G3, C4, E4, C4, G4, C4, E4, C4 },
                new[] { G3, D4, G4, D4, B4, D4, G4, D4 }
            };
            float[] accents = { 1f, 0.7f, 0.85f, 0.7f, 1f, 0.7f, 0.85f, 0.7f };

            // (note, length in sixteenths) for bars 9-16; A minor pentatonic only
            (int note, int steps)[][] lead =
            {
                new[] { (E5, 6), (D5, 2), (E5, 4), (G5, 4) },
                new[] { (A5, 6), (G5, 2), (E5, 4), (C5, 4) },
                new[] { (E5, 6), (D5, 2), (C5, 4), (E5, 4) },
                new[] { (D5, 6), (E5, 2), (D5, 4), (Rest, 4) },
                new[] { (A5, 6), (G5, 2), (E5, 4), (G5, 4) },
                new[] { (A5, 6), (C6, 2), (A5, 4), (G5, 4) },
                new[] { (E5, 6), (G5, 2), (E5, 4), (D5, 4) },
                new[] { (D5, 4), (E5, 4), (G5, 6), (Rest, 2) }
            };

            for (int bar = 0; bar < score.Bars; bar++)
            {
                int chord = bar % 4;
                bool secondHalf = bar >= 8;
                bool fill = bar % 8 == 7;

                Drums(score, Instrument.Kick, bar, "x...x...x...x...", 0.6f, 0f);
                Drums(score, Instrument.Snare, bar, "....x.......x...", 0.52f, 0.12f);
                Drums(score, Instrument.HatClosed, bar, fill ? "o.x.o.x.o.x.o..." : "o.x.o.x.o.x.o.x.", 0.26f, 0f);

                if (fill)
                {
                    // Every eighth bar ends on toms tuned to the G chord's root and fifth, so
                    // the phrase (and the loop) turns over on a push rather than a gap
                    score.Add(Instrument.Tom, bar, 13f, 1f, D3, 0.4f, 0.1f);
                    score.Add(Instrument.Tom, bar, 14f, 1f, D3, 0.52f, 0.1f);
                    score.Add(Instrument.Tom, bar, 15f, 1f, G2, 0.68f, 0.1f);
                }
                else if (chord == 3)
                {
                    score.Add(Instrument.HatOpen, bar, 14f, 2f, Rest, 0.16f, 0f);
                }

                // Bass answers the kick on the off-beats, so the two never fight for the low end
                for (int beat = 0; beat < 4; beat++)
                {
                    bool lift = secondHalf && beat % 2 == 1;
                    score.Add(Instrument.SubBass, bar, beat * 4 + 2, 2f, roots[chord] + (lift ? 12 : 0), 0.3f, 0f);
                }

                for (int i = 0; i < 8; i++)
                {
                    score.Add(Instrument.Pluck, bar, i * 2, 2f, arpeggios[chord][i], 0.22f * accents[i], 0.5f);
                }

                if (secondHalf) Melody(score, Instrument.Lead, bar, lead[bar - 8], 0.2f, 0.5f);
            }
            return score;
        }

        // ------------------------------------------------------------------ chase

        /// <summary>
        /// 150 BPM, 16 bars. Am - Am - F - E, a bar each (the E major chord's G sharp pulls back
        /// to A): sixteenth-note bass, heavy drums with tom fills, staccato chord stabs and a
        /// slow line on top.
        /// </summary>
        private static Score Chase(int sampleRate)
        {
            var score = new Score(150, 16, sampleRate)
            {
                Peak = 0.75f,
                Drive = 1.3f,
                EchoSteps = 2f,
                EchoFeedback = 0.3f,
                EchoMix = 0.4f,
                ReverbSeconds = 1f,
                ReverbMix = 0.3f
            };

            int[] roots = { A2, A2, F2, E2 };
            int[][] chords =
            {
                new[] { A3, C4, E4 },
                new[] { A3, C4, E4 },
                new[] { A3, C4, F4 },
                new[] { Gs3, B3, E4 }
            };
            int[] stabSteps = { 0, 3, 6, 10, 13 };
            float[] pulse = { 1f, 0.6f, 0.8f, 0.6f };

            // One held note per bar; the last one is the leading tone, resolved by the repeat
            int[] line =
            {
                A4, A4, C5, B4,
                E5, E5, F5, E5,
                A4, A4, C5, B4,
                E5, E5, F5, Gs5
            };

            for (int bar = 0; bar < score.Bars; bar++)
            {
                int chord = bar % 4;
                bool shortFill = bar % 8 == 3;
                bool longFill = bar % 8 == 7;

                // The kick steps aside wherever the toms take over, so a fill is a change of
                // colour rather than a jump in level
                if (longFill)
                {
                    Drums(score, Instrument.Kick, bar, "x...x...........", 0.6f, 0f);
                    Drums(score, Instrument.Snare, bar, "....x...........", 0.45f, 0.15f);
                    Drums(score, Instrument.HatClosed, bar, "xoxoxoxo........", 0.15f, 0f);
                    Toms(score, bar, 8, new[] { E3, E3, E3, B2, B2, B2, E2, E2 });
                }
                else if (shortFill)
                {
                    Drums(score, Instrument.Kick, bar, "x...x...x.......", 0.6f, 0f);
                    Drums(score, Instrument.Snare, bar, "....x...........", 0.45f, 0.15f);
                    Drums(score, Instrument.HatClosed, bar, "xoxoxoxoxoxo....", 0.15f, 0f);
                    Toms(score, bar, 12, new[] { E3, E3, B2, E2 });
                }
                else
                {
                    Drums(score, Instrument.Kick, bar, bar % 2 == 1 ? "x...x...x...x.x." : "x...x...x...x...", 0.6f, 0f);
                    Drums(score, Instrument.Snare, bar, "....x.......x...", 0.45f, 0.15f);
                    Drums(score, Instrument.HatClosed, bar, "xoxoxoxoxoxoxoxo", 0.15f, 0f);
                }

                for (int step = 0; step < Score.StepsPerBar; step++)
                {
                    score.Add(Instrument.PulseBass, bar, step, 0.85f, roots[chord], 0.38f * pulse[step % 4], 0f);
                }

                foreach (int step in stabSteps)
                {
                    foreach (int note in chords[chord])
                    {
                        score.Add(Instrument.Stab, bar, step, 1f, note, 0.15f, 0.35f);
                    }
                }

                score.Add(Instrument.Lead, bar, 0f, 15.5f, line[bar], 0.09f, 0.4f);
            }
            return score;
        }

        // ------------------------------------------------------------------ helpers

        /// <summary>One bar of a drum from a sixteen-character pattern: 'x' hit, 'o' soft hit, '.' rest.</summary>
        private static void Drums(Score score, Instrument drum, int bar, string pattern, float level, float send)
        {
            for (int step = 0; step < pattern.Length; step++)
            {
                char mark = pattern[step];
                if (mark == '.') continue;
                score.Add(drum, bar, step, 1f, Rest, mark == 'x' ? level : level * 0.5f, send);
            }
        }

        /// <summary>A run of toms on consecutive sixteenths, swelling threefold into the bar line.</summary>
        private static void Toms(Score score, int bar, int firstStep, int[] notes)
        {
            for (int i = 0; i < notes.Length; i++)
            {
                float level = 0.25f * MathF.Pow(3f, (float)i / (notes.Length - 1));
                score.Add(Instrument.Tom, bar, firstStep + i, 1f, notes[i], level, 0.1f);
            }
        }

        /// <summary>Notes played end to end from the top of the bar, each held for nine tenths of its slot.</summary>
        private static void Melody(Score score, Instrument instrument, int bar, (int note, int steps)[] phrase, float level, float send)
        {
            int step = 0;
            foreach ((int note, int steps) in phrase)
            {
                if (note != Rest) score.Add(instrument, bar, step, steps * 0.9f, note, level, send);
                step += steps;
            }
        }
    }
}
