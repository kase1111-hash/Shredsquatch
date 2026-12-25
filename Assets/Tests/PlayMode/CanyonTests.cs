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
using PlayerInput = Shredsquatch.Player.PlayerInput;

namespace Shredsquatch.Tests.PlayMode
{
    /// <summary>
    /// A canyon on real chunks, on the game scene's own mountain: rock to both sides that is judged by the speed into it, a lip that pays for the air off it, the snow
    /// looked for through its bridge, and a rider set down on its floor who comes out below. A generator that builds only the chunks it is asked for; every frame is 1/60 s.
    /// </summary>
    [TestFixture]
    public class CanyonTests : InputTestFixture
    {
        private const int Seed = 42;
        private const float ChunkSize = 256f;

        private readonly List<GameObject> _made = new List<GameObject>();
        private float _savedCaptureDeltaTime;
        private GameManager _manager;
        private TerrainGenerator _terrain;
        private BigRide _ride;
        private CanyonShape.Canyon _canyon;

        [SetUp]
        public override void Setup()
        {
            base.Setup();
            InputClock.PastPlayModeEntry(this);
            InputSystem.AddDevice<Keyboard>();
            ControlScheme.SetTouch(false);
            _savedCaptureDeltaTime = Time.captureDeltaTime;
            Time.captureDeltaTime = 1f / 60f;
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
            Time.captureDeltaTime = _savedCaptureDeltaTime;
            Time.timeScale = 1f;
            ControlScheme.SetTouch(false);
            base.TearDown();
        }

        private GameObject Make(string name)
        {
            var obj = new GameObject(name);
            _made.Add(obj);
            return obj;
        }

        private MethodInfo Hidden(string name, params System.Type[] takes)
        {
            MethodInfo method = typeof(TerrainGenerator).GetMethod(name, BindingFlags.Instance | BindingFlags.NonPublic, null, takes, null);
            Assert.IsNotNull(method, "TerrainGenerator." + name);
            return method;
        }

        private void Set(string field, object value)
        {
            FieldInfo f = typeof(TerrainGenerator).GetField(field, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(f, "TerrainGenerator." + field);
            f.SetValue(_terrain, value);
        }

        // The start lane's first canyon with its chunks, and all their rock finished
        private IEnumerator Build()
        {
            var rides = new List<BigRide>();
            BigRideLayout.InRect(Seed, new TerrainFeatureSettings(), -100, 1000, 100, 3000, rides);
            _ride = rides.Find(r => r.Kind == BigRideKind.Canyon);
            Assert.Greater(_ride.Length, 0, "no canyon to test on");
            _canyon = CanyonShape.Of(in _ride);

            _terrain = Make("TerrainGenerator").AddComponent<TerrainGenerator>();
            Set("_chunkResolution", 65);
            Set("_heightMultiplier", 50f);
            Set("_noiseScale", 200f);
            _terrain.SetSeed(Seed);
            yield return null;

            MethodInfo generate = Hidden("GenerateChunk", typeof(Vector2Int));
            int cx = Mathf.RoundToInt((float)_ride.X / ChunkSize);
            int first = Mathf.RoundToInt((float)(_ride.Z - 40) / ChunkSize), last = Mathf.RoundToInt((float)(_ride.End + 60) / ChunkSize);
            for (int cz = first; cz <= last; cz++) generate.Invoke(_terrain, new object[] { new Vector2Int(cx, cz) });
            foreach (TerrainChunk chunk in Object.FindObjectsByType<TerrainChunk>(FindObjectsSortMode.None)) chunk.gameObject.layer = LayerMask.NameToLayer("Ground");
            MethodInfo carryOn = Hidden("BigRides_Continue");
            for (int i = 0; i < 40; i++) carryOn.Invoke(_terrain, null);
            yield return null;
            Physics.SyncTransforms();
        }

        private Vector3 OnFloor(double v)
        {
            float x = (float)(_ride.X + CanyonShape.NearestFloor(in _canyon, CanyonShape.MiddleAt(in _canyon, v), v, 1)), z = (float)(_ride.Z + v);
            Assert.IsTrue(_terrain.TryGetGroundHeight(x, z, out float y));
            return new Vector3(x, y, z);
        }

        [UnityTest]
        public IEnumerator ItsWalls_AreRockToEitherSide_AndTheSnowIsFoundThroughItsBridge()
        {
            yield return Build();

            foreach (double v in new[] { 100.0, 170, 330, 440 })
            {
                Vector3 floor = OnFloor(v);
                foreach (int side in new[] { -1, 1 })
                {
                    Assert.IsTrue(Physics.Raycast(floor + Vector3.up * 1.5f, new Vector3(side, 0f, 0f), out RaycastHit hit, 30f, ~0, QueryTriggerInteraction.Ignore), $"no wall on side {side} at {v}");
                    Assert.IsTrue(hit.collider.CompareTag("Rock"), $"{hit.collider.name} on side {side} at {v}");
                    Assert.AreEqual(LayerMask.NameToLayer("Obstacles"), hit.collider.gameObject.layer);
                    Assert.IsNotNull(hit.collider.GetComponentInParent<LodgeWall>(), "judged by the speed into it");
                }
            }

            for (int k = 0; k < CanyonShape.Bridges; k++)
            {
                if (!CanyonShape.TryBridge(in _canyon, k, out double at)) continue;
                Vector3 floor = OnFloor(at);
                int ground = LayerMask.GetMask("Ground");
                Assert.IsTrue(Physics.Raycast(floor + Vector3.up * 40f, Vector3.down, out RaycastHit first, 60f, ground, QueryTriggerInteraction.Ignore));
                Assert.Greater(first.point.y, floor.y + (float)CanyonShape.BridgeClear, "the bridge is overhead");
                Assert.IsTrue(RoofDeck.TryGround(floor + Vector3.up * 40f, 60f, ground, out RaycastHit snow));
                Assert.AreEqual(floor.y, snow.point.y, 0.2f, "and the snow is looked for through it");
            }

            RampZone lip = null;
            foreach (RampZone zone in Object.FindObjectsByType<RampZone>(FindObjectsSortMode.None))
            {
                if (zone.transform.parent != null && zone.transform.parent.name == "CanyonLip") lip = zone;
            }
            Assert.IsNotNull(lip, "a take-off at the lip");
            Assert.AreEqual((float)(_ride.Z + CanyonShape.LipV), lip.transform.position.z, 0.01f);
        }

        [UnityTest]
        public IEnumerator ARiderOnItsFloor_WhoSteersNowhere_ComesOutBelow()
        {
            yield return Build();

            Vector3 floor = OnFloor(120);
            GameObject rider = Make("Player");
            rider.SetActive(false);
            rider.tag = "Player";
            rider.transform.SetPositionAndRotation(floor + Vector3.up * 0.1f, Quaternion.identity);
            var controller = rider.AddComponent<CharacterController>();
            controller.height = 1.8f;
            controller.radius = 0.3f;
            controller.center = new Vector3(0f, 0.9f, 0f);
            rider.AddComponent<PlayerInput>();
            var physics = rider.AddComponent<SnowboardPhysics>();
            rider.AddComponent<JumpController>();
            rider.AddComponent<CrashHandler>();
            rider.AddComponent<PlayerController>();
            rider.SetActive(true);
            _manager.SetPlayerReference(rider.transform);
            Physics.SyncTransforms();
            yield return null;

            _manager.StartRun(GameMode.Standard);
            for (int i = 0; i < 3; i++) yield return null;
            controller.enabled = false;
            rider.transform.SetPositionAndRotation(floor + Vector3.up * 0.1f, Quaternion.identity);
            controller.enabled = true;
            physics.SetSpeedAfterRecovery(30f);

            float past = (float)_ride.End + 5f;
            for (int i = 0; i < 60 * 120 && rider.transform.position.z < past; i++) yield return null;
            Assert.GreaterOrEqual(rider.transform.position.z, past, "held in the canyon, at " + (rider.transform.position.z - (float)_ride.Z) + " m down it");
        }
    }
}
