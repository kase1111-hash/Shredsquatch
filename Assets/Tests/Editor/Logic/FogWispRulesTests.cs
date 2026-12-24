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
            var low = new[] { CourseSection.Mountain, CourseSection.TreeLine, CourseSection.TrickPark, CourseSection.Glacier, CourseSection.Boulders, CourseSection.Lake,
                CourseSection.Couloir, CourseSection.Resort };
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
                    for (int side = -1; side <= 1; side++)
                    {
                        Assert.IsFalse(TerrainFeatures.IsReserved(42, On, x + side * FogWispLayout.Broad, z), "over a landing or a run-up");
                    }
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
            for (int cz = 9; cz < 26; cz++)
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
                        double x = cx * (double)Chunk + spot.X;
                        Assert.That(LakeLayout.Shore(42, x, z), Is.InRange(FogWispLayout.LakeOut, FogWispLayout.LakeUp));
                        for (int side = -1; side <= 1; side++) Assert.IsFalse(LakeLayout.ThinAt(42, x + side * FogWispLayout.Broad, z), "over thin ice");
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

        [Test]
        public void TheCouloirsFoot_AndTheLowestSprings_HaveTheirs()
        {
            int gullies = 0, springs = 0;
            for (int cx = -2; cx <= 2; cx++)
            {
                for (int cz = Row(CourseSection.Couloir, 0) - 1; cz <= Row(CourseSection.Couloir, 1) + 1; cz++)
                {
                    foreach (FogWispSpot spot in Plan(42, cx, cz))
                    {
                        double x = cx * (double)Chunk + spot.X, z = cz * (double)Chunk + spot.Z;
                        if (CourseMap.SectionAt(z) != CourseSection.Couloir) continue;
                        gullies++;
                        Assert.That(z - CourseMap.SectionStart(CourseSection.Couloir, 0), Is.InRange(FogWispLayout.GullyFrom, FogWispLayout.GullyTo));
                        Assert.IsTrue(CourseMap.TryGetGully(42, x, z, out CouloirGully gully) && gully.OnFloor, "on a wall");
                        Assert.IsFalse(TerrainFeatures.IsReserved(42, On, x, z));
                    }
                }
                for (int cz = Row(CourseSection.Resort, 0) - 1; cz <= Row(CourseSection.Resort, 1) + 1; cz++)
                {
                    foreach (FogWispSpot spot in Plan(42, cx, cz))
                    {
                        double x = cx * (double)Chunk + spot.X, z = cz * (double)Chunk + spot.Z;
                        if (CourseMap.SectionAt(z) != CourseSection.Resort) continue;
                        springs++;
                        Assert.IsTrue(HotSpringLayout.At(42, x, z, out ResortItem spring));
                        Assert.AreEqual(HotSpringLayout.PerCourt - 1, spring.Index);
                    }
                }
            }
            Assert.Greater(gullies, 15);
            Assert.Greater(springs, 20);
        }

        #endregion

        #region On the ride

        /// <summary>
        /// The game's snow: the features on four octaves of smooth noise, 50 m in all (TerrainGenerator). Unity's own noise is not to be
        /// had here, but another of the same kind has hollows as many and as deep.
        /// </summary>
        private sealed class Snow
        {
            private const float Step = 4f, Scale = 200f;
            private readonly int _seed;
            private readonly int[] _dice = new int[512];
            private readonly Dictionary<(int, int), float> _known = new Dictionary<(int, int), float>();

            public Snow(int seed)
            {
                _seed = seed;
                var random = new Random(seed);
                int[] once = Enumerable.Range(0, 256).OrderBy(_ => random.Next()).ToArray();
                for (int i = 0; i < _dice.Length; i++) _dice[i] = once[i & 255];
            }

            public float At(double x, double z)
            {
                double a = x / Step, b = z / Step;
                int i = (int)Math.Floor(a), j = (int)Math.Floor(b);
                return TerrainSurface.PlanarHeight(Corner(i, j), Corner(i + 1, j), Corner(i, j + 1), Corner(i + 1, j + 1), (float)(a - i), (float)(b - j));
            }

            private float Corner(int i, int j)
            {
                if (_known.TryGetValue((i, j), out float height)) return height;
                float sum = 0f, share = 1f, often = 1f / Scale;
                for (int octave = 0; octave < 4; octave++, share *= 0.5f, often *= 2f) sum += share * Noise(i * often + octave * 31.7f, j * often + octave * 17.3f);
                double x = i * Step, z = j * Step;
                float noise = CourseMap.SettleNoise(On, 0.5f + sum / 3.75f, x, z);
                height = (float)(50 * noise + TerrainFeatures.HeightOffset(_seed, On, x, z) - CourseMap.Drop(z));
                _known[(i, j)] = height;
                return height;
            }

            private float Noise(float x, float y)
            {
                int i = (int)MathF.Floor(x), j = (int)MathF.Floor(y);
                x -= i;
                y -= j;
                float u = x * x * x * (x * (x * 6f - 15f) + 10f), v = y * y * y * (y * (y * 6f - 15f) + 10f);
                float low = Lean(i, j, x, y) * (1f - u) + Lean(i + 1, j, x - 1f, y) * u, high = Lean(i, j + 1, x, y - 1f) * (1f - u) + Lean(i + 1, j + 1, x - 1f, y - 1f) * u;
                return 1.35f * (low * (1f - v) + high * v);
            }

            private float Lean(int i, int j, float x, float y)
            {
                float angle = _dice[_dice[i & 255] + (j & 255)] * (MathF.PI / 128f);
                return 1.25f * (MathF.Cos(angle) * x + MathF.Sin(angle) * y);
            }
        }

        /// <summary>
        /// How often a rider of the open mountain sees fog: the views, 60 m apart and in three lines down it, with a wisp from NearView to
        /// FarView metres ahead that stands clear of the snow between and covers a good eighth of what is behind it.
        /// </summary>
        private static float Seen(int seed, Snow snow, Dictionary<(int, int), List<FogWispSpot>> plans, float fromKm, float toKm, float hourKm, bool light, out float covered)
        {
            const float nearView = 20f, farView = 120f;
            float visibility = SkyModel.VisibilityAt(hourKm, true), sight = FogWispRules.Sight(visibility), density = SkyModel.FogDensity(visibility);
            var mesh = new SoftMesh(FogWispRules.Vertices, FogWispRules.Indices);
            int views = 0, seen = 0, most = light ? FogWispRules.MostLight : FogWispRules.Most;
            covered = 0f;
            for (int line = -1; line <= 1; line++)
            {
                for (double z = fromKm * 1000.0 + 5; z < toKm * 1000.0; z += 60)
                {
                    double x = line * 70;
                    SoftEye eye = Eye(12f);
                    eye.Position = new Vec3((float)x, snow.At(x, z) + 3.2f, (float)z - 4.2f);

                    var near = new List<FogWisp>();
                    int cx = (int)Math.Round(x / Chunk), cz = (int)Math.Round(z / Chunk);
                    for (int i = 0; i < 9; i++)
                    {
                        (int, int) at = (cx + i % 3 - 1, cz + i / 3 - 1);
                        if (!plans.TryGetValue(at, out List<FogWispSpot> spots))
                        {
                            double ox = at.Item1 * (double)Chunk, oz = at.Item2 * (double)Chunk;
                            FogWispLayout.Plan(seed, On, ox, oz, Chunk, (a, b) => snow.At(ox + a, oz + b), spots = plans[at] = new List<FogWispSpot>());
                        }
                        foreach (FogWispSpot spot in spots)
                        {
                            var wisp = new FogWisp
                            {
                                At = new Vec3(at.Item1 * Chunk + spot.X, spot.Y, at.Item2 * Chunk + spot.Z), RiseX = spot.RiseX, RiseZ = spot.RiseZ,
                                Strength = spot.Strength, Fade = 1f, Id = spot.Id
                            };
                            if (wisp.At.Z > eye.Position.Z && Far(wisp, eye) < sight) near.Add(wisp);
                        }
                    }
                    FogWisp[] drawn = near.OrderBy(w => Far(w, eye)).Take(most).ToArray();
                    mesh.Clear();
                    covered += FogWispRules.Draw(mesh, eye, drawn, drawn.Length, 3f, 5f, Grey, Grey, FogWispRules.Hour(hourKm), sight, light);

                    views++;
                    if (drawn.Any(w => InView(w))) seen++;

                    bool InView(FogWisp wisp)
                    {
                        Vec3 to = wisp.At + new Vec3(0f, 0.5f * FogWispRules.MinTall, 0f) - eye.Position;
                        float depth = Vec3.Dot(to, eye.Forward), wide = depth * eye.TanHalfFov;
                        if (to.Z < nearView || to.Z > farView || MathF.Abs(to.X) > 0.95f * wide * eye.Aspect || MathF.Abs(Vec3.Dot(to, eye.Up)) > 0.95f * wide) return false;
                        float puff = FogWispRules.Strength * wisp.Shown, covers = (1f - (1f - 0.95f * puff) * (1f - 0.7f * puff)) * SkyModel.FogTransmittance(density, depth);
                        if (covers < 0.12f) return false;
                        for (float t = 0.05f; t < 1f; t += 0.05f)
                        {
                            if (snow.At(eye.Position.X + to.X * t, eye.Position.Z + to.Z * t) > eye.Position.Y + to.Y * t) return false;
                        }
                        return true;
                    }
                }
            }
            covered /= views;
            return seen / (float)views;
        }

        private static float Far(in FogWisp wisp, in SoftEye eye)
        {
            float x = wisp.At.X - eye.Position.X, z = wisp.At.Z - eye.Position.Z;
            return MathF.Sqrt(x * x + z * z);
        }

        // It was one view in three at dawn, one in five at dusk and one in fourteen at night: hardly anybody noticed it
        [Test]
        public void ARiderOnTheOpenMountain_SeesFog_AboutHalfTheTime_AndNeverASheetOfIt()
        {
            foreach (bool light in new[] { false, true })
            {
                float dawn = 0f, dusk = 0f, night = 0f;
                var seeds = new[] { 42, 7, 1234 };
                foreach (int seed in seeds)
                {
                    var snow = new Snow(seed);
                    var plans = new Dictionary<(int, int), List<FogWispSpot>>();
                    dawn += Seen(seed, snow, plans, 0f, 3f, 1f, light, out float atDawn) / seeds.Length;
                    dusk += Seen(seed, snow, plans, 6f, 9f, 8f, light, out float atDusk) / seeds.Length;
                    night += Seen(seed, snow, plans, 0f, 9f, 11.5f, light, out float atNight) / seeds.Length;
                    Assert.Less(MathF.Max(atDawn, MathF.Max(atDusk, atNight)), 0.12f, $"seed {seed}: a sheet of fog");
                }
                TestContext.WriteLine($"light {light}: dawn {dawn:P0} dusk {dusk:P0} night {night:P0}");
                Assert.Greater(dawn, 0.5f, $"light {light}");
                Assert.Greater(dusk, 0.5f, $"light {light}");
                Assert.Greater(night, 0.45f, $"light {light}");
            }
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
            Assert.AreEqual(75f, FogWispRules.Sight(50f), 0.01f);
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

        // The light on loose snow at dawn, at dusk and under the moon (SnowLight), and the haze of the hour
        private static readonly (ArtColor Lit, ArtColor Shade, ArtColor Haze)[] Hours =
        {
            (new ArtColor(1f, 0.94f, 0.54f), new ArtColor(0.48f, 0.37f, 0.42f), new ArtColor(0.90f, 0.39f, 0.25f)),
            (new ArtColor(1f, 0.62f, 0.43f), new ArtColor(0.38f, 0.26f, 0.35f), new ArtColor(0.85f, 0.33f, 0.15f)),
            (new ArtColor(0.14f, 0.21f, 0.45f), new ArtColor(0.04f, 0.06f, 0.14f), new ArtColor(0.005f, 0.007f, 0.02f))
        };

        // In the snow's own colour nobody saw it
        [Test]
        public void ItIsBluer_ThanTheSunlitSnow_AndNoStain()
        {
            for (int i = 0; i < Hours.Length; i++)
            {
                (ArtColor lit, ArtColor shade, ArtColor haze) = Hours[i];
                ArtColor foot = FogWispRules.Foot(haze, lit, shade), crest = FogWispRules.Crest(lit, shade);
                if (i < 2)
                {
                    Assert.Greater(foot.B, 1.1f * foot.R);
                    Assert.Greater(foot.B / foot.R, 2f * lit.B / lit.R);
                    Assert.Greater(crest.B / crest.R, 1.5f * lit.B / lit.R);
                }
                float snow = Light(lit);
                Assert.Greater(Light(crest), Light(foot));
                Assert.That(Light(foot), Is.InRange(0.55f * snow, 1.8f * snow));
                Assert.That(Light(crest), Is.InRange(0.8f * snow, 1.8f * snow));
                // Pale against the trees and the dark behind it at any hour
                Assert.Greater(Light(foot), 1.3f * Light(shade));
            }
        }

        private static float Light(ArtColor c) => 0.2126f * c.R + 0.7152f * c.G + 0.0722f * c.B;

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
