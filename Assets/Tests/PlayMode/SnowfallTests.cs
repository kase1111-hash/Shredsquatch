using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Shredsquatch.Core;
using Shredsquatch.Rendering;

namespace Shredsquatch.Tests.PlayMode
{
    /// <summary>
    /// The falling snow on a real camera: it falls, a pause holds it unless it is told to run on, a moved
    /// world does not disturb it, and a screen of another shape gets flakes of its own. Every frame is
    /// 1/60 s of game time.
    /// </summary>
    [TestFixture]
    public class SnowfallTests
    {
        private readonly List<GameObject> _made = new List<GameObject>();
        private float _savedCaptureDeltaTime;
        private Camera _camera;
        private Snowfall _snow;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            _savedCaptureDeltaTime = Time.captureDeltaTime;
            Time.captureDeltaTime = 1f / 60f;
            Make("GameManager").AddComponent<GameManager>();
            GameObject eye = Make("MainCamera");
            eye.tag = "MainCamera";
            _camera = eye.AddComponent<Camera>();
            _camera.aspect = 16f / 9f;
            yield return null;

            _snow = Snowfall.Create(null);
            _made.Add(_snow.gameObject);
            yield return null;
            yield return null;
            Assert.IsNotNull(_snow.Renderer, "its shader is there");
            Assert.IsTrue(_snow.Renderer.enabled);
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            Time.timeScale = 1f;
            for (int i = _made.Count - 1; i >= 0; i--)
            {
                if (_made[i] != null) Object.Destroy(_made[i]);
            }
            _made.Clear();
            Time.captureDeltaTime = _savedCaptureDeltaTime;
            yield return null;
        }

        private GameObject Make(string name)
        {
            var go = new GameObject(name);
            _made.Add(go);
            return go;
        }

        private Vector4 Phase(SnowKind kind) => _snow.Renderer.sharedMaterial.GetVectorArray("_SnowPhase")[(int)kind];

        // How far down the grains have come since from, m, less than a box
        private float Fallen(float from)
        {
            SnowfallRules.Box(_camera.aspect, SnowfallRules.Of(SnowKind.Pellet).Depth, out _, out float height, out _);
            return Mathf.Repeat(from - Phase(SnowKind.Pellet).y, 1f) * height;
        }

        [UnityTest]
        public IEnumerator Snow_Falls_AndAPauseHoldsIt_UnlessToldToRunOn()
        {
            float from = Phase(SnowKind.Pellet).y;
            for (int i = 0; i < 30; i++) yield return null;
            Assert.AreEqual(0.5f * SnowfallRules.Of(SnowKind.Pellet).Fall, Fallen(from), 0.1f);

            Time.timeScale = 0f;
            yield return null;
            from = Phase(SnowKind.Pellet).y;
            for (int i = 0; i < 10; i++) yield return null;
            Assert.AreEqual(from, Phase(SnowKind.Pellet).y, 1e-5f, "held");

            _snow.RunsWhilePaused = true;
            yield return new WaitForSecondsRealtime(0.2f);
            Assert.Greater(Fallen(from), 0.05f, "falling behind a game in the pause");
        }

        [UnityTest]
        public IEnumerator AMovedWorld_LeavesTheSnowWhereItWas()
        {
            Time.timeScale = 0f;
            yield return null;
            Vector4 before = Phase(SnowKind.Classic);
            double z = CourseOrigin.CourseZ(_camera.transform.position.z);

            // The eye and the course's origin move together
            CourseOrigin.Shift(1000.0, 0.0);
            _camera.transform.position += new Vector3(0f, 0f, -1000f);
            Assert.AreEqual(z, CourseOrigin.CourseZ(_camera.transform.position.z), 1e-3);
            yield return null;
            yield return null;
            Assert.AreEqual(0f, Mathf.Abs(Mathf.DeltaAngle(before.z * 360f, Phase(SnowKind.Classic).z * 360f)), 0.01f);
            CourseOrigin.Reset();
        }

        [UnityTest]
        public IEnumerator AnotherScreen_GetsFlakesOfItsOwn_OnceItHasSettled()
        {
            Mesh mesh = _snow.GetComponent<MeshFilter>().sharedMesh;
            int wide = mesh.vertexCount;
            Assert.AreEqual(4 * SnowfallRules.Quads(16f / 9f, Terrain.TerrainGenerator.LightTreeLine), wide);

            _camera.aspect = 9f / 19.5f;
            yield return null;
            Assert.AreEqual(wide, mesh.vertexCount, "not at every step of a window being pulled about");
            yield return new WaitForSecondsRealtime(1f);
            Assert.AreEqual(4 * SnowfallRules.Quads(9f / 19.5f, Terrain.TerrainGenerator.LightTreeLine), mesh.vertexCount);
        }
    }
}
