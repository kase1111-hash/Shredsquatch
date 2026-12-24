using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Shredsquatch.Art;
using Shredsquatch.Modes;
using Shredsquatch.Terrain;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// Hollypine's look (TownArt, CarArt): two merged models a chunk, the same every time, inside
    /// the triangle budget, on a fixed set of the town's own colours, with the street drape lying
    /// on the snow and the glow rising through the dusk into the night.
    /// </summary>
    [TestFixture]
    public class TownArtTests
    {
        private static readonly int[] Seeds = { 1, 42, 2026 };
        private const double Chunk = 256;

        // The snow as a chunk would give it (chunk-local m): the town's grade and 100 m waves 1.7 m high
        private static Func<double, double, float> Ground(double originZ)
        {
            return (x, z) => (float)(-(z - originZ) * 0.2 + 1.7 * Math.Sin(x * 2 * Math.PI / 100) * Math.Cos(z * 2 * Math.PI / 100));
        }

        private static List<TownItem> ChunkItems(int seed, int cx, int cz)
        {
            var items = new List<TownItem>();
            double minX = (cx - 0.5) * Chunk, minZ = (cz - 0.5) * Chunk;
            TownLayout.ItemsInRect(seed, minX, minZ, minX + Chunk, minZ + Chunk, items);
            return items;
        }

        private static void Chunk2(int seed, int cx, int cz, bool light, out ArtModel solids, out ArtModel flat, out TownArt.Stats stats)
        {
            List<TownItem> items = ChunkItems(seed, cx, cz);
            TownArt.BuildChunk(seed, items, cx * Chunk, cz * Chunk, Ground(cz * Chunk), light, out solids, out flat, out stats);
        }

        private static IEnumerable<(int Seed, int X, int Z)> Sweep()
        {
            foreach (int seed in Seeds)
            {
                for (int cz = 36; cz <= 39; cz++)
                {
                    for (int cx = -4; cx <= 4; cx++) yield return (seed, cx, cz);
                }
            }
        }

        [Test]
        public void Build_IsTheSameEveryTime()
        {
            foreach (bool light in new[] { false, true })
            {
                Chunk2(42, 0, 37, light, out ArtModel a, out ArtModel fa, out _);
                Chunk2(42, 0, 37, light, out ArtModel b, out ArtModel fb, out _);
                foreach (var (x, y) in new[] { (a, b), (fa, fb) })
                {
                    Assert.AreEqual(x.Parts.Count, y.Parts.Count);
                    for (int p = 0; p < x.Parts.Count; p++)
                    {
                        Assert.AreEqual(x.Parts[p].Name, y.Parts[p].Name);
                        CollectionAssert.AreEqual(x.Parts[p].Vertices.Select(v => v.X + v.Y * 3 + v.Z * 7), y.Parts[p].Vertices.Select(v => v.X + v.Y * 3 + v.Z * 7));
                    }
                }
                Assert.AreEqual(TownArt.SolidsName, a.Name);
                Assert.AreEqual(TownArt.FlatName, fa.Name);

                // Build gives each half alone, the same as the pair
                ArtModel only = TownArt.Build(42, ChunkItems(42, 0, 37), 0, 37 * Chunk, Ground(37 * Chunk), light, true, out _);
                Assert.AreEqual(a.TriangleCount, only.TriangleCount);
            }
        }

        [Test]
        public void EveryTriangle_FacesItsNormal_NoDegenerates()
        {
            Chunk2(2026, 1, 37, false, out ArtModel solids, out ArtModel flat, out _);
            foreach (ArtModel model in new[] { solids, flat, CarArt.Build(VehicleKind.Car, 0, 3), CarArt.Build(VehicleKind.Plow, 0, 0) })
            {
                Assert.Greater(model.TriangleCount, 0);
                foreach (ArtPart part in model.Parts)
                {
                    Assert.AreEqual(part.Vertices.Count, part.Normals.Count);
                    for (int i = 0; i < part.Vertices.Count; i += 3)
                    {
                        Vec3 a = part.Vertices[i], b = part.Vertices[i + 1], c = part.Vertices[i + 2];
                        Vec3 n = Vec3.Cross(b - a, c - a);
                        Assert.Greater(n.Length, 1e-9f, model.Name + "/" + part.Name + " degenerate");
                        Assert.Greater(Vec3.Dot(n.Normalized(), part.Normals[i]), 0.99f, model.Name + "/" + part.Name + " winding");
                        Assert.IsFalse(float.IsNaN(a.X + a.Y + a.Z));
                    }
                }
            }
        }

        [Test]
        public void Tier1_StopsAtTheBudget_AndTier0FitsIt()
        {
            int worst0 = 0, worstLight0 = 0, leftOut = 0;
            foreach (var (seed, x, z) in Sweep())
            {
                foreach (bool light in new[] { false, true })
                {
                    Chunk2(seed, x, z, light, out ArtModel solids, out ArtModel flat, out TownArt.Stats stats);
                    int budget = light ? TownArt.LightMaxTriangles : TownArt.MaxTriangles;
                    Assert.AreEqual(solids.TriangleCount + flat.TriangleCount, stats.Triangles);
                    if (stats.Tier0Triangles <= budget) Assert.LessOrEqual(stats.Triangles, budget, "tier 1 stops at the budget");
                    else Assert.AreEqual(stats.Tier0Triangles, stats.Triangles, "nothing past tier 0 when it is over");
                    if (light) worstLight0 = Math.Max(worstLight0, stats.Tier0Triangles);
                    else worst0 = Math.Max(worst0, stats.Tier0Triangles);
                    leftOut += stats.LeftOut;

                    // Each part stays inside 16-bit indices
                    foreach (ArtPart part in solids.Parts.Concat(flat.Parts)) Assert.Less(part.TriangleCount, 21845);
                }
            }
            Assert.LessOrEqual(worst0, (int)(1.1 * TownArt.MaxTriangles), "tier 0 fits the budget (Medium)");
            Assert.LessOrEqual(worstLight0, (int)(1.1 * TownArt.LightMaxTriangles), "tier 0 fits the budget (Light)");
        }

        [Test]
        public void Shops_WearAGarland_AlongTheirEaves()
        {
            // A shop on its own: its string-light pass hangs the bulbs from an evergreen garland, a
            // piece to every two bulbs, on the existing Evergreen part (no new material)
            TownItem shop = ChunkItems(42, 0, 37).First(i => i.Kind == TownItemKind.Shop);
            var items = new List<TownItem> { shop };
            foreach (bool light in new[] { false, true })
            {
                TownArt.BuildChunk(42, items, 0, 37 * Chunk, Ground(37 * Chunk), light, out ArtModel solids, out ArtModel flat, out _);
                List<ArtPart> parts = solids.Parts.Concat(flat.Parts).ToList();
                string look = light ? "Light" : "Medium";
                int bulbs = (int)(shop.Length / (light ? 1.4 : 0.8));
                Assert.AreEqual(3 * bulbs, parts.Where(p => p.Name.StartsWith("Bulb")).Sum(p => p.TriangleCount), look + ": the bulbs");
                int evergreen = parts.Where(p => p.Name == "Evergreen").Sum(p => p.TriangleCount);
                Assert.GreaterOrEqual(evergreen, 6 * (bulbs / 2), look + ": the garland they hang from");
            }
        }

        [Test]
        public void EveryTownChunk_HasRoomForItsStringLights()
        {
            // The lights come before every other extra, so a busy chunk drops tables, not the holiday
            foreach (var (seed, x, z) in Sweep())
            {
                List<TownItem> items = ChunkItems(seed, x, z);
                int shops = items.Count(i => i.Kind == TownItemKind.Shop);
                if (shops == 0) continue;
                foreach (bool light in new[] { false, true })
                {
                    Chunk2(seed, x, z, light, out ArtModel solids, out ArtModel flat, out _);
                    int triangles = solids.Parts.Concat(flat.Parts).Where(p => p.Name.StartsWith("Bulb")).Sum(p => p.TriangleCount);
                    int all = items.Where(i => i.Kind == TownItemKind.Shop).Sum(i => 3 * (int)((float)i.Length / (light ? 1.4f : 0.8f)));
                    Assert.GreaterOrEqual(triangles, all, $"seed {seed} chunk ({x}, {z}) light {light}: {shops} shops");
                }
            }
        }

        [Test]
        public void Parts_AreTheFixedSet()
        {
            int most = 0, mostLight = 0;
            foreach (var (seed, x, z) in Sweep().Take(33))
            {
                foreach (bool light in new[] { false, true })
                {
                    Chunk2(seed, x, z, light, out ArtModel solids, out ArtModel flat, out _);
                    foreach (ArtPart p in solids.Parts)
                    {
                        if (light) Assert.IsTrue(TownArt.SolidParts.Contains(p.Name) || TownArt.FlatParts.Contains(p.Name), p.Name);
                        else CollectionAssert.Contains(TownArt.SolidParts, p.Name);
                    }
                    foreach (ArtPart p in flat.Parts) CollectionAssert.Contains(TownArt.FlatParts, p.Name);
                    if (light) Assert.AreEqual(0, flat.TriangleCount, "the Light look draws everything in one model");
                    int draws = solids.Parts.Count(p => p.TriangleCount > 0) + flat.Parts.Count(p => p.TriangleCount > 0);
                    if (light) mostLight = Math.Max(mostLight, draws);
                    else most = Math.Max(most, draws);
                }
            }
            Assert.LessOrEqual(most, TownArt.SolidParts.Length + TownArt.FlatParts.Length);
            Assert.LessOrEqual(mostLight, 15, "the Light look folds its paints, glass, wood and bulbs, and draws the flat things with the solids");
            Assert.Greater(most, 15);
        }

        [Test]
        public void ShopFronts_AreTrimmed_InSixStyles_OverTheTerrace()
        {
            Func<double, double, float> level = (x, z) => 0f;
            foreach (bool light in new[] { false, true })
            {
                var looks = new HashSet<string>();
                foreach (float length in new[] { 12f, 15.5f, 20f })
                {
                    for (int variant = 0; variant < 36; variant++)
                    {
                        // No word over the door on these; the same shop without its trim is the rest of the tiers
                        var shop = new TownItem { Kind = TownItemKind.Shop, X = 24, Z = 0, Length = length, Width = 12, Side = 1, Variant = variant };
                        TownArt.ShopStyle style = TownArt.StyleOf(shop);
                        string what = style + " " + length + (light ? " (Light)" : "");
                        ArtModel trim = TownArt.TrimOnly(shop, light);
                        Assert.That(trim.TriangleCount, Is.InRange(8, light ? TownArt.LightTrimTriangles : TownArt.TrimTriangles), what);
                        looks.Add(style.ToString() + trim.TriangleCount);

                        TownArt.RoofShape roof = TownArt.ShopRoof(shop);
                        float front = (float)(shop.X - shop.Width * 0.5);
                        foreach (ArtPart part in trim.Parts)
                        {
                            CollectionAssert.Contains(TownArt.SolidParts, part.Name, what);
                            Assert.IsFalse(part.Name.StartsWith("Bulb"));
                            foreach (Vec3 v in part.Vertices)
                            {
                                float outward = front - v.X, along = Math.Abs(v.Z);
                                Assert.LessOrEqual(outward, TownArt.TrimReach, what);
                                Assert.GreaterOrEqual(v.Y, 0.29f, what);
                                if (outward > TownArt.TrimProud) Assert.Greater(v.Y, TownArt.TrimClear, what + ": over the heads on the terrace, " + part.Name);
                                Assert.LessOrEqual(along, roof.HalfAlong + 0.01f, what);

                                // Nothing up out of the slopes that are ridden, but the snow on the chimney
                                float slope = roof.Ridge - (roof.Ridge - roof.Eave) * along / roof.HalfAlong;
                                bool chimney = part.Name == GroundScatter.SnowPart && outward < -2f;
                                if (!chimney) Assert.LessOrEqual(v.Y, slope + 0.05f, what + ": " + part.Name);
                            }
                        }
                    }
                }
                Assert.GreaterOrEqual(looks.Count, light ? 6 : 8);
            }
        }

        [Test]
        public void MostShops_AreTrimmed_InTheFullestRowsToo()
        {
            foreach (bool light in new[] { false, true })
            {
                int shops = 0, last = 0, trimmed = 0, trimmedLast = 0;
                foreach (var (seed, x, z) in Sweep())
                {
                    List<TownItem> items = ChunkItems(seed, x, z).Where(i => i.Kind == TownItemKind.Shop).ToList();
                    TownArt.BuildChunk(seed, ChunkItems(seed, x, z), x * Chunk, z * Chunk, Ground(z * Chunk), light, out _, out _, out TownArt.Stats stats);
                    shops += items.Count;
                    trimmed += stats.Trimmed;
                    if (z != 39) continue;
                    last += items.Count;
                    trimmedLast += stats.Trimmed;
                }
                Console.WriteLine($"trim light {light}: {trimmed} of {shops}, last row {trimmedLast} of {last}");
                Assert.Greater(trimmed, 0.85 * shops);
                Assert.Greater(trimmedLast, 0.55 * last);
            }
        }

        [Test]
        public void Signals_StandAtTheCrossings_AsTheirLampsAreLit()
        {
            foreach (bool light in new[] { false, true })
            {
                for (int way = 0; way < StreetSignalHead.Count; way++)
                {
                    StreetSignalHead.Post(way, out int side, out _);
                    StreetSignalHead.Facing(way, out int faceX, out int faceZ);
                    var post = new TownItem { Kind = TownItemKind.Signal, X = 5, Z = -3, Side = side, Variant = way, Length = 0.3, Width = 0.3 };
                    TownArt.BuildChunk(42, new List<TownItem> { post }, 0, 0, (x, z) => 2f, light, out ArtModel solids, out ArtModel flat, out _);
                    Assert.AreEqual(0, light ? 0 : flat.TriangleCount);
                    Assert.LessOrEqual(solids.TriangleCount, light ? StreetSignalArt.LightTriangles : StreetSignalArt.Triangles);

                    // The housing is where the lamps are put, its dark face toward those it is for
                    StreetSignalHead.Arm(way, out int armX, out int armZ);
                    float headX = 5 + armX * StreetSignalHead.ArmReach, headZ = -3 + armZ * StreetSignalHead.ArmReach;
                    List<Vec3> pale = solids.Parts.Single(p => p.Name == "Trim").Vertices;
                    Assert.AreEqual(2f + StreetSignalHead.HeadHeight, (pale.Min(v => v.Y) + pale.Max(v => v.Y)) / 2, 0.01f);
                    float wideX = pale.Max(v => v.X) - pale.Min(v => v.X), wideZ = pale.Max(v => v.Z) - pale.Min(v => v.Z);
                    Assert.AreEqual(headX, (pale.Max(v => v.X) + pale.Min(v => v.X)) / 2, 0.21f);
                    Assert.AreEqual(headZ, (pale.Max(v => v.Z) + pale.Min(v => v.Z)) / 2, 0.21f);
                    Assert.AreEqual(StreetSignalHead.HeadWidth, faceX == 0 ? wideX : wideZ, 0.01f);
                    ArtPart metal = solids.Parts.Single(p => p.Name == "Metal");
                    float forward = metal.Vertices.Where(v => v.Y > 2f + 3f && v.Y < 2f + 7f).Max(v => (v.X - headX) * faceX + (v.Z - headZ) * faceZ);
                    Assert.AreEqual(StreetSignalHead.HeadDeep / 2, forward, 0.02f, "the front of the housing");
                    Assert.Less(StreetSignalGlow.Radius * StreetSignalGlow.FarTimes * 2, StreetSignalHead.HeadWidth - 0.2f, "a lamp stays on its housing, however far");
                    Assert.Less(StreetSignalGlow.Radius * StreetSignalGlow.FarTimes, StreetSignalHead.LampPitch / 2 + 0.01f, "and in its own third");
                    Assert.Less(metal.Vertices.Min(v => v.Y), 1.8f, "the post goes into the snow");
                }
            }
        }

        [Test]
        public void Crossings_ArePainted_WhereTheCarsWaitAndPeopleWalk()
        {
            // Nothing but the drape, on a chunk that holds crossing 1 of street 0
            double top = TownLayout.TownStart(0) + TownLayout.CrossingV(1), cx = TownLayout.StreetCentreX(42, 0, 0);
            double oz = top + 40;
            foreach (bool light in new[] { false, true })
            {
                TownArt.BuildChunk(42, new List<TownItem>(), cx, oz, (x, z) => 0f, light, out ArtModel solids, out ArtModel flat, out TownArt.Stats stats, 120);
                List<ArtPart> parts = solids.Parts.Concat(flat.Parts).ToList();
                double Down(Vec3 v) => v.Z + oz - top;
                List<Vec3> bars = parts.Single(p => p.Name == "Accent").Vertices, lines = parts.Single(p => p.Name == "Stripe").Vertices;
                Assert.AreEqual(TownLayout.CrosswalkFrom, bars.Min(Down), 0.01);
                Assert.AreEqual(TownLayout.CrosswalkTo, bars.Max(Down), 0.01);
                Assert.That(bars.Max(v => v.X), Is.InRange(5.5f, 6.95f), "from kerb to kerb");
                Assert.IsTrue(lines.All(v => Math.Abs(Down(v) - TownLayout.StopDown - 0.2) < 0.21 ? v.X > 0 : v.X < 0 && Math.Abs(Down(v) - TownLayout.StopUp + 0.2) < 0.21), "a line before each lane that waits");
                Assert.LessOrEqual((bars.Count + lines.Count) / 3, 60);

                // The ruts of the road across run the whole width, in its two lanes
                List<Vec3> across = parts.Single(p => p.Name == "Ruts").Vertices.Where(v => Math.Abs(v.X) > 10).ToList();
                Assert.AreEqual(-60, across.Min(v => v.X), 0.01);
                Assert.AreEqual(60, across.Max(v => v.X), 0.01);
                Assert.GreaterOrEqual(across.Min(Down), TownLayout.CrossRoadFrom);
                Assert.LessOrEqual(across.Max(Down), TownLayout.CrossRoadTo);
            }
        }

        [Test]
        public void Vehicles_AreOnePictureOfColours_ThatBrakeAndFlashByTheRow()
        {
            foreach (VehicleKind kind in new[] { VehicleKind.Car, VehicleKind.Van, VehicleKind.Plow })
            {
                for (int paint = 0; paint < CarArt.Paints; paint++)
                {
                    foreach (ArtPart part in CarArt.Build(kind, CarArt.ShapeOf(kind, paint), paint).Parts)
                    {
                        int column = CarPalette.ColumnOf(part.Name);
                        Assert.That(column, Is.InRange(0, CarPalette.Columns - 1), part.Name);
                        if (part.Name == CarArt.TailGlowPart || part.Name == CarArt.BeaconAPart || part.Name == CarArt.BeaconBPart) continue;
                        for (int row = 0; row < CarPalette.Rows; row++)
                        {
                            Assert.AreEqual(part.Color, CarPalette.Color(column, row), part.Name);
                            Assert.AreEqual(part.Emission, CarPalette.Emission(column, row), part.Name);
                        }
                    }
                }
            }
            Assert.LessOrEqual(CarPalette.Columns, CarPalette.Width);
            Assert.AreEqual(4, new[] { CarPalette.Row(false, false), CarPalette.Row(true, false), CarPalette.Row(false, true), CarPalette.Row(true, true) }.Distinct().Count());

            int tail = CarPalette.ColumnOf(CarArt.TailGlowPart), a = CarPalette.ColumnOf(CarArt.BeaconAPart), b = CarPalette.ColumnOf(CarArt.BeaconBPart);
            foreach (bool other in new[] { false, true })
            {
                Assert.Greater(CarPalette.Emission(tail, CarPalette.Row(true, other)).R, 2 * CarPalette.Emission(tail, CarPalette.Row(false, other)).R, "brake lights are far brighter than tail lights");
                Assert.AreEqual(other, CarPalette.Emission(a, CarPalette.Row(false, other)).IsBlack);
                Assert.AreEqual(!other, CarPalette.Emission(b, CarPalette.Row(false, other)).IsBlack);
            }
        }

        // A material's key as ArtMeshFactory makes it: colour, glow, finish
        private static string Key(ArtPart p)
        {
            return p.Color.R.ToString("F3") + "," + p.Color.G.ToString("F3") + "," + p.Color.B.ToString("F3") + "|" + p.Emission.R.ToString("F3") + ","
                + p.Emission.G.ToString("F3") + "," + p.Emission.B.ToString("F3") + "|" + p.Smoothness.ToString("F2") + "|" + p.Metallic.ToString("F2");
        }

        [Test]
        public void Colours_AreTheTownsOwn()
        {
            var town = new HashSet<string>();
            foreach (bool light in new[] { false, true })
            {
                Chunk2(42, 0, 37, light, out ArtModel solids, out ArtModel flat, out _);
                foreach (ArtPart p in solids.Parts.Concat(flat.Parts).Where(p => p.Name != GroundScatter.SnowPart)) town.Add(Key(p));
            }
            foreach (VehicleKind kind in new[] { VehicleKind.Car, VehicleKind.Van, VehicleKind.Plow })
            {
                for (int paint = 0; paint < CarArt.Paints; paint++)
                {
                    foreach (ArtPart p in CarArt.Build(kind, CarArt.ShapeOf(kind, paint), paint).Parts) town.Add(Key(p));
                }
            }

            // Every other model whose materials the glow could dim
            var others = new List<ArtModel>();
            for (int v = 0; v < CabinArt.Variants; v++) others.Add(CabinArt.Build(v));
            for (int v = 0; v < LodgeArt.Variants; v++) others.Add(LodgeArt.Build(v));
            others.Add(CabinArt.BuildPlinth());
            others.Add(LodgeArt.BuildPlinth());
            for (int look = 0; look < 4; look++) others.Add(PropArt.Snowman(look));
            others.Add(PropArt.ChristmasTree());
            others.Add(PropArt.WarningSign("GLACIER"));
            foreach (TreeLineRole role in Enum.GetValues(typeof(TreeLineRole)))
            {
                for (int v = 0; v < TreeLineArt.Variants; v++)
                {
                    others.Add(TreeLineArt.Model(role, v));
                    others.Add(TreeLineArt.Model(role, v, true));
                }
            }
            foreach (ArtKind kind in Enum.GetValues(typeof(ArtKind)))
            {
                for (int v = 0; v < ArtLibrary.VariantCount(kind); v++) others.Add(ArtLibrary.Build(kind, v));
            }

            foreach (ArtModel model in others)
            {
                foreach (ArtPart p in model.Parts)
                {
                    if (p.Name == GroundScatter.SnowPart) continue;
                    Assert.IsFalse(town.Contains(Key(p)), model.Name + "/" + p.Name + " shares a town colour " + Key(p));
                }
            }
        }

        [Test]
        public void ShopWords_CanBeWritten()
        {
            Assert.AreEqual(8, TownArt.ShopWords.Length);
            foreach (string word in TownArt.ShopWords) Assert.IsTrue(PropArt.CanWrite(word), word);
            Assert.IsTrue(PropArt.CanWrite(TownArt.ArchWord));
            Assert.IsTrue(PropArt.CanWrite(TownArt.WelcomeWords));
            Assert.AreEqual(CourseMap.TownName, TownArt.ArchWord);
            Assert.AreEqual(CourseMap.TownWelcome, TownArt.WelcomeWords);
        }

        [Test]
        public void Drape_StaysOnTheGround()
        {
            foreach (int seed in Seeds)
            {
                double ox = 0, oz = 37 * Chunk;
                Func<double, double, float> ground = Ground(oz);
                Chunk2(seed, 0, 37, false, out _, out ArtModel flat, out _);
                ArtPart ruts = flat.Parts.First(p => p.Name == "Ruts");
                Assert.Greater(ruts.TriangleCount, 100);
                foreach (Vec3 v in ruts.Vertices)
                {
                    float expected = ground(v.X + ox, v.Z + oz) + TownArt.DrapeLift;
                    Assert.AreEqual(expected, v.Y, 0.15f, "a rut vertex on the snow");
                    Assert.That(v.Z, Is.InRange(-Chunk * 0.5 - 1e-3, Chunk * 0.5 + 1e-3), "cut at the chunk's edge");
                }
            }
        }

        [Test]
        public void Drifts_RiseToTheRoof_WithTheBandBelowTheStripe()
        {
            List<TownItem> items = ChunkItems(42, 0, 37);
            Func<double, double, float> ground = Ground(37 * Chunk);
            var ramps = items.Where(i => i.Ramp).ToList();
            Assert.Greater(ramps.Count, 3);
            foreach (TownItem car in ramps)
            {
                TownArt.DriftShape s = TownArt.Drift(car, 0, 37 * Chunk, ground);
                float rear = ground(car.X, car.Z - car.Length * 0.5);
                Assert.AreEqual(CarArt.Roof[TownArt.ParkedShape(car)] + TownArt.DriftOverRoof, s.LipLeft.Y - rear, 1e-3);
                Assert.AreEqual(TownLayout.DriftLength, s.LipLeft.Z - s.EntryLeft.Z, 0.05);
                Assert.That(s.DeckAngle, Is.InRange(15f, 45f));
                Assert.AreEqual(TownLayout.DriftWidth, s.LipRight.X - s.LipLeft.X, 1e-3);
            }
            Assert.AreEqual(2.0f, TownArt.BandLength(2.9f), 1e-6f);
            Assert.AreEqual(3.5f, TownArt.BandLength(12f), 1e-6f);
        }

        [Test]
        public void GlowAt_RisesThroughDuskIntoNight()
        {
            Assert.AreEqual(0.25f, TownArt.GlowAt(4f), 1e-4f);
            Assert.GreaterOrEqual(TownArt.GlowAt(10.5f), 0.9f);
            float last = 0f;
            for (float km = 8f; km <= 10.5f; km += 0.05f)
            {
                float g = TownArt.GlowAt(km);
                Assert.That(g, Is.InRange(0.25f, 1f));
                Assert.GreaterOrEqual(g, last - 1e-5f, "never dims on the way into the night (km " + km + ")");
                last = g;
            }
        }

        private static int CarCount(int shape, bool light)
        {
            var b = new ModelBuilder("Car");
            CarArt.Add(b, shape, 1, light, true, false);
            return b.Build().TriangleCount;
        }

        [Test]
        public void ChunkBuild_InSteps_IsBuildChunk()
        {
            List<TownItem> items = ChunkItems(1, 0, 37);
            Func<double, double, float> ground = Ground(37 * Chunk);
            TownArt.BuildChunk(1, items, 0, 37 * Chunk, ground, false, out ArtModel solids, out _, out TownArt.Stats stats);
            var build = new TownArt.ChunkBuild(1, items, 0, 37 * Chunk, ground, false);
            int steps = 0;
            while (!build.Done)
            {
                Assert.IsNull(build.Solids);
                build.Step();
                steps++;
            }
            Assert.Greater(steps, (items.Count + TownArt.ItemsPerStep - 1) / TownArt.ItemsPerStep, "tier 0 in steps of ItemsPerStep, then tier 1");
            Assert.AreEqual(stats.Triangles, build.Stats.Triangles);
            Assert.AreEqual(solids.TriangleCount, build.Solids.TriangleCount);

            // The fullest chunks too: at 60 frames a second, a row of six on the way in takes under six seconds of idle frames
            int most = 0;
            foreach (var (seed, x, z) in Sweep().Where(c => c.Item3 == 39))
            {
                var full = new TownArt.ChunkBuild(seed, ChunkItems(seed, x, z), x * Chunk, z * Chunk, Ground(z * Chunk), false);
                int n = 0;
                for (; !full.Done; n++) full.Step();
                most = Math.Max(most, n);
            }
            Console.WriteLine("most steps " + most);
            Assert.LessOrEqual(most, 45);
        }

        [Test]
        public void CarArt_HasLightsAndBeacons()
        {
            for (int shape = 0; shape < CarArt.Shapes; shape++)
            {
                ArtModel car = CarArt.Build(shape == 2 ? VehicleKind.Van : VehicleKind.Car, shape, 2);
                Assert.IsTrue(car.Parts.Any(p => p.Name == CarArt.GlowPart && !p.Emission.IsBlack && p.TriangleCount > 0));
                Assert.IsTrue(car.Parts.Any(p => p.Name == CarArt.TailGlowPart && !p.Emission.IsBlack && p.TriangleCount > 0));
                Assert.LessOrEqual(car.TriangleCount, 170);
                Assert.Less(CarCount(shape, true), car.TriangleCount - 40, "the Light look is lighter");
                Assert.IsTrue(car.Bounds(out Vec3 min, out Vec3 max));
                Assert.AreEqual(CarArt.Roof[shape], max.Y, 0.12f, "the roof the hop must clear");
                Assert.AreEqual(CarArt.Length[shape], max.Z - min.Z, 0.2f);
                Assert.Greater(max.Z, 0f, "+Z is the way it drives");
            }

            ArtModel plow = CarArt.Build(VehicleKind.Plow, 0, 0);
            Assert.IsTrue(plow.Parts.Any(p => p.Name == CarArt.BeaconAPart && !p.Emission.IsBlack));
            Assert.IsTrue(plow.Parts.Any(p => p.Name == CarArt.BeaconBPart && !p.Emission.IsBlack));
            Assert.IsTrue(plow.Bounds(out Vec3 pmin, out Vec3 pmax));
            Assert.AreEqual(TrafficSim.PlowRoof + 0.24f, pmax.Y, 0.2f);
            Assert.AreEqual(3.5f, pmax.X - pmin.X, 0.6f, "the blade's width across");
            Assert.LessOrEqual(plow.TriangleCount, 200);

            // Glow at most 1 a channel
            foreach (ArtPart p in plow.Parts) Assert.LessOrEqual(Math.Max(p.Emission.R, Math.Max(p.Emission.G, p.Emission.B)), 1f);
        }
    }
}
