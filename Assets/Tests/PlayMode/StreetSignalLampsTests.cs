using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Shredsquatch.Art;
using Shredsquatch.Core;
using Shredsquatch.Modes;
using Shredsquatch.Terrain;

namespace Shredsquatch.Tests.PlayMode
{
    /// <summary>
    /// The lamps of the traffic signals (StreetSignalLamps) in a run: lit on their posts before the camera in one
    /// draw, in the colour the run's clock gives, standing still with it; they go with the world when it is
    /// moved, and are gone out of town and on the title.
    /// </summary>
    [TestFixture]
    public class StreetSignalLampsTests
    {
        private const int Seed = 42, Crossing = 1;

        private HashSet<GameObject> _before;
        private GameManager _manager;
        private StreetSignalLamps _lamps;
        private GameObject _rider;
        private Vector3 _head;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            CourseOrigin.Reset();
            _before = new HashSet<GameObject>(Roots());

            // The head over the way down the hill at street 0's second crossing, and the chunk its post stands in
            StreetSignalHead head = StreetPlans.Town.Head(Seed, 0, 0, Crossing, StreetSignalHead.Down);
            TerrainGenerator terrain = new GameObject("TerrainGenerator").AddComponent<TerrainGenerator>();
            terrain.SetSeed(Seed);
            yield return null;
            MethodInfo generate = typeof(TerrainGenerator).GetMethod("GenerateChunk", BindingFlags.Instance | BindingFlags.NonPublic,
                null, new[] { typeof(Vector2Int) }, null);
            Assert.IsNotNull(generate, "TerrainGenerator.GenerateChunk");
            generate.Invoke(terrain, new object[] { new Vector2Int(Mathf.RoundToInt((float)head.PostX / 256f), Mathf.RoundToInt((float)head.Z / 256f)) });
            Assert.IsTrue(terrain.TryGetSurfaceHeight((float)head.PostX, (float)head.Z, out float snow));
            _head = new Vector3((float)head.HeadX, snow + StreetSignalHead.HeadHeight, (float)head.HeadZ);

            _rider = new GameObject("Player");
            _rider.transform.position = _head + new Vector3(-3f, 5f, -60f);
            var lens = new GameObject("Camera") { tag = "MainCamera" };
            lens.AddComponent<Camera>();
            lens.transform.position = _rider.transform.position;
            lens.transform.LookAt(_head);

            _manager = new GameObject("GameManager").AddComponent<GameManager>();
            _lamps = new GameObject("GameModes").AddComponent<StreetSignalLamps>();
            _lamps.SetPlayer(_rider);
            _lamps.SetTerrain(terrain);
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

        private bool Shown => _lamps.Renderer != null && _lamps.Renderer.enabled;

        // The middle and the colour of the lit disc on the head at a place: its points are the only solid ones
        private bool Lit(Vector3 head, out Vector3 middle, out Color color)
        {
            Mesh mesh = _lamps.Renderer.GetComponent<MeshFilter>().sharedMesh;
            Vector3[] points = mesh.vertices;
            Color[] colors = mesh.colors;
            int used = mesh.GetSubMesh(0).vertexCount, found = 0;
            middle = Vector3.zero;
            color = Color.clear;
            for (int i = 0; i < used; i++)
            {
                if (colors[i].a < 0.999f || (points[i] - head).magnitude > 2f) continue;
                middle += points[i];
                color = colors[i];
                found++;
            }
            if (found > 0) middle /= found;
            return found >= 8;
        }

        [UnityTest]
        public IEnumerator TheLamp_IsLitOnItsHead_InTheColourTheClockGives()
        {
            Assert.IsFalse(Shown, "nothing on the title");
            _manager.StartRun(GameMode.Standard);
            yield return null;

            var seen = new HashSet<StreetLight>();
            for (int second = 0; second < 20; second++)
            {
                _manager.CurrentRun.RunSeconds = second + 0.2;
                yield return null;
                Assert.IsTrue(Shown);
                Assert.That(_lamps.Count, Is.InRange(1, StreetSignalGlow.Crossings * StreetSignalHead.Count));
                Assert.IsTrue(Lit(_head, out Vector3 middle, out Color color), "a lamp on the head at " + second + " s");

                double clock = _manager.CurrentRun.RunSeconds;
                StreetLight light = StreetSignalHead.Shown(StreetPlans.Town.Signals, StreetSignalHead.Down, StreetPlans.Town.Phase(clock, 0, Crossing));
                ArtColor expected = StreetSignalGlow.ColorOf(light);
                Assert.AreEqual(expected.R, color.r, 0.01f, light + " at " + clock);
                Assert.AreEqual(expected.G, color.g, 0.01f, light + " at " + clock);
                Assert.AreEqual(_head.y + StreetSignalHead.LampHeight(light) - StreetSignalHead.HeadHeight, middle.y, 0.05f, light + " in its place of the three");
                seen.Add(light);
            }
            Assert.AreEqual(3, seen.Count, "green, yellow and red in one turn");

            // A paused game's lamps do not change, whatever the time
            _manager.PauseGame();
            yield return null;
            Lit(_head, out Vector3 at, out _);
            yield return new WaitForSecondsRealtime(0.5f);
            Lit(_head, out Vector3 then, out _);
            Assert.AreEqual(at, then);
            _manager.ResumeGame();
        }

        [UnityTest]
        public IEnumerator TheLamps_GoWithTheWorld_AndOutWithTheTown()
        {
            _manager.StartRun(GameMode.Standard);
            yield return null;
            yield return null;
            Assert.IsTrue(Lit(_head, out _, out _));
            Assert.IsNull(_lamps.Renderer.GetComponent<Collider>());

            var delta = new Vector3(0f, 40f, -256f);
            CourseOrigin.Shift(256.0, -40.0);
            Assert.IsTrue(Lit(_head + delta, out _, out _), "in the same frame");
            CourseOrigin.Reset();
            Assert.IsTrue(Lit(_head, out _, out _), "and back");

            Vector3 at = _rider.transform.position;
            _rider.transform.position = new Vector3(at.x, at.y, 5000f);
            yield return null;
            Assert.IsFalse(Shown, "not on the slopes");
            Assert.AreEqual(0, _lamps.Count);

            _rider.transform.position = at;
            yield return null;
            Assert.IsTrue(Shown, "at once on coming back");
            _manager.ReturnToMenu();
            yield return null;
            Assert.IsFalse(Shown);
        }
    }
}
