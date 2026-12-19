using System.Collections.Generic;
using NUnit.Framework;
using Shredsquatch.UI;
using Shredsquatch.UI.Layout;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// The world labels' pools: a fixed number of popups and bubbles, where a new label takes a
    /// free slot or else the oldest one, so a burst of hits never grows the canvas.
    /// </summary>
    [TestFixture]
    public class UiLabelSlotsTests
    {
        [Test]
        public void Acquire_HandsOutFreeSlotsFirst()
        {
            var slots = new LabelSlots(3);
            Assert.AreEqual(3, slots.Capacity);
            Assert.AreEqual(-1, slots.Oldest());

            var seen = new HashSet<int>();
            for (int i = 0; i < 3; i++)
            {
                int slot = slots.Acquire(out bool replaced);
                Assert.IsFalse(replaced, "a free slot was there");
                Assert.IsTrue(seen.Add(slot), "each slot once");
                Assert.IsTrue(slots.IsLive(slot));
            }
            Assert.AreEqual(3, slots.LiveCount);
        }

        [Test]
        public void Acquire_WhenFull_ReplacesTheOldest()
        {
            var slots = new LabelSlots(3);
            int a = slots.Acquire(out _);
            int b = slots.Acquire(out _);
            int c = slots.Acquire(out _);

            Assert.AreEqual(a, slots.Acquire(out bool replaced));
            Assert.IsTrue(replaced);
            Assert.AreEqual(3, slots.LiveCount, "never more than the cap");

            // ...then the next oldest, in turn
            Assert.AreEqual(b, slots.Acquire(out replaced));
            Assert.IsTrue(replaced);
            Assert.AreEqual(c, slots.Acquire(out replaced));
            Assert.AreEqual(a, slots.Acquire(out replaced));
        }

        [Test]
        public void Touch_KeepsARefreshedLabelFromGoingNext()
        {
            var slots = new LabelSlots(3);
            int a = slots.Acquire(out _);
            int b = slots.Acquire(out _);
            slots.Acquire(out _);

            // A popup that a fresh hit added to counts as new
            slots.Touch(a);
            Assert.AreEqual(b, slots.Oldest());
            Assert.AreEqual(b, slots.Acquire(out bool replaced));
            Assert.IsTrue(replaced);
        }

        [Test]
        public void Release_FreesTheSlotForTheNextLabel()
        {
            var slots = new LabelSlots(2);
            int a = slots.Acquire(out _);
            int b = slots.Acquire(out _);

            slots.Release(a);
            Assert.IsFalse(slots.IsLive(a));
            Assert.IsTrue(slots.IsLive(b));
            Assert.AreEqual(1, slots.LiveCount);
            Assert.AreEqual(b, slots.Oldest());

            Assert.AreEqual(a, slots.Acquire(out bool replaced));
            Assert.IsFalse(replaced);

            // Releasing twice, or a slot that is free, changes nothing
            slots.Release(a);
            slots.Release(a);
            Assert.AreEqual(1, slots.LiveCount);
        }

        [Test]
        public void Clear_EmptiesEverySlot()
        {
            var slots = new LabelSlots(4);
            for (int i = 0; i < 6; i++) slots.Acquire(out _);

            slots.Clear();
            Assert.AreEqual(0, slots.LiveCount);
            Assert.AreEqual(-1, slots.Oldest());
            for (int i = 0; i < slots.Capacity; i++) Assert.IsFalse(slots.IsLive(i));

            slots.Acquire(out bool replaced);
            Assert.IsFalse(replaced);
            Assert.AreEqual(1, slots.LiveCount);
        }

        [Test]
        public void SlotsOutOfRange_AreIgnored()
        {
            var slots = new LabelSlots(2);
            Assert.IsFalse(slots.IsLive(-1));
            Assert.IsFalse(slots.IsLive(2));

            slots.Touch(5);
            slots.Release(-3);
            slots.Release(2);
            Assert.AreEqual(0, slots.LiveCount);
        }

        [Test]
        public void Capacity_IsAtLeastOne()
        {
            var slots = new LabelSlots(0);
            Assert.AreEqual(1, slots.Capacity);
            Assert.AreEqual(0, slots.Acquire(out bool replaced));
            Assert.IsFalse(replaced);
            Assert.AreEqual(0, slots.Acquire(out replaced));
            Assert.IsTrue(replaced);
        }

        [TestCase(WorldLabelLayout.PopupCount)]
        [TestCase(WorldLabelLayout.BubbleCount)]
        public void ABurstOfLabels_NeverExceedsThePool(int capacity)
        {
            var slots = new LabelSlots(capacity);
            for (int i = 0; i < 1000; i++)
            {
                int slot = slots.Acquire(out _);
                Assert.IsTrue(slot >= 0 && slot < capacity);
                Assert.LessOrEqual(slots.LiveCount, capacity);

                // Some labels end on their own along the way
                if (i % 7 == 0) slots.Release((i / 7) % capacity);
            }
        }
    }
}
