using System;
using UnityEngine;
using Shredsquatch.Art;
using Shredsquatch.Core;
using Shredsquatch.Player;
using Shredsquatch.Procedural;
using Shredsquatch.Props;
using Shredsquatch.Sasquatch;
using Shredsquatch.Terrain;
using Shredsquatch.Toys;
using Shredsquatch.Tricks;

namespace Shredsquatch.Npc
{
    /// <summary>
    /// The other riders on the mountain: a few skiers and boarders at a time, out of the old ski
    /// films, riding near the player. They shout at the player, flee the Sasquatch, and swerve
    /// away and yell when a snowball or pellet hits them.
    ///
    /// Up to four pooled riders join from 300 m down, out of sight (in the fog or behind a rise
    /// ahead, or behind the player and faster, to overtake), never past the glacier limit, and
    /// leave when they fall far behind or away. The director moves them all from its own
    /// Update, so they share the player's position, the line gate and the physics buffers.
    /// Their bodies are built ahead, one a frame at a quiet moment (the title, or the first
    /// few hundred metres of a run), so a rider joining mid-run costs no more than a spawn.
    /// </summary>
    public class NpcDirector : MonoBehaviour
    {
        public static NpcDirector Instance { get; private set; }

        private const float FirstSpawnDelay = 2f;
        private const float SpawnRetry = 0.8f;
        private const float CheerRange = 40f;
        private const int SpawnAttempts = 6;
        private const string LitShader = "Universal Render Pipeline/Lit";

        /// <summary>The drawn snow is looked for this far above and below where it should be, metres.</summary>
        private const float SnowSearch = 1.5f;

        /// <summary>Things built ahead of the riders, one a frame: every archetype's body, then the snow of a hit.</summary>
        private const int WarmSteps = NpcArchetypes.Count + 1;

        // Hash salts (TerrainFeatures.Hash/U01): 81-89 are the riders'
        private const int SaltBehind = 81;
        private const int SaltDistance = 82;
        private const int SaltLateral = 83;
        private const int SaltArchetype = 84;
        private const int SaltStyle = 85;
        private const int SaltLine = 86;

        /// <summary>Salt for a rider's chance rolls (a word on a pass, a cheer).</summary>
        internal const int SaltChance = 87;

        /// <summary>Salt for a rider's coin-flip sides (which way to dodge).</summary>
        internal const int SaltSide = 88;

        private GameObject _player;
        private Transform _playerTransform;
        private SnowboardPhysics _physics;
        private TrickController _tricks;
        private TerrainGenerator _terrain;
        private SasquatchAI _sasquatch;
        private GameManager _manager;

        private readonly NpcRider[] _riders = new NpcRider[NpcSpawnRules.MaxActive];
        private readonly NpcBodyCache _bodies = new NpcBodyCache();
        private readonly NpcLineGate _gate = new NpcLineGate();
        private readonly int[] _lastLine = new int[NpcArchetypes.Count * NpcLines.MoodCount];
        private readonly RaycastHit[] _hits = new RaycastHit[16];
        private readonly RaycastHit[] _snowHits = new RaycastHit[8];
        private readonly Collider[] _overlaps = new Collider[16];
        private readonly Plane[] _frustum = new Plane[6];

        private Material _template;
        private bool _templateSearched;
        private int _warmed;
        private Material _snowBits;
        private Material _plasticBits;
        private Color _plasticTint;
        private bool _splatsOff;
        private float _nextSpawn;
        private int _spawnSerial;
        private int _rollSerial;
        private Vector3 _playerPosition;
        private Vector3 _playerVelocity;
        private Vector3 _lastPlayerPosition;
        private bool _hasLastPosition;
        private float _playerSpeed;
        private bool _sasquatchActive;
        private Vector3 _sasquatchPosition;
        private bool _quiet;
        private bool _muted;
        private int _sightMask;
        private bool _failed;

        // With domain reload off in the editor, statics outlive the objects they point at
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Instance = null;
        }

        #region What the riders read

        internal Vector3 PlayerPosition => _playerPosition;
        internal Vector3 PlayerVelocity => _playerVelocity;
        internal float PlayerSpeed => _playerSpeed;
        internal bool SasquatchActive => _sasquatchActive;
        internal Vector3 SasquatchPosition => _sasquatchPosition;
        internal NpcLineGate Gate => _gate;
        internal RaycastHit[] Hits => _hits;

        /// <summary>The run is over: the riders ride on behind the results without a word or a whoosh.</summary>
        internal bool Quiet => _quiet;

        /// <summary>Shouting or playing a sound threw once: no rider tries again.</summary>
        internal bool Muted => _muted;

        private int Seed => _terrain != null ? _terrain.Seed : 0;

        #endregion

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(this);
                return;
            }
            Instance = this;
            ResetLines();

            // A rise in the snow hides a new rider from the camera (no Ground layer: never)
            _sightMask = LayerMask.GetMask("Ground");
        }

        private void Start()
        {
            EnsureSubscribed();
        }

        private void OnDestroy()
        {
            if (_manager != null)
            {
                _manager.OnRunStarted -= HandleRunStarted;
                _manager.OnReturnedToMenu -= HandleReturnedToMenu;
                _manager = null;
            }
            if (_tricks != null) _tricks.OnTrickCompleted -= HandleTrickCompleted;
            _tricks = null;

            _bodies.Clear();
            if (Instance == this) Instance = null;
        }

        public void SetPlayer(GameObject player)
        {
            if (_tricks != null) _tricks.OnTrickCompleted -= HandleTrickCompleted;

            _player = player;
            _playerTransform = player != null ? player.transform : null;
            _physics = player != null ? player.GetComponent<SnowboardPhysics>() : null;
            _tricks = player != null ? player.GetComponent<TrickController>() : null;
            if (_tricks != null) _tricks.OnTrickCompleted += HandleTrickCompleted;

            _template = null;
            _templateSearched = false;
            _hasLastPosition = false;
        }

        public void SetTerrain(TerrainGenerator terrain)
        {
            _terrain = terrain;
        }

        public void SetSasquatch(SasquatchAI sasquatch)
        {
            _sasquatch = sasquatch;
        }

        #region Runs

        private void EnsureSubscribed()
        {
            GameManager manager = GameManager.Instance;
            if (manager == _manager) return;

            if (_manager != null)
            {
                _manager.OnRunStarted -= HandleRunStarted;
                _manager.OnReturnedToMenu -= HandleReturnedToMenu;
            }

            _manager = manager;
            if (_manager != null)
            {
                _manager.OnRunStarted += HandleRunStarted;
                _manager.OnReturnedToMenu += HandleReturnedToMenu;
            }
        }

        private void HandleRunStarted()
        {
            ResetRun();
        }

        private void HandleReturnedToMenu()
        {
            ResetRun();
        }

        /// <summary>A clean slope: every rider gone, the gate open and the rolls back at the start.</summary>
        private void ResetRun()
        {
            DespawnAll();
            _gate.Reset();
            ResetLines();
            _spawnSerial = 0;
            _rollSerial = 0;
            _nextSpawn = Time.time + FirstSpawnDelay;
            _hasLastPosition = false;
            _playerVelocity = Vector3.zero;
            _playerSpeed = 0f;
            _sasquatchActive = false;
        }

        private void ResetLines()
        {
            for (int i = 0; i < _lastLine.Length; i++) _lastLine[i] = -1;
        }

        private void DespawnAll()
        {
            for (int i = 0; i < _riders.Length; i++)
            {
                if (_riders[i] != null && _riders[i].IsActive) _riders[i].Deactivate();
            }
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

        // Something went wrong in the riders' own code: take them off the slope for good
        private void Fail(Exception e)
        {
            _failed = true;
            Report("Riders switched off after an error: ", e);
            for (int i = 0; i < _riders.Length; i++)
            {
                if (_riders[i] != null) _riders[i].gameObject.SetActive(false);
            }
        }

        /// <summary>A listener (speech bubbles, voices) threw: the riders ride on without a word.</summary>
        internal void Mute(Exception e)
        {
            if (_muted) return;
            _muted = true;
            Report("Rider shouts switched off after an error: ", e);
        }

        private static void Report(string what, Exception e)
        {
            Debug.LogWarning("[NpcDirector] " + what + e.Message);
        }

        private void Tick()
        {
            EnsureSubscribed();

            GameManager manager = GameManager.Instance;
            if (manager == null || _playerTransform == null) return;

            // Paused or at the title nothing moves; once a run ends the riders ride on (quietly)
            // behind the results rather than freezing mid-turn, and no new ones join
            GameState state = manager.CurrentState;
            bool playing = state == GameState.Playing;
            if (_warmed < WarmSteps && NpcSpawnRules.CanWarmUp(playing, _playerTransform.position.z)) WarmUp();
            if (!playing && state != GameState.GameOver) return;
            _quiet = !playing;

            float dt = Mathf.Min(Time.deltaTime, 0.1f);
            if (dt <= 0f) return;
            float now = Time.time;

            UpdatePlayer(dt);
            UpdateSasquatch();

            for (int i = 0; i < _riders.Length; i++)
            {
                NpcRider rider = _riders[i];
                if (rider == null || !rider.IsActive) continue;

                rider.Tick(dt, now);
                if (rider.WantsToLeave(now)) rider.Deactivate();
            }

            if (playing && now >= _nextSpawn) TrySpawn(now);
        }

        private void UpdatePlayer(float dt)
        {
            Vector3 position = _playerTransform.position;
            if (_hasLastPosition)
            {
                // A teleport (run start, recovery) is not speed
                Vector3 delta = position - _lastPlayerPosition;
                if (delta.sqrMagnitude < 2500f)
                {
                    _playerVelocity = Vector3.Lerp(_playerVelocity, delta / dt, 1f - Mathf.Exp(-4f * dt));
                }
            }
            _lastPlayerPosition = position;
            _hasLastPosition = true;
            _playerPosition = position;

            float speed = _physics != null
                ? _physics.CurrentSpeed
                : new Vector2(_playerVelocity.x, _playerVelocity.z).magnitude;
            _playerSpeed = Mathf.Lerp(_playerSpeed, speed, 1f - Mathf.Exp(-2f * dt));
        }

        private void UpdateSasquatch()
        {
            // It spawns late and stays switched off until 5 km
            _sasquatchActive = _sasquatch != null && _sasquatch.isActiveAndEnabled && _sasquatch.IsActive;
            if (_sasquatchActive) _sasquatchPosition = _sasquatch.transform.position;
        }

        // One thing a frame at a quiet moment (the title, or the first few hundred metres of a
        // run): every archetype's body, so a rider's first appearance mid-run only puts on a
        // body made earlier, then the snow a hit knocks off a rider
        private void WarmUp()
        {
            try
            {
                if (_warmed < NpcArchetypes.Count) _bodies.TryGet((NpcArchetype)_warmed, Template(), out _, out _);
                else SnowBits();
                _warmed++;
            }
            catch (Exception e)
            {
                // Spawning still builds whatever is missing, as it always could
                _warmed = WarmSteps;
                Report("Rider bodies not built ahead after an error: ", e);
            }
        }

        #endregion

        #region Services for the riders

        /// <summary>Ground height and slope normal at (x, z); false while that chunk is not loaded.</summary>
        internal bool TryGetGround(float x, float z, out float height, out Vector3 normal)
        {
            normal = Vector3.up;
            height = 0f;
            if (_terrain == null || !_terrain.TryGetGroundHeight(x, z, out height)) return false;

            const float step = 1.5f;
            if (_terrain.TryGetGroundHeight(x + step, z, out float east)
                && _terrain.TryGetGroundHeight(x - step, z, out float west)
                && _terrain.TryGetGroundHeight(x, z + step, out float south)
                && _terrain.TryGetGroundHeight(x, z - step, out float north))
            {
                normal = new Vector3(west - east, 2f * step, north - south).normalized;
            }
            return true;
        }

        /// <summary>Ground height at (x, z), smooth between the terrain's grid points; false while that chunk is not loaded.</summary>
        internal bool TryGetHeight(float x, float z, out float height)
        {
            height = 0f;
            return _terrain != null && _terrain.TryGetGroundHeight(x, z, out height);
        }

        /// <summary>
        /// Height of the snow as it is drawn at (x, z): the chunk's own flat triangles, which the
        /// smooth height cuts across between grid points by a few centimetres. Looked for within
        /// SnowSearch of near; false where no chunk is found there.
        /// </summary>
        internal bool TryGetSnow(float x, float z, float near, out float height)
        {
            height = near;
            var top = new Vector3(x, near + SnowSearch, z);
            int count = Physics.RaycastNonAlloc(top, Vector3.down, _snowHits, 2f * SnowSearch, NpcRider.SnowMask,
                QueryTriggerInteraction.Ignore);

            bool found = false;
            float best = float.MaxValue;
            for (int i = 0; i < count; i++)
            {
                RaycastHit hit = _snowHits[i];
                if (hit.distance >= best || hit.collider == null || !IsSnow(hit.collider)) continue;

                best = hit.distance;
                height = hit.point.y;
                found = true;
            }
            return found;
        }

        /// <summary>A terrain chunk's own collider: the snow the riders ride on, never something to steer round.</summary>
        internal static bool IsSnow(Collider collider)
        {
            return collider.TryGetComponent(out TerrainChunk _);
        }

        /// <summary>
        /// A shot's hit on a rider: a puff of snow, or a few chips of a pellet's plastic, knocked
        /// off where it struck. They fly on with the rider (velocity) and drop into the snow
        /// wherever it has carried them, so they get no floor of their own.
        /// </summary>
        internal void Splat(in ShotInfo shot, Vector3 velocity)
        {
            if (_splatsOff) return;

            try
            {
                if (shot.Ammo == AmmoKind.Pellet)
                {
                    PropDirector.Burst(shot.Point, velocity - shot.Direction * 2f, PlasticBits(shot.Tint), 4, 1.6f, 0.035f,
                        float.NegativeInfinity, 1.5f);
                }
                else
                {
                    PropDirector.Burst(shot.Point, velocity + shot.Direction * 1.5f, SnowBits(), 9, 2.2f, 0.08f,
                        float.NegativeInfinity, 1.5f);
                }
            }
            catch (Exception e)
            {
                _splatsOff = true;
                Report("Hit puffs on riders switched off after an error: ", e);
            }
        }

        /// <summary>The centre line of a groomed run on the track at (x, z), if there is one there.</summary>
        internal bool TryGetRun(float x, float z, out float centre)
        {
            centre = x;
            if (_terrain == null) return false;

            RunKind kind = RunLayout.KindAt(Seed, _terrain.Features, x, z, out _, out double centreX);
            if (kind != RunKind.Open && kind != RunKind.Fenced && kind != RunKind.Lit) return false;

            centre = (float)centreX;
            return true;
        }

        /// <summary>Heading change that keeps a rider off the riders ahead of it.</summary>
        internal float Separation(NpcRider self, float preferSide)
        {
            float bias = 0f;
            for (int i = 0; i < _riders.Length; i++)
            {
                NpcRider other = _riders[i];
                if (other == null || other == self || !other.IsActive) continue;
                bias += NpcSteering.GiveWay(other.X - self.X, other.Z - self.Z, 3f, 12f, preferSide);
            }
            return bias;
        }

        /// <summary>A roll in [0, 1) from the run's seed, the next of the run's sequence.</summary>
        internal double Roll(int salt)
        {
            return TerrainFeatures.U01(Seed, ++_rollSerial, 0, salt);
        }

        /// <summary>A line for an archetype in a mood, never the one that archetype said last in it.</summary>
        internal string PickLine(NpcArchetype archetype, NpcMood mood)
        {
            int slot = (int)archetype * NpcLines.MoodCount + (int)mood;
            if (slot < 0 || slot >= _lastLine.Length) return null;

            int index = NpcLines.Pick(NpcLines.Count(archetype, mood), Roll(SaltLine), _lastLine[slot]);
            if (index < 0) return null;

            _lastLine[slot] = index;
            return NpcLines.Get(archetype, mood, index);
        }

        #endregion

        #region Tricks

        private void HandleTrickCompleted(string trickName, int points)
        {
            if (_failed) return;

            try
            {
                CheerTrick(trickName);
            }
            catch (Exception e)
            {
                Fail(e);
            }
        }

        // Riders near a landed trick cheer; the nearest may say so
        private void CheerTrick(string trickName)
        {
            GameManager manager = GameManager.Instance;
            if (manager == null || manager.CurrentState != GameState.Playing) return;

            bool plainAir = trickName == "Air";
            float now = Time.time;
            NpcRider speaker = null;
            float nearest = CheerRange;

            for (int i = 0; i < _riders.Length; i++)
            {
                NpcRider rider = _riders[i];
                if (rider == null || !rider.CanCheer(now)) continue;

                float distance = rider.PlayerDistance;
                if (distance > CheerRange) continue;

                if (Roll(SaltChance) < (plainAir ? 0.35 : 0.8)) rider.Cheer(now);
                if (distance < nearest)
                {
                    nearest = distance;
                    speaker = rider;
                }
            }

            if (speaker != null && Roll(SaltChance) < (plainAir ? 0.25 : 0.6)) speaker.RequestLine(NpcMood.Cheer, now);
        }

        #endregion

        #region Spawning

        private void TrySpawn(float now)
        {
            _nextSpawn = now + SpawnRetry;
            if (_terrain == null) return;

            float playerZ = _playerPosition.z;
            int wanted = NpcSpawnRules.DesiredCount(playerZ);
            int active = 0;
            int busy = 0;
            int freeIndex = -1;
            for (int i = 0; i < _riders.Length; i++)
            {
                NpcRider rider = _riders[i];
                if (rider != null && rider.IsActive)
                {
                    active++;
                    busy |= 1 << (int)rider.Archetype;
                }
                else if (freeIndex < 0)
                {
                    freeIndex = i;
                }
            }
            if (active >= wanted || freeIndex < 0) return;

            int seed = Seed;
            int serial = ++_spawnSerial;

            Camera camera = Camera.main;
            if (camera != null) GeometryUtility.CalculateFrustumPlanes(camera, _frustum);
            float hidden = FogHiddenDistance();
            bool fogged = NpcSpawnRules.FoggedAheadWindow(hidden, out float aheadMin, out float aheadMax);
            if (!fogged)
            {
                aheadMin = NpcSpawnRules.AheadMin;
                aheadMax = NpcSpawnRules.AheadMax;
            }

            bool behindFirst = TerrainFeatures.U01(seed, serial, 0, SaltBehind) < NpcSpawnRules.BehindChance;
            for (int attempt = 0; attempt < SpawnAttempts; attempt++)
            {
                // Half the tries the first way, then the other way round
                bool behind = attempt < SpawnAttempts / 2 ? behindFirst : !behindFirst;
                float z = NpcSpawnRules.SpawnZ(playerZ, behind, aheadMin, aheadMax,
                    TerrainFeatures.U01(seed, serial, attempt, SaltDistance));
                if (!NpcSpawnRules.IsValidSpawnZ(z, behind)) continue;

                float x = SpawnX(seed, serial, attempt, behind, z);
                if (!_terrain.TryGetGroundHeight(x, z, out float ground)) continue;

                var position = new Vector3(x, ground, z);
                if (TooCloseToOthers(position)) continue;

                // Out of sight: outside the view, deep in the fog ahead, or behind a rise in the snow
                bool visible = InView(camera, position)
                    && (behind || !fogged || ViewDepth(camera, position) < hidden);
                if (visible && !BehindRise(camera, position)) continue;
                if (Blocked(position)) continue;

                NpcRider free = _riders[freeIndex] != null ? _riders[freeIndex] : CreateRider(freeIndex);
                Spawn(free, seed, serial, behind, x, z, busy);
                _nextSpawn = now + 3f + 4f * (float)TerrainFeatures.U01(seed, serial, 1, SaltStyle);
                return;
            }
        }

        // On a groomed run near the player most of the time, else spread over the open snow
        private float SpawnX(int seed, int serial, int attempt, bool behind, float z)
        {
            float playerX = _playerPosition.x;
            if (TryGetRun(playerX, z, out float centre)
                && Mathf.Abs(playerX - centre) < 70f
                && TerrainFeatures.U01(seed, serial, attempt, SaltLateral) < 0.7)
            {
                float spread = (float)RunLayout.HalfWidth - 5f;
                return centre + ((float)TerrainFeatures.U01(seed, serial, attempt + 16, SaltLateral) * 2f - 1f) * spread;
            }

            return playerX + NpcSpawnRules.LateralOffset(behind, TerrainFeatures.U01(seed, serial, attempt + 32, SaltLateral));
        }

        private void Spawn(NpcRider rider, int seed, int serial, bool behind, float x, float z, int busy)
        {
            NpcArchetype archetype = NpcArchetypes.Pick(TerrainFeatures.U01(seed, serial, 0, SaltArchetype), busy);
            NpcArchetypeInfo info = NpcArchetypes.Get(archetype);
            if (!_bodies.TryGet(archetype, Template(), out Mesh mesh, out Material[] materials)) return;

            float factor = NpcSpawnRules.RideFactor(
                NpcSpawnRules.SpeedFactor(behind, TerrainFeatures.U01(seed, serial, 1, SaltArchetype)), info.Pace, behind);
            float cruise = NpcSpawnRules.RideFactor(
                NpcSpawnRules.CruiseFactor(TerrainFeatures.U01(seed, serial, 2, SaltArchetype)), info.Pace, false);
            var plan = new NpcSpawnPlan
            {
                Archetype = archetype,
                Serial = serial,
                X = x,
                Z = z,
                Speed = NpcSteering.TargetSpeed(_playerSpeed, factor),
                SpeedFactor = factor,
                CruiseFactor = cruise,
                FromBehind = behind,
                PassSide = TerrainFeatures.U01(seed, serial, 3, SaltArchetype) < 0.5 ? -1f : 1f,
                Goofy = TerrainFeatures.U01(seed, serial, 0, SaltStyle) < 0.3,
                Amplitude = info.Swing * (0.8f + 0.4f * (float)TerrainFeatures.U01(seed, serial, 2, SaltStyle)),
                Phase = (float)(TerrainFeatures.U01(seed, serial, 3, SaltStyle) * Math.PI * 2.0)
            };

            rider.Activate(plan, info, mesh, materials);
        }

        private NpcRider CreateRider(int index)
        {
            var go = new GameObject("NpcRider " + index);
            go.transform.SetParent(transform, false);
            var rider = go.AddComponent<NpcRider>();
            rider.Build(this);
            _riders[index] = rider;
            return rider;
        }

        // Room to start: no tree, rock or park piece where the rider would stand (the snow does not count)
        private bool Blocked(Vector3 ground)
        {
            int count = Physics.OverlapSphereNonAlloc(ground + Vector3.up, 1.2f, _overlaps, NpcRider.ObstacleMask,
                QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                Collider collider = _overlaps[i];
                if (collider != null && !IsSnow(collider)) return true;
            }
            return false;
        }

        private bool TooCloseToOthers(Vector3 position)
        {
            float gap = NpcSpawnRules.MinGap * NpcSpawnRules.MinGap;
            for (int i = 0; i < _riders.Length; i++)
            {
                NpcRider rider = _riders[i];
                if (rider == null || !rider.IsActive) continue;

                float dx = rider.X - position.x;
                float dz = rider.Z - position.z;
                if (dx * dx + dz * dz < gap) return true;
            }
            return false;
        }

        // Inside the view cone, with room for a whole rider (the frustum is set once per spawn)
        private bool InView(Camera camera, Vector3 ground)
        {
            if (camera == null) return false;
            var bounds = new Bounds(ground + Vector3.up * 1.2f, new Vector3(2.8f, 2.8f, 2.8f));
            return GeometryUtility.TestPlanesAABB(_frustum, bounds);
        }

        // URP fogs by depth along the view, not by straight-line distance, so a rider at the
        // edge of the screen is less fogged than one straight ahead at the same range
        private static float ViewDepth(Camera camera, Vector3 position)
        {
            if (camera == null) return float.MaxValue;
            Transform view = camera.transform;
            return Vector3.Dot(position - view.position, view.forward);
        }

        // The snow between the camera and the top of a rider standing there hides all of it
        private bool BehindRise(Camera camera, Vector3 ground)
        {
            if (camera == null || _sightMask == 0) return false;
            return Physics.Linecast(camera.transform.position, ground + Vector3.up * 2.4f, _sightMask,
                QueryTriggerInteraction.Ignore);
        }

        /// <summary>How far away the fog hides a new rider (no fog: nowhere).</summary>
        private static float FogHiddenDistance()
        {
            if (!RenderSettings.fog) return float.MaxValue;

            float transmittance = NpcSpawnRules.HiddenTransmittance;
            switch (RenderSettings.fogMode)
            {
                case FogMode.Linear:
                    float start = RenderSettings.fogStartDistance;
                    float end = RenderSettings.fogEndDistance;
                    return end > start ? end - transmittance * (end - start) : float.MaxValue;
                case FogMode.Exponential:
                    float density = RenderSettings.fogDensity;
                    return density > 0f ? -Mathf.Log(transmittance) / density : float.MaxValue;
                default:
                    return NpcSpawnRules.FogHiddenDistance(RenderSettings.fogDensity);
            }
        }

        // Any URP/Lit material the player already shows: copying it keeps the shader in WebGL builds
        private Material Template()
        {
            if (_templateSearched || _player == null) return _template;
            _templateSearched = true;

            Renderer[] renderers = _player.GetComponentsInChildren<Renderer>(true);
            for (int i = 0; i < renderers.Length; i++)
            {
                Material material = renderers[i] != null ? renderers[i].sharedMaterial : null;
                if (material == null || material.shader == null) continue;
                if (material.shader.name != LitShader || material.renderQueue >= 3000) continue;

                _template = material;
                break;
            }
            return _template;
        }

        // The snowball's own snow: the thrower's material for it, from the shared cache
        private Material SnowBits()
        {
            if (_snowBits == null)
            {
                ArtModel snowball = ProjectileArt.Snowball();
                if (snowball.Parts.Count > 0) _snowBits = ArtMeshFactory.GetMaterial(snowball.Parts[0], Template());
            }
            return _snowBits;
        }

        // A pellet's plastic in the shot's colour (one per outfit), likewise the thrower's own
        private Material PlasticBits(Color tint)
        {
            if (_plasticBits == null || tint != _plasticTint)
            {
                ArtModel pellet = ProjectileArt.Pellet(new ArtColor(tint.r, tint.g, tint.b));
                _plasticBits = pellet.Parts.Count > 0 ? ArtMeshFactory.GetMaterial(pellet.Parts[0], Template()) : null;
                _plasticTint = tint;
            }
            return _plasticBits;
        }

        #endregion
    }
}
