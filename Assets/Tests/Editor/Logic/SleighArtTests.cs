using System;
using System.Linq;
using NUnit.Framework;
using Shredsquatch.Art;
using Shredsquatch.Sleighs;
using Shredsquatch.Wildlife;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// The sleighs and their teams: within what a browser can skin and draw, runners on the snow, a seat for everybody,
    /// every vertex on one bone, and the lines between the animals tied to the same places however they stand.
    /// </summary>
    [TestFixture]
    public class SleighArtTests
    {
        private static readonly (bool santa, bool light)[] All = { (true, false), (true, true), (false, false), (false, true) };

        [Test]
        public void Sleighs_StandOnTheirRunners_AndStayWithinTheirBudgets()
        {
            foreach (var (santa, light) in All)
            {
                string who = $"santa {santa} light {light}";
                LightShowModel sleigh = SleighArt.Sleigh(santa, light);
                Assert.That(sleigh.Triangles, Is.InRange(600, 2200), who);
                Assert.AreEqual(0f, sleigh.Min.Y, 0.02f, who + ": on the snow");
                Assert.That(sleigh.Max.X, Is.InRange(0.8f, 1.1f), who);
                Assert.That(sleigh.Max.Y, Is.InRange(1.7f, 2.6f), who);
                Assert.That(-sleigh.Min.Z, Is.InRange(1.7f, 2.2f), who);
                Assert.Less(sleigh.Max.Z, SleighRig.FirstPair - 1.2f, who + ": into its own team");
                Assert.That(sleigh.Lamps.Length, Is.InRange(2, 10), who);

                SleighSkin team = SleighArt.Team(SleighRig.Pairs(santa, light), santa, light);
                Assert.That(team.Triangles, Is.InRange(1200, 4500), who);
            }
            Assert.AreEqual(1, SleighRig.Pairs(true, true), "a phone has two reindeer to skin, not four");
            Assert.AreEqual(2, SleighRig.Pairs(true, false));
        }

        [Test]
        public void TheTeamsSkin_HasABoneForEveryVertex_AndEveryLineOneMetreLong()
        {
            foreach (var (santa, light) in All)
            {
                int pairs = SleighRig.Pairs(santa, light);
                SleighSkin team = SleighArt.Team(pairs, santa, light);
                Assert.AreEqual(SleighRig.BoneCount(pairs), team.BoneCount);
                Assert.AreEqual(team.Vertices.Length, team.Normals.Length);
                Assert.AreEqual(team.Vertices.Length, team.Cells.Length);
                Assert.AreEqual(team.Vertices.Length, team.Bones.Length);
                Assert.IsTrue(team.Bones.All(b => b >= 0 && b < team.BoneCount));
                Assert.IsTrue(team.Normals.All(n => Math.Abs(n.Length - 1f) < 0.01f));

                int first = pairs * SleighRig.DeerPerPair * CritterRig.BoneCount;
                for (int bone = first; bone < team.BoneCount; bone++)
                {
                    float[] y = Enumerable.Range(0, team.Bones.Length).Where(i => team.Bones[i] == bone).Select(i => team.Vertices[i].Y).ToArray();
                    Assert.IsNotEmpty(y, "a line nobody sees");
                    Assert.AreEqual(0f, y.Min(), 0.06f);
                    Assert.AreEqual(1f, y.Max(), 0.06f);
                }
            }
        }

        [Test]
        public void EveryLine_RunsFromOneTiedEndToTheOther_OnTheFlatAndOverABend()
        {
            foreach (float bend in new[] { 0f, 0.25f })
            {
                var pose = new SleighTeamPose(2);
                SleighFrame sleigh = Turned(0f, 0f, 0f);
                var pairs = new SleighFrame[2];
                var deer = new SleighFrame[4];
                for (int p = 0; p < 2; p++)
                {
                    float yaw = bend * (p + 1), z = SleighRig.PairAt(p), x = bend * z * 0.5f * (p + 1);
                    pairs[p] = Turned(x, z, yaw);
                    for (int s = 0; s < 2; s++)
                    {
                        Vec3 at = pairs[p].Point(new Vec3((2 * s - 1) * SleighRig.DeerSide, 0f, 0f));
                        deer[2 * p + s] = Turned(at.X, at.Z, yaw);
                    }
                }
                for (int i = 0; i < 40; i++)
                {
                    pose.Step(0.03f, 9f, bend, 0.3f, 0f);
                    pose.Solve(sleigh, deer, pairs);
                    for (int b = 0; b < pose.Position.Length; b++)
                    {
                        Assert.AreEqual(1f, pose.Axis[b].Length, 0.01f);
                        Assert.AreEqual(0f, Vec3.Dot(pose.Axis[b], pose.Front[b]), 0.01f, "bone " + b);
                    }
                    for (int d = 0; d < 4; d++) for (int b = 0; b < CritterRig.BoneCount; b++) Assert.AreEqual(1f, pose.Stretch[SleighTeamPose.DeerBone(d) + b]);

                    // The second pole goes on where the first ends, and the reins from bit to bit
                    AssertSame(End(pose, pose.Link(0)), pose.Position[pose.Link(1)]);
                    AssertSame(End(pose, pose.Link(0) + 2), pose.Position[pose.Link(1) + 2]);
                    AssertSame(End(pose, pose.Link(0) + 5), pose.Position[pose.Link(1) + 5]);
                    AssertSame(sleigh.Point(SleighRig.Hands(1f)), pose.Position[pose.Link(0) + 3]);
                    for (int p = 0; p < 2; p++) Assert.That(pose.Stretch[pose.Link(p) + 1], Is.InRange(0.6f, 1.6f), "the bar is no longer than a bar");
                }
            }
        }

        private static Vec3 End(SleighTeamPose pose, int bone) => pose.Position[bone] + pose.Axis[bone] * pose.Stretch[bone];

        private static void AssertSame(Vec3 a, Vec3 b) => Assert.Less((a - b).Length, 0.01f);

        private static SleighFrame Turned(float x, float z, float yaw)
        {
            var half = new Vec3(MathF.Sin(yaw), 0f, MathF.Cos(yaw)) * 0.6f;
            var at = new Vec3(x, 0f, z);
            return SleighFrame.Along(at - half, at + half, 0.5f);
        }

        [Test]
        public void Everybody_HasASeatOfTheirOwn()
        {
            foreach (var (santa, light) in All)
            {
                for (int roll = 0; roll < 2; roll++)
                {
                    int riders = SleighRig.Riders(santa, light, roll);
                    Assert.That(riders, Is.InRange(2, SleighRig.Seats));
                    int[] seats = Enumerable.Range(0, riders).Select(i => SleighRig.SeatOf(i, santa)).ToArray();
                    Assert.AreEqual(0, seats[0], "somebody drives");
                    Assert.AreEqual(riders, seats.Distinct().Count());
                    for (int a = 0; a < riders; a++)
                    {
                        Vec3 at = SleighRig.Seat(seats[a], santa);
                        Assert.Less(Math.Abs(at.X), 0.5f);
                        for (int b = a + 1; b < riders; b++) Assert.Greater((at - SleighRig.Seat(seats[b], santa)).Length, 0.6f, "on one another's knees");
                    }
                }
            }
        }

        [Test]
        public void AReindeer_IsAnElkCutDown_WithAntlersOnEveryHead()
        {
            CritterSize deer = CritterSize.Of(CritterKind.Reindeer), cow = CritterSize.Of(CritterKind.ElkCow);
            Assert.Less(deer.Height, CritterSize.Of(CritterKind.ElkBull).Height);
            Assert.Less(deer.Length, cow.Length);
            for (int variant = 0; variant < WildlifeArt.VariantCount(CritterKind.Reindeer); variant++)
            {
                ArtModel head = WildlifeArt.BuildBone(CritterKind.Reindeer, variant, CritterBone.Head);
                Assert.IsTrue(head.Parts.Any(p => p.Name == WildlifeArt.AntlerPart && p.Vertices.Count > 0));
            }
        }
    }
}
