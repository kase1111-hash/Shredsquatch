using System;

namespace Shredsquatch.Audio.Synth
{
    /// <summary>
    /// Renders one music loop incrementally so the caller can spread the work over frames:
    /// call <see cref="Step"/> until it returns true, then read <see cref="Samples"/>.
    /// The result depends only on the track, never on how the work was sliced.
    /// </summary>
    public sealed class MusicRenderer
    {
        /// <summary>Sample rate of <see cref="Samples"/>. Half the effects' rate: the music has nothing above 11 kHz to lose.</summary>
        public const int SampleRate = 22050;

        // One unit of Step budget is one short note, or this many samples of a longer note
        // or of a post-processing pass
        private const int WorkUnit = 4096;

        // Passes over the whole loop after the notes: effects, master, level
        private const int LoopPasses = 3;

        // How much of the loop's end is played into the echo and reverb before the pass that
        // is kept. Their tails are inaudible long before this, so it is as good as a full pass.
        private const float EffectsWarmupSeconds = 6f;

        private const float SubsonicHz = 25f;

        private enum Stage
        {
            Notes,
            EffectsWarmup,
            Effects,
            Master,
            Level,
            Done
        }

        private readonly Score _score;
        private readonly float[] _mix;
        private readonly long _unitsTotal;
        private readonly int _warmupStart;

        // Working state, released once the stage that needs it has run
        private float[] _send;
        private float[] _scratch;
        private Echo _echo;
        private Reverb _reverb;
        private OnePole _subsonic;

        private Stage _stage;
        private int _cursor;
        private long _unitsDone;
        private float _masterGain;
        private float _peak;
        private double _sum;
        private float _min;
        private float _max;

        /// <summary>Builds the track's note list (cheap); no audio is rendered until <see cref="Step"/>.</summary>
        public MusicRenderer(MusicTrack track)
        {
            _score = MusicScores.Build(track, SampleRate);
            TotalSamples = _score.TotalSamples;
            _mix = new float[TotalSamples];
            _send = new float[TotalSamples];

            int longest = 0;
            long units = 0;
            for (int i = 0; i < _score.Notes.Count; i++)
            {
                int length = MusicVoices.Length(_score.Notes[i], SampleRate);
                longest = Math.Max(longest, length);
                units += NoteCost(length);
            }
            _scratch = new float[longest];
            _warmupStart = Math.Max(0, TotalSamples - (int)(EffectsWarmupSeconds * SampleRate));
            _unitsTotal = units + PassCost(TotalSamples - _warmupStart) + LoopPasses * (long)PassCost(TotalSamples);

            _echo = new Echo(_score.StepToSamples(_score.EchoSteps), _score.EchoFeedback, 3000f, SampleRate);
            _reverb = new Reverb(SampleRate, _score.ReverbSeconds, 4000f);
            _subsonic = new OnePole(SubsonicHz, SampleRate);
        }

        /// <summary>Length of the loop: exactly bars * 4 * 60 / bpm seconds, rounded to a sample.</summary>
        public int TotalSamples { get; }

        /// <summary>
        /// Every pitch a track plays, as MIDI note numbers, lowest first, each once; the drums
        /// that have no pitch are left out. Builds the note list only (cheap, no audio), for the
        /// tests that keep the tracks in one key.
        /// </summary>
        public static int[] Pitches(MusicTrack track)
        {
            Score score = MusicScores.Build(track, SampleRate);
            var pitches = new System.Collections.Generic.SortedSet<int>();
            foreach (NoteEvent note in score.Notes)
            {
                if (note.Pitch > 0f) pitches.Add((int)Math.Round(note.Pitch));
            }
            var result = new int[pitches.Count];
            pitches.CopyTo(result);
            return result;
        }

        /// <summary>Fraction of the work done, 0..1.</summary>
        public float Progress
        {
            get { return IsDone ? 1f : Math.Min(0.999f, (float)_unitsDone / _unitsTotal); }
        }

        /// <summary>True once <see cref="Samples"/> holds the finished loop.</summary>
        public bool IsDone
        {
            get { return _stage == Stage.Done; }
        }

        /// <summary>The finished seamless loop, mono, in [-1, 1]. Null until <see cref="IsDone"/>.</summary>
        public float[] Samples
        {
            get { return IsDone ? _mix : null; }
        }

        /// <summary>
        /// Does a bounded slice of work: about <paramref name="budget"/> note renders, or the
        /// same amount of a post-processing pass. Returns <see cref="IsDone"/>.
        /// </summary>
        public bool Step(int budget)
        {
            int units = Math.Max(1, budget);
            switch (_stage)
            {
                case Stage.Notes:
                    RenderNotes(units);
                    break;
                case Stage.EffectsWarmup:
                case Stage.Effects:
                    RunEffects(units);
                    break;
                case Stage.Master:
                    RunMaster(units);
                    break;
                case Stage.Level:
                    RunLevel(units);
                    break;
            }
            return IsDone;
        }

        private static int NoteCost(int length)
        {
            return 1 + length / WorkUnit;
        }

        private static int PassCost(int samples)
        {
            return (samples + WorkUnit - 1) / WorkUnit;
        }

        private void RenderNotes(int units)
        {
            int total = TotalSamples;
            while (units > 0 && _cursor < _score.Notes.Count)
            {
                NoteEvent note = _score.Notes[_cursor++];
                int length = MusicVoices.Render(note, _scratch, SampleRate);

                // Anything that rings past the end of the loop wraps into its start; that is
                // what makes the repeat seamless
                int position = note.Start;
                float send = note.Send;
                for (int i = 0; i < length; i++)
                {
                    float value = _scratch[i] * note.Level;
                    _mix[position] += value;
                    _send[position] += value * send;
                    if (++position == total) position = 0;
                }

                int cost = NoteCost(length);
                units -= cost;
                _unitsDone += cost;
            }

            if (_cursor == _score.Notes.Count)
            {
                Advance(Stage.EffectsWarmup);
                _cursor = _warmupStart;
            }
        }

        /// <summary>
        /// Echo and reverb over the send bus. The warm-up pass plays only the end of the loop
        /// into the delay lines, so the pass that is kept starts with those tails already ringing.
        /// </summary>
        private void RunEffects(int units)
        {
            bool keep = _stage == Stage.Effects;
            int end = Math.Min(TotalSamples, _cursor + units * WorkUnit);
            for (int i = _cursor; i < end; i++)
            {
                float send = _send[i];
                float echo = _echo.Process(send);
                float reverb = _reverb.Process(send + echo);
                if (!keep) continue;

                float value = _mix[i] + echo * _score.EchoMix + reverb * _score.ReverbMix;
                _mix[i] = value;
                _peak = Math.Max(_peak, Math.Abs(value));
            }

            _unitsDone += PassCost(end - _cursor);
            _cursor = end;
            if (_cursor < TotalSamples) return;

            if (!keep)
            {
                Advance(Stage.Effects);
                return;
            }

            // The effects are finished; drop them and warm the subsonic filter on the loop's tail
            _send = null;
            _scratch = null;
            _echo = null;
            _reverb = null;
            for (int i = Math.Max(0, TotalSamples - SampleRate / 4); i < TotalSamples; i++)
            {
                _subsonic.HighPass(_mix[i]);
            }

            // Scale the mix so its loudest sample meets the clipper at the score's drive level:
            // the amount of clipping then stays put however the arrangement is rebalanced
            _masterGain = _peak > 0f ? _score.Drive / _peak : 1f;
            _min = float.MaxValue;
            _max = float.MinValue;
            _sum = 0.0;
            Advance(Stage.Master);
        }

        /// <summary>Subsonic filter, then the soft clipper that rounds off the loudest peaks.</summary>
        private void RunMaster(int units)
        {
            int end = Math.Min(TotalSamples, _cursor + units * WorkUnit);
            for (int i = _cursor; i < end; i++)
            {
                float value = Dsp.SoftClip(_subsonic.HighPass(_mix[i]) * _masterGain);
                _mix[i] = value;
                _sum += value;
                if (value < _min) _min = value;
                if (value > _max) _max = value;
            }

            _unitsDone += PassCost(end - _cursor);
            _cursor = end;
            if (_cursor == TotalSamples) Advance(Stage.Level);
        }

        /// <summary>Removes the mean (the clipper can leave one) and sets the final peak.</summary>
        private void RunLevel(int units)
        {
            float mean = (float)(_sum / TotalSamples);
            float peak = Math.Max(_max - mean, mean - _min);
            float gain = peak > 0f ? _score.Peak / peak : 0f;

            int end = Math.Min(TotalSamples, _cursor + units * WorkUnit);
            for (int i = _cursor; i < end; i++)
            {
                _mix[i] = (_mix[i] - mean) * gain;
            }

            _unitsDone += PassCost(end - _cursor);
            _cursor = end;
            if (_cursor == TotalSamples) Advance(Stage.Done);
        }

        private void Advance(Stage next)
        {
            _stage = next;
            _cursor = 0;
        }
    }
}
