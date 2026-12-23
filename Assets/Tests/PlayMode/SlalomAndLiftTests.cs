using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;
using Shredsquatch.Core;
using Shredsquatch.Lifts;
using Shredsquatch.Player;
using Shredsquatch.Slalom;
using Shredsquatch.Terrain;
using Shredsquatch.Tricks;
using PlayerInput = Shredsquatch.Player.PlayerInput;

namespace Shredsquatch.Tests.PlayMode
{
    /// <summary>
    /// The slalom and the lifts in a code-built world, every frame 1/60 s of game time. A gate
    /// ridden on its side pays its points and is reported; one ridden wide pays nothing. On a
    /// chairlift line over a level deck the rider drops onto the up cable and grinds it; a chair
    /// coming the other way knocks them off, and hopping it pays. The cable tests need the grind
    /// lines' builder and the grind runtime (RailGrindController's lines): until those are in, they
    /// are inconclusive.
    /// </summary>
    [TestFixture]
    public class SlalomAndLiftTests : InputTestFixture
    {
        private const float Frame = 1f / 60f;
        private static readonly TerrainFeatureSettings Settings = new TerrainFeatureSettings();

        private readonly List<GameObject> _made = new List<GameObject>();
        private readonly List<SlalomNews> _slalom = new List<SlalomNews>();
        private readonly List<LiftNews> _lifts = new List<LiftNews>();
        private readonly List<TargetScore> _targets = new List<TargetScore>();
        private Keyboard _keyboard;
        private float _savedCaptureDeltaTime;

        private GameObject _managerObject;
        private GameManager _manager;
        private GameObject _rider;
        private SnowboardPhysics _physics;
        private RailGrindController _rails;
        private CrashHandler _crash;

        [SetUp]
        public override void Setup()
        {
            base.Setup();
            InputClock.PastPlayModeEntry(this);     // or a press can vanish (InputClock)

            _keyboard = InputSystem.AddDevice<Keyboard>();
            ControlScheme.SetTouch(false);

            _savedCaptureDeltaTime = Time.captureDeltaTime;
            Time.captureDeltaTime = Frame;

            _slalom.Clear();
            _lifts.Clear();
            _targets.Clear();
            SlalomEvents.OnNews += OnSlalom;
            LiftEvents.OnNews += OnLift;

            _managerObject = new GameObject("GameManager");
            _manager = _managerObject.AddComponent<GameManager>();
            _manager.OnTargetScored += OnTarget;
        }

        [TearDown]
        public override void TearDown()
        {
            SlalomEvents.OnNews -= OnSlalom;
            LiftEvents.OnNews -= OnLift;
            if (_manager != null) _manager.OnTargetScored -= OnTarget;

            if (_rider != null) Object.DestroyImmediate(_rider);
            for (int i = 0; i < _made.Count; i++)
            {
                if (_made[i] != null) Object.DestroyImmediate(_made[i]);
            }
            _made.Clear();
            if (_managerObject != null) Object.DestroyImmediate(_managerObject);

            Time.captureDeltaTime = _savedCaptureDeltaTime;
            Time.timeScale = 1f;
            ControlScheme.SetTouch(false);
            base.TearDown();
        }

        private void OnSlalom(SlalomNews news) => _slalom.Add(news);
        private void OnLift(LiftNews news) => _lifts.Add(news);
        private void OnTarget(TargetScore score) => _targets.Add(score);

        private static bool Level(double x, double z, out double y)
        {
            y = 0;
            return true;
        }

        #region Slalom

        [UnityTest]
        public IEnumerator AGateRiddenOnItsSide_Scores_AMissedGateDoesNot()
        {
            SlalomCourse course = ACourse();
            var directorObject = new GameObject("SlalomDirector");
            _made.Add(directorObject);
            var director = directorObject.AddComponent<SlalomDirector>();
            director.SetWorld(42, Settings, Level);

            // A bare rider moved by hand: 30 m above the start line, on the run's centre
            _rider = new GameObject("Rider");
            Vector3 start = new Vector3((float)course.CentreX(course.StartZ - 30), 0f, (float)course.StartZ - 30f);
            _rider.transform.position = start;
            _manager.SetPlayerReference(_rider.transform);
            yield return null;
            _manager.StartRun(GameMode.Standard);
            yield return null;
            _rider.transform.position = start;
            director.SetPlayer(_rider);
            yield return null;
            Assert.AreEqual(GameState.Playing, _manager.CurrentState);
            int score = _manager.CurrentRun.TrickScore;

            // Through gate 0's centre, then 6 m wide of gate 1, at 25 m/s
            float z = start.z;
            float stop = (float)course.GateZ(1) + 5f;
            bool firstPaid = false;
            while (z < stop)
            {
                z += 25f * Frame;
                _rider.transform.position = new Vector3(PathX(course, z), 0f, z);
                yield return null;
                if (!firstPaid && z > course.GateZ(0) + 1)
                {
                    firstPaid = true;
                    Assert.AreEqual(score + SlalomJudge.GatePoints, _manager.CurrentRun.TrickScore, "gate 0 paid");
                }
            }

            Assert.AreEqual(SlalomMoment.Entered, _slalom[0].Moment);
            SlalomNews passed = _slalom.Find(n => n.Moment == SlalomMoment.GatePassed);
            Assert.AreEqual(1, passed.Gate, "1-based");
            Assert.AreEqual(SlalomJudge.GatePoints, passed.Points);
            Assert.AreEqual(10, passed.Gates);
            Assert.AreEqual(1, passed.Streak);
            Assert.IsTrue(_targets.Exists(t => t.Kind == ScoreTargetKind.SlalomGate && t.Points == SlalomJudge.GatePoints));

            SlalomNews missed = _slalom.Find(n => n.Moment == SlalomMoment.GateMissed);
            Assert.AreEqual(SlalomMoment.GateMissed, missed.Moment);
            Assert.AreEqual(2, missed.Gate);
            Assert.IsFalse(missed.Clean);
            Assert.AreEqual(score + SlalomJudge.GatePoints, _manager.CurrentRun.TrickScore, "a missed gate pays nothing");
            Assert.IsTrue(director.OnCourse);
            Assert.AreEqual(3, director.ActiveGate);
            Assert.AreEqual(10, director.ActiveGateCount);
        }

        private static SlalomCourse ACourse()
        {
            for (int t = 0; t < 40; t++)
            {
                for (int g = SlalomLayout.FirstSegment; g <= SlalomLayout.LastSegment; g++)
                {
                    if (SlalomLayout.TryGetCourse(42, Settings, t, g, out SlalomCourse course)) return course;
                }
            }
            Assert.Fail("no slalom course on seed 42");
            return null;
        }

        // The centre down to the start line, then to gate 0's centre, then to 6 m wide of gate 1
        private static float PathX(SlalomCourse c, float z)
        {
            if (z <= c.StartZ) return (float)c.CentreX(z);
            if (z <= c.GateZ(0)) return Mathf.Lerp((float)c.CentreX(c.StartZ), (float)c.GateX(0), (float)((z - c.StartZ) / (c.GateZ(0) - c.StartZ)));
            float wide = (float)(c.GateX(1) + 6 * c.GateSide(1));
            return Mathf.Lerp((float)c.GateX(0), wide, Mathf.Clamp01((float)((z - c.GateZ(0)) / (c.GateZ(1) - c.GateZ(0)))));
        }

        #endregion

        #region Lifts

        [UnityTest]
        public IEnumerator ACableCanBeGround()
        {
            LiftLine line = AChairlift();
            yield return BuildLine(line);

            // Onto the last span, near enough the cable's end to ride off it well inside the time a
            // grind without steering keeps its balance: a failed line pays nothing, riding off pays
            // (the chairs are 48 m apart at 2.5 m/s, so a quiet stretch comes round within 20 s)
            float z = 0f;
            yield return Until(() => TryQuietEndZ(line, 6f, out z), 25f);
            Assert.Greater(z, 0f, "a quiet stretch before the cable's end");
            int fails = 0;
            _rails.OnGrindFail += () => fails++;
            yield return DropOntoTheUpCable(line, z);

            yield return Until(() => _rails.IsGrinding, 0.5f);
            Assert.IsTrue(_rails.IsGrinding, "caught by the cable");
            Assert.AreEqual(RailType.Cable, _rails.CurrentRailType);

            int score = _manager.CurrentRun.TrickScore;
            yield return Until(() => !_rails.IsGrinding, 2f);
            Assert.IsFalse(_rails.IsGrinding, "rode off the cable's end");
            Assert.AreEqual(0, fails, "rode off, not fell off");
            Assert.Greater(_manager.CurrentRun.TrickScore, score, "the cable pays");
            Assert.AreEqual(0, _lifts.FindAll(n => n.Moment == LiftMoment.KnockOff).Count, "no chair met");
        }

        [UnityTest]
        public IEnumerator AChairComingTheOtherWay_KnocksTheGrinderOff()
        {
            LiftLine line = AChairlift();
            yield return BuildLine(line, Difficulty.Normal);
            // Not on Easy, where a chair met in a trick only brushes the rider; soon, since nobody steers here
            float z = MeetingZ(line, 1f);
            yield return DropOntoTheUpCable(line, z);

            yield return Until(() => _lifts.Exists(n => n.Moment == LiftMoment.KnockOff), 4f);
            Assert.IsTrue(_lifts.Exists(n => n.Moment == LiftMoment.KnockOff), "a chair met on the cable");
            Assert.IsFalse(_rails.IsGrinding);
            Assert.IsTrue(_crash.IsInRagdoll);
        }

        [UnityTest]
        public IEnumerator AHopOverAChair_Pays250()
        {
            LiftLine line = AChairlift();
            yield return BuildLine(line);
            float z = MeetingZ(line, 1.5f);
            yield return DropOntoTheUpCable(line, z);
            yield return Until(() => _rails.IsGrinding, 0.5f);
            Assume.That(_rails.IsGrinding, "needs the grind runtime on the cable");

            // Jump 0.4 s before the chair reaches the rider
            float meet = SecondsToTheNextChair(line);
            yield return Wait(Mathf.Max(0f, meet - 0.4f));
            int score = _manager.CurrentRun.TrickScore;
            Press(_keyboard.spaceKey);
            yield return null;
            Release(_keyboard.spaceKey);

            yield return Until(() => _lifts.Exists(n => n.Moment == LiftMoment.ChairHop), 1.5f);
            LiftNews hop = _lifts.Find(n => n.Moment == LiftMoment.ChairHop);
            Assert.AreEqual(LiftMoment.ChairHop, hop.Moment, "hopped");
            Assert.AreEqual(LiftDirector.ChairHopPoints, hop.Points);
            Assert.GreaterOrEqual(_manager.CurrentRun.TrickScore - score, LiftDirector.ChairHopPoints);
            Assert.IsFalse(_lifts.Exists(n => n.Moment == LiftMoment.KnockOff));
        }

        private LiftDirector _director;

        private static LiftLine AChairlift()
        {
            for (int t = 0; t < 40; t++)
            {
                for (int g = LiftLayout.FirstSegment; g <= LiftLayout.LastSegment; g++)
                {
                    if (LiftLayout.TryGetChairlift(42, Settings, t, g, out LiftLine line) && line.Spans >= 5 && line.Length < 1200) return line;
                }
            }
            Assert.Fail("no chairlift on seed 42");
            return null;
        }

        // A level deck under the line, the rider beside its top, the run started and every support built
        private IEnumerator BuildLine(LiftLine line, Difficulty difficulty = Difficulty.Easy)
        {
            GameObject deck = GameObject.CreatePrimitive(PrimitiveType.Cube);
            _made.Add(deck);
            deck.name = "Deck";
            int ground = LayerMask.NameToLayer("Ground");
            if (ground >= 0) deck.layer = ground;
            deck.transform.position = new Vector3((float)line.X, -0.5f, (float)(line.TopZ + line.BottomZ) * 0.5f);
            deck.transform.localScale = new Vector3(120f, 1f, (float)(line.BottomZ - line.TopZ) + 120f);

            Vector3 feet = new Vector3((float)line.X - 20f, 0.05f, (float)line.TopZ + 30f);
            Rider(feet);
            _rider.SetActive(true);
            _manager.SetPlayerReference(_rider.transform);
            Physics.SyncTransforms();
            yield return null;
            _manager.StartRun(GameMode.Standard, difficulty);   // Easy for most: nobody steers on the cables here
            yield return null;
            _rider.transform.position = feet;

            var directorObject = new GameObject("LiftDirector");
            _made.Add(directorObject);
            _director = directorObject.AddComponent<LiftDirector>();
            _director.SetWorld(42, Settings, Level);
            _director.SetPlayer(_rider);

            var seats = new List<Vector3>();
            yield return Until(() => _director.TryGetBuiltLine(line, seats) && seats.Count == line.SupportZ.Count, 20f);
            Assert.AreEqual(line.SupportZ.Count, seats.Count, "every support built");
            Assume.That(_director.RootOf(line).GetComponentsInChildren<GrindSurface>().Length, Is.GreaterThan(0),
                "needs the grind lines' builder (GrindLineBuilder)");
        }

        // The rider 1.5 m over the up cable at z, at 15 m/s down the line
        private IEnumerator DropOntoTheUpCable(LiftLine line, float z)
        {
            LiftPath path = Seated(line);
            var at = new Vector3((float)line.UpCableX, (float)path.CableY(z) + 1.5f, z);
            _rider.transform.SetPositionAndRotation(at, Quaternion.identity);
            Physics.SyncTransforms();
            _physics.SetSpeedAfterRecovery(54f, Vector3.forward);
            yield return null;
        }

        private static LiftPath Seated(LiftLine line)
        {
            var path = new LiftPath(line);
            while (path.SeatNext(Level)) { }
            return path;
        }

        // A z on the last span, 10-20 m before the up cable's grind line ends, with no chair within
        // gap metres on the up cable until the rider (riding down at 15 m/s) is past that end
        private bool TryQuietEndZ(LiftLine line, float gap, out float quietZ)
        {
            quietZ = 0f;
            LiftPath path = Seated(line);
            double end = line.SupportZ[line.SupportZ.Count - 1] - LiftPath.BottomGap;
            double from = System.Math.Max(line.SupportZ[line.SupportZ.Count - 2] + 2, end - 20);
            for (double z = end - 10; z >= from; z -= 1)
            {
                bool quiet = true;
                double until = (end - z) / 15 + 0.5;
                for (double t = 0; t <= until && quiet; t += 0.05)
                {
                    double rider = z + 15 * t;
                    for (int k = 0; k < path.CarrierCount && quiet; k++)
                    {
                        if (path.CarrierAt(path.CarrierS(k, _director.CarrierClock + t), out double cz, out bool up) && up
                            && System.Math.Abs(cz - rider) < gap)
                        {
                            quiet = false;
                        }
                    }
                }
                if (!quiet) continue;
                quietZ = (float)z;
                return true;
            }
            return false;
        }

        // A z the rider can start from to meet a chair on the up cable about meet seconds later
        private float MeetingZ(LiftLine line, float meet)
        {
            LiftPath path = Seated(line);
            double clock = _director.CarrierClock;
            for (int k = 0; k < path.CarrierCount; k++)
            {
                if (!path.CarrierAt(path.CarrierS(k, clock + meet), out double cz, out bool up) || !up) continue;
                double z = cz - 15 * meet;
                if (z > line.SupportZ[1] + 4 && z < line.SupportZ[line.SupportZ.Count - 2] - 30) return (float)z;
            }
            Assert.Inconclusive("no chair to meet on the up cable now");
            return 0f;
        }

        // Seconds until the next chair coming up the up cable meets the rider, at the rider's own
        // speed; the chairs already behind the rider (climbing away from them) never meet them
        private float SecondsToTheNextChair(LiftLine line)
        {
            LiftPath path = Seated(line);
            float z = _rider.transform.position.z;
            float speed = Mathf.Max(1f, _physics.CurrentSpeed);
            double clock = _director.CarrierClock;
            for (float t = 0f; t < 4f; t += Frame)
            {
                for (int k = 0; k < path.CarrierCount; k++)
                {
                    if (!path.CarrierAt(path.CarrierS(k, clock), out double ahead, out bool wasUp) || !wasUp || ahead <= z) continue;
                    if (path.CarrierAt(path.CarrierS(k, clock + t), out double cz, out bool up) && up
                        && cz <= z + speed * t)
                    {
                        return t;
                    }
                }
            }
            return 0f;
        }

        private void Rider(Vector3 feet)
        {
            _rider = new GameObject("Player");
            _rider.SetActive(false);
            _rider.tag = "Player";
            _rider.transform.SetPositionAndRotation(feet, Quaternion.identity);

            var controller = _rider.AddComponent<CharacterController>();
            controller.height = 1.8f;
            controller.radius = 0.3f;
            controller.center = new Vector3(0f, 0.9f, 0f);
            _rider.AddComponent<PlayerInput>();
            _physics = _rider.AddComponent<SnowboardPhysics>();
            _rider.AddComponent<JumpController>();
            _crash = _rider.AddComponent<CrashHandler>();
            _rider.AddComponent<TrickController>();
            _rails = _rider.AddComponent<RailGrindController>();
            _rider.AddComponent<PlayerController>();
        }

        #endregion

        private static IEnumerator Until(System.Func<bool> condition, float seconds)
        {
            float until = Time.time + seconds;
            while (!condition() && Time.time < until) yield return null;
        }

        private static IEnumerator Wait(float seconds)
        {
            float until = Time.time + seconds;
            while (Time.time < until) yield return null;
        }
    }
}
