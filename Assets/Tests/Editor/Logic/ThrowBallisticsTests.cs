using System;
using NUnit.Framework;
using Shredsquatch.Throwing;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// Throws land where the rider aimed: the launch solution, flown frame by frame, passes
    /// through the target whenever it is in reach, and goes as far as it can when it is not.
    /// </summary>
    [TestFixture]
    public class ThrowBallisticsTests
    {
        private const float Step = 1f / 120f;
        private const float Deg = 180f / MathF.PI;

        /// <summary>
        /// How close a throw passes to a target moving at a steady velocity. Measured in the
        /// target's own frame, where the throw is still a parabola, segment by segment.
        /// </summary>
        private static float ClosestApproach(Float3 origin, Float3 velocity, float gravity, Float3 target,
            Float3 targetVelocity, float seconds = 4f)
        {
            Float3 position = origin - target;
            Float3 relative = velocity - targetVelocity;
            float best = position.Length;

            for (float t = 0f; t < seconds; t += Step)
            {
                Float3 from = position;
                Ballistics.Step(ref position, ref relative, gravity, Step);
                best = MathF.Min(best, DistanceToOrigin(from, position));
            }
            return best;
        }

        private static float DistanceToOrigin(Float3 a, Float3 b)
        {
            Float3 ab = b - a;
            float lengthSquared = ab.X * ab.X + ab.Y * ab.Y + ab.Z * ab.Z;
            float t = lengthSquared > 0f ? -(a.X * ab.X + a.Y * ab.Y + a.Z * ab.Z) / lengthSquared : 0f;
            t = Math.Clamp(t, 0f, 1f);
            return (a + ab * t).Length;
        }

        /// <summary>Fly a throw until it comes back down to the height it left from; how far across it got.</summary>
        private static float LevelRange(Float3 velocity, float gravity)
        {
            Float3 position = Float3.Zero;
            for (float t = 0f; t < 60f; t += Step)
            {
                Float3 from = position;
                Ballistics.Step(ref position, ref velocity, gravity, Step);
                if (position.Y < 0f && t > 0.1f)
                {
                    float k = from.Y / (from.Y - position.Y);
                    return (from + (position - from) * k).FlatLength;
                }
            }
            return float.PositiveInfinity;
        }

        [Test]
        public void ALevelThrow_TakesTheLowArc_AndComesDownOnTheMark()
        {
            Assert.IsTrue(Ballistics.SolveAngle(40f, 0f, ThrowTuning.SnowballSpeed, ThrowTuning.SnowballGravity, out float angle));
            Assert.Greater(angle * Deg, 0f);
            Assert.Less(angle * Deg, 20f, "a throw at the snowman 40 m off is a lob, not a mortar");

            var launch = new Float3(0f, ThrowTuning.SnowballSpeed * MathF.Sin(angle), ThrowTuning.SnowballSpeed * MathF.Cos(angle));
            Assert.AreEqual(40f, LevelRange(launch, ThrowTuning.SnowballGravity), 0.05f);
        }

        [Test]
        public void SnowballsInReach_LandOnTheAimPoint_WhereverItIs()
        {
            // The rider bombs down the fall line (+Z) at 30 m/s; a throw keeps 40% of that
            Float3 origin = new Float3(0f, 1.5f, 0f);
            Float3 carry = new Float3(0f, -4f, 30f) * ThrowTuning.CarryShare;

            Float3[] targets =
            {
                new Float3(0f, -3f, 25f),       // a snowman down the slope
                new Float3(12f, 0.5f, 40f),     // a sign off to the side
                new Float3(-30f, -20f, 70f),    // far down and across
                new Float3(0f, 4f, 6f),         // a balloon right overhead
                new Float3(0f, 15f, -45f),      // the Sasquatch up the slope behind
                new Float3(20f, 2f, -10f),      // something just passed
                new Float3(0f, -1.4f, 2f)       // the snow at the board's nose
            };

            foreach (Float3 target in targets)
            {
                bool reached = Ballistics.SolveLaunch(origin, target, Float3.Zero, ThrowTuning.SnowballSpeed,
                    ThrowTuning.SnowballGravity, carry, out Float3 velocity);
                Assert.IsTrue(reached, "in reach: " + target);

                // The throw keeps the rider's carry and leaves at the arm's own speed on top of it
                Assert.AreEqual(ThrowTuning.SnowballSpeed, (velocity - carry).Length, 0.01f, "thrown at full strength: " + target);
                Assert.Less(ClosestApproach(origin, velocity, ThrowTuning.SnowballGravity, target, Float3.Zero), 0.05f,
                    "lands on " + target);
            }
        }

        [Test]
        public void PelletsInReach_LandOnTheAimPoint()
        {
            Float3 origin = new Float3(0f, 1.5f, 0f);
            Float3 carry = new Float3(3f, -2f, 25f) * ThrowTuning.CarryShare;

            Float3[] targets = { new Float3(0f, -5f, 60f), new Float3(-40f, 3f, 110f), new Float3(10f, 30f, -120f) };
            foreach (Float3 target in targets)
            {
                Assert.IsTrue(Ballistics.SolveLaunch(origin, target, Float3.Zero, ThrowTuning.PelletSpeed,
                    ThrowTuning.PelletGravity, carry, out Float3 velocity), "in reach: " + target);
                Assert.Less(ClosestApproach(origin, velocity, ThrowTuning.PelletGravity, target, Float3.Zero), 0.05f,
                    "lands on " + target);
            }
        }

        [Test]
        public void AThrowAtTheChargingSasquatch_LeadsIt()
        {
            // Behind the rider and closing at 25 m/s while the rider runs away at 30
            Float3 origin = new Float3(0f, 1.5f, 0f);
            Float3 carry = new Float3(0f, 0f, 30f) * ThrowTuning.CarryShare;
            Float3 sasquatch = new Float3(4f, 12f, -60f);
            Float3 charge = new Float3(0f, -3f, 25f);

            Assert.IsTrue(Ballistics.SolveLaunch(origin, sasquatch, charge, ThrowTuning.SnowballSpeed,
                ThrowTuning.SnowballGravity, carry, out Float3 velocity));
            Assert.Less(ClosestApproach(origin, velocity, ThrowTuning.SnowballGravity, sasquatch, charge), 0.1f);

            // Aimed where it stands, the same throw would sail past it
            Ballistics.SolveLaunch(origin, sasquatch, Float3.Zero, ThrowTuning.SnowballSpeed,
                ThrowTuning.SnowballGravity, carry, out Float3 unled);
            Assert.Greater(ClosestApproach(origin, unled, ThrowTuning.SnowballGravity, sasquatch, charge), 1.5f,
                "without the lead it misses by more than the Sasquatch is wide");
        }

        /// <summary>The snow's normal on a slope falling away down +Z at this many degrees.</summary>
        private static Float3 SlopeNormal(float degrees)
        {
            float grade = MathF.Tan(degrees / Deg);
            return new Float3(0f, 1f, grade) * (1f / MathF.Sqrt(1f + grade * grade));
        }

        [Test]
        public void ARidersVelocity_FollowsTheSnow_AtItsSpeedAcrossTheGround()
        {
            Float3 normal = SlopeNormal(15f);
            float grade = MathF.Tan(15f / Deg);

            // Straight down the fall line: its speed across the ground, and dropping with the slope
            Float3 down = Ballistics.RidingVelocity(new Float3(0f, 0f, 1f), 25f, normal);
            Assert.AreEqual(25f, down.FlatLength, 1e-3f);
            Assert.AreEqual(0f, down.X, 1e-4f);
            Assert.AreEqual(-25f * grade, down.Y, 1e-3f);

            // Carving 40 degrees across it: only the heading's way across the ground counts
            var heading = new Float3(MathF.Sin(40f / Deg), 0.3f, MathF.Cos(40f / Deg));
            Float3 across = Ballistics.RidingVelocity(heading, 25f, normal);
            Assert.AreEqual(25f, across.FlatLength, 1e-3f);
            Assert.AreEqual(MathF.Sin(40f / Deg), across.X / across.FlatLength, 1e-4f);
            Assert.AreEqual(0f, across.X * normal.X + across.Y * normal.Y + across.Z * normal.Z, 1e-3f,
                "along the snow, not into it or off it");

            // Across the fall line it neither climbs nor drops
            Assert.AreEqual(0f, Ballistics.RidingVelocity(new Float3(1f, 0f, 0f), 25f, normal).Y, 1e-4f);

            // Standing still, or with no way across the ground: nothing to lead
            Assert.AreEqual(0f, Ballistics.RidingVelocity(new Float3(0f, 0f, 1f), 0f, normal).Length);
            Assert.AreEqual(0f, Ballistics.RidingVelocity(new Float3(0f, 1f, 0f), 25f, normal).Length);
            Assert.AreEqual(0f, Ballistics.RidingVelocity(new Float3(float.NaN, 0f, 1f), 25f, normal).Length);
            Assert.AreEqual(0f, Ballistics.RidingVelocity(new Float3(0f, 0f, 1f), float.NaN, normal).Length);

            // A broken normal leaves it level; a wall-steep one never sends the lead off the scale
            Float3 broken = Ballistics.RidingVelocity(new Float3(0f, 0f, 1f), 25f, new Float3(float.NaN, 1f, 0f));
            Assert.AreEqual(25f, broken.Z, 1e-4f);
            Assert.AreEqual(0f, broken.Y);
            Float3 wall = Ballistics.RidingVelocity(new Float3(0f, 0f, 1f), 25f, new Float3(0f, 0.01f, 1f));
            Assert.IsFalse(float.IsNaN(wall.Y) || float.IsInfinity(wall.Y));
            Assert.LessOrEqual(MathF.Abs(wall.Y), 25f * 5f + 0.01f);
        }

        [Test]
        public void AThrowAtARiderKeepingPace_LeadsIt()
        {
            // The player and a skier side by side down a 15-degree slope at 25 m/s, the skier
            // 15 m off to the right; a throw keeps 40% of the player's speed
            Float3 pace = Ballistics.RidingVelocity(new Float3(0f, 0f, 1f), 25f, SlopeNormal(15f));
            Float3 carry = pace * ThrowTuning.CarryShare;
            Float3 origin = new Float3(0.3f, 1.4f, 0f);
            Float3 skier = new Float3(15f, 1f, 0.5f);

            Assert.IsTrue(Ballistics.SolveLaunch(origin, skier, pace, ThrowTuning.SnowballSpeed,
                ThrowTuning.SnowballGravity, carry, out Float3 snowball));
            Assert.Less(ClosestApproach(origin, snowball, ThrowTuning.SnowballGravity, skier, pace), 0.1f,
                "led, a snowball meets the skier");

            Assert.IsTrue(Ballistics.SolveLaunch(origin, skier, pace, ThrowTuning.PelletSpeed,
                ThrowTuning.PelletGravity, carry, out Float3 pellet));
            Assert.Less(ClosestApproach(origin, pellet, ThrowTuning.PelletGravity, skier, pace), 0.1f,
                "and so does a pellet");

            // Thrown at where the skier was, both pass metres behind it: far more than its 0.5 m
            Ballistics.SolveLaunch(origin, skier, Float3.Zero, ThrowTuning.SnowballSpeed,
                ThrowTuning.SnowballGravity, carry, out Float3 unledSnowball);
            Assert.Greater(ClosestApproach(origin, unledSnowball, ThrowTuning.SnowballGravity, skier, pace), 5f);
            Ballistics.SolveLaunch(origin, skier, Float3.Zero, ThrowTuning.PelletSpeed,
                ThrowTuning.PelletGravity, carry, out Float3 unledPellet);
            Assert.Greater(ClosestApproach(origin, unledPellet, ThrowTuning.PelletGravity, skier, pace), 2f);
        }

        [Test]
        public void OutOfReach_ThrowsAtFortyFiveDegrees_AsFarAsItGoes()
        {
            float range = Ballistics.MaxRange(ThrowTuning.SnowballSpeed, ThrowTuning.SnowballGravity);
            Assert.Greater(range, 100f, "a snowball can reach the Sasquatch once it gets close");
            Assert.Less(range, ThrowTuning.AimRange, "but not everything the aim can see");

            Float3 target = new Float3(120f, 0f, 160f);     // 200 m off
            Assert.IsFalse(Ballistics.SolveLaunch(Float3.Zero, target, Float3.Zero, ThrowTuning.SnowballSpeed,
                ThrowTuning.SnowballGravity, Float3.Zero, out Float3 velocity));

            Assert.AreEqual(45f, MathF.Atan2(velocity.Y, velocity.FlatLength) * Deg, 0.01f);
            Assert.AreEqual(0.6f, velocity.X / velocity.FlatLength, 0.001f, "still towards the target");
            Assert.AreEqual(0.8f, velocity.Z / velocity.FlatLength, 0.001f);
            Assert.AreEqual(range, LevelRange(velocity, ThrowTuning.SnowballGravity), 0.1f, "and as far as a throw goes");

            Assert.IsFalse(Ballistics.SolveAngle(500f, 0f, ThrowTuning.SnowballSpeed, ThrowTuning.SnowballGravity, out float angle));
            Assert.AreEqual(Ballistics.MaxRangeAngle, angle, 1e-6f);
        }

        [Test]
        public void PelletDrop_IsSmall()
        {
            // Fired flat, a pellet falls less than a metre over 60 m; a snowball falls a lot more
            float pelletTime = 60f / ThrowTuning.PelletSpeed;
            float snowballTime = 60f / ThrowTuning.SnowballSpeed;
            Float3 pellet = Float3.Zero, pelletVelocity = new Float3(0f, 0f, ThrowTuning.PelletSpeed);
            Float3 snowball = Float3.Zero, snowballVelocity = new Float3(0f, 0f, ThrowTuning.SnowballSpeed);
            Ballistics.Step(ref pellet, ref pelletVelocity, ThrowTuning.PelletGravity, pelletTime);
            Ballistics.Step(ref snowball, ref snowballVelocity, ThrowTuning.SnowballGravity, snowballTime);

            Assert.AreEqual(60f, pellet.Z, 0.001f);
            Assert.Less(-pellet.Y, 1f);
            Assert.Greater(-pellet.Y, 0f, "it does drop, a little");
            Assert.Greater(-snowball.Y, 10f * -pellet.Y);

            // So aiming a pellet at something 100 m off barely lifts it
            Assert.IsTrue(Ballistics.SolveAngle(100f, 0f, ThrowTuning.PelletSpeed, ThrowTuning.PelletGravity, out float angle));
            Assert.Less(angle * Deg, 2.5f);
        }

        [Test]
        public void StraightUpAndDown_AreSolvedToo()
        {
            Assert.IsTrue(Ballistics.SolveAngle(0f, 10f, ThrowTuning.SnowballSpeed, ThrowTuning.SnowballGravity, out float up));
            Assert.AreEqual(90f, up * Deg, 0.001f);
            Assert.IsFalse(Ballistics.SolveAngle(0f, 1000f, ThrowTuning.SnowballSpeed, ThrowTuning.SnowballGravity, out _),
                "too high to climb to");
            Assert.IsTrue(Ballistics.SolveAngle(0f, -10f, ThrowTuning.SnowballSpeed, ThrowTuning.SnowballGravity, out float down));
            Assert.AreEqual(-90f, down * Deg, 0.001f);

            // Nothing to throw with, or nonsense in, gives no solution and no NaN
            Assert.IsFalse(Ballistics.SolveAngle(10f, 0f, 0f, ThrowTuning.SnowballGravity, out float none));
            Assert.IsFalse(float.IsNaN(none));
            Assert.IsFalse(Ballistics.SolveAngle(float.NaN, 0f, 10f, ThrowTuning.SnowballGravity, out none));
            Assert.IsFalse(float.IsNaN(none));
        }

        [Test]
        public void Stepping_FollowsTheSameArc_AtAnyFrameRate()
        {
            Float3 slow = Float3.Zero, slowVelocity = new Float3(3f, 14f, 30f);
            Float3 fast = Float3.Zero, fastVelocity = slowVelocity;

            for (int i = 0; i < 30; i++) Ballistics.Step(ref slow, ref slowVelocity, ThrowTuning.SnowballGravity, 1f / 30f);
            for (int i = 0; i < 144; i++) Ballistics.Step(ref fast, ref fastVelocity, ThrowTuning.SnowballGravity, 1f / 144f);

            Assert.Less(Float3.Distance(slow, fast), 0.01f);
            Assert.Less(Float3.Distance(slowVelocity, fastVelocity), 0.01f);

            // One second under gravity: exactly the parabola
            Assert.AreEqual(14f - 0.5f * ThrowTuning.SnowballGravity, slow.Y, 0.01f);
        }
    }
}
