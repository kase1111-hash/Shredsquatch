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
    /// The deep carve and the pull (CarveRules) on a rider put together in code, with a simulated
    /// keyboard and gamepad. A bumper held keeps a deep carve that arcs on with the stick let go and
    /// leans past a plain carve; let go, the turn stops within a few degrees and the board comes up; a
    /// short counter-steer stays in, a held one gets out; the other bumper switches edge at once; a bumper held through a landing does
    /// not latch; braking ends it. A second of hard steer keeps the board turning once the stick
    /// is let go. On bare glacier ice none of it happens. Every frame is 1/60 s of game time.
    /// </summary>
    [TestFixture]
    public class DeepCarveTests : InputTestFixture
    {
        private const float Frame = 1f / 60f;
        private const float StartKmh = 70f;

        private readonly List<GameObject> _made = new List<GameObject>();
        private Keyboard _keyboard;
        private Gamepad _pad;
        private float _savedCaptureDeltaTime;

        private GameObject _managerObject;
        private GameManager _manager;
        private GameObject _rider;
        private PlayerInput _input;
        private SnowboardPhysics _physics;

        [SetUp]
        public override void Setup()
        {
            base.Setup();

            InputClock.PastPlayModeEntry(this);     // or a press can vanish (InputClock)

            _keyboard = InputSystem.AddDevice<Keyboard>();
            _pad = InputSystem.AddDevice<Gamepad>();
            ControlScheme.SetTouch(false);

            _savedCaptureDeltaTime = Time.captureDeltaTime;
            Time.captureDeltaTime = Frame;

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
        public IEnumerator TheRightBumper_CarvesAnArc_WithTheStickLetGo()
        {
            yield return RideOnTheDeck();

            float before = Yaw();
            Press(_pad.rightShoulder, queueEventOnly: true);
            yield return Frames(30);   // about 0.5 s from the press, the stick let go throughout

            float turned = Mathf.DeltaAngle(before, Yaw());
            Assert.IsTrue(_physics.DeepCarving, "a bumper held on the snow keeps a deep carve");
            Assert.AreEqual(1, _physics.DeepCarveSide, "the right bumper carves right");
            Assert.That(turned, Is.InRange(30f, 60f),
                "half a second of a 12 m arc at 60-70 km/h turns the board about 40 degrees with no stick");

            yield return Frames(18);
            Assert.IsTrue(_physics.DeepCarving, "still carving with the stick let go");
            Assert.Greater(_physics.LeanAngle, Constants.Carving.CarveMaxAngle, "leaning past a plain carve's 44 degrees");
            Assert.Greater(_physics.CarveDepth, 0.95f, "fully set on the edge");
            Release(_pad.rightShoulder, queueEventOnly: true);
        }

        [UnityTest]
        public IEnumerator LettingGoOfTheBumper_StopsTheTurn()
        {
            yield return RideOnTheDeck();
            _rider.transform.rotation = Quaternion.Euler(0f, -50f, 0f);
            int ends = 0;
            _physics.OnDeepCarveEnd += _ => ends++;

            Press(_pad.rightShoulder, queueEventOnly: true);
            yield return Frames(24);   // 0.4 s
            Assert.IsTrue(_physics.DeepCarving, "held");

            Release(_pad.rightShoulder, queueEventOnly: true);
            yield return Until(() => !_physics.DeepCarving, 3 * Frame);
            Assert.IsFalse(_physics.DeepCarving, "let go, it ends at once");
            Assert.AreEqual(CarveEnd.Released, _physics.LastCarveEnd);
            float at = Yaw();
            yield return Frames(15);   // 0.25 s
            Assert.Less(Mathf.DeltaAngle(at, Yaw()), 9f, "the turn stops within a few degrees");
            Assert.AreEqual(0f, _physics.CarveDepth, 0f);
            Assert.Less(_physics.LeanAngle, 12f, "and the board is up off its edge");
            Assert.AreEqual(1, ends, "said once");
        }

        [UnityTest]
        public IEnumerator ATapOfTheBumper_IsASmallFlick()
        {
            yield return RideOnTheDeck();
            float before = Yaw();
            yield return Tap(_keyboard[Key.E]);
            yield return Frames(40);
            Assert.IsFalse(_physics.DeepCarving);
            Assert.That(Mathf.DeltaAngle(before, Yaw()), Is.InRange(4f, 16f), "a few degrees to the right, no more");
        }

        [UnityTest]
        public IEnumerator ABriefCounterSteer_StaysIn_AHeldOneGetsOut()
        {
            yield return RideOnTheDeck();

            Press(_pad.rightShoulder, queueEventOnly: true);
            yield return Frames(12);
            Assert.IsTrue(_physics.DeepCarving, "carving");

            Set(_pad.leftStick, new Vector2(-1f, 0f), queueEventOnly: true);
            yield return Frames(5);   // 0.08 s, half what it takes
            Set(_pad.leftStick, Vector2.zero, queueEventOnly: true);
            yield return Frames(3);
            Assert.IsTrue(_physics.DeepCarving, "a brief counter-steer stays in the carve");

            Set(_pad.leftStick, new Vector2(-1f, 0f), queueEventOnly: true);
            yield return Frames(14);   // 0.23 s, past CarveRules.ExitHold
            Assert.IsFalse(_physics.DeepCarving, "a counter-steer held 0.15 s gets out with the bumper still down");
            Assert.AreEqual(CarveEnd.CounterSteer, _physics.LastCarveEnd);

            yield return Until(() => _physics.CarveDepth <= 0f, 0.4f);
            Assert.AreEqual(0f, _physics.CarveDepth, 0f, "the arc runs out");
            Set(_pad.leftStick, Vector2.zero, queueEventOnly: true);
            Release(_pad.rightShoulder, queueEventOnly: true);
        }

        [UnityTest]
        public IEnumerator TheOtherBumper_SwitchesEdge()
        {
            yield return RideOnTheDeck();
            _rider.transform.rotation = Quaternion.Euler(0f, -30f, 0f);

            Press(_pad.rightShoulder, queueEventOnly: true);
            yield return Frames(18);
            Assert.AreEqual(1, _physics.DeepCarveSide, "carving right");

            Press(_pad.leftShoulder, queueEventOnly: true);
            yield return Until(() => _physics.DeepCarveSide == -1, 3 * Frame);
            Assert.AreEqual(-1, _physics.DeepCarveSide, "the left bumper puts the board on its left edge at once");
            Assert.IsTrue(_physics.DeepCarving);

            float before = Yaw();
            yield return Frames(2);
            Assert.Less(Mathf.DeltaAngle(before, Yaw()), 0f, "and it turns left straight away");
            Release(_pad.rightShoulder, queueEventOnly: true);
            yield return Frames(6);
            Assert.AreEqual(-1, _physics.DeepCarveSide, "the first bumper let go changes nothing: the left one is held");
            Release(_pad.leftShoulder, queueEventOnly: true);
        }

        [UnityTest]
        public IEnumerator ABumperHeldThroughALanding_DoesNotLatch()
        {
            yield return RideOnTheDeck();

            _physics.ApplyJumpForce(6f);
            yield return Until(() => !_physics.IsGrounded, 0.2f);
            Assert.IsFalse(_physics.IsGrounded, "in the air");

            // Pressed in the air (a rodeo's bumper) and held on through the landing
            Press(_keyboard[Key.Q], queueEventOnly: true);
            yield return Until(() => _physics.IsGrounded, 2f);
            Assert.IsTrue(_physics.IsGrounded, "back on the deck");
            yield return Frames(20);

            Assert.IsFalse(_physics.DeepCarving, "a bumper still held at touchdown does not latch: only a fresh press does");
            Assert.That(_physics.LastCarveEnd, Is.EqualTo(CarveEnd.None).Or.EqualTo(CarveEnd.Air));
            Release(_keyboard[Key.Q], queueEventOnly: true);
        }

        [UnityTest]
        public IEnumerator Braking_EndsIt()
        {
            yield return RideOnTheDeck();

            Press(_keyboard[Key.E], queueEventOnly: true);
            yield return Frames(8);
            Assert.IsTrue(_physics.DeepCarving, "E held carves right");

            Press(_keyboard.sKey, queueEventOnly: true);
            yield return Until(() => _input.IsBraking, 3 * Frame);
            Assert.IsTrue(_input.IsBraking);
            Assert.IsFalse(_physics.DeepCarving, "the brake lets go on the frame it is read");
            Assert.AreEqual(CarveEnd.Brake, _physics.LastCarveEnd);
            Release(_keyboard.sKey, queueEventOnly: true);
            Release(_keyboard[Key.E], queueEventOnly: true);
        }

        [UnityTest]
        public IEnumerator ThePull_KeepsTurning_AfterHardSteer()
        {
            yield return RideOnTheDeck();
            _rider.transform.rotation = Quaternion.Euler(0f, -60f, 0f);   // room to turn right without the heading limit

            Press(_keyboard.dKey, queueEventOnly: true);
            yield return Frames(66);   // 1.1 s of full steer
            float pull = _physics.CarvePull;
            float atRelease = Yaw();
            Release(_keyboard.dKey, queueEventOnly: true);
            yield return Frames(18);   // 0.3 s

            Assert.GreaterOrEqual(pull, 19f, "a second of hard steer stores about 20 degrees of pull");
            Assert.IsFalse(_physics.DeepCarving, "the pull is not a deep carve");
            Assert.GreaterOrEqual(Mathf.DeltaAngle(atRelease, Yaw()), 3f, "let go, the board keeps turning the way it was steered");
        }

        [UnityTest]
        public IEnumerator BareIce_NoLatch_NoPull()
        {
            // A stretch of bare glacier ice with no crevasse on the rider's line
            const int seed = 3;
            var settings = new TerrainFeatureSettings();
            double iceZ = double.NaN;
            var crevasses = new List<Crevasse>();
            double from = GlacierLayout.FieldStart(0);
            for (double z = from; z < GlacierLayout.FieldEnd(seed, 0) - 80.0; z += 20.0)
            {
                bool bare = true;
                for (double dz = 0.0; dz <= 80.0; dz += 5.0)
                {
                    if (GlacierLayout.IceAmount(seed, settings, 0.0, z + dz) < 0.999) { bare = false; break; }
                }
                if (!bare) continue;
                crevasses.Clear();
                if (GlacierLayout.CrevassesInRect(seed, settings, -40.0, z - 10.0, 40.0, z + 90.0, crevasses) > 0) continue;
                iceZ = z;
                break;
            }
            if (double.IsNaN(iceZ)) Assert.Inconclusive("seed 3 has no 80 m of crevasse-free bare ice in the first glacier");

            Rider(new Vector3(0f, 0f, (float)iceZ));
            var terrainObject = new GameObject("TerrainGenerator");
            _made.Add(terrainObject);
            var terrain = terrainObject.AddComponent<TerrainGenerator>();
            terrain.SetSeed(seed);
            terrain.SetPlayerReference(_rider.transform);
            terrain.GenerateInitialChunks();
            Assert.IsTrue(terrain.TryGetSurfaceHeight(0f, (float)iceZ, out float ground), "the ice should be on loaded snow");
            _rider.transform.position = new Vector3(0f, ground + 0.05f, (float)iceZ);
            _rider.transform.rotation = Quaternion.Euler(0f, -40f, 0f);
            yield return SetOff();
            _physics.SetTerrain(terrain);
            _physics.ApplyBoost(StartKmh / 3.6f);
            yield return Frames(10);
            Assert.IsTrue(_physics.IsGrounded, "on the ice");
            Assert.Less(_physics.Grip, 1f, "the glacier's ice underfoot");

            yield return Tap(_pad.rightShoulder);
            yield return Frames(5);
            Assert.IsFalse(_physics.DeepCarving, "bare ice will not hold a deep carve");
            Assert.AreEqual(0f, _physics.CarveDepth, 0f);

            Press(_keyboard.dKey, queueEventOnly: true);
            yield return Frames(15);
            float before = Yaw();
            yield return Frames(15);
            float rate = Mathf.DeltaAngle(before, Yaw()) / (15 * Frame);
            Assert.AreEqual(IceGrip.Turn(100f, _physics.Grip), rate, 1f, "on ice the board turns at the old, lazier rate");
            Release(_keyboard.dKey, queueEventOnly: true);
            yield return Frames(2);
            Assert.AreEqual(0f, _physics.CarvePull, 0f, "and stores no pull");
        }

        #region The arena and the rider

        /// <summary>One wide level deck round the origin, its top at y 0 (not the mountain's snow).</summary>
        private void WideDeck()
        {
            GameObject deck = GameObject.CreatePrimitive(PrimitiveType.Cube);
            _made.Add(deck);
            deck.name = "WideDeck";
            deck.transform.position = new Vector3(0f, -0.5f, 0f);
            deck.transform.localScale = new Vector3(120f, 1f, 120f);
        }

        /// <summary>The rider on the wide deck, set off, at StartKmh and settled for 10 frames.</summary>
        private IEnumerator RideOnTheDeck()
        {
            WideDeck();
            Rider(new Vector3(0f, 0.05f, 0f));
            yield return SetOff();
            _physics.ApplyBoost(StartKmh / 3.6f);
            yield return Frames(10);
            Assert.IsTrue(_physics.IsGrounded, "the rider should be riding the deck");
            Assert.Greater(_physics.CurrentSpeedKmh, 40f, "and moving well over the deep carve's 20 km/h");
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
            _input = _rider.AddComponent<PlayerInput>();
            _physics = _rider.AddComponent<SnowboardPhysics>();
            _rider.AddComponent<JumpController>();
            _rider.AddComponent<CrashHandler>();
            _rider.AddComponent<TrickController>();
            _rider.AddComponent<RailGrindController>();
            _rider.AddComponent<PlayerController>();
        }

        /// <summary>Wakes the rider where they were put, lets every part run its Start and starts the run.</summary>
        private IEnumerator SetOff()
        {
            _rider.SetActive(true);
            _manager.SetPlayerReference(_rider.transform);
            Physics.SyncTransforms();
            yield return null;

            _manager.StartRun(GameMode.Standard);
            yield return Frames(3);
        }

        /// <summary>A button pressed for two frames and let go: one fresh press.</summary>
        private IEnumerator Tap(UnityEngine.InputSystem.Controls.ButtonControl button)
        {
            Press(button, queueEventOnly: true);
            yield return Frames(2);
            Release(button, queueEventOnly: true);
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

        /// <summary>The rider's heading in degrees, -180 to 180 (0: straight downhill).</summary>
        private float Yaw() => Mathf.DeltaAngle(0f, _rider.transform.eulerAngles.y);

        #endregion
    }
}
