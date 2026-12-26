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
