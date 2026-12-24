using UnityEngine;
using UnityEngine.UI;
using Shredsquatch.Audio;
using Shredsquatch.Core;
using Shredsquatch.Modes;
using Shredsquatch.Terrain;
using Shredsquatch.UI;

namespace Shredsquatch.Player
{
    /// <summary>
    /// Watches the rider over the frozen lake's thin ice (LakeLayout, ThinIceRules). It names the thin ice ahead on
    /// the HUD and groans once a field; on it, below the speed at which it is quite sound, it cracks round the
    /// board; below the speed at which it holds it says SPEED UP! and strains; and when it gives way the rider goes
    /// into the water: a dunk (CrashHandler.Dunk), never the end of the run. A white fades over it and the rider is
    /// back on thick ice past that field. Nothing here is dark or frightening, and nobody is under water.
    ///
    /// Nothing strains in the air, on a rail or a deck, for a rider who is down, getting up or still flashing after
    /// a fall. With a hurt skier on the sled the ice is as kind as on Easy, at every difficulty.
    /// </summary>
    public class ThinIceWatcher : MonoBehaviour
    {
        public const string AheadLabel = "THIN ICE", SlowLabel = "SPEED UP!";
        public const string Hint = "TUCK TO KEEP YOUR SPEED";

        private const int WarningPriority = 1;      // as a crevasse's: only one of the two is ever near
        private const float LookEvery = 0.1f;       // seconds between two looks ahead
        private const double GroanEvery = 60;       // metres on from the last groan before the ice groans again
        private const float HintSeconds = 6f;
        private const float HoleKept = 320f;        // metres behind the rider before the hole is put away
        private const int FadeSortingOrder = 15;    // over the HUD, under the menus (20), as CrevasseWatcher's

        // The white: coming in for FadeIn seconds, all there FadeSpare before the rider is moved (at the dunk's
        // own length, _dunkSeconds), kept as long after it, and gone FadeOut later
        private const float FadeSpare = 0.12f, FadeIn = 0.5f, FadeOut = 0.5f;
        private const float BobSound = 0.7f / WipeoutRules.DunkSeconds;     // share of the dunk
        private static readonly Color White = new Color(0.86f, 0.95f, 1f);

        private SnowboardPhysics _physics;
        private CrashHandler _crash;
        private TerrainGenerator _terrain;
        private bool _terrainSought;
        private bool _subscribed;

        private float _untilCrack;
        private float _untilLook;
        private bool _thinAhead;
        private double _groanedAt = double.NegativeInfinity;
        private bool _hinted;

        private ThinIceWater _water;
        private bool _waterFailed;
        private float _dunkSeconds = WipeoutRules.DunkSeconds;      // how long this one is
        private float _dunkTime = -1f;              // seconds since the ice broke; below 0 for no dunk going on
        private bool _bobbed;

        private Canvas _fadeCanvas;
        private Image _fadeImage;
        private bool _fadeFailed;

        /// <summary>How far the ice under the board is gone: 0 sound, 1 broken.</summary>
        public float Strain { get; private set; }

        /// <summary>From the ice breaking until the white has gone again.</summary>
        public bool IsDunking => _dunkTime >= 0f;

        /// <summary>How white the view is, 0 to 1.</summary>
        public float FadeAlpha { get; private set; }

        /// <summary>What is seen of it, or null before the rider has been near thin ice.</summary>
        public ThinIceWater Water => _water;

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
                GameManager.Instance.OnRunStarted += HandleRunStarted;
                GameManager.Instance.OnReturnedToMenu += HandleReturnedToMenu;
                _subscribed = true;
            }
            if (_physics != null) _physics.OnMotionReset += ResetState;
        }

        private void OnDestroy()
        {
            CourseOrigin.Shifted -= HandleShifted;
            if (_subscribed && GameManager.Instance != null)
            {
                GameManager.Instance.OnRunStarted -= HandleRunStarted;
                GameManager.Instance.OnReturnedToMenu -= HandleReturnedToMenu;
            }
            if (_physics != null) _physics.OnMotionReset -= ResetState;
            if (_fadeCanvas != null) Destroy(_fadeCanvas.gameObject);
            _water?.Destroy();
        }

        // The world moved. Everything else here is on the course, or a speed or a time
        private void HandleShifted(Vector3 delta)
        {
            _water?.Shift(delta);
        }

        private void HandleRunStarted()
        {
            ResetState();
            _hinted = false;
        }

        private void HandleReturnedToMenu()
        {
            ResetState();
            _hinted = false;
        }

        /// <summary>A new run, the menu, or a teleport: whatever was going on is over. (A dunk's own move to thick ice is none of these.)</summary>
        private void ResetState()
        {
            Strain = 0f;
            _untilCrack = 0f;
            _untilLook = 0f;
            _thinAhead = false;
            _groanedAt = double.NegativeInfinity;
            _dunkTime = -1f;
            SetFade(0f);
            _water?.Clear();
            if (_terrain == null) _terrainSought = false;
        }

        private void Update()
        {
            GameManager game = GameManager.Instance;
            if (game == null || _physics == null || _crash == null) return;
            if (game.CurrentState != GameState.Playing)
            {
                // The run ended in the water (a skier was on the sled): its results are not read through the white
                if (IsDunking && game.CurrentState != GameState.Paused) EndDunk();
                return;
            }

            float dt = Time.deltaTime;
            _water?.Step(dt);
            if (IsDunking)
            {
                UpdateDunk(dt);
                return;
            }

            Vector3 p = transform.position;
            double z = CourseOrigin.CourseZ(p.z);
            float kmh = _physics.CurrentSpeedKmh;
            float ahead = ThinIceRules.WarnAhead(kmh);
            if (!LakeLayout.Reaches(z - HoleKept, z + ahead))
            {
                Strain = 0f;
                if (_water != null && _water.HoleShown) _water.Clear();
                return;
            }

            TerrainGenerator terrain = FindTerrain();
            if (terrain == null || !LakeLayout.On(terrain.Features)) return;
            if (AudioManager.Instance != null) AudioManager.Instance.PrepareLakeClips();
            int seed = terrain.Seed;
            Difficulty difficulty = game.CurrentDifficulty;

            GiveHint(seed, p.x, z, difficulty);
            if (_water != null && _water.HoleShown && p.z - _water.HoleAt.z > HoleKept) _water.Clear();

            bool towing = game.CurrentRun != null && game.CurrentRun.Towing;
            bool rests = _physics.IsGrounded && _physics.GroundIsTerrain && _physics.CurrentGrindSurface == null;
            bool over = LakeLayout.ThinAt(seed, p.x, z);
            bool onThin = over && rests && _crash.Vulnerable;
            Strain = ThinIceRules.Step(Strain, kmh, onThin, difficulty, towing, dt);

            Warn(seed, p, z, kmh, ahead, over, difficulty, towing, dt);
            if (onThin && kmh < ThinIceRules.CracksBelow(difficulty, towing)) Crackle(terrain, p, dt);
            else _untilCrack = 0f;

            if (onThin && ThinIceRules.Breaks(Strain)) TryDunk(terrain, seed, p, z);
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

        // ------------------------------------------------------------------ the warnings

        // Once a run, on Easy, as the first of a lake's ice comes under the board
        private void GiveHint(int seed, float x, double z, Difficulty difficulty)
        {
            if (_hinted || difficulty != Difficulty.Easy || LakeLayout.IceAt(seed, x, z) <= 0) return;
            HUDController hud = HUDController.Instance;
            if (hud == null || hud.IsPromptVisible) return;
            _hinted = true;
            hud.ShowPrompt(Hint, HintSeconds);
        }

        private void Warn(int seed, Vector3 p, double z, float kmh, float ahead, bool over, Difficulty difficulty, bool towing, float dt)
        {
            _untilLook -= dt;
            if (_untilLook <= 0f)
            {
                _untilLook = LookEvery;
                Vector3 v = _physics.Velocity;
                bool rolls = v.x * v.x + v.z * v.z > 1f;
                Vector3 way = rolls ? v : transform.forward;
                _thinAhead = ThinIceRules.IsAhead(seed, p.x, z, way.x, way.z, ahead);
            }
            if (!_thinAhead && !over) return;
            if (_crash.IsDown) return;

            HUDController hud = HUDController.Instance;
            if (hud != null) hud.ShowHazard(true, true, kmh < ThinIceRules.Holds(difficulty, towing) ? SlowLabel : AheadLabel, false, WarningPriority);

            if (z < _groanedAt + GroanEvery && z > _groanedAt - GroanEvery) return;
            _groanedAt = z;
            ToyAudio.Play(ToyCue.IceGroan);
        }

        // The ice cracks round the board, the faster and the wider the nearer it is to going
        private void Crackle(TerrainGenerator terrain, Vector3 p, float dt)
        {
            _untilCrack -= dt;
            if (_untilCrack > 0f) return;
            _untilCrack = ThinIceRules.CrackGap(Strain);

            ToyAudio.Play(ToyCue.IceCrack, 0.55f + 0.45f * Strain);
            Vector3 v = _physics.Velocity;
            if (EnsureWater(terrain))
            {
                float lead = Random.Range(0.1f, 0.3f);
                _water.Crack(p.x + v.x * lead + Random.Range(-0.9f, 0.9f), p.z + v.z * lead + Random.Range(-0.5f, 0.9f),
                    Random.Range(0f, 360f), 0.8f + 1.3f * Strain);
            }
            if (Strain <= 0f || GameFeedback.Instance == null) return;
            GameFeedback.Instance.TriggerScreenShake(0.35f + 0.9f * Strain);
            GameFeedback.Instance.TriggerRumble(0.1f + 0.3f * Strain, 0.15f + 0.35f * Strain, 0.1f);
        }

        // ------------------------------------------------------------------ the dunk

        private void TryDunk(TerrainGenerator terrain, int seed, Vector3 p, double z)
        {
            // No thick ice to come out on, or none of it built yet: the ice holds after all
            if (!LakeLayout.TryOutOfWater(seed, p.x, z, out double outX, out double outZ)) return;
            float x = (float)outX, worldZ = CourseOrigin.WorldZ(outZ);
            if (!terrain.TryGetGroundHeight(x, worldZ, out float y)) return;

            Strain = 0f;
            _dunkTime = 0f;
            _bobbed = false;
            if (EnsureWater(terrain)) _water.Break(p.x, p.z);
            ToyAudio.Play(ToyCue.IceBreak);
            if (GameFeedback.Instance != null) GameFeedback.Instance.TriggerRumble(0.5f, 0.3f, 0.35f);

            // Last: the wipeout may end the run (RescueDirector) or be refused
            if (!_crash.Dunk(new Vector3(x, y, worldZ))) EndDunk();
            else _dunkSeconds = _crash.Tumble.Seconds;      // not always DunkSeconds: a wipeout can be cut short
        }

        private void UpdateDunk(float dt)
        {
            _dunkTime += dt;
            if (!_bobbed && _dunkTime >= BobSound * _dunkSeconds)
            {
                _bobbed = true;
                ToyAudio.Play(ToyCue.WaterBob);
            }

            float full = _dunkSeconds - FadeSpare, held = _dunkSeconds + FadeSpare;
            float white = _dunkTime < held
                ? Mathf.Clamp01((_dunkTime - full + FadeIn) / FadeIn)
                : 1f - Mathf.Clamp01((_dunkTime - held) / FadeOut);
            SetFade(white);
            if (_dunkTime >= held + FadeOut) EndDunk();
        }

        private void EndDunk()
        {
            _dunkTime = -1f;
            SetFade(0f);
        }

        private bool EnsureWater(TerrainGenerator terrain)
        {
            if (_water != null) return true;
            if (_waterFailed) return false;
            try
            {
                _water = new ThinIceWater(terrain);
                return true;
            }
            catch (System.Exception ex)
            {
                // The ice still gives way and is still heard; only the cracks and the hole are missing
                _waterFailed = true;
                Debug.LogWarning("[ThinIceWatcher] No cracks and no hole are drawn: " + ex.Message);
                return false;
            }
        }

        // ------------------------------------------------------------------ the white

        private void SetFade(float alpha)
        {
            FadeAlpha = alpha;
            if (alpha <= 0f)
            {
                if (_fadeCanvas != null && _fadeCanvas.gameObject.activeSelf) _fadeCanvas.gameObject.SetActive(false);
                return;
            }
            if (!EnsureFade()) return;
            _fadeImage.color = new Color(White.r, White.g, White.b, alpha);
            if (!_fadeCanvas.gameObject.activeSelf) _fadeCanvas.gameObject.SetActive(true);
        }

        private bool EnsureFade()
        {
            if (_fadeCanvas != null && _fadeImage != null) return true;
            if (_fadeFailed) return false;
            try
            {
                Canvas canvas = UiFactory.CreateCanvas("Lake White", FadeSortingOrder);

                // Never in the way of a click meant for the menus over it
                var raycaster = canvas.GetComponent<GraphicRaycaster>();
                if (raycaster != null) raycaster.enabled = false;

                var white = new GameObject("White", typeof(RectTransform)) { layer = canvas.gameObject.layer };
                white.transform.SetParent(canvas.transform, false);
                var rect = (RectTransform)white.transform;
                rect.anchorMin = Vector2.zero;
                rect.anchorMax = Vector2.one;
                rect.offsetMin = Vector2.zero;
                rect.offsetMax = Vector2.zero;

                var image = white.AddComponent<Image>();
                image.raycastTarget = false;
                _fadeCanvas = canvas;
                _fadeImage = image;
                return true;
            }
            catch (System.Exception ex)
            {
                // The rider is still set down on thick ice; it is only seen
                _fadeFailed = true;
                Debug.LogWarning("[ThinIceWatcher] No fade to white: " + ex.Message);
                return false;
            }
        }
    }
}
