using Shredsquatch.Core;

namespace Shredsquatch.Rendering
{
    /// <summary>
    /// The time of day a run has reached: the phase at the furthest it has come. The run's
    /// distance can go back (a recovery puts the rider back up the slope, a test or a staged shot
    /// moves them) but the day never goes back with it, so what follows the day (the music, the
    /// phase banners) does not switch back and forth across a boundary.
    /// </summary>
    public sealed class DayProgress
    {
        /// <summary>The furthest the run has come, km.</summary>
        public float FurthestKm { get; private set; }

        /// <summary>DayCycle.PhasesBegunAt(FurthestKm).</summary>
        public int PhasesBegun { get; private set; }

        /// <summary>The time of day at the furthest point.</summary>
        public TimeOfDay Phase => DayCycle.PhaseAt(FurthestKm);

        /// <summary>The day at the furthest point: 1 for the first.</summary>
        public int Day => DayCycle.DayAt(FurthestKm);

        /// <summary>Back at the start line: the first dawn.</summary>
        public void Reset()
        {
            FurthestKm = 0f;
            PhasesBegun = 0;
        }

        /// <summary>
        /// The run is at a distance (km). Further than ever before moves the furthest point on;
        /// anything else changes nothing. True when that begins a new phase.
        /// </summary>
        public bool Reach(float distanceKm)
        {
            if (!(distanceKm > FurthestKm) || float.IsInfinity(distanceKm)) return false;

            FurthestKm = distanceKm;
            int begun = DayCycle.PhasesBegunAt(distanceKm);
            if (begun == PhasesBegun) return false;

            PhasesBegun = begun;
            return true;
        }
    }
}
