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
using Shredsquatch.Procedural;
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
            CourseOrigin.Reset();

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

        // The first row of the 256 m chunks that has some of the first cycle's section in it
        private static int RowOf(CourseSection section) => (int)System.Math.Floor(CourseMap.SectionStart(section, 0) / 256.0 + 0.5);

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
            TerrainChunk chunk = Generate(0, RowOf(CourseSection.TreeLine) + 2);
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
        public IEnumerator TheRiversWood_IsBuiltLikeIt_NearestFirst_WithNothingOnTheShoulders()
        {
            // Two chunks of the wood between two rivers and one with a river in it; the rider by the second
            int row = RowOf(CourseSection.IceRiver) + 4;
            var rider = new GameObject("Rider");
            rider.transform.position = new Vector3(256f, 0f, row * 256f + 200f);
            typeof(TerrainGenerator).GetField("_player", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(_terrain, rider.transform);
            TerrainChunk far = Generate(1, row - 1), near = Generate(1, row + 1);
            Assert.IsNull(Child(near, "RiverWoodCanopy"), "the wood is drawn on a frame of its own");
            IdleFrame();
            IdleFrame();
            Assert.IsNotNull(Child(near, "RiverWoodCanopy"), "the rider's own wood first");
            Assert.IsNull(Child(far, "RiverWoodCanopy"));

            // The river's own chunk is handed its ice by another part of the generator, which has done with it here
            TerrainChunk banks = Generate(0, row);
            object river = typeof(TerrainGenerator).GetField("_riverWork", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(_terrain);
            ((IList)river).Clear();
            for (int frame = 0; frame < 60; frame++) IdleFrame();

            foreach (TerrainChunk chunk in new[] { far, near, banks })
            {
                Transform holder = Child(chunk, "RiverWoodTrunks");
                Assert.IsNotNull(holder, "trunks in chunk " + chunk.ChunkCoord);
                Assert.IsNotNull(Child(chunk, "RiverWoodUnderstorey"));
                Assert.IsTrue(holder.CompareTag("Rock"), "a trunk is a crash");
                Assert.AreEqual(LayerMask.NameToLayer("Obstacles"), holder.gameObject.layer);

                var trees = new List<TreeLineTree>();
                double originX = chunk.transform.position.x, originZ = chunk.transform.position.z;
                IceRiverWood.TreesInRect(_terrain.Seed, _terrain.Features, originX - 128, originZ - 128, originX + 128, originZ + 128, trees);
                CapsuleCollider[] capsules = holder.GetComponents<CapsuleCollider>();
                Assert.That(capsules.Length, Is.InRange(trees.Count * 95 / 100, trees.Count), "a trunk for every tree, but by a coin or a sign");
                Assert.Greater(capsules.Length, chunk == banks ? 300 : 500);
                foreach (CapsuleCollider capsule in capsules)
                {
                    double x = originX + capsule.center.x, z = originZ + capsule.center.z;
                    Assert.IsTrue(IceRiverLayout.TryAt(_terrain.Seed, _terrain.Features, (float)x, z, out RiverPlace place));
                    Assert.GreaterOrEqual(Mathf.Abs((float)place.U), (float)IceRiverWood.Shoulder - 0.05f, "nothing solid on the shoulder");
                }
            }
            yield return null;
        }

        [UnityTest]
        public IEnumerator Couloir_RockBuiltAcrossAMoveOfTheWorld_StandsWhereItAlwaysDid([Values(1, 3, 4)] int facesBefore)
        {
            // One gully's rock with the world still, then the same with the world moved on between two of its faces
            CourseOrigin.Reset();
            Bounds still = default, moved = default;
            for (int pass = 0; pass < 2; pass++)
            {
                TerrainChunk chunk = Generate(0, RowOf(CourseSection.Couloir) + 3);
                for (int frame = 0; frame < 40; frame++)
                {
                    if (pass == 1 && frame == facesBefore) CourseOrigin.Shift(4096.0, -896.0);
                    IdleFrame();
                }
                Bounds rock = default;
                bool any = false;
                foreach (MeshCollider part in chunk.GetComponentsInChildren<MeshCollider>(true))
                {
                    if (part.name != RockFaceBuilder.SolidName) continue;
                    if (any) rock.Encapsulate(part.sharedMesh.bounds);
                    else rock = part.sharedMesh.bounds;
                    any = true;
                }
                Assert.IsTrue(any, "rock in this chunk");
                if (pass == 0) still = rock;
                else moved = rock;
                typeof(TerrainGenerator).GetMethod("UnloadChunk", BindingFlags.Instance | BindingFlags.NonPublic)
                    .Invoke(_terrain, new object[] { new Vector2Int(0, RowOf(CourseSection.Couloir) + 3) });
                yield return null;
            }
            CourseOrigin.Reset();
            Assert.Less((still.min - moved.min).magnitude, 0.2f, "its lowest corner");
            Assert.Less((still.max - moved.max).magnitude, 0.2f, "its highest corner");
        }

        /// <summary>A kept run goes on in the middle of the couloir, where every chunk's rock is still to be built at once.</summary>
        [UnityTest]
        public IEnumerator Couloir_TheRidersOwnGullyComesFirst_AndACorniceWaitsForItsWall()
        {
            const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;
            double couloir = CourseMap.SectionStart(CourseSection.Couloir, 0), z = couloir + 300;
            int row = (int)System.Math.Floor(z / 256.0 + 0.5), column = -1, index = -1;
            float x = float.NaN;
            for (float at = -300f; at < 300f && index < 0; at += 4f)
            {
                if (!CourseMap.TryGetGully(Seed, at, z, out CouloirGully gully) || Mathf.Abs((float)gully.CentreX - at) > 2f) continue;
                index = gully.Index;
                x = at;
                column = Mathf.FloorToInt(at / 256f + 0.5f);
            }
            Assert.GreaterOrEqual(index, 0, "a gully there");

            var rider = new GameObject("Rider");
            rider.transform.position = new Vector3(x, 0f, (float)z);
            typeof(TerrainGenerator).GetField("_player", Private).SetValue(_terrain, rider.transform);

            // The furthest chunks first, so theirs is the oldest work
            for (int r = row + 2; r >= row - 1; r--)
            {
                for (int c = column - 1; c <= column + 1; c++) Generate(c, r);
            }

            MethodInfo rock = typeof(TerrainGenerator).GetMethod("Couloir_Continue", Private), terms = typeof(TerrainGenerator).GetMethod("MountainTerms_Continue", Private);
            for (int frame = 0; frame < 9; frame++)
            {
                rock.Invoke(_terrain, null);
                terms.Invoke(_terrain, null);
            }
            CouloirSight[] built = Object.FindObjectsByType<CouloirSight>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            Assert.AreEqual(1, built.Length, "nine frames, one gully");
            Assert.AreEqual(index, typeof(CouloirSight).GetField("_gully", Private).GetValue(built[0]), "the gully the rider is in");
            Assert.AreEqual(row, built[0].GetComponentInParent<TerrainChunk>().ChunkCoord.y, "the part of it the rider is in");

            // Every cornice there is hangs in a chunk whose walls all stand, and in the end there is one
            var waiting = typeof(TerrainGenerator).GetMethod("Couloir_IsWaiting", Private);
            int cornices = 0;
            for (int frame = 0; frame < 400; frame++)
            {
                bool more = (bool)rock.Invoke(_terrain, null);
                terms.Invoke(_terrain, null);
                cornices = 0;
                foreach (TerrainChunk chunk in Object.FindObjectsByType<TerrainChunk>(FindObjectsSortMode.None))
                {
                    if (chunk.transform.Find("Cornice") == null) continue;
                    cornices++;
                    Assert.IsFalse((bool)waiting.Invoke(_terrain, new object[] { chunk }), "a cornice in the air at " + chunk.ChunkCoord);
                }
                if (!more && frame > 200) break;
            }
            Assert.Greater(cornices, 0, "cornices over the walls");
            yield return null;
        }

        [UnityTest]
        public IEnumerator Couloir_ChunkGetsItsRock()
        {
            TerrainChunk chunk = Generate(0, RowOf(CourseSection.Couloir) + 3);
            Assert.AreEqual(0, chunk.GetComponentsInChildren<RockFaceBuilder>(true).Length, "the rock is built on frames of its own");

            var gullies = new List<CouloirGully>();
            Vector3 origin = chunk.transform.position;
            float half = _terrain.ChunkSize * 0.5f;
            CouloirFaces.GulliesOf(_terrain.Seed, origin.x - half, origin.x + half, origin.z - half, origin.z + half, gullies);
            Assert.Greater(gullies.Count, 0);

            // Six faces, the cap, the look and the solid: nine frames a gully
            var solids = new List<MeshCollider>();
            for (int frame = 0; frame < 9 * gullies.Count + 2; frame++) IdleFrame();
            foreach (MeshCollider part in chunk.GetComponentsInChildren<MeshCollider>(true))
            {
                if (part.name != RockFaceBuilder.SolidName) continue;
                solids.Add(part);
                Assert.IsTrue(part.CompareTag("Rock"));
                Assert.AreEqual(LayerMask.NameToLayer("Obstacles"), part.gameObject.layer);
                Assert.IsFalse(part.convex);
                Assert.IsNotNull(part.GetComponentInParent<LodgeWall>(), "judged by the speed into it");
                Assert.IsNotNull(part.GetComponentInParent<CouloirSight>());
                Assert.IsNotNull(part.transform.parent.GetComponentInChildren<GroundDetail>(true), "the drawn rock");
            }
            Assert.AreEqual(gullies.Count, solids.Count, "one solid a gully");

            // From over the middle of the floor, 6 m higher than the snow at the wall's foot (the mountain leans a gully over by as much), a ray across to either side meets the rock at its line, before the snow behind it
            Physics.SyncTransforms();
            int tried = 0;
            foreach (CouloirGully gully in gullies)
            {
                for (float localZ = -half + 6f; localZ < half - 4f; localZ += 12f)
                {
                    double z = origin.z + localZ;
                    float x = (float)CourseMap.GullyCentreX(_terrain.Seed, gully.Cycle, gully.Index, z);
                    if (Mathf.Abs(x - origin.x) > half - 1f) continue;
                    Assert.IsTrue(CourseMap.TryGetGully(_terrain.Seed, x, z, out CouloirGully at));
                    foreach (float side in new[] { -1f, 1f })
                    {
                        float foot = (float)(side < 0f ? at.RockLeftX : at.RockRightX) - side * 1.5f;
                        if (Mathf.Abs(foot - origin.x) > half - 1f) continue;
                        // Where a snow tunnel goes in there is its mouth, and the rock stands on that
                        if (SnowTunnelThrough.InSlot(_terrain.Seed, foot, z) || SnowTunnelThrough.InSlot(_terrain.Seed, foot + side * 4f, z)) continue;
                        float floor = chunk.SampleSurfaceHeight(x - origin.x, localZ), high = chunk.SampleSurfaceHeight(foot - origin.x, localZ) + 6f;
                        if (high < floor + 1f) continue;
                        var from = new Vector3(x, origin.y + high, (float)z);
                        RaycastHit nearest = default;
                        float reach = float.MaxValue;
                        foreach (RaycastHit hit in Physics.RaycastAll(from, new Vector3(side, 0f, 0f), 60f, ~0, QueryTriggerInteraction.Ignore))
                        {
                            if (hit.distance >= reach) continue;
                            nearest = hit;
                            reach = hit.distance;
                        }
                        string where = $"gully {gully.Index} z {z:F0} side {side}";
                        Assert.Less(reach, float.MaxValue, where + ": no wall");
                        Assert.IsTrue(solids.Contains(nearest.collider as MeshCollider), where + $": {nearest.collider.name} is in front of the rock at {reach:F1} m, the rock's line at {(side < 0f ? x - at.RockLeftX : at.RockRightX - x):F1}");
                        Assert.Less(nearest.normal.x * side, -0.6f, where + ": the rock faces the gully");
                        double line = side < 0f ? x - at.RockLeftX : at.RockRightX - x;
                        Assert.That(reach, Is.InRange(line - CouloirFaces.Guide - 0.6, line + 0.6), where + ": the wall's place");
                        tried++;
                    }
                }
            }
            Assert.Greater(tried, 20, "places to look at");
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

        /// <summary>A stone knee-high to a great rock stops it on Normal; from Hard on it rolls over that, but not over one that stands as high as its middle.</summary>
        [UnityTest]
        public IEnumerator Rockfall_OnHard_AGreatRockRollsOverALowStone([Values(Difficulty.Normal, Difficulty.Hard)] Difficulty difficulty, [Values(0.9f, 2.4f)] float height)
        {
            var gameManager = new GameObject("GameManager").AddComponent<GameManager>();
            CouloirRockfall rockfall = new GameObject("GameModes").AddComponent<CouloirRockfall>();
            yield return null;
            var rider = new GameObject("Player");
            rider.AddComponent<PlayerInput>();
            rider.AddComponent<SnowboardPhysics>().enabled = false;
            gameManager.SetPlayerReference(rider.transform);
            rockfall.SetPlayer(rider);
            gameManager.StartRun(GameMode.Standard, difficulty);

            // Before the couloir's own rocks start, with real snow under it
            double start = CourseMap.SectionStart(CourseSection.Couloir, 0);
            float z = (float)start + 60f, x = (float)CourseMap.GullyCentreX(Seed, 0, 0, z);
            int column = Mathf.FloorToInt(x / 256f + 0.5f);
            for (int row = -1; row <= 1; row++) Generate(column, RowOf(CourseSection.Couloir) + row);
            Assert.IsTrue(_terrain.TryGetSurfaceHeight(x, z, out float under));
            rider.transform.position = new Vector3(x + 15f, under, z);
            yield return null;
            Assert.IsNotNull(rockfall.Sim);

            float at = z + 30f, on = (float)CourseMap.GullyCentreX(Seed, 0, 0, at);
            Assert.IsTrue(_terrain.TryGetSurfaceHeight(on, at, out float snow));
            GameObject stone = GameObject.CreatePrimitive(PrimitiveType.Cube);
            stone.name = "Stone";
            stone.tag = "Rock";
            stone.layer = LayerMask.NameToLayer("Obstacles");
            stone.transform.position = new Vector3(on, snow + height - 2f, at);
            stone.transform.localScale = new Vector3(4f, 4f, 2f);
            Physics.SyncTransforms();

            int id = rockfall.Sim.Launch(x, z, 0f, 12f, 2.4f);
            bool passed = false, there = true;
            for (float waited = 0f; waited < 8f && there && !passed; waited += Time.deltaTime)
            {
                yield return null;
                there = false;
                foreach (RockfallBoulder rock in rockfall.Sim.Boulders)
                {
                    if (rock.Id != id) continue;
                    there = true;
                    passed = rock.Z > at + 6f;
                }
            }
            Assert.AreEqual(difficulty == Difficulty.Hard && height < 1f, passed, passed ? "it rolled on" : "it broke");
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
