using UnityEngine;
using Shredsquatch.Audio;
using Shredsquatch.Core;
using Shredsquatch.Modes;
using Shredsquatch.Terrain;

namespace Shredsquatch.Player
{
    /// <summary>
    /// Watches for the rider's board in the water of the resort's hot springs (HotSpringLayout). On the ground in one, the water drags
    /// at the board (HotSpringRules, SnowboardPhysics.InWater) and lowers its top speed (SpeedSource.Water); it splashes going in, throws
    /// water and leaves rings all the way, and is heard and felt. Jumped over, nothing happens. Nothing here can hurt anybody.
    /// </summary>
    public class HotSpringWatcher : MonoBehaviour
    {
        // How far ahead of the resort its splash is got ready (m)
        private const double ReadyAhead = 300;
        private const float RingLift = 0.03f;

        private SnowboardPhysics _physics;
        private CrashHandler _crash;
        private TerrainGenerator _terrain;
        private bool _terrainSought, _subscribed;

        private HotSpringWater _water;
        private bool _waterFailed;
        private Vector3 _lastRing;
        private float _untilSplash;

        /// <summary>The board is in the water now.</summary>
        public bool IsWading { get; private set; }

        /// <summary>What is seen of it, or null before the rider has been in any.</summary>
        public HotSpringWater Water => _water;

        public void SetTerrain(TerrainGenerator terrain)
        {
            _terrain = terrain;
            _terrainSought = terrain != null;
        }

        private void Awake()
        {
            _physics = GetComponent<SnowboardPhysics>();
            _crash = GetComponent<CrashHandler>();
            CourseOrigin.Shifted += HandleShifted;
        }

        private void Start()
        {
            if (GameManager.Instance != null)
            {
                GameManager.Instance.OnRunStarted += ResetState;
                GameManager.Instance.OnReturnedToMenu += ResetState;
                _subscribed = true;
            }
            if (_physics != null) _physics.OnMotionReset += ResetState;
        }

        private void OnDestroy()
        {
            CourseOrigin.Shifted -= HandleShifted;
            if (_subscribed && GameManager.Instance != null)
            {
                GameManager.Instance.OnRunStarted -= ResetState;
                GameManager.Instance.OnReturnedToMenu -= ResetState;
            }
            if (_physics != null) _physics.OnMotionReset -= ResetState;
            _water?.Destroy();
        }

        private void HandleShifted(Vector3 delta)
        {
            _water?.Shift(delta);
            _lastRing += delta;
        }

        /// <summary>A new run, the menu, or a teleport: out of the water, and the water still.</summary>
        private void ResetState()
        {
            SetWading(false);
            _water?.Clear();
            if (_terrain == null) _terrainSought = false;
        }

        private void SetWading(bool wading)
        {
            if (IsWading == wading) return;
            IsWading = wading;
            if (_physics == null) return;
            _physics.InWater = wading;
            _physics.SetSpeedScale(SpeedSource.Water, wading ? HotSpringRules.TopScale : 1f);
        }

        private void Update()
        {
            GameManager game = GameManager.Instance;
            if (game == null || _physics == null) return;
            if (game.CurrentState != GameState.Playing)
            {
                if (game.CurrentState != GameState.Paused) SetWading(false);
                return;
            }

            float dt = Time.deltaTime;
            _water?.Step(dt);

            Vector3 p = transform.position;
            double z = CourseOrigin.CourseZ(p.z);
            if (!ResortLayout.Reaches(z, z + ReadyAhead))
            {
                SetWading(false);
                return;
            }

            TerrainGenerator terrain = FindTerrain();
            if (terrain == null || !ResortLayout.On(terrain.Features)) return;
            if (AudioManager.Instance != null) AudioManager.Instance.PrepareLakeClips();

            bool was = IsWading;
            ResortItem spring = default;
            bool wading = _physics.IsGrounded && _physics.GroundIsTerrain && _physics.CurrentGrindSurface == null && (_crash == null || !_crash.IsDown)
                && HotSpringLayout.At(terrain.Seed, p.x, z, out spring);
            float kmh = _physics.CurrentSpeedKmh;
            SetWading(wading);
            if (!wading) return;

            if (!was) WadeIn(terrain, spring, p, z, kmh);
            else Wade(terrain, spring, p, z, kmh, dt);
        }

        private void WadeIn(TerrainGenerator terrain, in ResortItem spring, Vector3 p, double z, float kmh)
        {
            float hard = HotSpringRules.Splash(kmh);
            _untilSplash = HotSpringRules.SplashEvery;
            _lastRing = p;
            ToyAudio.Play(ToyCue.SpringSplash, 0.45f + 0.55f * hard);
            if (GameFeedback.Instance != null)
            {
                GameFeedback.Instance.TriggerScreenShake(0.6f * hard);
                GameFeedback.Instance.TriggerRumble(0.35f * hard, 0.5f * hard, 0.22f);
            }
            if (!EnsureWater(terrain) || !TrySurface(terrain, spring, p, z, out Vector3 at)) return;
            Vector3 way = Way();
            _water.Splash(at + way * 0.9f, 0.6f + 0.8f * hard);
            _water.Ring(at);
        }

        private void Wade(TerrainGenerator terrain, in ResortItem spring, Vector3 p, double z, float kmh, float dt)
        {
            _untilSplash -= dt;
            if (_untilSplash <= 0f && kmh > 6f)
            {
                _untilSplash = HotSpringRules.SplashEvery;
                float hard = HotSpringRules.Splash(kmh);
                ToyAudio.Play(ToyCue.SpringSplash, 0.12f + 0.3f * hard);
                if (GameFeedback.Instance != null) GameFeedback.Instance.TriggerRumble(0.12f * hard, 0.25f * hard, 0.1f);
            }

            float dx = p.x - _lastRing.x, dz = p.z - _lastRing.z;
            if (dx * dx + dz * dz < HotSpringRules.RingEvery * HotSpringRules.RingEvery) return;
            _lastRing = p;
            if (!EnsureWater(terrain) || !TrySurface(terrain, spring, p, z, out Vector3 at)) return;
            Vector3 way = Way();
            // Thrown up to one side of the board, then to the other
            float side = Random.value < 0.5f ? -0.55f : 0.55f;
            _water.Splash(at + way * 0.5f + new Vector3(way.z, 0f, -way.x) * side, 0.25f + 0.5f * HotSpringRules.Splash(kmh));
            _water.Ring(at);
        }

        private Vector3 Way()
        {
            Vector3 v = _physics.Velocity;
            v.y = 0f;
            return v.sqrMagnitude > 0.25f ? v.normalized : transform.forward;
        }

        // The water's surface under the rider: level over a step of the spring, the snow at that step's top and a little
        private static bool TrySurface(TerrainGenerator terrain, in ResortItem spring, Vector3 p, double z, out Vector3 at)
        {
            float top = CourseOrigin.WorldZ(HotSpringLayout.StepTop(spring, HotSpringLayout.StepAt(spring, z)));
            bool found = terrain.TryGetGroundHeight(p.x, top, out float y);
            at = new Vector3(p.x, y + (float)HotSpringLayout.WaterLift + RingLift, p.z);
            return found;
        }

        private TerrainGenerator FindTerrain()
        {
            if (_terrain == null && !_terrainSought)
            {
                _terrainSought = true;
                _terrain = FindAnyObjectByType<TerrainGenerator>();
            }
            return _terrain;
        }

        private bool EnsureWater(TerrainGenerator terrain)
        {
            if (_water != null) return true;
            if (_waterFailed) return false;
            try
            {
                _water = new HotSpringWater(terrain.PlainMaterial);
                return true;
            }
            catch (System.Exception ex)
            {
                // The water still drags and is still heard; only its splashes are missing
                _waterFailed = true;
                Debug.LogWarning("[HotSpringWatcher] No splashes are drawn: " + ex.Message);
                return false;
            }
        }
    }
}
