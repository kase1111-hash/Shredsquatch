using UnityEngine;
using UnityEngine.InputSystem;
using Shredsquatch.Player;
using Shredsquatch.Sasquatch;
using Shredsquatch.Wildlife;

namespace Shredsquatch.Core
{
    /// <summary>
    /// Centralized system for game feedback effects including screen shake and haptic/rumble feedback.
    /// RumbleMixer decides what the pad's motors do; here it is told what happens, and the pad what it decides:
    /// through the Input System, and in a browser through the page (WebPage).
    /// </summary>
    public class GameFeedback : MonoBehaviour
    {
        public static GameFeedback Instance { get; private set; }

        [Header("Screen Shake Settings")]
        [SerializeField] private float _crashShakeIntensity = 3f;
        [SerializeField] private float _nearMissShakeIntensity = 1f;
        [SerializeField] private float _sasquatchCloseShakeIntensity = 0.5f;
        [SerializeField] private float _landingShakeIntensity = 0.8f;

        [Header("Haptic Settings")]
        [SerializeField] private bool _hapticsEnabled = true;
        [SerializeField] private float _crashRumbleDuration = 0.5f;
        [SerializeField] private float _nearMissRumbleDuration = 0.15f;
        [SerializeField] private float _trickLandRumbleDuration = 0.1f;
        [SerializeField] private float _bearTagRumbleDuration = 0.25f;

        [Header("References")]
        [SerializeField] private FirstPersonCamera _camera;

        // Haptic state
        private Gamepad _activeGamepad;
        private readonly RumbleMixer _rumble = new RumbleMixer();
        private bool _onWeb;

        // The window is not the one in front. A desktop build rides on behind it, but not in the player's hands.
        // (A browser's run pauses then, so nothing is felt there either)
        private bool _away;

        // Tracked references for proper unsubscription
        private CrashHandler _crashHandler;
        private SasquatchAI _sasquatch;

        // Listening to the animals (a bear tag is felt in the hands)
        private bool _hearingWildlife;

        // Near-miss tracking
        private float _lastNearMissTime;
        private const float NearMissCooldown = 0.5f;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            _onWeb = Application.platform == RuntimePlatform.WebGLPlayer;
        }

        private void OnEnable()
        {
            // A duplicate destroys itself in Awake and must not listen
            if (Instance != this || _hearingWildlife) return;

            WildlifeEvents.Happened += OnWildlife;
            _hearingWildlife = true;
        }

        private void OnDisable()
        {
            if (!_hearingWildlife) return;

            WildlifeEvents.Happened -= OnWildlife;
            _hearingWildlife = false;
        }

        private void Start()
        {
            // Subscribe to GameManager events (always available via AutoSetup)
            if (GameManager.Instance != null)
            {
                GameManager.Instance.OnRunStarted += OnRunStarted;
                GameManager.Instance.OnStateChanged += OnStateChanged;
            }

            GameSettings.Changed += ApplySettings;
            ApplySettings();
        }

        private void OnDestroy()
        {
            GameSettings.Changed -= ApplySettings;
            if (GameManager.Instance != null)
            {
                GameManager.Instance.OnStateChanged -= OnStateChanged;
            }

            UnsubscribeFromEvents();
            StopAllRumble();
        }

        private void ApplySettings()
        {
            SetHapticsEnabled(GameSettings.Haptics);
        }

        private void OnStateChanged(GameState state)
        {
            if (state == GameState.Playing) return;

            // The results leave a timed rumble (the catch itself) to run out; a pause or the menu ends it all
            if (state != GameState.GameOver)
            {
                StopAllRumble();
                return;
            }
            _rumble.Chase(0f);
            SendRumble();
        }

        /// <summary>
        /// Wire to the player's camera for screen shake. Called by SceneInitializer after spawn.
        /// </summary>
        public void SetCamera(FirstPersonCamera cam)
        {
            _camera = cam;
        }

        /// <summary>
        /// Wire to the player's CrashHandler for crash/recovery feedback. Called by SceneInitializer.
        /// </summary>
        public void SetCrashHandler(CrashHandler handler)
        {
            // Unsub from previous if any
            if (_crashHandler != null)
            {
                _crashHandler.OnRagdollStart -= OnPlayerCrash;
                _crashHandler.OnRecoveryComplete -= OnPlayerRecovery;
            }

            _crashHandler = handler;

            if (_crashHandler != null)
            {
                _crashHandler.OnRagdollStart += OnPlayerCrash;
                _crashHandler.OnRecoveryComplete += OnPlayerRecovery;
            }
        }

        /// <summary>
        /// Wire to the Sasquatch for proximity/catch feedback. Called by SceneInitializer.
        /// </summary>
        public void SetSasquatch(SasquatchAI sasquatch)
        {
            // Unsub from previous if any
            if (_sasquatch != null)
            {
                _sasquatch.OnDistanceChanged -= OnSasquatchDistanceChanged;
                _sasquatch.OnCatchPlayer -= OnPlayerCaught;
            }

            _sasquatch = sasquatch;

            if (_sasquatch != null)
            {
                _sasquatch.OnDistanceChanged += OnSasquatchDistanceChanged;
                _sasquatch.OnCatchPlayer += OnPlayerCaught;
            }
        }

        private void Update()
        {
            UpdateGamepad();
            UpdateRumble();
        }

        private void UpdateGamepad()
        {
            Gamepad pad = Gamepad.current;
            if (pad == _activeGamepad) return;

            // Whoever put the pad down does not want it buzzing on the table; the new one takes over from here
            // (in a browser PadRumble.jslib sees to both)
            if (!_onWeb)
            {
                if (_activeGamepad != null && _activeGamepad.added) _activeGamepad.SetMotorSpeeds(0f, 0f);
                _rumble.Forget();
            }
            _activeGamepad = pad;
        }

        private void UpdateRumble()
        {
            _rumble.Tick(Time.unscaledDeltaTime);
            SendRumble();
        }

        // Tell the pad, if there is anything new to tell it
        private void SendRumble()
        {
            if (_onWeb)
            {
                RumbleCall call = _rumble.NextEffect(out float strong, out float weak, out float seconds);
                if (call == RumbleCall.Play) WebPage.PlayRumble(strong, weak, seconds);
                else if (call == RumbleCall.Stop) WebPage.StopRumble();
                return;
            }

            if (_activeGamepad != null && _activeGamepad.added && _rumble.TakeChange(out float low, out float high))
            {
                _activeGamepad.SetMotorSpeeds(low, high);
            }
        }

        private void UnsubscribeFromEvents()
        {
            SetCrashHandler(null);
            SetSasquatch(null);

            if (GameManager.Instance != null)
            {
                GameManager.Instance.OnRunStarted -= OnRunStarted;
            }
        }

        private void OnRunStarted()
        {
            StopAllRumble();
        }

        private void OnPlayerCrash()
        {
            // Strong screen shake
            TriggerScreenShake(_crashShakeIntensity);

            // Strong rumble - both motors
            TriggerRumble(0.8f, 1f, _crashRumbleDuration);
        }

        private void OnPlayerRecovery()
        {
            // A rider caught while down still finishes getting up, behind the results screen
            if (GameManager.Instance != null && GameManager.Instance.CurrentState != GameState.Playing) return;

            // Light feedback on getting back up
            TriggerRumble(0.2f, 0f, 0.1f);
        }

        private void OnSasquatchDistanceChanged(float distance)
        {
            // Only while riding: under a menu this would hold the motors and the shake on
            if (GameManager.Instance != null && GameManager.Instance.CurrentState != GameState.Playing) return;

            // Continuous low rumble when Sasquatch is close
            if (distance < 150f)
            {
                // Intensity increases as Sasquatch gets closer
                float intensity = Mathf.InverseLerp(150f, 30f, distance);

                // Subtle continuous shake
                if (_camera != null)
                {
                    _camera.AddShake(_sasquatchCloseShakeIntensity * intensity);
                }

                // Low frequency rumble that intensifies, under whatever else is felt. UpdateRumble sends it
                if (CanRumble) _rumble.Chase(Mathf.Lerp(0.1f, 0.5f, intensity));
            }
            else
            {
                _rumble.Chase(0f);
            }
        }

        private void OnWildlife(WildlifeNews news)
        {
            // Tagging the bear: a short, bright rumble, a little stronger than a target hit's
            if (news.Moment == WildlifeMoment.BearTagged) TriggerRumble(0.4f, 0.6f, _bearTagRumbleDuration);
        }

        /// <summary>The avalanche's wall of snow is this far behind the rider (m): felt as the Sasquatch is.</summary>
        public void WallBehind(float distance) => OnSasquatchDistanceChanged(distance);

        /// <summary>...and has gone over them.</summary>
        public void WallCaught() => OnPlayerCaught();

        private void OnPlayerCaught()
        {
            // Maximum feedback on death
            TriggerScreenShake(_crashShakeIntensity * 2f);
            TriggerRumble(1f, 1f, 1f);
        }

        /// <summary>
        /// Call when player barely misses an obstacle (grazing).
        /// </summary>
        public void TriggerNearMiss()
        {
            // Cooldown to prevent spam
            if (Time.time - _lastNearMissTime < NearMissCooldown)
                return;

            _lastNearMissTime = Time.time;

            TriggerScreenShake(_nearMissShakeIntensity);
            TriggerRumble(0.3f, 0.5f, _nearMissRumbleDuration);
        }

        /// <summary>
        /// Call when player lands a trick successfully.
        /// </summary>
        public void TriggerTrickLand(int points)
        {
            // Scale feedback with points
            float intensity = Mathf.Clamp01(points / 5000f);

            TriggerScreenShake(_landingShakeIntensity * (0.5f + intensity * 0.5f));
            TriggerRumble(0.2f + intensity * 0.3f, 0.1f + intensity * 0.2f, _trickLandRumbleDuration);
        }

        /// <summary>
        /// Call when player hits a speed boost or powerup.
        /// </summary>
        public void TriggerBoost()
        {
            TriggerRumble(0.4f, 0.6f, 0.2f);
        }

        /// <summary>
        /// Call when player lands from a jump (non-trick).
        /// </summary>
        public void TriggerLanding(float impactStrength)
        {
            float shake = _landingShakeIntensity * impactStrength;
            TriggerScreenShake(shake);
            TriggerRumble(impactStrength * 0.3f, 0f, 0.1f);
        }

        /// <summary>
        /// Triggers screen shake effect.
        /// </summary>
        public void TriggerScreenShake(float intensity)
        {
            if (_camera != null)
            {
                _camera.AddShake(intensity);
            }
        }

        /// <summary>
        /// Triggers controller rumble/haptic feedback, over the chase's and any still running: the louder is felt.
        /// </summary>
        /// <param name="lowFrequency">Left motor (0-1), heavy/slow rumble</param>
        /// <param name="highFrequency">Right motor (0-1), light/fast rumble</param>
        /// <param name="duration">Duration in seconds</param>
        public void TriggerRumble(float lowFrequency, float highFrequency, float duration)
        {
            if (!CanRumble) return;

            _rumble.Shoot(lowFrequency, highFrequency, duration);
            SendRumble();
        }

        private bool CanRumble => _hapticsEnabled && !_away && _activeGamepad != null;

        /// <summary>What the pad's motors are doing now: the heavy left one, the light right one.</summary>
        public Vector2 Rumble => new Vector2(_rumble.Low, _rumble.High);

        /// <summary>
        /// A short buzz for the settings page as the rumble is switched on: whoever feels nothing knows at once
        /// that their pad or browser has no motors to offer.
        /// </summary>
        public void TestBuzz()
        {
            TriggerRumble(0.5f, 0.5f, 0.2f);
        }

        private void StopAllRumble()
        {
            _rumble.Clear();
            SendRumble();
        }

        public void SetHapticsEnabled(bool enabled)
        {
            _hapticsEnabled = enabled;
            if (!enabled)
            {
                StopAllRumble();
            }
        }

        private void OnApplicationPause(bool pauseStatus)
        {
            if (pauseStatus)
            {
                StopAllRumble();
            }
        }

        private void OnApplicationFocus(bool hasFocus)
        {
            _away = !hasFocus && !_onWeb;
            if (!hasFocus)
            {
                StopAllRumble();
            }
        }
    }
}
