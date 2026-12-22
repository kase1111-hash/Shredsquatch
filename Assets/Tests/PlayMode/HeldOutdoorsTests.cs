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
    /// A rider on the bare mountain is held by nothing: the upright end of something built on the snow (the
    /// town's terraces) is ridden round without a wipeout, a kerb is still ridden over, and out of a pocket of
    /// rock with no way on the watchdog puts them on open snow below it, unless they brake. Every frame is
    /// 1/60 s of game time.
    /// </summary>
    [TestFixture]
    public class HeldOutdoorsTests : InputTestFixture
    {
        private const float Frame = 1f / 60f;
        private const float StartZ = 40f;
        private const int Ground = 8, Obstacles = 10;

        private readonly List<GameObject> _made = new List<GameObject>();
        private Keyboard _keyboard;
        private float _savedCaptureDeltaTime;
        private GameObject _managerObject;
        private GameManager _manager;
        private TerrainGenerator _terrain;
        private GameObject _rider;
        private SnowboardPhysics _physics;
        private CrashHandler _crash;

        [SetUp]
        public override void Setup()
        {
            base.Setup();
            InputClock.PastPlayModeEntry(this);     // or a press can vanish (InputClock)
            _keyboard = InputSystem.AddDevice<Keyboard>();
            InputSystem.AddDevice<Mouse>();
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
        public IEnumerator TheEndOfATerrace_IsRiddenRound_OnTheSideAwayFromItsShop([Values(-2.6f, 0f, 2.6f)] float across)
        {
            Mountain();

            // As in the town: 6.5 m wide, a shop along its far side. The slope rises across it, so it is made high
            // enough at the middle to stand clear of the snow by more than a step at its open side too
            const float face = StartZ + 12f;
            Box("Terrace", -3.25f, 3.25f, 1.6f, face, face + 20f, Ground, false);
            Box("Shop", 3.25f, 17f, 7f, face, face + 20f, Obstacles, true);
            yield return SetOff(across);
            _physics.ApplyBoost(60f / 3.6f);

            float touchedAt = -1f, slowest = float.MaxValue;
            for (int i = 0; i < 240 && X() > -3.6f; i++)
            {
                yield return null;
                Assert.IsFalse(_crash.IsDown, "a terrace is no wipeout");
                if (touchedAt < 0f && _crash.OnFace) touchedAt = Time.time;
                if (touchedAt >= 0f) slowest = Mathf.Min(slowest, _physics.CurrentSpeedKmh);
            }
            Assert.GreaterOrEqual(touchedAt, 0f, "the rider met the end of the terrace");
            Assert.LessOrEqual(X(), -3.6f, "past its open side, not against the shop");
            Assert.Less(Time.time - touchedAt, 1.6f, "and at once");
            Assert.Greater(slowest, 13f, "a knock, never a stop");

            yield return Until(() => Z() > face + 5f, 6f);
            Assert.Greater(Z(), face + 5f, "and on down the mountain beside it");
            Assert.IsFalse(_crash.IsDown);
        }

        [UnityTest]
        public IEnumerator AKerb_IsStillRiddenOver()
        {
            Mountain();
            const float face = StartZ + 10f;
            Box("Kerb", -4f, 4f, 0.2f, face, face + 0.6f, Ground, false);
            yield return SetOff(0f);
            _physics.ApplyBoost(40f / 3.6f);

            yield return Until(() => Z() > face + 5f, 4f);
            Assert.Greater(Z(), face + 5f);
            Assert.AreEqual(0f, X(), 0.6f, "straight over it");
            Assert.IsFalse(_crash.IsDown);
        }

        [UnityTest]
        public IEnumerator InAPocketOfRock_TheRiderIsPutOnOpenSnowBelowIt()
        {
            Mountain();
            Pocket();
            yield return SetOff(0f);

            yield return Until(() => Z() > StartZ + 8f, 14f);
            Assert.Greater(Z(), StartZ + 8f, "out of the pocket, on the way down the mountain");
            Assert.Less(Z(), StartZ + 60f, "and not far down it");
            Assert.IsFalse(_crash.IsDown);

            float from = Z();
            yield return Frames(90);
            Assert.Greater(Z(), from + 4f, "riding on");
        }

        [UnityTest]
        public IEnumerator InThePocket_WithTheBrakesOn_TheRiderIsLeftWhereTheyStand()
        {
            Mountain();
            Pocket();
            yield return SetOff(0f);
            Press(_keyboard.sKey, queueEventOnly: true);
            yield return Frames(8 * 60);
            Assert.Less(Z(), StartZ + 8f, "someone who brakes means to stand there");
            Release(_keyboard.sKey, queueEventOnly: true);
        }

        #region The mountain, the things on it and the rider

        // Three walls of rock, open only uphill: the heading never turns back up there
        private void Pocket()
        {
            Box("RockLeft", -3f, -1.2f, 4f, StartZ - 2f, StartZ + 6f, Obstacles, true);
            Box("RockRight", 1.2f, 3f, 4f, StartZ - 2f, StartZ + 6f, Obstacles, true);
            Box("RockAhead", -3f, 3f, 4f, StartZ + 4f, StartZ + 6f, Obstacles, true);
        }

        private float X() => _rider.transform.position.x;
        private float Z() => _rider.transform.position.z;

        /// <summary>The bare mountain round the rider's start.</summary>
        private void Mountain()
        {
            _rider = new GameObject("Player");
            _rider.SetActive(false);
            _rider.tag = "Player";
            _rider.transform.position = new Vector3(0f, 0f, StartZ);

            var terrainObject = new GameObject("TerrainGenerator");
            _made.Add(terrainObject);
            _terrain = terrainObject.AddComponent<TerrainGenerator>();
            _terrain.Features.Enabled = false;
            _terrain.SetPlayerReference(_rider.transform);
            _terrain.GenerateInitialChunks();
        }

        private float SnowAt(float x, float z)
        {
            Assert.IsTrue(_terrain.TryGetSurfaceHeight(x, z, out float ground), "loaded snow");
            return ground;
        }

        /// <summary>A box whose top stands high metres over the snow at the middle of its uphill side.</summary>
        private void Box(string name, float x0, float x1, float high, float z0, float z1, int layer, bool rock)
        {
            const float deep = 12f;
            float top = SnowAt((x0 + x1) * 0.5f, z0) + high;
            GameObject box = GameObject.CreatePrimitive(PrimitiveType.Cube);
            _made.Add(box);
            box.name = name;
            box.layer = layer;
            if (rock) box.tag = "Rock";
            box.transform.position = new Vector3((x0 + x1) * 0.5f, top - deep * 0.5f, (z0 + z1) * 0.5f);
            box.transform.localScale = new Vector3(x1 - x0, deep, z1 - z0);
        }

        private IEnumerator SetOff(float x)
        {
            _rider.transform.SetPositionAndRotation(new Vector3(x, SnowAt(x, StartZ) + 0.05f, StartZ), Quaternion.identity);
            var controller = _rider.AddComponent<CharacterController>();
            controller.height = 1.8f;
            controller.radius = 0.5f;
            controller.center = new Vector3(0f, 0.9f, 0f);
            controller.stepOffset = 0.3f;
            controller.skinWidth = 0.08f;
            _rider.AddComponent<PlayerInput>();
            _physics = _rider.AddComponent<SnowboardPhysics>();
            _rider.AddComponent<JumpController>();
            _crash = _rider.AddComponent<CrashHandler>();
            _rider.AddComponent<TrickController>();
            _rider.AddComponent<RailGrindController>();
            _rider.AddComponent<PlayerController>();
            Physics.SyncTransforms();

            _rider.SetActive(true);
            _manager.SetPlayerReference(_rider.transform);
            yield return null;
            _manager.StartRun(GameMode.Standard);
            yield return Frames(3);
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
