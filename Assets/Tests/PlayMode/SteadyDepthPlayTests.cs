using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Shredsquatch.Rendering;

namespace Shredsquatch.Tests.PlayMode
{
    /// <summary>
    /// SteadyDepth on a camera that draws: what the camera culls and is asked about the screen with stays its own, and the
    /// picture is still there.
    /// </summary>
    [TestFixture]
    public class SteadyDepthPlayTests
    {
        private GameObject _eye, _board;
        private RenderTexture _picture;

        [TearDown]
        public void TearDown()
        {
            Object.Destroy(_eye);
            Object.Destroy(_board);
            if (_picture != null) _picture.Release();
        }

        [UnityTest]
        public IEnumerator TheCamerasOwnMatrix_IsLeftAlone()
        {
            _picture = new RenderTexture(64, 36, 24);
            _eye = new GameObject("Eye");
            Camera camera = _eye.AddComponent<Camera>();
            camera.targetTexture = _picture;
            camera.nearClipPlane = 0.14f;
            camera.farClipPlane = 1000f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = Color.black;
            yield return null;
            Matrix4x4 projection = camera.projectionMatrix, culling = camera.cullingMatrix;

            SteadyDepth steady = _eye.AddComponent<SteadyDepth>();
            for (int frame = 0; frame < 3; frame++) yield return null;
            Assert.AreEqual(projection, camera.projectionMatrix);
            Assert.AreEqual(culling, camera.cullingMatrix);
            Assert.AreEqual(1000f, camera.farClipPlane);

            // Off and on again
            steady.enabled = false;
            yield return null;
            steady.enabled = true;
            yield return null;
            Assert.AreEqual(projection, camera.projectionMatrix);
            LogAssert.NoUnexpectedReceived();
        }

        [UnityTest]
        public IEnumerator ABoardInFrontOfTheCamera_IsStillDrawn_WhereItWas()
        {
            _picture = new RenderTexture(64, 36, 24);
            _eye = new GameObject("Eye");
            Camera camera = _eye.AddComponent<Camera>();
            camera.targetTexture = _picture;
            camera.nearClipPlane = 0.14f;
            camera.farClipPlane = 1000f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = Color.black;
            _board = GameObject.CreatePrimitive(PrimitiveType.Cube);
            _board.transform.position = new Vector3(4f, 2f, 20f);
            _board.transform.localScale = new Vector3(12f, 6f, 0.1f);
            _board.GetComponent<MeshRenderer>().sharedMaterial = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
            for (int frame = 0; frame < 2; frame++) yield return null;
            int own = Lit(out Vector2 ownMiddle);
            Assert.Greater(own, 20, "a white board on black");

            _eye.AddComponent<SteadyDepth>();
            for (int frame = 0; frame < 3; frame++) yield return null;
            Assert.AreEqual(own, Lit(out Vector2 middle), 2, "as large");
            Assert.AreEqual(ownMiddle.x, middle.x, 0.6f, "across");
            Assert.AreEqual(ownMiddle.y, middle.y, 0.6f, "up: not the other way up");
        }

        [UnityTest]
        public IEnumerator WhatStandsPastTheFarPlane_IsDrawn_OnlyWithIt()
        {
            if (SystemInfo.usesReversedZBuffer) Assert.Ignore("reversed depth needs none of it");
            _picture = new RenderTexture(64, 36, 24);
            _eye = new GameObject("Eye");
            Camera camera = _eye.AddComponent<Camera>();
            camera.targetTexture = _picture;
            camera.nearClipPlane = 0.14f;
            camera.farClipPlane = 30f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = Color.black;
            _board = GameObject.CreatePrimitive(PrimitiveType.Quad);
            _board.transform.position = new Vector3(0f, 0f, 40f);
            _board.transform.localScale = new Vector3(20f, 12f, 1f);
            _board.GetComponent<MeshRenderer>().sharedMaterial = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
            _board.GetComponent<MeshRenderer>().bounds = new Bounds(new Vector3(0f, 0f, 25f), Vector3.one * 40f);      // so that it is not culled
            for (int frame = 0; frame < 3; frame++) yield return null;
            Assert.AreEqual(0, Lit(out _), "past the camera's own far plane");

            _eye.AddComponent<SteadyDepth>();
            for (int frame = 0; frame < 3; frame++) yield return null;
            Assert.Greater(Lit(out _), 20, "the pass is not run");
        }

        // How many pixels are light, and where their middle is
        private int Lit(out Vector2 middle)
        {
            RenderTexture before = RenderTexture.active;
            RenderTexture.active = _picture;
            var copy = new Texture2D(_picture.width, _picture.height, TextureFormat.RGBA32, false);
            copy.ReadPixels(new Rect(0, 0, _picture.width, _picture.height), 0, 0);
            RenderTexture.active = before;
            int count = 0;
            middle = Vector2.zero;
            for (int y = 0; y < copy.height; y++)
            {
                for (int x = 0; x < copy.width; x++)
                {
                    if (copy.GetPixel(x, y).grayscale < 0.5f) continue;
                    middle += new Vector2(x, y);
                    count++;
                }
            }
            if (count > 0) middle /= count;
            Object.Destroy(copy);
            return count;
        }
    }
}
