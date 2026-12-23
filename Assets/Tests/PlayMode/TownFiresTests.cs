using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Shredsquatch.Core;
using Shredsquatch.Terrain;
using Shredsquatch.Town;

namespace Shredsquatch.Tests.PlayMode
{
    /// <summary>
    /// The fires in Hollypine's alleys (TownFires) in a run: the barrels near the camera burn in one
    /// draw, on their own snow; they go with the world when it is moved, and are gone out of town and on
    /// the title.
    /// </summary>
    [TestFixture]
    public class TownFiresTests
    {
        private const int Seed = 42;

        private HashSet<GameObject> _before;
        private GameManager _manager;
        private TownFires _fires;
        private GameObject _rider;
        private Camera _camera;
        private Vector3 _barrel;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            _before = new HashSet<GameObject>(Roots());

            // No GameManager while the chunk is made: the generator builds only the one it is asked for
            TerrainGenerator terrain = new GameObject("TerrainGenerator").AddComponent<TerrainGenerator>();
            terrain.SetSeed(Seed);
            yield return null;
            MethodInfo generate = typeof(TerrainGenerator).GetMethod("GenerateChunk", BindingFlags.Instance | BindingFlags.NonPublic,
                null, new[] { typeof(Vector2Int) }, null);
            Assert.IsNotNull(generate, "TerrainGenerator.GenerateChunk");
            generate.Invoke(terrain, new object[] { new Vector2Int(0, 37) });

            var barrels = new List<TownItem>();
            TownAlley.BarrelsInRect(Seed, -100, 9380, 100, 9560, barrels);
            Assert.Greater(barrels.Count, 0, "a fire in chunk (0, 37)");
            float x = (float)barrels[0].X, z = (float)barrels[0].Z;
            Assert.IsTrue(terrain.TryGetSurfaceHeight(x, z, out float y));
            _barrel = new Vector3(x, y, z);

            _rider = new GameObject("Player");
            _rider.transform.position = _barrel + new Vector3(-3f, 2.4f, -8f);
            var lens = new GameObject("Camera") { tag = "MainCamera" };
            _camera = lens.AddComponent<Camera>();
            _camera.transform.position = _barrel + new Vector3(-3f, 4f, -12f);
            _camera.transform.LookAt(_barrel);

            _manager = new GameObject("GameManager").AddComponent<GameManager>();
            _fires = new GameObject("GameModes").AddComponent<TownFires>();
            _fires.SetPlayer(_rider);
            _fires.SetTerrain(terrain);
            yield return null;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            CourseOrigin.Reset();
            Time.timeScale = 1f;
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

        private bool Shown => _fires.Renderer != null && _fires.Renderer.enabled;

        // Drawn points within four metres across the snow of a place
        private int PointsNear(Vector3 at)
        {
            int near = 0;
            Mesh mesh = _fires.Renderer.GetComponent<MeshFilter>().sharedMesh;
            Vector3[] points = mesh.vertices;
            int used = mesh.GetSubMesh(0).vertexCount;
            for (int i = 0; i < used; i++)
            {
                if (Mathf.Abs(points[i].x - at.x) < 4f && Mathf.Abs(points[i].z - at.z) < 4f && Mathf.Abs(points[i].y - at.y) < 8f) near++;
            }
            return near;
        }

        [UnityTest]
        public IEnumerator TheNearestFires_Burn_WhereTheBarrelsStand()
        {
            Assert.IsFalse(Shown, "nothing on the title");
            _manager.StartRun(GameMode.Standard);
            yield return null;
            yield return null;
            Assert.IsTrue(Shown);
            Assert.That(_fires.Count, Is.InRange(1, BarrelFire.Fires));
            Assert.Greater(PointsNear(_barrel), 20);
            Assert.IsNull(_fires.Renderer.GetComponent<Collider>());

            // The world is moved: they are there in the same frame
            var delta = new Vector3(0f, 40f, -256f);
            CourseOrigin.Shift(256.0, -40.0);
            Assert.Greater(PointsNear(_barrel + delta), 20, "they go with the world");
        }

        [UnityTest]
        public IEnumerator OutOfTown_AndOnTheTitle_NothingIsDrawn()
        {
            _manager.StartRun(GameMode.Standard);
            yield return null;
            yield return null;
            Assert.IsTrue(Shown);

            Vector3 at = _rider.transform.position;
            _rider.transform.position = new Vector3(at.x, at.y, 5000f);
            yield return null;
            Assert.IsFalse(Shown, "not on the slopes");
            Assert.AreEqual(0, _fires.Count);

            _rider.transform.position = at;
            yield return null;
            Assert.IsTrue(Shown, "at once on coming back");
            _manager.ReturnToMenu();
            yield return null;
            Assert.IsFalse(Shown);
        }
    }
}
