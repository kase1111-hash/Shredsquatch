using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Shredsquatch.Art;
using Shredsquatch.Rendering;
using Shredsquatch.Terrain;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// The fog in the low places: where it gathers (FogWispLayout), and that it never gets in the way (FogWispRules): gone
    /// before it is reached, see-through where it is thickest, never more of the picture than its share, none in a storm.
    /// </summary>
    [TestFixture]
    public class FogWispRulesTests
    {
        private const float Chunk = 256f;
        private static readonly TerrainFeatureSettings On = new TerrainFeatureSettings();
        private static readonly ArtColor Grey = new ArtColor(0.6f, 0.6f, 0.6f);

        #region Places

        private static float Height(int seed, double x, double z) => (float)(TerrainFeatures.HeightOffset(seed, On, x, z) - CourseMap.Drop(z));

        private static List<FogWispSpot> Plan(int seed, int cx, int cz)
        {
            var output = new List<FogWispSpot>();
            double ox = cx * (double)Chunk, oz = cz * (double)Chunk;
            FogWispLayout.Plan(seed, On, ox, oz, Chunk, (x, z) => Height(seed, ox + x, oz + z), output);
            return output;
        }

        private static int Row(CourseSection section, double along)
        {
            double start = CourseMap.SectionStart(section, 0), end = CourseMap.SectionEnd(section, 0);
            return (int)Math.Round((start + (end - start) * along) / Chunk);
        }

        [Test]
        public void EverySection_HasItsRow_AndOnlyTheLowOnesGatherFog()
        {
            Assert.AreEqual(Enum.GetValues(typeof(CourseSection)).Length, FogWispLayout.SectionRows);
            var low = new[] { CourseSection.Mountain, CourseSection.TreeLine, CourseSection.TrickPark, CourseSection.Glacier, CourseSection.Boulders, CourseSection.Lake };
            foreach (CourseSection section in Enum.GetValues(typeof(CourseSection)))
            {
                Assert.AreEqual(low.Contains(section), FogWispLayout.Gathers(section), section.ToString());
            }
            for (int cz = 30; cz < 100; cz++)
            {
                foreach (FogWispSpot spot in Plan(42, 0, cz)) Assert.IsTrue(FogWispLayout.Gathers(CourseMap.SectionAt(cz * (double)Chunk + spot.Z)));
            }
        }

        [Test]
        public void TheSamePlaces_EveryTime_OnTheSnow_AndNotOnReservedGround()
        {
            int hollows = 0;
            for (int cz = 6; cz < 34; cz++)
            {
                List<FogWispSpot> spots = Plan(42, cz % 3 - 1, cz);
                CollectionAssert.AreEqual(spots, Plan(42, cz % 3 - 1, cz));
                Assert.LessOrEqual(spots.Count, FogWispLayout.HollowsPerChunk);
                hollows += spots.Count;
                for (int i = 0; i < spots.Count; i++)
                {
                    double x = (cz % 3 - 1) * Chunk + spots[i].X, z = cz * (double)Chunk + spots[i].Z;
                    Assert.AreEqual(Height(42, x, z), spots[i].Y, 0.01f);
                    Assert.IsFalse(TerrainFeatures.IsReserved(42, On, x, z), "over a landing or a run-up");
                    Assert.That(spots[i].Strength, Is.InRange(0.2f, 1f));
                    for (int k = 0; k < i; k++)
                    {
                        float dx = spots[k].X - spots[i].X, dz = spots[k].Z - spots[i].Z;
                        Assert.GreaterOrEqual(MathF.Sqrt(dx * dx + dz * dz), FogWispLayout.Apart);
                    }
                }
            }
            Assert.Greater(hollows, 28, "hardly any");
        }

        [Test]
        public void AnEvenSlope_HasNoHollow_AndADipDoes()
        {
            var output = new List<FogWispSpot>();
            Assert.AreEqual(0, FogWispLayout.Plan(42, On, 0, 2560, Chunk, (x, z) => -0.4f * z + 0.2f * x, output));
            int dips = 0;
            for (int cz = 9; cz < 20; cz++)
            {
                output.Clear();
                FogWispLayout.Plan(42, On, 0, cz * Chunk, Chunk, (x, z) => -0.3f * z - 3f * MathF.Exp(-((x - 16) * (x - 16) + (z + 16) * (z + 16)) / 300f), output);
                foreach (FogWispSpot spot in output)
                {
                    Assert.AreEqual(16f, spot.X);
                    Assert.AreEqual(-16f, spot.Z);
                    dips++;
                }
            }
            Assert.Greater(dips, 5);
        }

        [Test]
        public void TheCreeks_AndTheLakesShore_HaveTheirs()
        {
            int creeks = 0, shore = 0, ice = 0;
            for (int cx = -2; cx <= 2; cx++)
            {
                for (double along = 0.15; along < 0.95; along += 0.2)
                {
                    int cz = Row(CourseSection.Boulders, along);
                    foreach (FogWispSpot spot in Plan(42, cx, cz))
                    {
                        double z = cz * (double)Chunk + spot.Z, v = z - CourseMap.SectionStart(CourseSection.Boulders, 0), x = cx * (double)Chunk + spot.X;
                        if (CourseMap.SectionAt(z) != CourseSection.Boulders) continue;
                        creeks++;
                        Assert.AreEqual(BoulderCreeks.CreekX(42, 0, BoulderCreeks.NearestCreek(42, 0, x, v), v), x, 0.01, "in the bed");
                    }

                    cz = Row(CourseSection.Lake, along);
                    int here = 0;
                    foreach (FogWispSpot spot in Plan(42, cx, cz))
                    {
                        double z = cz * (double)Chunk + spot.Z;
                        if (CourseMap.SectionAt(z) != CourseSection.Lake) continue;
                        here++;
                        Assert.That(LakeLayout.Shore(42, cx * (double)Chunk + spot.X, z), Is.InRange(FogWispLayout.LakeOut, FogWispLayout.LakeUp));
                    }
                    Assert.LessOrEqual(here, FogWispLayout.LakePerChunk);
                    shore += here;

                    ice += Plan(42, cx, Row(CourseSection.Glacier, along)).Count;
                }
            }
            Assert.Greater(creeks, 60);
            Assert.Greater(shore, 20);
            Assert.Greater(ice, 10);
        }

        #endregion

        #region Drawing

        private static SoftEye Eye(float pitch = 15f)
        {
            float t = pitch * MathF.PI / 180f;
            return new SoftEye
            {
                Position = new Vec3(100f, 2.7f, 500f),
                Right = new Vec3(1f, 0f, 0f),
                Up = new Vec3(0f, MathF.Cos(t), MathF.Sin(t)),
                Forward = new Vec3(0f, -MathF.Sin(t), MathF.Cos(t)),
                TanHalfFov = MathF.Tan(37.5f * MathF.PI / 180f),
                Aspect = 16f / 9f
            };
        }

        private static FogWisp At(float right, float ahead, int id = 7)
        {
            return new FogWisp { At = new Vec3(100f + right, 0f, 500f + ahead), RiseX = 0.1f, RiseZ = -0.2f, Strength = 1f, Fade = 1f, Id = id };
        }

        private static SoftMesh Draw(FogWisp[] spots, float amount, bool light, out float fill, float time = 3f, float slid = 5f)
        {
            var mesh = new SoftMesh(FogWispRules.Vertices, FogWispRules.Indices);
            fill = FogWispRules.Draw(mesh, Eye(), spots, spots.Length, time, slid, Grey, Grey, amount, FogWispRules.Far, light);
            return mesh;
        }

        [Test]
        public void NoFog_NearerThanItMayBe()
        {
            for (float ahead = -20f; ahead < 40f; ahead += 0.5f)
            {
                for (int id = 0; id < 12; id++)
                {
                    SoftMesh mesh = Draw(new[] { At(0f, ahead, id * 53) }, 1f, false, out _);
                    for (int i = 0; i < mesh.VertexCount; i++)
                    {
                        float near = mesh.Vertices[i].Z - 500f;
                        if (mesh.Vertices[i].A <= 0f) continue;
                        Assert.Greater(near, FogWispRules.GoneAt);
                        // Half a second off at 100 km/h it is thin already
                        if (near < 14f) Assert.Less(mesh.Vertices[i].A, 0.5f * FogWispRules.Strength);
                    }
                }
            }
        }

        // Whatever stands behind a whole wisp is still seen through it
        [Test]
        public void ItsThickestPart_IsSeenThrough()
        {
            byte[] atlas = SoftAtlas.Build();
            for (int id = 0; id < 400; id++)
            {
                SoftMesh mesh = Draw(new[] { At(0f, 45f, id * 131) }, 1f, false, out _, id * 0.7f, id * 1.3f);
                for (float x = 80f; x < 120f; x += 1f)
                {
                    float through = 1f;
                    for (int p = 0; p < mesh.VertexCount; p += FogWispRules.PuffVertices)
                    {
                        // Through the thickest row of its picture
                        SoftVertex a = mesh.Vertices[p + 2], b = mesh.Vertices[p + 3];
                        float t = (x - a.X) / (b.X - a.X);
                        if (t < 0f || t > 1f) continue;
                        int px = (int)((a.U + (b.U - a.U) * t) * SoftAtlas.Size), py = (int)(a.V * SoftAtlas.Size);
                        through *= 1f - a.A * atlas[(py * SoftAtlas.Size + px) * 4 + 3] / 255f;
                    }
                    Assert.Greater(through, 0.2f, $"wisp {id}");
                }
            }
        }

        [Test]
        public void TheFoot_IsClear_AndStandsOnTheSnow()
        {
            SoftMesh mesh = Draw(new[] { At(4f, 40f) }, 1f, false, out _);
            Assert.Greater(mesh.VertexCount, 0);
            for (int p = 0; p < mesh.VertexCount; p += FogWispRules.PuffVertices)
            {
                for (int side = 0; side < 2; side++)
                {
                    SoftVertex foot = mesh.Vertices[p + side], top = mesh.Vertices[p + 4 + side];
                    Assert.AreEqual(0f, foot.A);
                    Assert.AreEqual(0.1f * (foot.X - 104f) - 0.2f * (foot.Z - 540f) + 0.05f, foot.Y, 0.01f);
                    Assert.Less(top.Y - foot.Y, FogWispRules.MaxTall * 1.7f);
                }
            }
        }

        [Test]
        public void ItsShareOfThePicture_IsKept_AtEveryDistance()
        {
            foreach (bool light in new[] { false, true })
            {
                for (float ahead = 6f; ahead < 60f; ahead += 1f)
                {
                    var spots = new FogWisp[light ? FogWispRules.MostLight : FogWispRules.Most];
                    for (int i = 0; i < spots.Length; i++) spots[i] = At((i % 3 - 1) * 6f, ahead + i * 0.5f, i * 77);
                    SoftMesh mesh = Draw(spots, 1f, light, out float fill);
                    Assert.LessOrEqual(fill, FogWispRules.FillLimit(light), $"{ahead} m");
                    if (ahead > 40f) Assert.Greater(fill, 0f, $"{ahead} m");
                    Assert.LessOrEqual(mesh.VertexCount, FogWispRules.Vertices);
                }
            }
        }

        [Test]
        public void AStorm_AndOnesTooFarOff_DrawNothing()
        {
            Assert.AreEqual(0, Draw(new[] { At(0f, 40f) }, 0f, false, out _).VertexCount);
            Assert.AreEqual(0, Draw(new[] { At(0f, FogWispRules.Far + 1f) }, 1f, false, out _).VertexCount);
            Assert.AreEqual(0, Draw(new FogWisp[0], 1f, false, out _).VertexCount);
            Assert.AreEqual(0f, FogWispRules.Share(FogWispRules.GoneAt, 150f));
            Assert.AreEqual(1f, FogWispRules.Share(40f, 150f));
            Assert.AreEqual(0f, FogWispRules.Share(150f, 150f));
            Assert.AreEqual(40f, FogWispRules.Sight(50f), 0.01f);
            Assert.AreEqual(FogWispRules.Far, FogWispRules.Sight(1000f));
        }

        [Test]
        public void MostAtDawn_LeastAtMidday_AndNoJumpInADay()
        {
            Assert.AreEqual(1f, FogWispRules.Hour(0f));
            Assert.AreEqual(1f, FogWispRules.Hour(DayCycle.DayKm + 1f), 0.001f);
            Assert.Less(FogWispRules.Hour(4.5f), 0.5f);
            Assert.Greater(FogWispRules.Hour(8f), FogWispRules.Hour(11.5f));
            Assert.Greater(FogWispRules.Hour(11.5f), FogWispRules.Hour(4.5f));
            for (float km = 0f; km < 2f * DayCycle.DayKm; km += 0.01f)
            {
                Assert.AreEqual(FogWispRules.Hour(km), FogWispRules.Hour(km + 0.01f), 0.02f, $"{km} km");
            }
        }

        [Test]
        public void ItSlides_WithTheWind_AndLooksTheSameForTheSameTime()
        {
            Assert.AreEqual(2f, FogWispRules.Slid(2f, 0f, 10f));
            Assert.AreEqual(2f + FogWispRules.SlowSlide, FogWispRules.Slid(2f, 1f, 0f), 1e-4f);
            Assert.AreEqual(2f - FogWispRules.FastSlide, FogWispRules.Slid(2f, 1f, -50f), 1e-4f);

            SoftMesh a = Draw(new[] { At(0f, 40f) }, 1f, false, out _), b = Draw(new[] { At(0f, 40f) }, 1f, false, out _);
            Assert.AreEqual(a.VertexCount, b.VertexCount);
            for (int i = 0; i < a.VertexCount; i++) Assert.AreEqual(a.Vertices[i], b.Vertices[i]);
        }

        #endregion
    }
}
