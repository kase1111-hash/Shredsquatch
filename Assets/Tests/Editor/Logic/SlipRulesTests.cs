using System;
using NUnit.Framework;
using Shredsquatch.Sasquatch;
using Shredsquatch.Npc;
using Shredsquatch.Toys;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// What a peel does to everybody but the player: every spin is of whole turns and starts and ends facing the way
    /// they were, a rider is down and up again soon, and people walking go over and come back to what they were at.
    /// </summary>
    [TestFixture]
    public class SlipRulesTests
    {
        private const float Dt = 1f / 60f;

        [Test]
        public void ARider_IsDownAtOnce_StaysDownWhileSpinning_AndIsUpAtTheEnd()
        {
            Assert.AreEqual(0f, SlipRules.Down(0f));
            Assert.AreEqual(1f, SlipRules.Down(0.25f), 1e-4f);
            for (float t = 0.25f; t < SlipRules.SpinSeconds + SlipRules.SitSeconds; t += Dt) Assert.AreEqual(1f, SlipRules.Down(t), 1e-4f);
            Assert.AreEqual(0f, SlipRules.Down(SlipRules.RiderSeconds));
            Assert.AreEqual(0f, SlipRules.Down(float.NaN));
            Assert.Less(SlipRules.RiderSeconds, 3f, "soon riding on");

            float before = 0f;
            for (float t = 0f; t < SlipRules.RiderSeconds; t += Dt)
            {
                Assert.Less(Math.Abs(SlipRules.Down(t) - before), 0.2f, "no jerk");
                before = SlipRules.Down(t);
            }
        }

        [Test]
        public void TheSasquatch_IsRoundBeforeItsDazeIsOver_OnEveryDifficulty()
        {
            foreach (float daze in new[] { ChaseTuning.Easy.StunSeconds, ChaseTuning.Normal.StunSeconds, ChaseTuning.Hard.StunSeconds, ChaseTuning.Extreme.StunSeconds })
            {
                float length = SlipRules.SasquatchSkid(daze);
                Assert.LessOrEqual(length, daze);
                float turned = SlipRules.Skid(daze - 0.01f, length, SlipRules.SasquatchTurns, 1);
                Assert.IsTrue(turned == 0f || turned > 360f * SlipRules.SasquatchTurns - 15f, $"{turned} degrees at the end of {daze} s");
            }
        }

        [Test]
        public void ARider_GoesRoundInWholeTurns_EitherWay([Values(-1, 1)] int side)
        {
            float before = 0f;
            for (float t = 0f; t < SlipRules.SpinSeconds; t += Dt)
            {
                float turned = SlipRules.Turned(t, side) * side;
                Assert.GreaterOrEqual(turned, before);
                before = turned;
            }
            float all = SlipRules.Turned(SlipRules.SpinSeconds, side);
            Assert.AreEqual(side * 360f * SlipRules.RiderTurns, all, 1e-2f);
            Assert.AreEqual(all, SlipRules.Turned(SlipRules.RiderSeconds, side), 1e-2f, "sat still after it");
        }

        [Test]
        public void ARider_SlidesOn_AndIsStillAsTheSpinEnds([Values(20, 60, 144)] int fps, [Values(3f, 15f, 30f)] float from)
        {
            float dt = 1f / fps, speed = from, way = 0f;
            for (float t = 0f; t < SlipRules.SpinSeconds; t += dt)
            {
                float next = SlipRules.Slide(speed, t, dt);
                Assert.LessOrEqual(next, speed);
                Assert.GreaterOrEqual(next, 0f);
                speed = next;
                way += speed * dt;
            }
            Assert.AreEqual(0f, SlipRules.Slide(speed, SlipRules.SpinSeconds, dt));
            Assert.Less(speed, 0.15f * from, "all but still already");
            Assert.That(way, Is.InRange(0.3f * from, 0.75f * from), "a slide, not a stop");
        }

        [Test]
        public void ASkid_StartsAndEndsFacingTheSameWay()
        {
            foreach ((float length, int turns) in new[]
            {
                (SlipRules.AnimalSeconds, 1), (SlipRules.CarSeconds, 1), (SlipRules.SasquatchSeconds, SlipRules.SasquatchTurns)
            })
            {
                foreach (int side in new[] { -1, 1 })
                {
                    Assert.AreEqual(0f, SlipRules.Skid(-1f, length, turns, side), "not skidding");
                    Assert.AreEqual(0f, SlipRules.Skid(0f, length, turns, side));
                    Assert.AreEqual(0f, SlipRules.Skid(length, length, turns, side), "over");
                    Assert.AreEqual(0f, SlipRules.Skid(float.PositiveInfinity, length, turns, side));
                    float before = 0f;
                    for (float t = 0f; t < length; t += 0.005f)
                    {
                        float yaw = SlipRules.Skid(t, length, turns, side) * side;
                        Assert.GreaterOrEqual(yaw, before);
                        before = yaw;
                    }
                    Assert.AreEqual(360f * turns, before, 3f, "nothing left to jump back");
                }
            }
            Assert.AreEqual(1f, SlipRules.Stagger(0f, 1f));
            Assert.AreEqual(0f, SlipRules.Stagger(1f, 1f));
            Assert.AreEqual(0f, SlipRules.Stagger(-1f, 1f));
        }

        [Test]
        public void SomebodyWalking_GoesOver_SitsUp_AndWalksOn()
        {
            var mind = new PersonMind();
            mind.Place(new PersonSpot
            {
                X = 100, Z = 5000, WalkToX = 100, WalkToZ = 5025, Activity = PersonActivity.Walk, Key = 12, RoomLeft = 1.8f, RoomRight = 1.8f, SeatHeight = 0.48f
            });
            var alone = new PersonWorld { RoadClear = true, RiderZ = 500f };

            int slips = 0;
            for (int i = 0; i < 60 * 60 && slips < 3; i++)
            {
                mind.Step(Dt, alone);
                bool walking = mind.VX * mind.VX + mind.VZ * mind.VZ > 0.05f;
                if (i % 120 != 0 || !walking) continue;

                double at = mind.Z;
                Assert.IsTrue(mind.Slip());
                slips++;
                Assert.AreEqual(PersonStage.Tumbling, mind.Stage);
                Assert.IsFalse(mind.Slip(), "not while they are down");
                float time = 0f;
                while (mind.Stage != PersonStage.Living && time < 10f)
                {
                    mind.Step(Dt, alone);
                    time += Dt;
                    Assert.IsFalse(mind.JustTouched, "the rider had no part in it");
                    Assert.Less(Math.Abs(mind.Z - at), 3.0, "and nowhere else");
                }
                Assert.Less(time, 8f, "back at it");
            }
            Assert.AreEqual(3, slips);
        }

        [Test]
        public void SomebodyStandingOrSitting_HasNothingToSlipWith([Values(PersonActivity.Stand, PersonActivity.Sit)] PersonActivity activity)
        {
            var mind = new PersonMind();
            mind.Place(new PersonSpot { X = 100, Z = 5000, WalkToX = 100, WalkToZ = 5000, Activity = activity, Key = 12, RoomLeft = 1f, RoomRight = 1f, SeatHeight = 0.48f });
            mind.Step(Dt, new PersonWorld { RoadClear = true, RiderZ = 500f });
            Assert.IsFalse(mind.Slip());
            Assert.AreEqual(PersonStage.Living, mind.Stage);
        }
    }
}
