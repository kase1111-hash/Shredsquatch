using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using Shredsquatch.Terrain;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// The base noise settling round the Alpine Lodges, the frozen lakes, the light shows and the resorts, on the terrain generator itself with the game
    /// scene's numbers and Unity's own noise: the lodge's floor is the plane of its grade, the way in
    /// and out always falls, and everywhere else the ground is what it was.
    /// </summary>
    [TestFixture]
    public class LodgeNoiseTests
    {
        private const float HeightMultiplier = 50f;

        private GameObject _object;
        private TerrainGenerator _terrain;

        [SetUp]
        public void SetUp()
        {
            _object = new GameObject("TerrainGenerator");
            _terrain = _object.AddComponent<TerrainGenerator>();
            Set("_chunkSize", 256f);
            Set("_chunkResolution", 65);
            Set("_heightMultiplier", HeightMultiplier);
            Set("_heightCurve", AnimationCurve.Linear(0f, 0f, 1f, 1f));
            Set("_noiseScale", 200f);
            Set("_octaves", 4);
            Set("_persistence", 0.5f);
            Set("_lacunarity", 2f);
            _terrain.SetSeed(42);
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_object);
        }

        private void Set(string field, object value)
        {
            FieldInfo info = typeof(TerrainGenerator).GetField(field, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(info, field);
            info.SetValue(_terrain, value);
        }

        // The ground less every shape the features add: the base noise on the base slope
        private double Plain(float x, double z)
        {
            return _terrain.ModelledGroundHeight(x, (float)z) - TerrainFeatures.HeightOffset(42, _terrain.Features, x, (float)z);
        }

        [Test]
        public void TheLodgesFloor_IsThePlaneOfItsGrade()
        {
            double start = CourseMap.SectionStart(CourseSection.Lodge, 0), end = CourseMap.SectionEnd(CourseSection.Lodge, 0);
            for (double z = start; z < end; z += 24)
            {
                for (float x = -256f; x <= 256f; x += 32f)
                {
                    Assert.AreEqual(0.5 * HeightMultiplier - CourseMap.Drop((float)z), Plain(x, z), 0.002, $"({x}, {z})");
                }
            }
        }

        [Test]
        public void TheWayInAndOut_OfEveryLodge_Falls()
        {
            double gentlest = double.MaxValue;
            for (int cycle = 0; cycle < 10; cycle++)
            {
                double start = CourseMap.SectionStart(CourseSection.Lodge, cycle), end = CourseMap.SectionEnd(CourseSection.Lodge, cycle);
                for (float x = -256f; x <= 256f; x += 16f)
                {
                    // The noise settles over the first metres of the trick park above, and comes back below
                    double park = CourseMap.SectionStart(CourseSection.TrickPark, cycle);
                    foreach (var (from, over) in new[] { (park, CourseMap.ParkNoiseFade), (start - CourseMap.NoiseFade, CourseMap.NoiseFade), (end, CourseMap.NoiseFade) })
                    {
                        double to = from + over;
                        double grade = (Plain(x, from) + CourseMap.LodgeValley(x, from) - Plain(x, to) - CourseMap.LodgeValley(x, to)) / over;
                        gentlest = System.Math.Min(gentlest, grade);
                        Assert.GreaterOrEqual(grade, 0.04, $"lodge {cycle}, x {x}, from z {from}");
                    }
                }
            }
            TestContext.WriteLine($"the gentlest way in or out of lodges 0 to 9 falls {gentlest:F3} a metre");
        }

        [Test]
        public void TheFrozenLake_IsThePlaneOfItsGrade_FromBankToBank()
        {
            for (int cycle = 0; cycle < 3; cycle++)
            {
                double start = CourseMap.SectionStart(CourseSection.Lake, cycle);
                for (double v = 0; v <= CourseMap.LakeLength; v += 40)
                {
                    double level = Plain(0f, start + v);
                    for (float x = -256f; x <= 256f; x += 32f)
                    {
                        Assert.AreEqual(level, Plain(x, start + v), 0.002, $"lake {cycle} ({x}, {v}): no hollow or hill under it");
                    }
                }
                Assert.AreEqual(0.04 * 1040, Plain(0f, start + 120) - Plain(0f, start + 1160), 0.01, "and it falls 4 m in a hundred");
            }
        }

        [Test]
        public void TheWayDownToEveryLake_AndOffIt_Falls()
        {
            for (int cycle = 0; cycle < 10; cycle++)
            {
                double start = CourseMap.SectionStart(CourseSection.Lake, cycle), end = CourseMap.SectionEnd(CourseSection.Lake, cycle);
                for (float x = -256f; x <= 256f; x += 16f)
                {
                    double above = (Plain(x, start - CourseMap.LakeNoiseFade) - Plain(x, start)) / CourseMap.LakeNoiseFade;
                    double below = (Plain(x, end) - Plain(x, end + CourseMap.NoiseFade)) / CourseMap.NoiseFade;
                    Assert.GreaterOrEqual(above, 0.08, $"lake {cycle}, x {x}: down to the near bank");
                    Assert.GreaterOrEqual(below, 0.08, $"lake {cycle}, x {x}: on into the couloir");
                }
            }
        }

        [Test]
        public void TheLightShowAndTheResort_FallAllTheWayDown()
        {
            // 0.04 a metre still starts a stopped rider, and both are rested in
            for (int cycle = 0; cycle < 10; cycle++)
            {
                foreach (CourseSection section in new[] { CourseSection.LightShow, CourseSection.Resort })
                {
                    double from = CourseMap.SectionStart(section, cycle), end = CourseMap.SectionEnd(section, cycle);
                    if (section == CourseSection.LightShow) from -= CourseMap.LightShowNoiseAbove;
                    for (float x = -256f; x <= 256f; x += 32f)
                    {
                        double last = Plain(x, from);
                        for (double z = from + 16; z <= end; z += 16)
                        {
                            double next = Plain(x, z);
                            Assert.GreaterOrEqual((last - next) / 16, 0.04, $"{section} {cycle}, x {x}, to z {z}");
                            last = next;
                        }
                    }
                }
            }
        }

        [Test]
        public void TheRestOfTheMountain_KeepsItsNoise()
        {
            // With the sections switched off the noise never settles: elsewhere the two agree to the bit
            var with = new float[400];
            for (int i = 0; i < with.Length; i++) with[i] = _terrain.ModelledGroundHeight(i * 1.7f - 300f, i * 22f);
            _terrain.Features.Sections = false;
            for (int i = 0; i < with.Length; i++)
            {
                Assert.AreEqual(_terrain.ModelledGroundHeight(i * 1.7f - 300f, i * 22f), with[i], 0f, "z " + i * 22f);
            }
        }
    }
}
