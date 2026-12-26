using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Shredsquatch.Art;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// The sheet the painted boards wear: each colour's coat still reads as that colour, uneven, on a white board;
    /// paint runs on the upright faces and nowhere else; and the plain spots are exactly plain.
    /// </summary>
    [TestFixture]
    public class SprayBoardsTests
    {
        private static readonly byte[] Boxes = SprayBoards.Build(SprayBoards.BoxColours), Park = SprayBoards.Build(TrickParkArt.LineColours);

        private static ArtColor At(byte[] sheet, Vec2 uv)
        {
            float u = uv.X - MathF.Floor(uv.X);
            int x = Math.Min(SprayBoards.Size - 1, (int)(u * SprayBoards.Size)), y = Math.Min(SprayBoards.Size - 1, (int)(uv.Y * SprayBoards.Size));
            int i = 4 * (y * SprayBoards.Size + x);
            return new ArtColor(sheet[i] / 255f, sheet[i + 1] / 255f, sheet[i + 2] / 255f);
        }

        private static float Off(ArtColor a, ArtColor b) => Math.Max(Math.Abs(a.R - b.R), Math.Max(Math.Abs(a.G - b.G), Math.Abs(a.B - b.B)));

        // How much of the way from the bare board to the colour a place is painted
        private static float Painted(ArtColor at, ArtColor colour)
        {
            ArtColor board = SprayBoards.Board;
            float r = colour.R - board.R, g = colour.G - board.G, b = colour.B - board.B;
            return ((at.R - board.R) * r + (at.G - board.G) * g + (at.B - board.B) * b) / (r * r + g * g + b * b);
        }

        private static float Mean(byte[] sheet, ArtColor[] colours, SprayBoards.Strip strip, int colour, float from, float to)
        {
            var all = new List<float>();
            for (float share = from; share <= to; share += 0.04f)
            {
                for (int k = 0; k < 200; k++) all.Add(Painted(At(sheet, SprayBoards.At(strip, colour, SprayBoards.Metres * k / 200f, share)), colours[colour]));
            }
            return all.Average();
        }

        private static IEnumerable<(byte[] sheet, ArtColor[] colours)> Sheets()
        {
            yield return (Boxes, SprayBoards.BoxColours);
            yield return (Park, TrickParkArt.LineColours);
        }

        [Test]
        public void ASheet_IsSolid_AndTheSameEveryTime()
        {
            CollectionAssert.AreEqual(Boxes, SprayBoards.Build(SprayBoards.BoxColours));
            CollectionAssert.AreNotEqual(Boxes, Park);
            for (int i = 3; i < Boxes.Length; i += 4) Assert.AreEqual(255, Boxes[i]);
        }

        [Test]
        public void ThePlainSpots_AreTheColoursThemselves()
        {
            foreach ((byte[] sheet, ArtColor[] colours) in Sheets())
            {
                Assert.AreEqual(SprayBoards.Colours, colours.Length);
                for (int c = 0; c < colours.Length; c++) Assert.Less(Off(colours[c], At(sheet, SprayBoards.Plain(c))), 0.003f);
                Assert.Less(Off(SprayBoards.Board, At(sheet, SprayBoards.Plain(SprayBoards.White))), 0.003f);
            }
        }

        [Test]
        public void ACoat_ReadsAsItsColour_AndIsUneven()
        {
            foreach ((byte[] sheet, ArtColor[] colours) in Sheets())
            {
                for (int c = 0; c < colours.Length; c++)
                {
                    float mean = Mean(sheet, colours, SprayBoards.Strip.Coat, c, 0.06f, 0.94f);
                    Assert.That(mean, Is.InRange(0.72f, 0.98f), "colour " + c);
                    float least = 1f, most = 0f;
                    for (int k = 0; k < 200; k++)
                    {
                        float p = Painted(At(sheet, SprayBoards.At(SprayBoards.Strip.Coat, c, SprayBoards.Metres * k / 200f, 0.5f)), colours[c]);
                        least = Math.Min(least, p);
                        most = Math.Max(most, p);
                    }
                    Assert.Greater(most - least, 0.08f, "colour " + c + ": thinner here than there");
                }
            }
        }

        [Test]
        public void PaintRuns_OnUprightFacesOnly_AndStopsAboveTheSnow()
        {
            foreach ((byte[] sheet, ArtColor[] colours) in Sheets())
            {
                for (int c = 0; c < colours.Length; c++)
                {
                    Assert.Greater(Mean(sheet, colours, SprayBoards.Strip.Drip, c, 0.86f, 0.98f), 0.85f, "painted along the top");
                    Assert.Less(Mean(sheet, colours, SprayBoards.Strip.Drip, c, 0.02f, 0.16f), 0.08f, "bare board at the foot");

                    // Between them a few runs, thin and far apart
                    var runs = new List<bool>();
                    for (int k = 0; k < SprayBoards.Size; k++)
                    {
                        Vec2 at = SprayBoards.Drip(c, SprayBoards.Metres * (k + 0.5f) / SprayBoards.Size, 0.42f);
                        runs.Add(Painted(At(sheet, at), colours[c]) > 0.5f);
                    }
                    int starts = 0;
                    for (int k = 0; k < runs.Count; k++) if (runs[k] && !runs[(k + runs.Count - 1) % runs.Count]) starts++;
                    Assert.That(starts, Is.InRange(3, 16), "colour " + c);
                    Assert.Less(runs.Count(r => r), 0.35 * runs.Count);

                    Assert.Less(Mean(sheet, colours, SprayBoards.Strip.Dust, c, 0.02f, 0.4f), 0.06f, "a white deck stays white");
                }
            }
        }

        [Test]
        public void TheSheet_GoesRoundWithoutASeam()
        {
            // The step over the seam is no greater than the greatest steps beside it
            for (int y = 0; y < 240; y++)
            {
                float Step(int a, int b)
                {
                    int i = 4 * (y * SprayBoards.Size + a), j = 4 * (y * SprayBoards.Size + b);
                    return Math.Max(Math.Abs(Boxes[i] - Boxes[j]), Math.Max(Math.Abs(Boxes[i + 1] - Boxes[j + 1]), Math.Abs(Boxes[i + 2] - Boxes[j + 2])));
                }
                float most = 0f;
                for (int x = 0; x + 1 < SprayBoards.Size; x++) most = Math.Max(most, Step(x, x + 1));
                Assert.LessOrEqual(Step(SprayBoards.Size - 1, 0), most + 6f, "row " + y);
            }
        }

        [Test]
        public void AStripsPlaces_StayInItsStrip()
        {
            float before = 0f;
            for (int c = 0; c < SprayBoards.Colours; c++)
            {
                foreach (SprayBoards.Strip strip in new[] { SprayBoards.Strip.Dust, SprayBoards.Strip.Coat, SprayBoards.Strip.Drip })
                {
                    float low = SprayBoards.At(strip, c, 0f, -1f).Y, high = SprayBoards.At(strip, c, 0f, 2f).Y;
                    Assert.Greater(low, before + 0.9f / SprayBoards.Size, "a row between it and the last strip");
                    Assert.Greater(high, low);
                    before = high;
                }
            }
            Assert.Greater(SprayBoards.Plain(0).Y, before);
        }

        [Test]
        public void ABoxsSlab_FillsItsCube_FacesOut_AndKeepsItsCrispEdges()
        {
            for (int c = 0; c < SprayBoards.Colours; c++)
            {
                const float width = 1.4f, height = 1.3f, length = 12f;
                ArtPart part = SprayBoards.Slab(SprayBoards.Paint(new ModelBuilder("Slab"), "Slab", SprayKind.Boxes), c, width, height, length).Build().Parts.Single(p => p.TriangleCount > 0);
                Assert.AreEqual(SprayKind.Boxes, part.Spray);
                Assert.AreEqual(part.Vertices.Count, part.Uvs.Count);

                double top = 0, crisp = 0;
                for (int i = 0; i < part.Vertices.Count; i += 3)
                {
                    Vec3 a = part.Vertices[i], b = part.Vertices[i + 1], d = part.Vertices[i + 2], cross = Vec3.Cross(b - a, d - a);
                    Assert.Greater(Vec3.Dot(cross, a + b + d), 0f, "seen from outside");
                    foreach (Vec3 v in new[] { a, b, d })
                    {
                        Assert.LessOrEqual(Math.Max(Math.Abs(v.X), Math.Max(Math.Abs(v.Y), Math.Abs(v.Z))), 0.5f + 1e-5f);
                    }
                    if (part.Normals[i].Y < 0.9f) continue;
                    double area = 0.5 * Math.Abs(cross.Y);
                    top += area;
                    if (Enumerable.Range(i, 3).All(k => part.Uvs[k].Equals(SprayBoards.Plain(c)))) crisp += area;
                }
                Assert.AreEqual(1.0, top, 1e-4, "the whole deck");
                Assert.AreEqual(2.0 * SprayBoards.EdgeLine / width, crisp, 1e-4, "and a plain line down each side of it");
            }
        }
    }
}
