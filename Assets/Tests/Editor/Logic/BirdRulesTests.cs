using System;
using NUnit.Framework;
using Shredsquatch.Terrain;
using Shredsquatch.Wildlife;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// When a flock bursts out of its tree (the rider close, the rider about to pass close, a
    /// throw landing by it, the Sasquatch), which trees hold one (a roll per tree that a seed
    /// keeps, near its zone's chance), and which pooled flock goes to the next tree.
    /// </summary>
    [TestFixture]
    public class BirdRulesTests
    {
        #region Flushing

        [Test]
        public void TheRiderFlushesAFlock_WithinTheFlushRange()
        {
            Assert.AreEqual(26f, BirdRules.FlushRange);
            Assert.IsTrue(BirdRules.RiderFlushes(25f, 0f, 0f, 0f), "25 m, standing");
            Assert.IsTrue(BirdRules.RiderFlushes(0f, -25.9f, 0f, 0f), "25.9 m behind, standing");
            Assert.IsFalse(BirdRules.RiderFlushes(27f, 0f, 0f, 0f), "27 m, standing");
            Assert.IsFalse(BirdRules.RiderFlushes(20f, 20f, 0f, 0f), "28 m, standing");
        }

        [Test]
        public void AFastRider_FlushesTheTreeItIsAboutToPass()
        {
            // The tree 45 m straight ahead: at 30 m/s the rider is 15 m from it within a second
            Assert.IsTrue(BirdRules.RiderFlushes(0f, 45f, 0f, 30f));

            // ... at 10 m/s it is still 35 m off
            Assert.IsFalse(BirdRules.RiderFlushes(0f, 45f, 0f, 10f));

            // Passing 17 m to the side of it at top speed, a second out
            Assert.IsTrue(BirdRules.RiderFlushes(17f, 33f, 0f, 33.3f));

            // ... but not 20 m to the side
            Assert.IsFalse(BirdRules.RiderFlushes(20f, 40f, 0f, 33.3f));

            // Nor a tree it is going away from
            Assert.IsFalse(BirdRules.RiderFlushes(0f, -30f, 0f, 30f));
        }

        [Test]
        public void PassDistance_IsTheClosestApproachWithinTheTime()
        {
            Assert.AreEqual(10f, BirdRules.PassDistance(10f, 20f, 0f, 30f, 1f), 1e-4f, "passes abeam");
            Assert.AreEqual(Math.Sqrt(100 + 100), BirdRules.PassDistance(10f, 20f, 0f, 10f, 1f), 1e-4f, "not there yet");
            Assert.AreEqual(Math.Sqrt(100 + 400), BirdRules.PassDistance(10f, 20f, 0f, -30f, 1f), 1e-4f, "going away");
            Assert.AreEqual(Math.Sqrt(9 + 16), BirdRules.PassDistance(3f, 4f, 0f, 0f, 1f), 1e-4f, "standing");
        }

        [Test]
        public void AThrowFlushesAFlock_LandingWithinTenMetresOfItsTree()
        {
            Assert.IsTrue(BirdRules.ShotFlushes(0f, 0f));
            Assert.IsTrue(BirdRules.ShotFlushes(7f, -7f));
            Assert.IsTrue(BirdRules.ShotFlushes(0f, 9.9f));
            Assert.IsFalse(BirdRules.ShotFlushes(10.1f, 0f));
            Assert.IsFalse(BirdRules.ShotFlushes(8f, 8f));
        }

        [Test]
        public void TheSasquatchFlushesAFlock_WithinFortyMetres()
        {
            Assert.IsTrue(BirdRules.SasquatchFlushes(39f, 0f));
            Assert.IsTrue(BirdRules.SasquatchFlushes(-20f, 30f));
            Assert.IsFalse(BirdRules.SasquatchFlushes(41f, 0f));
            Assert.IsFalse(BirdRules.SasquatchFlushes(30f, 30f));
        }

        [Test]
        public void AFlockIsNeverPerched_WhereItWouldBurstAtOnce()
        {
            Assert.IsFalse(BirdRules.CanPerch(0f, 29f, 0f, 0f), "inside the flush range and its margin");
            Assert.IsFalse(BirdRules.CanPerch(0f, 60f, 0f, 33.3f), "about to be passed at speed");
            Assert.IsTrue(BirdRules.CanPerch(0f, 90f, 0f, 30f), "far enough ahead");
            Assert.IsTrue(BirdRules.CanPerch(40f, 40f, 0f, 30f), "well off the rider's line");

            // Wherever a flock may be perched, the rider does not flush it there and then
            for (float x = -80f; x <= 80f; x += 4f)
            {
                for (float z = -40f; z <= 100f; z += 4f)
                {
                    for (float speed = 0f; speed <= 34f; speed += 8.5f)
                    {
                        if (!BirdRules.CanPerch(x, z, 0f, speed)) continue;
                        Assert.IsFalse(BirdRules.RiderFlushes(x, z, 0f, speed), x + ", " + z + " at " + speed);
                    }
                }
            }
        }

        #endregion

        #region Which trees

        [Test]
        public void TheZones_HaveTheirOwnChances()
        {
            Assert.AreEqual(0.25, BirdRules.TreeChance(1999.0));
            Assert.AreEqual(0.12, BirdRules.TreeChance(2000.0));
            Assert.AreEqual(0.12, BirdRules.TreeChance(4999.0));
            Assert.AreEqual(0.10, BirdRules.TreeChance(5000.0));
            Assert.AreEqual(0.10, BirdRules.TreeChance(8000.0));
        }

        [Test]
        public void NoTreeHasAFlock_OutsideTheAnimalsStretchOfTheMountain()
        {
            Assert.IsFalse(BirdRules.TreeHasFlock(0.0, WildlifeRules.StartZ - 1f));
            Assert.IsFalse(BirdRules.TreeHasFlock(0.0, WildlifeRules.LimitZ + 1f));
            Assert.IsTrue(BirdRules.TreeHasFlock(0.0, WildlifeRules.StartZ + 1f));
            Assert.IsTrue(BirdRules.TreeHasFlock(0.0, WildlifeRules.LimitZ - 1f));
        }

        [Test]
        public void EachTreesRoll_IsTheSameEveryTime_AndNearItsZonesChance()
        {
            int[] seeds = { 1, 4242, -77, 2026 };
            double[] zones = { 1200.0, 3500.0, 7000.0 };
            const int trees = 20000;

            foreach (int seed in seeds)
            {
                foreach (double zoneZ in zones)
                {
                    var spots = new Random(seed * 31 + (int)zoneZ);
                    int flocks = 0;
                    for (int i = 0; i < trees; i++)
                    {
                        double x = spots.NextDouble() * 2000.0 - 1000.0;
                        double z = zoneZ + spots.NextDouble() * 400.0 - 200.0;

                        bool first = HasFlock(seed, x, z);
                        Assert.AreEqual(first, HasFlock(seed, x, z), "the same tree rolls the same");
                        if (first) flocks++;
                    }

                    double share = (double)flocks / trees;
                    Assert.AreEqual(BirdRules.TreeChance(zoneZ), share, 0.015, "seed " + seed + " at " + zoneZ);
                }
            }
        }

        [Test]
        public void AnotherSeed_PutsTheFlocksInOtherTrees()
        {
            int differ = 0;
            for (int i = 0; i < 2000; i++)
            {
                double x = -500.0 + i * 0.73;
                double z = 1000.0 + i * 0.41;
                if (HasFlock(11, x, z) != HasFlock(12, x, z)) differ++;
            }
            Assert.Greater(differ, 200);
        }

        [Test]
        public void ATreeKeepsItsRoll_WhereverOnItsTrunkItIsMeasured()
        {
            // Half-metre cells: the trunk's centre measured a few centimetres apart is the same tree
            Assert.AreEqual(BirdRules.TreeCell(100.1), BirdRules.TreeCell(100.4));
            Assert.AreEqual(BirdRules.TreeKey(10.1, 2000.1), BirdRules.TreeKey(10.2, 2000.3));
            Assert.AreNotEqual(BirdRules.TreeKey(10.1, 2000.1), BirdRules.TreeKey(11.1, 2000.1));
            Assert.AreNotEqual(BirdRules.TreeKey(10.1, 2000.1), BirdRules.TreeKey(10.1, 2001.1));
            Assert.AreNotEqual(BirdRules.TreeKey(-10.1, 2000.1), BirdRules.TreeKey(10.1, 2000.1));
        }

        [Test]
        public void AFlock_IsFiveToEightBirds_AndEverySizeTurnsUp()
        {
            var seen = new bool[BirdRules.MaxFlock + 1];
            for (int i = 0; i <= 1000; i++)
            {
                int size = BirdRules.FlockSize(i / 1000.0 * 0.9999999);
                Assert.That(size, Is.InRange(BirdRules.MinFlock, BirdRules.MaxFlock));
                seen[size] = true;
            }
            for (int size = BirdRules.MinFlock; size <= BirdRules.MaxFlock; size++) Assert.IsTrue(seen[size], "size " + size);
            Assert.AreEqual(5, BirdRules.MinFlock);
            Assert.AreEqual(8, BirdRules.MaxFlock);
        }

        [Test]
        public void TheTreesLookedThrough_LieAheadOfTheRider()
        {
            Assert.AreEqual(BirdRules.ProbeNear, BirdRules.ProbeAhead(0f));
            Assert.AreEqual(BirdRules.ProbeFar, BirdRules.ProbeAhead(33.3f));
            Assert.That(BirdRules.ProbeAhead(15f), Is.InRange(BirdRules.ProbeNear, BirdRules.ProbeFar));
            Assert.AreEqual(30f, BirdRules.ProbeNear);
            Assert.AreEqual(60f, BirdRules.ProbeFar);

            // The far edge of the trees looked through reaches past where a fast rider flushes them
            Assert.Greater(BirdRules.ProbeFar + BirdRules.ProbeRadius,
                BirdRules.PassRange + 33.3f * (BirdRules.PassLookAhead + BirdRules.PerchTimeMargin));
        }

        private static bool HasFlock(int seed, double x, double z)
        {
            double roll = TerrainFeatures.U01(seed, BirdRules.TreeCell(x), BirdRules.TreeCell(z), WildlifeRules.SaltBirdTree);
            return BirdRules.TreeHasFlock(roll, z);
        }

        #endregion

        #region The pool

        [Test]
        public void TheNextTree_GetsTheFlockThatFlewLongestAgo()
        {
            var states = new[] { BirdState.Perched, BirdState.Flown, BirdState.Flown, BirdState.Bursting };
            var since = new[] { 1f, 5f, 3f, 2f };
            Assert.AreEqual(2, BirdRules.PickSlot(states, since, false));
            Assert.AreEqual(2, BirdRules.PickSlot(states, since, true));
        }

        [Test]
        public void AFlockNeverUsed_GoesFirst()
        {
            var states = new[] { BirdState.Flown, BirdState.Flown, BirdState.Perched, BirdState.Flown };
            var since = new[] { 4f, float.MinValue, 1f, 0f };
            Assert.AreEqual(1, BirdRules.PickSlot(states, since, false));
        }

        [Test]
        public void FlocksStillOut_AreNotTaken_UnlessAScriptedSpawnInsists()
        {
            var states = new[] { BirdState.Perched, BirdState.Bursting, BirdState.Perched, BirdState.Bursting };
            var since = new[] { 1f, 6f, 2f, 4f };
            Assert.AreEqual(-1, BirdRules.PickSlot(states, since, false));

            // Insisting: the flock flying longest (it is leaving anyway), then the one sitting longest
            Assert.AreEqual(3, BirdRules.PickSlot(states, since, true));

            var perched = new[] { BirdState.Perched, BirdState.Perched, BirdState.Perched, BirdState.Perched };
            Assert.AreEqual(0, BirdRules.PickSlot(perched, since, true));
        }

        [Test]
        public void RecyclingThroughAPool_ReusesEveryFlockInTurn()
        {
            // Four flocks perched and flown in turn: each new tree takes the one gone longest
            var states = new BirdState[BirdRules.PoolSize];
            var since = new float[BirdRules.PoolSize];
            for (int i = 0; i < states.Length; i++)
            {
                states[i] = BirdState.Flown;
                since[i] = float.MinValue;
            }

            var used = new int[BirdRules.PoolSize];
            float clock = 0f;
            for (int tree = 0; tree < 40; tree++)
            {
                int slot = BirdRules.PickSlot(states, since, false);
                Assert.GreaterOrEqual(slot, 0, "tree " + tree);
                states[slot] = BirdState.Perched;
                since[slot] = clock;
                used[slot]++;

                // It flies off a little later
                clock += 1f;
                states[slot] = BirdState.Flown;
                since[slot] = clock;
            }

            for (int i = 0; i < used.Length; i++) Assert.AreEqual(10, used[i], "flock " + i);
        }

        [Test]
        public void AStamp_PutsAFlockAfterEveryOther_AndNeverTiesTwo()
        {
            var since = new[] { float.MinValue, float.MinValue, float.MinValue, float.MinValue };
            BirdRules.Stamp(since, 2);
            Assert.AreEqual(0f, since[2], "the first stamp of a new pool");

            // However many changes come together, each is later than the one before
            int[] order = { 0, 3, 2, 0, 0, 3 };
            float last = since[2];
            foreach (int slot in order)
            {
                BirdRules.Stamp(since, slot);
                Assert.Greater(since[slot], last, "flock " + slot);
                last = since[slot];
            }

            Assert.AreEqual(float.MinValue, since[1], "a flock never used is still the earliest");
            Assert.AreEqual(1, BirdRules.PickSlot(NewPool(out _), since, false));
        }

        [Test]
        public void ScriptedSpawnsInOneFrame_TakeTheFlockOutLongest()
        {
            // Six trees given a flock in one frame (a test or a screenshot setting up): A to D
            // fill the pool, E takes the place of A, sitting longest, and F then B's, not E's
            BirdState[] states = NewPool(out float[] since);
            var trees = new string[BirdRules.PoolSize];
            foreach (string tree in new[] { "A", "B", "C", "D", "E", "F" })
            {
                trees[SpawnScripted(states, since)] = tree;
            }
            CollectionAssert.AreEqual(new[] { "E", "F", "C", "D" }, trees, string.Join(", ", trees));

            // ... and so on round the pool, never taking the flock just perched
            for (int spawn = 0; spawn < 12; spawn++)
            {
                Assert.AreEqual((spawn + 2) % BirdRules.PoolSize, SpawnScripted(states, since), "spawn " + spawn);
            }
        }

        [Test]
        public void TheTreesThatHadAFlock_AreRemembered()
        {
            var ring = new BirdTreeRing(4);
            ring.Add(1);
            ring.Add(2);
            ring.Add(2);
            Assert.AreEqual(2, ring.Count);
            Assert.IsTrue(ring.Contains(1));
            Assert.IsTrue(ring.Contains(2));
            Assert.IsFalse(ring.Contains(3));

            // Full: the oldest is forgotten first
            ring.Add(3);
            ring.Add(4);
            ring.Add(5);
            Assert.AreEqual(4, ring.Count);
            Assert.IsFalse(ring.Contains(1));
            Assert.IsTrue(ring.Contains(5));

            ring.Clear();
            Assert.AreEqual(0, ring.Count);
            Assert.IsFalse(ring.Contains(5));
        }

        // A pool as BirdSpecies builds it: every flock gone and never used
        private static BirdState[] NewPool(out float[] since)
        {
            var states = new BirdState[BirdRules.PoolSize];
            since = new float[BirdRules.PoolSize];
            for (int i = 0; i < states.Length; i++)
            {
                states[i] = BirdState.Flown;
                since[i] = float.MinValue;
            }
            return states;
        }

        // As BirdSpecies.SpawnFlock: the flock picked is retired if it is out, then perched, and
        // each change is stamped. Returns the flock used
        private static int SpawnScripted(BirdState[] states, float[] since)
        {
            int slot = BirdRules.PickSlot(states, since, true);
            if (states[slot] != BirdState.Flown)
            {
                states[slot] = BirdState.Flown;
                BirdRules.Stamp(since, slot);
            }
            states[slot] = BirdState.Perched;
            BirdRules.Stamp(since, slot);
            return slot;
        }

        #endregion
    }
}
