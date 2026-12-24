using UnityEngine;
using System.Collections;
using Shredsquatch.Audio;
using Shredsquatch.Audio.Synth;
using Shredsquatch.Core;
using Shredsquatch.Player;

namespace Shredsquatch.Powerups
{
    public class PowerupManager : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private SnowboardPhysics _physics;

        [Header("Visual Effects")]
        [SerializeField] private ParticleSystem _goldenBoardEffect;
        [SerializeField] private ParticleSystem _nitroEffect;
        [SerializeField] private ParticleSystem _repellentEffect;
        [SerializeField] private Renderer _boardRenderer;
        [SerializeField] private Material _goldenBoardMaterial;

        [Header("Audio")]
        [SerializeField] private AudioSource _powerupActiveAudio;

        // Active powerup states
        private bool _goldenBoardActive;
        private bool _nitroActive;
        private bool _repellentActive;

        private float _goldenBoardTimer;
        private float _nitroTimer;
        private float _repellentTimer;

        private Material _originalBoardMaterial;
        private float _trickMultiplier = 1f;

        // The gold skis, won by mugging the business mogul: held to the end of the run
        private GoldSkisState _goldSkis;

        // Properties
        public bool GoldenBoardActive => _goldenBoardActive;
        public bool NitroActive => _nitroActive;
        public bool RepellentActive => _repellentActive;
        public float TrickMultiplier => _trickMultiplier;

        /// <summary>
        /// True while the run holds the gold skis (won by mugging the business mogul): from the
        /// award (AwardGoldSkis) until a new run or the menu clears them, the board's top and
        /// cruise speeds are SpeedPerks.GoldSkisScale (+8 %) higher.
        /// </summary>
        public bool HasGoldSkis => _goldSkis.Held;

        // Events
        public event System.Action<PowerupType> OnPowerupActivated;
        public event System.Action<PowerupType> OnPowerupExpired;

        /// <summary>
        /// Raised with true on the gold skis' award and with false when a new run or the menu clears
        /// them, through SafeExecution. A field-like event with no explicit accessors: a test raises it
        /// through its backing field.
        /// </summary>
        public event System.Action<bool> OnGoldSkis;

        private void Awake()
        {
            if (_physics == null) _physics = GetComponent<SnowboardPhysics>();
            CourseOrigin.Shifted += HandleShifted;
        }

        private void Start()
        {
            if (_boardRenderer != null)
            {
                _originalBoardMaterial = _boardRenderer.sharedMaterial;
            }

            if (GameManager.Instance != null)
            {
                GameManager.Instance.OnRunStarted += ClearAllPowerups;
                GameManager.Instance.OnReturnedToMenu += ClearAllPowerups;
                GameManager.Instance.OnRunKept += HandleRunKept;
                GameManager.Instance.OnRunContinued += HandleRunContinued;
            }
        }

        // The world moved: what the effects have left behind in it goes too
        private void HandleShifted(Vector3 delta)
        {
            WorldShift.Move(_goldenBoardEffect, delta);
            WorldShift.Move(_nitroEffect, delta);
            WorldShift.Move(_repellentEffect, delta);
        }

        private void OnDestroy()
        {
            CourseOrigin.Shifted -= HandleShifted;
            if (GameManager.Instance != null)
            {
                GameManager.Instance.OnRunStarted -= ClearAllPowerups;
                GameManager.Instance.OnReturnedToMenu -= ClearAllPowerups;
                GameManager.Instance.OnRunKept -= HandleRunKept;
                GameManager.Instance.OnRunContinued -= HandleRunContinued;
            }
        }

        private void Update()
        {
            // Timers only run during a run: otherwise a powerup held when the run ended would
            // expire, with its sound, on the results screen or the title
            if (GameManager.Instance != null && GameManager.Instance.CurrentState != GameState.Playing) return;

            UpdateGoldenBoard();
            UpdateNitro();
            UpdateRepellent();
        }

        public void ActivateGoldenBoard()
        {
            _goldenBoardActive = true;
            _goldenBoardTimer = Constants.Powerup.GoldenBoardDuration;
            _trickMultiplier = 2f;

            // Visual
            if (_goldenBoardEffect != null)
            {
                _goldenBoardEffect.Play();
            }

            if (_boardRenderer != null && _goldenBoardMaterial != null)
            {
                _boardRenderer.material = _goldenBoardMaterial;
            }

            OnPowerupActivated?.Invoke(PowerupType.GoldenBoard);
            CountPickup();
        }

        public void ActivateNitro()
        {
            _nitroActive = true;
            _nitroTimer = Constants.Powerup.NitroDuration;

            // Raise the top speed while it lasts (UpdateNitro eases it back), then kick the board
            // up toward it (km/h to m/s). Another pickup restarts the timer; it does not stack.
            if (_physics != null)
            {
                _physics.SetSpeedScale(SpeedSource.Nitro, SpeedPerks.NitroScale);
                _physics.ApplyBoost(Constants.Powerup.NitroBoost / 3.6f);
            }

            if (_nitroEffect != null)
            {
                _nitroEffect.Play();
            }

            // Trigger haptic feedback
            if (GameFeedback.Instance != null)
            {
                GameFeedback.Instance.TriggerBoost();
            }

            OnPowerupActivated?.Invoke(PowerupType.NitroTuck);
            CountPickup();
        }

        public void ActivateRepellent()
        {
            bool wasActive = _repellentActive;
            _repellentActive = true;
            _repellentTimer = Constants.Powerup.RepellentDuration;

            // Notify Sasquatch (single source of truth for repellent timing)
            var sasquatch = FindObjectOfType<Sasquatch.SasquatchAI>();
            if (sasquatch != null)
            {
                sasquatch.ApplyRepellent();
            }

            if (_repellentEffect != null)
            {
                _repellentEffect.Play();
            }

            if (!wasActive)
            {
                OnPowerupActivated?.Invoke(PowerupType.Repellent);
            }
            CountPickup();
        }

        private static void CountPickup()
        {
            RunStats run = GameManager.Instance != null ? GameManager.Instance.LiveRun : null;
            if (run != null) run.Powerups++;
        }

        /// <summary>
        /// Gives this run the gold skis, won by mugging the business mogul: the board's GoldSkis
        /// speed scale of 1.08 (SnowboardPhysics.SetSpeedScale), the SoundId.GoldenBoardOn sound, a
        /// boost rumble and OnGoldSkis(true) for the rider's look and the HUD tag. True the first
        /// time in a run; false after, changing nothing.
        /// </summary>
        public bool AwardGoldSkis()
        {
            if (!PutOnGoldSkis()) return false;

            if (AudioManager.Instance != null) AudioManager.Instance.Play(SoundId.GoldenBoardOn);
            if (GameFeedback.Instance != null) GameFeedback.Instance.TriggerBoost();
            return true;
        }

        private bool PutOnGoldSkis()
        {
            if (!_goldSkis.Award()) return false;

            if (_physics != null) _physics.SetSpeedScale(SpeedSource.GoldSkis, SpeedPerks.GoldSkisScale);
            SafeExecution.TryInvoke(OnGoldSkis, true, "OnGoldSkis");
            return true;
        }

        // The gold skis are the run's, and go with it when it is cut off. What lasts seconds is not kept
        private void HandleRunKept(KeptRun run)
        {
            run.GoldSkis = HasGoldSkis;
        }

        // On again without the fanfare: they were won before
        private void HandleRunContinued(KeptRun run)
        {
            if (run.GoldSkis) PutOnGoldSkis();
        }

        private void UpdateGoldenBoard()
        {
            if (!_goldenBoardActive) return;

            _goldenBoardTimer -= Time.deltaTime;

            if (_goldenBoardTimer <= 0)
            {
                _goldenBoardActive = false;
                _trickMultiplier = 1f;

                if (_goldenBoardEffect != null)
                {
                    _goldenBoardEffect.Stop();
                }

                if (_boardRenderer != null && _originalBoardMaterial != null)
                {
                    _boardRenderer.material = _originalBoardMaterial;
                }

                OnPowerupExpired?.Invoke(PowerupType.GoldenBoard);
            }
        }

        private void UpdateNitro()
        {
            if (!_nitroActive) return;

            _nitroTimer -= Time.deltaTime;

            // The raised top speed holds, then eases back to 1 over Nitro's last moments
            if (_physics != null) _physics.SetSpeedScale(SpeedSource.Nitro, SpeedPerks.NitroScaleAt(_nitroTimer));

            if (_nitroTimer <= 0)
            {
                _nitroActive = false;

                if (_nitroEffect != null)
                {
                    _nitroEffect.Stop();
                }

                OnPowerupExpired?.Invoke(PowerupType.NitroTuck);
            }
        }

        private void UpdateRepellent()
        {
            if (!_repellentActive) return;

            _repellentTimer -= Time.deltaTime;

            if (_repellentTimer <= 0)
            {
                _repellentActive = false;

                if (_repellentEffect != null)
                {
                    _repellentEffect.Stop();
                }

                OnPowerupExpired?.Invoke(PowerupType.Repellent);
            }
        }

        public float GetRemainingTime(PowerupType type)
        {
            return type switch
            {
                PowerupType.GoldenBoard => _goldenBoardTimer,
                PowerupType.NitroTuck => _nitroTimer,
                PowerupType.Repellent => _repellentTimer,
                _ => 0f
            };
        }

        public void ClearAllPowerups()
        {
            _goldenBoardActive = false;
            _nitroActive = false;
            _repellentActive = false;
            _trickMultiplier = 1f;

            if (_goldenBoardEffect != null) _goldenBoardEffect.Stop();
            if (_nitroEffect != null) _nitroEffect.Stop();
            if (_repellentEffect != null) _repellentEffect.Stop();

            if (_boardRenderer != null && _originalBoardMaterial != null)
            {
                _boardRenderer.material = _originalBoardMaterial;
            }

            // A new run or the menu: no raised top speed, and the gold skis go back
            if (_physics != null)
            {
                _physics.SetSpeedScale(SpeedSource.Nitro, 1f);
                _physics.SetSpeedScale(SpeedSource.GoldSkis, 1f);
            }
            if (_goldSkis.Clear()) SafeExecution.TryInvoke(OnGoldSkis, false, "OnGoldSkis");
        }
    }
}
