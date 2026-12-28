using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Shredsquatch.Terrain;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// The small plants' places: the same whoever asks and in whatever order; in patches that stay inside their cells;
    /// off the runs, the ice, the start lane, a tunnel's clear line, the moguls' crests and whatever is reserved; a row for every section
    /// and nothing in the built-up ones; enough of them where the snow is empty; one trunk to a patch at most.
    /// </summary>
    [TestFixture]
    public class PlantLayoutTests
    {
        private const double Chunk = 256;
        private static readonly int[] Seeds = { 1, 42, 2026 };
        private static readonly TerrainFeatureSettings On = new TerrainFeatureSettings();

        // Groves and glades as wide as the game's
        private static double Cover(double x, double z) => Math.Max(0.08, Math.Min(1, 0.5 + Math.Sin(x / 60) * Math.Cos(z / 70)));

        private static List<PlantLayout.Plant> Plan(int seed, int cx, int cz, Func<double, double, bool> blocked)
        {
            var output = new List<PlantLayout.Plant>();
            PlantLayout.Plan(seed, On, (cx - 0.5) * Chunk, (cz - 0.5) * Chunk, (cx + 0.5) * Chunk, (cz + 0.5) * Chunk, Cover, blocked, output);
            return output;
        }

        private static List<PlantLayout.Plant> Plan(int seed, int cx, int cz)
        {
            return Plan(seed, cx, cz, (x, z) => PlantLayout.Reserved(seed, On, x, z));
        }

        private static int Row(CourseSection section, double along = 0.5, int cycle = 0)
        {
            double start = CourseMap.SectionStart(section, cycle), end = CourseMap.SectionEnd(section, cycle);
            return (int)Math.Round((start + (end - start) * along) / Chunk);
        }

        [Test]
        public void EverySection_HasItsRow_AndTheBuiltUpOnesGrowNothing()
        {
            Assert.AreEqual(Enum.GetValues(typeof(CourseSection)).Length, PlantLayout.SectionRows);
            var bare = new[] { CourseSection.Town, CourseSection.Lodge, CourseSection.Couloir, CourseSection.Resort, CourseSection.LightShow };
            foreach (CourseSection section in Enum.GetValues(typeof(CourseSection)))
            {
                Assert.That(PlantLayout.Chance(section), Is.InRange(0.0, 1.0), section.ToString());
                Assert.AreEqual(bare.Contains(section), PlantLayout.Chance(section) == 0, section.ToString());
            }
        }

        [Test]
        public void TheBuiltUpSections_HoldNotOnePlant()
        {
            foreach (int seed in Seeds)
            {
                for (int cz = 0; cz < 120; cz++)
                {
                    foreach (PlantLayout.Plant p in Plan(seed, cz % 3 - 1, cz, null))
                    {
                        Assert.Greater(PlantLayout.Chance(CourseMap.SectionAt(p.Z)), 0, $"{p.Kind} at z {p.Z:F0}");
                    }
                }
            }
        }

        [Test]
        public void EveryKind_GrowsSomewhere_AndTheMogulsHaveNoTrunks()
        {
            var seen = new HashSet<PlantLayout.Kind>();
            for (int cz = 0; cz < 90; cz++) foreach (PlantLayout.Plant p in Plan(42, 0, cz)) seen.Add(p.Kind);
            Assert.AreEqual(PlantLayout.KindCount, Enum.GetValues(typeof(PlantLayout.Kind)).Length);
            CollectionAssert.AreEquivalent(Enum.GetValues(typeof(PlantLayout.Kind)), seen);

            Assert.IsFalse(PlantLayout.Grows(PlantLayout.Kind.DwarfPine, PlantLayout.Ground.Moguls));
            Assert.IsFalse(PlantLayout.Grows(PlantLayout.Kind.DwarfPine, PlantLayout.Ground.Boulders));
            Assert.IsFalse(PlantLayout.Grows(PlantLayout.Kind.DwarfPine, PlantLayout.Ground.TreeLine));
            Assert.IsTrue(PlantLayout.Grows(PlantLayout.Kind.Cattails, PlantLayout.Ground.Water));
        }

        [Test]
        public void TheSamePlants_WhoeverAsks_AndHoweverTheGroundIsCut()
        {
            foreach (int seed in Seeds)
            {
                List<PlantLayout.Plant> once = Plan(seed, 1, 6);
                Plan(seed, 4, 30);
                List<PlantLayout.Plant> again = Plan(seed, 1, 6);
                Assert.Greater(once.Count, 20);
                CollectionAssert.AreEqual(once, again);

                // The chunk's four quarters, last one first, hold exactly the same plants
                var quarters = new List<PlantLayout.Plant>();
                for (int q = 3; q >= 0; q--)
                {
                    double x = 0.5 * Chunk + q % 2 * 128, z = 5.5 * Chunk + q / 2 * 128;
                    PlantLayout.Plan(seed, On, x, z, x + 128, z + 128, Cover, (a, b) => PlantLayout.Reserved(seed, On, a, b), quarters);
                }
                CollectionAssert.AreEquivalent(once, quarters);
            }
        }

        [Test]
        public void APatch_StaysInItsCell_WithOneTrunkAtMost()
        {
            for (int cz = 2; cz < 90; cz++)
            {
                var trunks = new Dictionary<(long, long), int>();
                foreach (PlantLayout.Plant p in Plan(42, cz % 5 - 2, cz))
                {
                    double x = p.X / PlantLayout.Cell, z = p.Z / PlantLayout.Cell;
                    Assert.That(p.Scale, Is.InRange(0.5f, PlantLayout.ScaleMax));
                    Assert.That(p.X, Is.InRange((p.X >= 0 ? 0 : -1) + (cz % 5 - 2.5) * Chunk, (cz % 5 - 1.5) * Chunk + 1), "inside its chunk");
                    if (p.Kind != PlantLayout.Kind.Birch) Assert.LessOrEqual(p.Height, 1.75f, p.Kind + " hides what is behind it");
                    if (!p.Solid) continue;

                    Assert.AreEqual(PlantLayout.Kind.DwarfPine, p.Kind);
                    var cell = ((long)Math.Floor(x), (long)Math.Floor(z));
                    trunks.TryGetValue(cell, out int n);
                    trunks[cell] = n + 1;
                    Assert.AreEqual(1, trunks[cell], "two trunks in one patch");
                }
            }
        }

        [Test]
        public void NonePlanted_WhereNoneMayStand()
        {
            foreach (int seed in Seeds)
            {
                int near = 0;
                for (int cz = 0; cz < 95; cz++)
                {
                    foreach (PlantLayout.Plant p in Plan(seed, cz % 3 - 1, cz))
                    {
                        string where = $"{p.Kind} at ({p.X:F1}, {p.Z:F1})";
                        Assert.IsFalse(PlantLayout.Reserved(seed, On, p.X, p.Z), where + " on reserved ground");
                        Assert.IsFalse(RunLayout.IsOnGroomedRun(seed, On, p.X, p.Z), where + " on a groomed run");
                        Assert.AreEqual(0, GlacierLayout.IceAmount(seed, On, p.X, p.Z), where + " on ice");
                        Assert.IsTrue(ForestLayout.KeepsStartLane(p.X, p.Z, 0), where + " in the start lane");
                        Assert.LessOrEqual(CourseMap.MogulShade(seed, p.X, p.Z), PlantLayout.MogulSide, where + " on a mogul's crest");
                        if (CourseMap.TryGetLane(seed, p.X, p.Z, out TreeLineLane lane) && lane.Kind == TreeLineLaneKind.Tunnel)
                        {
                            Assert.GreaterOrEqual(Math.Abs(p.X - lane.ClearX), PlantLayout.LaneClear, where + " in a tunnel's middle");
                            near++;
                        }
                        if (p.Solid) Assert.IsFalse(RunLayout.ClearsTrees(seed, On, p.X, p.Z), where + " solid beside a run");
                    }
                }
                Assert.Greater(near, 0, "no plants in the tunnels at all");
            }
        }

        [Test]
        public void InTheWoodByTheIceRiver_GrowsWhatGrowsUnderTrees_ClearOfTheTrunks()
        {
            foreach (int seed in Seeds)
            {
                int under = 0, open = 0;
                for (int cz = Row(CourseSection.IceRiver, 0.2); cz <= Row(CourseSection.IceRiver, 0.85); cz++)
                for (int cx = -1; cx <= 1; cx++)
                {
                    foreach (PlantLayout.Plant p in Plan(seed, cx, cz))
                    {
                        Assert.IsFalse(IceRiverWood.NearTrunk(seed, On, p.X, p.Z, PlantLayout.WoodClear), $"{p.Kind} in a trunk at ({p.X:F1}, {p.Z:F1})");
                        Assert.IsFalse(p.Solid, "nothing more to hit there");
                        if (!IceRiverWood.Covers(seed, On, p.X, p.Z)) open++;
                        else if (p.Kind == PlantLayout.Kind.Fern || p.Kind == PlantLayout.Kind.Holly) under++;
                    }
                }
                Assert.Greater(under, 100, $"seed {seed}: ferns and holly in the wood");
                Assert.Greater(open, 40, $"seed {seed}: and the plants of the open banks");
            }
        }

        [Test]
        public void TheCallersBlockedGround_IsKept()
        {
            Func<double, double, bool> right = (x, z) => x > 20;
            List<PlantLayout.Plant> plants = Plan(42, 0, 6, right);
            Assert.Greater(plants.Count, 10);
            foreach (PlantLayout.Plant p in plants) Assert.LessOrEqual(p.X, 20);
            Assert.AreEqual(0, Plan(42, 0, 6, (x, z) => true).Count);
        }

        [Test]
        public void TheEmptySnow_IsFilled()
        {
            Assert.Greater(PerChunk(2, 5), 70, "the bunny slope");
            Assert.Greater(PerChunk(8, 18), 70, "the forest");
            Assert.Greater(PerChunk(22, 33), 60, "the high mountain");
            int moguls = Row(CourseSection.Moguls);
            Assert.Greater(PerChunk(moguls - 1, moguls + 1), 120, "the moguls, the barest place there is");
        }

        private static double PerChunk(int first, int last)
        {
            int plants = 0, chunks = 0;
            for (int cz = first; cz <= last; cz++)
            {
                for (int cx = -2; cx <= 2; cx++, chunks++) plants += Plan(42, cx, cz).Count;
            }
            return plants / (double)chunks;
        }

        [Test]
        public void TheWaterside_HasItsReeds_CloserThanAnythingElseMayStand()
        {
            int reeds = 0, onStrip = 0;
            foreach (int seed in Seeds)
            {
                foreach (CourseSection section in new[] { CourseSection.Lake, CourseSection.Boulders })
                {
                    for (double along = 0.1; along < 1; along += 0.2)
                    {
                        for (int cx = -2; cx <= 2; cx++)
                        {
                            foreach (PlantLayout.Plant p in Plan(seed, cx, Row(section, along)))
                            {
                                if (p.Kind != PlantLayout.Kind.Cattails) continue;
                                reeds++;
                                if (!PlantLayout.OnBank(seed, On, p.X, p.Z)) continue;
                                if (TerrainFeatures.IsReserved(seed, On, p.X, p.Z)) onStrip++;
                                if (CourseMap.SectionAt(p.Z) == CourseSection.Lake) Assert.GreaterOrEqual(LakeLayout.Shore(seed, p.X, p.Z), PlantLayout.ShoreNear);
                            }
                        }
                    }
                }
            }
            Assert.Greater(reeds, 100);
            Assert.Greater(onStrip, 50, "no reeds stand by the water itself");
        }

        // Only a bank is open to plants and not to the rest: everything reserved for another reason stays so
        [Test]
        public void Hoarfrost_IsOnTheLakesPlants_AndOnNoOthers()
        {
            foreach (int seed in Seeds)
            {
                int frosted = 0, bare = 0;
                for (int cz = Row(CourseSection.Lake, 0) - 2; cz <= Row(CourseSection.Lake, 1) + 2; cz++)
                {
                    for (int cx = -1; cx <= 1; cx++)
                    {
                        foreach (PlantLayout.Plant p in Plan(seed, cx, cz))
                        {
                            Assert.AreEqual(CourseMap.SectionAt(p.Z) == CourseSection.Lake, p.Frosted, $"{p.Kind} at {p.X:F0}, {p.Z:F0}");
                            if (p.Frosted) frosted++;
                            else bare++;
                        }
                    }
                }
                Assert.Greater(frosted, 20, "seed " + seed);
                Assert.Greater(bare, 0, "seed " + seed);
                foreach (PlantLayout.Plant p in Plan(seed, 0, 5)) Assert.IsFalse(p.Frosted);
            }
        }

        [Test]
        public void Reserved_IsTheMountainsOwn_ApartFromTheBanks()
        {
            var random = new Random(5);
            for (int i = 0; i < 6000; i++)
            {
                double x = random.NextDouble() * 1200 - 600, z = 400 + random.NextDouble() * 22000;
                bool own = TerrainFeatures.IsReserved(42, On, x, z), plants = PlantLayout.Reserved(42, On, x, z);
                if (own == plants) continue;
                Assert.IsTrue(own && PlantLayout.OnBank(42, On, x, z), $"({x:F1}, {z:F1})");
            }
        }

        [Test]
        public void WithTheFeaturesOff_NothingThrows()
        {
            var output = new List<PlantLayout.Plant>();
            var bare = new TerrainFeatureSettings { Enabled = false };
            Assert.Greater(PlantLayout.Plan(42, bare, -128, 9000, 128, 9256, Cover, null, output), 0);
            Assert.AreEqual(0, PlantLayout.Plan(42, On, 10, 10, 10, 500, Cover, null, output));
            Assert.AreEqual(0, PlantLayout.Plan(42, On, 0, 0, 256, 256, null, null, output));
        }
    }
}
