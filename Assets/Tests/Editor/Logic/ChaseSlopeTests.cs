using System;
using NUnit.Framework;
using Shredsquatch.Player;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// The slope the chase view leans with (ChaseSlope): the pitch of the line ridden, whatever
    /// the speed, without the physics' press into the snow; level at a standstill after a cut;
    /// kept when too slow to tell, and in the air unless it was uphill.
    /// </summary>
    [TestFixture]
    public class ChaseSlopeTests
    {
        private const float Stick = 5f;          // SnowboardPhysics._groundStickSpeed
        private const float MinSpeed = 3f;       // FirstPersonCamera.MinChaseSpeed
        private const float Deg = MathF.PI / 180f;

        /// <summary>
        /// SnowboardPhysics' grounded velocity: the board's speed along its heading (degrees from
        /// straight downhill, +Z), laid onto a slope of slopeDegrees that falls toward +Z (negative
        /// rises), then pressed into the snow by the ground stick.
        /// </summary>
        private static void Grounded(float speed, float headingDegrees, float slopeDegrees,
            out float vx, out float vy, out float vz)
        {
            float dx = MathF.Sin(headingDegrees * Deg) * speed;
            float dz = MathF.Cos(headingDegrees * Deg) * speed;

            // The ground normal leans downhill: (0, cos, sin)
            float ny = MathF.Cos(slopeDegrees * Deg);
            float nz = MathF.Sin(slopeDegrees * Deg);

            // Vector3.ProjectOnPlane(desired, normal), then the press into the slope
            float along = dz * nz;
            vx = dx;
            vy = -along * ny - Stick;
            vz = dz - along * nz;
        }

        private static float Target(float current, bool cut, bool grounded, float vx, float vy, float vz)
        {
            return ChaseSlope.Target(current, cut, grounded, vx, vy, vz, Stick, MinSpeed);
        }

        [Test]
        public void StoppedOnTheSnow_TheViewIsNotTippedDown()
        {
            // Stopped, the press is all there is to the velocity: (0, -5, 0), which read as
            // straight down (90 degrees) before the press was taken out
            Grounded(0f, 0f, 8.5f, out float vx, out float vy, out float vz);
            Assert.AreEqual(-Stick, vy, 1e-5f);

            Assert.AreEqual(0f, Target(0f, true, true, vx, vy, vz), "a new run starts level");
            Assert.AreEqual(0f, Target(0f, false, true, vx, vy, vz), "and stays level until moving");
            Assert.AreEqual(5.1f, Target(5.1f, false, true, vx, vy, vz), "braked to a stop: the slope it had");
        }

        [Test]
        public void StraightDownTheFallLine_ThePitchIsTheSlopeAtEverySpeed()
        {
            // Speeds that keep the board above MinSpeed over the ground even on the steepest slope
            float[] slopes = { 4f, 8.5f, 15f, 25f, 35f };
            float[] speeds = { 5f, 10f, 20f, 30f, 45f };

            foreach (float slope in slopes)
            foreach (float speed in speeds)
            {
                Grounded(speed, 0f, slope, out float vx, out float vy, out float vz);
                Assert.AreEqual(slope, Target(0f, false, true, vx, vy, vz), 0.01f, $"slope {slope} at {speed} m/s");
            }
        }

        [Test]
        public void AcrossTheSlope_ThePitchIsTheLinesOwn()
        {
            const float slope = 8.5f;
            float previous = slope + 0.01f;

            foreach (float heading in new[] { 0f, 20f, 40f, 60f, 80f })
            {
                Grounded(15f, heading, slope, out float vx, out float vy, out float vz);
                float pitch = Target(0f, false, true, vx, vy, vz);

                // How steep the slope is along the way the board points (its line on the snow
                // turns a hair toward the fall line)
                float expected = MathF.Atan(MathF.Tan(slope * Deg) * MathF.Cos(heading * Deg)) / Deg;
                Assert.AreEqual(expected, pitch, 0.15f, $"heading {heading}");
                Assert.Less(pitch, previous, "the further across the slope, the flatter the line");
                Assert.GreaterOrEqual(pitch, 0f);
                previous = pitch;
            }
        }

        [Test]
        public void UpAKickerFace_ThePitchRises()
        {
            Grounded(12f, 0f, -20f, out float vx, out float vy, out float vz);
            Assert.AreEqual(-20f, Target(0f, false, true, vx, vy, vz), 0.01f);
        }

        [Test]
        public void AlongAFlatBoxDeck_TheViewIsLevel()
        {
            Assert.AreEqual(0f, Target(6f, false, true, 0f, -Stick, 12f), 1e-4f);
            Assert.AreEqual(0f, Target(6f, false, true, 9f, -Stick, 7f), 1e-4f);
        }

        [Test]
        public void InTheAir_TheSlopeItLeftFromIsKept()
        {
            // Rising off a lip, and dropping back down
            Assert.AreEqual(6f, Target(6f, false, false, 0f, 8f, 20f));
            Assert.AreEqual(6f, Target(6f, false, false, 0f, -15f, 20f));

            // An uphill pitch (a kicker face, a wall) is not held through the flight: level instead
            Assert.AreEqual(0f, Target(-12f, false, false, 3f, -30f, 1f));
        }

        [Test]
        public void LeavingAKicker_TheViewLevelsOut()
        {
            // Up the face the view tips up with it...
            Grounded(12f, 0f, -14f, out float vx, out float vy, out float vz);
            Assert.AreEqual(-14f, Target(0f, false, true, vx, vy, vz), 0.01f);

            // ...and once off the lip it heads back to level, rising or falling
            Assert.AreEqual(0f, Target(-14f, false, false, 0f, 8f, 20f));
            Assert.AreEqual(0f, Target(-14f, false, false, 0f, -6f, 20f));

            // A cut (a teleport, a new view) while in the air starts level
            Assert.AreEqual(0f, Target(6f, true, false, 0f, -15f, 20f));
        }

        [Test]
        public void TooSlowOverTheGround_TheSlopeIsKept()
        {
            // 2.2 m/s across the snow, whatever the press makes of the full speed
            Grounded(2.2f, 30f, 8.5f, out float vx, out float vy, out float vz);
            Assert.Greater(MathF.Sqrt(vx * vx + vy * vy + vz * vz), MinSpeed, "the press alone passes the old speed check");
            Assert.AreEqual(4f, Target(4f, false, true, vx, vy, vz));

            // Just over the line it follows the snow again
            Grounded(MinSpeed + 0.1f, 0f, 8.5f, out vx, out vy, out vz);
            Assert.AreEqual(8.5f, Target(4f, false, true, vx, vy, vz), 0.01f);
        }

        [Test]
        public void ACut_WhileMoving_TakesTheSlopeAtOnce()
        {
            Grounded(10f, 0f, 8.5f, out float vx, out float vy, out float vz);
            Assert.AreEqual(8.5f, Target(-30f, true, true, vx, vy, vz), 0.01f);
        }

        [Test]
        public void BrokenNumbers_LeaveALevelOrKeptSlope()
        {
            Assert.AreEqual(0f, Target(float.NaN, false, false, 0f, 0f, 0f));
            Assert.AreEqual(0f, Target(float.PositiveInfinity, false, true, 0f, -Stick, 0f));
            Assert.AreEqual(3f, Target(3f, false, true, float.NaN, -Stick, 10f));
            Assert.AreEqual(3f, Target(3f, false, true, 0f, float.NaN, 10f));
        }
    }
}
