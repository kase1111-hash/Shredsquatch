using Shredsquatch.Core;

namespace Shredsquatch.Rendering
{
    /// <summary>
    /// The banners that announce each new time of day (EnvironmentController shows them), and the
    /// one waiting to be shown. A banner waits while another announcement has the slot (a
    /// section's sign, the Sasquatch), so it never covers one; one that has waited so long it
    /// would be late news is dropped, and a newer phase's takes the place of an older one.
    /// </summary>
    public sealed class PhaseBanners
    {
        /// <summary>Seconds a banner may wait for the slot before it is dropped.</summary>
        public const float MaxWaitSeconds = 8f;

        private PhaseBanner _waiting;
        private bool _hasWaiting;
        private float _since;

        /// <summary>The banner for the start of a phase on a day (1 for the first), with or without the headlamp.</summary>
        public static PhaseBanner For(TimeOfDay phase, int day, bool headlamp)
        {
            switch (phase)
            {
                case TimeOfDay.Midday:
                    return new PhaseBanner("MIDDAY", "The fog lifts. Make it count.", 2.5f);
                case TimeOfDay.Dusk:
                    return new PhaseBanner("DUSK", "The light is going, and so is your view.", 2.5f);
                case TimeOfDay.Night:
                    return new PhaseBanner("NIGHT", headlamp ? "Headlamp on." : "No headlamp yet. Finish this run and it's yours.", 3f);
                default:
                    return new PhaseBanner("DAWN", "Day " + day + ". You rode out the night.", 3f);
            }
        }

        /// <summary>True while a banner is waiting.</summary>
        public bool HasWaiting => _hasWaiting;

        /// <summary>Puts a banner up to be shown (now, in seconds), in place of any still waiting.</summary>
        public void Queue(PhaseBanner banner, float now)
        {
            _waiting = banner;
            _hasWaiting = true;
            _since = now;
        }

        /// <summary>Forgets the waiting banner (a new run, the menu).</summary>
        public void Clear()
        {
            _hasWaiting = false;
        }

        /// <summary>
        /// The banner to show now, if one is waiting and the slot is free (slotBusy false). A
        /// banner that has waited longer than MaxWaitSeconds is dropped instead.
        /// </summary>
        public bool TryTake(bool slotBusy, float now, out PhaseBanner banner)
        {
            banner = default;
            if (!_hasWaiting) return false;

            if (now - _since > MaxWaitSeconds)
            {
                _hasWaiting = false;
                return false;
            }
            if (slotBusy) return false;

            banner = _waiting;
            _hasWaiting = false;
            return true;
        }
    }
}
