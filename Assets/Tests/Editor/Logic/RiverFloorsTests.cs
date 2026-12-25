using System;
using NUnit.Framework;
using Shredsquatch.Modes;
using Shredsquatch.Terrain;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// Who stands on what on the ice river (RiverFloors), and the avalanche on it: over the ice and its holes, never in under it, and nothing to
    /// a rider who is there.
    /// </summary>
    [TestFixture]
    public class RiverFloorsTests
    {
        private static readonly TerrainFeatureSettings On = new TerrainFeatureSettings();
        private static readonly int[] Seeds = { 1, 42, 777, 2026 };

        private static double Start => IceRiverLayout.Start(0);
        private static float Middle(int seed, float v) => IceRiverLayout.CentreX(seed, 0, 0, v);

        [Test]
        public void TheTopOfTheIce_IsAPlane_AcrossItsHolesToo()
        {
            foreach (int seed in Seeds)
            {
                for (float v = 200f; v < 1980f; v += 3f)
                {
                    for (float u = -27f; u <= 27f; u += 3f)
                    {
                        float x = Middle(seed, v) + u;
                        Assert.IsTrue(RiverFloors.TryPlane(seed, On, x, Start + v, out float rise), $"{seed}: {u} {v}");
                        Assert.AreEqual(-IceRiverLayout.BedOffset(seed, 0, x, v), rise, 1e-3, "level with the banks");
                        bool hole = IceRiverLayout.HoleAt(seed, 0, 0, u, v) >= 0;
                        Assert.AreEqual(hole, RiverFloors.OverHole(seed, On, x, Start + v));
                        Assert.AreEqual(hole ? 0f : rise, RiverFloors.Rise(seed, On, RiverLevel.Top, x, Start + v), 1e-4f, "over a hole there is only the bed");
                        Assert.AreEqual(0f, RiverFloors.Rise(seed, On, RiverLevel.Under, x, Start + v));
                    }
                }
                foreach (float v in new[] { 100f, 180f, 2010f, 2250f })
                    Assert.IsFalse(RiverFloors.TryPlane(seed, On, Middle(seed, v), Start + v, out _), "no ice at " + v);
            }
        }

        [Test]
        public void TheWay_IsKnownFromTheRampAndTheBanks_AndOpenAtBothEnds()
        {
            foreach (int seed in Seeds)
            {
                RiverLevel Way(float u, float v, float over) => RiverFloors.WayAt(seed, On, Middle(seed, v) + u, over, Start + v, 0f);
                Assert.AreEqual(RiverLevel.None, Way(0f, 30f, 0f), "above the ramp");
                Assert.AreEqual(RiverLevel.Under, Way(0f, 160f, 0f), "down on the ramp");
                Assert.AreEqual(RiverLevel.None, Way(0f, 160f, 12f), "in the air over it");
                Assert.AreEqual(RiverLevel.Top, Way(40f, 160f, 0f), "beside the ramp");
                Assert.AreEqual(RiverLevel.Top, Way(-60f, 900f, 0f), "on the bank");
                Assert.AreEqual(RiverLevel.Under, Way(5f, 900f, 0f));
                Assert.AreEqual(RiverLevel.Top, Way(5f, 900f, 12f));
                Assert.AreEqual(RiverLevel.None, Way(5f, 2100f, 0f), "out below it");
                Assert.AreEqual(RiverLevel.None, Way(60f, 2100f, 0f));
                Assert.AreEqual(RiverLevel.None, RiverFloors.WayAt(seed, On, 0f, 0f, 3000, 0f), "on the mountain");
                Assert.AreEqual(RiverLevel.None, RiverFloors.WayAt(seed, new TerrainFeatureSettings { Sections = false }, 0f, 0f, Start + 900, 0f));
            }
        }

        [Test]
        public void ABoulder_BreaksOnTheIcesFront_AndFromTheBanksRollsOnToIt()
        {
            foreach (int seed in Seeds)
            {
                foreach (float radius in new[] { 0.8f, 1.6f, 2.4f })
                {
                    for (float u = -60f; u <= 60f; u += 1.5f)
                    {
                        bool broken = false;
                        for (float v = 0f; v < 400f && !broken; v += 0.9f) broken = RiverFloors.MeetsTheFront(seed, On, Middle(seed, 0f) + u, Start + v, radius);
                        Assert.AreEqual(Math.Abs(u) < IceRiverLayout.MouthBankHalf, broken, $"at {u}");
                    }
                }
            }
        }

        [Test]
        public void ItsRocks_StayUpOnTheBankWithIt()
        {
            const int seed = 42;
            foreach (float lead in new[] { -29f, 29f, 31f })
            {
                float last = float.NaN;
                for (float v = 0f; v < 190f; v += 0.5f)
                {
                    float x = Middle(seed, v) + lead - Math.Sign(lead) * 1.8f;
                    float at = RiverFloors.BesideTheRamp(seed, On, Middle(seed, v) + lead, x, Start + v);
                    if (v >= IceRiverLayout.RampFrom) Assert.GreaterOrEqual(Math.Abs(at - Middle(seed, v)), IceRiverLayout.MouthBankHalf - 0.01f, "not in the ramp");
                    if (!float.IsNaN(last)) Assert.Less(Math.Abs(at - last), 0.2f, "and it does not jump there");
                    last = at;
                }
            }
            Assert.AreEqual(3f, RiverFloors.BesideTheRamp(seed, On, 5f, 3f, Start + 120), "down the ramp with one that goes down it");
            Assert.AreEqual(3f, RiverFloors.BesideTheRamp(seed, On, 40f, 3f, 3000));
        }

        [Test]
        public void OverAHole_ItFlies_FromLipToLip()
        {
            foreach (int seed in Seeds)
            {
                for (int i = 0; i < IceRiverLayout.Holes(seed, 0, 0); i++)
                {
                    RiverHole h = IceRiverLayout.Hole(seed, 0, 0, i);
                    float Hop(float v) => RiverFloors.HopOver(seed, On, Middle(seed, v) + h.U, Start + v, 1.5f);
                    Assert.AreEqual(1.5f, Hop(h.V), 1e-3f);
                    Assert.Less(Hop(h.V - h.HalfLong + 0.1f), 0.1f);
                    Assert.Less(Hop(h.V + h.HalfLong - 0.1f), 0.1f);
                    Assert.AreEqual(0f, Hop(h.V + h.HalfLong + 1f));
                }
            }
        }

        [Test]
        public void UnderTheIce_TheAvalancheIsNothingToTheRider([Values(false, true)] bool under)
        {
            // Stood in the way of wave after wave: on the snow they are hit or missed, under the ice nothing is said of it at all
            var sim = new AvalancheSim(11);
            int told = 0;
            for (int i = 0; i < 60 * 120; i++)
            {
                sim.Step(1f / 60f, new AvalancheRider { X = 0f, Z = 0f, Speed = 0f, Altitude = i % 2 == 0 ? 12f : 0f, Vulnerable = true, Under = under }, 5f);
                told += sim.Events.Count;
            }
            if (under) Assert.AreEqual(0, told);
            else Assert.Greater(told, 0);
        }

        [TestCase(7.2f, false)]
        [TestCase(1.5f, true)]
        public void OnASnowTunnelsHump_TheAvalancheGoesThroughBelow(float heap, bool met)
        {
            // Stood on top, or in the air over it: neither knocked down, nor paid for a hop or a close call. Low on its side they are in the way
            var sim = new AvalancheSim(11);
            int told = 0;
            for (int i = 0; i < 60 * 120; i++)
            {
                sim.Step(1f / 60f, new AvalancheRider { X = 0f, Z = 0f, Speed = 0f, Altitude = i % 2 == 0 ? 12f : 0f, Vulnerable = true, Heap = heap }, 5f);
                told += sim.Events.Count;
            }
            Assert.AreEqual(met, told > 0);
        }

        [TestCase(1.5f, true, false)]
        [TestCase(1.5f, false, true)]
        [TestCase(0f, true, true)]
        public void LowOnATunnelsSide_ABoulderUnderItsRoof_IsNotMet(float heap, bool covered, bool met)
        {
            // It rolls out of sight a few metres to their side. One that is not under the roof is met, and so is any by a rider beside the tunnel
            var sim = new AvalancheSim(11) { Covered = (x, z) => covered };
            int told = 0;
            for (int i = 0; i < 60 * 120; i++)
            {
                sim.Step(1f / 60f, new AvalancheRider { X = 0f, Z = 0f, Speed = 0f, Vulnerable = true, Heap = heap }, 5f);
                told += sim.Events.Count;
            }
            Assert.AreEqual(met, told > 0);
        }
    }
}
