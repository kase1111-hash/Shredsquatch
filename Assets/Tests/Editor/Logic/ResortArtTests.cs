using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Shredsquatch.Art;
using Shredsquatch.Terrain;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// What the resort looks like: within its triangles in every chunk, all on the one picture, no two of its houses alike by look, words that
    /// can be written and fit their boards, a breezeway nothing hangs into, and boxes to run into where the walls are drawn.
    /// </summary>
    [TestFixture]
    public class ResortArtTests
    {
        private static readonly int[] Seeds = { 1, 42, 777, 12345, -9001 };
        private const double Chunk = 256;

        private static readonly Dictionary<ResortArt.Style, ArtModel> _blocks = new Dictionary<ResortArt.Style, ArtModel>();

        private static ArtModel Block(ResortArt.Style style)
        {
            if (!_blocks.TryGetValue(style, out ArtModel model)) _blocks[style] = model = ResortArt.BuildBlock(style);
            return model;
        }

        private static ResortArt.Style StyleOf(int seed, in ResortItem o, bool light) => new ResortArt.Style(
            ResortLayout.LookOf(seed, o.Cycle, o.Street, -1, o.Block), ResortLayout.ApartmentsFirst(seed, o.Cycle, o.Street, -1, o.Block),
            ResortLayout.LookOf(seed, o.Cycle, o.Street, 1, o.Block), ResortLayout.ApartmentsFirst(seed, o.Cycle, o.Street, 1, o.Block), light);

        private static float Snow(double x, double z) => -ResortArt.Slope * (float)(z - ResortLayout.Start(0));

        private static IEnumerable<(int seed, double x, double z, List<ResortItem> items)> Chunks()
        {
            double top = ResortLayout.Start(0), end = top + CourseMap.ResortLength;
            foreach (int seed in Seeds)
            {
                for (double z = Math.Floor(top / Chunk) * Chunk; z < end + Chunk; z += Chunk)
                {
                    for (int cx = -2; cx <= 2; cx++)
                    {
                        var items = new List<ResortItem>();
                        ResortLayout.ItemsInRect(seed, (cx - 0.5) * Chunk, z - Chunk * 0.5, (cx + 0.5) * Chunk, z + Chunk * 0.5, items);
                        if (items.Count > 0) yield return (seed, cx * Chunk, z, items);
                    }
                }
            }
        }

        [TestCase(false)]
        [TestCase(true)]
        public void AChunk_KeepsToItsTriangles_AndItsDraws(bool light)
        {
            int most = 0;
            foreach ((int seed, double x, double z, List<ResortItem> items) in Chunks())
            {
                ArtModel props = ResortArt.BuildProps(seed, items, x, z, Snow, light);
                int triangles = props.TriangleCount, draws = 1;
                foreach (ResortItem o in items.Where(i => i.Kind == ResortItemKind.Street))
                {
                    triangles += Block(StyleOf(seed, o, light)).TriangleCount;
                    draws++;
                }
                most = Math.Max(most, triangles);
                Assert.LessOrEqual(draws, 20, "draws");
                Assert.LessOrEqual(triangles, light ? ResortArt.LightChunkTriangles : ResortArt.ChunkTriangles, "seed " + seed + " at " + x + ", " + z);
            }
            Assert.Greater(most, 5000, "there is something to look at");
        }

        [Test]
        public void ItIsDrawnUpInSmallSteps()
        {
            var block = new ResortArt.BlockBuild(new ResortArt.Style(1, true, 2, false, false));
            for (int before = 0; !block.Done; before = block.Model.TriangleCount)
            {
                block.Step();
                Assert.That(block.Model.TriangleCount - before, Is.InRange(1, 2000), "a step of a block");
            }
            (int seed, double x, double z, List<ResortItem> items) = Chunks().First(c => c.items.Count(i => i.Kind == ResortItemKind.Pool) > 4);
            var props = new ResortArt.PropsBuild(seed, items, x, z, Snow, false);
            for (int before = 0; !props.Done; before = props.Model.TriangleCount)
            {
                props.Step();
                Assert.Less(props.Model.TriangleCount - before, 1700, "a step of the small things");
            }
            Assert.Greater(props.Model.TriangleCount, 2000);
        }

        [Test]
        public void EverythingIsOnTheOnePicture()
        {
            var models = new List<ArtModel> { ResortArt.BuildSign(0), ResortArt.BuildBlock(new ResortArt.Style(0, true, 1, false, false)), ResortArt.BuildBlock(new ResortArt.Style(2, false, 3, true, true)) };
            (int seed, double x, double z, List<ResortItem> items) = Chunks().First(c => c.items.Any(i => i.Kind == ResortItemKind.Pool));
            models.Add(ResortArt.BuildProps(seed, items, x, z, Snow, false));
            foreach (ArtModel model in models)
            {
                Assert.AreEqual(1, model.Parts.Count, model.Name + ": one part, one material, one draw");
                ArtPart part = model.Parts[0];
                Assert.AreEqual(ResortSheet.SheetPart, part.Name);
                Assert.AreEqual(part.Vertices.Count, part.Uvs.Count);
                Assert.That(part.Uvs.All(uv => uv.X >= 0f && uv.X <= 1f && uv.Y >= 0f && uv.Y <= 1f), model.Name + ": on the picture");
                Assert.That(part.Normals.All(n => Math.Abs(n.Length - 1f) < 0.01f), model.Name + ": normals");
            }
        }

        [Test]
        public void ThePicture_IsTheSameEveryTime_AndHasLightsInIt()
        {
            ResortSheet.Paint(out ArtColor[] colors, out ArtColor[] glow);
            ResortSheet.Paint(out ArtColor[] again, out _);
            Assert.AreEqual(ResortSheet.Width * ResortSheet.Height, colors.Length);
            Assert.That(colors.Zip(again, (a, b) => a.R == b.R && a.G == b.G && a.B == b.B).All(same => same));
            int lit = glow.Count(c => c.R + c.G + c.B > 0.3f);
            Assert.That(lit, Is.InRange(glow.Length / 100, glow.Length * 3 / 4), "windows, lamps and written boards, not the walls");
        }

        [Test]
        public void TheWords_CanBeWritten_Fit_AndAreAllDifferent()
        {
            foreach (string name in ResortWords.Shops.Concat(ResortWords.Houses).Concat(ResortWords.Gate))
            {
                Assert.IsTrue(PropArt.CanWrite(name), name);
                Assert.LessOrEqual(name.Length, ResortWords.NameLetters, name);
            }
            Assert.AreEqual(ResortWords.Shops.Length, ResortWords.Shops.Distinct().Count());
            Assert.AreEqual(ResortLayout.Looks, ResortWords.Houses.Length, "a name for every look");

            foreach (string[] sign in ResortWords.Signs)
            {
                Assert.AreEqual(ResortWords.SignLines, sign.Length);
                Assert.That(sign.Any(line => line.Length > 0));
                foreach (string line in sign)
                {
                    Assert.LessOrEqual(line.Length, ResortWords.SignLetters, line);
                    if (line.Length > 0) Assert.IsTrue(PropArt.CanWrite(line), line);
                }
            }
            Assert.AreEqual(ResortWords.Signs.Length, ResortWords.Signs.Select(s => string.Join("/", s)).Distinct().Count());
            Assert.AreEqual(ResortWords.Signs.Length - 1, ResortWords.SignOf(-1), "any number has a sign");
        }

        [Test]
        public void NothingHangsIntoABreezeway_AndTheHousesAreTall()
        {
            float pass = (float)ResortLayout.PassHalf;
            Assert.GreaterOrEqual(pass * 2f, 9f, "wide");
            for (int look = 0; look < ResortLayout.Looks; look++)
            {
                Assert.Greater(ResortArt.EavesOf(look), 14f, "a tall house");
                foreach (bool first in new[] { false, true })
                {
                    ArtModel block = Block(new ResortArt.Style(look, first, look, first, false));
                    ResortLayout.RowsOf(first, out double house, out _);
                    double middle = ResortLayout.CrossWidth + house + ResortLayout.HouseLength * 0.5;
                    foreach (Vec3 v in block.Parts[0].Vertices)
                    {
                        // Nine metres of the way through, all along the house
                        double d = Math.Abs(v.X) - ResortLayout.CourtD, along = v.Z - middle;
                        if (Math.Abs(d) > 4.49 || Math.Abs(along) > ResortLayout.HouseLength * 0.5) continue;
                        float over = v.Y + ResortArt.Slope * v.Z;
                        Assert.That(over < 0.3f || over > 6.9f, "look " + look + ": something " + over + " m up at " + d + ", " + along);
                    }
                }
            }
            Assert.GreaterOrEqual(ResortBoxes.Passage().Y1 - ResortArt.Slope * (float)ResortLayout.BarLength * 0.5f, 7f, "7 m high where the snow is highest");
        }

        [Test]
        public void TheBoxes_StandWhereThePlanSaysItIsSolid()
        {
            var boxes = new List<ResortBox>();
            foreach (int seed in Seeds)
            {
                double top = ResortLayout.Start(0);
                var items = new List<ResortItem>();
                ResortLayout.ItemsInRect(seed, -200, top, 200, top + CourseMap.ResortLength, items);
                var solids = new List<ResortSolid>();
                ResortLayout.SolidsInRect(seed, -240, top, 240, top + CourseMap.ResortLength, solids);
                foreach (ResortItem o in items)
                {
                    boxes.Clear();
                    ResortBoxes.Of(o, boxes);
                    foreach (ResortBox b in boxes)
                    {
                        Assert.That(b.X1 > b.X0 && b.Y1 > b.Y0 && b.Z1 > b.Z0, o.Kind + ": a box");
                        if (b.Y0 > 3f) continue;        // the bar over the way through
                        double x = o.X + (b.X0 + b.X1) * 0.5, z = o.Z + (b.Z0 + b.Z1) * 0.5;
                        Assert.That(solids.Any(s => s.Kind == o.Kind && s.Contains(x, z, 0.01)
                            && o.X + b.X0 > s.X0 - 0.05 && o.X + b.X1 < s.X1 + 0.05 && o.Z + b.Z0 > s.Z0 - 0.05 && o.Z + b.Z1 < s.Z1 + 0.05), o.Kind + " sticks out of its plan");
                    }
                }
                foreach (ResortItemKind kind in solids.Select(s => s.Kind).Distinct())
                {
                    boxes.Clear();
                    ResortBoxes.Of(items.First(i => i.Kind == kind), boxes);
                    Assert.Greater(boxes.Count, 0, kind + " is solid in the plan");
                }
            }
        }

        [Test]
        public void TheWindows_AreLitWhenARiderComesThrough_AndLowByDay()
        {
            float km = (float)(ResortLayout.Start(0) / 1000.0);
            Assert.Greater(ResortArt.GlowAt(km), 0.7f, "at dusk in the first cycle");
            Assert.Less(ResortArt.GlowAt(1f), 0.35f, "by day");
            for (float at = 0f; at < 60f; at += 0.5f) Assert.That(ResortArt.GlowAt(at), Is.InRange(0.2f, 1f));
        }
    }
}
