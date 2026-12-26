using System;

namespace Shredsquatch.UI
{
    /// <summary>What the pop-up has just come to: what to write on it, and whether to show it.</summary>
    public enum UnlockStep { None, Shown, Turned, Hidden }

    /// <summary>
    /// The unlock pop-up's timing. It slides in from its own edge with the achievement on it, turns over once to
    /// how many there are and which is next, and slides out: about five seconds, and between those moves nothing
    /// on it moves. With another one waiting it turns over to that instead, so a handful in a row stays short.
    /// </summary>
    public sealed class UnlockPopup
    {
        public const float SlideInSeconds = 0.34f, SlideOutSeconds = 0.26f, TurnSeconds = 0.24f;
        public const float ReadSeconds = 2.2f, NextSeconds = 2.4f, HurriedSeconds = 1.5f;

        /// <summary>The medal's little jump as it lands, and the gleam that crosses it after.</summary>
        private const float PunchSeconds = 0.4f, GlintFrom = 0.45f, GlintSeconds = 0.5f;

        private enum Phase { Off, In, Read, Turn, Out }

        private Phase _phase;
        private float _time;
        private float _sinceShown;
        private int _waiting;
        private bool _onNext;       // the goal's side is up
        private bool _toNext;       // ...and that is what it is turning to
        private bool _written;      // this turn's new words are on it

        public bool Visible => _phase != Phase.Off;

        /// <summary>The side with the next goal is up.</summary>
        public bool ShowsNext => _onNext;

        /// <summary>How far in from its edge it is: 0 out of sight, 1 in its place, a little more as it lands.</summary>
        public float Slide { get; private set; }

        /// <summary>Its height as it turns over, 0 to 1.</summary>
        public float Turn { get; private set; } = 1f;

        /// <summary>The medal's scale.</summary>
        public float Medal { get; private set; } = 1f;

        /// <summary>How far the gleam is across the medal, 0 to 1; outside that there is none.</summary>
        public float Glint { get; private set; } = -1f;

        /// <summary>One more to show.</summary>
        public void Add()
        {
            _waiting++;
        }

        public void Clear()
        {
            _phase = Phase.Off;
            _waiting = 0;
            _onNext = _toNext = false;
            Slide = 0f;
            Turn = 1f;
            Medal = 1f;
            Glint = -1f;
        }

        public UnlockStep Update(float dt)
        {
            if (_phase == Phase.Off)
            {
                if (_waiting == 0) return UnlockStep.None;
                Begin(Phase.In);
                Slide = 0f;
                Turn = 1f;
                return Show();
            }

            _time += dt;
            _sinceShown += dt;
            Gleam();
            switch (_phase)
            {
                case Phase.In:
                    Slide = Landing(_time / SlideInSeconds);
                    if (_time >= SlideInSeconds) Begin(Phase.Read);
                    break;

                case Phase.Read:
                    Slide = 1f;
                    if (_waiting > 0 && _time >= HurriedSeconds) TurnTo(false);
                    else if (_time >= (_onNext ? NextSeconds : ReadSeconds))
                    {
                        if (_onNext) Begin(Phase.Out);
                        else TurnTo(true);
                    }
                    break;

                case Phase.Turn:
                {
                    float t = Math.Min(_time / TurnSeconds, 1f);
                    Turn = Math.Abs(1f - 2f * t);
                    UnlockStep step = UnlockStep.None;
                    if (!_written && t >= 0.5f)
                    {
                        _written = true;
                        _onNext = _toNext;
                        step = _toNext ? UnlockStep.Turned : Show();
                    }
                    if (t >= 1f)
                    {
                        Turn = 1f;
                        Begin(Phase.Read);
                    }
                    return step;
                }

                case Phase.Out:
                {
                    float t = Math.Min(_time / SlideOutSeconds, 1f);
                    Slide = 1f - t * t;
                    if (t < 1f) break;
                    _onNext = false;
                    _phase = Phase.Off;
                    return UnlockStep.Hidden;
                }
            }
            return UnlockStep.None;
        }

        private UnlockStep Show()
        {
            _waiting--;
            _onNext = false;
            _sinceShown = 0f;
            Gleam();
            return UnlockStep.Shown;
        }

        private void TurnTo(bool next)
        {
            _toNext = next;
            _written = false;
            Begin(Phase.Turn);
        }

        private void Begin(Phase phase)
        {
            _phase = phase;
            _time = 0f;
        }

        private void Gleam()
        {
            float t = _sinceShown / PunchSeconds;
            Medal = t < 1f ? 1f + 0.16f * MathF.Sin(MathF.PI * t) : 1f;
            float g = (_sinceShown - GlintFrom) / GlintSeconds;
            Glint = g >= 0f && g < 1f ? g : -1f;
        }

        /// <summary>Fast, a little past its place, and back.</summary>
        private static float Landing(float t)
        {
            if (t >= 1f) return 1f;
            float u = t - 1f;
            return 1f + 1.9f * u * u * u + 0.9f * u * u;
        }
    }
}
