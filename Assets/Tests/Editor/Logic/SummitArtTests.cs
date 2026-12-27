using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Shredsquatch.Art;
using Shredsquatch.Lifts;
using Shredsquatch.Terrain;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>The huts at the start as they are built: on the snow whatever it does, in the layout's places, with words that lie clear of their boards, and little to draw.</summary>
    [TestFixture]
    public class SummitArtTests
    {
        // Snow as a chunk draws it: flat between points 4 m apart
        private static Func<double, double, double> Snow(double down, double cross, double swell)
        {
            var snow = new DrawnSnow(0, 0, 4, 0, (x, z) => -down * z + cross * x + swell * Math.Sin(z / 14) * Math.Cos(x / 11));
            return snow.At;
        }

        private static readonly (double Down, double Cross, double Swell)[] Slopes = { (0, 0, 0), (0.19, 0.03, 0.5), (0.5, -0.1, 1.2), (3, 1, 6) };

        private static SummitArt.Built Build(double down, double cross, double swell, bool light) => SummitArt.Build(0, 0, Snow(down, cross, swell), light);

        [Test]
        public void ItIsLittleToDraw_AndLessOnAPhone()
        {
            ArtModel full = Build(0.19, 0, 0, false).Model, light = Build(0.19, 0, 0, true).Model;
            TestContext.WriteLine($"{full.TriangleCount} triangles in {full.Parts.Count} parts, light {light.TriangleCount} in {light.Parts.Count}");
            Assert.LessOrEqual(full.TriangleCount, SummitArt.MostTriangles);
            Assert.LessOrEqual(light.TriangleCount, SummitArt.MostTrianglesLight);
            Assert.Less(light.TriangleCount, full.TriangleCount);
            Assert.LessOrEqual(full.Parts.Count, SummitArt.MostParts);
            Assert.LessOrEqual(light.Parts.Count, SummitArt.MostParts);
            full.Release();
            Assert.AreEqual(0, full.TriangleCount, "its lists are borrowed");
            light.Release();

            ArtModel pair = SummitArt.Pair(false), few = SummitArt.Pair(true), board = SummitArt.LiftBoard();
            TestContext.WriteLine($"a pair on a chair {pair.TriangleCount} in {pair.Parts.Count}, light {few.TriangleCount} in {few.Parts.Count}; the lift's board {board.TriangleCount}");
            Assert.LessOrEqual(pair.TriangleCount, 600);
            Assert.LessOrEqual(few.TriangleCount, 400);
            Assert.LessOrEqual(pair.Parts.Count, 3);
            Assert.LessOrEqual(few.Parts.Count, 2);
            Assert.LessOrEqual(board.TriangleCount, 160);
        }

        [Test]
        public void EverythingSolid_ReachesUnderTheSnow_OnAnySlope()
        {
            foreach (var (down, cross, swell) in Slopes)
            {
                Func<double, double, double> snow = Snow(down, cross, swell);
                foreach (bool light in new[] { false, true })
                {
                    SummitArt.Built built = SummitArt.Build(0, 0, snow, light);
                    foreach (SummitArt.Block block in built.Blocks)
                    {
                        double low = block.Middle.Y - 0.5 * block.Size.Y, high = low + block.Size.Y;
                        for (int k = 0; k < 9; k++)
                        {
                            double x = block.Middle.X + (k % 3 - 1) * 0.5 * block.Size.X, z = block.Middle.Z + (k / 3 - 1) * 0.5 * block.Size.Z, y = snow(x, z);
                            // On a slope nobody could stand on, a rack or a bench only has to be stuck in the snow somewhere
                            if (down < 1 || block.Size.X > 3) Assert.Greater(y, low + (block.Size.X > 3 ? 0.1 : 0), $"a gap under it at {x}, {z} on {down}");
                            if (block.Deck) Assert.Greater(high, y + 0.05, "snow on the terrace's floor");
                            else if (down < 1) Assert.Greater(high, y + 0.3);
                        }
                    }

                    // What is drawn of the huts goes down as far
                    ArtPart slate = built.Model.Parts.First(p => p.Name == SummitArt.SlatePart);
                    foreach (SummitPlace place in SummitLayout.Places.Where(p => p.HalfX > 1))
                    {
                        double deepest = slate.Vertices.Where(v => place.Meets(v.X, v.Z, 0.2)).Min(v => v.Y);
                        for (double x = -1; x <= 1; x += 0.5)
                        {
                            for (double z = -1; z <= 1; z += 0.5) Assert.Greater(snow(place.X + x * place.HalfX, place.Z + z * place.HalfZ), deepest + 0.1, $"{place.Thing} hangs over the snow at {x}, {z} on {down}, light {light}");
                        }
                    }
                }
            }
        }

        [Test]
        public void WhatIsSolid_IsWhereTheLayoutSaysItIs_AndNothingElseIs()
        {
            SummitArt.Built built = Build(0.19, 0, 0, false);
            SummitPlace[] solids = SummitLayout.Places.Where(p => p.Solid).ToArray();
            Assert.AreEqual(solids.Length, built.Blocks.Count);
            for (int i = 0; i < solids.Length; i++)
            {
                SummitArt.Block block = built.Blocks.Single(b => Math.Abs(b.Middle.X - solids[i].X) < 1e-3 && Math.Abs(b.Middle.Z - solids[i].Z) < 1e-3);
                Assert.AreEqual(2 * solids[i].HalfX, block.Size.X, 1e-3);
                Assert.AreEqual(2 * solids[i].HalfZ, block.Size.Z, 1e-3);
                Assert.AreEqual(solids[i].Thing == SummitThing.Terrace, block.Deck);
            }
        }

        [Test]
        public void NothingHangsOverTheWay_AndAllOfItLiesOnTheFirstChunk()
        {
            foreach (bool light in new[] { false, true })
            {
                ArtModel model = Build(0.19, 0.02, 0.4, light).Model;
                foreach (ArtPart part in model.Parts)
                {
                    Assert.AreEqual(part.Vertices.Count, part.Normals.Count);
                    foreach (Vec3 v in part.Vertices)
                    {
                        Assert.That(float.IsFinite(v.X) && float.IsFinite(v.Y) && float.IsFinite(v.Z));
                        Assert.That(Math.Abs(v.X), Is.InRange(12.9f, 60f), part.Name);
                        Assert.That(v.Z, Is.InRange(0f, 127f));
                    }
                }
            }
        }

        [Test]
        public void TheTerrace_IsLevelWithTheHut_AndItsUphillEdgeWithTheSnow()
        {
            Func<double, double, double> snow = Snow(0.17, 0.02, 0);
            SummitArt.Block deck = SummitArt.Build(0, 0, snow, false).Blocks.Single(b => b.Deck);
            double top = deck.Middle.Y + 0.5 * deck.Size.Y, uphill = deck.Middle.Z - 0.5 * deck.Size.Z;
            for (double x = -0.5; x <= 0.5; x += 0.25)
            {
                Assert.That(top - snow(deck.Middle.X + x * deck.Size.X, uphill), Is.InRange(0.05, 0.6), "a step up onto it");
            }
        }

        [Test]
        public void TheWords_CanBeWritten_AndLieClearOfTheirBoards()
        {
            foreach (string words in new[]
            {
                SummitArt.WarmingWords, SummitArt.PatrolWords, SummitArt.SchoolWords, SummitArt.RentalWords, SummitArt.MapWords, SummitArt.LiftWords, SummitArt.GreenWords, SummitArt.BlueWords, SummitArt.BlackWords
            }) Assert.IsTrue(PropArt.CanWrite(words), words);

            // The boards: what lies under a letter, and how far behind it. A letter that is nearer than DecalLift to its board flickers from afar
            foreach (ArtModel model in new[] { Build(0.19, 0, 0, false).Model, SummitArt.LiftBoard() })
            {
                int letters = 0;
                foreach (Vec3 toward in new[] { new Vec3(0f, 0f, -1f), new Vec3(1f, 0f, 0f), new Vec3(-1f, 0f, 0f) })
                {
                    List<Face> faces = Faces(model, toward);
                    foreach (Face letter in faces)
                    {
                        // Letters are flat: nothing of their own paint stands behind their edges
                        if (letter.Part != SummitArt.WhitePart && letter.Part != SummitArt.SlatePart || letter.Area > 0.05f) continue;
                        float behind = float.MaxValue;
                        foreach (Face board in faces)
                        {
                            if (board.Part == letter.Part || board.Area < 0.1f || !board.Holds(letter.U, letter.V)) continue;
                            float gap = letter.Depth - board.Depth;
                            if (gap > -0.01f && gap < behind) behind = gap;
                        }
                        if (behind > 0.3f) continue;     // no board: a mullion, a bar
                        letters++;
                        Assert.GreaterOrEqual(behind, PropArt.DecalLift - 1e-4f, $"a letter {behind:F3} m in front of its board at {letter.U:F1}, {letter.V:F1}");
                    }
                }
                Assert.Greater(letters, 50, model.Name + ": no letters found");
            }
        }

        // A flat triangle seen from one side: where its middle is across and up, and how near the eye
        private struct Face
        {
            public string Part;
            public Vec2 A, B, C;
            public float U, V, Depth, Area;

            public bool Holds(float u, float v)
            {
                float Side(Vec2 p, Vec2 q) => (q.X - p.X) * (v - p.Y) - (q.Y - p.Y) * (u - p.X);
                float a = Side(A, B), b = Side(B, C), c = Side(C, A);
                return (a >= 0f && b >= 0f && c >= 0f) || (a <= 0f && b <= 0f && c <= 0f);
            }
        }

        private static List<Face> Faces(ArtModel model, Vec3 toward)
        {
            var faces = new List<Face>();
            foreach (ArtPart part in model.Parts)
            {
                for (int i = 0; i + 2 < part.Vertices.Count; i += 3)
                {
                    Vec3 n = part.Normals[i];
                    if (n.X * toward.X + n.Y * toward.Y + n.Z * toward.Z < 0.999f) continue;
                    Vec2 On(Vec3 p) => new Vec2(toward.Z != 0f ? p.X : p.Z, p.Y);
                    Vec3 a = part.Vertices[i], b = part.Vertices[i + 1], c = part.Vertices[i + 2];
                    Vec2 p0 = On(a), p1 = On(b), p2 = On(c);
                    faces.Add(new Face
                    {
                        Part = part.Name, A = p0, B = p1, C = p2, U = (p0.X + p1.X + p2.X) / 3f, V = (p0.Y + p1.Y + p2.Y) / 3f,
                        Depth = a.X * toward.X + a.Y * toward.Y + a.Z * toward.Z,
                        Area = 0.5f * Math.Abs((p1.X - p0.X) * (p2.Y - p0.Y) - (p1.Y - p0.Y) * (p2.X - p0.X))
                    });
                }
            }
            return faces;
        }

        [Test]
        public void TwoSitOnAChair_WithinItsWidth_AndClearOfTheCable()
        {
            foreach (bool light in new[] { false, true })
            {
                ArtModel pair = SummitArt.Pair(light);
                Assert.IsTrue(pair.Bounds(out Vec3 min, out Vec3 max));
                Assert.Less(Math.Max(-min.X, max.X), 0.75f, "the seat is 1.44 m wide");
                Assert.Less(max.Y, 1.15f, "their heads under the bar");
                Assert.Greater(min.Y, -0.85f);
                Assert.Greater(max.Z, 0.9f, "skis ahead of them, the way they go");
                Assert.Greater(min.Z, -0.25f, "nobody sits in the chair's back");
            }
            Assert.IsTrue(SummitArt.LiftBoard().Bounds(out Vec3 low, out Vec3 high));
            Assert.Less(high.X - low.X, 2f * (float)LiftLayout.ChairGauge + 1.4f, "no wider than the station's housing");
            Assert.LessOrEqual(high.Y - low.Y, LiftArt.TerminalHousing(LiftKind.Chairlift));
        }
    }
}
