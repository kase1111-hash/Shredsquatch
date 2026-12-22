using System;
using NUnit.Framework;
using Shredsquatch.Art;
using Shredsquatch.Player;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>Where the board has been: long enough at any speed, never joined across a jump, moved with the world.</summary>
    [TestFixture]
    public class TrailPathTests
    {
        private static readonly Vec3 Side = new Vec3(1f, 0f, 0f);

        // Rides path down +Z from z at speed for seconds, at fps; returns where it ends
        private static float Ride(TrailPath path, float z, float speed, float seconds, int fps = 60, float lasts = 1.4f)
        {
            int frames = (int)MathF.Round(seconds * fps);
            for (int i = 0; i < frames; i++)
            {
                path.Step(1f / fps);
                z += speed / fps;
                path.Lay(new Vec3(0f, 0f, z), Side, TrailPath.Spacing(speed, lasts));
            }
            return z;
        }

        [TestCase(3f)]
        [TestCase(20f)]
        [TestCase(70f)]     // over 250 km/h
        public void ItReachesBackAsLongAsTheLongestTrailLasts(float speed)
        {
            foreach (int fps in new[] { 30, 60, 240 })
            {
                var path = new TrailPath();
                float end = Ride(path, 0f, speed, 5f, fps);
                Assert.LessOrEqual(path.Count, TrailPath.Capacity);
                Assert.AreEqual(end, path.At(0).At.Z, 1e-3f, "its end is the board");
                Assert.GreaterOrEqual(path.At(path.Count - 1).Age, 1.4f, "at " + fps);
                for (int i = 1; i < path.Count; i++)
                {
                    Assert.GreaterOrEqual(path.At(i).Age, path.At(i - 1).Age);
                    Assert.LessOrEqual(path.At(i).Distance, path.At(i - 1).Distance);
                }
            }
        }

        [Test]
        public void AJumpIsNeverBridged()
        {
            var path = new TrailPath();
            float z = Ride(path, 0f, 15f, 0.5f);
            path.Break();
            Assert.IsFalse(path.Laying);
            for (int i = 0; i < 18; i++) path.Step(1f / 60f);
            float landed = z + 5f;
            Ride(path, landed, 15f, 0.3f);

            int starts = 0;
            for (int i = 0; i + 1 < path.Count; i++)
            {
                if (path.At(i).Starts)
                {
                    starts++;
                    Assert.Greater(path.At(i).At.Z, landed - 0.01f);
                    Assert.LessOrEqual(path.At(i + 1).At.Z, z + 0.01f, "the takeoff comes after it");
                    continue;
                }
                Assert.Less(path.At(i).At.Z - path.At(i + 1).At.Z, 1f, "joined places are close");
            }
            Assert.AreEqual(1, starts);

            // Asked for by the metre, the line ends where it was landed
            Assert.IsTrue(path.TryAt(2f, out TrailSample near));
            Assert.AreEqual(path.At(0).At.Z - 2f, near.At.Z, 0.02f);
            Assert.IsFalse(path.TryAt(path.At(0).At.Z - landed + 1f, out _));

            // Unless the lines before it are wanted too: then the jump is told apart from them
            float ridden = path.At(0).At.Z - landed;
            Assert.IsTrue(path.TryAt(ridden - 0.5f, out near, out bool between));
            Assert.IsFalse(between);
            Assert.AreEqual(landed + 0.5f, near.At.Z, 0.02f);
            Assert.IsTrue(path.TryAt(ridden + 1f, out _, out between));
            Assert.IsTrue(between, "in the air");
            Assert.IsTrue(path.TryAt(ridden + 5f, out near, out between));
            Assert.IsFalse(between, "on the line before it");
            Assert.Less(near.At.Z, z + 0.01f);
            Assert.IsFalse(path.TryAt(1000f, out _, out _));
        }

        [Test]
        public void TheWorldMoves_AndEveryPlaceWithIt()
        {
            var path = new TrailPath();
            Ride(path, 0f, 20f, 2f);
            var was = new Vec3[path.Count];
            for (int i = 0; i < path.Count; i++) was[i] = path.At(i).At;
            path.Shift(1f, 300f, -2000f);
            for (int i = 0; i < path.Count; i++)
            {
                Assert.AreEqual(was[i].X + 1f, path.At(i).At.X, 1e-3f);
                Assert.AreEqual(was[i].Y + 300f, path.At(i).At.Y, 1e-3f);
                Assert.AreEqual(was[i].Z - 2000f, path.At(i).At.Z, 1e-2f);
            }
        }

        [Test]
        public void APlaceKeepsItsNumber()
        {
            var path = new TrailPath();
            float z = Ride(path, 0f, 20f, 0.5f);
            int slot = path.Slot(5);
            float at = path.At(5).At.Z;
            Ride(path, z, 20f, 0.5f);
            for (int i = 0; i < path.Count; i++)
            {
                if (path.Slot(i) == slot) Assert.AreEqual(at, path.At(i).At.Z, 1e-3f);
            }
        }

        [Test]
        public void Cleared_ThereIsNothing()
        {
            var path = new TrailPath();
            Assert.IsFalse(path.TryAt(0f, out _));
            Ride(path, 0f, 20f, 1f);
            path.Clear();
            Assert.AreEqual(0, path.Count);
            Assert.IsFalse(path.Laying);
            Assert.IsFalse(path.TryAt(0f, out _));
        }
    }
}
