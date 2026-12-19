namespace Shredsquatch.UI.Layout
{
    /// <summary>
    /// The world labels' pooled nodes: the points popups and the speech bubbles. They are not a
    /// fixed layout like the HUD: each label waits at the canvas's bottom-left corner until
    /// WorldLabels moves it over what it labels, every frame. What this declares is the inside
    /// of one label, and how many of each there can be at once.
    /// </summary>
    public static class WorldLabelLayout
    {
        /// <summary>Points popups up at once; a ninth hit reuses the oldest.</summary>
        public const int PopupCount = 8;

        /// <summary>Speech bubbles up at once; a fourth line replaces the oldest.</summary>
        public const int BubbleCount = 3;

        // Popups: the word ("POP!") over the points ("+100"), standing on the point they rose from
        public const float PopupWidth = 420f;
        public const float PopupHeight = 96f;
        public const float PopupNumberHeight = 58f;
        public const int PopupNumberFont = 46;
        public const int PopupWordFont = 28;

        // Bubbles: a rounded box with a tinted edge and a tail toward the speaker
        public const int BubbleFont = 24;
        public const float BubbleEdge = 4f;
        public const float BubblePadX = 18f;
        public const float BubblePadY = 11f;
        public const float BubbleMaxTextWidth = 340f;
        public const float BubbleMinWidth = 96f;
        public const float BubbleMinHeight = 52f;

        /// <summary>Tail widths where it leaves the box: the pale fill, and the tinted edge round it.</summary>
        public const float TailWidth = 22f;
        public const float TailEdgeWidth = 31f;
        public const float TailMinLength = 14f;
        public const float TailMaxLength = 44f;

        /// <summary>
        /// How far the tail starts inside the box, so the join hides the box's edge, and a tail
        /// leaning all the way over keeps its top corners inside the box.
        /// </summary>
        public const float TailOverlap = 12f;

        public const float ArrowHeight = 30f;

        /// <summary>Bubbles shown as edge captions are a little smaller: they are not in the scene.</summary>
        public const float CaptionScale = 0.9f;

        public static readonly string[] PopupIds = Ids("pop", PopupCount, "");
        public static readonly string[] PopupWordIds = Ids("pop", PopupCount, "Word");
        public static readonly string[] PopupNumberIds = Ids("pop", PopupCount, "Number");

        public static readonly string[] BubbleIds = Ids("bubble", BubbleCount, "");
        public static readonly string[] BubbleShadowIds = Ids("bubble", BubbleCount, "Shadow");
        public static readonly string[] BubbleTailEdgeIds = Ids("bubble", BubbleCount, "TailEdge");
        public static readonly string[] BubbleEdgeIds = Ids("bubble", BubbleCount, "Edge");
        public static readonly string[] BubbleFillIds = Ids("bubble", BubbleCount, "Fill");
        public static readonly string[] BubbleTailIds = Ids("bubble", BubbleCount, "Tail");
        public static readonly string[] BubbleArrowIds = Ids("bubble", BubbleCount, "Arrow");
        public static readonly string[] BubbleTextIds = Ids("bubble", BubbleCount, "Text");

        public static UiScreen Build()
        {
            var s = new UiScreen("WorldLabels");

            for (int i = 0; i < PopupCount; i++)
            {
                // Pivot at the bottom middle: the popup stands on the point it rises from
                UiNode root = s.Group(PopupIds[i], null, UiPlace.BottomLeft(0f, 0f, PopupWidth, PopupHeight)).Hide();
                root.PivotX = 0.5f;
                root.PivotY = 0f;

                s.Text(PopupWordIds[i], PopupIds[i], UiPlace.TopStretch(0f, 0f, PopupHeight - PopupNumberHeight),
                    "", PopupWordFont, LabelStyle.WordColor, UiAlign.Bottom, true).Outlined();
                s.Text(PopupNumberIds[i], PopupIds[i], UiPlace.BottomStretch(0f, 0f, PopupNumberHeight),
                    "", PopupNumberFont, UiColors.Gold, UiAlign.Bottom, true).Outlined();
            }

            for (int i = 0; i < BubbleCount; i++)
            {
                // Pivot in the middle of the box; the box is sized to the line when it is shouted
                string id = BubbleIds[i];
                UiNode root = s.Group(id, null, UiPlace.BottomLeft(0f, 0f, 200f, BubbleMinHeight)).Hide();
                root.PivotX = 0.5f;
                root.PivotY = 0.5f;

                // Drawn in this order: shadow, the tail's edge, the box's edge, the fill over both,
                // the fill's tail over the box's bottom edge (a seamless join), then the words
                s.Image(BubbleShadowIds[i], id, UiPlace.Stretch(5f, -7f, -5f, 7f), ToySprites.Bubble, LabelStyle.BubbleShadow);
                Hang(s.Image(BubbleTailEdgeIds[i], id, UiPlace.BottomCenter(0f, 0f, TailEdgeWidth, TailMaxLength + TailOverlap),
                    ToySprites.Tail, UiColors.White));
                s.Image(BubbleEdgeIds[i], id, UiPlace.Stretch(), ToySprites.Bubble, UiColors.White);
                s.Image(BubbleFillIds[i], id, UiPlace.Stretch(BubbleEdge, BubbleEdge, BubbleEdge, BubbleEdge),
                    ToySprites.Bubble, LabelStyle.ChatterFill);
                Hang(s.Image(BubbleTailIds[i], id, UiPlace.BottomCenter(0f, 0f, TailWidth, (TailMaxLength + TailOverlap) * TailWidth / TailEdgeWidth),
                    ToySprites.Tail, LabelStyle.ChatterFill));

                // The edge caption's arrow, outside the box on the side of the screen edge
                s.Image(BubbleArrowIds[i], id,
                    UiPlace.LeftCenter(-(LabelPlacement.ArrowWidth + LabelPlacement.ArrowGap), 0f, LabelPlacement.ArrowWidth, ArrowHeight),
                    ToySprites.Arrow, UiColors.White).Hide();

                s.Text(BubbleTextIds[i], id, UiPlace.Stretch(BubblePadX, BubblePadY, BubblePadX, BubblePadY),
                    "", BubbleFont, LabelStyle.ChatterInk, UiAlign.Center, true).NoShadow();
            }

            return s;
        }

        /// <summary>The box for a line of this size: the words plus padding, never smaller than a short "Hey!".</summary>
        public static void BubbleSize(float textWidth, float textHeight, out float width, out float height)
        {
            width = System.Math.Max(BubbleMinWidth, (float)System.Math.Ceiling(textWidth) + 2f * BubblePadX);
            height = System.Math.Max(BubbleMinHeight, (float)System.Math.Ceiling(textHeight) + 2f * BubblePadY);
        }

        // A tail hangs from its top middle, which starts a little inside the box's bottom edge
        private static void Hang(UiNode tail)
        {
            tail.PivotY = 1f;
            tail.Y = TailOverlap;
        }

        private static string[] Ids(string prefix, int count, string suffix)
        {
            var ids = new string[count];
            for (int i = 0; i < count; i++) ids[i] = prefix + i + suffix;
            return ids;
        }
    }
}
