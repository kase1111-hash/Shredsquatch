using System;
using UnityEngine;
using Shredsquatch.Art;
using Shredsquatch.Core;
using Shredsquatch.Player;
using Shredsquatch.Rendering;
using Shredsquatch.Terrain;

namespace Shredsquatch.Tracks
{
    /// <summary>
    /// The snow dust hanging in the air behind the board, round a landing and over a fall: DustCloud
    /// flies and writes it, this gives it the game's time, wind, light and camera and draws it in one
    /// draw. BoardTracks and CrashHandler raise it. Its own object at the origin (built in
    /// SceneInitializer.EnsureSystems). Looks only.
    /// </summary>
    [DefaultExecutionOrder(950)]   // after the camera is placed: the puffs face it
    public class SnowDust : MonoBehaviour
    {
        // A hitch moves the dust no further than this many seconds
        private const float LongestStep = 0.05f;

        public static SnowDust Instance { get; private set; }

        // With domain reload off in the editor, statics outlive the objects they point at
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Instance = null;
        }

        private DustCloud _cloud;
        private SoftMeshView _view;
        private Camera _camera;
        private GameManager _manager;
        private float _due;
        private bool _light;
        private bool _failed;

        /// <summary>Puffs in the air.</summary>
        public int Alive => _cloud != null ? _cloud.Alive : 0;

        /// <summary>Whether it is a phone's thinner set.</summary>
        public bool IsLight => _light;

        /// <summary>What draws it (for tests).</summary>
        public MeshRenderer Renderer => _view?.Renderer;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(this);
                return;
            }
            Instance = this;

            try
            {
                _light = TerrainGenerator.LightTreeLine;
                int capacity = _light ? SnowDustRules.LightCapacity : SnowDustRules.Capacity;
                _cloud = new DustCloud(capacity, Ground);
                _view = new SoftMeshView("SnowDustMesh", capacity * DustCloud.PuffVertices, capacity * DustCloud.PuffIndices,
                    SoftTrailMaterial.DustQueue, 0, null);
            }
            catch (Exception e)
            {
                Fail(e);
            }
            CourseOrigin.Shifted += HandleShifted;
        }

        private void Start()
        {
            EnsureSubscribed();
        }

        private void OnDestroy()
        {
            CourseOrigin.Shifted -= HandleShifted;
            if (_manager != null)
            {
                _manager.OnRunStarted -= ClearAll;
                _manager.OnReturnedToMenu -= ClearAll;
                _manager = null;
            }
            _view?.Dispose();
            _view = null;
            if (Instance == this) Instance = null;
        }

        private void EnsureSubscribed()
        {
            if (_manager != null || GameManager.Instance == null) return;
            _manager = GameManager.Instance;
            _manager.OnRunStarted += ClearAll;
            _manager.OnReturnedToMenu += ClearAll;
        }

        private static bool Ground(float x, float z, out float height, out Vec3 normal)
        {
            height = 0f;
            normal = Vec3.Up;
            SnowTrackSystem tracks = SnowTrackSystem.Instance;
            if (tracks == null || !tracks.TryGetSurface(RideLevels.RiderLevel, x, z, out height, out Vector3 way)) return false;
            normal = new Vec3(way.x, way.y, way.z);
            return true;
        }

        /// <summary>
        /// The loose snow at a place in the world: none in a building or where no snow is loaded, or on the glacier's bare ice. A
        /// tunnel's floor is the mountain's own snow, and its dust has the tunnel's light (EnvironmentController.SnowLightNow).
        /// </summary>
        public static DustSurface SurfaceAt(Vector3 at)
        {
            SnowTrackSystem tracks = SnowTrackSystem.Instance;
            if (tracks == null || !tracks.TryGetSurface(RiverLevel.None, at.x, at.z, out _, out _)) return DustSurface.None;
            if (IndoorZone.Current != null && IndoorZone.Current.Kind != IndoorKind.OpenAir) return DustSurface.None;
            if (tracks.IsIceAt(at)) return DustSurface.Ice;
            return tracks.IsGroomedAt(at) ? DustSurface.Groomed : DustSurface.Powder;
        }

        /// <summary>
        /// A frame of a board or a body ploughing the snow at at, along travel (flat, one long) at
        /// velocity: rate puffs a second (0: call it all the same), thrown to side (-1 left, 1 right,
        /// 0 both) from reach metres off the middle, strength as SnowDustRules.Strength has it.
        /// </summary>
        public void Plume(Vector3 at, Vector3 travel, Vector3 velocity, float rate, float side, float reach, float strength)
        {
            if (_failed) return;
            int count = CarveSprayRules.Due(ref _due, _light ? rate * SnowDustRules.LightRate : rate, Mathf.Min(Time.deltaTime, LongestStep));
            if (count > 0) _cloud.Plume(Mathf.Min(count, SnowDustRules.MaxPerFrame), V(at), V(travel), V(velocity), side, reach, strength);
        }

        /// <summary>count puffs at once in a flat ring round at, out at spread m/s and along with push, each opening to size metres.</summary>
        public void Puff(Vector3 at, Vector3 push, int count, float size, float spread)
        {
            if (_failed || count <= 0) return;
            _cloud.Ring(count, V(at), V(push), size, spread);
        }

        /// <summary>Every puff gone at once (a run starts, the title, the rider put down somewhere else).</summary>
        public void ClearAll()
        {
            _due = 0f;
            _cloud?.Clear();
            _view?.Hide();
        }

        /// <summary>Where the newest puff is (for tests); false when nothing is in the air.</summary>
        public bool TryNewest(out Vector3 at)
        {
            Vec3 newest = Vec3.Zero;
            bool any = _cloud != null && _cloud.TryNewest(out newest);
            at = new Vector3(newest.X, newest.Y, newest.Z);
            return any;
        }

        private void HandleShifted(Vector3 delta)
        {
            if (_failed) return;
            try
            {
                _cloud.Shift(delta.x, delta.y, delta.z);
                _view.Shift(delta);
            }
            catch (Exception e)
            {
                Fail(e);
            }
        }

        private void LateUpdate()
        {
            EnsureSubscribed();
            if (_failed || (_cloud.Alive == 0 && !_view.IsShown)) return;

            try
            {
                // Paused, it hangs where it is, and still turns to the camera
                bool paused = _manager != null && _manager.CurrentState == GameState.Paused;
                EnvironmentController sky = EnvironmentController.Instance;
                if (!paused) _cloud.Step(Mathf.Min(Time.deltaTime, LongestStep), sky != null ? sky.WindX : 0f);

                if (_camera == null) _camera = Camera.main;
                if (_camera == null) return;

                SnowLight light = sky != null ? sky.SnowLightNow : new SnowLight { Lit = Color.white, Shade = new Color(0.5f, 0.6f, 0.8f) };
                SoftEye eye = SoftMeshView.Eye(_camera, null);
                _view.Mesh.Clear();
                _cloud.Draw(_view.Mesh, eye, new ArtColor(light.Lit.r, light.Lit.g, light.Lit.b),
                    new ArtColor(light.Shade.r, light.Shade.g, light.Shade.b), SnowDustRules.FillLimit(_light));
                _view.Upload(eye);
            }
            catch (Exception e)
            {
                Fail(e);
            }
        }

        private void Fail(Exception e)
        {
            _failed = true;
            _view?.Hide();
            Debug.LogWarning("[SnowDust] No snow dust for the rest of the session: " + e.Message);
        }

        private static Vec3 V(Vector3 v) => new Vec3(v.x, v.y, v.z);
    }
}
