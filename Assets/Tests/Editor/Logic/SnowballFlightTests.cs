using System;
using NUnit.Framework;
using Shredsquatch.Art;
using Shredsquatch.Modes;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>The snowballs ahead of the avalanche: they overtake the rider on both sides, now and then one meets them, and none is left over.</summary>
    [TestFixture]
    public class SnowballFlightTests
    {
        private const float Frame = 1f / 60f, Pace = 24f, Fall = 0.3f;

        private static float Snow(float x, float z) => -Fall * z;

        private static SnowballFlight New(int seed = 5) => new SnowballFlight(seed) { Ground = Snow };

        private static void Ride(SnowballFlight flight, float seconds, float rate, int most, Action<Vec3> each)
        {
            float z = 0f;
            for (float t = 0f; t < seconds; t += Frame)
            {
                z += Pace * Frame;
                var rider = new Vec3(3f, Snow(3f, z), z);
                flight.Step(Frame, rider, new Vec3(0f, -Fall * Pace, Pace), rate, most);
                each(rider);
            }
        }

        [Test]
        public void TheyOvertakeTheRider_OnBothSides()
        {
            SnowballFlight flight = New();
            var ahead = new bool[flight.Count];
            int left = 0, right = 0, met = 0, bounced = 0;
            Ride(flight, 40f, FrontWeather.MostBalls, SnowballFlight.Most, rider =>
            {
                for (int i = 0; i < flight.Count; i++)
                {
                    ref readonly FlyingSnowball b = ref flight[i];
                    if (b.News == SnowballNews.Thudded) met++;
                    if (b.News == SnowballNews.Bounced) bounced++;
                    if (!b.Alive) { ahead[i] = false; continue; }
                    Assert.Greater(b.Velocity.Z, Pace, "each is faster than the rider");
                    Assert.GreaterOrEqual(b.At.Y, Snow(b.At.X, b.At.Z), "and none goes through the snow");
                    Assert.IsFalse(float.IsNaN(b.At.X + b.At.Y + b.At.Z + b.Angle));
                    bool now = b.At.Z > rider.Z;
                    if (now && !ahead[i])
                    {
                        if (b.At.X < rider.X) left++;
                        else right++;
                    }
                    ahead[i] = now;
                }
            });
            Assert.Greater(left, 40);
            Assert.Greater(right, 40);
            Assert.Greater(bounced, 100);
            Assert.That(met, Is.InRange(4, 60), "some break on the rider, most go by");
        }

        [Test]
        public void NeverMoreThanAskedFor_AndNoneOnceItIsFar()
        {
            foreach (int most in new[] { SnowballFlight.LightMost, SnowballFlight.Most })
            {
                SnowballFlight flight = New();
                int highest = 0;
                Ride(flight, 20f, 30f, most, _ =>
                {
                    int alive = 0;
                    for (int i = 0; i < flight.Count; i++) if (flight[i].Alive) alive++;
                    Assert.AreEqual(alive, flight.Alive);
                    highest = Math.Max(highest, alive);
                });
                Assert.AreEqual(most, highest);
                Ride(flight, SnowballFlight.LongestLife + 1f, 0f, most, _ => { });
                Assert.AreEqual(0, flight.Alive);
            }
        }

        [Test]
        public void TheSameSeed_ThrowsTheSame()
        {
            SnowballFlight a = New(9), b = New(9), other = New(10);
            Ride(a, 5f, 5f, 24, _ => { });
            Ride(b, 5f, 5f, 24, _ => { });
            Ride(other, 5f, 5f, 24, _ => { });
            bool differs = false;
            for (int i = 0; i < a.Count; i++)
            {
                Assert.AreEqual(a[i].At.X, b[i].At.X);
                differs |= a[i].At.X != other[i].At.X;
            }
            Assert.IsTrue(differs);
        }

        [Test]
        public void TheWorldMoves_AndTheyWithIt_AndClearTakesAll()
        {
            SnowballFlight flight = New();
            Ride(flight, 3f, 6f, 24, _ => { });
            Assert.Greater(flight.Alive, 0);
            var before = new Vec3[flight.Count];
            for (int i = 0; i < before.Length; i++) before[i] = flight[i].At;
            flight.Shift(0f, 100f, -2000f);
            for (int i = 0; i < before.Length; i++)
            {
                if (flight[i].Alive) Assert.AreEqual(before[i].Z - 2000f, flight[i].At.Z, 0.01f);
            }
            flight.Clear();
            Assert.AreEqual(0, flight.Alive);
        }
    }
}
