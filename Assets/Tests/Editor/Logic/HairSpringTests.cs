using System;
using System.Collections.Generic;
using NUnit.Framework;
using Shredsquatch.Art;
using Shredsquatch.Core;
using Shredsquatch.Player;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// How the hair moves: down whichever way the head is held, back with speed, up in a fall, the same at any
    /// frame rate, and never through the head or the body.
    /// </summary>
    [TestFixture]
    public class HairSpringTests
    {
        private static readonly HairStyle[] Styles = { HairStyle.Ponytail, HairStyle.Pigtails, HairStyle.Long };

        private static readonly Vec3 HeadOnTorso = new Vec3(0f, 0.68f, 0.02f);

        // Turned right by yaw, nose down by pitch, then tipped by roll, in degrees, as Unity's Euler has it
        private static HairFrame Frame(Vec3 at, float yaw, float pitch = 0f, float roll = 0f)
        {
            Vec3 Turn(Vec3 v)
            {
                float r = roll * MathF.PI / 180f, p = pitch * MathF.PI / 180f, y = yaw * MathF.PI / 180f;
                v = new Vec3(v.X * MathF.Cos(r) - v.Y * MathF.Sin(r), v.X * MathF.Sin(r) + v.Y * MathF.Cos(r), v.Z);
                v = new Vec3(v.X, v.Y * MathF.Cos(p) - v.Z * MathF.Sin(p), v.Y * MathF.Sin(p) + v.Z * MathF.Cos(p));
                return new Vec3(v.X * MathF.Cos(y) + v.Z * MathF.Sin(y), v.Y, -v.X * MathF.Sin(y) + v.Z * MathF.Cos(y));
            }
            return new HairFrame(at, Turn(new Vec3(1f, 0f, 0f)), Turn(Vec3.Up), Turn(new Vec3(0f, 0f, 1f)));
        }

        private static HairFrame HeadOf(in HairFrame torso, float yaw = 0f) => Frame(torso.Place(HeadOnTorso), yaw);

        private static HairSpring Ride(HairStyle style, Vec3 velocity, float seconds, int fps = 60)
        {
            var hair = new HairSpring(HairArt.Strands(style));
            for (int i = 0; i <= (int)MathF.Round(seconds * fps); i++)
            {
                HairFrame torso = Frame(velocity * ((float)i / fps), 0f);
                hair.Step(HeadOf(torso), torso, 1f / fps);
            }
            return hair;
        }

        private static Vec3 Way(HairSpring hair, int strand) => (hair.End(strand) - hair.Root(strand)).Normalized();

        [Test]
        public void Turns_BringOneWayToAnother_AndNestLikeTransforms()
        {
            var random = new ArtRandom(4);
            Vec3 Any() => new Vec3(random.Range(-1f, 1f), random.Range(-1f, 1f), random.Range(-1f, 1f)).Normalized();
            for (int i = 0; i < 200; i++)
            {
                Vec3 from = Any(), to = Any(), v = Any();
                HairTurn turn = HairTurn.Between(from, to), parent = HairTurn.Between(v, from);
                Assert.Less((turn.Apply(from) - to).Length, 1e-4f);
                Assert.Less((parent.Apply(turn.Within(parent).Apply(v)) - turn.Apply(v)).Length, 1e-4f, "parent, then own");
            }
            Vec3 down = new Vec3(0f, -1f, 0f);
            Assert.Less((HairTurn.Between(down, Vec3.Up).Apply(down) - Vec3.Up).Length, 1e-3f, "right about");
            Assert.Less((HairTurn.Between(down, down).Apply(Vec3.Up) - Vec3.Up).Length, 1e-6f);
        }

        [Test]
        public void StandingStill_ItHangs()
        {
            foreach (HairStyle style in Styles)
            {
                HairSpring hair = Ride(style, Vec3.Zero, 2f);
                IReadOnlyList<HairStrand> strands = HairArt.Strands(style);
                for (int i = 0; i < hair.Count; i++)
                {
                    if (strands[i].Stiff > 0.3f) continue;
                    Assert.Less(Way(hair, i).Y, -0.8f, style + " " + strands[i].Name);
                }
            }
        }

        [Test]
        public void Speed_StreamsItBack_AndAFallLiftsIt()
        {
            foreach (HairStyle style in Styles)
            {
                int tip = HairArt.Strands(style).Count - 1;
                float last = 0.4f;
                foreach (float speed in new[] { 8f, 16f, 30f })
                {
                    float back = Way(Ride(style, new Vec3(0f, 0f, speed), 2f), tip).Z;
                    Assert.Less(back, last - 0.1f, style + " at " + speed + " m/s");
                    last = back;
                }
                Assert.Less(last, -0.7f, style + " at full speed");

                float riding = Way(Ride(style, new Vec3(0f, 0f, 12f), 2f), tip).Y, falling = Way(Ride(style, new Vec3(0f, -12f, 12f), 2f), tip).Y;
                Assert.Greater(falling, riding + 0.25f, style + " floats up");
            }
        }

        [Test]
        public void ALanding_ThrowsItDownAndItSwingsOut()
        {
            HairSpring hair = Ride(HairStyle.Ponytail, new Vec3(0f, -7f, 10f), 1.5f);
            Vec3 at = new Vec3(0f, -10.5f, 15f);
            float before = hair.End(2).Y, lowest = before;
            for (int i = 1; i <= 30; i++)
            {
                HairFrame torso = Frame(at + new Vec3(0f, 0f, 10f * i / 60f), 0f);
                hair.Step(HeadOf(torso), torso, 1f / 60f);
                lowest = MathF.Min(lowest, hair.End(2).Y);
            }
            Assert.Less(lowest, before - 0.03f);
        }

        [Test]
        public void TheHeadHeldAnyWay_ItHangsDownOnlyRoundTheHat()
        {
            foreach (HairStyle style in Styles)
            {
                for (int pitch = 0; pitch < 360; pitch += 30)
                {
                    var hair = new HairSpring(HairArt.Strands(style));
                    HairFrame torso = Frame(Vec3.Zero, 0f, pitch), head = Frame(torso.Place(HeadOnTorso), 0f, pitch);
                    for (int i = 0; i < 120; i++) hair.Step(head, torso, 1f / 60f);
                    for (int i = 0; i < hair.Count; i++)
                    {
                        Assert.Greater((hair.End(i) - new Vec3(0f, 0.035f, 0f)).Length, 0.135f, style + " " + i + " out of the head and the hat at " + pitch);
                    }
                }
            }
        }

        [Test]
        public void ItLooksTheSame_AtEveryFrameRate()
        {
            foreach (HairStyle style in Styles)
            {
                foreach (Vec3 velocity in new[] { Vec3.Zero, new Vec3(0f, -3f, 9f) })
                {
                    HairSpring expected = Ride(style, velocity, 3f, 240);
                    foreach (int fps in new[] { 15, 30, 60, 144 })
                    {
                        HairSpring hair = Ride(style, velocity, 3f, fps);
                        for (int i = 0; i < hair.Count; i++) Assert.Less((hair.End(i) - expected.End(i)).Length, 0.03f, style + " at " + fps);
                    }
                }
            }
        }

        // The worst a rider does to it: any speed, any turn of the head and the body, for a minute
        [Test]
        public void WhateverHeDoes_ItStaysOutOfHimAndWhole()
        {
            foreach (HairStyle style in Styles)
            {
                for (int kind = 0; kind < 3; kind++)
                {
                    var hair = new HairSpring(HairArt.Strands(style));
                    if (kind == 1) hair.Carry(0f, true, 0f, 0f);
                    if (kind == 2) hair.Carry(0f, false, 0.255f, 0.45f);
                    var random = new ArtRandom(12);
                    Vec3 at = Vec3.Zero, speed = Vec3.Zero;
                    float yaw = 0f, pitch = 0f, look = 0f, deepest = 0f;
                    int deep = 0, all = 0;
                    for (int f = 0; f < 3600; f++)
                    {
                        if (f % 40 == 0) speed = new Vec3(random.Range(-6f, 6f), random.Range(-12f, 6f), random.Range(-5f, 35f));
                        at += speed * (1f / 60f);
                        yaw += random.Range(-6f, 8f);
                        pitch += f % 600 < 200 ? 6f : 0f;
                        look = Math.Clamp(look + random.Range(-6f, 6f), -80f, 80f);
                        HairFrame torso = Frame(at, yaw, pitch), head = Frame(torso.Place(HeadOnTorso), yaw + look, pitch);
                        hair.Step(head, torso, 1f / 60f);
                        for (int i = 0; i < hair.Count; i++)
                        {
                            Vec3 end = hair.End(i);
                            Assert.IsFalse(float.IsNaN(end.X + end.Y + end.Z), style.ToString());
                            Vec3 own = torso.OwnPlace(head.Place(end));
                            float depth = (hair.Outside(own) - own).Length;
                            deepest = MathF.Max(deepest, depth);
                            all++;
                            if (depth > 0.015f) deep++;
                        }
                    }
                    Assert.Less(deep, all / 50, style + " " + kind + ": in his clothes for " + deep + " of " + all);
                    Assert.Less(deepest, 0.09f, style + " " + kind);
                }
            }
        }

        [Test]
        public void ALoadOnHisBack_IsLainOver()
        {
            var hair = new HairSpring(HairArt.Strands(HairStyle.Long));
            hair.Carry(0f, false, 0.255f, 0.45f);
            HairFrame torso = Frame(Vec3.Zero, 0f);
            for (int i = 0; i < 180; i++) hair.Step(HeadOf(torso), torso, 1f / 60f);
            Vec3 end = torso.OwnPlace(HeadOf(torso).Place(hair.End(3)));
            Assert.IsTrue(end.Y > 0.44f || end.Z < -0.25f, "over the pack or behind it: " + end.Y + ", " + end.Z);
        }

        [Test]
        public void OddFrames_DoNoHarm_AndResetForgets()
        {
            HairSpring hair = Ride(HairStyle.Long, new Vec3(0f, 0f, 20f), 1f);
            HairFrame far = Frame(new Vec3(0f, 0f, -4000f), 0f);
            Vec3 before = hair.End(5);
            hair.Step(HeadOf(far), far, 0f);
            hair.Step(HeadOf(far), far, float.NaN);
            Assert.AreEqual(before, hair.End(5), "no time, no movement");
            hair.Step(HeadOf(far), far, 1f / 60f);
            Assert.Less((hair.End(5) - before).Length, 0.03f, "the world put back is no movement");
            foreach (float dt in new[] { 1e-5f, 2f, 30f, 1f / 60f }) hair.Step(HeadOf(far), far, dt);
            Assert.IsFalse(float.IsNaN(hair.End(5).Y));

            hair.Knock(new Vec3(2f, 0f, 0f));
            hair.Reset();
            for (int i = 0; i < hair.Count; i++) Assert.AreEqual(1f, hair.Turn(i).W, 1e-6f);
        }

        [Test]
        public void AKnock_CanBeSeen()
        {
            HairSpring hair = Ride(HairStyle.Pigtails, Vec3.Zero, 2f);
            Vec3 before = hair.End(1);
            hair.Knock(new Vec3(1f, 0f, 0.4f));
            float most = 0f;
            HairFrame torso = Frame(Vec3.Zero, 0f);
            for (int i = 0; i < 20; i++)
            {
                hair.Step(HeadOf(torso), torso, 1f / 60f);
                most = MathF.Max(most, (hair.End(1) - before).Length);
            }
            Assert.Greater(most, 0.03f);
        }

        [Test]
        public void AFrame_AllocatesNothing()
        {
            var hair = new HairSpring(HairArt.Strands(HairStyle.Long));
            void Frames()
            {
                for (int i = 0; i < 1000; i++)
                {
                    HairFrame torso = new HairFrame(new Vec3(i % 7, 0f, i * 0.2f), new Vec3(1f, 0f, 0f), Vec3.Up, new Vec3(0f, 0f, 1f));
                    hair.Step(new HairFrame(torso.Place(HeadOnTorso), torso.Right, torso.Up, torso.Forward), torso, 1f / 60f);
                    hair.OwnTurn(i % 6);
                }
            }
            Frames();
            long before = GC.GetAllocatedBytesForCurrentThread();
            Frames();
            long used = GC.GetAllocatedBytesForCurrentThread() - before;
            Assert.AreEqual(0L, used);
        }
    }
}
