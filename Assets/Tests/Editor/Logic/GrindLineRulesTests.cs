using NUnit.Framework;
using Shredsquatch.Tricks;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// When a grind line's deck opens under the rider (only riding onto it: from above, or onto its
    /// low end from the snow), when a dropped line may reopen, and what a line pays.
    /// </summary>
    [TestFixture]
    public class GrindLineRulesTests
    {
        // A 12 m line, the rider half way along it
        private static bool Open(float above, bool grounded, float heading = 0f, float lateral = 0f, float along = 6f,
            bool locked = false, bool grinding = false, bool dropped = false)
        {
            return GrindLineRules.Open(along, 12f, lateral, above, grounded, heading, locked, grinding, dropped);
        }

        [Test]
        public void Open_OnlyWhenRidingOntoTheLine()
        {
            Assert.IsFalse(Open(-1.05f, true), "on the snow under a 1.05 m rail");
            Assert.IsTrue(GrindLineRules.Open(0f, 12f, 0f, -0.05f, true, 0f, false, false, false), "at the ride-on end");
            Assert.IsTrue(Open(0.4f, false), "falling 0.4 m above it");
            Assert.IsFalse(Open(-0.3f, false), "rising 0.3 m below it");
            Assert.IsTrue(Open(0.2f, false, 170f), "a switch landing");
            Assert.IsFalse(Open(0.2f, false, 80f), "across it");
            Assert.IsFalse(Open(0.2f, false, 0f, 1.0f), "a metre to the side");
            Assert.IsTrue(Open(0.2f, false, 0f, -0.9f), "at the capture width");
        }

        [Test]
        public void Open_FromTheAir_AndStepUpFromTheSnow_HaveTheirOwnMargins()
        {
            Assert.IsTrue(Open(-0.05f, false), "the air margin");
            Assert.IsFalse(Open(-0.06f, false));
            Assert.IsTrue(Open(-0.25f, true), "the step-up height");
            Assert.IsFalse(Open(-0.26f, true));
        }

        [Test]
        public void Open_ReachesAQuarterMetrePastTheEnds()
        {
            Assert.IsTrue(Open(0.1f, false, 0f, 0f, -0.25f));
            Assert.IsFalse(Open(0.1f, false, 0f, 0f, -0.26f));
            Assert.IsTrue(Open(0.1f, false, 0f, 0f, 12.25f));
            Assert.IsFalse(Open(0.1f, false, 0f, 0f, 12.26f));
        }

        [Test]
        public void Open_StaysOpenWhileRidingIt_AndClosedWhileOnAnotherOrDropped()
        {
            Assert.IsFalse(Open(0.2f, false, 0f, 0f, 6f, locked: true));
            Assert.IsFalse(Open(0.2f, false, 0f, 0f, 6f, dropped: true));
            Assert.IsTrue(Open(-3f, false, 90f, 5f, 40f, locked: true, grinding: true, dropped: true), "riding it wins");
        }

        [Test]
        public void DropOver_ByDepthOrTime()
        {
            Assert.IsTrue(GrindLineRules.DropOver(-0.51f, 0f, false), "clear below");
            Assert.IsFalse(GrindLineRules.DropOver(-0.5f, 0f, false));
            Assert.IsFalse(GrindLineRules.DropOver(0f, 0.59f, false));
            Assert.IsTrue(GrindLineRules.DropOver(0f, 0.6f, false));
            Assert.IsFalse(GrindLineRules.DropOver(0f, 1.49f, true), "a cable waits longer");
            Assert.IsTrue(GrindLineRules.DropOver(0f, 1.5f, true));
        }

        [Test]
        public void FoldHeading_CountsSwitchAsAlong()
        {
            Assert.AreEqual(10f, GrindLineRules.FoldHeading(170f), 1e-4f);
            Assert.AreEqual(80f, GrindLineRules.FoldHeading(-100f), 1e-4f);
            Assert.AreEqual(0f, GrindLineRules.FoldHeading(360f), 1e-4f);
            Assert.AreEqual(30f, GrindLineRules.FoldHeading(-30f), 1e-4f);
            Assert.AreEqual(90f, GrindLineRules.FoldHeading(270f), 1e-4f);
        }

        [Test]
        public void PointsPerMetre_AndCaps()
        {
            Assert.AreEqual(30f, GrindLineRules.PointsPerMetre(RailType.FallenPine));
            Assert.AreEqual(40f, GrindLineRules.PointsPerMetre(RailType.FenceRail));
            Assert.AreEqual(35f, GrindLineRules.PointsPerMetre(RailType.LogPile));
            Assert.AreEqual(45f, GrindLineRules.PointsPerMetre(RailType.MetalBarrier));
            Assert.AreEqual(45f, GrindLineRules.PointsPerMetre(RailType.CabinRidge));
            Assert.AreEqual(50f, GrindLineRules.PointsPerMetre(RailType.PipeRail));
            Assert.AreEqual(60f, GrindLineRules.PointsPerMetre(RailType.Bench));
            Assert.AreEqual(40f, GrindLineRules.PointsPerMetre(RailType.FunBox), "anything else");

            Assert.AreEqual(2500, GrindLineRules.Cap(RailType.Cable, 2500), "the surface's cap wins");
            Assert.AreEqual(4000, GrindLineRules.Cap(RailType.Cable, 0));
            Assert.AreEqual(4000, GrindLineRules.Cap(RailType.ChairliftCable, 0));
            Assert.AreEqual(0, GrindLineRules.Cap(RailType.FenceRail, 0), "scattered rails are not capped");
        }

        [Test]
        public void DurationScale_StepsUpAfterTwoAndFiveSeconds()
        {
            Assert.AreEqual(1f, GrindLineRules.DurationScale(0f));
            Assert.AreEqual(1f, GrindLineRules.DurationScale(2.0f));
            Assert.AreEqual(1.33f, GrindLineRules.DurationScale(2.01f), 1e-6f);
            Assert.AreEqual(1.33f, GrindLineRules.DurationScale(5.0f), 1e-6f);
            Assert.AreEqual(2f, GrindLineRules.DurationScale(5.01f));
        }

        [Test]
        public void Cleared_NeedsMostOfTheLineAndItsEnd()
        {
            Assert.IsTrue(GrindLineRules.Cleared(0.1f, 0.9f));
            Assert.IsFalse(GrindLineRules.Cleared(0.2f, 0.9f), "only 0.7 of it");
            Assert.IsFalse(GrindLineRules.Cleared(0f, 0.89f), "short of the end");
            Assert.IsTrue(GrindLineRules.Cleared(0f, 1f));
        }

        [Test]
        public void BoxLike_AreTheWideOnes()
        {
            Assert.IsTrue(GrindLineRules.BoxLike(RailType.FunBox));
            Assert.IsTrue(GrindLineRules.BoxLike(RailType.FlatBox));
            Assert.IsTrue(GrindLineRules.BoxLike(RailType.DownBox));
            Assert.IsTrue(GrindLineRules.BoxLike(RailType.Bench));
            Assert.IsTrue(GrindLineRules.BoxLike(RailType.Ledge));
            Assert.IsFalse(GrindLineRules.BoxLike(RailType.FenceRail));
            Assert.IsFalse(GrindLineRules.BoxLike(RailType.PipeRail));
            Assert.IsFalse(GrindLineRules.BoxLike(RailType.Cable));
        }

        [Test]
        public void HeightAt_InterpolatesAndHoldsTheEnds()
        {
            float[] along = { 0f, 2.5f, 14.5f };
            float[] y = { 1f, 1.05f, -1.7f };
            Assert.AreEqual(1f, GrindLineRules.HeightAt(along, y, -3f), 1e-5f);
            Assert.AreEqual(1f, GrindLineRules.HeightAt(along, y, 0f), 1e-5f);
            Assert.AreEqual(1.025f, GrindLineRules.HeightAt(along, y, 1.25f), 1e-5f);
            Assert.AreEqual(1.05f, GrindLineRules.HeightAt(along, y, 2.5f), 1e-5f);
            Assert.AreEqual(-0.325f, GrindLineRules.HeightAt(along, y, 8.5f), 1e-5f);
            Assert.AreEqual(-1.7f, GrindLineRules.HeightAt(along, y, 20f), 1e-5f);
        }

        [Test]
        public void CellOf_KeysEachCellApart()
        {
            Assert.AreEqual(GrindLineRules.CellOf(1f, 1f), GrindLineRules.CellOf(31.9f, 31.9f));
            Assert.AreNotEqual(GrindLineRules.CellOf(1f, 1f), GrindLineRules.CellOf(32f, 1f));
            Assert.AreNotEqual(GrindLineRules.CellOf(1f, 1f), GrindLineRules.CellOf(1f, 32f));
            Assert.AreNotEqual(GrindLineRules.CellOf(-1f, 1f), GrindLineRules.CellOf(1f, 1f), "negative x is its own cell");
            Assert.AreNotEqual(GrindLineRules.CellOf(1f, -1f), GrindLineRules.CellOf(1f, 1f), "negative z is its own cell");
            Assert.AreNotEqual(GrindLineRules.CellOf(-1f, -1f), GrindLineRules.CellOf(1f, -1f));
            Assert.AreEqual(GrindLineRules.CellOf(-1f, -1f), GrindLineRules.CellOf(-31.9f, -31.9f));
            Assert.AreEqual((-1L << 32) ^ 0xFFFFFFFFL, GrindLineRules.CellOf(-1f, -1f));
        }
    }
}
