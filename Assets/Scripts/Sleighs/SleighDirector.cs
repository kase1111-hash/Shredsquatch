using System;
using UnityEngine;
using Shredsquatch.Art;
using Shredsquatch.Core;
using Shredsquatch.Lake;
using Shredsquatch.Npc;
using Shredsquatch.Player;
using Shredsquatch.Terrain;
using Shredsquatch.Toys;
using Shredsquatch.Tracks;
using Shredsquatch.Tricks;
using Shredsquatch.UI;

namespace Shredsquatch.Sleighs
{
    /// <summary>
    /// The sleighs on the slope, one at a time: people out for a ride down a groomed run, a dogsled down another between its markers, and
    /// Santa behind his reindeer on the light show's drive (SleighLayout). It waits at the top until the rider is near, goes down at a trot or a gallop
    /// (SleighDrive), leaves its runners' marks and rings its bells. It is no wall: running into it is judged as it is with
    /// the lake's skaters (SleighRules), overtaking it close by or jumping over it pays once a ride. Built the first time
    /// one is out.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed partial class SleighDirector : MonoBehaviour, ISleighSight
    {
        public static SleighDirector Instance { get; private set; }

        /// <summary>A ride comes out this far ahead (m); no nearer, where one would see it appear.</summary>
        public const float ComesFrom = 150f, ComesTo = 430f;

        /// <summary>It is gone this far behind the rider, or this far ahead, or to the side (m).</summary>
        public const float GoneBehind = 110f, GoneAhead = 520f, Aside = 150f, GoneAside = 240f;

        // How often the slope ahead is looked over for a ride (s)
        private const float SettleSeconds = 0.5f;

        // Those who wave: from this near (m)
        private const float WaveRange = 38f, CheerRange = 45f;

        // How long a touch is one touch (s)
        private const float AgainSeconds = 0.8f;

        private const int HighQuality = 2;
        private const string LitShader = "Universal Render Pipeline/Lit";

        private readonly SleighDrive _drive = new SleighDrive();
        private readonly SleighFinder _finder = new SleighFinder();
        private readonly SleighBodies _bodies = new SleighBodies();
        private readonly PersonBodyCache _people = new PersonBodyCache();
        private readonly DogTeamBodies _dogBodies = new DogTeamBodies();
        private readonly SleighOutfit[] _outfits = new SleighOutfit[(int)SleighKind.Dogs + 1];
        private readonly Collider[] _overlaps = new Collider[24];

        private GameManager _manager;
        private GameObject _player;
        private Transform _rider;
        private TrickController _tricks;
        private CrashHandler _crash;
        private SnowboardPhysics _physics;
        private TerrainGenerator _terrain;
        private Material _template;
        private bool _templateSearched;

        private SleighOutfit _out;
        private DogTeamMarkers _markers;

        // The ride that is being got ready, a piece a frame, and who is sat down next
        private SleighRide _coming;
        private bool _light;
        private int _seated;

        private SleighPassage _passage;
        private Vector3 _riderPosition, _riderVelocity;
        private bool _hasRider, _quiet, _failed;
        private float _nextSettle, _graceUntil, _again;
        private long _goneKey, _paidPass, _paidOver;

        // The rider in the space of the sleigh, and of each pair, a frame ago
        private readonly Vector3[] _last = new Vector3[1 + DogTeamRig.MostRows];
        private bool _hasLast;
        private uint _rng = 0x3C6EF35Fu;

        // With domain reload off in the editor, statics outlive the objects they point at
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Instance = null;
        }

        /// <summary>The sleigh that is out; null when there is none.</summary>
        public SleighOutfit Outfit => _out;

        /// <summary>Its ride: where on the course it is, how fast it goes, and what it is doing.</summary>
        public SleighDrive Drive => _drive;

        internal Vector3 RiderPosition => _riderPosition;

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
            if (_tricks != null) _tricks.OnTrickCompleted -= HandleTrickCompleted;
            _tricks = null;
            _people.Clear();
            _bodies.Clear();
            _dogBodies.Clear();
            if (Instance == this) Instance = null;
        }

        // The world moved: the ride's place is on the course, only what is drawn goes with it
        private void HandleShifted(Vector3 delta)
        {
            _riderPosition += delta;
            if (_out != null) _out.Shift(delta);
        }

        public void SetPlayer(GameObject player)
        {
            if (_tricks != null) _tricks.OnTrickCompleted -= HandleTrickCompleted;
            _player = player;
            _rider = player != null ? player.transform : null;
            _crash = player != null ? player.GetComponent<CrashHandler>() : null;
            _physics = player != null ? player.GetComponent<SnowboardPhysics>() : null;
            _tricks = player != null ? player.GetComponent<TrickController>() : null;
            if (_tricks != null) _tricks.OnTrickCompleted += HandleTrickCompleted;
            _template = null;
            _templateSearched = false;
            _hasRider = false;
        }

        public void SetTerrain(TerrainGenerator terrain)
        {
            _terrain = terrain;
            _finder.Clear();
            _nextSettle = 0f;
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

        // A run begins or is over and done with: nobody out
        private void HandleRun()
        {
            PutAway();
            if (_markers != null) _markers.Clear();
            _goneKey = _paidPass = _paidOver = 0;
            _hasRider = false;
            _nextSettle = _graceUntil = 0f;
            _ownGate.Reset();
            ResetLines();
        }

        private void HandleTrickCompleted(string trick, int points)
        {
            if (_failed || _quiet || _out == null || !_out.IsShown || _manager == null || _manager.CurrentState != GameState.Playing) return;
            if ((_riderPosition - _out.transform.position).sqrMagnitude > CheerRange * CheerRange) return;
            if (Next01() < (trick == "Air" ? 0.35f : 0.8f)) Everybody(PersonMoment.Cheer, NpcGesture.Cheer, 1.5f, Time.time);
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
            Debug.LogWarning("[SleighDirector] Sleighs switched off after an error: " + e.Message);
            LiftRunners();
            for (int i = 0; i < _outfits.Length; i++) if (_outfits[i] != null) _outfits[i].gameObject.SetActive(false);
            _out = null;
            if (_markers != null) _markers.Clear();
        }

        private void Tick()
        {
            EnsureSubscribed();
            if (_manager == null || _rider == null || _terrain == null) return;

            GameState state = _manager.CurrentState;
            bool playing = state == GameState.Playing;
            if (!playing && state != GameState.GameOver) return;
            _quiet = !playing;

            float real = Time.deltaTime, dt = Mathf.Min(real, 0.1f), now = Time.time;
            if (dt <= 0f) return;
            bool rode = FollowRider(real);
            double z = CourseOrigin.CourseZ(_riderPosition.z);

            if (now >= _nextSettle)
            {
                _nextSettle = now + SettleSeconds;
                Settle(_riderPosition.x, z);
            }
            if (_coming.Key != 0) GetReady();
            // They stand on when the ride is over, until the rider is past them
            if (_markers != null) _markers.Step(_terrain, z, now);
            if (_out == null) return;

            if (_crash != null && _crash.IsDown) _graceUntil = now + SkaterRules.GraceSeconds;
            _drive.Step(dt, z, this);
            if (!_out.Stand(_terrain, _drive, dt, now))
            {
                LiftRunners();
                _hasLast = false;
                return;
            }

            LeaveMarks();
            Ring(now);
            if (playing && rode) Meet(real, now);
            else _hasLast = false;
            if (playing) Greet(now);
            Speak(now);
        }

        // False on the frame the rider was put somewhere: that is no ride
        private bool FollowRider(float dt)
        {
            Vector3 position = _rider.position, moved = position - _riderPosition;
            bool rode = _hasRider && moved.sqrMagnitude <= SkaterRules.TeleportStep * SkaterRules.TeleportStep;
            if (rode) _riderVelocity = Vector3.Lerp(_riderVelocity, moved / dt, 1f - Mathf.Exp(-14f * dt));
            else
            {
                _riderVelocity = Vector3.zero;
                _nextSettle = 0f;
                _passage.Reset();
            }
            _hasRider = true;
            _riderPosition = position;
            return rode;
        }

        #endregion

        #region Which ride is out

        private void Settle(double x, double z)
        {
            if (_out != null)
            {
                bool gone = z - _drive.FrontZ > GoneBehind || _drive.Z - z > GoneAhead || Math.Abs(_drive.X - x) > GoneAside;
                if (!gone) return;
                // It is not back at its start the next moment, should that still lie ahead
                _goneKey = _drive.Ride.Key;
                PutAway();
            }
            if (_coming.Key != 0) return;

            // Not with the results up; an avalanche is no day for a ride, and a dogsled race has its own on the slope
            GameMode mode = _manager.CurrentMode;
            if (_quiet || mode == GameMode.Avalanche || mode == GameMode.DogSled) return;
            _finder.Begin();
            bool found = SleighLayout.TryNext(_terrain.Seed, _terrain.Features, x, z, ComesFrom, ComesTo, Aside, out SleighRide ride, _finder);
            // More of the slope ahead to look over: the next frame
            if (_finder.Pending) _nextSettle = 0f;
            if (!found || ride.Key == _goneKey) return;
            PrepareSounds();
            _coming = ride;
            _light = TerrainGenerator.LightTreeLine || mode == GameMode.Storm;
            _seated = -1;
        }

        // One thing a frame: the meshes, the outfit, then everybody's body; and then it is there, hundreds of metres ahead
        private void GetReady()
        {
            SleighRide ride = _coming;
            bool shadows = QualitySettings.GetQualityLevel() >= HighQuality;
            int index = (int)ride.Kind;
            if (_outfits[index] == null)
            {
                if (ride.Dogs)
                {
                    _outfits[index] = BuildDogs(ride, shadows);
                    return;
                }
                SleighBodies.Set set = _bodies.Get(ride.Santa, _light);
                if (set == null) return;
                var body = new GameObject(ride.Santa ? "Santa's sleigh" : "Sleigh ride");
                body.transform.SetParent(transform, false);
                var made = body.AddComponent<ReindeerOutfit>();
                made.Build(this, set, LightShowBodies.MaterialOf(_terrain.PlainMaterial), shadows);
                body.SetActive(false);
                _outfits[index] = made;
                return;
            }

            SleighOutfit outfit = _outfits[index];
            if (ride.Dogs)
            {
                // The musher, and that is everybody
                if (++_seated == 0)
                {
                    ((DogSledOutfit)outfit).Sled.StepOn(MusherLooks.Pick(TerrainFeatures.U01(ride.Look, 0, 0, SleighLayout.SaltLook)), Template());
                    return;
                }
                Mark(ride);
            }
            else if (++_seated < SleighRig.Riders(ride.Santa, _light, ride.Look))
            {
                int look = LookOf(ride, _seated, out SleighCast cast), seat = SleighRig.SeatOf(_seated, ride.Santa);
                if (_people.TryGet(look, Template(), out Mesh mesh, out Material material))
                {
                    outfit.RiderAt(_seated).Sit(PersonLooks.Get(look), cast, SleighRig.Seat(seat, ride.Santa), mesh, material, shadows, seat % 2 == 0 ? -1f : 1f);
                }
                return;
            }

            _coming = default;
            _out = outfit;
            _drive.Begin(ride, _out.Pairs, ride.StartZ);
            _out.Begin();
            _passage.Reset();
            _hasLast = false;
            _again = 0f;
        }

        // The meshes one a frame, then the outfit: null until it is there. One team for as long as the game runs, only the musher changes
        private DogSledOutfit BuildDogs(in SleighRide ride, bool shadows)
        {
            var look = new DogTeamLook { Dogs = DogTeamRig.Dogs(_light), Roll = ride.Look, Colour = Covers[ride.Look % Covers.Length], Light = _light };
            if (!_dogBodies.Warm(look)) return null;
            var body = new GameObject("Dogsled ride");
            body.transform.SetParent(transform, false);
            var made = body.AddComponent<DogSledOutfit>();
            made.Build(this, _dogBodies, look, LightShowBodies.MaterialOf(_terrain.PlainMaterial), shadows);
            body.SetActive(false);
            return made;
        }

        // What the load's cover, the harness and the boots are made of
        private static readonly ShowPaint[] Covers = { ShowPaint.Red, ShowPaint.Blue, ShowPaint.Purple, ShowPaint.Green };

        // Its way from a little above where it waits to where it pulls up
        private void Mark(in SleighRide ride)
        {
            if (_markers == null) _markers = DogTeamMarkers.Create(transform, LightShowBodies.MaterialOf(_terrain.PlainMaterial), _light);
            int seed = _terrain.Seed;
            TerrainFeatureSettings features = _terrain.Features;
            _markers.Follow(ride.Way.X, ride.StartZ - 0.5 * DogTeamMarks.Spacing, ride.EndZ, free: (x, z) => !TerrainFeatures.IsReserved(seed, features, x, z));
        }

        // Santa and an elf; or a grown-up at the reins, a child behind, and grown-ups beside them
        private static int LookOf(in SleighRide ride, int rider, out SleighCast cast)
        {
            double roll = TerrainFeatures.U01(ride.Look, rider, 0, SleighLayout.SaltLook);
            if (ride.Santa)
            {
                cast = rider == 0 ? SleighCast.Santa : SleighCast.Elf;
                return rider == 0 ? PersonLooks.Santa : PersonLooks.PickElf(roll);
            }
            cast = rider == 0 ? SleighCast.Driver : SleighCast.Guest;
            return PersonLooks.Pick(rider == 1 ? PersonCast.Kid : PersonCast.Town, roll);
        }

        private void PutAway()
        {
            LiftRunners();
            if (_coming.Key != 0 && _outfits[(int)_coming.Kind] != null) _outfits[(int)_coming.Kind].Leave();
            _coming = default;
            if (_out != null) _out.Leave();
            _out = null;
            _hasLast = false;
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

        #region What stands in the way

        /// <summary>Something solid there, or ground a sleigh keeps off. The rider is not in the way: they have a brake.</summary>
        bool ISleighSight.Blocked(double x, double z, float half)
        {
            var at = new Vector3((float)x, 0f, CourseOrigin.WorldZ(z));
            if (!_terrain.TryGetSurfaceHeight(at.x, at.z, out at.y)) return false;
            if (!_drive.Ride.Santa && TerrainFeatures.IsReserved(_terrain.Seed, _terrain.Features, x, z)) return true;

            int count = Physics.OverlapSphereNonAlloc(at + Vector3.up * (half + 0.3f), half, _overlaps, NpcRider.ObstacleMask, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                Collider collider = _overlaps[i];
                if (collider == null || NpcDirector.IsSnow(collider) || (_rider != null && collider.transform.IsChildOf(_rider))) continue;
                return true;
            }
            return false;
        }

        /// <summary>
        /// Heading change that takes another rider at world (x, z) round the sleigh (NpcSteering.GiveWay): seen from
        /// further off than a rider is, as it is longer and slower. 0 while none is out.
        /// </summary>
        public static float GiveWay(float x, float z, float preferSide)
        {
            SleighDirector me = Instance;
            if (me == null || me._out == null || !me._out.IsShown) return 0f;
            Vector3 at = me._out.transform.position;
            float dx = at.x - x, dz = at.z - z;
            if (dz > 45f || dz < -20f || Mathf.Abs(dx) > 12f) return 0f;

            float most = NpcSteering.GiveWay(dx, dz - me._out.Shape.Back, 3.4f, 28f, preferSide);
            for (int p = 0; p < me._out.Pairs; p++)
            {
                SleighFrame pair = me._out.PairFrame(p);
                float bias = NpcSteering.GiveWay(dx + pair.At.X, dz + pair.At.Z, 3.6f, 14f, preferSide);
                if (Mathf.Abs(bias) > Mathf.Abs(most)) most = bias;
            }
            return most;
        }

        #endregion

        #region Meeting the rider

        private void Meet(float dt, float now)
        {
            Vector3 own = _riderPosition - _out.transform.position;
            int boxes = 1 + _out.Pairs;
            SleighShape shape = _out.Shape;
            bool had = _hasLast, over = false;
            SleighTouch hit = default;
            int struck = -1;
            Vector3 from = default;
            for (int i = 0; i < boxes; i++)
            {
                SleighFrame frame = i == 0 ? _out.Frame : _out.PairFrame(i - 1);
                Vector3 last = _last[i], at = Local(frame, own);
                _last[i] = at;
                if (!had) continue;
                SleighTouch touch = i == 0
                    ? SleighRules.Meet(last.x, last.y, last.z, at.x, at.y, at.z, shape.HalfWidth, shape.HalfLength, shape.Height, dt)
                    : SleighRules.Meet(last.x, last.y, last.z, at.x, at.y, at.z, shape.PairHalfWidth, shape.PairHalfLength, shape.PairHeight, dt);
                if (touch.Meeting == SleighMeeting.Over) over = true;
                if (touch.Meeting != SleighMeeting.Hit || (struck >= 0 && touch.Closing <= hit.Closing)) continue;
                hit = touch;
                struck = i;
                from = last;
            }
            _hasLast = true;
            if (!had) return;

            if (_crash != null && _crash.IsDown) _passage.Spoil();
            if (struck >= 0)
            {
                _passage.Spoil();
                Vector3 point = Middle(struck, from.z);
                if (now >= _again)
                {
                    _again = now + AgainSeconds;
                    Touch(struck, hit, point, now);
                }
                // As long as they touch, the board's nose is pushed out to the side
                if (_physics != null && _crash != null && !_crash.IsDown) _physics.SwingPast(new Vector3(_riderPosition.x - point.x, 0f, _riderPosition.z - point.z));
            }
            else if (over && _crash != null && !_crash.IsDown) JumpedOver(now);

            // Overtaken at a sleigh's length, in the straight line the whole outfit makes
            Vector3 beside = _last[0];
            if (!_passage.Step(beside.x, beside.z, shape.Front(_out.Pairs), shape.HalfWidth, shape.HalfLength) || !Once(ref _paidPass)) return;
            Pay(SleighText.Passed(_drive.Ride.Kind), SleighRules.PassPoints);
        }

        private static Vector3 Local(in SleighFrame frame, Vector3 own)
        {
            Vector3 to = own - SleighOutfit.ToUnity(frame.At);
            return new Vector3(Vector3.Dot(to, SleighOutfit.ToUnity(frame.Right)), Vector3.Dot(to, SleighOutfit.ToUnity(frame.Up)), Vector3.Dot(to, SleighOutfit.ToUnity(frame.Forward)));
        }

        // On its middle line, level with the rider: they are swung to the side they came from
        private Vector3 Middle(int box, float z)
        {
            SleighFrame frame = box == 0 ? _out.Frame : _out.PairFrame(box - 1);
            float length = box == 0 ? _out.Shape.HalfLength : _out.Shape.PairHalfLength;
            return _out.transform.position + SleighOutfit.ToUnity(frame.Point(new Vec3(0f, 0.9f, Mathf.Clamp(z, -length, length))));
        }

        private void Touch(int box, in SleighTouch hit, Vector3 point, float now)
        {
            if (_crash == null) return;
            SleighFrame frame = box == 0 ? _out.Frame : _out.PairFrame(box - 1);
            Vector3 normal = SleighOutfit.ToUnity(frame.Turn(new Vec3(hit.NormalX, 0f, hit.NormalZ)));
            float kmh = hit.Closing * 3.6f;
            bool towing = _manager.CurrentRun != null && _manager.CurrentRun.Towing;
            SkateHit judged = SkaterRules.Judge(kmh, SkaterRules.WipeoutKmh(_manager.CurrentDifficulty, towing), now < _graceUntil, false);
            Puff(point + normal * 0.5f);
            ThudSound(point, judged == SkateHit.Wipeout ? 1f : 0.45f);
            if (box > 0) _out.Startle(now);
            Snort(now);

            if (judged == SkateHit.Wipeout && _crash.Vulnerable)
            {
                Vector3 way = new Vector3(_riderVelocity.x, 0f, _riderVelocity.z);
                if (_crash.Knockdown(point, kmh, way.normalized + normal * 0.9f))
                {
                    Everybody(PersonMoment.Aside, NpcGesture.Flinch, 0.8f, now);
                    return;
                }
            }

            bool grazed = _crash.Bump(point, SkaterRules.BumpCostKmh, SkaterRules.BumpKeepsKmh);
            if (!grazed) return;
            Everybody(PersonMoment.Aside, NpcGesture.Flinch, 0.5f, now);
            if (HUDController.Instance != null) HUDController.Instance.ShowCallout(SleighText.Bumped(_drive.Ride.Kind), 0);
        }

        private void JumpedOver(float now)
        {
            _passage.Spoil();
            if (!Once(ref _paidOver)) return;
            Pay(SleighText.Over(_drive.Ride.Kind), SleighRules.OverPoints);
            Everybody(PersonMoment.Cheer, NpcGesture.Cheer, 2f, now);
        }

        // Once a ride: true the first time on this one
        private bool Once(ref long done)
        {
            if (done == _drive.Ride.Key) return false;
            done = _drive.Ride.Key;
            return true;
        }

        private void Pay(string words, int points)
        {
            _manager.AddBonusScore(points, ScoreSource.SleighPass);
            if (HUDController.Instance != null) HUDController.Instance.ShowBonus(words, points);
        }

        #endregion

        private float Next01()
        {
            _rng ^= _rng << 13;
            _rng ^= _rng >> 17;
            _rng ^= _rng << 5;
            return (_rng >> 8) * (1f / 16777216f);
        }
    }
}
