using System;
using System.Collections.Generic;
using UnityEngine;
using Shredsquatch.Art;
using Shredsquatch.Audio;
using Shredsquatch.Audio.Synth;
using Shredsquatch.Core;
using Shredsquatch.Player;
using Shredsquatch.Rendering;
using Shredsquatch.Terrain;
using Shredsquatch.Tricks;

namespace Shredsquatch.Modes
{
    /// <summary>
    /// The jump gaps (JumpGapLayout): marks the take-offs near the rider with a few quiet stars (JumpGapSparkle, one mesh, one draw), follows
    /// the rider over them (JumpGapWatch), and pays for one that is cleared, more for who comes down on what stands past it, and tells of it (RideNews). A miss costs nothing and says nothing.
    /// On "GameModes", in every mode; on the title's slope it only marks. A fault costs the gaps, never the run.
    /// </summary>
    [DefaultExecutionOrder(950)]   // after the rider has moved and the camera is placed: the stars face it
    public sealed class JumpGapDirector : MonoBehaviour
    {
        /// <summary>Seconds between two looks for the gaps near by.</summary>
        public const float LookEvery = 0.5f;

        // How far is looked down the hill, to either side, and up it (m): the longest flight has to end while its gap is still known
        private const double LookAhead = 130, LookBeside = 80, LookBehind = 160;

        // The stars hang between these two lines before the edge (m); they go out this fast when their gap is cleared (a second)
        private const double PatchFrom = 2.2, PatchTo = 0.25;
        private const float GoesOut = 1.5f;

        // A take-off is felt for from this far over where it should be, and so far down (m)
        private const float FeelFrom = 1.5f, FeelDown = 8f;

        private const float ClearedVolume = 0.7f;

        private readonly JumpGapWatch _watch = new JumpGapWatch();
        private readonly List<JumpGap> _found = new List<JumpGap>();
        private JumpGapPlace[] _places = new JumpGapPlace[16];
        private JumpGapSparkle.Patch[] _patches = new JumpGapSparkle.Patch[16];
        private float[] _shares = new float[16];
        private readonly int[] _near = new int[JumpGapSparkle.MostGaps];
        private readonly float[] _nearAway = new float[JumpGapSparkle.MostGaps];
        private int _count;
        private float _nextLook;

        private Transform _rider;
        private SnowboardPhysics _physics;
        private RailGrindController _rails;
        private CrashHandler _crash;
        private TerrainGenerator _terrain;
        private GameManager _manager;
        private SoftMeshView _view;
        private Camera _camera;
        private int _groundMask;
        private bool _light, _failed;

        /// <summary>The gaps known near by, those of them that show their stars, and those cleared in this run (for tests).</summary>
        public int Count => _count;
        public int Marked { get; private set; }
        public int Cleared => _watch.Count;

        /// <summary>What draws the stars (for tests).</summary>
        public MeshRenderer Renderer => _view?.Renderer;

        /// <summary>Wired by SceneInitializer.</summary>
        public void SetPlayer(GameObject player)
        {
            StopFollowing();
            _rider = player != null ? player.transform : null;
            _physics = player != null ? player.GetComponent<SnowboardPhysics>() : null;
            _rails = player != null ? player.GetComponent<RailGrindController>() : null;
            _crash = player != null ? player.GetComponent<CrashHandler>() : null;
            if (_physics != null)
            {
                _physics.OnMotionReset += HandleMoved;
                _physics.OnRelocated += HandleMoved;
            }
            if (_crash != null) _crash.OnRagdollStart += HandleMoved;
            _watch.Cancel();
        }

        public void SetTerrain(TerrainGenerator terrain)
        {
            _terrain = terrain;
            _count = 0;
            _nextLook = 0f;
        }

        private void Awake()
        {
            _light = TerrainGenerator.LightTreeLine;
            _groundMask = 1 << ParkFeatureBuilder.GroundLayer;
            CourseOrigin.Shifted += HandleShifted;
        }

        private void OnDestroy()
        {
            CourseOrigin.Shifted -= HandleShifted;
            if (_manager != null) _manager.OnRunStarted -= HandleRunStarted;
            StopFollowing();
            _view?.Dispose();
            _view = null;
        }

        private void StopFollowing()
        {
            if (_physics != null)
            {
                _physics.OnMotionReset -= HandleMoved;
                _physics.OnRelocated -= HandleMoved;
            }
            if (_crash != null) _crash.OnRagdollStart -= HandleMoved;
        }

        private void HandleRunStarted()
        {
            _watch.Reset();
            for (int i = 0; i < _count; i++) _shares[i] = 1f;
            _nextLook = 0f;
        }

        private void HandleMoved() => _watch.Cancel();

        private void HandleShifted(Vector3 delta)
        {
            if (_failed) return;
            try
            {
                _watch.Shift(delta.y);
                var by = new Vec3(delta.x, delta.y, delta.z);
                for (int i = 0; i < _count; i++)
                {
                    _places[i].Top += delta.y;
                    ref JumpGapSparkle.Patch patch = ref _patches[i];
                    patch.FarLeft += by;
                    patch.FarRight += by;
                    patch.NearLeft += by;
                    patch.NearRight += by;
                }
                _view?.Shift(delta);
            }
            catch (Exception e)
            {
                Fail(e);
            }
        }

        private void LateUpdate()
        {
            if (_failed) return;
            try
            {
                if (_manager == null && GameManager.Instance != null)
                {
                    _manager = GameManager.Instance;
                    _manager.OnRunStarted += HandleRunStarted;
                }
                if (_camera == null) _camera = Camera.main;
                if (_terrain == null) return;
                if (_manager != null && _manager.CurrentState != GameState.MainMenu && !GameModes.HasStops(_manager.CurrentMode))
                {
                    _count = 0;
                    Draw();
                    return;
                }

                bool riding = _rider != null && _manager != null && _manager.CurrentState == GameState.Playing;
                if (Time.unscaledTime >= _nextLook)
                {
                    _nextLook = Time.unscaledTime + LookEvery;
                    if (riding) Look(_rider.position);
                    else if (_camera != null) Look(_camera.transform.position);
                }

                if (riding && Time.deltaTime > 0f) Follow();
                Draw();
            }
            catch (Exception e)
            {
                Fail(e);
            }
        }

        // The gaps round a place, and the top of each one's take-off as the bodies there have it
        private void Look(Vector3 at)
        {
            double z = CourseOrigin.CourseZ(at.z);
            _found.Clear();
            JumpGapLayout.GapsInRect(_terrain.Seed, _terrain.Features, at.x - LookBeside, z - LookBehind, at.x + LookBeside, z + LookAhead, _found);
            if (_found.Count > _places.Length)
            {
                Array.Resize(ref _places, _found.Count * 2);
                Array.Resize(ref _patches, _places.Length);
                Array.Resize(ref _shares, _places.Length);
            }
            _count = _found.Count;
            for (int i = 0; i < _count; i++)
            {
                JumpGap gap = _found[i];
                _shares[i] = _watch.IsCleared(in gap) ? 0f : 1f;
                _places[i] = new JumpGapPlace { Gap = gap, Top = Seat(in gap, out _patches[i]) };
            }
        }

        private float Seat(in JumpGap gap, out JumpGapSparkle.Patch patch)
        {
            // A rail's end is a hand wide
            double wide = gap.FromRail ? 0.35 : Math.Max(0.5, gap.HalfWidth * 0.85);
            Vector3 middle = Feel(in gap, -0.5 * (PatchFrom + PatchTo), 0, float.NaN);
            patch = new JumpGapSparkle.Patch
            {
                FarLeft = Point(Feel(in gap, -PatchFrom, -wide, middle.y)),
                FarRight = Point(Feel(in gap, -PatchFrom, wide, middle.y)),
                NearLeft = Point(Feel(in gap, -PatchTo, -wide, middle.y)),
                NearRight = Point(Feel(in gap, -PatchTo, wide, middle.y)),
                Id = (int)(gap.Key ^ gap.Key >> 32),
                Plain = gap.Section == CourseSection.LightShow
            };
            return middle.y;
        }

        // The take-off's top there; beside: that of its middle, which a corner that hangs over the edge takes
        private Vector3 Feel(in JumpGap gap, double along, double across, float beside)
        {
            gap.At(along, across, out double x, out double courseZ);
            var at = new Vector3((float)x, 0f, CourseOrigin.WorldZ(courseZ));
            float ground = _terrain.GroundHeightAt(at.x, at.z), over = gap.FromRail ? (float)gap.Over : 0f;
            at.y = ground + (float)gap.Over + FeelFrom;
            float top = ground + over;
            if (Physics.Raycast(at, Vector3.down, out RaycastHit hit, FeelDown + (float)gap.Over, _groundMask, QueryTriggerInteraction.Ignore)) top = Mathf.Max(top, hit.point.y);
            if (!float.IsNaN(beside) && Mathf.Abs(top - beside) > 1.2f) top = beside;
            at.y = top;
            return at;
        }

        private static Vec3 Point(Vector3 v) => new Vec3(v.x, v.y, v.z);

        private void Follow()
        {
            Vector3 at = _rider.position;
            var step = new JumpGapStep
            {
                X = at.x, Z = CourseOrigin.CourseZ(at.z), Y = at.y,
                OnGround = _physics == null || _physics.IsGrounded,
                OnRail = _rails != null && _rails.IsGrinding,
                Launched = _physics != null && _physics.Launched,
                Blocked = _physics == null || _physics.MovementLocked || _physics.InCrevasse,
                Delta = Time.deltaTime
            };
            if (!_watch.Step(in step, _places, _count, _manager.CurrentDifficulty, out JumpGap cleared, out bool landedOn)) return;

            // One payment, landed on what stands there or not
            int points = cleared.Points + (landedOn ? cleared.LandingBonus : 0);
            _manager.AddBonusScore(points, ScoreSource.JumpGap);
            RideNews.Raise(new RideNote(RideNoteKind.GapCleared, JumpGapRules.Line(in cleared, landedOn), points));
            if (AudioManager.Instance != null) AudioManager.Instance.Play(SoundId.GapCleared, ClearedVolume);
        }

        private void Draw()
        {
            Marked = 0;
            if (_camera == null || _count == 0 || _manager != null && _manager.CurrentState == GameState.Film)
            {
                if (_view != null && _view.IsShown) _view.Hide();
                return;
            }

            // The nearest few that are still to be jumped
            SoftEye eye = SoftMeshView.Eye(_camera, null);
            int near = 0;
            for (int i = 0; i < _count; i++)
            {
                if (_watch.IsCleared(in _places[i].Gap)) _shares[i] = Mathf.Max(0f, _shares[i] - GoesOut * Time.deltaTime);
                if (_shares[i] <= 0f) continue;
                Vec3 to = _patches[i].Middle - eye.Position;
                float away = to.Length;
                if (away >= JumpGapSparkle.SeenFrom || Vec3.Dot(to, eye.Forward) < 1f) continue;

                // Sorted in, the nearest first; when all places are taken the furthest falls out
                if (near == _near.Length && away >= _nearAway[near - 1]) continue;
                int k = near < _near.Length ? near++ : near - 1;
                for (; k > 0 && _nearAway[k - 1] > away; k--)
                {
                    _near[k] = _near[k - 1];
                    _nearAway[k] = _nearAway[k - 1];
                }
                _near[k] = i;
                _nearAway[k] = away;
            }
            if (near == 0)
            {
                if (_view != null && _view.IsShown) _view.Hide();
                return;
            }

            if (_view == null)
            {
                int flecks = JumpGapSparkle.MostGaps * JumpGapSparkle.Flecks;
                _view = new SoftMeshView("JumpGapSparkle", flecks * JumpGapSparkle.Vertices, flecks * JumpGapSparkle.Indices, SoftTrailMaterial.TrailQueue, 0, null);
            }
            SoftMesh mesh = _view.Mesh;
            mesh.Clear();

            // The run's clock: a game that is paused has them stand still
            double now = Time.timeAsDouble;
            EnvironmentController sky = EnvironmentController.Instance;
            Color lit = sky != null ? sky.SnowLightNow.Lit : Color.white;
            float dark = TrailLight.Dark(lit.r, lit.g, lit.b), density = RenderSettings.fog ? RenderSettings.fogDensity : 0f;
            for (int i = 0; i < near; i++) JumpGapSparkle.Draw(mesh, in eye, in _patches[_near[i]], now, dark, density, _shares[_near[i]], _light);
            Marked = near;
            _view.Upload(eye);
        }

        private void Fail(Exception e)
        {
            _failed = true;
            _view?.Hide();
            Debug.LogWarning("[JumpGapDirector] The jump gaps are not marked for the rest of the session: " + e.Message);
        }
    }
}
