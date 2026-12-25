using System;
using NUnit.Framework;
using Shredsquatch.Player;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// A LodgeWall by the speed into it (WallRules): the wipeout and the free knock, what counts as a
    /// face, and the nose swinging round to run along the wall, the way that leads on down the mountain.
    /// </summary>
    [TestFixture]
    public class WallRulesTests
    {
        private const float Dt = 1f / 60f;

        [Test]
        public void OnlyTheSpeedIntoTheWall_Counts()
        {
            // Straight down at 30 m/s past a wall on the right (its normal toward -x): nothing into it
            Assert.That(WallRules.Into(0f, 30f, -1f, 0f), Is.EqualTo(0f));

            // 15 degrees into it at 100 km/h is 26 km/h, 30 degrees is 50
            float ms = 100f / 3.6f;
            Assert.That(Into(ms, 15f) * 3.6f, Is.EqualTo(25.9f).Within(0.1f));
            Assert.That(Into(ms, 30f) * 3.6f, Is.EqualTo(50f).Within(0.1f));

            Assert.That(WallRules.Into(-5f, 10f, -1f, 0f), Is.EqualTo(0f), "moving away");
            Assert.That(WallRules.Into(5f, 0f, -3f, 0f), Is.EqualTo(5f).Within(1e-4f), "any length of normal");
            Assert.That(WallRules.Into(5f, 5f, 0f, 0f), Is.EqualTo(0f), "a normal straight up has no side");
        }

        [Test]
        public void TheWipeout_ComesOver40Into_WhateverTheSpeedAlong()
        {
            Assert.That(WallRules.Crashes(40f), Is.False);
            Assert.That(WallRules.Crashes(40.1f), Is.True);

            // The untucked cruise indoors, brushing a wall at 45 degrees: no wipeout
            Assert.That(WallRules.Crashes(Into(55f / 3.6f, 45f) * 3.6f), Is.False);
            // ...straight into one: a wipeout
            Assert.That(WallRules.Crashes(Into(55f / 3.6f, 90f) * 3.6f), Is.True);
        }

        [Test]
        public void AKnock_IsFreeTo20_AndNeverStopsTheBoard()
        {
            for (float into = 0f; into <= 20f; into += 1f) Assert.That(WallRules.SpeedAfter(90f, into), Is.EqualTo(90f));

            float last = 90f;
            for (float into = 21f; into <= 40f; into += 1f)
            {
                float after = WallRules.SpeedAfter(90f, into);
                Assert.That(after, Is.LessThan(last), "a harder knock costs more");
                Assert.That(after, Is.GreaterThanOrEqualTo(70f), "never more than 20 km/h");
                last = after;
            }
            Assert.That(WallRules.SpeedAfter(25f, 40f), Is.EqualTo(WallRules.KeepKmh));
            Assert.That(WallRules.SpeedAfter(10f, 40f), Is.EqualTo(10f));
        }

        [Test]
        public void Tops_Ceilings_AndSteps_AreNoFaces()
        {
            Assert.That(WallRules.IsFace(0f, 0.9f, 0.3f), Is.True, "a wall at chest height");
            Assert.That(WallRules.IsFace(0f, 0.1f, 0.3f), Is.True, "a wall touched low down is still a wall");
            Assert.That(WallRules.IsFace(1f, 0f, 0.3f), Is.False, "a ledge's top");
            Assert.That(WallRules.IsFace(-1f, 1.8f, 0.3f), Is.False, "a ceiling");

            // What comes down on a top lands on it; the side of the same thing is still a hit
            Assert.That(WallRules.IsTop(1f), Is.True, "a car's roof");
            Assert.That(WallRules.IsTop(0.68f), Is.True, "a cabin's, at 47 degrees");
            Assert.That(WallRules.IsTop(WallRules.FaceUp), Is.False);
            Assert.That(WallRules.IsTop(0f), Is.False, "its door");
            Assert.That(WallRules.IsTop(-1f), Is.False);

            // Slipping off the edge of a car's roof the feet meet its rim at 0.41; riding at its side, upright
            Assert.That(WallRules.IsRidableTop(0.4f), Is.True, "a car's rim");
            Assert.That(WallRules.IsRidableTop(0.05f), Is.False, "its door");
            Assert.That(WallRules.IsRidableTop(-1f), Is.False);
            Assert.That(WallRules.IsFace(0.4f, 0.3f, 0.3f), Is.False, "the edge of a step the controller climbs");
            Assert.That(WallRules.IsFace(0.2f, 0.4f, 0.3f), Is.True, "the edge of a ledge it does not");
        }

        [Test]
        public void TheNose_ComesRoundToTheWall_WithinATenthOfASecond_AndStays()
        {
            // A wall down the right side, its normal toward -x
            float heading = 30f;
            float seconds = 0f;
            while (seconds < 1f)
            {
                float turn = WallRules.Turn(heading, -1f, 0f, 0f, 0f, Dt);
                Assert.That(turn, Is.LessThanOrEqualTo(0f), "only ever off the wall");
                if (turn == 0f) break;
                heading += turn;
                seconds += Dt;
            }
            Assert.That(heading, Is.EqualTo(0f).Within(0.05f), "straight along it");
            Assert.That(seconds, Is.LessThan(0.11f));
            Assert.That(WallRules.Turn(-10f, -1f, 0f, 0f, 0f, Dt), Is.EqualTo(0f), "riding off it: left alone");
        }

        [Test]
        public void SquareOn_TheNearerEnd_DecidesTheSide()
        {
            // A wall across the way down (normal uphill)
            Assert.That(WallRules.Turn(5f, 0f, -1f, -2f, 0f, Dt), Is.LessThan(0f), "hit on its left half: round the left end");
            Assert.That(WallRules.Turn(-5f, 0f, -1f, 2f, 0f, Dt), Is.GreaterThan(0f), "hit on its right half: round the right end");
            Assert.That(WallRules.Turn(0f, 0f, -1f, 0f, 0f, Dt), Is.GreaterThan(0f), "dead in the middle: one side all the same");
            Assert.That(WallRules.Turn(40f, 0f, -1f, -2f, 0f, Dt), Is.GreaterThan(0f), "leaning well to one side: that side");
        }

        [Test]
        public void ASplayedWall_LeadsDownhill_NeverBackUp()
        {
            // Facing uphill and to the right (30 degrees of splay): the way on is down to the right
            float nx = 0.5f, nz = -0.8660254f;
            for (float from = -80f; from <= 55f; from += 5f)
            {
                float heading = from;
                for (int i = 0; i < 60; i++) heading += WallRules.Turn(heading, nx, nz, -5f, 0f, Dt);
                Assert.That(heading, Is.EqualTo(60f).Within(0.1f), "from " + from);
            }
        }

        [Test]
        public void AnyWall_FromAnyHeading_LetsTheRiderSlideOff()
        {
            // The rider a point against a 6 m wall, pushed along it as a controller slides: off its end within 1.5 s at 20 km/h
            const float speed = 20f / 3.6f;
            for (float splay = -40f; splay <= 40f; splay += 10f)
            {
                double a = splay * Math.PI / 180.0;
                float nx = (float)Math.Sin(a), nz = -(float)Math.Cos(a);
                float tx = -nz, tz = nx;
                for (float from = -80f; from <= 80f; from += 8f)
                {
                    float heading = from, at = 0.5f, seconds = 0f;
                    while (Math.Abs(at) < 3f && seconds < 5f)
                    {
                        double yaw = heading * Math.PI / 180.0;
                        float fx = (float)Math.Sin(yaw), fz = (float)Math.Cos(yaw);
                        if (fx * nx + fz * nz > 0.01f) break;    // pointing off it already
                        at += (fx * tx + fz * tz) * speed * Dt;
                        heading += WallRules.Turn(heading, nx, nz, tx * at, tz * at, Dt);
                        Assert.That(Math.Abs(heading), Is.LessThanOrEqualTo(WallRules.MaxHeading + 1e-3f));
                        seconds += Dt;
                    }
                    Assert.That(seconds, Is.LessThan(1.5f), "splay " + splay + ", heading " + from);
                }
            }
        }

        [Test]
        public void BadNumbers_DoNothing()
        {
            Assert.That(WallRules.Turn(10f, 0f, 0f, 0f, 0f, Dt), Is.EqualTo(0f));
            Assert.That(WallRules.Turn(10f, -1f, 0f, 0f, 0f, 0f), Is.EqualTo(0f));
            Assert.That(WallRules.Turn(10f, float.NaN, 0f, 0f, 0f, Dt), Is.EqualTo(0f));
            Assert.That(WallRules.Into(1f, 1f, float.NaN, 0f), Is.EqualTo(0f));

            float vx = 10f, vy = 0f, vz = 10f;
            Assert.That(WallRules.Bank(ref vx, ref vy, ref vz, 0f, 0f, 0f), Is.False);
            Assert.That(WallRules.Bank(ref vx, ref vy, ref vz, float.NaN, 0f, 1f), Is.False);
            Assert.That(vx, Is.EqualTo(10f));
        }

        [Test]
        public void AWallMayAskForLessThanTheRide()
        {
            Assert.That(WallRules.Limit(40f, 0f), Is.EqualTo(40f), "nothing set: the ride's own");
            Assert.That(WallRules.Limit(40f, 25f), Is.EqualTo(25f));
            Assert.That(WallRules.Limit(20f, 25f), Is.EqualTo(20f), "never kinder than the ride");
        }

        [Test]
        public void AFlightBanksAlongASoftWall_AndLosesNoSpeed()
        {
            // Every way into every wall of a tube, from upright to leaning well over, from the left and the right and down it
            for (int turn = 0; turn < 360; turn += 15)
            foreach (float lean in new[] { -0.8f, -0.4f, 0f, 0.4f, 0.65f })
            for (int heading = -90; heading <= 90; heading += 15)
            foreach (float rise in new[] { -12f, 0f, 9f })
            {
                double a = turn * Math.PI / 180.0, h = heading * Math.PI / 180.0;
                float flat = (float)Math.Sqrt(1f - lean * lean);
                float nx = flat * (float)Math.Sin(a), nz = flat * (float)Math.Cos(a);
                float vx = 30f * (float)Math.Sin(h), vy = rise, vz = 30f * (float)Math.Cos(h);
                float into = -(vx * nx + vy * lean + vz * nz);
                if (Math.Abs(into) < 1e-3f) continue;       // along it, to the last digit
                string at = $"wall {turn}, lean {lean}, heading {heading}, rise {rise}";
                bool banked = WallRules.Bank(ref vx, ref vy, ref vz, nx, lean, nz);
                Assert.That(banked, Is.EqualTo(into > 0f), at);
                if (!banked) continue;

                Assert.That(Math.Sqrt(vx * vx + vz * vz), Is.InRange(29.99, 30.1), at + ": no speed lost or won");
                Assert.That(vy, Is.LessThanOrEqualTo(Math.Max(0f, rise) + 1e-3f), at + ": never thrown up");
                float left = lean < -0.6f ? vx * nx + vy * lean + vz * nz : vx * nx + vz * nz;
                Assert.That(left > -1e-3f || vy <= -13.99f, Is.True, at + ": none of it into the wall");
            }
        }

        [Test]
        public void SquareIntoASoftWall_IsDownTheMountain_AndAVaultLeavesTheWayAsItIs()
        {
            // Across the slope into a wall that runs down it
            float vx = 25f, vy = 2f, vz = -0.5f;
            Assert.That(WallRules.Bank(ref vx, ref vy, ref vz, -1f, 0f, 0f), Is.True);
            Assert.That(vz, Is.GreaterThan(24f), "never back up the mountain for so little");

            vx = 3f;
            vy = 8f;
            vz = 28f;
            Assert.That(WallRules.Bank(ref vx, ref vy, ref vz, 0f, -1f, 0f), Is.True);
            Assert.That(vy, Is.EqualTo(0f).Within(1e-3f));
            Assert.That(vx, Is.EqualTo(3f));
            Assert.That(vz, Is.EqualTo(28f));

            // The vault of a tunnel down a slope of 0.42: along under it, and no turn to the side
            vy = 2f;
            Assert.That(WallRules.Bank(ref vx, ref vy, ref vz, 0f, -1f, -0.42f), Is.True);
            Assert.That(vy, Is.EqualTo(-0.42f * 28f).Within(1e-2f));
            Assert.That(vx, Is.EqualTo(3f));
            Assert.That(vz, Is.EqualTo(28f));
        }

        // The speed into a wall on the right, riding degrees into it
        private static float Into(float speed, float degrees)
        {
            double a = degrees * Math.PI / 180.0;
            return WallRules.Into(speed * (float)Math.Sin(a), speed * (float)Math.Cos(a), -1f, 0f);
        }

        [Test]
        public void AStepLostAgainstAFace_IsTakenAlongIt()
        {
            // At 80 degrees across a face square to the slope: a tenth into it, the rest along it
            Assert.That(WallRules.Swallowed(-0.2f, 0.035f, 0f, 0f, 0f, -1f, out float x, out float z), Is.True, "stopped dead");
            Assert.That(x, Is.EqualTo(-0.2f).Within(1e-4f), "all of the way along it");
            Assert.That(z, Is.InRange(-0.02f, 0f), "and none into it");

            Assert.That(WallRules.Swallowed(-0.2f, 0.035f, -0.05f, 0f, 0f, -1f, out x, out z), Is.True);
            Assert.That(x, Is.EqualTo(-0.15f).Within(1e-4f), "only what was lost");

            Assert.That(WallRules.Swallowed(-0.2f, 0.035f, -0.19f, 0f, 0f, -1f, out x, out z), Is.False, "it slid along by itself");
            Assert.That(WallRules.Swallowed(0f, 0.2f, 0f, 0f, 0f, -1f, out x, out z), Is.False, "square on: no way along");
            Assert.That(WallRules.Swallowed(-0.2f, -0.03f, 0f, 0f, 0f, -1f, out x, out z), Is.False, "on the way off it");
            Assert.That(x, Is.EqualTo(0f));
        }
    }
}
