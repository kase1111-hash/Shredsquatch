using System;
using NUnit.Framework;
using Shredsquatch.Art;
using Shredsquatch.Modes;
using Shredsquatch.Rendering;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>The avalanche looked back at: it fills the slope from side to side, stands high at any distance, is only drawn when looked at and keeps to its buffers.</summary>
    [TestFixture]
    public class SnowWallTests
    {
        private const float Deg = 180f / MathF.PI;

        /// <summary>An eye at the origin, looking back up the hill (yaw 0) or to a side of that.</summary>
        private static SoftEye Eye(float yawFromBack = 0f, float pitch = 0f, float fov = 75f, float aspect = 16f / 9f)
        {
            float yaw = MathF.PI + yawFromBack / Deg, p = pitch / Deg;
            var forward = new Vec3(MathF.Sin(yaw) * MathF.Cos(p), MathF.Sin(p), MathF.Cos(yaw) * MathF.Cos(p));
            var right = new Vec3(MathF.Cos(yaw), 0f, -MathF.Sin(yaw));
            return new SoftEye
            {
                Position = new Vec3(0f, 2f, 0f), Forward = forward, Right = right, Up = Vec3.Cross(forward, right),
                TanHalfFov = MathF.Tan(fov * 0.5f / Deg), Aspect = aspect
            };
        }

        private static SnowWallScene Scene(float far, float visibility = 400f, bool light = false, float seconds = 3f) => new SnowWallScene
        {
            FootZ = -far, GroundY = far * 0.3f, Seconds = seconds, Visibility = visibility, Strength = 1f, Light = light,
            Lit = new ArtColor(0.9f, 0.93f, 1f), Shade = new ArtColor(0.4f, 0.5f, 0.7f)
        };

        private static Vec3 At(SoftVertex v) => new Vec3(v.X, v.Y, v.Z);

        private static SoftMesh Draw(SoftEye eye, SnowWallScene scene)
        {
            var mesh = new SoftMesh(SnowWall.Vertices, SnowWall.Indices);
            var wall = new SnowWall();
            wall.Reset();
            wall.Draw(mesh, eye, scene);
            return mesh;
        }

        /// <summary>The picture's box round it, -1 to 1 across and up (more is outside).</summary>
        private static (float left, float right, float bottom, float top) Seen(SoftMesh mesh, SoftEye eye)
        {
            float left = 9f, right = -9f, bottom = 9f, top = -9f;
            for (int i = 0; i < mesh.VertexCount; i++)
            {
                SoftVertex v = mesh.Vertices[i];
                Vec3 d = At(v) - eye.Position;
                float deep = Vec3.Dot(d, eye.Forward);
                if (deep < 0.5f) continue;
                float x = Vec3.Dot(d, eye.Right) / (deep * eye.TanHalfFov * eye.Aspect), y = Vec3.Dot(d, eye.Up) / (deep * eye.TanHalfFov);
                left = MathF.Min(left, x);
                right = MathF.Max(right, x);
                bottom = MathF.Min(bottom, y);
                top = MathF.Max(top, y);
            }
            return (left, right, bottom, top);
        }

        [Test]
        public void ItKeepsToItsBuffers_AndNothingIsBroken()
        {
            foreach (float far in new[] { 0f, 3f, 12f, 40f, 120f, 300f, 500f })
            foreach (float yaw in new[] { -120f, -60f, -20f, 0f, 35f, 100f })
            foreach (float sees in new[] { 48f, 400f, 2500f })
            {
                SoftMesh mesh = Draw(Eye(yaw), Scene(far, sees));
                Assert.LessOrEqual(mesh.VertexCount, SnowWall.Vertices);
                Assert.LessOrEqual(mesh.IndexCount, SnowWall.Indices);
                for (int i = 0; i < mesh.VertexCount; i++)
                {
                    Vec3 p = At(mesh.Vertices[i]);
                    Assert.IsFalse(float.IsNaN(p.X + p.Y + p.Z) || float.IsInfinity(p.X + p.Y + p.Z), $"far {far} yaw {yaw}");
                }
                for (int i = 0; i < mesh.IndexCount; i++) Assert.Less(mesh.Indices[i], mesh.VertexCount);
            }
        }

        [Test]
        public void LookedBackAt_ItFillsThePictureFromSideToSide_AndStandsHigh()
        {
            foreach (float far in new[] { 20f, 60f, 150f, 300f, 500f })
            foreach (float yaw in new[] { -30f, -12f, 0f, 12f, 30f })
            foreach (float aspect in new[] { 16f / 9f, 20f / 9f })
            {
                // Turned far to a side the picture's edge looks nearly along the wall, where it is far off and low
                float share = MathF.Abs(yaw) > 20f ? 0.55f : 1f;
                SoftEye eye = Eye(yaw, 0f, 75f, aspect);
                var box = Seen(Draw(eye, Scene(far)), eye);
                Assert.Less(box.left, yaw > 0f ? -1f : -share, $"far {far} yaw {yaw}");
                Assert.Greater(box.right, yaw < 0f ? 1f : share, $"far {far} yaw {yaw}");
                Assert.Greater(box.top - box.bottom, far < 200f ? 0.45f : 0.12f, $"far {far} yaw {yaw}");
            }
        }

        [Test]
        public void TheNearer_TheHigherInThePicture()
        {
            float before = 0f;
            foreach (float far in new[] { 500f, 300f, 150f, 80f, 40f })
            {
                SoftEye eye = Eye();
                var box = Seen(Draw(eye, Scene(far)), eye);
                Assert.Greater(box.top - box.bottom, before, far.ToString());
                before = box.top - box.bottom;
            }
            for (float far = 0f; far < 600f; far += 10f)
            {
                Assert.That(SnowWall.HighAt(far), Is.InRange(SnowWall.LeastHigh, SnowWall.MostHigh));
                Assert.GreaterOrEqual(SnowWall.HighAt(far + 10f), SnowWall.HighAt(far));
            }
        }

        [Test]
        public void LookingDownTheHill_NothingIsDrawn_AndNothingAtNoStrength()
        {
            SoftEye downhill = Eye(180f);
            Assert.IsFalse(SnowWall.InSight(downhill, -50f));
            Assert.AreEqual(0, Draw(downhill, Scene(50f)).VertexCount);
            Assert.IsTrue(SnowWall.InSight(Eye(), -50f));
            SnowWallScene gone = Scene(50f);
            gone.Strength = 0f;
            Assert.AreEqual(0, Draw(Eye(), gone).VertexCount);
        }

        [Test]
        public void APhone_HasAboutHalfOfIt()
        {
            int full = Draw(Eye(), Scene(80f)).Triangles, light = Draw(Eye(), Scene(80f, 400f, true)).Triangles;
            Assert.LessOrEqual(full, 1000);
            Assert.That(light / (float)full, Is.InRange(0.3f, 0.75f));
        }

        [Test]
        public void ItRolls()
        {
            SoftMesh a = Draw(Eye(), Scene(80f)), b = Draw(Eye(), Scene(80f, 400f, false, 3.5f));
            float moved = 0f;
            for (int i = 0; i < Math.Min(a.VertexCount, b.VertexCount); i++) moved = MathF.Max(moved, (At(a.Vertices[i]) - At(b.Vertices[i])).Length);
            Assert.Greater(moved, 0.5f);
        }
    }
}
