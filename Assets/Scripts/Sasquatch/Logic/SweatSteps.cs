using System;
using Shredsquatch.Core;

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

        /// <summary>
        /// A kept run is ridden on: the steps it was paid for are passed. By the payments, not by the distance:
        /// the rider may be put down a little before the mark, or have come over it as the run was cut off.
        /// </summary>
        public void Restore(KeptRun run)
        {
            const int sweat = (int)ScoreSource.Sweat;
            Passed = run.Times != null && run.Times.Length > sweat
                ? Math.Max(0, run.Times[sweat])
                : ChaseRules.Step((float)(run.Metres / 1000.0));
        }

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
