using UnityEngine;
using Shredsquatch.Core;
using Shredsquatch.Player;
using Shredsquatch.Tricks;

namespace Shredsquatch.UI
{
    /// <summary>
    /// How-to prompts for a rider's first few runs, shown on the HUD's prompt panel. Each one
    /// waits for its moment (and for the previous prompt to clear) and is skipped once the rider
    /// has already done what it teaches.
    /// </summary>
    public class TutorialPrompts : MonoBehaviour
    {
        [Tooltip("Runs that get prompts; after this many finished runs the rider is left alone.")]
        [SerializeField] private int _runsWithPrompts = 3;
        [SerializeField] private float _promptSeconds = 5f;
        [SerializeField] private float _gapSeconds = 1.5f;

        private enum Step
        {
            Steer,
            Jump,
            Tricks,
            Obstacles,
            Boxes,
            Done
        }

        private PlayerInput _input;
        private JumpController _jump;
        private RailGrindController _rails;

        private bool _active;
        private Step _step;
        private float _runTime;
        private float _quietUntil;
        private bool _hasSteered;
        private bool _hasTucked;
        private bool _hasJumped;
        private bool _hasTricked;
        private bool _shownBalance;

        private void Start()
        {
            if (GameManager.Instance != null)
            {
                GameManager.Instance.OnRunStarted += HandleRunStarted;
            }
        }

        private void OnDestroy()
        {
            if (GameManager.Instance != null)
            {
                GameManager.Instance.OnRunStarted -= HandleRunStarted;
            }

            SetPlayer(null);
        }

        public void SetPlayer(GameObject player)
        {
            if (_jump != null) _jump.OnJump -= HandleJump;
            if (_rails != null) _rails.OnGrindStart -= HandleGrindStart;

            _input = player != null ? player.GetComponent<PlayerInput>() : null;
            _jump = player != null ? player.GetComponent<JumpController>() : null;
            _rails = player != null ? player.GetComponent<RailGrindController>() : null;

            if (_jump != null) _jump.OnJump += HandleJump;
            if (_rails != null) _rails.OnGrindStart += HandleGrindStart;
        }

        private void HandleRunStarted()
        {
            GameManager gm = GameManager.Instance;
            _active = gm != null && gm.Progress.TotalRuns < _runsWithPrompts;
            _step = Step.Steer;
            _runTime = 0f;
            _quietUntil = 1.5f;
            _hasSteered = _hasTucked = _hasJumped = _hasTricked = false;
            _shownBalance = false;
        }

        private void HandleJump(float estimatedAirtime)
        {
            _hasJumped = true;
        }

        private void HandleGrindStart(string railName)
        {
            if (!_active || _shownBalance) return;
            _shownBalance = true;

            // Worth interrupting for: without it the first box always ends in a fall
            Show("Sliding! Tap A / D (or the stick) to keep the BALANCE marker centred");
        }

        private void Update()
        {
            GameManager gm = GameManager.Instance;
            if (!_active || gm == null || gm.CurrentState != GameState.Playing) return;

            HUDController hud = HUDController.Instance;
            if (hud == null) return;

            _runTime += Time.deltaTime;
            TrackInput();

            if (_step == Step.Done || _runTime < _quietUntil || hud.IsPromptVisible) return;

            float distance = gm.CurrentRun.Distance;
            switch (_step)
            {
                case Step.Steer:
                    if (!(_hasSteered && _hasTucked))
                    {
                        Show("A / D or left stick to steer\nHold W or right trigger to tuck and go faster");
                    }
                    _step = Step.Jump;
                    break;

                case Step.Jump:
                    if (distance < 0.12f) return;
                    if (!_hasJumped)
                    {
                        Show("SPACE or (A) to jump - hold it to charge a bigger one\nKickers and drops launch you on their own");
                    }
                    _step = Step.Tricks;
                    break;

                case Step.Tricks:
                    if (distance < 0.35f) return;
                    if (!_hasTricked)
                    {
                        Show("In the air: Q / E to spin, 1-4 to grab\nOff a ramp, W or S flips. Land it clean for a bonus");
                    }
                    _step = Step.Obstacles;
                    break;

                case Step.Obstacles:
                    if (distance < 0.9f) return;
                    Show("Trees and rocks: brush past slowly, or hit them fast and wipe out\nS brakes");
                    _step = Step.Boxes;
                    break;

                case Step.Boxes:
                    if (distance < 1.4f) return;
                    if (!_shownBalance)
                    {
                        Show("Ride straight onto a coloured box to slide it\nChain tricks within a second of landing to build a combo");
                    }
                    _step = Step.Done;
                    break;
            }
        }

        private void TrackInput()
        {
            if (_input == null) return;

            if (Mathf.Abs(_input.SteerInput) > 0.3f) _hasSteered = true;
            if (_input.IsTucking) _hasTucked = true;
            if (Mathf.Abs(_input.SpinInput) > 0.1f || _input.GrabInput != 0) _hasTricked = true;
        }

        private void Show(string message)
        {
            HUDController hud = HUDController.Instance;
            if (hud == null) return;

            hud.ShowPrompt(message, _promptSeconds);
            _quietUntil = _runTime + _promptSeconds + _gapSeconds;
        }
    }
}
