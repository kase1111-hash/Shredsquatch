using System;
using UnityEngine;
using Shredsquatch.Art;
using Shredsquatch.Core;
using Shredsquatch.Npc;
using Shredsquatch.Player;
using Shredsquatch.Sasquatch;
using Shredsquatch.Terrain;
using Shredsquatch.Throwing;
using Shredsquatch.UI;

namespace Shredsquatch.Yukigassen
{
    /// <summary>
    /// The snow gauntlet on top of the ice river, in every mode but Avalanche (the forts stand empty there). On the way to it this
    /// builds the set a piece a frame (YukigassenField) and brings the two teams out bay by bay as the rider comes down to them; the game is
    /// YukigassenSim's. A snowball that finds the rider turns them aside and costs a little speed, never a wipeout; one of
    /// theirs that finds a thrower puts that one out. At the finish line the count is paid, once to a river
    /// (GameManager.FinishYukigassen). A fault takes everything away with one warning. Nothing allocated a frame.
    /// </summary>
    public sealed partial class YukigassenDirector : MonoBehaviour
    {
        // Building begins this far above the start line, and this far past the finish all of it goes (m)
        private const float BuildReach = 450f, LeavePast = 300f;

        // The teams are out from this far ahead of the rider, with the light tree line, and to this far behind (m)
        private const float Ahead = 115f, AheadLight = 90f, Behind = 24f;
        private const int Pool = 11, LightPool = 6;

        // The banner goes up this far above the start line, and the wide aim opens (m)
        private const float BannerAhead = 110f;

        // Under this height over the ice the rider is not on it but below it, or down its side (m)
        private const float OnIce = -0.8f;

        private const float SettleSeconds = 0.25f, TeleportStep = 50f, BeastReach = 60f;
        private const int HighQuality = 2;
        private const string LitShader = "Universal Render Pipeline/Lit";

        public static YukigassenDirector Instance { get; private set; }

        private readonly YukigassenSim _sim = new YukigassenSim();
        private readonly YukigassenActor[] _actors = new YukigassenActor[Pool];
        private readonly YukigassenActor[] _at = new YukigassenActor[YukigassenLayout.Spots];
        private readonly PersonBodyCache _bodies = new PersonBodyCache("Thrower", PersonLooks.ShapeCount, YukigassenLooks.Count,
            look => (int)YukigassenLooks.Get(look).Shape, (look, tone) => YukigassenLooks.Get(look).Tone(tone), shape => NpcArt.BuildPerson((PersonShape)shape),
            _ => YukigassenLooks.Lit);
        private readonly NpcLineGate _ownGate = new NpcLineGate();
        private readonly int[] _lastLine = new int[YukigassenLines.TopicCount];

        private GameManager _manager;
        private GameObject _player;
        private Transform _rider;
        private SnowboardPhysics _physics;
        private CrashHandler _crash;
        private ProjectileThrower _thrower;
        private TerrainGenerator _terrain;
        private SasquatchAI _sasquatch;
        private Material _template;
        private bool _templateSearched;

        private YukigassenField _field;
        private YukigassenLayout _layout;
        private bool _empty, _light, _begun, _announced, _greeted;
        private int _made, _warmed;
        private float _nextSettle;
        private double _look;

        private Vector3 _origin, _riderPosition, _riderVelocity;
        private bool _hasRider, _quiet, _failed;
        private uint _rng = 0x6A09E667u;

        // With domain reload off in the editor, statics outlive the objects they point at
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Instance = null;
        }

        /// <summary>The game as it stands; null while there is none near.</summary>
        public YukigassenSim Sim => _begun ? _sim : null;

        /// <summary>The set; null until the first is on its way.</summary>
        public YukigassenField Field => _field;

        /// <summary>Who stands at a place now, or null.</summary>
        public YukigassenActor ActorAt(int spot) => _at[spot];

        internal Vector3 RiderPosition => _riderPosition;

        /// <summary>The run is over: they carry on behind the results without a word.</summary>
        internal bool Quiet => _quiet;

        internal NpcLineGate Gate => NpcDirector.Instance != null ? NpcDirector.Instance.Gate : _ownGate;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(this);
                return;
            }
            Instance = this;
            ResetLines();
            CourseOrigin.Shifted += HandleShifted;
        }

        private void Start()
        {
            EnsureSubscribed();
        }

        private void OnDestroy()
        {
            CourseOrigin.Shifted -= HandleShifted;
            Unsubscribe();
            OpenAim(false);
            _field?.Release();
            _bodies.Clear();
            if (Instance == this) Instance = null;
        }

        // The world moved: what is drawn goes with it
        private void HandleShifted(Vector3 delta)
        {
            _riderPosition += delta;
            _origin += delta;
            _field?.Shift(delta);
            for (int i = 0; i < _made; i++) _actors[i].Shift(delta);
        }

        public void SetPlayer(GameObject player)
        {
            _player = player;
            _rider = player != null ? player.transform : null;
            _physics = player != null ? player.GetComponent<SnowboardPhysics>() : null;
            _crash = player != null ? player.GetComponent<CrashHandler>() : null;
            _thrower = player != null ? player.GetComponent<ProjectileThrower>() : null;
            _template = null;
            _templateSearched = false;
            _hasRider = false;
        }

        public void SetTerrain(TerrainGenerator terrain)
        {
            _terrain = terrain;
            _nextSettle = 0f;
        }

        /// <summary>Everybody ducks from it.</summary>
        public void SetSasquatch(SasquatchAI sasquatch)
        {
            _sasquatch = sasquatch;
        }

        #region Runs

        private void EnsureSubscribed()
        {
            GameManager manager = GameManager.Instance;
            if (manager == _manager) return;
            Unsubscribe();
            _manager = manager;
            if (_manager == null) return;
            _manager.OnRunStarted += HandleRun;
            _manager.OnReturnedToMenu += HandleRun;
        }

        private void Unsubscribe()
        {
            if (_manager == null) return;
            _manager.OnRunStarted -= HandleRun;
            _manager.OnReturnedToMenu -= HandleRun;
            _manager = null;
        }

        // A run begins or is over and done with: nothing of the last one's is left
        private void HandleRun()
        {
            Clear();
            _hasRider = false;
            _nextSettle = 0f;
            _ownGate.Reset();
            ResetLines();
        }

        private void ResetLines()
        {
            for (int i = 0; i < _lastLine.Length; i++) _lastLine[i] = -1;
        }

        #endregion

        #region Per frame

        private void Update()
        {
            if (_failed) return;
            try
            {
                Tick();
            }
            catch (Exception e)
            {
                Fail(e);
            }
        }

        private void Fail(Exception e)
        {
            _failed = true;
            Report("The snow gauntlet switched off after an error: ", e);
            _begun = false;
            OpenAim(false);
            for (int i = 0; i < _made; i++)
            {
                if (_actors[i] != null) _actors[i].gameObject.SetActive(false);
            }
            _field?.Hide();
        }

        private static void Report(string what, Exception e)
        {
            Debug.LogWarning("[YukigassenDirector] " + what + e.Message);
        }

        private void Tick()
        {
            EnsureSubscribed();
            if (_manager == null || _rider == null || _terrain == null) return;
            GameState state = _manager.CurrentState;
            if (state != GameState.Playing && state != GameState.GameOver) return;
            _quiet = state != GameState.Playing;

            float real = Time.deltaTime, dt = Mathf.Min(real, 0.1f), now = Time.time;
            if (dt <= 0f) return;
            FollowRider(real);
            if (now >= _nextSettle)
            {
                _nextSettle = now + SettleSeconds;
                Settle();
            }
            if (_layout == null || !Prepare()) return;

            // With nobody there too: a wall is ridden down all the same
            if (!_quiet) Play(dt, now);
            BringOut();
            ShowTeams(dt, now);
            if (_quiet) _field.HideBalls();
            else _field.Show(_sim.Balls);
        }

        private void FollowRider(float dt)
        {
            Vector3 position = _rider.position, moved = position - _riderPosition;
            if (_hasRider && moved.sqrMagnitude <= TeleportStep * TeleportStep) _riderVelocity = Vector3.Lerp(_riderVelocity, moved / dt, 1f - Mathf.Exp(-14f * dt));
            else
            {
                // Put somewhere: that is no ride
                _riderVelocity = Vector3.zero;
                _nextSettle = 0f;
            }
            _hasRider = true;
            _riderPosition = position;
        }

        // Which river's gauntlet it is, if any
        private void Settle()
        {
            int seed = _terrain.Seed;
            TerrainFeatureSettings settings = _terrain.Features;
            double z = CourseOrigin.CourseZ(_riderPosition.z);
            if (!IceRiverLayout.On(settings) || !YukigassenLayout.TryNear(seed, settings, _riderPosition.x, z, BuildReach, LeavePast, out RiverPlace place, out _))
            {
                // Those out stay while the results are up
                if (!_quiet && _layout != null) Clear();
                return;
            }
            if (_layout != null && _layout.Seed == seed && _layout.Cycle == place.Cycle && _layout.Lane == place.Lane)
            {
                if (!_begun || _sim.Phase != YukigassenPhase.Waiting) return;
                _origin = OriginOf(_layout);
                _field.Settle(_origin);
                return;
            }
            if (_quiet) return;

            Clear();
            _layout = new YukigassenLayout(seed, place.Cycle, place.Lane);
            _look = TerrainFeatures.U01(seed, place.Lane, place.Cycle, YukigassenLayout.SaltYukigassenLook);
            GameMode mode = _manager.CurrentMode;
            _light = TerrainGenerator.LightTreeLine || mode == GameMode.Storm;
            // An avalanche is no day for a snowball fight, and nobody throws at a race
            _empty = mode == GameMode.Avalanche || !GameModes.HasStops(mode);
            if (_field == null) _field = new YukigassenField(transform, LightShowBodies.MaterialOf(_terrain.PlainMaterial), _light, QualitySettings.GetQualityLevel() >= HighQuality);
        }

        /// <summary>Where the start line crosses the river's middle, on top of the ice, in the world.</summary>
        private Vector3 OriginOf(YukigassenLayout layout)
        {
            const float v = IceRiverLayout.GauntletFrom;
            float x = IceRiverLayout.CentreX(layout.Seed, layout.Cycle, layout.Lane, v);
            double z = IceRiverLayout.Start(layout.Cycle) + v;
            float wz = CourseOrigin.WorldZ(z);
            IceRiverLayout.TryTop(layout.Seed, _terrain.Features, x, z, out float rise);
            return new Vector3(x, _terrain.GroundHeightAt(x, wz) + rise, wz);
        }

        // One thing a frame on the way there: the set, the people's meshes, their bodies. True once all of it stands
        private bool Prepare()
        {
            if (_begun) return true;
            if (!_field.IsReady)
            {
                _field.Build(_layout);
                return false;
            }
            if (!_empty)
            {
                if (_warmed < PersonLooks.ShapeCount)
                {
                    if (Wears(_warmed)) _bodies.Warm(_warmed);
                    _warmed++;
                    return false;
                }
                if (_made < (_light ? LightPool : Pool))
                {
                    _actors[_made] = NewActor();
                    _made++;
                    return false;
                }
            }

            PrepareSounds();
            _origin = OriginOf(_layout);
            _field.Place(_origin);
            _sim.Begin(_layout, _manager.CurrentDifficulty, _light);
            if (_empty) _sim.Leave();
            _announced = _empty;
            _begun = true;
            return true;
        }

        private static bool Wears(int shape)
        {
            for (int look = 0; look < YukigassenLooks.Count; look++) if ((int)YukigassenLooks.Get(look).Shape == shape) return true;
            return false;
        }

        private YukigassenActor NewActor()
        {
            var body = new GameObject("Thrower " + _made);
            body.transform.SetParent(transform, false);
            YukigassenActor actor = body.AddComponent<YukigassenActor>();
            actor.Build(this);
            return actor;
        }

        // The river is behind the rider, or the run is over: the set goes, and the bodies wait for the next
        private void Clear()
        {
            for (int i = 0; i < _at.Length; i++)
            {
                if (_at[i] != null) _at[i].Leave();
                _at[i] = null;
            }
            OpenAim(false);
            _begun = _announced = _greeted = false;
            _layout = null;
            _field?.Release();
            _field = null;
        }

        #endregion

        #region The teams

        // A body for everybody whose place the rider is near, one a frame
        private void BringOut()
        {
            if (_empty) return;
            float w = _riderPosition.z - _origin.z, ahead = _light ? AheadLight : Ahead;
            int next = -1;
            for (int i = 0; i < _at.Length; i++)
            {
                if (!_sim.Plays(i)) continue;
                float off = _layout.Spot[i].W - w;
                bool near = off < ahead && off > -Behind;
                if (_at[i] != null)
                {
                    if (near) continue;
                    _at[i].Leave();
                    _at[i] = null;
                }
                else if (near && (next < 0 || _layout.Spot[i].W < _layout.Spot[next].W)) next = i;
            }
            if (next < 0) return;

            YukigassenActor actor = FreeActor();
            YukigassenSpot spot = _layout.Spot[next];
            int look = YukigassenLooks.Of(spot.Side, next, _look);
            if (actor == null || !_bodies.TryGet(look, Template(), out Mesh mesh, out Material material)) return;
            actor.Appear(next, look, mesh, material, _field.Held(spot.Side), _field.Material, QualitySettings.GetQualityLevel() >= HighQuality);
            _at[next] = actor;
        }

        // One whose words still hang there only when there is nobody else: the bubble would go over to somebody new
        private YukigassenActor FreeActor()
        {
            YukigassenActor talking = null;
            for (int i = 0; i < _made; i++)
            {
                if (_actors[i].IsActive) continue;
                if (!_actors[i].IsTalking(Time.time)) return _actors[i];
                talking = _actors[i];
            }
            return talking;
        }

        private void ShowTeams(float dt, float now)
        {
            bool friendly = IsTowing || _sim.Phase == YukigassenPhase.Off;
            for (int i = 0; i < _at.Length; i++)
            {
                YukigassenActor actor = _at[i];
                if (actor == null) continue;
                YukigassenSpot spot = _layout.Spot[i];
                float yaw = _layout.Fort[spot.Fort].Yaw;
                actor.Tick(_sim.Throwers[i], _sim.Level.WindUp, _field.At(spot.U, spot.W, 0f), new Vector3(Mathf.Sin(yaw), 0f, Mathf.Cos(yaw)), friendly, dt, now);
            }
        }

        // A lit material of the rider's to copy
        private Material Template()
        {
            if (_templateSearched || _player == null) return _template;
            _templateSearched = true;
            Renderer[] renderers = _player.GetComponentsInChildren<Renderer>(true);
            for (int i = 0; i < renderers.Length; i++)
            {
                Material material = renderers[i] != null ? renderers[i].sharedMaterial : null;
                if (material == null || material.shader == null || material.shader.name != LitShader || material.renderQueue >= 3000) continue;
                _template = material;
                break;
            }
            return _template;
        }

        #endregion

        private bool IsTowing => _manager.CurrentRun != null && _manager.CurrentRun.Towing;

        private float Next01()
        {
            _rng ^= _rng << 13;
            _rng ^= _rng >> 17;
            _rng ^= _rng << 5;
            return (_rng >> 8) * (1f / 16777216f);
        }
    }
}
