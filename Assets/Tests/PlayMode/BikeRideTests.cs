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
    /// A rider put together in code on the bare mountain, on the snow bike: the bike is under them and the
    /// board gone, it turns less than the board, gets away from a stand by itself, a wipeout throws it and
    /// gives it back, and the board comes back whole. Every frame is 1/60 s of game time.
    /// </summary>
    [TestFixture]
    public class BikeRideTests : InputTestFixture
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
            GameSettings.ThirdPerson = true;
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

        private IEnumerator SetOff(RideKind ride, float kmh)
        {
            _manager.Progress.SnowBikeUnlocked = true;
            GearSettings.Ride = ride;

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
            _rider.AddComponent<RideSwitcher>();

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
            _manager.StartRun(GameMode.Standard);
            yield return Frames(3);
            _physics.ApplyBoost(Mathf.Max(0f, kmh - _physics.CurrentSpeedKmh) / 3.6f);
            yield return Frames(10);
        }

        private static IEnumerator Frames(int count)
        {
            for (int i = 0; i < count; i++) yield return null;
        }

        // The bike's frame, wherever it hangs under the rider; null while it is hidden or was never built
        private Transform Bike()
        {
            foreach (Transform part in _rider.GetComponentsInChildren<Transform>(false))
            {
                if (part.name.StartsWith(BikeRig.Name)) return part;
            }
            return null;
        }

        [UnityTest]
        public IEnumerator OnTheBike_TheRiderIsDrawnOnIt_AndBackOnTheBoardItIsGone()
        {
            yield return SetOff(RideKind.SnowBike, 40f);
            Assert.AreEqual(RideKind.SnowBike, _physics.Ride.Kind);
            Assert.AreEqual(RideKind.SnowBike, _animator.Ride, "it was built");
            Transform bike = Bike();
            Assert.IsNotNull(bike);
            Assert.Less(Vector3.Distance(bike.position, _rider.transform.position), 1.5f, "under the rider");

            GearSettings.Ride = RideKind.Snowboard;
            _manager.StartRun(GameMode.Standard);
            yield return null;
            Assert.AreEqual(RideKind.Snowboard, _animator.Ride);
            Assert.AreEqual(RideKind.Snowboard, _physics.Ride.Kind);
            Assert.IsNull(Bike());
        }

        [UnityTest]
        public IEnumerator TheBike_TurnsLessThanTheBoard_InTheSameSecond()
        {
            yield return SetOff(RideKind.Snowboard, 50f);
            float board = 0f;
            yield return Turn(turned => board = turned);
            Object.DestroyImmediate(_rider);
            _made.Clear();
            _made.Add(_manager.gameObject);
            foreach (TerrainGenerator terrain in Object.FindObjectsByType<TerrainGenerator>(FindObjectsSortMode.None)) Object.DestroyImmediate(terrain.gameObject);

            yield return SetOff(RideKind.SnowBike, 50f);
            float bike = 0f;
            yield return Turn(turned => bike = turned);
            Assert.Greater(bike, 10f, "it does turn");
            Assert.Less(bike, board * 0.95f);
        }

        private IEnumerator Turn(System.Action<float> turned)
        {
            float before = _rider.transform.eulerAngles.y;
            Press(_keyboard.dKey, queueEventOnly: true);
            yield return Frames(40);
            Release(_keyboard.dKey, queueEventOnly: true);
            turned(Mathf.Abs(Mathf.DeltaAngle(before, _rider.transform.eulerAngles.y)));
            yield return null;
        }

        [UnityTest]
        public IEnumerator FromAStand_TheBikeIsAwayBeforeTheBoard_ButNotWithTheBrakeOn()
        {
            yield return SetOff(RideKind.SnowBike, 0f);
            Press(_keyboard.sKey, queueEventOnly: true);
            yield return Frames(120);
            _physics.SetSpeedAfterRecovery(0f);
            float highest = 0f;
            for (int i = 0; i < 60; i++)
            {
                yield return null;
                highest = Mathf.Max(highest, _physics.CurrentSpeedKmh);
            }
            Assert.Less(highest, 10f, "braking, it creeps at the most");
            Release(_keyboard.sKey, queueEventOnly: true);
            yield return Frames(2);

            _physics.SetSpeedAfterRecovery(0f);
            yield return Frames(120);
            Assert.Greater(_physics.CurrentSpeedKmh, 28f, "30 km/h in about two seconds");
            float bike = _physics.CurrentSpeedKmh;

            // The same place on the board, whose start is the slope's alone
            _rider.GetComponent<PlayerController>().StartFrom(new Vector3(0f, _rider.transform.position.y, _rider.transform.position.z), Quaternion.identity);
            _physics.Ride = RideProfile.Board;
            _physics.SetSpeedAfterRecovery(0f);
            yield return Frames(120);
            Assert.Less(_physics.CurrentSpeedKmh, bike);
        }

        [UnityTest]
        public IEnumerator AWipeout_ThrowsTheBike_AndTheRiderGetsUpOnIt()
        {
            yield return SetOff(RideKind.SnowBike, 60f);
            Assert.IsTrue(_crash.Knockdown(_rider.transform.position - _rider.transform.forward, 60f), "down they go");
            float farthest = 0f;
            for (int i = 0; i < 60 * 6 && _crash.IsDown; i++)
            {
                yield return null;
                Transform bike = Bike();
                Assert.IsNotNull(bike, "it is never lost");
                farthest = Mathf.Max(farthest, Vector3.Distance(bike.position, _rider.transform.position));
            }
            Assert.IsFalse(_crash.IsDown, "up again");
            Assert.That(farthest, Is.InRange(1f, 3.5f), "it lay beside the rider");
            yield return Frames(20);
            Assert.Greater(Bike().up.y, 0.6f, "upright again");
            Assert.AreEqual(RideKind.SnowBike, _animator.Ride);
        }
    }
}
