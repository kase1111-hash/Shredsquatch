using System;
using NUnit.Framework;
using Shredsquatch.Art;
using Shredsquatch.Core;
using Shredsquatch.Player;
using Shredsquatch.Rendering;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// The board trails as they are drawn: see-through and soft at their ends, inside their
    /// arrays at any speed, gone when they should be, steady enough in the dark not to flash.
    /// </summary>
    [TestFixture]
    public class TrailPainterTests
    {
        private const float Frame = 1f / 60f;

        private static readonly BoardTrailType[] Trails = { BoardTrailType.Fire, BoardTrailType.Rainbow, BoardTrailType.Lightning, GlitterTrail.Type };

        private static TrailDefinition Look(BoardTrailType trail) => trail == GlitterTrail.Type ? GlitterTrail.Look : Cosmetics.Trail(trail);

        private sealed class Ride
        {
            public readonly TrailPainter Painter = new TrailPainter();
            public readonly SoftMesh Mesh = new SoftMesh(TrailPainter.MaxVertices, TrailPainter.MaxIndices);
            public float Z, Speed = 17f, Carve, Dark;
            public bool Laying = true;

            public Ride(BoardTrailType trail, bool light = false) => Painter.Show(Look(trail), light);

            public SoftEye Eye => new SoftEye
            {
                Position = new Vec3(0f, 2.5f, Z - 4.5f),
                Right = new Vec3(1f, 0f, 0f),
                Up = Vec3.Up,
                Forward = new Vec3(0f, 0f, 1f),
                TanHalfFov = 0.767f,
                Aspect = 16f / 9f
            };

            public void Go(float seconds, float dt = Frame)
            {
                for (float t = 0f; t < seconds - 1e-4f; t += dt)
                {
                    Z += Speed * dt;
                    Painter.Step(new TrailFrame
                    {
                        At = new Vec3(0f, 0f, Z),
                        Travel = new Vec3(0f, 0f, 1f),
                        Side = new Vec3(1f, 0f, 0f),
                        Up = Vec3.Up,
                        ToTail = new Vec3(0f, 0f, -0.675f),
                        ToEdge = new Vec3(0.15f, 0f, 0f),
                        Velocity = new Vec3(0f, 0f, Speed),
                        Laying = Laying,
                        Carve = Carve,
                        Dark = Dark
                    }, dt);
                    Draw();
                }
            }

            public void Draw()
            {
                Mesh.Clear();
                Painter.Draw(Mesh, Eye);
            }
        }

        [Test]
        public void EveryTrailFitsItsArrays_AtAnySpeed_AndIsNotCutShort()
        {
            foreach (BoardTrailType trail in Trails)
            {
                foreach (float speed in new[] { 3f, 17f, 35f, 70f })
                {
                    foreach (float dt in new[] { 1f / 30f, 1f / 60f, 1f / 144f })
                    {
                        var ride = new Ride(trail) { Speed = speed, Carve = 1f };
                        for (int i = 0; i < 12; i++)
                        {
                            ride.Go(0.25f, dt);
                            string when = trail + " at " + speed;
                            Assert.Greater(ride.Mesh.Triangles, 50, when);
                            Assert.IsTrue(ride.Mesh.HasRoom(30, 160), when + ": " + ride.Mesh.VertexCount + ", " + ride.Mesh.IndexCount);
                        }
                    }
                }
            }
        }

        [Test]
        public void EveryPointIsANumber_AndSeeThrough()
        {
            foreach (BoardTrailType trail in Trails)
            {
                foreach (float dark in new[] { 0f, 1f })
                {
                    var ride = new Ride(trail) { Dark = dark };
                    ride.Go(1f);
                    float most = 0f;
                    for (int i = 0; i < ride.Mesh.VertexCount; i++)
                    {
                        SoftVertex v = ride.Mesh.Vertices[i];
                        Assert.IsFalse(float.IsNaN(v.X + v.Y + v.Z + v.R + v.G + v.B + v.A + v.U + v.V + v.Add), trail.ToString());
                        Assert.That(v.A, Is.InRange(0f, 1f), trail.ToString());
                        Assert.That(v.Add, Is.InRange(0f, 1f), trail.ToString());
                        Assert.That(v.V, Is.InRange(0f, 1f), trail.ToString());
                        most = MathF.Max(most, v.A);
                    }
                    Assert.Greater(most, 0.5f, trail + " can be seen");
                    for (int i = 0; i < ride.Mesh.IndexCount; i++) Assert.Less(ride.Mesh.Indices[i], ride.Mesh.VertexCount);
                }
            }
        }

        [Test]
        public void ByDayTheyCoverTheSnow_ByNightTheyGlow()
        {
            foreach (BoardTrailType trail in Trails)
            {
                Assert.Greater(Added(trail, 1f), Added(trail, 0f) + 0.1f, trail.ToString());
                Assert.Less(Added(trail, 0f), 0.25f, trail + ": light added to sunlit snow cannot be seen");
            }
        }

        private static float Added(BoardTrailType trail, float dark)
        {
            var ride = new Ride(trail) { Dark = dark };
            ride.Go(1f);
            float sum = 0f, weight = 1e-5f;
            for (int i = 0; i < ride.Mesh.VertexCount; i++)
            {
                sum += ride.Mesh.Vertices[i].Add * ride.Mesh.Vertices[i].A;
                weight += ride.Mesh.Vertices[i].A;
            }
            return sum / weight;
        }

        // It starts under the nose and ends behind: with 1.1 m of snow behind the tail in the picture, one laid from the tail would hardly show
        [Test]
        public void TheyBeginUnderTheNose_AndEndInNothing()
        {
            foreach (BoardTrailType trail in Trails)
            {
                var ride = new Ride(trail);
                ride.Go(3f);
                float ahead = float.MinValue, last = float.MaxValue, lastAlpha = 1f;
                for (int i = 0; i < ride.Mesh.VertexCount; i++)
                {
                    SoftVertex v = ride.Mesh.Vertices[i];
                    if (v.A > 0.02f) ahead = MathF.Max(ahead, v.Z - ride.Z);
                    if (v.Z < last - 1e-3f)
                    {
                        last = v.Z;
                        lastAlpha = v.A;
                    }
                }
                Assert.Greater(ahead, 0.1f, trail.ToString());
                Assert.Less(lastAlpha, 0.03f, trail + " is not cut off");
            }
        }

        [Test]
        public void InTheAirItBurnsOut_AndClearedItIsGoneAtOnce()
        {
            foreach (BoardTrailType trail in Trails)
            {
                var ride = new Ride(trail);
                ride.Go(1f);
                ride.Laying = false;
                ride.Go(0.1f);
                Assert.Greater(ride.Mesh.Triangles, 0, trail + " does not go out like a lamp");
                ride.Go(2.5f);
                Assert.AreEqual(0, ride.Painter.Bits, trail.ToString());
                float left = 0f;
                for (int i = 0; i < ride.Mesh.VertexCount; i++) left = MathF.Max(left, ride.Mesh.Vertices[i].A);
                Assert.AreEqual(0f, left, 1e-3f, trail.ToString());

                ride.Laying = true;
                ride.Go(1f);
                ride.Painter.Clear();
                ride.Draw();
                Assert.AreEqual(0, ride.Mesh.IndexCount, trail.ToString());
            }
        }

        [Test]
        public void APauseHoldsItStill()
        {
            foreach (BoardTrailType trail in Trails)
            {
                var ride = new Ride(trail);
                ride.Go(1f);
                int count = ride.Mesh.VertexCount;
                var was = (SoftVertex[])ride.Mesh.Vertices.Clone();
                ride.Painter.Step(new TrailFrame { At = new Vec3(0f, 0f, ride.Z), Travel = new Vec3(0f, 0f, 1f), Side = new Vec3(1f, 0f, 0f),
                    Up = Vec3.Up, ToTail = new Vec3(0f, 0f, -0.675f), ToEdge = new Vec3(0.15f, 0f, 0f), Velocity = new Vec3(0f, 0f, ride.Speed) }, 0f);
                ride.Draw();
                Assert.AreEqual(count, ride.Mesh.VertexCount);
                for (int i = 0; i < count; i++) Assert.AreEqual(was[i], ride.Mesh.Vertices[i], trail.ToString());
            }
        }

        [Test]
        public void TheWorldMoves_AndAllOfItGoesToo()
        {
            foreach (BoardTrailType trail in Trails)
            {
                var ride = new Ride(trail);
                ride.Go(1f);
                int count = ride.Mesh.VertexCount;
                var was = (SoftVertex[])ride.Mesh.Vertices.Clone();
                ride.Painter.Shift(0f, 16f, -64f);
                ride.Mesh.Clear();
                SoftEye eye = ride.Eye;
                eye.Position += new Vec3(0f, 16f, -64f);
                ride.Painter.Draw(ride.Mesh, eye);
                Assert.AreEqual(count, ride.Mesh.VertexCount);
                for (int i = 0; i < count; i++)
                {
                    Assert.AreEqual(was[i].Z - 64f, ride.Mesh.Vertices[i].Z, 0.01f, trail.ToString());
                    Assert.AreEqual(was[i].Y + 16f, ride.Mesh.Vertices[i].Y, 0.01f, trail.ToString());
                }
            }
        }

        // The bolts change shape, not brightness: nothing near a flash three times a second
        [Test]
        public void TheLightningDoesNotFlash()
        {
            for (int i = 0; i < 500; i++)
            {
                Assert.That(TrailLooks.StrikeBrightness(i), Is.InRange(1f - TrailLooks.FlashLimit, 1f + TrailLooks.FlashLimit));
            }

            var ride = new Ride(BoardTrailType.Lightning) { Dark = 1f };
            ride.Go(1f);
            float least = float.MaxValue, most = 0f;
            for (int f = 0; f < 120; f++)
            {
                ride.Go(Frame);
                float light = Light(ride.Mesh);
                least = MathF.Min(least, light);
                most = MathF.Max(most, light);
            }
            Assert.Less(most, least * 1.6f, "all its light together");

            // Nor does a hop over a bump put it out, and coming down light it, at a stroke
            foreach (float speed in new[] { 14f, 22f })
            {
                for (int hop = 1; hop <= 10; hop++)
                {
                    ride = new Ride(BoardTrailType.Lightning) { Dark = 1f, Speed = speed };
                    ride.Go(1f);
                    float was = Light(ride.Mesh);
                    for (int f = 0; f < 60; f++)
                    {
                        ride.Laying = f >= hop;
                        ride.Go(Frame);
                        float light = Light(ride.Mesh);
                        string when = "frame " + f + " of a hop of " + hop + " at " + speed;
                        Assert.Greater(light, was * 0.66f, when);
                        Assert.Less(light, was * 1.5f, when);
                        was = light;
                    }
                }
            }
        }

        // Alpha times area over every triangle
        private static float Light(SoftMesh mesh)
        {
            float sum = 0f;
            for (int i = 0; i < mesh.IndexCount; i += 3)
            {
                SoftVertex a = mesh.Vertices[mesh.Indices[i]], b = mesh.Vertices[mesh.Indices[i + 1]], c = mesh.Vertices[mesh.Indices[i + 2]];
                Vec3 area = Vec3.Cross(new Vec3(b.X - a.X, b.Y - a.Y, b.Z - a.Z), new Vec3(c.X - a.X, c.Y - a.Y, c.Z - a.Z));
                sum += area.Length * (a.A + b.A + c.A);
            }
            return sum;
        }

        [Test]
        public void APhoneFliesFewerLooseBits_AndNoneIsNothing()
        {
            foreach (BoardTrailType trail in Trails)
            {
                var full = new Ride(trail) { Carve = 1f };
                var light = new Ride(trail, true) { Carve = 1f };
                full.Go(2f);
                light.Go(2f);
                Assert.Less(light.Painter.Bits, full.Painter.Bits, trail.ToString());
                Assert.LessOrEqual(full.Painter.Bits, TrailLooks.Embers);
            }

            var none = new Ride(BoardTrailType.None);
            none.Go(1f);
            Assert.AreEqual(0, none.Mesh.VertexCount);
        }

        [Test]
        public void TheRainbowHasSixColoursInOrder()
        {
            Assert.AreEqual(6, TrailLooks.Bands);
            for (int i = 0; i < TrailLooks.Bands; i++)
            {
                ArtColor here = TrailLooks.Band(i + 0.5f), next = TrailLooks.Band(i + 1.5f);
                float apart = MathF.Abs(here.R - next.R) + MathF.Abs(here.G - next.G) + MathF.Abs(here.B - next.B);
                Assert.Greater(apart, 0.25f, "band " + i);
                ArtColor round = TrailLooks.Band(i + 0.5f + TrailLooks.Bands);
                Assert.AreEqual(here.R, round.R, 1e-4f);
                Assert.That(TrailLooks.BandThickness(i + 0.5f), Is.InRange(0.5f, 0.85f), "the snow shows through");
            }
        }

        [Test]
        public void TheGlitterIsGoldSilverAndPink_AndNoneOfTheTrailsToPick()
        {
            ArtColor gold = GlitterTrail.Colour(0), silver = GlitterTrail.Colour(1), pink = GlitterTrail.Colour(2);
            Assert.Greater(gold.R, gold.G);
            Assert.Greater(gold.G, gold.B * 3f);
            Assert.Less(MathF.Abs(silver.R - silver.B), 0.4f);
            Assert.Greater(silver.B, silver.R);
            Assert.Greater(pink.R, pink.B);
            Assert.Greater(pink.B, pink.G);
            Assert.AreEqual(gold.R, GlitterTrail.Colour(GlitterTrail.Colours).R);

            // The ribbon runs through them without a jump
            for (float metres = 0f; metres < 40f; metres += 0.05f)
            {
                ArtColor a = GlitterTrail.Ribbon(metres), b = GlitterTrail.Ribbon(metres + 0.05f);
                Assert.Less(MathF.Abs(a.R - b.R) + MathF.Abs(a.G - b.G) + MathF.Abs(a.B - b.B), 0.12f, "at " + metres);
            }

            // Not to be picked, saved or named
            Assert.IsEmpty(GlitterTrail.Look.Name);
            CollectionAssert.DoesNotContain(Cosmetics.Trails, GlitterTrail.Look);
            Assert.AreEqual(BoardTrailType.None, Cosmetics.Resolve(GlitterTrail.Type, 1000f));
            Assert.AreEqual(GlitterTrail.Type, GlitterTrail.Look.Type);
        }

        [Test]
        public void NothingIsAllocatedOnceItRuns()
        {
            foreach (BoardTrailType trail in Trails)
            {
                var ride = new Ride(trail);
                ride.Go(2f);
                long before = GC.GetAllocatedBytesForCurrentThread();
                ride.Go(2f);
                long taken = GC.GetAllocatedBytesForCurrentThread() - before;
                Assert.AreEqual(0L, taken, trail.ToString());
            }
        }
    }
}
