using System;
using NUnit.Framework;
using Shredsquatch.Modes;
using Shredsquatch.Player;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// The engine-free parts of being in a building: how long "indoors" outlasts it (IndoorHold), the
    /// forced view and the lens heights (IndoorView), the held-up watchdog (IndoorRescue), and the wind
    /// and the boulders keeping out (WindShelter, WindModel.Lull, AvalancheSim.Clear).
    /// </summary>
    [TestFixture]
    public class IndoorLogicTests
    {
        private const float Dt = 1f / 60f;

        [Test]
        public void Indoors_OutlastsTheZone_ByItsSeconds()
        {
            var hold = new IndoorHold(1f);
            Assert.That(hold.Step(false, Dt), Is.False);
            Assert.That(hold.Step(true, Dt), Is.True);

            // Out for most of the second and in again: it counts from the start
            for (int i = 0; i < 50; i++) Assert.That(hold.Step(false, Dt), Is.True);
            hold.Step(true, Dt);
            int frames = 0;
            while (hold.Step(false, Dt)) frames++;
            Assert.That(frames * Dt, Is.EqualTo(1f).Within(2f * Dt));

            hold.Step(true, Dt);
            for (int i = 0; i < 100; i++) Assert.That(hold.Step(false, 0f), Is.True, "a pause does not count");
            hold.Reset();
            Assert.That(hold.Held, Is.False);
        }

        [Test]
        public void ALowRoof_ForcesTheEyes_AndNoViewIsShorterThanHalfASecond()
        {
            var view = new IndoorView();
            Assert.That(view.Step(true, Dt), Is.True, "at once, the first time");
            Assert.That(view.Forced, Is.True);

            // In and out every 0.1 s: never two changes within half a second
            float since = 0f;
            for (int i = 1; i < 600; i++)
            {
                since += Dt;
                if (!view.Step((i / 6) % 2 == 0, Dt)) continue;
                Assert.That(since, Is.GreaterThanOrEqualTo(IndoorView.HoldSeconds - Dt));
                since = 0f;
            }

            for (int i = 0; i < 60; i++) view.Step(false, Dt);
            Assert.That(view.Forced, Is.False, "out from under it for good");
            view.Step(true, Dt);
            view.Reset();
            Assert.That(view.Forced, Is.False);
            Assert.That(view.Step(true, 0f), Is.True, "after a teleport the next look is free");
        }

        [Test]
        public void TheLens_StaysUnderTheCeiling_AndLooksForTheFloorFromBelowIt()
        {
            float open = float.PositiveInfinity;
            Assert.That(IndoorView.UnderCeiling(5f, open), Is.EqualTo(5f));
            Assert.That(IndoorView.UnderCeiling(5f, 3f), Is.EqualTo(3f - IndoorView.UnderRoof));
            Assert.That(IndoorView.UnderCeiling(1f, 3f), Is.EqualTo(1f));

            Assert.That(IndoorView.ProbeTop(2f, false, open), Is.EqualTo(32f), "as ever on the mountain");
            Assert.That(IndoorView.ProbeTop(2f, true, open), Is.EqualTo(3.5f), "in a court: under the awnings");
            Assert.That(IndoorView.ProbeTop(2f, true, 3f), Is.EqualTo(2.9f), "in a room: under its ceiling");
        }

        [Test]
        public void ARiderHeldUp_ForFourSeconds_IsRescuedOnce()
        {
            var rescue = new IndoorRescue();
            float seconds = 0f;
            // Rocking to and fro within a metre between two walls
            while (!rescue.Tick(true, 10f + 0.45f * MathF.Sin(seconds * 5f), 200f, Dt) && seconds < 10f) seconds += Dt;
            Assert.That(seconds, Is.EqualTo(IndoorRescue.Seconds).Within(1.2f), "a new start when it has moved a metre, not before");
            Assert.That(rescue.Again, Is.False);

            rescue.Rescued();
            Assert.That(rescue.Again, Is.True, "right after, the next goes further");
            for (float t = 0f; t < IndoorRescue.AgainSeconds + 1f; t += Dt) rescue.Tick(true, 0f, 200f + t * 5f, Dt);
            Assert.That(rescue.Again, Is.False);
        }

        [Test]
        public void ARiderPacingAClosedCorner_IsRescued_ButNotOneOnTheirWay()
        {
            // To and fro along a wall 5 m wide at 2 m/s, as the nose swings at each end
            float Paces(float half, float speed, float down)
            {
                var rescue = new IndoorRescue();
                for (float t = 0f; t < 30f; t += Dt)
                {
                    float along = (t * speed) % (4f * half);
                    float x = along < 2f * half ? along - half : 3f * half - along;
                    if (rescue.Tick(true, x, 200f + down * t, Dt)) return t;
                }
                return float.MaxValue;
            }
            Assert.That(Paces(2.4f, 2f, 0f), Is.EqualTo(PacingWatch.Seconds).Within(1.5f));
            Assert.That(Paces(4.5f, 4f, 0f), Is.LessThan(2f * PacingWatch.Seconds), "a wider pocket, faster");
            Assert.That(Paces(2.4f, 2f, 0.35f), Is.EqualTo(float.MaxValue), "turns down a hall, still getting down it");

            var along12 = new IndoorRescue();
            for (float t = 0f; t < 12f; t += Dt) Assert.That(along12.Tick(true, 2f * t, 0f, Dt), Is.False, "one way along a wall 24 m long");
        }

        [Test]
        public void ARiderWhoMoves_OrBrakes_IsLeftAlone()
        {
            var rescue = new IndoorRescue();
            for (float t = 0f; t < 30f; t += Dt) Assert.That(rescue.Tick(true, t * 0.3f, 0f, Dt), Is.False, "0.3 m/s is slow, not stuck");

            for (float t = 0f; t < 30f; t += Dt) Assert.That(rescue.Tick(false, 0f, 0f, Dt), Is.False, "braking, down or outside");

            // Three seconds still, a tap of the brake, three more
            for (int k = 0; k < 2; k++)
            {
                for (float t = 0f; t < 3f; t += Dt) Assert.That(rescue.Tick(true, 0f, 0f, Dt), Is.False);
                rescue.Tick(false, 0f, 0f, Dt);
            }
        }

        [Test]
        public void TheRescueSpots_AreAllAhead_NearestRowFirst()
        {
            float last = 0f;
            for (int i = 0; i < IndoorRescue.SpotCount; i++)
            {
                IndoorRescue.Spot(i, out float dx, out float dz);
                Assert.That(dz, Is.GreaterThanOrEqualTo(4f), "never beside, never uphill");
                Assert.That(dz, Is.GreaterThanOrEqualTo(last));
                Assert.That(MathF.Abs(dx), Is.LessThanOrEqualTo(9f));
                if (i % IndoorRescue.PerRow == 0) Assert.That(dx, Is.EqualTo(0f), "straight ahead first");
                last = dz;
            }
            Assert.That(last, Is.EqualTo(80f));
        }

        [Test]
        public void TheWind_IsGoneWithinHalfASecond_AndBackThreeAfterTheExit()
        {
            var shelter = new WindShelter();
            Assert.That(shelter.Step(false, Dt), Is.EqualTo(1f));

            float t = 0f;
            while (shelter.Step(true, Dt) > 0f && t < 2f) t += Dt;
            Assert.That(t, Is.LessThanOrEqualTo(WindShelter.EaseSeconds + Dt));

            t = 0f;
            while (shelter.Step(false, Dt) <= 0f && t < 10f) t += Dt;
            Assert.That(t, Is.EqualTo(WindShelter.AfterSeconds).Within(2f * Dt));
            for (float s = 0f; s < 0.6f; s += Dt) shelter.Step(false, Dt);
            Assert.That(shelter.Share, Is.EqualTo(1f));
        }

        [Test]
        public void AfterALull_TheNextGust_IsAnnounced()
        {
            for (int seed = 1; seed <= 20; seed++)
            {
                var wind = new WindModel(seed);
                for (int i = 0; i < 60 * 60; i++)
                {
                    wind.Step(Dt, 8f, 1f);
                    if (wind.Phase == GustPhase.Blowing && wind.Strength > 0.9f) break;
                }
                Assert.That(MathF.Abs(wind.Push()), Is.GreaterThan(1f), "a gust is blowing as the rider goes in");

                wind.Lull();
                Assert.That(wind.Push(), Is.EqualTo(0f));
                Assert.That(wind.Phase, Is.EqualTo(GustPhase.Calm));

                float calm = 0f;
                bool warned = false;
                while (wind.Phase != GustPhase.Blowing && calm < 20f)
                {
                    wind.Step(Dt, 8f, 1f);
                    warned |= wind.WarningStarted;
                    calm += Dt;
                }
                Assert.That(warned, Is.True);
                Assert.That(calm, Is.EqualTo(WindModel.MinCalm + WindModel.WarningTime).Within(0.1f));
            }
        }

        [Test]
        public void Indoors_NoBoulderComes_AndNoneIsLeft()
        {
            var sim = new AvalancheSim(42);
            var hold = new IndoorHold(WindShelter.AfterSeconds);
            var rider = new AvalancheRider { Speed = 20f, Vulnerable = true };
            float km = 6f;
            float out0 = -1f;
            for (float t = 0f; t < 120f; t += Dt)
            {
                rider.Z += rider.Speed * Dt;
                bool indoors = t > 30f && t < 70f;
                if (hold.Step(indoors, Dt))
                {
                    sim.Clear();
                    Assert.That(sim.Boulders.Count, Is.EqualTo(0));
                    Assert.That(sim.Events.Count, Is.EqualTo(0), "nothing paid for the ones that went");
                    Assert.That(sim.Spawned.Count, Is.EqualTo(0));
                }
                else
                {
                    sim.Step(Dt, rider, km);
                    if (t >= 70f && out0 < 0f && sim.Spawned.Count > 0) out0 = t;
                }
                if (t > 29f && t < 30f) Assert.That(sim.NextWaveIn, Is.LessThan(AvalancheSim.MaxInterval));
            }
            Assert.That(out0, Is.GreaterThanOrEqualTo(70f + WindShelter.AfterSeconds - 2f * Dt), "none for 3 s after the exit");
            Assert.That(out0, Is.LessThan(70f + WindShelter.AfterSeconds + AvalancheSim.MaxInterval + AvalancheSim.IntervalJitter), "then they carry on");
        }
    }
}
