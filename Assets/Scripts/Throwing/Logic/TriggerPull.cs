using System;

namespace Shredsquatch.Throwing
{
    /// <summary>
    /// The right trigger as the toy soldier's: past PelletOn it keeps the pellets firing until the
    /// pull falls under PelletOff, and how far it is pulled sets how fast they go. (Snowballs go by
    /// ThrowCharge.) Engine-free.
    /// </summary>
    public sealed class TriggerPull
    {
        /// <summary>A pull at or under this is strength 0.</summary>
        public const float LightPull = 0.2f;
        /// <summary>A pull at or over this is strength 1.</summary>
        public const float FullPull = 0.95f;
        /// <summary>The pellets come on past this pull...</summary>
        public const float PelletOn = 0.3f;
        /// <summary>...and stay on until it falls under this.</summary>
        public const float PelletOff = 0.25f;

        /// <summary>True while the pull holds toy pellets firing (on past PelletOn, off under PelletOff).</summary>
        public bool PelletsHeld { get; private set; }

        /// <summary>The strength of a pull: 0 at LightPull or less, 1 at FullPull or more, in a straight line between.</summary>
        public static float Strength(float pull)
        {
            if (float.IsNaN(pull)) return 0f;
            return Math.Clamp((pull - LightPull) / (FullPull - LightPull), 0f, 1f);
        }

        /// <summary>This frame's pull, 0 let go to 1 fully pulled (the highest it reached since the last frame).</summary>
        public void Step(float pull)
        {
            PelletsHeld = PelletsHeld ? pull >= PelletOff : pull > PelletOn;
        }

        /// <summary>The pellets stop (a pause, the rider switched off); a pull still held starts them again.</summary>
        public void Reset() => PelletsHeld = false;
    }
}
