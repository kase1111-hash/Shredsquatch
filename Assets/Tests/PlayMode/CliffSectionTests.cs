using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;
using Shredsquatch.Art;
using Shredsquatch.Core;
using Shredsquatch.Modes;
using Shredsquatch.Player;
using Shredsquatch.Terrain;
using PlayerInput = Shredsquatch.Player.PlayerInput;

namespace Shredsquatch.Tests.PlayMode
{
    /// <summary>
    /// The cliff section on a real chunk: its lip's cap and rock, the poles and coins of a landing lane, the trees,
    /// boulders and cabins beside it, and a rider who rolls off the lip down the lane and lands on open snow. The generator
    /// builds only the chunk it is asked for; every frame is 1/60 s.
    /// </summary>
    [TestFixture]
    public class CliffSectionTests : InputTestFixture
    {
        private const int Seed = 42;
        private const float ChunkSize = 256f;

        private readonly List<GameObject> _made = new List<GameObject>();
        private float _savedCaptureDeltaTime;
        private GameManager _manager;
        private TerrainGenerator _terrain;
        private TerrainChunk _chunk;
        private CliffWay _way;
        private Vector2Int _coord;

        [SetUp]
        public override void Setup()
        {
            base.Setup();
            InputClock.PastPlayModeEntry(this);
            InputSystem.AddDevice<Keyboard>();
            ControlScheme.SetTouch(false);

            _savedCaptureDeltaTime = Time.captureDeltaTime;
            Time.captureDeltaTime = 1f / 60f;
            CourseOrigin.Reset();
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

        private static MethodInfo Private(string name, params System.Type[] arguments)
        {
            MethodInfo method = typeof(TerrainGenerator).GetMethod(name, BindingFlags.Instance | BindingFlags.NonPublic, null, arguments, null);
            Assert.IsNotNull(method, "TerrainGenerator." + name);
            return method;
        }

        // Whether the chunk of the way's lip has boulders or cabins (some have only trees)
        private bool HasSolid(CliffWay way)
        {
            double x = Mathf.RoundToInt((float)way.X / ChunkSize) * (double)ChunkSize, z = Mathf.RoundToInt((float)way.LipZ / ChunkSize) * (double)ChunkSize;
            double half = ChunkSize * 0.5;
            var boulders = new List<CliffBoulder>();
            var cabins = new List<CliffCabin>();
            CliffSectionLayout.PiecesInRect(Seed, _terrain.Features, x - half, z - half, x + half, z + half, new List<TreeLineTree>(), boulders, cabins);
            return cabins.Count > 0;
        }

        // The chunk of a first lip's jump lane near the middle of its chunk, dressed to the last trunk
        private IEnumerator Build()
        {
            _terrain = Make("TerrainGenerator").AddComponent<TerrainGenerator>();
            _terrain.SetSeed(Seed);
            FieldInfo coin = typeof(TerrainGenerator).GetField("_coinPrefab", BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(coin);
            coin.SetValue(_terrain, Make("LaneCoin"));
            yield return null;

            float best = float.MaxValue;
            for (int i = -9; i <= 9; i += 2)
            {
                CliffWay way = CliffTerraces.Way(Seed, 0, 0, i);
                float across = Mathf.Abs((float)way.X - Mathf.Round((float)way.X / ChunkSize) * ChunkSize);
                if (across >= best || !HasSolid(way)) continue;
                best = across;
                _way = way;
            }
            Assert.AreEqual(CliffWayKind.Jump, _way.Kind);
            Assert.Less(best, 90f, "the lane keeps to one column of chunks");

            _coord = new Vector2Int(Mathf.RoundToInt((float)_way.X / ChunkSize), Mathf.RoundToInt((float)_way.LipZ / ChunkSize));
            Private("GenerateChunk", typeof(Vector2Int)).Invoke(_terrain, new object[] { _coord });
            MethodInfo faces = Private("RockFaces_Continue"), carryOn = Private("Cliffs_Continue");
            for (int i = 0; i < 24; i++)
            {
                faces.Invoke(_terrain, null);
                carryOn.Invoke(_terrain, null);
                yield return null;
            }
            Physics.SyncTransforms();

            _chunk = _terrain.GetComponentInChildren<TerrainChunk>();
            if (_chunk == null) _chunk = Object.FindAnyObjectByType<TerrainChunk>();
            Assert.IsNotNull(_chunk);
        }

        private static RaycastHit Down(double x, double z)
        {
            Assert.IsTrue(Physics.Raycast(new Vector3((float)x, 5000f, (float)z), Vector3.down, out RaycastHit hit, 20000f, ~0,
                QueryTriggerInteraction.Ignore), "nothing under x " + x + " z " + z);
            return hit;
        }

        [UnityTest]
        public IEnumerator Lip_HasACap_AWall_AndGroundFarBelow()
        {
            yield return Build();

            RaycastHit cap = Down(_way.X, _way.LipZ + 3);
            Assert.AreEqual(RockFaceBuilder.CapName, cap.collider.name, "the cap carries the lane out to the edge");
            Assert.AreEqual("Untagged", cap.collider.tag);
            RaycastHit foot = Down(_way.X, _way.LipZ + 12);
            Assert.Greater(cap.point.y - foot.point.y, 11f, "a cliff");

            var from = new Vector3((float)_way.X, Mathf.Lerp(foot.point.y, cap.point.y, 0.5f), (float)_way.LipZ + 16f);
            Assert.IsTrue(Physics.Raycast(from, Vector3.back, out RaycastHit rock, 25f, ~0, QueryTriggerInteraction.Ignore));
            Assert.AreEqual(RockFaceBuilder.SolidName, rock.collider.name);
            Assert.IsTrue(rock.collider.CompareTag("Rock"));
            Assert.Less(Mathf.Abs(rock.normal.y), 0.75f, "upright");
        }

        [UnityTest]
        public IEnumerator Chunk_HasItsLanesMarked_AndEverythingBesideThemSolid()
        {
            yield return Build();
            double originX = _coord.x * (double)ChunkSize, originZ = _coord.y * (double)ChunkSize, half = ChunkSize * 0.5;
            var trees = new List<TreeLineTree>();
            var boulders = new List<CliffBoulder>();
            var cabins = new List<CliffCabin>();
            var poles = new List<CliffPole>();
            var coins = new List<TerrainFeatures.TrailCoin>();
            CliffSectionLayout.PiecesInRect(Seed, _terrain.Features, originX - half, originZ - half, originX + half, originZ + half, trees, boulders, cabins);
            CliffSectionLayout.MarkersInRect(Seed, _terrain.Features, originX - half, originZ - half, originX + half, originZ + half, poles, coins);

            Transform markers = Find("CliffMarkers");
            Assert.IsNotNull(markers, "the poles are drawn");
            Assert.AreEqual(2, markers.GetComponentsInChildren<MeshRenderer>(true).Length);
            Assert.AreEqual(0, markers.GetComponentsInChildren<Collider>(true).Length, "a cane gives way");
            Assert.Greater(poles.Count, 6);

            Transform trunks = Find("CliffTrunks");
            Assert.IsNotNull(trunks);
            Assert.AreEqual(trees.Count, trunks.GetComponents<CapsuleCollider>().Length);
            Assert.IsTrue(trunks.CompareTag("Rock"));
            Assert.AreEqual(LayerMask.NameToLayer("Obstacles"), trunks.gameObject.layer);

            var solid = _chunk.GetComponentInChildren<CliffFieldSolid>(true);
            Assert.IsNotNull(solid);
            if (cabins.Count > 0)
            {
                Transform walls = Find(CliffFieldSolid.WallsName), roofs = Find(CliffFieldSolid.RoofsName);
                Assert.IsTrue(walls.CompareTag("Rock"));
                Assert.AreEqual(LayerMask.NameToLayer("Obstacles"), walls.gameObject.layer);
                Assert.IsTrue(roofs.CompareTag("Untagged"));
                Assert.AreEqual(LayerMask.NameToLayer("Ground"), roofs.gameObject.layer);
                Assert.IsNotNull(RoofDeck.Of(roofs.GetComponent<MeshCollider>()));
                foreach (CliffCabin c in cabins) Assert.AreSame(roofs.gameObject, Down(c.X, c.Z).collider.gameObject, "a roof to land on");
            }

            foreach (TerrainFeatures.TrailCoin c in coins)
            {
                bool there = false;
                foreach (Transform t in _chunk.GetComponentsInChildren<Transform>(true))
                {
                    if (t.name.StartsWith("LaneCoin") && Mathf.Abs(t.position.x - (float)c.X) < 0.05f && Mathf.Abs(t.position.z - (float)c.Z) < 0.05f) there = true;
                }
                Assert.IsTrue(there, "no coin at x " + c.X + " z " + c.Z);
            }

            // It all goes with its chunk
            Mesh mesh = solid.GetComponent<MeshCollider>().sharedMesh;
            Object.Destroy(_chunk.gameObject);
            yield return null;
            yield return null;
            Assert.IsTrue(solid == null);
            Assert.IsTrue(mesh == null, "and the solid's mesh");
        }

        private Transform Find(string name)
        {
            foreach (Transform t in _chunk.GetComponentsInChildren<Transform>(true))
            {
                if (t.name == name) return t;
            }
            return null;
        }

        // A bare rider: no jump controller and nothing to crash with
        private SnowboardPhysics MakeRider(out CharacterController controller)
        {
            GameObject rider = Make("Rider");
            rider.SetActive(false);
            controller = rider.AddComponent<CharacterController>();
            controller.height = 1.8f;
            controller.radius = 0.5f;
            controller.center = new Vector3(0f, 0.9f, 0f);
            rider.AddComponent<PlayerInput>();
            var physics = rider.AddComponent<SnowboardPhysics>();
            rider.SetActive(true);
            return physics;
        }

        [UnityTest]
        public IEnumerator InAStorm_NoGustComesAboveTheLip()
        {
            yield return Build();
            SnowboardPhysics physics = MakeRider(out CharacterController controller);
            controller.enabled = false;
            var director = Make("StormDirector").AddComponent<StormDirector>();
            director.SetPlayer(physics.gameObject);
            yield return null;
            _manager.StartRun(GameMode.Storm);

            // Held in one place: first on the landing, where the wind blows as ever
            Vector3 landing = Down(_way.X, _way.EdgeZ + 40).point, above = Down(_way.X, _way.LipZ - 60).point;
            int frames = 0;
            while (Mathf.Abs(physics.ExternalVelocity.x) < 1.5f && frames++ < 1800)
            {
                physics.transform.position = landing;
                yield return null;
            }
            Assert.GreaterOrEqual(Mathf.Abs(physics.ExternalVelocity.x), 1.5f, "a gust is pushing");

            // Then above the lip: what blows dies away, and nothing follows it
            for (int i = 0; i < 1500; i++)
            {
                physics.transform.position = above;
                yield return null;
                if (i > 90) Assert.LessOrEqual(Mathf.Abs(physics.ExternalVelocity.x), WindTuning.Normal.GustPush * CliffLull.LeastShare + 0.01f);

                // The longest gust there is, and the steady wind dying down after it
                if (i * Time.deltaTime > WindModel.MaxGust + WindModel.Die + 0.5f)
                {
                    Assert.AreEqual(0f, physics.ExternalVelocity.x, 1e-4f, "no wind blows over a lip");
                    Assert.AreEqual(0f, physics.ExternalTurn, 1e-4f, "and none turns the board there");
                }
            }
        }

        [UnityTest]
        public IEnumerator RollingOffDownTheLane_LandsOnOpenSnowInIt([Values(50f, 90f, 120f)] float kmh)
        {
            yield return Build();

            SnowboardPhysics physics = MakeRider(out CharacterController controller);
            GameObject rider = physics.gameObject;
            yield return null;

            _manager.StartRun(GameMode.Standard);
            controller.enabled = false;
            rider.transform.SetPositionAndRotation(Down(_way.X, _way.LipZ - 14).point + Vector3.up * 0.1f, Quaternion.identity);
            controller.enabled = true;
            Physics.SyncTransforms();
            physics.SetSpeedAfterRecovery(kmh);

            bool flew = false;
            float landed = float.NaN;
            for (int i = 0; i < 300 && float.IsNaN(landed); i++)
            {
                yield return null;
                float past = rider.transform.position.z - (float)_way.LipZ;
                if (!physics.IsGrounded && past > 4f) flew = true;
                else if (flew && physics.IsGrounded) landed = past;
            }
            Assert.IsTrue(flew, "thrown off the edge");
            Assert.That(landed, Is.InRange(9f, 75f), "down again on the landing");
            Assert.Less(Mathf.Abs(rider.transform.position.x - (float)_way.X), 12f, "still in the lane");
            Assert.IsFalse(CliffSectionLayout.Blocks(Seed, _terrain.Features, rider.transform.position.x, _way.LipZ + landed + 8f));
        }
    }
}
