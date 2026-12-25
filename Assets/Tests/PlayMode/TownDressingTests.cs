using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Shredsquatch.Art;
using Shredsquatch.Player;
using Shredsquatch.Terrain;
using Shredsquatch.Tricks;

namespace Shredsquatch.Tests.PlayMode
{
    /// <summary>
    /// Hollypine as the terrain builds it. A town chunk draws nothing of the town in its own
    /// frame; over the frames that build no chunk it is drawn, then gets its crash solids (Rock,
    /// Obstacles), its rideable roofs, drifts and terraces (Ground), its grind lines and its car
    /// drifts' takeoff zones. No forest tree, rock or legacy ramp stands in the town's streets.
    /// </summary>
    [TestFixture]
    public class TownDressingTests
    {
        private const int Seed = 42;
        private const int MaxIdleFrames = 60;

        private HashSet<GameObject> _before;
        private TerrainGenerator _terrain;
        private MethodInfo _generateChunk;
        private MethodInfo _continueTown;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            _before = new HashSet<GameObject>(Roots());

            // No GameManager in a run: the generator builds only the chunks it is asked for
            _terrain = new GameObject("TerrainGenerator").AddComponent<TerrainGenerator>();
            _terrain.SetSeed(Seed);
            yield return null;

            _generateChunk = typeof(TerrainGenerator).GetMethod("GenerateChunk", BindingFlags.Instance | BindingFlags.NonPublic,
                null, new[] { typeof(Vector2Int) }, null);
            _continueTown = typeof(TerrainGenerator).GetMethod("Town_ContinueDressing", BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(_generateChunk, "TerrainGenerator.GenerateChunk");
            Assert.IsNotNull(_continueTown, "TerrainGenerator.Town_ContinueDressing");
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            foreach (GameObject root in Roots())
            {
                if (root != null && !_before.Contains(root) && !root.name.StartsWith("[")) Object.Destroy(root);
            }
            yield return null;
        }

        private static List<GameObject> Roots()
        {
            var roots = new List<GameObject>();
            foreach (Transform t in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (t.parent == null) roots.Add(t.gameObject);
            }
            return roots;
        }

        private TerrainChunk Generate(int x, int z)
        {
            var coord = new Vector2Int(x, z);
            _generateChunk.Invoke(_terrain, new object[] { coord });
            foreach (TerrainChunk chunk in Object.FindObjectsByType<TerrainChunk>(FindObjectsSortMode.None))
            {
                if (chunk.ChunkCoord == coord) return chunk;
            }
            Assert.Fail($"no chunk ({x}, {z}) was built");
            return null;
        }

        // One frame that built no chunk, as far as the town is concerned
        private void IdleFrame()
        {
            _continueTown.Invoke(_terrain, null);
        }

        private static Transform Child(TerrainChunk chunk, string name)
        {
            for (int i = 0; i < chunk.transform.childCount; i++)
            {
                Transform child = chunk.transform.GetChild(i);
                if (child.name == name) return child;
            }
            return null;
        }

        private static List<TownItem> ItemsOf(TerrainChunk chunk)
        {
            var items = new List<TownItem>();
            Vector3 o = chunk.transform.position;
            TownLayout.ItemsInRect(Seed, o.x - 128, o.z - 128, o.x + 128, o.z + 128, items);
            return items;
        }

        // Idle frames until the chunk's town is all there (its solids' last piece added); how many it took
        private int DressFully(TerrainChunk chunk, int expectedPieces)
        {
            for (int frame = 1; frame <= MaxIdleFrames; frame++)
            {
                IdleFrame();
                if (Pieces(chunk) >= expectedPieces) return frame;
            }
            Assert.Fail($"the town was not all there after {MaxIdleFrames} idle frames ({Pieces(chunk)} of {expectedPieces} pieces)");
            return -1;
        }

        // The pieces TownBuilder adds a frame at a time that are its own (the grind lines are
        // GrindLineBuilder's, counted apart): boxes on the rock holder, car bodies, what stands in the alleys, terraces and zones
        private static int Pieces(TerrainChunk chunk)
        {
            Transform rock = Child(chunk, TownBuilder.RockName), ground = Child(chunk, TownBuilder.GroundName);
            if (rock == null || ground == null) return 0;
            Transform alley = Child(chunk, TownBuilder.AlleyName);
            int n = rock.GetComponents<BoxCollider>().Length + rock.childCount + (alley != null ? alley.childCount : 0);
            foreach (Transform t in ground)
            {
                if (t.name == TownBuilder.TerraceName || t.name == TownBuilder.ZoneName) n++;
            }
            return n;
        }

        private static int Expected(List<TownItem> items)
        {
            int n = 0;
            foreach (TownItem item in items)
            {
                if (item.Kind != TownItemKind.BenchRow && item.Kind != TownItemKind.Ledge) n += TownBuilder.CollidersOf(item);
            }
            return n;
        }

        [UnityTest]
        public IEnumerator TownChunk_DrawsOnAFrameOfItsOwn_ThenAddsItsSolidsOverFrames()
        {
            TerrainChunk chunk = Generate(0, 37);
            List<TownItem> items = ItemsOf(chunk);
            Assert.Greater(items.Count, 100, "chunk (0, 37) is in the town");
            Assert.IsNull(Child(chunk, TownArt.SolidsName), "the town is drawn on frames of its own");
            Assert.IsNull(Child(chunk, TownBuilder.RockName), "the solids come on frames of their own");

            // The art in steps, then drawn, before any solid
            int drawnAt = -1;
            for (int frame = 1; frame <= MaxIdleFrames && drawnAt < 0; frame++)
            {
                IdleFrame();
                if (Child(chunk, TownArt.SolidsName) != null) drawnAt = frame;
                else Assert.IsNull(Child(chunk, TownBuilder.RockName));
            }
            Assert.Greater(drawnAt, 1, "drawn over more than one frame");
            Assert.IsNull(Child(chunk, TownBuilder.RockName), "drawn first");

            Transform solids = Child(chunk, TownArt.SolidsName);
            foreach (Renderer r in solids.GetComponentsInChildren<Renderer>(true)) Assert.IsNull(r.GetComponent<Collider>(), "the art has no colliders");

            int frames = DressFully(chunk, Expected(items));
            Assert.Greater(frames, 2, "the solids come over several frames");
            Assert.AreEqual(Expected(items), Pieces(chunk));

            Transform rock = Child(chunk, TownBuilder.RockName);
            Assert.IsTrue(rock.CompareTag("Rock"));
            Assert.AreEqual(LayerMask.NameToLayer("Obstacles"), rock.gameObject.layer);
            Transform ground = Child(chunk, TownBuilder.GroundName);
            Assert.AreEqual(LayerMask.NameToLayer("Ground"), ground.gameObject.layer);
            Assert.IsTrue(ground.CompareTag("Untagged"));
            Assert.IsNotNull(ground.GetComponent<MeshCollider>(), "the roofs and drifts");
            yield return null;
        }

        [UnityTest]
        public IEnumerator TownChunk_HasCarZones_AndGrindSurfaces()
        {
            TerrainChunk chunk = Generate(0, 37);
            List<TownItem> items = ItemsOf(chunk);
            DressFully(chunk, Expected(items));
            for (int frame = 0; frame < 10; frame++) IdleFrame();    // the grind lines after the last of the town's own pieces

            int ramps = 0, lines = 0;
            foreach (TownItem item in items)
            {
                if (item.Ramp) ramps++;
                if (item.Kind == TownItemKind.BenchRow || item.Kind == TownItemKind.Ledge) lines++;
            }
            Assert.Greater(ramps, 0);
            Assert.Greater(lines, 0);

            int zones = 0;
            foreach (RampZone zone in chunk.GetComponentsInChildren<RampZone>(true))
            {
                if (zone.Ramp == JumpController.RampType.CarDrift) zones++;
            }
            Assert.AreEqual(ramps, zones, "a takeoff zone on every car drift and every kicker in an alley");

            int benches = 0;
            foreach (GrindSurface surface in chunk.GetComponentsInChildren<GrindSurface>(true))
            {
                if (surface.Type == RailType.Bench || surface.Type == RailType.Ledge) benches++;
            }
            Assert.AreEqual(lines, benches, "a grind line on every bench row and ledge");
            yield return null;
        }

        [UnityTest]
        public IEnumerator NoForestTrees_Rocks_OrRamps_InTheStreets()
        {
            foreach (int z in new[] { 36, 37, 38 })
            {
                TerrainChunk chunk = Generate(0, z);
                DressFully(chunk, Expected(ItemsOf(chunk)));
                foreach (Transform t in chunk.GetComponentsInChildren<Transform>(true))
                {
                    Assert.IsFalse(t.CompareTag("Tree"), $"a tree in town chunk (0, {z}): {t.name}");
                    if (!t.CompareTag("Rock")) continue;

                    // The only crash solids in the town are its own
                    Assert.IsTrue(t.name == TownBuilder.RockName || t.name == TownBuilder.CarName
                        || t.name == TownBuilder.AlleyName || t.name == TownBuilder.AlleyThingName,
                        $"a rock in town chunk (0, {z}): {t.name}");
                }
                foreach (RampZone zone in chunk.GetComponentsInChildren<RampZone>(true))
                {
                    Assert.AreEqual(JumpController.RampType.CarDrift, zone.Ramp, $"a park ramp in town chunk (0, {z})");
                }
            }
            yield return null;
        }

        [UnityTest]
        public IEnumerator WithARider_OnlyTheTownNearThem_IsBuilt_TheNearestFirst()
        {
            // Two chunks: the farther one was asked for first
            TerrainChunk far = Generate(0, 38), near = Generate(0, 36);
            var rider = new GameObject("Rider").transform;
            _terrain.SetPlayerReference(rider);

            rider.position = new Vector3(0f, 0f, 36 * 256f - TerrainGenerator.TownNear - 1f);
            for (int frame = 0; frame < 10; frame++) IdleFrame();
            Assert.IsNull(Child(near, TownArt.SolidsName), "too far off");
            Assert.IsNull(Child(far, TownArt.SolidsName));

            // Begun, it is finished before the other, though that is the nearer one by then
            rider.position = new Vector3(0f, 0f, 36 * 256f - 600f);
            IdleFrame();
            rider.position = new Vector3(0f, 0f, 38 * 256f);
            DressFully(near, Expected(ItemsOf(near)));
            Assert.IsNull(Child(far, TownArt.SolidsName));
            DressFully(far, Expected(ItemsOf(far)));
            yield return null;
        }

        [UnityTest]
        public IEnumerator Glacier_GetsNoTown()
        {
            TerrainChunk chunk = Generate(0, 41);
            for (int frame = 0; frame < 10; frame++) IdleFrame();
            Assert.IsNull(Child(chunk, TownArt.SolidsName));
            Assert.IsNull(Child(chunk, TownBuilder.RockName));
            yield return null;
        }
    }
}
