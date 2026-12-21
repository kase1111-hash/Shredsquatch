using System;
using NUnit.Framework;
using Shredsquatch.Player;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// Where a rider who must get up elsewhere is looked for (RiderRelocation, decision 6): the spot
    /// itself, then seven directions never uphill at widening distances, nearest first; and the
    /// watchdog's rule for a rider held up by something that is not snow.
    /// </summary>
    [TestFixture]
    public class RiderRelocationTests
    {
        [Test]
        public void Spots_StartHere_NeverUphill_NearestFirst()
        {
            Assert.That(RiderRelocation.Count, Is.EqualTo(50));

            RiderRelocation.Spot(0, out float x0, out float z0);
            Assert.That(x0, Is.EqualTo(0f));
            Assert.That(z0, Is.EqualTo(0f));

            float last = -1f;
            for (int i = 0; i < RiderRelocation.Count; i++)
            {
                RiderRelocation.Spot(i, out float dx, out float dz);
                float distance = MathF.Sqrt(dx * dx + dz * dz);
                Assert.That(dz, Is.GreaterThanOrEqualTo(0f), "never uphill, spot " + i);
                if (i > 0 && (i - 1) % 7 >= 5) Assert.That(dz, Is.EqualTo(0f), "90 degrees either side is level, spot " + i);
                Assert.That(distance + 1e-4f, Is.GreaterThanOrEqualTo(last), "nearest first, spot " + i);

                bool onRing = false;
                foreach (float ring in RiderRelocation.Rings)
                {
                    if (Math.Abs(ring - distance) < 1e-4f) onRing = true;
                }
                Assert.That(onRing, Is.True, "spot " + i + " is " + distance + " m out, not on a ring");
                last = distance;
            }

            // Seven different directions on every ring past the centre
            for (int ring = 1; ring < RiderRelocation.Rings.Length; ring++)
            {
                for (int a = 0; a < 7; a++)
                {
                    RiderRelocation.Spot(1 + (ring - 1) * 7 + a, out float ax, out float az);
                    for (int b = a + 1; b < 7; b++)
                    {
                        RiderRelocation.Spot(1 + (ring - 1) * 7 + b, out float bx, out float bz);
                        float apart = MathF.Sqrt((ax - bx) * (ax - bx) + (az - bz) * (az - bz));
                        Assert.That(apart, Is.GreaterThan(1e-3f), "ring " + ring + ": directions " + a + " and " + b);
                    }
                }
            }

            RiderRelocation.Spot(50, out float x50, out float z50);
            RiderRelocation.Spot(-1, out float xm, out float zm);
            Assert.That(new[] { x50, z50, xm, zm }, Is.All.EqualTo(0f), "out of range: the centre");
        }

        [Test]
        public void Stuck_AfterASecondHeldInPlace()
        {
            Assert.That(RiderRelocation.Stuck(0.99f, 0.1f), Is.False);
            Assert.That(RiderRelocation.Stuck(1.0f, 0.1f), Is.True);
            Assert.That(RiderRelocation.Stuck(2.0f, 0.5f), Is.False, "half a metre moved is sliding along it, not stuck");
            Assert.That(RiderRelocation.Reach, Is.EqualTo(1.5f), "the body's radius and a metre of room");
        }
    

        [Test]
        public void CanSteer_RefusesUphillAndTooFar()
        {
            Assert.That(RiderRelocation.CanSteer(3f, 0f, 3f), Is.True, "its own end");
            Assert.That(RiderRelocation.CanSteer(3f, 4f, 9f), Is.True, "9.8 m: within 3 + 8");
            Assert.That(RiderRelocation.CanSteer(3f, 0f, 11.5f), Is.False, "past 3 + 8");
            Assert.That(RiderRelocation.CanSteer(3f, 2f, -0.4f), Is.True, "level, a hair up");
            Assert.That(RiderRelocation.CanSteer(3f, 2f, -0.6f), Is.False, "uphill");
            Assert.That(RiderRelocation.CanSteer(-5f, 0f, 8f), Is.True, "no slide still steers 8 m");
            Assert.That(RiderRelocation.CanSteer(-5f, 0f, 8.1f), Is.False);
            Assert.That(RiderRelocation.CanSteer(3f, float.NaN, 1f), Is.False);
            Assert.That(RiderRelocation.CanSteer(float.NaN, 0f, 1f), Is.True, "an unknown length reads as none");
        }

        [Test]
        public void SlideVelocity_TracksTheCurve_AndIsCapped()
        {
            // A 0.9 s tumble steered 16 m aside and down: the body reaches the end, never above the cap
            const float Dt = 1f / 60f;
            const float Seconds = 0.9f;
            float toX = -6f, toZ = 14.83f;   // 16 m away
            float x = 0f, z = 0f, t = 0f;
            float fastest = 0f;
            while (t < Seconds - 1e-4f)
            {
                float next = Math.Min(1f, (t + Dt) / Seconds);
                RiderRelocation.SlideVelocity(0f, 0f, toX, toZ, WipeoutRules.SlideCovered(next), x, z, Dt,
                    out float vx, out float vz);
                float speed = MathF.Sqrt(vx * vx + vz * vz);
                fastest = Math.Max(fastest, speed);
                Assert.That(vz, Is.GreaterThanOrEqualTo(0f), "never uphill");
                x += vx * Dt;
                z += vz * Dt;
                t += Dt;
            }
            Assert.That(fastest, Is.LessThanOrEqualTo(WipeoutRules.MaxSlideSpeed + 1e-3f));
            Assert.That(MathF.Sqrt((x - toX) * (x - toX) + (z - toZ) * (z - toZ)), Is.LessThan(0.05f), "reached the end");

            // A short slide follows the shaped curve exactly
            float covered = WipeoutRules.SlideCovered(0.5f);
            RiderRelocation.SlideVelocity(0f, 0f, 0f, 2f, covered, 0f, 0f, 0.1f, out float sx, out float sz);
            Assert.That(sx, Is.EqualTo(0f).Within(1e-5f));
            Assert.That(sz, Is.EqualTo(2f * covered / 0.1f).Within(1e-4f));

            // A body knocked off the curve is pulled back to it
            RiderRelocation.SlideVelocity(0f, 0f, 0f, 2f, covered, 0.5f, 0f, 0.1f, out float bx, out float _);
            Assert.That(bx, Is.LessThan(0f));
        }

        [Test]
        public void SlideVelocity_ZeroStep_IsZero()
        {
            RiderRelocation.SlideVelocity(0f, 0f, 5f, 5f, 0.5f, 0f, 0f, 0f, out float vx, out float vz);
            Assert.That(vx, Is.EqualTo(0f));
            Assert.That(vz, Is.EqualTo(0f));
            RiderRelocation.SlideVelocity(0f, 0f, 5f, 5f, 0.5f, 0f, 0f, float.NaN, out vx, out vz);
            Assert.That(vx, Is.EqualTo(0f));
            Assert.That(vz, Is.EqualTo(0f));
            RiderRelocation.SlideVelocity(0f, 0f, 5f, 5f, 0.5f, float.NaN, 0f, 0.1f, out vx, out vz);
            Assert.That(vx, Is.EqualTo(0f), "a NaN position gives no push");
            Assert.That(vz, Is.EqualTo(0f));
        }
    }
}
