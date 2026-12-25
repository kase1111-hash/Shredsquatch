using System;
using System.Collections.Generic;
using NUnit.Framework;
using Shredsquatch.Art;
using Shredsquatch.Terrain;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// The small plants as the art builds them: sound little models as tall and as wide as the layout says, each with a
    /// colour that shows on snow; a chunk's in at most six parts (five on the light tier) inside its budget, the trunks never the ones
    /// left out; and the board that runs through one is told so once.
    /// </summary>
    [TestFixture]
    public class PlantArtTests
    {
        private static float Ground(float x, float z) => -0.23f * z + 1.5f * MathF.Sin(x * 0.05f);

        private static IEnumerable<(PlantLayout.Kind kind, int variant)> All()
        {
            foreach (PlantLayout.Kind kind in Enum.GetValues(typeof(PlantLayout.Kind)))
            {
                for (int v = 0; v < PlantLayout.Variants; v++) yield return (kind, v);
            }
        }

        private static void AssertSound(ArtModel model)
        {
            foreach (ArtPart part in model.Parts)
            {
                string where = model.Name + "/" + part.Name;
                Assert.AreEqual(part.Vertices.Count, part.Normals.Count, where);
                Assert.IsTrue(part.Emission.IsBlack, where + " glows");
                for (int i = 0; i < part.Vertices.Count; i += 3)
                {
                    Vec3 face = Vec3.Cross(part.Vertices[i + 1] - part.Vertices[i], part.Vertices[i + 2] - part.Vertices[i]);
                    Assert.Greater(face.Length, 0f, where + " has a degenerate triangle");
                    Assert.AreEqual(1f, part.Normals[i].Length, 0.001f, where);
                    Assert.Greater(Vec3.Dot(face.Normalized(), part.Normals[i]), 0.98f, where + " winding");
                }
            }
        }

        private static List<PlantLayout.Plant> Many(int count)
        {
            var plants = new List<PlantLayout.Plant>();
            for (int i = 0; i < count; i++)
            {
                plants.Add(new PlantLayout.Plant
                {
                    X = 1000 + i % 15 * 16 - 120, Z = 5000 + i / 15 * 16 - 120, Kind = (PlantLayout.Kind)(i % PlantLayout.KindCount),
                    Variant = i % 3, Scale = 0.75f + 0.05f * (i % 11), Yaw = i * 37 % 360, Keep = i * 7919 % 1000 / 1000f
                });
            }
            return plants;
        }

        [Test]
        public void EveryPlant_IsSound_AndTheSizeTheLayoutSays()
        {
            foreach ((PlantLayout.Kind kind, int v) in All())
            {
                ArtModel model = PlantArt.Model(kind, v);
                AssertSound(model);
                Assert.That(model.TriangleCount, Is.InRange(20, 95), model.Name);
                Assert.LessOrEqual(model.Parts.Count, 4, model.Name);

                Assert.IsTrue(model.Bounds(out Vec3 min, out Vec3 max));
                Assert.AreEqual(PlantLayout.Height(kind, v), max.Y, 0.12f * PlantLayout.Height(kind, v), model.Name + " height");
                Assert.Less(min.Y, -0.04f, model.Name + " shows a gap on a slope");
                foreach (ArtPart part in model.Parts)
                {
                    foreach (Vec3 p in part.Vertices)
                    {
                        Assert.LessOrEqual(MathF.Sqrt(p.X * p.X + p.Z * p.Z), (float)PlantLayout.Reach(kind), model.Name + " reach");
                    }
                }
                Assert.AreSame(model, PlantArt.Model(kind, v + PlantLayout.Variants));
            }
        }

        // The brown, red, green, straw and heather against snow, by the least of their channels: warm or dark, never pale
        [Test]
        public void EveryPlant_ShowsOnSnow()
        {
            foreach ((PlantLayout.Kind kind, int v) in All())
            {
                float coloured = 0;
                foreach (ArtPart part in PlantArt.Model(kind, v).Parts)
                {
                    if (part.Name == GroundScatter.SnowPart) continue;
                    Assert.Less(Math.Min(part.Color.R, Math.Min(part.Color.G, part.Color.B)), 0.35f, part.Name);
                    for (int i = 0; i < part.Vertices.Count; i += 3)
                    {
                        coloured += 0.5f * Vec3.Cross(part.Vertices[i + 1] - part.Vertices[i], part.Vertices[i + 2] - part.Vertices[i]).Length;
                    }
                }
                Assert.Greater(coloured, kind == PlantLayout.Kind.SnowShrub ? 0.05f : 0.12f, kind + " is all white");
            }
        }

        [Test]
        public void AChunk_KeepsItsBudget_AndItsTrunks()
        {
            List<PlantLayout.Plant> plants = Many(220);
            for (int i = 0; i < plants.Count; i++)
            {
                PlantLayout.Plant p = plants[i];
                if (!p.Solid) continue;
                p.Keep = 3f;
                plants[i] = p;
            }
            int solid = plants.FindAll(p => p.Solid).Count;
            Assert.Greater(solid, 0);

            PlantArt.ChunkPlants full = PlantArt.Build(plants, 1000, 5000, Ground);
            PlantArt.ChunkPlants light = PlantArt.Build(plants, 1000, 5000, Ground, PlantArt.LightTriangles, true);
            Assert.AreEqual(6, full.Model.Parts.Count);
            Assert.AreEqual(5, light.Model.Parts.Count);
            Assert.That(full.Model.TriangleCount, Is.InRange(PlantArt.MaxTriangles - 100, PlantArt.MaxTriangles));
            Assert.That(light.Model.TriangleCount, Is.InRange(PlantArt.LightTriangles - 100, PlantArt.LightTriangles));
            Assert.AreEqual(plants.Count, full.Drawn.Count + full.LeftOut);
            Assert.AreEqual(solid, full.Trunks.Count);
            Assert.AreEqual(solid, light.Trunks.Count, "a phone's mountain has the same trunks to hit");
            AssertSound(full.Model);

            foreach (ForestArt.Trunk trunk in full.Trunks)
            {
                Assert.AreEqual(Ground(trunk.X, trunk.Z) + trunk.Height * 0.5f, trunk.Y, 0.001f);
                Assert.That(trunk.Height, Is.InRange(1f, 1.5f));
            }
        }

        [Test]
        public void NoPlants_IsAnEmptyModel()
        {
            Assert.AreEqual(0, PlantArt.Build(null, 0, 0, Ground).Model.TriangleCount);
            Assert.AreEqual(0, PlantArt.Build(new List<PlantLayout.Plant>(), 0, 0, Ground).Model.TriangleCount);
        }

        [Test]
        public void ABoard_BrushesAPlantOnce_AndOnlyWhenItRunsThroughIt()
        {
            var plants = new List<PlantLayout.Plant>
            {
                new PlantLayout.Plant { X = 1010, Z = 5010, Kind = PlantLayout.Kind.Grass, Scale = 1f },
                new PlantLayout.Plant { X = 900, Z = 4900, Kind = PlantLayout.Kind.Holly, Scale = 1f }
            };
            var spots = new PlantSpots(plants, 1000, 5000, 256f, (x, z) => 3f);
            Assert.AreEqual(2, spots.Count);

            // Straight through between two frames, though neither of them is in it
            int hit = spots.Through(10, 8, 10, 3, 12, 0f, out float x, out float y, out float z);
            Assert.GreaterOrEqual(hit, 0);
            Assert.AreEqual(10f, x, 0.001f);
            Assert.AreEqual(3f, y, 0.001f);
            Assert.AreEqual(10f, z, 0.001f);
            Assert.AreEqual(-1, spots.Through(10, 12, 10, 3, 10, 0.2f, out _, out _, out _), "it rustled just now");
            Assert.AreEqual(hit, spots.Through(10, 8, 10, 3, 12, 5f, out _, out _, out _));

            Assert.AreEqual(-1, spots.Through(12, 8, 12, 3, 12, 10f, out _, out _, out _), "past it");
            Assert.AreEqual(-1, spots.Through(10, 8, 10, 4.5f, 12, 10f, out _, out _, out _), "over it");
            Assert.AreEqual(-1, spots.Through(-150, 0, -150, 3, 1, 10f, out _, out _, out _), "on another chunk");
            Assert.GreaterOrEqual(spots.Through(-101, -100, -99, 3, -100, 10f, out _, out _, out _), 0);
        }
    }
}
