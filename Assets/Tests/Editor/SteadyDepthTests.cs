using System;
using NUnit.Framework;
using UnityEngine;
using Shredsquatch.Rendering;
using Object = UnityEngine.Object;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// The projection the player's camera draws with (SteadyDepth): it shows the same picture as the camera's own, and lettering
    /// two centimetres off its board stays in front of it however far down the course the rider is, reckoned as a graphics chip
    /// reckons it, in 32-bit numbers into a 24-bit depth buffer.
    /// </summary>
    [TestFixture]
    public class SteadyDepthTests
    {
        private const float Near = 0.14f, Far = 1000f;
        private Camera _camera;

        [SetUp]
        public void SetUp()
        {
            _camera = new GameObject("SteadyDepthTest").AddComponent<Camera>();
            _camera.nearClipPlane = Near;
            _camera.farClipPlane = Far;
            _camera.fieldOfView = 75f;
            _camera.aspect = 16f / 9f;
        }

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(_camera.gameObject);

        [Test]
        public void TheEndlessProjection_SeesTheSameWay()
        {
            Matrix4x4 own = _camera.projectionMatrix, endless = SteadyDepth.Endless(own, Near);
            Assert.AreEqual(own.GetRow(0), endless.GetRow(0));
            Assert.AreEqual(own.GetRow(1), endless.GetRow(1));
            Assert.AreEqual(own.GetRow(3), endless.GetRow(3));

            float last = -1.001f;
            foreach (float away in new[] { Near, 5f, 100f, 900f, 5000f })
            {
                var point = new Vector4(0.3f * away, -0.2f * away, -away, 1f);
                Vector4 a = own * point, b = endless * point;
                Assert.AreEqual(a.x / a.w, b.x / b.w, 1e-5f, away + " m");
                Assert.AreEqual(a.y / a.w, b.y / b.w, 1e-5f, away + " m");
                if (away < Far) Assert.AreEqual(a.z / a.w, b.z / b.w, 4e-4f, away + " m: as good as the same depth");
                float depth = b.z / b.w;
                Assert.Greater(depth, last, away + " m: further is deeper");
                Assert.Less(depth, 1f, away + " m");
                last = depth;
            }
        }

        [Test]
        public void FarFromTheOrigin_TwoCentimetresStayApart([Values(20f, 40f, 80f, 120f)] float away)
        {
            const int views = 500;
            var random = new System.Random(1);
            float Any(float from, float to) => from + (to - from) * (float)random.NextDouble();
            int wrongOwn = 0, wrongEndless = 0;
            for (int i = 0; i < views; i++)
            {
                // Down at the lake; the board faces the rider square on, and the lettering is where the rider sees it over the board
                var eye = new Vector3(Any(-200f, 200f), Any(-1010f, -990f), Any(4299.5f, 4300.5f));
                float yaw = Any(-28f, 28f);
                _camera.transform.SetPositionAndRotation(eye, Quaternion.Euler(Any(0f, 23f), yaw, 0f));
                float dx = (Mathf.Tan(yaw * Mathf.Deg2Rad) + Any(-0.3f, 0.3f)) * away, dy = Any(-0.2f, 0f) * away, back = 1f + 0.02f / away;
                var letter = new Vector3(eye.x + dx, eye.y + dy, eye.z + away);
                var board = new Vector3((float)(eye.x + (double)dx * back), (float)(eye.y + (double)dy * back), (float)(eye.z + (double)away * back));

                Matrix4x4 view = _camera.worldToCameraMatrix, own = _camera.projectionMatrix;
                if (!InFront(Product(own, view), letter, board)) wrongOwn++;
                if (!InFront(Product(SteadyDepth.Endless(own, Near), view), letter, board)) wrongEndless++;
            }
            Assert.AreEqual(0, wrongEndless, "the endless projection");
            Assert.Greater(wrongOwn, 0.05f * views, "the camera's own: what this is for");
        }

        private static bool InFront(in Matrix4x4 m, Vector3 a, Vector3 b) => Stored(m, a) < Stored(m, b);

        // What a 24-bit depth buffer keeps of a point. Every product and sum is a 32-bit number, as in a shader
        private static double Stored(in Matrix4x4 m, Vector3 p)
        {
            float depth = (float)((float)((float)(Row(m, 2, p) / Row(m, 3, p)) * 0.5f) + 0.5f);
            return Math.Round(depth * 16777215.0);
        }

        private static float Row(in Matrix4x4 m, int row, Vector3 p)
        {
            float sum = (float)((float)(m[row, 0] * p.x) + (float)(m[row, 1] * p.y));
            sum = (float)(sum + (float)(m[row, 2] * p.z));
            return (float)(sum + m[row, 3]);
        }

        private static Matrix4x4 Product(in Matrix4x4 a, in Matrix4x4 b)
        {
            var product = new Matrix4x4();
            for (int row = 0; row < 4; row++)
            {
                for (int column = 0; column < 4; column++)
                {
                    float sum = 0f;
                    for (int k = 0; k < 4; k++) sum = (float)(sum + (float)(a[row, k] * b[k, column]));
                    product[row, column] = sum;
                }
            }
            return product;
        }
    }
}
