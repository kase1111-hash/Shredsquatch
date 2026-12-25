using System;
using NUnit.Framework;
using Shredsquatch.Art;
using Shredsquatch.Npc;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// The riders' procedural poses: limbs keep their lengths, feet stay on the skis or the board,
    /// the body leans into turns and crouches, poles never go through the snow, and the gestures
    /// (a cheer, a shaken fist) read from a distance. The mugged business mogul sits in the snow
    /// and somersaults without going into it. The patrol's snowmobile has its rider's hands on the bars and boots
    /// on the boards, and people on foot stand, walk without sliding, sit on a bench and lie on a rescue sled.
    /// </summary>
    [TestFixture]
    public class NpcPoseTests
    {
        private static readonly NpcGesture[] Gestures =
        {
            NpcGesture.None, NpcGesture.FistShake, NpcGesture.Flail, NpcGesture.Cheer, NpcGesture.Flinch, NpcGesture.Wave, NpcGesture.Throw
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
                    Time = 0.3f + lean, LookYaw = lean * 2f,
                    Wobble = style == NpcStyle.Skier && goofy ? 1f : 0f    // goofy is a boarder's: a skier wobbles instead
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
                        Assert.AreEqual(NpcRig.SkiSpread + NpcPose.PlowSpread * input.Wobble, Math.Abs(ankle.X), 0.01f, "skis stay side by side");
                        if (input.Lean == 0f) Assert.AreEqual(input.Wobble > 0f ? NpcPose.PlowTurn : 0f, Math.Abs(MathF.Atan2(pose.Front[(int)foot].X, pose.Front[(int)foot].Z)), 0.02f,
                            "parallel, or in a snowplow");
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

        // Each sledder at work: leaning, cheering, turned round in a tube
        private static System.Collections.Generic.IEnumerable<(NpcArchetype, NpcPoseInput)> Sledding()
        {
            foreach (NpcArchetype kind in new[] { NpcArchetype.SledKid, NpcArchetype.TubeRider, NpcArchetype.TobogganPair })
            foreach (float lean in new[] { -0.8f, 0f, 0.5f })
            foreach (float crouch in new[] { 0f, 0.6f })
            foreach (float spin in new[] { 0f, 2.5f })
            foreach (NpcGesture gesture in Gestures)
            {
                yield return (kind, new NpcPoseInput
                {
                    Style = NpcArchetypes.Get(kind).Style, Lean = lean, Crouch = crouch, Spin = spin, Time = 0.7f + lean,
                    Gesture = gesture, GestureWeight = 1f, GestureSide = 1f, LookYaw = lean
                });
            }
        }

        [Test]
        public void Sledders_SitOnTheirSleds_OnTheSnow_WithEveryLimbWhole()
        {
            foreach ((NpcArchetype kind, NpcPoseInput input) in Sledding())
            {
                NpcPose pose = Solve(input);
                string what = $"{kind} lean {input.Lean} spin {input.Spin} {input.Gesture}";
                for (int i = 0; i < NpcRig.BoneCount; i++)
                {
                    Assert.IsTrue(Finite(pose.Position[i]), what);
                    Assert.AreEqual(1f, pose.Axis[i].Length, 1e-3f, what);
                    Assert.AreEqual(1f, pose.Front[i].Length, 1e-3f, what);
                    Assert.AreEqual(0f, Vec3.Dot(pose.Axis[i], pose.Front[i]), 1e-3f, what);
                }
                Assert.AreEqual(NpcRig.ThighLength, Distance(P(pose, NpcBone.ShinL), P(pose, NpcBone.ThighL)), 2e-3f, what);
                Assert.AreEqual(NpcRig.ShinLength, Distance(P(pose, NpcBone.FootR), P(pose, NpcBone.ShinR)), 2e-3f, what);
                Assert.That(P(pose, NpcBone.Torso).Y, Is.InRange(0.12f, 0.40f), what + ": sat low");
                Assert.Greater(P(pose, NpcBone.Head).Y, P(pose, NpcBone.Torso).Y + 0.35f, what + ": and up straight");
            }

            // Nobody and nothing goes into the snow, but for a runner's edge in a hard turn
            foreach (NpcArchetype kind in new[] { NpcArchetype.SledKid, NpcArchetype.TubeRider, NpcArchetype.TobogganPair })
            {
                ArtModel[] body = NpcArt.BuildBody(kind);
                foreach (float lean in new[] { -0.8f, 0f, 0.8f })
                {
                    NpcPose pose = Solve(new NpcPoseInput { Style = NpcArchetypes.Get(kind).Style, Lean = lean, Crouch = 0.3f });
                    Assert.That(Lowest(pose, body, v => v, out string where), Is.InRange(-0.035f, 0.005f), $"{kind} lean {lean}: {where}");
                }
            }
        }

        [Test]
        public void Sledders_HoldOn_UntilTheyWave_AndPutTheirBootsWhereTheyBelong()
        {
            NpcPose sled = Solve(Riding(NpcStyle.Sled)), tube = Solve(Riding(NpcStyle.Tube)), toboggan = Solve(Riding(NpcStyle.Toboggan));
            foreach (bool left in new[] { true, false })
            {
                float side = left ? -1f : 1f;
                Assert.Less(Distance(Hand(sled, left), new Vec3(side * NpcRig.SledRopeX, NpcRig.SledRopeY, NpcRig.SledRopeZ)), 0.04f, "the rope");
                Assert.Less(Distance(Hand(tube, left), new Vec3(side * NpcRig.TubeHandleX, NpcRig.TubeHandleY, NpcRig.TubeHandleZ)), 0.06f, "the handle");
                Assert.Less(Distance(Hand(toboggan, left), new Vec3(side * NpcRig.TobogganRopeX, NpcRig.TobogganRopeY, NpcRig.TobogganRopeZ)), 0.04f, "the rope");

                Vec3 boot = P(sled, left ? NpcBone.FootL : NpcBone.FootR);
                Assert.That(boot.Z, Is.InRange(NpcRig.SledBarZ - 0.2f, NpcRig.SledBarZ), "against the front bar");
                Assert.Greater(P(tube, left ? NpcBone.FootL : NpcBone.FootR).Z, NpcRig.TubeRing + NpcRig.TubeThick, "over the rim");
                Assert.Less(P(toboggan, left ? NpcBone.FootL : NpcBone.FootR).Y, 0.25f, "on the boards");
            }

            foreach (NpcStyle style in new[] { NpcStyle.Sled, NpcStyle.Tube, NpcStyle.Toboggan })
            {
                NpcPoseInput wave = Riding(style);
                wave.Gesture = NpcGesture.Wave;
                wave.GestureWeight = 1f;
                NpcPose waving = Solve(wave);
                Assert.Greater(Hand(waving, false).Y, P(waving, NpcBone.Head).Y, style + ": the hand goes up");
                Assert.AreEqual(0f, Distance(Hand(waving, true), Hand(Solve(Riding(style)), true)), 1e-3f, style + ": the other holds on");
            }
        }

        [Test]
        public void ATube_GoesRoundWithItsRider_WhoStillLooksWhereTheyWant()
        {
            NpcPoseInput still = Riding(NpcStyle.Tube), turned = still;
            turned.Spin = 0.5f * MathF.PI;
            NpcPose a = Solve(still), b = Solve(turned);
            Assert.Greater(b.Front[(int)NpcBone.Board].X, 0.99f, "a quarter turn to the right");
            Assert.AreEqual(P(a, NpcBone.FootL).Z, P(b, NpcBone.FootL).X, 1e-3f);
            Assert.AreEqual(P(a, NpcBone.FootL).Y, P(b, NpcBone.FootL).Y, 1e-3f);

            // Down the hill still, as far as a neck goes; round the back it gives up and faces its own way
            Assert.Greater(b.Front[(int)NpcBone.Head].Z, 0.2f);
            turned.Spin = 2f * MathF.PI;
            for (int i = 0; i < NpcRig.BoneCount; i++) Assert.Less(Distance(Solve(turned).Position[i], a.Position[i]), 1e-3f, "once round is where it began");
        }

        // The lowest point of a posed body, every vertex put in its bone's frame and then moved
        // (the somersault); where says which bone it is on
        private static float Lowest(NpcPose pose, ArtModel[] body, Func<Vec3, Vec3> move, out string where)
        {
            float lowest = float.MaxValue;
            where = "";
            for (int b = 0; b < body.Length; b++)
            {
                Vec3 y = pose.Axis[b], z = pose.Front[b], x = Vec3.Cross(y, z), p = pose.Position[b];
                foreach (ArtPart part in body[b].Parts)
                {
                    foreach (Vec3 v in part.Vertices)
                    {
                        Vec3 w = move(p + x * v.X + y * v.Y + z * v.Z);
                        if (w.Y < lowest)
                        {
                            lowest = w.Y;
                            where = ((NpcBone)b).ToString();
                        }
                    }
                }
            }
            return lowest;
        }

        [Test]
        public void SatInTheSnow_HeRestsOnHisSeatAndBoots_KneesUp()
        {
            ArtModel[] body = NpcArt.BuildBody(NpcArchetype.BusinessMogul, NpcKit.NoSkis);
            foreach (float lookYaw in new[] { -1.3f, 0f, 1.3f })
            foreach (NpcGesture gesture in new[] { NpcGesture.None, NpcGesture.FistShake })
            {
                NpcPose pose = Solve(new NpcPoseInput
                {
                    Style = NpcStyle.Skier, Crouch = 0.35f, Stand = 1f, Down = 1f, LookYaw = lookYaw,
                    Gesture = gesture, GestureWeight = 1f, GestureSide = 1f, Time = 0.4f
                });

                string what = $"look {lookYaw} {gesture}";
                Assert.That(Lowest(pose, body, v => v, out string where), Is.InRange(-0.03f, 0.03f), what + ": " + where);
                Assert.That(P(pose, NpcBone.ShinL).Y, Is.InRange(0.3f, 0.5f), what + ": knees up");
                Assert.Greater(P(pose, NpcBone.FootL).Z, P(pose, NpcBone.Torso).Z + 0.4f, what + ": feet out ahead");
            }

            // Down 0 is the riding pose, bit for bit
            NpcPose riding = Solve(new NpcPoseInput { Style = NpcStyle.Skier, Crouch = 0.4f, Lean = 0.3f, PlantLeft = 0.5f });
            NpcPose zero = Solve(new NpcPoseInput { Style = NpcStyle.Skier, Crouch = 0.4f, Lean = 0.3f, PlantLeft = 0.5f, Down = 0f });
            for (int i = 0; i < NpcRig.BoneCount; i++)
            {
                Assert.AreEqual(0f, Distance(riding.Position[i], zero.Position[i]), 1e-6f, ((NpcBone)i).ToString());
            }
        }

        [Test]
        public void GoingDown_KeepsEveryLimbWhole()
        {
            foreach (float down in new[] { 0.25f, 0.5f, 0.75f, 1f })
            foreach (float lean in new[] { -0.8f, 0f, 0.8f })
            foreach (float stand in new[] { 0f, 1f })
            {
                NpcPose pose = Solve(new NpcPoseInput { Style = NpcStyle.Skier, Crouch = 0.5f, Lean = lean, Stand = stand, Down = down, Tuck = 0.5f });
                string what = $"down {down} lean {lean} stand {stand}";
                for (int i = 0; i < NpcRig.BoneCount; i++)
                {
                    Assert.IsTrue(Finite(pose.Position[i]), what + " " + (NpcBone)i);
                    Assert.AreEqual(1f, pose.Axis[i].Length, 1e-3f, what);
                }
                Assert.AreEqual(NpcRig.ThighLength, Distance(P(pose, NpcBone.ShinL), P(pose, NpcBone.ThighL)), 0.02f, what);
                Assert.AreEqual(NpcRig.ShinLength, Distance(P(pose, NpcBone.FootR), P(pose, NpcBone.ShinR)), 0.02f, what);
            }
        }

        [Test]
        public void TheSomersault_KeepsHimOutOfTheSnow()
        {
            // NpcRider turns the rig once forward about MogulRules' pivot (Unity's rotation about
            // +X: y' = y cos - z sin, z' = y sin + z cos) and lifts it, while the pose curls up
            ArtModel[] body = NpcArt.BuildBody(NpcArchetype.BusinessMogul, NpcKit.NoSkis);
            float pivotY = MogulRules.PivotHeight, pivotZ = MogulRules.PivotForward;
            for (float t = 0f; t <= MogulRules.TumbleSeconds + 0.1f; t += 1f / 60f)
            {
                NpcPose pose = Solve(new NpcPoseInput { Style = NpcStyle.Skier, Crouch = 0.45f, Down = MogulRules.Curl(t), Time = t });

                float angle = MogulRules.TumbleAngle(t) * MathF.PI / 180f;
                float lift = MogulRules.TumbleLift(t);
                float c = MathF.Cos(angle), s = MathF.Sin(angle);
                float lowest = Lowest(pose, body, v =>
                {
                    float y = v.Y - pivotY, z = v.Z - pivotZ;
                    return new Vec3(v.X, y * c - z * s + pivotY + lift, y * s + z * c + pivotZ);
                }, out string where);
                Assert.GreaterOrEqual(lowest, -0.03f, $"t {t:0.00}: {where}");
            }
        }

        private static void CheckLimbs(NpcPose pose, string what)
        {
            for (int i = 0; i < NpcRig.BoneCount; i++)
            {
                Assert.IsTrue(Finite(pose.Position[i]) && Finite(pose.Axis[i]) && Finite(pose.Front[i]), what + " " + (NpcBone)i);
                Assert.AreEqual(1f, pose.Axis[i].Length, 1e-3f, what + " " + (NpcBone)i);
                Assert.AreEqual(1f, pose.Front[i].Length, 1e-3f, what + " " + (NpcBone)i);
                Assert.AreEqual(0f, Vec3.Dot(pose.Axis[i], pose.Front[i]), 1e-3f, what + " " + (NpcBone)i);
            }
            Assert.AreEqual(NpcRig.ThighLength, Distance(P(pose, NpcBone.ThighL), P(pose, NpcBone.ShinL)), 5e-3f, what);
            Assert.AreEqual(NpcRig.ThighLength, Distance(P(pose, NpcBone.ThighR), P(pose, NpcBone.ShinR)), 5e-3f, what);
            Assert.AreEqual(NpcRig.ShinLength, Distance(P(pose, NpcBone.ShinL), P(pose, NpcBone.FootL)), 5e-3f, what);
            Assert.AreEqual(NpcRig.ShinLength, Distance(P(pose, NpcBone.ShinR), P(pose, NpcBone.FootR)), 5e-3f, what);
            Assert.AreEqual(NpcRig.UpperArmLength, Distance(P(pose, NpcBone.UpperArmL), P(pose, NpcBone.ForearmL)), 5e-3f, what);
            Assert.AreEqual(NpcRig.UpperArmLength, Distance(P(pose, NpcBone.UpperArmR), P(pose, NpcBone.ForearmR)), 5e-3f, what);
        }

        [Test]
        public void TheSnowmobilesRider_HoldsTheBars_BootsOnTheBoards()
        {
            foreach (float lean in new[] { -0.8f, 0f, 0.8f })
            foreach (float stand in new[] { 0f, 1f })
            {
                string what = $"lean {lean} stand {stand}";
                NpcPose pose = Solve(new NpcPoseInput { Style = NpcStyle.Snowmobile, Lean = lean, Crouch = 0.2f, Stand = stand, Time = 0.7f });
                CheckLimbs(pose, what);

                // Measured in the machine's own frame, which tips a little into the turn
                Vec3 up = A(pose, NpcBone.Board), right = Vec3.Cross(up, pose.Front[(int)NpcBone.Board]);
                Assert.Greater(up.Y, 0.98f, what + ": it hardly tips");
                Assert.AreEqual(0f, P(pose, NpcBone.Board).Length, 1e-5f, what + ": it stands on the snow");
                foreach (bool left in new[] { true, false })
                {
                    float side = left ? -1f : 1f;
                    var grip = new Vec3(side * NpcRig.SledGripX, NpcRig.SledGripY, NpcRig.SledGripZ);
                    Vec3 hand = Hand(pose, left);
                    var held = new Vec3(Vec3.Dot(hand, right), Vec3.Dot(hand, up), hand.Z);
                    Assert.Less(Distance(grip, held), 0.06f, what + ": a hand on each grip");

                    Vec3 ankle = P(pose, left ? NpcBone.FootL : NpcBone.FootR);
                    Assert.AreEqual(NpcRig.SledBoardHeight + NpcPose.SitAnkleHeight, Vec3.Dot(ankle, up), 0.01f, what + ": a boot on each board");
                    Assert.AreEqual(side * NpcRig.SledBoardX, Vec3.Dot(ankle, right), 0.01f, what);
                }
                Assert.AreEqual(NpcRig.SledSeatHeight + NpcPose.BenchPelvis, Vec3.Dot(P(pose, NpcBone.Torso), up), 0.03f, what + ": sat on the seat");
            }

            // It leans into the turn, waves with one hand and keeps the other on the bar
            Assert.Greater(P(Solve(Riding(NpcStyle.Snowmobile, 0.6f)), NpcBone.Head).X, 0.1f);
            Assert.Less(P(Solve(Riding(NpcStyle.Snowmobile, -0.6f)), NpcBone.Head).X, -0.1f);
            NpcPoseInput wave = Riding(NpcStyle.Snowmobile);
            wave.Gesture = NpcGesture.Wave;
            wave.GestureWeight = 1f;
            NpcPose waving = Solve(wave);
            Assert.Greater(Hand(waving, false).Y, P(waving, NpcBone.Head).Y, "the right hand is up");
            Assert.AreEqual(NpcRig.SledGripY, Hand(waving, true).Y, 0.03f, "the left holds on");
        }

        [Test]
        public void TheSnowmobilesBeacon_Turns_AndItsFlagFliesBack()
        {
            float seen = 0f;
            float last = 0f;
            for (int i = 0; i < 30; i++)
            {
                NpcPoseInput input = Riding(NpcStyle.Snowmobile);
                input.Time = i / 60f;
                NpcPose pose = Solve(input);
                Vec3 lamp = pose.Front[(int)NpcBone.PoleR];
                float yaw = MathF.Atan2(lamp.X, lamp.Z);
                if (i > 0)
                {
                    float step = yaw - last;
                    if (step < 0f) step += 2f * MathF.PI;
                    Assert.Less(step, 0.5f, "a steady turn");
                    seen += step;
                }
                last = yaw;

                Assert.AreEqual(1f, A(pose, NpcBone.PoleR).Y, 1e-3f, "the mast stands");
                Assert.Less(A(pose, NpcBone.PoleL).Z, -0.05f, "the flag's pole bends back in the wind");
                Assert.Greater(A(pose, NpcBone.PoleL).Y, 0.9f);
            }
            Assert.AreEqual(2f * MathF.PI, seen, 0.5f, "once round in half a second");
        }

        [Test]
        public void OnFoot_EveryoneStandsAndWalks_WithTheirSolesOnTheFloor()
        {
            for (int a = 0; a < NpcArchetypes.Count; a++)
            {
                var archetype = (NpcArchetype)a;
                ArtModel[] body = NpcArt.BuildBody(archetype, NpcKit.OnFoot);
                NpcPose standing = Solve(new NpcPoseInput { Style = NpcStyle.OnFoot });
                CheckLimbs(standing, archetype.ToString());
                Assert.AreEqual(0f, Lowest(standing, body, v => v, out string where), 0.02f, $"{archetype} stands: {where}");
                Assert.AreEqual(NpcPose.SitAnkleHeight, P(standing, NpcBone.FootL).Y, 1e-3f, "the ankles at sole height");
                Assert.AreEqual(NpcPose.SitAnkleHeight, P(standing, NpcBone.FootR).Y, 1e-3f);
                Assert.Greater(P(standing, NpcBone.Head).Y, 1.3f, archetype + " stands up straight");
            }

            // Once round is two steps: a foot on the floor stays put while the body goes over it
            ArtModel[] walker = NpcArt.BuildBody(NpcArchetype.PatrolSkier, NpcKit.OnFoot);
            foreach (float walk in new[] { 0.5f, 1f })
            {
                NpcPose before = null;
                const int frames = 60;
                int planted = 0;
                for (int i = 0; i <= frames; i++)
                {
                    float stride = 2f * MathF.PI * i / frames + 0.001f;
                    NpcPose pose = Solve(new NpcPoseInput { Style = NpcStyle.OnFoot, Walk = walk, Stride = stride });
                    string what = $"walk {walk} stride {stride:0.0}";
                    CheckLimbs(pose, what);
                    Assert.AreEqual(0f, Lowest(pose, walker, v => v, out string where), 0.02f, what + ": " + where);

                    float low = Math.Min(P(pose, NpcBone.FootL).Y, P(pose, NpcBone.FootR).Y);
                    Assert.AreEqual(NpcPose.SitAnkleHeight, low, 1e-3f, what + ": one foot is always down");
                    if (before != null)
                    {
                        foreach (NpcBone foot in new[] { NpcBone.FootL, NpcBone.FootR })
                        {
                            if (P(pose, foot).Y > NpcPose.SitAnkleHeight + 1e-4f || P(before, foot).Y > NpcPose.SitAnkleHeight + 1e-4f) continue;
                            float back = P(before, foot).Z - P(pose, foot).Z;
                            Assert.AreEqual(walk * NpcPose.WalkStride / frames, back, 2e-3f, what + ": the foot does not slide");
                            planted++;
                        }
                    }
                    before = pose;
                }
                Assert.GreaterOrEqual(planted, frames - 4, "a foot down nearly all the time");
            }

            // The arms swing against the legs
            NpcPose step = Solve(new NpcPoseInput { Style = NpcStyle.OnFoot, Walk = 1f, Stride = 0.001f });
            Assert.Greater(P(step, NpcBone.FootL).Z, 0.2f, "left foot ahead");
            Assert.Greater(Hand(step, false).Z, Hand(step, true).Z + 0.15f, "right hand ahead");
        }

        [Test]
        public void OnFoot_SatOnABench_TheSeatHoldsThem_AndTheirBootsAreOnTheFloor()
        {
            ArtModel[] body = NpcArt.BuildBody(NpcArchetype.OldTimer, NpcKit.OnFoot);
            foreach (float seat in new[] { 0f, 0.40f, 0.48f })
            foreach (NpcGesture gesture in Gestures)
            {
                NpcPose pose = Solve(new NpcPoseInput
                {
                    Style = NpcStyle.OnFoot, Sit = 1f, SeatHeight = seat, Walk = 1f, Stride = 1f, Gesture = gesture, GestureWeight = 1f, GestureSide = 1f
                });
                string what = $"seat {seat} {gesture}";
                CheckLimbs(pose, what);
                float top = seat > 0f ? seat : NpcPose.BenchHeight;
                Assert.AreEqual(top + NpcPose.BenchPelvis, P(pose, NpcBone.Torso).Y, 1e-3f, what);
                Assert.AreEqual(0f, Lowest(pose, body, v => v, out string where), 0.02f, what + ": " + where);
                Assert.Greater(P(pose, NpcBone.FootL).Z, 0.3f, what + ": boots ahead of the bench");
                Assert.Greater(P(pose, NpcBone.ShinL).Z, 0.3f, what + ": knees over them");
                Assert.AreEqual(top, P(pose, NpcBone.ShinL).Y - 0.08f, 0.09f, what + ": thighs level on the seat");
            }
        }

        [Test]
        public void OnFoot_HandsGoOutToAFire_AndOneGoesWithTheTalk()
        {
            for (int i = 0; i < 40; i++)
            {
                var input = new NpcPoseInput { Style = NpcStyle.OnFoot, Gesture = NpcGesture.Warm, GestureWeight = 1f, GestureSide = 1f, Time = i * 0.13f };
                NpcPose warm = Solve(input);
                float shoulder = P(warm, NpcBone.UpperArmL).Y;
                foreach (bool left in new[] { true, false })
                {
                    Vec3 hand = Hand(warm, left);
                    Assert.Greater(hand.Z, 0.3f, "out ahead");
                    Assert.That(hand.Y, Is.InRange(shoulder - 0.35f, shoulder), "below the shoulder");
                    Assert.Less(Math.Abs(hand.X), 0.3f, "side by side");
                }

                input.Gesture = NpcGesture.Talk;
                NpcPose talking = Solve(input);
                Assert.Greater(Hand(talking, false).Z, 0.2f, "one hand up in front");
                Assert.Less(Hand(talking, true).Y, shoulder - 0.4f, "the other hangs");
            }
        }

        [Test]
        public void OnFoot_AThrow_GoesFarBack_ThenOverTheHead_AndThrough()
        {
            NpcPose At(float through)
            {
                return Solve(new NpcPoseInput { Style = NpcStyle.OnFoot, Gesture = NpcGesture.Throw, GestureWeight = 1f, GestureSide = 1f, Throw = through });
            }

            NpcPose held = At(0f), back = At(NpcPose.ThrowBack), over = At(NpcPose.ThrowOver), end = At(1f);
            float head = P(held, NpcBone.Head).Y;
            Assert.Greater(Hand(held, false).Z, 0.15f, "the ball at the chest");
            Assert.Less(Hand(back, false).Z, -0.15f, "the arm right back");
            Assert.Greater(Hand(back, true).Z, 0.2f, "the other points at who is to have it");
            Assert.Greater(Hand(over, false).Y, head, "let go over the head");
            Assert.Greater(Hand(over, false).Z, Hand(back, false).Z + 0.25f);
            Assert.Less(Hand(end, false).Y, head - 0.55f, "and through");

            // It goes on without a jump, back slowly and over fast
            Vec3 last = Hand(held, false);
            float slowest = 0f, fastest = 0f;
            for (int i = 1; i <= 100; i++)
            {
                Vec3 hand = Hand(At(i / 100f), false);
                float step = (hand - last).Length;
                Assert.Less(step, 0.14f, "at " + i);
                if (i <= 60) slowest = Math.Max(slowest, step); else fastest = Math.Max(fastest, step);
                last = hand;
            }
            Assert.Greater(fastest, slowest * 1.5f);
        }

        [Test]
        public void OnFoot_LyingOnTheirBack_FaceUp_FlatOnTheSled()
        {
            int flat = 0;
            for (int a = 0; a < NpcArchetypes.Count; a++)
            {
                var archetype = (NpcArchetype)a;
                if (!NpcArt.LiesFlat(archetype)) continue;
                flat++;
                ArtModel[] body = NpcArt.BuildBody(archetype, NpcKit.OnFoot);
                foreach (NpcGesture gesture in Gestures)
                foreach (float look in new[] { -1.2f, 0f, 1.2f })
                {
                    NpcPose pose = Solve(new NpcPoseInput
                    {
                        Style = NpcStyle.OnFoot, Lie = 1f, Gesture = gesture, GestureWeight = 1f, GestureSide = 1f, LookYaw = look, Time = 0.4f
                    });
                    string what = $"{archetype} {gesture} look {look}";
                    CheckLimbs(pose, what);
                    Assert.AreEqual(0f, Lowest(pose, body, v => v, out string where), 0.05f, what + ": " + where);
                    Assert.Less(P(pose, NpcBone.Head).Z, P(pose, NpcBone.Torso).Z - 0.4f, what + ": the head toward -Z");
                    Assert.Greater(P(pose, NpcBone.FootL).Z, P(pose, NpcBone.Torso).Z + 0.5f, what + ": the boots toward +Z");
                    Assert.Greater(pose.Front[(int)NpcBone.Torso].Y, 0.99f, what + ": the chest up");
                    if (look == 0f) Assert.Greater(pose.Front[(int)NpcBone.Head].Y, 0.9f, what + ": and the face");
                    Assert.Less(P(pose, NpcBone.ShinL).Y, 0.35f, what + ": flat enough for a blanket");

                    // It fits the bed the constants promise
                    Assert.GreaterOrEqual(P(pose, NpcBone.Head).Z - 2f * NpcRig.HeadRadius, -NpcPose.LieHead - 0.03f, what);
                    Assert.LessOrEqual(P(pose, NpcBone.FootL).Z + NpcPose.SitAnkleHeight, NpcPose.LieFeet + 0.01f, what);
                }
            }
            Assert.GreaterOrEqual(flat, 10);

            // A wave goes up off the bed; LookYaw turns the face toward +X
            NpcPose waving = Solve(new NpcPoseInput { Style = NpcStyle.OnFoot, Lie = 1f, Gesture = NpcGesture.Wave, GestureWeight = 1f, GestureSide = 1f });
            Assert.Greater(Hand(waving, false).Y, 0.45f);
            NpcPose looking = Solve(new NpcPoseInput { Style = NpcStyle.OnFoot, Lie = 1f, LookYaw = 1f });
            Assert.Greater(looking.Front[(int)NpcBone.Head].X, 0.6f);
        }

        [Test]
        public void OnFoot_GettingUpAndDown_KeepsEveryLimbWhole()
        {
            foreach (float part in new[] { 0f, 0.25f, 0.5f, 0.75f, 1f })
            foreach (float walk in new[] { 0f, 1f })
            {
                CheckLimbs(Solve(new NpcPoseInput { Style = NpcStyle.OnFoot, Sit = part, Walk = walk, Stride = 2f }), "sit " + part);
                CheckLimbs(Solve(new NpcPoseInput { Style = NpcStyle.OnFoot, Down = part, Walk = walk, Stride = 2f }), "down " + part);
                CheckLimbs(Solve(new NpcPoseInput { Style = NpcStyle.OnFoot, Lie = part, Walk = walk, Stride = 2f }), "lie " + part);
                CheckLimbs(Solve(new NpcPoseInput { Style = NpcStyle.OnFoot, Down = 1f, Lie = part }), "down to lying " + part);
            }
        }

        [Test]
        public void TheWobblyBeginner_FlapsItsArms_AndIsNeverStill()
        {
            var calm = new NpcPoseInput { Style = NpcStyle.Skier, Crouch = 0.3f };
            var shaky = new NpcPoseInput { Style = NpcStyle.Skier, Crouch = 0.3f, Wobble = 1f };
            float highest = 0f, lowest = 9f, left = 9f, right = -9f;
            for (int i = 0; i < 120; i++)
            {
                calm.Time = shaky.Time = i / 30f;
                NpcPose steady = Solve(calm), wobbling = Solve(shaky);
                Assert.Greater(Hand(wobbling, false).X - Hand(wobbling, true).X, Hand(steady, false).X - Hand(steady, true).X + 0.3f, "arms out wide");
                highest = Math.Max(highest, Hand(wobbling, false).Y);
                lowest = Math.Min(lowest, Hand(wobbling, false).Y);
                left = Math.Min(left, P(wobbling, NpcBone.Head).X);
                right = Math.Max(right, P(wobbling, NpcBone.Head).X);
            }
            Assert.Greater(highest - lowest, 0.15f, "the hands go up and down");
            Assert.Greater(right - left, 0.08f, "the head goes from side to side");

            // The tips are nearer each other than the boots: a snowplow
            NpcPose plow = Solve(shaky);
            Assert.Greater(FrontX(plow, NpcBone.FootL), 0.05f);
            Assert.Less(FrontX(plow, NpcBone.FootR), -0.05f);
        }

        private static float FrontX(NpcPose pose, NpcBone bone) => pose.Front[(int)bone].X;
    }
}
