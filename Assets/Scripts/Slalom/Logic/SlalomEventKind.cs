namespace Shredsquatch.Slalom
{
    /// <summary>What a SlalomJudge step saw.</summary>
    public enum SlalomEventKind
    {
        /// <summary>The rider crossed the start line.</summary>
        Started = 0,
        /// <summary>A gate was ridden through on its side (Points: its pay).</summary>
        GatePassed = 1,
        /// <summary>A gate was missed.</summary>
        GateMissed = 2,
        /// <summary>The finish line was crossed (the judge's Result holds the score).</summary>
        Finished = 3,
        /// <summary>The rider left the course: wide, back uphill or moved away.</summary>
        Abandoned = 4
    }
}
