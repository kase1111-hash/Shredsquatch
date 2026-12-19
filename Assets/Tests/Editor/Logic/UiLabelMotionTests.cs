using System;
using NUnit.Framework;
using Shredsquatch.UI;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// How the points popups and speech bubbles move: the popup's rise, punch and fade, when a
    /// second hit joins the first popup, and each bubble mood's pop and wobble.
    /// </summary>
    [TestFixture]
    public class UiLabelMotionTests
    {
        private static readonly BubbleMood[] Moods = { BubbleMood.Chatter, BubbleMood.Cheer, BubbleMood.Angry, BubbleMood.Scared };

        [Test]
        public void Popup_RisesItsHeightAndSlowsTowardTheTop()
        {
            Assert.AreEqual(0f, PopupMotion.Rise(0f), 1e-5f);
            Assert.AreEqual(PopupMotion.RiseMetres, PopupMotion.Rise(PopupMotion.Seconds), 1e-5f);
            Assert.AreEqual(PopupMotion.RiseMetres, PopupMotion.Rise(10f), 1e-5f, "it stops at the top");

            // Eased out: more than half the height in the first half of the time
            Assert.Greater(PopupMotion.Rise(PopupMotion.Seconds * 0.5f), PopupMotion.RiseMetres * 0.5f);

            float previous = -1f;
            for (float age = 0f; age <= PopupMotion.Seconds; age += 0.05f)
            {
                float rise = PopupMotion.Rise(age);
                Assert.GreaterOrEqual(rise, previous);
                previous = rise;
            }
        }

        [Test]
        public void Popup_FadesInQuicklyAndOutAtTheEnd()
        {
            float life = PopupMotion.Seconds;
            Assert.AreEqual(0f, PopupMotion.Alpha(0f, life), 1e-5f);
            Assert.AreEqual(1f, PopupMotion.Alpha(PopupMotion.FadeInSeconds, life), 1e-5f);
            Assert.AreEqual(1f, PopupMotion.Alpha(life * 0.5f, life), 1e-5f);
            Assert.AreEqual(0.5f, PopupMotion.Alpha(life - PopupMotion.FadeOutSeconds * 0.5f, life), 1e-4f);
            Assert.AreEqual(0f, PopupMotion.Alpha(life, life), 1e-5f);
            Assert.AreEqual(0f, PopupMotion.Alpha(-1f, life));
            Assert.AreEqual(0f, PopupMotion.Alpha(float.NaN, life));

            for (float age = 0f; age < life + 0.5f; age += 0.03f)
            {
                float alpha = PopupMotion.Alpha(age, life);
                Assert.IsTrue(alpha >= 0f && alpha <= 1f, $"alpha {alpha} at {age}");
            }
        }

        [Test]
        public void Popup_PunchesInThenSettles()
        {
            Assert.Greater(PopupMotion.Punch(0f), 1.3f, "it lands big");
            Assert.AreEqual(1f, PopupMotion.Punch(0.6f), 0.01f, "and is still well before it fades");
            Assert.AreEqual(1f, PopupMotion.Punch(float.NaN));

            for (float age = 0f; age < 2f; age += 0.01f)
            {
                float punch = PopupMotion.Punch(age);
                Assert.IsTrue(punch > 0.5f && punch <= 1.6f + 1e-4f, $"punch {punch} at {age}");
            }
        }

        [Test]
        public void Popup_ShrinksWithDistanceButStaysReadable()
        {
            Assert.AreEqual(1f, PopupMotion.DistanceScale(2f), 1e-5f);
            Assert.AreEqual(0.62f, PopupMotion.DistanceScale(500f), 1e-5f);

            float previous = 2f;
            for (float depth = 0f; depth < 200f; depth += 5f)
            {
                float scale = PopupMotion.DistanceScale(depth);
                Assert.LessOrEqual(scale, previous);
                previous = scale;
            }
        }

        [Test]
        public void Popup_JoinsOnlyQuickNearbyHitsOfTheSameKind()
        {
            Assert.IsTrue(PopupMotion.CanMerge(true, 1f, 0.1f));
            Assert.IsTrue(PopupMotion.CanMerge(true, PopupMotion.MergeMetres, PopupMotion.MergeSeconds));
            Assert.IsFalse(PopupMotion.CanMerge(false, 1f, 0.1f), "a different kind gets its own popup");
            Assert.IsFalse(PopupMotion.CanMerge(true, PopupMotion.MergeMetres + 0.5f, 0.1f), "too far apart");
            Assert.IsFalse(PopupMotion.CanMerge(true, 1f, PopupMotion.MergeSeconds + 0.1f), "too late");

            // A popup that was added to stays up long enough to read the new total
            Assert.GreaterOrEqual(PopupMotion.MergedSeconds, PopupMotion.FadeOutSeconds * 2f);
        }

        [Test]
        public void Bubble_LifetimeIsKeptReasonable()
        {
            Assert.AreEqual(BubbleMotion.MinSeconds, BubbleMotion.Lifetime(0f));
            Assert.AreEqual(BubbleMotion.MinSeconds, BubbleMotion.Lifetime(-4f));
            Assert.AreEqual(BubbleMotion.MinSeconds, BubbleMotion.Lifetime(float.NaN));
            Assert.AreEqual(3f, BubbleMotion.Lifetime(3f));
            Assert.AreEqual(BubbleMotion.MaxSeconds, BubbleMotion.Lifetime(100f));
            Assert.AreEqual(BubbleMotion.MaxSeconds, BubbleMotion.Lifetime(float.PositiveInfinity));
        }

        [Test]
        public void Bubble_PopsInAndFadesOut()
        {
            foreach (BubbleMood mood in Moods)
            {
                Assert.Less(BubbleMotion.Scale(0f, mood), 0.7f, mood + " starts small");
                Assert.AreEqual(1f, BubbleMotion.Scale(1f, mood), 0.01f, mood + " settles at full size");
                Assert.AreEqual(1f, BubbleMotion.Scale(float.NaN, mood));

                for (float age = 0f; age < 2f; age += 0.01f)
                {
                    float scale = BubbleMotion.Scale(age, mood);
                    Assert.IsTrue(scale > 0.3f && scale < 1.4f, $"{mood} scale {scale} at {age}");
                }
            }

            Assert.AreEqual(0f, BubbleMotion.Alpha(0f, 3f), 1e-5f);
            Assert.AreEqual(1f, BubbleMotion.Alpha(1f, 3f), 1e-5f);
            Assert.AreEqual(0f, BubbleMotion.Alpha(3f, 3f), 1e-5f);
            Assert.AreEqual(0f, BubbleMotion.Alpha(float.NaN, 3f));
        }

        [Test]
        public void Bubble_MoodMotionStaysSmall()
        {
            foreach (BubbleMood mood in Moods)
            {
                for (float age = 0f; age < 8f; age += 0.013f)
                {
                    BubbleMotion.Offset(mood, age, out float x, out float y);
                    Assert.LessOrEqual(Math.Abs(x), 6f, $"{mood} x at {age}");
                    Assert.LessOrEqual(Math.Abs(y), 8f, $"{mood} y at {age}");
                }
            }

            // Chatter bobs and a cheer hops: up and down only, and a hop never sinks
            for (float age = 0f; age < 4f; age += 0.05f)
            {
                BubbleMotion.Offset(BubbleMood.Chatter, age, out float x, out _);
                Assert.AreEqual(0f, x);
                BubbleMotion.Offset(BubbleMood.Cheer, age, out x, out float hop);
                Assert.AreEqual(0f, x);
                Assert.GreaterOrEqual(hop, 0f);
            }

            // An angry shake settles down
            Assert.Less(MaxShake(BubbleMood.Angry, 3f, 4f), MaxShake(BubbleMood.Angry, 0f, 0.5f) * 0.2f);

            // Negative or NaN ages do not throw it about
            BubbleMotion.Offset(BubbleMood.Angry, float.NaN, out float nx, out float ny);
            Assert.IsFalse(float.IsNaN(nx) || float.IsNaN(ny));
        }

        [Test]
        public void Bubble_ShrinksWithDistanceButLessThanAPopupAtRange()
        {
            Assert.AreEqual(1f, BubbleMotion.DistanceScale(1f), 1e-5f);
            Assert.AreEqual(0.72f, BubbleMotion.DistanceScale(1000f), 1e-5f);

            // Its words have to stay readable: far off it stays bigger than a popup does
            Assert.Greater(BubbleMotion.DistanceScale(1000f), PopupMotion.DistanceScale(1000f));

            float previous = 2f;
            for (float depth = 0f; depth < 150f; depth += 5f)
            {
                float scale = BubbleMotion.DistanceScale(depth);
                Assert.LessOrEqual(scale, previous, $"at {depth} m");
                Assert.GreaterOrEqual(scale, 0.72f - 1e-5f, $"at {depth} m");
                previous = scale;
            }
        }

        private static float MaxShake(BubbleMood mood, float from, float to)
        {
            float max = 0f;
            for (float age = from; age < to; age += 0.002f)
            {
                BubbleMotion.Offset(mood, age, out float x, out _);
                max = Math.Max(max, Math.Abs(x));
            }
            return max;
        }
    }
}
