using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Shredsquatch.Art;
using Shredsquatch.Npc;
using Shredsquatch.Terrain;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// The writing in the snow: where it lies (below every lodge, on open snow, a dog on the coffee shop's side), that every
    /// letter of it can be drawn, in thin lines, and that it is drawn on the snow, facing up.
    /// </summary>
    [TestFixture]
    public class SnowWritingTests
    {
        private static readonly TerrainFeatureSettings Settings = new TerrainFeatureSettings();
        private static readonly SnowNote[] Notes = { SnowNote.Thanks, SnowNote.Makers };

        // Below every lodge of the first laps: the writing, and the lodge's plan
        private static IEnumerable<(int Seed, SnowWritingPlace Place, LodgePlan Plan)> Places(int seeds)
        {
            for (int n = 1; n <= seeds; n++)
                for (int cycle = 0; cycle < 3; cycle++)
                    for (int lane = -1; lane <= 1; lane++)
                        foreach (SnowNote note in Notes)
                        {
                            int seed = n * 7919;
                            Assert.IsTrue(SnowWriting.TryGet(seed, Settings, note, cycle, lane, out SnowWritingPlace place), "every lodge has both");
                            yield return (seed, place, LodgeLayout.PlanAt(seed, cycle, lane));
                        }
        }

        [Test]
        public void ItLiesBelowEveryLodge_InTheMiddle_TheDogOnTheCoffeeShopsSide()
        {
            var sides = new HashSet<int>();
            foreach ((int seed, SnowWritingPlace p, LodgePlan plan) in Places(12))
            {
                double top = p.Z - SnowWriting.HalfLength(p.Note) - plan.StartZ, end = p.Z + SnowWriting.HalfLength(p.Note) - plan.StartZ;
                Assert.AreEqual(plan.CentreX, p.X);
                Assert.Greater(top, LodgePlan.ZonesTo, "past the last of the buildings and the stairs");
                Assert.Less(end, CourseMap.LodgeLength, "on the lodge's own grounds");
                Assert.AreEqual(p.Note == SnowNote.Thanks, p.HasDog);
                Assert.IsTrue(LodgeLayout.IsReserved(seed, Settings, p.X, p.Z), "trees and plants keep off");
                if (!p.HasDog) continue;

                sides.Add(plan.Side);
                Assert.AreEqual(plan.Side, p.DogSide);
                double dog = p.DogZ - plan.StartZ;
                Assert.Greater((p.DogX - plan.CentreX) * plan.Side, SnowWriting.HalfWidth(p.Note) - 0.01, "on the coffee shop's side, beside the letters");
                Assert.That(dog - LodgePlan.MatV1, Is.InRange(10, 35), "just past the coffee shop");
                Assert.Less(p.DogZ, p.Z - SnowWriting.HalfLength(p.Note), "a rider comes to the dog first");
            }
            Assert.AreEqual(2, sides.Count, "some lodges are mirrored");
        }

        [Test]
        public void NothingStandsOnIt_NorWhereTheDogIs()
        {
            var people = new List<PersonSpot>();
            foreach ((int seed, SnowWritingPlace p, LodgePlan plan) in Places(8))
            {
                string at = "seed " + seed + " " + p.Note;
                double w = SnowWriting.HalfWidth(p.Note), h = SnowWriting.HalfLength(p.Note), x0 = p.X - plan.CentreX, v0 = p.Z - plan.StartZ;
                for (double v = v0 - h; v <= v0 + h; v += 1)
                    for (double x = x0 - w; x <= x0 + w; x += 1)
                    {
                        Assert.IsFalse(plan.FloorBlocked(x, v, 0.1), at + ": something at " + x + ", " + v);
                        Assert.IsFalse(SnowBeltLayout.TryNear(seed, Settings, plan.CentreX + x, plan.StartZ + v, 0, 0, 0, out _), at + ": the belt");
                    }
                foreach (LodgeCoin coin in plan.Coins) Assert.IsFalse(p.Near(plan.CentreX + coin.X, plan.StartZ + coin.V, 0.5, 0.5, 0.5), at + ": a coin over the letters");
                foreach (LodgeLine line in plan.Lines) Assert.IsTrue(line.V1 < v0 - h || line.V0 > v0 + h || Math.Min(Math.Abs(line.X0), Math.Abs(line.X1)) > w, at + ": " + line.Name);
                people.Clear();
                LodgePeopleLayout.Spots(plan, people);
                foreach (PersonSpot spot in people) Assert.IsFalse(p.Near(spot.X, spot.Z, 1, 1, 1), at + ": somebody stands on it");

                if (!p.HasDog) continue;
                double dogX = p.DogX - plan.CentreX, dogV = p.DogZ - plan.StartZ;
                Assert.IsFalse(plan.FloorBlocked(dogX, dogV, 1.5), at + ": the dog has no room");
                foreach (LodgeProp prop in plan.Props) Assert.Greater(Math.Abs(prop.X - dogX) + Math.Abs(prop.V - dogV), 3, at + ": the dog in a " + prop.Kind);
                foreach (PersonSpot spot in people) Assert.Greater(Math.Abs(spot.X - p.DogX) + Math.Abs(spot.Z - p.DogZ), 3, at + ": somebody in the dog's place");
            }
        }

        [Test]
        public void TheOpenMountainHasNone_NorWhereItIsSwitchedOff()
        {
            int met = 0;
            for (double z = 0; z < 60000; z += 4)
            {
                if (!SnowWriting.TryNear(7919, Settings, 0, z, 30, 0, 0, out _)) continue;
                Assert.AreEqual(CourseSection.Lodge, CourseMap.SectionAt(z), "only below a lodge: " + z);
                met++;
            }
            Assert.Greater(met, 10, "three laps' worth");
            double lodge = CourseMap.SectionStart(CourseSection.Lodge, 0);
            Assert.IsTrue(SnowWriting.TryNear(7919, Settings, 5, lodge + 600, 0, 40, 0, out SnowWritingPlace first));
            Assert.AreEqual(SnowNote.Thanks, first.Note);
            Assert.IsTrue(SnowWriting.TryNear(7919, Settings, 5, lodge + 700, 0, 40, 0, out SnowWritingPlace second));
            Assert.AreEqual(SnowNote.Makers, second.Note);
            Assert.IsFalse(SnowWriting.TryNear(7919, Settings, 200, lodge + 600, 100, 100, 0, out _), "too far to one side");

            foreach (var off in new[] { new TerrainFeatureSettings { SnowWriting = false }, new TerrainFeatureSettings { Sections = false }, new TerrainFeatureSettings { Enabled = false }, null })
            {
                Assert.IsFalse(SnowWriting.TryGet(7919, off, SnowNote.Thanks, 0, 0, out _));
                Assert.IsFalse(SnowWriting.TryNear(7919, off, 5, lodge + 600, 400, 400, 400, out _));
            }
            Assert.IsFalse(SnowWriting.TryGet(7919, Settings, SnowNote.Thanks, -1, 0, out _), "above the high country there is no lodge");
        }

        [Test]
        public void ItsLinesAreThin_AndItIsHalfTheSizeItWas()
        {
            // What it was on the open slope: 2.1 and 1.4 m wide letters, 17 and 12 m long, of a line 0.31 letters wide
            foreach (SnowNote note in Notes)
            {
                bool thanks = note == SnowNote.Thanks;
                Assert.AreEqual(0.5 * (thanks ? 2.1 : 1.4), SnowWriting.LetterWide(note), 0.01);
                Assert.AreEqual(0.5 * (thanks ? 17 : 12), SnowWriting.LetterLong(note), 0.01);
                Assert.Less(SnowWritingArt.Pen(note), 0.7f * 0.31f, "thinner for its size, too");
                double metres = SnowWritingArt.Pen(note) * SnowWriting.LetterWide(note);
                Assert.That(metres, Is.InRange(0.1, 0.25), "and still to be seen from a board");
            }
            Assert.Less(SnowWriting.LetterWide(SnowNote.Makers), SnowWriting.LetterWide(SnowNote.Thanks));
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
                const double originZ = 2048;
                var place = new SnowWritingPlace(note, 0, 0, 300, originZ + 12, 1);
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
                // The dog's own share, where the dog stands
                double beside = place.HasDog ? SnowWriting.DogAcross + 2.5 : SnowWriting.HalfWidth(note) + 1, above = place.HasDog ? SnowWriting.DogAbove + 2.5 : SnowWriting.HalfLength(note) + 3;
                Assert.LessOrEqual(max.X + 256, place.X + beside);
                Assert.GreaterOrEqual(min.X + 256, place.X - SnowWriting.HalfWidth(note) - 1);
                Assert.GreaterOrEqual(min.Z + originZ, place.Z - above);
                Assert.LessOrEqual(max.Z + originZ, place.Z + SnowWriting.HalfLength(note) + 3);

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
