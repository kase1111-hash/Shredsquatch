using System;
using NUnit.Framework;
using Shredsquatch.Art;
using Shredsquatch.Rendering;
using Shredsquatch.Terrain;
using Shredsquatch.Town;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// The moving part of the alleys' fires (BarrelFire): never more points than it says, thinner on a
    /// phone, over the barrel and on its snow, gone in the distance, and flickering without flashing.
    /// </summary>
    [TestFixture]
    public class BarrelFireTests
    {
        private static SoftEye Eye(float away) => new SoftEye
        {
            Position = new Vec3(0f, 2f, -away), Right = new Vec3(1f, 0f, 0f), Up = Vec3.Up, Forward = new Vec3(0f, 0f, 1f), TanHalfFov = 0.7f, Aspect = 1.6f
        };

        private static readonly BarrelFire.Place Place = new BarrelFire.Place { At = new Vec3(3f, 5f, 7f), SlopeX = 0.05f, SlopeZ = -0.2f, Seed = 77 };

        [Test]
        public void AFire_FitsItsPoints_AtEveryMoment()
        {
            var mesh = new SoftMesh(BarrelFire.Fires * BarrelFire.Vertices, BarrelFire.Fires * BarrelFire.Indices);
            for (int n = 0; n < 2000; n++)
            {
                float time = n * 0.0371f;
                mesh.Clear();
                BarrelFire.Draw(mesh, Eye(12f), Place, time, 1f, 1f, false);
                int full = mesh.VertexCount;
                Assert.LessOrEqual(full, BarrelFire.Vertices);
                Assert.LessOrEqual(mesh.IndexCount, BarrelFire.Indices);
                Assert.Greater(full, 4 * BarrelFire.Tongues);

                for (int i = 0; i < full; i++)
                {
                    SoftVertex v = mesh.Vertices[i];
                    Assert.That(v.A, Is.InRange(0f, 1f));
                    Assert.That(Math.Abs(v.X - Place.At.X), Is.LessThan(BarrelFire.GlowRadius + 0.3f));
                    Assert.That(v.Y - Place.At.Y, Is.InRange(-1.2f, TownAlley.BarrelHeight + 6f));
                    Assert.That(Math.Abs(v.Z - Place.At.Z), Is.LessThan(BarrelFire.GlowRadius + 0.3f));
                }

                mesh.Clear();
                BarrelFire.Draw(mesh, Eye(12f), Place, time, 1f, 1f, true);
                Assert.Less(mesh.VertexCount, full, "thinner on a phone");
            }
        }

        [Test]
        public void TheGlow_LiesOnTheSnowsSlope()
        {
            var mesh = new SoftMesh(BarrelFire.Vertices, BarrelFire.Indices);
            BarrelFire.Draw(mesh, Eye(12f), Place, 1f, 1f, 1f, false);
            for (int i = 0; i < 4; i++)
            {
                SoftVertex v = mesh.Vertices[i];
                float snow = Place.At.Y + (v.X - Place.At.X) * Place.SlopeX + (v.Z - Place.At.Z) * Place.SlopeZ;
                Assert.AreEqual(BarrelFire.GlowLift, v.Y - snow, 1e-3f);
            }
        }

        [Test]
        public void ItFadesWithDistance_AndByDay()
        {
            Assert.AreEqual(1f, BarrelFire.Shown(5f));
            Assert.AreEqual(1f, BarrelFire.Shown(BarrelFire.Near));
            Assert.AreEqual(0f, BarrelFire.Shown(BarrelFire.Reach));
            Assert.AreEqual(0f, BarrelFire.Shown(BarrelFire.Reach + 50f));

            var mesh = new SoftMesh(BarrelFire.Vertices, BarrelFire.Indices);
            BarrelFire.Draw(mesh, Eye(95f), Place, 1f, 0f, 1f, false);
            Assert.AreEqual(0, mesh.VertexCount, "nothing far off");
            BarrelFire.Draw(mesh, Eye(12f), Place, 1f, 1f, 1f, false);
            float night = mesh.Vertices[0].A;
            mesh.Clear();
            BarrelFire.Draw(mesh, Eye(12f), Place, 1f, 1f, 0.25f, false);
            Assert.AreEqual(night * 0.25f, mesh.Vertices[0].A, 1e-3f, "by day its light on the snow is faint");
        }

        [Test]
        public void ItFlickers_ButNeverFlashes()
        {
            float low = 9f, high = 0f, most = 0f, last = BarrelFire.Flicker(0f, 5);
            for (int n = 1; n < 6000; n++)
            {
                float now = BarrelFire.Flicker(n / 60f, 5);
                low = Math.Min(low, now);
                high = Math.Max(high, now);
                most = Math.Max(most, Math.Abs(now - last));
                last = now;
            }
            Assert.That(low, Is.InRange(0.79f, 0.9f));
            Assert.That(high, Is.InRange(1.1f, 1.21f));
            Assert.Less(most, 0.06f, "from one frame to the next");
            Assert.AreNotEqual(BarrelFire.Flicker(1f, 5), BarrelFire.Flicker(1f, 6), "two fires are not in step");
        }

        [Test]
        public void AFullMesh_TakesNoHalfFire()
        {
            var mesh = new SoftMesh(BarrelFire.Vertices + 3, BarrelFire.Indices + 3);
            BarrelFire.Draw(mesh, Eye(12f), Place, 1f, 1f, 1f, false);
            int one = mesh.VertexCount;
            BarrelFire.Draw(mesh, Eye(12f), Place, 2f, 1f, 1f, false);
            Assert.AreEqual(one, mesh.VertexCount);
        }
    }
}
