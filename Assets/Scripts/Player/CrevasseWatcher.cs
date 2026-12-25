using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using Shredsquatch.Audio;
using Shredsquatch.Core;
using Shredsquatch.Terrain;
using Shredsquatch.Tricks;
using Shredsquatch.UI;

namespace Shredsquatch.Player
{
    /// <summary>
    /// Watches for the rider dropping into a crevasse. Then the fall, the dark and the squash,
    /// and the run ends (RunEndReason.Crevasse). On the way there it warns: CREVASSE on the HUD
    /// (an arrow the quicker way round one dead ahead, a plain alarm on the side of one close
    /// beside the line) and a creak from the ice, once for each crevasse.
    /// </summary>
    public class CrevasseWatcher : MonoBehaviour
    {
        // Dropping in: below the rim by this much over an open crevasse...
        private const float DropDepth = 1.2f;
        // ...or hanging on its lip with nothing under the board, at about rim height, this long
        private const float LipHangTime = 0.35f;
        private const float LipHangDepth = -0.3f;
        // ...or below the rim just beside the slot (dropped in and carried under its edge)
        private const double UnderRimMargin = 3;

        // Skimming over a gap too short to fall into (CrevasseCarry): the board is held this far over the rim, clear of
        // the far lip, and comes down at this much more than the slope falls, so it touches down there
        private const float SkimHeight = 0.15f;
        private const float SkimFall = 1f;
        private const float SkimDepth = 0.5f;        // nobody is hauled up from further under the rim than this (m)

        // The fall
        private const float SquashDepth = 12f;       // the bottom of the drop, below the rim
        private const float SquashTime = 1.3f;       // the bottom comes by this long after the drop at the latest
        private const float EndTime = 2f;            // the run ends this long after the drop, in the black
        private const float LookDownPitch = 70f;
        private const float SquashShake = 6f;        // degrees of jitter
        private const int FadeSortingOrder = 15;     // over the HUD, under the menus (20)

        // The warning
        private const string Label = "CREVASSE";
        private const int WarningPriority = 1;       // its side of the HUD over a gust's or a boulder's (0): only this ends the run
        private const float CreakVolume = 0.9f;
        private const int CreakMemory = 8;           // a ladder's rungs and what lies beside them

        private SnowboardPhysics _physics;
        private TrickController _trick;
        private FirstPersonCamera _camera;
        private TerrainGenerator _terrain;
        private bool _terrainSought;
        private bool _subscribed;

        private readonly List<Crevasse> _scratch = new List<Crevasse>(16);
        private readonly long[] _creaked = new long[CreakMemory];
        private int _creakedCount;
        private int _creakedNext;

        private float _overHoleTime;

        // The fall
        private Crevasse _slot;
        private bool _haveSlot;
        private float _fallTime;
        private float _rimY;
        private Vector3 _carry;
        private bool _squashed;
        private float _squashTime;                   // when the bottom came, after the drop
        private bool _endSent;
        private bool _lookOverridden;

        // The dark
        private Canvas _fadeCanvas;
        private Image _fadeImage;
        private float _fadeAlpha;
        private bool _fadeFailed;

        /// <summary>True from the moment the rider drops in until the run is reset.</summary>
        public bool IsFalling { get; private set; }

        /// <summary>The terrain whose crevasses are watched (found by itself if never handed over).</summary>
        public TerrainGenerator Terrain => FindTerrain();

        public void SetTerrain(TerrainGenerator terrain)
        {
            _terrain = terrain;
            _terrainSought = terrain != null;

            if (_physics == null) _physics = GetComponent<SnowboardPhysics>();
            if (_physics != null) _physics.SetTerrain(terrain);
        }

        private void Awake()
        {
            _physics = GetComponent<SnowboardPhysics>();
            _trick = GetComponent<TrickController>();
            CourseOrigin.Shifted += HandleShifted;
        }

        private void Start()
        {
            if (GameManager.Instance != null)
            {
                GameManager.Instance.OnRunStarted += HandleRunStarted;
                GameManager.Instance.OnReturnedToMenu += HandleReturnedToMenu;
                GameManager.Instance.OnRunKept += HandleRunKept;
                _subscribed = true;
            }

            if (_physics != null) _physics.OnMotionReset += HandleMotionReset;
        }

        private void OnDestroy()
        {
            CourseOrigin.Shifted -= HandleShifted;

            if (_subscribed && GameManager.Instance != null)
            {
                GameManager.Instance.OnRunStarted -= HandleRunStarted;
                GameManager.Instance.OnReturnedToMenu -= HandleReturnedToMenu;
                GameManager.Instance.OnRunKept -= HandleRunKept;
            }

            if (_physics != null) _physics.OnMotionReset -= HandleMotionReset;

            if (_fadeCanvas != null) Destroy(_fadeCanvas.gameObject);
        }

        // The world moved: the rim is a world height. The slot is the layout's, on the course.
        private void HandleShifted(Vector3 delta)
        {
            _rimY += delta.y;
        }

        private void HandleRunStarted()
        {
            ResetState();
            ForgetCreaks();
        }

        private void HandleReturnedToMenu()
        {
            ResetState();
            ForgetCreaks();
        }

        // Nobody comes out of one: from the edge on the run is over, whatever becomes of the page
        private void HandleRunKept(KeptRun run)
        {
            if (!IsFalling || run.Over) return;
            run.Over = true;
            run.EndReason = RunEndReason.Crevasse;
        }

        /// <summary>Teleport, run start or recovery: whatever fall there was is over.</summary>
        private void HandleMotionReset()
        {
            ResetState();
        }

        private void ResetState()
        {
            IsFalling = false;
            _haveSlot = false;
            _fallTime = 0f;
            _overHoleTime = 0f;
            _carry = Vector3.zero;
            _squashed = false;
            _squashTime = 0f;
            _endSent = false;

            SetFade(0f);

            if (_lookOverridden)
            {
                _lookOverridden = false;
                if (_camera != null) _camera.SetLookOverride(false, 0f);
            }

            // A terrain that was missing is looked for again
            if (_terrain == null) _terrainSought = false;
        }

        private void Update()
        {
            GameManager game = GameManager.Instance;
            if (game == null || game.CurrentState != GameState.Playing) return;

            if (IsFalling)
            {
                UpdateFall(Time.deltaTime);
                return;
            }

            if (_physics == null) return;

            // Nothing to watch for until a crevasse could be in range
            Vector3 p = transform.position;
            double z = CourseOrigin.CourseZ(p.z);
            if (z < GlacierLayout.StartZ + GlacierLayout.CrevasseInset - CrevasseAhead.MostRange - 10.0) return;

            TerrainGenerator terrain = FindTerrain();
            if (terrain == null) return;

            int seed = terrain.Seed;
            TerrainFeatureSettings features = terrain.Features;
            if (!GlacierLayout.Enabled(features)) return;

            // Between the ice fields (the course's couloir, tree line and moguls) there is nothing to
            // watch for either: as above the glacier, no hang on a lip carries over
            if (!GlacierLayout.CrevassesNear(seed, features, z, CrevasseAhead.MostRange + 10.0))
            {
                _overHoleTime = 0f;
                return;
            }

            if (CheckDrop(terrain, seed, features, p)) return;
            Warn(seed, features, p);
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

        // ------------------------------------------------------------------ dropping in

        /// <summary>True when the rider has gone into a crevasse this frame (and the fall has begun).</summary>
        private bool CheckDrop(TerrainGenerator terrain, int seed, TerrainFeatureSettings features, Vector3 p)
        {
            bool over = GlacierLayout.IsCrevasse(seed, features, p.x, CourseOrigin.CourseZ(p.z));

            // The ground's height here: over a hole, the height of its rim. Where one lip stands higher
            // than the other that is the lower one, so a jump up to the high bank or down from it is
            // not taken for a drop until it is under both
            if (!terrain.TryGetGroundHeight(p.x, p.z, out float rim))
            {
                _overHoleTime = 0f;
                return false;
            }
            if (over) rim -= (float)GlacierLayout.LipRise(seed, features, p.x, CourseOrigin.CourseZ(p.z));
            float depth = rim - p.y;
            if (over && depth > LipHangDepth && depth < SkimDepth && Skims(terrain, seed, features, p, rim)) return false;

            bool drop;
            if (over)
            {
                // Only time spent down at the rim counts, not flying across the hole: a jump that
                // comes down on the far lip is carried onto it long before this runs out
                _overHoleTime = depth > LipHangDepth ? _overHoleTime + Time.deltaTime : 0f;
                drop = depth > DropDepth || (!_physics.IsGrounded && _overHoleTime > LipHangTime);
            }
            else
            {
                _overHoleTime = 0f;
                drop = depth > DropDepth && GlacierLayout.NearCrevasse(seed, features, p.x, CourseOrigin.CourseZ(p.z), UnderRimMargin);
            }

            if (!drop) return false;

            BeginFall(seed, features, p, rim);
            return true;
        }

        /// <summary>
        /// True while the board skims over a gap in the ice too short, at its speed, to fall into: it
        /// is held at the rim's height, or the far lip's edge would stop it dead.
        /// </summary>
        private bool Skims(TerrainGenerator terrain, int seed, TerrainFeatureSettings features, Vector3 p, float rim)
        {
            if (_physics.IsGrounded || _physics.MovementLocked) return false;
            Vector3 v = _physics.Velocity;
            if (!CrevasseCarry.Carries(seed, features, p.x, CourseOrigin.CourseZ(p.z), v.x, v.z)) return false;

            const float look = 0.1f;     // seconds
            float falls = terrain.TryGetGroundHeight(p.x + v.x * look, p.z + v.z * look, out float next) ? (rim - next) / look : 0f;
            _physics.SkimOver(rim + SkimHeight, Mathf.Max(0f, falls) + SkimFall);
            _overHoleTime = 0f;
            return true;
        }

        private void BeginFall(int seed, TerrainFeatureSettings features, Vector3 p, float rim)
        {
            IsFalling = true;
            _fallTime = 0f;
            _rimY = rim;
            _squashed = false;
            _endSent = false;
            _haveSlot = FindSlot(seed, features, p.x, CourseOrigin.CourseZ(p.z), out _slot);

            // Keep some of the ride's own motion, but never so much that it carries the rider
            // through a wall. Carried in under the edge: back over the slot (the walls are only drawn inside it)
            Vector3 v = _physics.Velocity;
            Vector3 start = p;
            double velX = v.x, velZ = v.z;
            if (_haveSlot)
            {
                double x = p.x, z = CourseOrigin.CourseZ(p.z);
                CrevasseRoom.Enter(in _slot, ref x, ref z, ref velX, ref velZ);
                start = new Vector3((float)x, p.y, CourseOrigin.WorldZ(z));
            }
            _carry = new Vector3((float)velX, 0f, (float)velZ);

            _physics.BeginCrevasseFall(_carry);
            if ((start - p).sqrMagnitude > 1e-4f) transform.position = start;

            // Whatever combo was going is lost down there
            if (_trick != null) _trick.EndCombo(false);

            // Stare down into the dark
            FirstPersonCamera view = FindCamera();
            if (view != null)
            {
                view.SetLookOverride(true, LookDownPitch);
                _lookOverridden = true;
            }

            ToyAudio.Play(ToyCue.CrevasseFall);
            if (GameFeedback.Instance != null) GameFeedback.Instance.TriggerRumble(0.4f, 0.2f, 0.35f);

            if (GameManager.Instance != null) GameManager.Instance.KeepRun();
        }

        /// <summary>The crevasse the rider went into: the one over (or nearest to) x and course z.</summary>
        private bool FindSlot(int seed, TerrainFeatureSettings features, double x, double z, out Crevasse slot)
        {
            _scratch.Clear();
            double reach = UnderRimMargin + 1;
            GlacierLayout.CrevassesInRect(seed, features, x - reach, z - reach, x + reach, z + reach, _scratch);

            return CrevasseRoom.Find(_scratch, x, z, out slot);
        }

        // ------------------------------------------------------------------ the fall

        private void UpdateFall(float dt)
        {
            _fallTime += dt;

            if (!_squashed)
            {
                SteerFall(dt);

                float depth = _rimY - transform.position.y;
                if (depth >= SquashDepth || _fallTime >= SquashTime) Squash();
            }

            // Some light is left until just after the bottom, so the squash's shake is seen; it
            // is black when the run ends, however long the last frames took
            bool over = _fallTime >= EndTime;
            SetFade(over ? 1f : CrevasseDark.At(_fallTime, _squashed ? _squashTime : -1f));

            if (!_endSent && over)
            {
                _endSent = true;
                GameManager.Instance?.EndRun(RunEndReason.Crevasse);
            }
        }

        /// <summary>The ride's own motion dies away and the rider is eased toward the middle of the slot.</summary>
        private void SteerFall(float dt)
        {
            if (_physics == null) return;

            Vector3 drift = Vector3.zero;
            if (_haveSlot)
            {
                Vector3 p = transform.position;
                double velX = _carry.x, velZ = _carry.z;
                CrevasseRoom.Steer(in _slot, p.x, CourseOrigin.CourseZ(p.z), dt, ref velX, ref velZ, out double driftX, out double driftZ);
                _carry = new Vector3((float)velX, 0f, (float)velZ);
                drift = new Vector3((float)driftX, 0f, (float)driftZ);
            }

            _physics.SetCrevasseDrift(drift);
        }

        /// <summary>The bottom, in the last of the light: a dead stop, a thump and a hard shake, then black.</summary>
        private void Squash()
        {
            _squashed = true;
            _squashTime = _fallTime;
            if (_physics != null) _physics.StopCrevasseFall();

            ToyAudio.Play(ToyCue.CrevasseSquash);

            if (GameFeedback.Instance != null)
            {
                GameFeedback.Instance.TriggerScreenShake(SquashShake);
                GameFeedback.Instance.TriggerRumble(1f, 1f, 0.6f);
            }
            else
            {
                FirstPersonCamera view = FindCamera();
                if (view != null) view.AddShake(SquashShake);
            }
        }

        private FirstPersonCamera FindCamera()
        {
            if (_camera == null) _camera = GetComponentInChildren<FirstPersonCamera>(true);
            return _camera;
        }

        // ------------------------------------------------------------------ the warning

        private void Warn(int seed, TerrainFeatureSettings features, Vector3 p)
        {
            // Along the way the rider is moving; standing still, the way they face
            Vector3 v = _physics.Velocity;
            double dirX = v.x;
            double dirZ = v.z;
            if (dirX * dirX + dirZ * dirZ < 1.0)
            {
                Vector3 forward = transform.forward;
                dirX = forward.x;
                dirZ = forward.z;
            }

            double z = CourseOrigin.CourseZ(p.z);
            CrevasseWarning warning = CrevasseAhead.Scan(seed, features, p.x, z, dirX, dirZ, _scratch,
                CrevasseAhead.RangeAt(System.Math.Sqrt((double)v.x * v.x + (double)v.z * v.z)));
            if (!warning.Found) return;

            HUDController hud = HUDController.Instance;
            if (hud != null)
            {
                if (warning.OnLine)
                {
                    // Dead ahead: point the quicker way round
                    bool left = CrevasseAhead.WayOutLeft(warning.Crevasse, p.x, z, dirX, dirZ, warning.Distance);
                    hud.ShowHazard(left, !left, Label, true, WarningPriority);
                }
                else
                {
                    // Close beside the line: an alarm on that side, not an arrow toward it
                    hud.ShowHazard(warning.Left, warning.Right, Label, false, WarningPriority);
                }
            }

            if (!HasCreaked(warning.Id))
            {
                RememberCreak(warning.Id);
                var from = new Vector3((float)warning.NearestX, p.y, CourseOrigin.WorldZ(warning.NearestZ));
                ToyAudio.PlayAt(ToyCue.CrevasseCreak, from, CreakVolume);
            }
        }

        private bool HasCreaked(long id)
        {
            for (int i = 0; i < _creakedCount; i++)
            {
                if (_creaked[i] == id) return true;
            }
            return false;
        }

        private void RememberCreak(long id)
        {
            _creaked[_creakedNext] = id;
            _creakedNext = (_creakedNext + 1) % CreakMemory;
            if (_creakedCount < CreakMemory) _creakedCount++;
        }

        private void ForgetCreaks()
        {
            _creakedCount = 0;
            _creakedNext = 0;
        }

        // ------------------------------------------------------------------ the dark

        /// <summary>Black over the view (alpha 0-1), on its own canvas over the HUD and under the menus.</summary>
        private void SetFade(float alpha)
        {
            alpha = Mathf.Clamp01(alpha);
            if (alpha <= 0f)
            {
                _fadeAlpha = 0f;
                if (_fadeCanvas != null && _fadeCanvas.gameObject.activeSelf) _fadeCanvas.gameObject.SetActive(false);
                return;
            }

            if (Mathf.Approximately(alpha, _fadeAlpha) && _fadeCanvas != null && _fadeCanvas.gameObject.activeSelf) return;
            if (!EnsureFade()) return;

            _fadeAlpha = alpha;
            _fadeImage.color = new Color(0f, 0f, 0f, alpha);
            if (!_fadeCanvas.gameObject.activeSelf) _fadeCanvas.gameObject.SetActive(true);
        }

        private bool EnsureFade()
        {
            if (_fadeCanvas != null && _fadeImage != null) return true;
            if (_fadeFailed) return false;

            try
            {
                Canvas canvas = UiFactory.CreateCanvas("Crevasse Dark", FadeSortingOrder);

                // Never in the way of a click meant for the menus over it
                var raycaster = canvas.GetComponent<GraphicRaycaster>();
                if (raycaster != null) raycaster.enabled = false;

                var dark = new GameObject("Dark", typeof(RectTransform));
                dark.layer = canvas.gameObject.layer;
                dark.transform.SetParent(canvas.transform, false);

                var rect = (RectTransform)dark.transform;
                rect.anchorMin = Vector2.zero;
                rect.anchorMax = Vector2.one;
                rect.offsetMin = Vector2.zero;
                rect.offsetMax = Vector2.zero;

                var image = dark.AddComponent<Image>();
                image.color = new Color(0f, 0f, 0f, 0f);
                image.raycastTarget = false;

                canvas.gameObject.SetActive(false);
                _fadeCanvas = canvas;
                _fadeImage = image;
                return true;
            }
            catch (System.Exception ex)
            {
                // The fall still plays and the run still ends; only the dark is missing
                _fadeFailed = true;
                Debug.LogWarning("[CrevasseWatcher] No fade to black: " + ex.Message);
                return false;
            }
        }
    }
}
