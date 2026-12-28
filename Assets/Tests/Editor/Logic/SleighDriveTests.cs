using System;
using NUnit.Framework;
using Shredsquatch.Sleighs;
using Shredsquatch.Terrain;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// A sleigh on its way: it waits for somebody to come, goes at its own pace, swings round what stands in its line with
    /// every pair and runner clear of it, and pulls up at the end or before what it cannot get round.
    /// </summary>
    [TestFixture]
    public class SleighDriveTests
    {
        private const float Dt = 1f / 30f;

        // Things that stand on the slope: circles at a place across the line, a place down it, and so wide
        private sealed class Things : ISleighSight
        {
            public (double x, double z, double r)[] All = Array.Empty<(double, double, double)>();

            public double Gap(double x, double z)
            {
                double least = double.PositiveInfinity;
                foreach (var t in All) least = Math.Min(least, Math.Sqrt((t.x - x) * (t.x - x) + (t.z - z) * (t.z - z)) - t.r);
                return least;
            }

            public bool Blocked(double x, double z, float half) => Gap(x, z) < half;
        }

        private static SleighRide Ride(double offset = 8)
        {
            return new SleighRide { Key = 1, Way = SleighWay.Run(42, 0, offset), StartZ = 1000, EndZ = 1500 };
        }

        [Test]
        public void ItWaits_ThenGoesAtATrot_AndPullsUpAtTheEnd()
        {
            foreach (SleighKind kind in Enum.GetValues(typeof(SleighKind)))
            {
                bool santa = kind == SleighKind.Santa;
                SleighRide ride = santa ? SleighLayout.Santa(42, 0, 0) : Ride();
                ride.Dogs = kind == SleighKind.Dogs;
                Assert.AreEqual(kind, ride.Kind);
                var drive = new SleighDrive();
                drive.Begin(ride, santa ? 2 : 1, ride.StartZ);
                for (int i = 0; i < 60; i++) drive.Step(Dt, ride.StartZ - 400, null);
                Assert.AreEqual(SleighStage.Waiting, drive.Stage, "nobody there to see it");
                Assert.AreEqual(ride.StartZ, drive.Z);

                float most = 0f, before = 0f;
                double z = drive.Z;
                for (int i = 0; i < 30 * 200 && drive.Stage != SleighStage.Standing; i++)
                {
                    drive.Step(Dt, ride.StartZ - 100, null);
                    Assert.GreaterOrEqual(drive.Z, z, "backwards");
                    Assert.Less(Math.Abs(drive.Speed - before), 5f * Dt, "a jolt");
                    before = drive.Speed;
                    z = drive.Z;
                    most = Math.Max(most, drive.Speed);
                }
                Assert.AreEqual(santa ? SleighDrive.SantaSpeed : ride.Dogs ? SleighDrive.DogSpeed : SleighDrive.RideSpeed, most, 0.01f);
                Assert.AreEqual(SleighStage.Standing, drive.Stage);
                Assert.AreEqual(0f, drive.Speed);
                Assert.AreEqual(ride.EndZ, drive.FrontZ, 0.5, "the noses at the end of it");
            }
        }

        [Test]
        public void AlongTheLine_IsMeasuredAlongIt()
        {
            var path = new SleighPath();
            SleighRide santa = SleighLayout.Santa(3, 0, 0);
            path.Begin(santa);
            for (double z = santa.StartZ; z < santa.EndZ; z += 40)
            {
                double on = path.Along(z, 7), dx = path.X(on) - path.X(z), dz = on - z;
                Assert.AreEqual(7, Math.Sqrt(dx * dx + dz * dz), 0.01);
                Assert.AreEqual(z, path.Along(on, -7), 0.05);
            }
        }

        [Test]
        public void ItGoesRoundWhatStandsInItsLine_WithEveryPieceClearOfIt()
        {
            SleighRide ride = Ride();
            var things = new Things { All = new[] { (ride.Way.X(1120), 1120.0, 1.0), (ride.Way.X(1240) + 1, 1240.0, 2.0), (ride.Way.X(1330) - 3, 1330.0, 1.0) } };
            var drive = new SleighDrive();
            drive.Begin(ride, 2, ride.StartZ);
            double least = double.PositiveInfinity, steepest = 0;
            for (int i = 0; i < 30 * 200 && drive.Stage != SleighStage.Standing; i++)
            {
                drive.Step(Dt, ride.StartZ, things);
                foreach (double at in new[] { -1.9, 0, 1.5, 4.3, 7.05, 8.6 })
                {
                    double z = drive.Path.Along(drive.Z, at);
                    least = Math.Min(least, things.Gap(drive.Path.X(z), z));
                    steepest = Math.Max(steepest, Math.Abs(drive.Path.X(z + 0.5) - drive.Path.X(z - 0.5)));
                }
            }
            Assert.AreEqual(ride.EndZ, drive.FrontZ, 0.5, "it got there");
            Assert.Greater(least, 1.0, "something was run into");
            Assert.Less(steepest, 0.6, "a sleigh does not turn on a coin");
        }

        [Test]
        public void ItNeverLeavesTheRun_AndStopsBeforeWhatItCannotGetRound()
        {
            SleighRide ride = Ride();
            var wall = new (double, double, double)[25];
            for (int i = 0; i < wall.Length; i++) wall[i] = (ride.Way.Middle(1200) + (i - 12) * 2.5, 1200, 1.5);
            var things = new Things { All = wall };
            var drive = new SleighDrive();
            drive.Begin(ride, 1, ride.StartZ);
            for (int i = 0; i < 30 * 200 && drive.Stage != SleighStage.Standing; i++) drive.Step(Dt, ride.StartZ, things);
            Assert.AreEqual(SleighStage.Standing, drive.Stage);
            Assert.That(drive.FrontZ, Is.InRange(1185.0, 1198.0), "a few steps before it");

            // Somebody has cleared the way
            things.All = Array.Empty<(double, double, double)>();
            for (int i = 0; i < 60; i++) drive.Step(Dt, ride.StartZ, things);
            Assert.AreEqual(SleighStage.Going, drive.Stage);
            Assert.Greater(drive.Speed, 1f);
        }
    }
}
