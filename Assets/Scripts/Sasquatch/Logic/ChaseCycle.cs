using System;
using Shredsquatch.Core;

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

        /// <summary>Seconds the current Sasquatch has hunted (0 while not hunting), but for those on a leash: they do not tire it.</summary>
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
        /// generation on, StartGap set). dt of 0 or less, or NaN, changes nothing. leashed: it holds back this frame
        /// (ChaseRules.Leashed), and does not tire, or whoever just rides along would be paid for outlasting it.
        /// </summary>
        public ChaseMoment Tick(float dt, float gap, bool riderDown, bool leashed = false)
        {
            if (!(dt > 0f)) return ChaseMoment.None;
            switch (Phase)
            {
                case ChasePhase.Hunting:
                    if (!leashed) HuntSeconds += dt;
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

        /// <summary>Write down how the chase stands; gap: the one hunting is this far behind the rider (m).</summary>
        public void Keep(KeptRun run, float gap)
        {
            run.Hunted = Phase != ChasePhase.Waiting;
            run.HuntActive = Phase == ChasePhase.Hunting;
            run.HuntGap = gap;
            run.HuntGeneration = Generation;
            run.HuntEscapes = Escapes;
            run.HuntGiveUps = GiveUps;
            run.HuntSeconds = HuntSeconds;
            run.GoneSeconds = GoneSeconds;
            run.RespawnDelay = RespawnDelay;
        }

        /// <summary>
        /// Take a kept run's chase up where it was: the same one on the hunt with its patience as far gone, or the
        /// rest of the wait for the next one. What was paid for the ones before is not paid again.
        /// </summary>
        public void Restore(KeptRun run)
        {
            Reset();
            if (!run.Hunted) return;

            Generation = Math.Max(0, run.HuntGeneration);
            Escapes = Math.Max(0, run.HuntEscapes);
            GiveUps = Math.Max(0, run.HuntGiveUps);
            if (run.HuntActive)
            {
                Phase = ChasePhase.Hunting;
                HuntSeconds = Seconds(run.HuntSeconds);
                StartGap = RideOnGap(run.HuntGap, _tuning);
                return;
            }

            Phase = ChasePhase.Gone;
            GoneSeconds = Seconds(run.GoneSeconds);
            RespawnDelay = run.RespawnDelay > 0f && run.RespawnDelay <= LongestRest
                ? run.RespawnDelay
                : ChaseRules.RespawnDelay(_seed, Lost, _tuning);
            StartGap = ChaseRules.RespawnGap(_seed, Lost, _tuning);
        }

        /// <summary>
        /// How far behind (m) one that was on the hunt comes on again as the run is ridden on: where it was, but no
        /// nearer than it is after the lodge, for the rider starts anew, and not so far off that it is escaped.
        /// </summary>
        public static float RideOnGap(float kept, ChaseTuning tuning)
        {
            if (!(kept > tuning.LodgeMinGap)) return tuning.LodgeMinGap;
            return kept < ChaseRules.EscapeGap ? kept : ChaseRules.EscapeGap;
        }

        // s: no break between two is anywhere near this long
        private const float LongestRest = 3600f;

        private static float Seconds(float kept) => kept > 0f && !float.IsInfinity(kept) ? kept : 0f;
    }
}
