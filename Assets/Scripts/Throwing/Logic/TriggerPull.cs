namespace Shredsquatch.Throwing
{
    /// <summary>
    /// Reads the gamepad's right trigger as a throw: a pull past Arm starts one, and it goes when the
    /// pull reaches FullPull, falls Drop below its peak, or holds still for StillTime; its strength
    /// comes from the peak (Strength). Held past PelletOn (until under PelletOff) it holds the
    /// pellets on. Engine-free. Workstream A owns this file: the constants are final, the members
    /// are stubs until it lands (no pull ever throws).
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

        /// <summary>A throw is being pulled.</summary>
        public bool Pulling { get; private set; }

        /// <summary>The pull's peak so far.</summary>
        public float Peak { get; private set; }

        /// <summary>The trigger holds the pellets on (PelletOn/PelletOff hysteresis).</summary>
        public bool PelletsHeld { get; private set; }

        /// <summary>A pull's strength from its peak: clamp01((peak - LightPull) / (FullPull - LightPull)); NaN gives 0. Stub: 0.</summary>
        public static float Strength(float peak)
        {
            return 0f;
        }

        /// <summary>
        /// One frame of the trigger (pull 0-1, NaN counts as 0; dt seconds). True on the frame a
        /// throw goes, with its strength 0-1. Stub: false, strength 0.
        /// </summary>
        public bool Step(float pull, float dt, out float strength)
        {
            strength = 0f;
            return false;
        }

        /// <summary>Clears the pull and the pellets; with waitForRelease the trigger must come back under Rearm first. Stub: does nothing.</summary>
        public void Reset(bool waitForRelease)
        {
        }
    }
}
