using System;
using System.Collections.Generic;
using NUnit.Framework;
using Shredsquatch.Art;
using Shredsquatch.Terrain;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// What is drawn about the frozen lake: reeds on its shore, cracks, bubbles and ridges in thick ice only and
    /// never on the way down; shacks inside the box that is hit; poles and signs told apart by shape as well as
    /// colour; and all of it within a chunk's budget.
    /// </summary>
    [TestFixture]
    public class LakeDressingTests
    {
        private const double Chunk = 256;
        private static readonly int[] Seeds = { 1, 7, 42, 2026 };
        private static readonly Func<float, float, float> Slope = (x, z) => -0.04f * z;

        private static IEnumerable<(int seed, double x, double z)> Chunks(int cycles = 1)
        {
            foreach (int seed in Seeds)
            {
                for (int cycle = 0; cycle < cycles; cycle++)
                {
                    double from = CourseMap.SectionStart(CourseSection.Lake, cycle), to = CourseMap.SectionEnd(CourseSection.Lake, cycle);
                    for (double z = Math.Round(from / Chunk) * Chunk; z - Chunk / 2 < to; z += Chunk)
                    {
                        for (double x = -Chunk; x <= Chunk; x += Chunk) yield return (seed, x, z);
                    }
                }
            }
        }

        [Test]
        public void Reeds_StandOnTheShore_OffTheWayDown_AndOutOfEverybodysPlace()
        {
            int found = 0;
            foreach (var (seed, x, z) in Chunks(2))
            {
                var reeds = new List<LakeReeds>();
                LakeDressing.ReedsInRect(seed, x - 128, z - 128, x + 128, z + 128, reeds);
                found += reeds.Count;
                foreach (LakeReeds r in reeds)
                {
                    Assert.That(LakeLayout.Shore(seed, r.X, r.Z), Is.InRange(-3.0, 6.5));
                    Assert.IsFalse(LakeLayout.ThinAt(seed, r.X, r.Z));
                    Assert.GreaterOrEqual(Math.Abs(r.X - LakeLayout.SafeX(seed, r.X, r.Z)), LakeDressing.KeepFromSafe);
                    var areas = new List<LakeArea>();
                    LakeLayout.AreasInRect(seed, r.X - 0.5, r.Z - 0.5, r.X + 0.5, r.Z + 0.5, areas);
                    Assert.AreEqual(0, areas.Count, "in somebody's place");
                }
            }
            Assert.Greater(found, Seeds.Length * 2 * 60, "a shore with reeds");
        }

        [Test]
        public void Reeds_AreTheSame_HoweverTheGroundIsCut()
        {
            double z = CourseMap.SectionStart(CourseSection.Lake, 0) + 300;
            var whole = new List<LakeReeds>();
            var parts = new List<LakeReeds>();
            LakeDressing.ReedsInRect(7, -256, z, 256, z + 512, whole);
            for (int i = 0; i < 2; i++) for (int j = 0; j < 2; j++) LakeDressing.ReedsInRect(7, -256 + 256 * i, z + 256 * j, 256 * i, z + 256 * j + 256, parts);
            Comparison<LakeReeds> order = (a, b) => a.X != b.X ? a.X.CompareTo(b.X) : a.Z.CompareTo(b.Z);
            whole.Sort(order);
            parts.Sort(order);
            CollectionAssert.AreEqual(whole, parts);
            Assert.Greater(whole.Count, 10);
        }

        [Test]
        public void CracksBubblesAndRidges_LieInThickIce_InsideTheirChunk_AndNoRidgeIsInTheWay()
        {
            int cracks = 0, ridges = 0, bubbles = 0;
            foreach (var (seed, x, z) in Chunks(2))
            {
                double minX = x - 128, minZ = z - 128, maxX = x + 128, maxZ = z + 128;
                void Inside(double px, double pz)
                {
                    Assert.That(px, Is.InRange(minX, maxX));
                    Assert.That(pz, Is.InRange(minZ, maxZ));
                    Assert.IsTrue(LakeLayout.IceAt(seed, px, pz) > 0 && !LakeLayout.ThinAt(seed, px, pz), "in thick ice");
                }

                var lines = new List<LakeLine>();
                LakeDressing.CracksInRect(seed, minX, minZ, maxX, maxZ, lines);
                cracks += lines.Count;
                foreach (LakeLine line in lines) foreach (var p in line.Points) Inside(p.X, p.Z);

                lines.Clear();
                LakeDressing.RidgesInRect(seed, minX, minZ, maxX, maxZ, lines);
                foreach (LakeLine line in lines)
                {
                    ridges += line.Points.Count;
                    foreach (var p in line.Points)
                    {
                        Inside(p.X, p.Z);
                        Assert.Greater(Math.Abs(p.X - LakeLayout.SafeX(seed, p.X, p.Z)), LakeDressing.KeepFromSafe, "a ridge across the way down");
                        Assert.IsFalse(LakeLayout.ThinWithin(seed, p.X, p.Z, 20, out _), "a ridge over thin ice");
                    }
                }

                var spots = new List<(double X, double Z, uint Shape)>();
                LakeDressing.BubblesInRect(seed, minX, minZ, maxX, maxZ, spots);
                bubbles += spots.Count;
                foreach (var p in spots) Inside(p.X, p.Z);
            }
            Assert.Greater(cracks, 100);
            Assert.Greater(ridges, 40);
            Assert.Greater(bubbles, 40);
        }

        [Test]
        public void Shacks_AreSound_KeepToTheirBox_AndToTheirBudget()
        {
            // The walls as LakeLayout gives them, and what may lean out of them: eaves, skis, a sled, a pipe
            const float lean = 0.95f, pipe = 2.2f;
            var boxes = new Dictionary<LakeShackKind, LakeShack>();
            foreach (var (seed, x, z) in Chunks())
            {
                var shacks = new List<LakeShack>();
                LakeLayout.ShacksInRect(seed, x - 128, z - 128, x + 128, z + 128, shacks);
                foreach (LakeShack s in shacks) boxes[s.Kind] = s;
            }
            Assert.AreEqual(LakeShackArt.Kinds, boxes.Count);

            foreach (LakeShack box in boxes.Values)
            {
                foreach (bool light in new[] { false, true })
                {
                    for (int paint = 0; paint < LakeShackArt.Paints; paint++)
                    {
                        ArtModel model = LakeShackArt.Shack(box.Kind, paint, light);
                        ArtProbe.AssertSound(model);
                        Assert.LessOrEqual(model.TriangleCount, light ? LakeShackArt.LightMaxTriangles : LakeShackArt.MaxTriangles, model.Name);
                        foreach (ArtPart part in model.Parts)
                        {
                            bool wall = part.Name.StartsWith(LakeShackArt.PaintPart, StringComparison.Ordinal);
                            foreach (Vec3 v in part.Vertices)
                            {
                                float over = wall ? 0.12f : lean;
                                Assert.LessOrEqual(Math.Abs(v.X), box.Width / 2 + over, model.Name + " " + part.Name);
                                Assert.LessOrEqual(Math.Abs(v.Z), box.Length / 2 + (wall ? 0.05 : 0.35), model.Name + " " + part.Name);
                                Assert.LessOrEqual(v.Y, box.Height + (wall ? 0.05 : pipe), model.Name + " " + part.Name);
                                Assert.GreaterOrEqual(v.Y, -0.35f, model.Name + " " + part.Name);
                            }
                        }
                    }
                }
            }
        }

        [Test]
        public void EveryChunk_KeepsToItsBudget_AndIsSound()
        {
            int most = 0, mostLight = 0;
            foreach (var (seed, x, z) in Chunks(2))
            {
                double minX = x - 128, minZ = z - 128, maxX = x + 128, maxZ = z + 128;
                var shacks = new List<LakeShack>();
                var holes = new List<LakeHole>();
                var poles = new List<LakePole>();
                var signs = new List<LakeSign>();
                var reeds = new List<LakeReeds>();
                LakeLayout.ShacksInRect(seed, minX, minZ, maxX, maxZ, shacks);
                LakeLayout.HolesInRect(seed, minX, minZ, maxX, maxZ, holes);
                LakeLayout.PolesInRect(seed, minX, minZ, maxX, maxZ, poles);
                LakeLayout.SignsInRect(seed, minX, minZ, maxX, maxZ, signs);
                LakeDressing.ReedsInRect(seed, minX, minZ, maxX, maxZ, reeds);
                foreach (bool light in new[] { false, true })
                {
                    ArtModel[] models =
                    {
                        LakeShackArt.Build(shacks, holes, x, z, Slope, light), LakeMarkArt.Build(poles, signs, x, z, Slope),
                        LakeMarkArt.BuildReeds(reeds, x, z, Slope, light), LakeIceArt.Build(seed, minX, minZ, maxX, maxZ, x, z, Slope, light)
                    };
                    int total = 0;
                    foreach (ArtModel model in models)
                    {
                        total += model.TriangleCount;
                        if (seed == Seeds[0]) ArtProbe.AssertSound(model);
                        foreach (ArtPart part in model.Parts) foreach (Vec3 v in part.Vertices) Assert.That(v.Y - Slope(v.X, v.Z), Is.InRange(-0.6f, 6f), model.Name + " " + part.Name);
                    }
                    if (light) mostLight = Math.Max(mostLight, total);
                    else most = Math.Max(most, total);
                }
            }
            // With the trees' share (TerrainGenerator.Lake.cs: 12,000, light 6,000) a chunk stays within 20,000 and 12,000
            TestContext.WriteLine($"most triangles on a chunk of the lake, trees aside: {most}, light {mostLight}");
            Assert.LessOrEqual(most, 8000);
            Assert.LessOrEqual(mostLight, 6000);
        }

        [Test]
        public void TheOverlay_RingsEveryThinPatch_AndLeavesItsMiddleDark()
        {
            const int seed = 42;
            double start = CourseMap.SectionStart(CourseSection.Lake, 0);
            var patches = new List<LakePatch>();
            LakeLayout.PatchesInRect(seed, -200, start, 200, start + CourseMap.LakeLength, patches);
            Assert.Greater(patches.Count, 10);
            foreach (LakePatch p in patches)
            {
                double ox = (p.MinX + p.MaxX) * 0.5, oz = (p.StartZ + p.EndZ) * 0.5;
                ArtModel ice = LakeIceArt.Build(seed, p.MinX - 8, p.StartZ - 8, p.MaxX + 8, p.EndZ + 8, ox, oz, (x, z) => 0f, true);
                ArtPart frost = ArtProbe.Part(ice, LakeIceArt.FrostPart);
                double overThin = 0;
                int thin = 0;
                for (double x = p.MinX + 2; x < p.MaxX; x += 4) for (double z = p.StartZ + 2; z < p.EndZ; z += 4) if (LakeLayout.ThinAt(seed, x, z)) thin++;
                for (int i = 0; i < frost.Vertices.Count; i += 3)
                {
                    Vec3 a = frost.Vertices[i], b = frost.Vertices[i + 1], c = frost.Vertices[i + 2], m = (a + b + c) * (1f / 3f);
                    if (LakeLayout.ThinAt(seed, ox + m.X, oz + m.Z)) overThin += 0.5 * Vec3.Cross(b - a, c - a).Length;
                }
                Assert.Greater(overThin, 20, "a rim to see");
                Assert.Less(overThin, 0.3 * 16 * thin, "and thin ice left to see within it");
            }
        }

        [Test]
        public void ThinIce_IsTheOneDarkThing()
        {
            float Bright(ArtColor c) => 0.21f * c.R + 0.72f * c.G + 0.07f * c.B;
            Assert.Greater(Bright(LakeIceArt.Thick), 3f * Bright(LakeIceArt.Thin));
        }

        [Test]
        public void PolesAndSigns_SayItWithTheirShapeToo()
        {
            foreach (LakePoleKind kind in Enum.GetValues(typeof(LakePoleKind)))
            {
                ArtModel pole = LakeMarkArt.Pole(kind);
                ArtProbe.AssertSound(pole);
                Assert.LessOrEqual(pole.TriangleCount, LakeMarkArt.MaxPoleTriangles);
                Assert.AreEqual(kind == LakePoleKind.Gate ? LakeMarkArt.GatePart : LakeMarkArt.ThinPart, pole.Parts[0].Name);
                Assert.IsFalse(pole.Parts[0].Emission.IsBlack, "seen at night");
            }
            // The same pole under both: a triangle's flag against a square's, both faces
            Assert.AreEqual(LakeMarkArt.Pole(LakePoleKind.Thin).TriangleCount + 2, LakeMarkArt.Pole(LakePoleKind.Gate).TriangleCount);

            foreach (LakeSignKind kind in Enum.GetValues(typeof(LakeSignKind)))
            {
                ArtModel sign = LakeMarkArt.Sign(kind);
                ArtProbe.AssertSound(sign);
                Assert.IsTrue(PropArt.CanWrite(LakeMarkArt.Words(kind)), LakeMarkArt.Words(kind));
                Assert.LessOrEqual(sign.TriangleCount, 280);
                Assert.IsFalse(ArtProbe.Part(sign, LakeMarkArt.FacePart).Emission.IsBlack);
                float half = LakeMarkArt.SignWidth(kind) / 2;
                foreach (Vec3 v in ArtProbe.Part(sign, LakeMarkArt.InkPart).Vertices) Assert.Less(Math.Abs(v.X), half - 0.1f, "the words are on the board");
                Assert.AreEqual(kind == LakeSignKind.KeepSpeed, sign.Parts.Exists(p => p.Name == LakeMarkArt.GatePart));
            }
            Assert.AreEqual("THIN ICE AHEAD", LakeMarkArt.Words(LakeSignKind.Ahead));
            Assert.AreEqual("KEEP YOUR SPEED", LakeMarkArt.Words(LakeSignKind.KeepSpeed));
        }

        [Test]
        public void ReedsAndWater_AreSound_AndSmall()
        {
            for (int i = 0; i < LakeMarkArt.ReedVariants; i++)
            {
                ArtProbe.AssertSound(LakeMarkArt.Reeds(i));
                Assert.LessOrEqual(LakeMarkArt.Reeds(i).TriangleCount, LakeMarkArt.MaxReedTriangles);
            }
            foreach (bool flag in new[] { false, true })
            {
                ArtProbe.AssertSound(LakeShackArt.Hole(flag));
                Assert.LessOrEqual(LakeShackArt.Hole(flag).TriangleCount, LakeShackArt.MaxHoleTriangles);
            }
            var water = new List<ArtModel> { LakeWaterArt.Hole(), LakeWaterArt.Splash(), LakeWaterArt.Ripple() };
            for (int i = 0; i < LakeWaterArt.StarVariants; i++) water.Add(LakeWaterArt.Star(i));
            for (int i = 0; i < LakeWaterArt.FloeVariants; i++) water.Add(LakeWaterArt.Floe(i));
            foreach (ArtModel model in water)
            {
                ArtProbe.AssertSound(model);
                Assert.LessOrEqual(model.TriangleCount, 200, model.Name);
            }
        }
    }
}
