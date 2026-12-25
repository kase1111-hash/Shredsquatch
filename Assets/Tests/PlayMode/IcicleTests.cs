using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.TestTools;
using Shredsquatch.Art;
using Shredsquatch.Core;
using Shredsquatch.Modes;
using Shredsquatch.Player;
using Shredsquatch.Rendering;
using Shredsquatch.Terrain;

namespace Shredsquatch.Tests.PlayMode
{
    /// <summary>
    /// The ice river's tunnel on real chunks: icicles overhead without colliders, clear ice that is seen through and is rock to ride
    /// into, with a way past it; and the icicles that fall, hung ahead of a rider under the ice and let go as they come near.
    /// </summary>
    [TestFixture]
    public class IcicleTests
    {
        private const int Seed = 42;
        private const float ChunkSize = 256f, Frame = 1f / 60f;

        private readonly List<GameObject> _made = new List<GameObject>();
        private TerrainGenerator _terrain;

        [TearDown]
        public void TearDown()
        {
            for (int i = _made.Count - 1; i >= 0; i--)
            {
                if (_made[i] != null) Object.DestroyImmediate(_made[i]);
            }
            _made.Clear();
            Time.timeScale = 1f;
        }

        private GameObject Make(string name)
        {
            var obj = new GameObject(name);
            _made.Add(obj);
            return obj;
        }

        private static double Start => IceRiverLayout.Start(0);

        private static int RowOf(double v) => Mathf.RoundToInt((float)(Start + v) / ChunkSize);

        private void Chunk(int row)
        {
            MethodInfo generate = typeof(TerrainGenerator).GetMethod("GenerateChunk", BindingFlags.Instance | BindingFlags.NonPublic,
                null, new[] { typeof(Vector2Int) }, null);
            Assert.IsNotNull(generate, "TerrainGenerator.GenerateChunk");
            generate.Invoke(_terrain, new object[] { new Vector2Int(0, row) });
        }

        private IEnumerator River()
        {
            _terrain = Make("TerrainGenerator").AddComponent<TerrainGenerator>();
            _terrain.SetSeed(Seed);
            yield return null;
        }

        [UnityTest]
        public IEnumerator ATunnel_HasItsIcicles_AndClearIceToRideInto()
        {
            Make("GameManager").AddComponent<GameManager>();
            yield return River();
            int row = RowOf(1300);
            Chunk(row);
            MethodInfo more = typeof(TerrainGenerator).GetMethod("Icicles_Continue", BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(more, "TerrainGenerator.Icicles_Continue");
            for (int i = 0; i < 8; i++) more.Invoke(_terrain, null);
            yield return null;
            Physics.SyncTransforms();

            // What can be ridden into, at every formation, and nothing on the way past
            double from = row * ChunkSize - 0.5 * ChunkSize;
            var ice = new List<ClearIce>();
            ClearIceLayout.InRect(Seed, _terrain.Features, -128, from, 128, from + ChunkSize, ice);
            Assert.Greater(ice.Count, 8);
            foreach (ClearIce c in ice)
            {
                float x = (float)c.X + (c.Kind == ClearIceKind.Arch ? ClearIceLayout.ArchOpen + 1f : 0f);
                Assert.IsTrue(_terrain.TryGetSurfaceHeight(x, (float)c.Z, out float bed));
                Assert.IsTrue(Touches(new Vector3(x, bed + 1f, (float)c.Z), 1.2f * c.HalfWide + 0.5f), c.Kind + " at " + c.V);
            }
            for (double z = from + 2; z < from + ChunkSize - 2; z += 3)
            {
                float v = (float)(z - Start), x = IceRiverLayout.CentreX(Seed, 0, 0, v) + ClearIceLayout.Way(Seed, 0, 0, v);
                Assert.IsTrue(_terrain.TryGetSurfaceHeight(x, (float)z, out float bed));
                Assert.IsFalse(Touches(new Vector3(x, bed + 1.5f, (float)z), 0.9f), "the way past is blocked at " + v);
            }

            // What is seen
            int hanging = 0, glass = 0;
            foreach (MeshRenderer part in Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (part.name == IcicleArt.PalePart || part.name == IcicleArt.DeepPart)
                {
                    hanging++;
                    Assert.AreEqual(ShadowCastingMode.Off, part.shadowCastingMode);
                    Assert.IsNull(part.GetComponent<Collider>(), "icicles overhead are only to look at");
                }
                if (part.name != ClearIceArt.GlassPart) continue;
                glass++;
                if (part.sharedMaterial.renderQueue < 2500) continue;     // solid on light settings
                Assert.AreEqual(ClearIceMaterial.GlassQueue, part.sharedMaterial.renderQueue);
                Assert.Less(part.sharedMaterial.color.a, 0.8f, "seen through");
                Assert.AreEqual(0f, part.sharedMaterial.GetFloat("_ZWrite"));
            }
            Assert.GreaterOrEqual(hanging, 8, "four pieces of two");
            Assert.GreaterOrEqual(glass, 3);
        }

        // A solid of the clear ice within reach of a place
        private static bool Touches(Vector3 at, float reach)
        {
            foreach (Collider solid in Physics.OverlapSphere(at, reach, ~0, QueryTriggerInteraction.Ignore))
            {
                LodgeWall wall = solid.CompareTag("Rock") ? solid.GetComponentInParent<LodgeWall>() : null;
                if (wall != null && wall.name == "ClearIce") return true;
            }
            return false;
        }

        [Test]
        public void TheBodies_ComeAndGo_AndAreUsedAgain()
        {
            var owner = Make("Icicles");
            var bodies = new IcicleBodies(owner.transform);
            var icicle = new FallingIcicle { Id = 3, Variant = 1, Length = 3.5f, Radius = 0.5f, Tip = 6f };
            for (int i = 0; i < 60; i++)
            {
                bodies.Begin();
                bodies.Put(in icicle, new Vector3(5f, 2f, 40f), Vector3.up, Frame);
                bodies.End(Frame);
            }
            Assert.AreEqual(1, bodies.Count);
            Assert.AreEqual(0, bodies.Rings, "one that hangs warns of nothing");
            Assert.IsTrue(bodies.TryGet(3, out Vector3 at));
            Assert.AreEqual(2f + 6f + 1.75f, at.y, 0.1f);
            Assert.AreEqual(0, owner.GetComponentsInChildren<Collider>(true).Length);
            Bounds shown = owner.GetComponentInChildren<MeshRenderer>().bounds;
            foreach (MeshRenderer part in owner.GetComponentsInChildren<MeshRenderer>()) shown.Encapsulate(part.bounds);
            Assert.AreEqual(8f, shown.min.y, 0.15f, "its tip");

            icicle.State = IcicleState.Falling;
            icicle.Closing = 0.5f;
            icicle.Tip = 3f;
            bodies.Begin();
            bodies.Put(in icicle, new Vector3(5f, 2f, 40f), Vector3.up, Frame);
            bodies.End(Frame);
            Assert.AreEqual(1, bodies.Rings, "a ring where it comes down");

            bodies.Shatter(3, Vector3.forward);
            bodies.Begin();
            bodies.End(Frame);
            Assert.AreEqual(0, bodies.Count);
            Assert.AreEqual(0, bodies.Rings);
            int made = owner.transform.childCount;
            icicle.Id = 9;
            bodies.Begin();
            bodies.Put(in icicle, Vector3.zero, Vector3.up, Frame);
            bodies.End(Frame);
            Assert.AreEqual(made, owner.transform.childCount, "the same body again");
            bodies.Clear();
            bodies.Dispose();
        }

        [UnityTest]
        public IEnumerator UnderTheIce_TheyHangAhead_AndComeDownAsTheRiderNears()
        {
            GameManager gameManager = Make("GameManager").AddComponent<GameManager>();
            yield return River();

            // On the way past the clear ice, sixty metres before a row
            IcicleRow[] rows = IcicleLayout.Rows(Seed, 0, 0);
            float v = rows[rows.Length / 2].V - 60f;
            for (int row = RowOf(v); row <= RowOf(v + 200); row++) Chunk(row);
            float x = IceRiverLayout.CentreX(Seed, 0, 0, v) + ClearIceLayout.Way(Seed, 0, 0, v), z = (float)(Start + v);
            Physics.SyncTransforms();
            Assert.IsTrue(_terrain.TryGetSurfaceHeight(x, z, out float bed));

            GameObject rider = Make("Player");
            rider.tag = "Player";
            var controller = rider.AddComponent<CharacterController>();
            controller.height = 1.8f;
            controller.radius = 0.3f;
            controller.center = new Vector3(0f, 0.9f, 0f);
            rider.AddComponent<PlayerInput>();
            rider.AddComponent<SnowboardPhysics>();
            rider.AddComponent<JumpController>();
            rider.AddComponent<CrashHandler>();
            PlayerController player = rider.AddComponent<PlayerController>();
            IcicleDirector icicles = Make("GameModes").AddComponent<IcicleDirector>();
            yield return null;
            gameManager.SetPlayerReference(rider.transform);
            icicles.SetPlayer(rider);
            gameManager.StartRun(GameMode.Standard);
            yield return null;
            player.TeleportTo(new Vector3(x, bed + 0.3f, z), Quaternion.identity);
            yield return null;
            yield return null;
            Assert.IsNotNull(icicles.Sim, "the icicles found the terrain");
            Assert.GreaterOrEqual(icicles.BodyCount, IcicleSim.RowCount, "a row hangs ahead");

            bool fell = false;
            for (float waited = 0f; waited < 25f && !fell; waited += Time.deltaTime)
            {
                yield return null;
                foreach (FallingIcicle c in icicles.Sim.Icicles) fell |= c.State == IcicleState.Falling;
            }
            Assert.IsTrue(fell, $"none came down (rider at {rider.transform.position.z - Start:F0} m into the river)");

            // Out on top of the ice nothing of them is left
            player.TeleportTo(new Vector3(x + 60f, bed + 14f, rider.transform.position.z), Quaternion.identity);
            yield return null;
            yield return null;
            Assert.AreEqual(0, icicles.BodyCount);
        }
    }
}
