using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Shredsquatch.Art;
using Shredsquatch.Terrain;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// The writing in the snow: where it lies (open snow, inside one chunk, off the line a run starts on, the same every
    /// time, with nothing scattered on it), that every letter of it can be drawn, and that it is drawn on the snow, facing up.
    /// </summary>
    [TestFixture]
    public class SnowWritingTests
    {
        private static readonly TerrainFeatureSettings Settings = new TerrainFeatureSettings();
        private static readonly SnowNote[] Notes = { SnowNote.Thanks, SnowNote.Makers };

        private static IEnumerable<SnowWritingPlace> Places(int seeds, int columns)
        {
            for (int seed = 1; seed <= seeds; seed++)
                foreach (SnowNote note in Notes)
                    for (int column = -columns; column <= columns; column++)
                        if (SnowWriting.TryGet(seed * 7919, Settings, note, column, out SnowWritingPlace place)) yield return place;
        }

        [Test]
        public void MostColumnsHaveOne_AndEveryRunHasOneNearItsStart()
        {
            const int seeds = 40, columns = 2;
            int found = Places(seeds, columns).Count(), all = seeds * Notes.Length * (2 * columns + 1);
            TestContext.WriteLine(found + " of " + all);
            Assert.Greater(found, all * 0.7);

            for (int seed = 1; seed <= seeds; seed++)
                foreach (SnowNote note in Notes)
                    Assert.IsTrue(Enumerable.Range(-1, 3).Any(c => SnowWriting.TryGet(seed * 7919, Settings, note, c, out _)), "seed " + seed + " " + note);
        }

        [Test]
        public void ItLiesInOneChunk_OffTheLineARunStartsOn_WithItsDog()
        {
            foreach (SnowWritingPlace p in Places(25, 3))
            {
                double half = SnowWriting.HalfWidth(p.Note), way = SnowWriting.HalfLength(p.Note);
                double column = Math.Round(p.X / SnowWriting.Pitch) * SnowWriting.Pitch;
                Assert.LessOrEqual(Math.Abs(p.X - column) + half, 128, "across");
                Assert.LessOrEqual(Math.Abs(p.Z - SnowWriting.RowZ(p.Note)) + way, 128, "down");
                Assert.AreEqual(0, SnowWriting.RowZ(p.Note) % 256, "a row of chunks");
                Assert.Greater(Math.Abs(p.X), 20, "to be found, not to be shown");
                Assert.AreEqual(p.Note == SnowNote.Thanks, p.HasDog);
                Assert.Greater(Math.Abs(p.DogX - p.X), half, "beside it");
                Assert.IsTrue(p.Near(p.DogX, p.DogZ, SnowWriting.KeepBeside, 0, 0), "nothing scattered where the dog stands");
            }
        }

        [Test]
        public void ItLiesOnOpenSnow_AndWhatIsScatteredKeepsOffIt()
        {
            int seen = 0;
            for (int seed = 1; seed <= 12; seed++)
            {
                int s = seed * 7919;
                foreach (SnowNote note in Notes)
                {
                    if (!SnowWriting.TryGet(s, Settings, note, 0, out SnowWritingPlace p)) continue;
                    seen++;
                    double w = SnowWriting.HalfWidth(note), h = SnowWriting.HalfLength(note);
                    for (double z = p.Z - h; z <= p.Z + h; z += 3)
                        for (double x = p.X - w; x <= p.X + w; x += 3)
                        {
                            Assert.IsFalse(TerrainFeatures.IsReservedApartFromGaps(s, Settings, x, z), "on something else, seed " + s);
                            Assert.IsTrue(TerrainFeatures.IsReserved(s, Settings, x, z), "trees and plants keep off");
                            Assert.IsTrue(TerrainFeatures.BlocksPark(s, Settings, x, z), "ramps and rails keep off");
                        }
                    Assert.IsTrue(TerrainFeatures.IsReserved(s, Settings, p.X, p.Z - h - 20), "it can be seen coming");
                }
            }
            Assert.Greater(seen, 8);
        }

        [Test]
        public void OfTheOpenPlaces_ItTakesOneThatIsReadWell_ByTheSnowItIsGiven()
        {
            foreach (SnowNote note in Notes)
            {
                var even = new SnowWritingPlace(note, 0, 2000, 1);
                double level = SnowWriting.Shows(in even, (x, z) => -0.23 * z), sum = 0;
                Assert.Greater(level, 0.02);
                Assert.Greater(SnowWriting.Shows(in even, (x, z) => -0.23 * z + 0.0015 * Math.Pow(z - 1960, 2)), 1.3 * level, "in a hollow it is seen well");
                Assert.Less(SnowWriting.Shows(in even, (x, z) => -0.23 * z - 0.0015 * Math.Pow(z - 1960, 2)), 0.6 * level, "behind a swell it is not");

                int many = Places(12, 2).Count(p => p.Note == note);
                for (int seed = 1; seed <= 12; seed++)
                    for (int column = -2; column <= 2; column++)
                        if (SnowWriting.TryGet(seed * 7919, Settings, note, column, out SnowWritingPlace p)) sum += SnowWriting.Shows(in p, (x, z) => TerrainFeatures.HeightOffset(seed * 7919, Settings, x, z) - CourseMap.Drop(z));
                Assert.Greater(sum / many, level, note + ": better than an even slope shows it");
            }

            // Another mountain's snow, another place; and back
            Assert.IsTrue(SnowWriting.TryGet(7919, Settings, SnowNote.Thanks, 0, out SnowWritingPlace own));
            Func<double, double, double> steep = (x, z) => 0.004 * Math.Pow(x - 256 * Math.Round(x / 256) + 40, 2) - 0.23 * z;
            try
            {
                SnowWriting.SetGround(steep);
                Assert.IsTrue(SnowWriting.GoesBy(steep));
                Assert.IsTrue(SnowWriting.TryGet(7919, Settings, SnowNote.Thanks, 0, out _));
            }
            finally
            {
                SnowWriting.SetGround(null);
            }
            Assert.IsFalse(SnowWriting.GoesBy(steep));
            Assert.IsTrue(SnowWriting.TryGet(7919, Settings, SnowNote.Thanks, 0, out SnowWritingPlace again));
            Assert.AreEqual(own.X, again.X);
            Assert.AreEqual(own.Z, again.Z);
        }

        [Test]
        public void TheSameEveryTime_AndNoneWhereItIsSwitchedOff()
        {
            Assert.IsTrue(SnowWriting.TryNear(7919, Settings, 0, SnowWriting.RowZ(SnowNote.Thanks), 400, 200, 200, out _));
            var off = new TerrainFeatureSettings { SnowWriting = false };
            Assert.IsFalse(SnowWriting.TryNear(7919, off, 0, SnowWriting.RowZ(SnowNote.Thanks), 400, 200, 200, out _));
            Assert.IsFalse(SnowWriting.TryGet(7919, null, SnowNote.Thanks, 0, out _));
            for (double z = 0; z < 30000; z += 128)
            {
                if (z > 1800 && z < 2800) continue;
                Assert.IsFalse(SnowWriting.IsReserved(7919, Settings, 40, z), "only there: " + z);
            }

            // Asked in any order
            var first = new List<SnowWritingPlace>(Places(6, 2));
            SnowWriting.TryGet(1, off, SnowNote.Makers, 9, out _);
            var again = new List<SnowWritingPlace>(Places(6, 2));
            Assert.AreEqual(first.Count, again.Count);
            for (int i = 0; i < first.Count; i++)
            {
                Assert.AreEqual(first[i].X, again[i].X);
                Assert.AreEqual(first[i].Z, again[i].Z);
            }
        }

        [Test]
        public void EveryLetterCanBeDrawn_AndTheLinesFitTheirRoom()
        {
            foreach (SnowNote note in Notes)
            {
                Assert.AreEqual(2, SnowWriting.Lines(note).Length);
                foreach (string line in SnowWriting.Lines(note))
                    foreach (char letter in line)
                        Assert.IsTrue(letter == ' ' || SnowLetters.TryGet(letter, out _), "no letter " + letter);
                Assert.LessOrEqual(SnowWritingArt.WidthOf(note), 2 * SnowWriting.HalfWidth(note), note.ToString());
                Assert.GreaterOrEqual(SnowWritingArt.WidthOf(note), 1.6 * SnowWriting.HalfWidth(note), note + ": no more room than it needs");
            }
        }

        [Test]
        public void ItIsDrawnOnTheSnow_FacingUp_ReadableFromAbove()
        {
            // Snow with a fall and a wave in it
            float Snow(double x, double z) => (float)(-0.3 * z + 0.6 * Math.Sin(x * 0.11) + 0.4 * Math.Cos(z * 0.09));
            foreach (SnowNote note in Notes)
            {
                double originZ = SnowWriting.RowZ(note);
                var place = new SnowWritingPlace(note, 300, originZ + 12, 1);
                ArtModel model = SnowWritingArt.Build(in place, 5, 256, originZ, Snow);
                ArtPart part = model.Parts.Single();
                Assert.AreEqual(SprayKind.Soaked, part.Spray);
                Assert.IsTrue(SprayKinds.IsLaidOver(part.Spray));
                Assert.That(part.TriangleCount, Is.InRange(1500, 9000));
                TestContext.WriteLine(note + ": " + part.TriangleCount);
                Assert.AreEqual(part.Vertices.Count, part.Normals.Count);
                Assert.AreEqual(part.Vertices.Count, part.Uvs.Count);
                for (int i = 0; i < part.Vertices.Count; i += 3)
                {
                    Vec3 a = part.Vertices[i], b = part.Vertices[i + 1], c = part.Vertices[i + 2];
                    Assert.Greater(Vec3.Cross(b - a, c - a).Y, 0f, "seen from above");
                    for (int k = i; k < i + 3; k++)
                    {
                        Vec3 v = part.Vertices[k];
                        Assert.AreEqual(Snow(v.X + 256, v.Z + originZ) + SnowWritingArt.Lift, v.Y, 0.002f);
                        Assert.Greater(part.Normals[k].Y, 0.8f);
                        Assert.That(part.Uvs[k].X, Is.InRange(0f, 1f));
                    }
                }
                Assert.IsTrue(model.Bounds(out Vec3 min, out Vec3 max));
                double dog = place.HasDog ? SnowWriting.DogOff + 2 : 1;
                Assert.LessOrEqual(max.X + 256, place.X + SnowWriting.HalfWidth(note) + dog);
                Assert.GreaterOrEqual(min.X + 256, place.X - SnowWriting.HalfWidth(note) - 1);
                Assert.GreaterOrEqual(min.Z + originZ, place.Z - SnowWriting.HalfLength(note) - 5);
                Assert.LessOrEqual(max.Z + originZ, place.Z + SnowWriting.HalfLength(note) + 5);

                // The same again; and its lists go back
                // Line by line it is the same, and no corner of it is read off the snow twice
                int reads = 0;
                float Counted(double x, double z)
                {
                    reads++;
                    return Snow(x, z);
                }
                int corners = 0;
                for (int line = 0; line < 2; line++) corners += SnowWritingArt.Build(in place, 5, 256, originZ, Counted, line).Parts.Single().Vertices.Count;
                Assert.AreEqual(part.Vertices.Count, corners);
                Assert.Less(reads, 1.1 * corners);

                ArtModel again = SnowWritingArt.Build(in place, 5, 256, originZ, Snow);
                Assert.AreEqual(part.Vertices.Count, again.Parts[0].Vertices.Count);
                Assert.AreEqual(part.Vertices[77].X, again.Parts[0].Vertices[77].X);
                model.Release();
                again.Release();
                Assert.AreEqual(0, part.Vertices.Count);
            }
        }

        [Test]
        public void ThePicture_IsYellowSnow_ThatMeetsItselfAndStaysInItsHalves()
        {
            byte[] p = SoakedSnow.Build();
            Assert.AreEqual(SoakedSnow.Width * SoakedSnow.Height * 4, p.Length);
            CollectionAssert.AreEqual(p, SoakedSnow.Build());
            int Cover(int x, int y) => p[4 * (y * SoakedSnow.Width + x) + 3];

            for (int y = 0; y < SoakedSnow.Height; y++)
            {
                Assert.Greater(Cover(32, y), 200, "the line's middle, row " + y);
                foreach (int x in new[] { 0, 63, 64, 127 }) Assert.Less(Cover(x, y), 40, "clear between the halves, row " + y);
                // The line repeats: no step where it meets itself
                if (y > 0) continue;
                for (int x = 0; x < 64; x++) Assert.LessOrEqual(Math.Abs(Cover(x, 0) - Cover(x, SoakedSnow.Height - 1)), 90, "column " + x);
            }
            for (int k = 0; k < SoakedSnow.Splashes; k++) Assert.Greater(Cover(96, k * 64 + 32), 200, "splash " + k);

            ArtColor yellow = SoakedSnow.Yellow;
            Assert.Greater(yellow.R, yellow.G);
            Assert.Greater(yellow.G, 6 * yellow.B);
        }
    }
}
