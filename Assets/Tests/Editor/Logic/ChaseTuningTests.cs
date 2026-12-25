using NUnit.Framework;
using Shredsquatch.Core;
using Shredsquatch.Sasquatch;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// What a difficulty changes in the chase: nothing on Normal; on Hard a Sasquatch that settles close
    /// and closes harder from far, though not on the rider's heels; on Extreme one that does all of that sooner and closer; on Easy one that is slower at everything.
    /// </summary>
    [TestFixture]
    public class ChaseTuningTests
    {
        private const float Grade = ChaseRules.SlopeGrade;
        private static readonly float[] Kms = { 5f, 9.9f, 10f, 25f, 47f, 75f, 99f };

        [Test]
        public void EachDifficulty_HasItsOwn()
        {
            Assert.AreSame(ChaseTuning.Normal, ChaseTuning.For(Difficulty.Normal));
            Assert.AreSame(ChaseTuning.Easy, ChaseTuning.For(Difficulty.Easy));
            Assert.AreSame(ChaseTuning.Hard, ChaseTuning.For(Difficulty.Hard));
            Assert.AreSame(ChaseTuning.Extreme, ChaseTuning.For(Difficulty.Extreme));
        }

        [Test]
        public void Normal_IsTheRulesOwnNumbers()
        {
            ChaseTuning t = ChaseTuning.Normal;
            CollectionAssert.AreEqual(
                new[] { ChaseRules.NearGap, ChaseRules.MatchGap, ChaseRules.FarStart, ChaseRules.FarEnd, ChaseRules.NearBand, ChaseRules.DownBand },
                new[] { t.NearGap, t.MatchGap, t.FarStart, t.FarEnd, t.NearBand, t.DownBand });
            CollectionAssert.AreEqual(new[] { 1f, 1f, 1f, ChaseRules.CeilingStep }, new[] { t.PaceScale, t.CeilingScale, t.FarScale, t.CeilingStep });
            CollectionAssert.AreEqual(
                new[] { ChaseRules.GiveUpSeconds, ChaseRules.GiveUpRestSeconds, ChaseRules.FirstGap, ChaseRules.RespawnMinGap, ChaseRules.RespawnMaxGap, ChaseRules.RespawnMinSeconds, ChaseRules.RespawnMaxSeconds },
                new[] { t.GiveUpSeconds, t.GiveUpRest, t.FirstGap, t.RespawnMinGap, t.RespawnMaxGap, t.RespawnMinSeconds, t.RespawnMaxSeconds });
            Assert.IsTrue(float.IsPositiveInfinity(t.DownPaceMost), "nothing but the top pace holds it at a fallen rider");
            Assert.AreEqual(450f, t.LodgeMinGap);
            Assert.AreEqual(600f, t.LodgeMaxGap);
            Assert.AreEqual(250f, t.PutBackGap);
            Assert.AreEqual(ChaseRules.SpawnKm, t.SpawnKm);
            Assert.AreEqual(Constants.Targets.StunSeconds, t.StunSeconds);
            Assert.AreEqual(Constants.Targets.StunImmunitySeconds, t.StunRest);
        }

        [Test]
        public void Extreme_IsPastHardInEverything_ButHoldsAFlawlessTuckOffStill()
        {
            const float Tuck = 31.66f;
            ChaseTuning hard = ChaseTuning.Hard, extreme = ChaseTuning.Extreme;
            foreach (float km in Kms)
            {
                float gap = SettlesAt(km, Tuck, extreme);
                Assert.That(gap, Is.InRange(90f, 160f), "at " + km + " km");
                Assert.Less(gap, SettlesAt(km, Tuck, hard) - 40f, "at " + km + " km");
                foreach (float far in new[] { 90f, 110f, 200f, 260f, 400f, 550f, 700f })
                {
                    Assert.GreaterOrEqual(Pace(km, far, false, extreme), Pace(km, far, false, hard), far + " m at " + km + " km");
                }
                Assert.Greater(Pace(km, 150f, false, extreme), Pace(km, 150f, false, hard), "where the two of them settle, at " + km + " km");
                Assert.Less(Pace(km, 20f, false, extreme), Tuck, "right behind a tuck it gains nothing");
            }

            Assert.IsTrue(float.IsPositiveInfinity(extreme.GiveUpSeconds), "it never gives up either");
            foreach ((float more, float less, string what) in new[]
            {
                (hard.SpawnKm, extreme.SpawnKm, "comes sooner"), (hard.FirstGap, extreme.FirstGap, "first"),
                (hard.RespawnMinGap, extreme.RespawnMinGap, "next"), (hard.RespawnMaxGap, extreme.RespawnMaxGap, "next at most"),
                (hard.RespawnMinSeconds, extreme.RespawnMinSeconds, "rest"), (hard.RespawnMaxSeconds, extreme.RespawnMaxSeconds, "rest at most"),
                (hard.LodgeMinGap, extreme.LodgeMinGap, "lodge"), (hard.LodgeMaxGap, extreme.LodgeMaxGap, "lodge at most"),
                (hard.PutBackGap, extreme.PutBackGap, "put back"), (hard.StunSeconds, extreme.StunSeconds, "dazed"),
                (extreme.StunRest, hard.StunRest, "and not again for longer")
            })
            {
                Assert.Greater(more, less, what);
            }
            // Never so near that the rider cannot have seen it coming, nor closer than it settles
            Assert.GreaterOrEqual(extreme.PutBackGap, 100f);
            Assert.GreaterOrEqual(extreme.FirstGap, 250f);
            Assert.GreaterOrEqual(extreme.SpawnKm, 2f, "a run has a start before it has a chase");
        }

        [Test]
        public void Hard_SettlesClose_WhereNormalHangsBack()
        {
            // A flawless tuck covers 31.66 m/s of the main grade (ChaseRules.FarPace)
            const float Tuck = 31.66f;
            foreach (float km in Kms)
            {
                float hard = SettlesAt(km, Tuck, ChaseTuning.Hard);
                Assert.That(hard, Is.InRange(120f, 260f), "at " + km + " km");
                Assert.Less(hard, SettlesAt(km, Tuck, ChaseTuning.Normal), "at " + km + " km");
            }
        }

        [Test]
        public void Hard_ClosesFasterFromFar_ButNotOnTheRidersHeels()
        {
            foreach (float km in Kms)
            {
                foreach (float gap in new[] { 200f, 260f, 400f, 550f, 700f })
                {
                    Assert.Greater(Pace(km, gap, false, ChaseTuning.Hard), Pace(km, gap, false, ChaseTuning.Normal), gap + " m at " + km + " km");
                }
                Assert.Less(Pace(km, 20f, false, ChaseTuning.Hard), Pace(km, 20f, false, ChaseTuning.Normal), "a tuck still holds it off");
            }
        }

        [Test]
        public void TheRunAtAFallenRider_IsHeld_ButAFallGainsNothing()
        {
            foreach (ChaseTuning tuning in new[] { ChaseTuning.Hard, ChaseTuning.Easy, ChaseTuning.Extreme })
            {
                foreach (float km in Kms)
                {
                    for (int generation = 0; generation < 6; generation++)
                    {
                        for (float gap = 0f; gap <= 1000f; gap += 25f)
                        {
                            float down = ChaseRules.Pace(km, generation, gap, true, Grade, tuning);
                            float up = ChaseRules.Pace(km, generation, gap, false, Grade, tuning);
                            Assert.GreaterOrEqual(down, up - 1e-4f);
                            Assert.LessOrEqual(down, System.Math.Max(tuning.DownPaceMost, up) + 1e-4f);
                        }
                    }
                }
            }
        }

        [Test]
        public void Easy_IsSlowerEverywhere()
        {
            foreach (float km in Kms)
            {
                for (float gap = 0f; gap <= 1000f; gap += 25f)
                {
                    Assert.AreEqual(0.9f * Pace(km, gap, false, ChaseTuning.Normal), Pace(km, gap, false, ChaseTuning.Easy), 0.01f, gap + " m at " + km + " km");
                    Assert.Less(Pace(km, gap, true, ChaseTuning.Easy), Pace(km, gap, true, ChaseTuning.Normal));
                }
            }
        }

        [Test]
        public void TheBands_HaveNoSteps()
        {
            foreach (ChaseTuning tuning in new[] { ChaseTuning.Hard, ChaseTuning.Easy, ChaseTuning.Extreme })
            {
                for (float gap = 0f; gap < 1100f; gap += 0.5f)
                {
                    Assert.AreEqual(ChaseRules.Band(gap, false, tuning), ChaseRules.Band(gap + 0.5f, false, tuning), 0.005f, "at " + gap);
                }
            }
        }

        private static float Pace(float km, float gap, bool down, ChaseTuning tuning) => ChaseRules.Pace(km, 0, gap, down, Grade, tuning);

        /// <summary>The gap (m) at which it runs no faster than a rider at this speed (m/s along the course).</summary>
        private static float SettlesAt(float km, float speed, ChaseTuning tuning)
        {
            float gap = tuning.FarEnd;
            while (gap > 0f && Pace(km, gap, false, tuning) > speed) gap--;
            return gap;
        }
    }
}
