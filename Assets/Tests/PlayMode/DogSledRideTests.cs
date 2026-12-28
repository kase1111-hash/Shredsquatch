using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;
using Shredsquatch.Core;
using Shredsquatch.Player;
using Shredsquatch.Sleighs;
using Shredsquatch.Terrain;
using Shredsquatch.Tricks;
using PlayerInput = Shredsquatch.Player.PlayerInput;

namespace Shredsquatch.Tests.PlayMode
{
    /// <summary>
    /// A rider put together in code on the bare mountain, behind a dog team: the sled and its dogs come and go with the ride, it is
    /// looked at from behind whatever the player has chosen, it rides at a dogsled's pace, only hops, does no tricks, and after a fall
    /// it is upright again. Every frame is 1/60 s of game time.
    /// </summary>
    [TestFixture]
    public class DogSledRideTests : InputTestFixture
    {
        private const float StartZ = 40f;

        private readonly List<GameObject> _made = new List<GameObject>();
        private Keyboard _keyboard;
        private float _savedCaptureDeltaTime;
        private bool _savedThirdPerson;
        private RideKind _savedRide;
        private GameManager _manager;
        private GameObject _rider;
        private SnowboardPhysics _physics;
        private CrashHandler _crash;
        private RiderAnimator _animator;
        private RideSwitcher _switcher;
        private FirstPersonCamera _camera;

        [SetUp]
        public override void Setup()
        {
            base.Setup();
            InputClock.PastPlayModeEntry(this);     // or a press can vanish (InputClock)
            _keyboard = InputSystem.AddDevice<Keyboard>();
            InputSystem.AddDevice<Mouse>();
            ControlScheme.SetTouch(false);

            _savedCaptureDeltaTime = Time.captureDeltaTime;
            Time.captureDeltaTime = 1f / 60f;
            _savedThirdPerson = GameSettings.ThirdPerson;
            GameSettings.ThirdPerson = false;     // it is seen from behind all the same
            _savedRide = GearSettings.Ride;
            _manager = Make("GameManager").AddComponent<GameManager>();
        }

        [TearDown]
        public override void TearDown()
        {
            // Gone before the Input System is put back, so the rider's actions let go of the devices
            for (int i = _made.Count - 1; i >= 0; i--)
            {
                if (_made[i] != null) Object.DestroyImmediate(_made[i]);
            }
            _made.Clear();
            GearSettings.Ride = _savedRide;
            GameSettings.ThirdPerson = _savedThirdPerson;
            Time.captureDeltaTime = _savedCaptureDeltaTime;
            Time.timeScale = 1f;
            base.TearDown();
        }

        private GameObject Make(string name)
        {
            var obj = new GameObject(name);
            _made.Add(obj);
            return obj;
        }

        private IEnumerator SetOff(float kmh)
        {
            GearSettings.Ride = RideKind.Snowboard;

            _rider = Make("Player");
            _rider.SetActive(false);
            _rider.tag = "Player";
            _rider.transform.position = new Vector3(0f, 0f, StartZ);
            var controller = _rider.AddComponent<CharacterController>();
            controller.height = 1.8f;
            controller.radius = 0.3f;
            controller.center = new Vector3(0f, 0.9f, 0f);
            _rider.AddComponent<PlayerInput>();
            _physics = _rider.AddComponent<SnowboardPhysics>();
            _rider.AddComponent<JumpController>();
            _crash = _rider.AddComponent<CrashHandler>();
            _rider.AddComponent<TrickController>();
            _rider.AddComponent<RailGrindController>();
            _rider.AddComponent<PlayerController>();
            _animator = _rider.AddComponent<RiderAnimator>();
            _switcher = _rider.AddComponent<RideSwitcher>();
            var holder = new GameObject("CameraHolder");
            holder.transform.SetParent(_rider.transform, false);
            holder.transform.localPosition = new Vector3(0f, 1.6f, 0f);
            new GameObject("Camera").AddComponent<Camera>().transform.SetParent(holder.transform, false);
            _camera = holder.AddComponent<FirstPersonCamera>();

            TerrainGenerator terrain = Make("TerrainGenerator").AddComponent<TerrainGenerator>();
            terrain.Features.Enabled = false;
            terrain.SetPlayerReference(_rider.transform);
            terrain.GenerateInitialChunks();
            Assert.IsTrue(terrain.TryGetSurfaceHeight(0f, StartZ, out float ground), "the rider's spot should be on loaded snow");
            _rider.transform.position = new Vector3(0f, ground + 0.05f, StartZ);

            _rider.SetActive(true);
            _manager.SetPlayerReference(_rider.transform);
            Physics.SyncTransforms();
            yield return null;
            _switcher.Force(RideKind.DogSled);
            _manager.StartRun(GameMode.Standard);
            // Built a piece a frame
            for (int i = 0; i < 240 && !(PlayerDogSled.Local != null && PlayerDogSled.Local.IsShown); i++) yield return null;
            Assert.IsTrue(PlayerDogSled.Local != null && PlayerDogSled.Local.Warm && PlayerDogSled.Local.IsShown, "the sled and its team are there");
            _physics.ApplyBoost(Mathf.Max(0f, kmh - _physics.CurrentSpeedKmh) / 3.6f);
            yield return Frames(10);
        }

        private static IEnumerator Frames(int count)
        {
            for (int i = 0; i < count; i++) yield return null;
        }

        private Vector3 Leaders()
        {
            Assert.IsTrue(PlayerDogSled.Local.TryGetPair(PlayerDogSled.Local.Team.Rows - 1, out Vector3 at, out _));
            return at;
        }

        [UnityTest]
        public IEnumerator TheTeamRunsAhead_SeenFromBehind_AndIsGoneOnTheBoard()
        {
            yield return SetOff(40f);
            Assert.AreEqual(RideKind.DogSled, _physics.Ride.Kind);
            Assert.AreEqual(RideKind.DogSled, _animator.Ride);
            Assert.AreEqual(RideKind.Snowboard, GearSettings.Ride, "it is never the player's pick");
            Assert.IsTrue(_camera.ShowsChase, "there is no other view of it");

            Assert.IsTrue(PlayerDogSled.Local.TryGetSled(out Vector3 sled, out _));
            Vector3 way = _rider.transform.forward;
            Assert.Less(Vector3.Distance(sled, _rider.transform.position), 2f, "under the rider");
            Assert.Greater(Vector3.Dot(Leaders() - _rider.transform.position, way), 4f, "the leaders are well ahead");
            yield return Frames(90);
            Assert.Greater(Vector3.Dot(Leaders() - _rider.transform.position, way), 4f, "and stay there");

            _switcher.Force(null);
            yield return Frames(3);
            Assert.AreEqual(RideKind.Snowboard, _physics.Ride.Kind);
            Assert.AreEqual(RideKind.Snowboard, _animator.Ride);
            Assert.IsFalse(PlayerDogSled.Local.IsShown);
            Assert.IsFalse(PlayerDogSled.Local.TryGetSled(out _, out _));
            Assert.IsFalse(_camera.ShowsChase, "the player's own view again");
        }

        [UnityTest]
        public IEnumerator FromAStand_TheDogsPullAway_AndTheBrakeHoldsThem()
        {
            yield return SetOff(0f);
            _physics.SetSpeedAfterRecovery(0f);
            yield return Frames(300);
            float pace = _physics.CurrentSpeedKmh;
            Assert.That(pace, Is.InRange(25f, DogSledRules.LimitKmh), "five seconds on");
            Press(_keyboard.sKey, queueEventOnly: true);
            yield return Frames(120);
            Assert.Less(_physics.CurrentSpeedKmh, pace - 15f);
            Release(_keyboard.sKey, queueEventOnly: true);
            yield return null;
        }

        [UnityTest]
        public IEnumerator TheJumpButton_IsAHop_WithNoTrickToIt()
        {
            yield return SetOff(45f);
            var tricks = _rider.GetComponent<TrickController>();
            float highest = 0f;
            int score = _manager.CurrentRun.TrickScore;
            for (int i = 0; i < 90; i++)
            {
                if (i == 1) Press(_keyboard.spaceKey, queueEventOnly: true);
                if (i == 40) Release(_keyboard.spaceKey, queueEventOnly: true);
                if (i == 5) Press(_keyboard.dKey, queueEventOnly: true);
                if (i == 20) Release(_keyboard.dKey, queueEventOnly: true);
                yield return null;
                TerrainGenerator terrain = Object.FindAnyObjectByType<TerrainGenerator>();
                Vector3 at = _rider.transform.position;
                if (terrain.TryGetSurfaceHeight(at.x, at.z, out float snow)) highest = Mathf.Max(highest, at.y - snow);
                Assert.Less(Mathf.Abs(tricks.SpinRate), 0.01f, "nothing spins");
            }
            Assert.That(highest, Is.InRange(0.3f, 1.8f), "a hop");
            Assert.IsTrue(_physics.IsGrounded, "and down again");
            Assert.AreEqual(score, _manager.CurrentRun.TrickScore, "nothing is paid for it");
        }

        [UnityTest]
        public IEnumerator AFall_TipsTheSled_TheDogsStop_AndTheRiderRidesOn()
        {
            yield return SetOff(60f);
            Assert.IsTrue(_crash.Knockdown(_rider.transform.position - _rider.transform.forward, 60f), "down they go");
            bool sat = false;
            for (int i = 0; i < 60 * 8 && _crash.IsDown; i++)
            {
                yield return null;
                Assert.IsTrue(PlayerDogSled.Local.IsShown, "it is never lost");
                sat |= PlayerDogSled.Local.Team.Rest == DogRest.Sit;
            }
            Assert.IsFalse(_crash.IsDown, "up again");
            Assert.IsTrue(sat, "the dogs sat down to wait");
            yield return Frames(20);
            Assert.Greater((PlayerDogSled.Local.Under.Rotation * Vector3.up).y, 0.7f, "upright again");
            Assert.AreEqual(RideKind.DogSled, _physics.Ride.Kind);
            yield return Frames(180);
            Assert.Greater(_physics.CurrentSpeedKmh, 15f, "and off they go");
        }

        [UnityTest]
        public IEnumerator PutDownFurtherOn_TheTeamIsThereToo()
        {
            yield return SetOff(40f);
            Vector3 before = Leaders() - _rider.transform.position;
            PlayerDogSled.Local.Cheer();
            PlayerDogSled.Local.Startle();
            yield return Frames(30);
            Vector3 on = _rider.transform.position + new Vector3(0f, 0f, 30f);
            Assert.IsTrue(Object.FindAnyObjectByType<TerrainGenerator>().TryGetSurfaceHeight(on.x, on.z, out on.y));
            _rider.GetComponent<PlayerController>().StartFrom(on, Quaternion.identity);
            yield return Frames(5);
            Assert.Less(Vector3.Distance(Leaders() - _rider.transform.position, before), 4f);
        }
    }
}
