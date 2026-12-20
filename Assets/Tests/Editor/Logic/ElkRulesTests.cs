using System;
using System.Collections.Generic;
using NUnit.Framework;
using Shredsquatch.Wildlife;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// How an elk herd is made up and stands, and how it scatters: a fan of headings spread 30-60
    /// degrees apart (closer when the threat beside or below leaves less room), every one away
    /// from the threat, across or down the slope and never up it.
    /// </summary>
    [TestFixture]
    public class ElkRulesTests
    {
        private const float Eps = 1e-3f;

        [Test]
        public void ANaturalHerd_IsThreeToFive()
        {
            var sizes = new HashSet<int>();
            for (int i = 0; i < 1000; i++)
            {
                int size = ElkRules.HerdSize(i / 1000.0);
                Assert.That(size, Is.InRange(ElkRules.MinHerd, ElkRules.MaxHerd));
                sizes.Add(size);
            }
            Assert.AreEqual(3, sizes.Count, "every size from three to five comes up");
            Assert.AreEqual(ElkRules.MaxHerd, ElkRules.HerdSize(1.0), "a roll of one stays in range");
            Assert.AreEqual(3, ElkRules.MinHerd);
            Assert.AreEqual(5, ElkRules.MaxHerd);
        }

        [Test]
        public void AScriptedHerd_IsClampedToOneToFive()
        {
            Assert.AreEqual(1, ElkRules.ClampCount(-2));
            Assert.AreEqual(1, ElkRules.ClampCount(0));
            Assert.AreEqual(3, ElkRules.ClampCount(3));
            Assert.AreEqual(5, ElkRules.ClampCount(9));
        }

        [Test]
        public void TheBull_LeadsAHerdOfTwoOrMore()
        {
            Assert.AreEqual(CritterKind.ElkCow, ElkRules.KindOf(0, 1), "a lone elk is a cow");
            Assert.AreEqual(CritterKind.ElkBull, ElkRules.KindOf(0, 2));
            Assert.AreEqual(CritterKind.ElkBull, ElkRules.KindOf(0, 5));
            for (int i = 1; i < 5; i++) Assert.AreEqual(CritterKind.ElkCow, ElkRules.KindOf(i, 5));
        }

        [Test]
        public void Gallops_AndRuns_StayInTheirRanges()
        {
            for (int i = 0; i <= 100; i++)
            {
                double roll = i / 100.0;
                Assert.That(ElkRules.GallopSpeed(roll), Is.InRange(12f, 16f));
                Assert.That(ElkRules.RunSeconds(roll), Is.InRange(6f, 10f));
            }
            Assert.AreEqual(12f, ElkRules.GallopSpeed(0.0), Eps);
            Assert.AreEqual(6f, ElkRules.RunSeconds(0.0), Eps);
        }

        [Test]
        public void Spread_IsThirtyToSixty_AndTheFanNeverTooWide()
        {
            for (int count = 1; count <= ElkRules.MaxHerd; count++)
            {
                for (int i = 0; i <= 20; i++)
                {
                    float spread = ElkRules.Spread(i / 20.0, count);
                    Assert.That(spread, Is.InRange(ElkRules.SpreadMin, ElkRules.SpreadMax), "count " + count);
                    Assert.LessOrEqual(spread * (count - 1), ElkRules.FanMax + Eps, "count " + count);
                }
            }
            Assert.AreEqual(60f, ElkRules.Spread(0.999999, 2), 0.01f, "a small herd may spread wide");
            Assert.AreEqual(30f, ElkRules.Spread(0.0, 5), Eps);
        }

        [Test]
        public void AwayYaw_PointsFromTheThreatToTheHerd()
        {
            Assert.AreEqual(0f, ElkRules.AwayYaw(0f, 10f, 45f), Eps, "threat uphill: run downhill");
            Assert.AreEqual(90f, ElkRules.AwayYaw(10f, 0f, 45f), Eps, "threat to the -X side: run to +X");
            Assert.AreEqual(-90f, ElkRules.AwayYaw(-10f, 0f, 45f), Eps);
            Assert.AreEqual(180f, Math.Abs(ElkRules.AwayYaw(0f, -10f, 45f)), Eps, "threat downhill: away is uphill");
            Assert.AreEqual(45f, ElkRules.AwayYaw(0f, 0f, 45f), Eps, "a threat on top of the herd: the fallback");
        }

        [Test]
        public void Lateral_IsToTheRightOfTheLine()
        {
            Assert.AreEqual(1f, ElkRules.Lateral(0f, 1f, 0f), Eps, "heading downhill, +X is on the right");
            Assert.AreEqual(-1f, ElkRules.Lateral(0f, -1f, 0f), Eps);
            Assert.AreEqual(1f, ElkRules.Lateral(90f, 0f, -1f), Eps, "heading to +X, -Z is on the right");
            Assert.AreEqual(0f, ElkRules.Lateral(0f, 0f, 5f), Eps, "on the line");
        }

        [Test]
        public void Headings_AllPointAwayFromTheThreat()
        {
            var lateral = new float[ElkRules.MaxHerd];
            var headings = new float[ElkRules.MaxHerd];
            for (int away = -180; away < 180; away += 5)
            {
                for (int count = 1; count <= ElkRules.MaxHerd; count++)
                {
                    for (int r = 0; r <= 10; r++)
                    {
                        Fill(lateral, count, r);
                        float spread = ElkRules.Spread(r / 10.0, count);
                        ElkRules.Scatter(away, count, spread, lateral, headings);

                        for (int i = 0; i < count; i++)
                        {
                            float off = Math.Abs(ElkRules.DeltaAngle(away, headings[i]));
                            Assert.LessOrEqual(off, ElkRules.AwayLimit + Eps,
                                "away " + away + ", count " + count + ": heading " + headings[i] + " runs back toward the threat");
                            Assert.That(headings[i], Is.GreaterThan(-180f).And.LessThanOrEqualTo(180f));
                        }
                    }
                }
            }
        }

        [Test]
        public void NoElk_RunsUpTheSlope_WhateverTheThreat()
        {
            var lateral = new float[ElkRules.MaxHerd];
            var headings = new float[ElkRules.MaxHerd];
            for (int away = -180; away <= 180; away += 5)
            {
                for (int count = 1; count <= ElkRules.MaxHerd; count++)
                {
                    for (int r = 0; r <= 10; r++)
                    {
                        Fill(lateral, count, r - away);
                        ElkRules.Scatter(away, count, ElkRules.Spread(r / 10.0, count), lateral, headings);

                        for (int i = 0; i < count; i++)
                        {
                            Assert.LessOrEqual(Math.Abs(headings[i]), ElkRules.UphillLimit + Eps,
                                "away " + away + ", count " + count + ": heading " + headings[i] + " runs up the slope");
                        }
                    }
                }
            }
        }

        [Test]
        public void AThreatStraightBelow_SendsTheHerdAcrossTheSlope()
        {
            // The rider gone by below the herd, or a throw from down there: away is straight uphill
            float away = ElkRules.AwayYaw(0f, -10f, 0f);
            Assert.AreEqual(180f, away, Eps);

            var lateral = new float[ElkRules.MaxHerd];
            var headings = new float[ElkRules.MaxHerd];
            for (int count = 1; count <= ElkRules.MaxHerd; count++)
            {
                for (int r = 0; r <= 10; r++)
                {
                    Fill(lateral, count, 7 * r + count);
                    ElkRules.Scatter(away, count, ElkRules.Spread(r / 10.0, count), lateral, headings);

                    string label = "count " + count + ", roll " + r;
                    float furthestUp = 0f;
                    for (int i = 0; i < count; i++)
                    {
                        // Across the slope, a little up at most, and still away from the threat
                        Assert.LessOrEqual(Math.Abs(headings[i]), ElkRules.UphillLimit + Eps, label);
                        Assert.LessOrEqual(Math.Abs(ElkRules.DeltaAngle(away, headings[i])), ElkRules.AwayLimit + Eps, label);
                        furthestUp = Math.Max(furthestUp, Math.Abs(headings[i]));

                        // Nobody crosses: the further left of the away line an elk stands, the further left it runs
                        for (int j = 0; j < count; j++)
                        {
                            if (lateral[j] < lateral[i])
                            {
                                Assert.Less(ElkRules.DeltaAngle(away, headings[j]), ElkRules.DeltaAngle(away, headings[i]) + Eps, label);
                            }
                        }
                    }

                    // ...as far from the threat as the uphill limit lets it go
                    Assert.AreEqual(ElkRules.UphillLimit, furthestUp, Eps, label);
                }
            }
        }

        [Test]
        public void Headings_SpreadThirtyToSixtyApart_OrCloserWhereTheThreatLeavesLessRoom()
        {
            var lateral = new float[ElkRules.MaxHerd];
            var headings = new float[ElkRules.MaxHerd];
            var sorted = new List<float>();
            for (int away = -180; away < 180; away += 15)
            {
                for (int count = 2; count <= ElkRules.MaxHerd; count++)
                {
                    for (int r = 0; r <= 10; r++)
                    {
                        Fill(lateral, count, r + away);
                        float spread = ElkRules.Spread(r / 10.0, count);
                        ElkRules.Scatter(away, count, spread, lateral, headings);

                        // Evenly spread, as given, unless the fan is wider than the room between running
                        // back at the threat and running up the slope: then it fills that room
                        bool fits = spread * (count - 1) <= Room(away) + Eps;
                        float expected = fits ? spread : Room(away) / (count - 1);

                        // Measured round the away line, so the fan does not wrap
                        sorted.Clear();
                        for (int i = 0; i < count; i++) sorted.Add(ElkRules.DeltaAngle(away, headings[i]));
                        sorted.Sort();
                        for (int i = 1; i < count; i++)
                        {
                            float gap = sorted[i] - sorted[i - 1];
                            Assert.AreEqual(expected, gap, 0.01f, "away " + away + ", count " + count);
                            if (fits) Assert.That(gap, Is.InRange(ElkRules.SpreadMin - 0.01f, ElkRules.SpreadMax + 0.01f));
                        }
                    }
                }
            }

            // Only a threat beside or below the herd narrows the fan
            Assert.AreEqual(2f * ElkRules.AwayLimit, Room(0f), Eps);
            Assert.GreaterOrEqual(Room(25f), ElkRules.FanMax);
        }

        [Test]
        public void Headings_FanOutAroundTheAwayLine_WhenThatIsDownOrAcrossTheSlope()
        {
            var lateral = new float[ElkRules.MaxHerd];
            var headings = new float[ElkRules.MaxHerd];
            for (int away = -90; away <= 90; away += 10)
            {
                for (int count = 1; count <= ElkRules.MaxHerd; count++)
                {
                    Fill(lateral, count, away);
                    float spread = ElkRules.Spread(0.5, count);
                    ElkRules.Scatter(away, count, spread, lateral, headings);
                    string label = "away " + away + ", count " + count;

                    if (Math.Abs(away) + 0.5f * spread * (count - 1) <= ElkRules.UphillLimit)
                    {
                        float mean = 0f;
                        for (int i = 0; i < count; i++) mean += ElkRules.DeltaAngle(away, headings[i]);
                        mean /= count;
                        Assert.AreEqual(0f, mean, 0.01f, label + ": the fan is centred on the away line");
                    }
                    else
                    {
                        // Centred, its uphill end would run up the slope: that end runs along the limit instead
                        float furthestUp = float.MinValue;
                        for (int i = 0; i < count; i++) furthestUp = Math.Max(furthestUp, Math.Sign(away) * headings[i]);
                        Assert.AreEqual(ElkRules.UphillLimit, furthestUp, Eps, label + ": as near the away line as the slope allows");
                    }
                }
            }
        }

        [Test]
        public void Headings_TurnAcrossTheSlope_RatherThanStraightUphill()
        {
            var lateral = new float[ElkRules.MaxHerd];
            var headings = new float[ElkRules.MaxHerd];
            foreach (float away in new[] { 180f, -170f, 160f, -135f, 125f })
            {
                for (int count = 1; count <= ElkRules.MaxHerd; count++)
                {
                    Fill(lateral, count, count);
                    ElkRules.Scatter(away, count, ElkRules.Spread(0.5, count), lateral, headings);

                    // Every elk across the slope or down it, on the away line's side
                    for (int i = 0; i < count; i++)
                    {
                        Assert.LessOrEqual(Math.Abs(headings[i]), ElkRules.UphillLimit + Eps, "away " + away + ", count " + count);
                        Assert.GreaterOrEqual(Math.Sign(away) * headings[i], 0f, "away " + away + ", count " + count);
                    }

                    // The fan's middle, as a direction: never more uphill than the threat's straight-away line
                    double x = 0.0;
                    double z = 0.0;
                    for (int i = 0; i < count; i++)
                    {
                        double radians = headings[i] * Math.PI / 180.0;
                        x += Math.Sin(radians);
                        z += Math.Cos(radians);
                    }
                    float middle = (float)(Math.Atan2(x, z) * 180.0 / Math.PI);
                    Assert.Less(Math.Abs(middle), Math.Abs(away) + Eps, "away " + away + ", count " + count);
                    Assert.LessOrEqual(Math.Abs(middle), ElkRules.UphillLimit + Eps);
                }
            }

            // A lone elk with the threat straight below runs across and a little up, not straight up
            ElkRules.Scatter(180f, 1, ElkRules.SpreadMin, lateral, headings);
            Assert.AreEqual(ElkRules.UphillLimit, Math.Abs(headings[0]), Eps);
        }

        [Test]
        public void Headings_GoToTheElkOnTheirSide_SoNobodyCrosses()
        {
            var headings = new float[3];
            ElkRules.Scatter(0f, 3, 45f, new[] { -4f, 0f, 4f }, headings);
            Assert.Less(headings[0], headings[1], "the elk on the left runs left");
            Assert.Less(headings[1], headings[2]);
            Assert.AreEqual(-45f, headings[0], Eps);
            Assert.AreEqual(45f, headings[2], Eps);

            ElkRules.Scatter(0f, 3, 45f, new[] { 4f, 0f, -4f }, headings);
            Assert.Greater(headings[0], headings[1], "mirrored herd, mirrored fan");
            Assert.Greater(headings[1], headings[2]);

            ElkRules.Scatter(0f, 3, 45f, new[] { 1f, 1f, 1f }, headings);
            Assert.AreEqual(-45f, headings[0], Eps, "standing level: by order");
            Assert.AreEqual(0f, headings[1], Eps);
            Assert.AreEqual(45f, headings[2], Eps);
        }

        [Test]
        public void Arrange_KeepsTheElkApartButTogether()
        {
            var dx = new float[ElkRules.MaxHerd];
            var dz = new float[ElkRules.MaxHerd];
            for (int seed = 1; seed <= 40; seed++)
            {
                for (int key = 0; key < 25; key++)
                {
                    for (int count = 1; count <= ElkRules.MaxHerd; count++)
                    {
                        ElkRules.Arrange(count, seed * 7919, key * 131, dx, dz);
                        float cx = 0f;
                        float cz = 0f;
                        for (int i = 0; i < count; i++)
                        {
                            cx += dx[i];
                            cz += dz[i];

                            float nearest = float.MaxValue;
                            for (int j = 0; j < count; j++)
                            {
                                if (j == i) continue;
                                float distance = (float)Math.Sqrt((dx[i] - dx[j]) * (dx[i] - dx[j]) + (dz[i] - dz[j]) * (dz[i] - dz[j]));
                                Assert.GreaterOrEqual(distance, ElkRules.SpacingMin - Eps, "two elk on top of each other");
                                nearest = Math.Min(nearest, distance);
                            }
                            if (count > 1) Assert.LessOrEqual(nearest, ElkRules.SpacingMax + Eps, "an elk away on its own");
                        }
                        Assert.AreEqual(0f, cx / count, 1e-3f, "centred");
                        Assert.AreEqual(0f, cz / count, 1e-3f, "centred");
                    }
                }
            }
        }

        [Test]
        public void Arrange_IsTheSameForTheSameHerd()
        {
            var ax = new float[ElkRules.MaxHerd];
            var az = new float[ElkRules.MaxHerd];
            var bx = new float[ElkRules.MaxHerd];
            var bz = new float[ElkRules.MaxHerd];
            ElkRules.Arrange(5, 1234, 2100, ax, az);
            ElkRules.Arrange(5, 1234, 2100, bx, bz);
            CollectionAssert.AreEqual(ax, bx);
            CollectionAssert.AreEqual(az, bz);

            ElkRules.Arrange(5, 1234, 2150, bx, bz);
            CollectionAssert.AreNotEqual(ax, bx, "another herd stands another way");
        }

        [Test]
        public void MemberYaw_TurnsAWayFromTheHerdsFacing_WithinTheJitter()
        {
            bool varied = false;
            for (int i = 0; i < ElkRules.MaxHerd; i++)
            {
                float yaw = ElkRules.MemberYaw(90f, 35f, 77, 1000, i);
                Assert.LessOrEqual(Math.Abs(ElkRules.DeltaAngle(90f, yaw)), 35f + Eps);
                if (Math.Abs(yaw - 90f) > 1f) varied = true;
            }
            Assert.IsTrue(varied, "not all facing exactly the same way");
            Assert.AreEqual(170f, ElkRules.MemberYaw(170f, 0f, 77, 1000, 0), Eps);
        }

        [Test]
        public void Angles_WrapIntoAHalfTurnEitherWay()
        {
            Assert.AreEqual(180f, ElkRules.Wrap180(-180f), Eps);
            Assert.AreEqual(-170f, ElkRules.Wrap180(190f), Eps);
            Assert.AreEqual(10f, ElkRules.Wrap180(370f), Eps);
            Assert.AreEqual(20f, ElkRules.DeltaAngle(170f, -170f), Eps);
            Assert.AreEqual(-20f, ElkRules.DeltaAngle(-170f, 170f), Eps);
        }

        // Where the elk stand across the line: a little different for every case
        private static void Fill(float[] lateral, int count, int salt)
        {
            for (int i = 0; i < count; i++) lateral[i] = (float)Math.Sin(salt * 12.9898 + i * 78.233) * 6f;
        }

        // How wide a fan fits between running back at a threat that way (AwayLimit) and running
        // up the slope (UphillLimit), degrees
        private static float Room(float away)
        {
            float off = Math.Abs(ElkRules.Wrap180(away));
            return Math.Min(2f * ElkRules.AwayLimit, ElkRules.AwayLimit + ElkRules.UphillLimit - off);
        }
    }
}
