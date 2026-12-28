using System.Collections.Generic;
using UnityEngine;
using Shredsquatch.Art;
using Shredsquatch.Core;
using Shredsquatch.Player;
using Shredsquatch.Rendering;
using Shredsquatch.Terrain;
using Shredsquatch.Town;
using Shredsquatch.Toys;

namespace Shredsquatch.Modes
{
    /// <summary>
    /// The traffic in Hollypine's streets, and in those of any other place StreetPlans knows: cars, vans and
    /// snow plows driving the lanes and stopping at the lights, cars on the roads across, the horn
    /// warnings, the hits, and the points for hopping a car or a plow or for a close call (paid
    /// through GameManager.AddBonusScore and reported on TrafficEvents, which the HUD and the
    /// sounds listen to). On "GameModes", in every mode. TrafficSim decides everything, by the run's clock
    /// (RunStats.RunSeconds); this gives the vehicles bodies (pooled, VehicleBodies), acts on what happens,
    /// and sets the town's glow for the time of day. A body's only collider is its roof (Ground, a RoofDeck that bounces), there only for a
    /// rider coming down on it: it is off for one on the street, who meets the vehicle by the sim's
    /// distances alone, and a rider who has been on a roof is not hit by that vehicle on the way off.
    /// Allocates nothing a frame once its bodies are pooled.
    /// </summary>
    public sealed class TownTraffic : MonoBehaviour
    {
        /// <summary>Points for hopping a parked or moving car.</summary>
        public const int CarHopPoints = 750;
        /// <summary>Points for hopping a snow plow.</summary>
        public const int PlowHopPoints = 1500;
        /// <summary>Points for a close call with a moving vehicle.</summary>
        public const int CloseCallPoints = 250;
        /// <summary>Seconds between two close calls that pay.</summary>
        public const float CloseCallCooldown = 1.5f;

        /// <summary>A hit knocks the rider down at least this hard (km/h): a car, a plow.</summary>
        public const float CarKnockdownKmh = 30f, PlowKnockdownKmh = 40f;
        /// <summary>A plow's blade is heard scraping within this far (m), every PlowScrapeInterval seconds.</summary>
        public const float PlowScrapeRange = 80f, PlowScrapeInterval = 1.5f;
        /// <summary>Seconds between two settings of the town's glow.</summary>
        public const float GlowInterval = 0.5f;
        // The last metres of a street's end over which a car down it is drawn smaller and smaller
        private const float Dwindle = 15f;
        /// <summary>A plow's beacons swap this many times a second.</summary>
        public const float BeaconRate = 4f;

        // The traffic's own dice, hashed from the course seed (the town's salt block)
        private const int SaltTraffic = 190;

        private GameObject _player;
        private Transform _rider;
        private SnowboardPhysics _physics;
        private CrashHandler _crash;
        private TerrainGenerator _terrain;
        private TrafficSim _sim;
        private bool _active;
        private bool _inTown;
        private float _nextCloseCall;
        private float _nextScrape;
        private float _nextGlow;
        private float _nearest = float.PositiveInfinity;

        private static bool _riderInTown;

        // The bodies: one a vehicle, pooled by look
        private sealed class Body
        {
            public Transform Root;
            public int Look;
            public Renderer Renderer;
            /// <summary>The state its lights are drawn in (CarPalette.Row).</summary>
            public int Row;
            public float Ground;
            /// <summary>The roof's collider, off but for a rider above it; and whether the rider is on it, or has not got clear since.</summary>
            public Collider Deck;
            public bool Ridden;
            /// <summary>Seconds since it slipped on something, below 0 while it does not skid; and which way round.</summary>
            public float Skid = -1f;
            public int SkidSide = 1;
        }

        /// <summary>The name of a body's roof collider.</summary>
        public const string DeckName = "Roof";

        // A roof is there for a rider whose feet are no further under its top than this (m), and this near it
        private const float DeckUnder = 0.05f, DeckAhead = 12f, DeckBeside = 4f;
        // On it: no lower than this under where the board would ride (m)
        private const float OnDeckUnder = 0.15f;
        private readonly Mesh[] _deckMeshes = new Mesh[CarDeck.Plow + 1];

        private readonly Dictionary<int, Body> _bodies = new Dictionary<int, Body>();
        private readonly Stack<Body>[] _pool = new Stack<Body>[VehicleBodies.Looks];
        private readonly VehicleBodies _art = new VehicleBodies();
        private readonly List<int> _stale = new List<int>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            _riderInTown = false;
        }

        /// <summary>True while the rider is among the streets of a place (StreetPlans) with the traffic running.</summary>
        public static bool RiderInTown => _riderInTown;

        /// <summary>Metres from the rider to the nearest vehicle's footprint (+Infinity when none).</summary>
        public float NearestVehicleDistance => _nearest;

        /// <summary>The traffic itself (null until the terrain is known): its vehicles, or one put on a street with TrafficSim.Launch.</summary>
        public TrafficSim Sim => _sim;

        /// <summary>There are cars about: the rider is by a town.</summary>
        internal bool IsOut => _active && _inTown;

        /// <summary>
        /// A car or a plow went over something slippery: it goes round once in its lane and drives on. Only its body
        /// turns; the traffic never hears of it, so the lights, the queues and what it can hit stay as they are.
        /// False for one with the rider on its roof, for one that is skidding already and for one that is not drawn.
        /// </summary>
        internal bool Slip(int id)
        {
            if (!_bodies.TryGetValue(id, out Body body) || body.Root == null || body.Ridden || body.Skid >= 0f) return false;
            body.Skid = 0f;
            body.SkidSide = (id & 1) == 0 ? 1 : -1;
            return true;
        }

        /// <summary>Whether that car is skidding now (for tests).</summary>
        internal bool IsSkidding(int id) => _bodies.TryGetValue(id, out Body body) && body.Skid >= 0f;

        /// <summary>Wired by SceneInitializer.WirePlayerInstance.</summary>
        public void SetPlayer(GameObject player)
        {
            _player = player;
            _rider = player != null ? player.transform : null;
            _physics = player != null ? player.GetComponent<SnowboardPhysics>() : null;
            _crash = player != null ? player.GetComponent<CrashHandler>() : null;
        }

        /// <summary>Wired by SceneInitializer.WirePlayerInstance (reads Seed and Features each run).</summary>
        public void SetTerrain(TerrainGenerator terrain)
        {
            _terrain = terrain;
        }

        private void Awake()
        {
            CourseOrigin.Shifted += HandleShifted;
        }

        // The world moved: the vehicles, and the snow under them, go with it
        private void HandleShifted(Vector3 delta)
        {
            _sim?.SetOrigin(CourseOrigin.OffsetZ);
            foreach (KeyValuePair<int, Body> pair in _bodies)
            {
                Body body = pair.Value;
                body.Ground += delta.y;
                if (body.Root != null) body.Root.position += delta;
            }
        }

        private void Start()
        {
            if (GameManager.Instance != null) GameManager.Instance.OnRunStarted += HandleRunStarted;
        }

        private void OnDestroy()
        {
            CourseOrigin.Shifted -= HandleShifted;
            if (GameManager.Instance != null) GameManager.Instance.OnRunStarted -= HandleRunStarted;
            _riderInTown = false;
            for (int i = 0; i < _deckMeshes.Length; i++)
            {
                if (_deckMeshes[i] != null) Destroy(_deckMeshes[i]);
            }
            _art.Clear();
        }

        private void HandleRunStarted()
        {
            if (_sim != null) _sim.Reset();
            ReleaseAllBodies();
            LeaveTown(false);
            _nextCloseCall = 0f;
        }

        // A sim on the terrain's seed, made again when the seed changes
        private bool EnsureSim()
        {
            if (_terrain == null) _terrain = FindAnyObjectByType<TerrainGenerator>();
            if (_terrain == null) return false;

            int courseSeed = _terrain.Seed;
            if (_sim == null || _sim.TownSeed != courseSeed)
            {
                _sim = new TrafficSim((int)TerrainFeatures.Hash(courseSeed, 0, 0, SaltTraffic), courseSeed);
                _sim.SetOrigin(CourseOrigin.OffsetZ);
                _sim.Light = TerrainGenerator.LightTreeLine;
                ReleaseAllBodies();
            }
            return true;
        }

        private void Update()
        {
            GameManager gm = GameManager.Instance;
            if (gm != null && gm.CurrentState != GameState.MainMenu) Glow(gm.CurrentRun.Distance);
            bool run = gm != null && _rider != null && _physics != null && EnsureSim();
            if (!run || !GameModes.HasTraffic(gm.CurrentMode) || gm.CurrentState == GameState.MainMenu || gm.CurrentState == GameState.Film)
            {
                if (_active)
                {
                    _active = false;
                    _sim?.Reset();
                    ReleaseAllBodies();
                    LeaveTown(false);
                }
                return;
            }

            // Paused or on the results screen: leave the vehicles where they are
            if (gm.CurrentState != GameState.Playing) return;
            _active = true;

            float km = gm.CurrentRun.Distance;
            bool headlamp = gm.Progress.NightModeUnlocked;
            Vector3 position = _rider.position;
            if (!StreetPlans.TryNear(_terrain.Features, CourseOrigin.CourseZ(position.z), out _, out _))
            {
                if (_inTown)
                {
                    _sim.Reset();
                    ReleaseAllBodies();
                    LeaveTown(true);
                }
                _nearest = float.PositiveInfinity;
                return;
            }

            if (!_inTown)
            {
                _inTown = true;
                _riderInTown = true;
                TrafficEvents.Raise(new TrafficNews(TrafficMoment.TownEntered, 0, position.x, position.y, position.z));
            }

            float fog = SkyModel.Evaluate(km, headlamp).Visibility;
            if (gm.CurrentMode == GameMode.Storm) fog = Mathf.Min(fog, SkyModel.StormVisibility);

            // In fog of the weather's or the player's own as near as that lets the rider see
            if (EnvironmentController.Instance != null) fog = Mathf.Min(fog, EnvironmentController.Instance.Visibility);
            _sim.Fog = fog;

            Vector3 velocity = _physics.Velocity;
            var rider = new AvalancheRider
            {
                X = position.x,
                Z = position.z,
                Speed = velocity.z,
                LateralSpeed = velocity.x,
                Altitude = Mathf.Max(_physics.IsGrounded && _physics.GroundIsTerrain ? 0f : Altitude(position), RoofUnder(position, velocity)),
                Vulnerable = _crash != null && _crash.Vulnerable
            };

            _sim.Step(Time.deltaTime, gm.CurrentRun.RunSeconds, rider);
            HandleEvents(position, rider);
            Scrape(position);
            SyncBodies();
            _nearest = _sim.NearestDistance(position.x, position.z);
        }

        // What shines there by the hour of the run, or of the film while it is on
        private void Glow(float km)
        {
            if (Time.unscaledTime < _nextGlow) return;
            _nextGlow = Time.unscaledTime + GlowInterval;
            EnvironmentController sky = EnvironmentController.Instance;
            if (sky != null && sky.DayKm.HasValue) km = sky.DayKm.Value;
            TownBuilder.SetGlow(TownArt.GlowAt(km));
            ResortLook.SetGlow(ResortArt.GlowAt(km));
        }

        // The rider's height over the snow as the terrain draws it (a terrace or a car roof is not the ground)
        private float Altitude(Vector3 position)
        {
            if (_terrain != null && _terrain.TryGetSurfaceHeight(position.x, position.z, out float surface))
            {
                return Mathf.Max(0f, position.y - surface);
            }
            return 0f;
        }

        /// <summary>
        /// Puts every vehicle's roof there or takes it away for where the rider is now, and gives the height
        /// of the one they are on (or coming off), 0 for none: up there they are above it, however low its
        /// bonnet is.
        /// </summary>
        private float RoofUnder(Vector3 position, Vector3 velocity)
        {
            bool onSnow = _physics.IsGrounded && _physics.GroundIsTerrain;
            bool any = false;
            float height = 0f;
            IReadOnlyList<TownVehicle> vehicles = _sim.Vehicles;
            for (int i = 0; i < vehicles.Count; i++)
            {
                TownVehicle v = vehicles[i];
                if (!_bodies.TryGetValue(v.Id, out Body body) || body.Root == null || body.Deck == null) continue;

                Vector3 at = Quaternion.Inverse(body.Root.rotation) * (position - body.Root.position);
                int shape = VehicleBodies.DeckOf(body.Look);
                float beside = Mathf.Abs(at.x) - v.HalfWidth, past = Mathf.Abs(at.z) - v.HalfLength;
                bool over = beside < TrafficSim.RiderRadius && past < TrafficSim.RiderRadius;

                bool there = !onSnow && ((body.Deck.enabled && over)
                    || (at.y > CarDeck.HeightAt(shape, at.z) - DeckUnder && beside < DeckBeside && past < DeckAhead));
                if (there != body.Deck.enabled) body.Deck.enabled = there;
                any |= there;

                // Looked at a frame ahead: the two close on each other between one step and the next
                Vector3 closing = Quaternion.Inverse(body.Root.rotation) * (velocity - new Vector3(v.VX, 0f, v.VZ)) * Time.deltaTime;
                if (there && beside < TrafficSim.RiderRadius + Mathf.Abs(closing.x) && past < TrafficSim.RiderRadius + Mathf.Abs(closing.z)
                    && at.y > CarDeck.HeightAt(shape, at.z) - OnDeckUnder) body.Ridden = true;
                else if (!over) body.Ridden = false;
                if (body.Ridden) height = Mathf.Max(height, v.Roof);
            }

            // It drives on under them: where it is drawn is where it is
            if (any) Physics.SyncTransforms();
            return height;
        }

        private void LeaveTown(bool raise)
        {
            if (!_inTown) return;
            _inTown = false;
            _riderInTown = false;
            _nearest = float.PositiveInfinity;
            if (raise && _rider != null)
            {
                Vector3 p = _rider.position;
                TrafficEvents.Raise(new TrafficNews(TrafficMoment.TownLeft, 0, p.x, p.y, p.z));
            }
        }

        private void HandleEvents(Vector3 position, AvalancheRider rider)
        {
            IReadOnlyList<VehicleEvent> events = _sim.Events;
            for (int i = 0; i < events.Count; i++)
            {
                VehicleEvent e = events[i];
                bool plow = e.Kind == VehicleKind.Plow;
                float y = position.y;
                switch (e.Outcome)
                {
                    case VehicleOutcome.Hit:
                        Hit(position, rider, e);
                        break;

                    case VehicleOutcome.Hopped:
                    {
                        int points = plow ? PlowHopPoints : CarHopPoints;
                        GameManager.Instance?.AddBonusScore(points, plow ? ScoreSource.PlowHop : ScoreSource.CarHop);
                        TrafficEvents.Raise(new TrafficNews(plow ? TrafficMoment.PlowHop : TrafficMoment.CarHop, points, e.X, y, e.Z, plow));
                        break;
                    }

                    case VehicleOutcome.CloseCall:
                        if (Time.time < _nextCloseCall) break;
                        _nextCloseCall = Time.time + CloseCallCooldown;
                        GameManager.Instance?.AddBonusScore(CloseCallPoints, ScoreSource.TrafficCloseCall);
                        TrafficEvents.Raise(new TrafficNews(TrafficMoment.CloseCall, CloseCallPoints, e.X, y, e.Z, plow));
                        break;

                    case VehicleOutcome.Horn:
                        TrafficEvents.Raise(new TrafficNews(TrafficMoment.Horn, 0, e.X, y, e.Z, plow));
                        break;
                }
            }
        }

        // Knocked down from the side the vehicle came at, pushed along with it
        private void Hit(Vector3 position, AvalancheRider rider, in VehicleEvent e)
        {
            if (_crash == null || !_crash.Vulnerable) return;

            float vx = 0f, vz = 0f;
            bool across = false;
            IReadOnlyList<TownVehicle> vehicles = _sim.Vehicles;
            for (int i = 0; i < vehicles.Count; i++)
            {
                if (vehicles[i].Id != e.Id) continue;
                vx = vehicles[i].VX;
                vz = vehicles[i].VZ;
                across = vehicles[i].Axis == 1;
            }

            // What crosses comes from the side
            float front = across ? 0f : vz < rider.Speed ? 0.6f : -0.6f;
            var point = position + new Vector3(e.Side * 0.6f, 0.6f, front);
            float floor = e.Kind == VehicleKind.Plow ? PlowKnockdownKmh : CarKnockdownKmh;
            float kmh = Mathf.Max(floor, e.ClosingSpeed * 3.6f);
            if (_crash.Knockdown(point, kmh, new Vector3(vx, 0f, vz)))
            {
                TrafficEvents.Raise(new TrafficNews(TrafficMoment.Knockdown, 0, e.X, position.y, e.Z, e.Kind == VehicleKind.Plow));
            }
        }

        // Every plow near enough is heard scraping the road, now and then
        private void Scrape(Vector3 position)
        {
            if (Time.time < _nextScrape) return;
            _nextScrape = Time.time + PlowScrapeInterval;

            IReadOnlyList<TownVehicle> vehicles = _sim.Vehicles;
            for (int i = 0; i < vehicles.Count; i++)
            {
                TownVehicle v = vehicles[i];
                if (v.Kind != VehicleKind.Plow) continue;
                float dx = v.X - position.x, dz = v.Z - position.z;
                if (dx * dx + dz * dz > PlowScrapeRange * PlowScrapeRange) continue;
                TrafficEvents.Raise(new TrafficNews(TrafficMoment.PlowScrape, 0, v.X, position.y, v.Z, true));
            }
        }

        #region Bodies

        // The roof: what is ridden over a parked car, as one smooth shape that a board cannot catch on
        private Collider AddDeck(Transform root, int shape)
        {
            if (_deckMeshes[shape] == null) _deckMeshes[shape] = TownBuilder.BuildVehicleDeck(shape);

            var deck = new GameObject(DeckName);
            deck.layer = ParkFeatureBuilder.GroundLayer;
            deck.transform.SetParent(root, false);
            var moves = deck.AddComponent<Rigidbody>();
            moves.isKinematic = true;
            moves.useGravity = false;
            MeshCollider roof = deck.AddComponent<MeshCollider>();
            roof.convex = true;
            roof.sharedMesh = _deckMeshes[shape];
            roof.enabled = false;
            RoofDeck.Mark(deck, 1f);
            return roof;
        }

        // Every vehicle's body on the snow, pitched and leaning with it, nose along its lane; the brake lights
        // of those that slow down or stand on, the plows' beacons flashing
        private void SyncBodies()
        {
            _stale.Clear();
            foreach (KeyValuePair<int, Body> pair in _bodies) _stale.Add(pair.Key);

            bool beaconB = ((int)(Time.time * BeaconRate) & 1) != 0;
            IReadOnlyList<TownVehicle> vehicles = _sim.Vehicles;
            for (int i = 0; i < vehicles.Count; i++)
            {
                TownVehicle v = vehicles[i];
                _stale.Remove(v.Id);
                if (!_bodies.TryGetValue(v.Id, out Body body) || body.Root == null)
                {
                    body = AcquireBody(VehicleBodies.LookOf(v), _rider.position.y);
                    _bodies[v.Id] = body;
                }

                // Where no chunk is loaded, stay at the last height found
                float hc = Surface(v.X, v.Z, body.Ground);
                body.Ground = hc;
                float ax = v.Axis == 1 ? v.Heading * v.HalfLength : 0f, az = v.Axis == 1 ? 0f : v.Heading * v.HalfLength;
                float front = Surface(v.X + ax, v.Z + az, hc), back = Surface(v.X - ax, v.Z - az, hc);
                var forward = new Vector3(2f * ax, front - back, 2f * az);
                Vector3 up = Vector3.up;
                if (v.Axis == 1)
                {
                    // Along the slope: down on its lower wheels
                    var side = new Vector3(0f, Surface(v.X, v.Z + v.HalfWidth, hc) - Surface(v.X, v.Z - v.HalfWidth, hc), 2f * v.HalfWidth);
                    up = Vector3.Cross(side, forward);
                    if (up.y < 0f) up = -up;
                }
                Quaternion facing = Quaternion.LookRotation(forward, up);
                if (body.Skid >= 0f)
                {
                    body.Skid += Time.deltaTime;
                    facing *= Quaternion.Euler(0f, SlipRules.Skid(body.Skid, SlipRules.CarSeconds, 1, body.SkidSide), 0f);
                    if (body.Skid >= SlipRules.CarSeconds) body.Skid = -1f;
                }
                body.Root.SetPositionAndRotation(new Vector3(v.X, (front + back) * 0.5f, v.Z), facing);

                // Down the hill the street ends in open snow, in sight of who rides behind: it dwindles there rather than going out like a lamp
                double left = v.Axis == 0 && v.Lane > 0 ? _sim.Plan.Start(v.Cycle) + _sim.Plan.RoadEnd + TrafficSim.PastTheEnd - CourseOrigin.CourseZ(v.Z) : Dwindle;
                body.Root.localScale = Vector3.one * Mathf.Clamp((float)left / Dwindle, 0.02f, 1f);

                int row = CarPalette.Row(v.Braking, beaconB && v.Kind == VehicleKind.Plow);
                if (row != body.Row) Light(body, row);
            }

            for (int i = 0; i < _stale.Count; i++) ReleaseBody(_stale[i]);
        }

        private float Surface(float x, float z, float fallback)
        {
            return _terrain != null && _terrain.TryGetSurfaceHeight(x, z, out float h) ? h : fallback;
        }

        private Body AcquireBody(int look, float ground)
        {
            Stack<Body> pool = _pool[look];
            while (pool != null && pool.Count > 0)
            {
                Body pooled = pool.Pop();
                if (pooled.Root == null) continue;
                pooled.Root.gameObject.SetActive(true);
                pooled.Ground = ground;
                return pooled;
            }

            var root = new GameObject(look == VehicleBodies.PlowLook ? "TownPlow" : "TownCar").transform;
            root.SetParent(transform, false);
            root.gameObject.AddComponent<MeshFilter>().sharedMesh = _art.MeshOf(look);
            var body = new Body { Root = root, Look = look, Ground = ground, Renderer = root.gameObject.AddComponent<MeshRenderer>(), Deck = AddDeck(root, VehicleBodies.DeckOf(look)) };
            Light(body, 0);
            return body;
        }

        private void Light(Body body, int row)
        {
            body.Row = row;
            body.Renderer.sharedMaterial = _art.MaterialOf(row, _terrain != null ? _terrain.PlainMaterial : null);
        }

        private void ReleaseBody(int id)
        {
            if (!_bodies.TryGetValue(id, out Body body)) return;
            _bodies.Remove(id);
            body.Ridden = false;
            body.Skid = -1f;
            if (body.Root == null) return;

            if (body.Deck != null) body.Deck.enabled = false;
            body.Root.gameObject.SetActive(false);
            if (_pool[body.Look] == null) _pool[body.Look] = new Stack<Body>();
            _pool[body.Look].Push(body);
        }

        private void ReleaseAllBodies()
        {
            _stale.Clear();
            foreach (KeyValuePair<int, Body> pair in _bodies) _stale.Add(pair.Key);
            for (int i = 0; i < _stale.Count; i++) ReleaseBody(_stale[i]);
            _stale.Clear();
        }

        #endregion
    }
}
