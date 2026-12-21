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
    /// Any air is trick air, and a rider gets up on open snow (decisions 3 and 6), with a rider put
    /// together in code on a simulated keyboard and mouse. Off the end of a deck a steer pressed in
    /// the air spins the rider, and the landing pays the tier the air met and rides away switch. In
    /// the air the steer spins once a steer held from the take-off has been let go. Mouse X looks
    /// round on the snow and spins in the air. A rider who wipes out beside a rock, or stands on
    /// something that is not snow, is put down on open snow downhill or beside them, never uphill,
    /// and a wipeout's slide that would end beside a rock is steered onto open snow. Nitro lifts the
    /// top speed at once and lets it down by 10 km/h a second. A wipeout in the air pays nothing.
    /// Every frame is 1/60 s of game time.
    /// </summary>
    [TestFixture]
    public class AirAndRecoveryTests : InputTestFixture
    {
        private const float Frame = 1f / 60f;
        private const float StartZ = 40f;   // where the rider stands on the bare mountain

        private readonly List<GameObject> _made = new List<GameObject>();
        private Keyboard _keyboard;
        private Mouse _mouse;
        private float _savedCaptureDeltaTime;

        private GameObject _managerObject;
        private GameManager _manager;
        private GameObject _rider;
        private PlayerInput _input;
        private SnowboardPhysics _physics;
        private JumpController _jump;
        private CrashHandler _crash;
        private TrickController _tricks;
        private PlayerController _player;

        // What the rider raised once the run had started and the board had settled
        private int _tricksPaid;
        private string _trickName;
        private int _trickPoints;
        private int _jumps;
        private int _lands;
        private Vector3 _landFeet;
        private int _switchChanges;
        private bool _switchedTo;
        private int _headingCorrections;
        private float _headingDelta;
        private int _motionResets;
        private int _landings;                 // TrickController.OnLanded
        private LandingResult _landing;

        [SetUp]
        public override void Setup()
        {
            base.Setup();

            InputClock.PastPlayModeEntry(this);     // or a press can vanish (InputClock)

            _keyboard = InputSystem.AddDevice<Keyboard>();
            _mouse = InputSystem.AddDevice<Mouse>();
            ControlScheme.SetTouch(false);

            _savedCaptureDeltaTime = Time.captureDeltaTime;
            Time.captureDeltaTime = Frame;

            _tricksPaid = 0;
            _trickName = null;
            _trickPoints = 0;
            _jumps = 0;
            _lands = 0;
            _landFeet = Vector3.zero;
            _switchChanges = 0;
            _switchedTo = false;
            _headingCorrections = 0;
            _headingDelta = 0f;
            _motionResets = 0;
            _landings = 0;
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
        public IEnumerator AnyAir_SpinsAndPaysTheTierItMet_AndLandsSwitch()
        {
            // Off the end of the upper deck the board drops 5 m onto the lower one: no jump, no lip, no snow.
            // About 0.68 s of air: the steer (D), pressed once the air has begun so the take-off guard
            // does not hold it, turns the rider at the carve rate until the air has lasted
            // SpinRules.SteerAirGrace (0.2 s), then spins at full speed, 170-188 degrees in all.
            Deck("UpperDeck", -10f, 10f, -40f, 20f, 5f);
            Deck("LowerDeck", -10f, 10f, 20f, 120f, 0f);
            Rider(new Vector3(0f, 5.05f, 0f));
            yield return SetOff();
            _physics.ApplyBoost(15f);

            yield return Until(() => _tricks.IsAirborne, 3f);
            Assert.IsTrue(_tricks.IsAirborne, "rolling off the deck should be trick air once it has lasted the grace");
            Press(_keyboard.dKey, queueEventOnly: true);
            yield return Until(() => _physics.IsGrounded, 2f);
            Release(_keyboard.dKey, queueEventOnly: true);
            Assert.IsTrue(_physics.IsGrounded, "the board should come down on the lower deck");
            yield return Frames(3);

            Assert.AreEqual(1, _lands, "one landing");
            Assert.That(_landFeet.z, Is.InRange(20f, 120f), "the board lands on the lower deck");
            Assert.LessOrEqual(_landFeet.y, 0.4f, "down when the board meets the deck, not a metre over it");
            Assert.AreEqual(1, _tricksPaid, "the drop pays once");
            Assert.AreEqual("180", _trickName, "about 180 degrees with about 0.68 s of air is a 180");
            Assert.Greater(_trickPoints, 0);
            Assert.AreEqual(0, _jumps, "no jump and no lip: no OnJump, so no BasicJump either");
            Assert.IsTrue(_physics.RidingSwitch, "a half turn lands switch");
            Assert.AreEqual(1, _switchChanges, "the switch changes once");
            Assert.IsTrue(_switchedTo, "to switch");
            Assert.AreEqual(1, _headingCorrections, "the landing turns the heading round once");
            Assert.Greater(Mathf.Abs(_headingDelta), 90f, "by about a half turn");
            Assert.AreEqual(1, _landings, "one landing judged");
            Assert.That(_landing.Grade, Is.EqualTo(LandingGrade.Stomp).Or.EqualTo(LandingGrade.Clean), "landed square to the way of travel, switch");
        }

        [UnityTest]
        public IEnumerator AShortFreeAir_SteersAtTheCarveRate_AndTheMouseStillLooks()
        {
            // The same 0.68 s roll off the upper deck: a free air, like a long mogul hop
            Deck("UpperDeck", -10f, 10f, -40f, 20f, 5f);
            Deck("LowerDeck", -10f, 10f, 20f, 120f, 0f);
            Rider(new Vector3(0f, 5.05f, 0f));
            yield return SetOff();
            _physics.ApplyBoost(15f);

            yield return Until(() => _tricks.IsAirborne, 3f);
            Assert.IsTrue(_tricks.IsAirborne, "rolling off the deck is trick air");
            Assert.IsFalse(_physics.Launched, "with no jump and no lip");
            Press(_keyboard.dKey, queueEventOnly: true);
            Set(_mouse.delta, new Vector2(10f, 0f), queueEventOnly: true);
            yield return null;

            Assert.Less(_physics.AirTime, SpinRules.SteerAirGrace, "still a short air");
            Assert.IsFalse(_tricks.FullSpinAir, "a short free air is not a full spin air");
            Assert.AreEqual(SpinRules.HopSteerShare, _tricks.SpinRate, 1e-4f, "the steer turns the rider at the carve rate");
            Assert.IsFalse(_input.MouseSpinning, "the mouse does not spin in a short free air");
            Assert.AreNotEqual(0f, _input.MouseLook.x, "it looks round");

            yield return Until(() => _physics.AirTime >= SpinRules.SteerAirGrace, 1f);
            yield return null;
            if (!_physics.IsGrounded)
            {
                Assert.IsTrue(_tricks.FullSpinAir, "past a fifth of a second it is");
                Assert.AreEqual(1f, _tricks.SpinRate, 1e-4f, "and the steer spins at full speed");
            }
            Release(_keyboard.dKey, queueEventOnly: true);
            yield return Until(() => _physics.IsGrounded, 2f);
            Assert.IsTrue(_physics.IsGrounded, "the board comes down on the lower deck");
        }

        [UnityTest]
        public IEnumerator AnyAir_SteerSpins_ButNotIfHeldFromTakeOff()
        {
            // Wide, so a held D turns the rider on the spot rather than steering them off the side
            WideDeck();
            Rider(new Vector3(0f, 0.05f, 0f));
            yield return SetOff();

            Press(_keyboard.dKey, queueEventOnly: true);
            yield return Frames(5);
            Assert.AreEqual(1f, _input.SteerInput, 1e-4f, "D steers right");

            // 10 m/s up at gravity 20: about 0.97 s of air, and a launch is trick air at once
            float takeOff = Yaw();
            _physics.ApplyJumpForce(10f);

            for (int i = 0; i < 15; i++)
            {
                yield return null;
                Assert.IsTrue(_tricks.IsAirborne, "a launch is trick air at once");
                Assert.AreEqual(0f, _tricks.SpinRate, 1e-6f, "a steer held from the take-off does not spin");
                Assert.AreEqual(0f, Mathf.DeltaAngle(takeOff, Yaw()), 1e-3f, "nor does the steer turn the rider in the air");
            }

            Release(_keyboard.dKey, queueEventOnly: true);
            yield return Frames(15);
            Assert.AreEqual(0f, _tricks.SpinRate, 1e-6f, "let go: no spin");

            Press(_keyboard.dKey, queueEventOnly: true);
            yield return null;
            Assert.AreEqual(1f, _tricks.SpinRate, 1e-4f, "pressed again in the air, the steer spins at once (the keys are not smoothed)");

            yield return Frames(11);
            Assert.IsFalse(_physics.IsGrounded, "still in the air at 0.7 s");
            Assert.GreaterOrEqual(Mathf.Abs(Mathf.DeltaAngle(takeOff, Yaw())), 50f, "0.2 s of a full-speed spin turns the rider about 72 degrees");
            Release(_keyboard.dKey, queueEventOnly: true);
        }

        [UnityTest]
        public IEnumerator MouseX_LooksOnTheGround_SpinsInTheAir()
        {
            WideDeck();
            Rider(new Vector3(0f, 0.05f, 0f));
            yield return SetOff();

            for (int i = 0; i < 5; i++)
            {
                Set(_mouse.delta, new Vector2(10f, 0f), queueEventOnly: true);
                yield return null;
                Assert.IsFalse(_input.MouseSpinning, "on the snow the mouse does not spin");
                Assert.AreEqual(0f, _input.SpinInput, 1e-6f, "moving the mouse on the snow is never a spin");
                Assert.AreNotEqual(0f, _input.MouseLook.x, "on the snow mouse X looks round");
            }

            // About 0.54 s of air; the launch starts a free air
            _physics.ApplyJumpForce(6f);
            yield return Until(() => _tricks.IsAirborne, 0.2f);
            Assert.IsTrue(_tricks.IsAirborne, "a launch starts a free air");

            float before = Yaw();
            for (int i = 0; i < 5; i++)
            {
                Set(_mouse.delta, new Vector2(10f, 0f), queueEventOnly: true);
                yield return null;
                Assert.IsTrue(_input.MouseSpinning, "in the air mouse X spins the rider");
                Assert.AreEqual(0f, _input.MouseLook.x, 1e-6f, "and does not also turn the view");
                Assert.AreEqual(0.5f, _input.SpinInput, 1e-3f, "10 px in 1/60 s is 600 px a second: half of full speed");
            }
            Assert.IsFalse(_physics.IsGrounded, "still in the air");
            Assert.Greater(Mathf.Abs(Mathf.DeltaAngle(before, Yaw())), 5f, "the rider turns (about 15 degrees)");
        }

        [UnityTest]
        public IEnumerator GettingUpBesideARock_StandsOnOpenSnow_NotUphill()
        {
            Rider(new Vector3(0f, 0f, StartZ));
            float ground = Mountain();

            // A rock beside the rider: its near face 0.8 m off on +x, well inside the 1.5 m a rider needs round them
            GameObject rock = GameObject.CreatePrimitive(PrimitiveType.Cube);
            _made.Add(rock);
            rock.name = "Rock";
            rock.tag = "Rock";
            rock.transform.localScale = new Vector3(2f, 2f, 2f);
            rock.transform.position = new Vector3(1.8f, ground + 1f, StartZ);
            Collider rockCollider = rock.GetComponent<Collider>();

            yield return SetOff();
            Assert.IsTrue(_physics.IsGrounded && _physics.GroundIsTerrain, "the rider stands on the mountain's snow");
            Vector3 down = _rider.transform.position;
            Assert.IsTrue(_crash.Knockdown(down - _rider.transform.forward, 60f), "the knockdown should take");

            // 60 km/h keeps the rider down 1.171 s (WipeoutRules.DownSeconds): the tumble slides on 2.9 m
            // down the slope, past the rock, and the get-up starts where it stopped
            yield return Until(() => !_crash.IsInRagdoll, 1.6f);
            Assert.IsFalse(_crash.IsInRagdoll, "the wipeout should end");
            Assert.AreEqual(0, _motionResets, "getting up elsewhere is not a motion reset, which would end the get-up");
            Assert.IsTrue(_crash.IsRecovering, "the get-up carries on");
            float getUpStarted = Time.time;

            Vector3 feet = _rider.transform.position;
            Vector3 probe = feet + Vector3.up;
            Assert.GreaterOrEqual(Vector3.Distance(rockCollider.ClosestPoint(probe), probe), 1.5f, "room round the rider: 1.5 m clear of the rock");
            Assert.GreaterOrEqual(feet.z, down.z - 0.01f, "never put down uphill of where they went down");

            yield return Until(() => !_crash.IsRecovering, 1.2f);
            Assert.IsFalse(_crash.IsRecovering, "the get-up should end");
            Assert.AreEqual(WipeoutRules.GetUpSeconds, Time.time - getUpStarted, 2.5f * Frame, "the get-up takes 0.7 s");
            Assert.AreEqual(0f, Yaw(), 1e-3f, "facing straight downhill");
            Assert.IsFalse(_physics.MovementLocked, "the controls come back after the get-up");
            Assert.AreEqual(Constants.Speed.CrashRestart, _physics.CurrentSpeedKmh, 0.5f, "off again at the crash restart speed");
            Assert.IsTrue(_physics.GroundIsTerrain, "on the mountain's own snow");
            Assert.AreEqual(0, _motionResets);
        }

        [UnityTest]
        public IEnumerator ASlowHeadOnTree_IsSlidPast_WithNothingPressed()
        {
            Rider(new Vector3(0f, 0f, StartZ));
            float ground = Mountain();
            yield return SetOff();

            GameObject trunk = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            _made.Add(trunk);
            trunk.name = "Tree";
            trunk.tag = "Tree";
            trunk.transform.localScale = new Vector3(1f, 4f, 1f);
            Vector3 from = _rider.transform.position;
            trunk.transform.position = new Vector3(from.x, ground, from.z + 5f);
            Physics.SyncTransforms();
            _physics.ApplyBoost(30f / 3.6f - _physics.CurrentSpeed);

            bool touched = false;
            _crash.OnGraze += () => touched = true;
            yield return Until(() => touched, 2f);
            Assert.IsTrue(touched, "the rider should reach the trunk");
            float reached = Time.time;

            yield return Until(() => _rider.transform.position.z > trunk.transform.position.z + 1f, 3f);
            Assert.Greater(_rider.transform.position.z, trunk.transform.position.z + 1f, "past the trunk, not standing against it");
            Assert.Less(Time.time - reached, 2f, "and soon");
            Assert.IsFalse(_crash.IsInRagdoll, "too slow for a wipeout");
            Assert.Greater(_physics.CurrentSpeedKmh, 10f, "still riding");
        }

        [UnityTest]
        public IEnumerator ASlideThatWouldEndBesideARock_IsSteeredOntoOpenSnow()
        {
            Rider(new Vector3(0f, 0f, StartZ));
            Mountain();

            // A knockdown from behind at 60 km/h slides the body 2.9 m on, to about (0, 42.9): a rock sits
            // 0.6 m to the right of that spot, well inside the 1.5 m a rider needs round them
            const float SlideEndZ = StartZ + 2.9f;
            Assert.IsTrue(Physics.Raycast(new Vector3(1.6f, 500f, SlideEndZ), Vector3.down, out RaycastHit snow, 1000f),
                "the snow under the rock");
            GameObject rock = GameObject.CreatePrimitive(PrimitiveType.Cube);
            _made.Add(rock);
            rock.name = "Rock";
            rock.tag = "Rock";
            rock.transform.localScale = new Vector3(2f, 2f, 2f);
            rock.transform.position = new Vector3(1.6f, snow.point.y + 1f, SlideEndZ);
            Collider rockCollider = rock.GetComponent<Collider>();

            yield return SetOff();
            Vector3 down = _rider.transform.position;
            Vector3 stoppedAt = Vector3.zero;
            int stops = 0;
            _crash.OnSlideStopped += (position, direction) =>
            {
                stops++;
                stoppedAt = position;
            };
            Assert.IsTrue(_crash.Knockdown(down - _rider.transform.forward, 60f), "the knockdown should take");

            // Steered by position: never a jump of more than a frame at the 18 m/s cap
            Vector3 last = _rider.transform.position;
            float longestStep = 0f;
            float until = Time.time + 1.6f;
            while (_crash.IsInRagdoll && Time.time < until)
            {
                yield return null;
                Vector3 now = _rider.transform.position;
                longestStep = Mathf.Max(longestStep, new Vector2(now.x - last.x, now.z - last.z).magnitude);
                last = now;
            }

            Assert.IsFalse(_crash.IsInRagdoll, "the wipeout should end");
            Assert.AreEqual(1, stops, "the slide stops once");
            Assert.Less(longestStep, 0.35f, "the body slides there, it is not put there");
            Assert.AreEqual(0, _motionResets, "no snap");

            Vector3 feet = _rider.transform.position;
            Vector3 probe = feet + Vector3.up;
            Assert.GreaterOrEqual(Vector3.Distance(rockCollider.ClosestPoint(probe), probe), 1.5f, "the slide ends on open snow");
            Assert.AreEqual(-1f, feet.x, 0.6f, "steered left, away from the rock");
            Assert.AreEqual(StartZ + 4.6f, feet.z, 0.6f, "and a little further down");
            Assert.Less(new Vector2(feet.x - stoppedAt.x, feet.z - stoppedAt.z).magnitude, 0.05f,
                "getting up where the slide stopped: it already ended on open snow");
        }

        [UnityTest]
        public IEnumerator HeldUpOnSomethingThatIsNotSnow_SlidesOffOntoTheSnow()
        {
            Rider(new Vector3(0f, 0f, StartZ));
            float ground = Mountain();

            // A crate on the Obstacles layer, which this board's ground ray leaves out: the rider stands on it
            // and is never grounded there
            GameObject box = GameObject.CreatePrimitive(PrimitiveType.Cube);
            _made.Add(box);
            box.name = "Crate";
            box.layer = 10;
            box.transform.localScale = new Vector3(2f, 2f, 2f);
            box.transform.position = new Vector3(0f, ground + 1f, StartZ);
            Collider boxCollider = box.GetComponent<Collider>();
            _rider.transform.position = new Vector3(0f, ground + 2.05f, StartZ);
            _physics.GroundMask = ~(1 << 10);

            yield return SetOff();
            Assert.IsFalse(_physics.IsGrounded, "the ground ray leaves the crate out");

            Vector3 last = _rider.transform.position;
            float movedAtKmh = -1f;
            float until = Time.time + 2.5f;
            while (Time.time < until && !(_physics.IsGrounded && _physics.GroundIsTerrain))
            {
                yield return null;
                Vector3 now = _rider.transform.position;
                if (movedAtKmh < 0f && new Vector2(now.x - last.x, now.z - last.z).magnitude > 1f) movedAtKmh = _physics.CurrentSpeedKmh;
                last = now;
            }

            Assert.IsTrue(_physics.IsGrounded && _physics.GroundIsTerrain, "within 2.5 s the rider is on the mountain's snow");
            Assert.AreEqual(Constants.Speed.WipeoutRecovery, movedAtKmh, 0.5f, "put down on the snow at the recovery speed");
            Vector3 probe = _rider.transform.position + Vector3.up;
            Assert.GreaterOrEqual(Vector3.Distance(boxCollider.ClosestPoint(probe), probe), 1.5f, "clear of the crate");
            Assert.AreEqual(0, _motionResets, "sliding off is not a motion reset");
        }

        [UnityTest]
        public IEnumerator Nitro_HoldsAHigherTop_ThenEasesBack()
        {
            WideDeck();
            Rider(new Vector3(0f, 0.05f, 0f));
            yield return SetOff();
            Assert.AreEqual(120f, _physics.TopSpeedKmh, 0.01f, "a level deck: the base top speed");

            _physics.SetSpeedScale(SpeedSource.Nitro, 1.4167f);
            Assert.AreEqual(170f, _physics.TopSpeedKmh, 0.5f, "a rise counts at once");
            yield return null;
            Assert.AreEqual(170f, _physics.TopSpeedKmh, 0.5f, "and holds while Nitro lasts");

            _physics.SetSpeedScale(SpeedSource.Nitro, 1f);
            yield return Frames(60);
            Assert.AreEqual(160f, _physics.TopSpeedKmh, 1f, "Nitro over: down 10 km/h in a second");
            yield return Frames(300);
            Assert.AreEqual(120f, _physics.TopSpeedKmh, 0.5f, "back at the base after 6 s");

            _physics.SetSpeedScale(SpeedSource.GoldSkis, 1.08f);
            Assert.AreEqual(129.6f, _physics.TopSpeedKmh, 0.5f, "the gold skis lift the top 8 %");
            _player.TeleportTo(new Vector3(0f, 0.05f, 10f), Quaternion.identity);
            Assert.AreEqual(129.6f, _physics.TopSpeedKmh, 0.5f, "a teleport (ResetMotion) keeps the scales");
            yield return null;
            Assert.AreEqual(129.6f, _physics.TopSpeedKmh, 0.5f, "and so does the next frame");
        }

        [UnityTest]
        public IEnumerator AWipeoutInTheAir_PaysNothing()
        {
            WideDeck();
            Rider(new Vector3(0f, 0.05f, 0f));
            yield return SetOff();

            // About 0.8 s of air; D (pressed once the air has begun, so it is not held from the take-off)
            // turns the rider, who is still in the air 35 frames (0.58 s) later
            _physics.ApplyJumpForce(8f);
            yield return Until(() => _tricks.IsAirborne, 0.2f);
            Press(_keyboard.dKey, queueEventOnly: true);
            yield return Frames(35);
            Assert.IsTrue(_tricks.IsAirborne, "still in the air");
            Assert.AreEqual(1f, _tricks.SpinRate, 1e-4f, "D spins the rider in a launched air");

            Assert.IsTrue(_crash.Knockdown(_rider.transform.position - _rider.transform.forward, 60f), "the knockdown should take in the air");
            yield return null;
            Assert.IsFalse(_tricks.IsAirborne, "a wipeout ends the air at once");
            Release(_keyboard.dKey, queueEventOnly: true);

            yield return Until(() => _physics.IsGrounded, 2f);
            Assert.IsTrue(_physics.IsGrounded, "the rider comes down on the deck");
            yield return Frames(3);
            Assert.AreEqual(0, _tricksPaid, "nothing from that air pays");
            Assert.AreEqual(0, _landings, "an air that ended in a wipeout has no landing");
        }

        #region The arena and the rider

        /// <summary>A level slab that is not the mountain's snow (no crest pops there), its top at topY.</summary>
        private void Deck(string name, float x0, float x1, float z0, float z1, float topY)
        {
            GameObject deck = GameObject.CreatePrimitive(PrimitiveType.Cube);
            _made.Add(deck);
            deck.name = name;
            deck.transform.position = new Vector3((x0 + x1) * 0.5f, topY - 0.5f, (z0 + z1) * 0.5f);
            deck.transform.localScale = new Vector3(x1 - x0, 1f, z1 - z0);
        }

        /// <summary>One wide level deck round the origin, its top at y 0.</summary>
        private void WideDeck() => Deck("WideDeck", -60f, 60f, -60f, 60f, 0f);

        /// <summary>
        /// The bare mountain (no kickers, boxes or cliffs) round the rider, who is put on its snow at
        /// StartZ, facing straight downhill. Returns the snow's height there.
        /// </summary>
        private float Mountain()
        {
            var terrainObject = new GameObject("TerrainGenerator");
            _made.Add(terrainObject);
            var terrain = terrainObject.AddComponent<TerrainGenerator>();
            terrain.Features.Enabled = false;
            terrain.SetPlayerReference(_rider.transform);
            terrain.GenerateInitialChunks();

            Assert.IsTrue(terrain.TryGetSurfaceHeight(0f, StartZ, out float ground), "the rider's spot should be on loaded snow");
            _rider.transform.position = new Vector3(0f, ground + 0.05f, StartZ);
            return ground;
        }

        /// <summary>
        /// The rider, put together on an inactive object and woken in SetOff, as the game's Instantiate
        /// wakes a rider: every part then finds the others (CrashHandler its PlayerController, PlayerInput
        /// its TrickController). Feet at feet, facing +Z (straight downhill).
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
            _jump = _rider.AddComponent<JumpController>();
            _crash = _rider.AddComponent<CrashHandler>();
            _tricks = _rider.AddComponent<TrickController>();
            _rider.AddComponent<RailGrindController>();
            _player = _rider.AddComponent<PlayerController>();
        }

        /// <summary>
        /// Wakes the rider where they were put, lets every part run its Start, starts the run (which
        /// puts the rider back there, at rest) and lets the board settle on what is under it. What the
        /// rider raises is counted from here.
        /// </summary>
        private IEnumerator SetOff()
        {
            _rider.SetActive(true);
            _manager.SetPlayerReference(_rider.transform);
            Physics.SyncTransforms();
            yield return null;

            _manager.StartRun(GameMode.Standard);
            yield return Frames(3);

            _tricks.OnTrickCompleted += (name, points) =>
            {
                _tricksPaid++;
                _trickName = name;
                _trickPoints = points;
            };
            _tricks.OnLanded += result =>
            {
                _landings++;
                _landing = result;
            };
            _jump.OnJump += airtime => _jumps++;
            _jump.OnLand += (airTime, clean) =>
            {
                _lands++;
                _landFeet = _rider.transform.position;
            };
            _physics.OnSwitchChanged += riding =>
            {
                _switchChanges++;
                _switchedTo = riding;
            };
            _physics.OnHeadingCorrected += delta =>
            {
                _headingCorrections++;
                _headingDelta = delta;
            };
            _physics.OnMotionReset += () => _motionResets++;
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
