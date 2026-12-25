using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Shredsquatch.Art;
using Shredsquatch.Terrain;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// The trick park's look and what a chunk of it costs: at most 20,000 triangles (12,000 in the
    /// Light look), 16 draws and 240 colliders, every number of it sound, its signs in letters the block
    /// font has.
    /// </summary>
    [TestFixture]
    public class TrickParkArtTests
    {
        [Test]
        public void EveryChunk_KeepsToItsBudget([Values(false, true)] bool light)
        {
            var scene = new TrickParkScene(42);
            int most = 0, draws = 0, colliders = 0, built = 0;
            foreach (var (cx, cz) in TrickParkScene.Chunks())
            {
                List<TrickParkItem> items = scene.InChunk(cx, cz);
                if (items.Count == 0) continue;
                built++;
                TrickParkArt.Build(items, cx * TrickParkScene.Chunk, cz * TrickParkScene.Chunk, scene.Snow, light, out ArtModel solids, out ArtModel flat);
                int triangles = solids.TriangleCount + flat.TriangleCount;
                int parts = solids.Parts.Concat(flat.Parts).Count(p => p.TriangleCount > 0);
                int pieces = TrickParkShapes.MeshColliders + items.Sum(i => TrickParkShapes.Colliders(i));
                TestContext.WriteLine($"chunk ({cx}, {cz}){(light ? " light" : "")}: {items.Count} items, {triangles} triangles, {parts} draws, {pieces} colliders");
                Assert.LessOrEqual(triangles, light ? TrickParkArt.LightMaxTriangles : TrickParkArt.MaxTriangles);
                Assert.LessOrEqual(parts, TrickParkArt.MaxParts);
                Assert.LessOrEqual(pieces, 240);
                most = Math.Max(most, triangles);
                draws = Math.Max(draws, parts);
                colliders = Math.Max(colliders, pieces);

                foreach (ArtPart part in solids.Parts.Concat(flat.Parts))
                {
                    Assert.Less(part.TriangleCount, 21845, part.Name);
                    Assert.LessOrEqual(Math.Max(part.Emission.R, Math.Max(part.Emission.G, part.Emission.B)), 1f, part.Name);
                    Assert.AreEqual(part.Vertices.Count, part.Normals.Count, part.Name);
                    foreach (Vec3 v in part.Vertices)
                    {
                        Assert.IsFalse(float.IsNaN(v.X + v.Y + v.Z) || float.IsInfinity(v.X + v.Y + v.Z), part.Name);
                        Assert.Less(Math.Abs(v.X), 200f, part.Name + ": beside its own chunk");
                        Assert.Less(Math.Abs(v.Z), 200f, part.Name + ": beside its own chunk");
                    }
                }
            }
            Assert.GreaterOrEqual(built, 12);
            TestContext.WriteLine($"most of any chunk{(light ? " light" : "")}: {most} triangles, {draws} draws, {colliders} colliders");
        }

        [Test]
        public void ASteppedBuild_IsTheWholeOne()
        {
            var scene = new TrickParkScene(42);
            int row = CourseRows.First(CourseSection.TrickPark) + 1;
            List<TrickParkItem> items = scene.InChunk(0, row);
            double oz = row * TrickParkScene.Chunk;
            var build = new TrickParkArt.ChunkBuild(items, 0, oz, scene.Snow, false);
            int steps = 0;
            while (!build.Done && steps < 100)
            {
                Assert.IsNull(build.Solids);
                build.Step();
                steps++;
            }
            Assert.AreEqual((items.Count + TrickParkArt.ChunkBuild.ItemsPerStep - 1) / TrickParkArt.ChunkBuild.ItemsPerStep, steps);
            TrickParkArt.Build(items, 0, oz, scene.Snow, false, out ArtModel solids, out ArtModel flat);
            Assert.AreEqual(solids.TriangleCount, build.Solids.TriangleCount);
            Assert.AreEqual(flat.TriangleCount, build.Flat.TriangleCount);
            Assert.AreEqual(TrickParkArt.SolidsName, build.Solids.Name);
            Assert.IsNotNull(build.Flat.Parts.SingleOrDefault(p => p.Name == TrickParkArt.BandPart), "the lime takeoff bands");

            // The three lines' colours and the white are one sheet, so one draw in each model
            foreach (ArtModel model in new[] { build.Solids, build.Flat })
            {
                Assert.AreEqual(1, model.Parts.Count(p => p.Spray == SprayKind.Park), model.Name);
                foreach (ArtPart part in model.Parts)
                {
                    if (part.Spray == SprayKind.Park) continue;
                    Assert.IsFalse(TrickParkArt.LineColours.Any(c => c.Equals(part.Color)), part.Name + " has a line's colour to itself");
                }
            }
        }

        [Test]
        public void TheSigns_CanBeWritten()
        {
            foreach (string text in TrickParkArt.GateWords.Append(TrickParkArt.ArchWord).Append(TrickParkArt.StumpWord).Append(TrickParkLayout.ParkName))
            {
                foreach (char c in text)
                {
                    if (c == ' ') continue;
                    var one = new ModelBuilder("letter").Paint("ink", TrickParkArt.White);
                    PropArt.BlockText(one, c.ToString(), 1f, 0f);
                    Assert.Greater(one.Build().TriangleCount, 0, $"'{c}' of {text}");
                }
            }
        }

        [Test]
        public void EveryKind_IsDrawn_AndSoIsTheBarrel()
        {
            var scene = new TrickParkScene(42);
            foreach (TrickParkItem item in scene.Lane())
            {
                TrickParkArt.Build(new[] { item }, item.X, item.Z, scene.Snow, true, out ArtModel solids, out ArtModel flat);
                int triangles = solids.TriangleCount + flat.TriangleCount;
                if (item.Kind == TrickParkItemKind.Bonk) Assert.AreEqual(0, triangles, "a barrel is an object of its own");
                else Assert.Greater(triangles, 0, item.Kind.ToString());
                if (item.Kind != TrickParkItemKind.Stump) continue;

                // As tall and as broad as its solid says, and in the snow
                float high = solids.Parts.SelectMany(p => p.Vertices).Max(p => p.Y), low = solids.Parts.SelectMany(p => p.Vertices).Min(p => p.Y);
                float snow = scene.Snow(item.X, item.Z);
                Assert.AreEqual(item.Height, high - snow, 0.25);
                Assert.Less(low, snow - 0.4f);
                Assert.Less(triangles, 80);
            }
            ArtModel barrel = TrickParkArt.Barrel();
            Assert.LessOrEqual(barrel.Parts.Count, 2);
            Assert.Less(barrel.TriangleCount, 150);
        }

        [Test]
        public void TheThreeLines_HaveTheirOwnColours()
        {
            ArtColor[] c = TrickParkArt.LineColours;
            Assert.AreEqual(Enum.GetValues(typeof(TrickParkLine)).Length, c.Length);
            Assert.AreEqual(c.Length, TrickParkArt.GateWords.Length);
            for (int i = 0; i < c.Length; i++)
            {
                for (int j = i + 1; j < c.Length; j++)
                {
                    Assert.Greater(Math.Abs(c[i].R - c[j].R) + Math.Abs(c[i].G - c[j].G) + Math.Abs(c[i].B - c[j].B), 0.6f);
                }
            }
        }
    }
}
