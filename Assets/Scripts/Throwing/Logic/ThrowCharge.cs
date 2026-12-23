using System;

namespace Shredsquatch.Throwing
{
    /// <summary>
    /// How hard a snowball is thrown: pull times time, one rule for the right trigger, the throw key
    /// and the mouse button (a key counts as a trigger pulled all the way). A pull past Arm starts to
    /// charge the throw; it goes when the pull is let go (it falls to LetGo of the furthest it got),
    /// or by itself once it is fully charged. A quick tap is the shortest toss, a full pull held for
    /// ChargeFull seconds the longest throw, and a half pull takes twice as long to get there. After a
    /// throw the trigger has to come back under Rearm before it charges another. A finger on the touch
    /// THROW button charges the same way but only ever goes on the lift (TouchPad), so that holding it
    /// and dragging can take its time to aim. Engine-free.
    /// </summary>
    public sealed class ThrowCharge
    {
        /// <summary>A pull past this starts to charge a throw.</summary>
        public const float Arm = 0.1f;
        /// <summary>After a throw, the pull must come back under this before another.</summary>
        public const float Rearm = 0.06f;
        /// <summary>Pull-seconds (seconds of a full pull) at or under which a throw is the shortest toss: a quick tap.</summary>
        public const float ChargeFrom = 0.12f;
        /// <summary>Pull-seconds for the longest throw. The arm's own reload (ThrowTuning.SnowballInterval), so charging while it reloads costs no throws.</summary>
        public const float ChargeFull = ThrowTuning.SnowballInterval;
        /// <summary>The throw goes when the pull falls to this share of the furthest it got.</summary>
        public const float LetGo = 0.5f;
        /// <summary>A frame counts for at most this long (s), so a hitch does not turn a tap into a long throw.</summary>
        public const float LongestFrame = 0.1f;

        private bool _spent;
        private float _charge;
        private float _peak;

        /// <summary>True while a throw is being charged and has not gone yet.</summary>
        public bool Charging { get; private set; }

        /// <summary>The strength of a throw charged this far (pull-seconds): 0 at ChargeFrom or less, 1 at ChargeFull or more, in a straight line between.</summary>
        public static float Strength(float charge)
        {
            if (float.IsNaN(charge)) return 0f;
            return Math.Clamp((charge - ChargeFrom) / (ChargeFull - ChargeFrom), 0f, 1f);
        }

        /// <summary>A frame's length as it counts towards a charge: none for a bad or stopped clock, at most LongestFrame.</summary>
        public static float Seconds(float dt) => dt > 0f ? Math.Min(dt, LongestFrame) : 0f;

        /// <summary>
        /// Advance by dt seconds with this frame's pull (0 let go to 1 fully pulled; the highest it
        /// reached since the last frame, so a flick between two frames still counts). True when a throw
        /// goes this frame, with its strength (0-1).
        /// </summary>
        public bool Step(float pull, float dt, out float strength)
        {
            strength = 0f;
            float p = float.IsNaN(pull) ? 0f : Math.Clamp(pull, 0f, 1f);

            if (_spent)
            {
                if (p >= Rearm) return false;
                _spent = false;
            }

            if (!Charging)
            {
                if (p < Arm) return false;
                Charging = true;
                _charge = 0f;
                _peak = 0f;
            }

            _peak = Math.Max(_peak, p);
            bool letGo = p <= _peak * LetGo;
            if (!letGo) _charge += p * Seconds(dt);
            if (!letGo && _charge < ChargeFull) return false;

            strength = Strength(_charge);
            Charging = false;
            _spent = p >= Rearm;
            return true;
        }

        /// <summary>Forget the throw being charged; waitForRelease: the trigger must come back first (a pause, the rider switched off).</summary>
        public void Reset(bool waitForRelease)
        {
            Charging = false;
            _spent = waitForRelease;
        }
    }
}
