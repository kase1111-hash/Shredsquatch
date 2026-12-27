using System;
using System.Collections.Generic;
using NUnit.Framework;
using Shredsquatch.Art;
using Shredsquatch.Rendering;
using Shredsquatch.Terrain;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>The stars at a take-off (JumpGapSparkle) and the built ramps' models (JumpGapArt).</summary>
    [TestFixture]
    public class JumpGapLookTests
    {
        private static readonly JumpGapLook[] Built = { JumpGapLook.Candy, JumpGapLook.SnowBank, JumpGapLook.WindLip, JumpGapLook.Logs };

        private static JumpGapSparkle.Patch Patch(int id = 77) => new JumpGapSparkle.Patch
        {
            FarLeft = new Vec3(-3f, 0f, -2.2f), FarRight = new Vec3(3f, 0f, -2.2f), NearLeft = new Vec3(-3f, 0.6f, -0.25f), NearRight = new Vec3(3f, 0.6f, -0.25f), Id = id
        };

        private static SoftEye Eye(float away) => new SoftEye
        {
            Position = new Vec3(0f, 3f, -away), Right = new Vec3(1f, 0f, 0f), Up = new Vec3(0f, 1f, 0f), Forward = new Vec3(0f, 0f, 1f), TanHalfFov = 0.6f, Aspect = 1.7f
        };

        private static SoftMesh Draw(float away, double time, float dark = 0f, float density = 0f, float share = 1f, bool light = false)
        {
            var mesh = new SoftMesh(JumpGapSparkle.Flecks * JumpGapSparkle.Vertices, JumpGapSparkle.Flecks * JumpGapSparkle.Indices);
            SoftEye eye = Eye(away);
            JumpGapSparkle.Patch patch = Patch();
            JumpGapSparkle.Draw(mesh, in eye, in patch, time, dark, density, share, light);
            return mesh;
        }

        [Test]
        public void Stars_AreThereFromSeventyMetres_AndGoOutBeforeTheRiderIs()
        {
            foreach (float away in new[] { 70f, 40f, 12f })
            {
                int lit = 0;
                for (int i = 0; i < 100; i++) if (Draw(away, i * 0.13).VertexCount > 0) lit++;
                Assert.Greater(lit, 90, away + " m: something is lit nearly always");
            }
            for (int i = 0; i < 50; i++)
            {
                Assert.AreEqual(0, Draw(JumpGapSparkle.SeenFrom + 5f, i * 0.2).VertexCount);
                Assert.AreEqual(0, Draw(2f, i * 0.2).VertexCount);
                Assert.AreEqual(0, Draw(30f, i * 0.2, share: 0f).VertexCount, "cleared");
            }
        }

        [Test]
        public void Stars_StayLowOverTheTakeOff_AndSmall()
        {
            for (int i = 0; i < 300; i++)
            {
                SoftMesh mesh = Draw(30f, i * 0.077);
                Assert.LessOrEqual(mesh.VertexCount, JumpGapSparkle.Flecks * JumpGapSparkle.Vertices);
                for (int v = 0; v < mesh.VertexCount; v++)
                {
                    SoftVertex p = mesh.Vertices[v];
                    Assert.IsTrue(p.X > -4.2f && p.X < 4.2f && p.Y > -0.9f && p.Y < 2.6f && p.Z > -3.4f && p.Z < 1f, $"({p.X}, {p.Y}, {p.Z})");
                    Assert.IsTrue(p.A > 0f && p.A <= 1f && p.Add >= 0f && p.Add <= 1f);
                    // White to ice blue, never the gold of a coin
                    Assert.IsTrue(p.B >= p.G && p.G >= p.R);
                }
            }
        }

        [Test]
        public void ThroughFogAndAtNight_TheyShine()
        {
            for (int i = 0; i < 40; i++)
            {
                SoftMesh fog = Draw(60f, i * 0.31, density: 0.02f), night = Draw(60f, i * 0.31, dark: 1f), day = Draw(60f, i * 0.31);
                Assert.AreEqual(day.VertexCount, fog.VertexCount);
                for (int v = 0; v < day.VertexCount; v++)
                {
                    Assert.Greater(night.Vertices[v].Add, day.Vertices[v].Add);
                    Assert.Greater(fog.Vertices[v].B, day.Vertices[v].B);
                }
            }
        }

        [Test]
        public void ThePhones_AreFewer_AndNothingIsAllocated()
        {
            int full = 0, phone = 0;
            for (int i = 0; i < 200; i++)
            {
                full += Draw(40f, i * 0.1).VertexCount;
                phone += Draw(40f, i * 0.1, light: true).VertexCount;
            }
            Assert.Less(phone, full / 2);
            Assert.Greater(phone, 0);

            var mesh = new SoftMesh(200, 300);
            SoftEye eye = Eye(30f);
            JumpGapSparkle.Patch patch = Patch();
            JumpGapSparkle.Draw(mesh, in eye, in patch, 0, 0f, 0f, 1f, false);
            long before = GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < 100; i++)
            {
                mesh.Clear();
                JumpGapSparkle.Draw(mesh, in eye, in patch, i * 0.1, 0.5f, 0.01f, 1f, false);
            }
            long made = GC.GetAllocatedBytesForCurrentThread() - before;
            Assert.AreEqual(0, made);
        }

        // ------------------------------------------------------------------ the ramps

        private static float Ground(double x, double z) => (float)(100 - 0.2 * z);

        private static JumpGapLip Lip(JumpGapLook look) => new JumpGapLip
        {
            Look = look, X = 1010, Z = 5020, DirX = 0.6, DirZ = 0.8, HalfWidth = 2.6, Run = 6, Rise = 1.3, Gap = 20, Id = 9
        };

        [Test]
        public void Ramps_AreSmallModels_InEveryLook()
        {
            foreach (JumpGapLook look in Built)
            {
                JumpGapLip lip = Lip(look);
                int[] triangles = new int[2];
                for (int light = 0; light < 2; light++)
                {
                    var b = new ModelBuilder("ramp");
                    JumpGapArt.Add(b, in lip, 1000, 5000, Ground, light == 1);
                    foreach (ArtPart part in b.Build().Parts)
                    {
                        triangles[light] += part.Vertices.Count / 3;
                        foreach (Vec3 v in part.Vertices)
                        {
                            Assert.IsFalse(float.IsNaN(v.X + v.Y + v.Z), look.ToString());
                            float over = v.Y - Ground(1000 + v.X, 5000 + v.Z);
                            Assert.IsTrue(over > -1f && over < 3.4f, look + " " + part.Name + ": " + over + " m over the snow");
                        }
                    }
                }
                Assert.LessOrEqual(triangles[0], 800, look.ToString());
                Assert.Less(triangles[1], triangles[0], look + ": the light one is plainer");
            }
        }

        // The body is the deck as it is drawn: rises from the snow to the lip, and nothing of it stands over that
        [Test]
        public void TheDeck_ClimbsFromTheSnowToTheLip()
        {
            foreach (JumpGapLook look in Built)
            {
                JumpGapLip lip = Lip(look);
                Vec3 top = JumpGapArt.Lip(in lip, 1000, 5000, Ground, out float angle);
                Assert.AreEqual(10f, top.X, 0.01f);
                Assert.AreEqual(20f, top.Z, 0.01f);
                Assert.AreEqual(Ground(1010, 5020) + 1.3f + JumpGapArt.Over, top.Y, 0.01f);
                Assert.IsTrue(angle > 2f && angle < 25f, "leaves at " + angle);

                float highest = float.MinValue;
                foreach (Vec3 v in JumpGapArt.Solid(in lip, 1000, 5000, Ground).Vertices)
                {
                    float over = v.Y - Ground(1000 + v.X, 5000 + v.Z);
                    highest = Math.Max(highest, over);
                    double along = lip.Along(1000 + v.X, 5000 + v.Z);
                    if (along < -lip.Run + 0.01) Assert.Less(over, 0f, "its foot is under the snow: no step to ride against");
                }
                Assert.AreEqual(1.3f + JumpGapArt.Over, highest, 0.01f);
            }
        }

        // ------------------------------------------------------------------ what stands past them

        // The biggest of each kind: a rail, a high house, a long deck and a block with its rail
        private static JumpGapLip With(JumpGapLook look, JumpGapLandingKind kind)
        {
            JumpGapLip lip = Lip(look);
            bool rail = kind == JumpGapLandingKind.Rail, house = kind == JumpGapLandingKind.House, block = kind == JumpGapLandingKind.Block;
            lip.Landing = new JumpGapLanding
            {
                Kind = kind, Near = 20, Far = house ? 36 : 42, Half = rail ? 0.4 : house ? 2.2 : 1.8, Bank = rail ? 0 : house ? 7.5 : 4,
                NearTop = house ? 3.4 : 1.2, FarTop = house ? 3.4 : block || rail ? 0.6 : 1.2, TopEnd = house ? 36 : block ? 30 : 42, WaySide = 1
            };
            return lip;
        }

        // Even snow, and snow with waves in it as big as the mountain's
        private static readonly Func<double, double, float>[] Snows = { Ground, (x, z) => Ground(x, z) + 0.3f * (float)Math.Sin(x / 5) * (float)Math.Cos(z / 7) };

        private static IEnumerable<(JumpGapLip Lip, Func<double, double, float> Snow, string Where)> Landings()
        {
            foreach (JumpGapLook look in Built)
                foreach (JumpGapLandingKind kind in new[] { JumpGapLandingKind.Rail, JumpGapLandingKind.House, JumpGapLandingKind.Deck, JumpGapLandingKind.Block })
                    for (int i = 0; i < Snows.Length; i++) yield return (With(look, kind), Snows[i], $"{look} {kind}, snow {i}");
        }

        [Test]
        public void ARampAndItsLanding_AreSmallTogether()
        {
            foreach (var (lip, snow, where) in Landings())
            {
                int[] triangles = new int[2];
                for (int light = 0; light < 2; light++)
                {
                    var b = new ModelBuilder("landing");
                    JumpGapArt.Add(b, in lip, 1000, 5000, snow, light == 1);
                    JumpGapLandingArt.Body body = JumpGapLandingArt.Plan(in lip, 1000, 5000, snow);
                    JumpGapLandingArt.Add(b, in lip, in body, light == 1);
                    foreach (ArtPart part in b.Build().Parts)
                    {
                        triangles[light] += part.Vertices.Count / 3;
                        foreach (Vec3 v in part.Vertices)
                        {
                            Assert.IsFalse(float.IsNaN(v.X + v.Y + v.Z), where);
                            float over = v.Y - snow(1000 + v.X, 5000 + v.Z);
                            Assert.Less(over, 4.6f, where + " " + part.Name + ": its ornaments are no chimneys");
                        }
                    }
                }
                Assert.LessOrEqual(triangles[0], 1300, where);
                Assert.LessOrEqual(triangles[1], 900, where);
                Assert.Less(triangles[1], triangles[0], where);
            }
        }

        // What is ridden is where it is drawn: over the snow from end to end, and its walls end under its edge, so that no board catches on them
        [Test]
        public void ItsSolids_FitItsTop()
        {
            foreach (var (lip, snow, where) in Landings())
            {
                JumpGapLanding l = lip.Landing;
                JumpGapLandingArt.Body body = JumpGapLandingArt.Plan(in lip, 1000, 5000, snow);
                for (double along = l.Near + (l.IsSolid ? 0 : JumpGapLanding.RailFoot); along <= l.TopEnd; along += 0.5)
                {
                    lip.At(along, 0, out double x, out double z);
                    Assert.GreaterOrEqual(body.TopY(along) - snow(x, z), JumpGapLandingArt.LeastOver - 0.1f, where + " at " + along);
                }
                ArtPart top = JumpGapLandingArt.Top(in body), walls = JumpGapLandingArt.Walls(in body);
                Assert.AreEqual(l.IsSolid, top != null, where);
                Assert.AreEqual(l.Kind == JumpGapLandingKind.House || l.Kind == JumpGapLandingKind.Block, walls != null, where);
                if (walls == null) continue;
                foreach (Vec3 v in walls.Vertices)
                {
                    double along = lip.Along(1000 + v.X, 5000 + v.Z), across = lip.Across(1000 + v.X, 5000 + v.Z);
                    Assert.LessOrEqual(Math.Abs(across), l.Half + 0.01, where);
                    Assert.LessOrEqual(v.Y, body.TopY(Math.Min(along, l.TopEnd - 0.001)) - JumpGapLandingArt.WallUnder + 0.02f, where + " at " + along);
                }
            }
        }

        // From the snow up, on down the hill, and never under the snow
        [Test]
        public void ItsRail_IsRiddenOntoFromTheSnowOrTheBlock()
        {
            var points = new List<Vec3>();
            var under = new List<float>();
            foreach (var (lip, snow, where) in Landings())
            {
                JumpGapLandingKind kind = lip.Landing.Kind;
                JumpGapLandingArt.Body body = JumpGapLandingArt.Plan(in lip, 1000, 5000, snow);
                JumpGapLandingArt.RailLine(in body, points, under);
                Assert.AreEqual(kind == JumpGapLandingKind.Rail || kind == JumpGapLandingKind.Block, points.Count > 1, where);
                Assert.AreEqual(points.Count, under.Count);
                for (int i = 0; i < points.Count; i++)
                {
                    Assert.Greater(points[i].Y, under[i], where);
                    if (i > 0) Assert.Greater(lip.Along(1000 + points[i].X, 5000 + points[i].Z), lip.Along(1000 + points[i - 1].X, 5000 + points[i - 1].Z), where);
                }
                if (points.Count > 0) Assert.LessOrEqual(points[0].Y - under[0], 0.15f, where + ": no step up to it");
            }
        }
    }
}
