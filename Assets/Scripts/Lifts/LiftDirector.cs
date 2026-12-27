using System;
using System.Collections.Generic;
using UnityEngine;
using Shredsquatch.Art;
using Shredsquatch.Core;
using Shredsquatch.Player;
using Shredsquatch.Procedural;
using Shredsquatch.Rendering;
using Shredsquatch.Terrain;
using Shredsquatch.Tricks;

namespace Shredsquatch.Lifts
{
    /// <summary>
    /// The lift lines near the rider: towers, cables, stations, kickers, grind lines and the moving
    /// chairs and cabins. Every half second it asks LiftLayout which lines reach near the rider and
    /// tears down the ones left behind. Each line is seated on the snow from its top terminal down,
    /// one support at a time (LiftPath), the nearest lines first and only a piece or two a frame;
    /// each support becomes one merged piece (the tower and the two cables of its uphill span),
    /// solid masts, and a grind line along each cable chained to the span above (GrindSurface.Next).
    /// The chairs and cabins are a small pool placed each frame in closed form along the loop, the
    /// nearest first. A chair or cabin meeting a rider on its cable knocks them off, unless they
    /// hopped it. Hops and knock-offs are reported on LiftEvents; hop points are paid through
    /// GameManager.AddBonusScore. Nothing is allocated per frame. The lift at the start (SummitLayout) stands
    /// at once instead, has its name on its top station, and two people sit on every other of its chairs.
    /// </summary>
    public sealed class LiftDirector : MonoBehaviour
    {
        /// <summary>The one director in the scene (created by SceneInitializer.EnsureSystems).</summary>
        public static LiftDirector Instance { get; private set; }

        // The window lines are built in, from the rider (desktop / phone): ahead is downhill (+z)
        private const float BuildAhead = 650f, BuildAheadLight = 500f;
        private const float BuildBehind = 300f, BuildBehindLight = 250f;
        private const float BuildSide = 700f, BuildSideLight = 500f;
        private const float TearDownBehind = 420f;
        // A line can be 2.6 km long: what was built of it this far behind the rider goes, a few objects a
        // scan, and a rider who comes back within PrunedReach of what has gone gets the line afresh
        private const float PruneBehind = 600f, PrunedReach = 300f;
        private const int PrunePerScan = 16;
        private const float ScanInterval = 0.5f;
        private const int MaxLines = 16;

        // Pieces built a frame, and how far the towers are drawn
        private const int PiecesPerFrame = 2, PiecesPerFrameLight = 1;

        // The lift at the start is built in one go while the rider is above this (course z): the title and a
        // run's first moments look right at it
        private const float SummitAtOnce = 60f;
        private const float TowerShow = 450f, TowerShowLight = 300f;

        // The carriers: pool sizes and how far from the rider they are shown
        private const int ChairPool = 24, ChairPoolLight = 12, CabinPool = 10, CabinPoolLight = 6;
        private const float ChairShow = 200f, ChairShowLight = 140f, CabinShow = 260f, CabinShowLight = 180f;
        private const int MaxCandidates = 256;

        // The cables as drawn
        private const int CableSides = 6, CableSidesLight = 4;
        private const float CableRadius = 0.06f;

        // A chair's grip is this far above its model's origin (ArtKind.ChairliftChair, LiftArt.ChairLite)
        private const float ChairGrip = 2f;

        // Under a chair (from its grip) or a cabin the rider passes clear
        private const float ChairDepth = 2.4f, CabinDepth = 3.6f;

        // The roofs a rider lands on. A station's housing and a cabin are there only for one whose feet are
        // above them (the cables end inside a housing, and one riding a cable meets a cabin by MeetCarriers
        // alone): on once over the top, off again this far under it. All but the cabins' fall a little
        // downhill, so that a board never comes to rest on one
        private const float RoofThickness = 0.3f, RoofLetGo = 0.3f, RoofFall = 3f, CabinRoofNear = 10f;
        private const float HutRoof = 2.72f, HutTop = 2.4f;

        // A station's leg as a solid: a little over what is drawn (LiftArt.LegRadius)
        private const float LegSolidRadius = LiftArt.LegRadius + 0.02f;

        /// <summary>The names of the roofs' colliders: a station's wheel housing, its hut, a gondola cabin.</summary>
        public const string HousingRoofName = "HousingRoof", HutRoofName = "HutRoof", CabinRoofName = "CabinRoof";

        /// <summary>The names of the board on the lift at the start, and of two people on a chair.</summary>
        public const string SummitBoardName = "SummitLiftBoard", PairName = "ChairPair";

        // Hop and knock: the feet must be this far over the grip to clear it; the rider must be
        // this near the cable across; a line left this long ago still counts; one carrier pays once
        // in this long
        private const float HopClearance = 0.25f;
        private const float CableReach = 1.2f;
        private const float RecentLine = 1.5f;
        private const float PaidMemory = 3f;
        private const float MinKnockKmh = 30f;
        private const float TeleportStep = 30f;

        /// <summary>Points for hopping a chair, and a gondola cabin, while grinding its cable.</summary>
        public const int ChairHopPoints = 250, CabinHopPoints = 300;

        // Grind line groups of the cables: up cables even, down cables odd, far above the town's
        private const int FirstGroup = 1 << 24;

        // Night light: the beacons blink at 1 Hz from dusk, the terminal lamps glow steady
        private static readonly Color BeaconColor = new Color(1f, 0.42f, 0.1f);
        private static readonly Color BeaconGlow = new Color(1f, 0.35f, 0.05f);
        private static readonly Color LampColor = new Color(1f, 0.86f, 0.62f);
        private static readonly Color LampGlow = new Color(1f, 0.82f, 0.55f);

        private TerrainGenerator _terrain;
        private Transform _rider;
        private RailGrindController _rails;
        private CrashHandler _crash;
        private float _nextRiderLookup;

        // The world: a TerrainGenerator's, or one a test gives
        private bool _worldGiven;
        private int _seed;
        private TerrainFeatureSettings _settings;
        private GroundSampler _ground;
        private GroundSampler _terrainGround;
        private Func<Vector2, float> _kickerGround;

        private readonly List<Runtime> _runtimes = new List<Runtime>();
        private readonly List<LiftLine> _found = new List<LiftLine>();
        private readonly Dictionary<int, Runtime> _groups = new Dictionary<int, Runtime>();
        private readonly double[] _points = new double[3 * LiftPath.MaxSpanPoints];
        private int _nextGroup = FirstGroup;
        private float _nextScan;
        private double _clock;
        private int _frameStamp;

        // The carriers
        private readonly List<Transform> _chairs = new List<Transform>();
        private readonly List<GameObject> _pairs = new List<GameObject>();     // a chair's two people, once it has had any
        private readonly List<Transform> _cabins = new List<Transform>();
        private readonly List<Renderer> _cabinBodies = new List<Renderer>();
        private readonly List<Collider> _cabinRoofs = new List<Collider>();
        private readonly Material[] _cabinLooks = new Material[4];
        private readonly float[] _candidateKey = new float[MaxCandidates];
        private readonly int[] _candidateIndex = new int[MaxCandidates];
        private readonly Candidate[] _candidates = new Candidate[MaxCandidates];

        // The rider last frame
        private Vector3 _lastRider;
        private bool _haveLastRider;

        // Night
        private Material _beaconMaterial;
        private Material _lampMaterial;
        private int _beaconState = -1;
        private int _lampState = -1;

        private GameManager _gameManager;
        private bool _failed;
        private int _groundLayer;
        private int _obstacleLayer;

        // One line being built and shown
        private sealed class Runtime
        {
            public LiftLine Line;
            public LiftPath Path;
            public GameObject Root;
            public int Group;
            public GrindSurface LastUp, LastDown;
            public sbyte[] Kickers;
            public float[] PaidAt;
            public int TriedFrame;
            public readonly List<Collider> HousingRoofs = new List<Collider>(2);

            // What was built, from the top down, how much of it has gone again, and down to where (course z)
            public readonly List<Built> Built = new List<Built>();
            public int Pruned;
            public float PrunedZ = float.NegativeInfinity;
        }

        private struct Built
        {
            public GameObject Object;
            public float Z;
        }

        private struct Candidate
        {
            public Runtime Runtime;
            public Vector3 Position;
            public bool Up;
            public bool Pair;
        }

        // With domain reload off in the editor, statics outlive the objects they point at
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Instance = null;
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(this);
                return;
            }
            Instance = this;

            // The lines hang under this object in world space
            transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            transform.localScale = Vector3.one;

            _groundLayer = Math.Max(0, LayerMask.NameToLayer("Ground"));
            _obstacleLayer = LayerMask.NameToLayer("Obstacles");
            _terrainGround = TerrainGround;
            _kickerGround = KickerGround;
            CourseOrigin.Shifted += HandleShifted;
        }

        // The world moved: every line goes with the snow it stands on (its path is on the course)
        private void HandleShifted(Vector3 delta)
        {
            _lastRider += delta;
            for (int i = 0; i < _runtimes.Count; i++)
            {
                if (_runtimes[i].Root != null) _runtimes[i].Root.transform.position += delta;
            }
            for (int i = 0; i < _chairs.Count; i++)
            {
                if (_chairs[i] != null) _chairs[i].position += delta;
            }
            for (int i = 0; i < _cabins.Count; i++)
            {
                if (_cabins[i] != null) _cabins[i].position += delta;
            }
        }

        private void OnDestroy()
        {
            CourseOrigin.Shifted -= HandleShifted;
            Unhook();
            ClearLines();
            Discard(_beaconMaterial);
            Discard(_lampMaterial);
            if (Instance == this) Instance = null;
        }

        /// <summary>The lines with something built.</summary>
        public int LiveLines
        {
            get
            {
                int live = 0;
                for (int i = 0; i < _runtimes.Count; i++)
                {
                    if (_runtimes[i].Path.SeatedCount > 0) live++;
                }
                return live;
            }
        }

        /// <summary>Wired by SceneInitializer.WirePlayerInstance.</summary>
        public void SetPlayer(GameObject player)
        {
            _rider = player != null ? player.transform : null;
            _rails = player != null ? player.GetComponent<RailGrindController>() : null;
            _crash = player != null ? player.GetComponent<CrashHandler>() : null;
            _haveLastRider = false;
        }

        /// <summary>Wired by SceneInitializer.WirePlayerInstance (reads Seed, Features and the ground each run).</summary>
        public void SetTerrain(TerrainGenerator terrain)
        {
            _terrain = terrain;
            if (!_worldGiven) ClearLines();
        }

        /// <summary>For tests: a world without a TerrainGenerator (its seed, settings and snow). Clears every line.</summary>
        public void SetWorld(int seed, TerrainFeatureSettings settings, GroundSampler ground)
        {
            _worldGiven = ground != null;
            _seed = seed;
            _settings = settings;
            _ground = ground;
            ClearLines();
            _clock = 0;
            _nextScan = 0;
        }

        /// <summary>For tests and shots: the support positions of a built line (world, at the cable seats); false when nothing of it is built.</summary>
        public bool TryGetBuiltLine(LiftLine line, List<Vector3> seats)
        {
            Runtime runtime = Find(line);
            if (runtime == null || runtime.Path.SeatedCount == 0) return false;
            if (seats != null)
            {
                seats.Clear();
                for (int i = runtime.Path.First; i < runtime.Path.Next; i++)
                {
                    seats.Add(OnCourse(line.X, runtime.Path.SeatY(i), line.SupportZ[i]));
                }
            }
            return true;
        }

        /// <summary>For tests: the object a line is built under (its towers, stations, cables and kickers); null when it is not built.</summary>
        public Transform RootOf(LiftLine line)
        {
            Runtime runtime = Find(line);
            return runtime != null && runtime.Root != null ? runtime.Root.transform : null;
        }

        /// <summary>For tests: seconds on the carriers' clock (it starts at 0 with every run).</summary>
        public double CarrierClock => _clock;

        private void Start()
        {
            Hook();
        }

        private void Update()
        {
            if (_failed) return;
            try
            {
                Hook();
                if (!TryGetRider(out Vector3 rider) || !ResolveWorld()) return;

                float dt = Time.deltaTime;
                _clock += dt;
                _frameStamp++;

                if (Time.time >= _nextScan)
                {
                    _nextScan = Time.time + ScanInterval;
                    Scan(rider);
                }

                BuildSome(rider);
                UpdateNight();
                PlaceCarriers(rider);
                MeetCarriers(rider, dt);
                RoofsUnder(rider);

                _lastRider = rider;
                _haveLastRider = true;
            }
            catch (Exception e)
            {
                // Never every frame: one warning, then the lifts stay as they are
                _failed = true;
                Debug.LogWarning("[LiftDirector] lifts switched off: " + e.Message);
            }
        }

        #region World and rider

        private void Hook()
        {
            if (_gameManager != null || GameManager.Instance == null) return;
            _gameManager = GameManager.Instance;
            _gameManager.OnRunStarted += HandleRunStarted;
            _gameManager.OnReturnedToMenu += HandleReturnedToMenu;
        }

        private void Unhook()
        {
            if (_gameManager == null) return;
            _gameManager.OnRunStarted -= HandleRunStarted;
            _gameManager.OnReturnedToMenu -= HandleReturnedToMenu;
            _gameManager = null;
        }

        private void HandleRunStarted()
        {
            // A new run may be a new mountain: start over, and the carriers' clock with it
            ClearLines();
            _clock = 0;
            _nextScan = 0;
            _haveLastRider = false;
        }

        private void HandleReturnedToMenu()
        {
            ClearLines();
            _nextScan = 0;
            _haveLastRider = false;
        }

        private bool ResolveWorld()
        {
            if (_worldGiven) return _ground != null && _settings != null;
            if (_terrain == null) return false;

            int seed = _terrain.Seed;
            TerrainFeatureSettings settings = _terrain.Features;
            if (settings == null) return false;
            if (seed != _seed || !ReferenceEquals(settings, _settings))
            {
                ClearLines();
                _seed = seed;
                _settings = settings;
            }
            _ground = _terrainGround;
            return true;
        }

        // The snow by course z and course height, as the lines' own paths have them
        private bool TerrainGround(double x, double z, out double y)
        {
            y = 0;
            if (_terrain == null || !_terrain.TryGetSurfaceHeight((float)x, CourseOrigin.WorldZ(z), out float h)) return false;
            y = CourseOrigin.CourseY(h);
            return true;
        }

        // The world's snow under a world place
        private float KickerGround(Vector2 p)
        {
            return _ground != null && _ground(p.x, CourseOrigin.CourseZ(p.y), out double y) ? CourseOrigin.WorldY(y) : 0f;
        }

        // Where a place on the course is in the world now
        private static Vector3 OnCourse(double x, double courseY, double courseZ)
        {
            return new Vector3((float)x, CourseOrigin.WorldY(courseY), CourseOrigin.WorldZ(courseZ));
        }

        private bool TryGetRider(out Vector3 position)
        {
            if (_rider == null && Time.unscaledTime >= _nextRiderLookup)
            {
                // Not told who the rider is (a menu or a test scene): the camera rides with them
                _nextRiderLookup = Time.unscaledTime + 1f;
                Camera main = Camera.main;
                if (main != null) _rider = main.transform;
            }

            position = _rider != null ? _rider.position : Vector3.zero;
            return _rider != null;
        }

        private static bool IsLight => TerrainGenerator.LightTreeLine;

        #endregion

        #region Lines

        private void Scan(Vector3 rider)
        {
            // The lines are laid out along the course
            rider.z = (float)CourseOrigin.CourseZ(rider.z);

            bool light = IsLight;
            float side = light ? BuildSideLight : BuildSide;
            float ahead = light ? BuildAheadLight : BuildAhead;
            float behind = light ? BuildBehindLight : BuildBehind;

            // Tear down what the rider has left behind or moved away from
            for (int i = _runtimes.Count - 1; i >= 0; i--)
            {
                LiftLine line = _runtimes[i].Line;
                bool gone = rider.z > line.BottomZ + TearDownBehind
                    || rider.z < line.TopZ - ahead - 200f
                    || Mathf.Abs(rider.x - (float)line.X) > side + 100f;
                gone |= _runtimes[i].PrunedZ > rider.z - PrunedReach;
                if (gone) Remove(i);
                else Prune(_runtimes[i], rider.z - PruneBehind);
            }

            // A line whose next support has been left behind with no snow under it would wait for
            // ever: start it again from the towers still in reach
            float show = light ? TowerShowLight : TowerShow;
            for (int i = _runtimes.Count - 1; i >= 0; i--)
            {
                Runtime runtime = _runtimes[i];
                bool stuck = !runtime.Path.Complete && runtime.TriedFrame == _frameStamp - 1 && NextZ(runtime) < rider.z - show;
                if (!stuck) continue;

                int start = StartInReach(runtime.Line, rider.z - show);
                if (start < 0) continue;
                LiftLine line = runtime.Line;
                Remove(i);
                Add(line, start);
            }

            _found.Clear();
            LiftLayout.LinesInRect(_seed, _settings, rider.x - side, rider.z - behind, rider.x + side, rider.z + ahead, _found);
            for (int i = 0; i < _found.Count && _runtimes.Count < MaxLines; i++)
            {
                if (Find(_found[i]) == null) Add(_found[i], 0);
            }
        }

        private Runtime Find(LiftLine line)
        {
            for (int i = 0; i < _runtimes.Count; i++)
            {
                if (ReferenceEquals(_runtimes[i].Line, line)) return _runtimes[i];
            }
            return null;
        }

        // The first support from z down with snow under it that is not the bottom terminal, or -1
        private int StartInReach(LiftLine line, double z)
        {
            for (int i = 0; i < line.SupportZ.Count - 1; i++)
            {
                if (line.SupportZ[i] >= z && _ground(line.X, line.SupportZ[i], out _)) return i;
            }
            return -1;
        }

        private void Add(LiftLine line, int start)
        {
            var root = new GameObject(line.Kind == LiftKind.Gondola ? "Gondola" : "Chairlift");
            root.transform.SetParent(transform, false);

            var runtime = new Runtime
            {
                Line = line,
                Path = new LiftPath(line),
                Root = root,
                Group = _nextGroup,
                Kickers = new sbyte[line.KickerSpans.Count],
                TriedFrame = -1
            };
            runtime.PaidAt = new float[runtime.Path.CarrierCount];
            for (int k = 0; k < runtime.PaidAt.Length; k++) runtime.PaidAt[k] = float.NegativeInfinity;

            if (start > 0) runtime.Path.SkipTo(start);
            for (int k = 0; k < runtime.Kickers.Length; k++)
            {
                if (line.KickerSpans[k] < start) runtime.Kickers[k] = -1;
            }

            _nextGroup += 2;
            if (_nextGroup > int.MaxValue - 4) _nextGroup = FirstGroup;
            _groups[runtime.Group] = runtime;
            _groups[runtime.Group + 1] = runtime;
            _runtimes.Add(runtime);
        }

        private void Remove(int index)
        {
            Runtime runtime = _runtimes[index];
            _groups.Remove(runtime.Group);
            _groups.Remove(runtime.Group + 1);
            Discard(runtime.Root);
            _runtimes.RemoveAt(index);
        }

        // Takes away a few of the objects of a line that stand above z, the furthest first
        private static void Prune(Runtime runtime, float z)
        {
            for (int n = 0; n < PrunePerScan && runtime.Pruned < runtime.Built.Count; n++)
            {
                Built built = runtime.Built[runtime.Pruned];
                if (built.Z >= z) return;
                Discard(built.Object);
                runtime.Built[runtime.Pruned++] = default;
                runtime.PrunedZ = built.Z;
            }
        }

        private static void Remember(Runtime runtime, GameObject built, double z)
        {
            runtime.Built.Add(new Built { Object = built, Z = (float)z });
        }

        private void ClearLines()
        {
            for (int i = _runtimes.Count - 1; i >= 0; i--) Remove(i);
            _groups.Clear();
            for (int i = 0; i < _chairs.Count; i++)
            {
                if (_chairs[i] != null) _chairs[i].gameObject.SetActive(false);
            }
            for (int i = 0; i < _cabins.Count; i++)
            {
                if (_cabins[i] != null) _cabins[i].gameObject.SetActive(false);
            }
        }

        // A piece or two a frame, for the lines nearest the rider
        private void BuildSome(Vector3 rider)
        {
            float riderZ = (float)CourseOrigin.CourseZ(rider.z);
            int budget = IsLight ? PiecesPerFrameLight : PiecesPerFrame;
            while (budget > 0)
            {
                Runtime best = null;
                float bestDistance = float.MaxValue;
                for (int i = 0; i < _runtimes.Count; i++)
                {
                    Runtime runtime = _runtimes[i];
                    if (runtime.TriedFrame == _frameStamp || !HasWork(runtime)) continue;
                    float distance = Mathf.Abs(rider.x - (float)runtime.Line.X) + Mathf.Abs(riderZ - (float)NextZ(runtime));
                    if (distance < bestDistance)
                    {
                        best = runtime;
                        bestDistance = distance;
                    }
                }
                if (best == null) return;

                if (Step(best)) budget -= best.Line.IsSummit && riderZ < SummitAtOnce ? 0 : 1;
                else best.TriedFrame = _frameStamp;    // its snow is not there yet: try again next frame
            }
        }

        private static bool HasWork(Runtime runtime)
        {
            if (!runtime.Path.Complete) return true;
            for (int k = 0; k < runtime.Kickers.Length; k++)
            {
                if (runtime.Kickers[k] == 0) return true;
            }
            return false;
        }

        private static double NextZ(Runtime runtime)
        {
            int next = Math.Min(runtime.Path.Next, runtime.Path.SupportCount - 1);
            return runtime.Line.SupportZ[next];
        }

        // One piece of work on a line: its next kicker that can go in, or its next support
        private bool Step(Runtime runtime)
        {
            LiftLine line = runtime.Line;
            for (int k = 0; k < runtime.Kickers.Length; k++)
            {
                if (runtime.Kickers[k] != 0 || runtime.Path.Next <= line.KickerSpans[k] + 1) continue;
                if (TryKicker(runtime, k)) return true;
            }

            if (runtime.Path.Complete || !runtime.Path.SeatNext(_ground)) return false;
            BuildSupport(runtime, runtime.Path.Next - 1);
            return true;
        }

        private void BuildSupport(Runtime runtime, int i)
        {
            LiftLine line = runtime.Line;
            LiftPath path = runtime.Path;
            bool gondola = line.Kind == LiftKind.Gondola;
            bool light = IsLight;
            float gauge = (float)line.Gauge;
            float height = (float)path.Height(i);
            Vector3 foot = OnCourse(line.X, path.GroundY(i), line.SupportZ[i]);
            Material snow = _terrain != null ? _terrain.SnowMaterial : null;

            Material plain = Plain();

            if (path.IsTerminal(i)) AddTerminal(runtime, i, foot, height, plain);

            if (i == 0) return;

            // The tower (not at the bottom terminal) and the two cables of the span above it, as one
            // piece; a line that starts part way down has no span above its first tower
            var b = new ModelBuilder(gondola ? "GondolaPiece" : "ChairPiece");
            if (!path.IsTerminal(i)) LiftArt.AddTower(b, height, gauge, gondola);
            if (i > path.First)
            {
                float span = (float)(line.SupportZ[i] - line.SupportZ[i - 1]);
                float yA = (float)(path.SeatY(i - 1) - path.GroundY(i));
                float sag = (float)path.Sag(i - 1);
                int segments = LiftArt.CableSegments(span);
                int sides = light ? CableSidesLight : CableSides;
                LiftArt.AddCable(b, -gauge, yA, -span, height, 0f, sag, segments, sides, CableRadius);
                LiftArt.AddCable(b, gauge, yA, -span, height, 0f, sag, segments, sides, CableRadius);
            }

            GroundDetail piece = GroundDetail.Build(b.Build(), snow, plain, _groundLayer, light ? TowerShowLight : TowerShow, !light);
            if (piece != null)
            {
                piece.transform.SetParent(runtime.Root.transform, false);
                piece.transform.position = foot;
                Remember(runtime, piece.gameObject, line.SupportZ[i]);
                Swap(piece.transform, LiftArt.BeaconPart, BeaconMaterial(plain));
            }

            if (!path.IsTerminal(i)) Remember(runtime, AddMast(runtime, foot, height), line.SupportZ[i]);

            if (i == path.First) return;

            // The grind lines along both cables, each carrying on from the span above
            runtime.LastUp = AddGrindLine(runtime, i - 1, true, runtime.LastUp);
            runtime.LastDown = AddGrindLine(runtime, i - 1, false, runtime.LastDown);
        }

        // What the lifts' painted parts are copied from
        private Material Plain() => _terrain != null ? _terrain.PlainMaterial : null;

        private void AddTerminal(Runtime runtime, int i, Vector3 foot, float seat, Material template)
        {
            LiftLine line = runtime.Line;
            bool gondola = line.Kind == LiftKind.Gondola;
            float rounded = Mathf.Round(seat * 10f) / 10f;
            string key = "LiftTerminal/" + (gondola ? "G" : "C") + "/" + line.Look + "/" + rounded.ToString("F1");

            var holder = new GameObject(i == 0 ? "TopTerminal" : "BottomTerminal");
            holder.transform.SetParent(runtime.Root.transform, false);
            Remember(runtime, holder, line.SupportZ[i]);

            // The hut (local -x) stands on the side away from the run (the run lies at -Side)
            float yaw = line.Side > 0 ? 180f : 0f;
            holder.transform.SetPositionAndRotation(foot, Quaternion.Euler(0f, yaw, 0f));
            int look = line.Look;
            Transform art = ArtMeshFactory.AttachModel(key, () => LiftArt.Terminal(line.Kind, rounded, look), holder.transform, template);
            Swap(art, LiftArt.BeaconPart, BeaconMaterial(template));
            Swap(art, LiftArt.LampPart, LampMaterial(template));

            // Under the wheel housing its four legs, each on its own with room to ride between them (their
            // tops clear of a rider coming off the cable's end), and the hut
            float gauge = (float)line.Gauge;
            float housing = LiftArt.TerminalHousing(line.Kind);
            float depth = LiftArt.TerminalDepth(line.Kind);
            float legTop = Mathf.Max(1f, rounded - housing * 0.5f - 0.6f);
            var solid = new GameObject("TerminalSolid");
            solid.transform.SetParent(holder.transform, false);
            if (_obstacleLayer >= 0) solid.layer = _obstacleLayer;
            solid.tag = "Rock";
            for (int leg = 0; leg < 4; leg++)
            {
                CapsuleCollider capsule = solid.AddComponent<CapsuleCollider>();
                capsule.direction = 1;
                capsule.radius = LegSolidRadius;
                capsule.height = legTop + LiftArt.LegSink;
                capsule.center = new Vector3((leg & 1) == 0 ? -LiftArt.LegX(line.Kind) : LiftArt.LegX(line.Kind),
                    (legTop - LiftArt.LegSink) * 0.5f, (leg & 2) == 0 ? -LiftArt.LegZ(line.Kind) : LiftArt.LegZ(line.Kind));
            }
            BoxCollider hut = solid.AddComponent<BoxCollider>();
            float hutX = -(gauge + 2.6f);
            hut.center = new Vector3(hutX, HutTop * 0.5f, 0f);
            hut.size = new Vector3(2.8f, HutTop, 3f);
            solid.AddComponent<RidableTop>();

            if (i == 0 && line.IsSummit)
            {
                // Its name, on the housing's face up the hill, whichever way the station is turned
                var board = new GameObject(SummitBoardName);
                board.transform.SetParent(holder.transform, false);
                board.transform.SetPositionAndRotation(foot + new Vector3(0f, rounded + housing * 0.5f - 0.1f, -0.5f * depth + 0.02f), Quaternion.identity);
                NoShadows(ArtMeshFactory.AttachModel(SummitBoardName, SummitArt.LiftBoard, board.transform, template));
            }

            // What is ridden: the snow on the hut and on the housing, as LiftArt.Terminal draws them
            AddRoof(HutRoofName, holder.transform, new Vector3(hutX, HutRoof, 0f), new Vector2(3.1f, 3.3f));
            Collider roof = AddRoof(HousingRoofName, holder.transform, new Vector3(0f, rounded + housing, 0f), new Vector2(2f * gauge + 1.4f, depth));
            roof.enabled = false;
            runtime.HousingRoofs.Add(roof);
        }

        // A roof to ride (Ground, a RoofDeck without a spring), its object at the middle of its top
        private Collider AddRoof(string name, Transform parent, Vector3 top, Vector2 size)
        {
            var roof = new GameObject(name);
            roof.layer = _groundLayer;
            roof.transform.SetParent(parent, false);
            roof.transform.localPosition = top;
            roof.transform.rotation = Quaternion.Euler(RoofFall, 0f, 0f);
            BoxCollider box = roof.AddComponent<BoxCollider>();
            box.center = new Vector3(0f, -RoofThickness * 0.5f, 0f);
            box.size = new Vector3(size.x, RoofThickness, size.y);
            RoofDeck.Mark(roof, 0f);
            return box;
        }

        private GameObject AddMast(Runtime runtime, Vector3 foot, float height)
        {
            var mast = new GameObject("Mast");
            mast.transform.SetParent(runtime.Root.transform, false);
            mast.transform.position = foot;
            if (_obstacleLayer >= 0) mast.layer = _obstacleLayer;
            mast.tag = "Rock";

            // From the snow to half a metre under the arm: the cables and wheels stay rideable
            float top = Mathf.Max(1.5f, height - 0.5f);
            CapsuleCollider capsule = mast.AddComponent<CapsuleCollider>();
            capsule.direction = 1;
            capsule.radius = 0.35f;
            capsule.height = top;
            capsule.center = new Vector3(0f, top * 0.5f, 0f);
            return mast;
        }

        private GrindSurface AddGrindLine(Runtime runtime, int span, bool up, GrindSurface previous)
        {
            int count = runtime.Path.FillSpanPoints(span, up, CableRadius, _points);
            if (count < 2) return previous;

            // The builder takes them from the line's own root
            Vector3 root = runtime.Root.transform.position;
            var points = new Vector3[count];
            for (int k = 0; k < count; k++)
            {
                points[k] = OnCourse(_points[3 * k], _points[3 * k + 1], _points[3 * k + 2]) - root;
            }

            var spec = new GrindLineSpec
            {
                Kind = RailType.Cable,
                Points = points,
                High = true,
                PointsCap = GrindLineRules.CableCap,
                Name = up ? "LiftCableUp" : "LiftCableDown",
                LineGroup = runtime.Group + (up ? 0 : 1),
                GroupLength = (float)(runtime.Line.BottomZ - runtime.Line.TopZ)
            };

            GrindSurface surface;
            try
            {
                surface = GrindLineBuilder.Build(runtime.Root.transform, in spec);
            }
            catch (ArgumentException)
            {
                // Too short to ride: the cable carries on without a line here
                return previous;
            }
            if (surface == null) return previous;
            Remember(runtime, surface.gameObject, runtime.Line.SupportZ[span + 1]);

            if (previous != null) previous.Next = surface;
            return surface;
        }

        private bool TryKicker(Runtime runtime, int index)
        {
            LiftLine line = runtime.Line;
            bool gondola = line.Kind == LiftKind.Gondola;
            int span = line.KickerSpans[index];
            float x = (float)line.KickerX;
            double lip = line.KickerLipZ(span);
            double entry = lip - line.KickerZLip;
            float half = (float)line.KickerBodyHalf;

            // Wait for the snow under the whole footprint
            if (!_ground(x, entry - 2f, out _) || !_ground(x - half, lip, out _) || !_ground(x + half, lip, out _)
                || !_ground(x, lip + (float)LiftLayout.KickerLandKeep, out _))
            {
                return false;
            }

            ParkMaterials materials = _terrain != null ? _terrain.ParkMaterials : null;
            ParkPiece piece = gondola ? ParkPiece.KickerLarge : ParkPiece.KickerMedium;
            if (ParkFeatureBuilder.TryPlaceKicker(piece, new Vector2(x, CourseOrigin.WorldZ(entry)), new Vector2(0f, 1f), 0f, _kickerGround, materials,
                    out GameObject root) && root != null)
            {
                root.transform.SetParent(runtime.Root.transform, true);
                Remember(runtime, root, lip);
                runtime.Kickers[index] = 1;
            }
            else
            {
                // The snow there will not take it: the span goes without
                runtime.Kickers[index] = -1;
            }
            return true;
        }

        // Destroy, also when the director is driven in an Edit Mode test
        private static void Discard(UnityEngine.Object thing)
        {
            if (thing == null) return;
            if (Application.isPlaying) Destroy(thing);
            else DestroyImmediate(thing);
        }

        private static void Swap(Transform art, string part, Material material)
        {
            if (art == null || material == null) return;
            Transform child = art.Find(part);
            if (child == null) return;
            Renderer renderer = child.GetComponent<Renderer>();
            if (renderer != null) renderer.sharedMaterial = material;
        }

        #endregion

        #region Night

        private Material BeaconMaterial(Material template)
        {
            if (_beaconMaterial == null)
            {
                _beaconMaterial = ProceduralRig.CreateMaterial(template, BeaconColor);
                _beaconMaterial.name = "LiftBeacon";
                ProceduralRig.SetEmission(_beaconMaterial, Color.black);
                _beaconState = -1;
            }
            return _beaconMaterial;
        }

        private Material LampMaterial(Material template)
        {
            if (_lampMaterial == null)
            {
                _lampMaterial = ProceduralRig.CreateMaterial(template, LampColor);
                _lampMaterial.name = "LiftLamp";
                ProceduralRig.SetEmission(_lampMaterial, Color.black);
                _lampState = -1;
            }
            return _lampMaterial;
        }

        // From dusk the beacons blink (half a second on, half off) and the lamps glow; set only on a change
        private void UpdateNight()
        {
            EnvironmentController sky = EnvironmentController.Instance;
            TimeOfDay phase = sky != null && sky.DayKm.HasValue ? DayCycle.PhaseAt(sky.DayKm.Value)
                : _gameManager != null ? _gameManager.GetTimeOfDay() : TimeOfDay.Midday;
            bool dark = phase == TimeOfDay.Dusk || phase == TimeOfDay.Night;

            int beacon = dark && Mathf.Repeat(Time.time, 1f) < 0.5f ? 1 : 0;
            if (_beaconMaterial != null && beacon != _beaconState)
            {
                _beaconState = beacon;
                _beaconMaterial.SetColor("_EmissionColor", beacon == 1 ? BeaconGlow : Color.black);
            }

            int lamp = dark ? 1 : 0;
            if (_lampMaterial != null && lamp != _lampState)
            {
                _lampState = lamp;
                _lampMaterial.SetColor("_EmissionColor", lamp == 1 ? LampGlow : Color.black);
            }
        }

        #endregion

        #region Carriers

        // The chairs and cabins nearest the rider, from the pools; the rest of the pools hidden
        private void PlaceCarriers(Vector3 rider)
        {
            bool light = IsLight;
            float chairShow = light ? ChairShowLight : ChairShow;
            float cabinShow = light ? CabinShowLight : CabinShow;
            double riderZ = CourseOrigin.CourseZ(rider.z);
            int count = 0;

            for (int r = 0; r < _runtimes.Count; r++)
            {
                Runtime runtime = _runtimes[r];
                LiftPath path = runtime.Path;
                if (path.SeatedCount < 2) continue;

                LiftLine line = runtime.Line;
                float show = line.Kind == LiftKind.Gondola ? cabinShow : chairShow;
                if (Mathf.Abs(rider.x - (float)line.X) > show) continue;

                for (int k = 0; k < path.CarrierCount && count < MaxCandidates; k++)
                {
                    if (!path.CarrierAt(path.CarrierS(k, _clock), out double z, out bool up)) continue;
                    if (Math.Abs(z - riderZ) > show) continue;
                    double y = path.CableY(z);
                    if (double.IsNaN(y)) continue;

                    float x = (float)(up ? line.UpCableX : line.DownCableX);
                    Vector3 position = OnCourse(x, y, z);
                    _candidates[count] = new Candidate { Runtime = runtime, Position = position, Up = up, Pair = line.IsSummit && (k & 1) == 0 };
                    _candidateKey[count] = (position - rider).sqrMagnitude;
                    _candidateIndex[count] = count;
                    count++;
                }
            }

            Array.Sort(_candidateKey, _candidateIndex, 0, count);

            int chairs = 0, cabins = 0;
            int chairPool = light ? ChairPoolLight : ChairPool;
            int cabinPool = light ? CabinPoolLight : CabinPool;
            for (int c = 0; c < count; c++)
            {
                Candidate candidate = _candidates[_candidateIndex[c]];
                bool gondola = candidate.Runtime.Line.Kind == LiftKind.Gondola;
                Quaternion facing = Quaternion.Euler(0f, candidate.Up ? 180f : 0f, 0f);
                if (gondola)
                {
                    if (cabins >= cabinPool) continue;
                    Transform cabin = Cabin(cabins, light);
                    cabin.SetPositionAndRotation(candidate.Position, facing);
                    SetCabinLook(cabins, candidate.Runtime.Line.Look);
                    if (!cabin.gameObject.activeSelf) cabin.gameObject.SetActive(true);
                    cabins++;
                }
                else
                {
                    if (chairs >= chairPool) continue;
                    Transform chair = Chair(chairs, light);
                    chair.SetPositionAndRotation(candidate.Position - new Vector3(0f, ChairGrip, 0f), facing);
                    SeatPair(chairs, chair, candidate.Pair, light);
                    if (!chair.gameObject.activeSelf) chair.gameObject.SetActive(true);
                    chairs++;
                }
            }

            for (int i = chairs; i < _chairs.Count; i++)
            {
                if (_chairs[i].gameObject.activeSelf) _chairs[i].gameObject.SetActive(false);
            }
            for (int i = cabins; i < _cabins.Count; i++)
            {
                if (_cabins[i].gameObject.activeSelf) _cabins[i].gameObject.SetActive(false);
            }
        }

        private Transform Chair(int index, bool light)
        {
            if (index < _chairs.Count) return _chairs[index];

            var chair = new GameObject("Chair");
            chair.transform.SetParent(transform, false);
            Material template = Plain();
            Transform art = light
                ? ArtMeshFactory.AttachModel("LiftChairLite", LiftArt.ChairLite, chair.transform, template)
                : ArtMeshFactory.Attach(ArtKind.ChairliftChair, 0, chair.transform, template);
            NoShadows(art);
            chair.SetActive(false);
            _chairs.Add(chair.transform);
            _pairs.Add(null);
            return chair.transform;
        }

        // The pool deals its chairs anew every frame: whether somebody sits on this one goes with the carrier it is now
        private void SeatPair(int index, Transform chair, bool seated, bool light)
        {
            GameObject pair = _pairs[index];
            if (pair == null)
            {
                if (!seated) return;
                pair = new GameObject(PairName);
                pair.transform.SetParent(chair, false);
                NoShadows(ArtMeshFactory.AttachModel(light ? "LiftPairLight" : "LiftPair",
                    light ? (Func<ArtModel>)(() => SummitArt.Pair(true)) : () => SummitArt.Pair(false), pair.transform, Plain()));
                _pairs[index] = pair;
            }
            if (pair.activeSelf != seated) pair.SetActive(seated);
        }

        private Transform Cabin(int index, bool light)
        {
            if (index < _cabins.Count) return _cabins[index];

            var cabin = new GameObject("Cabin");
            cabin.transform.SetParent(transform, false);
            Material template = Plain();
            Transform art = ArtMeshFactory.AttachModel("LiftCabin", () => LiftArt.Cabin(0), cabin.transform, template);
            if (light) NoShadows(art);
            Transform body = art != null ? art.Find("cabin") : null;
            _cabinBodies.Add(body != null ? body.GetComponent<Renderer>() : null);

            // Its roof, which moves with it
            Collider roof = AddRoof(CabinRoofName, cabin.transform, new Vector3(0f, LiftArt.CabinRoof, 0f), new Vector2(LiftArt.CabinRoofWidth, LiftArt.CabinRoofLength));
            roof.transform.localRotation = Quaternion.identity;
            var moves = roof.gameObject.AddComponent<Rigidbody>();
            moves.isKinematic = true;
            moves.useGravity = false;
            roof.enabled = false;
            _cabinRoofs.Add(roof);
            cabin.SetActive(false);
            _cabins.Add(cabin.transform);
            return cabin.transform;
        }

        // A cabin wears its line's paint: one shared material per look
        private void SetCabinLook(int index, int look)
        {
            Renderer body = _cabinBodies[index];
            if (body == null) return;
            look = ((look % _cabinLooks.Length) + _cabinLooks.Length) % _cabinLooks.Length;
            if (_cabinLooks[look] == null)
            {
                // The art kit's shared material for that paint, as LiftArt.Cabin(look) would get
                var paint = new ArtPart { Name = "cabin", Color = LiftArt.LookColor(look), Smoothness = 0.45f };
                _cabinLooks[look] = ArtMeshFactory.GetMaterial(paint, Plain());
            }
            if (body.sharedMaterial != _cabinLooks[look]) body.sharedMaterial = _cabinLooks[look];
        }

        private static void NoShadows(Transform art)
        {
            if (art == null) return;
            for (int i = 0; i < art.childCount; i++)
            {
                Renderer renderer = art.GetChild(i).GetComponent<Renderer>();
                if (renderer != null) renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
        }

        // The housings and the cabins the rider is over are there to land on, the others are not
        private void RoofsUnder(Vector3 rider)
        {
            for (int r = 0; r < _runtimes.Count; r++)
            {
                List<Collider> roofs = _runtimes[r].HousingRoofs;
                for (int i = 0; i < roofs.Count; i++) SetRoof(roofs[i], rider, true);
            }

            // On a cable or just off one the cabins are met as they always were
            bool offTheCables = _rails == null || (!_rails.IsGrinding && (_rails.LastLine == null || _rails.SinceLeftLine > RecentLine));
            bool any = false;
            for (int i = 0; i < _cabinRoofs.Count; i++)
            {
                Vector3 at = _cabins[i].position;
                bool near = _cabins[i].gameObject.activeSelf && Mathf.Abs(at.x - rider.x) < CabinRoofNear && Mathf.Abs(at.z - rider.z) < CabinRoofNear;
                any |= SetRoof(_cabinRoofs[i], rider, near && offTheCables);
            }

            // They ride on under the rider: where they are drawn is where they are
            if (any) Physics.SyncTransforms();
        }

        private static bool SetRoof(Collider roof, Vector3 rider, bool may)
        {
            if (roof == null) return false;
            float over = may ? roof.transform.InverseTransformPoint(rider).y : float.NegativeInfinity;
            bool there = over > (roof.enabled ? -RoofLetGo : 0f);
            if (there != roof.enabled) roof.enabled = there;
            return there;
        }

        // A chair or cabin meeting a rider on (or just off) its cable: a hop pays, anything lower is knocked off
        private void MeetCarriers(Vector3 rider, float dt)
        {
            if (_rails == null || !_haveLastRider || !(dt > 0f)) return;
            if (_gameManager == null || _gameManager.CurrentState != GameState.Playing) return;
            if ((rider - _lastRider).sqrMagnitude > TeleportStep * TeleportStep) return;

            GrindSurface line = _rails.CurrentSurface;
            if (line == null || !line.IsLine)
            {
                line = _rails.LastLine;
                if (line == null || _rails.SinceLeftLine > RecentLine) return;
            }
            if (!_groups.TryGetValue(line.LineGroup, out Runtime runtime)) return;

            bool up = ((line.LineGroup - runtime.Group) & 1) == 0;
            LiftLine lift = runtime.Line;
            float cableX = (float)(up ? lift.UpCableX : lift.DownCableX);
            if (Mathf.Abs(rider.x - cableX) > CableReach) return;

            LiftPath path = runtime.Path;
            bool gondola = lift.Kind == LiftKind.Gondola;
            float now = Time.time;
            double riderZ = CourseOrigin.CourseZ(rider.z), lastZ = CourseOrigin.CourseZ(_lastRider.z);
            for (int k = 0; k < path.CarrierCount; k++)
            {
                if (now - runtime.PaidAt[k] < PaidMemory) continue;
                if (!path.CarrierAt(path.CarrierS(k, _clock), out double z1, out bool up1) || up1 != up) continue;
                if (!path.CarrierAt(path.CarrierS(k, _clock - dt), out double z0, out bool up0) || up0 != up) continue;
                if (Math.Abs(z1 - riderZ) > 30) continue;

                // Swept: the carrier and the rider changed order along the cable this frame
                double before = z0 - lastZ, after = z1 - riderZ;
                if (before * after > 0) continue;

                double cableY = path.CableY(z1);
                if (double.IsNaN(cableY)) continue;
                Vector3 point = OnCourse(cableX, cableY, z1);
                float grip = point.y;
                float feet = rider.y;

                if (feet >= grip + HopClearance)
                {
                    runtime.PaidAt[k] = now;
                    int points = gondola ? CabinHopPoints : ChairHopPoints;
                    if (_gameManager != null) _gameManager.AddBonusScore(points, gondola ? ScoreSource.CabinHop : ScoreSource.ChairHop);
                    LiftEvents.Raise(new LiftNews(gondola ? LiftMoment.CabinHop : LiftMoment.ChairHop, points, point.x, point.y, point.z));
                }
                else if (feet >= grip - (gondola ? CabinDepth : ChairDepth))
                {
                    runtime.PaidAt[k] = now;
                    float riderSpeed = Mathf.Abs(rider.z - _lastRider.z) / dt;
                    float kmh = Mathf.Max(MinKnockKmh, (riderSpeed + (float)lift.CarrierSpeed) * 3.6f);
                    var push = new Vector3(0f, 0f, up ? -1f : 1f);
                    bool off = _rails.KnockOff();
                    bool down = _crash != null && _crash.Knockdown(point, kmh, push);
                    if (off || down) LiftEvents.Raise(new LiftNews(LiftMoment.KnockOff, 0, point.x, point.y, point.z));
                }
            }
        }

        #endregion
    }
}
