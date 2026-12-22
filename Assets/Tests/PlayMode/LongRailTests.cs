using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;
using Shredsquatch.Core;
using Shredsquatch.Player;
using Shredsquatch.Terrain;
using Shredsquatch.Tricks;
using PlayerInput = Shredsquatch.Player.PlayerInput;

namespace Shredsquatch.Tests.PlayMode
{
    /// <summary>
    /// A 100 m rail ridden (RailLineBuilder, GrindBalance, GrindLineGate): a small push every three
    /// seconds holds the whole of it as one grind, no steering at all falls off it only after six
    /// seconds and keeps the metres ridden, and a fall closes every piece. A rider put together in
    /// code on a simulated keyboard; every frame is 1/60 s.
    /// </summary>
    [TestFixture]
    public class LongRailTests : InputTestFixture
    {
        private const float Frame = 1f / 60f;
        private const float Grade = 0.23f;
        private const float LineZ = 40f;
        private const float Length = 100f;

        private readonly List<GameObject> _made = new List<GameObject>();
        private float _savedCaptureDeltaTime;

        private GameObject _managerObject;
        private GameManager _manager;
        private GameObject _rider;
        private SnowboardPhysics _physics;
        private RailGrindController _grind;
        private GrindSurface[] _pieces;
        private Keyboard _keyboard;
        private readonly List<string> _starts = new List<string>();

        private int _grindsPaid;
        private int _grindPoints;
        private int _grindFails;

        [SetUp]
        public override void Setup()
        {
            base.Setup();

            InputClock.PastPlayModeEntry(this);     // or a press can vanish (InputClock)

            _keyboard = InputSystem.AddDevice<Keyboard>();
            ControlScheme.SetTouch(false);

            _savedCaptureDeltaTime = Time.captureDeltaTime;
            Time.captureDeltaTime = Frame;

            _grindsPaid = 0;
            _grindPoints = 0;
            _grindFails = 0;
            _starts.Clear();

            _managerObject = new GameObject("GameManager");
            _manager = _managerObject.AddComponent<GameManager>();
        }

        [TearDown]
        public override void TearDown()
        {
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
        public IEnumerator ASmallPushEveryThreeSeconds_RidesTheWholeLine_AsOneGrind()
        {
            SlopeWithRail();
            Rider(new Vector3(0f, 0.05f, 0f));
            yield return SetOff();
            _physics.ApplyBoost(12f);
            yield return Until(() => _grind.IsLineGrinding, 8f);
            Assert.IsTrue(_grind.IsLineGrinding, "riding up the ramp grinds the line");
            Assert.AreEqual(1, _starts.Count);
            Assert.AreEqual(RailLineLooks.Name(RailLineLook.SplitRailFence), _starts[0], "the HUD says what it is");

            float started = Time.time, furthest = 0f, pushUntil = 0f, nextPush = Time.time + 2f;
            Key held = Key.None;
            while (_grind.IsLineGrinding && Time.time < started + 60f)
            {
                furthest = _rider.transform.position.z;
                if (held == Key.None && Time.time >= nextPush && Mathf.Abs(_grind.Balance) > 0.05f)
                {
                    held = _grind.Balance > 0f ? Key.D : Key.A;
                    pushUntil = Time.time + 0.15f;
                    nextPush = Time.time + 3f;
                    Press(_keyboard[held]);
                }
                else if (held != Key.None && Time.time >= pushUntil)
                {
                    Release(_keyboard[held]);
                    held = Key.None;
                }
                yield return null;
            }
            if (held != Key.None) Release(_keyboard[held]);
            yield return Until(() => _grindsPaid > 0, 1f);

            Assert.AreEqual(0, _grindFails);
            Assert.Greater(furthest, LineZ + Length - 6f, "to the end of it");
            Assert.AreEqual(1, _grindsPaid, "one grind, paid once");
            Assert.AreEqual(1, _starts.Count, "never started again on the way");
            Assert.Greater(_grindPoints, 2500);
            Assert.LessOrEqual(_grindPoints, 3 * RailLineLooks.Cap);
        }

        [UnityTest]
        public IEnumerator NoSteeringAtAll_HoldsSixSeconds_ThenFallsWithTheMetresKept_AndTheWholeLineClosed()
        {
            SlopeWithRail();
            Rider(new Vector3(0f, 0.05f, 0f));
            yield return SetOff();
            yield return Until(() => _grind.IsLineGrinding, 12f);
            Assert.IsTrue(_grind.IsLineGrinding, "riding up the ramp grinds the line");

            // Held to 30 km/h, so the line outlasts the balance
            float started = Time.time;
            while (_grind.IsLineGrinding && Time.time < started + 12f)
            {
                if (_physics.Velocity.magnitude > 8.5f) _physics.SetSpeedAfterRecovery(28f);
                yield return null;
            }
            Assert.AreEqual(1, _grindFails, "the lean goes over in the end");
            Assert.GreaterOrEqual(Time.time - started, 6f, "but not before six seconds");
            Assert.AreEqual(0, _grindsPaid, "no bonuses");
            Assert.Greater(_grind.LastFailPoints, 0, "the metres ridden are kept");
            RunStats run = _manager.CurrentRun;
            Assert.Greater(run.GrindMetres, 30f, "in the run's counts as well as its points");
            Assert.AreEqual(run.GrindMetres, run.LongestGrind, 1e-3f);
            Assert.AreEqual(0, run.Grinds, "but it is no grind landed");

            float until = Time.time + 0.3f;
            while (Time.time < until)
            {
                foreach (GrindSurface piece in _pieces)
                {
                    foreach (BoxCollider deck in piece.DeckColliders) Assert.IsFalse(deck.enabled, piece.name + " is closed to a fallen rider");
                }
                Assert.IsFalse(_grind.IsGrinding);
                yield return null;
            }
        }

        #region The arena and the rider

        /// <summary>A long slope falling Grade a metre toward +Z through the origin, and a 100 m fence on it from LineZ.</summary>
        private void SlopeWithRail()
        {
            GameObject slope = GameObject.CreatePrimitive(PrimitiveType.Cube);
            _made.Add(slope);
            slope.name = "Slope";
            float angle = Mathf.Atan(Grade) * Mathf.Rad2Deg;
            Quaternion tilt = Quaternion.Euler(angle, 0f, 0f);
            slope.transform.rotation = tilt;
            slope.transform.position = tilt * new Vector3(0f, -0.5f, 150f);
            slope.transform.localScale = new Vector3(40f, 1f, 500f);

            var parent = new GameObject("Lines");
            _made.Add(parent);
            RailLineSpec spec = RailLineSpec.Straight(RailLineLook.SplitRailFence, 0, LineZ, 0, LineZ + Length);
            spec.Ground = (x, z) => -Grade * z;
            _pieces = RailLineBuilder.Build(parent.transform, spec).GetComponentsInChildren<GrindSurface>(true);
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
            _rider.AddComponent<CrashHandler>();
            _rider.AddComponent<TrickController>();
            _grind = _rider.AddComponent<RailGrindController>();
            _rider.AddComponent<PlayerController>();
        }

        private IEnumerator SetOff()
        {
            _rider.SetActive(true);
            _manager.SetPlayerReference(_rider.transform);
            Physics.SyncTransforms();
            yield return null;

            _manager.StartRun(GameMode.Standard);
            yield return Frames(3);

            _grind.OnGrindComplete += points =>
            {
                _grindsPaid++;
                _grindPoints = points;
            };
            _grind.OnGrindFail += () => _grindFails++;
            _grind.OnGrindStart += name => _starts.Add(name);
        }

        private static IEnumerator Frames(int count)
        {
            for (int i = 0; i < count; i++) yield return null;
        }

        private static IEnumerator Until(System.Func<bool> condition, float seconds)
        {
            float until = Time.time + seconds;
            while (!condition() && Time.time < until) yield return null;
        }

        #endregion
    }
}
