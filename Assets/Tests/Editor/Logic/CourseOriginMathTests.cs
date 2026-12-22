using NUnit.Framework;
using Shredsquatch.Core;
using Shredsquatch.Terrain;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// When the world moves back under a long run and by how much (CourseOriginMath): in whole steps
    /// a float holds exactly, only in a quiet moment until it cannot wait any longer, and always to
    /// the same offsets for the same place on the course.
    /// </summary>
    [TestFixture]
    public class CourseOriginMathTests
    {
        [Test]
        public void ItMoves_InAQuietMoment_AndByForceFurtherOut()
        {
            Assert.IsFalse(CourseOriginMath.ShouldShift(0, true));
            Assert.IsFalse(CourseOriginMath.ShouldShift(4351.9, true));
            Assert.IsTrue(CourseOriginMath.ShouldShift(4352, true));
            Assert.IsFalse(CourseOriginMath.ShouldShift(4352, false), "a rider in the air or on a rail is left alone");
            Assert.IsFalse(CourseOriginMath.ShouldShift(5375.9, false));
            Assert.IsTrue(CourseOriginMath.ShouldShift(5376, false), "but not for ever");
            Assert.IsFalse(CourseOriginMath.ShouldShift(double.NaN, true));
            Assert.IsFalse(CourseOriginMath.ShouldShift(double.PositiveInfinity, true));
        }

        [Test]
        public void TheRiderLands_BetweenLandAtAndShiftAt_WhereverTheRunHasGot()
        {
            for (double course = 0; course < 1.2e6; course += 137.31)
            {
                double offset = CourseOriginMath.OffsetZFor(course);
                double world = course - offset;
                Assert.AreEqual(0.0, offset % CourseOriginMath.Step, "a whole number of steps");
                Assert.GreaterOrEqual(offset, 0.0);
                Assert.Less(world, CourseOriginMath.ShiftAt, "at " + course);
                if (offset > 0.0) Assert.GreaterOrEqual(world, CourseOriginMath.LandAt, "at " + course);
            }
        }

        [Test]
        public void OneStep_FromEitherLimit_IsEnough()
        {
            for (int k = 0; k < 40; k++)
            {
                double at = k * CourseOriginMath.Step;
                Assert.AreEqual(at + CourseOriginMath.Step, CourseOriginMath.OffsetZFor(at + CourseOriginMath.ShiftAt), "in a quiet moment");
                Assert.AreEqual(at + CourseOriginMath.Step, CourseOriginMath.OffsetZFor(at + CourseOriginMath.ForceAt), "by force");
            }
        }

        [Test]
        public void TheStart_AndBadNumbers_KeepTheOriginWhereItBegan()
        {
            foreach (double course in new[] { -500.0, 0.0, 256.0, 4351.9, double.NaN, double.PositiveInfinity, double.NegativeInfinity })
            {
                Assert.AreEqual(0.0, CourseOriginMath.OffsetZFor(course), "course z " + course);
            }
            Assert.AreEqual(0.0, CourseOriginMath.OffsetYFor(0.0));
        }

        [Test]
        public void TheHeight_FollowsTheMountainDown_AndEveryMoveIsExactInAFloat()
        {
            double lastY = 0.0;
            for (int k = 1; k <= 300; k++)
            {
                double z = k * CourseOriginMath.Step;
                double y = CourseOriginMath.OffsetYFor(z);
                Assert.Less(y, 0.0);
                Assert.AreEqual(0.0, y % CourseOriginMath.StepY, "a whole number of steps");
                Assert.AreEqual(-CourseMap.Drop(z), y, CourseOriginMath.StepY * 0.5 + 1e-6, "the snow stays near height 0");

                double dy = y - lastY;
                Assert.AreEqual(dy, (double)(float)dy, "one move");
                Assert.AreEqual(y, (double)(float)y, "the way back to the start, all at once");
                Assert.AreEqual(z, (double)(float)z);
                lastY = y;
            }
        }

        [Test]
        public void TheSnowUnderTheRider_StaysNearHeightZero_AllTheWay()
        {
            for (double course = 0; course < 1.0e6; course += 211.7)
            {
                double offset = CourseOriginMath.OffsetZFor(course);
                double world = -CourseMap.Drop(course) - CourseOriginMath.OffsetYFor(offset);
                Assert.That(world, Is.InRange(-1500.0, 100.0), "at " + course);
            }
        }
    }
}
