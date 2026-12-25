using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Shredsquatch.Core;
using Shredsquatch.Rendering;
using Shredsquatch.Terrain;

namespace Shredsquatch.Tests.PlayMode
{
    /// <summary>
    /// The fog in the hollows in the game: drawn when some lies ahead of the camera, one draw behind the trails and the
    /// dust, gone with its chunk, and in its place on the snow when the world's origin moves.
    /// </summary>
    [TestFixture]
    public class FogWispTests
    {
        private readonly List<GameObject> _made = new List<GameObject>();

        [TearDown]
        public void TearDown()
        {
            foreach (GameObject made in _made) if (made != null) Object.DestroyImmediate(made);
            _made.Clear();
            CourseOrigin.Reset();
        }

        private GameObject Make(string name)
        {
            var obj = new GameObject(name);
            _made.Add(obj);
            return obj;
        }

        private FogWisps Fog(out Transform chunk, out Transform eye)
        {
            GameObject camera = Make("Camera");
            camera.tag = "MainCamera";
            camera.AddComponent<Camera>();
            eye = camera.transform;
            eye.position = new Vector3(0f, 2.7f, 0f);

            chunk = Make("Chunk").transform;
            var fog = Make("Fog").AddComponent<FogWisps>();
            fog.Add(chunk, new[] { new FogWispSpot { X = 2f, Z = 40f, Strength = 1f, Id = 11 } });
            return fog;
        }

        private static float NearestZ(FogWisps fog)
        {
            Mesh mesh = fog.Renderer.GetComponent<MeshFilter>().sharedMesh;
            Vector3[] points = mesh.vertices;
            float nearest = float.MaxValue;
            for (int i = 0; i < mesh.GetSubMesh(0).vertexCount; i++) nearest = Mathf.Min(nearest, points[i].z);
            return nearest;
        }

        [UnityTest]
        public IEnumerator FogAhead_IsDrawn_AndGoesWithItsChunk()
        {
            FogWisps fog = Fog(out Transform chunk, out Transform eye);
            yield return null;
            yield return null;
            Assert.IsTrue(fog.Renderer.enabled);
            Assert.AreEqual(SoftTrailMaterial.FogQueue, fog.Renderer.sharedMaterial.renderQueue);
            Assert.Less(SoftTrailMaterial.FogQueue, SoftTrailMaterial.TrailQueue);
            Assert.Greater(NearestZ(fog), 25f);

            // Behind the rider there is none
            eye.rotation = Quaternion.Euler(0f, 180f, 0f);
            yield return null;
            yield return null;
            Assert.IsFalse(fog.Renderer.enabled);

            eye.rotation = Quaternion.identity;
            yield return null;
            yield return null;
            Assert.IsTrue(fog.Renderer.enabled);
            fog.Forget(chunk);
            Assert.AreEqual(0, fog.Count);
            yield return null;
            Assert.IsFalse(fog.Renderer.enabled);
        }
    }
}
