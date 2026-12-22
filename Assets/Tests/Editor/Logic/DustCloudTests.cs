using System;
using NUnit.Framework;
using Shredsquatch.Art;
using Shredsquatch.Rendering;
using Shredsquatch.Tracks;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>The puffs themselves: they fly, stay over the snow, fade, and never fill the picture; the pool never grows.</summary>
    [TestFixture]
    public class DustCloudTests
    {
        private const float Frame = 1f / 60f;
        private static readonly Vec3 Down = new Vec3(0f, 0f, 1f);

        private static bool Flat(float x, float z, out float height, out Vec3 normal)
        {
            height = 0f;
            normal = Vec3.Up;
            return true;
        }

        private static SoftEye Eye(float back, float aspect = 16f / 9f) => new SoftEye
        {
            Position = new Vec3(0f, 1.5f, -back),
            Right = new Vec3(1f, 0f, 0f),
            Up = Vec3.Up,
            Forward = Down,
            TanHalfFov = 0.767f,
            Aspect = aspect
        };

        private static SoftMesh Mesh(int puffs) => new SoftMesh(puffs * DustCloud.PuffVertices, puffs * DustCloud.PuffIndices);

        private static readonly ArtColor Lit = new ArtColor(0.9f, 0.9f, 0.9f), Shade = new ArtColor(0.3f, 0.4f, 0.6f);

        [Test]
        public void TheyGoAsTheyCame()
        {
            var cloud = new DustCloud(20, Flat);
            cloud.Ring(12, Vec3.Zero, Vec3.Zero, 1f, 3f);
            Assert.AreEqual(12, cloud.Alive);
            for (int i = 0; i < 120; i++) cloud.Step(Frame, 0f);
            Assert.AreEqual(0, cloud.Alive);
            Assert.IsFalse(cloud.TryNewest(out _));
        }

        [Test]
        public void MoreThanThePoolHolds_WritesOverTheOldest()
        {
            var cloud = new DustCloud(16, Flat);
            for (int i = 0; i < 100; i++) cloud.Plume(4, Vec3.Zero, Down, Down * 10f, 0f, 0.15f, 1f);
            Assert.AreEqual(16, cloud.Alive);
            cloud.Clear();
            Assert.AreEqual(0, cloud.Alive);
        }

        [Test]
        public void ItLeavesOnTheSideItIsThrownTo_AndKeepsUpWithTheBoardAtFirst()
        {
            var cloud = new DustCloud(64, Flat);
            for (int i = 0; i < 40; i++) cloud.Plume(1, Vec3.Zero, Down, Down * 20f, 1f, 0.15f, 1f);
            for (int i = 0; i < 6; i++) cloud.Step(Frame, 0f);
            Assert.IsTrue(cloud.TryNewest(out Vec3 at));
            Assert.Greater(at.X, 0.1f, "right of a board going along +Z");
            Assert.Greater(at.Z, 0.5f, "along with it");
            Assert.Less(at.Z, 2f, "but falling behind");
        }

        [Test]
        public void TheWindTakesIt()
        {
            var still = new DustCloud(8, Flat);
            var windy = new DustCloud(8, Flat);
            still.Ring(1, Vec3.Zero, Vec3.Zero, 1f, 1f);
            windy.Ring(1, Vec3.Zero, Vec3.Zero, 1f, 1f);
            for (int i = 0; i < 30; i++)
            {
                still.Step(Frame, 0f);
                windy.Step(Frame, 10f);
            }
            still.TryNewest(out Vec3 a);
            windy.TryNewest(out Vec3 b);
            Assert.Greater(b.X, a.X + 0.5f);
        }

        // Every corner under the snow is clear, so no hard line shows where a puff meets it
        [Test]
        public void WhereItMeetsTheSnowItIsClear()
        {
            var cloud = new DustCloud(32, Flat);
            cloud.Ring(16, Vec3.Zero, Vec3.Zero, 1.3f, 3f);
            SoftMesh mesh = Mesh(32);
            for (int f = 0; f < 50; f++)
            {
                cloud.Step(Frame, 0f);
                mesh.Clear();
                cloud.Draw(mesh, Eye(6f), Lit, Shade, 10f);
                for (int i = 0; i < mesh.VertexCount; i++)
                {
                    SoftVertex v = mesh.Vertices[i];
                    if (v.Y <= 0f) Assert.AreEqual(0f, v.A, 1e-4f);
                    Assert.LessOrEqual(v.A, SnowDustRules.Alpha);
                    Assert.AreEqual(0f, v.Add, "it covers");
                }
            }
        }

        [TestCase(true, 390f / 844f)]
        [TestCase(false, 16f / 9f)]
        public void HoweverMuchThereIs_ItHardlyTakesMoreOfThePictureThanItsShare(bool light, float aspect)
        {
            int capacity = light ? SnowDustRules.LightCapacity : SnowDustRules.Capacity;
            float limit = SnowDustRules.FillLimit(light);
            // It shrinks over a few frames, so a sudden crowd takes a little more for a moment
            float most = limit * 1.35f;
            var cloud = new DustCloud(capacity, Flat);
            SoftMesh mesh = Mesh(capacity);
            for (int f = 0; f < 120; f++)
            {
                cloud.Ring(2, new Vec3(0f, 0.3f, 0f), Vec3.Zero, 1.6f, 3f);
                cloud.Step(Frame, 0f);
                mesh.Clear();
                cloud.Draw(mesh, Eye(3f, aspect), Lit, Shade, limit);
                Assert.LessOrEqual(cloud.Fill, most * 1.001f);
                Assert.LessOrEqual(Area(mesh, Eye(3f, aspect)), most * 1.001f, "as drawn");
            }
            Assert.Greater(cloud.Fill, limit * 0.5f, "a hard case, or the test shows nothing");
        }

        // One puff that comes close to the lens, or passes it, must not make the whole cloud jump in size
        [Test]
        public void OnAnUprightPhone_ThePuffsChangeSizeSmoothly()
        {
            const float speed = 28f;
            float limit = SnowDustRules.FillLimit(true);
            var cloud = new DustCloud(SnowDustRules.LightCapacity, Flat);
            SoftMesh mesh = Mesh(SnowDustRules.LightCapacity);
            float due = 0f, was = 1f, least = 1f;
            for (int f = 0; f < 480; f++)
            {
                // A hard brake straight down the slope, and a big landing in the middle of it
                var board = new Vec3(0f, 0f, f * speed * Frame);
                due += SnowDustRules.Rate(speed * 3.6f, 0f, 0f, true, DustSurface.Powder) * SnowDustRules.LightRate * Frame;
                for (; due >= 1f; due--) cloud.Plume(1, board, Down, Down * speed, 0f, 0.15f, 0.9f);
                if (f == 240) cloud.Ring(12, board, Down * (speed * 0.8f), 1.6f, 4f);

                cloud.Step(Frame, 0f);
                mesh.Clear();
                SoftEye eye = Eye(0f, 390f / 844f);
                eye.Position = board + new Vec3(0f, 1.8f, -4.5f);
                cloud.Draw(mesh, eye, Lit, Shade, limit);
                Assert.That(cloud.Squeeze / was, Is.InRange(0.96f, 1.04f), "frame " + f);
                was = cloud.Squeeze;
                least = MathF.Min(least, was);

                // Paused, it holds its size
                cloud.Draw(mesh, eye, Lit, Shade, limit * 2f);
                Assert.AreEqual(was, cloud.Squeeze, 1e-6f);
            }
            Assert.Less(least, 0.95f, "a hard case, or the test shows nothing");
        }

        // The drawn squares' own share of the picture, from their middle rows
        private static float Area(SoftMesh mesh, SoftEye eye)
        {
            float sum = 0f;
            for (int i = 0; i + 5 < mesh.VertexCount; i += 6)
            {
                SoftVertex a = mesh.Vertices[i + 2], b = mesh.Vertices[i + 3];
                float size = new Vec3(b.X - a.X, b.Y - a.Y, b.Z - a.Z).Length;
                Vec3 to = new Vec3((a.X + b.X) * 0.5f, (a.Y + b.Y) * 0.5f, (a.Z + b.Z) * 0.5f) - eye.Position;
                sum += SnowDustRules.ScreenShare(size, Vec3.Dot(to, eye.Forward), Vec3.Dot(to, eye.Right), Vec3.Dot(to, eye.Up),
                    eye.TanHalfFov, eye.Aspect);
            }
            return sum;
        }

        [Test]
        public void ItsSunnySideIsAsBrightAsTheSun_AndBrighterThanTheSnowAtNight()
        {
            // A low yellow sun over blue shade: the yellow is taken down, the brightness kept
            var low = new ArtColor(0.9f, 0.75f, 0.35f);
            ArtColor puff = DustCloud.Sunny(low, new ArtColor(0.35f, 0.38f, 0.55f));
            Assert.Greater(puff.B / puff.R, low.B / low.R * 1.4f);
            Assert.AreEqual(Grey(low), Grey(puff), 0.05f);

            var moon = new ArtColor(0.10f, 0.13f, 0.25f);
            Assert.Greater(Grey(DustCloud.Sunny(moon, new ArtColor(0.05f, 0.07f, 0.15f))), Grey(moon) * 1.3f);
        }

        private static float Grey(ArtColor c) => 0.2126f * c.R + 0.7152f * c.G + 0.0722f * c.B;

        [Test]
        public void TheWorldMoves_AndEveryPuffWithIt()
        {
            var moved = new DustCloud(8, Flat);
            var stayed = new DustCloud(8, Flat);
            moved.Ring(3, new Vec3(0f, 1f, 0f), Vec3.Zero, 1f, 1f);
            stayed.Ring(3, new Vec3(0f, 1f, 0f), Vec3.Zero, 1f, 1f);
            moved.Shift(0f, 100f, -2000f);
            moved.TryNewest(out Vec3 a);
            stayed.TryNewest(out Vec3 b);
            Assert.AreEqual(-2000f, a.Z - b.Z, 0.01f);
            Assert.AreEqual(100f, a.Y - b.Y, 0.01f);
        }

        [Test]
        public void NoSnowUnderIt_IsNoTrouble()
        {
            var cloud = new DustCloud(8, null);
            cloud.Ring(4, Vec3.Zero, Vec3.Zero, 1f, 1f);
            cloud.Step(Frame, 0f);
            SoftMesh mesh = Mesh(8);
            cloud.Draw(mesh, Eye(4f), Lit, Shade, 1f);
            Assert.AreEqual(4 * DustCloud.PuffVertices, mesh.VertexCount);
        }

        [Test]
        public void NothingIsAllocatedOnceItRuns()
        {
            var cloud = new DustCloud(SnowDustRules.Capacity, Flat);
            SoftMesh mesh = Mesh(SnowDustRules.Capacity);
            SoftEye eye = Eye(4f);
            Ride(cloud, mesh, eye, 60);
            long before = GC.GetAllocatedBytesForCurrentThread();
            Ride(cloud, mesh, eye, 120);
            long taken = GC.GetAllocatedBytesForCurrentThread() - before;
            Assert.AreEqual(0L, taken);
        }

        private static void Ride(DustCloud cloud, SoftMesh mesh, SoftEye eye, int frames)
        {
            for (int i = 0; i < frames; i++)
            {
                cloud.Plume(2, Vec3.Zero, Down, Down * 20f, 0f, 0.15f, 1f);
                cloud.Step(Frame, 1f);
                mesh.Clear();
                cloud.Draw(mesh, eye, Lit, Shade, 0.8f);
            }
        }
    }
}
