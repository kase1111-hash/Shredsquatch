using UnityEngine;
using Shredsquatch.Core;

namespace Shredsquatch.Sasquatch
{
    /// <summary>
    /// Pays the rider for every ten kilometres of a run, where the Sasquatch finds another gear
    /// (ChaseRules.KmPerStep, SweatPointsPerStep), and tells the HUD and the sound through
    /// ChaseEvents. It lives apart from the Sasquatch, whose object is switched off between one and
    /// the next: the steps count, and pay, with none about.
    /// </summary>
    public sealed class SweatBonus : MonoBehaviour
    {
        private readonly SweatSteps _steps = new SweatSteps();
        private GameManager _gameManager;
        private SasquatchAI _sasquatch;

        /// <summary>The steps paid this run.</summary>
        public int StepsPassed => _steps.Passed;

        /// <summary>The Sasquatch the news is told about (none is fine).</summary>
        public void SetSasquatch(SasquatchAI sasquatch) { _sasquatch = sasquatch; }

        private void Start()
        {
            _gameManager = GameManager.Instance;
            if (_gameManager == null) return;
            _gameManager.OnRunStarted += HandleRunStarted;
            _gameManager.OnRunContinued += HandleRunContinued;
        }

        private void OnDestroy()
        {
            if (_gameManager != null)
            {
                _gameManager.OnRunStarted -= HandleRunStarted;
                _gameManager.OnRunContinued -= HandleRunContinued;
            }
            _gameManager = null;
        }

        private void HandleRunStarted() { _steps.Reset(); }

        private void HandleRunContinued(KeptRun run) { _steps.Restore(run); }

        private void Update()
        {
            if (_gameManager == null || _gameManager.CurrentState != GameState.Playing) return;

            int passed = _steps.Pass(_gameManager.CurrentRun.Distance);
            if (passed <= 0) return;

            // One payment a step, so the run's count of them is the steps passed
            for (int i = 0; i < passed; i++)
            {
                _gameManager.AddBonusScore(ChaseRules.SweatPointsPerStep, ScoreSource.Sweat);
            }

            // ...and one line on the HUD, however many were passed at once
            bool wired = _sasquatch != null;
            ChaseEvents.Raise(new ChaseNews(ChaseMoment.SteppedUp,
                wired ? _sasquatch.Generation : 0,
                passed * ChaseRules.SweatPointsPerStep,
                wired && _sasquatch.IsActive ? _sasquatch.ChaseGap : 0f,
                wired ? _sasquatch.Escapes : 0,
                wired ? _sasquatch.GiveUps : 0));
        }
    }
}
