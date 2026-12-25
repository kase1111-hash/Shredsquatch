using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.TestTools;
using Shredsquatch.Core;
using Shredsquatch.Player;
using Shredsquatch.Terrain;
using Shredsquatch.Tricks;
using PlayerInput = Shredsquatch.Player.PlayerInput;

namespace Shredsquatch.Tests.PlayMode
{
    /// <summary>
    /// The ice river on real chunks, ridden: the ice is a deck at the height of the banks with holes in it, whoever rides into one lands on the bed
    /// on their feet, and a log leads back up: on Easy without a hand on the controls. Every frame is 1/60 s of game time.
    /// </summary>
    [TestFixture]
    public class IceRiverRideTests : InputTestFixture
    {
        private const float Frame = 1f / 60f;
        private const int Seed = 42, Ground = 8, Player = 9;
        private const float ChunkSize = 256f;
        private const int Empty = 3;        // a hole of this river with no log in it

        private readonly List<GameObject> _made = new List<GameObject>();
        private float _savedCaptureDeltaTime;
        private bool _savedThirdPerson;
        private GameManager _manager;
        private TerrainGenerator _terrain;
        private GameObject _rider;
        private SnowboardPhysics _physics;
        private CrashHandler _crash;
        private double _start;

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
            CourseOrigin.Reset();
            _manager = Make("GameManager").AddComponent<GameManager>();
            _start = IceRiverLayout.Start(0);
        }

        [TearDown]
        public override void TearDown()
        {
            // Gone before the Input System is put back, so the rider's actions let go of the devices
            if (_rider != null) Object.DestroyImmediate(_rider);
            for (int i = _made.Count - 1; i >= 0; i--)
            {
                if (_made[i] != null) Object.DestroyImmediate(_made[i]);
            }
            _made.Clear();
            CourseOrigin.Reset();
            GameSettings.ThirdPerson = _savedThirdPerson;
            Time.captureDeltaTime = _savedCaptureDeltaTime;
            Time.timeScale = 1f;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            ControlScheme.SetTouch(false);
            base.TearDown();
        }

        [UnityTest]
        public IEnumerator TheIce_IsADeckOverTheBed_WithHolesInIt()
        {
            RiverHole hole = IceRiverLayout.Hole(Seed, 0, 0, Empty);
            yield return River(hole.V - 60f, hole.V + 60f);

            float beside = IceRiverLayout.CentreX(Seed, 0, 0, hole.V) - Mathf.Sign(hole.U) * 14f, z = Z(hole.V);
            Assert.IsTrue(Physics.Raycast(new Vector3(beside, Top(hole.V) + 3f, z), Vector3.down, out RaycastHit top, 30f, 1 << Ground, QueryTriggerInteraction.Ignore));
            Assert.AreEqual(Top(hole.V), top.point.y, 0.06f);
            Assert.IsNotNull(top.collider.GetComponent<IceRiverSheet>());
            Assert.IsNotNull(top.collider.GetComponentInParent<IceDeck>(), "it is ice");
            Assert.IsNotNull(top.collider.GetComponentInParent<SignedDeck>());

            // Whoever stands on the mountain finds the bed through it
            Assert.IsTrue(RoofDeck.TryGround(new Vector3(beside, Top(hole.V) + 3f, z), 30f, 1 << Ground, out RaycastHit bed));
            Assert.AreEqual((float)IceRiverLayout.Depth, top.point.y - bed.point.y, 0.3f);

            // Out on the bank, where the ice lies under the snow, they find that
            float bank = IceRiverLayout.CentreX(Seed, 0, 0, hole.V) + 34f;
            Assert.IsTrue(RoofDeck.TryGround(new Vector3(bank, Top(hole.V) + 3f, z), 30f, 1 << Ground, out RaycastHit snow));
            Assert.AreEqual(Top(hole.V), snow.point.y, 0.3f);

            // Up from the bed there is a vault that hurts nobody, and in the hole nothing
            Assert.IsTrue(Physics.Raycast(bed.point + Vector3.up, Vector3.up, out RaycastHit vault, 14f, 1 << Ground, QueryTriggerInteraction.Ignore));
            Assert.IsTrue(SoftWall.Is(vault.collider));
            float open = IceRiverLayout.CentreX(Seed, 0, 0, hole.V) + hole.U;
            Assert.IsTrue(Physics.Raycast(new Vector3(open, Top(hole.V) + 3f, z), Vector3.down, out RaycastHit through, 30f, 1 << Ground, QueryTriggerInteraction.Ignore));
            Assert.Less(through.point.y, Top(hole.V) - 10f, "open");
            Assert.IsNotNull(through.collider.GetComponent<TerrainChunk>());

            Assert.IsTrue(IndoorZone.InTunnel(bed.point), "on the bed is in the tunnel");
            Assert.IsFalse(IndoorZone.InTunnel(top.point), "on the ice is not");
            Assert.AreEqual(UnderKind.IceTunnel, IndoorZone.Over(bed.point + Vector3.up).Under);
        }

        [UnityTest]
        public IEnumerator TheGauntletsStretch_IsSnow_NotIce()
        {
            const float v = 1340f;
            yield return River(v - 20f, v + 20f);
            Assert.IsTrue(Physics.Raycast(new Vector3(IceRiverLayout.CentreX(Seed, 0, 0, v), Top(v) + 3f, Z(v)), Vector3.down, out RaycastHit top, 30f, 1 << Ground, QueryTriggerInteraction.Ignore));
            Assert.IsNotNull(top.collider.GetComponent<IceRiverSheet>());
            Assert.IsNull(top.collider.GetComponentInParent<IceDeck>());
        }

        [UnityTest]
        public IEnumerator RidingIntoAHole_LandsOnTheBed_OnTheirFeet()
        {
            RiverHole hole = IceRiverLayout.Hole(Seed, 0, 0, Empty);
            Assert.IsTrue(hole.Log < 0 && hole.Slide < 0, "nothing in it to land on");
            float lip = hole.V - hole.HalfLong, x = IceRiverLayout.CentreX(Seed, 0, 0, lip) + hole.U;
            yield return River(lip - 60f, hole.V + 160f);
            yield return SetOff(x, lip - 14f, Top(lip - 14f));
            Go(60f);
            bool fell = false;
            float until = Time.time + 6f;
            while (Time.time < until)
            {
                yield return null;
                Assert.IsFalse(_crash.IsDown, $"down at {_rider.transform.position.z - _start:F0}");
                RiverLevel level = Level();
                if (level == RiverLevel.Under) fell = true;
                if (fell && _physics.IsGrounded) break;
            }
            Assert.IsTrue(fell, "through the hole");
            Assert.IsTrue(_physics.IsGrounded, "and down on the bed");
            yield return Frames(30);
            Assert.IsFalse(_crash.IsDown, "on their feet");
            Assert.AreEqual(RiverLevel.Under, Level());
        }

        [UnityTest]
        public IEnumerator RidingOnToALog_ComesUpOnTheIce_WithNoHandOnTheControls_OnEasy()
        {
            yield return UpTheFirstLog(Difficulty.Easy, false);
        }

        // From Normal up a log tilts like any other rail (GrindTilt), and it takes steering to stay on it
        [UnityTest]
        public IEnumerator RidingOnToALog_ComesUpOnTheIce_ForWhoeverSteers_OnNormal()
        {
            yield return UpTheFirstLog(Difficulty.Normal, true);
        }

        private IEnumerator UpTheFirstLog(Difficulty difficulty, bool steers)
        {
            RiverLog log = IceRiverLayout.Log(Seed, 0, 0, 0);
            float from = log.FootV - 14f;
            yield return River(from - 20f, log.TipV + 60f);
            yield return SetOff(log.X, from, Top(from) - (float)IceRiverLayout.DepthAt(from), difficulty);
            var grind = _rider.GetComponent<RailGrindController>();
            Assert.AreEqual(RiverLevel.Under, Level());
            Go(75f);
            float until = Time.time + 8f;
            while (Time.time < until && !(Level() == RiverLevel.Top && _physics.IsGrounded && _rider.transform.position.z > Z(log.TipV + 2f)))
            {
                if (steers)
                {
                    // Against the tilt: + is to the left
                    float tilt = grind.IsGrinding ? grind.Balance : 0f;
                    InputSystem.QueueStateEvent(Keyboard.current, tilt > 0.06f ? new KeyboardState(Key.D) : tilt < -0.06f ? new KeyboardState(Key.A) : new KeyboardState());
                    InputSystem.Update();
                }
                yield return null;
                Assert.IsFalse(_crash.IsDown, $"down at {_rider.transform.position.z - _start:F0}");
            }
            Assert.AreEqual(RiverLevel.Top, Level(), "up on the ice");
            Assert.AreEqual(Top(_rider.transform.position.z - (float)_start), _rider.transform.position.y, 0.5f);
        }

        #region The river and the rider

        private GameObject Make(string name)
        {
            var obj = new GameObject(name);
            _made.Add(obj);
            return obj;
        }

        private float Z(float v) => (float)(_start + v);

        // World height of the top of the ice at v
        private float Top(float v) => CourseOrigin.WorldY(_terrain.SettledHeight - CourseMap.Drop(_start + v));

        private RiverLevel Level()
        {
            Vector3 at = _rider.transform.position;
            Assert.IsTrue(_terrain.TryGetGroundHeight(at.x, at.z, out float ground));
            return IceRiverLayout.LevelAt(Seed, new TerrainFeatureSettings(), at.x, at.y, at.z, ground);
        }

        // The chunks of lane 0 that hold these metres of the section, with all that is built on them
        private IEnumerator River(float from, float to)
        {
            _terrain = Make("TerrainGenerator").AddComponent<TerrainGenerator>();
            // The scene's own hills: how high the ice lies depends on them
            Set("_heightMultiplier", 50f);
            Set("_noiseScale", 200f);
            Set("_chunkResolution", 65);
            _terrain.SetSeed(Seed);
            yield return null;
            MethodInfo generate = typeof(TerrainGenerator).GetMethod("GenerateChunk", BindingFlags.Instance | BindingFlags.NonPublic, null, new[] { typeof(Vector2Int) }, null);
            MethodInfo go = typeof(TerrainGenerator).GetMethod("Sections_Continue", BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(generate, "TerrainGenerator.GenerateChunk");
            Assert.IsNotNull(go, "TerrainGenerator.Sections_Continue");
            int steps = 20;
            for (int row = Mathf.RoundToInt((float)(_start + from) / ChunkSize); row <= Mathf.RoundToInt((float)(_start + to) / ChunkSize); row++)
            {
                generate.Invoke(_terrain, new object[] { new Vector2Int(0, row) });
                steps += 20;
                yield return null;
            }
            // Made without the scene's prefab, whose layer this is
            foreach (TerrainChunk chunk in Object.FindObjectsByType<TerrainChunk>(FindObjectsSortMode.None)) chunk.gameObject.layer = Ground;
            for (int i = 0; i < steps; i++) go.Invoke(_terrain, null);
            yield return null;
            Physics.SyncTransforms();
        }

        private void Set(string name, object value)
        {
            FieldInfo field = typeof(TerrainGenerator).GetField(name, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(field, name + " was renamed: update this test");
            field.SetValue(_terrain, value);
        }

        /// <summary>Built and woken as the scene wakes its rider, with the camera at the eyes; then a run is started and the board settles.</summary>
        private IEnumerator SetOff(float x, float v, float y, Difficulty difficulty = Difficulty.Normal)
        {
            _rider = new GameObject("Player");
            _rider.SetActive(false);
            _rider.tag = "Player";
            _rider.layer = Player;
            _rider.transform.SetPositionAndRotation(new Vector3(x, y + 0.1f, Z(v)), Quaternion.identity);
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
            holder.AddComponent<FirstPersonCamera>();

            _rider.SetActive(true);
            _manager.SetPlayerReference(_rider.transform);
            yield return null;
            _manager.StartRun(GameMode.Standard, difficulty);
            yield return Frames(3);
        }

        // Straight down the mountain at kmh
        private void Go(float kmh)
        {
            _rider.transform.rotation = Quaternion.identity;
            _physics.ApplyBoost(kmh / 3.6f - _physics.CurrentSpeed);
        }

        private static IEnumerator Frames(int count)
        {
            for (int i = 0; i < count; i++) yield return null;
        }

        #endregion
    }
}
