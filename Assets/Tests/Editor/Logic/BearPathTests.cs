using System;
using NUnit.Framework;
using Shredsquatch.Player;
using Shredsquatch.Wildlife;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// Where the bear goes: placed out of sight ahead on the rider's line, a weaving run down the
    /// fall line (straight once the rider is close) that goes over the slope the way the board
    /// does, keeps to a groomed run when one is near and finds its way round trees, the way it
    /// leaves, and when the snow drops away under it.
    /// </summary>
    [TestFixture]
    public class BearPathTests
    {
        [Test]
        public void Placed_JustPastTheFog_NeverTooNear_NeverTooFar()
        {
            for (double roll = 0.0; roll < 1.0; roll += 0.1)
            {
                Assert.That(BearPath.PlaceAhead(198f, roll), Is.InRange(208f, 208f + BearPath.AheadSpread), "past the dawn fog");
                Assert.That(BearPath.PlaceAhead(264f, roll), Is.InRange(274f, 274f + BearPath.AheadSpread), "past the midday fog");
                Assert.That(BearPath.PlaceAhead(60f, roll), Is.InRange(BearPath.AheadMin, BearPath.AheadMin + BearPath.AheadSpread),
                    "thick fog: still not on top of the rider");
                Assert.That(BearPath.PlaceAhead(float.MaxValue, roll),
                    Is.InRange(BearPath.AheadFog + BearPath.AheadPast, BearPath.AheadFog + BearPath.AheadPast + BearPath.AheadSpread),
                    "no fog");
                Assert.That(BearPath.PlaceSide(roll), Is.InRange(-BearPath.SideReach, BearPath.SideReach));
            }

            Assert.Greater(BearPath.AheadMin, BearChase.StartleGap, "it never startles the moment it is placed");
            Assert.Less(BearPath.AheadFog + BearPath.AheadPast + BearPath.AheadSpread + BearPath.SideReach,
                WildlifeRules.DespawnDistance, "never so far ahead it would be cleared away at once");
            Assert.AreEqual(-BearPath.SideReach, BearPath.PlaceSide(0.0), 1e-4f);
        }

        [Test]
        public void RidersLine_DriftsWithItsHeading_WithinLimits()
        {
            Assert.AreEqual(0f, BearPath.LineDrift(0f, 1f), "straight down");
            Assert.AreEqual(0.5f, BearPath.LineDrift(0.447f, 0.894f), 0.01f, "angled across");
            Assert.AreEqual(BearPath.LineDriftMax, BearPath.LineDrift(1f, 0.3f), 1e-4f, "steeply across: kept in");
            Assert.AreEqual(0f, BearPath.LineDrift(1f, 0f), "across the slope");
            Assert.AreEqual(0f, BearPath.LineDrift(0f, -1f), "uphill");
        }

        [Test]
        public void Weave_StaysWithinFifteenDegrees()
        {
            float most = 0f;
            for (float t = 0f; t < 10f; t += 0.05f) most = Math.Max(most, Math.Abs(BearPath.Weave(t, 0.3f)));
            Assert.LessOrEqual(most, BearPath.WeaveAmplitude + 1e-5f);
            Assert.Greater(most, BearPath.WeaveAmplitude * 0.95f, "it does weave");
            Assert.AreEqual(15f * MathF.PI / 180f, BearPath.WeaveAmplitude, 0.005f);
        }

        [Test]
        public void Weave_DiesAway_AsTheRiderClosesToSprintRange()
        {
            Assert.AreEqual(1f, BearPath.WeaveShare(BearChase.FarGap), "far off: the full weave");
            Assert.AreEqual(1f, BearPath.WeaveShare(BearChase.CloseGap + BearPath.WeaveFade), 1e-5f);
            Assert.AreEqual(0.5f, BearPath.WeaveShare(BearChase.CloseGap + BearPath.WeaveFade * 0.5f), 1e-4f, "fading");
            Assert.AreEqual(0f, BearPath.WeaveShare(BearChase.CloseGap), "sprinting: it runs straight, so a led throw lands");
            Assert.AreEqual(0f, BearPath.WeaveShare(4f));
            Assert.AreEqual(0f, BearPath.WeaveShare(-10f), "the rider is past it");
            Assert.AreEqual(1f, BearPath.WeaveShare(float.NaN));

            for (float gap = -20f; gap < 200f; gap += 0.5f)
            {
                Assert.That(BearPath.WeaveShare(gap), Is.InRange(0f, 1f));
                Assert.LessOrEqual(BearPath.WeaveShare(gap), BearPath.WeaveShare(gap + 0.5f) + 1e-6f, "less weave the closer the rider");
            }
        }

        [Test]
        public void OnTheSnow_ItGoesTheWayTheBoardDoes()
        {
            const float deg = MathF.PI / 180f;

            BearPath.OnSnow(0.5f, 0f, 1f, 0f, out float dx, out float dz);
            Assert.AreEqual(MathF.Sin(0.5f), dx, 1e-5f, "level snow: just its heading");
            Assert.AreEqual(MathF.Cos(0.5f), dz, 1e-5f);

            float slope = 20f * deg;
            BearPath.OnSnow(0f, 0f, MathF.Cos(slope), MathF.Sin(slope), out dx, out dz);
            Assert.AreEqual(0f, dx, 1e-5f, "straight down a 20 degree slope...");
            Assert.AreEqual(MathF.Cos(slope) * MathF.Cos(slope) * K(0f, 0f, MathF.Cos(slope), MathF.Sin(slope)), dz, 1e-5f,
                "...the slope takes its share, and its steepness raises the pace, as it does the board's");

            BearPath.OnSnow(0.6f, 0f, MathF.Cos(slope), MathF.Sin(slope), out dx, out dz);
            float k = K(0.6f, 0f, MathF.Cos(slope), MathF.Sin(slope));
            Assert.AreEqual(MathF.Sin(0.6f) * k, dx, 1e-5f, "angled: the slope takes nothing across it but its steepness raises the pace...");
            Assert.AreEqual(MathF.Cos(0.6f) * MathF.Cos(slope) * MathF.Cos(slope) * k, dz, 1e-5f, "...and takes its share only down it");

            BearPath.OnSnow(0.3f, 0.2f, 2.5f, 0.9f, out float longX, out float longZ);
            float n = MathF.Sqrt(0.2f * 0.2f + 2.5f * 2.5f + 0.9f * 0.9f);
            BearPath.OnSnow(0.3f, 0.2f / n, 2.5f / n, 0.9f / n, out float unitX, out float unitZ);
            Assert.AreEqual(unitX, longX, 1e-5f, "a normal of any length reads the same");
            Assert.AreEqual(unitZ, longZ, 1e-5f);

            BearPath.OnSnow(0.3f, 0f, 0f, 0f, out dx, out dz);
            Assert.AreEqual(MathF.Sin(0.3f), dx, 1e-5f, "no normal: as on level snow");
            Assert.AreEqual(MathF.Cos(0.3f), dz, 1e-5f);
        }

        [Test]
        public void Sprinting_ItIsAlwaysSlowerThanAFlawlessTuck_OnAnySlope_AtAnyAngle()
        {
            const float deg = MathF.PI / 180f;
            float sprint = BearChase.SprintShare * BearChase.RiderTop;

            for (float slope = 0f; slope <= 40f; slope += 4f)
            {
                for (float fall = -60f; fall <= 60f; fall += 15f)
                {
                    // Snow sloping slope degrees, its fall line swung fall degrees off +Z
                    float nx = MathF.Sin(slope * deg) * MathF.Sin(fall * deg);
                    float ny = MathF.Cos(slope * deg);
                    float nz = MathF.Sin(slope * deg) * MathF.Cos(fall * deg);

                    // The best a rider at top speed can make down the slope (+Z), whichever way the board points
                    float best = 0f;
                    for (float yaw = -1.5f; yaw <= 1.5f; yaw += 0.002f)
                    {
                        Board(yaw, nx, ny, nz, out _, out float boardZ);
                        best = Math.Max(best, boardZ * BearChase.RiderTop);
                    }

                    for (float heading = -BearPath.MaxHeading; heading <= BearPath.MaxHeading; heading += 0.05f)
                    {
                        BearPath.OnSnow(heading, nx, ny, nz, out float dx, out float dz);
                        string where = $"{slope} degree slope, fall line {fall} degrees off, heading {heading / deg:F0} degrees";

                        Assert.Less(dz * sprint, best * (1f - 0.03f), "it never gains on a flawless tuck down the slope: " + where);

                        // A board on its heading goes its way, faster by the share
                        Board(heading, nx, ny, nz, out float boardX, out float boardZ);
                        Assert.AreEqual(boardX * BearChase.SprintShare, dx * BearChase.SprintShare, 1e-4f, where);
                        Assert.AreEqual(boardZ * BearChase.SprintShare, dz * BearChase.SprintShare, 1e-4f, where);
                    }
                }
            }
        }

        [Test]
        public void AngledAcrossASteepSlope_ItNoLongerOutrunsTheRider()
        {
            // The case that let it get away: down the slope its speed was all progress down it, so
            // on a 12 degree slope a flawless tuck (which loses some of its speed to the slope)
            // could not gain on it, and angled 15 degrees across it went faster still. The tuck is
            // the board's own (Board, not the bear's OnSnow), so this fails for the old way of
            // moving it and for one that does not lay its heading onto the slope
            const float deg = MathF.PI / 180f;
            float slope = 12f * deg;
            float nY = MathF.Cos(slope), nZ = MathF.Sin(slope);

            Board(0f, 0f, nY, nZ, out _, out float tuckZ);
            float rider = tuckZ * BearChase.RiderTop;

            BearPath.OnSnow(15f * deg, 0f, nY, nZ, out float acrossX, out float acrossZ);
            float bear = BearChase.SprintShare * BearChase.RiderTop;
            Assert.Less(acrossZ * bear, rider - 1f, "a tuck straight down gains on it by over a metre a second");
            Assert.Less(MathF.Sqrt(acrossX * acrossX + acrossZ * acrossZ) * bear, rider,
                "and it goes slower across the snow than the tuck does");
        }

        // A board pointed at yaw on snow with normal n: its way across the snow per m/s of its
        // speed (SnowboardPhysics: ProjectOnPlane(forward * speed, groundNormal), at a top speed
        // raised by the steepness along it)
        private static void Board(float yaw, float nx, float ny, float nz, out float x, out float z)
        {
            float fx = MathF.Sin(yaw), fz = MathF.Cos(yaw);
            float length = MathF.Sqrt(nx * nx + ny * ny + nz * nz);
            float ux = nx / length, uz = nz / length;
            float into = fx * ux + fz * uz;
            float raised = BoardSpeed.TopScale(BoardSpeed.GradeAlong(fx, fz, nx, ny, nz));
            x = (fx - into * ux) * raised;
            z = (fz - into * uz) * raised;
        }

        // The steepness' raise of the pace on a heading (BoardSpeed.TopScale of the grade along it)
        private static float K(float heading, float nx, float ny, float nz)
        {
            return BoardSpeed.TopScale(BoardSpeed.GradeAlong(MathF.Sin(heading), MathF.Cos(heading), nx, ny, nz));
        }

        [Test]
        public void GroomedRun_DrawsItIn_OnlyWhenNear()
        {
            Assert.AreEqual(0f, BearPath.TowardRun(0.0, BearPath.RunReach + 1.0), "out of reach");
            Assert.AreEqual(0f, BearPath.TowardRun(0.0, BearPath.RunKeep - 1.0), "already on it");
            Assert.Greater(BearPath.TowardRun(0.0, 30.0), 0f, "the run is toward +X");
            Assert.Less(BearPath.TowardRun(0.0, -30.0), 0f, "the run is toward -X");
            Assert.LessOrEqual(Math.Abs(BearPath.TowardRun(0.0, 44.0)), BearPath.RunPull + 1e-5f);
        }

        [Test]
        public void Heading_IsKeptOffTheTraverse_AndTurnsAtItsRate()
        {
            Assert.AreEqual(BearPath.MaxHeading, BearPath.ClampHeading(1.4f));
            Assert.AreEqual(-BearPath.MaxHeading, BearPath.ClampHeading(-3f));
            Assert.AreEqual(45f * MathF.PI / 180f, BearPath.MaxHeading, 0.005f);

            Assert.AreEqual(BearPath.TurnRate * 0.1f, BearPath.TurnToward(0f, 1f, 0.1f), 1e-4f, "no faster than its turn rate");
            Assert.AreEqual(0.1f, BearPath.TurnToward(0f, 0.1f, 0.1f), 1e-4f, "and no further than asked");
            Assert.Less(BearPath.TurnToward(3f, -3f, 0.01f), 3.2f, "the short way round");

            Assert.AreEqual(0.5f, BearPath.WrapPi(0.5f + 4f * MathF.PI), 1e-4f);
            Assert.AreEqual(MathF.PI, BearPath.WrapPi(-MathF.PI), 1e-4f);
        }

        [Test]
        public void TreeAhead_TriesTheNearWaysThenTheWideWays()
        {
            Assert.AreEqual(BearPath.AvoidNear, BearPath.AvoidOffset(0, 1f));
            Assert.AreEqual(-BearPath.AvoidNear, BearPath.AvoidOffset(1, 1f));
            Assert.AreEqual(BearPath.AvoidWide, BearPath.AvoidOffset(2, 1f));
            Assert.AreEqual(-BearPath.AvoidWide, BearPath.AvoidOffset(3, 1f));
            Assert.AreEqual(BearPath.AvoidNear, BearPath.AvoidOffset(4, 1f), "and round again");
            Assert.AreEqual(-BearPath.AvoidNear, BearPath.AvoidOffset(0, -1f), "the other side first");

            Assert.AreEqual(BearPath.LookAheadMin, BearPath.LookAhead(0f));
            Assert.AreEqual(BearPath.LookAheadMax, BearPath.LookAhead(40f));
            Assert.AreEqual(10f, BearPath.LookAhead(20f), 1e-4f);
        }

        [Test]
        public void Leaving_VeersAwayFromWhatItFlees()
        {
            Assert.AreEqual(1f, BearPath.AwayFrom(10f, 0f, 0.2));
            Assert.AreEqual(-1f, BearPath.AwayFrom(-10f, 0f, 0.9));
            Assert.AreEqual(-1f, BearPath.AwayFrom(0.1f, 0f, 0.2), "right in line: the roll picks");
            Assert.AreEqual(1f, BearPath.AwayFrom(0.1f, 0f, 0.7));

            for (double roll = 0.0; roll < 1.0; roll += 0.1)
            {
                Assert.That(BearPath.LeaveHeading(1f, roll, false), Is.InRange(BearPath.VeerMin, BearPath.VeerMax));
                Assert.That(BearPath.LeaveHeading(-1f, roll, false), Is.InRange(-BearPath.VeerMax, -BearPath.VeerMin));
            }
            Assert.AreEqual(35f, BearPath.VeerMin * 180f / MathF.PI, 0.5f);
            Assert.AreEqual(60f, BearPath.VeerMax * 180f / MathF.PI, 0.5f);
            Assert.AreEqual(-BearPath.LumberVeer, BearPath.LeaveHeading(-1f, 0.5, true), "off to the side after a tag");
        }

        [Test]
        public void SnowDroppingAway_SendsItIntoTheAir()
        {
            const float dt = 1f / 60f;
            Assert.IsFalse(BearPath.LeavesGround(10f, 0f, 10f, dt), "flat snow");
            Assert.IsFalse(BearPath.LeavesGround(10f, -4.5f, 10f - 4.5f * dt, dt), "a steady slope");
            Assert.IsTrue(BearPath.LeavesGround(10f, -4.5f, 7f, dt), "a lip: the snow falls away");
            Assert.IsFalse(BearPath.LeavesGround(10f, -4.5f, 12f, dt), "a rise: it climbs");
        }

        [Test]
        public void Ease_ApproachesTheTarget_WhateverTheFrameRate()
        {
            float coarse = 0f;
            for (int i = 0; i < 10; i++) coarse = BearPath.Ease(coarse, 10f, 3f, 0.1f);
            float fine = 0f;
            for (int i = 0; i < 100; i++) fine = BearPath.Ease(fine, 10f, 3f, 0.01f);

            Assert.AreEqual(10f * (1f - MathF.Exp(-3f)), coarse, 1e-3f);
            Assert.AreEqual(coarse, fine, 1e-3f);
            Assert.AreEqual(4f, BearPath.Ease(4f, 10f, 3f, 0f), "no time, no change");
        }
    }
}
