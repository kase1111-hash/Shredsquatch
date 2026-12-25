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
            for (int cz = 9; cz < 32; cz++)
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
                        // As far as its puffs slide and reach, and down to where a rider who comes along has to see it
                        for (double a = -FogWispRules.Reach; a <= FogWispRules.Reach; a += 2.5)
                        {
                            for (double b = -12; b <= 60; b += 2) Assert.IsFalse(LakeLayout.ThinAt(42, x + a, z + b), "over thin ice, or in front of it");
                        }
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
            int views = 0, seen = 0;
            covered = 0f;
            var near = new FogWisp[FogWispRules.Most + 1];
            for (int line = -1; line <= 1; line++)
            {
                for (double z = fromKm * 1000.0 + 5; z < toKm * 1000.0; z += 60)
                {
                    double x = line * 70;
                    SoftEye eye = Rider(snow, x, z);
                    int count = Near(seed, snow, plans, eye, sight, near);
                    mesh.Clear();
                    covered += FogWispRules.Draw(mesh, eye, near, count, 3f, 5f, Grey, Grey, FogWispRules.Hour(hourKm), sight, light);

                    views++;
                    if (near.Take(count).Any(w => InView(w))) seen++;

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

        // The rider's camera at (x, z) on the snow
        private static SoftEye Rider(Snow snow, double x, double z)
        {
            SoftEye eye = Eye(12f);
            eye.Position = new Vec3((float)x, snow.At(x, z) + 3.2f, (float)z - 4.2f);
            return eye;
        }

        // The wisps FogWisps would draw from there, into near; how many
        private static int Near(int seed, Snow snow, Dictionary<(int, int), List<FogWispSpot>> plans, in SoftEye eye, float sight, FogWisp[] near)
        {
            int cx = (int)MathF.Round(eye.Position.X / Chunk), cz = (int)MathF.Round(eye.Position.Z / Chunk), count = 0;
            for (int i = 0; i < 9; i++)
            {
                (int, int) at = (cx + i % 3 - 1, cz + i / 3 - 1);
                if (!plans.TryGetValue(at, out List<FogWispSpot> spots)) spots = plans[at] = PlanOn(seed, snow, at.Item1, at.Item2);
                foreach (FogWispSpot spot in spots)
                {
                    count = FogWispRules.Take(near, count, eye, sight, new FogWisp
                    {
                        At = new Vec3(at.Item1 * Chunk + spot.X, spot.Y, at.Item2 * Chunk + spot.Z), RiseX = spot.RiseX, RiseZ = spot.RiseZ,
                        Strength = spot.Strength, Id = spot.Id
                    });
                }
            }
            return FogWispRules.Crowd(near, count);
        }

        private static List<FogWispSpot> PlanOn(int seed, Snow snow, int cx, int cz)
        {
            var spots = new List<FogWispSpot>();
            double ox = cx * (double)Chunk, oz = cz * (double)Chunk;
            FogWispLayout.Plan(seed, On, ox, oz, Chunk, (x, z) => snow.At(ox + x, oz + z), spots);
            return spots;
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

        // The stretches with the most fog: from, to (m) and the hour (km; below 0 the place's own)
        private static readonly (string Name, double From, double To, float Hour)[] Rides =
        {
            ("dawn", 0, 3000, 1f), ("dusk", 6000, 9000, 8f), ("night", 3000, 4500, 11.5f),
            ("glacier", CourseMap.SectionStart(CourseSection.Glacier, 0), CourseMap.SectionEnd(CourseSection.Glacier, 0), -1f),
            ("boulders", CourseMap.SectionStart(CourseSection.Boulders, 0), CourseMap.SectionEnd(CourseSection.Boulders, 0), -1f),
            ("lake", CourseMap.SectionStart(CourseSection.Lake, 0), CourseMap.SectionEnd(CourseSection.Lake, 0), -1f),
            ("gullies", CourseMap.SectionStart(CourseSection.Couloir, 0) + FogWispLayout.GullyFrom - 150, CourseMap.SectionEnd(CourseSection.Couloir, 0), -1f),
            ("tree line", CourseMap.SectionStart(CourseSection.TreeLine, 0), CourseMap.SectionEnd(CourseSection.TreeLine, 0), -1f)
        };

        // Wisps that had no room any more went out in one frame, and those behind them came on: twenty to fifty times a kilometre
        [Test]
        public void NoWisp_BlinksOnOrOff_AnywhereOnTheRide()
        {
            const double step = 0.4;   // a frame at 90 km/h
            const float most = 0.1f;
            var mesh = new SoftMesh(FogWispRules.Vertices, FogWispRules.Indices);
            FogWisp[] now = new FogWisp[FogWispRules.Most + 1], before = new FogWisp[FogWispRules.Most + 1];
            foreach (int seed in new[] { 42, 7 })
            {
                var snow = new Snow(seed);
                var plans = new Dictionary<(int, int), List<FogWispSpot>>();
                foreach ((string name, double from, double to, float hour) in Rides)
                {
                    foreach (bool light in new[] { false, true })
                    {
                        foreach (double x in new[] { -70.0, 20.0 })
                        {
                            int had = -1, shown = 0;
                            for (double z = from + 5; z < to; z += step)
                            {
                                SoftEye eye = Rider(snow, x, z);
                                float km = hour < 0f ? (float)(z / 1000) : hour, sight = FogWispRules.Sight(SkyModel.VisibilityAt(km, true));
                                int count = Near(seed, snow, plans, eye, sight, now);
                                Assert.Less(count, FogWispRules.Most, "one has to give way");
                                mesh.Clear();
                                float covered = FogWispRules.Draw(mesh, eye, now, count, 3f, 5f, Grey, Grey, FogWispRules.Hour(km), sight, light);
                                if (covered > FogWispRules.FillLimit(light)) Assert.Fail($"{name}, seed {seed}, light {light}, {x} {z:0.0}: covers {covered}");
                                if (count > 0) shown++;

                                for (int i = 0; had >= 0 && i < count + had; i++)
                                {
                                    // Every one there is, and every one there was
                                    FogWisp wisp = i < count ? now[i] : before[i - count];
                                    FogWisp a = Of(before, had, wisp), b = Of(now, count, wisp);
                                    float jump = MathF.Max(MathF.Abs(a.Shown - b.Shown), MathF.Abs(a.Shown * a.Size * a.Size - b.Shown * b.Size * b.Size));
                                    if (jump > most) Assert.Fail($"{name}, seed {seed}, light {light}, {x} {z:0.0}: a wisp {wisp.At.Z - eye.Position.Z:0} m ahead goes from {a.Shown:0.00} x {a.Size:0.00} to {b.Shown:0.00} x {b.Size:0.00}");
                                }
                                (now, before) = (before, now);
                                had = count;
                            }
                            Assert.Greater(shown, 100, name);
                        }
                    }
                }
            }
        }

        // The same wisp among the first count of these; one that is not there shows nothing
        private static FogWisp Of(FogWisp[] wisps, int count, in FogWisp wisp)
        {
            for (int i = 0; i < count; i++) if (wisps[i].Id == wisp.Id && wisps[i].At.X == wisp.At.X && wisps[i].At.Z == wisp.At.Z) return wisps[i];
            return default;
        }

        // Behind two or three of them a boulder was gone, though each one could be seen through
        [Test]
        public void AllTheWispsTogether_AreSeenThrough_EverywhereOnTheRide()
        {
            byte[] atlas = SoftAtlas.Build();
            foreach (bool light in new[] { false, true })
            {
                float thickest = 1f;
                foreach (int seed in new[] { 42, 7, 1234 })
                {
                    var snow = new Snow(seed);
                    var plans = new Dictionary<(int, int), List<FogWispSpot>>();
                    foreach ((string name, double from, double to, float hour) in Rides)
                    {
                        foreach (double x in new[] { -70.0, 0.0, 70.0 })
                        {
                            for (double z = from + 5; z < to; z += 20)
                            {
                                SoftMesh mesh = View(seed, snow, plans, x, z, hour, light, out SoftEye eye);
                                for (int ahead = 15; ahead <= 110; ahead += 5)
                                {
                                    for (int aside = -ahead; aside <= ahead; aside += Math.Max(2, ahead / 15))
                                    {
                                        float through = Through(mesh, atlas, eye, new Vec3((float)x + aside, snow.At(x + aside, z + ahead) + 0.8f, (float)z + ahead));
                                        thickest = MathF.Min(thickest, through);
                                        if (through <= 0.2f) Assert.Fail($"{name}, seed {seed}, light {light}, {x} {z:0}: {through:0.000} is seen of what stands {ahead} m ahead, {aside} m aside");
                                    }
                                }
                            }
                        }
                    }
                }
                TestContext.WriteLine($"light {light}: at least {thickest:0.000} is seen through");
                Assert.Less(thickest, 0.4f, "hardly any fog");
            }
        }

        [Test]
        public void ThinIce_IsSeenInTime()
        {
            byte[] atlas = SoftAtlas.Build();
            int cells = 0;
            foreach (int seed in new[] { 42, 7, 1234 })
            {
                var snow = new Snow(seed);
                var plans = new Dictionary<(int, int), List<FogWispSpot>>();
                for (double x = -120; x <= 120; x += 20)
                {
                    for (double z = CourseMap.SectionStart(CourseSection.Lake, 0) + 5; z < CourseMap.SectionEnd(CourseSection.Lake, 0); z += 12)
                    {
                        SoftMesh mesh = null;
                        SoftEye eye = default;
                        for (int ahead = 10; ahead <= 60; ahead += 5)
                        {
                            for (int aside = -12; aside <= 12; aside += 4)
                            {
                                if (!LakeLayout.ThinAt(seed, x + aside, z + ahead)) continue;
                                mesh ??= View(seed, snow, plans, x, z, -1f, false, out eye);
                                float through = Through(mesh, atlas, eye, new Vec3((float)x + aside, snow.At(x + aside, z + ahead), (float)z + ahead));
                                if (through < 0.85f) Assert.Fail($"seed {seed}, {x} {z:0}: only {through:0.00} is seen of the thin ice {ahead} m ahead, {aside} m aside");
                                cells++;
                            }
                        }
                    }
                }
            }
            Assert.Greater(cells, 5000);
        }

        // The fog a rider at (x, z) sees, as far on in its slide as the place is down the mountain
        private static SoftMesh View(int seed, Snow snow, Dictionary<(int, int), List<FogWispSpot>> plans, double x, double z, float hour, bool light, out SoftEye eye)
        {
            var mesh = new SoftMesh(FogWispRules.Vertices, FogWispRules.Indices);
            var near = new FogWisp[FogWispRules.Most + 1];
            eye = Rider(snow, x, z);
            float km = hour < 0f ? (float)(z / 1000) : hour, sight = FogWispRules.Sight(SkyModel.VisibilityAt(km, true));
            int count = Near(seed, snow, plans, eye, sight, near);
            FogWispRules.Draw(mesh, eye, near, count, (float)z, (float)z * 1.3f, Grey, Grey, FogWispRules.Hour(km), sight, light);
            return mesh;
        }

        // How much is seen of a point through every puff in front of it. The puffs stand straight across the view
        private static float Through(SoftMesh mesh, byte[] atlas, in SoftEye eye, Vec3 point)
        {
            float through = 1f;
            for (int p = 0; p < mesh.VertexCount; p += FogWispRules.PuffVertices)
            {
                SoftVertex left = mesh.Vertices[p], right = mesh.Vertices[p + 1];
                float t = (left.Z - eye.Position.Z) / (point.Z - eye.Position.Z);
                if (t <= 0f || t >= 1f) continue;
                Vec3 at = eye.Position + (point - eye.Position) * t;
                float along = (at.X - left.X) / (right.X - left.X);
                if (along < 0f || along > 1f) continue;

                for (int row = 0; row < 4; row += 2)
                {
                    SoftVertex low = mesh.Vertices[p + row], high = mesh.Vertices[p + row + 2];
                    float foot = low.Y + (mesh.Vertices[p + row + 1].Y - low.Y) * along, top = high.Y + (mesh.Vertices[p + row + 3].Y - high.Y) * along;
                    float up = (at.Y - foot) / (top - foot);
                    if (up < 0f || up >= 1f) continue;
                    int px = (int)((left.U + (right.U - left.U) * along) * SoftAtlas.Size), py = (int)((low.V + (high.V - low.V) * up) * SoftAtlas.Size);
                    through *= 1f - (low.A + (high.A - low.A) * up) * atlas[(py * SoftAtlas.Size + px) * 4 + 3] / 255f;
                }
            }
            return through;
        }

        // Its picture is no larger than it has room for, and it goes as gently in size as in thickness
        [Test]
        public void ANearWisp_TakesNoRoomFromTheOthers_AllAtOnce()
        {
            foreach (bool light in new[] { false, true })
            {
                float before = -1f;
                for (float ahead = 60f; ahead > 0f; ahead -= 0.4f)
                {
                    var spots = new[] { At(-8f, ahead, 7), At(20f, ahead + 45f, 90), At(-40f, ahead + 80f, 55) };
                    Draw(spots, 1f, light, out _);
                    float now = spots[1].Shown * spots[1].Size;
                    if (before >= 0f) Assert.AreEqual(before, now, 0.05f, $"light {light}, {ahead} m");
                    Assert.Greater(now, 0.2f, $"light {light}, {ahead} m");
                    before = now;
                }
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
                    var spots = new FogWisp[FogWispRules.Most];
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
