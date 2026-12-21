namespace Shredsquatch.Player
{
    /// <summary>Why a deep carve let go (SnowboardPhysics.LastCarveEnd, OnDeepCarveEnd).</summary>
    public enum CarveEnd
    {
        /// <summary>No deep carve has ended yet.</summary>
        None = 0,
        /// <summary>The stick pushed hard the other way for long enough: the effort it takes to come out.</summary>
        CounterSteer = 1,
        /// <summary>The board turned as far as it goes across the slope.</summary>
        Pinned = 2,
        /// <summary>The rider braked out of it.</summary>
        Brake = 3,
        /// <summary>Too slow to hold an edge.</summary>
        Slow = 4,
        /// <summary>Bare ice: the edge will not bite.</summary>
        Ice = 5,
        /// <summary>The board left the snow.</summary>
        Air = 6,
        /// <summary>Ended from outside: a crash, a grind, a relocation or a reset.</summary>
        Cancelled = 7
    }

    /// <summary>
    /// The deep carve on the bumpers and the pull of a hard ordinary carve: when one latches, how
    /// it arcs on its own, what it takes to come out. Engine-free. Workstream C owns this file and
    /// adds the rules; until then it holds only CarveEnd.
    /// </summary>
    public static class CarveRules
    {
    }
}
