using System;
using NUnit.Framework;
using Shredsquatch.Art;
using Shredsquatch.Player;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// The weight on a hat: it bobs on a landing and leans out of a carve by as much as can be seen from
    /// behind, the same at any frame rate, and nothing a frame or the world can do throws it off.
    /// </summary>
    [TestFixture]
    public class HatSpringTests
    {
        private const float Reach = 0.06f;

        private static HatSpring Pom() => new HatSpring(2.5f, 0.18f, 0.9f, 1.6f, Reach);

        private static bool Finite(Vec3 v) => !float.IsNaN(v.X + v.Y + v.Z) && !float.IsInfinity(v.X + v.Y + v.Z);

        // The swing at a time after coming down at 5 m/s and stopping at 1 s, going 12 m/s across the slope
        private static Vec3 AfterLanding(int fps, float seconds, float shift = 0f)
        {
            HatSpring spring = Pom();
            int frames = (int)MathF.Round((1f + seconds) * fps);
            for (int i = 0; i <= frames; i++)
            {
                float t = (float)i / fps;
                spring.Step(new Vec3(12f * t + (t > 0.5f ? shift : 0f), t < 1f ? 5f * (1f - t) : 0f, 0f), 1f / fps);
            }
            return spring.Swing;
        }

        [Test]
        public void Landing_BobsTheSameAtEveryFrameRate()
        {
            foreach (float seconds in new[] { 0.1f, 0.2f, 0.3f, 0.4f, 0.6f })
            {
                float expected = AfterLanding(240, seconds).Y;
                foreach (int fps in new[] { 10, 20, 30, 60, 120, 240 })
                {
                    Assert.AreEqual(expected, AfterLanding(fps, seconds).Y, 0.15f * Reach, fps + " fps after " + seconds + " s");
                }
            }
        }

        [Test]
        public void Landing_GoesDownThenUpAndDiesAway()
        {
            Assert.Less(AfterLanding(60, 0.1f).Y, -0.025f, "down into the hat");
            Assert.Greater(AfterLanding(60, 0.3f).Y, 0.015f, "and up again");
            Assert.Less(AfterLanding(60, 2f).Length, 0.004f, "still after two seconds");
        }

        [Test]
        public void Carving_LeansItOutOfTheTurn()
        {
            // Steady circles of 12 m at 11 m/s: 10 m/s2 towards the middle
            foreach (int fps in new[] { 30, 60, 144 })
            {
                HatSpring spring = Pom();
                float angle = 0f;
                for (int i = 0; i < fps * 3; i++)
                {
                    angle = i * (11f / 12f) / fps;
                    spring.Step(new Vec3(MathF.Cos(angle) * 12f, 0f, MathF.Sin(angle) * 12f), 1f / fps);
                }
                float outward = Vec3.Dot(spring.Swing, new Vec3(MathF.Cos(angle), 0f, MathF.Sin(angle)));
                Assert.That(outward, Is.InRange(0.02f, 0.045f), fps + " fps");
            }
        }

        [Test]
        public void SteadyGoing_MovesNothing()
        {
            HatSpring spring = Pom();
            for (int i = 0; i < 240; i++) spring.Step(new Vec3(0f, -0.1f * i, 0.4f * i), 1f / 60f);
            Assert.Less(spring.Swing.Length, 1e-3f);
            Assert.AreEqual(24f, spring.AnchorSpeed.Z, 0.05f);
        }

        [Test]
        public void WorldShift_ChangesNothing()
        {
            foreach (float seconds in new[] { 0.1f, 0.3f })
            {
                Vec3 plain = AfterLanding(60, seconds), shifted = AfterLanding(60, seconds, -4096f);
                Assert.Less((plain - shifted).Length, 0.004f, "after " + seconds + " s");
            }
        }

        [Test]
        public void Reset_ForgetsWhereItWas()
        {
            HatSpring spring = Pom();
            for (int i = 0; i < 30; i++) spring.Step(new Vec3(0f, i * 0.3f, 0f), 1f / 60f);
            spring.Knock(new Vec3(1f, 0f, 0f));
            spring.Reset();
            Assert.AreEqual(0f, spring.Swing.Length);

            // Set down two metres off: no knock, although that is no teleport
            for (int i = 0; i < 10; i++) spring.Step(new Vec3(2f, 9f, 0f), 1f / 60f);
            Assert.AreEqual(0f, spring.Swing.Length);
        }

        [Test]
        public void OddFrames_DoNoHarm()
        {
            HatSpring spring = Pom();
            spring.Step(Vec3.Zero, 1f / 60f);
            spring.Step(new Vec3(0f, 0.1f, 0f), 1f / 60f);
            Vec3 before = spring.Swing;
            spring.Step(new Vec3(5f, 5f, 5f), 0f);
            Assert.AreEqual(before, spring.Swing, "no time, no movement");
            spring.Step(new Vec3(5f, 5f, 5f), float.NaN);
            Assert.AreEqual(before, spring.Swing);

            foreach (float dt in new[] { 1e-5f, 2f, 1e-5f, 0.5f, 30f, 1f / 60f })
            {
                spring.Step(new Vec3(dt, 3f - dt, 1f), dt);
                Assert.IsTrue(Finite(spring.Swing), dt + " s");
                Assert.Less(spring.Swing.Length, Reach);
            }
        }

        [Test]
        public void Knocks_NeverSwingItPastItsReach()
        {
            HatSpring spring = Pom();
            var random = new ArtRandom(3);
            for (int i = 0; i < 2000; i++)
            {
                spring.Knock(new Vec3(random.Range(-90f, 90f), random.Range(-90f, 90f), random.Range(-90f, 90f)));
                spring.Step(new Vec3(random.Range(-4f, 4f), 0f, 0f), 1f / 60f);
                Assert.Less(spring.Swing.Length, Reach);
            }
        }

        [Test]
        public void AFrame_AllocatesNothing()
        {
            HatSpring spring = Pom();
            float sum = 0f;
            void Frames()
            {
                for (int i = 0; i < 1000; i++)
                {
                    spring.Step(new Vec3(i * 0.1f, i % 7, 0f), 1f / 60f);
                    HatSwing.Pom(spring.Swing, out Vec3 move, out _, out _, out _);
                    HatSwing.Ties(HatSwing.Hang(spring.AnchorSpeed), out float pitch, out _);
                    sum += move.X + pitch;
                }
            }
            Frames();
            long before = GC.GetAllocatedBytesForCurrentThread();
            Frames();
            long used = GC.GetAllocatedBytesForCurrentThread() - before;
            Assert.AreEqual(0L, used);
            Assert.IsFalse(float.IsNaN(sum));
        }

        [Test]
        public void Pom_LeansTheWayItSwings_AndStaysOnTheHat()
        {
            HatSwing.Pom(Vec3.Zero, out Vec3 move, out float pitch, out float roll, out float tall);
            Assert.AreEqual(Vec3.Zero, move);
            Assert.AreEqual(0f, pitch);
            Assert.AreEqual(0f, roll);
            Assert.AreEqual(1f, tall);

            HatSwing.Pom(new Vec3(0.04f, 0f, 0.03f), out move, out pitch, out roll, out _);
            Assert.Less(roll, -5f, "over to the right");
            Assert.Greater(pitch, 5f, "over to the front");
            Assert.Less(move.Y, 0f, "down as it leans over");
            Assert.Greater(move.Y, -0.025f);

            HatSwing.Pom(new Vec3(0f, -Reach, 0f), out move, out _, out _, out tall);
            Assert.That(move.Y, Is.InRange(-0.025f, -0.01f), "pressed into the hat, not through it");
            Assert.Less(tall, 0.85f, "squashed");
            HatSwing.Pom(new Vec3(0f, Reach, 0f), out move, out _, out _, out tall);
            Assert.That(move.Y, Is.InRange(0.02f, 0.03f), "up, but still on the hat");
            Assert.Greater(tall, 1.15f, "stretched");
        }

        [Test]
        public void Braids_HangDownAndStreamBack()
        {
            HatSwing.Ties(HatSwing.Hang(Vec3.Zero), out float pitch, out float roll);
            Assert.AreEqual(0f, pitch, 1e-3f);
            Assert.AreEqual(0f, roll, 1e-3f);

            float last = 0f;
            foreach (float speed in new[] { 5f, 10f, 20f, 40f })
            {
                HatSwing.Ties(HatSwing.Hang(new Vec3(0f, 0f, speed)), out pitch, out roll);
                Assert.Greater(pitch, last, "further back at " + speed + " m/s");
                Assert.LessOrEqual(pitch, HatSwing.TiesBack);
                Assert.AreEqual(0f, roll, 1e-3f);
                last = pitch;
            }

            // However the head is held, they never swing through it
            var random = new ArtRandom(9);
            for (int i = 0; i < 500; i++)
            {
                HatSwing.Ties(new Vec3(random.Range(-2f, 2f), random.Range(-2f, 2f), random.Range(-2f, 2f)), out pitch, out roll);
                Assert.That(pitch, Is.InRange(-HatSwing.TiesForward, HatSwing.TiesBack));
                Assert.That(roll, Is.InRange(-HatSwing.TiesAside, HatSwing.TiesAside));
            }
        }
    }
}
