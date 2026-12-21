using System;

namespace Shredsquatch.UI
{
    /// <summary>The screen edge a caption for a speaker out of view goes to.</summary>
    public enum EdgeSide
    {
        Left,
        Right
    }

    /// <summary>
    /// Where speech bubbles go on the screen, in canvas (reference) pixels with the origin at the
    /// bottom left: above the speaker while they are in view, kept on the screen and apart from
    /// each other; as a caption stacked up the nearest side edge while they are not. The edge
    /// captions start above the HUD's bottom corners and stay under its hazard warnings.
    /// </summary>
    public static class LabelPlacement
    {
        /// <summary>Bubbles keep this far inside the screen edges.</summary>
        public const float ScreenMargin = 12f;

        /// <summary>A speaker this close to an edge (or past it) gets a caption rather than a bubble.</summary>
        public const float AnchorMargin = 24f;

        /// <summary>From the screen edge to the caption's arrow.</summary>
        public const float CaptionInset = 20f;
        public const float ArrowWidth = 26f;
        public const float ArrowGap = 4f;

        /// <summary>
        /// The lowest caption's bottom edge: above the powerup timers (bottom left, top 170) and
        /// the speed panel (bottom right, top 138).
        /// </summary>
        public const float CaptionBottom = 186f;
        public const float CaptionGap = 10f;

        /// <summary>Gap kept between two bubbles that would overlap.</summary>
        public const float BubbleGap = 8f;

        /// <summary>Camera-space metres either side of straight ahead (or behind) where a caption keeps its side.</summary>
        public const float SideDeadZone = 0.75f;

        /// <summary>Tails stay this far in from the bubble's sides (its round corners).</summary>
        public const float TailInset = 26f;
        public const float TailMaxAngle = 50f;

        /// <summary>
        /// The side for a speaker out of view, from where they are across the camera (camera
        /// space, metres): near the middle the previous side is kept so a caption does not
        /// flick from one edge to the other.
        /// </summary>
        public static EdgeSide Side(float cameraX, EdgeSide previous)
        {
            if (cameraX < -SideDeadZone) return EdgeSide.Left;
            if (cameraX > SideDeadZone) return EdgeSide.Right;
            return previous;
        }

        /// <summary>A speaker's head in front of the camera and inside the screen: they get a bubble.</summary>
        public static bool OnScreen(float x, float y, float depth, float width, float height)
        {
            return depth > PopupMotion.NearDepth
                && x >= AnchorMargin && x <= width - AnchorMargin
                && y >= AnchorMargin && y <= height - AnchorMargin;
        }

        /// <summary>
        /// The centre of a box hung above an anchor with room for its tail, then kept inside the
        /// screen (a speaker near the top edge gets the bubble beside rather than above).
        /// </summary>
        public static void Above(float anchorX, float anchorY, float boxWidth, float boxHeight, float tail,
            float width, float height, out float centreX, out float centreY)
        {
            centreX = Clamp(anchorX, ScreenMargin + boxWidth * 0.5f, width - ScreenMargin - boxWidth * 0.5f);
            centreY = Clamp(anchorY + tail + boxHeight * 0.5f, ScreenMargin + boxHeight * 0.5f,
                height - ScreenMargin - boxHeight * 0.5f);
        }

        /// <summary>
        /// The centre of a caption box at a side edge whose bottom is at bottom, with its arrow
        /// between it and the edge.
        /// </summary>
        public static void Caption(EdgeSide side, float bottom, float boxWidth, float boxHeight, float width,
            out float centreX, out float centreY)
        {
            Caption(side, bottom, 0f, boxWidth, boxHeight, width, out centreX, out centreY);
        }

        /// <summary>The same, with the arrow a further extraInset in from the edge (clear of the touch controls there).</summary>
        public static void Caption(EdgeSide side, float bottom, float extraInset, float boxWidth, float boxHeight, float width,
            out float centreX, out float centreY)
        {
            float fromEdge = extraInset + CaptionInset + ArrowWidth + ArrowGap + boxWidth * 0.5f;
            centreX = side == EdgeSide.Left ? fromEdge : width - fromEdge;
            centreY = bottom + boxHeight * 0.5f;
        }

        /// <summary>
        /// Push overlapping boxes apart, up the screen: the lower of two keeps its place near its
        /// speaker and the higher one moves up, or down when it would leave the top of the screen.
        /// Boxes are centres and sizes; only active ones take part.
        /// </summary>
        public static void Separate(float[] centreX, float[] centreY, float[] width, float[] height, bool[] active,
            int count, float screenHeight)
        {
            for (int pass = 0; pass < 4; pass++)
            {
                bool moved = false;
                for (int i = 0; i < count; i++)
                {
                    if (!active[i]) continue;
                    for (int j = i + 1; j < count; j++)
                    {
                        if (!active[j]) continue;

                        float needX = (width[i] + width[j]) * 0.5f + BubbleGap;
                        float needY = (height[i] + height[j]) * 0.5f + BubbleGap;
                        if (Math.Abs(centreX[i] - centreX[j]) >= needX) continue;
                        float apart = Math.Abs(centreY[i] - centreY[j]);
                        if (apart >= needY) continue;

                        // Equal heights: the later one moves, so the order holds still frame to frame
                        int upper = centreY[j] >= centreY[i] ? j : i;
                        int lower = upper == j ? i : j;
                        float push = needY - apart;

                        float top = screenHeight - ScreenMargin - height[upper] * 0.5f;
                        float room = top - centreY[upper];
                        if (room >= push)
                        {
                            centreY[upper] += push;
                        }
                        else
                        {
                            centreY[upper] = Math.Max(centreY[upper], top);
                            float bottom = ScreenMargin + height[lower] * 0.5f;
                            centreY[lower] = Math.Max(bottom, centreY[upper] - needY);
                        }
                        moved = true;
                    }
                }
                if (!moved) return;
            }
        }

        /// <summary>
        /// The tail of a bubble, in the bubble's own (unscaled) space with the box centred on the
        /// origin: where it leaves the bottom edge, how long it is and how far it leans (degrees,
        /// positive toward +x) to point at the anchor.
        /// </summary>
        public static void Tail(float anchorX, float anchorY, float boxWidth, float boxHeight, float minLength,
            float maxLength, out float baseX, out float length, out float angle)
        {
            float half = Math.Max(0f, boxWidth * 0.5f - TailInset);
            baseX = Clamp(anchorX, -half, half);

            float dx = anchorX - baseX;
            float dy = -boxHeight * 0.5f - anchorY;     // how far the anchor is below the bottom edge
            length = Clamp(MathF.Sqrt(dx * dx + dy * dy), minLength, maxLength);
            angle = dy > 0.001f || Math.Abs(dx) > 0.001f
                ? Clamp(MathF.Atan2(dx, Math.Max(dy, 0.001f)) * (180f / MathF.PI), -TailMaxAngle, TailMaxAngle)
                : 0f;
        }

        private static float Clamp(float value, float min, float max)
        {
            if (max < min) return (min + max) * 0.5f;
            if (value < min) return min;
            return value > max ? max : value;
        }
    }
}
