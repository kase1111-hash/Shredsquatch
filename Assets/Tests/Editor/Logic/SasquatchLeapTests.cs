using System;
using NUnit.Framework;
using Shredsquatch.Sasquatch;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>The Sasquatch at a cliff (SasquatchLeap): it falls off an edge and leaps up a wall, and never slides down or up the face.</summary>
    [TestFixture]
    public class SasquatchLeapTests
    {
        private const float Slope = -0.3f;

        // A slope with one step of the given height (down positive) in the 4 m cell from z = 100
        private static float Snow(float z, float down)
        {
            float t = Math.Min(Math.Max((z - 100f) / 4f, 0f), 1f);
            return Slope * z - down * t;
        }

        private struct Ride
        {
            public float AirTime, FastestUp, FastestFall, EndGap, LeftAt, RateInAir;
            public bool Rose, Fell;
        }

        private static Ride Run(float down, float speed, float dt)
        {
            var leap = new SasquatchLeap();
            var ride = new Ride { LeftAt = float.NaN };
            float z = 60f, y = Snow(z, down);
            while (z < 220f)
            {
                float step = speed * dt;
                float next = leap.Tick(dt, y, Snow(z, down), Snow(z + step, down), Snow(z + SasquatchLeap.Look, down), step);
                float rate = (next - y) / dt;
                if (leap.InAir)
                {
                    if (float.IsNaN(ride.LeftAt)) ride.LeftAt = z;
                    ride.AirTime += dt;
                    ride.Rose |= leap.Rising;
                    ride.Fell |= !leap.Rising;
                    ride.RateInAir = leap.GroundRate;
                    ride.FastestUp = Math.Max(ride.FastestUp, rate);
                    ride.FastestFall = Math.Min(ride.FastestFall, rate);
                }
                z += step;
                y = next;
                Assert.GreaterOrEqual(y, Snow(z, down) - (down < 0f ? -down : 0f) - 0.01f, "through the snow");
            }
            ride.EndGap = y - Snow(z, down);
            return ride;
        }

        [Test]
        public void OnASlope_ItKeepsItsFeetOnTheSnow([Values(30, 60, 240)] int fps)
        {
            Ride ride = Run(0f, 30f, 1f / fps);
            Assert.AreEqual(0f, ride.AirTime);
            Assert.AreEqual(0f, ride.EndGap, 1e-3f);
        }

        [Test]
        public void OffACliff_ItFallsAsARiderDoes([Values(5f, 13f, 25f)] float height, [Values(30, 60, 240)] int fps, [Values(12f, 35f)] float speed)
        {
            Ride ride = Run(height, speed, 1f / fps);
            Assert.IsTrue(ride.Fell);
            Assert.IsFalse(ride.Rose);
            Assert.That(ride.LeftAt, Is.InRange(95f, 102f), "off the edge itself");
            Assert.AreEqual(0f, ride.EndGap, 1e-3f, "and lands on the snow");

            // It leaves with the slope's own fall and gains 20 m/s each second: v^2 = v0^2 + 2 g h, and
            // falls on past h while the slope below runs away under it
            float free = (float)Math.Sqrt(2 * SasquatchLeap.Gravity * height);
            Assert.Less(-ride.FastestFall, free + 2.2f * 0.3f * speed + 1.5f, "never the 100 m/s of a run down the face");
            Assert.Greater(ride.AirTime, 0.85f * (float)Math.Sqrt(2 * height / SasquatchLeap.Gravity) - 0.1f);
            Assert.AreEqual(Slope * speed, ride.RateInAir, 0.05f, "throws lead it by its run, not its fall");
        }

        [Test]
        public void UpAWall_ItLeapsNoFasterThanTwelve([Values(5f, 12f, 25f)] float height, [Values(30, 60, 240)] int fps)
        {
            Ride ride = Run(-height, 25f, 1f / fps);
            Assert.IsTrue(ride.Rose);
            Assert.LessOrEqual(ride.FastestUp, SasquatchLeap.UpSpeed + 0.01f);
            Assert.Greater(ride.AirTime, 0.5f * height / SasquatchLeap.UpSpeed);
            Assert.AreEqual(0f, ride.EndGap, 1e-3f);
        }

        [Test]
        public void ASmallStep_IsRunOver()
        {
            Assert.AreEqual(0f, Run(1.5f, 30f, 1f / 60f).AirTime);
            Assert.AreEqual(0f, Run(-1.5f, 30f, 1f / 60f).AirTime);
        }

        [Test]
        public void Reset_PutsItBackOnItsFeet()
        {
            var leap = new SasquatchLeap();
            leap.Tick(0.02f, 0f, 0f, -10f, -10f, 0.5f);
            Assert.IsTrue(leap.InAir);
            Assert.AreEqual(5f, leap.WatchedSnow(5f, -10f), "off the snow by right");
            Assert.AreEqual(-300f, leap.WatchedSnow(5f, -300f), "but not that far");
            leap.Reset();
            Assert.IsFalse(leap.InAir);
            Assert.AreEqual(-10f, leap.WatchedSnow(5f, -10f));
        }

        [Test]
        public void ABadFrame_ChangesNothing()
        {
            var leap = new SasquatchLeap();
            Assert.AreEqual(3f, leap.Tick(0f, 3f, 3f, 0f, 0f, 1f));
            Assert.AreEqual(3f, leap.Tick(0.02f, 3f, 3f, float.NaN, 0f, 1f));
            Assert.AreEqual(1f, leap.Tick(0.02f, float.NaN, 1f, 1f, 1f, 1f));
        }
    }
}
