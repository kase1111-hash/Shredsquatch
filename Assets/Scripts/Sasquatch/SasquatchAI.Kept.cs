using Shredsquatch.Core;

namespace Shredsquatch.Sasquatch
{
    /// <summary>The chase of a run that is kept while it is ridden, and ridden on after it was cut off (KeptRun).</summary>
    public partial class SasquatchAI
    {
        /// <summary>The one on the hunt was after the rider before the run was cut off: no new one has come.</summary>
        public bool IsTheSameAgain { get; private set; }

        private void HandleRunKept(KeptRun run)
        {
            // In a mode it is not in, whatever is after the rider there keeps its own place (AvalancheDirector)
            GameManager gm = GameManager.Instance;
            if (gm != null && !GameModes.HasSasquatch(gm.CurrentMode, gm.CurrentDifficulty)) return;
            _cycle.Keep(run, _gap);
        }

        /// <summary>
        /// A kept run is ridden on and the rider stands at its place: the one that was after them comes on again
        /// from behind, a lost one's successor is as long off as it was, and the run's first is still to come.
        /// It hears of it by itself; whoever makes it for such a run (SceneInitializer) calls this.
        /// </summary>
        public void TakeUp(KeptRun run)
        {
            Begin();
            GameManager gm = GameManager.Instance;
            if (gm == null || _player == null || !run.Hunted || !GameModes.HasSasquatch(gm.CurrentMode, gm.CurrentDifficulty)) return;

            _cycle.Restore(run);
            _hasSpawned = true;
            _gap = _cycle.StartGap;
            if (_cycle.Phase == ChasePhase.Hunting) SpawnAt(_cycle.StartGap, ChaseMoment.None);
        }
    }
}
