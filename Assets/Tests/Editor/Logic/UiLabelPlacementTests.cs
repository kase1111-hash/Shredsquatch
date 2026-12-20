using System;
using NUnit.Framework;
using Shredsquatch.UI;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// Where speech bubbles go on the screen: over a speaker in view and on the screen, at the
    /// nearest side edge for one who is not, apart from each other, with the tail at the speaker.
    /// </summary>
    [TestFixture]
    public class UiLabelPlacementTests
    {
        private const float Width = 1920f;
        private const float Height = 1080f;

        [Test]
        public void Side_KeepsItsEdgeNearTheMiddle()
        {
            Assert.AreEqual(EdgeSide.Left, LabelPlacement.Side(-3f, EdgeSide.Right));
            Assert.AreEqual(EdgeSide.Right, LabelPlacement.Side(3f, EdgeSide.Left));

            // Straight behind (or ahead), a caption does not flick from edge to edge
            Assert.AreEqual(EdgeSide.Left, LabelPlacement.Side(LabelPlacement.SideDeadZone * 0.5f, EdgeSide.Left));
            Assert.AreEqual(EdgeSide.Right, LabelPlacement.Side(-LabelPlacement.SideDeadZone * 0.5f, EdgeSide.Right));
            Assert.AreEqual(EdgeSide.Left, LabelPlacement.Side(0f, EdgeSide.Left));
        }

        [Test]
        public void OnScreen_NeedsTheSpeakerInFrontAndInsideTheMargins()
        {
            Assert.IsTrue(LabelPlacement.OnScreen(960f, 540f, 10f, Width, Height));
            Assert.IsFalse(LabelPlacement.OnScreen(960f, 540f, 0.1f, Width, Height), "too close to the camera");
            Assert.IsFalse(LabelPlacement.OnScreen(960f, 540f, -8f, Width, Height), "behind the camera");
            Assert.IsFalse(LabelPlacement.OnScreen(LabelPlacement.AnchorMargin - 1f, 540f, 10f, Width, Height));
            Assert.IsFalse(LabelPlacement.OnScreen(Width - 5f, 540f, 10f, Width, Height));
            Assert.IsFalse(LabelPlacement.OnScreen(960f, Height + 40f, 10f, Width, Height));
            Assert.IsFalse(LabelPlacement.OnScreen(960f, -40f, 10f, Width, Height));
            Assert.IsFalse(LabelPlacement.OnScreen(float.NaN, 540f, 10f, Width, Height));
        }

        [Test]
        public void Above_HangsTheBoxOverTheSpeakerWithRoomForTheTail()
        {
            LabelPlacement.Above(900f, 400f, 200f, 60f, 44f, Width, Height, out float x, out float y);
            Assert.AreEqual(900f, x, 1e-4f);
            Assert.AreEqual(400f + 44f + 30f, y, 1e-4f);
        }

        [Test]
        public void Above_KeepsTheBoxOnTheScreen()
        {
            const float w = 300f;
            const float h = 70f;
            float[][] anchors =
            {
                new[] { 30f, 400f }, new[] { Width - 30f, 400f }, new[] { 960f, Height - 30f }, new[] { 30f, Height - 30f }
            };
            foreach (float[] anchor in anchors)
            {
                LabelPlacement.Above(anchor[0], anchor[1], w, h, 44f, Width, Height, out float x, out float y);
                Assert.GreaterOrEqual(x - w * 0.5f, LabelPlacement.ScreenMargin - 1e-3f, $"left at {anchor[0]},{anchor[1]}");
                Assert.LessOrEqual(x + w * 0.5f, Width - LabelPlacement.ScreenMargin + 1e-3f, $"right at {anchor[0]},{anchor[1]}");
                Assert.LessOrEqual(y + h * 0.5f, Height - LabelPlacement.ScreenMargin + 1e-3f, $"top at {anchor[0]},{anchor[1]}");
            }

            // A box wider than the screen is centred rather than thrown off one side
            LabelPlacement.Above(100f, 300f, Width + 200f, h, 44f, Width, Height, out float wideX, out _);
            Assert.AreEqual(Width * 0.5f, wideX, 1e-3f);
        }

        [Test]
        public void Caption_HugsItsEdgeWithRoomForTheArrow()
        {
            const float w = 300f;
            const float h = 60f;
            float gap = LabelPlacement.CaptionInset + LabelPlacement.ArrowWidth + LabelPlacement.ArrowGap;

            LabelPlacement.Caption(EdgeSide.Left, 200f, w, h, Width, out float x, out float y);
            Assert.AreEqual(gap, x - w * 0.5f, 1e-3f);
            Assert.AreEqual(200f, y - h * 0.5f, 1e-3f);

            LabelPlacement.Caption(EdgeSide.Right, 200f, w, h, Width, out x, out y);
            Assert.AreEqual(gap, Width - (x + w * 0.5f), 1e-3f);
            Assert.AreEqual(200f, y - h * 0.5f, 1e-3f);
        }

        [Test]
        public void Separate_PushesOverlappingBoxesApart()
        {
            // Three bubbles over a crowd of speakers, all wanting the same place
            float[] x = { 900f, 940f, 960f };
            float[] y = { 500f, 510f, 505f };
            float[] w = { 260f, 200f, 300f };
            float[] h = { 60f, 80f, 60f };
            bool[] active = { true, true, true };

            LabelPlacement.Separate(x, y, w, h, active, 3, Height);
            AssertApart(x, y, w, h, active);
            for (int i = 0; i < 3; i++)
            {
                Assert.LessOrEqual(y[i] + h[i] * 0.5f, Height - LabelPlacement.ScreenMargin + 1e-3f, "stays on the screen");
            }
        }

        [Test]
        public void Separate_PushesDownWhenThereIsNoRoomAbove()
        {
            float[] x = { 960f, 960f };
            float[] y = { Height - 50f, Height - 50f };
            float[] w = { 300f, 300f };
            float[] h = { 60f, 60f };
            bool[] active = { true, true };

            LabelPlacement.Separate(x, y, w, h, active, 2, Height);
            AssertApart(x, y, w, h, active);
            for (int i = 0; i < 2; i++)
            {
                Assert.LessOrEqual(y[i] + h[i] * 0.5f, Height - LabelPlacement.ScreenMargin + 1e-3f);
                Assert.GreaterOrEqual(y[i] - h[i] * 0.5f, LabelPlacement.ScreenMargin - 1e-3f);
            }
        }

        [Test]
        public void Separate_LeavesBoxesAloneThatDoNotTouch()
        {
            float[] x = { 300f, 1500f, 960f };
            float[] y = { 500f, 500f, 500f };
            float[] w = { 200f, 200f, 200f };
            float[] h = { 60f, 60f, 60f };

            // The third is a caption at the edge, not in the scene: it takes no part
            bool[] active = { true, true, false };
            y[2] = 500f;
            x[2] = 320f;

            LabelPlacement.Separate(x, y, w, h, active, 3, Height);
            Assert.AreEqual(500f, y[0]);
            Assert.AreEqual(500f, y[1]);
            Assert.AreEqual(500f, y[2]);
        }

        [Test]
        public void Tail_PointsAtTheSpeaker()
        {
            const float w = 240f;
            const float h = 60f;

            // Straight below the box: no lean, as long as the gap (up to its longest)
            LabelPlacement.Tail(0f, -h * 0.5f - 30f, w, h, 14f, 44f, out float baseX, out float length, out float angle);
            Assert.AreEqual(0f, baseX, 1e-4f);
            Assert.AreEqual(30f, length, 1e-3f);
            Assert.AreEqual(0f, angle, 1e-3f);

            // Below and to the right: the tail leaves from above the speaker and leans to them
            LabelPlacement.Tail(60f, -h * 0.5f - 40f, w, h, 14f, 44f, out baseX, out length, out angle);
            Assert.AreEqual(60f, baseX, 1e-4f);
            Assert.AreEqual(40f, length, 1e-3f);
            Assert.AreEqual(0f, angle, 1e-3f);

            // Far to the side: it leaves from the corner's end of the straight edge and leans over
            LabelPlacement.Tail(400f, -h * 0.5f - 40f, w, h, 14f, 44f, out baseX, out length, out angle);
            Assert.AreEqual(w * 0.5f - LabelPlacement.TailInset, baseX, 1e-4f);
            Assert.Greater(angle, 0f);
            Assert.LessOrEqual(angle, LabelPlacement.TailMaxAngle + 1e-4f);
            Assert.AreEqual(44f, length, 1e-3f, "no longer than its longest");

            LabelPlacement.Tail(-400f, -h * 0.5f - 40f, w, h, 14f, 44f, out baseX, out _, out angle);
            Assert.AreEqual(-(w * 0.5f - LabelPlacement.TailInset), baseX, 1e-4f);
            Assert.Less(angle, 0f);
            Assert.GreaterOrEqual(angle, -LabelPlacement.TailMaxAngle - 1e-4f);

            // Right under the box's edge, the tail is still a stub that shows
            LabelPlacement.Tail(0f, -h * 0.5f, w, h, 14f, 44f, out _, out length, out angle);
            Assert.AreEqual(14f, length, 1e-3f);
            Assert.IsFalse(float.IsNaN(angle));
        }

        private static void AssertApart(float[] x, float[] y, float[] w, float[] h, bool[] active)
        {
            for (int i = 0; i < x.Length; i++)
            {
                for (int j = i + 1; j < x.Length; j++)
                {
                    if (!active[i] || !active[j]) continue;
                    bool apartX = Math.Abs(x[i] - x[j]) >= (w[i] + w[j]) * 0.5f + LabelPlacement.BubbleGap - 1e-3f;
                    bool apartY = Math.Abs(y[i] - y[j]) >= (h[i] + h[j]) * 0.5f + LabelPlacement.BubbleGap - 1e-3f;
                    Assert.IsTrue(apartX || apartY, $"boxes {i} and {j} still overlap");
                }
            }
        }
    }
}
