namespace Shredsquatch.Sasquatch
{
    /// <summary>Where the chase is: no Sasquatch yet, one hunting the rider, or none between one and the next.</summary>
    public enum ChasePhase
    {
        /// <summary>Before the run's first Sasquatch spawns.</summary>
        Waiting = 0,
        /// <summary>A Sasquatch is on the rider's trail.</summary>
        Hunting = 1,
        /// <summary>The last one was escaped or gave up; the next comes after a minute or two.</summary>
        Gone = 2
    }

    /// <summary>A turn in the chase, raised through ChaseEvents.</summary>
    public enum ChaseMoment
    {
        /// <summary>None.</summary>
        None = 0,
        /// <summary>The rider got 1000 m clear: the Sasquatch is gone and the escape is paid.</summary>
        Escaped = 1,
        /// <summary>The rider stayed out of its reach for 10 minutes: it gave up, and that is paid.</summary>
        GaveUp = 2,
        /// <summary>A faster Sasquatch came after a gone spell.</summary>
        Respawned = 3,
        /// <summary>The run's first Sasquatch appeared.</summary>
        Spawned = 4
    }
}
