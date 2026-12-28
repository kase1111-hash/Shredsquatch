using System;
using UnityEngine;
using Shredsquatch.Art;
using Shredsquatch.Core;
using Shredsquatch.Player;
using Shredsquatch.Powerups;
using Shredsquatch.Procedural;
using Shredsquatch.Props;
using Shredsquatch.Sasquatch;
using Shredsquatch.Terrain;
using Shredsquatch.Toys;
using Shredsquatch.Tricks;
using Shredsquatch.UI;
using Shredsquatch.UI.Layout;

namespace Shredsquatch.Npc
{
    /// <summary>
    /// The other riders on the mountain: a few skiers and boarders at a time, out of the old ski
    /// films, riding near the player. They shout at the player, flee the Sasquatch, and swerve
    /// away and yell when a snowball or pellet hits them.
    ///
    /// Up to seven pooled riders at once (five on a phone) join from 300 m down, out of sight (in the
    /// fog or behind a rise ahead, or behind the player and faster, to overtake), and leave when they
    /// fall far behind or away. None goes on the glacier, but further down they ride again wherever
    /// a section has a line that runs clean (NpcZones). The director moves them all from its own
    /// Update, so they share the player's position, the line gate and the physics buffers.
    /// Their bodies are built ahead, one a frame at a quiet moment (the title, or the first
    /// few hundred metres of a run), so a rider joining mid-run costs no more than a spawn.
    ///
    /// The director also places the business mogul once in every mogul section (MogulRules), in a
    /// place of his own that no crowd of riders can take: a businessman on gold skis riding the
    /// bumps ahead of the player. Bumping him mugs him: points, the gold skis (once a run),
    /// an announcement, and he tumbles into the snow without them.
    ///
    /// And the ski patrol (PatrolRules), from the first kilometre to the end of the course: one every
    /// couple of kilometres on skis or on a snowmobile, and one posted above the glacier, the
    /// couloir and the cliffs. One near the Sasquatch turns its head, once a chase.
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

        /// <summary>
        /// Things built ahead of the riders, one a frame: every archetype's body, then the business
        /// mogul's without his skis, then the snow of a hit and the gold of a mug.
        /// </summary>
        private const int WarmSteps = NpcArchetypes.Count + 2;

        /// <summary>Seconds between tries to place the business mogul while his section's entry window is open.</summary>
        private const float MogulRetry = 0.25f;

        /// <summary>Seconds between tries to place a patroller who is due.</summary>
        private const float PatrolRetry = 0.25f;

        // Hash salts (TerrainFeatures.Hash/U01): 81-89 are the riders', PatrolRules has the patrol's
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

        // The business mogul's own salt (89) is MogulRules.Salt

        /// <summary>The mug's announcement colour: the reward gold the bear's tag uses.</summary>
        private static readonly Color MuggedColor = UiFactory.ToColor(UiColors.Gold);

        private GameObject _player;
        private Transform _playerTransform;
        private SnowboardPhysics _physics;
        private TrickController _tricks;
        private TerrainGenerator _terrain;
        private SasquatchAI _sasquatch;
        private GameManager _manager;

        private readonly NpcRider[] _riders = new NpcRider[NpcSpawnRules.Slots];
        private readonly NpcBodyCache _bodies = new NpcBodyCache();
        private readonly NpcLineGate _gate = new NpcLineGate();
        private readonly int[] _lastLine = new int[NpcArchetypes.Count * NpcLines.MoodCount];
        private readonly RaycastHit[] _hits = new RaycastHit[16];
        private readonly Collider[] _overlaps = new Collider[16];
        private readonly Plane[] _frustum = new Plane[6];

        private Material _template;
        private bool _templateSearched;
        private int _warmed;
        private Material _snowBits;
        private Material _mushBits;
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

        // The business mogul: the one placed in the current mogul section, the player's crash
        // state (no mug while down) and the powerups that take his gold skis
        private CrashHandler _crash;
        private PowerupManager _powerups;
        private NpcRider _mogul;
        private int _mogulCycle = -1;           // the last mogul section (cycle) that had him this run
        private int _muggedCycle = -1;          // ...and the last where he was mugged
        private float _mogulWaitSince = -1f;    // when he first found only spots in view
        private float _nextMogulTry;
        private Vector3 _lastMogulOffset;       // the player against him last frame, for the swept bump
        private bool _hasMogulOffset;
        private Material _goldBits;

        // The ski patrol: which one is due next and where, the last post that was manned, and the last
        // chase in which one of them turned the Sasquatch's head
        private int _patrolNext;
        private double _patrolDue = -1;         // on the course; negative: not worked out yet
        private double _postManned = -1;        // on the course
        private float _nextPatrolTry;
        private float _patrolWaitSince = -1f;
        private int _distracted = -1;
        private int _lastDistract = -1;
        private int _postLine = -1;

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

        /// <summary>A patroller near the Sasquatch is about to shout at it rather than run from it: nobody has yet in this chase.</summary>
        internal bool PatrolStandsUpToIt => !_quiet && _sasquatchActive && _manager != null
            && PatrolRules.Distracts(_manager.CurrentDifficulty, _sasquatch.Generation, _distracted, 0f);

        #endregion

        /// <summary>The business mogul while he is on the slope (riding, tumbling or sat in the snow); null otherwise.</summary>
        public NpcRider Mogul => _mogul != null && _mogul.IsActive ? _mogul : null;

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
            CourseOrigin.Shifted += HandleShifted;
        }

        private void Start()
        {
            EnsureSubscribed();
        }

        // The world moved: the riders, and where the player and the Sasquatch were last seen, go with it
        private void HandleShifted(Vector3 delta)
        {
            _playerPosition += delta;
            _lastPlayerPosition += delta;
            _sasquatchPosition += delta;
            for (int i = 0; i < _riders.Length; i++)
            {
                if (_riders[i] != null && _riders[i].IsActive) _riders[i].Shift(delta);
            }
        }

        private void OnDestroy()
        {
            CourseOrigin.Shifted -= HandleShifted;

            if (_manager != null)
            {
                _manager.OnRunStarted -= HandleRunStarted;
                _manager.OnReturnedToMenu -= HandleReturnedToMenu;
                _manager.OnRunKept -= HandleRunKept;
                _manager.OnRunContinued -= HandleRunContinued;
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
            _crash = player != null ? player.GetComponent<CrashHandler>() : null;
            _powerups = player != null ? player.GetComponent<PowerupManager>() : null;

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
                _manager.OnRunKept -= HandleRunKept;
                _manager.OnRunContinued -= HandleRunContinued;
            }

            _manager = manager;
            if (_manager != null)
            {
                _manager.OnRunStarted += HandleRunStarted;
                _manager.OnReturnedToMenu += HandleReturnedToMenu;
                _manager.OnRunKept += HandleRunKept;
                _manager.OnRunContinued += HandleRunContinued;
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

        private void HandleRunKept(KeptRun run)
        {
            run.MogulCycle = _muggedCycle;
        }

        // The business mogul is mugged once on a slope, also by a rider who takes a kept run up again on it
        private void HandleRunContinued(KeptRun run)
        {
            _mogulCycle = _muggedCycle = run.MogulCycle;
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
            _mogul = null;
            _mogulCycle = _muggedCycle = -1;
            _mogulWaitSince = -1f;
            _nextMogulTry = 0f;
            _hasMogulOffset = false;
            _patrolNext = 0;
            _patrolDue = -1;
            _postManned = -1;
            _nextPatrolTry = 0f;
            _patrolWaitSince = -1f;
            _distracted = -1;
            _lastDistract = -1;
            _postLine = -1;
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
            if (_warmed < WarmSteps && NpcSpawnRules.CanWarmUp(playing, (float)CourseOrigin.CourseZ(_playerTransform.position.z))) WarmUp();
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

            if (playing) UpdateMogul(now);
            if (playing) UpdatePatrol(now);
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
        // body made earlier, then the business mogul's body without his skis (so the mug only
        // swaps a mesh), then the snow a hit knocks off a rider and the gold a mug knocks off him
        private void WarmUp()
        {
            try
            {
                if (_warmed < NpcArchetypes.Count)
                {
                    _bodies.TryGet((NpcArchetype)_warmed, Template(), out _, out _);
                }
                else if (_warmed == NpcArchetypes.Count)
                {
                    _bodies.TryGetMugged(Template(), out _, out _);
                }
                else
                {
                    SnowBits();
                    GoldBits();
                }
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

        /// <summary>
        /// Ground height and slope normal at (x, z), on the snow as it is drawn (moguls included);
        /// false while that chunk is not loaded.
        /// </summary>
        internal bool TryGetGround(float x, float z, out float height, out Vector3 normal)
        {
            normal = Vector3.up;
            if (!TryGetSurface(x, z, out height)) return false;

            const float step = 1.5f;
            if (TryGetSurface(x + step, z, out float east)
                && TryGetSurface(x - step, z, out float west)
                && TryGetSurface(x, z + step, out float south)
                && TryGetSurface(x, z - step, out float north))
            {
                normal = new Vector3(west - east, 2f * step, north - south).normalized;
            }
            return true;
        }

        /// <summary>Ground height at (x, z), on the snow as it is drawn; false while that chunk is not loaded.</summary>
        internal bool TryGetHeight(float x, float z, out float height)
        {
            return TryGetSurface(x, z, out height);
        }

        /// <summary>
        /// Height of the snow as it is drawn at (x, z): the chunk's own flat triangles, which the
        /// smooth height cuts across between grid points by a few centimetres. Only within
        /// SnowSearch of near; false (and height near) where no chunk is loaded or the snow is
        /// further off than that.
        /// </summary>
        internal bool TryGetSnow(float x, float z, float near, out float height)
        {
            if (!TryGetSurface(x, z, out height) || Mathf.Abs(height - near) > SnowSearch)
            {
                height = near;
                return false;
            }
            return true;
        }

        // The drawn snow at (x, z), exact on the chunk's triangles. With no terrain at all (a world
        // built in code, as the tests make) the snow is level at y = 0; the game always sets one,
        // and roaming riders are never spawned without it.
        private bool TryGetSurface(float x, float z, out float height)
        {
            if (_terrain == null)
            {
                height = 0f;
                return true;
            }
            // On the ice river they are on top of the ice, whatever is under it
            if (!RideLevels.TryOpen(_terrain, x, z, out height)) return false;

            // A snow belt lies on the snow, and they ride over it
            height += (float)SnowBeltLayout.RiseAt(Seed, _terrain.Features, x, CourseOrigin.CourseZ(z));

            // And up a snow tunnel's banks
            height += (float)SnowTunnelLayout.BankAt(Seed, _terrain.Features, x, CourseOrigin.CourseZ(z));
            return true;
        }

        /// <summary>A terrain chunk's own collider, or a snow belt's deck: what the riders ride on, never something to steer round.</summary>
        internal static bool IsSnow(Collider collider)
        {
            return collider.TryGetComponent(out TerrainChunk _) || collider.TryGetComponent(out SnowBeltDeck _) || collider.TryGetComponent(out SnowTunnelBank _);
        }

        /// <summary>
        /// A shot's hit on a rider: a puff of snow (mush, off a banana), or a few chips of a pellet's plastic, knocked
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
                    PropDirector.Burst(shot.Point, velocity + shot.Direction * 1.5f, shot.Ammo == AmmoKind.Banana ? MushBits() : SnowBits(), 9, 2.2f, 0.08f,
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

            RunKind kind = RunLayout.KindAt(Seed, _terrain.Features, x, CourseOrigin.CourseZ(z), out _, out double centreX);
            if (kind != RunKind.Open && kind != RunKind.Fenced && kind != RunKind.Lit) return false;

            centre = (float)centreX;
            return true;
        }

        /// <summary>
        /// The line a section of the high country gives a rider at world (x, z), where it should be at world
        /// aheadZ: its middle and how far either side the rider may swing. False on open snow (NpcZones).
        /// </summary>
        internal bool TryGetLine(float x, float z, float aheadZ, out float centre, out float swing)
        {
            centre = x;
            swing = 0f;
            if (_terrain == null) return false;
            if (!NpcZones.TryGetLine(Seed, x, CourseOrigin.CourseZ(z), CourseOrigin.CourseZ(aheadZ), out double centreX, out swing, _terrain.Features)) return false;

            centre = (float)centreX;
            return true;
        }

        /// <summary>A rider on open snow looks down the hill for a crag to go round (homeX: its own line).</summary>
        internal void LookForCrags(NpcDetour detour, NpcCarver rider, float homeX)
        {
            if (_terrain == null)
            {
                detour.Clear();
                return;
            }
            detour.Update(Seed, _terrain.Features, rider.X, CourseOrigin.CourseZ(rider.Z), rider.Heading, rider.LookAhead, homeX);
        }

        /// <summary>Is a point something was touched at on a crag, or at a mine shaft or an A-frame cabin?</summary>
        internal bool IsCrag(Vector3 point)
        {
            if (_terrain == null) return false;
            double courseZ = CourseOrigin.CourseZ(point.z);
            return CragLayout.Blocks(Seed, _terrain.Features, point.x, courseZ, 1.0) || BigRideLayout.BlocksStone(Seed, _terrain.Features, point.x, courseZ, 1.0)
                || AFrameLayout.Blocks(Seed, _terrain.Features, point.x, courseZ, 1.0);
        }

        /// <summary>Heading change that keeps a rider off the riders ahead of it, and off a sleigh.</summary>
        internal float Separation(NpcRider self, float preferSide)
        {
            float bias = 0f;
            for (int i = 0; i < _riders.Length; i++)
            {
                NpcRider other = _riders[i];
                if (other == null || other == self || !other.IsActive) continue;
                bias += NpcSteering.GiveWay(other.X - self.X, other.Z - self.Z, 3f, 12f, preferSide);
            }
            // A sleigh is longer and slower than a rider: seen from further off
            return bias + Sleighs.SleighDirector.GiveWay(self.X, self.Z, preferSide) + Modes.DogRaceDirector.GiveWay(self.X, self.Z, preferSide);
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

        #region Something slippery

        /// <summary>The places for riders; many of them are empty (RiderAt null, or one that is not active).</summary>
        internal int RiderCount => _riders.Length;

        internal NpcRider RiderAt(int index) => _riders[index];

        /// <summary>
        /// A rider went over something slippery: round on the seat, a moment in the snow, up and on. The business mogul
        /// falls as when he is mugged, skis and all, but nobody is paid for it. False when it did nothing to them.
        /// </summary>
        internal bool Slip(NpcRider rider)
        {
            if (rider == null || !rider.IsActive || _failed) return false;
            float now = Time.time;
            if (!rider.IsBusinessMogul) return rider.Slip(now);
            if (rider.IsMugged || rider.IsHidden) return false;

            if (!_bodies.TryGetMugged(Template(), out Mesh body, out Material[] materials))
            {
                body = null;
                materials = null;
            }
            rider.Mug(now, body, materials, null);
            rider.RequestLine(NpcMood.Angry, now);
            return true;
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

            // The roaming riders have the first places, fewer of them on a phone; the business mogul and
            // the patrol have their own
            int most = TerrainGenerator.LightTreeLine ? NpcSpawnRules.MaxActiveLight : NpcSpawnRules.MaxActive;
            float playerZ = _playerPosition.z;
            int wanted = NpcSpawnRules.DesiredOnCourse(CourseOrigin.CourseZ(playerZ), most);
            int active = 0;
            int busy = 0;
            int freeIndex = -1;
            for (int i = 0; i < NpcSpawnRules.MaxActive; i++)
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
                if (!NpcSpawnRules.TryPlace(CourseOrigin.CourseZ(z), behind, out float stopZ, out float topSpeed)) continue;

                float x = SpawnX(seed, serial, attempt, behind, z);
                if (!RideLevels.TryOpen(_terrain, x, z, out float ground)) continue;

                var position = new Vector3(x, ground, z);
                if (TooCloseToOthers(position)) continue;

                // Out of sight: outside the view, deep in the fog ahead, or behind a rise in the snow
                bool visible = InView(camera, position)
                    && (behind || !fogged || ViewDepth(camera, position) < hidden);
                if (visible && !BehindRise(camera, position)) continue;
                if (Blocked(position)) continue;

                NpcRider free = _riders[freeIndex] != null ? _riders[freeIndex] : CreateRider(freeIndex);
                Spawn(free, seed, serial, behind, x, z, stopZ, topSpeed, busy);
                _nextSpawn = now + Mathf.Lerp(NpcSpawnRules.GapMin, NpcSpawnRules.GapMax, (float)TerrainFeatures.U01(seed, serial, 1, SaltStyle));
                return;
            }
        }

        // On a groomed run near the player most of the time, else spread over the open snow; in the high
        // country on the line its section has nearest there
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

            return OnLine(playerX + NpcSpawnRules.LateralOffset(behind, TerrainFeatures.U01(seed, serial, attempt + 32, SaltLateral)), z);
        }

        // x itself on open snow, else the middle of the line that runs nearest to it at z
        private float OnLine(float x, float z)
        {
            return TryGetLine(x, z, z, out float centre, out _) ? centre : x;
        }

        private void Spawn(NpcRider rider, int seed, int serial, bool behind, float x, float z, float stopZ, float topSpeed, int busy)
        {
            NpcArchetype archetype = NpcArchetypes.Pick(TerrainFeatures.U01(seed, serial, 0, SaltArchetype), busy,
                sledders: CourseOrigin.CourseZ(z) < CourseMap.HighCountryZ);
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
                Speed = Mathf.Min(NpcSteering.TargetSpeed(_playerSpeed, factor), topSpeed),
                SpeedFactor = factor,
                CruiseFactor = cruise,
                FromBehind = behind,
                PassSide = TerrainFeatures.U01(seed, serial, 3, SaltArchetype) < 0.5 ? -1f : 1f,
                Goofy = TerrainFeatures.U01(seed, serial, 0, SaltStyle) < 0.3,
                Amplitude = info.Swing * (0.8f + 0.4f * (float)TerrainFeatures.U01(seed, serial, 2, SaltStyle)),
                Phase = (float)(TerrainFeatures.U01(seed, serial, 3, SaltStyle) * Math.PI * 2.0),
                StopZ = stopZ,
                TopSpeed = topSpeed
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
            const float room = 1.2f;

            // Nor in the way of a dogsled race
            if (Modes.DogRaceDirector.KeepsRidersOff(ground.x, CourseOrigin.CourseZ(ground.z))) return true;

            // Nor on a moving belt, nor in its cabin's way
            if (_terrain != null && SnowBeltLayout.IsReserved(Seed, _terrain.Features, ground.x, CourseOrigin.CourseZ(ground.z))) return true;

            // A crag's collider is only a skin, and an A-frame's: well inside, the sphere below touches nothing
            if (_terrain != null && CragLayout.Blocks(Seed, _terrain.Features, ground.x, CourseOrigin.CourseZ(ground.z), room)) return true;
            if (_terrain != null && AFrameLayout.Blocks(Seed, _terrain.Features, ground.x, CourseOrigin.CourseZ(ground.z), room)) return true;
            if (_terrain != null && BigRideLayout.Blocks(Seed, _terrain.Features, ground.x, CourseOrigin.CourseZ(ground.z), room)) return true;

            int count = Physics.OverlapSphereNonAlloc(ground + Vector3.up, room, _overlaps, NpcRider.ObstacleMask,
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
                if (snowball.Parts.Count > 0) _snowBits = ArtMeshFactory.GetPlainMaterial(snowball.Parts[0], Template());
            }
            return _snowBits;
        }

        // What a banana bursts into, likewise
        private Material MushBits()
        {
            if (_mushBits == null) _mushBits = ArtMeshFactory.GetPlainMaterial(ProjectileArt.BananaSplat().Parts[0], Template());
            return _mushBits;
        }

        // A pellet's plastic in the shot's colour (one per outfit), likewise the thrower's own
        private Material PlasticBits(Color tint)
        {
            if (_plasticBits == null || tint != _plasticTint)
            {
                ArtModel pellet = ProjectileArt.Pellet(new ArtColor(tint.r, tint.g, tint.b));
                _plasticBits = pellet.Parts.Count > 0 ? ArtMeshFactory.GetPlainMaterial(pellet.Parts[0], Template()) : null;
                _plasticTint = tint;
            }
            return _plasticBits;
        }

        // The gold of his skis, from the shared cache: the flecks a mug knocks off him
        private Material GoldBits()
        {
            if (_goldBits == null) _goldBits = ArtMeshFactory.GetMaterial(NpcArt.GoldFinish(), Template());
            return _goldBits;
        }

        #endregion

        #region The ski patrol

        // A patroller about every two kilometres, riding ahead of the player, and one posted at the top of
        // each section that needs a warning; and any of them near the Sasquatch may turn its head
        private void UpdatePatrol(float now)
        {
            if (_sasquatchActive) TryDistract(now);

            if (_terrain == null || now < _nextPatrolTry) return;
            _nextPatrolTry = now + PatrolRetry;

            int seed = Seed;
            if (_patrolDue < 0) _patrolDue = PatrolRules.NextDue(seed, 0, 0);

            double playerZ = CourseOrigin.CourseZ(_playerPosition.z);
            bool post = PatrolRules.TryGetPost(playerZ, out int which, out double postZ) && Math.Abs(postZ - _postManned) > 1;

            float hidden = FogHiddenDistance();
            float ahead = MogulRules.SpawnAhead(hidden);
            bool rider = playerZ + ahead >= _patrolDue
                && PatrolRules.TryPlace(playerZ + ahead, out _, out _);
            if (!post && !rider)
            {
                _patrolWaitSince = -1f;
                return;
            }

            int slot = FreePatrolSlot();
            if (slot < 0) return;

            Camera camera = Camera.main;
            if (camera != null) GeometryUtility.CalculateFrustumPlanes(camera, _frustum);
            if (post && ManPost(slot, seed, which, postZ, camera, hidden)) return;
            if (rider) SendPatroller(slot, seed, playerZ + ahead, camera, hidden, now);
        }

        private int FreePatrolSlot()
        {
            int most = TerrainGenerator.LightTreeLine ? NpcSpawnRules.PatrolSlotsLight : NpcSpawnRules.PatrolSlots;
            for (int i = NpcSpawnRules.FirstPatrolSlot; i < NpcSpawnRules.FirstPatrolSlot + most; i++)
            {
                if (_riders[i] == null || !_riders[i].IsActive) return i;
            }
            return -1;
        }

        // Stands beside the player's line at the top of the section, always on skis: put there while it
        // is too far off to be seen coming, or behind a rise or the fog
        private bool ManPost(int slot, int seed, int which, double postZ, Camera camera, float hidden)
        {
            float z = CourseOrigin.WorldZ(postZ);
            float first = TerrainFeatures.U01(seed, which, (int)(postZ / 1000), PatrolRules.SaltRide) < 0.5 ? -1f : 1f;
            for (int attempt = 0; attempt < 4; attempt++)
            {
                float side = attempt % 2 == 0 ? first : -first;
                float x = _playerPosition.x + side * (PatrolRules.PostAside + 4f * (attempt / 2));
                if (!TryGetGround(x, z, out float ground, out _)) continue;

                var at = new Vector3(x, ground, z);
                if (Blocked(at)) continue;
                if (z - _playerPosition.z < PatrolRules.PostUnseen && Seen(camera, at, hidden)) continue;

                NpcArchetypeInfo info = NpcArchetypes.Get(NpcArchetype.PatrolSkier);
                if (!_bodies.TryGet(info.Kind, Template(), out Mesh mesh, out Material[] materials)) return false;

                var plan = new NpcSpawnPlan
                {
                    Archetype = info.Kind,
                    Serial = ++_spawnSerial,
                    X = x,
                    Z = z,
                    PassSide = 1f,
                    Posted = true,
                    Post = which,
                    Heading = PatrolRules.PostHeading(side),
                    StopZ = (float)postZ + PatrolRules.Room
                };
                Patroller(slot).Activate(plan, info, mesh, materials);
                _postManned = postZ;
                return true;
            }
            return false;
        }

        // Rides ahead of the player, a little slower, for the player to catch up and ride with; placed out of
        // sight, or after a moment's wait as far off as the mogul would be
        private void SendPatroller(int slot, int seed, double courseZ, Camera camera, float hidden, float now)
        {
            if (!PatrolRules.TryPlace(courseZ, out float stopZ, out float topSpeed)) return;

            float z = CourseOrigin.WorldZ(courseZ);
            bool waited = _patrolWaitSince >= 0f && now - _patrolWaitSince >= PatrolRules.VisibleGrace;
            int number = _patrolNext;
            for (int attempt = 0; attempt < 3; attempt++)
            {
                float side = TerrainFeatures.U01(seed, number, attempt, PatrolRules.SaltRide) < 0.5 ? -1f : 1f;
                float lateral = Mathf.Lerp(PatrolRules.LateralMin, PatrolRules.LateralMax,
                    (float)TerrainFeatures.U01(seed, number, attempt + 4, PatrolRules.SaltRide));
                float x = OnLine(_playerPosition.x + side * lateral, z);
                if (!TryGetGround(x, z, out float ground, out _)) continue;

                var at = new Vector3(x, ground, z);
                if (Blocked(at) || TooCloseToOthers(at)) continue;
                if (!waited && Seen(camera, at, hidden))
                {
                    if (_patrolWaitSince < 0f) _patrolWaitSince = now;
                    continue;
                }

                NpcArchetypeInfo info = NpcArchetypes.Get(PatrolRules.Kind(seed, number));
                if (!_bodies.TryGet(info.Kind, Template(), out Mesh mesh, out Material[] materials)) return;

                float factor = PatrolRules.RideFactor;
                var plan = new NpcSpawnPlan
                {
                    Archetype = info.Kind,
                    Serial = ++_spawnSerial,
                    X = x,
                    Z = z,
                    Speed = Mathf.Min(NpcSteering.TargetSpeed(_playerSpeed, factor), topSpeed),
                    SpeedFactor = factor,
                    CruiseFactor = factor,
                    PassSide = 1f,
                    Amplitude = info.Swing * (0.8f + 0.4f * (float)TerrainFeatures.U01(seed, number, 8, PatrolRules.SaltRide)),
                    Phase = (float)(TerrainFeatures.U01(seed, number, 9, PatrolRules.SaltRide) * Math.PI * 2.0),
                    StopZ = stopZ,
                    TopSpeed = topSpeed
                };
                Patroller(slot).Activate(plan, info, mesh, materials);
                _patrolWaitSince = -1f;
                _patrolNext = number + 1;
                _patrolDue = PatrolRules.NextDue(seed, _patrolNext, courseZ);
                return;
            }
        }

        private NpcRider Patroller(int slot)
        {
            return _riders[slot] != null ? _riders[slot] : CreateRider(slot);
        }

        // In view, not yet deep in the fog and with no rise in the snow before it
        private bool Seen(Camera camera, Vector3 at, float hidden)
        {
            return InView(camera, at) && ViewDepth(camera, at) < hidden && !BehindRise(camera, at);
        }

        // Once a chase, and never on Hard: the patroller nearest the Sasquatch shouts at it and waves, and it
        // stops to stare for a moment, as it does at a snowball
        private void TryDistract(float now)
        {
            if (!PatrolStandsUpToIt) return;

            NpcRider brave = null;
            float nearest = PatrolRules.DistractRange;
            for (int i = NpcSpawnRules.FirstPatrolSlot; i < _riders.Length; i++)
            {
                NpcRider rider = _riders[i];
                if (rider == null || !rider.IsActive || !rider.CanShout) continue;

                float dx = rider.X - _sasquatchPosition.x, dz = rider.Z - _sasquatchPosition.z;
                float distance = Mathf.Sqrt(dx * dx + dz * dz);
                if (distance > nearest) continue;
                nearest = distance;
                brave = rider;
            }
            if (brave == null || !_sasquatch.Stun(PatrolRules.DistractSeconds)) return;

            _distracted = _sasquatch.Generation;
            _lastDistract = NpcLines.Pick(NpcLines.DistractCount, Roll(SaltLine), _lastDistract);
            brave.Distract(NpcLines.GetDistract(_lastDistract), now);
        }

        /// <summary>Which of a post's warnings its patroller calls out: never the one called last.</summary>
        internal int PostLine()
        {
            _postLine = NpcLines.Pick(NpcLines.PostLineCount, Roll(SaltLine), _postLine);
            return _postLine;
        }

        #endregion

        #region The business mogul

        // Once in every mogul section, while its entry window is open, he is placed ahead of the
        // player out of sight (in the fog, out of view or behind a rise) where he can be; then
        // every frame the player is checked against him for the bump
        private void UpdateMogul(float now)
        {
            if (_mogul != null && !_mogul.IsActive) _mogul = null;
            if (_mogul != null)
            {
                CheckBump(now);
                return;
            }

            float playerZ = _playerPosition.z;
            float courseZ = (float)CourseOrigin.CourseZ(playerZ);
            if (!MogulRules.TryGetSection(courseZ, out float start, out float end, out int cycle))
            {
                _mogulWaitSince = -1f;
                return;
            }
            if (!MogulRules.Due(courseZ, start, end, cycle, _mogulCycle) || now < _nextMogulTry) return;
            _nextMogulTry = now + MogulRetry;

            // His own place: no crowd of riders ever keeps him off the slope
            const int slot = NpcSpawnRules.MogulSlot;
            float hidden = FogHiddenDistance();
            float z = playerZ + MogulRules.SpawnAhead(hidden);
            Camera camera = Camera.main;
            if (camera != null) GeometryUtility.CalculateFrustumPlanes(camera, _frustum);

            // Where every spot would pop into view he waits a moment for a hidden one, then comes anyway
            bool waited = _mogulWaitSince >= 0f && now - _mogulWaitSince >= MogulRules.VisibleGrace;
            int seed = Seed;
            for (int attempt = 0; attempt < 3; attempt++)
            {
                float side = TerrainFeatures.U01(seed, cycle, attempt, MogulRules.Salt) < 0.5 ? -1f : 1f;
                float lateral = Mathf.Lerp(MogulRules.LateralMin, MogulRules.LateralMax,
                    (float)TerrainFeatures.U01(seed, cycle, attempt + 4, MogulRules.Salt));
                float x = _playerPosition.x + side * lateral;
                if (!TryGetGround(x, z, out float ground, out _)) continue;

                var at = new Vector3(x, ground, z);
                if (Blocked(at)) continue;

                if (!waited && Seen(camera, at, hidden))
                {
                    if (_mogulWaitSince < 0f) _mogulWaitSince = now;
                    continue;
                }

                PlaceMogul(_riders[slot] != null ? _riders[slot] : CreateRider(slot), cycle, x, z, end);
                return;
            }
        }

        private void PlaceMogul(NpcRider rider, int cycle, float x, float z, float sectionEnd)
        {
            NpcArchetypeInfo info = NpcArchetypes.Get(NpcArchetype.BusinessMogul);
            if (!_bodies.TryGet(NpcArchetype.BusinessMogul, Template(), out Mesh mesh, out Material[] materials)) return;

            int seed = Seed;
            var plan = new NpcSpawnPlan
            {
                Archetype = NpcArchetype.BusinessMogul,
                Serial = ++_spawnSerial,
                X = x,
                Z = z,
                Speed = MogulRules.TargetSpeed(_playerSpeed, z - _playerPosition.z),
                SpeedFactor = MogulRules.FarFactor,
                CruiseFactor = MogulRules.FarFactor,
                FromBehind = false,
                PassSide = 1f,
                Goofy = false,
                Amplitude = info.Swing * (0.8f + 0.4f * (float)TerrainFeatures.U01(seed, cycle, 8, MogulRules.Salt)),
                Phase = (float)(TerrainFeatures.U01(seed, cycle, 9, MogulRules.Salt) * Math.PI * 2.0),
                StopZ = MogulRules.StopZ(sectionEnd)
            };

            rider.Activate(plan, info, mesh, materials);
            _mogul = rider;
            _mogulCycle = cycle;
            _mogulWaitSince = -1f;
            _hasMogulOffset = false;
        }

        // The player against him this frame and last: a bump (swept between the two, so a fast
        // pass between frames counts) mugs him, unless the player is down (crashed, getting up
        // or in a crevasse), as the bear's tag
        private void CheckBump(float now)
        {
            if (_mogul.IsMugged || _mogul.IsHidden)
            {
                _hasMogulOffset = false;
                return;
            }

            Vector3 offset = _playerPosition - _mogul.transform.position;
            Vector3 from = _hasMogulOffset ? _lastMogulOffset : offset;
            _lastMogulOffset = offset;
            _hasMogulOffset = true;

            bool down = (_crash != null && (_crash.IsInRagdoll || _crash.IsRecovering))
                || (_physics != null && _physics.InCrevasse);
            if (!down && MogulRules.Bumped(from.x, from.y, from.z, offset.x, offset.y, offset.z)) Mug(now);
        }

        // Mugged: the points (and their popup over him), the gold skis once a run, his tumble
        // without them, and the news on the HUD
        private void Mug(float now)
        {
            GameManager manager = GameManager.Instance;
            Vector3 top = _mogul.transform.position + _mogul.transform.up * 2.1f;
            if (manager == null || !manager.ScoreTarget(ScoreTargetKind.Mogul, MogulRules.MugPoints, top, MogulText.MuggedLabel)) return;
            _muggedCycle = _mogulCycle;

            // The prize and the news are others' code: a fault there must not take the riders off the slope
            bool skis = false;
            try
            {
                skis = _powerups != null && _powerups.AwardGoldSkis();
            }
            catch (Exception e)
            {
                Report("The gold skis were not handed over after an error: ", e);
            }

            if (!_bodies.TryGetMugged(Template(), out Mesh body, out Material[] materials))
            {
                body = null;
                materials = null;
            }
            _mogul.Mug(now, body, materials, NpcLines.GetMugged((int)(Roll(MogulRules.Salt) * NpcLines.MuggedCount)));

            try
            {
                HUDController hud = HUDController.Instance;
                if (hud != null)
                {
                    hud.AnnounceAs(AnnounceSource.Wildlife, MogulText.MuggedTitle,
                        MogulText.MuggedSubtitle(MogulRules.MugPoints, skis), MogulText.MuggedSeconds, MuggedColor);
                }
                if (GameFeedback.Instance != null) GameFeedback.Instance.TriggerNearMiss();
            }
            catch (Exception e)
            {
                Report("The mug's announcement failed: ", e);
            }
        }

        /// <summary>The mug: gold flecks and snow knocked off the business mogul, flying on with him (velocity).</summary>
        internal void GoldBurst(Vector3 position, Vector3 velocity)
        {
            if (_splatsOff) return;

            try
            {
                PropDirector.Burst(position + Vector3.up * 0.6f, velocity + Vector3.up * 2f, GoldBits(), 10, 3f, 0.07f,
                    float.NegativeInfinity, 1.5f);
                PropDirector.Burst(position, velocity, SnowBits(), 12, 2.5f, 0.09f, float.NegativeInfinity, 1.5f);
            }
            catch (Exception e)
            {
                _splatsOff = true;
                Report("Hit puffs on riders switched off after an error: ", e);
            }
        }

        #endregion
    }
}
