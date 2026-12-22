using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;
using Shredsquatch.Core;
using Shredsquatch.Player;
using Shredsquatch.Tricks;
using PlayerInput = Shredsquatch.Player.PlayerInput;

namespace Shredsquatch.Tests.PlayMode
{
    /// <summary>
    /// A building made of boxes and a rider put together in code: along its walls, against them, under
    /// its ceilings, through a low room, up onto its roof and out of a dead end. The floor is a deck that
    /// pulls like snow (SignedDeck) on the Ground layer, walls are LodgeWalls tagged Rock on Obstacles,
    /// as the lodge's are. Nothing is pressed. Every frame is 1/60 s of game time.
    /// </summary>
    [TestFixture]
    public class IndoorTests : InputTestFixture
    {
        private const float Frame = 1f / 60f;
        private const int Ground = 8, Player = 9, Obstacles = 10;
        private const float Fall = 0.08f;           // the lodge's mean grade

        private readonly List<GameObject> _made = new List<GameObject>();
        private float _savedCaptureDeltaTime;
        private bool _savedThirdPerson;

        private GameObject _managerObject;
        private GameManager _manager;
        private GameObject _rider;
        private SnowboardPhysics _physics;
        private CrashHandler _crash;
        private FirstPersonCamera _view;
        private Transform _lens;
        private int _motionResets;

        [SetUp]
        public override void Setup()
        {
            base.Setup();
            InputClock.PastPlayModeEntry(this);     // or a press can vanish (InputClock)
            InputSystem.AddDevice<Keyboard>();
            InputSystem.AddDevice<Mouse>();
            ControlScheme.SetTouch(false);

            _savedCaptureDeltaTime = Time.captureDeltaTime;
            Time.captureDeltaTime = Frame;
            _savedThirdPerson = GameSettings.ThirdPerson;
            GameSettings.ThirdPerson = false;
            _motionResets = 0;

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

            GameSettings.ThirdPerson = _savedThirdPerson;
            Time.captureDeltaTime = _savedCaptureDeltaTime;
            Time.timeScale = 1f;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            ControlScheme.SetTouch(false);
            base.TearDown();
        }

        #region Walls

        [UnityTest]
        public IEnumerator AGlancingWall_SlidesTheRiderAlong_AtFullSpeed()
        {
            Floor(Fall);
            Wall(2f, 3f, -20f, 250f);
            yield return SetOff(0f, 0f);
            Go(100f, 10f);      // 17 km/h into it

            float biggestDrop = 0f, last = _physics.CurrentSpeedKmh, from = _rider.transform.position.z;
            for (int i = 0; i < 90; i++)
            {
                yield return null;
                biggestDrop = Mathf.Max(biggestDrop, last - _physics.CurrentSpeedKmh);
                last = _physics.CurrentSpeedKmh;
                Assert.IsFalse(_crash.IsDown, "a glancing wall is no wipeout");
                Assert.Less(_rider.transform.position.x, 1.6f, "nor does it let the rider through");
            }

            Assert.Greater(_rider.transform.position.x, 1.2f, "the rider reached the wall and runs along it");
            Assert.AreEqual(0f, Yaw(), 1.5f, "the nose came round to run along it");
            Assert.Less(biggestDrop, 1f, "no speed lost to the wall, only the cruise easing off");
            Assert.Greater(_rider.transform.position.z - from, 25f, "on down the hall, no snag");
        }

        [UnityTest]
        public IEnumerator AWallSquareOn_AtSpeed_IsAWipeout_ThatEndsOnThisSide()
        {
            Floor(Fall);
            Wall(-10f, 10f, 20f, 21f);
            Zone(IndoorKind.OpenAir, new Vector3(0f, 5f, 100f), new Vector3(60f, 60f, 300f), 0f);
            yield return SetOff(0f, 0f);
            Go(60f, 0f);

            yield return Until(() => _crash.IsInRagdoll, 3f);
            Assert.IsTrue(_crash.IsInRagdoll, "60 km/h straight into a wall");
            Assert.AreEqual(WipeoutCause.Obstacle, _crash.LastCause);

            yield return Until(() => !_crash.IsDown, 4f);
            Assert.IsFalse(_crash.IsDown);
            Assert.Less(_rider.transform.position.z, 20f, "never put down behind the wall");
            Assert.AreEqual(FloorY(_rider.transform.position.z), _rider.transform.position.y, 0.3f, "on the floor");
        }

        [UnityTest]
        public IEnumerator AWallSquareOn_AtWalkingPace_IsRiddenRound()
        {
            Floor(Fall);
            Wall(-3f, 3f, 10f, 11f);
            yield return SetOff(1f, 0f);
            Go(30f, 0f);

            yield return Until(() => _rider.transform.position.z > 12f, 8f);
            Assert.Greater(_rider.transform.position.z, 12f, "round the end of it with nothing pressed");
            Assert.Greater(_rider.transform.position.x, 3f, "the nearer end");
            Assert.IsFalse(_crash.IsDown);
        }

        [UnityTest]
        public IEnumerator LandingOnALedge_IsNoCrash_ThoughItIsMarkedAsARock()
        {
            Floor(0f);
            Box("Ledge", -3f, 3f, 0f, 0.45f, 10f, 40f, Obstacles, true, true);
            yield return SetOff(0f, 0f);
            Go(70f, 0f);
            yield return Until(() => _rider.transform.position.z > 6f, 2f);
            _physics.ApplyJumpForce(6f);
            yield return Until(() => _rider.transform.position.z > 24f, 2f);

            Assert.Greater(_rider.transform.position.y, 0.4f, "up on the ledge");
            Assert.IsFalse(_crash.IsDown, "its top is only something to stand on");
        }

        [UnityTest]
        public IEnumerator InTheAir_AWall_LetsTheRiderDrop()
        {
            Floor(0f);
            Wall(2f, 3f, -20f, 250f);
            yield return SetOff(0f, 0f);
            Go(60f, 25f);
            _physics.ApplyJumpForce(10f);       // about a second of air, into the wall well before it ends

            float air = 0f;
            while (!_physics.IsGrounded && air < 3f)
            {
                yield return null;
                air += Frame;
            }
            Assert.Less(air, 1.2f, "down as soon as without the wall: no hanging on it");
            Assert.IsFalse(_crash.IsDown);
        }

        #endregion

        #region Ceilings, ramps and roofs

        [UnityTest]
        public IEnumerator AJump_EndsAtTheCeiling()
        {
            Floor(0f);
            Box("Ceiling", -10f, 10f, 2.6f, 3f, -10f, 200f, Ground, false, false);
            yield return SetOff(0f, 0f);
            Go(40f, 0f);
            _physics.ApplyJumpForce(10f);       // 2.5 m of rise and a second of air under an open sky

            float highest = 0f, air = 0f;
            do
            {
                yield return null;
                air += Frame;
                highest = Mathf.Max(highest, _rider.transform.position.y);
            }
            while (!_physics.IsGrounded && air < 3f);

            Assert.Greater(highest, 0.5f, "the rider jumped");
            Assert.Less(highest, 0.85f, "and their head met the ceiling");
            Assert.Less(air, 0.5f, "down again at once, not hung under it until the rise ran out");
        }

        [UnityTest]
        public IEnumerator ASignedRamp_SlowsTheBoardGoingUp()
        {
            float top = 0f;
            yield return RideUp(true, kmh => top = kmh);
            Assert.That(top, Is.InRange(30f, 50f), "55 km/h into a 15 m ramp at 20 degrees");
        }

        [UnityTest]
        public IEnumerator AnyOtherDeck_PullsAsItAlwaysHas()
        {
            float top = 0f;
            yield return RideUp(false, kmh => top = kmh);
            Assert.Greater(top, 54f);
        }

        [UnityTest]
        public IEnumerator AFallOnTheRoof_GetsUpOnTheRoof([Values(true, false)] bool inAZone)
        {
            Floor(Fall);
            Slab("Roof", 30f, 100f, new Vector3(0f, 4.5f, 40f), Mathf.Atan(0.05f) * Mathf.Rad2Deg, true);
            if (inAZone) Zone(IndoorKind.OpenAir, new Vector3(0f, 5f, 100f), new Vector3(60f, 60f, 300f), 0f);
            yield return SetOff(0f, 40f, 4.6f);
            Assert.IsTrue(_physics.GroundIsSigned, "standing on the roof deck");
            Go(40f, 0f);
            yield return Frames(5);

            Vector3 at = _rider.transform.position;
            Assert.IsTrue(_crash.Knockdown(at - Vector3.forward, 60f));
            yield return Until(() => !_crash.IsDown, 4f);

            Vector3 up = _rider.transform.position;
            Assert.AreEqual(4.5f - 0.05f * (up.z - 40f), up.y, 0.3f, "up on the roof, not on the hall floor under it");
            Assert.GreaterOrEqual(up.z, at.z - 0.01f, "never uphill");
            Assert.AreEqual(0, _motionResets);
        }

        #endregion

        #region The view

        [UnityTest]
        public IEnumerator ALowRoom_IsRiddenThroughTheEyes_AndTheChaseViewComesBack()
        {
            LowRoom();
            GameSettings.ThirdPerson = true;
            yield return SetOff(0f, 0f);
            yield return Frames(30);
            Assert.IsTrue(_view.ShowsChase);
            Go(60f, 0f);

            bool sawEyes = false;
            float until = Time.time + 9f;
            while (_rider.transform.position.z < 95f && Time.time < until)
            {
                yield return null;
                float z = _rider.transform.position.z;
                Assert.IsTrue(_view.ThirdPerson && GameSettings.ThirdPerson, "the player's own choice is never touched");
                Assert.IsFalse(_crash.IsDown);

                Vector3 lens = _lens.position;
                if (lens.z > 40f && lens.z < 70f) Assert.Less(lens.y, 2.8f, "the view is never in the ceiling or over the roof");
                if (z > 42f && z < 69f)
                {
                    sawEyes = true;
                    Assert.IsFalse(_view.ShowsChase, "the eyes' view inside");
                    Assert.Less(Mathf.Abs(lens.z - z), 1f, "and the camera is in them, at " + z);
                }
            }

            Assert.IsTrue(sawEyes);
            Assert.IsTrue(_view.ShowsChase, "behind the rider again");
            Assert.Greater(_rider.transform.position.z - _lens.position.z, 3.5f);
        }

        [UnityTest]
        public IEnumerator UnderAHighRoof_TheChaseLens_StaysUnderTheCeiling()
        {
            Floor(0f);
            Box("Roof", -10f, 10f, 2.6f, 3f, 20f, 120f, Ground, false, false);
            Zone(IndoorKind.HighRoof, new Vector3(0f, 0.8f, 70f), new Vector3(20f, 3.6f, 100f), 2.6f);
            GameSettings.ThirdPerson = true;
            yield return SetOff(0f, 0f);
            Go(70f, 0f);

            float until = Time.time + 8f;
            while (_rider.transform.position.z < 100f && Time.time < until)
            {
                yield return null;
                if (_rider.transform.position.z < 21f) continue;
                Assert.IsTrue(_view.ShowsChase, "a high roof keeps the chase view");
                Assert.Less(_lens.position.y, 2.6f - 0.14f, "under the ceiling, the near plane too");
                Assert.Greater(_lens.position.y, 0.4f, "and over the floor");
            }
            Assert.Greater(_rider.transform.position.z - _lens.position.z, 2.5f, "still behind the rider");
        }

        [UnityTest]
        public IEnumerator ACrashInALowRoom_IsSeenUnderItsRoof_AndEndsOnItsFloor()
        {
            LowRoom();
            yield return SetOff(0f, 44f);
            Go(40f, 0f);
            yield return Frames(20);
            Assert.AreEqual(IndoorKind.LowRoof, IndoorZone.Current.Kind);
            Vector3 at = _rider.transform.position;
            Assert.IsTrue(_crash.Knockdown(at - Vector3.forward, 60f));

            while (_crash.IsInRagdoll)
            {
                yield return null;
                Assert.Less(_lens.position.y, 2.8f, "the crash view shows the room, not the roof over it");
            }
            yield return Until(() => !_crash.IsDown, 2f);
            Vector3 up = _rider.transform.position;
            Assert.AreEqual(0f, up.y, 0.3f, "on the floor, not on the roof");
            Assert.GreaterOrEqual(up.z, at.z - 0.01f, "never uphill");
            Assert.Less(Mathf.Abs(up.x), 2.6f, "clear of the walls");
        }

        #endregion

        #region Getting out, and the zone itself

        [UnityTest]
        public IEnumerator ACrashBesideAThinWall_NeverGetsUpBehindIt()
        {
            Floor(Fall);
            Wall(1.5f, 2f, -20f, 250f);
            Zone(IndoorKind.OpenAir, new Vector3(0f, 5f, 100f), new Vector3(60f, 60f, 300f), 0f);
            yield return SetOff(0.6f, 10f);
            Assert.IsTrue(_crash.Knockdown(_rider.transform.position - Vector3.forward, 60f));
            yield return Until(() => !_crash.IsInRagdoll, 3f);
            yield return null;
            Assert.Less(_rider.transform.position.x, 0.1f, "with room round them, on the side they fell on");
        }

        [UnityTest]
        public IEnumerator ADeadEnd_LetsGoOfTheRider()
        {
            // Closed downhill and on both sides, 6 m deep
            Floor(Fall);
            Wall(-3f, 3f, 20f, 21f);
            Wall(-4f, -3f, 13f, 21f);
            Wall(3f, 4f, 13f, 21f);
            Zone(IndoorKind.OpenAir, new Vector3(0f, 5f, 100f), new Vector3(60f, 60f, 300f), 0f);
            yield return SetOff(0f, 17f);

            yield return Until(() => _rider.transform.position.z > 21.5f, 14f);
            Assert.Greater(_rider.transform.position.z, 21.5f, "put on open floor ahead");
            Assert.AreEqual(Constants.Speed.WipeoutRecovery, _physics.CurrentSpeedKmh, 3f, "and riding");
            Assert.AreEqual(FloorY(_rider.transform.position.z), _rider.transform.position.y, 0.3f);
            Assert.AreEqual(0, _motionResets);
            Assert.IsFalse(_crash.IsDown);
        }

        [UnityTest]
        public IEnumerator Current_FollowsTheRider_AndIsGoneAtTheStartLine()
        {
            Floor(0f);
            Zone(IndoorKind.OpenAir, new Vector3(0f, 10f, 50f), new Vector3(40f, 30f, 60f), 0f);
            IndoorZone low = Zone(IndoorKind.LowRoof, new Vector3(0f, 0.9f, 50f), new Vector3(6f, 3.8f, 20f), 2.8f);
            yield return SetOff(0f, 0f);
            Assert.IsNull(IndoorZone.Current);

            Go(60f, 0f);
            yield return Until(() => _rider.transform.position.z > 30f, 3f);
            Assert.AreEqual(IndoorKind.OpenAir, IndoorZone.Current.Kind);
            yield return Until(() => _rider.transform.position.z > 45f, 3f);
            Assert.AreSame(low, IndoorZone.Current, "the strictest zone wins");

            low.gameObject.SetActive(false);
            yield return null;
            Assert.AreEqual(IndoorKind.OpenAir, IndoorZone.Current.Kind, "an unloaded chunk leaves none behind");

            _manager.ReturnToMenu();
            yield return Frames(2);
            Assert.IsNull(IndoorZone.Current, "looked up under the title too");
        }

        #endregion

        #region The building and the rider

        private static float FloorY(float z) => -Fall * z;

        /// <summary>40 m wide, 300 m long, its top through the origin, falling away at this grade.</summary>
        private void Floor(float grade)
        {
            Slab("Floor", 40f, 300f, new Vector3(0f, -grade * 130f, 130f), Mathf.Atan(grade) * Mathf.Rad2Deg, true);
        }

        /// <summary>A deck whose top's middle is at top, dipping pitch degrees toward +z.</summary>
        private void Slab(string name, float width, float length, Vector3 top, float pitch, bool signed)
        {
            GameObject deck = GameObject.CreatePrimitive(PrimitiveType.Cube);
            _made.Add(deck);
            deck.name = name;
            deck.layer = Ground;
            Quaternion turn = Quaternion.Euler(pitch, 0f, 0f);
            deck.transform.SetPositionAndRotation(top + turn * new Vector3(0f, -0.1f, 0f), turn);
            deck.transform.localScale = new Vector3(width, 0.2f, length);
            if (signed) deck.AddComponent<SignedDeck>();
        }

        private void Wall(float x0, float x1, float z0, float z1)
        {
            Box("Wall", x0, x1, -25f, 10f, z0, z1, Obstacles, true, true);
        }

        private void Box(string name, float x0, float x1, float y0, float y1, float z0, float z1, int layer, bool rock, bool wall)
        {
            GameObject box = GameObject.CreatePrimitive(PrimitiveType.Cube);
            _made.Add(box);
            box.name = name;
            box.layer = layer;
            if (rock) box.tag = "Rock";
            box.transform.position = new Vector3((x0 + x1) * 0.5f, (y0 + y1) * 0.5f, (z0 + z1) * 0.5f);
            box.transform.localScale = new Vector3(x1 - x0, y1 - y0, z1 - z0);
            if (wall) box.AddComponent<LodgeWall>();
        }

        private IndoorZone Zone(IndoorKind kind, Vector3 center, Vector3 size, float ceiling)
        {
            var go = new GameObject("Zone " + kind);
            _made.Add(go);
            var zone = go.AddComponent<IndoorZone>();
            zone.Kind = kind;
            zone.Center = center;
            zone.Size = size;
            zone.CeilingY = ceiling;
            return zone;
        }

        /// <summary>A level floor and a room 8 m wide from z 40 to 70 with a 2.8 m ceiling under a deck that could be ridden.</summary>
        private void LowRoom()
        {
            Floor(0f);
            Wall(-5f, -4f, 40f, 70f);
            Wall(4f, 5f, 40f, 70f);
            Slab("Roof", 8f, 30f, new Vector3(0f, 3f, 55f), 0f, true);
            Zone(IndoorKind.OpenAir, new Vector3(0f, 10f, 60f), new Vector3(40f, 30f, 80f), 0f);
            Zone(IndoorKind.LowRoof, new Vector3(0f, 0.9f, 54.5f), new Vector3(8f, 3.8f, 41f), 2.8f);
        }

        private IEnumerator RideUp(bool signed, System.Action<float> atTheTop)
        {
            Floor(0f);
            Quaternion up = Quaternion.Euler(-20f, 0f, 0f);
            Slab("Ramp", 10f, 15f, new Vector3(0f, 0f, 10f) + up * new Vector3(0f, 0f, 7.5f), -20f, signed);
            yield return SetOff(0f, 5f);
            Go(55f, 0f);
            yield return Until(() => _rider.transform.position.z > 23f, 3f);
            Assert.Greater(_rider.transform.position.y, 4f, "up the ramp");
            atTheTop(_physics.CurrentSpeedKmh);
        }

        /// <summary>Built and woken as the scene wakes its rider, with the camera at the eyes; then a run is started and the board settles.</summary>
        private IEnumerator SetOff(float x, float z, float? y = null)
        {
            _rider = new GameObject("Player");
            _rider.SetActive(false);
            _rider.tag = "Player";
            _rider.layer = Player;
            Physics.SyncTransforms();
            float feet = y ?? (Physics.Raycast(new Vector3(x, 2f, z), Vector3.down, out RaycastHit hit, 40f, 1 << Ground) ? hit.point.y + 0.1f : 0.1f);
            _rider.transform.SetPositionAndRotation(new Vector3(x, feet, z), Quaternion.identity);

            var controller = _rider.AddComponent<CharacterController>();
            controller.height = 1.8f;
            controller.radius = 0.5f;
            controller.center = new Vector3(0f, 0.9f, 0f);
            controller.stepOffset = 0.3f;
            controller.skinWidth = 0.08f;
            _rider.AddComponent<PlayerInput>();
            _physics = _rider.AddComponent<SnowboardPhysics>();
            _physics.GroundMask = 1 << Ground;
            _rider.AddComponent<JumpController>();
            _crash = _rider.AddComponent<CrashHandler>();
            _rider.AddComponent<TrickController>();
            _rider.AddComponent<RailGrindController>();
            _rider.AddComponent<PlayerController>();

            var holder = new GameObject("CameraHolder");
            holder.transform.SetParent(_rider.transform, false);
            holder.transform.localPosition = new Vector3(0f, 1.6f, 0f);
            var eye = new GameObject("MainCamera");
            eye.transform.SetParent(holder.transform, false);
            eye.AddComponent<Camera>();
            _lens = eye.transform;
            _view = holder.AddComponent<FirstPersonCamera>();

            _rider.SetActive(true);
            _manager.SetPlayerReference(_rider.transform);
            yield return null;
            _manager.StartRun(GameMode.Standard);
            yield return Frames(3);
            _physics.OnMotionReset += () => _motionResets++;
        }

        /// <summary>Riding at kmh, the nose degrees to the right of straight downhill.</summary>
        private void Go(float kmh, float degrees)
        {
            _rider.transform.rotation = Quaternion.Euler(0f, degrees, 0f);
            _physics.ApplyBoost(kmh / 3.6f - _physics.CurrentSpeed);
        }

        private float Yaw() => Mathf.DeltaAngle(0f, _rider.transform.eulerAngles.y);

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
