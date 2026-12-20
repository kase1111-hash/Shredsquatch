using System;
using System.Collections.Generic;
using NUnit.Framework;
using Shredsquatch.Tracks;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// The track mesh's slots: first in first out, a high-water mark for what is drawn, one or two
    /// runs to upload a frame, and an index pattern that faces every quad up.
    /// </summary>
    [TestFixture]
    public class TrackRingTests
    {
        [Test]
        public void Slots_AreClaimedInOrder_AndWrap()
        {
            var ring = new TrackRing(5);
            for (int i = 0; i < 12; i++)
            {
                Assert.AreEqual(i % 5, ring.Claim(TrackKind.Groove, i));
            }
        }

        [Test]
        public void TheHighWaterMark_StopsAtCapacity_AndClearResetsIt()
        {
            var ring = new TrackRing(4);
            Assert.AreEqual(0, ring.HighWater);
            ring.Claim(TrackKind.Groove, 1f);
            ring.Claim(TrackKind.Groove, 1f);
            Assert.AreEqual(2, ring.HighWater);
            for (int i = 0; i < 10; i++) ring.Claim(TrackKind.Groove, 1f);
            Assert.AreEqual(4, ring.HighWater);

            ring.Clear();
            Assert.AreEqual(0, ring.HighWater);
            Assert.AreEqual(0, ring.DirtyRuns);
            Assert.AreEqual(0, ring.Claim(TrackKind.Print, 1f), "starts again at the first slot");
        }

        [Test]
        public void TheFramesDirtyRuns_CoverExactlyTheClaimedSlots()
        {
            var ring = new TrackRing(10);
            var random = new Random(3);
            for (int frame = 0; frame < 200; frame++)
            {
                int claims = random.Next(0, 14);
                var claimed = new HashSet<int>();
                for (int i = 0; i < claims; i++) claimed.Add(ring.Claim(TrackKind.Groove, frame));

                int runs = ring.DirtyRuns;
                Assert.LessOrEqual(runs, 2);
                Assert.AreEqual(claims == 0 ? 0 : 1, Math.Min(runs, 1));

                var covered = new HashSet<int>();
                for (int r = 0; r < runs; r++)
                {
                    ring.DirtyRun(r, out int start, out int count);
                    Assert.Greater(count, 0);
                    Assert.LessOrEqual(start + count, ring.Capacity);
                    for (int s = start; s < start + count; s++) Assert.IsTrue(covered.Add(s), "no slot twice");
                }
                Assert.IsTrue(claimed.SetEquals(covered), "frame " + frame);
                ring.ClearDirty();
            }
        }

        [Test]
        public void IndicesFaceUp_ForAStrokeDownTheSlope()
        {
            const int capacity = 3;
            var indices = new ushort[capacity * TrackRing.IndicesPerSegment];
            TrackRing.FillIndices(indices, capacity);

            // Every slot: section A at z = 0, B at z = 1, points left to right (x increasing) across +Z travel
            var x = new float[capacity * TrackRing.VerticesPerSegment];
            var z = new float[x.Length];
            for (int s = 0; s < capacity; s++)
            {
                for (int j = 0; j < TrackProfile.Across; j++)
                {
                    int a = s * TrackRing.VerticesPerSegment + j;
                    x[a] = x[a + TrackProfile.Across] = j * 0.1f;
                    z[a] = 0f;
                    z[a + TrackProfile.Across] = 1f;
                }
            }

            for (int t = 0; t < indices.Length; t += 3)
            {
                int i0 = indices[t], i1 = indices[t + 1], i2 = indices[t + 2];
                Assert.AreEqual(i0 / TrackRing.VerticesPerSegment, i1 / TrackRing.VerticesPerSegment, "within one slot");
                Assert.AreEqual(i0 / TrackRing.VerticesPerSegment, i2 / TrackRing.VerticesPerSegment, "within one slot");

                // y of Cross(b - a, c - a) for flat points: (c - a).x * (b - a).z - (b - a).x * (c - a).z
                float ex = x[i1] - x[i0], ez = z[i1] - z[i0];
                float fx = x[i2] - x[i0], fz = z[i2] - z[i0];
                float up = ez * fx - ex * fz;
                Assert.Greater(up, 0f, "triangle " + t / 3 + " faces up");
            }
        }

        [Test]
        public void TheFullRing_FitsSixteenBitIndices()
        {
            Assert.Less(4096 * TrackRing.VerticesPerSegment, 65536);
            Assert.AreEqual(10, TrackRing.VerticesPerSegment);
            Assert.AreEqual(24, TrackRing.IndicesPerSegment);
            Assert.Throws<ArgumentOutOfRangeException>(() => new TrackRing(7000));
        }

        [Test]
        public void LiveSegments_AreCountedByExpiry_AndKind()
        {
            var ring = new TrackRing(8);
            ring.Claim(TrackKind.Groove, 10f);
            ring.Claim(TrackKind.Print, 20f);
            ring.Claim(TrackKind.Print, 30f);
            ring.Claim(TrackKind.Groove, 40f);

            Assert.AreEqual(4, ring.CountLive(5f));
            Assert.AreEqual(3, ring.CountLive(10f), "gone at its expiry");
            Assert.AreEqual(1, ring.CountLive(25f, TrackKind.Print));
            Assert.AreEqual(1, ring.CountLive(25f, TrackKind.Groove));
            Assert.AreEqual(0, ring.CountLive(50f));

            ring.Clear();
            Assert.AreEqual(0, ring.CountLive(0f));
        }
    }
}
