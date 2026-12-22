using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Shredsquatch.Art;
using Shredsquatch.Core;
using Shredsquatch.Modes;
using Shredsquatch.Player;
using Shredsquatch.Terrain;
using Shredsquatch.UI;
using Shredsquatch.UI.Layout;

namespace Shredsquatch.Tests.PlayMode
{
    /// <summary>
    /// The course sections as the terrain builds them, and the couloir's rockfall in a run. A
    /// tree-line chunk draws nothing of its tree line in its own frame, then over the frames that
    /// build no chunk gets its trees and an upright trunk (Rock, Obstacles) under every one; a
    /// couloir chunk gets its rock solid on such a frame, met before the snow under it; a boulder
    /// rolling at a rider in a Standard run is warned of and knocks them down.
    /// </summary>
    [TestFixture]
    public class CourseDressingTests
    {
        private const int Seed = 42;

        private HashSet<GameObject> _before;
        private TerrainGenerator _terrain;
        private MethodInfo _generateChunk;
        private MethodInfo _continueDressing;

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
            _continueDressing = typeof(TerrainGenerator).GetMethod("ContinueCourseDressing", BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(_generateChunk, "TerrainGenerator.GenerateChunk");
            Assert.IsNotNull(_continueDressing, "TerrainGenerator.ContinueCourseDressing");
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            Time.timeScale = 1f;

            // Everything the test made, and whatever its systems made (not the engine's own "[...]" objects)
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

        // One frame that built no chunk, as far as the course dressing is concerned
        private void IdleFrame()
        {
            _continueDressing.Invoke(_terrain, null);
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

        // How many trees a chunk's canopy holds: each shape has its own needles, in their own part.
        // On the Low quality level the edge trees take the glade trees' shape, and the glade trees the far one.
        private static int TreesDrawn(Transform canopy)
        {
            bool light = TerrainGenerator.LightTreeLine;
            var shapes = light
                ? new[] { (TreeLineRole.Edge, ForestArt.FirPart), (TreeLineRole.Filler, ForestArt.PinePart) }
                : new[] { (TreeLineRole.Edge, ForestArt.SprucePart), (TreeLineRole.Glade, ForestArt.FirPart), (TreeLineRole.Filler, ForestArt.PinePart) };
            if (light) Assert.IsNull(canopy.Find(ForestArt.SprucePart), "no tall shapes on Low");

            int trees = 0;
            foreach ((TreeLineRole role, string part) in shapes)
            {
                Transform child = canopy.Find(part);
                if (child == null) continue;

                int perTree = 0;
                foreach (ArtPart p in TreeLineArt.Model(role, 0, light).Parts)
                {
                    if (p.Name == part) perTree += p.Vertices.Count;
                }
                int vertices = child.GetComponent<MeshFilter>().sharedMesh.vertexCount;
                Assert.AreEqual(0, vertices % perTree, part);
                trees += vertices / perTree;
            }
            return trees;
        }

        [UnityTest]
        public IEnumerator TreeLine_ChunkGetsItsTrunksOverFrames()
        {
            TerrainChunk chunk = Generate(0, 57);
            Assert.IsNull(Child(chunk, "TreeLineCanopy"), "the tree line is drawn on a frame of its own");
            Assert.IsNull(Child(chunk, "TreeLineTrunks"), "the trunks come on frames of their own");

            Transform holder = null;
            int frames = 0;
            int trees = -1;
            for (; frames < 30; frames++)
            {
                IdleFrame();
                Transform canopy = Child(chunk, "TreeLineCanopy");
                holder = Child(chunk, "TreeLineTrunks");
                if (canopy == null || holder == null) continue;

                trees = TreesDrawn(canopy);
                if (holder.GetComponents<CapsuleCollider>().Length >= trees) break;
            }

            Assert.IsNotNull(holder, "no trunks after 30 idle frames");
            Assert.Greater(trees, 300, "a tree-line chunk holds hundreds of trees");
            Assert.AreEqual(trees, holder.GetComponents<CapsuleCollider>().Length, $"one trunk per tree drawn after {frames + 1} idle frames");
            Assert.IsTrue(holder.CompareTag("Rock"), "a trunk is a crash");
            Assert.AreEqual(LayerMask.NameToLayer("Obstacles"), holder.gameObject.layer);
            Assert.IsNotNull(Child(chunk, "TreeLineUnderstorey"));

            // Riding into an edge trunk from its corridor hits it, a metre off the snow
            Physics.SyncTransforms();
            int mask = LayerMask.GetMask("Obstacles");
            var treesHere = new List<TreeLineTree>();
            double originX = chunk.transform.position.x, originZ = chunk.transform.position.z;
            CourseMap.TreesInRect(_terrain.Seed, originX - 128, originZ - 128, originX + 128, originZ + 128, treesHere);
            int tried = 0;
            foreach (TreeLineTree tree in treesHere)
            {
                if (tree.Role != TreeLineRole.Edge || tree.LeanSide == 0) continue;
                if (!CourseMap.TryGetLane(_terrain.Seed, tree.X, tree.Z, out TreeLineLane lane) || lane.Kind != TreeLineLaneKind.Tunnel) continue;

                float localX = (float)(tree.X - originX), localZ = (float)(tree.Z - originZ);
                float foot = chunk.SampleSurfaceHeight(localX, localZ) - TreeLineArt.FootSink;
                float rise = TreeLineArt.CapsuleHeight * 0.5f - TreeLineArt.CapsuleSink;
                float trunkX = localX + tree.LeanSide * Mathf.Tan((float)tree.Lean * Mathf.Deg2Rad) * rise;

                // A tree on reserved ground or by a coin is not built: none to ride into
                bool built = false;
                foreach (CapsuleCollider capsule in holder.GetComponents<CapsuleCollider>())
                {
                    if (Mathf.Abs(capsule.center.z - localZ) < 1e-3f && Mathf.Abs(capsule.center.x - trunkX) < 0.01f) built = true;
                }
                if (!built) continue;

                Vector3 origin = chunk.transform.position + new Vector3(trunkX + tree.LeanSide * 5f, foot + 1.05f, localZ);
                Vector3 direction = new Vector3(-tree.LeanSide, 0f, 0f);
                Assert.IsTrue(Physics.Raycast(origin, direction, out RaycastHit hit, 10f, mask, QueryTriggerInteraction.Ignore),
                    $"nothing hit riding into the edge trunk at ({tree.X:F1}, {tree.Z:F1})");
                Assert.IsInstanceOf<CapsuleCollider>(hit.collider);
                Assert.IsTrue(hit.collider.CompareTag("Rock"));
                Assert.AreEqual(5f, hit.distance, 0.7f, "the trunk under the tree");

                if (++tried == 20) break;
            }
            Assert.AreEqual(20, tried, "edge trees to ride into");
            yield return null;
        }

        [UnityTest]
        public IEnumerator Couloir_ChunkGetsItsRock()
        {
            TerrainChunk chunk = Generate(0, 52);
            Assert.IsNull(Child(chunk, "CouloirRock"), "the rock is built on a frame of its own");

            Transform rock = null;
            for (int frame = 0; frame < 5 && rock == null; frame++)
            {
                IdleFrame();
                rock = Child(chunk, "CouloirRock");
            }

            Assert.IsNotNull(rock, "no rock solid within 5 idle frames");
            Assert.IsTrue(rock.CompareTag("Rock"));
            Assert.AreEqual(LayerMask.NameToLayer("Obstacles"), rock.gameObject.layer);
            MeshCollider solid = rock.GetComponent<MeshCollider>();
            Assert.IsNotNull(solid);
            Assert.IsFalse(solid.convex);
            Assert.Greater(solid.sharedMesh.triangles.Length, 300);
            Assert.IsNull(rock.GetComponent<Renderer>(), "the look is the ground's");

            // A ray down onto the middle of a rock cell meets the rock before the snow under it
            Physics.SyncTransforms();
            float spacing = _terrain.SurfaceSpacing;
            float half = _terrain.ChunkSize * 0.5f;
            Vector3 origin = chunk.transform.position;
            Collider ground = chunk.GetComponent<MeshCollider>();
            int cells = 0;
            for (float localZ = -half + spacing * 0.5f; localZ < half && cells < 25; localZ += spacing * 7f)
            {
                for (float localX = -half + spacing * 0.5f; localX < half && cells < 25; localX += spacing * 3f)
                {
                    if (CourseMap.CouloirRock(_terrain.Seed, origin.x + localX, origin.z + localZ) < 0.5) continue;

                    float snowY = chunk.SampleSurfaceHeight(localX, localZ);
                    RaycastHit[] hits = Physics.RaycastAll(origin + new Vector3(localX, snowY + 60f, localZ), Vector3.down, 120f, ~0,
                        QueryTriggerInteraction.Ignore);
                    float rockAt = float.MaxValue, groundAt = float.MaxValue;
                    foreach (RaycastHit hit in hits)
                    {
                        if (hit.collider == solid) rockAt = hit.distance;
                        else if (hit.collider == ground) groundAt = hit.distance;
                    }
                    string at = $"cell at ({origin.x + localX:F1}, {origin.z + localZ:F1})";
                    Assert.Less(rockAt, float.MaxValue, at + ": no rock");
                    Assert.Less(groundAt, float.MaxValue, at + ": no snow");
                    Assert.AreEqual(0.08f, groundAt - rockAt, 0.02f, at + ": the rock stands just proud of the snow");
                    cells++;
                }
            }
            Assert.AreEqual(25, cells, "rock cells to look at");
            yield return null;
        }

        [UnityTest]
        public IEnumerator Rockfall_WarnsThenKnocksDown()
        {
            var gameManager = new GameObject("GameManager").AddComponent<GameManager>();
            new GameObject("HUD").AddComponent<HUDController>();
            CouloirRockfall rockfall = new GameObject("GameModes").AddComponent<CouloirRockfall>();
            yield return null;

            // Flat snow 100 m into the first couloir (before its own boulders start), in the middle of gully 0
            float z = (float)(CourseMap.SectionStart(CourseSection.Couloir, 0) + 100);
            float x = (float)CourseMap.GullyCentreX(Seed, 0, 0, z);
            GameObject snow = GameObject.CreatePrimitive(PrimitiveType.Plane);
            snow.name = "FlatSnow";
            snow.layer = LayerMask.NameToLayer("Ground");
            snow.transform.position = new Vector3(x, 0f, z);
            snow.transform.localScale = new Vector3(40f, 1f, 40f);

            var rider = new GameObject("Player");
            rider.tag = "Player";
            // Shaped as the game's rider (ProceduralAssetFactory): a centred capsule would hold the feet a metre
            // over the snow, and the held-up watchdog would carry the rider off the test's patch of snow
            var controller = rider.AddComponent<CharacterController>();
            controller.height = 1.8f;
            controller.radius = 0.3f;
            controller.center = new Vector3(0f, 0.9f, 0f);
            rider.AddComponent<PlayerInput>();
            rider.AddComponent<SnowboardPhysics>();
            rider.AddComponent<JumpController>();
            CrashHandler crash = rider.AddComponent<CrashHandler>();
            PlayerController player = rider.AddComponent<PlayerController>();
            yield return null;

            gameManager.SetPlayerReference(rider.transform);
            rockfall.SetPlayer(rider);
            Assert.IsTrue(rockfall.HasPlayer);
            gameManager.StartRun(GameMode.Standard);
            yield return null;

            player.TeleportTo(new Vector3(x, 1f, z), Quaternion.identity);
            yield return null;
            Assert.IsNotNull(rockfall.Sim, "the rockfall found the terrain");
            Assert.AreEqual(Seed, rockfall.Sim.CourseSeed);

            // One boulder rolling straight down the rider's line from 25 m above
            Vector3 at = rider.transform.position;
            rockfall.Sim.Launch(at.x, at.z - 25f, 0f, 12f, 1.2f);

            bool warned = false, down = false;
            float waited = 0f;
            while (waited < 6f && !down)
            {
                yield return null;
                waited += Time.deltaTime;
                if (TextOf(HudLayout.HazardLeftLabel) == "ROCKFALL" && TextOf(HudLayout.HazardRightLabel) == "ROCKFALL") warned = true;
                down = crash.IsInRagdoll || crash.IsRecovering;
            }

            Assert.IsTrue(warned, "a boulder coming down the rider's line lights both sides");
            Assert.IsTrue(down, $"the boulder should knock the rider down (rider at {rider.transform.position})");
        }

        private static GameObject Node(string id)
        {
            RectTransform[] rects = Object.FindObjectsByType<RectTransform>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            for (int i = 0; i < rects.Length; i++)
            {
                if (rects[i].name == id) return rects[i].gameObject;
            }

            Assert.Fail("No HUD node " + id);
            return null;
        }

        // What a HUD text node says, read by name as HudHazardTests does
        private static string TextOf(string id)
        {
            Component text = Node(id).GetComponent("Text");
            Assert.IsNotNull(text, id + " has no Text");
            return text.GetType().GetProperty("text").GetValue(text) as string;
        }
    }
}
