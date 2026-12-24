using System;
using System.Collections.Generic;
using NUnit.Framework;
using Shredsquatch.Core;
using Shredsquatch.Player;
using Shredsquatch.Terrain;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// The frozen lake as it rides, with the board's own arithmetic (BoardSpeed.Step, IceGrip) on the lake's own
    /// slope and ice: nobody is ever stuck on the flat, whoever comes in at a ride crosses every thin patch faster
    /// than any difficulty asks (58 km/h, Extreme's), and whoever starts again after a fall has the room to get there.
    /// </summary>
    [TestFixture]
    public class LakeRideTests
    {
        private const float Dt = 1f / 30f;
        private const float Pull = 15f, TuckBonus = 1.5f, Kmh = 3.6f;

        // The speed each difficulty's thin ice holds from (km/h)
        private const double Easy = 25, Normal = 40, Hard = 50, Extreme = 58;

        private static readonly TerrainFeatureSettings On = new TerrainFeatureSettings();
        private static readonly int[] Seeds = { 1, 7, 42, 2026 };

        // Straight down from (x, z) to the end of the lake: the seconds it took, and the slowest on thin ice (km/h)
        private static double Ride(int seed, double x, double z, double kmh, bool tuck, out double slowestOnThin, out double endKmh)
        {
            double end = CourseMap.SectionEnd(CourseSection.Lake, CourseMap.CycleOf(z)), t = 0;
            float speed = (float)(kmh / Kmh), top = 120f / Kmh;
            slowestOnThin = double.MaxValue;
            while (z < end && t < 400)
            {
                float grade = (float)CourseMap.Grade(z);
                float grip = IceGrip.Grip((float)GlacierLayout.IceAmount(seed, On, x, z));
                if (LakeLayout.ThinAt(seed, x, z)) slowestOnThin = Math.Min(slowestOnThin, speed * Kmh);
                top = BoardSpeed.HoldTop(top, BoardSpeed.Top(120f / Kmh, grade, 1f), Dt);
                speed = BoardSpeed.Step(speed, BoardSpeed.SlopeAngle(grade), Pull, tuck, TuckBonus, false, 0.5f, false, top, 1f, Dt, grip);
                z += speed / Math.Sqrt(1 + grade * grade) * Dt;
                t += Dt;
            }
            endKmh = speed * Kmh;
            return t;
        }

        [Test]
        public void LetGoAnywhere_AtAStandstill_ARiderReachesTheCouloir()
        {
            double longest = 0;
            foreach (int seed in Seeds)
            {
                double start = CourseMap.SectionStart(CourseSection.Lake, 0);
                for (double u = -250; u <= 250; u += 25)
                {
                    for (double v = 0; v < CourseMap.LakeLength; v += 61)
                    {
                        double t = Ride(seed, u, start + v, 0, false, out _, out double kmh);
                        Assert.Less(t, 150, $"seed {seed} from ({u}, {v})");
                        Assert.Greater(kmh, 15, $"seed {seed} from ({u}, {v})");
                        longest = Math.Max(longest, t);
                    }
                }
            }
            TestContext.WriteLine($"the longest way off the lake from a standstill, nothing pressed: {longest:F0} s");
        }

        [Test]
        public void ComingInAtARide_NothingPressed_TheIceAlwaysHolds()
        {
            double slowest = double.MaxValue;
            foreach (int seed in Seeds)
            {
                for (int cycle = 0; cycle < 2; cycle++)
                {
                    for (double x = -190; x <= 190; x += 6)
                    {
                        foreach (double kmh in new[] { 50.0, 80, 120 })
                        {
                            Ride(seed, x, CourseMap.SectionStart(CourseSection.Lake, cycle), kmh, false, out double thin, out _);
                            Assert.GreaterOrEqual(thin, Extreme, $"seed {seed} lake {cycle}, x {x}, in at {kmh} km/h");
                            slowest = Math.Min(slowest, thin);
                        }
                    }
                }
            }
            TestContext.WriteLine($"the slowest over thin ice of who came in at 50 km/h or more: {slowest:F0} km/h");
        }

        [Test]
        public void TheLake_IsNeitherARaceNorAWait()
        {
            double start = CourseMap.SectionStart(CourseSection.Lake, 0);
            double coasting = Ride(42, LakeLayout.SafeX(42, 0, start), start, 80, false, out _, out double kmh);
            Assert.That(coasting, Is.InRange(55, 75), "seconds from bank to bank");
            Assert.That(kmh, Is.InRange(60, 85));
            double tucked = Ride(42, LakeLayout.SafeX(42, 0, start), start, 120, true, out _, out _);
            Assert.That(tucked, Is.InRange(34, 50));
        }

        [Test]
        public void StartingAgainAfterAFall_InATuck_TheNextThinIceHolds()
        {
            // From the closest a rider is ever stood up above a patch, and from everywhere further up
            double atRunway = double.MaxValue;
            int starts = 0;
            foreach (int seed in Seeds)
            {
                double start = CourseMap.SectionStart(CourseSection.Lake, 0);
                for (double x = -250; x <= 250; x += 7)
                {
                    for (double v = 4; v < 820; v += 8)
                    {
                        double z = start + v;
                        if (LakeLayout.BlocksRider(seed, On, x, z)) continue;
                        starts++;
                        Ride(seed, x, z, WipeoutRules.RestartKmh, true, out double thin, out _);
                        Assert.GreaterOrEqual(thin, Normal, $"seed {seed} from ({x}, {v})");
                        atRunway = Math.Min(atRunway, thin);
                    }
                }
            }
            Assert.Greater(starts, 5000);
            TestContext.WriteLine($"{starts} places to start again: the slowest on the next thin ice, in a tuck, {atRunway:F0} km/h");
            Assert.Greater(WipeoutRules.RestartKmh, Easy, "on Easy the restart itself is fast enough");
        }

        [Test]
        public void FromHardOn_AStartFromTheSafeLine_NeedsNoThinIceAtAll()
        {
            // Hard's 50, let alone Extreme's 58, takes longer to reach than the Runway: there the way on is a gate, and one is always near
            foreach (int seed in Seeds)
            {
                double start = CourseMap.SectionStart(CourseSection.Lake, 0);
                for (double v = 100; v < 1180; v += 10)
                {
                    double x = LakeLayout.SafeX(seed, 0, start + v);
                    for (double z = start + v; z < start + 1180; z += 4)
                    {
                        Assert.IsFalse(LakeLayout.ThinAt(seed, LakeLayout.SafeX(seed, x, z), z));
                    }
                }
            }
        }

        [Test]
        public void TheIceThatIsRidden_IsTheIceTheseSpeedsAreFor()
        {
            Assert.AreEqual(Easy, ThinIceRules.Holds(Difficulty.Easy));
            Assert.AreEqual(Normal, ThinIceRules.Holds(Difficulty.Normal));
            Assert.AreEqual(Hard, ThinIceRules.Holds(Difficulty.Hard));
            Assert.AreEqual(Extreme, ThinIceRules.Holds(Difficulty.Extreme));
        }

        [Test]
        public void ADawdler_GoesInOnce_AtEveryPatchAndDifficulty_AndIsStoodUpPastTheField()
        {
            foreach (int seed in Seeds)
            {
                double start = CourseMap.SectionStart(CourseSection.Lake, 0);
                foreach (Difficulty difficulty in Difficulties.Order)
                {
                    // Held at a walk down the middle of a patch: in it goes, long before its far edge
                    var patches = new List<LakePatch>();
                    LakeLayout.PatchesInRect(seed, -200, start, 200, start + CourseMap.LakeLength, patches);
                    foreach (LakePatch p in patches)
                    {
                        double x = (p.MinX + p.MaxX) * 0.5, z = p.StartZ;
                        float strain = 0f;
                        while (z < p.EndZ && !ThinIceRules.Breaks(strain))
                        {
                            strain = ThinIceRules.Step(strain, 18f, LakeLayout.ThinAt(seed, x, z), difficulty, false, Dt);
                            z += 18 / Kmh * Dt;
                        }
                        Assert.IsTrue(ThinIceRules.Breaks(strain), $"seed {seed} {difficulty}: across at a walk");
                        Assert.IsTrue(LakeLayout.TryOutOfWater(seed, x, z, out double outX, out double outZ));
                        Assert.Greater(outZ, p.EndZ, "past the ice that broke");
                        Assert.IsFalse(LakeLayout.ThinWithin(seed, outX, outZ, 40, out _), "and none near where they stand up");
                    }
                }
            }
        }

        [Test]
        public void EveryPatch_IsCrossedInAFewSeconds()
        {
            foreach (int seed in Seeds)
            {
                double start = CourseMap.SectionStart(CourseSection.Lake, 0);
                var patches = new List<LakePatch>();
                LakeLayout.PatchesInRect(seed, -200, start, 200, start + CourseMap.LakeLength, patches);
                foreach (LakePatch p in patches)
                {
                    Assert.LessOrEqual((p.EndZ - p.StartZ) / (Normal / Kmh), 4.0, "at Normal's own limit");
                    Assert.LessOrEqual((p.EndZ - p.StartZ) / (73 / Kmh), 2.2, "at the lake's cruise");
                }
            }
        }
    }
}
