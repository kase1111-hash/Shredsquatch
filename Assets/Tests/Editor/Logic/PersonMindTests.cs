using System;
using NUnit.Framework;
using Shredsquatch.Npc;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// The people of the town and the lodge, one at a time: they hop off a rider's line in time and into the room
    /// they have, tumble when touched (however fast the rider), sit a moment, get up and go back; strollers
    /// keep to their way, and nobody steps off the kerb with a car or a rider near.
    /// </summary>
    [TestFixture]
    public class PersonMindTests
    {
        private const float Dt = 1f / 60f;

        private static PersonSpot Stood(PersonActivity activity = PersonActivity.Stand, float left = 1.8f, float right = 1.8f)
        {
            return new PersonSpot { X = 100, Z = 5000, WalkToX = 100, WalkToZ = 5000, Activity = activity, Key = 12, RoomLeft = left, RoomRight = right, SeatHeight = 0.48f };
        }

        private static PersonSpot Walking(PersonActivity activity, double toX, double toZ)
        {
            PersonSpot spot = Stood(activity);
            spot.WalkToX = toX;
            spot.WalkToZ = toZ;
            return spot;
        }

        /// <summary>A rider going straight, x and z on the course, passing somebody.</summary>
        private static PersonWorld Seen(PersonMind mind, double x, double z, float vx, float vz, float height = 0f, bool clear = true)
        {
            return new PersonWorld
            {
                RiderX = (float)(x - mind.X), RiderZ = (float)(z - mind.Z), RiderY = height, RiderVX = vx, RiderVZ = vz, Riding = true, RoadClear = clear
            };
        }

        private static PersonWorld Alone(bool clear = true) => new PersonWorld { RoadClear = clear, RiderZ = 500f };

        [Test]
        public void ARiderComingTheirWay_IsSeenInTime_AndOnlyThen()
        {
            Assert.IsTrue(PersonRules.ComingMyWay(0.4f, -20f, 0f, 15f, 1.6f, out float miss));
            Assert.AreEqual(-0.4f, miss, 1e-4f, "they stand to -x of the rider's line");
            Assert.IsFalse(PersonRules.ComingMyWay(0f, -40f, 0f, 15f, 1.6f, out _), "too far off yet");
            Assert.IsFalse(PersonRules.ComingMyWay(0f, 3f, 0f, 15f, 1.6f, out _), "gone by");
            Assert.IsFalse(PersonRules.ComingMyWay(2f, -20f, 0f, 15f, 1.6f, out _), "well to one side");
            Assert.IsFalse(PersonRules.ComingMyWay(0f, -2f, 0f, 1f, 1.6f, out _), "hardly moving");
            Assert.IsTrue(PersonRules.ComingMyWay(-10f, -10f, 8f, 8f, 1.6f, out _), "across the hill too");
        }

        [Test]
        public void TheHop_GoesWhereThereIsRoom_AndClearsTheLine()
        {
            Assert.Greater(PersonRules.HopAside(0.3f, 1.8f, 1.8f), 0.9f, "on to their own side");
            Assert.Less(PersonRules.HopAside(-0.3f, 1.8f, 1.8f), -0.9f);
            Assert.Less(PersonRules.HopAside(0.3f, 1.8f, 0f), 0f, "a wall there: over to the other");
            Assert.AreEqual(0f, PersonRules.HopAside(0f, 0f, 0.2f), "nowhere to go");
            for (float miss = -1.3f; miss <= 1.3f; miss += 0.1f)
            {
                float step = PersonRules.HopAside(miss, 1.8f, 1.8f);
                Assert.That(Math.Abs(step), Is.InRange(PersonRules.HopLeast, PersonRules.HopMost));
                Assert.GreaterOrEqual(Math.Abs(miss + step), PersonRules.TouchRadius + 0.4f, "clear of the rider from " + miss);
                Assert.LessOrEqual(PersonRules.HopAside(miss, 0.7f, 0.6f), 0.6f + 1e-4f);
                Assert.GreaterOrEqual(PersonRules.HopAside(miss, 0.7f, 0.6f), -0.7f - 1e-4f);
            }
        }

        [Test]
        public void Straight_AtTheHiker_AlwaysGetsHim([Values(4f, 12f, 25f, 40f)] float speed, [Values(-0.6f, 0f, 0.6f)] float off, [Values(PersonActivity.Stand, PersonActivity.Sit)] PersonActivity activity)
        {
            // No room either way (HikerLayout): he may jump, but he comes down where he was
            var mind = new PersonMind();
            mind.Place(Stood(activity, 0f, 0f));
            int touched = 0;
            double z = mind.Z - speed * 3.0;
            for (int i = 0; i < 480; i++)
            {
                mind.Step(Dt, Seen(mind, 100 + off, z, 0f, speed));
                z += speed * Dt;
                if (mind.JustTouched) touched++;
                Assert.AreEqual(100, mind.X, 1.0, "nowhere to go");
            }
            Assert.AreEqual(1, touched);
        }

        [Test]
        public void Straight_AtSomebodyWithRoom_NeverTouchesThem_AtAnySpeed([Values(4f, 12f, 25f, 40f)] float speed, [Values(-0.6f, 0f, 0.5f)] float off,
            [Values(PersonActivity.Stand, PersonActivity.Sit)] PersonActivity activity)
        {
            var mind = new PersonMind();
            mind.Place(Stood(activity));
            bool hopped = false;
            double z = mind.Z - speed * 3.0;
            for (int i = 0; i < 480; i++)
            {
                mind.Step(Dt, Seen(mind, 100 + off, z, 0f, speed));
                z += speed * Dt;
                hopped |= mind.JustHopped;
                Assert.IsFalse(mind.JustTouched, "touched at " + speed);
            }
            Assert.IsTrue(hopped);
            for (int i = 0; i < 300; i++) mind.Step(Dt, Alone());
            Assert.AreEqual(PersonStage.Living, mind.Stage);
            Assert.AreEqual(100, mind.X, 1e-6, "back where they were");
            Assert.AreEqual(activity == PersonActivity.Sit ? 1f : 0f, mind.Sit, "sat down again");
            Assert.AreEqual(0f, PersonRules.Turn(mind.Yaw, 0f), 0.05f, "and facing the same way");
        }

        [Test]
        public void WithNoRoom_TheyTumble_SitUp_AndAreBackAtIt([Values(6f, 20f, 45f)] float speed, [Values(30, 60)] int fps)
        {
            var mind = new PersonMind();
            mind.Place(Stood(PersonActivity.Keeper, 0f, 0.9f));
            // Right behind them, sideways on: no time to hop
            double z = mind.Z - 0.5;
            float dt = 1f / fps;
            mind.Step(dt, Seen(mind, 100, z - speed * dt * 0.3, 0f, 0f));
            mind.Step(dt, Seen(mind, 100, z + speed * dt, 0f, speed));
            Assert.IsTrue(mind.JustTouched);
            Assert.AreEqual(PersonStage.Tumbling, mind.Stage);

            int touched = 0, up = 0;
            float turned = 0f, highest = 0f, down = 0f, time = 0f;
            while (mind.Stage != PersonStage.Living && time < 10f)
            {
                mind.Step(dt, Alone());
                time += dt;
                if (mind.JustTouched) touched++;
                if (mind.JustUp) up++;
                if (mind.Stage == PersonStage.Tumbling)
                {
                    Assert.GreaterOrEqual(mind.Somersault, turned, "forward all the way");
                    turned = mind.Somersault;
                    highest = Math.Max(highest, mind.Lift);
                }
                if (mind.Stage == PersonStage.Down) down += dt;
                Assert.That(mind.X, Is.InRange(100 - 1e-6, 100.9 + 1e-6), "never into the wall");
                Assert.LessOrEqual(Math.Abs(mind.Z - 5000), PersonRules.TumbleCarry);
            }
            Assert.AreEqual(0, touched);
            Assert.AreEqual(1, up, "on their feet once");
            Assert.Greater(turned, 330f);
            Assert.Greater(highest, 0.4f);
            Assert.AreEqual(PersonRules.DownSeconds, down, 0.1f);
            Assert.Less(time, 6f, "soon over");
            Assert.AreEqual(0f, mind.Lift);
            Assert.AreEqual(0f, mind.Somersault);
        }

        [Test]
        public void Touching_IsSwept_ButNotFromOverhead_OrFromAcrossTheHill()
        {
            Assert.IsTrue(PersonRules.Touched(0.2f, 0f, -20f, 0.2f, 0f, 20f), "past in one frame");
            Assert.IsFalse(PersonRules.Touched(0.2f, 2.2f, -1f, 0.2f, 2.2f, 1f), "over their head");
            Assert.IsFalse(PersonRules.Touched(1.2f, 0f, -20f, 1.2f, 0f, 20f), "beside them");
            Assert.IsFalse(PersonRules.Touched(0f, 0f, -40f, 0f, 0f, 40f), "a rider moved by the game has not been through them");

            // One who has stopped among them is company
            var mind = new PersonMind();
            mind.Place(Stood());
            for (int i = 0; i < 120; i++)
            {
                mind.Step(Dt, Seen(mind, 100.2, 5000, 0f, 0.5f));
                Assert.AreEqual(PersonStage.Living, mind.Stage);
            }
        }

        [Test]
        public void InTheTub_NothingMovesThem()
        {
            var mind = new PersonMind();
            mind.Place(Stood(PersonActivity.Soak, 0f, 0f));
            for (int i = -60; i < 60; i++)
            {
                mind.Step(Dt, Seen(mind, 100, 5000 + i * 0.3, 0f, 18f));
                Assert.AreEqual(PersonStage.Living, mind.Stage);
                Assert.AreEqual(1f, mind.Sit);
            }
        }

        [Test]
        public void Strollers_KeepToTheirWay_AndTheirFeetGoWithTheGround()
        {
            var mind = new PersonMind();
            mind.Place(Walking(PersonActivity.Walk, 100, 5025));
            int turns = 0;
            double last = mind.Z, way = 0;
            bool rested = false;
            for (int i = 0; i < 60 * 90; i++)
            {
                mind.Step(Dt, Alone());
                Assert.AreEqual(100, mind.X, 1e-6);
                Assert.That(mind.Z, Is.InRange(5000 - 1e-6, 5025 + 1e-6));
                double step = mind.Z - last;
                Assert.LessOrEqual(Math.Abs(step), PersonRules.StrollSpeed * Dt + 1e-6);
                if (step != 0 && way != 0 && Math.Sign(step) != Math.Sign(way)) turns++;
                if (step != 0) way = step;
                else rested |= mind.Walk == 0f;
                last = mind.Z;
            }
            Assert.That(turns, Is.InRange(2, 5), "to and fro");
            Assert.IsTrue(rested, "with a rest at the ends");

            // One stride of the legs is one stride of the ground
            var other = new PersonMind();
            other.Place(Walking(PersonActivity.Walk, 100, 5400));
            double from = other.Z;
            float turned = 0f, stride = other.Stride;
            for (int i = 0; i < 240; i++)
            {
                other.Step(Dt, Alone());
                float d = other.Stride - stride;
                turned += d < 0f ? d + 2f * MathF.PI : d;
                stride = other.Stride;
            }
            float size = PersonLooks.Get(0).Size;
            Assert.AreEqual(Math.Abs(other.Z - from), turned / (2f * MathF.PI) * NpcPose.WalkStride * size, 0.01);
        }

        [Test]
        public void NobodyStepsOffTheKerb_WithACarOrARiderNear()
        {
            var mind = new PersonMind();
            mind.Place(Walking(PersonActivity.Cross, 119.7, 5000));
            double kerb = mind.X;
            for (int i = 0; i < 1200; i++) mind.Step(Dt, Alone(false));
            Assert.AreEqual(kerb, mind.X, "a car");
            for (int i = 0; i < 1200; i++) mind.Step(Dt, Seen(mind, 110, 4970, 0f, 0f));
            Assert.AreEqual(kerb, mind.X, "a rider just uphill");

            float over = 0f;
            for (int i = 0; i < 1200 && Math.Abs(mind.X - kerb) < 19.6; i++)
            {
                mind.Step(Dt, Alone());
                if (mind.X != kerb) over += Dt;
            }
            Assert.AreEqual(19.7, Math.Abs(mind.X - kerb), 0.2, "over to the other side");
            Assert.AreEqual(19.7f / PersonRules.CrossSpeed, over, 0.3f, "at a trot, no dawdling in the road");

            // Once out in the road they do not stop for what turns up
            var brave = new PersonMind();
            brave.Place(Walking(PersonActivity.Cross, 119.7, 5000));
            for (int i = 0; i < 240; i++) brave.Step(Dt, Alone());
            double middle = brave.X;
            for (int i = 0; i < 60; i++) brave.Step(Dt, Alone(false));
            Assert.Greater(Math.Abs(brave.X - middle), 1.5);
        }

        [Test]
        public void TheFewBodies_GoToThoseJustAhead()
        {
            Assert.Less(PersonRules.Score(0f, 20f), PersonRules.Score(0f, 60f));
            Assert.Less(PersonRules.Score(5f, 20f), PersonRules.Score(40f, 20f));
            Assert.Less(PersonRules.Score(0f, 20f), PersonRules.Score(0f, -15f), "ahead before behind");
            Assert.IsTrue(float.IsPositiveInfinity(PersonRules.Score(0f, PersonRules.Ahead + 1f)));
            Assert.IsTrue(float.IsPositiveInfinity(PersonRules.Score(0f, -PersonRules.Behind - 1f)));

            Assert.IsTrue(PersonRules.Sudden(0f, 20f, 20f));
            Assert.IsFalse(PersonRules.Sudden(0f, 60f, 60f), "far ahead");
            Assert.IsFalse(PersonRules.Sudden(0f, -15f, -15f), "behind");
            Assert.IsFalse(PersonRules.Sudden(50f, 20f, 20f), "in the next street");
            Assert.IsTrue(PersonRules.Sudden(0f, -15f, 25f), "a stroller whose way goes on past the rider");
            Assert.IsTrue(PersonRules.Sudden(0f, 60f, 20f), "or comes back up to them");
            Assert.IsFalse(PersonRules.Sudden(0f, 60f, 100f));
            Assert.IsTrue(float.IsPositiveInfinity(PersonRules.Score(PersonRules.Across + 1f, 10f)));

            // Pairs stay pairs on a phone
            for (int key = -4000; key < 4000; key += 4) Assert.AreEqual(PersonRules.KeptWhenLight(key), PersonRules.KeptWhenLight(key + 1));
        }
    }
}
