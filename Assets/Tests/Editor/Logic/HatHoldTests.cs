using System;
using NUnit.Framework;
using Shredsquatch.Art;
using Shredsquatch.Player;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>The hand that keeps a tall hat on: when it goes up, when it lets go, and where it takes hold.</summary>
    [TestFixture]
    public class HatHoldTests
    {
        private const float Dt = 1f / 60f;

        private static void Run(ref HatHold hold, bool free, float kmh, float seconds)
        {
            for (float t = 0f; t < seconds; t += Dt) hold.Step(free, kmh, Dt);
        }

        [Test]
        public void ItGoesUpAtSpeed_AndDownOnlyWellBelowThat()
        {
            var hold = new HatHold();
            Run(ref hold, true, HatHold.HoldKmh - 1f, 2f);
            Assert.AreEqual(0f, hold.Weight);
            Run(ref hold, true, HatHold.HoldKmh + 1f, 1f);
            Assert.AreEqual(1f, hold.Weight);

            // About the limit it stays where it is
            for (int i = 0; i < 20; i++)
            {
                Run(ref hold, true, HatHold.HoldKmh - 6f + 8f * (i & 1), 0.1f);
                Assert.AreEqual(1f, hold.Weight);
            }
            Run(ref hold, true, HatHold.LetGoKmh - 1f, 1f);
            Assert.AreEqual(0f, hold.Weight);
            Run(ref hold, true, HatHold.HoldKmh - 1f, 1f);
            Assert.AreEqual(0f, hold.Weight);
        }

        [Test]
        public void ItMovesSmoothly_AtAnyFrameRate()
        {
            foreach (int fps in new[] { 20, 60, 240 })
            {
                var hold = new HatHold();
                float last = 0f, most = 0f;
                for (int i = 0; i < fps; i++)
                {
                    hold.Step(true, 100f, 1f / fps);
                    Assert.GreaterOrEqual(hold.Weight, last);
                    most = Math.Max(most, (hold.Weight - last) * fps);
                    last = hold.Weight;
                }
                Assert.AreEqual(1f, last);
                Assert.Less(most, 6f, "no jump at " + fps);
            }
        }

        [Test]
        public void AHandThatIsWanted_LetsGo()
        {
            var hold = new HatHold();
            Run(ref hold, true, 120f, 1f);
            Run(ref hold, false, 120f, 1f);
            Assert.AreEqual(0f, hold.Weight);
            Assert.IsFalse(hold.Holding);

            Run(ref hold, true, 120f, 1f);
            hold.Reset();
            Assert.AreEqual(0f, hold.Weight);

            // No time moves nothing
            hold.Step(true, 120f, 0f);
            Assert.AreEqual(0f, hold.Weight);
        }

        [Test]
        public void TheGrip_IsOutsideTheHead_AndNeverFurtherThanTheArmGoes()
        {
            var shoulder = new Vec3(-RiderProportions.ShoulderHalfWidth, RiderProportions.ShoulderHeight, 0f);
            for (float yaw = -80f; yaw <= 80f; yaw += 10f)
            {
                Vec3 grip = HatHold.Grip(yaw);
                float across = MathF.Sqrt(grip.X * grip.X + grip.Z * grip.Z);
                Assert.That(across, Is.InRange(0.19f, 0.24f), "at the brim's edge at " + yaw);

                // In the torso's space: at his left whichever way he looks
                float a = yaw * MathF.PI / 180f;
                var hand = new Vec3(grip.X * MathF.Cos(a) + grip.Z * MathF.Sin(a), 0.68f + grip.Y, grip.Z * MathF.Cos(a) - grip.X * MathF.Sin(a));
                Assert.Less(hand.X, -0.1f, "at his left at " + yaw);
                Assert.Less((hand - shoulder).Length, 0.55f, "within reach at " + yaw);
            }
        }

        [Test]
        public void OnItsWay_TheHandGoesRoundTheFace()
        {
            var hold = new HatHold();
            Vec3 from = new Vec3(-0.3f, 0.1f, 0.3f), brim = new Vec3(-0.18f, 0.75f, 0.1f);
            Assert.AreEqual(0f, (hold.Between(from, brim) - from).Length, 1e-5f);
            float furthest = 0f;
            for (int i = 0; i < 60; i++)
            {
                hold.Step(true, 100f, Dt);
                furthest = Math.Min(furthest, hold.Between(from, brim).X);
            }
            Assert.Less(furthest, -0.31f, "out to the side first");
            Assert.AreEqual(0f, (hold.Between(from, brim) - brim).Length, 1e-5f);
        }
    }
}
