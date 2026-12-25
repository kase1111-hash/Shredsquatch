using System;
using System.Linq;
using NUnit.Framework;
using Shredsquatch.Art;
using Shredsquatch.Modes;
using Shredsquatch.Rendering;
using Shredsquatch.Terrain;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>The lit lamps of the traffic signals (StreetSignalGlow): the right one of three, on the side that is looked at, large enough to be read from 80 m up the hill.</summary>
    [TestFixture]
    public class StreetSignalGlowTests
    {
        private static SoftMesh Mesh() => new SoftMesh(StreetSignalGlow.Vertices * 4, StreetSignalGlow.Indices * 4);

        // An eye at a place, looking down the hill
        private static SoftEye Eye(Vec3 at) => new SoftEye { Position = at, Right = new Vec3(1f, 0f, 0f), Up = new Vec3(0f, 1f, 0f), Forward = new Vec3(0f, 0f, 1f), TanHalfFov = 0.577f, Aspect = 1.78f };

        [Test]
        public void OneLampIsLit_InItsPlace_RedOnTop()
        {
            var head = new StreetSignalGlow.Head { At = new Vec3(6f, 5f, 90f), Way = StreetSignalHead.Down };
            float last = float.MinValue;
            foreach (StreetLight light in new[] { StreetLight.Green, StreetLight.Yellow, StreetLight.Red })
            {
                SoftMesh mesh = Mesh();
                StreetSignalGlow.Draw(mesh, Eye(new Vec3(0f, 20f, 10f)), head, light, 0.25f);
                Assert.AreEqual(StreetSignalGlow.Vertices, mesh.VertexCount);
                Assert.AreEqual(StreetSignalGlow.Indices, mesh.IndexCount);

                SoftVertex[] disc = mesh.Vertices.Take(8).ToArray();
                float y = disc.Average(v => v.Y);
                Assert.Greater(y, last + 0.8f, "each higher than the one before");
                last = y;
                ArtColor color = StreetSignalGlow.ColorOf(light);
                foreach (SoftVertex v in disc)
                {
                    Assert.AreEqual(1f, v.A, "it covers what is behind it, by day as well");
                    Assert.AreEqual(0f, v.Add);
                    Assert.AreEqual(color.R, v.R);
                    Assert.Less(v.Z, head.At.Z - StreetSignalHead.HeadDeep / 2 - 0.1f, "before the housing");
                    Assert.Less(Math.Abs(v.X - head.At.X), StreetSignalHead.HeadWidth / 2 - 0.1f, "and on it");
                }
                foreach (SoftVertex v in mesh.Vertices.Skip(8).Take(4)) Assert.AreEqual(1f, v.Add, "the glow only adds");
            }
        }

        [Test]
        public void ALamp_IsSeenFromTheFrontOnly()
        {
            for (int way = 0; way < StreetSignalHead.Count; way++)
            {
                StreetSignalHead.Facing(way, out int fx, out int fz);
                var head = new StreetSignalGlow.Head { At = new Vec3(0f, 5f, 0f), Way = way };
                SoftMesh front = Mesh(), back = Mesh();
                StreetSignalGlow.Draw(front, Eye(new Vec3(fx * 40f + fz * 5f, 6f, fz * 40f + fx * 5f)), head, StreetLight.Red, 1f);
                StreetSignalGlow.Draw(back, Eye(new Vec3(-fx * 40f, 6f, -fz * 40f)), head, StreetLight.Red, 1f);
                Assert.Greater(front.VertexCount, 0);
                Assert.AreEqual(0, back.VertexCount);
            }
        }

        [Test]
        public void ALamp_CanBeReadFrom80MetresUpTheHill()
        {
            // On a phone's 720 lines with the game's usual 60 degrees, and on a screen of 1080
            foreach ((int lines, double least) in new[] { (720, 6.0), (1080, 9.0) })
            {
                double pixels = 2 * StreetSignalGlow.RadiusAt(80f) / (2 * 80 * Math.Tan(Math.PI / 6)) * lines;
                Assert.Greater(pixels, least, "pixels across at 80 m, of " + lines);
            }
            Assert.AreEqual(StreetSignalGlow.Radius, StreetSignalGlow.RadiusAt(10f), 1e-6f, "its own size near by");
            Assert.AreEqual(StreetSignalGlow.Radius * StreetSignalGlow.FarTimes, StreetSignalGlow.RadiusAt(500f), 1e-6f);

            // The three are told apart by colour as well as by place
            ArtColor g = StreetSignalGlow.ColorOf(StreetLight.Green), y = StreetSignalGlow.ColorOf(StreetLight.Yellow), r = StreetSignalGlow.ColorOf(StreetLight.Red);
            Assert.IsTrue(g.G > 5 * g.R && r.R > 5 * r.G && y.R > 0.9f && y.G > 0.4f && y.B < 0.1f);
        }
    }
}
