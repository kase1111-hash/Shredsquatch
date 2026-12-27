using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.TestTools;
using Shredsquatch.Core;
using Shredsquatch.Player;
using Shredsquatch.Tricks;
using PlayerInput = Shredsquatch.Player.PlayerInput;

namespace Shredsquatch.Tests.PlayMode
{
    /// <summary>
    /// Flips anywhere, rodeos, the landing judge and the combo (batch 8), with a rider put together in
    /// code on a simulated keyboard on a long level deck. W and S flip in the air on a fresh push, E
    /// rodeos; a landing is stomped, clean, sketchy or a crash by how far off it was; a stomp pays more
    /// and speeds the board up briefly, a sketchy landing slows it and sways the body, a crash pays
    /// nothing and says why; plain hops never combo and the same move again, whichever way the flip goes, adds no
    /// link and pays less from the third on; a key pushed as the jump is let go turns the rider; a spin held for most of the
    /// air is smooth and pays a quarter more; the last trick tells of all of it. Every frame is 1/60 s of
    /// game time.
    /// </summary>
    [TestFixture]
    public class LandingAndComboTests : InputTestFixture
    {
        private const float Frame = 1f / 60f;

        private readonly List<GameObject> _made = new List<GameObject>();
        private Keyboard _keyboard;
        private float _savedCaptureDeltaTime;

        private GameObject _managerObject;
        private GameManager _manager;
        private GameObject _rider;
        private SnowboardPhysics _physics;
        private CrashHandler _crash;
        private TrickController _tricks;

        // What the rider raised once the run had started and the board had settled
        private int _landings;
        private LandingResult _landing;
        private int _tricksPaid;
        private string _trickName;
        private int _trickPoints;
        private int _comboUpdates;
        private int _comboValue;
        private int _comboEnded;
        private int _scored;
        private int _scoreAtLast;              // the run's score as the last trick was told
        private float _airSpeed;               // the board's speed on the last frame of a Flip's air (km/h)

        [SetUp]
        public override void Setup()
        {
            base.Setup();

            InputClock.PastPlayModeEntry(this);     // or a press can vanish (InputClock)

            _keyboard = InputSystem.AddDevice<Keyboard>();
            ControlScheme.SetTouch(false);

            _savedCaptureDeltaTime = Time.captureDeltaTime;
            Time.captureDeltaTime = Frame;

            _landings = 0;
            _landing = default;
            _tricksPaid = 0;
            _trickName = null;
            _trickPoints = 0;
            _comboUpdates = 0;
            _comboValue = 0;
            _comboEnded = 0;
            _scored = 0;
            _scoreAtLast = 0;

            _managerObject = new GameObject("GameManager");
            _manager = _managerObject.AddComponent<GameManager>();
        }

        [TearDown]
        public override void TearDown()
        {
            // Gone before the Input System is put back, so the rider's actions let go of the devices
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

        [UnityTest]
        public IEnumerator HopHopHop_NeverCombos()
        {
            yield return Ready();

            for (int hop = 1; hop <= 3; hop++)
            {
                Press(_keyboard.spaceKey, queueEventOnly: true);
                yield return Frames(2);
                Release(_keyboard.spaceKey, queueEventOnly: true);
                yield return Until(() => !_physics.IsGrounded, 0.5f);
                Assert.IsFalse(_physics.IsGrounded, "hop " + hop + ": the jump takes off");
                yield return Until(() => _physics.IsGrounded, 2f);
                yield return Frames(3);

                Assert.AreEqual(hop, _landings, "hop " + hop + " lands");
                Assert.AreEqual(0, _tricks.ComboCount, "hop " + hop + ": a plain air is no link");
                Assert.AreEqual("Air", _trickName, "hop " + hop);
                Assert.AreEqual(100, _trickPoints, "hop " + hop + ": the basic jump, at x1");
                Assert.AreEqual(LandingGrade.Clean, _landing.Grade, "hop " + hop + ": a plain air is never stomped");
            }

            Assert.AreEqual(3, _tricksPaid, "each hop pays");
            Assert.AreEqual(0, _comboUpdates, "and never counts as a combo");
            Assert.AreEqual(0, _comboEnded);
            Assert.AreEqual(0, GameManager.Instance.CurrentRun.MaxCombo, "the combo achievement cannot be reached by hops");
        }

        [UnityTest]
        public IEnumerator AFrontFlipOffFlatGround_WithEnoughAir_LandsAndPays()
        {
            yield return Ready();

            yield return Flip(_keyboard.wKey);

            Assert.AreEqual(1, _landings, "one landing");
            Assert.AreEqual(LandingGrade.Stomp, _landing.Grade, "a whole turn, square to the way of travel");
            Assert.Less(_landing.TiltError, 1f, "upright");
            Assert.AreEqual("Front Flip", _trickName);
            Assert.AreEqual(3250, _trickPoints, "2000 x 1.25 + 750, the first link at x1");
            Assert.AreEqual(1, _comboUpdates, "a flip is a link");
            Assert.AreEqual(1, _comboValue);
            Assert.IsFalse(_crash.IsInRagdoll, "the rider rides away");
        }

        [UnityTest]
        public IEnumerator LandingMidFlip_Crashes_AndPaysNothing()
        {
            yield return Ready();

            // About 0.6 s of air with W held to the touchdown: the body is upside down when the board lands
            _physics.ApplyJumpForce(6f);
            yield return Until(() => _tricks.IsAirborne, 0.2f);
            Assert.IsTrue(_tricks.IsAirborne, "a launch is trick air at once");
            Press(_keyboard.wKey, queueEventOnly: true);
            yield return Until(() => _physics.IsGrounded, 2f);
            yield return Frames(2);
            Release(_keyboard.wKey, queueEventOnly: true);

            Assert.AreEqual(1, _landings, "one landing");
            Assert.AreEqual(LandingGrade.Crash, _landing.Grade, "half a flip is a crash");
            Assert.Greater(_landing.TiltError, LandingJudge.SketchyLimit);
            Assert.AreEqual(0, _landing.Points, "a crash pays nothing");
            Assert.AreEqual(0, _tricksPaid, "and raises no trick");
            Assert.AreEqual(0, _tricks.ComboCount);
            Assert.IsTrue(_physics.MovementLocked, "the rider wipes out");
            Assert.AreEqual(1f, _physics.GetSpeedScale(SpeedSource.Stomp), 1e-6f, "no stomp boost");
        }

        [UnityTest]
        public IEnumerator ANearMissLanding_IsSketchy_SlowsTheBoard_AndSways()
        {
            yield return Ready();

            // About 0.8 s of air; D held 8 frames turns the rider about 36 degrees (31-41 with a frame either way)
            _physics.ApplyJumpForce(8f);
            yield return Until(() => _tricks.IsAirborne, 0.2f);
            Assert.IsTrue(_tricks.IsAirborne, "a launch is trick air at once");
            Press(_keyboard.dKey, queueEventOnly: true);
            yield return Frames(8);
            Release(_keyboard.dKey, queueEventOnly: true);
            yield return null;
            float air = _physics.CurrentSpeedKmh;   // the speed holds in the air
            yield return Until(() => _physics.IsGrounded, 2f);
            yield return Frames(2);

            Assert.AreEqual(1, _landings, "one landing");
            Assert.AreEqual(LandingGrade.Sketchy, _landing.Grade, "a third of the way to sideways");
            Assert.That(_landing.YawError, Is.InRange(LandingJudge.CleanLimit, LandingJudge.SketchyLimit));
            Assert.AreEqual(0, _tricksPaid, "a free air with no tier pays nothing");
            Assert.AreEqual(LandingJudge.SketchySpeedFactor * air, _physics.CurrentSpeedKmh, 1f, "the board slows to 0.85 of its speed");
            Assert.IsFalse(_physics.MovementLocked, "and rides on");

            float most = 0f;
            for (int i = 0; i < 30; i++)
            {
                yield return null;
                most = Mathf.Max(most, Mathf.Abs(_tricks.SwayRoll));
            }
            Assert.Greater(most, 5f, "the body sways");
            yield return Frames(60);
            Assert.AreEqual(0f, _tricks.SwayRoll, "and settles within 0.8 s");
        }

        [UnityTest]
        public IEnumerator AStomp_PaysMore_AndSpeedsUpBriefly()
        {
            yield return Ready();

            yield return Flip(_keyboard.wKey);
            float air = _airSpeed;

            Assert.AreEqual(LandingGrade.Stomp, _landing.Grade);
            Assert.AreEqual(3250, _trickPoints, "more than the 2500 a clean landing pays");
            Assert.AreEqual(LandingJudge.StompScale, _physics.GetSpeedScale(SpeedSource.Stomp), 1e-3f, "the top speed lifted");
            Assert.Greater(_tricks.StompBoostRemaining, 1.3f, "for a second and a half");
            Assert.AreEqual(air + LandingJudge.StompKickKmh, _physics.CurrentSpeedKmh, 1f, "and a 6 km/h kick");
            Assert.AreEqual(120f * LandingJudge.StompScale, _physics.TopSpeedKmh, 0.5f, "a level deck: 120 x 1.08");

            yield return Frames(96);
            Assert.AreEqual(1f, _physics.GetSpeedScale(SpeedSource.Stomp), 1e-6f, "the boost is over after 1.6 s");
            Assert.AreEqual(0f, _tricks.StompBoostRemaining);

            // A second stomp, then a wipeout: the boost ends at once
            yield return Flip(_keyboard.wKey);
            Assert.AreEqual(LandingGrade.Stomp, _landing.Grade, "the second flip stomps too");
            Assert.Greater(_tricks.StompBoostRemaining, 0f);
            Assert.IsTrue(_crash.Knockdown(_rider.transform.position - _rider.transform.forward, 60f), "the knockdown should take");
            yield return null;
            Assert.AreEqual(1f, _physics.GetSpeedScale(SpeedSource.Stomp), 1e-6f, "a wipeout ends the boost");
            Assert.AreEqual(0f, _tricks.StompBoostRemaining);
        }

        [UnityTest]
        public IEnumerator ARodeoOnE_IsABacksideRodeo360_AndLandsAsItLeft()
        {
            yield return Ready();

            _physics.ApplyJumpForce(17f);   // about 1.7 s of air: a turn takes 1.55 s
            yield return Until(() => _tricks.IsAirborne, 0.2f);
            Assert.IsTrue(_tricks.IsAirborne, "a launch is trick air at once");
            Press(_keyboard[Key.E], queueEventOnly: true);
            yield return Frames(6);
            Assert.IsTrue(_tricks.IsRodeo, "E in the air rodeos");
            Assert.IsTrue(_tricks.IsFlipping);
            Release(_keyboard[Key.E], queueEventOnly: true);
            yield return null;      // a key pressed in the same frame would be sent with E still down

            // The stick adds nothing to it
            Press(_keyboard.dKey, queueEventOnly: true);
            yield return Frames(30);
            Assert.AreEqual(0f, _tricks.SpinRate, "the rodeo has a yaw of its own");
            Release(_keyboard.dKey, queueEventOnly: true);
            yield return Until(() => _physics.IsGrounded, 2f);
            yield return Frames(2);

            Assert.AreEqual(1, _landings, "one landing");
            Assert.AreEqual("Backside Rodeo 360", _trickName);
            Assert.AreEqual(LandingGrade.Stomp, _landing.Grade, $"it finishes upright on a whole half turn: tilt off by {_landing.TiltError}, yaw by {_landing.YawError}");
            Assert.AreEqual(9500, _trickPoints, "(2000 + 750 a half turn) x 2 as a flip with a spin, x 1.25 + 750");
            Assert.IsFalse(_physics.RidingSwitch, "a whole turn lands as it left");
        }

        [UnityTest]
        public IEnumerator ARodeoWithNoTimeToSpare_IsHurriedHomeNearTheSnow()
        {
            yield return Ready();

            _physics.ApplyJumpForce(14f);   // about 1.4 s of air: at its own rate a rodeo would come down 40 degrees short
            yield return Until(() => _tricks.IsAirborne, 0.2f);
            Assert.IsTrue(_tricks.IsAirborne, "a launch is trick air at once");
            Press(_keyboard[Key.E], queueEventOnly: true);
            yield return Frames(6);
            Release(_keyboard[Key.E], queueEventOnly: true);
            yield return Until(() => _physics.IsGrounded, 2f);
            yield return Frames(2);

            Assert.AreEqual(1, _landings, "one landing");
            Assert.AreEqual("Backside Rodeo 360", _trickName);
            Assert.Less(_landing.TiltError, LandingJudge.CleanLimit, "round in time");
            Assert.Less(_landing.YawError, LandingJudge.CleanLimit, "and square");
        }

        [UnityTest]
        public IEnumerator AFlipHeldFromTheSnow_WaitsToBeLetGo()
        {
            yield return Ready();

            // W held on the snow tucks; held through the take-off it does not flip
            Press(_keyboard.wKey, queueEventOnly: true);
            yield return Frames(5);
            _physics.ApplyJumpForce(18f);   // about 1.8 s of air
            for (int i = 0; i < 20; i++)
            {
                yield return null;
                Assert.IsFalse(_tricks.IsFlipping, "W held from the take-off does not flip");
                Assert.AreEqual(0f, _tricks.FlipRotation, "nor turn the body");
            }
            Assert.IsTrue(_tricks.IsAirborne, "in the air");

            Release(_keyboard.wKey, queueEventOnly: true);
            yield return Frames(2);
            Press(_keyboard.wKey, queueEventOnly: true);
            yield return Frames(2);
            Assert.IsTrue(_tricks.IsFlipping, "let go and pushed again in the air, it flips");
            Release(_keyboard.wKey, queueEventOnly: true);
            yield return Until(() => _physics.IsGrounded, 2f);
            yield return Frames(2);

            Assert.AreEqual(1, _landings, "one landing");
            Assert.AreEqual(LandingGrade.Stomp, _landing.Grade);
            Assert.AreEqual("Front Flip", _trickName);
        }

        [UnityTest]
        public IEnumerator TwoDifferentTricks_Combo_TheSameAgain_DoesNot_AndIsMarkedDown()
        {
            yield return Ready();

            yield return Flip(_keyboard.wKey);
            Assert.AreEqual("Front Flip", _trickName);
            Assert.AreEqual(1, _tricks.ComboCount);

            yield return Frames(10);
            yield return Flip(_keyboard.sKey);
            Assert.AreEqual("Back Flip", _trickName, "shown by its own name");
            Assert.AreEqual(1, _tricks.ComboCount, "but the same move: no link");
            Assert.AreEqual(2, _comboUpdates, "the combo is told it goes on");
            Assert.AreEqual(3250, _trickPoints, "in full once more");
            Assert.IsFalse(_landing.MarkedDown);

            yield return Frames(10);
            yield return Flip(_keyboard.wKey);
            Assert.AreEqual(1, _tricks.ComboCount);
            Assert.AreEqual(1625, _trickPoints, "a third time a half, landing and all: 1000 x 1.25 + 375");
            Assert.IsTrue(_landing.MarkedDown);
            Assert.AreEqual(0.5f, _tricks.Last.Repeat);

            yield return Frames(10);
            yield return Spin(40);
            Assert.AreEqual("180", _trickName, "a different trick");
            Assert.AreEqual(2, _comboValue, "links");
            Assert.AreEqual(2, _tricks.ComboCount);
            Assert.AreEqual(2062, _trickPoints, 1, "1375 at the x1.5 of a two-link combo");
            Assert.IsFalse(_landing.MarkedDown);
            Assert.AreEqual(0, _comboEnded, "the chain never broke");
        }

        [UnityTest]
        public IEnumerator AFlipPushedAsTheJumpIsLetGo_Flips()
        {
            yield return Ready();

            // W down and Space up in one frame
            Press(_keyboard.spaceKey, queueEventOnly: true);
            yield return Frames(30);
            Press(_keyboard.wKey, queueEventOnly: true);
            Release(_keyboard.spaceKey, queueEventOnly: true);
            yield return Until(() => _tricks.IsAirborne, 0.5f);
            Assert.IsTrue(_tricks.IsAirborne, "the jump takes off");
            yield return Frames(3);
            Assert.IsTrue(_tricks.JumpWasLetGo);
            Assert.IsTrue(_tricks.IsFlipping, "pushed for the jump, it flips");
            Release(_keyboard.wKey, queueEventOnly: true);
        }

        [UnityTest]
        public IEnumerator ATuckHeldThroughTheJump_DoesNotFlip()
        {
            yield return Ready();

            Press(_keyboard.wKey, queueEventOnly: true);
            yield return Frames(30);
            Press(_keyboard.spaceKey, queueEventOnly: true);
            yield return Frames(30);
            Release(_keyboard.spaceKey, queueEventOnly: true);
            yield return Until(() => _tricks.IsAirborne, 0.5f);
            Assert.IsTrue(_tricks.IsAirborne, "the jump takes off");
            yield return Frames(5);
            Assert.IsFalse(_tricks.IsFlipping, "a tuck held through the jump stays one");
            Release(_keyboard.wKey, queueEventOnly: true);
        }

        [UnityTest]
        public IEnumerator A360HeldThroughTheJump_IsSmooth_AndPaysAQuarterMore()
        {
            yield return Ready();
            int before = _manager.CurrentRun.TrickScore, serial = _tricks.Last.Serial;

            yield return Spin(80);          // 360 degrees in 1.33 s, of about 1.5 s of air

            Assert.AreEqual("360", _trickName);
            Assert.AreEqual(LandingGrade.Stomp, _landing.Grade, $"off by {_landing.YawError}");
            Assert.IsTrue(_landing.Smooth, "turning nearly all the way");
            Assert.AreEqual(3094, _trickPoints, "1500 x 1.25 x 1.25 + 750");

            LastTrick last = _tricks.Last;
            Assert.AreEqual(1, _scored);
            Assert.AreEqual(serial + 1, last.Serial);
            Assert.AreEqual(LastTrickKind.Air, last.Kind);
            Assert.AreEqual("360", last.Name);
            Assert.AreEqual(3094, last.Points);
            Assert.AreEqual(3094 - 2625, last.SmoothPoints);
            Assert.IsTrue(last.IsTrick && last.Smooth && last.Turned);
            Assert.AreEqual(before + 3094, _scoreAtLast, "told once the points are in the score");

            _manager.StartRun(GameMode.Standard);
            yield return null;
            Assert.AreEqual(0, _tricks.Last.Points, "a new run has none yet");
            Assert.AreEqual(serial + 1, _tricks.Last.Serial, "and counts on");
        }

        [UnityTest]
        public IEnumerator A180DoneEarly_IsNotSmooth()
        {
            yield return Ready();

            yield return Spin(40);

            Assert.AreEqual("180", _trickName);
            Assert.IsFalse(_landing.Smooth, "half the air just waiting for the snow");
            Assert.AreEqual(1375, _trickPoints, "500 x 1.25 + 750");
            Assert.AreEqual(0, _tricks.Last.SmoothPoints);
        }

        [UnityTest]
        public IEnumerator ABail_IsTheLastTrick_WithNoPoints()
        {
            yield return Ready();

            yield return Spin(20);          // sideways

            Assert.AreEqual(LandingGrade.Crash, _landing.Grade);
            Assert.AreEqual(BailReason.Sideways, _landing.Bail);
            Assert.AreEqual(LastTrickKind.Bail, _tricks.Last.Kind);
            Assert.AreEqual(0, _tricks.Last.Points);
            Assert.IsFalse(_tricks.Last.IsTrick);
            Assert.AreEqual(1, _scored);
        }

        #region The arena and the rider

        /// <summary>A long level deck, wide and running far downhill, its top at y 0; the rider on it at the origin, off at 54 km/h.</summary>
        private IEnumerator Ready()
        {
            Deck("LongDeck", -60f, 60f, -20f, 400f, 0f);
            Rider(new Vector3(0f, 0.05f, 0f));
            yield return SetOff();
            _physics.ApplyBoost(15f);
        }

        /// <summary>
        /// One flip on key: about 1.4 s of air, a tap held 6 frames once the air has begun, then the
        /// landing and one frame more. _airSpeed is the board's speed on the air's last frame.
        /// </summary>
        private IEnumerator Flip(KeyControl key)
        {
            int landingsBefore = _landings;
            _physics.ApplyJumpForce(14.5f);
            yield return Until(() => _tricks.IsAirborne, 0.2f);
            Assert.IsTrue(_tricks.IsAirborne, "a launch is trick air at once");
            Press(key, queueEventOnly: true);
            yield return Frames(6);
            Assert.IsTrue(_tricks.IsFlipping, key.name + " in the air flips");
            Release(key, queueEventOnly: true);

            float until = Time.time + 2f;
            while (!_physics.IsGrounded && Time.time < until)
            {
                _airSpeed = _physics.CurrentSpeedKmh;
                yield return null;
            }
            Assert.IsTrue(_physics.IsGrounded, "the board comes down on the deck");
            yield return null;
            Assert.AreEqual(landingsBefore + 1, _landings, "one landing");
        }

        /// <summary>About 1.5 s of air with D held for so many of its frames (4.5 degrees each), then the landing and one frame more.</summary>
        private IEnumerator Spin(int frames)
        {
            int landingsBefore = _landings;
            _physics.ApplyJumpForce(15f);
            yield return Until(() => _tricks.IsAirborne, 0.2f);
            Assert.IsTrue(_tricks.IsAirborne, "a launch is trick air at once");
            Press(_keyboard.dKey, queueEventOnly: true);
            yield return Frames(frames);
            Release(_keyboard.dKey, queueEventOnly: true);
            yield return Until(() => _physics.IsGrounded, 2f);
            Assert.IsTrue(_physics.IsGrounded, "the board comes down on the deck");
            yield return null;
            Assert.AreEqual(landingsBefore + 1, _landings, "one landing");
        }

        /// <summary>A level slab that is not the mountain's snow (no crest pops there), its top at topY.</summary>
        private void Deck(string name, float x0, float x1, float z0, float z1, float topY)
        {
            GameObject deck = GameObject.CreatePrimitive(PrimitiveType.Cube);
            _made.Add(deck);
            deck.name = name;
            deck.transform.position = new Vector3((x0 + x1) * 0.5f, topY - 0.5f, (z0 + z1) * 0.5f);
            deck.transform.localScale = new Vector3(x1 - x0, 1f, z1 - z0);
        }

        /// <summary>
        /// The rider, put together on an inactive object and woken in SetOff, as the game's Instantiate
        /// wakes a rider. Feet at feet, facing +Z (straight downhill).
        /// </summary>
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
            _tricks = _rider.AddComponent<TrickController>();
            _rider.AddComponent<RailGrindController>();
            _rider.AddComponent<PlayerController>();
        }

        /// <summary>
        /// Wakes the rider, lets every part run its Start, starts the run and lets the board settle.
        /// What the rider raises is counted from here.
        /// </summary>
        private IEnumerator SetOff()
        {
            _rider.SetActive(true);
            _manager.SetPlayerReference(_rider.transform);
            Physics.SyncTransforms();
            yield return null;

            _manager.StartRun(GameMode.Standard);
            yield return Frames(3);

            _tricks.OnLanded += result =>
            {
                _landings++;
                _landing = result;
            };
            _tricks.OnTrickCompleted += (name, points) =>
            {
                _tricksPaid++;
                _trickName = name;
                _trickPoints = points;
            };
            _tricks.OnComboUpdated += count =>
            {
                _comboUpdates++;
                _comboValue = count;
            };
            _tricks.OnComboEnded += count => _comboEnded++;
            _tricks.OnTrickScored += trick =>
            {
                _scored++;
                _scoreAtLast = GameManager.Instance.CurrentRun.TrickScore;
            };
        }

        private static IEnumerator Frames(int count)
        {
            for (int i = 0; i < count; i++) yield return null;
        }

        /// <summary>Frames until the condition holds or the seconds of game time have passed.</summary>
        private static IEnumerator Until(System.Func<bool> condition, float seconds)
        {
            float until = Time.time + seconds;
            while (!condition() && Time.time < until) yield return null;
        }

        #endregion
    }
}
