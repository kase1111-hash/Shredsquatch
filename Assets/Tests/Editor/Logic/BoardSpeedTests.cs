using System;
using NUnit.Framework;
using Shredsquatch.Player;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// The board's speed on steeper snow (BoardSpeed, decision 13): the top speed rises with the grade
    /// along the way of travel and levels off, the speed scales (the gold skis, Nitro) multiply it up
    /// to a cap, a climb never stalls an unbraked board, a slow board on a climb swings toward the fall
    /// line, and with no scale on a falling slope a step is exactly the riding model's (IceGrip).
    /// </summary>
    [TestFixture]
    public class BoardSpeedTests
    {
        private const float KmhToMs = 1f / 3.6f;
        private const float Dt = 1f / 60f;
        private const float BaseTop = 120f * KmhToMs;           // SnowboardPhysics._maxSpeed
        private const float SlopeAcceleration = 15f;            // SnowboardPhysics._slopeAcceleration
        private const float TuckBonus = 1.5f;                   // SnowboardPhysics._tuckSpeedBonus
        private const float BrakeStrength = 0.5f;               // SnowboardPhysics._brakeStrength

        /// <summary>One frame at 60 fps on snow (grip 1), not in powder.</summary>
        private static float Ride(float speed, float slopeAngle, bool tucking, bool braking, float top, float cruiseScale)
        {
            return BoardSpeed.Step(speed, slopeAngle, SlopeAcceleration, tucking, TuckBonus, braking, BrakeStrength,
                false, top, cruiseScale, Dt, 1f);
        }

        [Test]
        public void TopScale_FlatToTheBunnyGrade_ThenGainsAndLevelsOff()
        {
            Assert.That(BoardSpeed.TopScale(0f), Is.EqualTo(1f), "level snow");
            Assert.That(BoardSpeed.TopScale(0.15f), Is.EqualTo(1f), "the bunny grade: the base top speed");
            Assert.That(BoardSpeed.TopScale(-0.3f), Is.EqualTo(1f), "a climb");
            Assert.That(BoardSpeed.TopScale(float.NaN), Is.EqualTo(1f), "NaN");

            Assert.That(BoardSpeed.TopScale(0.23f), Is.InRange(1.0470f, 1.0480f), "the main grade: about 5 %");
            Assert.That(BoardSpeed.TopScale(0.30f), Is.EqualTo(1.0766f).Within(0.001f));
            Assert.That(BoardSpeed.TopScale(0.556f), Is.EqualTo(1.1283f).Within(0.001f));
            Assert.That(BoardSpeed.TopScale(1.0f), Is.EqualTo(1.1474f).Within(0.001f));

            float previous = 0f;
            for (int i = 0; i <= 200; i++)
            {
                float scale = BoardSpeed.TopScale(i * 0.01f);
                Assert.That(scale, Is.GreaterThanOrEqualTo(previous), "never falls as the snow steepens, grade " + (i * 0.01f));
                previous = scale;
            }
            Assert.That(BoardSpeed.TopScale(1000f), Is.LessThanOrEqualTo(1f + BoardSpeed.TopGain), "levels off");
        }

        [Test]
        public void Step_WithNoScaleAndAFallingSlope_IsIceGripBitForBit()
        {
            var random = new Random(7);
            float[] grips = { 1f, 0.6f, 0.2f };
            for (int i = 0; i < 200000; i++)
            {
                float speed = (float)random.NextDouble() * 40f;
                float angle = (float)random.NextDouble() * 45f;
                bool tucking = random.Next(2) == 0;
                bool braking = random.Next(2) == 0;
                bool powder = random.Next(2) == 0;
                float grip = grips[random.Next(3)];
                float dt = 0.001f + (float)random.NextDouble() * 0.049f;

                float board = BoardSpeed.Step(speed, angle, SlopeAcceleration, tucking, TuckBonus, braking, BrakeStrength,
                    powder, BaseTop, 1f, dt, grip);
                float ice = IceGrip.StepSpeed(speed, angle, SlopeAcceleration, tucking, TuckBonus, braking, BrakeStrength,
                    powder, BaseTop, dt, grip);
                if (board != ice)
                {
                    Assert.That(board, Is.EqualTo(ice), "draw " + i + ": speed " + speed + ", angle " + angle + ", tuck " + tucking
                        + ", brake " + braking + ", powder " + powder + ", grip " + grip + ", dt " + dt);
                }
            }
        }

        [Test]
        public void GoldSkis_RaiseTheTopAndTheCruise()
        {
            const float top = 129.6f * KmhToMs;   // 120 x 1.08
            const float cruise = 1.08f;

            float speed = 70f * KmhToMs;
            for (int i = 0; i < 3600; i++) speed = Ride(speed, 0f, false, false, top, cruise);
            Assert.That(speed / KmhToMs, Is.EqualTo(54.0f).Within(0.05f), "untucked on level snow it settles at 50 x 1.08 km/h");

            speed = 30f * KmhToMs;
            float most = 0f;
            float slope = BoardSpeed.SlopeAngle(0.4f);
            for (int i = 0; i < 1800; i++)
            {
                speed = Ride(speed, slope, true, false, top, cruise);
                most = Math.Max(most, speed);
            }
            Assert.That(speed / KmhToMs, Is.EqualTo(129.6f).Within(0.01f), "tucked on a 0.4 grade it reaches the raised top");
            Assert.That(most / KmhToMs, Is.LessThanOrEqualTo(129.6f + 1e-3f), "and never passes it");
        }

        [Test]
        public void AClimb_NeverStallsTheBoard_AndOnlyTheBrakeTakesItUnder15()
        {
            float climb = BoardSpeed.SlopeAngle(-0.45f);

            // A crawling board rides the face as if downhill, then holds the floor
            float speed = 0f, atOne = 0f, atTwo = 0f, most = 0f;
            for (int i = 1; i <= 600; i++)
            {
                speed = Ride(speed, climb, false, false, BaseTop, 1f);
                if (i == 60) atOne = speed;
                if (i == 120) atTwo = speed;
                most = Math.Max(most, speed);
            }
            Assert.That(atOne / KmhToMs, Is.EqualTo(13.1f).Within(0.1f), "from a standstill, after 1 s");
            Assert.That(atTwo / KmhToMs, Is.EqualTo(15.0f).Within(0.05f), "at the floor after 2 s");
            Assert.That(most / KmhToMs, Is.LessThanOrEqualTo(15.3f), "pushed up to the floor, not past it");
            Assert.That(speed / KmhToMs, Is.EqualTo(15f).Within(0.01f), "holding the floor at 10 s");

            foreach (bool tucking in new[] { false, true })
            {
                speed = 30f * KmhToMs;
                float least = float.MaxValue;
                for (int i = 0; i < 600; i++)
                {
                    speed = Ride(speed, -20f, tucking, false, BaseTop, 1f);
                    least = Math.Min(least, speed);
                }
                Assert.That(least / KmhToMs, Is.GreaterThanOrEqualTo(15f - 1e-3f), "a 20 degree climb from 30 km/h, tuck " + tucking);
                Assert.That(speed / KmhToMs, Is.EqualTo(15f).Within(0.01f), "and it ends on the floor, tuck " + tucking);
            }

            // Braking takes it under the floor and to a stop
            speed = 30f * KmhToMs;
            float brakedOne = 0f, brakedTwo = 0f;
            for (int i = 1; i <= 120; i++)
            {
                speed = Ride(speed, climb, false, true, BaseTop, 1f);
                if (i == 60) brakedOne = speed;
                if (i == 120) brakedTwo = speed;
            }
            Assert.That(brakedOne / KmhToMs, Is.EqualTo(7.8f).Within(0.1f), "braking up the face, after 1 s");
            Assert.That(brakedTwo / KmhToMs, Is.LessThanOrEqualTo(0.01f), "stopped after 2 s");
        }

        [Test]
        public void HoldTop_RisesAtOnce_FallsTenKmhASecond()
        {
            Assert.That(BoardSpeed.HoldTop(120f * KmhToMs, 170f * KmhToMs, 0.016f), Is.EqualTo(170f * KmhToMs), "a rise is at once");
            Assert.That(BoardSpeed.HoldTop(170f * KmhToMs, 120f * KmhToMs, 0.5f), Is.EqualTo(165f * KmhToMs).Within(1e-4f), "5 km/h in half a second");

            float held = 170f * KmhToMs;
            int frames = 0;
            while (held > 120f * KmhToMs + 1e-5f && frames < 100000)
            {
                held = BoardSpeed.HoldTop(held, 120f * KmhToMs, Dt);
                frames++;
            }
            Assert.That(frames * Dt, Is.InRange(4.9f, 5.1f), "170 down to 120 km/h takes about 5 s");

            Assert.That(BoardSpeed.HoldTop(170f * KmhToMs, 120f * KmhToMs, 0f), Is.EqualTo(170f * KmhToMs), "no time, no fall");
            Assert.That(BoardSpeed.HoldTop(170f * KmhToMs, float.NaN, 0.016f), Is.EqualTo(170f * KmhToMs), "a NaN target keeps the held top");
        }

        [Test]
        public void Top_IsTheScalesTimesTheSteepness_CappedAtOneAndAHalf()
        {
            Assert.That(BoardSpeed.Top(BaseTop, 0.23f, 1f), Is.EqualTo(BaseTop * BoardSpeed.TopScale(0.23f)), "the steepness alone");
            Assert.That(BoardSpeed.Top(BaseTop, 0f, 1.08f), Is.EqualTo(BaseTop * 1.08f).Within(1e-5f), "the gold skis on level snow");
            Assert.That(BoardSpeed.Top(BaseTop, 1.0f, 1.08f * 1.4167f), Is.EqualTo(BaseTop * 1.5f), "everything at once: capped");
            Assert.That(BoardSpeed.Top(BaseTop, 0f, 1.4167f) / KmhToMs, Is.EqualTo(170f).Within(0.01f), "Nitro on level snow");
        }

        [Test]
        public void ClampSource_KeepsAScaleSane()
        {
            Assert.That(BoardSpeed.ClampSource(float.NaN), Is.EqualTo(1f));
            Assert.That(BoardSpeed.ClampSource(float.PositiveInfinity), Is.EqualTo(1f));
            Assert.That(BoardSpeed.ClampSource(0f), Is.EqualTo(0.5f));
            Assert.That(BoardSpeed.ClampSource(3f), Is.EqualTo(1.5f));
            Assert.That(BoardSpeed.ClampSource(1.08f), Is.EqualTo(1.08f));
        }

        [Test]
        public void GradeAlong_DownhillPositive_AndTheNormalsLengthDoesNotMatter()
        {
            float sin20 = MathF.Sin(20f * MathF.PI / 180f);
            float cos20 = MathF.Cos(20f * MathF.PI / 180f);

            Assert.That(BoardSpeed.GradeAlong(0f, 1f, 0f, cos20, sin20), Is.EqualTo(0.36397f).Within(1e-5f), "straight down: tan 20");
            Assert.That(BoardSpeed.GradeAlong(1f, 0f, 0f, cos20, sin20), Is.EqualTo(0f), "across");
            Assert.That(BoardSpeed.GradeAlong(0f, -1f, 0f, cos20, sin20), Is.EqualTo(-0.36397f).Within(1e-5f), "straight up");
            Assert.That(BoardSpeed.GradeAlong(0f, 1f, 0f, cos20 * 7.5f, sin20 * 7.5f), Is.EqualTo(0.36397f).Within(1e-5f), "a longer normal");
            Assert.That(BoardSpeed.GradeAlong(0f, 1f, 0f, 0.01f, 1f), Is.EqualTo(0f), "a wall");
            Assert.That(BoardSpeed.GradeAlong(0f, 1f, 0f, 0f, 0f), Is.EqualTo(0f), "no normal");
            Assert.That(BoardSpeed.GradeAlong(0f, 0f, 0f, cos20, sin20), Is.EqualTo(0f), "no direction");
        }

        [Test]
        public void Swing_TurnsOnlyASlowBoardClimbingForAWhile_TowardAFallLineInTheArc()
        {
            Assert.That(BoardSpeed.Swinging(false, -0.10f, 20f, 80f, -60f, 80f), Is.True, "slow, on a held climb");
            Assert.That(BoardSpeed.Swinging(false, -0.02f, 20f, 80f, -60f, 80f), Is.False, "barely climbing");
            Assert.That(BoardSpeed.Swinging(false, -0.10f, 30f, 80f, -60f, 80f), Is.False, "too fast");
            Assert.That(BoardSpeed.Swinging(true, 0.10f, 20f, 0f, -60f, 80f), Is.True, "once begun it carries on");
            Assert.That(BoardSpeed.Swinging(true, 0.10f, 20f, -57f, -60f, 80f), Is.False, "within 5 degrees of the fall line");
            Assert.That(BoardSpeed.Swinging(true, -0.2f, 20f, 0f, -100f, 80f), Is.False, "a fall line outside the downhill arc");

            Assert.That(BoardSpeed.SwingSpeed(25f), Is.EqualTo(0f));
            Assert.That(BoardSpeed.SwingSpeed(20f), Is.EqualTo(60f).Within(1e-4f));
            Assert.That(BoardSpeed.SwingSpeed(15f), Is.EqualTo(120f));
            Assert.That(BoardSpeed.SwingSpeed(0f), Is.EqualTo(120f));
        }

        [Test]
        public void ChasePace_IsTheBoardsTopScale()
        {
            for (int i = -100; i <= 200; i++)
            {
                float grade = i * 0.01f;
                Assert.That(BoardSpeed.ChasePace(grade), Is.EqualTo(BoardSpeed.TopScale(grade)), "grade " + grade);
            }
            Assert.That(BoardSpeed.ChasePace(0.15f), Is.EqualTo(1f), "the bunny grade: the Sasquatch's own pace");
        }
    }
}
