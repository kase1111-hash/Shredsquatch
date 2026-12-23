using NUnit.Framework;
using Shredsquatch.Core;
using Shredsquatch.Player;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>A snow belt's push: up to three quarters of the highest speed, never slower, never against the rider's will.</summary>
    [TestFixture]
    public class SnowBeltRulesTests
    {
        private const float Dt = 1f / 60f, Slope = 11f, Pull = 15f;

        // A ride straight down a belt by the board's own rules: the seconds and metres to a speed (km/h)
        private static (float Seconds, float Metres, float Kmh) Ride(float fromKmh, float toKmh, float topKmh, float headingOff = 0f, bool easy = false, float most = 32f, bool brake = false)
        {
            float v = fromKmh / 3.6f, metres = 0f, t = 0f;
            float share = brake ? 0f : SnowBeltRules.Share(headingOff, easy);
            for (; t < 20f && metres < most && v * 3.6f < toKmh - 0.05f; t += Dt)
            {
                float after = BoardSpeed.Step(v, Slope, Pull, false, 1.5f, brake, 0.5f, false, topKmh / 3.6f, 1f, Dt, 1f);
                v = SnowBeltRules.Speed(v, after, topKmh, share, t, Dt);
                metres += v * Dt;
            }
            return (t, metres, v * 3.6f);
        }

        [Test]
        public void FromRest_ABeltBringsARiderToThreeQuartersOfTopSpeed_BeforeItEnds()
        {
            Assert.That(SnowBeltRules.TargetKmh(Constants.Speed.TuckMax), Is.EqualTo(90f).Within(0.01f));
            var ride = Ride(0f, 90f, Constants.Speed.TuckMax);
            TestContext.WriteLine("From rest: " + ride);
            Assert.That(ride.Kmh, Is.EqualTo(90f).Within(0.2f));
            Assert.That(ride.Metres, Is.LessThan(30f));
            Assert.That(ride.Seconds, Is.InRange(1.8f, 2.6f), "a push, not a shot from a gun");

            // Back on the board after a crash
            var again = Ride(Constants.Speed.CrashRestart, 90f, Constants.Speed.TuckMax);
            Assert.That(again.Metres, Is.LessThan(26f));
        }

        [Test]
        public void ATopSpeedThatIsRaised_DoesNotRaiseIt_AndALoadBehindLowersIt()
        {
            Assert.That(SnowBeltRules.TargetKmh(180f), Is.EqualTo(90f).Within(0.01f));
            Assert.That(SnowBeltRules.TargetKmh(108f), Is.EqualTo(81f).Within(0.01f));
            Assert.That(Ride(0f, 200f, 108f).Kmh, Is.InRange(80.5f, 81.5f), "with the sled behind");
            Assert.That(SnowBeltRules.TargetKmh(float.NaN), Is.Zero);
        }

        [Test]
        public void NobodyIsEverSlowed()
        {
            for (float kmh = 0f; kmh <= 150f; kmh += 5f)
            {
                foreach (float off in new[] { 0f, 40f, 59f, 90f, 180f })
                {
                    float after = kmh / 3.6f;
                    Assert.That(SnowBeltRules.Speed(after, after, 120f, SnowBeltRules.Share(off), 1f, Dt), Is.GreaterThanOrEqualTo(after));
                }
                if (kmh >= 90f) Assert.That(SnowBeltRules.Speed(kmh / 3.6f, kmh / 3.6f, 120f, 1f, 1f, Dt), Is.EqualTo(kmh / 3.6f), "past its speed it does nothing");
            }
        }

        [Test]
        public void TheBrakeStillBrakes_AndABoardAcrossTheBeltIsLeftAlone()
        {
            Assert.That(Ride(60f, 90f, 120f, brake: true).Kmh, Is.LessThan(60f));
            Assert.That(SnowBeltRules.Share(0f), Is.EqualTo(1f));
            Assert.That(SnowBeltRules.Share(-35f), Is.EqualTo(1f));
            Assert.That(SnowBeltRules.Share(47.5f), Is.EqualTo(0.5f).Within(1e-4f));
            Assert.That(SnowBeltRules.Share(60f), Is.Zero);
            Assert.That(SnowBeltRules.Share(-179f), Is.Zero);
            Assert.That(SnowBeltRules.Share(55f, true), Is.GreaterThan(SnowBeltRules.Share(55f)), "Easy is less strict");
        }

        [Test]
        public void ThePush_ComesInSoftly()
        {
            float first = SnowBeltRules.Speed(5f, 5f, 120f, 1f, 0f, Dt), later = SnowBeltRules.Speed(5f, 5f, 120f, 1f, SnowBeltRules.EaseIn, Dt);
            Assert.That(first, Is.EqualTo(5f));
            Assert.That(later - 5f, Is.EqualTo(SnowBeltRules.Push * Dt).Within(1e-4f));
        }

        [Test]
        public void ABoardNobodySteers_ComesRoundToTheBelt_AndASteeredOneDoesNot()
        {
            float heading = -30f;
            for (float t = 0f; t < 0.7f; t += Dt) heading += SnowBeltRules.Turn(heading, 0f, 0f, false, 1f, Dt);
            Assert.That(heading, Is.EqualTo(0f).Within(0.01f));
            Assert.That(SnowBeltRules.Turn(350f, 0f, 0f, false, 1f, Dt), Is.EqualTo(0.75f).Within(1e-3f), "the short way round");
            Assert.That(SnowBeltRules.Turn(20f, 0f, 0.3f, false, 1f, Dt), Is.Zero);
            Assert.That(SnowBeltRules.Turn(20f, 0f, 0f, true, 1f, Dt), Is.Zero);
            Assert.That(SnowBeltRules.Turn(80f, 0f, 0f, false, SnowBeltRules.Share(80f), Dt), Is.Zero);
        }
    }
}
