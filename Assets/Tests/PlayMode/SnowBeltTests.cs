using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;
using Shredsquatch.Core;
using Shredsquatch.Modes;
using Shredsquatch.Player;
using Shredsquatch.Terrain;
using PlayerInput = Shredsquatch.Player.PlayerInput;

namespace Shredsquatch.Tests.PlayMode
{
    /// <summary>
    /// A rider put together in code on the mountain's real snow with the belts on it and nothing else: the one at the start brings
    /// them to 90 km/h with no hands, a slow rider comes onto it from the side, a fall on it ends standing on it, and one far down
    /// the course lies in its place after the world has moved. Every frame is 1/60 s.
    /// </summary>
    [TestFixture]
    public class SnowBeltTests : InputTestFixture
    {
        private const int Seed = 42;

        private readonly List<GameObject> _made = new List<GameObject>();
        private Keyboard _keyboard;
        private float _savedCaptureDeltaTime;
        private bool _savedThirdPerson;
        private GameManager _manager;
        private TerrainGenerator _terrain;
        private GameObject _rider;
        private SnowboardPhysics _physics;
        private CrashHandler _crash;
        private PlayerController _player;
        private CourseOriginShifter _shifter;

        [SetUp]
        public override void Setup()
        {
            base.Setup();
            InputClock.PastPlayModeEntry(this);
            _keyboard = InputSystem.AddDevice<Keyboard>();
            InputSystem.AddDevice<Mouse>();
            ControlScheme.SetTouch(false);
            CourseOrigin.Reset();
            _savedCaptureDeltaTime = Time.captureDeltaTime;
            Time.captureDeltaTime = 1f / 60f;
            _savedThirdPerson = GameSettings.ThirdPerson;
            GameSettings.ThirdPerson = true;
            _manager = Make("GameManager").AddComponent<GameManager>();
        }

        [TearDown]
        public override void TearDown()
        {
            for (int i = _made.Count - 1; i >= 0; i--)
            {
                if (_made[i] != null) Object.DestroyImmediate(_made[i]);
            }
            _made.Clear();
            CourseOrigin.Reset();
            GameSettings.ThirdPerson = _savedThirdPerson;
            Time.captureDeltaTime = _savedCaptureDeltaTime;
            Time.timeScale = 1f;
            base.TearDown();
        }

        private GameObject Make(string name)
        {
            var made = new GameObject(name);
            _made.Add(made);
            return made;
        }

        // The mountain with its belts, and a rider standing at (x, z) who points yaw degrees off the way down
        private IEnumerator SetOff(float x, float z, float yaw, float kmh)
        {
            _rider = Make("Player");
            _rider.SetActive(false);
            _rider.tag = "Player";
            _rider.transform.position = new Vector3(x, 0f, z);
            var controller = _rider.AddComponent<CharacterController>();
            controller.height = 1.8f;
            controller.radius = 0.3f;
            controller.center = new Vector3(0f, 0.9f, 0f);
            _rider.AddComponent<PlayerInput>();
            _physics = _rider.AddComponent<SnowboardPhysics>();
            _rider.AddComponent<JumpController>();
            _crash = _rider.AddComponent<CrashHandler>();
            _player = _rider.AddComponent<PlayerController>();

            _terrain = Make("TerrainGenerator").AddComponent<TerrainGenerator>();
            // The game scene's own mountain: a TerrainGenerator with nothing set makes a far steeper one
            Set("_chunkResolution", 65);
            Set("_loadDistance", 512f);
            Set("_unloadDistance", 768f);
            Set("_heightMultiplier", 50f);
            Set("_noiseScale", 200f);
            _terrain.SetSeed(Seed);
            TerrainFeatureSettings f = _terrain.Features;
            f.Enabled = true;
            f.SnowBelts = true;
            f.Rollers = f.Chutes = f.Drops = f.ParkLines = f.Cliffs = f.Structures = f.Lifts = f.Slalom = f.RailLines = f.Crags = f.AFrames = f.GreatRocks = f.Summit = f.Hills = false;
            _terrain.SetPlayerReference(_rider.transform);
            _terrain.GenerateInitialChunks();
            _physics.SetTerrain(_terrain);
            _shifter = Make("CourseOriginShifter").AddComponent<CourseOriginShifter>();
            _shifter.SetPlayer(_rider);
            _shifter.SetTerrain(_terrain);
            Physics.SyncTransforms();

            _rider.transform.position = new Vector3(x, Top(x, z).point.y + 0.1f, z);
            _rider.SetActive(true);
            _manager.SetPlayerReference(_rider.transform);
            yield return null;
            _manager.StartRun(GameMode.Standard);
            yield return null;
            Stand(x, z, yaw, kmh);
            yield return Frames(2);
        }

        private void Set(string field, object value)
        {
            FieldInfo f = typeof(TerrainGenerator).GetField(field, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(f, field);
            f.SetValue(_terrain, value);
        }

        private void Stand(float x, float z, float yaw, float kmh)
        {
            Physics.SyncTransforms();
            _player.StartFrom(new Vector3(x, Top(x, z).point.y + 0.1f, z), Quaternion.Euler(0f, yaw, 0f));
            if (kmh > 0f) _physics.ApplyBoost(kmh / 3.6f);
        }

        // What is ridden at (x, z)
        private RaycastHit Top(float x, float z)
        {
            var top = new RaycastHit();
            foreach (RaycastHit hit in Physics.RaycastAll(new Vector3(x, 5000f, z), Vector3.down, 20000f, ~0, QueryTriggerInteraction.Ignore))
            {
                if (hit.collider.transform.IsChildOf(_rider.transform)) continue;
                if (top.collider == null || hit.distance < top.distance) top = hit;
            }
            Assert.IsNotNull(top.collider, "no snow at " + x + ", " + z);
            return top;
        }

        private static IEnumerator Frames(int count)
        {
            for (int i = 0; i < count; i++) yield return null;
        }

        private Vector3 At => _rider.transform.position;

        // Rides on until z, and says how fast the rider was there
        private IEnumerator RideTo(float z, System.Action<float> kmh)
        {
            for (int i = 0; i < 900 && At.z < z; i++)
            {
                Assert.IsFalse(_crash.IsDown, "down at " + At);
                yield return null;
            }
            Assert.GreaterOrEqual(At.z, z, "got there");
            kmh(_physics.CurrentSpeedKmh);
        }

        [UnityTest]
        public IEnumerator TheBeltAtTheStart_BringsARiderWithNoHandsTo90_AndLetsThemOffGently()
        {
            yield return SetOff(0f, 0f, 0f, 0f);
            Assert.AreEqual(SnowBeltSolid.DeckName, Top(0f, 0f).collider.name, "the rider is put down on the belt, not on its arch");
            yield return Frames(5);
            Assert.IsTrue(_physics.IsGrounded);
            Assert.IsTrue(_physics.OnBelt);

            float speed = 0f;
            yield return RideTo(28f, kmh => speed = kmh);
            Assert.That(speed, Is.InRange(87f, 95f));
            Assert.Less(Mathf.Abs(At.x), 0.6f, "straight down it");

            // Off over the plate at its end, with no more than a hop
            float air = 0f;
            for (int i = 0; i < 60; i++)
            {
                Assert.IsFalse(_crash.IsDown);
                air = Mathf.Max(air, _physics.AirTime);
                yield return null;
            }
            Assert.Less(air, 0.4f);
            Assert.IsFalse(_physics.OnBelt);
            Assert.Greater(_physics.CurrentSpeedKmh, 60f, "and the speed is the rider's to keep");
        }

        [UnityTest]
        public IEnumerator ASlowRider_ComesOntoIt_FromTheSide_AndIsTurnedDownIt()
        {
            yield return SetOff(-5.5f, 1f, 35f, 22f);
            Assert.IsFalse(_physics.OnBelt);
            bool on = false;
            for (int i = 0; i < 400 && At.z < 28f; i++)
            {
                Assert.IsFalse(_crash.IsDown);
                on |= _physics.OnBelt;
                yield return null;
            }
            Assert.IsTrue(on);
            Assert.Greater(_physics.CurrentSpeedKmh, 60f);
            Assert.Less(Mathf.Abs(Mathf.DeltaAngle(_rider.transform.eulerAngles.y, 0f)), 12f);
        }

        [UnityTest]
        public IEnumerator TheBrakeWorksOnIt_AndLetGoItPushesAgain()
        {
            yield return SetOff(0f, 0f, 0f, 45f);
            float before = _physics.CurrentSpeedKmh;
            Press(_keyboard.sKey, queueEventOnly: true);
            yield return Frames(30);
            Assert.IsTrue(_physics.OnBelt);
            Assert.Less(_physics.CurrentSpeedKmh, before);
            Assert.Zero(_physics.BeltPush);
            Release(_keyboard.sKey, queueEventOnly: true);
            yield return null;
            float slow = _physics.CurrentSpeedKmh;
            yield return Frames(30);
            Assert.Greater(_physics.CurrentSpeedKmh, slow + 8f);
        }

        [UnityTest]
        public IEnumerator AFallOnIt_EndsStanding_AndRidingOn()
        {
            yield return SetOff(0f, 0f, 0f, 10f);
            yield return Frames(10);
            Assert.IsTrue(_crash.Knockdown(At + Vector3.forward * 0.3f, 20f));
            Assert.IsTrue(_crash.IsDown);
            for (int i = 0; i < 900 && _crash.IsDown; i++) yield return null;
            Assert.IsFalse(_crash.IsDown, "up again");
            yield return Frames(30);
            Assert.IsTrue(_physics.IsGrounded);
            Assert.That(At.y, Is.EqualTo(Top(At.x, At.z).point.y).Within(0.5f));
            float z = At.z;
            yield return Frames(90);
            Assert.Greater(At.z, z + 5f);
            Assert.IsFalse(_crash.IsDown);
        }

        [UnityTest]
        public IEnumerator TheCabinAndTheArch_AreSolid_AndASlowRiderIsNotWreckedByThem()
        {
            yield return SetOff(0f, 0f, 0f, 0f);
            Assert.IsTrue(SnowBeltLayout.TryNear(Seed, _terrain.Features, 0, 0, 0, 0, 0, out SnowBelt belt));
            float side = belt.Side * (float)SnowBelt.CabinAcross, cabin = (float)(belt.Z + belt.Cabin);
            var from = new Vector3(side, Top(side, cabin - 4f).point.y + 1f, cabin - 4f);
            Assert.IsTrue(Physics.Raycast(from, Vector3.forward, out RaycastHit wall, 5f, LayerMask.GetMask("Obstacles"), QueryTriggerInteraction.Ignore));
            Assert.IsNotNull(wall.collider.GetComponentInParent<LodgeWall>());

            float post = (float)SnowBelt.PostAcross;
            Stand(-post, (float)(belt.Z + belt.Arch) - 3f, 0f, 12f);
            for (int i = 0; i < 120; i++)
            {
                Assert.IsFalse(_crash.IsDown);
                yield return null;
            }
            Stand(side, cabin - 4f, 0f, 15f);
            for (int i = 0; i < 180; i++)
            {
                Assert.IsFalse(_crash.IsDown);
                yield return null;
            }
        }

        [UnityTest]
        public IEnumerator ABike_AndALoadBehind_AreBroughtUpToSpeedToo()
        {
            yield return SetOff(0f, 0f, 0f, 0f);
            _physics.Ride = RideProfile.SnowBike;
            float speed = 0f;
            yield return RideTo(28f, kmh => speed = kmh);
            Assert.That(speed, Is.InRange(87f, 95f), "the bike");

            _physics.Ride = RideProfile.Board;
            Stand(0f, 0f, 0f, 0f);
            _physics.SetSpeedScale(SpeedSource.Tow, 0.9f);
            yield return Frames(30);
            yield return RideTo(28f, kmh => speed = kmh);
            Assert.That(speed, Is.InRange(74f, 88f), "with a sled behind");
        }

        [UnityTest]
        public IEnumerator InAStorm_NobodyIsWreckedOnIt()
        {
            yield return SetOff(0f, 0f, 0f, 0f);
            var storm = Make("StormDirector").AddComponent<StormDirector>();
            storm.SetPlayer(_rider);
            yield return null;
            _manager.StartRun(GameMode.Storm, Difficulty.Hard);
            yield return null;
            bool on = false;
            for (int i = 0; i < 240; i++)
            {
                Assert.IsFalse(_crash.IsDown, "down at " + At);
                on |= _physics.OnBelt;
                yield return null;
            }
            Assert.IsTrue(on);
            Assert.Greater(At.z, 28f, "over it and off its end");

            // Blown off its side by a wind as strong as any, below the arch
            Stand(0f, 14f, 0f, 60f);
            for (int i = 0; i < 120; i++)
            {
                _physics.ExternalVelocity = new Vector3(4f, 0f, 0f);
                _physics.ExternalTurn = 0.4f;
                Assert.IsFalse(_crash.IsDown, "down at " + At);
                yield return null;
            }
            Assert.Greater(At.x, 2f);
        }

        [UnityTest]
        public IEnumerator TheChevronsRun_AndStandStillInAPause()
        {
            yield return SetOff(0f, 0f, 0f, 0f);
            var scroller = _terrain.GetComponentInChildren<SnowBeltScroller>();
            Assert.IsNotNull(scroller);
            int slot = Shader.PropertyToID(scroller.Material.HasProperty("_BaseMap") ? "_BaseMap" : "_MainTex");
            float first = scroller.Material.GetTextureOffset(slot).y;
            yield return Frames(3);
            float second = scroller.Material.GetTextureOffset(slot).y;
            Assert.AreNotEqual(first, second);
            Time.timeScale = 0f;
            yield return Frames(2);
            second = scroller.Material.GetTextureOffset(slot).y;
            yield return Frames(3);
            Assert.AreEqual(second, scroller.Material.GetTextureOffset(slot).y);
        }

        [UnityTest]
        public IEnumerator OneFarDownTheCourse_LiesInItsPlace_AfterTheWorldHasMoved_AndGoesWithItsChunk()
        {
            yield return SetOff(0f, 0f, 0f, 0f);
            var found = new List<SnowBelt>();
            double from = CourseMap.CycleStart(1);
            SnowBeltLayout.InRect(Seed, _terrain.Features, -120, from, 120, from + 9000, found);
            Assert.IsNotEmpty(found);
            SnowBelt belt = found[0];

            _shifter.MoveCourseTo(belt.Z - 30);
            Assert.AreNotEqual(0.0, CourseOrigin.CourseZ(0f), "the world has moved");
            SnowBeltDeck deck = null;
            for (int i = 0; i < 2400 && deck == null; i++)
            {
                foreach (SnowBeltDeck d in Object.FindObjectsOfType<SnowBeltDeck>()) if (d.Belt.Equals(belt)) deck = d;
                yield return null;
            }
            Assert.IsNotNull(deck, "laid once its chunk is there");
            Physics.SyncTransforms();

            float x = (float)belt.X, z = CourseOrigin.WorldZ(belt.Z + 16);
            RaycastHit top = Top(x, z);
            Assert.AreSame(deck, top.collider.GetComponent<SnowBeltDeck>());
            Assert.That(top.point.y - _terrain.GroundHeightAt(x, z), Is.InRange(0.03f, 0.5f), "just over the snow");

            Stand(x, CourseOrigin.WorldZ(belt.Z + 1), 0f, 0f);
            float speed = 0f;
            yield return RideTo(CourseOrigin.WorldZ(belt.Z + SnowBelt.Length), kmh => speed = kmh);
            Assert.That(speed, Is.InRange(85f, 95f));

            var chunk = deck.GetComponentInParent<TerrainChunk>();
            MethodInfo unload = typeof(TerrainGenerator).GetMethod("UnloadChunk", BindingFlags.Instance | BindingFlags.NonPublic, null, new[] { typeof(Vector2Int) }, null);
            Assert.IsNotNull(unload);
            unload.Invoke(_terrain, new object[] { chunk.ChunkCoord });
            yield return null;
            yield return null;
            Assert.IsTrue(deck == null, "gone with its chunk");
        }
    }
}
