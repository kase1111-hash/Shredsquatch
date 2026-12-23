using System;
using NUnit.Framework;
using Shredsquatch.Core;
using Shredsquatch.Player;
using Shredsquatch.Powerups;
using Shredsquatch.Sasquatch;
using Shredsquatch.Terrain;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// The Sasquatch's pace: its own speed rising with the distance ridden, a step faster every ten
    /// kilometres and with each generation, the rubber band on the course gap, and what that means
    /// for a rider who tucks clean, who crashes about once a minute, and who stays down.
    /// </summary>
    [TestFixture]
    public class SasquatchPaceTests
    {
        private const float Dt = 1f / 60f;
        private const float KmhToMs = 1f / 3.6f;
        private const float Grade = 0.23f;

        // The gentlest (the frozen lake's) and the steepest slope a course is built with
        private const float GentlestGrade = 0.04f;
        private const float SteepestGrade = 0.4501f;

        // How long the claims about a flawless tuck are made for: the whole way to the lodge, and
        // the stretch where it also keeps the red line, and gold skis shake any Sasquatch off
        private const float LongRunKm = 100f;
        private const float RedLineKm = 80f;
        private const float GoldKm = 40f;

        [Test]
        public void Base_RisesWithTheDistance_AndSevenPercentEveryStep()
        {
            Assert.AreEqual(25.5f, ChaseRules.Base(5f, 0), 1e-4f);
            Assert.AreEqual(26.7f, ChaseRules.Base(9f, 0), 1e-4f, "the ramp to the first step");
            Assert.AreEqual(28.89f, ChaseRules.Base(10f, 0), 1e-3f);
            Assert.AreEqual(30.9123f, ChaseRules.Base(20f, 0), 1e-3f);
            Assert.AreEqual(25.5f, ChaseRules.Base(0f, 0), 1e-4f, "before it spawns it runs at its spawn pace");
            for (float km = 5f; km < 200f; km += 0.7f)
            {
                float ramp = Math.Min(30.5f, 25.5f + 0.3f * (km - 5f));
                Assert.GreaterOrEqual(ChaseRules.Base(km, 0), ramp - 1e-4f, km + " km: never slower than the ramp");
            }
            for (int step = 2; step <= 12; step++)
            {
                Assert.AreEqual(1.07f, ChaseRules.Base(step * 10f, 0) / ChaseRules.Base(step * 10f - 10f, 0), 1e-4f, "step " + step);
            }
        }

        [Test]
        public void OnTheLakesIce_ItSlips_AndNowhereElse()
        {
            var on = new TerrainFeatureSettings();
            double lake = CourseMap.SectionStart(CourseSection.Lake, 0);
            Assert.AreEqual(0.9f, ChaseRules.IceScale);
            Assert.AreEqual(0.9f, ChaseRules.Footing(42, on, LakeLayout.SafeX(42, 0, lake + 640), lake + 640), "thick ice");
            LakeLayout.TryArea(42, 0, 0, LakeAreaKind.CurlingApron, 0, out LakeArea apron);
            Assert.AreEqual(1f, ChaseRules.Footing(42, on, apron.CentreX, apron.StartZ + 20), "the snow on the lake");
            Assert.AreEqual(1f, ChaseRules.Footing(42, on, 0, lake + 40), "the bank");
            Assert.AreEqual(1f, ChaseRules.Footing(42, on, 250, lake + 640), "a point");
            Assert.AreEqual(1f, ChaseRules.Footing(42, new TerrainFeatureSettings { Sections = false }, 0, lake + 640));

            var patches = new System.Collections.Generic.List<LakePatch>();
            LakeLayout.PatchesInRect(42, -200, lake, 200, lake + CourseMap.LakeLength, patches);
            Assert.AreEqual(0.9f, ChaseRules.Footing(42, on, 0.5 * (patches[0].MinX + patches[0].MaxX), patches[0].StartZ + 20), "thin ice, which holds it");

            // The glacier's ice is steep, and it has always kept its feet there
            double glacier = 0;
            for (double z = CourseMap.SectionStart(CourseSection.Glacier, 0); glacier == 0; z += 4) if (GlacierLayout.IceAmount(42, on, 0, z) >= 1) glacier = z;
            Assert.AreEqual(1f, ChaseRules.Footing(42, on, 0, glacier));
        }

        [Test]
        public void Steps_AreCountedAtEveryTenKilometres()
        {
            Assert.AreEqual(0, ChaseRules.Step(0f));
            Assert.AreEqual(0, ChaseRules.Step(9.999f));
            Assert.AreEqual(1, ChaseRules.Step(10f));
            Assert.AreEqual(1, ChaseRules.Step(19.999f));
            Assert.AreEqual(10, ChaseRules.Step(100f));
            Assert.AreEqual(0, ChaseRules.Step(-30f));
            Assert.AreEqual(0, ChaseRules.Step(float.NaN));
        }

        /// <summary>The pace before the steps came in, kept here to compare with.</summary>
        private static float Before(float km, int generation, float gap, bool down, float grade)
        {
            float b = Math.Min(30.5f, 25.5f + 0.3f * Math.Max(0f, km - 5f)) * (float)Math.Pow(1.05, generation);
            float run;
            if (down)
            {
                run = b * ChaseRules.Band(gap, true);
            }
            else
            {
                run = Math.Min(b, 30.5f) * ChaseRules.Band(gap, false);
                if (gap > 300f) run = Math.Min(run, Math.Min(32.9f, Math.Max(b, 32.25f * (float)Math.Pow(1.05, generation))));
            }
            return Math.Min(44f, run * BoardSpeed.ChasePace(grade));
        }

        private static readonly float[] Gaps = { 10f, 100f, 150f, 220f, 300f, 450f, 700f, 900f, 999f };

        [Test]
        public void BeforeTheFirstStep_TheChaseIsAsItWas()
        {
            for (float km = 5f; km < 9.995f; km += 0.0499f)
            for (int gen = 0; gen <= 4; gen++)
            foreach (float gap in Gaps)
            foreach (bool down in new[] { false, true })
            for (float g = 0f; g <= 0.2301f; g += 0.01f)
            {
                float grade = Math.Min(g, 0.23f);
                Assert.AreEqual(Before(km, gen, gap, down, grade), ChaseRules.Pace(km, gen, gap, down, grade), 1e-3f,
                    km + " km, generation " + gen + ", " + gap + " m, grade " + grade + (down ? ", down" : ""));
            }
        }

        [Test]
        public void TheChase_IsNeverSlowerThanItWas_AndFasterEveryStep()
        {
            for (int gen = 0; gen <= 6; gen++)
            foreach (float gap in Gaps)
            foreach (bool down in new[] { false, true })
            {
                string at = "generation " + gen + ", " + gap + " m" + (down ? ", down" : "");
                for (float km = 5f; km <= LongRunKm; km += 0.5f)
                {
                    Assert.GreaterOrEqual(ChaseRules.Pace(km, gen, gap, down, Grade), Before(km, gen, gap, down, Grade) - 1e-3f, at + ", " + km + " km");
                }

                // Every step is felt behind a rider who is up, however little; behind one who is
                // down until the top pace has grown as far as it does
                for (int step = 1; step <= 10; step++)
                {
                    float last = ChaseRules.Pace(step * 10f - 0.01f, gen, gap, down, Grade);
                    float next = ChaseRules.Pace(step * 10f, gen, gap, down, Grade);
                    if (last >= ChaseRules.MaxPace) Assert.AreEqual(ChaseRules.MaxPace, next, 1e-4f, at);
                    else if (down || gap <= ChaseRules.MatchGap || step < 8) Assert.Greater(next, last, at + ", step " + step);
                    else Assert.GreaterOrEqual(next, last - 1e-4f, at + ", step " + step);
                }
            }
        }

        [Test]
        public void ThePaces_AreTheOnesTheStepsWereTunedTo()
        {
            // The first Sasquatch on the main grade: at the red line behind a rider who is up...
            Assert.AreEqual(28.3f, ChaseRules.Pace(9.9f, 0, 300f, false, Grade), 0.05f);
            Assert.AreEqual(30.3f, ChaseRules.Pace(10f, 0, 300f, false, Grade), 0.05f, "7 % more at the first step");
            Assert.AreEqual(32.3f, ChaseRules.Pace(20f, 0, 300f, false, Grade), 0.05f);
            Assert.AreEqual(32.4f, ChaseRules.Pace(30f, 0, 300f, false, Grade), 0.05f);
            Assert.AreEqual(33.6f, ChaseRules.Pace(100f, 0, 300f, false, Grade), 0.05f);

            // ...and on one who is down
            Assert.AreEqual(44.0f, ChaseRules.Pace(9.9f, 0, 200f, true, Grade), 0.05f);
            Assert.AreEqual(46.2f, ChaseRules.Pace(10f, 0, 200f, true, Grade), 0.05f);
            Assert.AreEqual(48.5f, ChaseRules.Pace(20f, 0, 200f, true, Grade), 0.05f);
            Assert.AreEqual(50.9f, ChaseRules.Pace(30f, 0, 200f, true, Grade), 0.05f);
        }

        [Test]
        public void Base_EachGenerationIsFivePercentFaster()
        {
            for (int gen = 1; gen <= 6; gen++)
            {
                Assert.AreEqual(ChaseRules.Base(12f, gen - 1) * 1.05f, ChaseRules.Base(12f, gen), 1e-3f, "generation " + gen);
            }
            Assert.AreEqual(ChaseRules.Base(12f, 0), ChaseRules.Base(12f, -3), 1e-5f, "a negative generation reads as 0");
        }

        [Test]
        public void Band_HitsItsKnots()
        {
            Assert.AreEqual(0.9f, ChaseRules.Band(0f, false), 1e-5f);
            Assert.AreEqual(0.9f, ChaseRules.Band(150f, false), 1e-5f);
            Assert.AreEqual(1.0f, ChaseRules.Band(300f, false), 1e-5f);
            Assert.AreEqual(1.3f, ChaseRules.Band(650f, false), 1e-5f);
            Assert.AreEqual(1.3f, ChaseRules.Band(700f, false), 1e-5f);
            Assert.AreEqual(1.3f, ChaseRules.Band(750f, false), 1e-5f);
            Assert.AreEqual(1.0f, ChaseRules.Band(1000f, false), 1e-5f);
            Assert.AreEqual(1.0f, ChaseRules.Band(5000f, false), 1e-5f);
            Assert.AreEqual(1.0f, ChaseRules.Band(float.NaN, false), 1e-5f);
        }

        [Test]
        public void Band_NeverSteps_RisesThenFalls()
        {
            float last = ChaseRules.Band(0f, false);
            for (float gap = 0.5f; gap <= 1200f; gap += 0.5f)
            {
                float band = ChaseRules.Band(gap, false);
                Assert.Less(Math.Abs(band - last), 0.005f, "a step at " + gap + " m");
                if (gap <= 700f) Assert.GreaterOrEqual(band, last - 1e-6f, "falls before 700 m, at " + gap);
                if (gap >= 750f && gap <= 1000f) Assert.LessOrEqual(band, last + 1e-6f, "rises after 750 m, at " + gap);
                last = band;
            }
        }

        [Test]
        public void Band_WhileTheRiderIsDown_IsAtLeastTheDownBand()
        {
            for (float gap = 0f; gap <= 1200f; gap += 10f)
            {
                Assert.GreaterOrEqual(ChaseRules.Band(gap, true), ChaseRules.DownBand, gap + " m");
            }
        }

        [Test]
        public void Pace_StaysInItsRange()
        {
            float[] gaps = { -50f, 0f, 100f, 300f, 700f, 999f, 5000f };
            for (float km = 0f; km < 100f; km += 3.3f)
            {
                for (int gen = 0; gen < 12; gen++)
                {
                    foreach (float gap in gaps)
                    {
                        for (float g = 0f; g <= 0.8f; g += 0.05f)
                        {
                            float up = ChaseRules.Pace(km, gen, gap, false, g);
                            float down = ChaseRules.Pace(km, gen, gap, true, g);
                            Assert.That(up, Is.InRange(0f, ChaseRules.TopPace(km)));
                            Assert.That(down, Is.InRange(0f, ChaseRules.TopPace(km)));
                        }
                    }
                }
            }

            // The top pace grows from today's 158 km/h with the steps, and stays under the 60 m/s
            // past which the Sasquatch's legs take a move for a teleport
            Assert.AreEqual(44f, ChaseRules.TopPace(9.9f), 1e-4f);
            Assert.AreEqual(46.2f, ChaseRules.TopPace(10f), 1e-3f);
            Assert.AreEqual(ChaseRules.MaxPace, ChaseRules.TopPace(500f), 1e-4f);
            Assert.Less(ChaseRules.MaxPace, 60f);
            // Nonsense in never gives nonsense out
            float[] odd = { ChaseRules.Pace(float.NaN, 0, 300f, false, 0.2f), ChaseRules.Pace(10f, 0, float.NaN, false, 0.2f),
                ChaseRules.Pace(10f, 0, 300f, false, float.NaN), ChaseRules.Pace(10f, 0, float.NaN, true, float.NaN) };
            foreach (float pace in odd) Assert.That(pace, Is.InRange(0f, ChaseRules.MaxPace));
        }

        [Test]
        public void Pace_FarBehind_IsHeldToTheFarPace()
        {
            // Past the match gap its banded pace is held to FarPace (or its own pace, if higher), so
            // real speed gets away from it; close in, or with the rider down, it is not held
            float g = 0.2f;
            float scale = BoardSpeed.ChasePace(g);
            Assert.AreEqual(ChaseRules.FarPace * scale, ChaseRules.Pace(9f, 0, 700f, false, g), 1e-3f);
            Assert.AreEqual(ChaseRules.FarPace * 1.01f * 1.01f * scale, ChaseRules.Pace(20f, 0, 700f, false, g), 1e-3f, "two steps on");
            Assert.AreEqual(ChaseRules.FarPaceCap * 1.01f * 1.01f * 1.01f * scale, ChaseRules.Pace(30f, 3, 700f, false, g), 1e-3f,
                "a later, faster one closes faster from far back, up to the far cap");
            Assert.AreEqual(ChaseRules.FarPaceMost * scale, ChaseRules.Pace(100f, 3, 700f, false, g), 1e-3f, "and the cap stops growing");
            Assert.Greater(ChaseRules.Pace(20f, 1, 700f, false, g), ChaseRules.Pace(20f, 0, 700f, false, g),
                "the next one closes faster from far back");
            Assert.AreEqual(Math.Min(ChaseRules.TopPace(20f), ChaseRules.Base(20f, 0) * ChaseRules.DownBand * scale),
                ChaseRules.Pace(20f, 0, 700f, true, g), 1e-3f);
            Assert.AreEqual(ChaseRules.Ceiling(20f) * ChaseRules.NearBand * scale, ChaseRules.Pace(20f, 0, 100f, false, g), 1e-3f);
            Assert.Greater(ChaseRules.FarPace, ChaseRules.BaseCap, "far back it still closes on a rider at its own pace");
        }

        [Test]
        public void AFlawlessRider_HoldsTheRedLine()
        {
            // Its pace, banded 1 at the red zone's edge, never out-runs a rider tucked at top speed
            // for the first 80 km. From there it hunts from inside the red...
            for (float g = GentlestGrade; g <= SteepestGrade; g += 0.01f)
            {
                float rider = TuckSpeed(g);
                Assert.LessOrEqual(ChaseRules.Pace(RedLineKm - 0.01f, 0, ChaseRules.RedZone, false, g), rider + 1e-3f, "grade " + g);
            }
            Assert.Greater(ChaseRules.Pace(LongRunKm, 0, ChaseRules.RedZone, false, Grade), TuckSpeed(Grade));
        }

        [Test]
        public void AFlawlessTuck_IsNeverRunDown()
        {
            // ...but close by it eases off, and there no Sasquatch out-runs a flawless tuck the whole
            // way to the lodge and on, on the gentlest snow of the course or the steepest
            for (float km = 5f; km <= LongRunKm + 20f; km += 0.5f)
            for (int gen = 0; gen <= 8; gen += 2)
            for (float g = GentlestGrade; g <= SteepestGrade; g += 0.01f)
            foreach (float gap in new[] { 0f, 75f, ChaseRules.NearGap })
            {
                Assert.Less(ChaseRules.Pace(km, gen, gap, false, g), TuckSpeed(g), km + " km, generation " + gen + ", grade " + g + ", " + gap + " m");
            }

            // At the steepest, late in a long run: 28.1 m/s against the tuck's 30.9 down the course
            Assert.AreEqual(28.15f, ChaseRules.Pace(LongRunKm, 0, 100f, false, 0.45f), 0.05f);
            Assert.AreEqual(30.9f, TuckSpeed(0.45f), 0.05f);
        }

        [Test]
        public void SteepSnow_SlowsItOnlyBehindARiderWhoIsUp()
        {
            Assert.AreEqual(1f, ChaseRules.SlopeShare(0f), 1e-6f);
            Assert.AreEqual(1f, ChaseRules.SlopeShare(0.23f), 1e-6f);
            Assert.AreEqual(1f, ChaseRules.SlopeShare(float.NaN), 1e-6f);
            Assert.AreEqual(1.0529f / 1.2025f, ChaseRules.SlopeShare(0.45f), 1e-4f);
            Assert.AreEqual(ChaseRules.SlopeShare(0.45f), ChaseRules.SlopeShare(-0.45f), 1e-6f);

            Assert.AreEqual(ChaseRules.Ceiling(50f) * ChaseRules.NearBand * BoardSpeed.ChasePace(0.45f) * ChaseRules.SlopeShare(0.45f),
                ChaseRules.Pace(50f, 0, 100f, false, 0.45f), 1e-3f);
            Assert.AreEqual(Math.Min(ChaseRules.TopPace(10f), ChaseRules.Base(10f, 0) * ChaseRules.DownBand * BoardSpeed.ChasePace(0.45f)),
                ChaseRules.Pace(10f, 0, 100f, true, 0.45f), 1e-3f, "a fall costs as much on steep snow");
        }

        [Test]
        public void EveryGeneration_LetsAFlawlessTuckHoldTheRedLine_AndGoldSkisGetAway()
        {
            // However many Sasquatches came before, the one at the red zone's edge never out-runs a
            // flawless tuck for the first 80 km, and far back it never out-runs a gold-ski tuck for
            // the first 40 (after that it takes stomps or Nitro as well), on every grade
            for (int gen = 0; gen <= 6; gen++)
            {
                for (float km = 5f; km < RedLineKm; km += 2.5f)
                {
                    for (float g = GentlestGrade; g <= SteepestGrade; g += 0.01f)
                    {
                        float flawless = TuckSpeed(g);
                        float gold = BoardSpeed.Top(120f * KmhToMs, g, SpeedPerks.GoldSkisScale) / (1f + g * g);
                        string at = "generation " + gen + ", " + km + " km, grade " + g;
                        Assert.LessOrEqual(ChaseRules.Pace(km, gen, ChaseRules.RedZone, false, g), flawless + 1e-3f, at);
                        if (km >= GoldKm) continue;
                        foreach (float gap in new[] { 700f, 900f, 999f })
                        {
                            Assert.Less(ChaseRules.Pace(km, gen, gap, false, g), gold, at + ", " + gap + " m");
                        }
                    }
                }
            }
        }

        [Test]
        public void ACleanTuck_IsClosedOnButNotCaught()
        {
            float rider = TuckSpeed(Grade);

            // A minute from the far start at 5 km: closed on, but still out of the red
            float gap = Hunt(5f, 800f, 60f, rider, null, out bool caught60);
            Assert.IsFalse(caught60);
            Assert.Greater(gap, ChaseRules.RedZone);
            Assert.Less(gap, 800f, "it closes in");

            // Fifteen minutes from the run's first gap: never caught
            Hunt(5f, ChaseRules.FirstGap, 900f, rider, null, out bool caught);
            Assert.IsFalse(caught, "a clean tuck must never be caught");

            // ...and the longer the run, the closer it settles: its equilibrium band falls
            float last = float.MaxValue;
            for (float km = 5f; km <= 25f; km += 5f)
            {
                float band = rider / (ChaseRules.Base(km, 0) * BoardSpeed.ChasePace(Grade));
                Assert.LessOrEqual(band, last + 1e-6f, km + " km");
                last = band;
            }
        }

        [Test]
        public void ACrashAMinute_IsCaught()
        {
            // A 20 degree weave with a wipeout every 60 s: 1.4 s tumbling, 0.2 settling and 0.7
            // getting up, then off again from 35 km/h
            float cosWeave = (float)Math.Cos(20.0 * Math.PI / 180.0);
            float effective = Grade * cosWeave;
            float top = BoardSpeed.Top(120f * KmhToMs, effective, 1f);
            float speed = top;
            float clock = 0f;
            float downFor = 0f;
            Func<float, (float move, bool down)> rider = dt =>
            {
                clock += dt;
                if (clock >= 60f)
                {
                    clock -= 60f;
                    downFor = 1.4f + 0.2f + 0.7f;
                }
                if (downFor > 0f)
                {
                    downFor -= dt;
                    if (downFor <= 0f) speed = 35f * KmhToMs;
                    return (0f, true);
                }
                speed = BoardSpeed.Step(speed, BoardSpeed.SlopeAngle(effective), 15f, true, 1.5f, false, 0.5f, false, top, 1f, dt, 1f);
                return (speed / (1f + effective * effective) * cosWeave, false);
            };

            Hunt(5f, ChaseRules.FirstGap, 900f, 0f, rider, out bool caught);
            Assert.IsTrue(caught, "a rider who crashes about once a minute is caught within 15 minutes");
        }

        [Test]
        public void ItSpawnsWhereTheGameSaysItDoes()
        {
            Assert.AreEqual(Constants.Sasquatch.SpawnDistance, ChaseRules.SpawnKm);
            Assert.Greater(ChaseRules.FirstGap, ChaseRules.RedZone, "the first one starts out of the red");
        }

        private static float TuckSpeed(float grade)
        {
            return BoardSpeed.Top(120f * KmhToMs, grade, 1f) / (1f + grade * grade);
        }

        /// <summary>
        /// The probe's loop: the rider moves on (at a steady speed, or as the model says), the
        /// Sasquatch eases toward its pace at 2 per second on the same grade. Returns the last gap.
        /// </summary>
        private static float Hunt(float km, float gap0, float seconds, float steady,
            Func<float, (float move, bool down)> model, out bool caught)
        {
            double rider = 0.0;
            double sasquatch = -gap0;
            float pace = ChaseRules.Pace(km, 0, gap0, false, Grade);
            caught = false;
            for (float t = 0f; t < seconds; t += Dt)
            {
                float move = steady;
                bool down = false;
                if (model != null) (move, down) = model(Dt);
                rider += move * Dt;
                float gap = (float)(rider - sasquatch);
                float target = ChaseRules.Pace(km + (float)(rider / 1000.0), 0, gap, down, Grade);
                pace += (target - pace) * Math.Min(1f, 2f * Dt);
                sasquatch += pace * Dt;
                if (rider - sasquatch <= 3.0)
                {
                    caught = true;
                    return 0f;
                }
            }
            return (float)(rider - sasquatch);
        }
    }
}
