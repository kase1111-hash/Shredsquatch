using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Shredsquatch.Core;
using Shredsquatch.Terrain;

namespace Shredsquatch.Tests.PlayMode
{
    /// <summary>
    /// The small plants on a real chunk: a handful of meshes without shadows or colliders, capsules only for the dwarf
    /// pines tall enough to hit, a rustle for a rider who runs through, and all of it gone with the chunk.
    /// </summary>
    [TestFixture]
    public class PlantTests
    {
        private const int Seed = 42;
        private const float ChunkSize = 256f;

        private readonly List<GameObject> _made = new List<GameObject>();
        private TerrainGenerator _terrain;
        private GameObject _rider;

        [TearDown]
        public void TearDown()
        {
            for (int i = _made.Count - 1; i >= 0; i--)
            {
                if (_made[i] != null) Object.DestroyImmediate(_made[i]);
            }
            _made.Clear();
            CourseOrigin.Reset();
        }

        private GameObject Make(string name)
        {
            var obj = new GameObject(name);
            _made.Add(obj);
            return obj;
        }

        private void Call(string name, Vector2Int coord)
        {
            MethodInfo method = typeof(TerrainGenerator).GetMethod(name, BindingFlags.Instance | BindingFlags.NonPublic, null, new[] { typeof(Vector2Int) }, null);
            Assert.IsNotNull(method, "TerrainGenerator." + name);
            method.Invoke(_terrain, new object[] { coord });
        }

        private IEnumerator Build(Vector2Int coord)
        {
            _terrain = Make("TerrainGenerator").AddComponent<TerrainGenerator>();
            _terrain.SetSeed(Seed);
            _rider = Make("Rider");
            _rider.transform.position = new Vector3(coord.x * ChunkSize, 5000f, coord.y * ChunkSize);
            typeof(TerrainGenerator).GetField("_player", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(_terrain, _rider.transform);
            yield return null;
            Call("GenerateChunk", coord);
            yield return null;
            Physics.SyncTransforms();
        }

        // On this chunk: every other one with plants has an object of the same name
        private static GameObject Find(Vector2Int coord, string name)
        {
            foreach (TerrainChunk chunk in Object.FindObjectsByType<TerrainChunk>(FindObjectsSortMode.None))
            {
                if (chunk.ChunkCoord != coord) continue;
                Transform found = chunk.transform.Find(name);
                return found != null ? found.gameObject : null;
            }
            Assert.Fail("no chunk " + coord);
            return null;
        }

        [UnityTest]
        public IEnumerator AChunksPlants_AreAFewMeshes_WithNothingToHitButTheTrunks_AndGoWithIt()
        {
            var coord = new Vector2Int(1, 21);
            yield return Build(coord);
            Assert.AreEqual(1, _terrain.LoadedChunkCount, "no run is on: only the chunk asked for");

            GameObject plants = Find(coord, "Plants");
            Assert.IsNotNull(plants);
            MeshRenderer[] renderers = plants.GetComponentsInChildren<MeshRenderer>(true);
            Assert.That(renderers.Length, Is.InRange(2, 6));
            foreach (MeshRenderer r in renderers) Assert.AreEqual(UnityEngine.Rendering.ShadowCastingMode.Off, r.shadowCastingMode);
            Assert.AreEqual(0, plants.GetComponentsInChildren<Collider>(true).Length, "ridden straight through");

            GameObject trunks = Find(coord, "PlantTrunks");
            if (trunks != null)
            {
                Assert.AreEqual(LayerMask.NameToLayer("Obstacles"), trunks.layer);
                foreach (CapsuleCollider trunk in trunks.GetComponents<CapsuleCollider>()) Assert.That(trunk.height, Is.InRange(0.8f, 1.6f));
            }

            var meshes = new List<Mesh>();
            foreach (MeshFilter part in plants.GetComponentsInChildren<MeshFilter>(true)) meshes.Add(part.sharedMesh);
            Assert.AreEqual(renderers.Length, meshes.Count);
            foreach (Mesh mesh in meshes) Assert.IsTrue(mesh != null);

            Call("UnloadChunk", coord);
            yield return null;
            yield return null;
            Assert.IsTrue(plants == null && trunks == null, "they go with their chunk");
            foreach (Mesh mesh in meshes) Assert.IsTrue(mesh == null, "and so do their meshes");
        }

        [UnityTest]
        public IEnumerator ARiderRunningThroughOne_BrushesIt_AndIsNotStopped()
        {
            var coord = new Vector2Int(0, 6);
            yield return Build(coord);
            var brush = Find(coord, "Plants").GetComponent<PlantBrush>();
            Assert.IsNotNull(brush);

            var plants = new List<PlantLayout.Plant> { new PlantLayout.Plant { X = 10, Z = 10, Kind = PlantLayout.Kind.Holly, Scale = 1f } };
            brush.Init(new PlantSpots(plants, 0, 0, ChunkSize, (x, z) => 0f), null);
            brush.Step(new Vector3(10f, 0f, 9f), 0.02f);
            brush.Step(new Vector3(10f, 0f, 9.4f), 0.02f);
            Assert.AreEqual(1, brush.Brushed);
            brush.Step(new Vector3(10f, 0f, 9.8f), 0.02f);
            Assert.AreEqual(1, brush.Brushed, "once a plant");

            // Put down in another one from far away: nothing
            brush.Step(new Vector3(100f, 0f, 9f), 0.02f);
            Assert.AreEqual(1, brush.Brushed);
        }
    }
}
