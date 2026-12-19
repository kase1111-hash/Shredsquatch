using System;
using NUnit.Framework;
using Shredsquatch.Npc;
using Shredsquatch.Terrain;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// How the riders steer: S-turns that stay on a groomed run, joining a run from the open
    /// snow, swerving round a tree on their line, and the side-steps for the player, a hit and
    /// the Sasquatch.
    /// </summary>
    [TestFixture]
    public class NpcSteeringTests
    {
        private static readonly int[] Seeds = { 1, 42 };
        private static readonly float[] Steps = { 1f / 60f, 0.1f };

        private static NpcLane RunLaneAhead(int seed, int track, NpcCarver carver)
        {
            float centre = (float)RunLayout.CentreX(seed, track, carver.Z + carver.LookAhead);
            return new NpcLane(centre, (float)RunLayout.HalfWidth, true);
        }

        private static float OffCentre(int seed, int track, NpcCarver carver)
        {
            return carver.X - (float)RunLayout.CentreX(seed, track, carver.Z);
        }

        [Test]
        public void ACarvingRider_StaysBetweenTheEdgesOfItsRun()
        {
            foreach (int seed in Seeds)
            {
                for (int track = -1; track <= 1; track++)
                {
                    foreach (float dt in Steps)
                    {
                        foreach (float speed in new[] { NpcSteering.MinSpeed, 16f, 26f, NpcSteering.MaxSpeed })
                        {
                            foreach (float amplitude in new[] { 4f, 9.6f })
                            {
                                const float z0 = 1200f;
                                var carver = new NpcCarver();
                                float start = (float)RunLayout.CentreX(seed, track, z0) + (track - 0.5f) * 9f;
                                carver.Reset(start, z0, speed, amplitude, track + 1.3f);

                                float lowest = float.MaxValue;
                                float highest = float.MinValue;
                                int swings = 0;
                                float lastSign = 0f;
                                float lastZ = carver.Z;
                                while (carver.Z < z0 + 1200f)
                                {
                                    carver.Step(dt, carver.CarveHeading(RunLaneAhead(seed, track, carver)), speed);
                                    Assert.Greater(carver.Z, lastZ, "always downhill");
                                    lastZ = carver.Z;
                                    Assert.LessOrEqual(Math.Abs(carver.Heading), NpcSteering.MaxHeading + 1e-4f);

                                    float off = OffCentre(seed, track, carver);
                                    Assert.Less(Math.Abs(off), (float)RunLayout.HalfWidth - 1f,
                                        $"seed {seed} track {track} v {speed} A {amplitude} dt {dt} at z {carver.Z:F0}");

                                    if (carver.Z < z0 + 60f) continue;
                                    lowest = Math.Min(lowest, off);
                                    highest = Math.Max(highest, off);
                                    float sign = Math.Sign(carver.Heading);
                                    if (sign != 0f && sign != lastSign)
                                    {
                                        if (lastSign != 0f) swings++;
                                        lastSign = sign;
                                    }
                                }

                                // Real S-turns, not a straight line down the middle
                                Assert.GreaterOrEqual(highest - lowest, 0.8f * amplitude, $"v {speed} A {amplitude}");
                                Assert.GreaterOrEqual(swings, 6, $"v {speed} A {amplitude}");
                            }
                        }
                    }
                }
            }
        }

        [Test]
        public void ARiderOnOpenSnow_JoinsARunItMeets()
        {
            foreach (float speed in new[] { NpcSteering.MinSpeed, 20f, NpcSteering.MaxSpeed })
            {
                foreach (float side in new[] { -1f, 1f })
                {
                    const int seed = 42;
                    const float z0 = 2000f;
                    var carver = new NpcCarver();
                    carver.Reset((float)RunLayout.CentreX(seed, 0, z0) + side * 38f, z0, speed, 7f, 0f);

                    float joinedAfter = -1f;
                    while (carver.Z < z0 + 600f)
                    {
                        carver.Step(1f / 60f, carver.CarveHeading(RunLaneAhead(seed, 0, carver)), speed);
                        bool inside = Math.Abs(OffCentre(seed, 0, carver)) < (float)RunLayout.HalfWidth;
                        if (joinedAfter < 0f && inside) joinedAfter = carver.Z - z0;
                        if (joinedAfter >= 0f) Assert.IsTrue(inside, $"v {speed}: left the run again at {carver.Z:F0}");
                    }

                    Assert.GreaterOrEqual(joinedAfter, 0f, $"v {speed} never joined");
                    Assert.Less(joinedAfter, 100f, $"v {speed} took {joinedAfter:F0} m to join");
                }
            }
        }

        [Test]
        public void AvoidObstacle_TurnsAwayFromIt_HarderWhenClose()
        {
            const float range = 25f;
            Assert.Less(NpcSteering.AvoidObstacle(10f, 0.8f, range, 1f), 0f, "a tree to the right: turn left");
            Assert.Greater(NpcSteering.AvoidObstacle(10f, -0.8f, range, -1f), 0f, "a tree to the left: turn right");
            Assert.Greater(NpcSteering.AvoidObstacle(10f, 0.1f, range, 1f), 0f, "dead ahead: the preferred side");
            Assert.Less(NpcSteering.AvoidObstacle(10f, -0.1f, range, -1f), 0f, "dead ahead: the preferred side");

            float near = Math.Abs(NpcSteering.AvoidObstacle(3f, 0.5f, range, 1f));
            float far = Math.Abs(NpcSteering.AvoidObstacle(20f, 0.5f, range, 1f));
            Assert.Greater(near, far, "harder the closer it is");
            Assert.LessOrEqual(near, NpcSteering.MaxHeading);

            Assert.AreEqual(0f, NpcSteering.AvoidObstacle(range, 0.5f, range, 1f), "out of range");
            Assert.AreEqual(0f, NpcSteering.AvoidObstacle(5f, 0.5f, 0f, 1f), "no range");
            Assert.Less(NpcSteering.AvoidObstacle(-1f, 0.5f, range, 1f), 0f, "already touching it");
        }

        [Test]
        public void ARider_SteersRoundATreeOnItsLine()
        {
            const float trunk = 0.3f;
            const float bodyHalfWidth = 0.35f;
            foreach (float dt in new[] { 1f / 60f, 1f / 30f, 0.1f })
            {
                foreach (float speed in new[] { NpcSteering.MinSpeed, 14f, 20f, 27f, 34f, NpcSteering.MaxSpeed })
                {
                    foreach (float treeX in new[] { -0.9f, -0.4f, 0f, 0.15f, 0.5f, 0.9f })
                    {
                        foreach (float amplitude in new[] { 0f, 5f })
                        {
                            float closest = RideByATree(dt, speed, amplitude, treeX, 80f, trunk);
                            Assert.Greater(closest, trunk + bodyHalfWidth,
                                $"dt {dt} v {speed} A {amplitude}: passed {closest:F2} m from a tree at x {treeX}");
                        }
                    }
                }
            }
        }

        // Rides a carver down a wide lane past one tree, avoiding it the way NpcRider does: a
        // forward sphere cast (ProbeRadius) whose strongest recent swerve is held and eased off.
        private static float RideByATree(float dt, float speed, float amplitude, float treeX, float treeZ, float trunk)
        {
            var carver = new NpcCarver();
            carver.Reset(0f, 0f, speed, amplitude, 0f);
            var lane = new NpcLane(0f, 28f, false);
            float avoid = 0f;
            float closest = float.MaxValue;
            while (carver.Z < treeZ + 40f)
            {
                float range = NpcSteering.ProbeRange(carver.Speed);
                float bias = 0f;
                float slow = 1f;
                if (SphereCast(carver, range, treeX, treeZ, trunk, out float distance, out float lateral))
                {
                    bias = NpcSteering.AvoidObstacle(distance, lateral, range, 1f);
                    if (distance < 4f) slow = 0.75f;
                }
                avoid = Math.Abs(bias) >= Math.Abs(avoid) ? bias : NpcSteering.MoveTowards(avoid, 0f, dt * 2.5f);
                carver.Step(dt, carver.CarveHeading(lane) + avoid, speed * slow);

                float dx = carver.X - treeX;
                float dz = carver.Z - treeZ;
                closest = Math.Min(closest, (float)Math.Sqrt(dx * dx + dz * dz));
            }
            return closest;
        }

        // The probe's sphere swept along the heading against a vertical trunk, in plan
        private static bool SphereCast(NpcCarver carver, float range, float treeX, float treeZ, float trunk,
            out float distance, out float lateral)
        {
            float dirX = (float)Math.Sin(carver.Heading);
            float dirZ = (float)Math.Cos(carver.Heading);
            float ox = treeX - carver.X;
            float oz = treeZ - carver.Z;
            float along = ox * dirX + oz * dirZ;
            lateral = ox * dirZ - oz * dirX;
            distance = 0f;

            float reach = NpcSteering.ProbeRadius + trunk;
            if (Math.Abs(lateral) >= reach) return false;
            float back = (float)Math.Sqrt(reach * reach - lateral * lateral);
            if (along + back < 0f) return false;
            distance = Math.Max(0f, along - back);
            return distance <= range;
        }

        [Test]
        public void TheProbe_RunsDownTheSnow_LowEnoughForAKneeHighRock()
        {
            // Down every pitch from flat to steep, over the rollers (1.6 m high, 60 m long) and
            // swells standing in for the terrain noise's shorter octaves (1.7 m over 100 m, 3.3 m
            // over 200 m), at many phases: all along the probe its sphere reaches from below
            // knee height to above a metre, so a knee-high rock or the foot of a tree is in its
            // way. (A level probe from a metre up passes over that rock 2 m down a 0.15 grade.)
            const double kneeHigh = 0.5;
            const double metreUp = 1.0;
            foreach (double grade in new[] { 0.0, 0.15, 0.3, 0.45 })
            {
                foreach (float speed in new[] { NpcSteering.MinSpeed, 20f, NpcSteering.MaxSpeed })
                {
                    float range = NpcSteering.ProbeRange(speed);
                    for (int step = 0; step < 36; step++)
                    {
                        double phase = step * Math.PI / 18.0;
                        double Snow(double s) => -grade * s
                            + 1.6 * Math.Sin(2.0 * Math.PI * s / 60.0 + phase)
                            + 1.7 * Math.Sin(2.0 * Math.PI * s / 100.0 + 1.7 * phase)
                            + 3.3 * Math.Sin(2.0 * Math.PI * s / 200.0 + 2.3 * phase);

                        double from = 0.0;
                        double fromHeight = Snow(0.0) + NpcSteering.ProbeHeight;
                        for (int leg = 0; leg < NpcSteering.ProbeLegs; leg++)
                        {
                            double to = NpcSteering.ProbeLegEnd(range, leg);
                            Assert.Greater(to, from, "each leg runs on down the hill");
                            double toHeight = Snow(to) + NpcSteering.ProbeHeight;

                            for (int k = 0; k <= 40; k++)
                            {
                                double t = k / 40.0;
                                double s = from + (to - from) * t;
                                double clearance = fromHeight + (toHeight - fromHeight) * t - Snow(s);
                                string where = $"grade {grade} v {speed} phase {step} at {s:F1} m";
                                Assert.Less(clearance - NpcSteering.ProbeRadius, kneeHigh, where + ": over a knee-high rock");
                                Assert.Greater(clearance + NpcSteering.ProbeRadius, metreUp, where + ": down in the snow");
                            }

                            from = to;
                            fromHeight = toHeight;
                        }
                        Assert.AreEqual(range, from, 1e-4, "out to its whole range");
                    }
                }
            }
        }

        [Test]
        public void GiveWay_StepsAsideForSomeoneAheadOnItsLine()
        {
            Assert.Less(NpcSteering.GiveWay(0.8f, 6f, 2.6f, 14f, 1f), 0f, "player ahead to the right: go left");
            Assert.Greater(NpcSteering.GiveWay(-0.8f, 6f, 2.6f, 14f, -1f), 0f, "player ahead to the left: go right");
            Assert.Greater(NpcSteering.GiveWay(0f, 6f, 2.6f, 14f, 1f), 0f, "straight ahead: the preferred side");

            Assert.Greater(Math.Abs(NpcSteering.GiveWay(0.5f, 2f, 2.6f, 14f, 1f)),
                Math.Abs(NpcSteering.GiveWay(0.5f, 12f, 2.6f, 14f, 1f)), "more urgent when close");
            Assert.AreEqual(0f, NpcSteering.GiveWay(0.5f, 20f, 2.6f, 14f, 1f), "too far ahead to matter");
            Assert.AreEqual(0f, NpcSteering.GiveWay(3f, 5f, 2.6f, 14f, 1f), "well off its line");
            Assert.AreEqual(0f, NpcSteering.GiveWay(0.5f, -5f, 2.6f, 14f, 1f), "behind it");
        }

        [Test]
        public void Flee_AndSwerve_GoAwayFromTheTrouble()
        {
            Assert.Less(NpcSteering.FleeBias(10f, 30f, 75f, 1f), 0f, "the Sasquatch to the right: go left");
            Assert.Greater(NpcSteering.FleeBias(-10f, 30f, 75f, -1f), 0f, "the Sasquatch to the left: go right");
            Assert.Greater(NpcSteering.FleeBias(0.2f, 30f, 75f, 1f), 0f, "right behind: the preferred side");
            Assert.Greater(Math.Abs(NpcSteering.FleeBias(5f, 10f, 75f, 1f)), Math.Abs(NpcSteering.FleeBias(5f, 60f, 75f, 1f)));
            Assert.AreEqual(0f, NpcSteering.FleeBias(5f, 80f, 75f, 1f), "out of range");

            Assert.AreEqual(1f, NpcSteering.SwerveSide(0.7f, -3f, -1f), "pushed along by a shot from the side");
            Assert.AreEqual(-1f, NpcSteering.SwerveSide(-0.7f, 3f, 1f));
            Assert.AreEqual(-1f, NpcSteering.SwerveSide(0.05f, 4f, 1f), "a shot from straight behind: away from the shooter");
            Assert.AreEqual(1f, NpcSteering.SwerveSide(0.05f, -4f, -1f));
            Assert.AreEqual(-1f, NpcSteering.SwerveSide(0f, 0f, -1f), "no clue: the coin flip");
        }

        [Test]
        public void TheCarver_TurnsOnlyAsHardAsItsGripAllows()
        {
            var carver = new NpcCarver();
            carver.Reset(0f, 0f, 30f, 6f, 0f);
            carver.Step(0.1f, 5f, 30f);
            Assert.LessOrEqual(Math.Abs(carver.TurnRate), NpcSteering.MaxTurnRate(30f) + 1e-4f);
            for (int i = 0; i < 100; i++) carver.Step(0.1f, 5f, 30f);
            Assert.AreEqual(NpcSteering.MaxHeading, carver.Heading, 1e-4f, "never past the heading limit");

            // Standing still it cannot spin on the spot
            var still = new NpcCarver();
            still.Reset(0f, 0f, 0f, 6f, 0f);
            still.Step(0.1f, -1f, 0f);
            Assert.AreEqual(0f, still.Heading);

            // Leaning into the turn, within limits
            Assert.Greater(NpcSteering.LeanFor(20f, 0.4f), 0f);
            Assert.Less(NpcSteering.LeanFor(20f, -0.4f), 0f);
            Assert.AreEqual(NpcSteering.MaxLean, NpcSteering.LeanFor(38f, 1.8f), 1e-5f);

            // A target speed near the player's, within the riders' range
            Assert.AreEqual(20f, NpcSteering.TargetSpeed(20f, 1f), 1e-5f);
            Assert.AreEqual(NpcSteering.MinSpeed, NpcSteering.TargetSpeed(0f, 1f));
            Assert.AreEqual(NpcSteering.MaxSpeed, NpcSteering.TargetSpeed(60f, 1f));
        }

        [Test]
        public void ARiderNearTheBottom_PullsUpBeforeTheStopLine()
        {
            foreach (float speed in new[] { 12f, 25f, NpcSteering.MaxSpeed })
            {
                var carver = new NpcCarver();
                float stop = NpcSpawnRules.StopZ;
                carver.Reset(0f, stop - 400f, speed, 6f, 0f);
                var lane = new NpcLane(0f, 28f, false);
                for (int i = 0; i < 6000; i++)
                {
                    float target = Math.Min(speed, NpcSteering.StoppingSpeed(carver.Z, stop, 3f));
                    carver.Step(1f / 60f, carver.CarveHeading(lane), target);
                }

                Assert.LessOrEqual(carver.Z, stop + 0.5f, $"v {speed}");
                Assert.Greater(carver.Z, stop - 5f, $"v {speed} stopped short");
                Assert.Less(carver.Speed, 1f, $"v {speed}");
                Assert.Less(carver.Z, NpcSpawnRules.LimitZ);
            }

            Assert.AreEqual(0f, NpcSteering.StoppingSpeed(100f, 100f, 3f));
            Assert.AreEqual(0f, NpcSteering.StoppingSpeed(120f, 100f, 3f));
            Assert.AreEqual((float)Math.Sqrt(2.0 * 3.0 * 50.0), NpcSteering.StoppingSpeed(50f, 100f, 3f), 1e-4f);
        }

        [Test]
        public void ClampToLane_KeepsTheCarveInsideTheEdges()
        {
            var lane = new NpcLane(100f, 16f, true);
            Assert.AreEqual(100f + 16f - NpcSteering.EdgeMargin, NpcSteering.ClampToLane(150f, lane));
            Assert.AreEqual(100f - 16f + NpcSteering.EdgeMargin, NpcSteering.ClampToLane(20f, lane));
            Assert.AreEqual(105f, NpcSteering.ClampToLane(105f, lane));

            var narrow = new NpcLane(0f, 1f, true);
            Assert.That(NpcSteering.ClampToLane(9f, narrow), Is.InRange(-1f, 1f), "a lane narrower than the margins");
        }
    }
}
