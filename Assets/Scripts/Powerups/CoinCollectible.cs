using UnityEngine;
using Shredsquatch.Core;
using Shredsquatch.Tricks;

namespace Shredsquatch.Powerups
{
    public class CoinCollectible : PowerupBase
    {
        [Header("Magnet Settings")]
        [SerializeField] private float _magnetSpeed = 15f;

        private Transform _magnetTarget;
        private bool _beingMagnetized;

        // The rider, looked up once for every coin: a tag search per coin per frame adds up fast
        // with a hundred coins on the slope
        private static Transform _player;
        private static TrickController _playerTricks;
        private static float _nextPlayerLookup;

        private const float PlayerLookupInterval = 1f;

        // With domain reload off in the editor, statics outlive a play session
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            _player = null;
            _playerTricks = null;
            _nextPlayerLookup = 0f;
        }

        protected override void Update()
        {
            if (_collected) return;

            // A coin already on its way to the rider must not finish the trip, and ring up, on
            // the results screen or the title
            bool riding = GameManager.Instance == null || GameManager.Instance.CurrentState == GameState.Playing;

            if (_beingMagnetized && _magnetTarget != null)
            {
                if (!riding) return;

                // Move toward player
                Vector3 direction = (_magnetTarget.position - transform.position).normalized;
                transform.position += direction * _magnetSpeed * Time.deltaTime;

                // Check if close enough to collect
                if (Vector3.Distance(transform.position, _magnetTarget.position) < 1f)
                {
                    Collect(_magnetTarget.gameObject);
                }
            }
            else
            {
                base.Update();
                CheckForMagnet();
            }
        }

        private static bool ResolvePlayer()
        {
            if (_player != null) return true;

            // No rider (yet): don't search again every frame
            if (Time.unscaledTime < _nextPlayerLookup) return false;
            _nextPlayerLookup = Time.unscaledTime + PlayerLookupInterval;

            var player = GameObject.FindGameObjectWithTag("Player");
            if (player == null) return false;

            _player = player.transform;
            _playerTricks = player.GetComponent<TrickController>();
            return true;
        }

        private void CheckForMagnet()
        {
            if (!ResolvePlayer() || _playerTricks == null) return;

            // Only magnetize during active combo
            if (_playerTricks.ComboCount <= 0) return;

            float radius = Constants.Powerup.ComboMagnetRadius;
            if ((transform.position - _player.position).sqrMagnitude <= radius * radius)
            {
                _beingMagnetized = true;
                _magnetTarget = _player;
            }
        }

        protected override void ApplyEffect(GameObject player)
        {
            GameManager.Instance?.CollectCoin();
        }
    }
}
