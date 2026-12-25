using System;
using System.Collections.Generic;
using NUnit.Framework;
using Shredsquatch.Core;
using Shredsquatch.Modes;
using Shredsquatch.Terrain;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// The falling icicles (IcicleSim): a crack always comes before a fall, whoever rides on regardless is hit, whoever takes the way
    /// they are shown is not, at any speed and on any difficulty; each row hurts once at most; nothing falls for a rider on top.
    /// </summary>
    [TestFixture]
    public class IcicleSimTests
    {
        private const int CourseSeed = 42;
        private static readonly TerrainFeatureSettings On = new TerrainFeatureSettings();

        private sealed class Ride
        {
            public int Hits, Near, Broken, Cracked, Rows, MostOut, Warned;
            public float LeastWarning = 99f, MostAcross;
            public readonly HashSet<int> HitRows = new HashSet<int>();
        }

        private static IcicleSim Sim(Difficulty difficulty = Difficulty.Normal, int seed = 5, int course = CourseSeed)
        {
            var sim = new IcicleSim(seed, course, On);
            sim.SetDifficulty(difficulty);
            return sim;
        }

        // Down the whole tunnel at kmh, u metres from the river's middle; one who dodges steers at most steer m/s across, to where the warning points
        private static Ride Down(IcicleSim sim, float kmh, float u, float steer, float dt = 1f / 60f, bool under = true, float altitude = 0f, float from = 196f)
        {
            var ride = new Ride();
            float speed = kmh / 3.6f, x = IceRiverLayout.CentreX(sim.CourseSeed, 0, 0, from) + u, across = 0f, reaction = 0f;
            double z = IceRiverLayout.Start(0) + from, end = IceRiverLayout.Start(0) + 1985;
            var cracked = new Dictionary<int, double>();
            var rows = new HashSet<int>();
            for (double time = 0; z < end; time += dt)
            {
                float middle = IceRiverLayout.CentreX(sim.CourseSeed, 0, 0, (float)(z - IceRiverLayout.Start(0)));
                sim.Step(dt, new IcicleRider { X = x, CourseZ = z, Speed = speed, LateralSpeed = across, Altitude = altitude, Vulnerable = true, Under = under });

                foreach (int id in sim.Cracked) cracked[id] = time;
                ride.Cracked += sim.Cracked.Count;
                foreach (int id in sim.Landed)
                {
                    Assert.IsTrue(cracked.ContainsKey(id), "it fell without a warning");
                    ride.LeastWarning = Math.Min(ride.LeastWarning, (float)(time - cracked[id]));
                }
                foreach (IcicleEvent e in sim.Events)
                {
                    if (e.Outcome == IcicleOutcome.Hit) ride.Hits++;
                    else if (e.Outcome == IcicleOutcome.NearMiss) ride.Near++;
                    else ride.Broken++;
                }
                foreach (FallingIcicle c in sim.Icicles)
                {
                    rows.Add(c.Row);
                    ride.MostAcross = Math.Max(ride.MostAcross, Math.Abs(c.X - IceRiverLayout.CentreX(sim.CourseSeed, 0, 0, (float)(c.CourseZ - IceRiverLayout.Start(0)))));
                }
                ride.MostOut = Math.Max(ride.MostOut, sim.Icicles.Count);

                float want = 0f;
                if (sim.Warning.Any) ride.Warned++;
                reaction = sim.Warning.Arrows ? reaction + dt : 0f;
                if (steer > 0f && sim.Warning.Arrows && reaction > 0.25f) want = sim.Warning.Left ? -steer : steer;
                else if (steer > 0f && Math.Abs(x - middle) > 16f) want = -Math.Sign(x - middle);
                float most = 9f * dt;           // m/s2 of carving
                across += Math.Max(-most, Math.Min(most, want - across));
                x += across * dt;
                z += speed * dt;
            }
            ride.Rows = rows.Count;
            return ride;
        }

        [Test]
        public void WhoeverRidesStraightOn_IsHitByMany([Values(50f, 80f, 110f, 130f)] float kmh)
        {
            int hits = 0, rows = 0;
            for (int k = 0; k < 8; k++)
            {
                Ride ride = Down(Sim(seed: k + 1), kmh, -10f + 3f * k, 0f);
                hits += ride.Hits;
                rows += ride.Rows;
                Assert.Greater(ride.Rows, 12);
                Assert.LessOrEqual(ride.MostOut, IcicleSim.MaxOut);
                Assert.LessOrEqual(ride.MostAcross, IcicleSim.Furthest + 2f);
                Assert.Greater(ride.LeastWarning, IcicleSim.WarnSeconds, "a crack, and then the fall");
            }
            Assert.Greater(hits / (float)rows, 0.12f, $"{hits} of {rows} rows");
            Assert.Greater(hits / 8f, 3f, "dangerous");
        }

        [Test]
        public void WhoeverTakesTheWayShown_IsHardlyEverHit([Values(50f, 80f, 110f, 130f)] float kmh,
            [Values(Difficulty.Easy, Difficulty.Normal, Difficulty.Hard, Difficulty.Extreme)] Difficulty difficulty)
        {
            int hits = 0, rows = 0;
            for (int k = 0; k < 8; k++)
            {
                Ride ride = Down(Sim(difficulty, k + 1, k * 13 + 1), kmh, -10f + 3f * k, 4.5f);
                hits += ride.Hits;
                rows += ride.Rows;
            }
            Assert.LessOrEqual(hits / (float)rows, 0.01f, $"{hits} of {rows} rows");
        }

        [Test]
        public void ThereIsAlwaysALaneClear()
        {
            foreach (Difficulty difficulty in Difficulties.Order)
            {
                for (int course = 1; course < 6; course++)
                {
                    IcicleSim sim = Sim(difficulty, course, course);
                    double z = IceRiverLayout.Start(0) + 196;
                    for (; z < IceRiverLayout.Start(0) + 1985; z += 0.5)
                    {
                        sim.Step(1f / 60f, new IcicleRider { X = IceRiverLayout.CentreX(course, 0, 0, 200f), CourseZ = z, Speed = 30f, Vulnerable = false, Under = true });
                        if (sim.Cracked.Count == 0) continue;
                        int row = -1;
                        foreach (FallingIcicle c in sim.Icicles) if (c.Id == sim.Cracked[sim.Cracked.Count - 1]) row = c.Row;
                        foreach (FallingIcicle c in sim.Icicles)
                        {
                            if (c.Row == row && c.State != IcicleState.Hanging) Assert.GreaterOrEqual(Math.Abs(c.X - sim.LaneX), IcicleSim.LaneHalf(difficulty) - 0.01f);
                        }
                    }
                }
            }
        }

        [Test]
        public void OnTop_NothingFalls_AndLeavingTheTunnelClearsIt()
        {
            Ride ride = Down(Sim(), 90f, 0f, 0f, under: false);
            Assert.AreEqual(0, ride.Cracked + ride.Hits + ride.Rows);

            IcicleSim sim = Sim();
            var rider = new IcicleRider { X = 0f, CourseZ = IceRiverLayout.Start(0) + 230, Speed = 25f, Vulnerable = true, Under = true };
            for (int i = 0; i < 400 && sim.Icicles.Count == 0; i++)
            {
                sim.Step(0.02f, rider);
                rider.CourseZ += 0.5;
            }
            Assert.Greater(sim.Icicles.Count, 0);
            rider.Under = false;
            sim.Step(0.02f, rider);
            Assert.AreEqual(0, sim.Icicles.Count);
            Assert.IsFalse(sim.Warning.Any);
        }

        [Test]
        public void TheFrameRate_ChangesNothingThatMatters()
        {
            for (int k = 0; k < 4; k++)
            {
                Ride fast = Down(Sim(seed: k), 95f, k * 2f - 3f, 0f, 1f / 144f), slow = Down(Sim(seed: k), 95f, k * 2f - 3f, 0f, 1f / 30f);
                Assert.AreEqual(fast.Rows, slow.Rows);
                Assert.AreEqual(fast.Cracked, slow.Cracked);
                Assert.That(Math.Abs(fast.Hits - slow.Hits), Is.LessThanOrEqualTo(1));
            }
        }

        [Test]
        public void ASlowRider_OnlyBreaksWhatStands()
        {
            int broken = 0;
            for (int k = 0; k < 6; k++)
            {
                Ride ride = Down(Sim(seed: k + 1), 26f, k * 2f - 5f, 0f);
                Assert.AreEqual(0, ride.Hits);
                broken += ride.Broken;
            }
            Assert.Greater(broken, 0);
        }

        [Test]
        public void ARiderInTheAirOverThem_IsNotHit()
        {
            Assert.AreEqual(0, Down(Sim(), 90f, 0f, 0f, altitude: 4f).Hits);
        }

        [Test]
        public void ComingDownThroughAHole_NobodyIsMetByARowTooNear()
        {
            RiverHole h = IceRiverLayout.Hole(CourseSeed, 0, 0, 2);
            Ride ride = Down(Sim(), 110f, h.U, 0f, from: h.V + h.HalfLong);
            Assert.Greater(ride.LeastWarning, IcicleSim.WarnSeconds);
            Assert.Greater(ride.Rows, 5);
        }

        [Test]
        public void TheSameSeeds_GiveTheSameIcicles()
        {
            Ride a = Down(Sim(), 90f, 1f, 0f), b = Down(Sim(), 90f, 1f, 0f);
            Assert.AreEqual(a.Hits, b.Hits);
            Assert.AreEqual(a.Near, b.Near);
            Assert.AreEqual(a.Cracked, b.Cracked);
        }
    }
}
