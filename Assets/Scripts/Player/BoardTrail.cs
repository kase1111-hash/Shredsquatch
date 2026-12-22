using UnityEngine;
using UnityEngine.Rendering;
using Shredsquatch.Core;
using Shredsquatch.Procedural;
using Shredsquatch.Tricks;

namespace Shredsquatch.Player
{
    /// <summary>
    /// The unlockable trail behind the board: Fire, Rainbow or Lightning, picked in Settings
    /// (Cosmetics defines them). A glowing ribbon is laid from the board's trailing end (the tail,
    /// or the nose riding switch) while the board is on the snow during a run (not in the air, on
    /// a rail or box, or tumbling in a wipeout), and tapers away behind it. Built in code;
    /// SceneInitializer adds this to the rider, so nothing is wired in the prefab.
    /// </summary>
    [DefaultExecutionOrder(50)]   // after RiderAnimator has posed the board for the frame
    public class BoardTrail : MonoBehaviour
    {
        private const float MinSpeedKmh = 10f;          // slower than this the board leaves nothing
        private const float TailOffset = 0.45f;         // behind the board's centre, in board lengths
        private const float LiftAboveBoard = 0.03f;     // m, so the ribbon is not buried in the snow
        private const float RainbowCycleSeconds = 3f;   // once round the hue wheel
        private const float RainbowSaturation = 0.85f;
        private const float LitShare = 0.5f;            // how much of the colour is left to the scene's light

        private SnowboardPhysics _physics;
        private CrashHandler _crash;
        private RailGrindController _rails;
        private Transform _board;
        private Material _material;

        // Two ribbons used in turn: each time the board comes back down a fresh one is started
        // while the one from before the jump finishes fading. One ribbon alone would join the
        // takeoff to the landing with a straight line through the air.
        private readonly TrailRenderer[] _ribbons = new TrailRenderer[2];
        private int _active;
        private bool _emitting;

        private TrailDefinition _look = Cosmetics.Trail(BoardTrailType.None);
        private bool _clearPending = true;
        private bool _failed;
        private float _hue;

        /// <summary>The trail being shown (None when the saved choice is locked).</summary>
        public BoardTrailType CurrentTrail => _look.Type;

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

            Refresh();
        }

        private void OnDestroy()
        {
            CourseOrigin.Shifted -= HandleShifted;
            if (_physics != null) _physics.OnMotionReset -= HandleMotionReset;
            if (GameManager.Instance != null) GameManager.Instance.OnRunStarted -= HandleRunStarted;
            GameSettings.Changed -= Refresh;

            if (_material != null) Destroy(_material);
        }

        // The world moved, the rider and the ribbons' ends with it: what is already laid goes too
        private void HandleShifted(Vector3 delta)
        {
            for (int i = 0; i < _ribbons.Length; i++) WorldShift.Move(_ribbons[i], delta);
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
            // The rider was teleported (run start, back to the title, a recovery): the ribbon
            // must not be drawn across the jump
            _clearPending = true;
        }

        /// <summary>Show what the settings and the unlocks say. Cheap when nothing changed.</summary>
        public void Refresh()
        {
            if (_failed) return;

            GameManager gm = GameManager.Instance;
            float best = gm != null ? gm.Progress.BestDistance : 0f;
            TrailDefinition look = Cosmetics.Trail(Cosmetics.Resolve(GameSettings.BoardTrail, best));
            if (look == _look) return;

            // Every settings change comes through here: a trail that cannot be built must not
            // take the settings screen down with it
            try
            {
                Apply(look);
            }
            catch (System.Exception ex)
            {
                _failed = true;
                _look = Cosmetics.Trail(BoardTrailType.None);
                StopAndClear();
                Debug.LogWarning("[BoardTrail] Could not build the board trail; riding without one: " + ex.Message);
            }
        }

        private void Apply(TrailDefinition look)
        {
            if (look.Type == BoardTrailType.None)
            {
                _look = look;
                StopAndClear();
                return;
            }

            EnsureRibbons();
            _look = look;

            for (int i = 0; i < _ribbons.Length; i++)
            {
                _ribbons[i].time = look.Seconds;
                _ribbons[i].widthMultiplier = look.Width;
            }

            SetColor(new Color(look.Color.R, look.Color.G, look.Color.B, 1f));
        }

        private void EnsureRibbons()
        {
            if (_ribbons[0] != null) return;

            // URP Lit ignores a ribbon's vertex colours, so the colour is the material's: one
            // material for both ribbons, recoloured when the look (or the rainbow's hue) changes
            if (_material == null)
            {
                _material = ProceduralRig.CreateMaterial(null, Color.white);
                if (_material.HasProperty("_Smoothness")) _material.SetFloat("_Smoothness", 0f);
            }

            _board = FindBoard();

            for (int i = 0; i < _ribbons.Length; i++)
            {
                // Under the rider's root (unit scale), not the board, whose scale would squash it
                var emitter = new GameObject("BoardTrail" + (i + 1));
                emitter.layer = gameObject.layer;
                emitter.transform.SetParent(transform, false);

                TrailRenderer ribbon = emitter.AddComponent<TrailRenderer>();
                ribbon.sharedMaterial = _material;
                ribbon.emitting = false;
                ribbon.autodestruct = false;
                ribbon.minVertexDistance = 0.2f;
                ribbon.numCapVertices = 2;
                ribbon.generateLightingData = true;
                ribbon.shadowCastingMode = ShadowCastingMode.Off;
                ribbon.receiveShadows = false;

                // Full width at the board, tapering to a point where the ribbon ends: the
                // opaque material cannot fade out, so the taper is how the trail dies away
                ribbon.widthCurve = AnimationCurve.Linear(0f, 1f, 1f, 0f);

                _ribbons[i] = ribbon;
            }

            _emitting = false;
            _clearPending = true;
        }

        private Transform FindBoard()
        {
            // RiderAnimator moves the board under its rig; an unanimated rider keeps it at the root
            Transform board = transform.Find("RiderRig/Snowboard");
            return board != null ? board : transform.Find("Snowboard");
        }

        private void SetColor(Color color)
        {
            // Mostly its own light, so it reads much the same in sun, in shade and at night. The
            // dimmed base colour keeps it from washing out in full sun, and keeps it visible
            // should a build have stripped the shader's emission
            _material.color = new Color(color.r * LitShare, color.g * LitShare, color.b * LitShare, 1f);
            ProceduralRig.SetEmission(_material, color * _look.Glow);
        }

        private void StopAndClear()
        {
            _emitting = false;
            for (int i = 0; i < _ribbons.Length; i++)
            {
                if (_ribbons[i] == null) continue;
                _ribbons[i].emitting = false;
                _ribbons[i].Clear();
            }
        }

        private void LateUpdate()
        {
            if (_ribbons[0] == null || _look.Type == BoardTrailType.None) return;

            FollowBoard();

            if (_clearPending)
            {
                // Start over from where the board is now
                _clearPending = false;
                StopAndClear();
                return;
            }

            // Only while the board is actually on the snow in a run. Behind a menu or the results
            // the ribbon already laid just runs out
            GameManager gm = GameManager.Instance;
            bool riding = gm != null && gm.CurrentState == GameState.Playing;
            bool emit = riding && IsOnSnow();

            if (emit != _emitting)
            {
                if (emit)
                {
                    // Back on the snow: a new ribbon, on the renderer that has had longest to fade
                    _active = 1 - _active;
                    _ribbons[_active].Clear();
                }

                _emitting = emit;
                _ribbons[_active].emitting = emit;
            }

            if (riding && _look.CyclesHue)
            {
                _hue = Mathf.Repeat(_hue + Time.deltaTime / RainbowCycleSeconds, 1f);
                SetColor(Color.HSVToRGB(_hue, RainbowSaturation, 1f));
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

        private void FollowBoard()
        {
            // The rider's rig is normally built before this component exists; if it was not, the
            // board turns up here
            if (_board == null && _clearPending) _board = FindBoard();

            // The end that trails: the board's tail riding regular, its nose riding switch
            Vector3 tail = _board != null
                ? TailEnd(_board.TransformPoint(0f, 0f, -TailOffset), _board.TransformPoint(0f, 0f, TailOffset), transform.forward)
                : transform.position;
            tail += Vector3.up * LiftAboveBoard;

            for (int i = 0; i < _ribbons.Length; i++)
            {
                _ribbons[i].transform.position = tail;
            }
        }
    }
}
