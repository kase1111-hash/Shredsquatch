using System;
using NUnit.Framework;
using Shredsquatch.Art;
using Shredsquatch.Npc;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// The riders' procedural poses: limbs keep their lengths, feet stay on the skis or the board,
    /// the body leans into turns and crouches, poles never go through the snow, and the gestures
    /// (a cheer, a shaken fist) read from a distance.
    /// </summary>
    [TestFixture]
    public class NpcPoseTests
    {
        private static readonly NpcGesture[] Gestures =
        {
            NpcGesture.None, NpcGesture.FistShake, NpcGesture.Flail, NpcGesture.Cheer, NpcGesture.Flinch, NpcGesture.Wave
        };

        private static NpcPoseInput Riding(NpcStyle style, float lean = 0f, float crouch = 0.3f)
        {
            return new NpcPoseInput { Style = style, Lean = lean, Crouch = crouch, Time = 0.4f, GestureSide = 1f };
        }

        private static NpcPose Solve(NpcPoseInput input)
        {
            var pose = new NpcPose();
            pose.Solve(input);
            return pose;
        }

        private static Vec3 P(NpcPose pose, NpcBone bone) => pose.Position[(int)bone];
        private static Vec3 A(NpcPose pose, NpcBone bone) => pose.Axis[(int)bone];

        private static float Distance(Vec3 a, Vec3 b) => (a - b).Length;

        private static Vec3 Hand(NpcPose pose, bool left)
        {
            NpcBone forearm = left ? NpcBone.ForearmL : NpcBone.ForearmR;
            return P(pose, forearm) + A(pose, forearm) * NpcRig.ForearmLength;
        }

        private static bool Finite(Vec3 v)
        {
            return !float.IsNaN(v.X) && !float.IsNaN(v.Y) && !float.IsNaN(v.Z)
                && !float.IsInfinity(v.X) && !float.IsInfinity(v.Y) && !float.IsInfinity(v.Z);
        }

        // Every pose the riders can strike, more or less
        private static System.Collections.Generic.IEnumerable<NpcPoseInput> AllPoses()
        {
            foreach (NpcStyle style in new[] { NpcStyle.Skier, NpcStyle.Boarder })
            foreach (bool goofy in new[] { false, true })
            foreach (float lean in new[] { -1.2f, -0.8f, -0.3f, 0f, 0.45f, 0.8f })
            foreach (float crouch in new[] { 0f, 0.5f, 1f })
            foreach (float stand in new[] { 0f, 1f })
            foreach (NpcGesture gesture in Gestures)
            foreach (float weight in new[] { 0.5f, 1f })
            {
                yield return new NpcPoseInput
                {
                    Style = style, Goofy = goofy, Lean = lean, Crouch = crouch, Stand = stand,
                    Tuck = style == NpcStyle.Skier && stand == 0f ? crouch : 0f,
                    PlantLeft = lean < 0f ? 1f : 0f, PlantRight = lean > 0f ? 0.6f : 0f,
                    Gesture = gesture, GestureWeight = weight, GestureSide = lean >= 0f ? 1f : -1f,
                    Time = 0.3f + lean, LookYaw = lean * 2f
                };
            }
        }

        [Test]
        public void EveryBone_HasASquareFrame_AndLimbsKeepTheirLengths()
        {
            int poses = 0;
            foreach (NpcPoseInput input in AllPoses())
            {
                NpcPose pose = Solve(input);
                poses++;
                for (int i = 0; i < NpcRig.BoneCount; i++)
                {
                    Assert.IsTrue(Finite(pose.Position[i]) && Finite(pose.Axis[i]) && Finite(pose.Front[i]), ((NpcBone)i).ToString());
                    Assert.AreEqual(1f, pose.Axis[i].Length, 1e-3f, ((NpcBone)i).ToString());
                    Assert.AreEqual(1f, pose.Front[i].Length, 1e-3f, ((NpcBone)i).ToString());
                    Assert.AreEqual(0f, Vec3.Dot(pose.Axis[i], pose.Front[i]), 1e-3f, ((NpcBone)i).ToString());
                }

                foreach (bool left in new[] { true, false })
                {
                    NpcBone thigh = left ? NpcBone.ThighL : NpcBone.ThighR;
                    NpcBone shin = left ? NpcBone.ShinL : NpcBone.ShinR;
                    NpcBone foot = left ? NpcBone.FootL : NpcBone.FootR;
                    NpcBone upper = left ? NpcBone.UpperArmL : NpcBone.UpperArmR;
                    NpcBone forearm = left ? NpcBone.ForearmL : NpcBone.ForearmR;

                    Assert.AreEqual(NpcRig.ThighLength, Distance(P(pose, thigh), P(pose, shin)), 2e-3f, "thigh");
                    Assert.AreEqual(NpcRig.ShinLength, Distance(P(pose, shin), P(pose, foot)), 2e-3f, "shin");
                    Assert.AreEqual(NpcRig.UpperArmLength, Distance(P(pose, upper), P(pose, forearm)), 2e-3f, "upper arm");

                    // Each limb bone points at the next joint
                    Vec3 thighDir = (P(pose, shin) - P(pose, thigh)) * (1f / NpcRig.ThighLength);
                    Assert.Greater(Vec3.Dot(thighDir, A(pose, thigh)), 0.999f);
                }
            }
            Assert.Greater(poses, 1000);
        }

        [Test]
        public void TheFeet_StayOnTheSkisOrTheBoard_OnTheSnow()
        {
            foreach (NpcPoseInput input in AllPoses())
            {
                NpcPose pose = Solve(input);
                foreach (NpcBone foot in new[] { NpcBone.FootL, NpcBone.FootR })
                {
                    Vec3 ankle = P(pose, foot);
                    Vec3 up = A(pose, foot);
                    Assert.Greater(up.Y, 0.75f, "a ski or board never tips past its edge");

                    // The sole sits on the ski or the deck, which sits on the snow
                    Vec3 sole = ankle - up * (NpcRig.AnkleHeight - NpcRig.DeckHeight);
                    Vec3 base_ = sole - up * NpcRig.DeckHeight;
                    if (input.Style == NpcStyle.Skier)
                    {
                        Assert.AreEqual(0f, base_.Y, 0.03f, $"{input.Style} {foot}: ski off the snow");
                        Assert.AreEqual(NpcRig.SkiSpread, Math.Abs(ankle.X), 0.01f, "skis stay parallel");
                    }
                    else
                    {
                        // On the board's centre line, over a binding
                        Vec3 boardUp = A(pose, NpcBone.Board);
                        Vec3 fromBoard = ankle - P(pose, NpcBone.Board);
                        Assert.AreEqual(NpcRig.AnkleHeight, Vec3.Dot(fromBoard, boardUp), 2e-3f);
                        Assert.AreEqual(NpcRig.StanceHalf, Math.Abs(fromBoard.Z), 2e-3f);
                        Assert.AreEqual(0f, P(pose, NpcBone.Board).Y, 1e-5f, "the board rides on the snow");
                    }
                }
            }
        }

        [Test]
        public void SkiPoles_NeverGoThroughTheSnow()
        {
            foreach (NpcPoseInput input in AllPoses())
            {
                if (input.Style != NpcStyle.Skier) continue;
                NpcPose pose = Solve(input);
                foreach (NpcBone pole in new[] { NpcBone.PoleL, NpcBone.PoleR })
                {
                    Vec3 tip = P(pose, pole) - A(pose, pole) * NpcRig.PoleLength;
                    Assert.GreaterOrEqual(tip.Y, -0.01f, $"{pole} lean {input.Lean} crouch {input.Crouch} {input.Gesture}");
                }
            }

            // A plant taps the snow on its side, ahead of the boots
            NpcPoseInput plant = Riding(NpcStyle.Skier, -0.5f, 0.5f);
            plant.PlantLeft = 1f;
            NpcPose planted = Solve(plant);
            Vec3 tipL = P(planted, NpcBone.PoleL) - A(planted, NpcBone.PoleL) * NpcRig.PoleLength;
            Assert.AreEqual(0f, tipL.Y, 0.05f, "on the snow");
            Assert.Greater(tipL.Z, 0f, "ahead of the boots");
            Assert.Less(tipL.X, 0f, "on the left");
        }

        [Test]
        public void TheBody_LeansIntoTheTurn_AndCrouchesLow()
        {
            foreach (NpcStyle style in new[] { NpcStyle.Skier, NpcStyle.Boarder })
            {
                Vec3 right = P(Solve(Riding(style, 0.5f)), NpcBone.Torso);
                Vec3 left = P(Solve(Riding(style, -0.5f)), NpcBone.Torso);
                Assert.Greater(right.X, 0.1f, style + ": hips inside a right turn");
                Assert.Less(left.X, -0.1f, style + ": hips inside a left turn");

                float tall = P(Solve(Riding(style, 0f, 0f)), NpcBone.Torso).Y;
                float low = P(Solve(Riding(style, 0f, 1f)), NpcBone.Torso).Y;
                Assert.Greater(tall - low, 0.15f, style + ": a crouch drops the hips");

                // The head stays on top and above the shoulders
                NpcPose upright = Solve(Riding(style));
                Assert.Greater(P(upright, NpcBone.Head).Y, P(upright, NpcBone.UpperArmL).Y, style.ToString());
                Assert.Greater(P(upright, NpcBone.Head).Y, 1.1f, style + " is a rider, not a crouching toad");
            }

            // A boarder rides sideways: chest to +X, or to -X goofy
            Assert.Greater(Solve(Riding(NpcStyle.Boarder)).Front[(int)NpcBone.Torso].X, 0.4f);
            NpcPoseInput goofy = Riding(NpcStyle.Boarder);
            goofy.Goofy = true;
            Assert.Less(Solve(goofy).Front[(int)NpcBone.Torso].X, -0.4f);

            // A skier faces down the hill
            Assert.Greater(Solve(Riding(NpcStyle.Skier)).Front[(int)NpcBone.Torso].Z, 0.7f);
        }

        [Test]
        public void Gestures_ReadFromADistance()
        {
            foreach (NpcStyle style in new[] { NpcStyle.Skier, NpcStyle.Boarder })
            {
                NpcPoseInput cheer = Riding(style);
                cheer.Gesture = NpcGesture.Cheer;
                cheer.GestureWeight = 1f;
                NpcPose cheering = Solve(cheer);
                float neck = P(cheering, NpcBone.Head).Y;
                Assert.Greater(Hand(cheering, true).Y, neck, style + ": both arms up");
                Assert.Greater(Hand(cheering, false).Y, neck, style + ": both arms up");

                foreach (float side in new[] { -1f, 1f })
                {
                    NpcPoseInput fist = Riding(style);
                    fist.Gesture = NpcGesture.FistShake;
                    fist.GestureWeight = 1f;
                    fist.GestureSide = side;
                    NpcPose shaking = Solve(fist);
                    float shakingNeck = P(shaking, NpcBone.Head).Y;
                    Assert.Greater(Hand(shaking, side < 0f).Y, shakingNeck, $"{style}: the fist goes up");
                    Assert.Less(Hand(shaking, side > 0f).Y, shakingNeck, $"{style}: the other arm stays down");
                }

                // No gesture: the hands ride low, below the neck
                NpcPose riding = Solve(Riding(style));
                Assert.Less(Hand(riding, true).Y, P(riding, NpcBone.Head).Y);
                Assert.Less(Hand(riding, false).Y, P(riding, NpcBone.Head).Y);
            }
        }

        [Test]
        public void TheHead_TurnsToLook_ButABoarderNeverLooksBackOverTheWrongShoulder()
        {
            NpcPoseInput look = Riding(NpcStyle.Skier);
            look.LookYaw = 0.8f;
            Assert.Greater(Solve(look).Front[(int)NpcBone.Head].X, 0.4f, "looks to the right");
            look.LookYaw = -0.8f;
            Assert.Less(Solve(look).Front[(int)NpcBone.Head].X, -0.4f, "looks to the left");

            // A regular boarder faces +X with its left shoulder downhill: it looks down the hill
            // or round to its toes, never back over its heels
            NpcPoseInput board = Riding(NpcStyle.Boarder);
            board.LookYaw = -1.4f;
            Vec3 face = Solve(board).Front[(int)NpcBone.Head];
            Assert.Greater(face.Z, 0.85f, "a regular boarder does not twist round to its tail side");
        }
    }
}
