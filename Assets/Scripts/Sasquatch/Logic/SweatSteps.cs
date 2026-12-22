namespace Shredsquatch.Sasquatch
{
    /// <summary>
    /// Counts the steps of ten kilometres (ChaseRules.KmPerStep) a run has passed, each of them once:
    /// a rider put several further on in one go passes all of them, and riding back over a mark
    /// passes nothing again.
    /// </summary>
    public sealed class SweatSteps
    {
        /// <summary>The steps passed this run.</summary>
        public int Passed { get; private set; }

        /// <summary>A new run: none passed.</summary>
        public void Reset() { Passed = 0; }

        /// <summary>The steps newly passed at this run distance (km), 0 for nearly every call.</summary>
        public int Pass(float km)
        {
            int step = ChaseRules.Step(km);
            int more = step - Passed;
            if (more <= 0) return 0;
            Passed = step;
            return more;
        }
    }
}
