using System;
using NUnit.Framework;
using Shredsquatch.Core;
using Shredsquatch.Player;
using Shredsquatch.Terrain;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// The board on glacier ice (IceGrip): on snow, grip 1, every number comes out exactly as the
    /// riding model always gave it; on ice the edges hold less, so the board runs faster, brakes
    /// and turns worse, and slides wide through turns.
    /// </summary>
    [TestFixture]
    public class GlacierGripTests
    {
        private const float KmhToMs = 1f / 3.6f;
        private const float MaxSpeedMs = 120f * KmhToMs;       // SnowboardPhysics._maxSpeed
        private const float SlopeAcceleration = 15f;            // SnowboardPhysics._slopeAcceleration
        private const float TuckBonus = 1.5f;                   // SnowboardPhysics._tuckSpeedBonus
        private const float BrakeStrength = 0.5f;               // SnowboardPhysics._brakeStrength

        /// <summary>SnowboardPhysics.HandleMovement as it was before the ice, line for line.</summary>
        private static float OldStep(float currentSpeed, float slopeAngle, bool tucking, bool braking, bool powder, float dt)
        {
            float slopeAccel = slopeAngle * SlopeAcceleration * 0.01f;

            if (tucking)
            {
                slopeAccel *= TuckBonus;
            }

            if (braking)
            {
                slopeAccel -= BrakeStrength * currentSpeed;
            }

            if (powder)
            {
                slopeAccel *= Constants.Speed.PowderDrag;
            }

            currentSpeed += slopeAccel * dt;
            currentSpeed = MathfClamp(currentSpeed, 0, MaxSpeedMs);

            float targetMaxSpeed = (tucking ? Constants.Speed.TuckMax : Constants.Speed.Cruise) * KmhToMs;
            if (currentSpeed > targetMaxSpeed && !tucking)
            {
                currentSpeed = MathfLerp(currentSpeed, targetMaxSpeed, dt * 0.5f);
            }

            return currentSpeed;
        }

        // UnityEngine.Mathf.Clamp and Mathf.Lerp
        private static float MathfClamp(float value, float min, float max)
        {
            if (value < min) value = min;
            else if (value > max) value = max;
            return value;
        }

        private static float MathfLerp(float a, float b, float t)
        {
            if (t < 0f) t = 0f;
            else if (t > 1f) t = 1f;
            return a + (b - a) * t;
        }

        private static float NewStep(float speed, float slopeAngle, bool tucking, bool braking, bool powder, float dt, float grip)
        {
            return IceGrip.StepSpeed(speed, slopeAngle, SlopeAcceleration, tucking, TuckBonus, braking,
                BrakeStrength, powder, MaxSpeedMs, dt, grip);
        }

        private static void AssertSame(float expected, float actual, string what)
        {
            Assert.AreEqual(BitConverter.SingleToInt32Bits(expected), BitConverter.SingleToInt32Bits(actual),
                $"{what}: expected {expected:R}, got {actual:R}");
        }

        [Test]
        public void Snow_HasFullGrip()
        {
            Assert.AreEqual(1f, IceGrip.Grip(0f));
            Assert.AreEqual(1f, IceGrip.Grip(-0.5f));
            Assert.AreEqual(1f, IceGrip.Grip(float.NaN));
            Assert.AreEqual(IceGrip.BareIceGrip, IceGrip.Grip(1f));
            Assert.AreEqual(IceGrip.BareIceGrip, IceGrip.Grip(3f));

            float last = 1f;
            for (float ice = 0.05f; ice < 1f; ice += 0.05f)
            {
                float grip = IceGrip.Grip(ice);
                Assert.Less(grip, last, $"grip at ice {ice}");
                Assert.Greater(grip, IceGrip.BareIceGrip);
                last = grip;
            }

            Assert.AreEqual(0f, IceGrip.Slip(1f));
            Assert.AreEqual(1f, IceGrip.Slip(IceGrip.BareIceGrip), 1e-6f);
        }

        [Test]
        public void Snow_SpeedIsExactlyTheOldModel()
        {
            float[] speeds = { 0f, 0.4f, 3f, 13.8888f, 13.9f, 20f, 33.3333f, 34f, 40f };
            float[] slopes = { 0f, 2.5f, 12.5f, 22.7f, 35f, 60f };
            float[] steps = { 0f, 1f / 240f, 1f / 144f, 1f / 60f, 1f / 30f, 0.1f, 0.5f, 3f };

            foreach (float speed in speeds)
            foreach (float slope in slopes)
            foreach (float dt in steps)
            for (int flags = 0; flags < 8; flags++)
            {
                bool tucking = (flags & 1) != 0, braking = (flags & 2) != 0, powder = (flags & 4) != 0;
                AssertSame(OldStep(speed, slope, tucking, braking, powder, dt),
                    NewStep(speed, slope, tucking, braking, powder, dt, 1f),
                    $"speed {speed} slope {slope} dt {dt} tuck {tucking} brake {braking} powder {powder}");
            }
        }

        [Test]
        public void Snow_AWholeRunIsExactlyTheOldModel()
        {
            // A long ride with the inputs changing: the two must never drift apart by a single bit
            var random = new Random(7);
            float oldSpeed = 0f, newSpeed = 0f;
            for (int frame = 0; frame < 20000; frame++)
            {
                float slope = (float)(random.NextDouble() * 40.0);
                float dt = (float)(1.0 / (30 + random.Next(0, 115)));
                bool tucking = random.Next(0, 3) == 0;
                bool braking = random.Next(0, 5) == 0;
                bool powder = random.Next(0, 4) == 0;

                oldSpeed = OldStep(oldSpeed, slope, tucking, braking, powder, dt);
                newSpeed = NewStep(newSpeed, slope, tucking, braking, powder, dt, IceGrip.Grip(0f));
                AssertSame(oldSpeed, newSpeed, $"frame {frame}");
            }
        }

        [Test]
        public void Snow_EveryOtherKnobIsUntouched()
        {
            const float grip = 1f;
            Assert.AreEqual(BrakeStrength, IceGrip.Brake(BrakeStrength, grip));
            Assert.AreEqual(100f, IceGrip.Turn(100f, grip));
            Assert.AreEqual(Constants.Speed.CarveBoost, IceGrip.CarveBoost(Constants.Speed.CarveBoost, grip));
            Assert.AreEqual(Constants.Speed.Cruise, IceGrip.CruiseKmh(Constants.Speed.Cruise, grip));
            Assert.AreEqual(MaxSpeedMs, IceGrip.TopSpeed(MaxSpeedMs, grip));

            foreach (float dt in new[] { 0f, 1f / 60f, 0.25f, 5f })
            {
                Assert.AreEqual(1f, IceGrip.Follow(grip, dt));
            }

            // On snow the board simply goes where it points
            float x = 1f, z = 0f;
            IceGrip.Swing(ref x, ref z, 0.6f, 0.8f, grip, 1f / 60f);
            Assert.AreEqual(0.6f, x, 1e-6f);
            Assert.AreEqual(0.8f, z, 1e-6f);
        }

        [Test]
        public void Ice_RunsFaster_UntuckedAndTucked()
        {
            float bare = IceGrip.Grip(1f);
            foreach (bool tucking in new[] { false, true })
            {
                float snow = 0f, ice = 0f;
                for (int frame = 0; frame < 60 * 60; frame++)
                {
                    snow = NewStep(snow, 14f, tucking, false, false, 1f / 60f, 1f);
                    ice = NewStep(ice, 14f, tucking, false, false, 1f / 60f, bare);
                }
                Assert.Greater(ice, snow + 1f, $"tucking {tucking}: settled at {snow * 3.6f} km/h on snow, {ice * 3.6f} on ice");
            }
        }

        [Test]
        public void Ice_TopSpeedIsALittleHigher()
        {
            float bare = IceGrip.Grip(1f);
            float snow = 0f, ice = 0f;
            for (int frame = 0; frame < 60 * 120; frame++)
            {
                snow = NewStep(snow, 45f, true, false, false, 1f / 60f, 1f);
                ice = NewStep(ice, 45f, true, false, false, 1f / 60f, bare);
            }

            Assert.AreEqual(MaxSpeedMs, snow, 1e-4f);
            Assert.AreEqual(MaxSpeedMs * IceGrip.TopSpeedOnIce, ice, 1e-4f);
            Assert.Less(ice, MaxSpeedMs * 1.15f, "slightly higher, not a rocket");
        }

        [Test]
        public void Ice_BrakesWorse()
        {
            float bare = IceGrip.Grip(1f);
            float snow = 25f, ice = 25f;
            for (int frame = 0; frame < 60 * 3; frame++)
            {
                snow = NewStep(snow, 8f, false, true, false, 1f / 60f, 1f);
                ice = NewStep(ice, 8f, false, true, false, 1f / 60f, bare);
            }
            Assert.Greater(ice, snow + 3f, $"after 3 s of braking: {snow * 3.6f} km/h on snow, {ice * 3.6f} on ice");
            Assert.Less(IceGrip.Brake(BrakeStrength, bare), BrakeStrength * 0.5f);
        }

        [Test]
        public void Ice_TurnsLazily_AndCarvesGiveLittle()
        {
            float bare = IceGrip.Grip(1f);
            Assert.AreEqual(100f * IceGrip.TurnOnIce, IceGrip.Turn(100f, bare), 1e-4f);
            Assert.AreEqual(Constants.Speed.CarveBoost * IceGrip.CarveBoostOnIce,
                IceGrip.CarveBoost(Constants.Speed.CarveBoost, bare), 1e-4f);

            // A little ice changes a little
            float some = IceGrip.Grip(0.25f);
            Assert.Less(IceGrip.Turn(100f, some), 100f);
            Assert.Greater(IceGrip.Turn(100f, some), IceGrip.Turn(100f, bare));
        }

        [Test]
        public void Ice_TheBoardsMotionTrailsItsHeading()
        {
            float bare = IceGrip.Grip(1f);
            const float dt = 1f / 60f;

            Assert.Greater(IceGrip.Follow(bare, dt), 0f);
            Assert.Less(IceGrip.Follow(bare, dt), 1f);
            Assert.Less(IceGrip.Follow(bare, dt), IceGrip.Follow(IceGrip.Grip(0.2f), dt), "bare ice lets go more than a little ice");
            Assert.AreEqual(0f, IceGrip.Follow(bare, 0f));

            // Heading snapped 45 degrees right of the motion: the motion follows, slowly, never past it
            float heading = 45f * (float)Math.PI / 180f;
            float hx = (float)Math.Sin(heading), hz = (float)Math.Cos(heading);
            float x = 0f, z = 1f;
            float lastGap = 45f;
            for (int frame = 1; frame <= 60 * 3; frame++)
            {
                IceGrip.Swing(ref x, ref z, hx, hz, bare, dt);
                Assert.AreEqual(1f, (float)Math.Sqrt(x * x + z * z), 1e-4f, "the motion keeps the board's speed");

                float gap = 45f - (float)(Math.Atan2(x, z) * 180.0 / Math.PI);
                Assert.GreaterOrEqual(gap, -1e-3f, $"frame {frame}: the motion swung past the heading");
                Assert.LessOrEqual(gap, lastGap + 1e-3f, $"frame {frame}: the motion swung away");
                lastGap = gap;

                if (frame == 6) Assert.Greater(gap, 35f, "a tenth of a second in, it is still sliding");
            }
            Assert.Less(lastGap, 1f, "three seconds later it goes where it points");
            Assert.Greater(x, 0f, "it swung the short way round");
        }

        [Test]
        public void Ice_SwingsTheShortWayRound()
        {
            float bare = IceGrip.Grip(1f);

            // Motion at -170 degrees, heading at +170: 20 degrees apart across the back, not 340
            float from = -170f * (float)Math.PI / 180f, to = 170f * (float)Math.PI / 180f;
            float x = (float)Math.Sin(from), z = (float)Math.Cos(from);
            IceGrip.Swing(ref x, ref z, (float)Math.Sin(to), (float)Math.Cos(to), bare, 0.2f);

            float angle = (float)(Math.Atan2(x, z) * 180.0 / Math.PI);
            Assert.Greater(Math.Abs(angle), 170f, $"swung to {angle} degrees");
        }

        [Test]
        public void Ice_TurnsSlideWide()
        {
            // Full steer for a second at 20 m/s from straight down the hill: on ice the rider ends up
            // less far across the slope, because the turn is lazier and the motion lags the heading
            Assert.Less(Across(IceGrip.Grip(1f)), Across(1f) - 2f);
            Assert.Less(Across(IceGrip.Grip(1f)), Across(IceGrip.Grip(0.3f)));
        }

        [Test]
        public void ASnowBridge_GripsAsSnow_AndTheIceBesideItAsIce()
        {
            var s = new TerrainFeatureSettings();
            int bridges = 0;
            for (int column = -12; column < 12; column++)
            {
                for (int row = 0; row < GlacierLayout.RowsPerField; row++)
                {
                    if (!GlacierLayout.TryGetBridge(GlacierLayout.PiecesOf(42, s, column, row), out int left, out int top, out int bottom)) continue;
                    bridges++;
                    double x = (left + 0.5 * GlacierLayout.BridgeWidth) * GlacierLayout.Quad;
                    for (double z = top * GlacierLayout.Quad + 1; z < bottom * GlacierLayout.Quad; z += 3)
                    {
                        AssertSame(1f, IceGrip.Grip((float)GlacierLayout.IceUnderfoot(42, s, x, z)), $"on the bridge at ({x}, {z})");
                    }

                    // A rider lined up with it comes onto snow before the holes begin on either side
                    Assert.IsFalse(GlacierLayout.NearCrevasse(42, s, x, top * GlacierLayout.Quad, 12), "the apron begins above them");
                    Assert.AreEqual(IceGrip.BareIceGrip, IceGrip.Grip((float)GlacierLayout.IceUnderfoot(42, s, x, top * GlacierLayout.Quad - 1)));
                }
            }
            Assert.Greater(bridges, 3);
        }

        private static float Across(float grip)
        {
            const float dt = 1f / 60f;
            const float speed = 20f;
            float yaw = 0f, x = 0f, travelX = 0f, travelZ = 1f;
            for (int frame = 0; frame < 60; frame++)
            {
                yaw += IceGrip.Turn(100f, grip) * dt;
                float rad = yaw * (float)Math.PI / 180f;
                float hx = (float)Math.Sin(rad), hz = (float)Math.Cos(rad);
                if (grip < 1f) IceGrip.Swing(ref travelX, ref travelZ, hx, hz, grip, dt);
                else
                {
                    travelX = hx;
                    travelZ = hz;
                }
                x += travelX * speed * dt;
            }
            return x;
        }
    }
}
