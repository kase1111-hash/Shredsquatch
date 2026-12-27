using System;
using System.Collections.Generic;
using NUnit.Framework;
using Shredsquatch.Art;
using Shredsquatch.Wildlife;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// The animals' procedural poses: square frames and kept lengths whatever they are asked to
    /// do (garbage included), feet flat on the snow standing and nothing deep in it on the move,
    /// a curled fox under 0.3 m with its brush over its nose, a rearing bear over 2 m, a head
    /// that looks no further than its neck reaches, a footfall per foot per stride on the snow
    /// right under that foot at any frame rate, gaits that flow from frame to frame, and the
    /// same poses from the same motions.
    /// </summary>
    [TestFixture]
    public class CritterPoseTests
    {
        private const float Dt = 1f / 60f;

        private static readonly CritterKind[] Kinds = { CritterKind.ElkBull, CritterKind.ElkCow, CritterKind.Bear, CritterKind.Fox, CritterKind.Reindeer, CritterKind.Moose, CritterKind.Dog };

        private static CritterPose Settle(CritterKind kind, CritterMotion motion, float seconds = 3f)
        {
            var pose = new CritterPose(kind);
            Run(pose, motion, seconds);
            return pose;
        }

        private static void Run(CritterPose pose, CritterMotion motion, float seconds)
        {
            int frames = (int)(seconds * 60f + 0.5f);
            for (int i = 0; i < frames; i++) pose.Step(Dt, motion);
        }

        private static CritterMotion Moving(float speed, float turnRate = 0f)
        {
            return new CritterMotion { Speed = speed, TurnRate = turnRate };
        }

        // What an animal can be asked to do: one thing at a time, then everything at once
        private static IEnumerable<CritterMotion> Modes()
        {
            yield return new CritterMotion();
            yield return Moving(1.2f);
            yield return Moving(3.5f, 0.8f);
            yield return Moving(14f, -1.5f);
            yield return Moving(40f);
            yield return new CritterMotion { Graze = 1f, Speed = 0.5f };
            yield return new CritterMotion { Alert = 1f, LookYaw = 1.4f, LookPitch = -0.4f };
            yield return new CritterMotion { LookYaw = -3f, LookPitch = 0.7f, Speed = 8f };
            yield return new CritterMotion { Lie = 1f };
            yield return new CritterMotion { Rear = 1f };
            yield return new CritterMotion { Stumble = 1f, Speed = 8f };
            yield return new CritterMotion { Slide = 1f, Speed = 25f, TurnRate = 0.5f };
            yield return new CritterMotion { Airborne = true, Speed = 12f };
            yield return new CritterMotion { EarsBack = 1f, Stamp = 1f, Alert = 1f, LookYaw = 0.5f };
            yield return new CritterMotion { EarsBack = 1f, Threat = 1f, Speed = 10f };
            yield return new CritterMotion
            {
                Speed = 20f, TurnRate = 3f, LookYaw = 2f, LookPitch = 0.5f, Graze = 1f, Alert = 1f,
                Lie = 1f, Rear = 1f, Stumble = 1f, Slide = 1f, Airborne = true, EarsBack = 1f, Threat = 1f, Stamp = 1f
            };
        }

        private static Vec3 P(CritterPose pose, CritterBone bone) => pose.Position[(int)bone];
        private static Vec3 A(CritterPose pose, CritterBone bone) => pose.Axis[(int)bone];
        private static Vec3 F(CritterPose pose, CritterBone bone) => pose.Front[(int)bone];

        private static float Distance(Vec3 a, Vec3 b) => (a - b).Length;

        private static bool Finite(Vec3 v)
        {
            return !float.IsNaN(v.X) && !float.IsNaN(v.Y) && !float.IsNaN(v.Z)
                && !float.IsInfinity(v.X) && !float.IsInfinity(v.Y) && !float.IsInfinity(v.Z);
        }

        // A point given in a bone's own space, in the animal's space
        private static Vec3 Point(CritterPose pose, int bone, Vec3 local)
        {
            Vec3 axis = pose.Axis[bone], front = pose.Front[bone];
            return pose.Position[bone] + Vec3.Cross(axis, front) * local.X + axis * local.Y + front * local.Z;
        }

        // The lowest and highest point of the posed body (or of one bone of it)
        private static void Extent(CritterPose pose, ArtModel[] body, out float low, out float high, int only = -1)
        {
            low = float.MaxValue;
            high = float.MinValue;
            for (int b = 0; b < body.Length; b++)
            {
                if (only >= 0 && b != only) continue;
                foreach (ArtPart part in body[b].Parts)
                {
                    foreach (Vec3 v in part.Vertices)
                    {
                        float y = Point(pose, b, v).Y;
                        low = Math.Min(low, y);
                        high = Math.Max(high, y);
                    }
                }
            }
        }

        // The socket a leg hangs from, in the animal's space
        private static Vec3 Socket(CritterPose pose, int leg)
        {
            return P(pose, CritterRig.Upper(leg));
        }

        private static Vec3 TailEnd(CritterPose pose, int bone)
        {
            CritterBone tail = CritterRig.Tail(bone);
            return P(pose, tail) + A(pose, tail) * pose.Shape.TailLength(bone);
        }

        private static float Heading(Vec3 v)
        {
            return MathF.Atan2(v.X, v.Z);
        }

        [Test]
        public void EveryBone_HasAUnitSquareFrame_WhateverTheAnimalDoes()
        {
            foreach (CritterKind kind in Kinds)
            {
                foreach (CritterMotion motion in Modes())
                {
                    var pose = new CritterPose(kind);
                    for (int frame = 0; frame < 90; frame++)
                    {
                        pose.Step(Dt, motion);
                        if (frame % 10 != 0) continue;

                        for (int b = 0; b < CritterRig.BoneCount; b++)
                        {
                            string what = kind + " " + (CritterBone)b + " frame " + frame;
                            Vec3 p = pose.Position[b], a = pose.Axis[b], f = pose.Front[b];
                            Assert.IsTrue(Finite(p) && Finite(a) && Finite(f), what);
                            Assert.AreEqual(1f, a.Length, 1e-3f, what + " axis");
                            Assert.AreEqual(1f, f.Length, 1e-3f, what + " front");
                            Assert.AreEqual(0f, Vec3.Dot(a, f), 1e-3f, what + " square");
                            Assert.Less(p.Length, 6f, what + " stays with the body");
                        }
                    }
                }
            }
        }

        [Test]
        public void Legs_NecksAndTails_KeepTheirLengths()
        {
            foreach (CritterKind kind in Kinds)
            {
                CritterShape s = CritterRig.Shape(kind);
                foreach (CritterMotion motion in Modes())
                {
                    CritterPose pose = Settle(kind, motion, 1f);
                    string what = kind + " speed " + motion.Speed + " lie " + motion.Lie + " slide " + motion.Slide;

                    Assert.AreEqual(0f, Distance(P(pose, CritterBone.Hips), P(pose, CritterBone.Chest)), 1e-5f, what + ": one spine joint");
                    for (int leg = 0; leg < CritterRig.LegCount; leg++)
                    {
                        Vec3 socket = P(pose, CritterRig.Upper(leg));
                        Vec3 knee = P(pose, CritterRig.Lower(leg));
                        Vec3 paw = P(pose, CritterRig.Paw(leg));
                        Assert.AreEqual(s.Upper(leg), Distance(socket, knee), 1e-3f, what + " leg " + leg + " upper");
                        Assert.AreEqual(s.Lower(leg), Distance(knee, paw), 1e-3f, what + " leg " + leg + " lower");
                        Assert.AreEqual(0f, Distance(socket + A(pose, CritterRig.Upper(leg)) * s.Upper(leg), knee), 1e-3f, what + ": the upper leg points at its knee");
                        Assert.AreEqual(0f, Distance(knee + A(pose, CritterRig.Lower(leg)) * s.Lower(leg), paw), 1e-3f, what + ": the lower leg points at its paw");
                        Assert.AreEqual(0f, Distance(paw, pose.Foot(leg)), 1e-5f, what + ": the paw is on the foot");

                        // The leg hangs from its socket on the trunk
                        CritterBone trunk = CritterRig.IsFront(leg) ? CritterBone.Chest : CritterBone.Hips;
                        Assert.AreEqual(0f, Distance(Point(pose, (int)trunk, s.Socket(leg)), socket), 1e-4f, what + " leg " + leg + " socket");
                    }

                    Vec3 head = P(pose, CritterBone.Neck) + A(pose, CritterBone.Neck) * s.NeckLength;
                    Assert.AreEqual(0f, Distance(head, P(pose, CritterBone.Head)), 1e-3f, what + ": the head is on the neck");
                    Assert.AreEqual(0f, Distance(Point(pose, (int)CritterBone.Chest, s.NeckBase), P(pose, CritterBone.Neck)), 1e-4f, what + ": the neck is on the chest");
                    Assert.AreEqual(0f, Distance(Point(pose, (int)CritterBone.Hips, s.TailSocket), P(pose, CritterBone.TailBase)), 1e-4f, what + ": the tail is on the rump");
                    for (int i = 0; i + 1 < CritterRig.TailBones; i++)
                    {
                        if (s.TailLength(i + 1) <= 0f) break;
                        Assert.AreEqual(0f, Distance(TailEnd(pose, i), P(pose, CritterRig.Tail(i + 1))), 1e-3f, what + " tail " + i);
                    }
                }
            }
        }

        [Test]
        public void Standing_EveryFootIsFlatOnTheSnow_UnderItsSocket()
        {
            foreach (CritterKind kind in Kinds)
            {
                for (int variant = 0; variant < WildlifeArt.VariantCount(kind); variant++)
                {
                    CritterPose pose = Settle(kind, new CritterMotion(), 1f);
                    for (int leg = 0; leg < CritterRig.LegCount; leg++)
                    {
                        string what = kind + " leg " + leg;
                        Vec3 foot = pose.Foot(leg);
                        Vec3 socket = Socket(pose, leg);
                        Assert.AreEqual(0f, foot.Y, 1e-3f, what + " stands on the snow");
                        Assert.AreEqual(socket.X, foot.X, 0.02f, what + " under its socket");
                        Assert.AreEqual(socket.Z, foot.Z, 0.02f, what + " under its socket");
                        Assert.Less(A(pose, CritterRig.Paw(leg)).Y, -0.999f, what + ": the paw is flat");
                        Assert.Greater(F(pose, CritterRig.Paw(leg)).Z, 0.999f, what + ": toes forward");
                    }

                    // Nothing below the snow, nothing floating
                    Extent(pose, WildlifeArt.BuildBody(kind, variant), out float low, out _);
                    Assert.That(low, Is.InRange(-0.03f, 0.01f), kind + " look " + variant);
                }
            }
        }

        [Test]
        public void MovingAnimals_KeepOutOfTheSnow_WithEveryPlantedPawFlat()
        {
            var motions = new[]
            {
                Moving(0.8f), Moving(3f), Moving(14f), Moving(8f, 1.5f),
                new CritterMotion { Speed = 0.6f, Graze = 1f }
            };
            foreach (CritterKind kind in Kinds)
            {
                CritterShape s = CritterRig.Shape(kind);
                ArtModel[] body = WildlifeArt.BuildBody(kind);
                foreach (CritterMotion motion in motions)
                {
                    var pose = new CritterPose(kind);
                    Run(pose, motion, 1f);
                    float lowest = float.MaxValue;
                    for (int frame = 0; frame < 120; frame++)
                    {
                        pose.Step(Dt, motion);
                        for (int leg = 0; leg < CritterRig.LegCount; leg++)
                        {
                            float reach = Distance(P(pose, CritterRig.Upper(leg)), pose.Foot(leg));
                            Assert.LessOrEqual(reach, 0.998f * (s.Upper(leg) + s.Lower(leg)) + 1e-4f, kind + " speed " + motion.Speed + " leg " + leg + ": never quite straight, so the knee can't snap");
                            if (pose.Foot(leg).Y > 1e-3f) continue;
                            Assert.Less(A(pose, CritterRig.Paw(leg)).Y, -0.99f, kind + " speed " + motion.Speed + " leg " + leg + ": a planted paw is flat");
                        }
                        if (frame % 3 != 0) continue;
                        Extent(pose, body, out float low, out _);
                        lowest = Math.Min(lowest, low);
                    }
                    Assert.GreaterOrEqual(lowest, -0.035f, kind + " speed " + motion.Speed + " turn " + motion.TurnRate);
                }
            }
        }

        [Test]
        public void TheCurledFox_IsALowMound_WithItsBrushOverItsNose()
        {
            CritterPose pose = Settle(CritterKind.Fox, new CritterMotion { Lie = 1f });
            Extent(pose, WildlifeArt.BuildBody(CritterKind.Fox), out float low, out float high);
            Assert.Less(high, 0.3f, "every bit of the curled fox is under 0.3 m");
            Assert.GreaterOrEqual(low, -0.03f, "resting on the snow, not sunk in it");

            Vec3 nose = P(pose, CritterBone.Head) + F(pose, CritterBone.Head) * 0.2f;
            Assert.Less(Distance(TailEnd(pose, 2), nose), 0.2f, "the brush wraps round to the nose");
            Assert.Greater(TailEnd(pose, 2).Y, nose.Y, "over it");

            // Curled round to its left: the head back beside the flank
            Assert.Less(P(pose, CritterBone.Head).X, -0.15f);
            Assert.Less(P(pose, CritterBone.Head).Z, P(pose, CritterBone.Neck).Z + 0.05f);
        }

        [Test]
        public void TheRearingBear_StandsOverTwoMetres_OnItsHindFeet()
        {
            CritterShape s = CritterRig.Shape(CritterKind.Bear);
            CritterPose pose = Settle(CritterKind.Bear, new CritterMotion { Rear = 1f }, 2f);
            Extent(pose, WildlifeArt.BuildBody(CritterKind.Bear), out float low, out float high);

            Assert.Greater(P(pose, CritterBone.Head).Y + s.HeadTop, 2f, "the top of its head");
            Assert.Greater(P(pose, CritterBone.Head).Y, 1.9f, "the head itself");
            Assert.Greater(high, 2f);
            Assert.GreaterOrEqual(low, -0.03f);
            for (int leg = 2; leg < 4; leg++) Assert.AreEqual(0f, pose.Foot(leg).Y, 1e-3f, "hind foot " + leg + " on the snow");
            for (int leg = 0; leg < 2; leg++) Assert.Greater(pose.Foot(leg).Y, 1f, "front paw " + leg + " up in the air");
        }

        [Test]
        public void TheBear_StandsAboutAMetreAtTheShoulder_AndAnElkBullAsTallAsItsSize()
        {
            CritterPose bear = Settle(CritterKind.Bear, new CritterMotion(), 1f);
            Extent(bear, WildlifeArt.BuildBody(CritterKind.Bear), out _, out float shoulder, (int)CritterBone.Chest);
            Assert.That(shoulder, Is.InRange(1f, 1.25f), "the top of the bear's back at the shoulders");

            CritterPose bull = Settle(CritterKind.ElkBull, new CritterMotion(), 1f);
            Extent(bull, WildlifeArt.BuildBody(CritterKind.ElkBull), out _, out float top);
            Assert.AreEqual(CritterSize.Of(CritterKind.ElkBull).Height, top, 0.15f, "antler tips");
            Assert.AreEqual(top, P(bull, CritterBone.Head).Y + bull.Shape.HeadTop, 0.2f, "where words go over its head");
        }

        [Test]
        public void Look_TurnsTheHead_NoFurtherThanTheNeckReaches()
        {
            foreach (CritterKind kind in Kinds)
            {
                CritterShape s = CritterRig.Shape(kind);
                float reach = (s.NeckYaw + s.HeadYaw) * MathF.PI / 180f;

                foreach (float yaw in new[] { 1f, -1f, 0.4f })
                {
                    CritterPose pose = Settle(kind, new CritterMotion { LookYaw = yaw }, 2f);
                    Assert.AreEqual(yaw, Heading(F(pose, CritterBone.Head)), 0.02f, kind + " looks " + yaw);
                    Assert.AreEqual(Math.Sign(yaw), Math.Sign(Heading(A(pose, CritterBone.Neck))), kind + ": the neck turns too");
                }

                // Past its reach the head stops there; a whole turn round is the same as none
                CritterPose far = Settle(kind, new CritterMotion { LookYaw = 2.9f }, 2f);
                Assert.AreEqual(reach, Heading(F(far, CritterBone.Head)), 0.02f, kind + " at its reach");
                CritterPose wrapped = Settle(kind, new CritterMotion { LookYaw = 0.5f + 2f * MathF.PI }, 2f);
                Assert.AreEqual(0.5f, Heading(F(wrapped, CritterBone.Head)), 0.02f, kind + " wraps");

                // Looking down lowers the snout, looking up raises it, as far as the neck allows
                float level = F(Settle(kind, new CritterMotion(), 2f), CritterBone.Head).Y;
                float down = F(Settle(kind, new CritterMotion { LookPitch = 0.5f }, 2f), CritterBone.Head).Y;
                float up = F(Settle(kind, new CritterMotion { LookPitch = -0.5f }, 2f), CritterBone.Head).Y;
                Assert.Less(down, level - 0.05f, kind + " looks down");
                Assert.Greater(up, level + 0.05f, kind + " looks up");
                CritterPose most = Settle(kind, new CritterMotion { LookPitch = CritterPose.MaxLookPitch }, 2f);
                CritterPose beyond = Settle(kind, new CritterMotion { LookPitch = 5f }, 2f);
                Assert.AreEqual(F(most, CritterBone.Head).Y, F(beyond, CritterBone.Head).Y, 1e-4f, kind + ": pitch is clamped");
            }
        }

        [Test]
        public void Graze_PutsTheNoseToTheSnow_Alert_RaisesHeadAndTail()
        {
            foreach (CritterKind kind in Kinds)
            {
                CritterShape s = CritterRig.Shape(kind);
                CritterPose rest = Settle(kind, new CritterMotion());
                CritterPose graze = Settle(kind, new CritterMotion { Graze = 1f });
                CritterPose alert = Settle(kind, new CritterMotion { Alert = 1f });

                Assert.Less(F(graze, CritterBone.Head).Y, -0.8f, kind + ": the snout points down");
                Assert.Less(P(graze, CritterBone.Head).Y, P(rest, CritterBone.Head).Y - 0.25f * s.SpineHeight, kind + ": head down");
                Assert.Greater(P(alert, CritterBone.Head).Y, P(rest, CritterBone.Head).Y, kind + ": head up");

                // An elk flashes its pale rump; a fox lifts its brush
                if (kind != CritterKind.Bear)
                {
                    Assert.Greater(TailEnd(alert, 0).Y, TailEnd(rest, 0).Y + 0.03f * s.Scale, kind + ": tail up");
                }

                // Alert feet brace a little wider
                Assert.Greater(Math.Abs(alert.Foot(0).X), Math.Abs(rest.Foot(0).X), kind + ": braced");
            }
        }

        [Test]
        public void Motion_IsClamped_AndPosesStayFiniteWhateverComesIn()
        {
            float[] junk = { float.NaN, float.PositiveInfinity, float.NegativeInfinity, 1e9f, -1e9f, -5f, 0.5f };
            foreach (CritterKind kind in Kinds)
            {
                var pose = new CritterPose(kind);
                int n = 0;
                foreach (float a in junk)
                {
                    foreach (float b in junk)
                    {
                        var motion = new CritterMotion
                        {
                            Speed = a, TurnRate = b, LookYaw = a, LookPitch = b, Graze = a, Alert = b,
                            Lie = b, Rear = a, Stumble = b, Slide = a, Airborne = (n & 1) == 0
                        };
                        pose.Step(junk[n % junk.Length], motion);
                        n++;

                        for (int bone = 0; bone < CritterRig.BoneCount; bone++)
                        {
                            Assert.IsTrue(Finite(pose.Position[bone]) && Finite(pose.Axis[bone]) && Finite(pose.Front[bone]), kind + " " + a + " " + b);
                            Assert.Less(pose.Position[bone].Length, 6f, kind + " " + a + " " + b);
                        }

                        CritterMotion c = CritterPose.Clamp(motion);
                        Assert.That(c.Speed, Is.InRange(0f, CritterPose.MaxSpeed));
                        Assert.That(c.TurnRate, Is.InRange(-CritterPose.MaxTurnRate, CritterPose.MaxTurnRate));
                        Assert.That(c.LookYaw, Is.InRange(-MathF.PI, MathF.PI));
                        Assert.That(c.LookPitch, Is.InRange(-CritterPose.MaxLookPitch, CritterPose.MaxLookPitch));
                        foreach (float amount in new[] { c.Graze, c.Alert, c.Lie, c.Rear, c.Stumble, c.Slide })
                        {
                            Assert.That(amount, Is.InRange(0f, 1f));
                        }
                    }
                }
            }

            Assert.AreEqual(0.5f, CritterPose.Clamp(new CritterMotion { LookYaw = 0.5f + 4f * MathF.PI }).LookYaw, 1e-4f);
            Assert.AreEqual(-0.5f, CritterPose.Clamp(new CritterMotion { LookYaw = -0.5f - 2f * MathF.PI }).LookYaw, 1e-4f);
            Assert.AreEqual(CritterPose.MaxSpeed, CritterPose.Clamp(new CritterMotion { Speed = 1000f }).Speed);
            Assert.AreEqual(0f, CritterPose.Clamp(new CritterMotion { Speed = -3f }).Speed);
            Assert.AreEqual(0f, CritterPose.Clamp(new CritterMotion { Graze = float.NaN }).Graze);
        }

        [Test]
        public void Footfalls_ComeOncePerFootPerStride_OnTheSnowUnderTheirSockets()
        {
            foreach (CritterKind kind in Kinds)
            {
                CritterShape s = CritterRig.Shape(kind);
                foreach (float speed in new[] { 0.8f, 3f, 10f })
                {
                    string what = kind + " at " + speed;
                    var pose = new CritterPose(kind);
                    Run(pose, Moving(speed), 1f);

                    var count = new int[CritterRig.LegCount];
                    int strides = 0;
                    float phase = pose.Phase;
                    for (int frame = 0; frame < 360; frame++)
                    {
                        pose.Step(Dt, Moving(speed));
                        if (pose.Phase < phase) strides++;
                        phase = pose.Phase;

                        for (int i = 0; i < pose.FootfallCount; i++)
                        {
                            int leg = pose.FootfallLeg(i);
                            Assert.That(leg, Is.InRange(0, CritterRig.LegCount - 1), what);
                            count[leg]++;

                            Vec3 at = pose.Footfall(i);
                            Vec3 socket = s.Socket(leg);
                            Assert.AreEqual(0f, at.Y, 1e-5f, what + ": on the snow");
                            Assert.AreEqual(socket.X, at.X, 0.04f, what + ": under its own side");
                            Assert.AreEqual(socket.Z, at.Z, 0.5f * s.Sweep[2] * 1.6f + 0.01f, what + ": within its stride");
                            Assert.Less(Distance(pose.Foot(leg), at), 0.03f, what + ": the foot is down on its print");
                        }
                    }

                    Assert.Greater(strides, 1, what);
                    for (int leg = 0; leg < CritterRig.LegCount; leg++)
                    {
                        Assert.AreEqual(strides, count[leg], 1.01f, what + " leg " + leg);
                    }
                }
            }

            var still = new CritterPose(CritterKind.Fox);
            Assert.AreEqual(Vec3.Zero.X, still.Footfall(-1).X);
            Assert.AreEqual(0, still.FootfallLeg(99));
        }

        [Test]
        public void Prints_GoUnderTheFeet_AtAnyFrameRate_FlatOut_AndInAStumble()
        {
            // By the frame a foot is seen to come down it is up to a frame of travel into its
            // stance (0.47 m for an elk at 14 m/s and 30 fps), a sprinting bear's stride is longer
            // than its legs reach, and a stumbling animal's front feet fold under its shoulders
            var motions = new[]
            {
                Moving(3f), Moving(14f), Moving(30f), Moving(14f, 1.5f),
                new CritterMotion { Speed = 13f, Stumble = 1f }
            };
            foreach (CritterKind kind in Kinds)
            {
                foreach (float fps in new[] { 60f, 30f })
                {
                    float dt = 1f / fps;
                    foreach (CritterMotion motion in motions)
                    {
                        string what = kind + " at " + fps + " fps, speed " + motion.Speed + " turn " + motion.TurnRate + " stumble " + motion.Stumble;
                        var pose = new CritterPose(kind);
                        for (int frame = 0; frame < fps; frame++) pose.Step(dt, motion);

                        int prints = 0;
                        for (int frame = 0; frame < 3f * fps; frame++)
                        {
                            pose.Step(dt, motion);
                            for (int i = 0; i < pose.FootfallCount; i++)
                            {
                                Vec3 foot = pose.Foot(pose.FootfallLeg(i));
                                Vec3 at = pose.Footfall(i);
                                Assert.AreEqual(0f, at.Y, 1e-5f, what + ": on the snow");
                                Assert.Less(Distance(new Vec3(foot.X, 0f, foot.Z), at), 1e-3f, what + ": right under the foot that came down");
                                prints++;
                            }
                        }
                        Assert.Greater(prints, 4, what);
                    }
                }
            }
        }

        [Test]
        public void NoFootfalls_WhileStanding_Lying_Rearing_Sliding_OrInTheAir()
        {
            var motions = new[]
            {
                new CritterMotion(),
                new CritterMotion { Lie = 1f, Speed = 2f },
                new CritterMotion { Rear = 1f, Speed = 2f },
                new CritterMotion { Slide = 1f, Speed = 25f },
                new CritterMotion { Airborne = true, Speed = 12f }
            };
            foreach (CritterKind kind in Kinds)
            {
                foreach (CritterMotion motion in motions)
                {
                    CritterPose pose = Settle(kind, motion, 1f);
                    int footfalls = 0;
                    for (int frame = 0; frame < 120; frame++)
                    {
                        pose.Step(Dt, motion);
                        footfalls += pose.FootfallCount;
                    }
                    Assert.AreEqual(0, footfalls, kind + " lie " + motion.Lie + " rear " + motion.Rear + " slide " + motion.Slide + " air " + motion.Airborne);
                }
            }
        }

        [Test]
        public void Gaits_FlowFromFrameToFrame()
        {
            foreach (CritterKind kind in Kinds)
            {
                CritterShape s = CritterRig.Shape(kind);
                var pose = new CritterPose(kind);
                var before = new Vec3[CritterRig.BoneCount];
                pose.Step(Dt, new CritterMotion());
                Array.Copy(pose.Position, before, before.Length);
                float phase = pose.Phase;

                // Speed up to a flat-out run and back down to a stop
                const int frames = 960;
                for (int frame = 1; frame <= frames; frame++)
                {
                    float speed = 20f * MathF.Sin(MathF.PI * frame / frames);
                    pose.Step(Dt, Moving(speed));

                    // No bone jumps: each moves no further in a frame than its gait's own pace
                    float limit = 0.1f + 0.015f * speed;
                    for (int b = 0; b < CritterRig.BoneCount; b++)
                    {
                        Assert.Less(Distance(before[b], pose.Position[b]), limit, kind + " " + (CritterBone)b + " at " + speed);
                    }
                    Array.Copy(pose.Position, before, before.Length);

                    float advance = pose.Phase - phase;
                    if (advance < 0f) advance += 1f;
                    Assert.LessOrEqual(advance, s.MaxRate * Dt + 1e-4f, kind + ": the stride rate is capped");
                    phase = pose.Phase;
                }
            }
        }

        [Test]
        public void SameMotions_GiveTheSamePoses()
        {
            foreach (CritterKind kind in Kinds)
            {
                var a = new CritterPose(kind);
                var b = new CritterPose(kind);
                for (int frame = 0; frame < 300; frame++)
                {
                    var motion = new CritterMotion
                    {
                        Speed = 9f + 9f * MathF.Sin(frame * 0.02f),
                        TurnRate = MathF.Sin(frame * 0.05f),
                        LookYaw = 2f * MathF.Sin(frame * 0.03f),
                        Graze = frame > 200 ? 1f : 0f,
                        Stumble = frame > 100 && frame < 130 ? 1f : 0f,
                        Airborne = frame > 150 && frame < 170
                    };
                    a.Step(Dt, motion);
                    b.Step(Dt, motion);

                    Assert.AreEqual(a.FootfallCount, b.FootfallCount, kind + " frame " + frame);
                    for (int bone = 0; bone < CritterRig.BoneCount; bone++)
                    {
                        Vec3 pa = a.Position[bone], pb = b.Position[bone];
                        Vec3 fa = a.Front[bone], fb = b.Front[bone];
                        Assert.IsTrue(pa.X == pb.X && pa.Y == pb.Y && pa.Z == pb.Z && fa.X == fb.X && fa.Y == fb.Y && fa.Z == fb.Z,
                            kind + " " + (CritterBone)bone + " frame " + frame);
                    }
                }
            }
        }

        [Test]
        public void Snap_GoesStraightToThePose_OtherwiseItEases()
        {
            foreach (CritterKind kind in Kinds)
            {
                var eased = new CritterPose(kind);
                eased.Step(Dt, new CritterMotion());
                eased.Step(Dt, new CritterMotion { Lie = 1f, Speed = 10f });
                Assert.Less(eased.Lie, 0.1f, kind + " eases down");
                Assert.Less(eased.Speed, 5f, kind + " eases up to speed");

                var snapped = new CritterPose(kind);
                snapped.Step(Dt, new CritterMotion());
                snapped.Snap();
                snapped.Step(Dt, new CritterMotion { Lie = 1f, Speed = 10f });
                Assert.AreEqual(1f, snapped.Lie, kind + " snaps");
                Assert.AreEqual(10f, snapped.Speed, 1e-4f, kind + " snaps");
            }

            // A fox spawned curled is curled from its first frame
            var fox = new CritterPose(CritterKind.Fox);
            fox.Step(Dt, new CritterMotion { Lie = 1f });
            Extent(fox, WildlifeArt.BuildBody(CritterKind.Fox), out _, out float high);
            Assert.Less(high, 0.3f);
        }

        [Test]
        public void TheSlidingBear_LiesOnItsBelly_ForelegsOutInFront_ChinDown()
        {
            CritterShape s = CritterRig.Shape(CritterKind.Bear);
            CritterPose stand = Settle(CritterKind.Bear, new CritterMotion(), 1f);
            CritterPose pose = Settle(CritterKind.Bear, new CritterMotion { Slide = 1f, Speed = 25f }, 2f);

            Assert.AreEqual(s.Belly, P(pose, CritterBone.Chest).Y, 0.03f, "the belly on the snow");
            Extent(pose, WildlifeArt.BuildBody(CritterKind.Bear), out float low, out _);
            Assert.GreaterOrEqual(low, -0.04f);

            for (int leg = 0; leg < CritterRig.LegCount; leg++)
            {
                Vec3 foot = pose.Foot(leg);
                Assert.Greater(foot.Y, 0.02f, "paw " + leg + " off the snow");
                if (CritterRig.IsFront(leg)) Assert.Greater(foot.Z, Socket(pose, leg).Z + 0.2f, "foreleg " + leg + " out in front");
                else Assert.Less(foot.Z, Socket(pose, leg).Z - 0.2f, "hind leg " + leg + " trailing");
            }
            Assert.Less(P(pose, CritterBone.Head).Y, P(stand, CritterBone.Head).Y - 0.3f, "chin down");
        }

        [Test]
        public void LyingDown_TheElkFolds_TheBearSitsBack()
        {
            foreach (CritterKind kind in new[] { CritterKind.ElkBull, CritterKind.ElkCow })
            {
                CritterShape s = CritterRig.Shape(kind);
                CritterPose pose = Settle(kind, new CritterMotion { Lie = 1f });
                Extent(pose, WildlifeArt.BuildBody(kind), out float low, out _);
                Assert.Less(P(pose, CritterBone.Chest).Y, 0.55f * s.SpineHeight, kind + " lies low");
                Assert.GreaterOrEqual(low, -0.03f, kind + ": its folded legs stay out of the snow");
                for (int leg = 0; leg < CritterRig.LegCount; leg++)
                {
                    Assert.Less(pose.Foot(leg).Y, 0.15f * s.Scale, kind + " leg " + leg + " tucked under");
                }
            }

            CritterPose stand = Settle(CritterKind.Bear, new CritterMotion(), 1f);
            CritterPose sit = Settle(CritterKind.Bear, new CritterMotion { Lie = 1f });
            Extent(sit, WildlifeArt.BuildBody(CritterKind.Bear), out float bearLow, out _);
            Assert.Greater(P(sit, CritterBone.Head).Y, P(stand, CritterBone.Head).Y + 0.3f, "the bear sits up");
            Assert.GreaterOrEqual(bearLow, -0.03f);
            for (int leg = 2; leg < 4; leg++) Assert.AreEqual(0f, sit.Foot(leg).Y, 1e-3f, "hind feet out in front on the snow");
            for (int leg = 0; leg < 2; leg++) Assert.Greater(sit.Foot(leg).Y, 0.2f, "front paws up");
        }

        [Test]
        public void AStumble_DipsTheHead_AndTheAnimalRecovers()
        {
            foreach (CritterKind kind in Kinds)
            {
                CritterShape s = CritterRig.Shape(kind);
                float rest = P(Settle(kind, new CritterMotion(), 1f), CritterBone.Head).Y;

                CritterPose pose = Settle(kind, new CritterMotion { Stumble = 1f, Speed = 6f }, 0.6f);
                Assert.Less(P(pose, CritterBone.Head).Y, rest - 0.05f * s.SpineHeight, kind + " dips its head");

                Run(pose, new CritterMotion(), 3f);
                Assert.AreEqual(rest, P(pose, CritterBone.Head).Y, 0.01f, kind + " recovers");
                Assert.AreEqual(0f, pose.Stumble, kind.ToString());
            }
        }

        [Test]
        public void AMoosesEars_GoBack_AndItsHeadGoesDownToThreaten()
        {
            CritterPose rest = Settle(CritterKind.Moose, new CritterMotion(), 1f);
            CritterPose cross = Settle(CritterKind.Moose, new CritterMotion { EarsBack = 1f }, 1f);
            for (int side = -1; side <= 1; side += 2)
            {
                Vec3 up = A(rest, CritterRig.Ear(side)), back = A(cross, CritterRig.Ear(side));
                Assert.Less(back.Z, up.Z - 0.3f, "ear " + side + " laid back");
                Assert.Less(back.Y, up.Y, "ear " + side + " lower");
                Assert.Greater(side * up.X, 0f, "ear " + side + " on its own side");
            }

            CritterPose charge = Settle(CritterKind.Moose, new CritterMotion { EarsBack = 1f, Threat = 1f, Speed = 10f }, 1f);
            CritterPose run = Settle(CritterKind.Moose, Moving(10f), 1f);
            Assert.Less(P(charge, CritterBone.Head).Y, P(run, CritterBone.Head).Y - 0.15f, "head low");
            Assert.Less(F(charge, CritterBone.Head).Y, F(run, CritterBone.Head).Y - 0.3f, "nose down, antlers forward");
        }

        [Test]
        public void AMooseStampsItsForefoot_TwiceASecond_AndLeavesAPrintEachTime()
        {
            CritterPose pose = Settle(CritterKind.Moose, new CritterMotion(), 1f);
            var stamping = new CritterMotion { Stamp = 1f, EarsBack = 1f, Alert = 1f };
            ArtModel[] body = WildlifeArt.BuildBody(CritterKind.Moose);
            int falls = 0;
            float high = 0f, first = -1f;
            for (int frame = 0; frame < 120; frame++)
            {
                pose.Step(Dt, stamping);
                high = Math.Max(high, pose.Foot(1).Y);
                for (int leg = 0; leg < CritterRig.LegCount; leg++)
                {
                    if (leg != 1) Assert.AreEqual(0f, pose.Foot(leg).Y, 1e-3f, "leg " + leg + " stands");
                }
                if (frame % 3 == 0)
                {
                    Extent(pose, body, out float low, out _);
                    Assert.GreaterOrEqual(low, -0.03f, "frame " + frame);
                }
                if (pose.FootfallCount == 0) continue;
                Assert.AreEqual(1, pose.FootfallCount);
                Assert.Less(pose.Foot(1).Y, 0.06f, "the print is made as the foot comes down");
                falls++;
                if (first < 0f) first = (frame + 1) * Dt;
            }
            Assert.AreEqual(4, falls, "in two seconds");
            Assert.AreEqual(CritterPose.StampSeconds * CritterPose.StampDown, first, 2f * Dt, "where the sound has it");
            Assert.Greater(high, 0.2f, "it can be seen");
        }

        [Test]
        public void WarningAndThreat_EaseIn_AndAreNeverMoreThanWhole()
        {
            var pose = new CritterPose(CritterKind.Moose);
            pose.Step(Dt, new CritterMotion());
            pose.Step(Dt, new CritterMotion { EarsBack = 1f, Threat = 1f, Stamp = 1f });
            Assert.Less(pose.EarsBack, 0.5f);
            Assert.Less(pose.Threat, 0.5f);
            Assert.Less(pose.Stamp, 0.5f);
            Run(pose, new CritterMotion { EarsBack = 9f, Threat = float.NaN, Stamp = 9f }, 2f);
            Assert.AreEqual(1f, pose.EarsBack);
            Assert.AreEqual(0f, pose.Threat);
            Assert.AreEqual(1f, pose.Stamp);
        }

        [Test]
        public void InTheAir_TheLegsTuckUp()
        {
            foreach (CritterKind kind in Kinds)
            {
                CritterShape s = CritterRig.Shape(kind);
                CritterPose pose = Settle(kind, new CritterMotion { Airborne = true, Speed = 12f }, 1f);
                for (int leg = 0; leg < CritterRig.LegCount; leg++)
                {
                    float length = s.Upper(leg) + s.Lower(leg);
                    Assert.Greater(pose.Foot(leg).Y, 0.2f * length, kind + " leg " + leg);
                }
            }
        }
    }
}
