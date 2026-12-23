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
    /// Batch 11's jump and Easy's landings, with a rider put together in code. A tap is a small hop off
    /// the slope however steep and fast it is, and comes down on top of a rail; a full hold is the big
    /// jump, with one tick at the full charge. On Easy a flip that would not make it is brought round
    /// upright before the snow and paid, and a tree or a car met in the air only brushes the rider; on
    /// the snow, and on Normal, it is a wipeout. Every frame is 1/60 s of game time.
    /// </summary>
    [TestFixture]
    public class HopAndEasyLandingTests : InputTestFixture
    {
        private const float Frame = 1f / 60f;

        private readonly List<GameObject> _made = new List<GameObject>();
        private Keyboard _keyboard;
        private float _savedCaptureDeltaTime;

        private GameObject _managerObject;
        private GameManager _manager;
        private GameObject _rider;
        private SnowboardPhysics _physics;
        private JumpController _jump;
        private CrashHandler _crash;
        private TrickController _tricks;
        private RailGrindController _grind;

        private int _jumps, _full, _grazes, _landings, _tricksPaid, _trickPoints;
        private string _trickName;
        private LandingResult _landing;

        [SetUp]
        public override void Setup()
        {
            base.Setup();

            InputClock.PastPlayModeEntry(this);     // or a press can vanish (InputClock)

            _keyboard = InputSystem.AddDevice<Keyboard>();
            ControlScheme.SetTouch(false);

            _savedCaptureDeltaTime = Time.captureDeltaTime;
            Time.captureDeltaTime = Frame;

            _jumps = _full = _grazes = _landings = _tricksPaid = _trickPoints = 0;
            _trickName = null;
            _landing = default;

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
        public IEnumerator ATap_IsASmallHopOffTheSlope([Values(0f, 0.23f, 0.45f)] float grade, [Values(40f, 90f)] float kmh)
        {
            Slope(grade);
            yield return Ready(new Vector3(0f, 0.05f, 0f), Difficulty.Normal, kmh);

            float rest = Over(grade);
            yield return Tap();
            yield return Until(() => _jumps > 0, 0.2f);
            Assert.AreEqual(1, _jumps, "the tap jumps");
            if (grade > 0.4f && kmh > 80f) Assert.Less(_physics.Velocity.y, 0f, "falling with the slope, and still off it");

            float peak = 0f, from = Time.time;
            while (!_physics.IsGrounded && Time.time - from < 2f)
            {
                peak = Mathf.Max(peak, Over(grade) - rest);
                yield return null;
            }
            Assert.That(peak, Is.InRange(0.9f, 1.5f), "about 1.25 m over the snow");
            Assert.That(Time.time - from, Is.InRange(0.5f, 0.85f), "about 0.7 s");
            yield return Frames(10);
            Assert.IsTrue(_physics.IsGrounded, "down, and riding on");
            Assert.AreEqual(1, _jumps, "one press, one jump");
            Assert.AreEqual(1, _landings);
        }

        [UnityTest]
        public IEnumerator AFullHold_IsTheBigJump_WithOneTick()
        {
            Slope(0f);
            yield return Ready(new Vector3(0f, 0.05f, 0f), Difficulty.Normal, 40f);

            Press(_keyboard.spaceKey, queueEventOnly: true);
            yield return Until(() => _jump.ChargeProgress >= 1f, 2f);
            Assert.AreEqual(1f, _jump.ChargeProgress, "fully charged");
            yield return Frames(30);
            Assert.AreEqual(1, _full, "the tick comes once, however long it is held");
            float from = _rider.transform.position.y;
            Release(_keyboard.spaceKey, queueEventOnly: true);
            yield return Until(() => _jumps > 0, 0.2f);

            float peak = 0f;
            float until = Time.time + 2f;
            while (!_physics.IsGrounded && Time.time < until)
            {
                peak = Mathf.Max(peak, _rider.transform.position.y - from);
                yield return null;
            }
            Assert.AreEqual(3f, peak, 0.25f, "2 m x 1.5");
        }

        [UnityTest]
        public IEnumerator ATap_LandsOnARail([Values(0.6f, 1.1f)] float top, [Values(0.1f, 0.35f)] float grade)
        {
            const float z = 40f, length = 24f;
            Slope(grade);
            var parent = new GameObject("Lines");
            _made.Add(parent);
            GrindSurface line = GrindLineBuilder.Build(parent.transform, new GrindLineSpec
            {
                Kind = RailType.FenceRail,
                Points = new[] { new Vector3(0f, -grade * z + top, z), new Vector3(0f, -grade * (z + length) + top, z + length) }
            });
            yield return Ready(new Vector3(0f, 0.05f, 0f), Difficulty.Normal, 60f);

            yield return Until(() => _rider.transform.position.z > z - 3f, 4f);
            Assert.IsTrue(_physics.IsGrounded, "on the snow before it");
            yield return Tap();
            yield return Until(() => _grind.IsLineGrinding, 1f);
            Assert.IsTrue(_grind.IsLineGrinding, "the tap comes down on the rail");
            Assert.AreSame(line, _grind.CurrentSurface);
            yield return Frames(10);
            Assert.IsTrue(_grind.IsLineGrinding, "and slides along it");
            Assert.AreEqual(line.LineHeightAt(_rider.transform.position), _rider.transform.position.y, 0.15f, "on top of it");
        }

        [UnityTest]
        public IEnumerator OnEasy_AFlipThatWouldNotMakeIt_LandsUpright_AndPays()
        {
            Slope(0f);
            yield return Ready(new Vector3(0f, 0.05f, 0f), Difficulty.Easy, 54f);

            // About a second of air with W held to the touchdown: heading for three quarters of a turn
            _physics.ApplyJumpForce(10f);
            yield return Until(() => _tricks.IsAirborne, 0.2f);
            Press(_keyboard.wKey, queueEventOnly: true);
            float tilt = 180f, air = 0f, until = Time.time + 2f;
            while (!_physics.IsGrounded && Time.time < until)
            {
                tilt = Mathf.Abs(Mathf.DeltaAngle(0f, _tricks.FlipRotation));
                air = _physics.CurrentSpeedKmh;
                yield return null;
            }
            Release(_keyboard.wKey, queueEventOnly: true);
            yield return null;

            Assert.Less(tilt, 1f, "upright before the board touches");
            Assert.AreEqual(1, _landings, "one landing");
            Assert.AreEqual(LandingGrade.Clean, _landing.Grade, "ridden away, but no stomp");
            Assert.AreEqual("Front Flip", _trickName, "more than half way round is a flip");
            Assert.AreEqual(1, _tricksPaid);
            Assert.AreEqual(2500, _trickPoints, "2000 + the clean landing's 500");
            Assert.IsFalse(_crash.IsDown, "no wipeout");
            Assert.IsFalse(_physics.MovementLocked);
            Assert.AreEqual(air, _physics.CurrentSpeedKmh, 1.5f, "and no slowing");
            Assert.AreEqual(0f, _tricks.SwayRoll, "nor a sway");
        }

        [UnityTest]
        public IEnumerator OnEasy_ACrookedLanding_ComesDownSquare()
        {
            Slope(0f);
            yield return Ready(new Vector3(0f, 0.05f, 0f), Difficulty.Easy, 54f);

            _physics.ApplyJumpForce(8f);
            yield return Until(() => _tricks.IsAirborne, 0.2f);
            Press(_keyboard.dKey, queueEventOnly: true);
            yield return Frames(8);
            Release(_keyboard.dKey, queueEventOnly: true);
            yield return null;
            Assert.Greater(Mathf.Abs(Mathf.DeltaAngle(0f, Yaw())), 25f, "turned well off the way they go");
            yield return Until(() => _physics.IsGrounded, 2f);
            yield return null;

            Assert.AreEqual(1, _landings);
            Assert.AreEqual(LandingGrade.Clean, _landing.Grade);
            Assert.AreEqual(0f, Mathf.DeltaAngle(0f, Yaw()), 2f, "square again");
            Assert.AreEqual(0f, _tricks.SwayRoll);
            Assert.IsFalse(_physics.RidingSwitch);
        }

        [UnityTest]
        public IEnumerator ATree_IsOnlyBrushed_InTheAirOnEasy([Values(Difficulty.Easy, Difficulty.Normal)] Difficulty difficulty, [Values(true, false)] bool inTheAir)
        {
            Slope(0f);
            yield return Ready(new Vector3(0f, 0.05f, 0f), difficulty, 80f);
            yield return Frames(36);    // well over half a second of plain riding behind them
            _physics.SetSpeedAfterRecovery(80f);

            GameObject trunk = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            _made.Add(trunk);
            trunk.name = "Tree";
            trunk.tag = "Tree";
            trunk.transform.localScale = new Vector3(1f, 6f, 1f);
            Vector3 from = _rider.transform.position;
            trunk.transform.position = new Vector3(from.x, from.y, from.z + 6f);
            Physics.SyncTransforms();
            if (inTheAir) _physics.ApplyJumpForce(6f);

            float past = trunk.transform.position.z + 1.5f;
            yield return Until(() => _crash.IsDown || _rider.transform.position.z > past, 2f);

            if (difficulty == Difficulty.Easy && inTheAir)
            {
                Assert.AreEqual(1, _grazes, "a graze");
                Assert.Greater(_rider.transform.position.z, past, "and past it, not hung on it");
                yield return Until(() => _physics.IsGrounded, 2f);
                yield return Frames(30);
                Assert.IsFalse(_crash.IsDown, "no wipeout on the way down either");
                Assert.Greater(_physics.CurrentSpeedKmh, 40f, "still riding");
            }
            else
            {
                Assert.IsTrue(_crash.IsDown, "a wipeout");
            }
        }

        [UnityTest]
        public IEnumerator OnEasy_ACarInTheAir_BrushesPast_AndOnTheSnowKnocksDown()
        {
            Slope(0f);
            yield return Ready(new Vector3(0f, 0.05f, 0f), Difficulty.Easy, 60f);

            _physics.ApplyJumpForce(8f);
            yield return Frames(10);
            Assert.IsFalse(_crash.Knockdown(_rider.transform.position + Vector3.forward, 70f), "only a graze");
            Assert.AreEqual(1, _grazes);
            Assert.IsFalse(_crash.IsDown);

            yield return Until(() => _physics.IsGrounded, 2f);
            yield return Frames(6);
            Assert.IsFalse(_crash.Knockdown(_rider.transform.position + Vector3.forward, 70f), "nor a tenth of a second after the landing");

            yield return Frames(60);
            Assert.IsTrue(_physics.IsGrounded, "riding");
            Assert.IsTrue(_crash.Knockdown(_rider.transform.position + Vector3.forward, 70f), "over the snow a car still knocks the rider down");
        }

        #region The arena and the rider

        // A long wide slope falling grade a metre toward +Z, its top through the origin
        private void Slope(float grade)
        {
            GameObject slope = GameObject.CreatePrimitive(PrimitiveType.Cube);
            _made.Add(slope);
            slope.name = "Slope";
            Quaternion tilt = Quaternion.Euler(Mathf.Atan(grade) * Mathf.Rad2Deg, 0f, 0f);
            slope.transform.rotation = tilt;
            slope.transform.position = tilt * new Vector3(0f, -0.5f, 150f);
            slope.transform.localScale = new Vector3(120f, 1f, 400f);
        }

        // The feet over the slope
        private float Over(float grade)
        {
            Vector3 feet = _rider.transform.position;
            return feet.y + grade * feet.z;
        }

        private float Yaw() => _rider.transform.eulerAngles.y;

        private IEnumerator Tap()
        {
            Press(_keyboard.spaceKey, queueEventOnly: true);
            yield return Frames(3);
            Release(_keyboard.spaceKey, queueEventOnly: true);
        }

        /// <summary>The rider at feet, facing +Z, the run started on a difficulty, settled and off at kmh. What the rider raises is counted from here.</summary>
        private IEnumerator Ready(Vector3 feet, Difficulty difficulty, float kmh)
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
            _jump = _rider.AddComponent<JumpController>();
            _crash = _rider.AddComponent<CrashHandler>();
            _tricks = _rider.AddComponent<TrickController>();
            _grind = _rider.AddComponent<RailGrindController>();
            _rider.AddComponent<PlayerController>();

            _rider.SetActive(true);
            _manager.SetPlayerReference(_rider.transform);
            Physics.SyncTransforms();
            yield return null;

            _manager.StartRun(GameMode.Standard, difficulty);
            yield return Frames(3);
            yield return Until(() => _physics.IsGrounded, 1f);
            _physics.SetSpeedAfterRecovery(kmh);
            yield return Frames(2);

            _jump.OnJump += airtime => _jumps++;
            _jump.OnChargeFull += () => _full++;
            _crash.OnGraze += () => _grazes++;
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
