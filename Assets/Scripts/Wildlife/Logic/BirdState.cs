namespace Shredsquatch.Wildlife
{
    /// <summary>What a flock of birds is doing.</summary>
    public enum BirdState
    {
        Perched,    // sitting on a tree's crown, waiting
        Bursting,   // flushed: flapping up and away from whatever startled it
        Flown       // gone: the flock is back in the pool, ready for another tree
    }
}
