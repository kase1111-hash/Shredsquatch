using System;
using System.Collections.Generic;
using NUnit.Framework;
using Shredsquatch.Art;
using Shredsquatch.Terrain;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>What a crag of any style is drawn and hit as: broken rock inside a smooth closed skin.</summary>
    [TestFixture]
    public class CragArtTests
    {
        // Some crags of every place and some of every style, each built at a point of the course near it so that its floats stay small
        private static IEnumerable<(Crag Crag, CliffScene Scene)> Some(int each = 4)
        {
            for (int seed = 1; seed <= 3; seed++)
            {
                var scene = new CliffScene(seed);
                var all = new List<Crag>();
                CragLayout.InRect(seed, scene.Settings, -700, 0, 700, CourseMap.CycleStart(1), all);
                var left = new[] { 2 * each, each, each, each, each, each, each, each };
                var styles = new int[Enum.GetValues(typeof(CragStyle)).Length];
                for (int k = 0; k < styles.Length; k++) styles[k] = k == (int)CragStyle.Hoodoos ? 2 * each : each;
                for (int k = 0; k < all.Count; k += 3)
                {
                    bool place = left[(int)all[k].Place]-- > 0, style = styles[(int)all[k].Style]-- > 0;
                    if (place || style) yield return (all[k], scene);
                }
            }
        }

        private static RockFaceArt.Built Build(in Crag c, CliffScene scene, bool light = false)
        {
            double lift = scene.Snow(c.X, c.Z);
            return CragArt.Build("crag", in c, c.X, c.Z, (x, z) => scene.Snow(x, z) - lift, light);
        }

        private static IEnumerable<List<Vec3>> Solids(RockFaceArt.Built built)
        {
            yield return built.Solid;
            foreach (List<Vec3> more in built.MoreSolids) yield return more;
        }

        [Test]
        public void EveryStyle_IsLookedAt()
        {
            var seen = new HashSet<CragStyle>();
            foreach (var (c, _) in Some()) seen.Add(c.Style);
            Assert.That(seen.Count, Is.EqualTo(Enum.GetValues(typeof(CragStyle)).Length));
        }

        [Test]
        public void ACrag_StaysInsideItsBudget()
        {
            int most = 0, mostLight = 0;
            foreach (var (c, scene) in Some())
            {
                RockFaceArt.Built full = Build(in c, scene), light = Build(in c, scene, true);
                most = Math.Max(most, full.Model.TriangleCount);
                mostLight = Math.Max(mostLight, light.Model.TriangleCount);
                Assert.That(full.Model.TriangleCount, Is.InRange(250, 1300), c.Style + " of length " + c.Length);
                Assert.That(light.Model.TriangleCount, Is.LessThan(full.Model.TriangleCount * 0.7));
                Assert.That(light.Model.TriangleCount, Is.LessThan(c.Legs > 1 ? 600 : 470), c.Style.ToString());
                Assert.That(full.Ice.Count > 0, Is.EqualTo(c.Style == CragStyle.Slab), "only a slab has ice on it");
                foreach (List<Vec3> solid in Solids(full)) Assert.That(solid.Count / 3, Is.InRange(40, 259));
                Assert.That(full.MoreSolids.Count, Is.EqualTo(c.Style == CragStyle.Arch || c.Style == CragStyle.Tunnel ? 2 : c.Style == CragStyle.Split ? 1 : 0), "a solid to each leg and the bow");
                if (!CragMix.IsRidden(c.Style)) Assert.That(full.Cap, Is.Empty, "nobody rides on a crag");
                else Assert.That(full.Cap.Count / 3, Is.InRange(60, 260), "but on a ledge and on a slab");
            }
            TestContext.WriteLine("Most triangles: " + most + ", light " + mostLight);
        }

        [Test]
        public void Light_IsDrawnInTwoParts()
        {
            foreach (var (c, scene) in Some(1))
            {
                int parts = 0;
                foreach (ArtPart part in Build(in c, scene, true).Model.Parts) if (part.Vertices.Count > 0) parts++;

                // A slab's wet, icy stone is told from the dry stone round it on light settings too
                Assert.That(parts, Is.EqualTo(c.Style == CragStyle.Slab ? 3 : 2), c.Style.ToString());
            }
        }

        [Test]
        public void TheParts_AreTheCliffsRockAndTheTerrainsSnow()
        {
            foreach (var (c, scene) in Some(1))
            {
                // The older styles are of the cliffs' rock; every newer one brings a mix of its own. Ice has no grain
                ArtModel model = Build(in c, scene).Model;
                string rock = RockFaceArt.RockPart, other = RockFaceArt.DarkPart;
                switch (c.Style)
                {
                    case CragStyle.Hoodoos: other = "CragWarm"; break;
                    case CragStyle.Ledge: other = "CragLichen"; break;
                    case CragStyle.Slab: rock = "CragPink"; other = "CragSand"; break;
                    case CragStyle.Tunnel: rock = "CragBlue"; other = "CragEmber"; break;
                    case CragStyle.Pipes: rock = "CragBasalt"; other = "CragBasaltPale"; break;
                    case CragStyle.Tors: rock = "CragTan"; other = "CragRose"; break;
                    case CragStyle.Serac: rock = "CragIce"; other = "CragIceDeep"; break;
                }
                Assert.That(model.Parts.ConvertAll(p => p.Name), Is.EqualTo(c.Style == CragStyle.Slab ? new[] { rock, other, GroundScatter.SnowPart, CragSlabArt.IcePart } : new[] { rock, other, GroundScatter.SnowPart }));
                ArtTexture grain = c.Style == CragStyle.Serac ? ArtTexture.None : ArtTexture.Rock;
                Assert.That(model.Parts[0].Texture, Is.EqualTo(grain));
                Assert.That(model.Parts[1].Texture, Is.EqualTo(grain));
                Assert.That(model.Parts[2].Texture, Is.EqualTo(ArtTexture.None));
            }
        }

        [Test]
        public void EveryTriangle_FacesTheWayItsNormalsSay()
        {
            foreach (var (c, scene) in Some())
            {
                foreach (ArtPart part in Build(in c, scene).Model.Parts)
                {
                    Assert.That(part.Normals.Count, Is.EqualTo(part.Vertices.Count));
                    for (int i = 0; i + 2 < part.Vertices.Count; i += 3)
                    {
                        Vec3 cross = Vec3.Cross(part.Vertices[i + 1] - part.Vertices[i], part.Vertices[i + 2] - part.Vertices[i]);
                        Assert.That(cross.Length, Is.GreaterThan(0f));
                        Assert.That(float.IsNaN(cross.X + cross.Y + cross.Z), Is.False);
                        for (int k = 0; k < 3; k++)
                        {
                            Assert.That(part.Normals[i + k].Length, Is.EqualTo(1f).Within(0.01f));
                            Assert.That(Vec3.Dot(cross.Normalized(), part.Normals[i + k]), Is.GreaterThan(0f), part.Name);
                        }
                    }
                }
            }
        }

        [Test]
        public void NothingDrawn_StandsOutsideTheSolid()
        {
            foreach (var (c, scene) in Some())
            {
                foreach (ArtPart part in Build(in c, scene).Model.Parts)
                {
                    foreach (Vec3 v in part.Vertices)
                    {
                        Assert.That(v.Z, Is.InRange(-0.01, c.Length + 0.01));
                        if ((c.Style == CragStyle.Arch || c.Style == CragStyle.Tunnel) && v.Y - (scene.Snow(c.X + v.X, c.Z + v.Z) - scene.Snow(c.X, c.Z)) > 5)
                        {
                            Assert.That(Math.Abs(v.X), Is.LessThanOrEqualTo(c.Reach + 0.12), "the bow");
                            continue;
                        }
                        Assert.That(Math.Abs(Math.Abs(v.X) - c.LegOffset), Is.LessThanOrEqualTo(c.HalfWidthAt(Math.Max(0, Math.Min(c.Length, v.Z))) + 0.12), c.Style + " " + part.Name + " " + v.Z + " m down a crag of " + c.Length);
                    }
                }
            }
        }

        [Test]
        public void ARidgesCrest_IsJaggedAndReachesItsHeight()
        {
            foreach (var (c, scene) in Some())
            {
                if (c.Style != CragStyle.Ridge) continue;
                // The skyline a rider beside it sees, metre by metre
                double lift = scene.Snow(c.X, c.Z);
                List<Vec3> rock = Build(in c, scene).Model.Parts[0].Vertices;
                var top = new double[(int)c.Length + 1];
                for (int at = 0; at < top.Length; at++)
                {
                    for (int i = 0; i < rock.Count; i++)
                    {
                        Vec3 a = rock[i], b = rock[i % 3 == 2 ? i - 2 : i + 1];
                        if (a.Z > at == b.Z > at) continue;
                        double y = a.Y + (b.Y - a.Y) * (at - a.Z) / (b.Z - a.Z);
                        top[at] = Math.Max(top[at], y - (scene.Snow(c.X, c.Z + at) - lift));
                    }
                }

                double highest = 0;
                int turns = 0;
                for (int i = 0; i < top.Length; i++) highest = Math.Max(highest, top[i]);
                for (int i = 1; i + 1 < top.Length; i++) if ((top[i] - top[i - 1]) * (top[i + 1] - top[i]) < 0) turns++;
                Assert.That(highest, Is.InRange(0.55 * c.Height, 1.45 * c.Height), "height " + c.Height);
                Assert.That(turns, Is.GreaterThanOrEqualTo(3), "a crest of teeth, not a hump: " + string.Join(" ", Array.ConvertAll(top, t => t.ToString("F1"))));
            }
        }

        [Test]
        public void EveryOtherStyle_ReachesItsHeight()
        {
            foreach (var (c, scene) in Some())
            {
                if (c.Style == CragStyle.Ridge) continue;
                double lift = scene.Snow(c.X, c.Z), highest = 0;
                foreach (ArtPart part in Build(in c, scene).Model.Parts)
                {
                    foreach (Vec3 v in part.Vertices) highest = Math.Max(highest, v.Y - (scene.Snow(c.X + v.X, c.Z + v.Z) - lift));
                }

                // How high a deck ends follows from the fall of the snow it is given (CragDeck), which the layout only knows nearly
                if (CragMix.IsRidden(c.Style)) Assert.That(highest, Is.InRange(2, 10), c.Style + " of " + c.Height);
                else Assert.That(highest, Is.InRange(0.85 * c.Height, 1.25 * c.Height), c.Style + " of " + c.Height);
            }
        }

        [Test]
        public void TheWayThrough_IsOpenOverhead()
        {
            // A tunnel is a little lower than an arch, and still three riders high
            double[] lowest = { double.MaxValue, double.MaxValue }, middle = { double.MaxValue, double.MaxValue };
            int arches = 0, tunnels = 0;
            foreach (var (c, scene) in Some())
            {
                if (c.Legs < 2) continue;
                if (c.Style == CragStyle.Arch) arches++;
                if (c.Style == CragStyle.Tunnel) tunnels++;
                int t = c.Style == CragStyle.Tunnel ? 1 : 0;
                double lift = scene.Snow(c.X, c.Z);
                RockFaceArt.Built built = Build(in c, scene);
                var bodies = new List<List<Vec3>>(Solids(built));
                foreach (ArtPart part in built.Model.Parts) bodies.Add(part.Vertices);
                foreach (List<Vec3> body in bodies)
                {
                    for (int i = 0; i < body.Count; i += 3)
                    {
                        for (int k = 0; k <= 8; k++)
                        {
                            // Along the triangle's sides
                            Vec3 a = body[i + k % 3], b = body[i + (k + 1) % 3], v = Vec3.Lerp(a, b, k / 9f);
                            double over = v.Y - (scene.Snow(c.X + v.X, c.Z + v.Z) - lift);
                            if (Math.Abs(v.X) <= 4) lowest[t] = Math.Min(lowest[t], over);
                            if (Math.Abs(v.X) <= 1) middle[t] = Math.Min(middle[t], over);
                        }
                    }
                }
            }
            TestContext.WriteLine("Lowest over the middle 8 m: " + lowest[0].ToString("F1") + ", over the middle 2 m: " + middle[0].ToString("F1") + "; in a tunnel " + lowest[1].ToString("F1") + " and " + middle[1].ToString("F1"));
            Assert.That(arches, Is.GreaterThan(5));
            Assert.That(lowest[0], Is.GreaterThan(7.5));
            Assert.That(middle[0], Is.GreaterThan(10.5));
            Assert.That(tunnels, Is.GreaterThan(5));
            Assert.That(lowest[1], Is.GreaterThan(7));
            Assert.That(middle[1], Is.GreaterThan(8.5));
        }

        [Test]
        public void AFlyingRider_GoesOverOrUnderTheBow()
        {
            foreach (var (c, scene) in Some())
            {
                if (c.Style != CragStyle.Arch && c.Style != CragStyle.Tunnel) continue;
                List<Vec3> bow = Build(in c, scene).MoreSolids[1];
                for (int i = 0; i < bow.Count; i += 3)
                {
                    // What looks up or down the hill is a floor or a ceiling to WallRules, whatever the speed; only its two ends inside the legs are upright
                    Vec3 n = Vec3.Cross(bow[i + 1] - bow[i], bow[i + 2] - bow[i]).Normalized();
                    if (Math.Abs(n.Z) > 0.05) Assert.That(Math.Abs(n.Y), Is.GreaterThan(Shredsquatch.Player.WallRules.FaceUp), n.X + ", " + n.Y + ", " + n.Z);
                }
            }
        }

        [Test]
        public void TheSolid_IsClosedAndFacesOut()
        {
            foreach (var (c, scene) in Some())
            foreach (List<Vec3> solid in Solids(Build(in c, scene)))
            {
                double volume = 0;
                var edges = new Dictionary<string, int>();
                string Name(Vec3 v) => Math.Round(v.X, 3) + 0.0 + "," + (Math.Round(v.Y, 3) + 0.0) + "," + (Math.Round(v.Z, 3) + 0.0);
                for (int i = 0; i < solid.Count; i += 3)
                {
                    volume += Vec3.Dot(solid[i], Vec3.Cross(solid[i + 1], solid[i + 2])) / 6;
                    for (int k = 0; k < 3; k++)
                    {
                        string a = Name(solid[i + k]), b = Name(solid[i + (k + 1) % 3]);
                        string key = string.CompareOrdinal(a, b) < 0 ? a + "|" + b : b + "|" + a;
                        edges.TryGetValue(key, out int seen);
                        edges[key] = seen + (string.CompareOrdinal(a, b) < 0 ? 1 : -1);
                    }
                }

                // Open only underneath, 2 m down in the snow
                foreach (KeyValuePair<string, int> edge in edges)
                {
                    if (edge.Value == 0) continue;
                    foreach (string end in edge.Key.Split('|'))
                    {
                        string[] at = end.Split(',');
                        double x = double.Parse(at[0]), y = double.Parse(at[1]), z = double.Parse(at[2]);
                        Assert.That(y, Is.LessThan(scene.Snow(c.X + x, c.Z + z) - scene.Snow(c.X, c.Z) - 1.5), "a hole in the skin at " + end);
                    }
                }
                Assert.That(volume, Is.GreaterThan(0), "inside out");
            }
        }

        [Test]
        public void TheSnowBlownAgainstIt_IsLow()
        {
            foreach (var (c, scene) in Some())
            {
                double lift = scene.Snow(c.X, c.Z);
                foreach (Vec3 v in Build(in c, scene).Model.Parts[2].Vertices)
                {
                    // Only the drift reaches up above the first rock
                    if (v.Z > 3) continue;
                    if (CragMix.IsRidden(c.Style) && v.Z < 0.01) Assert.That(v.Y - (scene.Snow(c.X + v.X, c.Z + v.Z) - lift), Is.LessThan(0.01), "a deck begins in the snow");
                    Assert.That(v.Y - (scene.Snow(c.X + v.X, c.Z + v.Z) - lift), Is.LessThan(1.7));
                }
            }
        }

        [Test]
        public void TheSameCrag_IsBuiltTheSameWhereverItsSpaceBegins()
        {
            foreach (var (c, scene) in Some(1))
            {
                double lift = scene.Snow(c.X, c.Z);
                double Snow(double x, double z) => scene.Snow(x, z) - lift;
                ArtModel here = CragArt.Build("a", in c, c.X, c.Z, Snow, false).Model, there = CragArt.Build("b", in c, c.X - 60, c.Z + 90, Snow, false).Model;
                for (int p = 0; p < here.Parts.Count; p++)
                {
                    Assert.That(there.Parts[p].Vertices.Count, Is.EqualTo(here.Parts[p].Vertices.Count));
                    for (int i = 0; i < here.Parts[p].Vertices.Count; i++)
                    {
                        Vec3 gap = there.Parts[p].Vertices[i] - here.Parts[p].Vertices[i] - new Vec3(60f, 0f, -90f);
                        Assert.That(gap.Length, Is.LessThan(0.001f));
                    }
                }
            }
        }

        [Test]
        public void NoCrag_IsNoModel()
        {
            var none = new Crag();
            RockFaceArt.Built built = CragArt.Build("none", in none, 0, 0, (x, z) => 0, false);
            Assert.That(built.Model.TriangleCount, Is.Zero);
            Assert.That(built.Solid, Is.Empty);
        }
    }
}
