using UnityEngine;
using Shredsquatch.Art;
using Shredsquatch.Core;
using Shredsquatch.Rendering;
using Shredsquatch.Terrain;
using Shredsquatch.Tracks;
using Shredsquatch.Tricks;

namespace Shredsquatch.Player
{
    /// <summary>
    /// The unlockable trail behind the board: Fire, Rainbow or Lightning, picked in Settings
    /// (Cosmetics defines them, TrailFx draws them), or GlitterTrail while SecretCode is on. It is laid from under the board's nose while the
    /// board is on the snow during a run (not in the air, on a rail or box, or tumbling in a
    /// wipeout), and burns out behind it. Built in code; SceneInitializer adds this to the rider, so
    /// nothing is wired in the prefab.
    /// </summary>
    [DefaultExecutionOrder(50)]   // after RiderAnimator has posed the board and the camera (20) has been placed
    public class BoardTrail : MonoBehaviour
    {
        private const float MinSpeedKmh = 10f;          // slower than this the board leaves nothing
        private const float TailOffset = 0.45f;         // behind the board's centre, in board lengths
        private const float LongestStep = 0.05f;        // seconds: a hitch burns off no more of it than this

        private SnowboardPhysics _physics;
        private CrashHandler _crash;
        private RailGrindController _rails;
        private Transform _board;
        private Camera _camera;

        private TrailFx _fx;
        private TrailDefinition _look = Cosmetics.Trail(BoardTrailType.None);
        private bool _clearPending = true;
        private bool _failed;

        /// <summary>The trail being shown (None when the saved choice is locked).</summary>
        public BoardTrailType CurrentTrail => _look.Type;

        /// <summary>Whether the board is laying more of it now.</summary>
        public bool IsLaying => _fx != null && _fx.IsLaying;

        /// <summary>What draws it; null until a trail has been picked.</summary>
        public TrailFx Fx => _fx;

        private void Awake()
        {
            _physics = GetComponent<SnowboardPhysics>();
            _crash = GetComponent<CrashHandler>();
            _rails = GetComponent<RailGrindController>();
            CourseOrigin.Shifted += HandleShifted;
        }

        private void Start()
        {
            if (_physics != null) _physics.OnMotionReset += HandleMotionReset;
            if (GameManager.Instance != null) GameManager.Instance.OnRunStarted += HandleRunStarted;
            GameSettings.Changed += Refresh;
            SecretCode.Changed += Refresh;

            Refresh();
        }

        private void OnDisable()
        {
            _fx?.Clear();
        }

        private void OnDestroy()
        {
            CourseOrigin.Shifted -= HandleShifted;
            if (_physics != null) _physics.OnMotionReset -= HandleMotionReset;
            if (GameManager.Instance != null) GameManager.Instance.OnRunStarted -= HandleRunStarted;
            GameSettings.Changed -= Refresh;
            SecretCode.Changed -= Refresh;

            _fx?.Dispose();
            _fx = null;
        }

        // The world moved, the rider with it: what is already laid goes too
        private void HandleShifted(Vector3 delta)
        {
            _fx?.Shift(delta);
        }

        private void HandleRunStarted()
        {
            // Nothing of the last run's trail is carried to the start line, and a saved choice
            // the last run unlocked starts showing
            _clearPending = true;
            Refresh();
        }

        private void HandleMotionReset()
        {
            // The rider was teleported (run start, back to the title, a recovery): the trail
            // must not be drawn across the jump
            _clearPending = true;
        }

        /// <summary>Show what the settings and the unlocks say, and the secret over both. Cheap when nothing changed.</summary>
        public void Refresh()
        {
            if (_failed) return;

            GameManager gm = GameManager.Instance;
            float best = gm != null ? gm.Progress.BestDistance : 0f;
            TrailDefinition look = SecretCode.On
                ? GlitterTrail.Look : Cosmetics.Trail(Cosmetics.Resolve(GameSettings.BoardTrail, best));
            if (look == _look) return;

            // Every settings change comes through here: a trail that cannot be built must not
            // take the settings screen down with it
            try
            {
                if (_fx == null && look.Type != BoardTrailType.None)
                {
                    _fx = new TrailFx(gameObject.layer, TerrainGenerator.LightTreeLine);
                }
                _look = look;
                _fx?.Show(look);
                _clearPending = true;
            }
            catch (System.Exception ex)
            {
                Fail(ex);
            }
        }

        private void Fail(System.Exception ex)
        {
            _failed = true;
            _look = Cosmetics.Trail(BoardTrailType.None);
            _fx?.Dispose();
            _fx = null;
            Debug.LogWarning("[BoardTrail] Could not draw the board trail; riding without one: " + ex.Message);
        }

        private Transform FindBoard()
        {
            // RiderAnimator moves the board under its rig; an unanimated rider keeps it at the root
            Transform board = transform.Find("RiderRig/Snowboard");
            return board != null ? board : transform.Find("Snowboard");
        }

        private void LateUpdate()
        {
            if (_failed || _fx == null || _look.Type == BoardTrailType.None) return;

            try
            {
                if (_clearPending)
                {
                    // Start over from where the board is now. The rider's rig is normally built
                    // before this component exists; if it was not, the board turns up here
                    _clearPending = false;
                    _fx.Clear();
                    if (_board == null) _board = FindBoard();
                }

                // Only while the board is actually on the snow in a run. Behind a menu or the results
                // what is already laid just burns out; paused, it hangs as it is
                GameManager gm = GameManager.Instance;
                GameState state = gm != null ? gm.CurrentState : GameState.MainMenu;
                float dt = state == GameState.Paused ? 0f : Mathf.Min(Time.deltaTime, LongestStep);

                if (_camera == null) _camera = Camera.main;
                TrailFrame frame = Frame(state == GameState.Playing && IsOnSnow());
                _fx.Step(frame, _camera, dt);
            }
            catch (System.Exception ex)
            {
                Fail(ex);
            }
        }

        /// <summary>
        /// Of the board's two ends, the one behind the other along forward (the way the rider
        /// travels): back while the board points ahead, front once it points back (riding switch).
        /// Back when the board lies square across forward.
        /// </summary>
        public static Vector3 TailEnd(Vector3 back, Vector3 front, Vector3 forward)
        {
            return Vector3.Dot(front - back, forward) >= 0f ? back : front;
        }

        private bool IsOnSnow()
        {
            if (_physics == null || !_physics.IsGrounded || _physics.CurrentSpeedKmh < MinSpeedKmh) return false;

            // A rail or a box deck is not snow, and a rider tumbling down the slope is not riding
            if (_rails != null && _rails.IsGrinding) return false;
            if (_crash != null && _crash.IsInRagdoll) return false;

            return true;
        }

        private TrailFrame Frame(bool laying)
        {
            Vector3 up = _physics != null ? _physics.GroundNormal : Vector3.up;
            Vector3 velocity = _physics != null ? _physics.Velocity : Vector3.zero;

            // Along the snow, the way it is really going; standing, the way it points
            Vector3 travel = Vector3.ProjectOnPlane(velocity, up);
            if (travel.sqrMagnitude < 0.01f) travel = Vector3.ProjectOnPlane(transform.forward, up);
            travel = travel.sqrMagnitude > 1e-6f ? travel.normalized : Vector3.forward;
            Vector3 side = Vector3.Cross(up, travel);

            // The board as it is posed, laid flat on the snow: the end that trails (its tail riding
            // regular, its nose riding switch) and its right-hand edge
            Vector3 along = _board != null ? _board.forward : transform.forward;
            along = Vector3.ProjectOnPlane(along, up);
            along = along.sqrMagnitude > 1e-6f ? along.normalized : travel;
            along *= RiderProportions.BoardLength * TailOffset;
            Vector3 tail = TailEnd(-along, along, travel);
            float width = _physics == null || _physics.Ride.Kind == Core.RideKind.Snowboard ? RiderProportions.BoardWidth
                : _physics.Ride.IsSled ? 2f * Sleighs.DogTeamRig.RunnerHalf : TrackProfile.BikeWidth;
            Vector3 edge = Vector3.Cross(up, -tail).normalized * (width * 0.5f);

            float carve = _physics != null
                ? Mathf.Max(TrackProfile.CarveFactor(_physics.LeanAngle), _physics.CarveDepth)
                : 0f;
            EnvironmentController sky = EnvironmentController.Instance;
            Color lit = sky != null ? sky.SnowLightNow.Lit : Color.white;

            return new TrailFrame
            {
                At = V(transform.position),
                Travel = V(travel),
                Side = V(side),
                Up = V(up),
                ToTail = V(tail),
                ToEdge = V(edge),
                Velocity = V(velocity),
                Laying = laying,
                Carve = Mathf.Clamp01(carve),
                Dark = TrailLight.Dark(lit.r, lit.g, lit.b)
            };
        }

        private static Vec3 V(Vector3 v) => new Vec3(v.x, v.y, v.z);
    }
}
