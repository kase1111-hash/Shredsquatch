using System;
using NUnit.Framework;
using Shredsquatch.Core;
using Shredsquatch.Player;
using Shredsquatch.Powerups;
using Shredsquatch.Sasquatch;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// The Sasquatch's pace: its own speed rising with the distance ridden and each generation, the
    /// rubber band on the course gap, and what that means for a rider who tucks clean, who crashes
    /// about once a minute, and who stays down.
    /// </summary>
    [TestFixture]
    public class SasquatchPaceTests
    {
        private const float Dt = 1f / 60f;
        private const float KmhToMs = 1f / 3.6f;
        private const float Grade = 0.23f;

        [Test]
        public void Base_RisesWithTheDistanceToItsCap()
        {
            Assert.AreEqual(25.5f, ChaseRules.Base(5f, 0), 1e-4f);
            Assert.AreEqual(27.0f, ChaseRules.Base(10f, 0), 1e-4f);
            Assert.AreEqual(30.0f, ChaseRules.Base(20f, 0), 1e-4f);
            Assert.AreEqual(25.5f, ChaseRules.Base(0f, 0), 1e-4f, "before it spawns it runs at its spawn pace");
            for (float km = 21.7f; km < 200f; km += 0.7f)
            {
                Assert.AreEqual(30.5f, ChaseRules.Base(km, 0), 1e-4f, km + " km");
            }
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
                            Assert.That(up, Is.InRange(0f, ChaseRules.MaxPace));
                            Assert.That(down, Is.InRange(0f, ChaseRules.MaxPace));
                        }
                    }
                }
            }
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
            Assert.AreEqual(ChaseRules.FarPace * scale, ChaseRules.Pace(20f, 0, 700f, false, g), 1e-3f);
            Assert.AreEqual(ChaseRules.FarPaceCap * scale, ChaseRules.Pace(30f, 3, 700f, false, g), 1e-3f,
                "a later, faster one closes faster from far back, up to the far cap");
            Assert.Greater(ChaseRules.Pace(30f, 1, 700f, false, g), ChaseRules.Pace(30f, 0, 700f, false, g),
                "the next one closes faster from far back");
            Assert.AreEqual(Math.Min(ChaseRules.MaxPace, ChaseRules.Base(20f, 0) * ChaseRules.DownBand * scale),
                ChaseRules.Pace(20f, 0, 700f, true, g), 1e-3f);
            Assert.AreEqual(ChaseRules.Base(20f, 0) * ChaseRules.NearBand * scale, ChaseRules.Pace(20f, 0, 100f, false, g), 1e-3f);
            Assert.Greater(ChaseRules.FarPace, ChaseRules.BaseCap, "far back it still closes on a rider at its own pace");
        }

        [Test]
        public void AFlawlessRider_HoldsTheRedLine()
        {
            // Its own pace, banded 1 at the red zone's edge, never out-runs a rider tucked at top speed
            for (float g = 0.15f; g <= 0.3001f; g += 0.01f)
            {
                float rider = BoardSpeed.Top(120f * KmhToMs, g, 1f) / (1f + g * g);
                Assert.LessOrEqual(ChaseRules.Base(100f, 0) * BoardSpeed.ChasePace(g), rider + 1e-3f, "grade " + g);
            }
        }

        [Test]
        public void EveryGeneration_LetsAFlawlessTuckHoldTheRedLine_AndGoldSkisGetAway()
        {
            // However many Sasquatches came before, the one at the red zone's edge never out-runs a
            // flawless tuck, and far back it never out-runs a gold-ski tuck, on every grade
            for (int gen = 0; gen <= 6; gen++)
            {
                for (float km = 5f; km <= 100f; km += 2.5f)
                {
                    for (float g = 0.15f; g <= 0.3001f; g += 0.01f)
                    {
                        float flawless = TuckSpeed(g);
                        float gold = BoardSpeed.Top(120f * KmhToMs, g, SpeedPerks.GoldSkisScale) / (1f + g * g);
                        string at = "generation " + gen + ", " + km + " km, grade " + g;
                        Assert.LessOrEqual(ChaseRules.Pace(km, gen, ChaseRules.RedZone, false, g), flawless + 1e-3f, at);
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
