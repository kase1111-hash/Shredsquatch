using System;
using NUnit.Framework;
using Shredsquatch.Core;
using Shredsquatch.Player;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// Easy's grazes (AirMercy): whatever a trick runs into, in the air or within half a second of
    /// landing, is no wipeout; over the snow it is; and a rider in the air goes on past what they hit.
    /// </summary>
    [TestFixture]
    public class AirMercyTests
    {
        [Test]
        public void OnlyEasy_IsMerciful()
        {
            Assert.That(Difficulties.TricksCannotWreck(Difficulty.Easy), Is.True);
            Assert.That(Difficulties.TricksCannotWreck(Difficulty.Normal), Is.False);
            var mercy = new AirMercy();
            mercy.InTrick(1f);
            Assert.That(mercy.Grazes(false, true, 1f), Is.False, "in the air, but not on Easy");
            Assert.That(mercy.Grazes(true, true, 1f), Is.True);
        }

        [Test]
        public void InTheAir_AndHalfASecondAfter()
        {
            var mercy = new AirMercy();
            Assert.That(mercy.Grazes(true, false, 0f), Is.False, "riding, with no trick behind them");
            mercy.InTrick(10f);
            Assert.That(mercy.Grazes(true, false, 10.45f), Is.True, "just landed");

            var late = new AirMercy();
            late.InTrick(10f);
            Assert.That(late.Grazes(true, false, 10.55f), Is.False, "riding on over the snow");
        }

        [Test]
        public void ATouchThatGoesOn_StaysAGraze_AndANewOneDoesNot()
        {
            var mercy = new AirMercy();
            mercy.InTrick(5f);
            for (float t = 5f; t < 8f; t += 1f / 30f) Assert.That(mercy.Grazes(true, false, t), Is.True, "still against it at " + t);
            Assert.That(mercy.Grazes(true, false, 8.3f), Is.False, "the next tree is a new one");
        }

        [Test]
        public void ANewRun_ForgetsTheAir()
        {
            var mercy = new AirMercy();
            mercy.InTrick(5f);
            mercy.Grazes(true, true, 5f);
            mercy.Clear();
            Assert.That(mercy.Grazes(true, false, 5.05f), Is.False);
        }

        [Test]
        public void Past_GoesRoundIt_AndKeepsTheRest()
        {
            // Straight down the hill (+z) into a trunk dead ahead
            float vx = 0f, vz = 20f;
            AirMercy.Past(ref vx, ref vz, 0f, -1f);
            Assert.That(vx, Is.EqualTo(AirMercy.PastSpeed).Within(1e-4f), "sideways, or the rider would hang on it");
            Assert.That(vz, Is.EqualTo(20f).Within(1e-4f));

            // Already leaning to the left of it
            vx = -1f;
            vz = 20f;
            AirMercy.Past(ref vx, ref vz, 0f, -2f);
            Assert.That(vx, Is.EqualTo(-AirMercy.PastSpeed).Within(1e-4f), "on the side they already go to");

            // Fast enough along it
            vx = 9f;
            vz = 10f;
            AirMercy.Past(ref vx, ref vz, 0f, -1f);
            Assert.That(vx, Is.EqualTo(9f));

            // Going away from it, or no way to tell
            vx = 0f;
            vz = 20f;
            AirMercy.Past(ref vx, ref vz, 0f, 1f);
            AirMercy.Past(ref vx, ref vz, 0f, 0f);
            Assert.That(vx, Is.EqualTo(0f));
            Assert.That(vz, Is.EqualTo(20f));
        }

        [Test]
        public void AFlightIntoATrunk_GetsPastIt([Values(0f, 0.05f, -0.2f, 0.4f)] float offset, [Values(8f, 20f, 35f)] float speed)
        {
            // The body slides round the trunk as the controller does: pushed out along the way from its middle
            const float reach = 0.8f, dt = 1f / 60f;
            float x = offset, z = -2f, vx = 0f, vz = speed;
            float t = 0f;
            for (; t < 1f && z < reach; t += dt)
            {
                x += vx * dt;
                z += vz * dt;
                float d = (float)Math.Sqrt(x * x + z * z);
                if (d >= reach) continue;
                AirMercy.Past(ref vx, ref vz, x, z);
                float out_ = reach / Math.Max(d, 1e-3f);
                x *= out_;
                z *= out_;
            }
            Assert.That(z, Is.GreaterThanOrEqualTo(reach), "past it");
            Assert.That(t, Is.LessThan(0.75f), "within one hop's air");
        }
    }
}
