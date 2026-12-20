using System;
using NUnit.Framework;
using Shredsquatch.Terrain;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// The scattered trees' mix: mostly evergreens, a few birches and some dead snags, by zone,
    /// from the one draw that used to pick a prefab. A kind with no prefabs is never picked and
    /// the others share its weight; which of a kind's prefabs a tree is comes from a hash.
    /// </summary>
    [TestFixture]
    public class TreeMixTests
    {
        private const int Draws = 100000;

        private static readonly TreeMix.Kind[] Kinds = { TreeMix.Kind.Conifer, TreeMix.Kind.Birch, TreeMix.Kind.Dead };

        // Shares of evergreens, birches and dead trees by zone (Tutorial, Forest, Extreme)
        private static readonly double[,] Expected =
        {
            { 0.70, 0.20, 0.10 },
            { 0.75, 0.15, 0.10 },
            { 0.70, 0.08, 0.22 }
        };

        // The shares of kinds over many draws, as SpawnTrees draws them (a float from 0 to 1)
        private static double[] Shares(int zone, int conifers, int birches, int dead, int seed)
        {
            var random = new Random(seed);
            var counts = new int[3];
            for (int i = 0; i < Draws; i++)
            {
                float u = (float)random.NextDouble();
                counts[(int)TreeMix.Pick(u, zone, conifers, birches, dead)]++;
            }
            return new[] { counts[0] / (double)Draws, counts[1] / (double)Draws, counts[2] / (double)Draws };
        }

        [Test]
        public void Weights_AreTheZonesMix_AndSumToOne()
        {
            for (int zone = 0; zone < TreeMix.Zones; zone++)
            {
                double sum = 0;
                foreach (TreeMix.Kind kind in Kinds)
                {
                    Assert.AreEqual(Expected[zone, (int)kind], TreeMix.Weight(zone, kind), 1e-12, $"zone {zone} {kind}");
                    sum += TreeMix.Weight(zone, kind);
                }
                Assert.AreEqual(1.0, sum, 1e-12, $"zone {zone}");
            }

            // Out of range zones take the nearest one
            Assert.AreEqual(TreeMix.Weight(0, TreeMix.Kind.Birch), TreeMix.Weight(-3, TreeMix.Kind.Birch));
            Assert.AreEqual(TreeMix.Weight(2, TreeMix.Kind.Dead), TreeMix.Weight(9, TreeMix.Kind.Dead));
        }

        [Test]
        public void Shares_MatchTheZonesWeights()
        {
            for (int zone = 0; zone < TreeMix.Zones; zone++)
            {
                double[] shares = Shares(zone, 1, 2, 1, 17 + zone);
                foreach (TreeMix.Kind kind in Kinds)
                {
                    Assert.AreEqual(Expected[zone, (int)kind], shares[(int)kind], 0.01, $"zone {zone} {kind}");
                }
            }
        }

        [Test]
        public void AnEmptyKind_IsNeverPicked_AndTheOthersShareItsWeight()
        {
            // The game's own registry today: pines and dead trees, no birches
            for (int zone = 0; zone < TreeMix.Zones; zone++)
            {
                double[] shares = Shares(zone, 1, 0, 1, 5 + zone);
                double total = Expected[zone, 0] + Expected[zone, 2];
                Assert.AreEqual(0.0, shares[1], 0.0, $"zone {zone}: no birch to pick");
                Assert.AreEqual(Expected[zone, 0] / total, shares[0], 0.01, $"zone {zone} evergreens");
                Assert.AreEqual(Expected[zone, 2] / total, shares[2], 0.01, $"zone {zone} dead");
            }

            // One kind alone takes every draw, the ends of the range included
            foreach (float u in new[] { 0f, 0.3f, 0.95f, 0.99999f, 1f })
            {
                Assert.AreEqual(TreeMix.Kind.Dead, TreeMix.Pick(u, 1, 0, 0, 3), $"u {u}");
                Assert.AreEqual(TreeMix.Kind.Birch, TreeMix.Pick(u, 2, 0, 1, 0), $"u {u}");
                Assert.AreEqual(TreeMix.Kind.Conifer, TreeMix.Pick(u, 0, 4, 0, 0), $"u {u}");
                Assert.AreEqual(TreeMix.Kind.Conifer, TreeMix.Pick(u, 0, 0, 0, 0), $"u {u}: nothing at all answers evergreen");
            }

            // A draw of exactly 1 (a float can round up to it) still picks a kind that has prefabs
            Assert.AreEqual(TreeMix.Kind.Birch, TreeMix.Pick(1f, 2, 1, 1, 0));
            Assert.AreEqual(TreeMix.Kind.Dead, TreeMix.Pick(1f, 2, 1, 1, 1));
            Assert.AreEqual(TreeMix.Kind.Conifer, TreeMix.Pick(-0.5f, 2, 1, 1, 1));
        }

        [Test]
        public void ADrawForTheKind_TakesAsMuchOfTheStreamAsThePrefabDrawDid()
        {
            // SpawnTrees once drew Next(0, prefabs) where it now draws NextDouble(): both take one
            // sample, so every rock, ramp, coin and rail drawn after the trees stays where it was
            for (int prefabs = 1; prefabs <= 6; prefabs++)
            {
                var before = new Random(4242 + prefabs);
                var after = new Random(4242 + prefabs);
                before.Next(0, prefabs);
                after.NextDouble();
                Assert.AreEqual(before.NextDouble(), after.NextDouble(), $"{prefabs} prefabs");
            }
        }

        [Test]
        public void PrefabIndex_IsUniform_AndAFunctionOfTheTree()
        {
            const int count = 3;
            var hits = new int[count];
            int trees = 0;
            for (int cz = 0; cz < 40; cz++)
            {
                for (int cx = -10; cx <= 10; cx++)
                {
                    for (int i = 0; i < 40; i++)
                    {
                        int index = TreeMix.PrefabIndex(42, cx, cz, i, count);
                        Assert.That(index, Is.InRange(0, count - 1));
                        Assert.AreEqual(index, TreeMix.PrefabIndex(42, cx, cz, i, count), "the same tree, the same prefab");
                        hits[index]++;
                        trees++;
                    }
                }
            }

            for (int k = 0; k < count; k++)
            {
                Assert.AreEqual(1.0 / count, hits[k] / (double)trees, 0.01, $"prefab {k}");
            }

            Assert.AreEqual(0, TreeMix.PrefabIndex(42, 3, 4, 5, 1));
            Assert.AreEqual(0, TreeMix.PrefabIndex(42, 3, 4, 5, 0));
        }
    }
}
