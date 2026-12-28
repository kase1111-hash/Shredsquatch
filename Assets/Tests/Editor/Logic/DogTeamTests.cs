using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Shredsquatch.Art;
using Shredsquatch.Npc;
using Shredsquatch.Sleighs;
using Shredsquatch.Wildlife;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// A dogsled's team, its musher and the wands along its way: dogs that keep their feet on the snow and never jerk, lines that stay
    /// tied round any bend, hands on the bar and boots on the runners, and all of it within what a browser can skin and draw.
    /// </summary>
    [TestFixture]
    public class DogTeamTests
    {
        private const float Dt = 1f / 60f;

        // Round a circle (bend: 1/m), on snow that falls so much a metre down z
        private sealed class Round : IDogTrail
        {
            public float Bend, Grade, NoSnowFrom = float.PositiveInfinity;

            public void Place(float ahead, out float x, out float z, out float heading)
            {
                heading = Bend * ahead;
                x = Math.Abs(Bend) < 1e-5f ? 0f : (1f - MathF.Cos(heading)) / Bend;
                z = Math.Abs(Bend) < 1e-5f ? ahead : MathF.Sin(heading) / Bend;
            }

            public bool Snow(float x, float z, out float height)
            {
                height = 100f - Grade * z;
                return z < NoSnowFrom;
            }
        }

        private static DogTeamLook Look(int dogs, bool light = false, bool loose = false)
        {
            return new DogTeamLook { Dogs = dogs, Roll = 3, Colour = ShowPaint.Red, Light = light, Loose = loose };
        }

        private static readonly DogTeamLook[] Looks =
        {
            Look(6), Look(4, true), Look(8), Look(5), Look(1), Look(1, false, true), Look(3, true, true),
            new DogTeamLook { Dogs = 6, Roll = 1, Colour = ShowPaint.Blue, OwnLeader = true, Leader = DogCoat.Sandy },
            new DogTeamLook { Dogs = 1, Loose = true, OwnLeader = true, Leader = DogCoat.Sandy, Hurt = true, Colour = ShowPaint.Red }
        };

        #region A dog

        [Test]
        public void ADog_AtEverySpeed_HasItsFeetOnTheSnow_AndItsBonesSquare()
        {
            foreach (float speed in new[] { 0f, 0.8f, 3f, 6f, 8.5f, 14f, 22f })
            {
                var dog = new DogPose(0.4f);
                float lowest = float.PositiveInfinity;
                int down = 0;
                for (int i = 0; i < 400; i++)
                {
                    dog.Step(Dt, new DogMotion { Speed = speed, TurnRate = 0.3f, LookYaw = MathF.Sin(i * 0.05f) });
                    if (i < 120) continue;
                    down += dog.FootfallCount;
                    for (int leg = 0; leg < 4; leg++)
                    {
                        lowest = Math.Min(lowest, dog.Foot(leg).Y);
                        Assert.Less((dog.Foot(leg) - dog.Position[DogTeamRig.Lower(leg)]).Length, DogTeamRig.Dog.Lower(leg) + 0.002f);
                    }
                    for (int b = 0; b < DogTeamRig.DogBones; b++)
                    {
                        Assert.AreEqual(1f, dog.Axis[b].Length, 0.01f, $"{(DogBone)b} at {speed}");
                        Assert.AreEqual(1f, dog.Front[b].Length, 0.01f, $"{(DogBone)b} at {speed}");
                        Assert.AreEqual(0f, Vec3.Dot(dog.Axis[b], dog.Front[b]), 0.01f, $"{(DogBone)b} at {speed}");
                    }
                }
                Assert.That(lowest, Is.InRange(-0.005f, 0.03f), $"at {speed}: under the snow, or never on it");
                if (speed > 0f) Assert.That(down / (280f * Dt), Is.InRange(3.9f, 16.5f), $"feet a second at {speed}");
                else Assert.AreEqual(0, down, "marking time");
            }
        }

        [Test]
        public void WhatItDoes_NeverMakesItJerk()
        {
            var dog = new DogPose(0.7f);
            var before = new Vec3[DogTeamRig.DogBones];
            float quickest = 0f;
            for (int i = 0; i < 2400; i++)
            {
                var motion = new DogMotion();
                if (i < 300) motion.Eager = 1f;
                else if (i < 1000) motion.Speed = Math.Min(8.5f, (i - 300) * Dt * 1.6f);
                else if (i < 1100) motion = new DogMotion { Speed = 8.5f, Airborne = true };
                else if (i < 1400) motion.Speed = Math.Max(0f, 8.5f - (i - 1100) * Dt * 4f);
                else if (i < 1700) motion.Rest = DogRest.Sit;
                else if (i < 2000) motion.Rest = DogRest.Lie;
                dog.Step(Dt, motion);
                for (int b = 0; i > 0 && b < DogTeamRig.DogBones; b++) quickest = Math.Max(quickest, (dog.Position[b] - before[b]).Length / Dt);
                Array.Copy(dog.Position, before, before.Length);
            }
            // The knees of a dog at a lope are what goes quickest
            Assert.Less(quickest, 14f, "a jolt (m/s)");
        }

        [Test]
        public void AFootThatIsDown_StaysWhereItIs()
        {
            // At a trot and a lope: while a foot stands, it goes back under the dog as fast as the snow does
            foreach (float speed in new[] { 3.5f, 8.5f })
            {
                var dog = new DogPose(0.5f);
                for (int i = 0; i < 200; i++) dog.Step(Dt, new DogMotion { Speed = speed });
                float slip = 0f;
                int standing = 0;
                for (int i = 0; i < 300; i++)
                {
                    var was = new[] { dog.Foot(0), dog.Foot(1), dog.Foot(2), dog.Foot(3) };
                    dog.Step(Dt * 0.25f, new DogMotion { Speed = speed });
                    for (int leg = 0; leg < 4; leg++)
                    {
                        if (was[leg].Y > 0.001f || dog.Foot(leg).Y > 0.001f) continue;
                        standing++;
                        slip += Math.Abs((dog.Foot(leg).Z - was[leg].Z) / (Dt * 0.25f) + speed);
                    }
                }
                Assert.Greater(standing, 60);
                Assert.Less(slip / standing, 0.22f * speed, $"sliding at {speed}");
            }
        }

        [Test]
        public void AtRest_ItSitsUp_OrLiesDown()
        {
            float[] chest = new float[3], hips = new float[3];
            foreach (DogRest rest in new[] { DogRest.Stand, DogRest.Sit, DogRest.Lie })
            {
                var dog = new DogPose(0.2f);
                for (int i = 0; i < 200; i++) dog.Step(Dt, new DogMotion { Rest = rest });
                hips[(int)rest] = dog.Position[(int)DogBone.HindUpperL].Y;
                chest[(int)rest] = dog.Position[(int)DogBone.FrontUpperL].Y;
                foreach (Vec3 at in dog.Position) Assert.Greater(at.Y, 0f, rest.ToString());
            }
            Assert.Greater(chest[1], hips[1] + 0.15f, "sat");
            Assert.Less(hips[1], hips[0] - 0.1f);
            Assert.Less(chest[2], chest[0] * 0.45f, "lying");
        }

        [Test]
        public void Lying_ItsBellyIsOnTheSnow_NotInIt()
        {
            foreach (DogTeamLook look in new[] { Look(1, false, true), Look(1, true, true), Looks[8] })
            {
                SleighSkin skin = HuskyArt.Team(look);
                var dog = new DogPose(0.2f);
                for (int i = 0; i < 200; i++) dog.Step(Dt, new DogMotion { Rest = DogRest.Lie });
                float lowest = 1f;
                for (int i = 0; i < skin.Vertices.Length; i++)
                {
                    int b = skin.Bones[i];
                    if (b > (int)DogBone.Chest) continue;
                    Vec3 v = skin.Vertices[i], side = Vec3.Cross(dog.Axis[b], dog.Front[b]);
                    lowest = Math.Min(lowest, (dog.Position[b] + side * v.X + dog.Axis[b] * v.Y + dog.Front[b] * v.Z).Y);
                }
                Assert.That(lowest, Is.InRange(-0.05f, 0.06f), look.Leader + " light " + look.Light);
            }
        }

        #endregion

        #region The team

        [Test]
        public void EverybodyStandsOnTheSnow_RoundAnyBend_AndTheLinesStayTied()
        {
            foreach (DogTeamLook look in Looks)
            {
                foreach (float bend in new[] { 0f, 0.05f, -0.1f })
                {
                    var trail = new Round { Bend = bend, Grade = 0.2f };
                    var stance = new DogTeamStance(look.Dogs, look.Loose);
                    var pose = new DogTeamPose(look);
                    Assert.IsTrue(stance.Stand(trail));
                    Assert.AreEqual(100f, stance.Y, 1e-3f);
                    for (int d = 0; d < look.Dogs; d++)
                    {
                        Vec3 at = stance.Dog[d].At;
                        Assert.AreEqual(-0.2f * at.Z, at.Y, 0.01f, "on the snow");
                        for (int o = 0; o < d; o++) Assert.Greater((at - stance.Dog[o].At).Length, 0.55f, "one in another");
                    }
                    if (look.Loose) Assert.Less(MathF.Abs(stance.Row[0].At.Z), 0.01f, "at the place it was given");

                    for (int i = 0; i < 30; i++)
                    {
                        for (int d = 0; d < look.Dogs; d++) pose.Dog(d).Step(0.03f, new DogMotion { Speed = 8.5f });
                        pose.Solve(stance);
                    }
                    Assert.AreEqual(look.BoneCount, pose.Position.Length);
                    for (int b = 0; b < pose.Position.Length; b++)
                    {
                        Assert.AreEqual(1f, pose.Axis[b].Length, 0.01f);
                        Assert.AreEqual(0f, Vec3.Dot(pose.Axis[b], pose.Front[b]), 0.01f, "bone " + b);
                        if (b < look.Dogs * DogTeamRig.DogBones) Assert.AreEqual(1f, pose.Stretch[b]);
                    }
                    if (look.Loose) continue;
                    for (int row = 0; row < look.Rows; row++)
                    {
                        int line = pose.Line(row);
                        Vec3 rear = End(pose, line + DogTeamRig.LineToRow);
                        Assert.Less((End(pose, line + DogTeamRig.TugLeft) - rear).Length, 0.01f, "the tug on the gangline");
                        for (int side = 0; side < 2; side++) Assert.That(pose.Stretch[line + DogTeamRig.TugLeft + side], Is.InRange(0.2f, 1.1f));
                        Vec3 from = row == 0 ? stance.Sled.Point(DogTeamRig.Hitch) : End(pose, pose.Line(row - 1) + DogTeamRig.LineOn);
                        Assert.Less((pose.Position[line] - from).Length, 0.01f, "it goes on where the last one ends");
                    }
                }
            }
        }

        private static Vec3 End(DogTeamPose pose, int bone) => pose.Position[bone] + pose.Axis[bone] * pose.Stretch[bone];

        [Test]
        public void WithoutSnowUnderTheLeaders_NobodyStands()
        {
            var stance = new DogTeamStance(6);
            Assert.IsFalse(stance.Stand(new Round { NoSnowFrom = 5f }));
            Assert.IsTrue(stance.Stand(new Round { NoSnowFrom = 9f }));
        }

        [Test]
        public void TheTeamsSkin_IsWithinItsBudget_WithABoneForEveryVertex_AndNoLineThatIsTiedToNobody()
        {
            foreach (DogTeamLook look in Looks)
            {
                SleighSkin team = HuskyArt.Team(look);
                Assert.AreEqual(look.BoneCount, team.BoneCount);
                Assert.That(team.Triangles / look.Dogs, Is.InRange(250, look.Light ? 640 : 1150), $"{look.Dogs} dogs, light {look.Light}");
                Assert.AreEqual(team.Vertices.Length, team.Bones.Length);
                Assert.AreEqual(team.Vertices.Length, team.Cells.Length);
                Assert.IsTrue(team.Bones.All(b => b >= 0 && b < team.BoneCount));
                Assert.IsTrue(team.Normals.All(n => Math.Abs(n.Length - 1f) < 0.01f));

                var drawn = new HashSet<int>(team.Bones);
                for (int dog = 0; dog < look.Dogs; dog++) for (int b = 0; b < DogTeamRig.DogBones; b++) Assert.IsTrue(drawn.Contains(DogTeamPose.DogBoneAt(dog) + b), ((DogBone)b).ToString());
                for (int row = 0; !look.Loose && row < look.Rows; row++)
                {
                    for (int line = 0; line < DogTeamRig.LinesPerRow; line++)
                    {
                        int bone = look.Dogs * DogTeamRig.DogBones + row * DogTeamRig.LinesPerRow + line;
                        Assert.AreEqual(HuskyArt.IsTied(look.Dogs, row, line), drawn.Contains(bone));
                    }
                }
                // The feet end where the pose puts them: at the end of the lower leg
                for (int leg = 0; leg < 4; leg++)
                {
                    int bone = DogTeamRig.Lower(leg);
                    float sole = Enumerable.Range(0, team.Bones.Length).Where(i => team.Bones[i] == bone).Max(i => team.Vertices[i].Y);
                    Assert.AreEqual(DogTeamRig.Dog.Lower(leg), sole, 0.012f);
                }
            }
            Assert.Less(HuskyArt.Team(Look(DogTeamRig.Dogs(true), true)).Triangles, 2600);
            Assert.Less(HuskyArt.Team(Look(DogTeamRig.Dogs(false))).Triangles, 6800);
        }

        [Test]
        public void NoTwoSideBySide_HaveTheSameCoat_AndTheLeaderMayHaveItsOwn()
        {
            for (int roll = 0; roll < 12; roll++)
            {
                var look = new DogTeamLook { Dogs = 6, Roll = roll };
                for (int row = 0; row < 3; row++) Assert.AreNotEqual(look.Coat(2 * row), look.Coat(2 * row + 1));
                for (int dog = 0; dog < 6; dog++) Assert.AreNotEqual(DogCoat.Sandy, look.Coat(dog), "there is only the one, and it is asked for by name");
                look.OwnLeader = true;
                look.Leader = DogCoat.Sandy;
                Assert.AreEqual(1, Enumerable.Range(0, 6).Count(dog => look.Coat(dog) == DogCoat.Sandy));
                Assert.AreEqual(DogCoat.Sandy, look.Coat(DogTeamRig.Leader(6)));
            }
            Assert.AreEqual(2, DogTeamRig.RowOf(DogTeamRig.Leader(5)), "one that is left over leads");
            Assert.AreEqual(0f, DogTeamRig.SideOf(4, 5));
            Assert.AreEqual(Look(6), Look(6));
            Assert.AreEqual(Look(6).GetHashCode(), Look(6).GetHashCode());
            Assert.AreNotEqual(Look(6), Look(6, true));
        }

        #endregion

        #region The sled and its musher

        [Test]
        public void TheSled_StandsOnItsRunners_ClearOfItsTeam()
        {
            foreach (bool light in new[] { false, true })
            {
                LightShowModel sled = DogSledArt.Sled(ShowPaint.Red, light);
                Assert.That(sled.Triangles, Is.InRange(400, 1300));
                Assert.AreEqual(0f, sled.Min.Y, 0.02f);
                Assert.That(sled.Max.X, Is.InRange(0.28f, 0.4f));
                Assert.AreEqual(DogTeamRig.GripY, sled.Max.Y, 0.05f, "the bar is the highest of it");
                Assert.AreEqual(-DogTeamRig.Back, sled.Min.Z, 0.07f);
                Assert.Less(sled.Max.Z, DogTeamRig.FirstPair - 0.9f, "into its own team");
                Assert.That(sled.Lamps.Length, Is.InRange(2, 4));
            }
        }

        [Test]
        public void AMusher_HoldsOn_AndStandsOnTheRunners_WhateverTheirSize()
        {
            for (int look = 0; look < MusherLooks.Count; look++)
            {
                float size = MusherLooks.Get(look).Size;
                foreach (float lean in new[] { -0.6f, 0f, 0.6f })
                {
                    foreach (float crouch in new[] { 0f, 1f })
                    {
                        var pose = new MusherPose();
                        pose.Solve(new MusherMotion { Lean = lean, Crouch = crouch, Climb = -0.2f, Time = 3.3f }, size);
                        for (int side = -1; side <= 1; side += 2)
                        {
                            Vec3 hand = pose.Hand(side) * size + MusherPose.Stand, ankle = pose.Ankle(side) * size + MusherPose.Stand;
                            Assert.Less((hand - new Vec3(side * DogTeamRig.GripX, DogTeamRig.GripY, DogTeamRig.GripZ)).Length, 0.09f, $"look {look}, lean {lean}, crouch {crouch}: off the bar");
                            Assert.AreEqual(side * DogTeamRig.RunnerHalf, ankle.X, 0.02f, "off the runner");
                            Assert.AreEqual(DogTeamRig.BoardY + NpcPose.SitAnkleHeight * size, ankle.Y, 0.03f);
                        }
                        for (int b = 0; b < NpcRig.BoneCount; b++)
                        {
                            Assert.AreEqual(1f, pose.Axis[b].Length, 0.01f, ((NpcBone)b).ToString());
                            Assert.AreEqual(0f, Vec3.Dot(pose.Axis[b], pose.Front[b]), 0.02f, ((NpcBone)b).ToString());
                        }
                    }
                }
            }
            Assert.AreEqual(0, MusherLooks.Pick(0));
            Assert.AreEqual(MusherLooks.Count - 1, MusherLooks.Pick(1));
        }

        [Test]
        public void Waving_LeavesOneHandOnTheBar_AndAKickReachesTheSnow()
        {
            var pose = new MusherPose();
            foreach (NpcGesture gesture in new[] { NpcGesture.Wave, NpcGesture.Cheer, NpcGesture.Flinch })
            {
                pose.Solve(new MusherMotion { Gesture = gesture, GestureWeight = 1f, GestureSide = 1f, Time = 1f }, 1f);
                Assert.Greater(pose.Hand(1).Y, pose.Hand(-1).Y + 0.25f, gesture.ToString());
                Assert.AreEqual(DogTeamRig.GripY - DogTeamRig.BoardY, pose.Hand(-1).Y, 0.05f, "the other holds on");
            }
            float lowest = 1f, furthest = 0f;
            for (float t = 0f; t < 8f; t += Dt)
            {
                pose.Solve(new MusherMotion { Push = 1f, Time = t }, 1f);
                for (int side = -1; side <= 1; side += 2)
                {
                    lowest = Math.Min(lowest, pose.Ankle(side).Y);
                    furthest = Math.Min(furthest, pose.Ankle(side).Z);
                }
            }
            Assert.AreEqual(NpcPose.SitAnkleHeight - DogTeamRig.BoardY, lowest, 0.02f, "the boot on the snow");
            Assert.Less(furthest, -0.35f);
        }

        #endregion

        #region The wands

        [Test]
        public void TheWands_StandInPairs_EitherSideOfTheWay()
        {
            Func<double, double> line = z => 40 + 25 * Math.Sin(z / 60);
            Assert.AreEqual(9, DogTeamMarks.Pairs(1000, 1200));
            Assert.AreEqual(0, DogTeamMarks.Pairs(1000, 900));
            Assert.Greater(DogTeamMarks.Pairs(1000, double.MaxValue), 1000000, "a way without an end");
            Assert.AreEqual(0, DogTeamMarks.FirstAfter(1000, 400));
            Assert.AreEqual(4, DogTeamMarks.FirstAfter(1000, 1076));
            for (int pair = 0; pair < 9; pair++)
            {
                double z = 1000 + pair * 25.0;
                DogTeamMark left = DogTeamMarks.At(line, 1000, pair, false), right = DogTeamMarks.At(line, 1000, pair, true);
                Assert.Less(left.X, right.X);
                Assert.AreEqual(2 * DogTeamMarks.Half, Math.Sqrt((left.X - right.X) * (left.X - right.X) + (left.Z - right.Z) * (left.Z - right.Z)), 1e-6);
                Assert.AreEqual(line(z), 0.5 * (left.X + right.X), 1e-6);
                Assert.AreEqual(Math.Atan(line(z + 0.5) - line(z - 0.5)), left.Heading, 1e-4);
                // Square across
                Assert.AreEqual(0, (right.X - left.X) * Math.Sin(left.Heading) + (right.Z - left.Z) * Math.Cos(left.Heading), 1e-3);
                // Room for a team between them
                Assert.Greater(DogTeamMarks.Half, DogTeamRig.DogSide + 2f);
            }
        }

        [Test]
        public void AWand_IsOrangeOrBlue_AndSmall()
        {
            foreach (bool light in new[] { false, true })
            {
                LightShowModel left = DogSledArt.Wand(false, light), right = DogSledArt.Wand(true, light);
                Assert.AreEqual(left.Vertices.Length, right.Vertices.Length, "they are written into the same places");
                Assert.Less(left.Triangles, 70);
                Assert.Less(left.Min.X, -0.3f, "its flag is out of the way");
                Assert.Greater(right.Max.X, 0.3f);
                Assert.Less(right.Max.Y, 1.5f);
                foreach (LightShowModel wand in new[] { left, right })
                {
                    Assert.IsTrue(wand.Cells.Contains((byte)LightShowPalette.Cell(ShowPaint.Orange)));
                    Assert.IsTrue(wand.Cells.Contains((byte)LightShowPalette.Cell(ShowPaint.Blue)));
                    Assert.IsEmpty(wand.Lamps);
                }
            }
        }

        #endregion
    }
}
