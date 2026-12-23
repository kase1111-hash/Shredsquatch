namespace Shredsquatch.Sasquatch
{
    /// <summary>Where the chase is: no Sasquatch yet, one hunting the rider, or none between one and the next.</summary>
    public enum ChasePhase
    {
        /// <summary>Before the run's first Sasquatch spawns.</summary>
        Waiting = 0,
        /// <summary>A Sasquatch is on the rider's trail.</summary>
        Hunting = 1,
        /// <summary>The last one was escaped or gave up; the next comes a minute after a give-up, and a minute or two after an escape (on Hard, half that).</summary>
        Gone = 2
    }

    /// <summary>A turn in the chase, raised through ChaseEvents.</summary>
    public enum ChaseMoment
    {
        /// <summary>None.</summary>
        None = 0,
        /// <summary>The rider got 1000 m clear: the Sasquatch is gone and the escape is paid.</summary>
        Escaped = 1,
        /// <summary>The rider stayed out of its reach for 10 minutes: it gave up, and that is paid. Never on Hard.</summary>
        GaveUp = 2,
        /// <summary>A faster Sasquatch came after a gone spell.</summary>
        Respawned = 3,
        /// <summary>The run's first Sasquatch appeared.</summary>
        Spawned = 4,
        /// <summary>The rider passed another 10 km (ChaseRules.KmPerStep): any Sasquatch is faster from here, and that is paid. Raised by SweatBonus, with or without a Sasquatch about.</summary>
        SteppedUp = 5
    }

    /// <summary>
    /// The chase's cycle for one run: the first Sasquatch, then escape or give-up, a pause, a faster
    /// one, and so on. Plain state, ticked by SasquatchAI while it is hunting and by SasquatchClock
    /// while it is gone. The same seed and the same ticks give the same cycle.
    /// </summary>
    public sealed class ChaseCycle
    {
        private readonly int _seed;
        private readonly ChaseTuning _tuning;

        /// <summary>A run's cycle for its seed and its difficulty's numbers (Normal's when none are given).</summary>
        public ChaseCycle(int seed, ChaseTuning tuning = null)
        {
            _seed = seed;
            _tuning = tuning ?? ChaseTuning.Normal;
            StartGap = _tuning.FirstGap;
        }

        public ChasePhase Phase { get; private set; }

        /// <summary>0 for the run's first Sasquatch, +1 for each one since.</summary>
        public int Generation { get; private set; }

        public int Escapes { get; private set; }
        public int GiveUps { get; private set; }

        /// <summary>Sasquatches lost this run (escaped or gave up).</summary>
        public int Lost => Escapes + GiveUps;

        /// <summary>Seconds the current Sasquatch has hunted (0 while not hunting).</summary>
        public float HuntSeconds { get; private set; }

        /// <summary>Seconds since the last was lost (0 while not gone).</summary>
        public float GoneSeconds { get; private set; }

        /// <summary>Seconds the current gone spell lasts.</summary>
        public float RespawnDelay { get; private set; }

        /// <summary>Course gap (m) the next or current Sasquatch starts at.</summary>
        public float StartGap { get; private set; }

        /// <summary>Points the last Escaped or GaveUp moment paid.</summary>
        public int LastPoints { get; private set; }

        /// <summary>Back to Waiting, generation 0, nothing lost.</summary>
        public void Reset()
        {
            Phase = ChasePhase.Waiting;
            Generation = 0; Escapes = 0; GiveUps = 0;
            HuntSeconds = 0f; GoneSeconds = 0f; RespawnDelay = 0f; LastPoints = 0;
            StartGap = _tuning.FirstGap;
        }

        /// <summary>The first Sasquatch is out (Waiting to Hunting). No effect in any other phase.</summary>
        public bool Begin()
        {
            if (Phase != ChasePhase.Waiting) return false;
            Phase = ChasePhase.Hunting;
            HuntSeconds = 0f;
            StartGap = _tuning.FirstGap;
            return true;
        }

        /// <summary>
        /// One frame. gap: the course gap (m); riderDown: tumbling, settling or getting up. While
        /// Hunting: past EscapeGap it is Escaped; after the tuning's GiveUpSeconds, with the rider up and the gap
        /// from RedZone to GiveUpGap, it GaveUp. While Gone: after RespawnDelay it is Respawned (one
        /// generation on, StartGap set). dt of 0 or less, or NaN, changes nothing.
        /// </summary>
        public ChaseMoment Tick(float dt, float gap, bool riderDown)
        {
            if (!(dt > 0f)) return ChaseMoment.None;
            switch (Phase)
            {
                case ChasePhase.Hunting:
                    HuntSeconds += dt;
                    if (gap > ChaseRules.EscapeGap)
                    {
                        Escapes++;
                        LastPoints = ChaseRules.EscapeScore(Generation);
                        GoAway(ChaseMoment.Escaped);
                        return ChaseMoment.Escaped;
                    }
                    if (HuntSeconds >= _tuning.GiveUpSeconds && !riderDown
                        && gap >= ChaseRules.RedZone && gap <= ChaseRules.GiveUpGap)
                    {
                        GiveUps++;
                        LastPoints = ChaseRules.GiveUpScore(Generation);
                        GoAway(ChaseMoment.GaveUp);
                        return ChaseMoment.GaveUp;
                    }
                    return ChaseMoment.None;
                case ChasePhase.Gone:
                    GoneSeconds += dt;
                    // never while the rider is down: the next one waits for them to be riding
                    if (GoneSeconds < RespawnDelay || riderDown) return ChaseMoment.None;
                    Phase = ChasePhase.Hunting;
                    Generation++;
                    HuntSeconds = 0f; GoneSeconds = 0f;
                    return ChaseMoment.Respawned;
                default:
                    return ChaseMoment.None;
            }
        }

        // A rider who outlasted it gets the same short break every time; one who got away rolls for it
        private void GoAway(ChaseMoment why)
        {
            Phase = ChasePhase.Gone;
            HuntSeconds = 0f; GoneSeconds = 0f;
            RespawnDelay = why == ChaseMoment.GaveUp ? _tuning.GiveUpRest : ChaseRules.RespawnDelay(_seed, Lost, _tuning);
            StartGap = ChaseRules.RespawnGap(_seed, Lost, _tuning);
        }
    }
}
