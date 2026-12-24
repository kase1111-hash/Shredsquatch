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
    /// The seven compositions. All are in A minor (or its relative, C major) on a strict
    /// sixteenth-note grid, built from chord tones and the A minor pentatonic scale, so they are
    /// consonant by construction and can be crossfaded into one another at any point. Only the
    /// chase leaves the white keys, for its E major chord's G sharp; the four the day rides to
    /// (Morning, Ride, Evening, Night) never do, since they fade into one another over seconds, and
    /// nor does the light show's carol, the one tune that is not the game's own.
    /// </summary>
    internal static class MusicScores
    {
        // MIDI note numbers used below
        private const int E2 = 40, F2 = 41, G2 = 43, A2 = 45, B2 = 47, C3 = 48, D3 = 50, E3 = 52;
        private const int F3 = 53, G3 = 55, Gs3 = 56, A3 = 57, B3 = 59;
        private const int C4 = 60, D4 = 62, E4 = 64, F4 = 65, G4 = 67, A4 = 69, B4 = 71;
        private const int C5 = 72, D5 = 74, E5 = 76, F5 = 77, G5 = 79, Gs5 = 80, A5 = 81, B5 = 83;
        private const int C6 = 84, D6 = 86, E6 = 88;
        private const int Rest = 0;

        public static Score Build(MusicTrack track, int sampleRate)
        {
            switch (track)
            {
                case MusicTrack.Menu: return Menu(sampleRate);
                case MusicTrack.Ride: return Ride(sampleRate);
                case MusicTrack.Chase: return Chase(sampleRate);
                case MusicTrack.Morning: return Morning(sampleRate);
                case MusicTrack.Evening: return Evening(sampleRate);
                case MusicTrack.Night: return Night(sampleRate);
                case MusicTrack.Carol: return Carol(sampleRate);
                default: throw new ArgumentOutOfRangeException(nameof(track));
            }
        }

        #region Tracks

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
                ReverbMix = 0.85f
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
                        score.Add(Instrument.Pad, bar, 0f, 32f, note, 0.055f, 0.5f);
                    }
                }

                // Half notes on the root: the only pulse the track has
                score.Add(Instrument.SubBass, bar, 0f, 8f, roots[chord], 0.09f, 0f);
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
                ReverbMix = 0.5f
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

                Drums(score, Instrument.Kick, bar, "x...x...x...x...", 0.56f, 0f);
                Drums(score, Instrument.Snare, bar, "....x.......x...", 0.56f, 0.12f);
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
                    score.Add(Instrument.SubBass, bar, beat * 4 + 2, 2f, roots[chord] + (lift ? 12 : 0), 0.28f, 0f);
                }

                for (int i = 0; i < 8; i++)
                {
                    score.Add(Instrument.Pluck, bar, i * 2, 2f, arpeggios[chord][i], 0.27f * accents[i], 0.5f);
                }

                if (secondHalf) Melody(score, Instrument.Lead, bar, lead[bar - 8], 0.2f, 0.5f);
            }
            return score;
        }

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
                Drive = 1.15f,
                EchoSteps = 2f,
                EchoFeedback = 0.3f,
                EchoMix = 0.4f,
                ReverbSeconds = 1f,
                ReverbMix = 0.4f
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
                    Drums(score, Instrument.Kick, bar, "x...x...........", 0.64f, 0f);
                    Drums(score, Instrument.Snare, bar, "....x...........", 0.5f, 0.15f);
                    Drums(score, Instrument.HatClosed, bar, "xoxoxoxo........", 0.15f, 0f);
                    Toms(score, bar, 8, new[] { E3, E3, E3, B2, B2, B2, E2, E2 });
                }
                else if (shortFill)
                {
                    Drums(score, Instrument.Kick, bar, "x...x...x.......", 0.64f, 0f);
                    Drums(score, Instrument.Snare, bar, "....x...........", 0.5f, 0.15f);
                    Drums(score, Instrument.HatClosed, bar, "xoxoxoxoxoxo....", 0.15f, 0f);
                    Toms(score, bar, 12, new[] { E3, E3, B2, E2 });
                }
                else
                {
                    Drums(score, Instrument.Kick, bar, bar % 2 == 1 ? "x...x...x...x.x." : "x...x...x...x...", 0.64f, 0f);
                    Drums(score, Instrument.Snare, bar, "....x.......x...", 0.5f, 0.15f);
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
                        score.Add(Instrument.Stab, bar, step, 1f, note, 0.19f, 0.35f);
                    }
                }

                score.Add(Instrument.Lead, bar, 0f, 15.5f, line[bar], 0.09f, 0.4f);
            }
            return score;
        }

        /// <summary>
        /// The dawn's track. 112 BPM, 16 bars. C - G - Am - F, a bar each (the riding track's
        /// chords, started on C): a half-time kick, a soft backbeat, off-beat hats, the riding
        /// track's pluck arpeggio and the menu's bells over it, climbing in the second eight
        /// bars. Lighter and brighter than the riding track it gives way to at 3 km.
        /// </summary>
        private static Score Morning(int sampleRate)
        {
            var score = new Score(112, 16, sampleRate)
            {
                Peak = 0.65f,
                Drive = 0.9f,
                EchoSteps = 3f,
                EchoFeedback = 0.35f,
                EchoMix = 0.5f,
                ReverbSeconds = 1.6f,
                ReverbMix = 0.6f
            };

            int[] roots = { C3, G2, A2, F2 };
            int[][] arpeggios =
            {
                new[] { C4, G4, C5, G4, E5, G4, C5, G4 },
                new[] { B3, D4, G4, D4, B4, D4, G4, D4 },
                new[] { A3, E4, A4, E4, C5, E4, A4, E4 },
                new[] { A3, C4, F4, C4, A4, C4, F4, C4 }
            };
            float[] accents = { 1f, 0.7f, 0.85f, 0.7f, 1f, 0.7f, 0.85f, 0.7f };

            // Three bell notes a bar, on the second, ninth and thirteenth sixteenths; the second
            // eight bars take the figure an octave or so higher
            int[][] bells =
            {
                new[] { E5, G5, C6 }, new[] { D5, G5, B5 }, new[] { C5, E5, A5 }, new[] { C5, F5, A5 },
                new[] { G5, C6, E6 }, new[] { G5, B5, D6 }, new[] { A5, C6, E6 }, new[] { A5, F5, C5 }
            };
            int[] bellSteps = { 2, 8, 12 };

            for (int bar = 0; bar < score.Bars; bar++)
            {
                int chord = bar % 4;
                bool secondHalf = bar >= 8;
                bool fill = bar % 8 == 7;

                Drums(score, Instrument.Kick, bar, fill ? "x.....x.x.x....." : "x.......x.......", 0.5f, 0f);
                Drums(score, Instrument.Snare, bar, "............x...", 0.32f, 0.2f);
                Drums(score, Instrument.HatClosed, bar, "..x...x...x...x.", 0.24f, 0f);
                if (fill)
                {
                    // A tom pickup into the next phrase, as the riding track has: it also gives
                    // the loop's last sixteenth the energy its first one has (the seam)
                    score.Add(Instrument.Tom, bar, 13f, 1f, C3, 0.36f, 0.1f);
                    score.Add(Instrument.Tom, bar, 14f, 1f, C3, 0.46f, 0.1f);
                    score.Add(Instrument.Tom, bar, 15f, 1f, G2, 0.6f, 0.1f);
                }

                score.Add(Instrument.SubBass, bar, 0f, 6f, roots[chord], 0.26f, 0f);
                score.Add(Instrument.SubBass, bar, 8f, 6f, roots[chord], 0.2f, 0f);

                for (int i = 0; i < 8; i++)
                {
                    score.Add(Instrument.Pluck, bar, i * 2, 2f, arpeggios[chord][i], 0.24f * accents[i], 0.5f);
                }

                int[] figure = bells[(secondHalf ? 4 : 0) + chord];
                for (int i = 0; i < bellSteps.Length; i++)
                {
                    score.Add(Instrument.Bell, bar, bellSteps[i], 4f, figure[i], 0.22f, 0.6f);
                }
            }
            return score;
        }

        /// <summary>
        /// The dusk's track. 116 BPM, 16 bars. F - G - Em - Am, a bar each (warmer, and a little
        /// wistful): a pad under everything, the riding track's off-beat bass, four-on-the-floor
        /// drums at a lower level, a sixteenth-note arpeggio with a longer echo, and a low lead
        /// over the second eight bars.
        /// </summary>
        private static Score Evening(int sampleRate)
        {
            var score = new Score(116, 16, sampleRate)
            {
                Peak = 0.7f,
                Drive = 1f,
                EchoSteps = 3f,
                EchoFeedback = 0.42f,
                EchoMix = 0.55f,
                ReverbSeconds = 1.8f,
                ReverbMix = 0.6f
            };

            int[] roots = { F2, G2, E2, A2 };
            int[][] chords =
            {
                new[] { A3, C4, F4 },
                new[] { G3, B3, D4 },
                new[] { G3, B3, E4 },
                new[] { A3, C4, E4 }
            };
            int[][] arpeggios =
            {
                new[] { F3, C4, F4, A4 },
                new[] { G3, D4, G4, B4 },
                new[] { E3, B3, E4, G4 },
                new[] { A3, E4, A4, C5 }
            };
            (int note, int steps)[][] lead =
            {
                new[] { (C5, 6), (A4, 2), (G4, 4), (A4, 4) },
                new[] { (B4, 6), (D5, 2), (B4, 4), (G4, 4) },
                new[] { (E5, 6), (D5, 2), (B4, 4), (G4, 4) },
                new[] { (A4, 8), (E4, 4), (Rest, 4) },
                new[] { (C5, 6), (D5, 2), (E5, 4), (F5, 4) },
                new[] { (D5, 6), (B4, 2), (G4, 4), (D5, 4) },
                new[] { (E5, 6), (G5, 2), (E5, 4), (B4, 4) },
                new[] { (A4, 4), (C5, 4), (E5, 6), (Rest, 2) }
            };

            for (int bar = 0; bar < score.Bars; bar++)
            {
                int chord = bar % 4;
                bool secondHalf = bar >= 8;
                bool fill = bar % 8 == 7;

                Drums(score, Instrument.Kick, bar, "x...x...x...x...", 0.48f, 0f);
                Drums(score, Instrument.Snare, bar, "....x.......x...", 0.4f, 0.15f);
                Drums(score, Instrument.HatClosed, bar, fill ? "o.x.o.x.o.x.o..." : "o.x.o.x.o.x.o.x.", 0.2f, 0f);
                if (fill)
                {
                    score.Add(Instrument.Tom, bar, 13f, 1f, A3, 0.32f, 0.1f);
                    score.Add(Instrument.Tom, bar, 14f, 1f, E3, 0.4f, 0.1f);
                    score.Add(Instrument.Tom, bar, 15f, 1f, A2, 0.5f, 0.1f);
                }

                foreach (int note in chords[chord])
                {
                    score.Add(Instrument.Pad, bar, 0f, 16f, note, 0.045f, 0.5f);
                }

                for (int beat = 0; beat < 4; beat++)
                {
                    score.Add(Instrument.SubBass, bar, beat * 4 + 2, 2f, roots[chord], 0.26f, 0f);
                }

                for (int i = 0; i < 16; i++)
                {
                    score.Add(Instrument.Pluck, bar, i, 1f, arpeggios[chord][i % 4], i % 4 == 0 ? 0.2f : 0.13f, 0.55f);
                }

                if (secondHalf) Melody(score, Instrument.Lead, bar, lead[bar - 8], 0.17f, 0.55f);
            }
            return score;
        }

        /// <summary>
        /// The night's track. 96 BPM, 16 bars. Am - F - Dm - Em, two bars each, twice: a long
        /// pad, a soft sub bass, a kick on one and the and of three, quiet hats and no snare, and
        /// a sparse bell line that fills out in the second eight bars. Slow, dark and spacious,
        /// but never silent: the rider is still riding.
        /// </summary>
        private static Score Night(int sampleRate)
        {
            var score = new Score(96, 16, sampleRate)
            {
                Peak = 0.62f,
                Drive = 0.85f,
                EchoSteps = 3f,
                EchoFeedback = 0.4f,
                EchoMix = 0.5f,
                ReverbSeconds = 2.4f,
                ReverbMix = 0.8f
            };

            int[] roots = { A2, F2, D3, E2 };
            int[][] chords =
            {
                new[] { A3, C4, E4 },
                new[] { A3, C4, F4 },
                new[] { A3, D4, F4 },
                new[] { G3, B3, E4 }
            };
            int[][] bells =
            {
                new[] { E5, A5 }, new[] { C6, B5 },
                new[] { F5, A5 }, new[] { C6, A5 },
                new[] { F5, D5 }, new[] { A5, F5 },
                new[] { G5, E5 }, new[] { B5, E5 }
            };

            for (int bar = 0; bar < score.Bars; bar++)
            {
                int chord = (bar / 2) % 4;
                bool secondHalf = bar >= 8;

                if (bar % 2 == 0)
                {
                    foreach (int note in chords[chord])
                    {
                        score.Add(Instrument.Pad, bar, 0f, 32f, note, 0.06f, 0.5f);
                    }
                }

                score.Add(Instrument.SubBass, bar, 0f, 8f, roots[chord], 0.12f, 0f);
                score.Add(Instrument.SubBass, bar, 8f, 8f, roots[chord], 0.08f, 0f);

                Drums(score, Instrument.Kick, bar, "x.........x.....", 0.42f, 0f);
                Drums(score, Instrument.HatClosed, bar, "..o...o...o...x.", 0.18f, 0.1f);
                if (bar % 8 == 7)
                {
                    // A soft low tom pickup at each phrase end, so the loop's tail is not much
                    // quieter than its downbeat (the seam)
                    score.Add(Instrument.Tom, bar, 14f, 1f, E3, 0.3f, 0.2f);
                    score.Add(Instrument.Tom, bar, 15f, 1f, A2, 0.42f, 0.2f);
                }

                // The odd bars always, and every bar of the second half
                if (secondHalf || bar % 2 == 1)
                {
                    int[] figure = bells[bar % 8];
                    score.Add(Instrument.Bell, bar, 4f, 6f, figure[0], 0.24f, 0.7f);
                    score.Add(Instrument.Bell, bar, 10f, 6f, figure[1], 0.2f, 0.7f);
                }
            }
            return score;
        }

        /// <summary>
        /// 192 BPM, 32 bars: the light show's. "Jingle Bells" (1857, long nobody's), arranged for this
        /// synth in C major: the verse on bells over an oom-pah of bass and plucked chords, then the
        /// chorus on the lead with the bells above it and a small drum kit, and sleigh bells all along.
        /// Where the tune has its one chord off the white keys (D major) this has D minor.
        /// </summary>
        private static Score Carol(int sampleRate)
        {
            var score = new Score(192, 32, sampleRate)
            {
                Peak = 0.66f,
                Drive = 0.95f,
                EchoSteps = 4f,
                EchoFeedback = 0.25f,
                EchoMix = 0.35f,
                ReverbSeconds = 1.8f,
                ReverbMix = 0.6f
            };

            // (note, length in sixteenths): sixteen bars of verse, sixteen of chorus
            (int note, int steps)[][] tune =
            {
                new[] { (G4, 4), (E5, 4), (D5, 4), (C5, 4) }, new[] { (G4, 12), (G4, 2), (G4, 2) },
                new[] { (G4, 4), (E5, 4), (D5, 4), (C5, 4) }, new[] { (A4, 14), (Rest, 2) },
                new[] { (A4, 4), (F5, 4), (E5, 4), (D5, 4) }, new[] { (B4, 14), (Rest, 2) },
                new[] { (G5, 4), (G5, 4), (F5, 4), (D5, 4) }, new[] { (E5, 14), (Rest, 2) },
                new[] { (G4, 4), (E5, 4), (D5, 4), (C5, 4) }, new[] { (G4, 14), (Rest, 2) },
                new[] { (G4, 4), (E5, 4), (D5, 4), (C5, 4) }, new[] { (A4, 12), (A4, 4) },
                new[] { (A4, 4), (F5, 4), (E5, 4), (D5, 4) }, new[] { (G5, 4), (G5, 4), (G5, 4), (G5, 4) },
                new[] { (A5, 4), (G5, 4), (F5, 4), (D5, 4) }, new[] { (C5, 8), (G5, 8) },

                new[] { (E5, 4), (E5, 4), (E5, 8) }, new[] { (E5, 4), (E5, 4), (E5, 8) },
                new[] { (E5, 4), (G5, 4), (C5, 6), (D5, 2) }, new[] { (E5, 14), (Rest, 2) },
                new[] { (F5, 4), (F5, 4), (F5, 6), (F5, 2) }, new[] { (F5, 4), (E5, 4), (E5, 4), (E5, 2), (E5, 2) },
                new[] { (E5, 4), (D5, 4), (D5, 4), (E5, 4) }, new[] { (D5, 8), (G5, 8) },
                new[] { (E5, 4), (E5, 4), (E5, 8) }, new[] { (E5, 4), (E5, 4), (E5, 8) },
                new[] { (E5, 4), (G5, 4), (C5, 6), (D5, 2) }, new[] { (E5, 14), (Rest, 2) },
                new[] { (F5, 4), (F5, 4), (F5, 6), (F5, 2) }, new[] { (F5, 4), (E5, 4), (E5, 4), (E5, 2), (E5, 2) },
                new[] { (G5, 4), (G5, 4), (F5, 4), (D5, 4) }, new[] { (C5, 12), (Rest, 4) }
            };

            // A chord a bar: C, F, G, D minor. Its bass and the fifth the bass steps to, and the chord plucked between them
            const string harmony = "CCCFDGGCCCCFDGGC" + "CCCCFCDGCCCCFCGC";
            const string names = "CFGD";
            int[] roots = { C3, F2, G2, D3 }, fifths = { G2, C3, D3, A2 };
            int[][] chords = { new[] { G3, C4, E4 }, new[] { A3, C4, F4 }, new[] { G3, B3, D4 }, new[] { A3, D4, F4 } };

            for (int bar = 0; bar < score.Bars; bar++)
            {
                int chord = names.IndexOf(harmony[bar]);
                bool chorus = bar >= 16, fill = bar % 8 == 7;

                // Oom on 1 and 3, pah on 2 and 4
                score.Add(Instrument.SubBass, bar, 0f, 3.5f, roots[chord], 0.2f, 0f);
                score.Add(Instrument.SubBass, bar, 8f, 3.5f, fifths[chord], 0.17f, 0f);
                foreach (int note in chords[chord])
                {
                    score.Add(Instrument.Pluck, bar, 4f, 3f, note, 0.13f, 0.4f);
                    score.Add(Instrument.Pluck, bar, 12f, 3f, note, 0.13f, 0.4f);
                }

                // The sleigh bells: a shake on every beat with a lighter one between
                Drums(score, Instrument.HatOpen, bar, "x...x...x...x...", 0.1f, 0.2f);
                Drums(score, Instrument.HatClosed, bar, "x.o.x.o.x.o.x.o.", 0.2f, 0.15f);

                if (chorus)
                {
                    Drums(score, Instrument.Kick, bar, "x.......x.......", 0.42f, 0f);
                    Drums(score, Instrument.Snare, bar, fill ? "....x.......x.x." : "....x.......x...", 0.2f, 0.15f);
                    Melody(score, Instrument.Lead, bar, tune[bar], 0.13f, 0.4f);
                    Melody(score, Instrument.Bell, bar, tune[bar], 0.24f, 0.5f);
                }
                else
                {
                    if (bar >= 8) Drums(score, Instrument.Kick, bar, "x.......x.......", 0.3f, 0f);
                    Melody(score, Instrument.Bell, bar, tune[bar], 0.34f, 0.5f);
                }
            }

            // Back up to the verse's first note over the chorus's held last one
            score.Add(Instrument.Bell, score.Bars - 1, 8f, 4f, E5, 0.22f, 0.5f);
            score.Add(Instrument.Bell, score.Bars - 1, 12f, 4f, G5, 0.26f, 0.5f);
            // Two soft toms turn it over, so that the loop's tail is not much quieter than its downbeat (the seam)
            score.Add(Instrument.Tom, score.Bars - 1, 14f, 1f, D3, 0.3f, 0.15f);
            score.Add(Instrument.Tom, score.Bars - 1, 15f, 1f, G2, 0.42f, 0.15f);
            return score;
        }

        #endregion

        #region Notation helpers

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

        #endregion
    }
}
