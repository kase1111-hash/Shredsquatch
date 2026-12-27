using System;
using System.Collections.Generic;
using NUnit.Framework;
using Shredsquatch.Core;
using Shredsquatch.Sasquatch;
using Shredsquatch.UI;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>The signs a run gives of the Sasquatch before it comes (SignSchedule), and the line of footprints each lays (SignPrints).</summary>
    [TestFixture]
    public class SignScheduleTests
    {
        [Test]
        public void EverySign_ComesOnce_AtItsShareOfTheWay_OnEveryDifficulty()
        {
            foreach (Difficulty difficulty in Enum.GetValues(typeof(Difficulty)))
            {
                float spawnKm = ChaseTuning.For(difficulty).SpawnKm;
                var schedule = new SignSchedule();
                schedule.Reset();
                var heard = new List<float>();
                var printed = new List<float>();
                for (int i = 0; i <= 9000; i++)
                {
                    float km = i * 0.001f;
                    if (schedule.WantsPrints(km, spawnKm))
                    {
                        printed.Add(km);
                        schedule.NotePrints();
                    }
                    int sign = schedule.Roar(km, spawnKm);
                    if (sign < 0) continue;
                    Assert.AreEqual(heard.Count, sign);
                    heard.Add(km);
                }
                Assert.AreEqual(SignSchedule.Count, heard.Count, difficulty.ToString());
                Assert.AreEqual(0.2f * spawnKm, heard[0], 0.0021f);
                Assert.AreEqual(0.6f * spawnKm, heard[1], 0.0021f);
                Assert.AreEqual(SignSchedule.Count, printed.Count);
                for (int i = 0; i < printed.Count; i++) Assert.That(heard[i] - printed[i], Is.InRange(0.1f, 0.2f), "the tracks before the roar");
                Assert.Less(heard[1], spawnKm, "before the Sasquatch itself");
            }
        }

        [Test]
        public void OnNormal_TheyAreAtOneAndThreeKilometres()
        {
            Assert.AreEqual(1f, SignSchedule.RoarKm(0, ChaseRules.SpawnKm), 1e-4f);
            Assert.AreEqual(3f, SignSchedule.RoarKm(1, ChaseRules.SpawnKm), 1e-4f);
        }

        [Test]
        public void ARunRiddenOn_IsNotGivenWhatLiesBehindIt()
        {
            var schedule = new SignSchedule();
            foreach ((float km, int left) in new[] { (0.4f, 2), (1.2f, 1), (2.99f, 1), (3.5f, 0), (12f, 0) })
            {
                schedule.Continue(km, 5f);
                int heard = 0;
                for (float at = km; at < km + 8f; at += 0.01f) if (schedule.Roar(at, 5f) >= 0) heard++;
                Assert.AreEqual(left, heard, "ridden on at " + km + " km");
            }

            // A leap past a sign's place leaves it out rather than roar there
            schedule.Reset();
            Assert.AreEqual(-1, schedule.Roar(4.5f, 5f));
            Assert.AreEqual(SignSchedule.Count, schedule.Next);
        }

        [Test]
        public void ItsFootprints_CrossTheSlope_LeftAndRightInTurn()
        {
            foreach (bool right in new[] { true, false })
            {
                float side = right ? 1f : -1f;
                float lastAcross = 0f;
                int middle = 0;
                for (int i = 0; i < SignPrints.Count; i++)
                {
                    SignPrints.At(i, right, out float across, out float down, out float yaw);
                    if (i > 0) Assert.Greater(side * across, side * lastAcross + 0.8f, "always on across the slope");
                    lastAcross = across;
                    Assert.Less(Math.Abs(down), 8f);
                    Assert.Greater(side * Math.Sin(yaw), 0.9, "the toes point where it goes");
                    if (SignPrints.IsMiddle(i))
                    {
                        middle++;
                        Assert.Less(Math.Abs(across), 6f, "where the rider passes");
                    }
                }
                Assert.AreEqual(SignPrints.MiddleCount, middle);
                Assert.Greater(side * lastAcross, 20f);
            }
            foreach (float pace in new[] { 0f, 20f, 50f }) Assert.That(SignPrints.Ahead(pace), Is.InRange(45f, 110f));
        }

        [Test]
        public void ARiderInTurns_PassesOverTheLine()
        {
            // S-turns at 22 m/s, 20 to 40 degrees off the fall line, laid at every moment of them
            foreach (float most in new[] { 20f, 30f, 40f })
            {
                foreach (float period in new[] { 3f, 5f })
                {
                    int over = 0, all = 0;
                    var aim = new SignAim();
                    const float dt = 1f / 30f;
                    float Heading(float at) => most * MathF.PI / 180f * MathF.Sin(2f * MathF.PI * at / period);
                    for (float t = 0f; t < 45f; t += dt)
                    {
                        aim.Feed(22f * MathF.Sin(Heading(t)), 22f * MathF.Cos(Heading(t)), dt);
                        if (t < 15f) continue;
                        float ahead = SignPrints.Ahead(22f * MathF.Cos(Heading(t))), x = 0f, z = 0f;
                        for (float on = t; z < ahead; on += dt)
                        {
                            x += 22f * MathF.Sin(Heading(on)) * dt;
                            z += 22f * MathF.Cos(Heading(on)) * dt;
                        }
                        all++;
                        if (Math.Abs(x - aim.Aside(ahead)) < 22f) over++;
                    }
                    Assert.Greater(over / (float)all, 0.75f, most + " degrees, " + period + " s a turn");
                }
            }
        }

        [Test]
        public void ARiderCrossingTheSlope_IsWaitedFor_AndNeverSentThePrintsFarAside()
        {
            var aim = new SignAim();
            for (int i = 0; i < 300; i++) aim.Feed(20f, 4f, 1f / 30f);
            Assert.IsFalse(aim.Settled(45f));
            Assert.AreEqual(SignAim.MostAside, aim.Aside(45f), 1e-4f);
            for (int i = 0; i < 1800; i++) aim.Feed(1f, 20f, 1f / 30f);
            Assert.IsTrue(aim.Settled(60f));
            Assert.AreEqual(3f, aim.Aside(60f), 0.5f);

            var schedule = new SignSchedule();
            Assert.IsFalse(schedule.LastPrints(0.9f, 5f));
            Assert.IsTrue(schedule.LastPrints(0.95f, 5f));
        }

        [Test]
        public void ItsLines_AreShort()
        {
            foreach (string line in new[] { ChaseText.FarSign, ChaseText.NearSign })
            {
                Assert.LessOrEqual(line.Length, 40);
                Assert.IsFalse(line.Contains("\n"));
            }
        }
    }
}
