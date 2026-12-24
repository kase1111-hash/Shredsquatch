using System;

namespace Shredsquatch.Core
{
    // The run that is kept while it is ridden, and what is done with one that was cut off
    public partial class GameManager
    {
        /// <summary>
        /// The run is being written down: whoever holds a part of it outside CurrentRun puts it into the KeptRun.
        /// </summary>
        public event Action<KeptRun> OnRunKept;

        /// <summary>
        /// A kept run is being ridden on: raised once OnRunStarted has reset everyone, the rider stands at the place
        /// and CurrentRun is as it was, in the same frame. Whoever put a part in takes it back out.
        /// </summary>
        public event Action<KeptRun> OnRunContinued;

        /// <summary>The saved progress was replaced (another device's was merged in, at the title): show it again.</summary>
        public event Action OnProgressReplaced;

        /// <summary>
        /// The run that was cut off and can be ridden on, null when there is none. At the title only, from Awake on.
        /// One that cannot be ridden on any more is banked by itself as the game starts, then OnProgressReplaced.
        /// </summary>
        public KeptRun CutOffRun => null;

        /// <summary>Write the run down now, as well as every few seconds. The page calls it as it is hidden. Nothing outside a run.</summary>
        public void KeepRun()
        {
        }

        /// <summary>Ride on from the cut-off run. False when there is none to ride on.</summary>
        public bool ContinueRun() => false;

        /// <summary>
        /// Count the cut-off run as one the rider gave up, as if END RUN had been picked then. StartRun does it for a
        /// new run started from the title. False when there is none.
        /// </summary>
        public bool BankCutOffRun() => false;

        /// <summary>Read the progress and the tapes from the store again, and tell the title. At the title only.</summary>
        public void ReloadProgress()
        {
        }
    }
}
