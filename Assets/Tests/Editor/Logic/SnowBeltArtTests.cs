using System;
using System.Collections.Generic;
using NUnit.Framework;
using Shredsquatch.Art;
using Shredsquatch.Terrain;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>A snow belt as it is built: a smooth way onto it from every side, nothing overhead in the way, and little to draw.</summary>
    [TestFixture]
    public class SnowBeltArtTests
    {
        // Snow as a chunk draws it: flat between points 4 m apart, falling down the hill and across it, with a swell
        private static Func<double, double, double> Snow(double cross, double swell)
        {
            var snow = new DrawnSnow(0, 0, 4, 0, (x, z) => -0.22 * z + cross * x + swell * Math.Sin(z / 14) * Math.Cos(x / 11));
            return snow.At;
        }

        private static readonly (double Cross, double Swell)[] Slopes = { (0, 0), (0.15, 0), (-0.12, 0.7), (0.05, 1.2) };

        private static SnowBelt Belt(int side = 1, SnowBeltPlace place = SnowBeltPlace.Mountain) => new SnowBelt { X = 3, Z = 10, Side = side, Place = place };

        // The deck's height at metres across and down from its top, or null beside it
        private static double? DeckAt(SnowBeltArt.Built built, SnowBelt belt, double a, double b)
        {
            for (int i = 0; i < built.DeckTriangles.Length; i += 3)
            {
                Vec3 p = built.Deck[built.DeckTriangles[i]], q = built.Deck[built.DeckTriangles[i + 1]], r = built.Deck[built.DeckTriangles[i + 2]];
                double x = belt.X + a, z = belt.Z + b, area = (q.X - p.X) * (double)(r.Z - p.Z) - (r.X - p.X) * (double)(q.Z - p.Z);
                double u = ((x - p.X) * (r.Z - p.Z) - (r.X - p.X) * (z - p.Z)) / area, v = ((q.X - p.X) * (z - p.Z) - (x - p.X) * (q.Z - p.Z)) / area;
                if (u >= -1e-6 && v >= -1e-6 && u + v <= 1 + 1e-6) return p.Y + u * (q.Y - p.Y) + v * (r.Y - p.Y);
            }
            return null;
        }

        [Test]
        public void TheBelt_LiesJustOverTheSnow_AndItsEdgesJustUnderIt()
        {
            foreach (var (cross, swell) in Slopes)
            {
                Func<double, double, double> snow = Snow(cross, swell);
                SnowBelt belt = Belt();
                SnowBeltArt.Built built = SnowBeltArt.BuildDeck(in belt, 0, 0, snow);
                for (double b = 0; b <= SnowBelt.Length; b += 0.5)
                {
                    for (double a = -SnowBelt.HalfWidth; a <= SnowBelt.HalfWidth; a += 0.55)
                    {
                        double over = DeckAt(built, belt, a, b).Value - snow(belt.X + a, belt.Z + b);
                        Assert.That(over, Is.InRange(0.04, 0.35), "at " + a + ", " + b + " on " + cross + ", " + swell);
                    }
                }

                // Nothing to trip over on the way in, from above, below or either side
                const double side = SnowBelt.HalfWidth + SnowBelt.Skirt, end = SnowBelt.Length + SnowBelt.Lead;
                for (double b = -SnowBelt.Lead; b <= end; b += 0.7)
                {
                    foreach (double a in new[] { -side + 0.001, side - 0.001 }) Assert.That(DeckAt(built, belt, a, b).Value - snow(belt.X + a, belt.Z + b), Is.LessThan(0.03));
                }
                for (double a = -SnowBelt.HalfWidth; a <= SnowBelt.HalfWidth; a += 0.5)
                {
                    foreach (double b in new[] { -SnowBelt.Lead + 0.001, end - 0.001 }) Assert.That(DeckAt(built, belt, a, b).Value - snow(belt.X + a, belt.Z + b), Is.LessThan(0.02));
                }
            }
        }

        [Test]
        public void TheDeck_FacesUpAllOver_AndIsNoWall()
        {
            foreach (var (cross, swell) in Slopes)
            {
                SnowBelt belt = Belt();
                SnowBeltArt.Built built = SnowBeltArt.BuildDeck(in belt, 0, 0, Snow(cross, swell));
                for (int i = 0; i < built.DeckTriangles.Length; i += 3)
                {
                    Vec3 p = built.Deck[built.DeckTriangles[i]], q = built.Deck[built.DeckTriangles[i + 1]], r = built.Deck[built.DeckTriangles[i + 2]];
                    Assert.That(Vec3.Cross(q - p, r - p).Normalized().Y, Is.GreaterThan(0.85f));
                }
                Assert.That(built.Belt.Count, Is.EqualTo(built.BeltUv.Count));
                for (int i = 0; i < built.Belt.Count; i += 3) Assert.That(Vec3.Cross(built.Belt[i + 1] - built.Belt[i], built.Belt[i + 2] - built.Belt[i]).Y, Is.GreaterThan(0f));
            }
        }

        [Test]
        public void WhatIsSolid_StandsBesideTheBelt_WhereTheLayoutSaysItDoes()
        {
            foreach (int side in new[] { -1, 1 })
            {
                foreach (SnowBeltPlace place in new[] { SnowBeltPlace.Start, SnowBeltPlace.Mountain })
                {
                    Func<double, double, double> snow = Snow(0.1, 0.5);
                    SnowBelt belt = Belt(side, place);
                    SnowBeltArt.Built built = SnowBeltArt.Build(in belt, 0, 0, snow, false);
                    Assert.That(built.Blocks.Count, Is.EqualTo(3));
                    foreach (SnowBeltArt.Block block in built.Blocks)
                    {
                        double gap = Math.Abs(block.Middle.X - belt.X) - 0.5 * block.Size.X;
                        Assert.That(gap, Is.GreaterThanOrEqualTo(SnowBelt.HalfWidth + SnowBelt.Skirt - 1e-4), "in the way of who rides on from the side");
                        Assert.That(belt.Solid(block.Middle.X, block.Middle.Z, 0), Is.True);
                        double low = block.Middle.Y - 0.5 * block.Size.Y, high = low + block.Size.Y;
                        for (int k = 0; k < 4; k++)
                        {
                            double y = snow(block.Middle.X + ((k & 1) - 0.5) * block.Size.X, block.Middle.Z + ((k >> 1) - 0.5) * block.Size.Z);
                            Assert.That(y, Is.InRange(low + 0.2, high - 1.8));
                        }
                    }
                }
            }
        }

        [Test]
        public void NothingHangsIntoTheWay()
        {
            Func<double, double, double> snow = Snow(0.12, 0.6);
            SnowBelt belt = Belt();
            ArtModel model = SnowBeltArt.Build(in belt, 0, 0, snow, false).Model;
            foreach (ArtPart part in model.Parts)
            {
                foreach (Vec3 v in part.Vertices)
                {
                    if (Math.Abs(v.X - belt.X) > SnowBelt.HalfWidth + SnowBelt.Skirt - 0.1) continue;     // the arch's feet stand at the very edge
                    double over = v.Y - snow(v.X, v.Z);
                    Assert.That(over < 0.45 || over > SnowBeltArt.Headroom - 0.7, part.Name + " hangs " + over.ToString("F2") + " over the belt");
                }
            }
        }

        [Test]
        public void ItIsLittleToDraw()
        {
            SnowBelt belt = Belt();
            ArtModel full = SnowBeltArt.Build(in belt, 0, 0, Snow(0, 0), false).Model, light = SnowBeltArt.Build(in belt, 0, 0, Snow(0, 0), true).Model;
            TestContext.WriteLine(full.TriangleCount + " triangles in " + full.Parts.Count + " parts, light " + light.TriangleCount);
            Assert.That(full.TriangleCount, Is.LessThan(1200));
            Assert.That(light.TriangleCount, Is.LessThan(900));
            Assert.That(full.Parts.Count, Is.LessThanOrEqualTo(6));
        }

        [Test]
        public void TheChevrons_PointDownTheHill_AndRepeatWithoutASeam()
        {
            const int size = 64;
            ArtColor[] picture = SnowBeltArt.Chevrons(size);
            float Light(int column, int row) => picture[(row % size) * size + column].G;

            // How far down the hill the cream is, in a column at the middle and in one near the side: the middle is ahead
            var middles = new List<float>();
            foreach (int column in new[] { size / 2, size / 8 })
            {
                int cream = 0, last = -1;
                for (int row = 0; row < size * 2; row++)
                {
                    if (Light(column, row) < 0.5f) continue;
                    cream++;
                    if (Light(column, row + 1) < 0.5f && last < 0 && row >= size / 2) last = row;
                }
                Assert.That(cream / 2f / size, Is.InRange(0.2f, 0.45f));
                middles.Add(last);
            }
            float ahead = (middles[0] - middles[1]) / size;
            ahead -= (float)Math.Floor(ahead);
            Assert.That(ahead, Is.InRange(0.4f, 0.7f), "the point is that share of a chevron's length further down");
            for (int column = 0; column < size; column++) Assert.That(Math.Abs(Light(column, size - 1) - Light(column, 0)), Is.LessThan(0.75f));
        }
    }
}
