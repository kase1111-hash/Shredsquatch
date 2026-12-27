using System;
using System.Collections.Generic;
using NUnit.Framework;
using Shredsquatch.Art;
using Shredsquatch.Core;
using Shredsquatch.Player;
using Shredsquatch.Terrain;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>What the eight huge rocks, and the crags that are ridden, are drawn, ridden and hit as: under, through, over and past every one at any speed, and nobody held.</summary>
    [TestFixture]
    public class GreatRockArtTests
    {
        // So many of every kind
        private static List<(GreatRock Rock, CliffScene Scene)> Some(int each)
        {
            var some = new List<(GreatRock, CliffScene)>();
            var left = new int[GreatRock.Kinds];
            for (int k = 0; k < left.Length; k++) left[k] = each;
            for (int seed = 1; seed <= 12 && some.Count < each * left.Length; seed++)
            {
                var scene = new CliffScene(seed);
                var all = new List<GreatRock>();
                GreatRockLayout.InRect(seed, scene.Settings, -1024, 0, 1024, CourseMap.CycleStart(1), all);
                foreach (GreatRock r in all) if (left[(int)r.Kind]-- > 0) some.Add((r, scene));
            }
            Assert.That(some.Count, Is.EqualTo(GreatRock.Kinds * each));
            return some;
        }

        // The snow in a space that begins at the rock's point
        private static Func<double, double, double> Snow(in Crag c, CliffScene scene)
        {
            double lift = scene.Snow(c.X, c.Z);
            return (x, z) => scene.Snow(x, z) - lift;
        }

        private static RockFaceArt.Built Build(in GreatRock r, CliffScene scene, bool light = false) => GreatRockArt.Build("great", in r, r.Shape.X, r.Shape.Z, Snow(in r.Shape, scene), light);

        private static IEnumerable<List<Vec3>> Solids(RockFaceArt.Built built)
        {
            yield return built.Solid;
            foreach (List<Vec3> more in built.MoreSolids) yield return more;
        }

        [Test]
        public void ARock_StaysInsideItsBudget_AndIsTwoPartsOnAPhone()
        {
            var most = new int[GreatRock.Kinds];
            foreach (var (r, scene) in Some(4))
            {
                RockFaceArt.Built full = Build(in r, scene), light = Build(in r, scene, true);
                most[(int)r.Kind] = Math.Max(most[(int)r.Kind], full.Model.TriangleCount);
                Assert.That(full.Model.TriangleCount, Is.InRange(700, 3700), r.Kind.ToString());
                Assert.That(light.Model.TriangleCount, Is.LessThan(1500), r.Kind.ToString());
                Assert.That(light.Model.TriangleCount, Is.LessThan(0.65 * full.Model.TriangleCount), r.Kind.ToString());
                int parts = 0;
                foreach (ArtPart part in light.Model.Parts) if (part.Vertices.Count > 0) parts++;
                Assert.That(parts, Is.EqualTo(2), r.Kind.ToString());

                // The Narrows have the dark of their cuts and their moat besides
                Assert.That(full.Model.Parts.Count, Is.LessThanOrEqualTo(r.Kind == GreatRockKind.Narrows ? 5 : 4), r.Kind.ToString());
                Assert.That(full.Cap.Count > 0, Is.EqualTo(GreatRock.IsRidden(r.Kind)), r.Kind.ToString());
                int solid = 0;
                foreach (List<Vec3> body in Solids(full)) solid += body.Count / 3;
                Assert.That(solid, Is.InRange(100, 900), r.Kind.ToString());
            }
            TestContext.WriteLine("Most triangles, in the order of the kinds: " + string.Join(", ", most));
        }

        [Test]
        public void EveryKind_HasColoursOfItsOwn()
        {
            var seen = new HashSet<string>();
            foreach (var (r, scene) in Some(1))
            {
                foreach (ArtPart part in Build(in r, scene).Model.Parts)
                {
                    if (part.Name != GroundScatter.SnowPart) Assert.That(seen.Add(part.Name), Is.True, part.Name + " is on two kinds");
                }
            }
            Assert.That(seen.Count, Is.GreaterThanOrEqualTo(22));
        }

        [Test]
        public void EveryTriangle_FacesTheWayItsNormalsSay()
        {
            foreach (var (r, scene) in Some(3))
            {
                foreach (ArtPart part in Build(in r, scene).Model.Parts)
                {
                    Assert.That(part.Normals.Count, Is.EqualTo(part.Vertices.Count));
                    for (int i = 0; i + 2 < part.Vertices.Count; i += 3)
                    {
                        Vec3 cross = Vec3.Cross(part.Vertices[i + 1] - part.Vertices[i], part.Vertices[i + 2] - part.Vertices[i]);
                        Assert.That(float.IsNaN(cross.X + cross.Y + cross.Z), Is.False);
                        Assert.That(cross.Length, Is.GreaterThan(0f), r.Kind + " " + part.Name);
                        for (int k = 0; k < 3; k++) Assert.That(Vec3.Dot(cross.Normalized(), part.Normals[i + k]), Is.GreaterThan(0f), r.Kind + " " + part.Name);
                    }
                }
            }
        }

        [Test]
        public void AtARidersHeight_NothingDrawnStandsOutsideTheSolid()
        {
            foreach (var (r, scene) in Some(4))
            {
                Crag c = r.Shape;
                Func<double, double, double> snow = Snow(in c, scene);
                CragDeck deck = r.DeckOn(snow);
                foreach (ArtPart part in Build(in r, scene).Model.Parts)
                {
                    foreach (Vec3 v in part.Vertices)
                    {
                        // Over a deck a rider is that much higher
                        double floor = snow(c.X + v.X, c.Z + v.Z);
                        if (deck != null) floor = Math.Max(floor, deck.Ridden(v.X, v.Z));
                        if (v.Y - floor > 3.5) continue;
                        Assert.That(v.Z, Is.InRange(-0.01, c.Length + 0.01), r.Kind + " " + part.Name);
                        Assert.That(Math.Abs(Math.Abs(v.X) - c.LegOffset), Is.LessThanOrEqualTo(c.HalfWidthAt(Math.Max(0, Math.Min(c.Length, v.Z))) + 0.12), r.Kind + " " + part.Name + " " + v.Z + " m down it, " + (v.Y - floor) + " over the snow");
                    }
                }
            }
        }

        [Test]
        public void TheWayThrough_IsOpenFarOverhead()
        {
            foreach (GreatRockKind kind in new[] { GreatRockKind.Bridge, GreatRockKind.Narrows, GreatRockKind.Eye, GreatRockKind.Organ })
            {
                double lowest = double.MaxValue;
                foreach (var (r, scene) in Some(5))
                {
                    if (r.Kind != kind) continue;
                    Crag c = r.Shape;
                    Func<double, double, double> snow = Snow(in c, scene);
                    RockFaceArt.Built built = Build(in r, scene);
                    var bodies = new List<List<Vec3>>(Solids(built));
                    foreach (ArtPart part in built.Model.Parts) bodies.Add(part.Vertices);
                    foreach (List<Vec3> body in bodies)
                    {
                        for (int i = 0; i < body.Count; i += 3)
                        {
                            for (int k = 0; k <= 8; k++)
                            {
                                Vec3 v = Vec3.Lerp(body[i + k % 3], body[i + (k + 1) % 3], k / 9f);
                                if (Math.Abs(v.X) <= 0.6 * c.GapHalf) lowest = Math.Min(lowest, v.Y - snow(c.X + v.X, c.Z + v.Z));
                            }
                        }
                    }
                }
                TestContext.WriteLine("Lowest over the middle of a " + kind + ": " + lowest.ToString("F1") + " m");
                Assert.That(lowest, Is.GreaterThan(10), kind + ": a rider in the air has room");
            }
        }

        // How far from the middle of the canyon the wall on the right is met, at height y and u metres down, or NaN
        private static double Wall(RockFaceArt.Built built, double y, double u)
        {
            double nearest = double.NaN;
            foreach (ArtPart part in built.Model.Parts)
            {
                if (part.Name == GroundScatter.SnowPart) continue;
                List<Vec3> v = part.Vertices;
                for (int i = 0; i < v.Count; i += 3)
                {
                    Vec3 a = v[i], b = v[i + 1], c = v[i + 2];
                    if (Math.Max(a.X, Math.Max(b.X, c.X)) < 0) continue;
                    double area = (b.Z - a.Z) * (double)(c.Y - a.Y) - (c.Z - a.Z) * (double)(b.Y - a.Y);
                    if (Math.Abs(area) < 1e-9) continue;
                    double s = ((u - a.Z) * (c.Y - a.Y) - (c.Z - a.Z) * (y - a.Y)) / area, t = ((b.Z - a.Z) * (y - a.Y) - (u - a.Z) * (b.Y - a.Y)) / area;
                    if (s < 0 || t < 0 || s + t > 1) continue;

                    // Only what is seen from the canyon
                    if (Vec3.Cross(b - a, c - a).X >= 0) continue;
                    double x = a.X + s * (b.X - a.X) + t * (c.X - a.X);
                    if (x > 0 && !(x >= nearest)) nearest = x;
                }
            }
            return nearest;
        }

        [Test]
        public void TheNarrowsRightWall_HasItsChimney_ItsBook_ItsCrack_AndItsMoat()
        {
            int seen = 0;
            foreach (var (r, scene) in Some(4))
            {
                if (r.Kind != GreatRockKind.Narrows) continue;
                seen++;
                Crag c = r.Shape;
                Func<double, double, double> snow = Snow(in c, scene);
                foreach (bool light in new[] { false, true })
                {
                    RockFaceArt.Built built = Build(in r, scene, light);
                    foreach (GreatRockNarrowsArt.Cut cut in GreatRockNarrowsArt.Cuts)
                    {
                        double at = cut.At * c.Length;
                        foreach (double up in new[] { 2.0, 5.0, 11.0 })
                        {
                            string where = cut.Kind + " " + up + " m up" + (light ? ", light" : "");
                            double y = snow(c.X + c.LegOffset - c.HalfWidth, c.Z + at) + up;
                            double above = Wall(built, y, at - cut.Half - 0.05), below = Wall(built, y, at + cut.Half + 0.05), inside = Wall(built, y, at + 0.02);
                            if (up > 9)
                            {
                                // Where the walls lean the layers stand far in and out, and a ledge may end at the cut
                                Assert.That(inside - Math.Min(above, below), Is.GreaterThan(0.35 * cut.Deep), where + ": it goes on up there");
                                continue;
                            }
                            Assert.That(above, Is.EqualTo(below).Within(0.6), where + ": the same layers at both of its edges");
                            double deep = inside - 0.5 * (above + below);
                            Assert.That(deep, Is.InRange(cut.Deep - 0.95, cut.Deep + 0.65), where + ": how deep it is");
                            double wide = 0;
                            for (double u = at - cut.Half - 0.4; u < at + cut.Half + 0.4; u += 0.02) if (Wall(built, y, u) > 0.5 * (above + below) + 0.5 * deep) wide += 0.02;
                            Assert.That(wide, Is.EqualTo(cut.Kind == GreatRockNarrowsArt.CutKind.Book ? cut.Half : 2 * cut.Half).Within(cut.Kind == GreatRockNarrowsArt.CutKind.Book ? 0.9 : 0.12), where + ": how wide it is half way in");
                        }
                    }

                    // The moat: snow at its rim, a floor close over the ground behind that, and the rock hollowed out above it; the drift against the other wall runs on
                    double middle = 0.5 * (GreatRockNarrowsArt.MoatFrom + GreatRockNarrowsArt.MoatTo) * c.Length;
                    for (double u = middle - 4; u <= middle + 4; u += 2)
                    {
                        double edge = c.LegOffset - c.HalfWidthAt(u);
                        double Over(double x)
                        {
                            double top = double.NaN;
                            foreach (ArtPart part in built.Model.Parts)
                            {
                                if (part.Name.EndsWith("Crystal")) continue;
                                var low = new List<Vec3>();
                                for (int i = 0; i < part.Vertices.Count; i += 3)
                                {
                                    if (Math.Max(part.Vertices[i].Y, Math.Max(part.Vertices[i + 1].Y, part.Vertices[i + 2].Y)) < snow(c.X + x, c.Z + u) + 3) low.AddRange(part.Vertices.GetRange(i, 3));
                                }
                                double y = CliffScene.Top(low, x, u) - snow(c.X + x, c.Z + u);
                                if (!(y <= top)) top = double.IsNaN(y) ? top : y;
                            }
                            return top;
                        }
                        Assert.That(Over(edge + 0.42), Is.InRange(0.3, 0.7), "the rim");
                        Assert.That(Over(edge + 1.1), Is.InRange(0.03, 0.29), "the floor");
                        Assert.That(Wall(built, snow(c.X + edge, c.Z + u) + 1.6, u), Is.GreaterThan(edge + 1.7), "the rock stands back over it");
                    }
                }
            }
            Assert.That(seen, Is.GreaterThan(0));
        }

        [Test]
        public void NoCrystal_StandsInACut_OrInTheMoat()
        {
            foreach (var (r, scene) in Some(4))
            {
                if (r.Kind != GreatRockKind.Narrows) continue;
                double length = r.Shape.Length;
                foreach (ArtPart part in Build(in r, scene).Model.Parts)
                {
                    if (part.Name != "GreatCrystal") continue;
                    foreach (Vec3 v in part.Vertices)
                    {
                        if (v.X < 0) continue;
                        foreach (GreatRockNarrowsArt.Cut cut in GreatRockNarrowsArt.Cuts) Assert.That(Math.Abs(v.Z - cut.At * length), Is.GreaterThan(cut.Half + 1), cut.Kind.ToString());
                        Assert.That(v.Z, Is.Not.InRange(GreatRockNarrowsArt.MoatFrom * length, GreatRockNarrowsArt.MoatTo * length));
                    }
                }
            }
        }

        [Test]
        public void UnderTheBrim_ThereIsRoomToRide_AndNothingReachesOverIt()
        {
            foreach (var (r, scene) in Some(4))
            {
                if (r.Kind != GreatRockKind.Toadstool) continue;
                Crag c = r.Shape;
                Func<double, double, double> snow = Snow(in c, scene);
                RockFaceArt.Built built = Build(in r, scene);
                var bodies = new List<List<Vec3>>(Solids(built));
                foreach (ArtPart part in built.Model.Parts) bodies.Add(part.Vertices);
                double lowest = double.MaxValue, widest = 0;
                foreach (List<Vec3> body in bodies)
                {
                    foreach (Vec3 v in body)
                    {
                        widest = Math.Max(widest, Math.Abs(v.X) - c.HalfWidth);
                        if (Math.Abs(v.X) > c.HalfWidth + 0.5) lowest = Math.Min(lowest, v.Y - snow(c.X + v.X, c.Z + v.Z));
                    }
                }
                TestContext.WriteLine("The brim is " + lowest.ToString("F1") + " m up and " + widest.ToString("F1") + " m wide");
                Assert.That(lowest, Is.GreaterThan(9), "a rider in the air has room");
                Assert.That(widest, Is.InRange(0.8 * r.Brim, r.Brim + 0.3), "as wide as the ground it keeps clear");
            }
        }

        [Test]
        public void TheSpire_IsTheHighestThingThereIs_AndEachStandsAsHighAsItSays()
        {
            var highest = new double[GreatRock.Kinds];
            foreach (var (r, scene) in Some(3))
            {
                double top = double.MinValue;
                foreach (ArtPart part in Build(in r, scene).Model.Parts) foreach (Vec3 v in part.Vertices) top = Math.Max(top, v.Y);
                top -= scene.Snow(r.Shape.X, r.Shape.Z + 0.5 * r.Shape.Length) - scene.Snow(r.Shape.X, r.Shape.Z);
                highest[(int)r.Kind] = Math.Max(highest[(int)r.Kind], top);
                if (r.Kind != GreatRockKind.Table) Assert.That(top, Is.InRange(0.85 * r.Shape.Height, 1.35 * r.Shape.Height + 6), r.Kind.ToString());
            }
            TestContext.WriteLine("Highest over the snow at their middles: " + string.Join(", ", Array.ConvertAll(highest, h => h.ToString("F0"))));
            for (int k = 0; k < highest.Length; k++) if (k != (int)GreatRockKind.Spire) Assert.That(highest[(int)GreatRockKind.Spire], Is.GreaterThan(1.4 * highest[k]), ((GreatRockKind)k).ToString());
        }

        [Test]
        public void EverySolid_IsClosedAndFacesOut()
        {
            foreach (var (r, scene) in Some(3))
            {
                Func<double, double, double> snow = Snow(in r.Shape, scene);
                foreach (List<Vec3> solid in Solids(Build(in r, scene)))
                {
                    double volume = 0;
                    var edges = new Dictionary<(Vec3, Vec3), int>();
                    Vec3 Round(Vec3 v) => new Vec3((float)Math.Round(v.X, 2) + 0f, (float)Math.Round(v.Y, 2) + 0f, (float)Math.Round(v.Z, 2) + 0f);
                    for (int i = 0; i < solid.Count; i += 3)
                    {
                        volume += Vec3.Dot(solid[i], Vec3.Cross(solid[i + 1], solid[i + 2])) / 6;
                        for (int k = 0; k < 3; k++)
                        {
                            Vec3 a = Round(solid[i + k]), b = Round(solid[i + (k + 1) % 3]);
                            edges.TryGetValue((a, b), out int seen);
                            edges[(a, b)] = seen + 1;
                        }
                    }
                    foreach (var edge in edges)
                    {
                        edges.TryGetValue((edge.Key.Item2, edge.Key.Item1), out int back);
                        if (back == edge.Value) continue;
                        foreach (Vec3 end in new[] { edge.Key.Item1, edge.Key.Item2 })
                            Assert.That(end.Y, Is.LessThan(snow(r.Shape.X + end.X, r.Shape.Z + end.Z) - 1.4), r.Kind + ": a hole in the skin at " + end.X + ", " + end.Y + ", " + end.Z);
                    }
                    Assert.That(volume, Is.GreaterThan(0), r.Kind + " inside out");
                }
            }
        }

        [Test]
        public void StraightDownTheHill_NoneStopsARider()
        {
            double fastest = Constants.Speed.TuckMax * BoardSpeed.MaxScale, upright = 0;
            foreach (var (r, scene) in Some(4))
            {
                foreach (List<Vec3> solid in Solids(Build(in r, scene)))
                {
                    for (int i = 0; i < solid.Count; i += 3)
                    {
                        Vec3 n = Vec3.Cross(solid[i + 1] - solid[i], solid[i + 2] - solid[i]).Normalized();
                        if (n.Z >= 0 || Math.Abs(n.Y) > WallRules.FaceUp) continue;
                        double into = -n.Z / Math.Sqrt(n.X * n.X + n.Z * n.Z);
                        Assert.That(100 * into, Is.LessThan(WallRules.CrashKmh), r.Kind + " at " + solid[i].X + ", " + solid[i].Z);
                        if (Math.Abs(n.Y) < 0.05) upright = Math.Max(upright, into);
                    }
                }
            }
            TestContext.WriteLine("Into the walls at " + fastest.ToString("F0") + " km/h: " + (fastest * upright).ToString("F1"));
            Assert.That(fastest * upright, Is.LessThan(WallRules.CrashKmh));
        }

        // A rider on a rock: what there is to hit and to ride on, in a space that begins at its point
        private static CliffRider Rider(in Crag shape, CliffScene scene, RockFaceArt.Built built)
        {
            Crag c = shape;
            var solid = new List<Vec3>();
            foreach (List<Vec3> body in Solids(built)) solid.AddRange(body);
            Func<double, double, double> snow = Snow(in c, scene);
            return new CliffRider(solid, built.Cap, (x, z) => snow(c.X + x, c.Z + z));
        }

        [Test]
        public void ARiderWhoMeetsOne_ComesOutBelowIt()
        {
            var held = new List<string>();
            foreach (var (r, scene) in Some(2))
            {
                Crag c = r.Shape;
                CliffRider rider = Rider(in c, scene, Build(in r, scene));
                foreach (float kmh in new[] { 14f, 46f })
                {
                    foreach (float heading in new[] { 0f, 12f, -12f, 30f, -30f })
                    {
                        for (double from = -c.Reach; from <= c.Reach; from += c.HalfWidth * 0.4)
                        {
                            // From hop to hop: going over an edge is only the end of a stretch
                            double x = from - Math.Sin(heading * Math.PI / 180) * 25, z = -8;
                            float way = heading;
                            for (int part = 0; part < 5 && z < c.Length + 5; part++)
                            {
                                if (!rider.GoesOver(x, z, way, kmh, c.Length + 6, t => 0f, 60)) break;
                                x = rider.X;
                                z = rider.Z;
                                way = rider.Heading;
                            }
                            if (z < c.Length + 5) held.Add(r.Kind + " from " + from.ToString("F1") + " heading " + heading + " at " + kmh + ": held at " + rider.X.ToString("F1") + ", " + rider.Z.ToString("F1"));
                        }
                    }
                }
            }
            Assert.That(held, Is.Empty, string.Join("\n", held));
        }

        [Test]
        public void DownTheMiddle_ADeckIsRiddenToItsEnd_AndTheWayThroughTouchesNothing()
        {
            foreach (var (r, scene) in Some(4))
            {
                Crag c = r.Shape;
                RockFaceArt.Built built = Build(in r, scene);
                CliffRider rider = Rider(in c, scene, built);
                Func<double, double, double> snow = Snow(in c, scene);
                CragDeck deck = r.DeckOn(snow);
                if (deck == null)
                {
                    // One of a single body is ridden past, close by: under its brim, if it has one
                    double beside = c.HalfWidth + GreatRock.FlankCoins;
                    foreach (double from in c.Legs > 1 ? new[] { -0.5 * c.GapHalf, 0.0, 0.5 * c.GapHalf } : new[] { -beside, beside })
                    {
                        Assert.That(rider.GoesOver(from, 1, 0f, 40f, c.Length + 2, t => 0f, 60), Is.True, r.Kind.ToString());
                        Assert.That(rider.X, Is.EqualTo(from).Within(0.01), r.Kind + ": straight down touches nothing");
                    }
                    continue;
                }

                // The cap is the deck, all the way down; and the body under it is always below the board
                double Middle(double u) => r.Kind == GreatRockKind.Prow ? r.Side * (c.HalfWidthAt(u) - 0.5 * GreatRock.LedgeWide) : 0;
                for (double u = 1; u < deck.End - 0.5; u += 1.3)
                {
                    Assert.That(rider.Floor(Middle(u), u), Is.EqualTo(deck.Ridden(Middle(u), u)).Within(0.25), r.Kind + " " + u + " m down");
                }
                int hops = 0;
                double x = Middle(0), z = -4;
                while (z < deck.End + 1 && hops < 5)
                {
                    Assert.That(rider.GoesOver(x, z, 0f, 40f, deck.End + 1, t => 0f, 60), Is.True, r.Kind + ": held at " + rider.X + ", " + rider.Z);
                    x = rider.X;
                    z = rider.Z;
                    hops++;
                }
                if (r.Kind == GreatRockKind.Table) Assert.That(x, Is.EqualTo(0).Within(0.01), "straight down its middle nothing is touched");
            }
        }

        [Test]
        public void OffALedgeOrASlab_ARiderComesDownOnClearedSnow()
        {
            var some = new Dictionary<CragStyle, int>();
            double ledge = 0, slab = 0;
            for (int seed = 1; seed <= 5; seed++)
            {
                var scene = new CliffScene(seed);
                var all = new List<Crag>();
                CragLayout.InRect(seed, scene.Settings, -1024, 0, 1024, CourseMap.CycleStart(1), all);
                foreach (Crag crag in all)
                {
                    if (!CragMix.IsRidden(crag.Style)) continue;
                    Crag c = crag;
                    some.TryGetValue(c.Style, out int n);
                    some[c.Style] = n + 1;
                    CragDeck deck = CragDeck.For(in c, scene.Snow);
                    double end = deck.Ridden(0, deck.End), rise = deck.Flights[0].Slope(deck.End), last = deck.Ridden(0, 0);
                    if (c.Style == CragStyle.Slab) Assert.That(rise, Is.EqualTo(CragDeck.LipRise).Within(1e-6));
                    else
                    {
                        for (double u = 1; u <= deck.End; u++)
                        {
                            double y = deck.Ridden(0, u);
                            Assert.That(y, Is.LessThan(last + 0.25), "uphill on a ledge at " + u);
                            last = y;
                        }
                    }
                    double hop = end - scene.Snow(c.X, c.Z + deck.End);
                    Assert.That(hop, Is.InRange(1, 7.5), c.Style + " at " + c.X.ToString("F0") + ", " + c.Z.ToString("F0") + ", seed " + seed);

                    // A plain ride off at 120 km/h; off the slab with the pop its takeoff gives
                    double pop = Math.Sqrt(2 * 20 * (Constants.Jump.BaseHeight + 2));
                    double far = CragLandings.Fly((x, z) => scene.Snow(c.X + x, c.Z + z), 0, deck.End, end, c.Style == CragStyle.Slab ? 0 : rise, c.Style == CragStyle.Slab ? 100 : 120, c.Style == CragStyle.Slab ? pop : 0);
                    if (c.Style == CragStyle.Slab) slab = Math.Max(slab, far);
                    else ledge = Math.Max(ledge, far);
                }
            }
            TestContext.WriteLine(some[CragStyle.Ledge] + " ledges, at most " + ledge.ToString("F0") + " m of air; " + some[CragStyle.Slab] + " slabs, at most " + slab.ToString("F0"));
            Assert.That(some[CragStyle.Ledge], Is.GreaterThan(20));
            Assert.That(some[CragStyle.Slab], Is.GreaterThan(10));
            Assert.That(ledge, Is.LessThan(CragMix.LedgeLanding));
            Assert.That(slab, Is.LessThan(CragMix.SlabLanding));
        }

        [Test]
        public void TheTwoHalves_MakeTheWhole_WhereverTheSpaceBegins()
        {
            foreach (var (r, scene) in Some(1))
            {
                Crag c = r.Shape;
                Func<double, double, double> snow = Snow(in c, scene);
                RockFaceArt.Built whole = Build(in r, scene), body = GreatRockArt.Body("great", in r, c.X - 60, c.Z + 90, snow);
                Assert.That(body.Model.TriangleCount, Is.Zero, "what is ridden comes first");
                Assert.That(body.Solid.Count, Is.EqualTo(whole.Solid.Count));
                Assert.That(body.Cap.Count, Is.EqualTo(whole.Cap.Count));
                GreatRockArt.Look(body, in r, c.X - 60, c.Z + 90, snow, false);
                for (int p = 0; p < whole.Model.Parts.Count; p++)
                {
                    List<Vec3> here = whole.Model.Parts[p].Vertices, there = body.Model.Parts[p].Vertices;
                    Assert.That(there.Count, Is.EqualTo(here.Count));
                    for (int i = 0; i < here.Count; i++) Assert.That((there[i] - here[i] - new Vec3(60f, 0f, -90f)).Length, Is.LessThan(0.001f));
                }
            }
        }

        [Test]
        public void NoRock_IsNoModel()
        {
            var none = new GreatRock();
            RockFaceArt.Built built = GreatRockArt.Build("none", in none, 0, 0, (x, z) => 0, false);
            Assert.That(built.Model.TriangleCount, Is.Zero);
            Assert.That(built.Solid, Is.Empty);
            Assert.That(built.Cap, Is.Empty);
        }
    }
}
