namespace Shredsquatch.Slalom
{
    /// <summary>Where a SlalomJudge is with its course.</summary>
    public enum SlalomState
    {
        /// <summary>Armed: waiting for the rider to cross the start line.</summary>
        Idle = 0,
        /// <summary>On the course: gates are being judged.</summary>
        Running = 1,
        /// <summary>The finish line was crossed (Result holds the score).</summary>
        Finished = 2,
        /// <summary>The rider left the course unfinished.</summary>
        Abandoned = 3
    }
}
