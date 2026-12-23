using System;
using System.Collections.Generic;
using NUnit.Framework;
using Shredsquatch.Art;
using Shredsquatch.Lake;
using Shredsquatch.Npc;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// On skates: limbs keep their lengths, blades and sticks stay on top of the ice, a stick's blade is where the game
    /// puts the puck, a family's hands meet, and nothing jumps from one frame to the next.
    /// </summary>
    [TestFixture]
    public class SkatePoseTests
    {
        private static NpcPose Solve(in SkatePoseInput input)
        {
            var pose = new NpcPose();
            pose.Solve(input);
            return pose;
        }

        private static Vec3 P(NpcPose pose, NpcBone bone) => pose.Position[(int)bone];
        private static Vec3 A(NpcPose pose, NpcBone bone) => pose.Axis[(int)bone];

        private static IEnumerable<SkatePoseInput> AllPoses()
        {
            foreach (SkateHands hands in (SkateHands[])Enum.GetValues(typeof(SkateHands)))
            foreach (float go in new[] { 0f, 0.6f, 1f })
            foreach (float stride in new[] { 0f, 1f, 2.4f, 3.9f, 5.5f })
            foreach (float lean in new[] { -0.45f, 0f, 0.45f })
            {
                var input = new SkatePoseInput { Hands = hands, Go = go, Stride = stride, Lean = lean, Time = stride * 0.7f };
                yield return input;
                foreach (float part in new[] { 0.4f, 1f })
                {
                    input.Down = part;
                    yield return input;
                    input.Down = 0f;
                    input.Wobble = part;
                    yield return input;
                    input.Wobble = 0f;
                    if (hands == SkateHands.Free)
                    {
                        input.Spin = part;
                        yield return input;
                        input.Spin = 0f;
                        input.Glide = part;
                        yield return input;
                        input.Glide = 0f;
                        input.HoldLeft = part;
                        input.HoldRight = part;
                        input.HoldHeight = 0.8f;
                        yield return input;
                        input.HoldLeft = input.HoldRight = 0f;
                        input.Gesture = NpcGesture.Wave;
                        input.GestureWeight = part;
                        input.GestureSide = 1f;
                        yield return input;
                    }
                    else if (hands != SkateHands.Penguin)
                    {
                        input.StickUp = part;
                        yield return input;
                        input.StickUp = 0f;
                        input.Swing = -part;
                        yield return input;
                        input.Swing = part;
                        yield return input;
                        input.Swing = 0f;
                        input.Lunge = part;
                        yield return input;
                        input.Lunge = -part;
                        yield return input;
                    }
                    input = new SkatePoseInput { Hands = hands, Go = go, Stride = stride, Lean = lean, Time = stride * 0.7f };
                }
            }
        }

        [Test]
        public void EveryLimb_KeepsItsLength_AndEveryBoneItsFrame()
        {
            foreach (SkatePoseInput input in AllPoses())
            {
                NpcPose pose = Solve(input);
                string what = $"{input.Hands} go {input.Go} stride {input.Stride} down {input.Down} spin {input.Spin} glide {input.Glide} swing {input.Swing} up {input.StickUp} lunge {input.Lunge}";
                for (int b = 0; b < NpcRig.BoneCount; b++)
                {
                    Assert.AreEqual(1f, pose.Axis[b].Length, 1e-3f, what + " " + (NpcBone)b);
                    Assert.AreEqual(1f, pose.Front[b].Length, 1e-3f, what + " " + (NpcBone)b);
                    Assert.AreEqual(0f, Vec3.Dot(pose.Axis[b], pose.Front[b]), 1e-3f, what + " " + (NpcBone)b);
                }
                Assert.AreEqual(0f, (P(pose, NpcBone.ThighL) + A(pose, NpcBone.ThighL) * NpcRig.ThighLength - P(pose, NpcBone.ShinL)).Length, 2e-3f, what);
                Assert.AreEqual(0f, (P(pose, NpcBone.ThighR) + A(pose, NpcBone.ThighR) * NpcRig.ThighLength - P(pose, NpcBone.ShinR)).Length, 2e-3f, what);
                Assert.AreEqual(0f, (P(pose, NpcBone.ShinL) + A(pose, NpcBone.ShinL) * NpcRig.ShinLength - P(pose, NpcBone.FootL)).Length, 2e-3f, what);
                Assert.AreEqual(0f, (P(pose, NpcBone.ShinR) + A(pose, NpcBone.ShinR) * NpcRig.ShinLength - P(pose, NpcBone.FootR)).Length, 2e-3f, what);
            }
        }

        [Test]
        public void NothingGoesUnderTheIce_NorOutOfTheBoundsTheyAreDrawnBy()
        {
            foreach (RinkShape shape in new[] { RinkShape.Star, RinkShape.Centre, RinkShape.Goalie, RinkShape.Learner })
            {
                ArtModel[] body = NpcArt.BuildSkater(shape);
                SkateHands hands = shape == RinkShape.Star ? SkateHands.Free : shape == RinkShape.Centre ? SkateHands.Stick : shape == RinkShape.Goalie ? SkateHands.Goalie : SkateHands.Penguin;
                foreach (SkatePoseInput input in AllPoses())
                {
                    if (input.Hands != hands) continue;
                    NpcPose pose = Solve(input);
                    float low = 0f, high = 0f, across = 0f, along = 0f;
                    for (int b = 0; b < body.Length; b++)
                    {
                        Vec3 y = pose.Axis[b], z = pose.Front[b], x = Vec3.Cross(y, z), p = pose.Position[b];
                        foreach (ArtPart part in body[b].Parts)
                        {
                            foreach (Vec3 v in part.Vertices)
                            {
                                Vec3 w = p + x * v.X + y * v.Y + z * v.Z;
                                low = Math.Min(low, w.Y);
                                high = Math.Max(high, w.Y);
                                across = Math.Max(across, Math.Abs(w.X));
                                along = Math.Max(along, Math.Abs(w.Z));
                            }
                        }
                    }
                    string what = $"{shape} go {input.Go} stride {input.Stride} lean {input.Lean} down {input.Down} wobble {input.Wobble} spin {input.Spin} glide {input.Glide} swing {input.Swing} up {input.StickUp} lunge {input.Lunge}";
                    // A skirt sat on spreads out a little under it; nothing else does
                    Assert.Greater(low, shape == RinkShape.Star ? -0.1f : -0.07f, what + ": under the ice");
                    // NpcRider.BodyBounds
                    Assert.Less(high, 2.9f, what);
                    Assert.Less(across, 2.15f, what);
                    Assert.Less(along, 1.8f, what);
                }
            }
        }

        [Test]
        public void ThePuck_LiesAtTheSticksBlade()
        {
            var player = new HockeyPlayer { Team = 0, Slot = 0 };
            foreach (float yaw in new[] { 0f, 1.1f, -2.5f })
            foreach (float skated in new[] { 0f, 0.8f, 2.2f })
            {
                player.Body.Place(3f, -4f, yaw);
                player.Body.Skated = skated;
                NpcPose pose = Solve(RinkPose.Of(player, 1f, 0.3f));
                Vec3 blade = P(pose, NpcBone.PoleR) - A(pose, NpcBone.PoleR) * NpcPose.StickLength;
                Assert.That(blade.Y, Is.InRange(-0.01f, 0.08f), "on the ice");
                float x = 3f + blade.X * MathF.Cos(yaw) + blade.Z * MathF.Sin(yaw), z = -4f - blade.X * MathF.Sin(yaw) + blade.Z * MathF.Cos(yaw);
                HockeySim.BladeOf(player.Body, NpcPose.BladeAhead, NpcPose.BladeRight, out float bx, out float bz);
                Assert.Less(MathF.Sqrt((x - bx) * (x - bx) + (z - bz) * (z - bz)), 0.25f);
            }
        }

        [Test]
        public void AFamilysHands_Meet()
        {
            var group = new SkaterGroup(new SkaterGroupPlan { Kind = SkaterGroupKind.Family, Z = 40f, People = 3, Start = 0.3f });
            for (int i = 0; i < 240; i++) group.Step(1f / 60f, new SkateWorld());
            Vec3 Hand(int who, bool left)
            {
                Skater s = group.Skaters[who];
                float size = RinkLooks.Get(RinkLooks.OfSkater(s.Role, who, 0)).Size;
                NpcPose pose = Solve(RinkPose.Of(s, size, 0.5f));
                NpcBone forearm = left ? NpcBone.ForearmL : NpcBone.ForearmR;
                Vec3 h = (P(pose, forearm) + A(pose, forearm) * NpcRig.ForearmLength) * size;
                float yaw = s.Body.Yaw;
                return new Vec3(s.Body.X + h.X * MathF.Cos(yaw) + h.Z * MathF.Sin(yaw), h.Y, s.Body.Z - h.X * MathF.Sin(yaw) + h.Z * MathF.Cos(yaw));
            }
            Assert.Less((Hand(0, false) - Hand(1, true)).Length, 0.2f, "the child's left hand is held");
            Assert.Less((Hand(1, false) - Hand(2, true)).Length, 0.2f, "and the right");
        }

        [Test]
        public void AStride_NeverJumps()
        {
            foreach (SkateHands hands in new[] { SkateHands.Free, SkateHands.Stick })
            {
                NpcPose last = null;
                for (float stride = 0f; stride < 13f; stride += 0.05f)
                {
                    NpcPose pose = Solve(new SkatePoseInput { Hands = hands, Go = 1f, Stride = stride, Time = stride });
                    if (last != null)
                    {
                        for (int b = 0; b < NpcRig.BoneCount; b++) Assert.Less((pose.Position[b] - last.Position[b]).Length, 0.05f, hands + " " + (NpcBone)b + " at " + stride);
                    }
                    last = pose;
                }
            }
        }
    }
}
