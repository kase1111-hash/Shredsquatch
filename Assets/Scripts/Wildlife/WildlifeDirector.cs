using System;
using UnityEngine;
using Shredsquatch.Art;
using Shredsquatch.Core;
using Shredsquatch.Npc;
using Shredsquatch.Player;
using Shredsquatch.Procedural;
using Shredsquatch.Props;
using Shredsquatch.Sasquatch;
using Shredsquatch.Terrain;
using Shredsquatch.Tracks;
using Shredsquatch.Tricks;

namespace Shredsquatch.Wildlife
{
    /// <summary>
    /// The animals on the mountain: birds in the trees, elk herds, snow foxes, the bear the rider
    /// chases, the rabbits that dash out in front, the moose that will not be crowded and the owls that
    /// watch it all. One species object per kind of animal places them and runs them; this director calls the species
    /// from its own Update and gives them what they all share: the rider (where, how fast, whether
    /// down), the Sasquatch, the ground, the camera's view and the fog, the run's seed, the materials, and the snow bits and prints they leave.
    ///
    /// Animals move only while playing. Once a run ends they carry on quietly behind the results;
    /// paused or at the title everything holds still. Every animal goes when a run starts and at
    /// the title. A species whose code throws is switched off on its own, with one warning; the
    /// others carry on.
    /// </summary>
    public class WildlifeDirector : MonoBehaviour
    {
        public static WildlifeDirector Instance { get; private set; }

        /// <summary>Trees, rocks, park pieces and anything else solid (the snow's own colliders are skipped with IsSnow).</summary>
        public const int ObstacleMask = (1 << 0) | (1 << 8) | (1 << 10);

        /// <summary>The snow: chunks are on Ground (8) in the scene and on Default (0) when built in code.</summary>
        public const int SnowMask = (1 << 0) | (1 << 8);

        private const string LitShader = "Universal Render Pipeline/Lit";

        /// <summary>The drawn snow is looked for this far above and below where it should be, metres.</summary>
        private const float SnowSearch = 1.5f;

        /// <summary>The rider moving further than this in a frame was teleported (run start, recovery): not speed.</summary>
        private const float TeleportDistance = 50f;

        private GameObject _player;
        private Transform _playerTransform;
        private SnowboardPhysics _physics;
        private CrashHandler _crash;
        private RailGrindController _rails;
        private TerrainGenerator _terrain;
        private SasquatchAI _sasquatch;
        private GameManager _manager;

        private BirdSpecies _birds;
        private ElkSpecies _elk;
        private FoxSpecies _foxes;
        private BearSpecies _bears;
        private RabbitSpecies _rabbits;
        private MooseSpecies _moose;
        private OwlSpecies _owls;
        private DogSpecies _dogs;
        private WildlifeSpecies[] _species;
        private WildlifeSpotting _spotting;
        private bool[] _speciesOff;
        private int _warmIndex;

        private readonly RaycastHit[] _snowHits = new RaycastHit[8];
        private readonly Collider[] _overlaps = new Collider[16];
        private readonly RaycastHit[] _wayHits = new RaycastHit[8];
        private readonly Plane[] _frustum = new Plane[6];

        private Vector3 _riderPosition;
        private Vector3 _riderVelocity;
        private Vector3 _riderVelocityNow;
        private Vector3 _riderForward = Vector3.forward;
        private Vector3 _lastRiderPosition;
        private bool _hasLastPosition;
        private float _riderSpeed;
        private bool _riderDown;

        private bool _sasquatchActive;
        private Vector3 _sasquatchPosition;
        private float _sasquatchDistance = float.MaxValue;

        private Camera _camera;
        private bool _hasView;
        private float _fogHidden = float.MaxValue;
        private int _sightMask;

        private Material _template;
        private bool _templateSearched;
        private Material _snowBits;
        private Material _snowMaterial;

        private bool _playing;
        private bool _spawning = true;
        private bool _puffsOff;
        private bool _tracksOff;
        private bool _spottingOff;
        private bool _failed;

        // With domain reload off in the editor, statics outlive the objects they point at
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Instance = null;
        }

        #region For scripted use, the HUD and tests

        /// <summary>The birds in the trees.</summary>
        public BirdSpecies Birds => _birds;

        /// <summary>The elk herds.</summary>
        public ElkSpecies Elk => _elk;

        /// <summary>The snow foxes.</summary>
        public FoxSpecies Foxes => _foxes;

        /// <summary>The bear the rider chases.</summary>
        public BearSpecies Bears => _bears;

        /// <summary>The little grey rabbits that dash out in front of the rider.</summary>
        public RabbitSpecies Rabbits => _rabbits;

        /// <summary>The moose that charges whoever comes too near.</summary>
        public MooseSpecies Moose => _moose;

        /// <summary>The owls on the boughs and the stumps.</summary>
        public OwlSpecies Owls => _owls;

        /// <summary>The dog beside the writing in the snow.</summary>
        public DogSpecies Dogs => _dogs;

        /// <summary>Which kinds of animal the rider has seen.</summary>
        public WildlifeSpotting Spotting => _spotting;

        /// <summary>The bear chase as the HUD shows it (default: no chase).</summary>
        public BearStatus Bear => _bears != null ? _bears.Status : default;

        /// <summary>
        /// The species place animals on their own as the rider comes down. Off: only animals
        /// placed by scripted calls appear (tests, screenshots). Animals already out stay.
        /// </summary>
        public bool Spawning
        {
            get => _spawning;
            set => _spawning = value;
        }

        /// <summary>Animals (flocks, herds, foxes, bears) out on the slope now.</summary>
        public int ActiveCount
        {
            get
            {
                int count = 0;
                if (_species == null) return count;
                for (int i = 0; i < _species.Length; i++)
                {
                    if (!_speciesOff[i]) count += _species[i].ActiveCount;
                }
                return count;
            }
        }

        /// <summary>Every animal gone now.</summary>
        public void ClearAll()
        {
            if (_species == null) return;
            for (int i = 0; i < _species.Length; i++) Despawn(i);
        }

        #endregion

        #region What the species read

        /// <summary>The rider's position (its root).</summary>
        internal Vector3 RiderPosition => _riderPosition;

        /// <summary>How far down the course the rider is (what the schedules count in).</summary>
        internal float RiderCourseZ => (float)CourseOrigin.CourseZ(_riderPosition.z);

        /// <summary>The rider's velocity, smoothed, from how it moved (teleports ignored).</summary>
        internal Vector3 RiderVelocity => _riderVelocity;

        /// <summary>
        /// The same, smoothed over a twelfth of a second only: for an animal running just in
        /// front of the board, which a late answer would put under it.
        /// </summary>
        internal Vector3 RiderVelocityNow => _riderVelocityNow;

        /// <summary>The rider's speed, metres a second, smoothed.</summary>
        internal float RiderSpeed => _riderSpeed;

        /// <summary>Which way the rider is going across the snow (unit, y 0); +Z until it moves.</summary>
        internal Vector3 RiderForward => _riderForward;

        /// <summary>The rider is down: tumbling, getting up, or falling into a crevasse.</summary>
        internal bool RiderDown => _riderDown;

        /// <summary>The rider's crashes, for an animal that knocks them down (null in a bare scene).</summary>
        internal CrashHandler RiderCrash => _crash;

        /// <summary>The rider cannot steer round anything now: on a rail, or carried.</summary>
        internal bool RiderHeld => (_rails != null && _rails.IsGrinding) || (_physics != null && _physics.MovementLocked);

        /// <summary>Seconds the rider has been in the air (0 on the snow).</summary>
        internal float RiderAirTime => _physics != null && !_physics.IsGrounded ? _physics.AirTime : 0f;

        /// <summary>A run is on (not paused, not over).</summary>
        internal bool Playing => _playing;

        internal GameMode Mode => _manager != null ? _manager.CurrentMode : GameMode.Standard;

        internal bool SasquatchActive => _sasquatchActive;
        internal Vector3 SasquatchPosition => _sasquatchPosition;

        /// <summary>From the Sasquatch to the rider, metres; MaxValue while it is not out.</summary>
        internal float SasquatchDistance => _sasquatchDistance;

        internal TerrainGenerator Terrain => _terrain;
        internal int Seed => _terrain != null ? _terrain.Seed : 0;
        internal TerrainFeatureSettings Features => _terrain != null ? _terrain.Features : null;

        /// <summary>The camera the rider sees through (null: none this frame).</summary>
        internal Camera ViewCamera => _camera;

        /// <summary>How far away the fog hides a new animal along the view, metres (no fog: MaxValue).</summary>
        internal float FogHidden => _fogHidden;

        #endregion

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(this);
                return;
            }
            Instance = this;

            _birds = new BirdSpecies(this);
            _elk = new ElkSpecies(this);
            _foxes = new FoxSpecies(this);
            _bears = new BearSpecies(this);
            _rabbits = new RabbitSpecies(this);
            _moose = new MooseSpecies(this);
            _owls = new OwlSpecies(this);
            _dogs = new DogSpecies(this);
            _species = new WildlifeSpecies[]
            {
                _birds, _elk, _foxes, _bears, _rabbits,
                _moose,
                _owls,
                _dogs
            };
            _speciesOff = new bool[_species.Length];

            // A rise in the snow hides a new animal from the camera (no Ground layer: never)
            _sightMask = LayerMask.GetMask("Ground");
            CourseOrigin.Shifted += HandleShifted;

            _spotting = new WildlifeSpotting(this);
            _spotting.Listen();
        }

        private void Start()
        {
            EnsureSubscribed();
        }

        // The world moved: the animals, and where the rider and the Sasquatch were last seen, go with it
        private void HandleShifted(Vector3 delta)
        {
            _riderPosition += delta;
            _lastRiderPosition += delta;
            _sasquatchPosition += delta;
            for (int i = 0; i < _species.Length; i++)
            {
                if (_speciesOff[i]) continue;
                try
                {
                    _species[i].Shift(delta);
                }
                catch (Exception e)
                {
                    SwitchOff(i, e);
                }
            }
        }

        private void OnDestroy()
        {
            CourseOrigin.Shifted -= HandleShifted;
            _spotting?.Close();

            if (_manager != null)
            {
                _manager.OnRunStarted -= HandleRunStarted;
                _manager.OnReturnedToMenu -= HandleReturnedToMenu;
                _manager = null;
            }

            if (Instance == this)
            {
                Instance = null;
                CritterBody.ReleaseCache();
                RabbitBody.ReleaseCache();
                OwlBody.ReleaseCache();
            }
        }

        public void SetPlayer(GameObject player)
        {
            _player = player;
            _playerTransform = player != null ? player.transform : null;
            _physics = player != null ? player.GetComponent<SnowboardPhysics>() : null;
            _crash = player != null ? player.GetComponent<CrashHandler>() : null;
            _rails = player != null ? player.GetComponent<RailGrindController>() : null;

            _template = null;
            _templateSearched = false;
            _hasLastPosition = false;
        }

        public void SetTerrain(TerrainGenerator terrain)
        {
            _terrain = terrain;
            _snowMaterial = null;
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

        /// <summary>A clean slope: every animal gone and every species' run back at its start.</summary>
        private void ResetRun()
        {
            if (_species != null)
            {
                for (int i = 0; i < _species.Length; i++)
                {
                    if (_speciesOff[i]) continue;
                    try
                    {
                        _species[i].ResetRun();
                    }
                    catch (Exception e)
                    {
                        SwitchOff(i, e);
                    }
                }
            }

            _spotting?.ResetRun();

            _hasLastPosition = false;
            _riderVelocity = Vector3.zero;
            _riderVelocityNow = Vector3.zero;
            _riderForward = Vector3.forward;
            _riderSpeed = 0f;
            _riderDown = false;
            _sasquatchActive = false;
            _sasquatchDistance = float.MaxValue;
            _playing = false;
        }

        private void Despawn(int index)
        {
            if (_speciesOff[index]) return;
            try
            {
                _species[index].DespawnAll();
            }
            catch (Exception e)
            {
                SwitchOff(index, e);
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
                // The director's own code: every animal off the slope for good
                _failed = true;
                Report("Wildlife switched off after an error: ", e);
                for (int i = 0; i < _species.Length; i++) Despawn(i);
            }
        }

        // One species' code threw: that species is taken off the slope for good, the others go on
        private void SwitchOff(int index, Exception e)
        {
            if (_speciesOff[index]) return;
            _speciesOff[index] = true;
            Report(_species[index].Name + " switched off after an error: ", e);

            try
            {
                _species[index].DespawnAll();
            }
            catch (Exception inner)
            {
                Report(_species[index].Name + " could not be cleared away: ", inner);
            }
        }

        private static void Report(string what, Exception e)
        {
            Debug.LogWarning("[WildlifeDirector] " + what + e.Message);
        }

        private void Tick()
        {
            EnsureSubscribed();

            GameManager manager = GameManager.Instance;
            if (manager == null || _playerTransform == null) return;

            // Paused or at the title nothing moves; once a run ends the animals carry on (quietly)
            // behind the results rather than freezing mid-stride, and none are placed
            GameState state = manager.CurrentState;
            bool playing = state == GameState.Playing;
            if (_warmIndex < _species.Length && WildlifeRules.CanWarmUp(playing, (float)CourseOrigin.CourseZ(_playerTransform.position.z))) WarmUp();
            if (!playing && state != GameState.GameOver) return;
            _playing = playing;

            float dt = Mathf.Min(Time.deltaTime, 0.1f);
            if (dt <= 0f) return;

            UpdateRider(dt);
            UpdateSasquatch();
            UpdateView();

            for (int i = 0; i < _species.Length; i++)
            {
                if (_speciesOff[i]) continue;
                try
                {
                    if (playing) _species[i].Tick(dt);
                    else _species[i].Coast(dt);
                }
                catch (Exception e)
                {
                    SwitchOff(i, e);
                }
            }

            if (playing) Spot(dt);
        }

        // Seeing animals must never cost anybody the animals
        private void Spot(float dt)
        {
            if (_spottingOff) return;
            try
            {
                _spotting.Tick(dt, _species, _speciesOff);
            }
            catch (Exception e)
            {
                _spottingOff = true;
                Report("Spotting switched off after an error: ", e);
            }
        }

        private void UpdateRider(float dt)
        {
            Vector3 position = _playerTransform.position;
            if (_hasLastPosition)
            {
                // A teleport (run start, recovery, a staged shot) is not speed
                Vector3 delta = position - _lastRiderPosition;
                if (delta.sqrMagnitude < TeleportDistance * TeleportDistance)
                {
                    _riderVelocity = Vector3.Lerp(_riderVelocity, delta / dt, 1f - Mathf.Exp(-4f * dt));
                    _riderVelocityNow = Vector3.Lerp(_riderVelocityNow, delta / dt, 1f - Mathf.Exp(-12f * dt));
                }
            }
            _lastRiderPosition = position;
            _hasLastPosition = true;
            _riderPosition = position;

            var flat = new Vector3(_riderVelocity.x, 0f, _riderVelocity.z);
            float speed = _physics != null ? _physics.CurrentSpeed : flat.magnitude;
            _riderSpeed = Mathf.Lerp(_riderSpeed, speed, 1f - Mathf.Exp(-2f * dt));
            if (flat.sqrMagnitude > 1f) _riderForward = flat.normalized;

            _riderDown = (_crash != null && (_crash.IsInRagdoll || _crash.IsRecovering))
                || (_physics != null && _physics.InCrevasse);
        }

        private void UpdateSasquatch()
        {
            // It spawns late and stays switched off until 5 km
            _sasquatchActive = _sasquatch != null && _sasquatch.isActiveAndEnabled && _sasquatch.IsActive;
            if (_sasquatchActive)
            {
                _sasquatchPosition = _sasquatch.transform.position;
                _sasquatchDistance = Vector3.Distance(_sasquatchPosition, _riderPosition);
            }
            else
            {
                _sasquatchDistance = float.MaxValue;
            }
        }

        private void UpdateView()
        {
            _camera = Camera.main;
            _hasView = _camera != null;
            if (_hasView) GeometryUtility.CalculateFrustumPlanes(_camera, _frustum);
            _fogHidden = FogHiddenDistance();
        }

        // One thing a frame at a quiet moment: each species builds what it can ahead of time
        private void WarmUp()
        {
            int index = _warmIndex;
            if (_speciesOff[index])
            {
                _warmIndex++;
                return;
            }

            try
            {
                if (_species[index].WarmUp()) _warmIndex++;
            }
            catch (Exception e)
            {
                // Placing still builds whatever is missing
                _warmIndex++;
                Report(_species[index].Name + " not built ahead after an error: ", e);
            }
        }

        #endregion

        #region Services for the species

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
        /// SnowSearch of near; false where no chunk is found there. For feet that must touch the
        /// snow exactly (close to the rider); TryGetHeight is enough further away.
        /// </summary>
        internal bool TryGetSnow(float x, float z, float near, out float height)
        {
            height = near;
            var top = new Vector3(x, near + SnowSearch, z);
            int count = Physics.RaycastNonAlloc(top, Vector3.down, _snowHits, 2f * SnowSearch, SnowMask,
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

        /// <summary>A terrain chunk's own collider, or a snow belt's deck: ground, never something to steer round.</summary>
        internal static bool IsSnow(Collider collider)
        {
            return collider.TryGetComponent(out TerrainChunk _) || collider.TryGetComponent(out SnowBeltDeck _);
        }

        /// <summary>
        /// May an animal be placed at (x, z), in the world? On one of WildlifeRange's stretches, on a loaded
        /// chunk, off the terrain's reserved ground (chute floors, drop and cliff run-ups and
        /// landings), and off the groomed runs unless allowRuns. Says nothing about trees: see IsClear.
        /// </summary>
        internal bool IsOpenSnow(float x, float z, bool allowRuns)
        {
            if (_terrain == null || float.IsNaN(x) || float.IsNaN(z)) return false;

            double courseZ = CourseOrigin.CourseZ(z);
            if (!WildlifeRange.Contains(courseZ)) return false;
            if (!_terrain.TryGetGroundHeight(x, z, out _)) return false;

            int seed = Seed;
            TerrainFeatureSettings features = _terrain.Features;
            if (TerrainFeatures.IsReserved(seed, features, x, courseZ)) return false;
            return allowRuns || !RunLayout.IsOnGroomedRun(seed, features, x, courseZ);
        }

        /// <summary>
        /// May an animal run at (x, z)? On one of WildlifeRange's stretches and off the terrain's
        /// reserved ground (chutes, drops, cliffs, jumps, buildings). Works on snow that is not
        /// loaded yet; in a bare scene without a mountain everywhere will do.
        /// </summary>
        internal bool IsFreeSnow(float x, float z)
        {
            if (_terrain == null) return true;
            double courseZ = CourseOrigin.CourseZ(z);
            return WildlifeRange.Contains(courseZ) && !TerrainFeatures.IsReserved(Seed, _terrain.Features, x, courseZ);
        }

        /// <summary>Something solid (a tree, a rock, a park piece; not the snow, not the rider, not but) within radius of the straight way from from to to.</summary>
        internal bool IsSolidBetween(Vector3 from, Vector3 to, float radius, Collider but = null)
        {
            Vector3 way = to - from;
            float length = way.magnitude;
            if (length < 0.01f) return false;

            int count = Physics.SphereCastNonAlloc(from, radius, way / length, _wayHits, length, ObstacleMask,
                QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                Collider collider = _wayHits[i].collider;
                if (collider == null || collider == but || IsSnow(collider)) continue;
                if (_playerTransform != null && collider.transform.IsChildOf(_playerTransform)) continue;
                return true;
            }
            return false;
        }

        /// <summary>Room to stand: no tree, rock or park piece within radius of a body on the ground there (the snow does not count).</summary>
        internal bool IsClear(Vector3 ground, float radius)
        {
            // A crag's collider is only a skin, and an A-frame's: well inside, the sphere below touches nothing
            if (_terrain != null && CragLayout.Blocks(Seed, _terrain.Features, ground.x, CourseOrigin.CourseZ(ground.z), radius)) return false;
            if (_terrain != null && AFrameLayout.Blocks(Seed, _terrain.Features, ground.x, CourseOrigin.CourseZ(ground.z), radius)) return false;
            if (_terrain != null && BigRideLayout.Blocks(Seed, _terrain.Features, ground.x, CourseOrigin.CourseZ(ground.z), radius)) return false;

            int count = Physics.OverlapSphereNonAlloc(ground + Vector3.up * (radius + 0.2f), radius, _overlaps,
                ObstacleMask, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                Collider collider = _overlaps[i];
                if (collider != null && !IsSnow(collider)) return false;
            }
            return true;
        }

        /// <summary>Inside the camera's view: a box size metres across standing on ground.</summary>
        internal bool InView(Vector3 ground, float size)
        {
            if (!_hasView) return false;
            var bounds = new Bounds(ground + Vector3.up * (0.5f * size), new Vector3(size, size, size));
            return GeometryUtility.TestPlanesAABB(_frustum, bounds);
        }

        /// <summary>
        /// Depth along the view to a point. URP fogs by depth, not straight-line distance, so an
        /// animal at the edge of the screen is less fogged than one straight ahead at the same range.
        /// </summary>
        internal float ViewDepth(Vector3 position)
        {
            if (!_hasView) return float.MaxValue;
            Transform view = _camera.transform;
            return Vector3.Dot(position - view.position, view.forward);
        }

        /// <summary>The snow between the camera and the top of something height metres tall standing on ground hides all of it.</summary>
        internal bool BehindRise(Vector3 ground, float height)
        {
            if (!_hasView || _sightMask == 0) return false;
            return Physics.Linecast(_camera.transform.position, ground + Vector3.up * height, _sightMask,
                QueryTriggerInteraction.Ignore);
        }

        /// <summary>
        /// Nobody would see an animal size metres tall appear (or vanish) on ground: outside the
        /// view, deep in the fog, or behind a rise in the snow. No camera: nobody sees anything.
        /// </summary>
        internal bool OutOfSight(Vector3 ground, float size)
        {
            if (!_hasView) return true;
            if (!InView(ground, size)) return true;
            if (ViewDepth(ground) >= _fogHidden) return true;
            return BehindRise(ground, size);
        }

        /// <summary>A roll in [0, 1) from the run's seed: the same (a, b, salt) gives the same roll all run.</summary>
        internal double Roll(int a, int b, int salt)
        {
            return TerrainFeatures.U01(Seed, a, b, salt);
        }

        /// <summary>
        /// A puff of snow bits thrown up at a point (hooves, a pounce, a hit): count bits at about
        /// speed m/s plus push, size metres each, landing at floorY.
        /// </summary>
        internal void Puff(Vector3 at, Vector3 push, int count, float speed, float size, float floorY)
        {
            if (_puffsOff) return;

            try
            {
                PropDirector.Burst(at, push, SnowBits(), count, speed, size, floorY, 1.5f);
            }
            catch (Exception e)
            {
                _puffsOff = true;
                Report("Snow puffs switched off after an error: ", e);
            }
        }

        /// <summary>One footprint in the snow (see SnowTrackSystem.Stamp); prints last lifeSeconds.</summary>
        internal void Print(Vector3 at, float yawRad, float length, float width, float strength, float lifeSeconds)
        {
            Stamp(at, yawRad, length, width, TrackKind.Print, strength, lifeSeconds);
        }

        /// <summary>A body-sized hollow in the snow (a fox's bed, where an animal lay or fell).</summary>
        internal void Bed(Vector3 at, float yawRad, float length, float width, float strength, float lifeSeconds)
        {
            Stamp(at, yawRad, length, width, TrackKind.Slide, strength, lifeSeconds);
        }

        private void Stamp(Vector3 at, float yawRad, float length, float width, TrackKind kind, float strength,
            float lifeSeconds)
        {
            SnowTrackSystem tracks = SnowTrackSystem.Instance;
            if (_tracksOff || tracks == null) return;

            try
            {
                tracks.Stamp(at, yawRad, length, width, kind, strength, lifeSeconds);
            }
            catch (Exception e)
            {
                _tracksOff = true;
                Report("Animal tracks switched off after an error: ", e);
            }
        }

        /// <summary>A stroke for a continuous mark (the bear sliding on its belly); -1 when there is none to be had.</summary>
        internal int OpenStroke()
        {
            SnowTrackSystem tracks = SnowTrackSystem.Instance;
            if (_tracksOff || tracks == null) return -1;

            try
            {
                return tracks.OpenStroke();
            }
            catch (Exception e)
            {
                _tracksOff = true;
                Report("Animal tracks switched off after an error: ", e);
                return -1;
            }
        }

        /// <summary>Where a stroke's owner is now (see SnowTrackSystem.Mark).</summary>
        internal void MarkStroke(int stroke, Vector3 at, float headingRad, TrackKind kind, float width, float strength,
            float lifeSeconds, bool contact)
        {
            SnowTrackSystem tracks = SnowTrackSystem.Instance;
            if (stroke < 0 || _tracksOff || tracks == null) return;

            try
            {
                tracks.Mark(stroke, at, headingRad, kind, width, strength, lifeSeconds, contact);
            }
            catch (Exception e)
            {
                _tracksOff = true;
                Report("Animal tracks switched off after an error: ", e);
            }
        }

        /// <summary>Done with a stroke (pass -1 safely).</summary>
        internal void CloseStroke(int stroke)
        {
            SnowTrackSystem tracks = SnowTrackSystem.Instance;
            if (stroke < 0 || _tracksOff || tracks == null) return;

            try
            {
                tracks.CloseStroke(stroke);
            }
            catch (Exception e)
            {
                _tracksOff = true;
                Report("Animal tracks switched off after an error: ", e);
            }
        }

        /// <summary>Tell the rest of the game what an animal did. Nothing is said once the run is over.</summary>
        internal void Tell(in WildlifeNews news)
        {
            if (!_playing) return;
            WildlifeEvents.Raise(news);
        }

        /// <summary>Any URP/Lit material the player already shows: copying it keeps the shader in WebGL builds.</summary>
        internal Material Template()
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

        /// <summary>The slope's plain snow material (a hiding fox's coat takes it on, and it moves); a snow-white copy of the template without terrain.</summary>
        internal Material SnowMaterial()
        {
            if (_snowMaterial != null) return _snowMaterial;

            _snowMaterial = _terrain != null ? _terrain.PlainMaterial : null;
            if (_snowMaterial == null)
            {
                var snow = new ArtPart
                {
                    Name = "Snow",
                    Color = new ArtColor(0.95f, 0.97f, 1f),
                    Smoothness = 0.3f
                };
                _snowMaterial = ArtMeshFactory.GetMaterial(snow, Template());
            }
            return _snowMaterial;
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

        /// <summary>How far away the fog hides something new (no fog: nowhere).</summary>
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

        #endregion
    }
}
