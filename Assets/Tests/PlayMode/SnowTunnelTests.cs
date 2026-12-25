using System.Collections;
using System.Collections.Generic;
using System.Reflection;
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
    /// A real snow tunnel of the glacier (SnowTunnelBodies) on an even slope: it is ridden through and up its banks, over its
    /// hump and in at a hole in its roof, and nobody is hurt. Nothing is pressed. Every frame is 1/60 s of game time.
    /// </summary>
    [TestFixture]
    public class SnowTunnelTests : InputTestFixture
    {
        private const float Frame = 1f / 60f;
        private const int Ground = 8, Player = 9;
        private const float Grade = 0.3f;

        // The tunnel's own z of its mouth is the world's 0, and its middle the world's x 0
        private SnowTunnel _tunnel;

        private readonly List<GameObject> _made = new List<GameObject>();
        private float _savedCaptureDeltaTime;
        private bool _savedThirdPerson;

        private GameObject _managerObject;
        private GameManager _manager;
        private GameObject _rider;
        private SnowboardPhysics _physics;
        private CrashHandler _crash;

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
        public IEnumerator Through_FastAndCrooked_UpTheBanks_AndOutAtTheEnd([Values(60f, 130f)] float kmh, [Values(-30f, 30f)] float degrees)
        {
            Lay();
            yield return SetOff(0f, 4f, FloorY(4f));
            Go(kmh, degrees);

            float widest = 0f, late = 0f, end = (float)(_tunnel.EndZ - _tunnel.StartZ), until = Time.time + 60f;
            while (_rider.transform.position.z < end && Time.time < until)
            {
                yield return null;
                Vector3 at = _rider.transform.position;
                Assert.IsFalse(_crash.IsDown, "nobody is hurt in there");
                Assert.Less(Mathf.Abs(at.x), (float)_tunnel.Shape.Half, "nor goes through the wall at " + at.z);
                Assert.Less(at.y, FloorY(at.z) + (float)_tunnel.Shape.High, "nor through the roof at " + at.z);
                if (at.z > 12f && at.z < end - 12f) Assert.AreEqual(UnderKind.SnowTunnel, IndoorZone.Tunnel, "in the tunnel at " + at.z + ", " + at.x);
                widest = Mathf.Max(widest, Mathf.Abs(at.x));
                if (at.z > end - 120f) late = Mathf.Max(late, Mathf.Abs(at.x));
            }
            Assert.GreaterOrEqual(_rider.transform.position.z, end, "out at the other end");
            Assert.Greater(widest, (float)_tunnel.Shape.BankU - 1f, "up the bank");
            Assert.Less(late, (float)_tunnel.Shape.BankU - 0.5f, "and down again");
        }

        [UnityTest]
        public IEnumerator PastTheMouth_UpTheRidge_AndOverTheHump([Values(8f, 9.5f)] float x)
        {
            Lay();
            float from = -(float)SnowTunnel.Lead - 15f;
            yield return SetOff(x, from, FloorY(from));
            Go(90f, 0f);
            float highest = 0f, until = Time.time + 6f;
            while (_rider.transform.position.z < 100f && Time.time < until)
            {
                yield return null;
                Vector3 at = _rider.transform.position;
                Assert.IsFalse(_crash.IsDown, "its uphill end is no wall");
                highest = Mathf.Max(highest, at.y - FloorY(at.z));
                if (at.y - FloorY(at.z) > (float)_tunnel.Shape.HumpAt(at.x) - 0.3f && at.z > 5f) Assert.AreEqual(UnderKind.None, IndoorZone.Tunnel, "on it is not in it");
            }
            Assert.GreaterOrEqual(_rider.transform.position.z, 60f, "on down the mountain");
            Assert.Greater(highest, 1f, "up on the snow of it");
        }

        [UnityTest]
        public IEnumerator InAtAHole_IsADropIn_NotAWipeout()
        {
            Lay();
            SnowTunnelHole hole = _tunnel.HoleAt(1);
            float middle = (float)(hole.Z - _tunnel.StartZ);
            yield return SetOff(0f, middle, FloorY(middle) + (float)_tunnel.Shape.Top + 1f);
            float until = Time.time + 4f;
            while (!_physics.IsGrounded && Time.time < until) yield return null;
            yield return Frames(3);
            Assert.IsFalse(_crash.IsDown);
            Assert.IsTrue(IndoorZone.InTunnel(_rider.transform.position), "down on its floor");
        }

        [UnityTest]
        public IEnumerator TheHump_IsAFloor_ForWhoIsOnTopOfIt()
        {
            // The Sasquatch gets up on it by this (RideLevels.TryMound)
            Lay();
            yield return null;
            for (float z = 13f; z < 100f; z += 7f)     // past the rim of its mouth, which stands higher
            {
                _tunnel.NearestHole(_tunnel.StartZ + z, out double hole);
                foreach (float x in new[] { -10f, -7f, -4f, 0f, 4f, 7f, 10f })
                {
                    if (Mathf.Abs(x) < 5f && hole < 8.0) continue;
                    float top = FloorY(z) + (float)_tunnel.Shape.HumpAt(x);
                    Assert.IsTrue(RideLevels.TryMound(x, top, z, 2.5f, out float mound), $"on it at {x}, {z}");
                    Assert.AreEqual(top, mound, 0.4f, $"{x}, {z}");
                    if (Mathf.Abs(x) < 5f) Assert.IsFalse(RideLevels.TryMound(x, FloorY(z), z, 2.5f, out _), $"under it at {x}, {z}: the floor is the slope's");
                    else Assert.IsTrue(RideLevels.TryMound(x, FloorY(z), z, 20f, out _), $"and from its foot at {x}, {z}");
                }
            }
        }

        [UnityTest]
        public IEnumerator PutDownInsideOne_ItStandsAtOnce_AndIsTheFirstToBeSeen()
        {
            // The mountain itself, as a run that is ridden on with (CONTINUE) finds it
            const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;
            var holder = new GameObject("TerrainGenerator");
            _made.Add(holder);
            TerrainGenerator terrain = holder.AddComponent<TerrainGenerator>();
            typeof(TerrainGenerator).GetField("_loadDistance", Private).SetValue(terrain, 512f);
            typeof(TerrainGenerator).GetField("_unloadDistance", Private).SetValue(terrain, 768f);
            terrain.SetSeed(42);
            yield return null;

            var tunnels = new List<SnowTunnel>();
            SnowTunnelLayout.InRect(42, terrain.Features, -900, CourseMap.SectionStart(CourseSection.Glacier, 0), 900, CourseMap.SectionEnd(CourseSection.Glacier, 0), tunnels);
            Assert.Greater(tunnels.Count, 0);
            SnowTunnel tunnel = tunnels[0];
            float z = (float)(0.5 * (tunnel.HoleAt(4).Z + tunnel.HoleAt(5).Z)), x = (float)tunnel.CentreX(z);
            var rider = new GameObject("Rider");
            _made.Add(rider);
            rider.transform.position = new Vector3(x, 0f, z);
            terrain.SetPlayerReference(rider.transform);
            terrain.GenerateInitialChunks();
            Physics.SyncTransforms();

            var feet = new Vector3(x, terrain.GroundHeightAt(x, z), z);
            Assert.IsTrue(IndoorZone.InTunnel(feet), "in it, and not on open snow");
            Assert.IsTrue(Physics.Raycast(feet + Vector3.up, Vector3.up, 10f, 1 << Ground, QueryTriggerInteraction.Ignore), "its vault");
            foreach (Vector3 side in new[] { Vector3.left, Vector3.right })
            {
                Assert.IsTrue(Physics.Raycast(feet + 3f * Vector3.up, side, 10f, 1 << Ground, QueryTriggerInteraction.Ignore), "its walls");
            }

            // Then the looks of the stretch the rider is in, before anything of a chunk far off
            MethodInfo step = typeof(TerrainGenerator).GetMethod("SnowTunnels_Continue", Private);
            Assert.IsNotNull(step, "TerrainGenerator.SnowTunnels_Continue");
            Transform look = null;
            for (int i = 0; i < 10 && look == null; i++)
            {
                step.Invoke(terrain, null);
                foreach (TerrainChunk chunk in Object.FindObjectsByType<TerrainChunk>(FindObjectsSortMode.None))
                {
                    if (chunk.transform.Find("SnowTunnels") != null) look = chunk.transform;
                }
            }
            Assert.IsNotNull(look, "seen within a few frames");
            Assert.AreEqual(new Vector2Int(Mathf.RoundToInt(x / 256f), Mathf.RoundToInt(z / 256f)), look.GetComponent<TerrainChunk>().ChunkCoord);
        }

        [UnityTest]
        public IEnumerator ThroughARidgeOfTheCouloir_TheWayIsFree_AndTheMountainIsWholeOverIt()
        {
            const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;
            var holder = new GameObject("TerrainGenerator");
            _made.Add(holder);
            TerrainGenerator terrain = holder.AddComponent<TerrainGenerator>();
            typeof(TerrainGenerator).GetField("_loadDistance", Private).SetValue(terrain, 512f);
            typeof(TerrainGenerator).GetField("_unloadDistance", Private).SetValue(terrain, 768f);
            terrain.SetSeed(42);
            yield return null;

            SnowTunnel tunnel = SnowTunnelThrough.Of(42, 0, 0)[0];
            float middle = (float)tunnel.MiddleZ, x = (float)tunnel.CentreX(middle);
            var rider = new GameObject("Rider");
            _made.Add(rider);
            rider.transform.position = new Vector3(x, 0f, middle);
            terrain.SetPlayerReference(rider.transform);
            terrain.GenerateInitialChunks();

            // All of the couloir's rock, and what is left of the tunnel
            MethodInfo rock = typeof(TerrainGenerator).GetMethod("Couloir_Continue", Private), step = typeof(TerrainGenerator).GetMethod("SnowTunnels_Continue", Private);
            Assert.IsNotNull(rock, "TerrainGenerator.Couloir_Continue");
            for (int i = 0; i < 2000 && (bool)rock.Invoke(terrain, null); i++) { }
            for (int i = 0; i < 40; i++) step.Invoke(terrain, null);
            // The scene's chunk prefab is on the ground's layer; one made without it is not
            foreach (TerrainChunk chunk in Object.FindObjectsByType<TerrainChunk>(FindObjectsSortMode.None)) 
            {
                foreach (Transform part in chunk.transform) if (part.name == "SnowTunnelLid") part.gameObject.layer = Ground;
                chunk.gameObject.layer = Ground;
            }
            Physics.SyncTransforms();

            const int Solid = (1 << 0) | (1 << 10);
            for (double z = tunnel.TopZ - 10; z < tunnel.FootZ + 10; z += 3)
            {
                float at = (float)z, cx = (float)tunnel.CentreX(z);
                var feet = new Vector3(cx, terrain.GroundHeightAt(cx, at), at);
                Assert.IsTrue(Physics.Raycast(feet + 2f * Vector3.up, Vector3.down, out RaycastHit floor, 6f, 1 << Ground, QueryTriggerInteraction.Ignore), "a floor at " + (z - tunnel.StartZ));
                Assert.AreEqual(feet.y, floor.point.y, 0.3f, "the snow at " + (z - tunnel.StartZ));
                Assert.IsFalse(Physics.CheckSphere(feet + 1.5f * Vector3.up, 1.1f, Solid | (1 << Ground), QueryTriggerInteraction.Ignore), "nothing in the way at " + (z - tunnel.StartZ));
                if (z < tunnel.StartZ + 8 || z > tunnel.EndZ - 8) continue;
                Assert.IsTrue(IndoorZone.InTunnel(feet), "in it at " + (z - tunnel.StartZ));
                Assert.IsTrue(Physics.Raycast(feet + 2f * Vector3.up, Vector3.up, 10f, 1 << Ground, QueryTriggerInteraction.Ignore), "its vault at " + (z - tunnel.StartZ));
            }

            // From above there is the ridge as it ever was, and whoever asks for the mountain finds the floor
            float cut = (float)SnowTunnelThrough.CutAt(42, terrain.Features, x, middle), low = terrain.GroundHeightAt(x, middle);
            Assert.Greater(cut, 10f);
            var above = new Vector3(x, low + cut + 12f, middle);
            // The rock may stand higher still
            RaycastHit ridge = default;
            foreach (RaycastHit hit in Physics.RaycastAll(above, Vector3.down, 60f, 1 << Ground, QueryTriggerInteraction.Ignore))
                if (hit.collider.name == "SnowTunnelLid") ridge = hit;
            Assert.IsNotNull(ridge.collider, "the tunnel's lid");
            // Between the corners of the snow's square there: a ridge is steep, and a square of it is 4 m
            float least = float.MaxValue, most = float.MinValue;
            for (int corner = 0; corner < 4; corner++)
            {
                float gx = 4f * (Mathf.Floor(x / 4f) + (corner & 1)), gz = 4f * (Mathf.Floor(middle / 4f) + (corner >> 1));
                float whole = terrain.GroundHeightAt(gx, gz) + (float)SnowTunnelThrough.CutAt(42, terrain.Features, gx, gz);
                least = Mathf.Min(least, whole);
                most = Mathf.Max(most, whole);
            }
            Assert.That(ridge.point.y, Is.InRange(least - 0.3f, most + 0.3f), "the snow of the ridge");
        }

        #region Rig

        private static float FloorY(float z) => -Grade * z;

        private void Lay()
        {
            double start = CourseMap.SectionStart(CourseSection.Glacier, 0) + 200;
            _tunnel = new SnowTunnel(42, SnowTunnelPlace.Glacier, 0, 1, start, start + 500);
            double middle = _tunnel.CentreX(start);

            GameObject floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
            _made.Add(floor);
            floor.name = "Floor";
            floor.layer = Ground;
            Quaternion turn = Quaternion.Euler(Mathf.Atan(Grade) * Mathf.Rad2Deg, 0f, 0f);
            floor.transform.SetPositionAndRotation(new Vector3(0f, FloorY(250f), 250f) + turn * new Vector3(0f, -0.5f, 0f), turn);
            floor.transform.localScale = new Vector3(80f, 1f, 760f);
            floor.AddComponent<SignedDeck>();

            var ground = new GameObject("Chunk");
            _made.Add(ground);
            TerrainChunk chunk = ground.AddComponent<TerrainChunk>();
            for (double z = _tunnel.TopZ; z < _tunnel.FootZ; z += 48)
            {
                SnowTunnelBodies.Build(in _tunnel, z, System.Math.Min(z + 48, _tunnel.FootZ), chunk, middle, start, (x, courseZ) => -Grade * (courseZ - start));
            }
            Physics.SyncTransforms();
        }

        /// <summary>Built and woken as the scene wakes its rider, with the camera at the eyes; then a run is started and the board settles.</summary>
        private IEnumerator SetOff(float x, float z, float y)
        {
            _rider = new GameObject("Player");
            _rider.SetActive(false);
            _rider.tag = "Player";
            _rider.layer = Player;
            Physics.SyncTransforms();
            _rider.transform.SetPositionAndRotation(new Vector3(x, y + 0.1f, z), Quaternion.identity);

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
            _manager.StartRun(GameMode.Standard);
            yield return Frames(3);
        }

        /// <summary>Riding at kmh, the nose degrees to the right of straight downhill.</summary>
        private void Go(float kmh, float degrees)
        {
            _rider.transform.rotation = Quaternion.Euler(0f, degrees, 0f);
            _physics.ApplyBoost(kmh / 3.6f - _physics.CurrentSpeed);
        }

        private static IEnumerator Frames(int count)
        {
            for (int i = 0; i < count; i++) yield return null;
        }

        #endregion
    }
}
