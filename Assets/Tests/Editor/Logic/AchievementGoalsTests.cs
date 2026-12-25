using System;
using System.Collections.Generic;
using NUnit.Framework;
using Shredsquatch.Progression;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>What the unlock pop-up names next: something near, never a hidden one or a surprise.</summary>
    [TestFixture]
    public class AchievementGoalsTests
    {
        private static readonly AchievementId[] Surprises =
        {
            AchievementId.GetMeOff, AchievementId.NotWaldo, AchievementId.HostileTakeover, AchievementId.OldFriend, AchievementId.GoldenLegend
        };

        private static float None(AchievementId id) => 0f;

        [Test]
        public void EveryAchievement_HasOneRow_WithWordsThatFitAPhonesLine()
        {
            var seen = new HashSet<AchievementId>();
            foreach (AchievementGoals.Goal goal in AchievementGoals.Table)
            {
                Assert.IsTrue(seen.Add(goal.Id), goal.Id + " twice");
                Assert.IsNotEmpty(goal.Short);
                Assert.LessOrEqual(goal.Short.Length, AchievementGoals.LongestShort, goal.Short);
                Assert.That(goal.Ease, Is.InRange(0f, 1f));
            }
            foreach (AchievementId id in Enum.GetValues(typeof(AchievementId))) Assert.IsTrue(seen.Contains(id), id + " has no row");
        }

        [Test]
        public void ASurprise_IsNeverNamed_AndEverythingElseIsInItsTurn()
        {
            // Unlock whatever is named until nothing is left to name
            var open = new HashSet<AchievementId>((AchievementId[])Enum.GetValues(typeof(AchievementId)));
            AchievementId last = AchievementId.GetMeOff;
            while (AchievementGoals.TryNext(last, open.Contains, None, out AchievementGoals.Goal next))
            {
                CollectionAssert.DoesNotContain(Surprises, next.Id);
                Assert.IsTrue(open.Remove(next.Id), next.Id + " named twice");
                last = next.Id;
            }
            CollectionAssert.AreEquivalent(Surprises, open);
        }

        [Test]
        public void TheNearestToDone_GoesFirst()
        {
            Func<AchievementId, float> share = id => id == AchievementId.TrickMaster ? 0.9f : id == AchievementId.RailRider ? 0.6f : 0f;
            Assert.IsTrue(AchievementGoals.TryNext(AchievementId.FirstRun, _ => true, share, out AchievementGoals.Goal next));
            Assert.AreEqual(AchievementId.TrickMaster, next.Id);
        }

        [Test]
        public void WithNoneNear_AnotherOfItsKindGoesFirst()
        {
            Assert.IsTrue(AchievementGoals.TryNext(AchievementId.GoneFishing, id => id != AchievementId.FirstRun, None, out AchievementGoals.Goal next));
            Assert.AreEqual(AchievementId.CurlingWin, next.Id);
            Assert.IsTrue(AchievementGoals.TryNext(AchievementId.BearTag, id => id != AchievementId.FirstRun, id => id == AchievementId.BearTracker ? 0.3f : 0f, out next));
            Assert.AreEqual(AchievementId.BearTracker, next.Id, "one of five bears tagged");
        }

        [Test]
        public void ALongWay_IsNotNamedBeforeItsFirstStep()
        {
            // Of the distances and the scores the shorter is always the nearer
            foreach (float km in new[] { 0f, 4f, 9f })
            {
                Func<AchievementId, float> share = id => id == AchievementId.Distance5K ? Math.Min(km / 5f, 1f)
                    : id == AchievementId.Distance10K ? km / 10f : id == AchievementId.Distance20K ? km / 20f : id == AchievementId.Distance30K ? km / 30f : 0f;
                Func<AchievementId, bool> distances = id => id == AchievementId.Distance5K && km < 5f || id == AchievementId.Distance10K
                    || id == AchievementId.Distance20K || id == AchievementId.Distance30K;
                Assert.IsTrue(AchievementGoals.TryNext(AchievementId.FirstRun, distances, share, out AchievementGoals.Goal next));
                Assert.AreEqual(km < 5f ? AchievementId.Distance5K : AchievementId.Distance10K, next.Id);
            }
        }

        [TestCase(AchievementGoals.Measure.Count, 640f, 1000f, "640 of 1,000")]
        [TestCase(AchievementGoals.Measure.Count, 0f, 1000f, null)]
        [TestCase(AchievementGoals.Measure.Metres, 640.9f, 1000f, "640 of 1,000 m")]
        [TestCase(AchievementGoals.Measure.Metres, 0.4f, 1000f, null)]
        [TestCase(AchievementGoals.Measure.BestKm, 7.428f, 10f, "best 7.42 km")]
        [TestCase(AchievementGoals.Measure.BestKm, 4.999f, 5f, "best 4.99 km")]
        [TestCase(AchievementGoals.Measure.BestPoints, 312450f, 500000f, "best 312,450")]
        [TestCase(AchievementGoals.Measure.None, 3f, 5f, null)]
        public void Progress_IsSaidInItsOwnTerms(AchievementGoals.Measure measure, float progress, float target, string text)
        {
            Assert.AreEqual(text, AchievementGoals.Progress(measure, progress, target));
        }

        [Test]
        public void ALine_IsWhatItIsForAndHowFar()
        {
            Assert.AreEqual("Land 1,000 tricks: 640 of 1,000", AchievementGoals.Line("Land 1,000 tricks", "640 of 1,000"));
            Assert.AreEqual("Hit it", AchievementGoals.Line("Hit it", null));
        }
    }
}
