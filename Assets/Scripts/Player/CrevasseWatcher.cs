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

        // The fall
        private const float SquashDepth = 12f;       // the bottom of the drop, below the rim
        private const float SquashTime = 1.3f;       // the bottom comes by this long after the drop at the latest
        private const float EndTime = 2f;            // the run ends this long after the drop, in the black
        private const float LookDownPitch = 70f;
        private const float CarryDecay = 4f;         // per second: the ride's own motion dies away
        private const float CentreGain = 1.5f;       // per second, toward the middle of the slot
        private const float MaxCentreSpeed = 2f;     // m/s
        private const float WallMargin = 1.5f;       // kept between the rider and the walls, metres
        private const float EndMargin = 6f;          // kept from the slot's ends while carried along it
        private const float SquashShake = 6f;        // degrees of jitter
        private const int FadeSortingOrder = 15;     // over the HUD, under the menus (20)

        // The warning
        private const string Label = "CREVASSE";
        private const int WarningPriority = 1;       // its side of the HUD over a gust's or a boulder's (0): only this ends the run
        private const float CreakVolume = 0.9f;
        private const int CreakMemory = 4;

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
            if (z < GlacierLayout.StartZ + GlacierLayout.CrevasseInset - CrevasseAhead.Range - 10.0) return;

            TerrainGenerator terrain = FindTerrain();
            if (terrain == null) return;

            int seed = terrain.Seed;
            TerrainFeatureSettings features = terrain.Features;
            if (!GlacierLayout.Enabled(features)) return;

            // Between the ice fields (the course's couloir, tree line and moguls) there is nothing to
            // watch for either: as above the glacier, no hang on a lip carries over
            if (!GlacierLayout.CrevassesNear(seed, features, z, CrevasseAhead.Range + 10.0))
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

        private void BeginFall(int seed, TerrainFeatureSettings features, Vector3 p, float rim)
        {
            IsFalling = true;
            _fallTime = 0f;
            _rimY = rim;
            _squashed = false;
            _endSent = false;
            _haveSlot = FindSlot(seed, features, p.x, CourseOrigin.CourseZ(p.z), out _slot);

            // Keep some of the ride's own motion, but never so much that it carries the rider
            // through a wall: it dies away (CarryDecay) within the room there is
            Vector3 v = _physics.Velocity;
            _carry = new Vector3(v.x, 0f, v.z);
            Vector3 start = p;
            if (_haveSlot)
            {
                SlotSpanAt(p.z, out float minX, out float maxX);
                float left = minX + WallMargin;
                float right = maxX - WallMargin;
                if (left > right) left = right = (minX + maxX) * 0.5f;

                float slotTop = CourseOrigin.WorldZ(_slot.MinZ);
                float slotBottom = CourseOrigin.WorldZ(_slot.MaxZ);
                float top = slotTop + EndMargin;
                float bottom = slotBottom - EndMargin;
                if (top > bottom) top = bottom = (slotTop + slotBottom) * 0.5f;

                // Carried in under the edge: back over the slot (the walls are only drawn inside it)
                start.x = Mathf.Clamp(p.x, left, right);
                start.z = Mathf.Clamp(p.z, slotTop + WallMargin, slotBottom - WallMargin);

                _carry.x = Mathf.Clamp(_carry.x, (left - start.x) * CarryDecay, (right - start.x) * CarryDecay);
                _carry.z = Mathf.Clamp(_carry.z, Mathf.Min(0f, (top - start.z) * CarryDecay),
                    Mathf.Max(0f, (bottom - start.z) * CarryDecay));
            }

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
            slot = default;
            _scratch.Clear();
            double reach = UnderRimMargin + 1;
            GlacierLayout.CrevassesInRect(seed, features, x - reach, z - reach, x + reach, z + reach, _scratch);

            double best = double.MaxValue;
            for (int i = 0; i < _scratch.Count; i++)
            {
                double distance = _scratch[i].Distance(x, z);
                if (distance < best)
                {
                    best = distance;
                    slot = _scratch[i];
                }
            }
            return best < double.MaxValue;
        }

        /// <summary>The open span across the slot (world x) at the row of world z, clamped to the slot's rows.</summary>
        private void SlotSpanAt(float z, out float minX, out float maxX)
        {
            int row = (int)System.Math.Floor(CourseOrigin.CourseZ(z) / GlacierLayout.Quad);
            if (row < _slot.Top) row = _slot.Top;
            else if (row >= _slot.Bottom) row = _slot.Bottom - 1;

            if (_slot.TryGetSpan(row, out int first, out int end))
            {
                minX = first * (float)GlacierLayout.Quad;
                maxX = end * (float)GlacierLayout.Quad;
            }
            else
            {
                minX = (float)_slot.MinX;
                maxX = (float)_slot.MaxX;
            }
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

            _carry *= Mathf.Exp(-CarryDecay * dt);
            Vector3 drift = _carry;

            if (_haveSlot)
            {
                Vector3 p = transform.position;
                SlotSpanAt(p.z, out float minX, out float maxX);
                float middle = (minX + maxX) * 0.5f;
                drift.x += Mathf.Clamp((middle - p.x) * CentreGain, -MaxCentreSpeed, MaxCentreSpeed);

                float top = CourseOrigin.WorldZ(_slot.MinZ) + WallMargin;
                float bottom = CourseOrigin.WorldZ(_slot.MaxZ) - WallMargin;
                if (p.z < top) drift.z += Mathf.Min((top - p.z) * CentreGain, MaxCentreSpeed);
                else if (p.z > bottom) drift.z -= Mathf.Min((p.z - bottom) * CentreGain, MaxCentreSpeed);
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
            CrevasseWarning warning = CrevasseAhead.Scan(seed, features, p.x, z, dirX, dirZ, _scratch);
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
