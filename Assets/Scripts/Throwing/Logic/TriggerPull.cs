using System;

namespace Shredsquatch.Throwing
{
    /// <summary>
    /// The right trigger as a throw: how hard it is pulled sets how hard the throw goes. A pull
    /// past Arm starts a throw, and it leaves when the pull stops rising: it falls Drop below the
    /// highest it got to, it holds within StillBand for StillTime, or it reaches FullPull. The
    /// throw's strength is that highest pull, from 0 at LightPull or less to 1 at FullPull. After
    /// a throw the trigger has to come back under Rearm before it throws again. Toy pellets are
    /// held instead: past PelletOn they keep firing until the pull falls under PelletOff.
    /// Engine-free.
    /// </summary>
    public sealed class TriggerPull
    {
        /// <summary>A pull past this starts a throw.</summary>
        public const float Arm = 0.1f;
        /// <summary>After a throw, the pull must come back under this before another.</summary>
        public const float Rearm = 0.06f;
        /// <summary>A peak at or under this is strength 0.</summary>
        public const float LightPull = 0.2f;
        /// <summary>A peak at or over this is strength 1, and the throw goes at once.</summary>
        public const float FullPull = 0.95f;
        /// <summary>The throw goes when the pull falls this far below its peak.</summary>
        public const float Drop = 0.05f;
        /// <summary>A rise smaller than this counts as holding still.</summary>
        public const float StillBand = 0.02f;
        /// <summary>Held still this long (s), the throw goes.</summary>
        public const float StillTime = 0.08f;
        /// <summary>The pellets come on past this pull...</summary>
        public const float PelletOn = 0.3f;
        /// <summary>...and stay on until it falls under this.</summary>
        public const float PelletOff = 0.25f;

        private bool _pulling;
        private bool _spent;
        private float _peak;
        private float _stillFrom;
        private float _stillFor;

        /// <summary>True while a pull is under way and has not thrown yet.</summary>
        public bool Pulling => _pulling;

        /// <summary>The highest pull of the throw under way (0 when none).</summary>
        public float Peak => _pulling ? _peak : 0f;

        /// <summary>True while the pull holds toy pellets firing (on past PelletOn, off under PelletOff).</summary>
        public bool PelletsHeld { get; private set; }

        /// <summary>
        /// The strength of a throw whose pull reached peak: 0 at LightPull or less, 1 at FullPull
        /// or more, in a straight line between.
        /// </summary>
        public static float Strength(float peak)
        {
            if (float.IsNaN(peak)) return 0f;
            return Math.Clamp((peak - LightPull) / (FullPull - LightPull), 0f, 1f);
        }

        /// <summary>
        /// Advance by dt seconds with this frame's pull (0 released to 1 fully pulled; the highest
        /// it reached since the last frame, so a flick between two frames still counts). True when
        /// a throw leaves this frame, with its strength (0-1).
        /// </summary>
        public bool Step(float pull, float dt, out float strength)
        {
            strength = 0f;
            float p = float.IsNaN(pull) ? 0f : Math.Clamp(pull, 0f, 1f);
            float step = dt > 0f && !float.IsInfinity(dt) ? dt : 0f;

            PelletsHeld = PelletsHeld ? p >= PelletOff : p > PelletOn;

            if (_spent)
            {
                if (p >= Rearm) return false;
                _spent = false;
            }

            if (!_pulling)
            {
                if (p < Arm) return false;
                _pulling = true;
                _peak = p;
                _stillFrom = p;
                _stillFor = 0f;
            }
            else
            {
                if (p > _peak) _peak = p;
                if (p > _stillFrom + StillBand)
                {
                    _stillFrom = p;
                    _stillFor = 0f;
                }
                else
                {
                    _stillFor += step;
                }
            }

            bool goes = _peak >= FullPull || p <= _peak - Drop || _stillFor >= StillTime;
            if (!goes) return false;

            strength = Strength(_peak);
            _pulling = false;
            _peak = 0f;
            _spent = p >= Rearm;
            return true;
        }

        /// <summary>Forget the pull under way and wait for the trigger to come back first (a new run, a pause).</summary>
        public void Reset(bool waitForRelease)
        {
            _pulling = false;
            _peak = 0f;
            _stillFor = 0f;
            _spent = waitForRelease;
            PelletsHeld = false;
        }
    }
}
