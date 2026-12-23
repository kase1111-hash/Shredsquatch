using System;
using NUnit.Framework;
using Shredsquatch.Art;
using Shredsquatch.Modes;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>The rescue sled on its rope: where the rider went it goes, the rope's length behind, over jumps, cliffs and stops.</summary>
    [TestFixture]
    public class SledTowTests
    {
        private const double Frame = 1.0 / 60.0;

        private SledTow _tow;
        private double _x, _y, _z;

        [SetUp]
        public void SetUp()
        {
            _tow = new SledTow();
            _x = _y = _z = 0.0;
            _tow.Reset(0.0, 0.0, 0.0, 0.0, 0.3);
        }

        private void Step(double dx, double dy, double dz, double dt = Frame)
        {
            _x += dx;
            _y += dy;
            _z += dz;
            _tow.Step(_x, _y, _z, dt);
        }

        // Down a slope of 30 percent at a speed over the ground
        private void Slope(double speed, double seconds, double dt = Frame)
        {
            for (int i = 0; i < seconds / dt; i++) Step(0.0, -0.3 * speed * dt, speed * dt, dt);
        }

        // Hooked on, and into the rider's track behind them
        private void Tow(double speed)
        {
            _tow.Hook(new SledPose { X = 3.0, Y = _y, Z = _z + 2.0 });
            Slope(speed, 3.0);
        }

        [Test]
        public void HookedOn_ItStandsStill_UntilTheRopeIsTight()
        {
            Slope(20.0, 1.0);
            var stood = new SledPose { X = 4.0, Y = _y - 0.6, Z = _z + 2.0, Pitch = 0.29f };
            _tow.Hook(in stood);
            double from = _z;
            while (_z - from < 2.0 + SledTow.Lag - 1.0)
            {
                Step(0.0, -0.3 * 20.0 * Frame, 20.0 * Frame);
                Assert.AreEqual(stood.X, _tow.Pose.X, 1e-9);
                Assert.AreEqual(stood.Z, _tow.Pose.Z, 1e-9);
            }

            // Then it is off, without a jump, and slides over into the track
            SledPose last = _tow.Pose;
            for (int i = 0; i < 150; i++)
            {
                Step(0.0, -0.3 * 20.0 * Frame, 20.0 * Frame);
                SledPose now = _tow.Pose;
                double moved = Math.Sqrt(Math.Pow(now.X - last.X, 2) + Math.Pow(now.Y - last.Y, 2) + Math.Pow(now.Z - last.Z, 2));
                Assert.Less(moved, 1.6, "frame " + i);
                Assert.Less(_tow.Behind, SledTow.MostLag + 1e-6);
                last = now;
            }
            Assert.AreEqual(0.0, _tow.Pose.X, 0.05, "in the rider's track");
            Assert.AreEqual(SledTow.Lag, _tow.Behind, 0.05);
        }

        [TestCase(8.0)]
        [TestCase(35.0)]
        [TestCase(50.0)]
        public void InTow_ItIsTheRopesLengthBehind_AtAnySpeed(double speed)
        {
            Tow(speed);
            for (int i = 0; i < 120; i++)
            {
                Step(0.0, -0.3 * speed * Frame, speed * Frame);
                Assert.AreEqual(SledTow.Lag, _tow.Behind, 0.05);
                Assert.AreEqual(-0.3 * _tow.Pose.Z, _tow.Pose.Y, 0.06, "on the snow the rider rode");
                Assert.AreEqual(Math.Atan(0.3), _tow.Pose.Pitch, 0.02);
            }
        }

        [Test]
        public void OverAJumpAndACliff_ItFliesTheSameLine()
        {
            Tow(20.0);
            double startZ = _z, startY = _y;
            double up = 6.0;
            double floor = startY - 25.0;       // 25 m down a cliff
            var ys = new System.Collections.Generic.List<(double z, double y)>();
            while (_y > floor)
            {
                Step(0.0, up * Frame, 20.0 * Frame);
                up -= 20.0 * Frame;
                ys.Add((_z, _y));
                Assert.AreEqual(SledTow.Lag, _tow.Behind, 0.3, "the rope does not give");
            }
            Assert.Greater(_z - startZ, 20.0);
            double low = _y;
            for (int i = 0; i < 60; i++)
            {
                Step(0.0, 0.0, 20.0 * Frame);
                SledPose pose = _tow.Pose;
                Assert.GreaterOrEqual(pose.Y, low - 0.05);
                Assert.IsFalse(double.IsNaN(pose.Pitch) || double.IsNaN(pose.Yaw));
            }
            Assert.AreEqual(low, _tow.Pose.Y, 0.05, "down after them");
        }

        [Test]
        public void ItSwingsOut_OnlyALittle_InHardTurns()
        {
            Tow(25.0);
            double heading = 0.0;
            for (int i = 0; i < 600; i++)
            {
                heading = 0.9 * Math.Sin(i * Frame * 2.4);
                Step(Math.Sin(heading) * 25.0 * Frame, 0.0, Math.Cos(heading) * 25.0 * Frame);
                Assert.Less(Math.Abs(_tow.Pose.Roll), 0.3f);
                double dx = _tow.Pose.X - _x, dz = _tow.Pose.Z - _z;
                Assert.That(Math.Sqrt(dx * dx + dz * dz), Is.InRange(SledTow.Lag - 1.2, SledTow.Lag + 0.5), "frame " + i);
            }
        }

        [Test]
        public void TheRiderStops_AndSoDoesTheSled_ShortOfThem()
        {
            Tow(15.0);
            for (int i = 0; i < 120; i++) Step(0.0, 0.0, 0.0);
            SledPose rest = _tow.Pose;
            Assert.AreEqual(SledTow.Lag, _tow.Behind, 0.1);
            for (int i = 0; i < 60; i++) Step(0.0, 0.0, 0.0);
            Assert.AreEqual(rest.Z, _tow.Pose.Z, 1e-6);
            Slope(15.0, 1.0);
            Assert.AreEqual(SledTow.Lag, _tow.Behind, 0.1, "and on again");
        }

        [Test]
        public void SlowFrames_ChangeNothingButTheSteps()
        {
            Tow(30.0);
            for (int i = 0; i < 40; i++)
            {
                double dt = i % 3 == 0 ? 0.1 : 0.03;
                Step(0.0, -0.3 * 30.0 * dt, 30.0 * dt, dt);
                Assert.AreEqual(SledTow.Lag, _tow.Behind, 0.1);
            }
        }

        [Test]
        public void ARiderPutSomewhereElse_HasTheSledBehindAtOnce()
        {
            Tow(20.0);
            _x = 60.0;
            _y = -500.0;
            _z = 900.0;
            _tow.Reset(_x, _y, _z, 0.0, 0.3);
            Assert.IsTrue(_tow.Hooked, "still on the rope");
            SledPose pose = _tow.Pose;
            Assert.AreEqual(60.0, pose.X, 0.01);
            Assert.That(900.0 - pose.Z, Is.InRange(4.0, 4.8));
            Assert.Greater(pose.Y, -500.0, "up the hill");
            Slope(20.0, 1.0);
            Assert.AreEqual(SledTow.Lag, _tow.Behind, 0.05);
        }

        [Test]
        public void LetGo_ItRunsOut_ShortOfTheRider_AndStaysThere()
        {
            Tow(28.0);
            _tow.Release();
            double last = _tow.Pose.Z;
            for (int i = 0; i < 240; i++)
            {
                Step(0.0, 0.0, 0.0);        // the rider lies where they fell
                Assert.GreaterOrEqual(_tow.Pose.Z, last - 1e-6, "never back");
                Assert.Greater(_tow.Behind, 1.5, "never into them");
                last = _tow.Pose.Z;
            }
            Assert.AreEqual(0.0, _tow.Speed, 1e-6);
            Slope(20.0, 2.0);
            Assert.AreEqual(last, _tow.Pose.Z, 1e-6, "it lies where it stopped");
        }

        [Test]
        public void TheRope_IsStraightWhenTight_AndHangsWhenSlack()
        {
            var rope = new SledRope();
            Vec3 ring = Vec3.Zero, waist = new Vec3(0f, 0.6f, SledRope.Length);
            rope.Hang(ring, waist);
            Assert.AreEqual(0.3f, Middle(rope).Y, 0.02f);
            rope.Hang(ring, new Vec3(0f, 0.6f, 1.5f));
            Assert.AreEqual(0.3f - SledRope.MostSag, Middle(rope).Y, 0.03f);

            // Every side faces out, or it would be seen through
            int[] triangles = SledRope.Triangles();
            foreach (Vec3 end in new[] { waist, new Vec3(1f, -0.5f, 2f), new Vec3(-2f, 1f, -2f) })
            {
                rope.Hang(ring, end);
                for (int i = 0; i < triangles.Length; i += 3)
                {
                    Vec3 a = rope.Points[triangles[i]], b = rope.Points[triangles[i + 1]], c = rope.Points[triangles[i + 2]];
                    Assert.Greater(Vec3.Dot(Vec3.Cross(b - a, c - a), rope.Normals[triangles[i]]), 0f, "triangle " + i / 3);
                }
            }
        }

        private static Vec3 Middle(SledRope rope)
        {
            Vec3 sum = Vec3.Zero;
            for (int s = 0; s < SledRope.Sides; s++) sum += rope.Points[SledRope.Pieces / 2 * SledRope.Sides + s];
            return sum * (1f / SledRope.Sides);
        }
    }
}
