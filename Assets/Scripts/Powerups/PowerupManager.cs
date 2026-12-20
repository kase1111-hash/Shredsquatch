using UnityEngine;
using System.Collections;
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

        // Properties
        public bool GoldenBoardActive => _goldenBoardActive;
        public bool NitroActive => _nitroActive;
        public bool RepellentActive => _repellentActive;
        public float TrickMultiplier => _trickMultiplier;

        /// <summary>
        /// True while the run holds the gold skis: from the award (AwardGoldSkis) until a new run or
        /// the menu clears them. The stub is always false.
        /// </summary>
        public bool HasGoldSkis => false;

        // Events
        public event System.Action<PowerupType> OnPowerupActivated;
        public event System.Action<PowerupType> OnPowerupExpired;

        /// <summary>
        /// Raised with true on the gold skis' award and with false when a new run or the menu clears
        /// them, through SafeExecution. A field-like event with no explicit accessors: a test raises it
        /// through its backing field. The stub never raises it.
        /// </summary>
        #pragma warning disable CS0067 // never raised by the stub
        public event System.Action<bool> OnGoldSkis;
        #pragma warning restore CS0067

        private void Awake()
        {
            if (_physics == null) _physics = GetComponent<SnowboardPhysics>();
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
            }
        }

        private void OnDestroy()
        {
            if (GameManager.Instance != null)
            {
                GameManager.Instance.OnRunStarted -= ClearAllPowerups;
                GameManager.Instance.OnReturnedToMenu -= ClearAllPowerups;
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
        }

        public void ActivateNitro()
        {
            _nitroActive = true;
            _nitroTimer = Constants.Powerup.NitroDuration;

            // Apply the speed boost (convert km/h to m/s)
            if (_physics != null)
            {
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
        }

        /// <summary>
        /// Gives this run the gold skis, won by mugging the business mogul: the board's GoldSkis
        /// speed scale of 1.08 (SnowboardPhysics.SetSpeedScale), the SoundId.GoldenBoardOn sound and
        /// OnGoldSkis(true). True the first time in a run; false after, changing nothing. The stub
        /// gives nothing and returns false.
        /// </summary>
        public bool AwardGoldSkis() { return false; }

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
        }
    }
}
