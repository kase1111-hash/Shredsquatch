using System;

namespace Shredsquatch.UI
{
    /// <summary>
    /// The red round the screen while the Sasquatch is close, and how fast it and the chase panel pulse. With
    /// the calm camera the red is faint and steady. Engine-free.
    /// </summary>
    public static class DangerGlow
    {
        /// <summary>Radians of pulse a second, far and right behind: never quite twice a second.</summary>
        public const float SlowPulse = 4f, FastPulse = 11f;

        /// <summary>The red at its strongest, between two beats and on one, and with the calm camera.</summary>
        public const float Rest = 0.35f, Beat = 0.65f, Calm = 0.25f;

        /// <summary>Radians to go on by a second at a danger from 0 to 1.</summary>
        public static float PulseRate(float danger) => SlowPulse + (FastPulse - SlowPulse) * Share(danger);

        /// <summary>How strong the red is at a danger from 0 to 1. beat: where in the pulse it is, 0 to 1.</summary>
        public static float Alpha(float danger, float beat, bool calm)
        {
            return Share(danger) * (calm ? Calm : Rest + (Beat - Rest) * Share(beat));
        }

        private static float Share(float value) => float.IsNaN(value) ? 0f : Math.Clamp(value, 0f, 1f);
    }
}
