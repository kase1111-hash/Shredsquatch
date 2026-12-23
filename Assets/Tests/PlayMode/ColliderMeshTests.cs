using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Shredsquatch.Art;
using Shredsquatch.Core;
using Shredsquatch.Procedural;
using Shredsquatch.Terrain;

namespace Shredsquatch.Tests.PlayMode
{
    /// <summary>
    /// A collider made from a mesh that has given its copy in memory up works in the Editor and not in a
    /// player, where it is missing and an engine error is logged for it each time. So the meshes are asked
    /// instead: every one a collider on the mountain is made from has to be readable still.
    /// </summary>
    [TestFixture]
    public class ColliderMeshTests
    {
        private const float ChunkSize = 256f;
        private const int IdleFrames = 160;

        private readonly List<GameObject> _made = new List<GameObject>();

        [TearDown]
        public void TearDown()
        {
            for (int i = _made.Count - 1; i >= 0; i--)
            {
                if (_made[i] != null) Object.DestroyImmediate(_made[i]);
            }
            _made.Clear();
        }

        private GameObject Make(string name)
        {
            var obj = new GameObject(name);
            _made.Add(obj);
            return obj;
        }

        [Test]
        public void AMeshOnlyDrawn_GivesItsCopyUp_AndOneForAColliderKeepsIt()
        {
            ArtPart part = ArtLibrary.Build(ArtKind.Rock, 0).Parts[0];
            Mesh drawn = ArtMeshFactory.BuildMesh("Drawn", part);
            Mesh solid = ArtMeshFactory.BuildMesh("Solid", part, forCollider: true);
            try
            {
                Assert.IsFalse(drawn.isReadable, "this is what the check below goes by");
                Assert.IsTrue(solid.isReadable);
            }
            finally
            {
                Object.DestroyImmediate(drawn);
                Object.DestroyImmediate(solid);
            }
        }

        [UnityTest]
        public IEnumerator EveryColliderDownAWholeCycle_IsMadeFromAReadableMesh()
        {
            Make("GameManager").AddComponent<GameManager>();
            TerrainGenerator terrain = Make("TerrainGenerator").AddComponent<TerrainGenerator>();
            terrain.SetSeed(42);
            yield return null;

            const BindingFlags inside = BindingFlags.Instance | BindingFlags.NonPublic;
            MethodInfo generate = typeof(TerrainGenerator).GetMethod("GenerateChunk", inside, null, new[] { typeof(Vector2Int) }, null);
            MethodInfo carryOn = typeof(TerrainGenerator).GetMethod("Sections_Continue", inside);
            Assert.IsNotNull(generate, "TerrainGenerator.GenerateChunk");
            Assert.IsNotNull(carryOn, "TerrainGenerator.Sections_Continue");

            // The first slopes, then the town to the moguls. A few at a time: they are let go again
            int first = 0, last = Mathf.CeilToInt((float)((CourseMap.HighCountryZ + CourseMap.CycleLength) / ChunkSize));
            int colliders = 0;
            var kinds = new HashSet<string>();
            var wrong = new SortedSet<string>();
            MethodInfo unload = typeof(TerrainGenerator).GetMethod("UnloadChunk", inside);
            Assert.IsNotNull(unload, "TerrainGenerator.UnloadChunk");

            for (int cz = first; cz <= last; cz++)
            {
                var coord = new Vector2Int(cz % 3 - 1, cz);
                generate.Invoke(terrain, new object[] { coord });
                for (int i = 0; i < IdleFrames; i++) carryOn.Invoke(terrain, null);

                foreach (MeshCollider collider in Object.FindObjectsByType<MeshCollider>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                {
                    Mesh mesh = collider.sharedMesh;
                    if (mesh == null) continue;
                    colliders++;
                    kinds.Add(collider.name);
                    if (!mesh.isReadable) wrong.Add(collider.name + " (" + mesh.name + ") in chunk " + coord);
                }

                unload.Invoke(terrain, new object[] { coord });
                yield return null;
            }

            Assert.IsEmpty(wrong, string.Join("\n", wrong));
            Assert.IsTrue(kinds.Contains("BoulderRamp"), "no ice ramp was built, so none was checked: " + string.Join(", ", kinds));
            Assert.Greater(colliders, last, "the ground alone is one for each chunk");
        }
    }
}
