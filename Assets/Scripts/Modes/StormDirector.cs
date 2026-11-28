using UnityEngine;
using Shredsquatch.Audio;
using Shredsquatch.Audio.Synth;
using Shredsquatch.Core;
using Shredsquatch.Player;
using Shredsquatch.Rendering;
using Shredsquatch.UI;

namespace Shredsquatch.Modes
{
    /// <summary>
    /// Storm Mode. A blizzard cuts how far the rider can see (EnvironmentController does that from
    /// the game mode) and gusts shove them sideways. Each gust is called out a moment ahead on the
    /// side it will push toward; tucking gives the wind less to push on. WindModel decides the
    /// gusts; this applies them to the rider, the snowfall, the HUD and the sound.
    /// </summary>
    public class StormDirector : MonoBehaviour
    {
        [SerializeField] private int _seed = 42;

        private WindModel _wind;
        private SnowboardPhysics _physics;
        private PlayerInput _input;
        private bool _active;

        private void Awake()
        {
            _wind = new WindModel(_seed);
        }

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
        }

        public void SetPlayer(GameObject player)
        {
            _physics = player != null ? player.GetComponent<SnowboardPhysics>() : null;
            _input = player != null ? player.GetComponent<PlayerInput>() : null;
        }

        private void HandleRunStarted()
        {
            if (_wind != null) _wind.Reset();
        }

        private void Update()
        {
            GameManager gm = GameManager.Instance;
            bool storming = gm != null && gm.CurrentMode == GameMode.Storm
                && gm.CurrentState == GameState.Playing && _physics != null && _wind != null;

            if (!storming)
            {
                if (_active)
                {
                    // Leave nothing blowing when the storm stops (pause, game over, another mode)
                    _active = false;
                    if (_physics != null) _physics.ExternalVelocity = Vector3.zero;
                    if (EnvironmentController.Instance != null) EnvironmentController.Instance.WindX = 0f;
                }
                return;
            }

            _active = true;
            _wind.Step(Time.deltaTime, gm.CurrentRun.Distance);

            bool tucking = _input != null && _input.IsTucking;
            _physics.ExternalVelocity = new Vector3(_wind.Push(tucking, !_physics.IsGrounded), 0f, 0f);

            if (EnvironmentController.Instance != null)
            {
                EnvironmentController.Instance.WindX = _wind.SnowDrift;
            }

            if (_wind.WarningStarted && AudioManager.Instance != null)
            {
                AudioManager.Instance.Play(SoundId.GustWarning);
            }

            if (GameAudioDirector.Instance != null)
            {
                GameAudioDirector.Instance.AddGust(_wind.Strength);
            }

            // The warning sits on the side the rider is about to be pushed toward
            if (_wind.Phase != GustPhase.Calm && HUDController.Instance != null)
            {
                bool right = _wind.Direction > 0;
                HUDController.Instance.ShowHazard(!right, right, _wind.Phase == GustPhase.Warning ? "GUST COMING" : "GUST");
            }
        }
    }
}
