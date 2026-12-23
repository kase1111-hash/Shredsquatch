using System;
using NUnit.Framework;
using Shredsquatch.Art;
using Shredsquatch.Wildlife;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// The rabbit's body as it is posed: its feet never go under the snow, its ears never through
    /// its head, it sits up tall and hops high, its feet land forepaws first and leave prints on
    /// the snow, its dive ends under the snow, and no input breaks it.
    /// </summary>
    [TestFixture]
    public class RabbitPoseTests
    {
        private static readonly ArtModel[] Body = RabbitArt.BuildBody();

        private static void Extent(RabbitPose pose, int bone, out float low, out float high)
        {
            low = float.MaxValue;
            high = float.MinValue;
            Vec3 at = pose.Position[bone], up = pose.Axis[bone], front = pose.Front[bone], right = Vec3.Cross(up, front);
            foreach (ArtPart part in Body[bone].Parts)
            {
                for (int i = 0; i < part.Vertices.Count; i++)
                {
                    Vec3 v = part.Vertices[i];
                    float y = at.Y + right.Y * v.X + up.Y * v.Y + front.Y * v.Z;
                    low = Math.Min(low, y);
                    high = Math.Max(high, y);
                }
            }
        }

        private static void Extent(RabbitPose pose, out float low, out float high)
        {
            low = float.MaxValue;
            high = float.MinValue;
            for (int bone = 0; bone < RabbitRig.BoneCount; bone++)
            {
                Extent(pose, bone, out float l, out float h);
                low = Math.Min(low, l);
                high = Math.Max(high, h);
            }
        }

        private static void AssertSound(RabbitPose pose, string when)
        {
            for (int bone = 0; bone < RabbitRig.BoneCount; bone++)
            {
                Vec3 p = pose.Position[bone], a = pose.Axis[bone], f = pose.Front[bone];
                string where = when + ", " + (RabbitBone)bone;
                Assert.That(p.X + p.Y + p.Z, Is.InRange(-6f, 6f), where);
                Assert.AreEqual(1f, a.Length, 0.01f, where + " axis");
                Assert.AreEqual(1f, f.Length, 0.01f, where + " front");
                Assert.AreEqual(0f, Vec3.Dot(a, f), 0.01f, where + " square");
            }
            for (int ear = 0; ear < 2; ear++) Assert.That(pose.EarBack(ear), Is.InRange(-20.01f, 88.01f), when + ", ear " + ear);
        }

        [Test]
        public void NothingOfItGoesUnderTheSnow_HoweverItMoves()
        {
            foreach (float speed in new[] { 0f, 1f, 5f, 14f, 25f, 40f, 58f })
            {
                foreach (float lean in new[] { -1f, 0f, 0.5f, 1f })
                {
                    foreach (int fps in new[] { 30, 60, 120 })
                    {
                        var pose = new RabbitPose();
                        var motion = new RabbitMotion { Speed = speed, Lean = lean };
                        for (int i = 0; i < 3 * fps; i++)
                        {
                            pose.Step(1f / fps, motion);
                            if (pose.HopStarted && i % 3 == 0) pose.Binky(i % 2 == 0 ? 1f : -1f);
                            string when = speed + " m/s, lean " + lean + ", frame " + i;
                            AssertSound(pose, when);
                            Extent(pose, out float low, out _);

                            // A centimetre or two of snow hides a leaning flank
                            Assert.Greater(low, -0.03f, when);
                        }
                    }
                }
            }
        }

        [Test]
        public void Sitting_ItIsALoafOnTheSnow_AndAlert_ItStandsTallWithItsEarsUp()
        {
            var pose = new RabbitPose();
            pose.Step(1f / 60f, default);
            Extent(pose, out float low, out float sitting);
            Assert.AreEqual(0f, low, 0.02f, "on the snow");
            Assert.That(pose.EarBack(0), Is.InRange(30f, 60f), "ears half back");

            for (int i = 0; i < 60; i++) pose.Step(1f / 60f, new RabbitMotion { Alert = 1f });
            Extent(pose, out low, out float alert);
            Assert.AreEqual(0f, low, 0.02f, "still on the snow");
            Assert.AreEqual(RabbitRig.Height, alert, 0.06f, "as tall as it is said to be");
            Assert.Greater(alert, sitting + 0.15f);
            Assert.That(pose.EarBack(0), Is.InRange(-12f, 12f), "ears straight up");
        }

        [Test]
        public void TheHead_TurnsToWhatItLooksAt()
        {
            foreach (float side in new[] { -1f, 1f })
            {
                var pose = new RabbitPose();
                for (int i = 0; i < 60; i++) pose.Step(1f / 60f, new RabbitMotion { Alert = 1f, LookYaw = 1.2f * side });
                Vec3 nose = pose.Front[(int)RabbitBone.Head];
                Assert.Greater(side * nose.X, 0.8f, "+ is to its right");
            }
        }

        [Test]
        public void EachHop_LandsItsForepawsFirst_ThenItsHindFeetPastThem()
        {
            var pose = new RabbitPose();
            var motion = new RabbitMotion { Speed = 20f };
            int hops = 0, fore = 0, hind = 0;
            float foreZ = 0f, highest = 0f;
            for (int i = 0; i < 600; i++)
            {
                pose.Step(1f / 120f, motion);
                if (pose.HopStarted) hops++;
                Extent(pose, out float low, out _);
                highest = Math.Max(highest, low);
                for (int k = 0; k < pose.FootfallCount; k++)
                {
                    Vec3 at = pose.Footfall(k);
                    Assert.AreEqual(0f, at.Y, "on the snow");
                    Assert.Less(MathF.Abs(at.X), 0.25f);
                    Assert.Less(MathF.Abs(at.Z), 0.5f);
                    if (pose.IsHind(k))
                    {
                        hind++;
                        Assert.Greater(at.Z, foreZ, "the long hind prints fall ahead of the round ones");
                    }
                    else
                    {
                        fore++;
                        foreZ = at.Z;
                    }
                }
            }
            Assert.AreEqual(5f * RabbitRules.HopRate(20f), hops, 1.5f);
            Assert.That(fore, Is.InRange(2 * hops - 2, 2 * hops + 2));
            Assert.That(hind, Is.InRange(2 * hops - 2, 2 * hops + 2));
            Assert.Greater(highest, 0.3f, "clear of the snow, where it can be seen");
        }

        [Test]
        public void NoFootfallIsLost_AtALowFrameRate()
        {
            var pose = new RabbitPose();
            int feet = 0, hops = 0;
            for (int i = 0; i < 200; i++)
            {
                pose.Step(0.1f, new RabbitMotion { Speed = 40f });
                feet += pose.FootfallCount;
                if (pose.HopStarted) hops++;
                Assert.LessOrEqual(pose.FootfallCount, 4);
            }
            Assert.That(feet, Is.InRange(4 * hops - 4, 4 * hops + 4));
        }

        [Test]
        public void ItsEarsFlop_AndNeverMoveAsOne()
        {
            var pose = new RabbitPose();
            var motion = new RabbitMotion { Speed = 20f };
            for (int i = 0; i < 120; i++) pose.Step(1f / 60f, motion);
            float least = 90f, most = -20f, apart = 0f;
            for (int i = 0; i < 120; i++)
            {
                pose.Step(1f / 60f, motion);
                least = Math.Min(least, pose.EarBack(0));
                most = Math.Max(most, pose.EarBack(0));
                apart = Math.Max(apart, MathF.Abs(pose.EarBack(0) - pose.EarBack(1)));
            }
            Assert.Greater(most - least, 25f, "they swing as it hops");
            Assert.Greater(least, 5f, "but hang back while it runs");
            Assert.Greater(apart, 3f);
        }

        [Test]
        public void ABinky_TwistsItInTheAir()
        {
            var pose = new RabbitPose();
            var motion = new RabbitMotion { Speed = 15f };
            float plain = Most(pose, motion, false), twisted = Most(pose, motion, true);
            Assert.Less(plain, 0.1f);
            Assert.Greater(twisted, 0.4f);
        }

        // How far over its body rolls during one hop
        private static float Most(RabbitPose pose, in RabbitMotion motion, bool binky)
        {
            do pose.Step(1f / 120f, motion);
            while (!pose.HopStarted);
            if (binky) pose.Binky(1f);
            float most = 0f;
            do
            {
                pose.Step(1f / 120f, motion);
                most = Math.Max(most, MathF.Abs(pose.Axis[(int)RabbitBone.Body].X));
            }
            while (!pose.HopStarted);
            return most;
        }

        [Test]
        public void ALeap_TakesItOffTheSnowAtOnce_EvenFromSitting()
        {
            var pose = new RabbitPose();
            pose.Step(1f / 60f, default);
            pose.Leap(-1f);
            float highest = 0f;
            for (int i = 0; i < 30; i++)
            {
                pose.Step(1f / 60f, new RabbitMotion { Speed = 10f });
                Extent(pose, out float low, out _);
                highest = Math.Max(highest, low);
            }
            Assert.Greater(highest, 0.25f);
        }

        [Test]
        public void ItsDive_GoesUpOverAndIn_AndEndsAllUnderTheSnow()
        {
            foreach (int warm in new[] { 0, 37, 45, 52 })
            {
                var pose = new RabbitPose();
                var motion = new RabbitMotion { Speed = 20f };
                for (int i = 0; i < warm; i++) pose.Step(1f / 60f, motion);
                int steps = (int)MathF.Round(RabbitRules.DiveSeconds * 60f);
                float top = 0f, high = 0f;
                for (int i = 1; i <= steps; i++)
                {
                    motion.Dive = i / (float)steps;
                    pose.Step(1f / 60f, motion);
                    AssertSound(pose, "dive " + i);
                    Extent(pose, out float low, out high);
                    top = Math.Max(top, low);
                    Assert.AreEqual(0, pose.FootfallCount, "no prints in the air");
                }
                Assert.Greater(top, 0.25f, "a leap first, to be seen");
                Assert.Less(high, 0f, "and nothing of it left above the snow");
                Assert.Less(pose.Front[(int)RabbitBone.Body].Y, -0.8f, "nose down");
            }
        }

        [Test]
        public void OddInput_NeverBreaksThePose()
        {
            float[] odd = { float.NaN, float.PositiveInfinity, float.NegativeInfinity, -1f, 1e20f };
            foreach (float a in odd)
            {
                var pose = new RabbitPose();
                pose.Step(a, default);
                AssertSound(pose, "dt " + a);
                foreach (float b in odd)
                {
                    pose.Step(1f / 60f, new RabbitMotion { Speed = a, Lean = b, Alert = a, LookYaw = b, Dive = 0f, Airborne = true });
                    AssertSound(pose, a + ", " + b);
                    pose.Step(1f / 60f, new RabbitMotion { Speed = b, Lean = a, Alert = b, LookYaw = a, Dive = b });
                    AssertSound(pose, "dive " + b);
                }
                for (int i = 0; i < 20; i++) pose.Step(1f / 60f, new RabbitMotion { Speed = 10f });
                AssertSound(pose, "and it carries on after " + a);
            }
        }
    }
}
