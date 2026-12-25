using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Shredsquatch.Art;
using Shredsquatch.Props;
using Shredsquatch.Terrain;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>The way-boards to the canyons and the mine shafts (BigRideSigns, stood up by PropLayout): above each of them, where riders come by, and pointing the right way.</summary>
    [TestFixture]
    public class BigRideSignsTests
    {
        private static readonly TerrainFeatureSettings On = new TerrainFeatureSettings();

        private static List<PropPlan> Boards(int seed)
        {
            var plans = new List<PropPlan>();
            PropLayout.Plan(seed, On, -1152, 512, 1152, 8704, null, null, plans);
            return plans.Where(p => PropArt.IsWayBoard(p.Text)).ToList();
        }

        private static bool Belongs(PropPlan p, BigRide r)
        {
            return p.Text.Contains(r.Kind == BigRideKind.Canyon ? BigRideSigns.CanyonWord : BigRideSigns.MineWord) && Math.Abs(p.X - r.X) < 320
                && r.Z - p.Z >= BigRideSigns.Least && r.Z - p.Z <= BigRideSigns.Most;
        }

        [Test]
        public void EveryBoard_PointsToSomething_250To400MetresOn()
        {
            foreach (int seed in new[] { 1, 2, 5, 7, 42, 777, 2026 })
            {
                var rides = new List<BigRide>();
                BigRideLayout.InRect(seed, On, -1500, 0, 1500, 9000, rides);
                List<PropPlan> boards = Boards(seed);
                Assert.Greater(boards.Count, 10);
                foreach (PropPlan p in boards)
                {
                    string where = $"seed {seed}: '{p.Text}' at {p.X:F0}, {p.Z:F0}";
                    Assert.AreEqual(PropKind.InfoSign, p.Kind);
                    Assert.AreEqual(PropLayout.InfoStyle(p.Text), p.Variant, where);
                    Assert.IsTrue(rides.Any(r => Belongs(p, r) && (p.Text.StartsWith(PropArt.ArrowLeft) ? r.X < p.X - 60 : p.Text.EndsWith(PropArt.ArrowRight) ? r.X > p.X + 60 : Math.Abs(r.X - p.X) < 48)), where);
                }
            }
        }

        [Test]
        public void TheStartLanesFirstCanyon_AndItsFirstShaft_AreSignedDeadAheadAndFromTheRuns()
        {
            int all = 0, ahead = 0;
            for (int seed = 1; seed <= 40; seed++)
            {
                List<PropPlan> boards = Boards(seed);
                foreach (BigRideKind kind in new[] { BigRideKind.Canyon, BigRideKind.MineShaft })
                {
                    BigRide first = default;
                    bool found = false;
                    for (int lane = -3; lane <= 3; lane++)
                    {
                        if (!BigRideLayout.IsStartLane(seed, On, lane)) continue;
                        for (int slot = BigRideLayout.FirstSlot; slot <= BigRideLayout.FirstShaftSlot && !found; slot++) found = BigRideLayout.TryGet(seed, On, lane, slot, out first) && first.Kind == kind;
                    }
                    if (!found) continue;      // chutes side by side: the nearest free lane is a kilometre off
                    all++;
                    if (boards.Any(p => Belongs(p, first) && p.Text == BigRideSigns.TextOf(kind, 0))) ahead++;
                    Assert.GreaterOrEqual(boards.Count(p => Belongs(p, first)), 2, $"seed {seed}: {kind} at {first.X}, {first.Z}");
                }
            }
            Assert.Greater(all, 70);
            Assert.Greater(ahead, 0.95 * all, $"dead ahead: {ahead} of {all} (a drop or a cliff may have taken the ground)");
        }

        [Test]
        public void AlmostEveryOne_HasABoardAtLeast()
        {
            int all = 0, signed = 0;
            for (int seed = 1; seed <= 20; seed++)
            {
                var rides = new List<BigRide>();
                BigRideLayout.InRect(seed, On, -700, 0, 700, 9000, rides);
                List<PropPlan> boards = Boards(seed);
                foreach (BigRide r in rides)
                {
                    all++;
                    if (boards.Any(p => Belongs(p, r))) signed++;
                }
            }
            Assert.Greater(signed, 0.97 * all, $"{signed} of {all}");
        }

        [Test]
        public void OtherBoards_AreNotWayBoards()
        {
            foreach (string text in PropLayout.InfoTexts)
            {
                Assert.IsFalse(PropArt.IsWayBoard(text) || BigRideSigns.TryStyle(text, out _), text);
                Assert.AreEqual(PropArt.InfoSignTop, PropArt.InfoTopOf(text));
            }
            var none = new List<PropPlan>();
            PropLayout.Plan(42, new TerrainFeatureSettings { BigRides = false }, -1024, 512, 1024, 8704, null, null, none);
            Assert.IsFalse(none.Any(p => PropArt.IsWayBoard(p.Text)), "switched off, nothing points to them");
        }
    }
}
