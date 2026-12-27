using System;
using NUnit.Framework;
using Shredsquatch.Art;
using Shredsquatch.Player;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// The shot of a catch: a low three-quarter view with the Sasquatch about half the picture tall and the rider
    /// in it, on any screen and any slope, never from under the snow, through a tree or over a ceiling.
    /// </summary>
    [TestFixture]
    public class CatchShotTests
    {
        private const float Deg = 180f / MathF.PI;

        /// <summary>A slope that falls toward +Z, with posts on it and maybe a roof.</summary>
        private sealed class Place : ICatchGround
        {
            public float Slope;                         // degrees
            public float Roof = float.PositiveInfinity;  // m over the slope
            public float Walls = float.PositiveInfinity; // m to each side of x = 0
            public Vec3[] Posts = new Vec3[0];           // Y: how thick

            public float At(float z) => -z * MathF.Tan(Slope / Deg);

            public bool Height(float x, float z, float about, out float y)
            {
                y = At(z);
                return true;
            }

            public float Ceiling(Vec3 at) => At(at.Z) + Roof;

            public float Clear(Vec3 from, Vec3 to)
            {
                float length = (to - from).Length;
                for (int i = 0; i <= 400; i++)
                {
                    Vec3 p = Vec3.Lerp(from, to, i / 400f);
                    if (p.Y < At(p.Z) + 0.2f || p.Y > Ceiling(p) || MathF.Abs(p.X) > Walls) return length * Math.Max(0, i - 1) / 400f;
                    foreach (Vec3 post in Posts)
                    {
                        float x = p.X - post.X, z = p.Z - post.Z;
                        if (x * x + z * z < post.Y * post.Y) return length * Math.Max(0, i - 1) / 400f;
                    }
                }
                return length;
            }
        }

        private static Vec3 Rider(Place place, float apart) => new Vec3(0f, place.At(apart), apart);

        /// <summary>Where a point is in the picture, -1 to 1 across and up.</summary>
        private static void See(Vec3 eye, float yaw, float pitch, float fov, float aspect, Vec3 point, out float x, out float y)
        {
            Vec3 d = point - eye;
            float cy = MathF.Cos(yaw / Deg), sy = MathF.Sin(yaw / Deg), cp = MathF.Cos(pitch / Deg), sp = MathF.Sin(pitch / Deg);
            float right = d.X * cy - d.Z * sy, along = d.X * sy + d.Z * cy;
            float forward = along * cp - d.Y * sp, up = d.Y * cp + along * sp;
            Assert.Greater(forward, 0.1f, "in front of the lens");
            float tan = MathF.Tan(fov * 0.5f / Deg);
            y = up / forward / tan;
            x = right / forward / (tan * aspect);
        }

        [TestCase(0f, 16f / 9f)]
        [TestCase(20f, 16f / 9f)]
        [TestCase(35f, 21f / 9f)]
        [TestCase(20f, 4f / 3f)]
        [TestCase(20f, 9f / 16f)]
        [TestCase(30f, 9f / 19.5f)]
        public void BothAreInThePicture_TheSasquatchAboutHalfOfIt(float slope, float aspect)
        {
            foreach (float apart in new[] { 1f, 2f, 3f })
            {
                foreach (float side in new[] { -1f, 1f })
                {
                    var place = new Place { Slope = slope };
                    Vec3 beast = Vec3.Zero, rider = Rider(place, apart);
                    string at = $" at {slope} degrees, {aspect:0.00} wide, {apart} m apart";
                    Assert.IsTrue(CatchShot.Pick(beast, rider, side, aspect, place, out Vec3 eye), "a free spot" + at);
                    Assert.AreEqual(side, MathF.Sign(eye.X), "the side asked for" + at);
                    Assert.Greater(eye.Z, 0f, "in front of the Sasquatch" + at);
                    float over = eye.Y - place.At(eye.Z);
                    Assert.That(over, Is.InRange(1f, 3f), "low over the snow" + at);
                    Assert.That((eye - beast).Length, Is.InRange(5f, 9f), "metres off" + at);

                    CatchShot.Frame(eye, beast, rider, aspect, 0f, out float yaw, out float pitch, out float fov);
                    See(eye, yaw, pitch, fov, aspect, beast, out float x, out float feet);
                    See(eye, yaw, pitch, fov, aspect, beast + Vec3.Up * CatchShot.BeastTall, out float topX, out float head);
                    float share = (head - feet) * 0.5f;
                    Assert.That(share, Is.InRange(aspect < 1f ? 0.24f : 0.36f, 0.6f), "of the picture's height" + at);
                    Assert.That(MathF.Abs(x), Is.LessThan(0.95f), "the Sasquatch across" + at);
                    Assert.That(MathF.Abs(topX), Is.LessThan(0.95f), "its head across" + at);
                    Assert.That(head, Is.LessThan(1f), "its head" + at);

                    See(eye, yaw, pitch, fov, aspect, rider + Vec3.Up * 1f, out float riderX, out float riderY);
                    Assert.That(MathF.Abs(riderX), Is.LessThan(0.97f), "the rider across" + at);
                    Assert.That(MathF.Abs(riderY), Is.LessThan(1f), "the rider up and down" + at);
                }
            }
        }

        [Test]
        public void ASpotBehindATree_IsPassedOver()
        {
            var place = new Place { Slope = 20f };
            Vec3 beast = Vec3.Zero, rider = Rider(place, 2.5f);
            Assert.IsTrue(CatchShot.Pick(beast, rider, 1f, 1.78f, place, out Vec3 free));

            // A trunk half way to it: the other side is taken, or a spot further round
            place.Posts = new[] { new Vec3(free.X * 0.5f, 0.4f, free.Z * 0.5f) };
            Assert.IsTrue(CatchShot.Pick(beast, rider, 1f, 1.78f, place, out Vec3 other));
            Assert.Greater((other - free).Length, 1f, "somewhere else");
            Vec3 chest = Vec3.Up * 1.5f;
            Assert.AreEqual((other - chest).Length, place.Clear(chest, other), 0.05f, "with a clear line");
        }

        [Test]
        public void WithTreesAllRound_ItComesNearer_OrLooksOnFromOverTheRider()
        {
            var place = new Place { Slope = 10f };
            Vec3 beast = Vec3.Zero, rider = Rider(place, 2f);

            // Trunks shoulder to shoulder, 5 m off: room for a nearer spot
            place.Posts = Ring(5f);
            Assert.IsTrue(CatchShot.Pick(beast, rider, 1f, 1.78f, place, out Vec3 near));
            Assert.That(MathF.Sqrt(near.X * near.X + near.Z * near.Z), Is.InRange(CatchShot.LeastBack - 0.01f, 4.7f));

            // Closer still: no spot will do
            place.Posts = Ring(3f);
            Assert.IsFalse(CatchShot.Pick(beast, rider, 1f, 1.78f, place, out Vec3 over));
            Assert.Greater(over.Y, rider.Y + 1.5f, "over the rider");
            Assert.Less((over - rider).Length, 5f);
        }

        private static Vec3[] Ring(float radius)
        {
            var posts = new Vec3[60];
            for (int i = 0; i < posts.Length; i++)
            {
                float a = i * 6f / Deg;
                posts[i] = new Vec3(MathF.Sin(a) * radius, 0.35f, MathF.Cos(a) * radius);
            }
            return posts;
        }

        [Test]
        public void UnderALowRoof_TheLensStaysUnderIt_AndBetweenTheWalls()
        {
            foreach (float aspect in new[] { 1.78f, 0.46f })
            {
                var place = new Place { Slope = 12f, Roof = 3.4f, Walls = 2.6f };
                Vec3 beast = Vec3.Zero, rider = Rider(place, 2.5f);
                CatchShot.Pick(beast, rider, 1f, aspect, place, out Vec3 eye);
                Assert.LessOrEqual(eye.Y, place.Ceiling(eye) - CatchShot.UnderCeiling + 0.001f, "under the roof");
                Assert.Greater(eye.Y, place.At(eye.Z) + 0.3f, "over the floor");
                Assert.Less(MathF.Abs(eye.X), 2.6f, "between the walls");
            }
        }

        [Test]
        public void BesideTheResults_TheSasquatchIsOutAtTheEdge_AndStillInThePicture()
        {
            foreach (float side in new[] { -1f, 1f })
            {
                var place = new Place { Slope = 20f };
                Vec3 beast = Vec3.Zero, rider = Rider(place, 2.5f);
                CatchShot.Pick(beast, rider, side, 16f / 9f, place, out Vec3 eye);
                CatchShot.Frame(eye, beast, rider, 16f / 9f, 1f, out float yaw, out float pitch, out float fov);
                See(eye, yaw, pitch, fov, 16f / 9f, beast + Vec3.Up * 1.4f, out float x, out _);
                Assert.That(MathF.Abs(x), Is.InRange(0.72f, 0.88f));
                See(eye, yaw, pitch, fov, 16f / 9f, rider + Vec3.Up, out float riderX, out _);
                Assert.Greater(x * MathF.Sign(x), riderX * MathF.Sign(x), "with the rider toward the middle, as before");
            }
        }

        [Test]
        public void OddNumbers_DoNoHarm()
        {
            var place = new Place();
            CatchShot.Pick(Vec3.Zero, Vec3.Zero, 0f, 1.78f, place, out Vec3 eye);
            CatchShot.Frame(eye, Vec3.Zero, Vec3.Zero, 0f, 1f, out float yaw, out float pitch, out float fov);
            foreach (float n in new[] { eye.X, eye.Y, eye.Z, yaw, pitch, fov }) Assert.IsFalse(float.IsNaN(n) || float.IsInfinity(n));
            CatchShot.Frame(Vec3.Zero, Vec3.Zero, Vec3.Zero, 1f, 0f, out yaw, out pitch, out fov);
            foreach (float n in new[] { yaw, pitch, fov }) Assert.IsFalse(float.IsNaN(n) || float.IsInfinity(n));
        }
    }
}
