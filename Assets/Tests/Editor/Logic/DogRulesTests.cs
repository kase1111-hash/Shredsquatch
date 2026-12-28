using System;
using NUnit.Framework;
using Shredsquatch.Art;
using Shredsquatch.Wildlife;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>The dog beside the writing in the snow: when it woofs and which way it goes, its floppy ears and white tip, and its tail, which never keeps still.</summary>
    [TestFixture]
    public class DogRulesTests
    {
        [Test]
        public void ItWoofsInTime_ForSlowAndForQuickRiders()
        {
            Assert.AreEqual(DogRules.WoofAt, DogRules.WoofDistance(0f));
            Assert.AreEqual(DogRules.WoofAt, DogRules.WoofDistance(float.NaN));
            Assert.Greater(DogRules.WoofDistance(22f), DogRules.WoofDistance(14f));
            Assert.AreEqual(DogRules.WoofFurthest, DogRules.WoofDistance(90f));
            Assert.Less(DogRules.WoofFurthest, DogRules.UnseenAt, "nobody sees it come out");
        }

        [Test]
        public void ItLeavesToItsOwnSide_AndDownTheSlope()
        {
            foreach (int side in new[] { -1, 1 })
            {
                double way = DogRules.LeaveHeading(side);
                Assert.Greater(side * Math.Sin(way), 0.8, "away from the writing");
                Assert.Greater(Math.Cos(way), 0.1, "never up at the rider");
            }
        }

        [Test]
        public void ItRunsAtTheRidersPace_FasterToCatchUp_SlowerWhileTheyComeDownToIt()
        {
            Assert.AreEqual(10f, DogRules.RunSpeed(10f, 0f), 0.01f, "beside them, their pace");
            Assert.Greater(DogRules.RunSpeed(10f, 4f), 13f);
            Assert.Less(DogRules.RunSpeed(10f, -6f), 5f);
            Assert.AreEqual(2f, DogRules.RunSpeed(12f, -40f), "never a stop before a board that is under way");
            Assert.AreEqual(DogRules.RunTop, DogRules.RunSpeed(30f, 20f), "no racer");
            Assert.AreEqual(0f, DogRules.RunSpeed(0f, 0f), "and it stands by one who stands");
            Assert.AreEqual(0f, DogRules.RunSpeed(float.NaN, 0f));
        }

        [Test]
        public void ItSettlesBesideTheRider_AndNeverRunsIntoThem()
        {
            // A rider down the slope at a steady pace, at the dog from every line, and the dog out of the snow at a run
            foreach (float pace in new[] { 3f, 8f, 14f })
                foreach (int side in new[] { -1, 1 })
                    foreach (float from in new[] { 0.6f, 3f, 12f })
                    {
                        const float dt = 1f / 60f;
                        float x = side * from, z = 20f, heading = MathF.PI, speed = 0f, rider = 0f, nearest = 99f;
                        string at = pace + " m/s, " + x + " m aside";
                        for (float t = 0f; t < DogRules.RunSeconds; t += dt)
                        {
                            rider += pace * dt;
                            float wanted = DogRules.RunHeading(0f, side * DogRules.RunAside - x, speed);
                            float turn = MathF.IEEERemainder(wanted - heading, 2f * MathF.PI);
                            heading += Math.Clamp(turn, -6f * dt, 6f * dt);
                            float target = DogRules.RunSpeed(pace, DogRules.RunAhead - (z - rider));
                            if (MathF.Abs(turn) > 1f) target = Math.Min(target, 1f);
                            speed += Math.Clamp(target - speed, -DogRules.RunAccel * dt, DogRules.RunAccel * dt);
                            x += MathF.Sin(heading) * speed * dt;
                            z += MathF.Cos(heading) * speed * dt;
                            nearest = Math.Min(nearest, MathF.Sqrt(x * x + (z - rider) * (z - rider)));
                        }
                        Assert.Greater(nearest, 1.3f, at + ": under the board");
                        // A slow rider has not quite come down to it in that time, and it is in no hurry either
                        Assert.AreEqual(side * DogRules.RunAside, x, pace > 5f ? 0.4f : 1f, at);
                        if (pace > 5f) Assert.AreEqual(DogRules.RunAhead, z - rider, 1.5f, at);
                    }
            Assert.That(DogRules.RunSeconds, Is.InRange(4f, 8f), "a few seconds");
            Assert.That(DogRules.RunSeconds / DogRules.BarkEvery, Is.InRange(4f, 8f), "barks to be told apart");
        }

        [Test]
        public void ItsTailStandsUp_AndWags_AndStreamsBackWhenItRuns()
        {
            var pose = new CritterPose(CritterKind.Dog);
            float left = 0f, right = 0f, low = 10f;
            for (int i = 0; i < 240; i++)
            {
                pose.Step(1f / 60f, new CritterMotion { Alert = 0.6f });
                if (i < 30) continue;
                Vec3 root = pose.Position[(int)CritterBone.TailBase];
                Vec3 tip = pose.Position[(int)CritterBone.TailTip] + pose.Axis[(int)CritterBone.TailTip] * CritterRig.Shape(CritterKind.Dog).TailTip;
                left = Math.Min(left, tip.X - root.X);
                right = Math.Max(right, tip.X - root.X);
                low = Math.Min(low, tip.Y - root.Y);
            }
            Assert.Less(left, -0.08f);
            Assert.Greater(right, 0.08f);
            Assert.Greater(low, 0.1f, "up over its back");

            for (int i = 0; i < 240; i++) pose.Step(1f / 60f, new CritterMotion { Speed = 16f });
            Assert.Less(pose.Axis[(int)CritterBone.TailTip].Z, -0.7f, "back behind it");
        }

        [Test]
        public void ItIsNoFox()
        {
            CritterSize dog = CritterSize.Of(CritterKind.Dog), fox = CritterSize.Of(CritterKind.Fox);
            Assert.Greater(dog.Shoulder, 1.3f * fox.Shoulder);
            Assert.AreEqual(1, WildlifeArt.VariantCount(CritterKind.Dog));

            ArtModel head = WildlifeArt.BuildBone(CritterKind.Dog, 0, CritterBone.Head);
            ArtPart ears = head.Parts.Find(p => p.Name == "Patch");
            float lowest = 1f, highest = 0f;
            foreach (Vec3 v in ears.Vertices)
            {
                lowest = Math.Min(lowest, v.Y);
                highest = Math.Max(highest, v.Y);
            }
            Assert.Less(lowest, 0.02f, "ears that hang");
            Assert.Less(highest, CritterRig.Shape(CritterKind.Dog).HeadTop, "and do not stand up");
        }
    }
}
