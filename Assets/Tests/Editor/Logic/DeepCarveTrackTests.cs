using System;
using NUnit.Framework;
using Shredsquatch.Tracks;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// A deep carve in the snow (TrackProfile.Board with a depth): a darker cut with steeper walls and
    /// a full berm thrown twice as far out, on the outside of the turn; with no depth exactly the old
    /// mark. And the snow a board throws up (CarveSprayRules): more the harder and deeper it carves,
    /// to the outside of the turn, none on ice or when slow.
    /// </summary>
    [TestFixture]
    public class DeepCarveTrackTests
    {
        [Test]
        public void NoDepth_IsExactlyTheOldBoard()
        {
            for (float lean = -70f; lean <= 70f; lean += 0.5f)
            {
                foreach (bool braking in new[] { false, true })
                foreach (bool ice in new[] { false, true })
                {
                    TrackLook old = TrackProfile.Board(lean, braking, ice);
                    TrackLook now = TrackProfile.Board(lean, braking, ice, 0f);
                    Assert.AreEqual(old.Kind, now.Kind);
                    Assert.AreEqual(old.Width, now.Width, 0f);
                    Assert.AreEqual(old.Strength, now.Strength, 0f);
                    Assert.AreEqual(old.Berm, now.Berm, 0f);
                    Assert.AreEqual(old.Life, now.Life, 0f);
                    Assert.AreEqual(0f, now.Deep, 0f);
                }
            }
        }

        [Test]
        public void ADeepCarve_CutsDarker_WithAFullBermFurtherOut_OnTheOutside()
        {
            TrackLook plain = TrackProfile.Board(52f, false, false, 0f);
            TrackLook deep = TrackProfile.Board(52f, false, false, 1f);
            Assert.AreEqual(TrackKind.Carve, deep.Kind);
            Assert.AreEqual(1f, deep.Strength, 1e-6f);
            Assert.Greater(deep.Strength, plain.Strength);
            Assert.AreEqual(-1f, deep.Berm, 1e-6f, "turning right: a full berm on the left");
            Assert.AreEqual(plain.Width, deep.Width, 1e-6f, "the same narrow cut");
            Assert.AreEqual(1f, TrackProfile.Board(-52f, false, false, 1f).Berm, 1e-6f, "turning left: on the right");

            var po = new float[5]; var pr = new float[5]; var pt = new float[5];
            var dof = new float[5]; var dr = new float[5]; var dtl = new float[5];
            TrackProfile.Section(plain, plain.Strength, po, pr, pt);
            TrackProfile.Section(deep, deep.Strength, dof, dr, dtl);
            float half = deep.Width * 0.5f;
            Assert.AreEqual(-half - TrackProfile.BermReach * (1f + TrackProfile.DeepBermReach), dof[0], 1e-5f, "the berm twice as far out");
            Assert.AreEqual(-half - TrackProfile.BermReach, po[0], 1e-5f);
            Assert.Greater(Math.Abs(dtl[2]), Math.Abs(pt[2]), "a steeper inner wall");
            Assert.Greater(Math.Abs(dtl[1]), Math.Abs(pt[1]), "a steeper berm crest");
            Assert.Less(dr[1], pr[1] + 1e-6f, "a bigger berm (a brighter row)");
        }

        [Test]
        public void ADeepCarve_OnIceOrBraking_IsTheUsualMark()
        {
            TrackLook ice = TrackProfile.Board(52f, false, true, 1f);
            Assert.AreEqual(TrackKind.Scratch, ice.Kind);
            Assert.AreEqual(0f, ice.Deep, 0f);
            TrackLook brake = TrackProfile.Board(52f, true, false, 1f);
            Assert.AreEqual(TrackKind.Skid, brake.Kind);
            Assert.AreEqual(0f, brake.Deep, 0f);
        }

        [Test]
        public void ADeepCarve_StaysDeepOverPowderAndGroomed()
        {
            TrackLook deep = TrackProfile.Board(52f, false, false, 1f);
            Assert.AreEqual(1f, TrackProfile.OnSurface(deep, false).Deep, 0f);
            Assert.AreEqual(1f, TrackProfile.OnSurface(deep, true).Deep, 0f);
        }

        [Test]
        public void Spray_GrowsWithTheCarve_AndFliesToTheOutside()
        {
            Assert.AreEqual(0f, CarveSprayRules.Rate(80f, 0f, 0f, false, 0f), 0f, "riding flat throws nothing");
            float hard = CarveSprayRules.Rate(80f, 44f, 0f, false, 0f);
            float deep = CarveSprayRules.Rate(80f, 52f, 1f, false, 0f);
            Assert.Greater(hard, 0f);
            Assert.Greater(deep, 3f * hard, "a deep carve throws far more");
            Assert.Greater(CarveSprayRules.Rate(80f, 0f, 0f, true, 0f), 0f, "a skid throws some");
            Assert.Greater(CarveSprayRules.Rate(110f, 52f, 1f, false, 0f), deep - 1e-4f, "more when faster");
            Assert.AreEqual(-1f, CarveSprayRules.Side(30f), "turning right: to the left");
            Assert.AreEqual(1f, CarveSprayRules.Side(-30f));
        }

        [Test]
        public void Spray_NoneOnIce_OrSlow()
        {
            Assert.AreEqual(0f, CarveSprayRules.Rate(80f, 52f, 1f, false, CarveSprayRules.IceCutoff), 0f);
            Assert.AreEqual(0f, CarveSprayRules.Rate(CarveSprayRules.MinKmh - 1f, 52f, 1f, false, 0f), 0f);
        }

        [Test]
        public void Spray_StaysWithinItsPool()
        {
            float most = Math.Max(CarveSprayRules.Rate(180f, 60f, 1f, false, 0f), CarveSprayRules.Rate(180f, 60f, 1f, true, 0f));
            Assert.LessOrEqual(most * CarveSprayRules.LifeMax, CarveSprayRules.Capacity, "the pool holds every bit alive at the most");

            float due = 0f;
            int total = 0;
            for (int i = 0; i < 60; i++) total += CarveSprayRules.Due(ref due, 30f, 1f / 60f);
            Assert.AreEqual(30, total, 1, "a second at 30 a second throws 30");
            Assert.AreEqual(CarveSprayRules.MaxPerFrame, CarveSprayRules.Due(ref due, 1000f, 0.5f), "a long frame throws no clump");
            CarveSprayRules.Due(ref due, 0f, 1f / 60f);
            Assert.AreEqual(0f, due, 0f, "nothing saved up while not throwing");
        }
    }
}
