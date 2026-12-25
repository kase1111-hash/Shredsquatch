using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Shredsquatch.Art;
using Shredsquatch.Terrain;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// The takeoffs' sprayed lime: a picture that looks sprayed (uneven, ragged, specks round it) and still covers
    /// enough to be seen from far, and every takeoff's art laid out in it.
    /// </summary>
    [TestFixture]
    public class SprayPaintTests
    {
        private static readonly byte[] Picture = SprayPaint.Build();

        private static float Cover(int x, int y) => Picture[4 * (y * SprayPaint.Width + x) + 3] / 255f;

        // The mean cover of a rectangle of the picture, in shares of it
        private static float Mean(float u0, float u1, float v0, float v1)
        {
            double sum = 0;
            int count = 0;
            for (int y = (int)(v0 * SprayPaint.Height); y < (int)(v1 * SprayPaint.Height); y++)
            {
                for (int x = (int)(u0 * SprayPaint.Width); x < (int)(u1 * SprayPaint.Width); x++)
                {
                    sum += Cover(x, y);
                    count++;
                }
            }
            return (float)(sum / count);
        }

        [Test]
        public void ThePicture_IsTheSameEveryTime()
        {
            Assert.AreEqual(SprayPaint.Width * SprayPaint.Height * 4, Picture.Length);
            CollectionAssert.AreEqual(Picture, SprayPaint.Build());
        }

        [Test]
        public void ThePaint_CoversTheBand_ButNotEvenly()
        {
            float inside = Mean(0.12f, 0.88f, 0.02f, 0.8f * SprayPaint.Proper);
            TestContext.WriteLine($"mean cover {inside:F3}");
            Assert.That(inside, Is.InRange(0.78f, 0.90f), "seen from far as the place to jump, and what is under it shines through");

            int thin = 0, thick = 0, all = 0;
            for (int y = 3; y < 0.75f * SprayPaint.Proper * SprayPaint.Height; y++)
            {
                for (int x = SprayPaint.Width / 6; x < SprayPaint.Width * 5 / 6; x++)
                {
                    all++;
                    if (Cover(x, y) < 0.76f) thin++;
                    if (Cover(x, y) > 0.92f) thick++;
                }
            }
            Assert.Greater(thin, 0.05 * all, "thin places");
            Assert.Greater(thick, 0.15 * all, "and thick ones");
        }

        [Test]
        public void ThePaint_RunsOffTheLip_AndEndsRaggedEverywhereElse()
        {
            Assert.Greater(Mean(0.15f, 0.85f, 0f, 0.05f), 0.75f, "right up to the lip's stripe");
            for (int x = 0; x < SprayPaint.Width; x++) Assert.AreEqual(0f, Cover(x, SprayPaint.Height - 1), "clear at the uphill rim");
            for (int y = 0; y < SprayPaint.Height; y++)
            {
                Assert.AreEqual(0f, Cover(0, y), "clear at the left rim");
                Assert.AreEqual(0f, Cover(SprayPaint.Width - 1, y), "clear at the right rim");
            }

            // Where each row's paint starts is somewhere else from pass to pass
            var starts = new List<int>();
            for (int y = 4; y < 0.8f * SprayPaint.Proper * SprayPaint.Height; y++)
            {
                int x = 0;
                while (x < SprayPaint.Width && Cover(x, y) < 0.5f) x++;
                Assert.Less(x, SprayPaint.Width / 3, "no row without paint");
                starts.Add(x);
            }
            Assert.Greater(starts.Max() - starts.Min(), 8, "no straight edge");
        }

        [Test]
        public void Overspray_LiesPastTheBand_AsSpecks()
        {
            int from = (int)(1.04f * SprayPaint.Proper * SprayPaint.Height), specks = 0, all = 0;
            for (int y = from; y < SprayPaint.Height; y++)
            {
                for (int x = 0; x < SprayPaint.Width; x++)
                {
                    all++;
                    if (Cover(x, y) > 0.2f) specks++;
                }
            }
            Assert.Greater(specks, 20);
            Assert.Less(specks, 0.35 * all, "specks, not another coat");
        }

        [Test]
        public void ThePaint_IsGrey_AndALittleDeeperWhereTwoPassesMeet()
        {
            int low = 255, high = 0;
            for (int i = 0; i < Picture.Length; i += 4)
            {
                Assert.AreEqual(Picture[i], Picture[i + 1], "the colour is the material's");
                Assert.AreEqual(Picture[i], Picture[i + 2], "the colour is the material's");
                low = Math.Min(low, Picture[i]);
                high = Math.Max(high, Picture[i]);
            }
            Assert.That(low, Is.InRange(200, 242), "darker, never dirty");
            Assert.Greater(high, 245);
        }

        [Test]
        public void PiecesOfALongBand_MeetInTheSamePaint([Values(1, 2, 3, 8)] int many)
        {
            float before = 0f;
            for (int k = 0; k < many; k++)
            {
                SprayPaint.Along(k, many, out float from, out float to);
                Assert.That(from, Is.InRange(0f, 1f));
                Assert.That(to, Is.InRange(0f, 1f));
                Assert.Greater(Math.Abs(to - from), 0.6f);
                if (k > 0) Assert.AreEqual(before, from, 1e-5f, "piece " + k + " starts where the last one ended");
                before = to;
                if (k > 0) Assert.That(from, Is.InRange(0.1f, 0.9f), "no pass ends in the middle of the band");
            }
            SprayPaint.Along(0, many, out float first, out _);
            Assert.AreEqual(0f, first, "the whole starts at an edge");
            Assert.IsTrue(before == 0f || before == 1f, "and ends at one");
        }

        // Every takeoff on the mountain whose lime is part of its own art
        private static IEnumerable<ArtModel> Takeoffs(bool light)
        {
            const int seed = 42;
            var park = new TrickParkScene(seed);
            foreach (var (cx, cz) in TrickParkScene.Chunks())
            {
                List<TrickParkItem> items = park.InChunk(cx, cz);
                if (items.Count == 0) continue;
                TrickParkArt.Build(items, cx * TrickParkScene.Chunk, cz * TrickParkScene.Chunk, park.Snow, light, out ArtModel solids, out ArtModel flat);
                yield return solids;
                yield return flat;
            }

            double boulders = CourseMap.SectionStart(CourseSection.Boulders, 0), town = CourseMap.SectionStart(CourseSection.Town, 0);
            var ramps = new List<BoulderRamp>();
            BoulderFieldLayout.RampsInRect(seed, park.Settings, -200, boulders, 200, boulders + CourseMap.BouldersLength, ramps);
            var b = new ModelBuilder("Ramps");
            foreach (BoulderRamp ramp in ramps) BoulderRampArt.Add(b, in ramp, 0, boulders, (x, z) => 0f, light);
            yield return b.Build();

            // A car's ramp, in the chunk it stands in
            var cars = new List<TownItem>();
            TownLayout.ItemsInRect(seed, -200, town, 200, town + 1500, cars);
            TownItem car = cars.First(i => i.Kind == TownItemKind.ParkedCar && i.Ramp);
            double ox = Math.Round(car.X / 256) * 256, oz = Math.Round(car.Z / 256) * 256;
            var here = new List<TownItem>();
            TownLayout.ItemsInRect(seed, ox - 128, oz - 128, ox + 128, oz + 128, here);
            TownArt.BuildChunk(seed, here, ox, oz, (x, z) => 0f, light, out ArtModel houses, out ArtModel street, out _);
            yield return houses;
            yield return street;

            var scene = new CliffScene(seed);
            BigRide canyon = CanyonShapeTests.Canyons(seed, 1).First();
            yield return CanyonRider.Build(in canyon, scene.Snow, canyon.Z - 60, canyon.End + 60, light).Model;
        }

        [Test]
        public void EverySprayedPart_LiesInItsPicture([Values(false, true)] bool light)
        {
            var sprayed = new HashSet<string>();
            foreach (ArtModel model in Takeoffs(light))
            {
                Assert.LessOrEqual(model.Parts.Count(p => p.Spray == SprayKind.Coat && p.TriangleCount > 0), 1, model.Name + ": the lime is one draw");
                foreach (ArtPart part in model.Parts)
                {
                    // What still wears the lime as a flat colour is cloth, not a band
                    if (part.Spray == SprayKind.None || part.TriangleCount == 0) continue;
                    sprayed.Add(part.Name);
                    Assert.AreEqual(part.Vertices.Count, part.Uvs.Count, part.Name);
                    foreach (Vec2 uv in part.Uvs)
                    {
                        Assert.That(uv.Y, Is.InRange(0f, 1f), part.Name);
                        if (part.Spray == SprayKind.Coat) Assert.That(uv.X, Is.InRange(0f, 1f), part.Name);
                    }
                    if (part.Spray != SprayKind.Coat) continue;
                    Assert.Greater(part.Uvs.Max(uv => uv.X) - part.Uvs.Min(uv => uv.X), 0.6f, part.Name + ": all across");
                    Assert.Greater(part.Uvs.Max(uv => uv.Y) - part.Uvs.Min(uv => uv.Y), 0.7f, part.Name + ": and all along");
                }
            }
            CollectionAssert.IsSubsetOf(new[] { TrickParkArt.BandPart, TrickParkArt.PaintPart, BoulderRampArt.BandPart, TownArt.BandPart, CanyonArt.LimePart }, sprayed);
        }
    }
}
