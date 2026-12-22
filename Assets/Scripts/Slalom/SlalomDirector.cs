using System;
using System.Collections.Generic;
using UnityEngine;
using Shredsquatch.Art;
using Shredsquatch.Core;
using Shredsquatch.Lifts;
using Shredsquatch.Procedural;
using Shredsquatch.Terrain;

namespace Shredsquatch.Slalom
{
    /// <summary>
    /// The slalom courses near the rider: the flags and arches, the judge, the gate points and the
    /// finish bonuses (reported on SlalomEvents). Every half second it asks SlalomLayout for the
    /// courses ahead and shows the nearest two from a pool (20 poles and 2 arches each), seated on
    /// the snow once it is loaded. One SlalomJudge rides along: armed for the course whose start
    /// line the rider is coming up to, it judges each frame's step of the rider's feet. A passed
    /// gate pays through GameManager.ScoreTarget(SlalomGate) and flashes bright; a missed one
    /// greys; the finish pays the clean and time bonuses through AddBonusScore. Poles brushed by
    /// the rider swing on a spring about their foot (no colliders). Nothing is allocated per frame.
    /// </summary>
    public sealed class SlalomDirector : MonoBehaviour
    {
        /// <summary>The one director in the scene (created by SceneInitializer.EnsureSystems).</summary>
        public static SlalomDirector Instance { get; private set; }

        // The window courses are shown in, from the rider (ahead is downhill, +z)
        private const float ScanInterval = 0.5f;
        private const float ScanSide = (float)SlalomLayout.ScanSide, ScanBehind = (float)SlalomLayout.ScanBehind, ScanAhead = (float)SlalomLayout.ScanAhead;
        private const int Sets = 2;
        private const int PolesPerSet = 2 * SlalomCourse.Gates;

        // The judge is armed for a course when the rider is this near above its start line, this near its centre
        private const float ArmAbove = (float)SlalomLayout.ArmAbove, ArmSide = (float)SlalomLayout.ArmSide;

        // A pole is brushed within this of the rider (across), the rider's feet under its top
        private const float BrushReach = 0.7f;
        private const float BrushNear = 40f;

        // A passed gate flashes this long, this much towards white; a missed one greys
        private const float FlashSeconds = 0.4f;
        private const float FlashWhite = 0.55f;
        private static readonly Color MissedGrey = new Color(0.55f, 0.56f, 0.58f);

        // The arch posts are solid (the poles are not)
        private const float PostRadius = 0.16f;

        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int ColorId = Shader.PropertyToID("_Color");
        private static readonly Func<ArtModel> RedPole = () => SlalomArt.Pole(true);
        private static readonly Func<ArtModel> BluePole = () => SlalomArt.Pole(false);
        private static readonly Func<ArtModel> StartArch = () => SlalomArt.Arch("SLALOM");
        private static readonly Func<ArtModel> FinishArch = () => SlalomArt.Arch("FINISH");

        private TerrainGenerator _terrain;
        private Transform _rider;
        private float _nextRiderLookup;

        // The world: a TerrainGenerator's, or one a test gives
        private bool _worldGiven;
        private int _seed;
        private TerrainFeatureSettings _settings;
        private GroundSampler _ground;
        private GroundSampler _terrainGround;

        private readonly CourseSet[] _sets = new CourseSet[Sets];
        private readonly List<SlalomCourse> _found = new List<SlalomCourse>();
        private readonly SlalomCourse[] _shown = new SlalomCourse[Sets];
        private readonly bool[] _locked = new bool[Sets];
        private readonly List<SlalomEvent> _events = new List<SlalomEvent>();
        private readonly SlalomJudge _judge = new SlalomJudge();
        private CourseSet _judged;
        private MaterialPropertyBlock _block;
        private float _nextScan;

        private Vector3 _lastRider;
        private bool _haveLastRider;

        private GameManager _gameManager;
        private bool _failed;
        private int _obstacleLayer;

        // One course's poles and arches
        private sealed class CourseSet
        {
            public SlalomCourse Course;
            public GameObject Root;
            public bool Seated;
            public readonly Transform[] Poles = new Transform[PolesPerSet];
            public readonly Renderer[] PoleRenderers = new Renderer[PolesPerSet];
            public readonly FlagSpring[] Springs = new FlagSpring[PolesPerSet];
            public readonly Vector3[] LeanAxis = new Vector3[PolesPerSet];
            public readonly Vector3[] Feet = new Vector3[PolesPerSet];
            public readonly Color[] Colors = new Color[PolesPerSet];
            public readonly float[] FlashUntil = new float[SlalomCourse.Gates];
            public readonly byte[] GateState = new byte[SlalomCourse.Gates];    // 0 waiting, 1 passed, 2 missed
            public Transform Start, Finish;
            public bool Moving;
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

            // The courses hang under this object in world space
            transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            transform.localScale = Vector3.one;

            _obstacleLayer = LayerMask.NameToLayer("Obstacles");
            _terrainGround = TerrainGround;
            _block = new MaterialPropertyBlock();
            CourseOrigin.Shifted += HandleShifted;
        }

        // The world moved: the poles and arches go with the snow they stand on (the judge counts
        // along the course, and does not notice)
        private void HandleShifted(Vector3 delta)
        {
            _lastRider += delta;
            for (int i = 0; i < _sets.Length; i++)
            {
                CourseSet set = _sets[i];
                if (set == null) continue;
                if (set.Root != null) set.Root.transform.position += delta;
                for (int p = 0; p < set.Feet.Length; p++) set.Feet[p] += delta;
            }
        }

        private void OnDestroy()
        {
            CourseOrigin.Shifted -= HandleShifted;
            Unhook();
            if (Instance == this) Instance = null;
        }

        /// <summary>True while a course is being ridden.</summary>
        public bool OnCourse => _judge.State == SlalomState.Running;

        /// <summary>1-based number of the next gate to ride (1-10), for "GATE 4/10"; 0 when not on a course.</summary>
        public int ActiveGate => OnCourse ? Math.Min(SlalomCourse.Gates, _judge.NextGate + 1) : 0;

        /// <summary>The gates on the course being ridden (10), else 0.</summary>
        public int ActiveGateCount => OnCourse ? SlalomCourse.Gates : 0;

        /// <summary>For tests: the judge's course (armed, running or just finished), else null.</summary>
        public SlalomCourse JudgedCourse => _judge.Course;

        /// <summary>For tests: how many courses are shown and seated.</summary>
        public int ShownCourses
        {
            get
            {
                int shown = 0;
                for (int i = 0; i < _sets.Length; i++)
                {
                    if (_sets[i] != null && _sets[i].Course != null && _sets[i].Seated) shown++;
                }
                return shown;
            }
        }

        /// <summary>Wired by SceneInitializer.WirePlayerInstance.</summary>
        public void SetPlayer(GameObject player)
        {
            _rider = player != null ? player.transform : null;
            _haveLastRider = false;
        }

        /// <summary>Wired by SceneInitializer.WirePlayerInstance (reads Seed, Features and the ground each run).</summary>
        public void SetTerrain(TerrainGenerator terrain)
        {
            _terrain = terrain;
            if (!_worldGiven) Forget();
        }

        /// <summary>For tests: a world without a TerrainGenerator (its seed, settings and snow). Clears every course.</summary>
        public void SetWorld(int seed, TerrainFeatureSettings settings, GroundSampler ground)
        {
            _worldGiven = ground != null;
            _seed = seed;
            _settings = settings;
            _ground = ground;
            Forget();
        }

        /// <summary>For tests: where pole p (gate p / 2; even p left of the gate, odd p right) of a shown course stands; false when not shown.</summary>
        public bool TryGetPole(SlalomCourse course, int pole, out Vector3 foot)
        {
            foot = Vector3.zero;
            CourseSet set = SetOf(course);
            if (set == null || !set.Seated || pole < 0 || pole >= PolesPerSet) return false;
            foot = set.Feet[pole];
            return true;
        }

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

                if (Time.time >= _nextScan)
                {
                    _nextScan = Time.time + ScanInterval;
                    Scan(rider);
                }

                Seat();
                Judge(rider);
                Animate(rider);

                _lastRider = rider;
                _haveLastRider = true;
            }
            catch (Exception e)
            {
                // Never every frame: one warning, then the courses stay as they are
                _failed = true;
                Debug.LogWarning("[SlalomDirector] slalom switched off: " + e.Message);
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
            Forget();
        }

        private void HandleReturnedToMenu()
        {
            Forget();
        }

        // Every course let go and the judge disarmed: the next scan starts over
        private void Forget()
        {
            _judge.Reset();
            _judged = null;
            for (int i = 0; i < _sets.Length; i++)
            {
                if (_sets[i] != null) Release(_sets[i]);
            }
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
                _seed = seed;
                _settings = settings;
                Forget();
            }
            _ground = _terrainGround;
            return true;
        }

        // The snow by course z and course height, as the course's own layout has them
        private bool TerrainGround(double x, double z, out double y)
        {
            y = 0;
            if (_terrain == null || !_terrain.TryGetSurfaceHeight((float)x, CourseOrigin.WorldZ(z), out float h)) return false;
            y = CourseOrigin.CourseY(h);
            return true;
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

        #endregion

        #region Courses

        private static bool Same(SlalomCourse a, SlalomCourse b)
        {
            return a != null && b != null && a.Track == b.Track && a.Segment == b.Segment;
        }

        private CourseSet SetOf(SlalomCourse course)
        {
            for (int i = 0; i < _sets.Length; i++)
            {
                if (_sets[i] != null && Same(_sets[i].Course, course)) return _sets[i];
            }
            return null;
        }

        private void Scan(Vector3 rider)
        {
            _found.Clear();
            double riderZ = CourseOrigin.CourseZ(rider.z);
            SlalomLayout.CoursesInRect(_seed, _settings, rider.x - ScanSide, riderZ - ScanBehind, rider.x + ScanSide, riderZ + ScanAhead, _found);

            // Let go of the courses out of reach (never the one being ridden)
            for (int i = 0; i < _sets.Length; i++)
            {
                CourseSet set = _sets[i];
                if (set == null || set.Course == null) continue;
                if (set == _judged && _judge.State == SlalomState.Running) continue;
                bool kept = false;
                for (int f = 0; f < _found.Count && !kept; f++) kept = Same(_found[f], set.Course);
                if (!kept) Release(set);
            }

            // Show the nearest of the rest, taking a set back from a farther course when a nearer one
            // has none (never from the course being ridden): the courses of the runs beside the
            // rider's must not keep its own run's course from showing
            for (int step = 0; step < 4 * Sets + _found.Count; step++)
            {
                for (int i = 0; i < _sets.Length; i++)
                {
                    CourseSet set = _sets[i];
                    _shown[i] = set != null ? set.Course : null;
                    _locked[i] = set != null && set == _judged && _judge.State == SlalomState.Running;
                }

                int index = SlalomLayout.NextShown(rider.x, riderZ, _found, _shown, _locked, out SlalomCourse best);
                if (index < 0) return;

                if (_sets[index] == null) _sets[index] = CreateSet(index);
                else if (_sets[index].Course != null) Release(_sets[index]);
                Assign(_sets[index], best);
            }
        }

        private CourseSet CreateSet(int index)
        {
            var set = new CourseSet { Root = new GameObject("SlalomCourse" + index) };
            set.Root.transform.SetParent(transform, false);
            Material template = _terrain != null ? _terrain.PlainMaterial : null;

            for (int p = 0; p < PolesPerSet; p++)
            {
                bool red = SlalomCourseGateIsRed(p / 2);
                var pole = new GameObject("Pole" + p);
                pole.transform.SetParent(set.Root.transform, false);
                Transform art = ArtMeshFactory.AttachModel(red ? "SlalomPole/red" : "SlalomPole/blue", red ? RedPole : BluePole, pole.transform, template);
                Renderer renderer = art != null ? art.GetComponentInChildren<Renderer>() : null;
                if (renderer != null) renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                set.Poles[p] = pole.transform;
                set.PoleRenderers[p] = renderer;
                set.Springs[p] = new FlagSpring();
                ArtColor color = red ? SlalomArt.Red : SlalomArt.Blue;
                set.Colors[p] = new Color(color.R, color.G, color.B);
            }

            set.Start = CreateArch("StartArch", StartArch, "SlalomArch/SLALOM", set.Root.transform, template);
            set.Finish = CreateArch("FinishArch", FinishArch, "SlalomArch/FINISH", set.Root.transform, template);
            set.Root.SetActive(false);
            return set;
        }

        // Gate colours alternate from red at gate 0 (SlalomCourse.GateIsRed)
        private static bool SlalomCourseGateIsRed(int gate) => (gate & 1) == 0;

        private Transform CreateArch(string name, Func<ArtModel> build, string key, Transform parent, Material template)
        {
            var arch = new GameObject(name);
            arch.transform.SetParent(parent, false);
            ArtMeshFactory.AttachModel(key, build, arch.transform, template);

            // Solid posts: a rider wide of the course can hit them
            for (int side = -1; side <= 1; side += 2)
            {
                var post = new GameObject("Post");
                post.transform.SetParent(arch.transform, false);
                post.transform.localPosition = new Vector3(side * SlalomArt.PostSpread, 0f, 0f);
                if (_obstacleLayer >= 0) post.layer = _obstacleLayer;
                post.tag = "Rock";
                CapsuleCollider capsule = post.AddComponent<CapsuleCollider>();
                float height = SlalomArt.BannerY + SlalomArt.BannerHeight * 0.5f + 0.2f;
                capsule.direction = 1;
                capsule.radius = PostRadius;
                capsule.height = height;
                capsule.center = new Vector3(0f, height * 0.5f, 0f);
            }
            return arch.transform;
        }

        private void Assign(CourseSet set, SlalomCourse course)
        {
            set.Course = course;
            set.Seated = false;
            ResetGates(set);
            set.Root.SetActive(false);
        }

        private void Release(CourseSet set)
        {
            if (set == _judged)
            {
                _judge.Reset();
                _judged = null;
            }
            set.Course = null;
            set.Seated = false;
            if (set.Root != null) set.Root.SetActive(false);
        }

        private void ResetGates(CourseSet set)
        {
            for (int g = 0; g < SlalomCourse.Gates; g++)
            {
                set.GateState[g] = 0;
                set.FlashUntil[g] = 0f;
            }
            for (int p = 0; p < PolesPerSet; p++)
            {
                set.Springs[p].Reset();
                if (set.Poles[p] != null) set.Poles[p].localRotation = Quaternion.identity;
                if (set.PoleRenderers[p] != null) set.PoleRenderers[p].SetPropertyBlock(null);
            }
            set.Moving = false;
        }

        // Stand each shown course on the snow, once all of it is loaded
        private void Seat()
        {
            for (int i = 0; i < _sets.Length; i++)
            {
                CourseSet set = _sets[i];
                if (set == null || set.Course == null || set.Seated) continue;
                SlalomCourse course = set.Course;

                // (from the origin as it is now: the root has gone with every move of the world since)
                set.Root.transform.position = Vector3.zero;
                bool ready = true;
                for (int p = 0; p < PolesPerSet && ready; p++)
                {
                    int gate = p / 2;
                    double x = course.GateX(gate) + ((p & 1) == 0 ? -1 : 1) * SlalomLayout.GateHalfWidth;
                    double z = course.GateZ(gate);
                    if (_ground(x, z, out double y)) set.Feet[p] = new Vector3((float)x, CourseOrigin.WorldY(y), CourseOrigin.WorldZ(z));
                    else ready = false;
                }
                if (!ready || !SeatArch(set.Start, course, course.StartZ) || !SeatArch(set.Finish, course, course.FinishZ)) continue;

                for (int p = 0; p < PolesPerSet; p++) set.Poles[p].position = set.Feet[p];
                set.Seated = true;
                set.Root.SetActive(true);
            }
        }

        private bool SeatArch(Transform arch, SlalomCourse course, double z)
        {
            double x = course.CentreX(z);
            if (!_ground(x, z, out double y)) return false;

            // The lower post's snow: the other post sinks a little rather than float
            if (_ground(x - SlalomArt.PostSpread, z, out double left)) y = Math.Min(y, left);
            if (_ground(x + SlalomArt.PostSpread, z, out double right)) y = Math.Min(y, right);
            arch.SetPositionAndRotation(new Vector3((float)x, CourseOrigin.WorldY(y), CourseOrigin.WorldZ(z)), Quaternion.identity);
            return true;
        }

        #endregion

        #region Judging

        private void Judge(Vector3 rider)
        {
            bool playing = _gameManager != null && _gameManager.CurrentState == GameState.Playing;
            if (!playing || !_haveLastRider) return;

            if (_judge.State != SlalomState.Running) Arm(rider);
            if (_judged == null || _judge.Course == null) return;

            _events.Clear();
            _judge.Step(_lastRider.x, CourseOrigin.CourseZ(_lastRider.z), rider.x, CourseOrigin.CourseZ(rider.z), Time.deltaTime, _events);
            for (int i = 0; i < _events.Count; i++) Report(_events[i]);
        }

        // Ready the judge for the course whose start line the rider is coming up to
        private void Arm(Vector3 rider)
        {
            for (int i = 0; i < _sets.Length; i++)
            {
                CourseSet set = _sets[i];
                if (set == null || set.Course == null || !set.Seated) continue;
                SlalomCourse course = set.Course;
                double above = course.StartZ - CourseOrigin.CourseZ(rider.z);
                if (above <= 0 || above > ArmAbove || Math.Abs(rider.x - course.CentreX(course.StartZ)) > ArmSide) continue;

                // Armed for it already: wait at the line
                if (_judged == set && _judge.State == SlalomState.Idle && ReferenceEquals(_judge.Course, course)) return;

                ResetGates(set);
                _judge.Begin(course);
                _judged = set;
                return;
            }
        }

        private void Report(SlalomEvent e)
        {
            CourseSet set = _judged;
            SlalomCourse course = set.Course;
            int index = (course.Track << 5) ^ course.Segment;
            float seconds = (float)_judge.Seconds;
            bool clean = _judge.Missed == 0;

            switch (e.Kind)
            {
                case SlalomEventKind.Started:
                    SlalomEvents.Raise(new SlalomNews(SlalomMoment.Entered, index, 0, SlalomCourse.Gates, 0, 0, 0f, true));
                    break;

                case SlalomEventKind.GatePassed:
                {
                    int gate = e.Gate;
                    set.GateState[gate] = 1;
                    set.FlashUntil[gate] = Time.time + FlashSeconds;
                    Tint(set, gate);
                    Vector3 top = 0.5f * (set.Feet[2 * gate] + set.Feet[2 * gate + 1]) + new Vector3(0f, SlalomArt.PoleHeight, 0f);
                    if (_gameManager != null) _gameManager.ScoreTarget(ScoreTargetKind.SlalomGate, e.Points, top, "GATE");
                    SlalomEvents.Raise(new SlalomNews(SlalomMoment.GatePassed, index, gate + 1, SlalomCourse.Gates, _judge.Streak, e.Points, seconds, clean));
                    break;
                }

                case SlalomEventKind.GateMissed:
                    set.GateState[e.Gate] = 2;
                    Tint(set, e.Gate);
                    SlalomEvents.Raise(new SlalomNews(SlalomMoment.GateMissed, index, e.Gate + 1, SlalomCourse.Gates, 0, 0, seconds, false));
                    break;

                case SlalomEventKind.Finished:
                {
                    SlalomResult result = _judge.Result;
                    int bonus = result.CleanBonus + result.TimeBonus;
                    if (_gameManager != null && bonus > 0) _gameManager.AddBonusScore(bonus, ScoreSource.SlalomBonus);
                    SlalomEvents.Raise(new SlalomNews(SlalomMoment.Finished, index, SlalomCourse.Gates, SlalomCourse.Gates, _judge.Streak,
                        result.Total, (float)result.Seconds, result.Clean));
                    break;
                }

                case SlalomEventKind.Abandoned:
                    SlalomEvents.Raise(new SlalomNews(SlalomMoment.Abandoned, index, _judge.NextGate, SlalomCourse.Gates, _judge.Streak, 0, seconds, clean));
                    break;
            }
        }

        // A gate's poles in its state's colour: flashing bright, grey when missed, else their own
        private void Tint(CourseSet set, int gate)
        {
            for (int side = 0; side < 2; side++)
            {
                int p = 2 * gate + side;
                Renderer renderer = set.PoleRenderers[p];
                if (renderer == null) continue;

                bool flash = set.GateState[gate] == 1 && Time.time < set.FlashUntil[gate];
                bool grey = set.GateState[gate] == 2;
                if (!flash && !grey)
                {
                    renderer.SetPropertyBlock(null);
                    continue;
                }

                Color color = grey ? MissedGrey : Color.Lerp(set.Colors[p], Color.white, FlashWhite);
                _block.Clear();
                _block.SetColor(BaseColorId, color);
                _block.SetColor(ColorId, color);
                renderer.SetPropertyBlock(_block);
            }
        }

        #endregion

        #region Poles

        // The flashes running out, and the poles the rider brushes swinging back upright
        private void Animate(Vector3 rider)
        {
            float now = Time.time;
            float dt = Time.deltaTime;
            for (int i = 0; i < _sets.Length; i++)
            {
                CourseSet set = _sets[i];
                if (set == null || set.Course == null || !set.Seated) continue;

                for (int g = 0; g < SlalomCourse.Gates; g++)
                {
                    if (set.FlashUntil[g] > 0f && now >= set.FlashUntil[g])
                    {
                        set.FlashUntil[g] = 0f;
                        Tint(set, g);
                    }
                }

                double riderZ = CourseOrigin.CourseZ(rider.z);
                bool near = riderZ > set.Course.StartZ - BrushNear && riderZ < set.Course.FinishZ + BrushNear;
                if (!near && !set.Moving) continue;

                bool moving = false;
                for (int p = 0; p < PolesPerSet; p++)
                {
                    FlagSpring spring = set.Springs[p];
                    Vector3 foot = set.Feet[p];
                    if (near && spring.IsAtRest)
                    {
                        float dx = foot.x - rider.x, dz = foot.z - rider.z;
                        float across = dx * dx + dz * dz;
                        bool under = rider.y > foot.y - 1f && rider.y < foot.y + SlalomArt.PoleHeight;
                        if (under && across < BrushReach * BrushReach)
                        {
                            // Lean away from the rider (along their travel when right on it)
                            Vector3 away = across > 1e-6f ? new Vector3(dx, 0f, dz) : new Vector3(0f, 0f, 1f);
                            set.LeanAxis[p] = Vector3.Cross(Vector3.up, away.normalized);
                            spring.Hit();
                        }
                    }

                    if (spring.IsAtRest && spring.Lean == 0) continue;
                    spring.Step(dt);
                    if (spring.IsAtRest) spring.Reset();
                    else moving = true;
                    set.Poles[p].localRotation = Quaternion.AngleAxis((float)(spring.Lean * Mathf.Rad2Deg), set.LeanAxis[p]);
                }
                set.Moving = moving;
            }
        }

        #endregion
    }
}
