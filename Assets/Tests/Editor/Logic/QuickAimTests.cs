using System;
using NUnit.Framework;
using Shredsquatch.Throwing;
using Shredsquatch.Wildlife;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// A quick throw goes the way the rider travels across the snow (or the way the view looks when
    /// it is turned well away), comes down on the snow ahead of the rider on any slope at any speed,
    /// near for a tap and far for a full throw, carries over lips and mogul crests on the way, and a
    /// small cone round its line finds the Sasquatch, a running bear or anything else that can be hit
    /// near it: the same cone whatever the strength, which sets how far along it a target may be. In first person it starts
    /// where the view can see it. The rider's motion is built as SnowboardPhysics builds it: the
    /// flat facing times the speed, laid onto the snow's plane at the feet.
    /// </summary>
    [TestFixture]
    public class QuickAimTests
    {
        private const float Step = 1f / 120f;
        private const float Deg = 180f / MathF.PI;

        /// <summary>ProjectileThrower aims at the Sasquatch's chest, this far over its feet.</summary>
        private const float SasquatchChest = 1.8f;

        private static readonly Float3 Ahead = new Float3(0f, 0f, 1f);

        // From the feet of a rider facing +Z (right, up, forward): the first-person eye, the riding
        // hand, and the toy rifle's muzzle
        private static readonly Float3 Eye = new Float3(0f, 1.54f, 0.075f);
        private static readonly Float3 Hand = new Float3(0.32f, 0.86f, 0.23f);
        private static readonly Float3 Muzzle = new Float3(0.2f, 1.3f, 0.55f);

        /// <summary>How near a snowball's middle must pass to the bear's for the throw to hit it.</summary>
        private static readonly float BearReach = CritterSize.Of(CritterKind.Bear).HitRadius + ThrowTuning.SnowballRadius;
        private static readonly float BearMiddle = CritterSize.Of(CritterKind.Bear).HitCentreY;

        private static Ballistics.SnowHeight Snow(Func<float, float, float> height)
        {
            return (float x, float z, out float y) =>
            {
                y = height(x, z);
                return true;
            };
        }

        private static float Dot(Float3 a, Float3 b) => a.X * b.X + a.Y * b.Y + a.Z * b.Z;

        private static Float3 Unit(Float3 a) => a * (1f / a.Length);

        private static float Across(Float3 a, Float3 b) => new Float3(a.X - b.X, 0f, a.Z - b.Z).FlatLength;

        private static float Elevation(Float3 v) => MathF.Atan2(v.Y, v.FlatLength) * Deg;

        /// <summary>The snow's normal at (x, z), from its heights half a metre either side.</summary>
        private static Float3 Normal(Func<float, float, float> snow, float x, float z)
        {
            const float e = 0.5f;
            return Unit(new Float3(snow(x - e, z) - snow(x + e, z), 2f * e, snow(x, z - e) - snow(x, z + e)));
        }

        /// <summary>The rider's motion: the flat facing times the speed, laid onto the snow's plane at the feet.</summary>
        private static Float3 Motion(Func<float, float, float> snow, Float3 feet, Float3 facing, float speed)
        {
            Float3 n = Normal(snow, feet.X, feet.Z);
            Float3 f = facing * speed;
            return f - n * Dot(f, n);
        }

        /// <summary>A point on the rider (right, up, forward from the feet) in the world, the rider facing a flat facing.</summary>
        private static Float3 At(Float3 feet, Float3 facing, Float3 local)
        {
            var right = new Float3(facing.Z, 0f, -facing.X);
            return feet + right * local.X + new Float3(0f, local.Y, 0f) + facing * local.Z;
        }

        /// <summary>A quick throw as ProjectileThrower makes one.</summary>
        private struct Quick
        {
            public Float3 Motion;       // the rider's
            public Float3 Carry;
            public Float3 Heading;
            public float SpeedAlong;    // the rider's speed along the heading
            public float Distance;      // how far out the mark was put
            public Float3 Origin;
            public Float3 Mark;
            public bool Solved;
            public Float3 Velocity;     // solved onto the mark
            public float Speed;         // its own, before the carry
            public float Rise;          // the cone's line, metres per metre across the ground
        }

        /// <summary>
        /// A quick throw from a rider at feet facing a flat facing at speed, with the look turned
        /// lookYaw and the view looking along viewForward: from the first-person start (the hand, or
        /// the muzzle for pellets), keeping CarryShare of the rider's motion, onto its mark.
        /// </summary>
        private static Quick QuickThrow(Func<float, float, float> snow, Float3 feet, Float3 facing, float speed,
            float lookYaw = 0f, Float3 viewForward = default, bool pellets = false, float strength = 1f)
        {
            var q = new Quick();
            q.Motion = Motion(snow, feet, facing, speed);
            q.Carry = q.Motion * ThrowTuning.CarryShare;
            Float3 travel = QuickAim.TravelHeading(q.Motion, facing);
            q.Heading = QuickAim.Heading(travel, lookYaw, viewForward, 1f);
            q.Origin = QuickAim.FirstPersonOrigin(At(feet, facing, pellets ? Muzzle : Hand), At(feet, facing, Eye), q.Heading);
            q.SpeedAlong = Dot(q.Motion, q.Heading);
            q.Distance = pellets ? QuickAim.PelletMark(q.SpeedAlong, strength) : QuickAim.SnowballMark(q.SpeedAlong, strength);

            float throwSpeed = pellets ? ThrowTuning.PelletSpeed * ThrowTuning.SpeedShare(strength)
                : QuickAim.SnowballSpeed(q.Motion, q.Heading, strength);
            float gravity = pellets ? ThrowTuning.PelletGravity : ThrowTuning.SnowballGravity;
            float radius = pellets ? ThrowTuning.PelletRadius : ThrowTuning.SnowballRadius;
            q.Mark = QuickAim.Mark(q.Origin, feet, q.Heading, q.Distance,
                pellets ? QuickAim.PelletAboveSnow : QuickAim.MarkAboveSnow, radius, Snow(snow), throwSpeed, gravity, q.Carry);
            q.Solved = Ballistics.SolveLaunch(q.Origin, q.Mark, Float3.Zero, throwSpeed, gravity, q.Carry, out q.Velocity);
            q.Speed = throwSpeed;
            Float3 line = pellets ? q.Mark : QuickAim.Mark(q.Origin, feet, q.Heading, QuickAim.MarkDistance(q.SpeedAlong, false),
                QuickAim.MarkAboveSnow, radius, Snow(snow), ThrowTuning.SnowballSpeed, gravity, q.Carry);
            q.Rise = QuickAim.LineRise(q.Origin, line);
            return q;
        }

        private struct Flight
        {
            public bool Landed;
            public Float3 Point;
            public float Seconds;
            public float Peak;          // the most its middle was over the snow
        }

        /// <summary>Fly a throw frame by frame until its middle is less than its radius over the snow.</summary>
        private static Flight Fly(Float3 origin, Float3 velocity, float gravity, float radius,
            Func<float, float, float> snow, float lifetime)
        {
            var flight = new Flight { Peak = float.MinValue };
            Float3 position = origin;
            for (float t = 0f; t < lifetime; t += Step)
            {
                Ballistics.Step(ref position, ref velocity, gravity, Step);
                float over = position.Y - snow(position.X, position.Z);
                flight.Peak = MathF.Max(flight.Peak, over);
                if (over < radius)
                {
                    flight.Landed = true;
                    flight.Point = position;
                    flight.Seconds = t + Step;
                    return flight;
                }
            }
            flight.Point = position;
            flight.Seconds = lifetime;
            return flight;
        }

        private static Flight FlySnowball(Quick q, Func<float, float, float> snow)
        {
            return Fly(q.Origin, q.Velocity, ThrowTuning.SnowballGravity, ThrowTuning.SnowballRadius, snow,
                ThrowTuning.SnowballLifetime);
        }

        /// <summary>
        /// How close a snowball passes to a target moving at a steady velocity, until it comes down on
        /// the snow. Measured in the target's own frame, segment by segment.
        /// </summary>
        private static float ClosestApproach(Float3 origin, Float3 velocity, Float3 target, Float3 targetVelocity,
            Func<float, float, float> snow)
        {
            Float3 ball = origin;
            float best = Float3.Distance(origin, target);
            for (float t = 0f; t < ThrowTuning.SnowballLifetime; t += Step)
            {
                Float3 from = ball - (target + targetVelocity * t);
                Ballistics.Step(ref ball, ref velocity, ThrowTuning.SnowballGravity, Step);
                Float3 to = ball - (target + targetVelocity * (t + Step));
                best = MathF.Min(best, DistanceToOrigin(from, to));
                if (ball.Y - snow(ball.X, ball.Z) < ThrowTuning.SnowballRadius) break;
            }
            return best;
        }

        private static float DistanceToOrigin(Float3 a, Float3 b)
        {
            Float3 ab = b - a;
            float lengthSquared = Dot(ab, ab);
            float t = lengthSquared > 0f ? -Dot(a, ab) / lengthSquared : 0f;
            t = Math.Clamp(t, 0f, 1f);
            return (a + ab * t).Length;
        }

        private static void AssertFlat(float x, float z, Float3 actual, string why)
        {
            Assert.AreEqual(x, actual.X, 1e-4f, why);
            Assert.AreEqual(0f, actual.Y, 1e-4f, why);
            Assert.AreEqual(z, actual.Z, 1e-4f, why);
        }

        private static Float3 Facing(float degrees)
        {
            float r = degrees / Deg;
            return new Float3(MathF.Sin(r), 0f, MathF.Cos(r));
        }

        // ---- The line

        [Test]
        public void Travel_IsTheWayTheRiderMovesAcrossTheSnow()
        {
            AssertFlat(0.70711f, 0.70711f, QuickAim.TravelHeading(new Float3(10f, -3f, 10f), new Float3(1f, 0f, 0f)),
                "its motion across the ground, not the way it faces");
        }

        [Test]
        public void Travel_BelowWalkingPace_IsTheWayTheRiderFaces()
        {
            AssertFlat(0f, -1f, QuickAim.TravelHeading(new Float3(1f, 0f, 1f), new Float3(0f, 0f, -2f)), "the way it faces");
            AssertFlat(0f, 1f, QuickAim.TravelHeading(new Float3(1f, 0f, 1f), new Float3(0f, 1f, 0f)),
                "facing straight up or down, down the course");
        }

        [Test]
        public void Travel_IsNotTurnedByASpin()
        {
            var velocity = new Float3(0f, -4f, 20f);
            foreach (float facing in new[] { 0f, 90f, 180f, 270f })
                AssertFlat(0f, 1f, QuickAim.TravelHeading(velocity, Facing(facing)), "spun to " + facing + " degrees");
        }

        [Test]
        public void ALookIsWellAway_FromSixtyDegreesEitherSide()
        {
            Assert.IsFalse(QuickAim.LooksAway(0f));
            Assert.IsFalse(QuickAim.LooksAway(59.9f));
            Assert.IsFalse(QuickAim.LooksAway(-59.9f));
            Assert.IsFalse(QuickAim.LooksAway(350f), "ten degrees left, the long way round");
            Assert.IsTrue(QuickAim.LooksAway(60f));
            Assert.IsTrue(QuickAim.LooksAway(-60f));
            Assert.IsTrue(QuickAim.LooksAway(180f));
            Assert.IsTrue(QuickAim.LooksAway(420f));
            Assert.IsFalse(QuickAim.LooksAway(float.NaN));

            Assert.AreEqual(180f, QuickAim.Wrap(540f), 1e-4f);
            Assert.AreEqual(170f, QuickAim.Wrap(-190f), 1e-4f);
        }

        [Test]
        public void TheThrowFollowsTravel_UntilTheLookIsWellAway()
        {
            float forty = 40f / Deg, oneFifty = 150f / Deg;
            AssertFlat(0f, 1f, QuickAim.Heading(Ahead, 40f, new Float3(MathF.Sin(forty), -0.2f, MathF.Cos(forty)), 0.98f),
                "a glance aside: along the travel");

            var view = new Float3(MathF.Sin(oneFifty), -0.1f, MathF.Cos(oneFifty));
            float flat = view.FlatLength;
            AssertFlat(view.X / flat, view.Z / flat, QuickAim.Heading(Ahead, 150f, view, 0.99f),
                "a look back: the way the view looks across the ground");
        }

        [Test]
        public void MidFlip_TheTravelLineTurnedByTheLookStandsIn()
        {
            AssertFlat(0f, -1f, QuickAim.Heading(Ahead, 180f, new Float3(0.6f, 0.2f, 0.77f), -0.5f),
                "upside down: the travel line turned round");
            AssertFlat(1f, 0f, QuickAim.Heading(Ahead, 90f, new Float3(0.1f, -0.99f, 0f), 0.2f),
                "looking almost straight down: the travel line turned right");
        }

        // ---- The mark

        [Test]
        public void ATapLandsNear_AFullThrowFar_BothFurtherAtSpeed()
        {
            Assert.AreEqual(8f, QuickAim.SnowballMark(0f, 0f), 1e-3f, "a tap at rest");
            Assert.AreEqual(28f, QuickAim.SnowballMark(0f, 0.5f), 1e-3f);
            Assert.AreEqual(48f, QuickAim.SnowballMark(0f, 1f), 1e-3f, "a full throw at rest");
            Assert.AreEqual(20.5f, QuickAim.SnowballMark(60f / 3.6f, 0f), 0.05f, "a tap at 60 km/h");
            Assert.AreEqual(64.7f, QuickAim.SnowballMark(60f / 3.6f, 1f), 0.05f, "a full throw at 60 km/h");
            Assert.AreEqual(8f, QuickAim.SnowballMark(-30f, 0f), 1e-3f, "thrown back up the slope, as at rest");
            Assert.AreEqual(8f, QuickAim.SnowballMark(float.NaN, -1f), 1e-3f);
            Assert.AreEqual(48f, QuickAim.SnowballMark(0f, float.NaN), 1e-3f);

            for (float v = 0f; v <= 46f; v += 2f)
                for (float s = 0f; s < 1f; s += 0.1f)
                    Assert.Greater(QuickAim.SnowballMark(v, s + 0.1f), QuickAim.SnowballMark(v, s) + 3.9f, "the harder the further");
        }

        [Test]
        public void ASnowballOutrunsItsRider_AndNeverGoesFasterThanAFullThrow()
        {
            foreach (float yaw in new[] { 0f, 90f, 135f, 180f })
            for (float v = 0f; v <= 46f; v += 2f)
            {
                var velocity = new Float3(0f, 0f, v);
                Float3 way = Facing(yaw);
                Assert.AreEqual(ThrowTuning.SnowballSpeed, QuickAim.SnowballSpeed(velocity, way, 1f), 1e-3f, "a full throw always goes at full speed");
                float last = 0f;
                for (float s = 0f; s <= 1f; s += 0.25f)
                {
                    float speed = QuickAim.SnowballSpeed(velocity, way, s);
                    Assert.GreaterOrEqual(speed, last, "the harder the faster");
                    Assert.GreaterOrEqual(speed, ThrowTuning.SnowballSpeed * ThrowTuning.MinSpeedShare - 1e-3f);
                    Assert.LessOrEqual(speed, ThrowTuning.SnowballSpeed);
                    last = speed;
                }
                float along = v * way.Z;
                if (along > 0f)
                    Assert.Greater(QuickAim.SnowballSpeed(velocity, way, 0f) + ThrowTuning.CarryShare * along, along + 5f, "a tap too gets away from the rider");
            }
        }

        /// <summary>Where a throw comes down, metres ahead of the rider by then (riding on straight).</summary>
        private static float LandsAhead(Func<float, float, float> snow, float speed, float strength, out Flight flight, out Quick q)
        {
            q = QuickThrow(snow, Float3.Zero, Ahead, speed, strength: strength);
            flight = FlySnowball(q, snow);
            return flight.Point.Z - q.Motion.Z * flight.Seconds;
        }

        [Test]
        public void ATap_LandsAFewMetresAheadOfTheRider_AFullThrowFarAhead()
        {
            foreach (float grade in new[] { 0f, 0.15f, 0.23f, 0.30f, 0.45f })
            {
                Func<float, float, float> snow = (x, z) => -grade * z;
                foreach (float kmh in new[] { 0f, 30f, 60f, 90f, 120f, 160f })
                {
                    string where = "grade " + grade + " at " + kmh + " km/h";
                    float tap = LandsAhead(snow, kmh / 3.6f, 0f, out _, out _);
                    float half = LandsAhead(snow, kmh / 3.6f, 0.5f, out _, out _);
                    float full = LandsAhead(snow, kmh / 3.6f, 1f, out _, out _);
                    Assert.That(tap, Is.InRange(3f, 12f), "a tap: a few metres ahead, " + where);
                    Assert.Greater(half, tap + 5f, "half: further, " + where);
                    Assert.Greater(full, half + 2f, "full: further still, " + where);
                    if (kmh <= 90f) Assert.That(full, Is.InRange(28f, 50f), "far ahead, " + where);
                }
            }
        }

        [Test]
        public void TheConesLineIsAbout30MetresOut_ALittleFurtherAtSpeed()
        {
            Assert.AreEqual(26f, QuickAim.MarkDistance(0f, false), 1e-3f, "at rest");
            Assert.AreEqual(30.17f, QuickAim.MarkDistance(13.9f, false), 1e-3f, "at 50 km/h");
            Assert.AreEqual(33.5f, QuickAim.MarkDistance(25f, false), 1e-3f, "at 90 km/h");
            Assert.AreEqual(38f, QuickAim.MarkDistance(40f, false), 1e-3f);
            Assert.AreEqual(38f, QuickAim.MarkDistance(100f, false), 1e-3f, "no further than 38 m");
            Assert.AreEqual(18f, QuickAim.MarkDistance(-30f, false), 1e-3f, "thrown back past the rider's own motion, no nearer than 18 m");
            Assert.AreEqual(26f, QuickAim.MarkDistance(float.NaN, false), 1e-3f);
            Assert.AreEqual(67f, QuickAim.MarkDistance(25f, true), 1e-3f, "pellets twice as far");
        }

        [Test]
        public void AQuickThrowLandsOnTheMark_OnAnySlopeAtAnySpeed()
        {
            foreach (float grade in new[] { 0f, 0.15f, 0.23f, 0.30f, 0.45f })
            foreach (float speed in new[] { 0f, 13.9f, 25f, 40f, 46f })
            foreach (float strength in new[] { 0f, 0.5f, 1f })
            {
                Func<float, float, float> snow = (x, z) => -grade * z;
                string where = "grade " + grade + " at " + speed + " m/s, strength " + strength;
                Quick q = QuickThrow(snow, Float3.Zero, Ahead, speed, strength: strength);
                Assert.IsTrue(q.Solved, "solved onto the mark, " + where);
                Assert.That(Elevation(q.Velocity) + MathF.Atan(grade) * Deg, Is.InRange(-1f, 17f),
                    "a lob, not a moon shot, " + where);

                Flight flight = FlySnowball(q, snow);
                Assert.IsTrue(flight.Landed, where);
                Assert.LessOrEqual(Across(flight.Point, q.Mark), 1f, "down on the mark, " + where);
                Assert.That(flight.Seconds, Is.InRange(0.4f, 2f), where);
                Assert.GreaterOrEqual(Across(flight.Point, q.Origin), Across(q.Mark, q.Origin) - 3f,
                    "not down on the snow before it nears the mark, " + where);
            }
        }

        [Test]
        public void OverACliff_TheMarkIsLiftedJustEnoughToClearTheLip()
        {
            // A 15 m drop 8 m ahead, down a 0.23 slope
            Func<float, float, float> snow = (x, z) => z < 8f ? -0.23f * z : -0.23f * z - 15f;
            int lifted = 0;
            foreach (float speed in new[] { 13.9f, 25f })
            foreach (float strength in new[] { 0f, 0.5f, 1f })
            {
                string where = "at " + speed + " m/s, strength " + strength;
                Quick q = QuickThrow(snow, Float3.Zero, Ahead, speed, strength: strength);
                Assert.IsTrue(QuickAim.ArcClears(q.Origin, q.Mark, q.Carry, q.Speed,
                    ThrowTuning.SnowballGravity, Snow(snow), ThrowTuning.SnowballRadius + Ballistics.SnowClearanceMargin), where);
                if (q.Mark.Y > snow(q.Mark.X, q.Mark.Z) + 1f) lifted++;

                float t = (8f - q.Origin.Z) / q.Velocity.Z;
                float overTheLip = q.Origin.Y + q.Velocity.Y * t - 0.5f * ThrowTuning.SnowballGravity * t * t - (-0.23f * 8f);
                Assert.GreaterOrEqual(overTheLip, ThrowTuning.SnowballRadius, "over the lip with room for the ball, " + where);

                Flight flight = FlySnowball(q, snow);
                Assert.IsTrue(flight.Landed, where);
                Assert.That(flight.Point.Z, Is.InRange(q.Distance - 1f, q.Distance + 30f), "down below the drop, " + where);
            }
            Assert.Greater(lifted, 1, "the nearer marks are lifted off the snow below the drop");
        }

        [Test]
        public void IntoAWall_TheMarkIsHeldLow_AndTheThrowGoesThatWay()
        {
            // Riding across a 0.30 slope towards a 1:1 wall that rises from 12 m out to a ridge 35 m up
            Func<float, float, float> snow = (x, z) => -0.30f * z + Math.Clamp(x - 12f, 0f, 35f);
            var east = new Float3(1f, 0f, 0f);
            foreach (float speed in new[] { 5f, 20f })
            {
                string where = "at " + speed + " m/s";
                Quick q = QuickThrow(snow, Float3.Zero, east, speed);
                Assert.LessOrEqual(q.Mark.Y, QuickAim.MarkAboveSnow + QuickAim.MarkMaxRise * q.Distance + 0.01f,
                    "held no higher than the steepest rise a mark may take, " + where);
                Assert.IsTrue(q.Solved, where);

                Flight flight = FlySnowball(q, snow);
                Assert.IsTrue(flight.Landed, where);
                Assert.That(flight.Point.X, Is.InRange(15f, 30f), "into the wall ahead, " + where);
            }
        }

        [Test]
        public void InMoguls_TheThrowCarriesOverTheNextCrest()
        {
            // Moguls 8 m apart and 0.7 m high down a 0.23 slope, the rider anywhere among them at 25 m/s
            Func<float, float, float> snow = (x, z) => -0.23f * z + 0.7f * MathF.Cos(2f * MathF.PI * z / 8f);
            foreach (float from in new[] { 0f, 2f, 4f, 6f })
            {
                string where = "from " + from + " m";
                var feet = new Float3(0f, snow(0f, from), from);
                Quick q = QuickThrow(snow, feet, Ahead, 25f);

                Flight flight = FlySnowball(q, snow);
                Assert.IsTrue(flight.Landed, where);
                Assert.LessOrEqual(q.Mark.Z - flight.Point.Z, 5f, "not down on a crest on the way, " + where);
                Assert.That(flight.Point.Z - from, Is.InRange(60f, 110f), where);
            }
        }

        [Test]
        public void LookingBackOrAside_TheMarkIsReached_HoweverFastTheRiderGoes()
        {
            foreach (float grade in new[] { 0f, 0.23f, 0.30f })
            foreach (float yaw in new[] { 90f, 135f, 180f })
            foreach (float speed in new[] { 0f, 13.9f, 25f, 33.3f, 46f })
            foreach (float strength in new[] { 0f, 0.5f, 1f })
            {
                Func<float, float, float> snow = (x, z) => -grade * z;
                string where = "grade " + grade + ", looking " + yaw + " at " + speed + " m/s, strength " + strength;
                Quick q = QuickThrow(snow, Float3.Zero, Ahead, speed, yaw, Facing(yaw), strength: strength);
                AssertFlat(MathF.Sin(yaw / Deg), MathF.Cos(yaw / Deg), q.Heading, "the way of the look, " + where);
                Assert.AreEqual(8f + 40f * strength, q.Distance, 0.02f, "as far as at rest: the rider is going the other way, " + where);

                Assert.IsTrue(q.Solved, where);
                // (thrown back up a slope from a rider going 120 km/h and more down it, a full throw is brought in a little)
                if (strength < 1f || speed < 30f) Assert.AreEqual(q.Distance, Across(q.Mark, Float3.Zero), 0.01f, "not brought in, " + where);
                else Assert.Greater(Across(q.Mark, Float3.Zero), 30f, where);
                Flight flight = FlySnowball(q, snow);
                Assert.IsTrue(flight.Landed, where);
                Assert.LessOrEqual(Across(flight.Point, q.Mark), 1f, "down on the mark, " + where);
            }
        }

        [Test]
        public void QuickPellets_FlyFlatAtChestHeight()
        {
            foreach (float grade in new[] { 0f, 0.15f, 0.23f, 0.30f })
            foreach (float speed in new[] { 0f, 13.9f, 25f, 33.3f, 46f })
            {
                Func<float, float, float> snow = (x, z) => -grade * z;
                string where = "grade " + grade + " at " + speed + " m/s";
                Quick q = QuickThrow(snow, Float3.Zero, Ahead, speed, pellets: true);
                Assert.AreEqual(2f * QuickAim.MarkDistance(q.SpeedAlong, false), q.Distance, 1e-3f, "twice a snowball's mark, " + where);
                Assert.AreEqual(q.Distance, q.Mark.Z, 1e-3f, where);
                Assert.AreEqual(snow(0f, q.Distance) + 1f, q.Mark.Y, 1e-3f, "a metre over the snow, " + where);
                Assert.Less(Elevation(q.Velocity) + MathF.Atan(grade) * Deg, 1f, "flat along the snow, " + where);

                Flight flight = Fly(q.Origin, q.Velocity, ThrowTuning.PelletGravity, ThrowTuning.PelletRadius, snow,
                    ThrowTuning.PelletLifetime);
                Assert.Less(flight.Peak, 2f, "never more than chest height over it, " + where);
                Assert.IsTrue(flight.Landed, where);
                Assert.Greater(flight.Point.Z, q.Mark.Z, "on past the mark, " + where);
            }
        }

        // ---- The cone

        [Test]
        public void InASnowGauntlet_TheConeTakesInBothSidesOfTheLane()
        {
            Float3 o = Float3.Zero;
            foreach (float side in new[] { -1f, 1f })
            {
                var thrower = new Float3(side * 9.5f, 0f, 22f);
                Assert.IsFalse(QuickAim.InCone(o, Ahead, 0f, thrower, QuickAim.ConeRange, out _, out _), "anywhere else that is no target");
                Assert.IsTrue(QuickAim.InCone(o, Ahead, 0f, thrower, QuickAim.ConeRange, out float angle, out _, QuickAim.GauntletWide));
                Assert.AreEqual(MathF.Atan2(9.5f, 22f) * Deg, angle, 1e-3f, "and the nearer the line still goes first");
            }
            Assert.IsFalse(QuickAim.InCone(o, Ahead, 0f, new Float3(21f, 0f, 60f), QuickAim.ConeRange, out _, out _, QuickAim.GauntletWide));
        }

        [Test]
        public void TheConeIsTenDegrees_NoNarrowerThanOneAndAHalf_NoWiderThanEight()
        {
            Float3 o = Float3.Zero;
            Assert.IsTrue(QuickAim.InCone(o, Ahead, 0f, new Float3(1.4f, 0f, 5f), QuickAim.ConeRange, out _, out _));
            Assert.IsFalse(QuickAim.InCone(o, Ahead, 0f, new Float3(1.6f, 0f, 5f), QuickAim.ConeRange, out _, out _));
            Assert.IsTrue(QuickAim.InCone(o, Ahead, 0f, new Float3(-3.5f, 0f, 20f), QuickAim.ConeRange, out float angle, out float along),
                "20 tan 10 = 3.53 m either side");
            Assert.AreEqual(MathF.Atan2(3.5f, 20f) * Deg, angle, 1e-3f, "degrees off the line");
            Assert.AreEqual(20f, along, 1e-4f, "metres along it");
            Assert.IsFalse(QuickAim.InCone(o, Ahead, 0f, new Float3(3.6f, 0f, 20f), QuickAim.ConeRange, out _, out _));
            Assert.IsTrue(QuickAim.InCone(o, Ahead, 0f, new Float3(7.9f, 0f, 60f), QuickAim.ConeRange, out _, out _));
            Assert.IsFalse(QuickAim.InCone(o, Ahead, 0f, new Float3(8.1f, 0f, 60f), QuickAim.ConeRange, out _, out _));

            Assert.IsFalse(QuickAim.InCone(o, Ahead, 0f, new Float3(0f, 0f, 1.9f), QuickAim.ConeRange, out _, out _), "too near");
            Assert.IsFalse(QuickAim.InCone(o, Ahead, 0f, new Float3(0f, 0f, 70.1f), QuickAim.ConeRange, out _, out _), "too far");
            Assert.IsTrue(QuickAim.InCone(o, Ahead, 0f, new Float3(0f, 0f, 70.1f), QuickAim.SasquatchConeRange, out _, out _),
                "the Sasquatch is looked for further out");
            Assert.IsTrue(QuickAim.InCone(o, Ahead, 0f, new Float3(0f, 0f, 119.9f), QuickAim.SasquatchConeRange, out _, out _));
            Assert.IsFalse(QuickAim.InCone(o, Ahead, 0f, new Float3(0f, 0f, 120.1f), QuickAim.SasquatchConeRange, out _, out _));
            Assert.IsFalse(QuickAim.InCone(o, Ahead, 0f, new Float3(0f, 0f, -5f), QuickAim.SasquatchConeRange, out _, out _), "behind");
        }

        [Test]
        public void TheConeTakesWhatIsNearTheLineInHeight()
        {
            Float3 o = Float3.Zero;
            Assert.IsTrue(QuickAim.InCone(o, Ahead, 0f, new Float3(0f, 10.9f, 30f), QuickAim.ConeRange, out _, out _),
                "30 tan 20 = 10.92 m above");
            Assert.IsFalse(QuickAim.InCone(o, Ahead, 0f, new Float3(0f, 11f, 30f), QuickAim.ConeRange, out _, out _));
            Assert.IsTrue(QuickAim.InCone(o, Ahead, 0f, new Float3(0f, -10.9f, 30f), QuickAim.ConeRange, out _, out _), "and below");
            Assert.IsFalse(QuickAim.InCone(o, Ahead, 0f, new Float3(0f, -11f, 30f), QuickAim.ConeRange, out _, out _));
            Assert.IsTrue(QuickAim.InCone(o, Ahead, 0f, new Float3(0f, 2.9f, 5f), QuickAim.ConeRange, out _, out _), "3 m near the rider");
            Assert.IsFalse(QuickAim.InCone(o, Ahead, 0f, new Float3(0f, 3.1f, 5f), QuickAim.ConeRange, out _, out _));
            Assert.IsTrue(QuickAim.InCone(o, Ahead, 0f, new Float3(0f, 15f, 100f), QuickAim.SasquatchConeRange, out _, out _),
                "15 m far out");
            Assert.IsFalse(QuickAim.InCone(o, Ahead, 0f, new Float3(0f, 15.1f, 100f), QuickAim.SasquatchConeRange, out _, out _));

            Assert.IsTrue(QuickAim.InCone(o, Ahead, -0.23f, new Float3(0f, -6.9f, 30f), QuickAim.ConeRange, out _, out _),
                "on the slope the line runs down");
        }

        [Test]
        public void TheSasquatchFirst_ThenWhatIsNearestTheLine_ThenWhatWasJustHit()
        {
            Assert.IsTrue(QuickAim.Prefer(QuickAim.Rank.Sasquatch, 9f, 60f, QuickAim.Rank.Target, 1f, 10f),
                "the Sasquatch, wherever it is in the cone");
            Assert.IsTrue(QuickAim.Prefer(QuickAim.Rank.Target, 2f, 40f, QuickAim.Rank.Target, 5f, 10f), "the one nearer the line");
            Assert.IsFalse(QuickAim.Prefer(QuickAim.Rank.Target, 2.2f, 40f, QuickAim.Rank.Target, 2f, 20f),
                "as near the line: the nearer one");
            Assert.IsFalse(QuickAim.Prefer(QuickAim.Rank.JustHit, 0f, 5f, QuickAim.Rank.Target, 9f, 60f),
                "what was just hit, last");
        }

        [Test]
        public void TheReach_IsALittlePastATapsMark_AndTheWholeConeForAFullThrow()
        {
            foreach (float v in new[] { 0f, 16.7f, 40f })
            {
                float tap = QuickAim.SnowballMark(v, 0f);
                Assert.AreEqual(tap + QuickAim.ReachPast, QuickAim.Reach(tap, 0f, QuickAim.ConeRange), 1e-3f);
                float last = 0f;
                for (float s = 0f; s <= 1f; s += 0.125f)
                {
                    float mark = QuickAim.SnowballMark(v, s);
                    float reach = QuickAim.Reach(mark, s, QuickAim.ConeRange);
                    Assert.GreaterOrEqual(reach, last, "the harder the further");
                    Assert.LessOrEqual(reach, QuickAim.ConeRange);
                    Assert.GreaterOrEqual(QuickAim.Reach(mark, s, QuickAim.SasquatchConeRange), reach, "the Sasquatch from further");
                    last = reach;
                }
                Assert.AreEqual(QuickAim.ConeRange, QuickAim.Reach(QuickAim.SnowballMark(v, 1f), 1f, QuickAim.ConeRange), 1e-3f);
                Assert.AreEqual(QuickAim.SasquatchConeRange, QuickAim.Reach(QuickAim.SnowballMark(v, 1f), 1f, QuickAim.SasquatchConeRange), 1e-3f);
            }
        }

        /// <summary>
        /// The assist on something moving, at a tap, a half and a full throw: the cone and its line are
        /// the same whatever the strength, so what is in it is; and within a throw's reach it is led and
        /// thrown at exactly as a full throw always was (full speed, the same launch), and met.
        /// </summary>
        [Test]
        public void MovingTargetsWithinReach_AreLedAndMet_AtATapAHalfAndAFullThrow()
        {
            var counted = new int[3];
            foreach (float grade in new[] { 0.10f, 0.23f, 0.35f })
            foreach (float speed in new[] { 5f, 16.7f, 25f, 40f })
            foreach (bool back in new[] { false, true })
            {
                Func<float, float, float> snow = (x, z) => -grade * z;
                float yaw = back ? 180f : 0f;
                Quick full = QuickThrow(snow, Float3.Zero, Ahead, speed, yaw, Facing(yaw));
                float[] strengths = { 0f, 0.5f, 1f };
                for (int k = 0; k < strengths.Length; k++)
                {
                    Quick q = QuickThrow(snow, Float3.Zero, Ahead, speed, yaw, Facing(yaw), strength: strengths[k]);
                    Assert.AreEqual(full.Rise, q.Rise, 0f, "the cone's line does not go by the strength");
                    float range = back ? QuickAim.SasquatchConeRange : QuickAim.ConeRange;
                    float reach = QuickAim.Reach(q.Distance, strengths[k], range);

                    foreach (float share in new[] { 0.3f, 0.6f, 0.99f })
                    foreach (float off in new[] { -3f, 0f, 1.4f })
                    for (int moves = 0; moves < 4; moves++)
                    {
                        if (back && moves != 0) continue;       // behind, it is what comes after the rider that is thrown at
                        float metres = MathF.Min(share * reach, 90f);     // (to 120 m: the Sasquatch test below)
                        float z = q.Origin.Z + (back ? -metres : metres);
                        var middle = new Float3(off, snow(off, z) + 1f, z);
                        if (!QuickAim.InCone(q.Origin, q.Heading, q.Rise, middle, range, out _, out _)) continue;

                        // Down the slope faster than the rider, slower, across it, and at an angle
                        Float3 way = moves == 2 ? new Float3(1f, 0f, 0f) : moves == 3 ? Facing(40f) : Ahead;
                        float pace = moves == 0 ? speed + 3f : moves == 1 ? speed * 0.7f : 8f;
                        Float3 n = Normal(snow, middle.X, middle.Z);
                        Float3 running = Unit(way - n * Dot(way, n)) * pace;
                        string where = $"strength {strengths[k]}, {metres:0} m out, {off} m off, moving {moves}, grade {grade}, the rider at {speed} m/s, back {back}";

                        float hard = QuickAim.AssistSpeed(q.Speed, middle - q.Origin, running, q.Carry);
                        Assert.AreEqual(ThrowTuning.SnowballSpeed, hard, 0f, "as fast as a full throw always went, " + where);
                        Float3 lead = Ballistics.LeadOverSnow(q.Origin, middle, middle, running, hard,
                            ThrowTuning.SnowballGravity, q.Carry, Snow(snow), false, ThrowTuning.SnowballRadius);
                        if (!Ballistics.SolveLaunch(q.Origin, middle, lead, hard, ThrowTuning.SnowballGravity, q.Carry, out Float3 velocity))
                        {
                            Assert.IsTrue(pace > speed && !back, "only something outrunning a fast rider is out of a full-speed throw's range, " + where);
                            continue;
                        }
                        Assert.Less(ClosestApproach(q.Origin, velocity, middle, running, snow), 0.6f, "met, " + where);
                        counted[k]++;
                    }
                }
            }
            foreach (int c in counted) Assert.Greater(c, 100, "the cone held enough of them at every strength");
        }

        [Test]
        public void StandingTargetsWithinReach_AreMetWithinASecond_AtAnyStrength()
        {
            foreach (float grade in new[] { 0f, 0.23f, 0.35f })
            foreach (float speed in new[] { 0f, 16.7f, 25f, 40f })
            foreach (float strength in new[] { 0f, 0.5f, 1f })
            {
                Func<float, float, float> snow = (x, z) => -grade * z;
                Quick q = QuickThrow(snow, Float3.Zero, Ahead, speed, strength: strength);
                float reach = QuickAim.Reach(q.Distance, strength, QuickAim.ConeRange);
                foreach (float share in new[] { 0.3f, 0.6f, 0.99f })
                {
                    var middle = new Float3(1f, snow(1f, share * reach) + 0.8f, share * reach);
                    string where = $"strength {strength}, {middle.Z:0} m out, grade {grade}, the rider at {speed} m/s";
                    float hard = QuickAim.AssistSpeed(q.Speed, middle - q.Origin, Float3.Zero, q.Carry);
                    Assert.GreaterOrEqual(hard, q.Speed, "never lighter than it was thrown, " + where);
                    Assert.IsTrue(Ballistics.SolveLaunch(q.Origin, middle, Float3.Zero, hard, ThrowTuning.SnowballGravity, q.Carry, out Float3 velocity), where);
                    Assert.Less(ClosestApproach(q.Origin, velocity, middle, Float3.Zero, snow), 0.1f, "met, " + where);
                    float seconds = Across(middle, q.Origin) / velocity.FlatLength;
                    Assert.IsTrue(seconds <= QuickAim.AssistSeconds + 0.01f || hard == ThrowTuning.SnowballSpeed, "soon, or as hard as it goes, " + where);
                }
            }
        }

        [Test]
        public void ABearRunningNearTheLine_IsInTheConeLedAndMet()
        {
            Func<float, float, float> snow = (x, z) => -0.23f * z;
            Quick q = QuickThrow(snow, Float3.Zero, Ahead, 25f);
            float rise = q.Rise;

            foreach (float ahead in new[] { 15f, 30f, 45f, 60f })
            foreach (float off in new[] { 2f, 5f })
            foreach (bool across in new[] { false, true })
            foreach (bool likeABoard in new[] { true, false })
            {
                string where = ahead + " m out, " + off + " m off the line, running " + (across ? "across" : "down")
                    + (likeABoard ? ", led like a board" : "");
                var feet = new Float3(off, snow(off, ahead), ahead);
                Float3 middle = feet + new Float3(0f, BearMiddle, 0f);
                bool inCone = QuickAim.InCone(q.Origin, q.Heading, rise, middle, QuickAim.ConeRange, out _, out _);
                if (off == 5f && ahead == 15f)
                {
                    Assert.IsFalse(inCone, "this near, too far off the line: " + where);
                    continue;
                }
                Assert.IsTrue(inCone, where);

                Float3 way = across ? new Float3(1f, 0f, 0f) : Ahead;
                Float3 n = Normal(snow, feet.X, feet.Z);
                Float3 running = Unit(way - n * Dot(way, n)) * (across ? 8f : 12f);
                Float3 lead = Ballistics.LeadOverSnow(q.Origin, middle, middle, running, ThrowTuning.SnowballSpeed,
                    ThrowTuning.SnowballGravity, q.Carry, Snow(snow), likeABoard, ThrowTuning.SnowballRadius);
                Assert.IsTrue(Ballistics.SolveLaunch(q.Origin, middle, lead, ThrowTuning.SnowballSpeed,
                    ThrowTuning.SnowballGravity, q.Carry, out Float3 velocity), where);
                Assert.Less(ClosestApproach(q.Origin, velocity, middle, running, snow), BearReach, "the throw meets it: " + where);
            }

            foreach (float ahead in new[] { 30f, 45f })
            {
                var middle = new Float3(9f, snow(9f, ahead) + BearMiddle, ahead);
                Assert.IsFalse(QuickAim.InCone(q.Origin, q.Heading, rise, middle, QuickAim.ConeRange, out _, out _),
                    "9 m off the line " + ahead + " m out");
            }
        }

        [Test]
        public void TheSasquatchBehind_IsInTheConeAndMet_ToAHundredAndTwentyMetres()
        {
            var back = new Float3(0f, 0f, -1f);
            foreach (float grade in new[] { 0.15f, 0.23f, 0.30f })
            foreach (float speed in new[] { 13.9f, 25f, 40f })
            {
                Func<float, float, float> snow = (x, z) => -grade * z;
                Quick q = QuickThrow(snow, Float3.Zero, Ahead, speed, 180f, back);
                float rise = q.Rise;

                // It comes down the rider's own line, a little faster than the rider
                Float3 chasing = Unit(q.Motion) * (q.Motion.Length + 3f);
                foreach (float behind in new[] { 20f, 40f, 70f, 90f, 120f })
                {
                    string where = behind + " m back up a " + grade + " slope, the rider at " + speed + " m/s";
                    var chest = new Float3(0f, snow(0f, -behind) + SasquatchChest, -behind);
                    Assert.IsTrue(QuickAim.InCone(q.Origin, q.Heading, rise, chest, QuickAim.SasquatchConeRange, out _, out _), where);

                    Float3 lead = Ballistics.LeadOverSnow(q.Origin, chest, chest, chasing, ThrowTuning.SnowballSpeed,
                        ThrowTuning.SnowballGravity, q.Carry, Snow(snow), false, ThrowTuning.SnowballRadius);
                    Assert.IsTrue(Ballistics.SolveLaunch(q.Origin, chest, lead, ThrowTuning.SnowballSpeed,
                        ThrowTuning.SnowballGravity, q.Carry, out Float3 velocity), where);
                    Assert.Less(ClosestApproach(q.Origin, velocity, chest, chasing, snow), 0.5f, "the throw meets it: " + where);
                }

                var tooFar = new Float3(0f, snow(0f, -130f) + SasquatchChest, -130f);
                Assert.IsFalse(QuickAim.InCone(q.Origin, q.Heading, rise, tooFar, QuickAim.SasquatchConeRange, out _, out _),
                    "130 m back is past the cone");
            }
        }

        // ---- The first-person start

        [Test]
        public void FirstPersonOrigin_PutsTheStartInView()
        {
            Float3 rear = QuickAim.FirstPersonOrigin(new Float3(0.12f, 0.95f, -0.28f), Eye, Ahead);
            Assert.AreEqual(Eye.Z + QuickAim.FirstPersonAhead, rear.Z, 1e-4f, "a hand behind the eye is brought 0.6 m ahead of it");
            Assert.AreEqual(1.14f, rear.Y, 1e-4f, "and up to 0.4 m under it");
            Assert.AreEqual(0.12f, rear.X, 1e-4f, "at its own side");

            Float3 wide = QuickAim.FirstPersonOrigin(new Float3(0.5f, 1.4f, Eye.Z + 0.8f), Eye, Ahead);
            Assert.AreEqual(0.3f, wide.X, 1e-4f, "a hand 0.5 m right is brought in to 0.3 m");
            Assert.AreEqual(Eye.Z + 0.8f, wide.Z, 1e-4f);

            var inView = new Float3(0.1f, Eye.Y - 0.2f, Eye.Z + 0.8f);
            Float3 kept = QuickAim.FirstPersonOrigin(inView, Eye, Ahead);
            Assert.AreEqual(inView.X, kept.X, 1e-5f, "a hand already in view stays where it is");
            Assert.AreEqual(inView.Y, kept.Y, 1e-5f);
            Assert.AreEqual(inView.Z, kept.Z, 1e-5f);

            Float3 up = QuickAim.FirstPersonOrigin(Hand, Eye, new Float3(0f, 1f, 0f));
            Assert.AreEqual(Hand.X, up.X, 0f, "no way across the ground: the hand");
            Assert.AreEqual(Hand.Y, up.Y, 0f);
            Assert.AreEqual(Hand.Z, up.Z, 0f);
        }

        [Test]
        public void FirstPersonOrigin_IsOnScreenInTheLaunchFrame()
        {
            // Half of the narrowest first-person view (75 degrees) is 37.5 degrees
            Float3[] hands =
            {
                new Float3(0.12f, 0.95f, -0.28f), new Float3(0.5f, 1.4f, Eye.Z + 0.8f),
                new Float3(0.1f, Eye.Y - 0.2f, Eye.Z + 0.8f), Hand, Muzzle
            };
            foreach (float yaw in new[] { 0f, 35f, 180f, 270f })
            {
                Float3 heading = Facing(yaw);
                foreach (Float3 local in hands)
                {
                    Float3 hand = At(Float3.Zero, heading, local), eye = At(Float3.Zero, heading, Eye);
                    Float3 start = QuickAim.FirstPersonOrigin(hand, eye, heading);
                    Float3 offset = start - eye;
                    float ahead = offset.X * heading.X + offset.Z * heading.Z;
                    float side = offset.X * heading.Z - offset.Z * heading.X;
                    string where = "hand " + local + " facing " + yaw;
                    Assert.Greater(ahead, 0f, where);
                    Assert.LessOrEqual(MathF.Atan2(-offset.Y, ahead) * Deg, 33.7f, "no further below the middle, " + where);
                    Assert.LessOrEqual(MathF.Atan2(MathF.Abs(side), ahead) * Deg, 26.6f, "no further to the side, " + where);
                }
            }
        }

        [Test]
        public void ArcClears_IsFalseWhereTheMarkCannotBeReached()
        {
            Func<float, float, float> level = (x, z) => 0f;
            Assert.IsFalse(QuickAim.ArcClears(new Float3(0f, 1.2f, 0f), new Float3(0f, 0.12f, 300f), Float3.Zero,
                ThrowTuning.SnowballSpeed, ThrowTuning.SnowballGravity, Snow(level), Ballistics.SnowClearance));
        }
    }
}
