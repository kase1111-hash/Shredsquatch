using System.Collections.Generic;
using UnityEngine;
using Shredsquatch.Core;

namespace Shredsquatch.Props
{
    /// <summary>
    /// Keeps the props on the slope cheap. Every prop registers here; a few each frame are
    /// checked against the rider: within WakeDistance they may animate (balloons bob, Christmas
    /// lights twinkle), beyond it they sleep; beyond HideDistance (well into the fog) they are
    /// not drawn at all. It also flies the little bursts of snow, confetti and sparks props throw
    /// off when hit. Nothing here is reset on a new run: the chunks, and so the props, are built
    /// again for each run.
    /// </summary>
    public class PropDirector : MonoBehaviour
    {
        public static PropDirector Instance { get; private set; }

        private const float WakeDistance = 250f;
        private const float SleepDistance = 270f;
        private const float ShowDistance = 400f;
        private const float HideDistance = 430f;
        private const int ChecksPerFrame = 48;

        private static readonly List<PropBehaviour> _props = new List<PropBehaviour>();

        private readonly PropBits _bits = new PropBits();
        private Transform _rider;
        private float _nextRiderLookup;
        private int _cursor;
        private GameManager _gameManager;

        // With domain reload off in the editor, statics outlive the objects they point at
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Instance = null;
            _props.Clear();
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(this);
                return;
            }
            Instance = this;
            CourseOrigin.Shifted += HandleShifted;
        }

        // The world moved: the bits in the air go with it (the props are their chunks')
        private void HandleShifted(Vector3 delta)
        {
            _bits.Shift(delta);
        }

        private void Start()
        {
            if (Instance != this) return;

            _gameManager = GameManager.Instance;
            if (_gameManager != null)
            {
                _gameManager.OnRunStarted += HandleRunChanged;
                _gameManager.OnReturnedToMenu += HandleRunChanged;
            }
        }

        private void OnDestroy()
        {
            CourseOrigin.Shifted -= HandleShifted;
            if (_gameManager != null)
            {
                _gameManager.OnRunStarted -= HandleRunChanged;
                _gameManager.OnReturnedToMenu -= HandleRunChanged;
                _gameManager = null;
            }

            _bits.Dispose();
            if (Instance == this) Instance = null;
        }

        /// <summary>The rider the props measure their distance from.</summary>
        public void SetPlayer(GameObject player)
        {
            _rider = player != null ? player.transform : null;
        }

        internal static void Register(PropBehaviour prop)
        {
            if (prop == null || prop.DirectorSlot >= 0) return;
            prop.DirectorSlot = _props.Count;
            _props.Add(prop);
        }

        internal static void Unregister(PropBehaviour prop)
        {
            if (prop == null) return;

            int slot = prop.DirectorSlot;
            prop.DirectorSlot = -1;
            if (slot < 0 || slot >= _props.Count || !ReferenceEquals(_props[slot], prop)) return;

            RemoveAt(slot);
        }

        // Swap the last prop into the gap, so removing is cheap and the list stays packed
        private static void RemoveAt(int slot)
        {
            int last = _props.Count - 1;
            PropBehaviour moved = _props[last];
            _props[slot] = moved;
            if (!ReferenceEquals(moved, null)) moved.DirectorSlot = slot;
            _props.RemoveAt(last);
        }

        /// <summary>
        /// Throw off a burst of count little bits from position: they fly out at about speed m/s
        /// (plus push), tumble, fall onto the snow at floorY and vanish. material colours them.
        /// </summary>
        internal static void Burst(Vector3 position, Vector3 push, Material material, int count, float speed, float size,
            float floorY, float drag)
        {
            if (Instance == null || material == null) return;
            Instance._bits.Burst(Instance.transform, position, push, material, count, speed, size, floorY, drag);
        }

        private void Update()
        {
            if (TryGetRider(out Vector3 rider)) CheckSome(rider);
            _bits.Step(Time.deltaTime);
        }

        // A few props a frame, round the list: the whole slope is seen every few frames
        private void CheckSome(Vector3 rider)
        {
            int checks = Mathf.Min(_props.Count, ChecksPerFrame);
            for (int i = 0; i < checks && _props.Count > 0; i++)
            {
                if (_cursor >= _props.Count) _cursor = 0;

                PropBehaviour prop = _props[_cursor];
                if (prop == null)
                {
                    // Destroyed without saying so (its chunk was never shown): drop it
                    RemoveAt(_cursor);
                    continue;
                }
                _cursor++;

                Vector3 position = prop.transform.position;
                float dx = position.x - rider.x;
                float dz = position.z - rider.z;
                float distance = dx * dx + dz * dz;

                float wake = prop.IsNear ? SleepDistance : WakeDistance;
                prop.SetNear(distance < wake * wake);

                float show = prop.IsShown ? HideDistance : ShowDistance;
                prop.SetShown(distance < show * show);
            }
        }

        private bool TryGetRider(out Vector3 position)
        {
            if (_rider == null && Time.unscaledTime >= _nextRiderLookup)
            {
                // Not told who the rider is (a test scene): the camera rides with them
                _nextRiderLookup = Time.unscaledTime + 1f;
                Camera main = Camera.main;
                if (main != null) _rider = main.transform;
            }

            position = _rider != null ? _rider.position : Vector3.zero;
            return _rider != null;
        }

        private void HandleRunChanged()
        {
            _bits.Clear();
        }
    }
}
