using System;
using NUnit.Framework;
using Shredsquatch.Player;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>The bike in a wipeout: off to the side the rider does not roll to, over on its side, still, and back under the rider.</summary>
    [TestFixture]
    public class BikeThrowTests
    {
        private const float Tumble = 1.2f;

        private static double Off(BikeThrowPlace p) => Math.Sqrt(p.X * p.X + p.Y * p.Y + p.Z * p.Z);

        [Test]
        public void ItStartsAndEnds_UnderTheRider([Values(-1, 0, 1)] int side)
        {
            BikeThrowPlace none = BikeThrow.At(WipeoutPhase.None, 0.5f, side, Tumble);
            Assert.AreEqual(0f, none.Away);
            Assert.AreEqual(0.0, Off(none));
            Assert.AreEqual(0.0, Off(BikeThrow.At(WipeoutPhase.Tumble, 0f, side, Tumble)), 1e-4);

            BikeThrowPlace back = BikeThrow.At(WipeoutPhase.GetUp, 1f, side, Tumble);
            Assert.AreEqual(0.0, Off(back), 1e-3);
            Assert.AreEqual(0f, back.Roll, 1e-2f);
            Assert.AreEqual(0f, back.Yaw, 1e-2f);
            Assert.AreEqual(0f, back.Away, 1e-3f);
        }

        [Test]
        public void ItGoesTheOtherWay_AndLiesOnItsSide()
        {
            foreach (int side in new[] { -1, 1 })
            {
                BikeThrowPlace lying = BikeThrow.At(WipeoutPhase.Settle, 0.5f, side, Tumble);
                Assert.Less(lying.X * side, -1f, "clear of the rider");
                Assert.Less(lying.Roll * side, -70f, "on the side it went to");
                Assert.AreEqual(BikeThrow.LyingLift, lying.Y, 1e-4f);
                Assert.Greater(lying.Z, 0f, "down the hill, never up it");
            }
        }

        [Test]
        public void ItNeverSinks_NorJumps_FromOnePhaseToTheNext()
        {
            BikeThrowPlace last = BikeThrow.At(WipeoutPhase.Tumble, 0f, 1, Tumble);
            foreach (WipeoutPhase phase in new[] { WipeoutPhase.Tumble, WipeoutPhase.Settle, WipeoutPhase.GetUp })
            for (float u = 0f; u <= 1f; u += 0.01f)
            {
                BikeThrowPlace now = BikeThrow.At(phase, u, 1, Tumble);
                Assert.GreaterOrEqual(now.Y, 0f, phase + " " + u);
                Assert.Less(Off(now), 2.2, "in the picture");
                Assert.Less(Math.Abs(now.X - last.X) + Math.Abs(now.Y - last.Y) + Math.Abs(now.Z - last.Z), 0.12, phase + " " + u);
                Assert.Less(Math.Abs(now.Roll - last.Roll), 6f, phase + " " + u);
                last = now;
            }
        }

        [Test]
        public void Slipped_TheBikeGoesRoundBesideTheRider_AndBackUnderThem([Values(-1, 1)] int side)
        {
            float spin = side * 720f;
            BikeThrowPlace last = BikeThrow.At(WipeoutPhase.Tumble, 0f, side, Tumble, 0f, spin);
            Assert.AreEqual(0.0, Off(last), 1e-4);
            foreach (WipeoutPhase phase in new[] { WipeoutPhase.Tumble, WipeoutPhase.Settle, WipeoutPhase.GetUp })
            for (float u = 0f; u <= 1f; u += 0.01f)
            {
                BikeThrowPlace now = BikeThrow.At(phase, u, side, Tumble, 0f, spin);
                Assert.GreaterOrEqual(now.Y, 0f, phase + " " + u);
                Assert.Less(Math.Abs(now.X - last.X) + Math.Abs(now.Z - last.Z), 0.15, phase + " " + u);
                Assert.LessOrEqual(Math.Abs(now.Roll), BikeThrow.SlipTip + 1e-3f, "on its skis");
                // Whole turns: from the end of the spin to the settle it faces the same way
                float turn = Math.Abs(now.Yaw - last.Yaw) % 360f;
                Assert.Less(Math.Min(turn, 360f - turn), 25f, phase + " " + u);
                last = now;
            }
            Assert.AreEqual(0.0, Off(last), 0.05);
            Assert.AreEqual(spin, BikeThrow.At(WipeoutPhase.Tumble, 1f, side, Tumble, 0f, spin).Yaw, 0.1f);
        }

        [Test]
        public void NonsenseIn_IsNoNonsenseOut()
        {
            foreach (float u in new[] { float.NaN, -1f, 5f })
            foreach (float seconds in new[] { float.NaN, -1f, 0f, 1000f })
            {
                BikeThrowPlace p = BikeThrow.At(WipeoutPhase.Tumble, u, 1, seconds);
                Assert.IsFalse(double.IsNaN(Off(p)) || double.IsNaN(p.Yaw) || double.IsNaN(p.Roll));
                Assert.Less(Math.Abs(p.Yaw), 720f);
            }
        }

        [Test]
        public void IntoTheWater_TheBikeGoesDownWithTheRider_AndIsNotThrown()
        {
            for (float u = 0.3f; u <= 1f; u += 0.05f)
            {
                BikeThrowPlace p = BikeThrow.At(WipeoutPhase.Tumble, u, 0, 1.9f, 1.05f);
                Assert.Less(p.Y, -0.5f, "in the water at " + u);
                Assert.AreEqual(0f, p.Yaw);
                Assert.LessOrEqual(System.Math.Abs(p.X), 0.5f);
                Assert.LessOrEqual(System.Math.Abs(p.Roll), 15f);
            }
        }
    }
}
