using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;
using Shredsquatch.Core;
using Shredsquatch.Player;
using Shredsquatch.Terrain;
using Shredsquatch.Throwing;
using Shredsquatch.Toys;
using Shredsquatch.Wildlife;
using PlayerInput = Shredsquatch.Player.PlayerInput;

namespace Shredsquatch.Tests.PlayMode
{
    /// <summary>
    /// Throws with the F key from a rider riding a bare mountain built in code. A quick throw goes
    /// along the rider's travel and comes down near for a tap and far for a held one, in either view,
    /// through a glance aside and through a spin; a look turned well away throws the way the view looks, as the
    /// view is drawn in the throw's own frame; the cone picks a runner near the line (or one on
    /// the rider's tail when looking back) and leads it, but not one behind a wall; an aimed throw
    /// into the sky goes along the aim line; in first person the ball is on screen in the frame it
    /// leaves; and a look round drifts back to straight ahead once it is left alone.
    /// </summary>
    [TestFixture]
    public class ThrowAimTests : InputTestFixture
    {
        private const float StartZ = 40f;
        private const float StartBoost = 15f;           // m/s
        private const float RunnerRadius = 0.6f;
        private const float RunnerOverSnow = 0.8f;

        /// <summary>A target that runs over the snow at a set pace and counts what reaches it.</summary>
        public sealed class RunningTarget : MonoBehaviour, IShotTarget, IMovingTarget
        {
            /// <summary>Its pace across the ground, m/s (the snow under it sets its height).</summary>
            public Vector3 Velocity { get; set; }
            public bool GoesLikeABoard => false;

            public TerrainGenerator Snow;
            public int Hits;

            private void Update()
            {
                Vector3 p = transform.position + Velocity * Time.deltaTime;
                if (Snow != null && Snow.TryGetGroundHeight(p.x, p.z, out float ground)) p.y = ground + RunnerOverSnow;
                transform.position = p;
            }

            public bool OnShot(ShotInfo shot)
            {
                Hits++;
                return true;
            }
        }

        private Keyboard _keyboard;
        private Mouse _mouse;
        private readonly List<GameObject> _things = new List<GameObject>();
        private GameObject _managerObject;
        private GameObject _terrainObject;
        private GameObject _rider;
        private GameManager _manager;
        private TerrainGenerator _terrain;
        private SnowboardPhysics _physics;
        private FirstPersonCamera _view;
        private ProjectileThrower _thrower;
        private ViewProbe _probe;

        private bool _savedThirdPerson;
        private RiderSkinType _savedSkin;
        private float _savedTimeScale;
        private int _landings;
        private Vector3 _landedAt;

        [SetUp]
        public override void Setup()
        {
            base.Setup();

            InputClock.PastPlayModeEntry(this);     // or a press can vanish (InputClock)

            _keyboard = InputSystem.AddDevice<Keyboard>();
            _mouse = InputSystem.AddDevice<Mouse>();
            ControlScheme.SetTouch(false);

            _savedTimeScale = Time.timeScale;
            Time.timeScale = 1f;

            // The settings are the player's own: put them back afterwards
            _savedThirdPerson = GameSettings.ThirdPerson;
            _savedSkin = GameSettings.RiderSkin;
            GameSettings.RiderSkin = RiderSkinType.Classic;     // the classic outfit throws snowballs

            _landings = 0;
            ToyEvents.ShotLandedAt += CountLanding;
        }

        [TearDown]
        public override void TearDown()
        {
            ToyEvents.ShotLandedAt -= CountLanding;

            // Gone before the Input System is put back, so they let go of what they hold in it
            foreach (GameObject thing in _things)
            {
                if (thing != null) Object.DestroyImmediate(thing);
            }
            _things.Clear();
            if (_rider != null) Object.DestroyImmediate(_rider);
            if (_terrainObject != null) Object.DestroyImmediate(_terrainObject);
            if (_managerObject != null) Object.DestroyImmediate(_managerObject);

            GameSettings.ThirdPerson = _savedThirdPerson;
            GameSettings.RiderSkin = _savedSkin;
            Time.timeScale = _savedTimeScale;
            ControlScheme.SetTouch(false);

            // The run locked the cursor
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            base.TearDown();
        }

        private void CountLanding(ShotLanded landed)
        {
            if (_landings == 0) _landedAt = landed.Point;
            _landings++;
        }

        #region The ride

        /// <summary>
        /// A rider built as the scene builds one (the camera holder at eye height with the camera
        /// under it, RiderAnimator round them, the thrower on the root), every part in place before
        /// any of them wakes, riding the snow at a fair pace in the chosen view, the arm ready.
        /// </summary>
        private IEnumerator Ride(bool chaseView)
        {
            GameSettings.ThirdPerson = chaseView;

            _managerObject = new GameObject("GameManager");
            _manager = _managerObject.AddComponent<GameManager>();
            yield return null;

            _rider = new GameObject("Player");
            _rider.tag = "Player";
            _rider.SetActive(false);
            _rider.transform.position = new Vector3(0f, 0f, StartZ);

            _terrainObject = new GameObject("TerrainGenerator");
            _terrain = _terrainObject.AddComponent<TerrainGenerator>();
            _terrain.Features.Enabled = false;
            _terrain.SetPlayerReference(_rider.transform);
            _terrain.GenerateInitialChunks();

            Assert.IsTrue(_terrain.TryGetSurfaceHeight(0f, StartZ, out float ground), "the start should be on loaded snow");
            _rider.transform.position = new Vector3(0f, ground + 0.05f, StartZ);

            var controller = _rider.AddComponent<CharacterController>();
            controller.height = 1.8f;
            controller.radius = 0.3f;
            controller.center = new Vector3(0f, 0.9f, 0f);
            _rider.AddComponent<PlayerInput>();
            _physics = _rider.AddComponent<SnowboardPhysics>();
            _rider.AddComponent<JumpController>();
            _rider.AddComponent<CrashHandler>();
            var crevasses = _rider.AddComponent<CrevasseWatcher>();

            var holder = new GameObject("CameraHolder");
            holder.transform.SetParent(_rider.transform, false);
            holder.transform.localPosition = new Vector3(0f, 1.6f, 0f);
            var eye = new GameObject("MainCamera");
            eye.transform.SetParent(holder.transform, false);
            eye.AddComponent<Camera>();
            _view = holder.AddComponent<FirstPersonCamera>();

            _rider.AddComponent<PlayerController>();        // it adds the RiderAnimator
            _thrower = _rider.AddComponent<ProjectileThrower>();

            // Everything is in place before anything wakes: each Awake finds the others
            _rider.SetActive(true);
            crevasses.SetTerrain(_terrain);
            _manager.SetPlayerReference(_rider.transform);
            yield return null;
            yield return null;

            var probe = new GameObject("ViewProbe");
            _things.Add(probe);
            _probe = probe.AddComponent<ViewProbe>();
            _probe.Thrower = _thrower;
            _probe.View = _view.ViewCamera;
            Assert.IsNotNull(_probe.View, "the view should have its camera");

            _manager.StartRun(GameMode.Standard);
            _physics.ApplyBoost(StartBoost);

            float until = Time.time + 2f;
            while ((!_physics.IsGrounded || Flat(_physics.Velocity).magnitude < 8f) && Time.time < until) yield return null;
            Assert.IsTrue(_physics.IsGrounded, "the rider should be on the snow");
            Assert.Greater(Flat(_physics.Velocity).magnitude, 8f, "and riding at a fair pace");

            // The arm waits for any press held from the start of the run to be let go
            for (int i = 0; i < 3; i++) yield return null;
        }

        /// <summary>
        /// The mountain's own props are shot targets too: they are taken away, so the cone has only
        /// the test's runners to pick from.
        /// </summary>
        private static void ClearOtherTargets()
        {
            MonoBehaviour[] all = Object.FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None);
            foreach (MonoBehaviour behaviour in all)
            {
                if (behaviour is IShotTarget && !(behaviour is RunningTarget) && !(behaviour is RabbitActor)) behaviour.gameObject.SetActive(false);
            }
        }

        /// <summary>Hold the throw key until the throw goes by itself, fully charged. Returns the frame after it left.</summary>
        private IEnumerator Throw()
        {
            yield return ThrowHeldFor(2f);
            Assert.AreEqual(1f, _thrower.LastThrow.Strength, 1e-3f, "held, F throws at full strength");
        }

        /// <summary>A quick tap of the throw key: the shortest toss.</summary>
        private IEnumerator Tap()
        {
            yield return ThrowHeldFor(0f);
            Assert.Less(_thrower.LastThrow.Strength, 0.1f, "a tap is a light toss");
        }

        /// <summary>
        /// Hold the throw key for so many seconds (at least a frame), or until the throw goes by itself.
        /// A throw leaves in the LateUpdate of the frame that reads the key let go; this returns the
        /// frame after that.
        /// </summary>
        private IEnumerator ThrowHeldFor(float seconds)
        {
            ClearOtherTargets();
            int before = _thrower.LastThrow.Frame;

            Press(_keyboard[Key.F], queueEventOnly: true);
            yield return null;
            float until = Time.time + seconds;
            while (_thrower.LastThrow.Frame == before && Time.time < until)
            {
                ClearOtherTargets();        // the mountain goes on building while the key is held
                yield return null;
            }
            Release(_keyboard[Key.F], queueEventOnly: true);
            yield return null;
            if (_thrower.LastThrow.Frame == before) yield return null;

            Assert.AreNotEqual(before, _thrower.LastThrow.Frame, "the key should have thrown");
        }

        /// <summary>
        /// Pull the right trigger to pull and hold it there until a throw leaves (or seconds run
        /// out), then let it go and wait a frame.
        /// </summary>
        private IEnumerator PullRT(Gamepad pad, float pull, float seconds = 2f)
        {
            ClearOtherTargets();
            int before = _thrower.LastThrow.Frame;

            Set(pad.rightTrigger, pull, queueEventOnly: true);
            float until = Time.time + seconds;
            while (_thrower.LastThrow.Frame == before && Time.time < until) yield return null;

            Set(pad.rightTrigger, 0f, queueEventOnly: true);
            yield return null;
        }

        /// <summary>The probe ran after the thrower in the frame the last throw left in, so what it saw is that frame as drawn.</summary>
        private void AssertTheProbeSawTheThrow()
        {
            Assert.AreEqual(_thrower.LastThrow.Frame, _probe.Frame, "the probe should have seen the frame the throw left in");
        }

        /// <summary>A runner on the snow at feet (across the ground), going at pace.</summary>
        private RunningTarget Runner(Vector3 feet, Vector3 pace)
        {
            var go = new GameObject("Runner");
            go.layer = 0;
            if (_terrain.TryGetGroundHeight(feet.x, feet.z, out float ground)) feet.y = ground;
            go.transform.position = feet + Vector3.up * RunnerOverSnow;

            var sphere = go.AddComponent<SphereCollider>();
            sphere.radius = RunnerRadius;
            sphere.isTrigger = true;

            var runner = go.AddComponent<RunningTarget>();
            runner.Velocity = pace;
            runner.Snow = _terrain;
            _things.Add(go);
            Physics.SyncTransforms();
            return runner;
        }

        private static IEnumerator UntilHit(RunningTarget runner, float seconds)
        {
            float until = Time.time + seconds;
            while (runner.Hits == 0 && Time.time < until) yield return null;
        }

        private static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0f, v.z);

        /// <summary>How far an offset lies to the side of a flat heading, across the ground.</summary>
        private static float Across(Vector3 offset, Vector3 heading) => Mathf.Abs(offset.x * heading.z - offset.z * heading.x);

        private static float Elevation(Vector3 v) => Mathf.Atan2(v.y, Flat(v).magnitude) * Mathf.Rad2Deg;

        private Vector3 Travel() => Flat(_physics.Velocity).normalized;

        #endregion

        #region Quick throws

        [UnityTest]
        public IEnumerator AQuickThrow_GoesAlongTheRidersTravel_AndComesDownFarAhead()
        {
            yield return Ride(false);
            Assert.IsTrue(_view.CameraAtHead, "first person");
            yield return AQuickThrowGoesAlongTravel();
        }

        [UnityTest]
        public IEnumerator AQuickThrow_InTheChaseView_GoesAlongTravelToo()
        {
            yield return Ride(true);
            Assert.IsFalse(_view.CameraAtHead, "the chase view");
            yield return AQuickThrowGoesAlongTravel();
        }

        private IEnumerator AQuickThrowGoesAlongTravel()
        {
            _landings = 0;
            yield return Throw();
            Vector3 moving = Travel();

            ProjectileThrower.ThrowRecord thrown = _thrower.LastThrow;
            Assert.AreEqual(ProjectileThrower.ThrowKind.Quick, thrown.Kind);
            Assert.IsFalse(thrown.Assisted, "nothing to steer onto");
            Assert.Less(Vector3.Angle(thrown.Heading, thrown.Travel), 0.5f, "along the rider's travel");
            Assert.Less(Vector3.Angle(thrown.Travel, moving), 3f, "the way the rider is going");

            Vector3 toMark = thrown.Target - thrown.Origin;
            Assert.That(Vector3.Dot(toMark, thrown.Heading), Is.InRange(45f, 100f), "a full throw's mark is about 60 m out");
            Assert.Less(Across(toMark, thrown.Heading), 0.5f, "on the line");

            float until = Time.time + 4f;
            while (_landings == 0 && Time.time < until) yield return null;
            Assert.AreEqual(1, _landings, "it comes down");

            Vector3 toLanding = _landedAt - thrown.Origin;
            Assert.That(Vector3.Dot(toLanding, thrown.Heading), Is.InRange(30f, 130f), "down on the snow ahead, about where it was put");
            Assert.Less(Across(toLanding, thrown.Heading), 2f, "near the line");
        }

        [UnityTest]
        public IEnumerator ALookTurnedLessThanSixtyDegrees_StillThrowsAlongTravel()
        {
            yield return Ride(false);
            _view.SetLook(40f, 0f);
            yield return null;
            yield return null;

            yield return Throw();
            ProjectileThrower.ThrowRecord thrown = _thrower.LastThrow;
            Assert.AreEqual(40f, thrown.LookYaw, 1f, "the look was turned");
            Assert.IsFalse(thrown.LookedAway, "a glance aside");
            Assert.Less(Vector3.Angle(thrown.Heading, thrown.Travel), 0.5f, "still along the travel");
        }

        [UnityTest]
        public IEnumerator ALookTurnedWellAway_ThrowsTheWayTheViewLooks()
        {
            yield return Ride(false);
            _view.SetLook(150f, 0f);
            yield return null;
            yield return null;

            yield return Throw();
            AssertTheProbeSawTheThrow();
            ProjectileThrower.ThrowRecord thrown = _thrower.LastThrow;
            Assert.IsTrue(thrown.LookedAway);
            Assert.Less(Vector3.Angle(thrown.Heading, Flat(_probe.Forward)), 2f, "the way the view looks");
            Assert.Greater(Vector3.Angle(thrown.Heading, thrown.Travel), 100f, "well off the travel");
        }

        [UnityTest]
        public IEnumerator TheThrowReadsTheViewAsDrawnInItsOwnFrame()
        {
            yield return Ride(false);
            _view.SetLook(150f, 0f);
            yield return null;
            yield return null;
            ClearOtherTargets();

            int before = _thrower.LastThrow.Frame;
            Press(_keyboard[Key.F], queueEventOnly: true);
            yield return null;
            Release(_keyboard[Key.F], queueEventOnly: true);
            yield return null;          // this frame's Updates are done: the throw is due, and leaves in its LateUpdate

            Vector3 drawnBefore = Flat(_view.ViewCamera.transform.forward);
            _rider.transform.Rotate(0f, 30f, 0f);       // a spin that lands in this very frame
            yield return null;

            ProjectileThrower.ThrowRecord thrown = _thrower.LastThrow;
            Assert.AreNotEqual(before, thrown.Frame, "the key should have thrown");
            AssertTheProbeSawTheThrow();
            Assert.Greater(Vector3.Angle(thrown.Heading, drawnBefore), 25f, "not the view as the frame before drew it");
            Assert.Less(Vector3.Angle(thrown.Heading, Flat(_probe.Forward)), 2f, "the view as its own frame draws it");
        }

        [UnityTest]
        public IEnumerator AQuickThrowMidSpin_StillGoesAlongTravel()
        {
            yield return Ride(false);
            Vector3 moving = Travel();
            ClearOtherTargets();

            int before = _thrower.LastThrow.Frame;
            Press(_keyboard[Key.F], queueEventOnly: true);
            yield return null;
            Release(_keyboard[Key.F], queueEventOnly: true);
            yield return null;          // the throw is due

            _rider.transform.Rotate(0f, 90f, 0f);       // the board and the rider turned side on, mid-spin
            Vector3 facing = Flat(_rider.transform.forward);
            yield return null;

            ProjectileThrower.ThrowRecord thrown = _thrower.LastThrow;
            Assert.AreNotEqual(before, thrown.Frame, "the key should have thrown");
            Assert.Less(Vector3.Angle(thrown.Heading, thrown.Travel), 0.5f, "along the travel");
            Assert.Less(Vector3.Angle(thrown.Travel, moving), 3f, "the way the rider is going");
            Assert.Greater(Vector3.Angle(thrown.Heading, facing), 80f, "not the way the spin has the rider facing");
        }

        #endregion

        #region The cone

        [UnityTest]
        public IEnumerator ARunnerNearTheLine_IsPickedLedAndHit()
        {
            yield return Ride(false);
            Vector3 travel = Travel();
            var right = new Vector3(travel.z, 0f, -travel.x);
            RunningTarget runner = Runner(_rider.transform.position + travel * 30f + right * 3f, -right * 4f);
            yield return null;

            yield return Throw();
            ProjectileThrower.ThrowRecord thrown = _thrower.LastThrow;
            Assert.AreEqual(ProjectileThrower.ThrowKind.Quick, thrown.Kind);
            Assert.IsTrue(thrown.Assisted, "the cone should steer the throw onto the runner");
            Assert.AreSame(runner, thrown.Picked);

            yield return UntilHit(runner, 3f);
            Assert.AreEqual(1, runner.Hits, "led, the throw meets it");
        }

        [UnityTest]
        public IEnumerator ARabbitInFront_IsNeverPicked_ThoughARunnerBehindItIs()
        {
            yield return Ride(false);
            var animals = new GameObject("Wildlife");
            _things.Add(animals);
            var wildlife = animals.AddComponent<WildlifeDirector>();
            wildlife.SetPlayer(_rider);
            wildlife.SetTerrain(_terrain);
            wildlife.Spawning = false;
            yield return null;

            // The rabbit on the line itself and close, the runner further off and to the side (the rider goes on while F is held)
            Vector3 travel = Travel();
            var right = new Vector3(travel.z, 0f, -travel.x);
            RabbitActor rabbit = wildlife.Rabbits.SpawnRabbits(_rider.transform.position + travel * 16f, 1, 0f);
            RunningTarget runner = Runner(_rider.transform.position + travel * 40f + right * 3f, Vector3.zero);
            yield return null;

            yield return Throw();
            ProjectileThrower.ThrowRecord thrown = _thrower.LastThrow;
            Assert.AreNotEqual(RabbitState.Gone, rabbit.State, "the rabbit is still out in front");
            Assert.IsTrue(thrown.Assisted);
            Assert.AreSame(runner, thrown.Picked, "a decoy for the eye, not for the throw");
        }

        [UnityTest]
        public IEnumerator ATap_StillLeadsAndHitsARunnerWithinItsReach()
        {
            yield return Ride(false);
            Vector3 travel = Travel();
            var right = new Vector3(travel.z, 0f, -travel.x);
            RunningTarget runner = Runner(_rider.transform.position + travel * 16f + right * 1.5f, travel * 6f - right * 3f);
            yield return null;

            yield return Tap();
            ProjectileThrower.ThrowRecord thrown = _thrower.LastThrow;
            Assert.IsTrue(thrown.Assisted, "near enough for a tap");
            Assert.IsFalse(thrown.Steered);
            Assert.AreSame(runner, thrown.Picked);
            Assert.AreEqual(ThrowTuning.SnowballSpeed, thrown.Speed, 1e-3f, "at something moving it goes as fast as ever");

            yield return UntilHit(runner, 3f);
            Assert.AreEqual(1, runner.Hits, "led, the throw meets it");
        }

        [UnityTest]
        public IEnumerator AHalfThrow_LeadsAndHitsARunnerATapCannotReach()
        {
            yield return Ride(false);
            Vector3 travel = Travel();
            var right = new Vector3(travel.z, 0f, -travel.x);
            RunningTarget runner = Runner(_rider.transform.position + travel * 40f + right * 2f, travel * 8f - right * 2f);
            yield return null;

            yield return ThrowHeldFor(0.28f);
            ProjectileThrower.ThrowRecord thrown = _thrower.LastThrow;
            Assert.That(thrown.Strength, Is.InRange(0.3f, 0.95f), "about half");
            Assert.IsTrue(thrown.Assisted);
            Assert.AreSame(runner, thrown.Picked);

            yield return UntilHit(runner, 3f);
            Assert.AreEqual(1, runner.Hits, "led, the throw meets it");
        }

        [UnityTest]
        public IEnumerator ATapAtARunnerFarOff_GoesTowardsIt_AndFallsShort()
        {
            yield return Ride(false);
            Vector3 travel = Travel();
            var right = new Vector3(travel.z, 0f, -travel.x);
            RunningTarget runner = Runner(_rider.transform.position + travel * 60f + right * 6f, Vector3.zero);
            yield return null;

            _landings = 0;
            yield return Tap();
            ProjectileThrower.ThrowRecord thrown = _thrower.LastThrow;
            Assert.IsFalse(thrown.Assisted, "too far for a tap");
            Assert.IsTrue(thrown.Steered, "but thrown its way");
            Assert.AreSame(runner, thrown.Picked);
            Vector3 towards = Flat(runner.transform.position - thrown.Origin).normalized;
            Assert.Less(Vector3.Angle(thrown.Heading, towards), 0.5f);
            Assert.That(Flat(thrown.Target - thrown.Origin).magnitude, Is.InRange(8f, 35f), "to land at a tap's own mark");

            float until = Time.time + 3f;
            while (_landings == 0 && Time.time < until) yield return null;
            Assert.AreEqual(1, _landings, "it comes down");
            Assert.Less(Vector3.Dot(_landedAt - thrown.Origin, thrown.Heading), 45f, "well short of the runner");
            Assert.AreEqual(0, runner.Hits);
        }

        [UnityTest]
        public IEnumerator ARunnerBehindAWall_IsNotPicked()
        {
            yield return Ride(false);
            Vector3 travel = Travel();
            var right = new Vector3(travel.z, 0f, -travel.x);
            Vector3 feet = _rider.transform.position;
            RunningTarget runner = Runner(feet + travel * 30f + right * 3f, Vector3.zero);

            // A solid wall across the line 15 m ahead: 6 m wide, 8 m tall, half a metre thick
            Vector3 at = feet + travel * 15f;
            if (_terrain.TryGetGroundHeight(at.x, at.z, out float ground)) at.y = ground;
            var wall = new GameObject("Wall");
            wall.layer = 0;
            wall.transform.SetPositionAndRotation(at + Vector3.up * 2f, Quaternion.LookRotation(travel));
            wall.AddComponent<BoxCollider>().size = new Vector3(6f, 8f, 0.5f);
            _things.Add(wall);
            Physics.SyncTransforms();
            yield return null;

            yield return Throw();
            ProjectileThrower.ThrowRecord thrown = _thrower.LastThrow;
            Assert.IsFalse(thrown.Assisted, "what the rider cannot see is not thrown at");
            Assert.IsTrue(thrown.Picked == null);

            yield return new WaitForSeconds(2f);
            Assert.AreEqual(0, runner.Hits);
        }

        [UnityTest]
        public IEnumerator LookingBack_ARunnerOnTheRidersTail_IsHit()
        {
            yield return Ride(false);
            _view.SetLook(180f, 0f);
            yield return null;
            yield return null;

            Vector3 travel = Travel();
            float pace = Flat(_physics.Velocity).magnitude + 3f;
            RunningTarget runner = Runner(_rider.transform.position - travel * 40f, travel * pace);
            yield return null;

            yield return Throw();
            ProjectileThrower.ThrowRecord thrown = _thrower.LastThrow;
            Assert.IsTrue(thrown.LookedAway, "looking back");
            Assert.IsTrue(thrown.Assisted, "the cone should steer the throw onto what is coming down behind");
            Assert.AreSame(runner, thrown.Picked);

            yield return UntilHit(runner, 3f);
            Assert.AreEqual(1, runner.Hits, "led, the throw meets it");
        }

        #endregion

        #region Aim and view

        [UnityTest]
        public IEnumerator AnAimedThrowIntoTheSky_GoesAlongTheAimLine()
        {
            yield return Ride(false);
            _view.SetLook(0f, -20f);                    // 20 degrees up
            Press(_mouse.rightButton, queueEventOnly: true);
            yield return new WaitForSeconds(0.3f);
            Assert.IsTrue(_thrower.IsAiming, "aim held");

            yield return Throw();
            Release(_mouse.rightButton, queueEventOnly: true);
            yield return null;

            ProjectileThrower.ThrowRecord thrown = _thrower.LastThrow;
            Assert.AreEqual(ProjectileThrower.ThrowKind.Aimed, thrown.Kind);
            Assert.IsTrue(thrown.Along, "nothing within reach along the view: straight along it");
            Assert.IsTrue(thrown.Picked == null);

            Vector3 own = thrown.Velocity - thrown.Carry;
            Assert.AreEqual(ThrowTuning.SnowballSpeed, own.magnitude, 0.01f, "at full strength");
            Assert.Less(Vector3.Angle(own, thrown.Aim), 1f, "along the aim line");
            Assert.Less(Elevation(own), 30f, "not the 45 degree lob");
        }

        [UnityTest]
        public IEnumerator InFirstPerson_TheBallIsInViewInTheFrameItLeaves()
        {
            yield return Ride(false);
            Assert.IsTrue(_view.CameraAtHead, "first person");

            yield return Throw();
            AssertTheProbeSawTheThrow();
            Vector3 seen = _probe.Viewport;
            Assert.That(seen.x, Is.InRange(0.02f, 0.98f), "on the screen across");
            Assert.That(seen.y, Is.InRange(0.02f, 0.98f), "on the screen up and down");
            Assert.Greater(seen.z, _view.ViewCamera.nearClipPlane, "in front of the camera");
        }

        [UnityTest]
        public IEnumerator TheFirstPersonLook_DriftsBackAfterItIsLeftAlone()
        {
            yield return Ride(false);
            _view.SetLook(180f, 0f);

            yield return new WaitForSeconds(1.3f);
            Assert.Greater(Mathf.Abs(_view.LookYaw), 175f, "a look round stays put for a moment");

            yield return new WaitForSeconds(2.2f);
            Assert.Less(Mathf.Abs(_view.LookYaw), 30f, "then eases back to straight ahead");
        }

        #endregion

        #region The right trigger

        [UnityTest]
        public IEnumerator AQuickTapOfTheTrigger_TossesShort()
        {
            yield return Ride(false);
            Gamepad pad = InputSystem.AddDevice<Gamepad>();
            ClearOtherTargets();
            int before = _thrower.LastThrow.Frame;

            Set(pad.rightTrigger, 1f, queueEventOnly: true);
            yield return null;
            yield return null;
            Assert.AreEqual(before, _thrower.LastThrow.Frame, "it waits to see how long it is held");
            Assert.IsFalse(_thrower.IsAiming, "charging a throw is not aiming");
            float going = Vector3.Dot(_physics.Velocity, Travel());
            Set(pad.rightTrigger, 0f, queueEventOnly: true);
            yield return null;
            yield return null;

            ProjectileThrower.ThrowRecord thrown = _thrower.LastThrow;
            Assert.AreNotEqual(before, thrown.Frame, "let go, it throws");
            Assert.AreEqual(ProjectileThrower.ThrowKind.Quick, thrown.Kind);
            Assert.Less(thrown.Strength, 0.1f, "a tap to the stop is the lightest toss, not a full throw");
            Assert.Less(thrown.Speed, 30f, "slower than a full throw's 38 m/s");
            Assert.AreEqual(thrown.Speed, (thrown.Velocity - thrown.Carry).magnitude, 0.6f, "launched at that speed");
            Assert.AreEqual(QuickAim.SnowballMark(going, thrown.Strength), Flat(thrown.Target - _rider.transform.position).magnitude, 4f, "a short way ahead");
        }

        [UnityTest]
        public IEnumerator AFullPullOfTheTrigger_Held_ThrowsAsTheKeyDoes()
        {
            yield return Ride(false);
            Gamepad pad = InputSystem.AddDevice<Gamepad>();
            int before = _thrower.LastThrow.Frame;
            yield return PullRT(pad, 1f);

            ProjectileThrower.ThrowRecord thrown = _thrower.LastThrow;
            Assert.AreNotEqual(before, thrown.Frame, "a full pull held should throw by itself");
            Assert.AreEqual(1f, thrown.Strength, 1e-3f);
            Assert.AreEqual(ThrowTuning.SnowballSpeed, thrown.Speed, 0.3f, "the key's own speed");
            Vector3 toMark = thrown.Target - thrown.Origin;
            Assert.That(Vector3.Dot(toMark, thrown.Heading), Is.InRange(45f, 100f), "far out, as for the key");
        }

        [UnityTest]
        public IEnumerator OnePullOfTheTrigger_IsOneThrow()
        {
            yield return Ride(false);
            Gamepad pad = InputSystem.AddDevice<Gamepad>();
            ClearOtherTargets();

            int last = _thrower.LastThrow.Frame;
            int throws = 0;
            Set(pad.rightTrigger, 0.6f, queueEventOnly: true);
            float until = Time.time + 1.8f;     // charged in 0.75 s: time for two if it did not wait
            while (Time.time < until)
            {
                yield return null;
                int frame = _thrower.LastThrow.Frame;
                if (frame != last)
                {
                    throws++;
                    last = frame;
                }
            }
            Set(pad.rightTrigger, 0f, queueEventOnly: true);
            yield return null;
            yield return null;
            if (_thrower.LastThrow.Frame != last) throws++;

            Assert.AreEqual(1, throws, "held, the trigger throws once; it must come back before the next");
        }

        [UnityTest]
        public IEnumerator AClickHeldFromTheMenu_DoesNotThrowWhenItComesUp()
        {
            yield return Ride(false);
            ClearOtherTargets();
            int before = _thrower.LastThrow.Frame;

            // The click that starts a run, still down as it starts and let go a moment into it
            Press(_mouse.leftButton, queueEventOnly: true);
            yield return null;
            _manager.StartRun(GameMode.Standard);
            yield return null;
            yield return null;
            Release(_mouse.leftButton, queueEventOnly: true);
            for (int i = 0; i < 4; i++) yield return null;
            Assert.AreEqual(before, _thrower.LastThrow.Frame, "the menu's click is not a throw, nor is its coming up");

            Press(_mouse.leftButton, queueEventOnly: true);
            yield return null;
            Release(_mouse.leftButton, queueEventOnly: true);
            for (int i = 0; i < 3; i++) yield return null;
            Assert.AreNotEqual(before, _thrower.LastThrow.Frame, "the next click is");
        }

        [UnityTest]
        public IEnumerator ToySoldierPellets_FireWhileTheTriggerIsHeld_AtThePullsSpeed()
        {
            GameSettings.RiderSkin = RiderSkinType.ToySoldier;
            yield return Ride(false);
            Assume.That(_thrower.UsesPellets, "the toy soldier's outfit should have been built");
            Gamepad pad = InputSystem.AddDevice<Gamepad>();
            ClearOtherTargets();

            int last = _thrower.LastThrow.Frame;
            int shots = 0;
            Set(pad.rightTrigger, 0.6f, queueEventOnly: true);
            float until = Time.time + 0.6f;
            while (Time.time < until)
            {
                yield return null;
                int frame = _thrower.LastThrow.Frame;
                if (frame != last)
                {
                    shots++;
                    last = frame;
                }
            }
            Set(pad.rightTrigger, 0f, queueEventOnly: true);
            yield return null;

            Assert.GreaterOrEqual(shots, 2, "pellets keep firing while the trigger is held");
            Assert.AreEqual(48.3f, _thrower.LastThrow.Speed, 0.5f, "at the speed of a 0.6 pull");
        }

        #endregion
    }
}
