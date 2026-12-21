using System;
using NUnit.Framework;
using Shredsquatch.Throwing;
using Shredsquatch.Wildlife;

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

        /// <summary>How near a snowball's middle must pass to the bear's for the throw to hit it.</summary>
        private static readonly float BearReach = CritterSize.Of(CritterKind.Bear).HitRadius + ThrowTuning.SnowballRadius;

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

        /// <summary>The snow on a run that changes grade at z = 20: this many degrees above it, that many below.</summary>
        private static Func<float, float, float> GradeChange(float upperDegrees, float lowerDegrees)
        {
            float upper = MathF.Tan(upperDegrees / Deg);
            float lower = MathF.Tan(lowerDegrees / Deg);
            return (x, z) => z < 20f ? -upper * z : -upper * 20f - lower * (z - 20f);
        }

        /// <summary>
        /// A drop's landing as the terrain shapes its drops and cliff jumps: a 0.15 grade that ends
        /// 30 m down at a knuckle and falls height metres over landing metres in a smooth curve,
        /// which whatever runs there follows down rather than leaving the snow.
        /// </summary>
        private static Func<float, float, float> DropLanding(float height, float landing)
        {
            return (x, z) =>
            {
                float u = Math.Clamp((z - 30f) / landing, 0f, 1f);
                return -0.15f * z + height * (1f - u * u * (3f - 2f * u));
            };
        }

        /// <summary>The thrower's look at the snow, over a made-up run: snow everywhere, at height.</summary>
        private static Ballistics.SnowHeight Snow(Func<float, float, float> height)
        {
            return (float x, float z, out float found) =>
            {
                found = height(x, z);
                return true;
            };
        }

        /// <summary>
        /// How close a throw passes to something that keeps its pace across the ground (an elk, a
        /// rider): across the ground at lead's pace, and all the way as high above the snow as it
        /// is at the start.
        /// </summary>
        private static float ClosestApproachOverSnow(Float3 origin, Float3 velocity, float gravity, Float3 target,
            Float3 lead, Func<float, float, float> snow, float seconds = 3f)
        {
            float above = target.Y - snow(target.X, target.Z);
            Float3 Runner(float t)
            {
                float x = target.X + lead.X * t;
                float z = target.Z + lead.Z * t;
                return new Float3(x, snow(x, z) + above, z);
            }

            Float3 position = origin;
            Float3 previous = position - Runner(0f);
            float best = previous.Length;
            for (int i = 1; i * Step < seconds; i++)
            {
                Ballistics.Step(ref position, ref velocity, gravity, Step);
                Float3 relative = position - Runner(i * Step);
                best = MathF.Min(best, DistanceToOrigin(previous, relative));
                previous = relative;
            }
            return best;
        }

        // The bear runs from the rider at about its full tuck's speed, along the snow
        private const float BearSpeed = 32f;
        private static readonly float BearMiddle = CritterSize.Of(CritterKind.Bear).HitCentreY;
        private static readonly float BackOfTheBear = CritterSize.Of(CritterKind.Bear).HitLength * 0.5f;

        /// <summary>
        /// The bear running over the snow the way BearActor moves it: 60 frames a second, each
        /// frame BearSpeed along the snow at heading (radians across the fall line), laid onto the
        /// slope where it stands (BearPath.OnSnow), the slope found from the snow 1.5 m either side
        /// as the wildlife finds it. Its feet are on the snow: frame 0 is where it was a frame ago,
        /// frame 1 where it is now.
        /// </summary>
        private static Float3[] BearRun(Func<float, float, float> snow, float x, float z, float heading, float seconds = 3.2f)
        {
            const float slopeStep = 1.5f;
            int frames = (int)(seconds * 60f) + 3;
            var run = new Float3[frames];
            for (int i = 0; i < frames; i++)
            {
                run[i] = new Float3(x, snow(x, z), z);
                BearPath.OnSnow(heading, snow(x - slopeStep, z) - snow(x + slopeStep, z), 2f * slopeStep,
                    snow(x, z - slopeStep) - snow(x, z + slopeStep), out float dx, out float dz);
                x += dx * BearSpeed / 60f;
                z += dz * BearSpeed / 60f;
            }
            return run;
        }

        /// <summary>
        /// How the bear says it goes on from at (BearActor sets its body's velocity so, for the aim
        /// to lead it by): its heading laid onto the slope under it there, at BearSpeed, rising or
        /// falling with that slope. Across the ground this is its next frame's step in BearRun.
        /// </summary>
        private static Float3 Going(Func<float, float, float> snow, Float3 at, float heading)
        {
            const float slopeStep = 1.5f;
            float nx = snow(at.X - slopeStep, at.Z) - snow(at.X + slopeStep, at.Z);
            float ny = 2f * slopeStep;
            float nz = snow(at.X, at.Z - slopeStep) - snow(at.X, at.Z + slopeStep);
            BearPath.OnSnow(heading, nx, ny, nz, out float acrossX, out float acrossZ);
            float x = acrossX * BearSpeed;
            float z = acrossZ * BearSpeed;
            return new Float3(x, -(nx * x + nz * z) / ny, z);
        }

        /// <summary>What a throw at the running bear did.</summary>
        private struct Outcome
        {
            /// <summary>How near it came to the spot on the bear it was aimed at, before the snow stopped it.</summary>
            public float Closest;

            /// <summary>It went into the snow short of the bear.</summary>
            public bool Short;

            /// <summary>The hand could see that spot when the throw passed it: a straight line to it clears the snow.</summary>
            public bool InSight;
        }

        /// <summary>
        /// Fly a throw at the spot offset from the running bear's feet, frame by frame, until the
        /// snow stops it (its middle a snowball's radius from the snow), or for seconds.
        /// </summary>
        private static Outcome FlyAtTheBear(Float3 origin, Float3 velocity, Float3[] run, Float3 offset,
            Func<float, float, float> snow, float seconds = 3f)
        {
            Float3 Spot(float t)
            {
                float frame = 1f + t * 60f;
                int i = Math.Min((int)frame, run.Length - 2);
                float part = Math.Min(frame - i, 1f);
                return run[i] + (run[i + 1] - run[i]) * part + offset;
            }

            Float3 position = origin;
            Float3 previous = position - Spot(0f);
            var outcome = new Outcome { Closest = previous.Length };
            float when = 0f;
            for (int i = 1; i * Step < seconds; i++)
            {
                Ballistics.Step(ref position, ref velocity, ThrowTuning.SnowballGravity, Step);
                Float3 spot = Spot(i * Step);
                Float3 relative = position - spot;
                float near = DistanceToOrigin(previous, relative);
                if (near < outcome.Closest)
                {
                    outcome.Closest = near;
                    when = i * Step;
                }
                previous = relative;

                if (position.Y - ThrowTuning.SnowballRadius < snow(position.X, position.Z))
                {
                    outcome.Short = (position - origin).FlatLength < (spot - origin).FlatLength - 2f;
                    break;
                }
            }

            Float3 seen = Spot(when);
            Float3 sight = seen - origin;
            int samples = (int)(sight.Length / 0.5f);
            outcome.InSight = true;
            for (int k = 1; k < samples; k++)
            {
                Float3 point = origin + sight * ((float)k / samples);
                if (Float3.Distance(point, seen) > 1f && point.Y < snow(point.X, point.Z) + Ballistics.SnowClearance)
                {
                    outcome.InSight = false;
                    break;
                }
            }
            return outcome;
        }

        /// <summary>How a throw at the running bear is led in the tests below.</summary>
        private enum Led
        {
            AlongItsLine,           // on along the line it is on now
            AtItsPace,              // keeping its pace across the ground, as an elk or a rider does
            LikeABoard,             // as it goes, from its middle
            LikeABoardFromTheSpot   // as it goes, but from the spot aimed at rather than its middle
        }

        /// <summary>
        /// The rider throws a snowball at the bear from gap metres behind it as it runs on from at
        /// metres down the run, heading radians across the fall line: at its middle, or at its back
        /// (the back of its hit capsule, behind its middle along its way), led as led says.
        /// </summary>
        private static Outcome ThrowAtTheBear(Func<float, float, float> snow, float at, float gap, Led led,
            float heading = 0f, bool back = false)
        {
            Float3[] run = BearRun(snow, 0f, at, heading);
            Float3 lead = Going(snow, run[1], heading);     // as the aim reads it (CritterBody.Velocity)
            Float3 middle = run[1] + new Float3(0f, BearMiddle, 0f);
            Float3 target = middle;
            if (back)
            {
                Float3 way = run[2] - run[0];
                target = middle - way * (BackOfTheBear / way.Length);
            }

            // The rider keeps 33 m/s across the ground straight down the run
            float from = run[1].Z - gap;
            float x = run[1].X + 0.3f;
            float riderSlope = (snow(x, from + 0.75f) - snow(x, from - 0.75f)) / 1.5f;
            Float3 origin = new Float3(x, snow(x, from) + 1.4f, from);
            Float3 carry = new Float3(0f, 33f * riderSlope, 33f) * ThrowTuning.CarryShare;

            float speed = ThrowTuning.SnowballSpeed, gravity = ThrowTuning.SnowballGravity;
            Float3 followed = led switch
            {
                Led.AlongItsLine => lead,
                Led.AtItsPace => Ballistics.LeadOverSnow(origin, target, lead, speed, gravity, carry, Snow(snow)),
                Led.LikeABoard => Ballistics.LeadOverSnow(origin, target, middle, lead, speed, gravity, carry, Snow(snow), true),
                _ => Ballistics.LeadOverSnow(origin, target, target, lead, speed, gravity, carry, Snow(snow), true)
            };
            Assert.IsTrue(Ballistics.SolveLaunch(origin, target, followed, speed, gravity, carry, out Float3 snowball),
                "the bear is in reach " + gap + " m out");
            return FlyAtTheBear(origin, snowball, run, target - run[1], snow);
        }

        /// <summary>
        /// What a throw led at the bear as it goes must do: meet it wherever the hand can see it
        /// when the throw gets there, and otherwise (behind the brow of a steeper slope) not go into
        /// the snow short of it where a throw along its line would not, and pass it nearer than
        /// that throw does.
        /// </summary>
        private static void AssertLedAsItGoes(Outcome led, Outcome alongItsLine, string where)
        {
            if (!alongItsLine.Short) Assert.IsFalse(led.Short, "not into the snow short of it: " + where);
            if (led.InSight)
            {
                Assert.Less(led.Closest, 0.2f, "in sight, it is met: " + where);
            }
            else if (!led.Short && led.Closest > BearReach)
            {
                Assert.Less(led.Closest, alongItsLine.Closest, "over the brow, nearer than along its line: " + where);
            }
        }

        private static void AssertSame(Float3 expected, Float3 actual, string why)
        {
            Assert.AreEqual(expected.X, actual.X, 0f, why);
            Assert.AreEqual(expected.Y, actual.Y, 0f, why);
            Assert.AreEqual(expected.Z, actual.Z, 0f, why);
        }

        [Test]
        public void WhereTheSlopeRunsOut_TheThrowMeetsTheBear()
        {
            // Down a 25-degree slope that runs out at 4 degrees, from 14 to 29 m behind it. Going
            // like a board it crosses the ground a sixth faster on the 4-degree snow than on the
            // 25-degree snow at the same speed, and the hand sees all the way down
            Func<float, float, float> snow = GradeChange(25f, 4f);
            int throws = 0, missedAlongItsLine = 0;
            float asItGoes = 0f, atItsPace = 0f;
            foreach (float gap in new[] { 14f, 22f, 29f })
            {
                foreach (float at in new[] { 4f, 8f, 12f })
                {
                    string where = at + " m down, from " + gap + " m back";
                    Outcome led = ThrowAtTheBear(snow, at, gap, Led.LikeABoard);
                    Outcome line = ThrowAtTheBear(snow, at, gap, Led.AlongItsLine);
                    Assert.IsTrue(led.InSight, "in sight: " + where);
                    AssertLedAsItGoes(led, line, where);

                    throws++;
                    asItGoes += led.Closest;
                    atItsPace += ThrowAtTheBear(snow, at, gap, Led.AtItsPace).Closest;
                    if (line.Closest > BearReach) missedAlongItsLine++;
                }
            }

            Assert.Greater(atItsPace, asItGoes * 5f, "led at the pace it crosses the ground now, the throws are well off");
            Assert.Greater(missedAlongItsLine * 4, throws * 3, "led along the line it is on now, nearly all of them miss");
        }

        [Test]
        public void AtTheBrowOfASteeperSlope_TheThrowGoesJustOverIt_NotIntoTheSnow()
        {
            // The bear running at a break where the slope steepens from 4 to 25 degrees, and at the
            // knuckles of the terrain's drops and cliff jumps, the rider on the gentler snow behind
            // it: by the time a throw gets there the brow hides where the bear will be, and the
            // throw to there would go into the snow in front of the rider
            int throws = 0, hits = 0;
            void Brow(Func<float, float, float> snow, float at, float gap, string what)
            {
                string where = what + ", " + at + " m down, from " + gap + " m back";
                Outcome led = ThrowAtTheBear(snow, at, gap, Led.LikeABoard);
                Outcome line = ThrowAtTheBear(snow, at, gap, Led.AlongItsLine);
                Assert.IsFalse(line.Short, "along its line the throw sails over: " + where);
                AssertLedAsItGoes(led, line, where);

                throws++;
                if (led.Closest <= BearReach) hits++;
            }

            foreach (float gap in new[] { 14f, 22f, 29f })
            {
                foreach (float at in new[] { 4f, 8f, 12f }) Brow(GradeChange(4f, 25f), at, gap, "the 4-to-25-degree break");
            }
            foreach ((float height, float landing) in new[] { (5f, 22f), (7f, 28f), (10f, 40f), (13f, 48f) })
            {
                foreach (float gap in new[] { 18f, 25f })
                {
                    foreach (float at in new[] { 14f, 18f, 22f, 26f })
                    {
                        Brow(DropLanding(height, landing), at, gap, "the " + height + " m drop's knuckle");
                    }
                }
            }

            Assert.GreaterOrEqual(hits, 5, "just over the brow, it still meets the bear where it has not dropped too far past it");
            Assert.Less(hits * 2, throws, "though mostly it has, and the throw passes just over it");
        }

        [Test]
        public void BehindABankNoThrowGetsOver_ItIsLedToWhereItWillBeAllTheSame()
        {
            // The bear over 1.6 m rollers 30 m ahead of the rider, and between them a bank of snow
            // 8 m high: neither the throw to where the bear will be nor the one along its line
            // gets over it, so easing the lead back toward its line clears nothing, and it is led
            // to where it will be as if the bank were not there
            float rollerGrade = MathF.Tan(8.5f / Deg);
            Func<float, float, float> whoops = (x, z) => -rollerGrade * z + 1.6f * MathF.Sin(2f * MathF.PI * z / 60f);
            Float3[] run = BearRun(whoops, 0f, 5f, 0f);
            Float3 going = Going(whoops, run[1], 0f);
            Float3 bear = run[1] + new Float3(0f, BearMiddle, 0f);
            float back = run[1].Z - 30f;
            Float3 hand = new Float3(0.3f, whoops(0.3f, back) + 1.4f, back);
            Float3 carry = new Float3(0f, 33f * (whoops(0f, back + 0.75f) - whoops(0f, back - 0.75f)) / 1.5f, 33f)
                * ThrowTuning.CarryShare;
            float speed = ThrowTuning.SnowballSpeed, gravity = ThrowTuning.SnowballGravity;

            float bank = run[1].Z - 15f;
            Func<float, float, float> banked = (x, z) => MathF.Abs(z - bank) < 1f ? whoops(x, z) + 8f : whoops(x, z);

            // How high the throw led by lead is as it comes over the bank
            float OverTheBank(Float3 lead)
            {
                Assert.IsTrue(Ballistics.SolveLaunch(hand, bear, lead, speed, gravity, carry, out Float3 v), "in reach");
                float t = (bank - hand.Z) / v.Z;
                return hand.Y + v.Y * t - 0.5f * gravity * t * t;
            }

            foreach (bool likeABoard in new[] { false, true })
            {
                string how = likeABoard ? ", like a board" : "";
                Float3 open = Ballistics.LeadOverSnow(hand, bear, bear, going, speed, gravity, carry, Snow(whoops), likeABoard);
                Assert.Greater((open - going).Length, 3f, "over the rollers it is led well off its line" + how);
                Assert.Less(OverTheBank(open), banked(0f, bank), "the throw to where it will be goes into the bank" + how);
                Assert.Less(OverTheBank(going), banked(0f, bank), "and so does the one along its line" + how);

                AssertSame(open, Ballistics.LeadOverSnow(hand, bear, bear, going, speed, gravity, carry, Snow(banked), likeABoard),
                    "behind the bank it is led to where it will be all the same" + how);
            }
        }

        [Test]
        public void APellet_GoesAsCloseOverTheSnowAsItsSizeLetsIt()
        {
            // A pellet at the bear over 1.6 m rollers from 22 m back, and between them a ridge of
            // snow that the pellet led to where the bear will be passes 0.165 m over: further than
            // a pellet's radius and SnowClearanceMargin, not as far as a snowball's would need. The
            // pellet is led over it as if it were not there; a throw a snowball's size would be
            // eased back toward the bear's line, and higher, to clear it
            float rollerGrade = MathF.Tan(8.5f / Deg);
            Func<float, float, float> whoops = (x, z) => -rollerGrade * z + 1.6f * MathF.Sin(2f * MathF.PI * z / 60f);
            Float3[] run = BearRun(whoops, 0f, 0f, 0f);
            Float3 going = Going(whoops, run[1], 0f);
            Float3 bear = run[1] + new Float3(0f, BearMiddle, 0f);
            float back = run[1].Z - 22f;
            Float3 hand = new Float3(0.3f, whoops(0.3f, back) + 1.4f, back);
            Float3 carry = new Float3(0f, 33f * (whoops(0f, back + 0.75f) - whoops(0f, back - 0.75f)) / 1.5f, 33f)
                * ThrowTuning.CarryShare;
            float speed = ThrowTuning.PelletSpeed, gravity = ThrowTuning.PelletGravity;
            float ridge = run[1].Z - 11f;
            Assert.Greater(ThrowTuning.PelletRadius + Ballistics.SnowClearanceMargin, 0.1f);
            Assert.Less(ThrowTuning.PelletRadius + Ballistics.SnowClearanceMargin, 0.165f);
            Assert.Greater(ThrowTuning.SnowballRadius + Ballistics.SnowClearanceMargin, 0.165f);

            foreach (bool likeABoard in new[] { false, true })
            {
                string how = likeABoard ? ", like a board" : "";
                Float3 open = Ballistics.LeadOverSnow(hand, bear, bear, going, speed, gravity, carry, Snow(whoops), likeABoard,
                    ThrowTuning.PelletRadius);
                Assert.Greater((open - going).Length, 1f, "over the rollers it is led off its line" + how);

                Assert.IsTrue(Ballistics.SolveLaunch(hand, bear, open, speed, gravity, carry, out Float3 v), "in reach" + how);
                float Arc(float z)
                {
                    float t = (z - hand.Z) / v.Z;
                    return hand.Y + v.Y * t - 0.5f * gravity * t * t;
                }
                Func<float, float, float> ridged = (x, z) => MathF.Abs(z - ridge) < 0.3f ? Arc(z) - 0.165f : whoops(x, z);

                AssertSame(open, Ballistics.LeadOverSnow(hand, bear, bear, going, speed, gravity, carry, Snow(ridged), likeABoard,
                    ThrowTuning.PelletRadius), "a pellet goes just over the ridge" + how);
                Float3 bigger = Ballistics.LeadOverSnow(hand, bear, bear, going, speed, gravity, carry, Snow(ridged), likeABoard,
                    ThrowTuning.SnowballRadius);
                Assert.Greater(bigger.Y, open.Y + 0.1f, "a throw a snowball's size is led higher to clear it" + how);
            }
        }

        [Test]
        public void WhereTheSlopeRunsOutOntoAFlat_AnElkIsLedAtItsPace()
        {
            // An elk 25 m/s across the ground down a 25-degree slope that runs out at 4 degrees,
            // the rider 14 m behind it at 27: an elk keeps its pace across the ground, so it is led so
            Func<float, float, float> snow = GradeChange(25f, 4f);
            float grade = MathF.Tan(25f / Deg);
            Float3 lead = new Float3(0f, -25f * grade, 25f);
            Float3 carry = new Float3(0f, -27f * grade, 27f) * ThrowTuning.CarryShare;
            Float3 elk = new Float3(0f, snow(0f, 12f) + 1f, 12f);
            Float3 origin = new Float3(0.3f, snow(0.3f, -2f) + 1.4f, -2f);

            Float3 followed = Ballistics.LeadOverSnow(origin, elk, lead, ThrowTuning.SnowballSpeed,
                ThrowTuning.SnowballGravity, carry, Snow(snow));
            Assert.AreEqual(lead.X, followed.X, 0f, "its way across the ground is the same");
            Assert.AreEqual(lead.Z, followed.Z, 0f);
            Assert.Greater(followed.Y, lead.Y + 0.5f, "it levels off with the snow");

            Assert.IsTrue(Ballistics.SolveLaunch(origin, elk, followed, ThrowTuning.SnowballSpeed,
                ThrowTuning.SnowballGravity, carry, out Float3 snowball));
            Assert.Less(ClosestApproachOverSnow(origin, snowball, ThrowTuning.SnowballGravity, elk, lead, snow), 0.2f);

            Ballistics.SolveLaunch(origin, elk, lead, ThrowTuning.SnowballSpeed, ThrowTuning.SnowballGravity,
                carry, out Float3 straight);
            Assert.Greater(ClosestApproachOverSnow(origin, straight, ThrowTuning.SnowballGravity, elk, lead, snow), 1.5f,
                "led along its line, the throw goes in under it");
        }

        [Test]
        public void OnEvenSnow_TheLeadIsWhatItWas()
        {
            Float3 origin = new Float3(0.3f, 1.4f, 0f);
            Float3 carry = new Float3(0f, -4f, 12f);

            // Down a 15-degree slope, carving across it, or straight across it, at its pace or like a board
            Float3 normal = SlopeNormal(15f);
            float grade = MathF.Tan(15f / Deg);
            Func<float, float, float> slope = (x, z) => -grade * z;
            Float3 target = new Float3(3f, slope(3f, 20f) + 1f, 20f);
            Float3[] headings =
            {
                new Float3(0f, 0f, 1f),
                new Float3(MathF.Sin(40f / Deg), 0f, MathF.Cos(40f / Deg)),
                new Float3(1f, 0f, 0f)
            };
            foreach (bool likeABoard in new[] { false, true })
            {
                foreach (Float3 heading in headings)
                {
                    Float3 lead = Ballistics.RidingVelocity(heading, 25f, normal);
                    Float3 followed = Ballistics.LeadOverSnow(origin, target, target, lead, ThrowTuning.SnowballSpeed,
                        ThrowTuning.SnowballGravity, carry, Snow(slope), likeABoard);
                    Assert.Less(Float3.Distance(lead, followed), 1e-3f,
                        "the snow goes on as it is: " + heading.X + (likeABoard ? ", like a board" : ""));
                }

                // And on the flat
                Float3 running = new Float3(8f, 0f, 20f);
                Float3 ahead = new Float3(5f, 1f, 30f);
                Float3 onFlat = Ballistics.LeadOverSnow(origin, ahead, ahead, running, ThrowTuning.SnowballSpeed,
                    ThrowTuning.SnowballGravity, carry, Snow((x, z) => 0f), likeABoard);
                Assert.Less(Float3.Distance(running, onFlat), 1e-4f);
            }
        }

        [Test]
        public void OverTheRollers_TheThrowMeetsIt_WhereverItIsInSight()
        {
            // Whoops 60 m long across an 8.5-degree slope, as big as the terrain makes them, with
            // the bear at every point of a whoop and the rider 15 to 29 m behind it: where a crest
            // hides it from the hand, the throw goes just over the crest
            float grade = MathF.Tan(8.5f / Deg);
            int throws = 0, seen = 0, missedAtItsPace = 0, missedAlongItsLine = 0;
            foreach (float size in new[] { 1f, 1.6f })
            {
                Func<float, float, float> snow = (x, z) => -grade * z + size * MathF.Sin(2f * MathF.PI * z / 60f);
                foreach (float gap in new[] { 15f, 22f, 29f })
                {
                    for (int point = 0; point < 12; point++)
                    {
                        float at = point * 5f;
                        string where = size + " m whoops from " + gap + " m back, " + at + " m along one";
                        Outcome led = ThrowAtTheBear(snow, at, gap, Led.LikeABoard);
                        Outcome line = ThrowAtTheBear(snow, at, gap, Led.AlongItsLine);
                        AssertLedAsItGoes(led, line, where);

                        throws++;
                        if (led.InSight) seen++;
                        if (ThrowAtTheBear(snow, at, gap, Led.AtItsPace).Closest > BearReach) missedAtItsPace++;
                        if (line.Closest > BearReach) missedAlongItsLine++;
                    }
                }
            }

            Assert.Greater(seen * 3, throws, "for over a third of the throws the bear is in sight");
            // The board's steepness pace (BearPath.OnSnow) evens out the bear's pace over the rollers, so led
            // at the pace it crosses the ground now, fewer throws miss than they once did; some still do
            Assert.GreaterOrEqual(missedAtItsPace, 1, "led at the pace it crosses the ground now, some throws miss");
            Assert.Greater(missedAlongItsLine * 3, throws * 2, "led along the line it is on now, most of them miss");
        }

        [Test]
        public void DownADropsLanding_TheThrowMeetsIt()
        {
            // The terrain's drops (5 m over 22, 7 over 28) and cliff jumps (10 over 40, 13 over 48):
            // the bear on the table well before the knuckle with the rider 18 m behind it, and the
            // bear down the landing with the rider 8 m behind it, both past the knuckle
            float asItGoes = 0f, atItsPace = 0f;
            foreach ((float height, float landing) in new[] { (5f, 22f), (7f, 28f), (10f, 40f), (13f, 48f) })
            {
                Func<float, float, float> snow = DropLanding(height, landing);
                foreach ((float at, float gap) in new[] { (6f, 18f), (10f, 18f), (40f, 8f), (44f, 8f), (48f, 8f) })
                {
                    string where = "the " + height + " m drop, " + at + " m down, from " + gap + " m back";
                    Outcome led = ThrowAtTheBear(snow, at, gap, Led.LikeABoard);
                    AssertLedAsItGoes(led, ThrowAtTheBear(snow, at, gap, Led.AlongItsLine), where);
                    Assert.Less(led.Closest, 0.2f, "it is met: " + where);

                    asItGoes += led.Closest;
                    atItsPace += ThrowAtTheBear(snow, at, gap, Led.AtItsPace).Closest;
                }
            }

            Assert.Greater(atItsPace, asItGoes * 5f, "led at the pace it crosses the ground now, the throws are well off");
        }

        [Test]
        public void AtAnAngleAcrossTheSlope_TheThrowFollowsItsWay_AsTheSlopeTurnsIt()
        {
            // Running 20 and 35 degrees across the fall line, the slope turns its way across the
            // ground away from the fall line, the more the steeper it is: where a 25-degree slope
            // runs out at 4 degrees, and down the 7 m drop's landing
            float asItGoes = 0f, atItsPace = 0f;
            foreach (float degrees in new[] { 20f, 35f })
            {
                float heading = degrees / Deg;
                void Angled(Func<float, float, float> snow, float at, float gap, string what)
                {
                    string where = degrees + " degrees across " + what + ", " + at + " m down, from " + gap + " m back";
                    Outcome led = ThrowAtTheBear(snow, at, gap, Led.LikeABoard, heading);
                    Assert.IsTrue(led.InSight, "in sight: " + where);
                    AssertLedAsItGoes(led, ThrowAtTheBear(snow, at, gap, Led.AlongItsLine, heading), where);

                    asItGoes += led.Closest;
                    atItsPace += ThrowAtTheBear(snow, at, gap, Led.AtItsPace, heading).Closest;
                }

                foreach (float gap in new[] { 14f, 22f })
                {
                    foreach (float at in new[] { 4f, 8f, 12f }) Angled(GradeChange(25f, 4f), at, gap, "the run-out");
                }
                foreach (float at in new[] { 40f, 44f, 48f }) Angled(DropLanding(7f, 28f), at, 8f, "the landing");
            }

            Assert.Greater(atItsPace, asItGoes * 5f, "led along its way at its pace now, the throws are well off");
        }

        [Test]
        public void AThrowAtItsBack_IsLedAsItsMiddleGoes()
        {
            // The aim meets the bear's back when the rider is behind it: the throw follows its middle
            // (where it was measured), and the spot on its back goes along with it. Followed from the
            // spot instead, the throw is led as a bear a metre behind it would go
            float fromTheMiddle = 0f, fromTheSpot = 0f;
            void Back(Func<float, float, float> snow, float at, float gap, string what)
            {
                string where = what + ", " + at + " m down, from " + gap + " m back";
                Outcome met = ThrowAtTheBear(snow, at, gap, Led.LikeABoard, 0f, true);
                Assert.IsTrue(met.InSight, "in sight: " + where);
                Assert.Less(met.Closest, 0.2f, "its back is met: " + where);
                fromTheMiddle += met.Closest;
                fromTheSpot += ThrowAtTheBear(snow, at, gap, Led.LikeABoardFromTheSpot, 0f, true).Closest;
            }

            foreach (float gap in new[] { 18f, 25f })
            {
                foreach (float at in new[] { 4f, 8f, 12f }) Back(GradeChange(25f, 4f), at, gap, "the run-out");
            }
            foreach ((float height, float landing) in new[] { (7f, 28f), (13f, 48f) })
            {
                foreach (float at in new[] { 40f, 44f, 48f }) Back(DropLanding(height, landing), at, 8f, "the " + height + " m landing");
            }

            Assert.Greater(fromTheSpot, fromTheMiddle * 3f, "followed from the spot, the throws are further off");
        }

        [Test]
        public void TheLeadIsLeftAlone_ForWhatIsNotRunningOnTheSnow()
        {
            Func<float, float, float> snow = GradeChange(4f, 25f);
            Ballistics.SnowHeight found = Snow(snow);
            float grade = MathF.Tan(4f / Deg);
            Float3 lead = new Float3(0f, -31f * grade, 31f);
            Float3 carry = new Float3(0f, -33f * grade, 33f) * ThrowTuning.CarryShare;
            Float3 origin = new Float3(0.3f, snow(0.3f, -10f) + 1.4f, -10f);
            Float3 bear = new Float3(0f, snow(0f, 4f) + 1f, 4f);

            foreach (bool likeABoard in new[] { false, true })
            {
                string how = likeABoard ? ", like a board" : "";
                Float3 Follow(Float3 from, Float3 target, Float3 running, Ballistics.SnowHeight under) =>
                    Ballistics.LeadOverSnow(from, target, target, running, ThrowTuning.SnowballSpeed,
                        ThrowTuning.SnowballGravity, carry, under, likeABoard);

                // On the snow it is followed down: the rest are the cases where it is not
                Assert.Less(Follow(origin, bear, lead, found).Y, lead.Y - 0.5f);

                // High above the snow (in a leap), or under it
                Float3 high = new Float3(0f, snow(0f, 4f) + Ballistics.SnowFollowHeight + 1f, 4f);
                AssertSame(lead, Follow(origin, high, lead, found), "high above the snow" + how);
                Float3 under = new Float3(0f, snow(0f, 4f) - Ballistics.SnowFollowBelow - 1f, 4f);
                AssertSame(lead, Follow(origin, under, lead, found), "under the snow" + how);

                // Only going up or down
                Float3 upright = new Float3(0f, -3f, 0.05f);
                AssertSame(upright, Follow(origin, bear, upright, found), "going nowhere across the ground" + how);

                // No snow, a broken height, or nothing to look with
                Ballistics.SnowHeight none = (float x, float z, out float height) =>
                {
                    height = 0f;
                    return false;
                };
                Ballistics.SnowHeight broken = (float x, float z, out float height) =>
                {
                    height = float.NaN;
                    return true;
                };
                AssertSame(lead, Follow(origin, bear, lead, none), "no snow found" + how);
                AssertSame(lead, Follow(origin, bear, lead, broken), "a broken height" + how);
                AssertSame(lead, Follow(origin, bear, lead, null), "nothing to look with" + how);

                // A broken height partway along its way, the snow sound either side of it
                Ballistics.SnowHeight brokenAhead = (float x, float z, out float height) =>
                {
                    height = z > 9f && z < 13f ? float.NaN : snow(x, z);
                    return true;
                };
                AssertSame(lead, Follow(origin, bear, lead, brokenAhead), "a broken height along its way" + how);

                // Snow under it now but none where the throw will meet it
                Ballistics.SnowHeight endsAhead = (float x, float z, out float height) =>
                {
                    height = snow(x, z);
                    return z < 6f;
                };
                AssertSame(lead, Follow(origin, bear, lead, endsAhead), "no snow where it will be" + how);

                // A ledge (the snow 20 m down past it) or a sharp dip across its way, where it would
                // leave the snow. The terrain has neither: its drops and cliff jumps land on smooth
                // curves, and its crevasses are holes in the snow's mesh that the snow's height runs
                // on over at the rim
                Func<float, float, float> ledge = (x, z) => z < 10f ? -grade * z : -grade * z - 20f;
                Float3 nearLedge = new Float3(0f, ledge(0f, 4f) + 1f, 4f);
                AssertSame(lead, Follow(origin, nearLedge, lead, Snow(ledge)), "over a ledge" + how);
                Func<float, float, float> dip = (x, z) => z > 12f && z < 17f ? -grade * z - 30f : -grade * z;
                AssertSame(lead, Follow(origin, bear, lead, Snow(dip)), "across a sharp dip" + how);

                // A crease where the slope drops away from 4 to 60 degrees: whichever step of its
                // way crosses it, the snow's grade breaks by more than SnowFollowBreak (a slope
                // that still leaves a board a quarter of its speed across the ground)
                Func<float, float, float> crease = GradeChange(4f, 60f);
                AssertSame(lead, Follow(origin, bear, lead, Snow(crease)), "over a crease" + how);

                // Out of reach (on snow it would follow down), or nonsense in
                Float3 far = new Float3(0f, snow(0f, 400f) + 1f, 400f);
                AssertSame(lead, Follow(origin, far, lead, found), "out of reach" + how);
                AssertSame(lead, Follow(new Float3(float.NaN, 0f, 0f), bear, lead, found), "a broken origin" + how);
                AssertSame(lead, Ballistics.LeadOverSnow(origin, bear, new Float3(0f, float.NaN, 4f), lead,
                    ThrowTuning.SnowballSpeed, ThrowTuning.SnowballGravity, carry, found, likeABoard), "a broken middle" + how);
            }

            // At the edge of its reach: the bear 66 m out over 1.6 m whoops is in reach as it runs
            // now, but not where the snow takes it by the time the throw would get there
            float rollerGrade = MathF.Tan(8.5f / Deg);
            Func<float, float, float> whoops = (x, z) => -rollerGrade * z + 1.6f * MathF.Sin(2f * MathF.PI * z / 60f);
            Float3[] run = BearRun(whoops, 0f, 25f, 0f);
            Float3 running = Going(whoops, run[1], 0f);
            Float3 runner = run[1] + new Float3(0f, BearMiddle, 0f);
            float back = run[1].Z - 66f;
            Float3 hand = new Float3(0.3f, whoops(0.3f, back) + 1.4f, back);
            Float3 riding = new Float3(0f, 33f * (whoops(0f, back + 0.75f) - whoops(0f, back - 0.75f)) / 1.5f, 33f)
                * ThrowTuning.CarryShare;
            Assert.IsTrue(Ballistics.SolveLaunch(hand, runner, running, ThrowTuning.SnowballSpeed, ThrowTuning.SnowballGravity,
                riding, out _), "in reach as it runs now");
            foreach (bool likeABoard in new[] { false, true })
            {
                AssertSame(running, Ballistics.LeadOverSnow(hand, runner, runner, running, ThrowTuning.SnowballSpeed,
                    ThrowTuning.SnowballGravity, riding, Snow(whoops), likeABoard), "at the edge of its reach" + (likeABoard ? ", like a board" : ""));
            }

            // A little nearer, the throw reaches it at each lead its way is found from, but not at
            // the lead found in the end
            foreach ((bool likeABoard, float at, float gap) in new[] { (false, 22f, 62f), (true, 21f, 56.7f) })
            {
                Float3[] nearer = BearRun(whoops, 0f, at, 0f);
                Float3 going = Going(whoops, nearer[1], 0f);
                Float3 middle = nearer[1] + new Float3(0f, BearMiddle, 0f);
                float behind = nearer[1].Z - gap;
                Float3 throwing = new Float3(0.3f, whoops(0.3f, behind) + 1.4f, behind);
                Float3 carrying = new Float3(0f, 33f * (whoops(0f, behind + 0.75f) - whoops(0f, behind - 0.75f)) / 1.5f, 33f)
                    * ThrowTuning.CarryShare;
                string how = likeABoard ? ", like a board" : "";
                Assert.IsTrue(Ballistics.SolveLaunch(throwing, middle, going, ThrowTuning.SnowballSpeed, ThrowTuning.SnowballGravity,
                    carrying, out _), "in reach as it runs now" + how);
                AssertSame(going, Ballistics.LeadOverSnow(throwing, middle, middle, going, ThrowTuning.SnowballSpeed,
                    ThrowTuning.SnowballGravity, carrying, Snow(whoops), likeABoard), "out of reach once led" + how);
            }

            // Like a board, on a wall: a slope that leaves it almost no way across the ground
            float steep = MathF.Tan(80f / Deg);
            Func<float, float, float> wall = (x, z) => -steep * z;
            Float3 onTheWall = new Float3(0f, wall(0f, 4f) + 1f, 4f);
            Float3 down = new Float3(0f, -2f * steep, 2f);
            AssertSame(down, Ballistics.LeadOverSnow(origin, onTheWall, onTheWall, down, ThrowTuning.SnowballSpeed,
                ThrowTuning.SnowballGravity, carry, Snow(wall), true), "on a wall, like a board");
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
        public void AnAimedThrowIntoTheSky_GoesAlongTheAimLine_NotAtFortyFive()
        {
            // The aim line 20 degrees up met nothing: its end, at the aim's range, is far out of reach
            float up = 20f / Deg;
            var target = new Float3(0f, ThrowTuning.AimRange * MathF.Sin(up), ThrowTuning.AimRange * MathF.Cos(up));
            Assert.IsFalse(Ballistics.SolveAimed(Float3.Zero, target, Float3.Zero, ThrowTuning.SnowballSpeed,
                ThrowTuning.SnowballGravity, Float3.Zero, out Float3 velocity));

            Assert.AreEqual(20f, MathF.Atan2(velocity.Y, velocity.FlatLength) * Deg, 0.01f, "along the aim line");
            Assert.AreEqual(38f, velocity.Length, 0.01f, "at full strength");
            Assert.AreEqual(0f, velocity.X, 1e-4f, "the way the view looks");

            // A scripted throw at the same point still lobs at 45 degrees
            Assert.IsFalse(Ballistics.SolveLaunch(Float3.Zero, target, Float3.Zero, ThrowTuning.SnowballSpeed,
                ThrowTuning.SnowballGravity, Float3.Zero, out Float3 lobbed));
            Assert.AreEqual(45f, MathF.Atan2(lobbed.Y, lobbed.FlatLength) * Deg, 0.01f);
        }

        [Test]
        public void AnAimedThrowAtSomethingOutOfReach_GoesAlongTheLine()
        {
            Float3 target = new Float3(120f, 0f, 160f);     // 200 m off, level with the hand
            Assert.IsFalse(Ballistics.SolveAimed(Float3.Zero, target, Float3.Zero, ThrowTuning.SnowballSpeed,
                ThrowTuning.SnowballGravity, Float3.Zero, out Float3 velocity));

            Assert.AreEqual(0.6f, velocity.X / velocity.FlatLength, 0.001f, "towards it");
            Assert.AreEqual(0.8f, velocity.Z / velocity.FlatLength, 0.001f);
            Assert.AreEqual(0f, MathF.Atan2(velocity.Y, velocity.FlatLength) * Deg, 0.01f, "along the line to it, not lobbed");
        }

        [Test]
        public void AnAimedThrowInReach_IsSolvedAsBefore()
        {
            var target = new Float3(10f, -3f, 40f);
            var moving = new Float3(2f, 0f, 0f);
            var carry = new Float3(0f, 0f, 6f);
            Assert.IsTrue(Ballistics.SolveAimed(Float3.Zero, target, moving, ThrowTuning.SnowballSpeed,
                ThrowTuning.SnowballGravity, carry, out Float3 aimed));
            Assert.IsTrue(Ballistics.SolveLaunch(Float3.Zero, target, moving, ThrowTuning.SnowballSpeed,
                ThrowTuning.SnowballGravity, carry, out Float3 solved));
            AssertSame(solved, aimed, "the same arc onto it, led the same");
        }

        [Test]
        public void LaunchAlong_GoesAlongTheLineAtFullStrength_PlusTheCarry()
        {
            var direction = new Float3(3f, 4f, 12f);
            var carry = new Float3(2f, -1f, 5f);
            Float3 own = Ballistics.LaunchAlong(direction, 38f, carry) - carry;

            var across = new Float3(own.Y * direction.Z - own.Z * direction.Y, own.Z * direction.X - own.X * direction.Z,
                own.X * direction.Y - own.Y * direction.X);
            Assert.Less(across.Length, 1e-3f, "along the line");
            Assert.Greater(own.X * direction.X + own.Y * direction.Y + own.Z * direction.Z, 0f, "not back along it");
            Assert.AreEqual(38f, own.Length, 1e-3f, "at full strength");
        }

        [Test]
        public void LaunchAlong_WithNothingToGoAlong_KeepsOnlyTheCarry()
        {
            var carry = new Float3(2f, -1f, 5f);
            AssertSame(carry, Ballistics.LaunchAlong(Float3.Zero, 38f, carry), "no direction");
            AssertSame(carry, Ballistics.LaunchAlong(new Float3(float.NaN, 0f, 1f), 38f, carry), "a NaN direction");
            AssertSame(carry, Ballistics.LaunchAlong(new Float3(0f, 0f, 1f), 0f, carry), "no strength");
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
