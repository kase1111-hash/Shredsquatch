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
    /// Solid fences and rails met by a real rider (FenceSolids, BounceFence, CrashHandler): a glancing one is
    /// bounced off and rides on, on the side they came from; one straight into it at speed goes down; a tap
    /// hop goes over; a rail's side bounces like a fence; and a cable high over the snow is ridden under. A
    /// rider put together in code on a simulated keyboard; every frame is 1/60 s.
    /// </summary>
    [TestFixture]
    public class FenceBounceTests : InputTestFixture
    {
        private const float Frame = 1f / 60f;
        private const float Grade = 0.2f;

        private readonly List<GameObject> _made = new List<GameObject>();
        private float _savedCaptureDeltaTime;
        private GameManager _manager;
        private GameObject _rider;
        private SnowboardPhysics _physics;
        private CrashHandler _crash;
        private RailGrindController _grind;
        private Keyboard _keyboard;

        [SetUp]
        public override void Setup()
        {
            base.Setup();
            InputClock.PastPlayModeEntry(this);     // or a press can vanish (InputClock)
            _keyboard = InputSystem.AddDevice<Keyboard>();
            ControlScheme.SetTouch(false);
            _savedCaptureDeltaTime = Time.captureDeltaTime;
            Time.captureDeltaTime = Frame;
            _manager = Make("GameManager").AddComponent<GameManager>();
        }

        [TearDown]
        public override void TearDown()
        {
            if (_rider != null) Object.DestroyImmediate(_rider);
            for (int i = _made.Count - 1; i >= 0; i--)
            {
                if (_made[i] != null) Object.DestroyImmediate(_made[i]);
            }
            _made.Clear();
            Time.captureDeltaTime = _savedCaptureDeltaTime;
            Time.timeScale = 1f;
            ControlScheme.SetTouch(false);
            base.TearDown();
        }

        [UnityTest]
        public IEnumerator AGlance_IsBouncedOff_AndRidesOn([Values(-1f, 1f)] float side, [Values(FenceMaterial.Wood, FenceMaterial.Net)] FenceMaterial material)
        {
            Slope();
            Fence(material);
            yield return Ready(new Vector3(3f * side, 0f, 20f), Difficulty.Normal);
            Head(60f, -10f * side);

            float nearest = 99f;
            for (int i = 0; i < 180; i++)
            {
                yield return null;
                Assert.IsFalse(_crash.IsDown, "no wipeout");
                float off = _rider.transform.position.x * side;
                nearest = Mathf.Min(nearest, off);
                Assert.Greater(off, 0.3f, "never through it");
            }
            Assert.Less(nearest, 0.9f, "it was touched");
            Assert.Greater(_rider.transform.position.x * side, 0.75f, "and left again");
            Assert.Greater(_physics.CurrentSpeedKmh, 40f, "with most of the speed kept");
        }

        [UnityTest]
        public IEnumerator StraightIntoIt_AtSpeed_IsAWipeout()
        {
            Slope();
            Fence(FenceMaterial.Wood);
            yield return Ready(new Vector3(-6f, 0f, 20f), Difficulty.Normal);
            Head(80f, 60f);
            for (int i = 0; i < 90 && !_crash.IsDown; i++) yield return null;
            Assert.IsTrue(_crash.IsDown);
            Assert.AreEqual(WipeoutCause.Obstacle, _crash.LastCause);
        }

        [UnityTest]
        public IEnumerator SlowlyInto_AtAnyAngle_IsNoWipeout([Values(45f, 80f)] float angle)
        {
            Slope();
            Fence(FenceMaterial.Wood);
            yield return Ready(new Vector3(-4f, 0f, 20f), Difficulty.Normal);
            Head(30f, angle);
            for (int i = 0; i < 240; i++)
            {
                yield return null;
                Assert.IsFalse(_crash.IsDown);
                Assert.Less(_rider.transform.position.x, 0f, "still on its side");
            }
            Assert.Greater(_rider.transform.position.z, 30f, "and not held there");
        }

        [UnityTest]
        public IEnumerator ATapHop_GoesOverIt()
        {
            Slope();
            Fence(FenceMaterial.Net);
            yield return Ready(new Vector3(-6f, 0f, 20f), Difficulty.Normal);
            Head(45f, 30f);
            for (int i = 0; i < 240 && _rider.transform.position.x < -0.36f * Mathf.Max(3f, _physics.Velocity.x); i++) yield return null;
            Press(_keyboard.spaceKey, queueEventOnly: true);
            yield return null;
            Release(_keyboard.spaceKey, queueEventOnly: true);
            for (int i = 0; i < 90; i++)
            {
                yield return null;
                Assert.IsFalse(_crash.IsDown);
            }
            Assert.Greater(_rider.transform.position.x, 1f, "on the other side");
            Assert.IsTrue(_physics.IsGrounded, "and down again");
        }

        [UnityTest]
        public IEnumerator ARailsSide_BouncesToo_AndIsNoGrind()
        {
            Slope();
            Rail(0.9);
            yield return Ready(new Vector3(-3.5f, 0f, 45f), Difficulty.Normal);
            Head(60f, 12f);
            for (int i = 0; i < 150; i++)
            {
                yield return null;
                Assert.IsFalse(_crash.IsDown);
                Assert.IsFalse(_grind.IsGrinding, "nobody gets onto it from the snow beside it");
                Assert.Less(_rider.transform.position.x, -0.2f, "nor through it");
            }
        }

        [UnityTest]
        public IEnumerator AHighCable_IsRiddenUnder()
        {
            Slope();
            Rail(3.2);
            yield return Ready(new Vector3(-6f, 0f, 45f), Difficulty.Normal);
            Head(50f, 25f);
            for (int i = 0; i < 240 && _rider.transform.position.x < 3f; i++)
            {
                yield return null;
                Assert.IsFalse(_crash.IsDown || _grind.IsGrinding);
            }
            Assert.GreaterOrEqual(_rider.transform.position.x, 3f, "straight through under it");
        }

        #region The arena and the rider

        private GameObject Make(string name)
        {
            var made = new GameObject(name);
            _made.Add(made);
            return made;
        }

        // Falls Grade a metre toward +Z through the origin
        private void Slope()
        {
            GameObject slope = GameObject.CreatePrimitive(PrimitiveType.Cube);
            _made.Add(slope);
            slope.name = "Slope";
            Quaternion tilt = Quaternion.Euler(Mathf.Atan(Grade) * Mathf.Rad2Deg, 0f, 0f);
            slope.transform.rotation = tilt;
            slope.transform.position = tilt * new Vector3(0f, -0.5f, 150f);
            slope.transform.localScale = new Vector3(60f, 1f, 500f);
        }

        // 160 m of fence down x = 0
        private void Fence(FenceMaterial material)
        {
            var runs = new FenceRuns();
            for (int z = 0; z < 160; z += 4)
            {
                runs.Add(new Shredsquatch.Art.Vec3(0f, -Grade * z, z), new Shredsquatch.Art.Vec3(0f, -Grade * (z + 4), z + 4), 1.1f);
            }
            var boxes = new List<FenceBox>();
            runs.Boxes(FenceBoxes.ThinHalf, boxes);
            FenceSolids.Build(Make("Fences").transform, boxes, material);
        }

        // A cable down x = 0 from z 20, this high over the snow
        private void Rail(double height)
        {
            RailLineSpec spec = RailLineSpec.Straight(RailLineLook.SteelCable, 0, 20, 0, 270);
            spec.Ground = (x, z) => -Grade * z;
            spec.Height = height;
            RailLineBuilder.Build(Make("Lines").transform, spec);
        }

        private IEnumerator Ready(Vector3 place, Difficulty difficulty)
        {
            _rider = new GameObject("Player") { tag = "Player" };
            _rider.SetActive(false);
            _rider.transform.position = new Vector3(place.x, -Grade * place.z + 0.05f, place.z);
            var controller = _rider.AddComponent<CharacterController>();
            controller.height = 1.8f;
            controller.radius = 0.5f;
            controller.center = new Vector3(0f, 0.9f, 0f);
            _rider.AddComponent<PlayerInput>();
            _physics = _rider.AddComponent<SnowboardPhysics>();
            _rider.AddComponent<JumpController>();
            _crash = _rider.AddComponent<CrashHandler>();
            _rider.AddComponent<TrickController>();
            _grind = _rider.AddComponent<RailGrindController>();
            _rider.AddComponent<PlayerController>();
            _rider.SetActive(true);
            _manager.SetPlayerReference(_rider.transform);
            Physics.SyncTransforms();
            yield return null;
            _manager.StartRun(GameMode.Standard, difficulty);
            yield return null;
            yield return null;
        }

        // Off at this speed, this many degrees to the right of straight down
        private void Head(float kmh, float degrees)
        {
            _physics.SetSpeedAfterRecovery(kmh, Quaternion.Euler(0f, degrees, 0f) * Vector3.forward);
        }

        #endregion
    }
}
