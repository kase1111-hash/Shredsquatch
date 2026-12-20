namespace Shredsquatch.UI.Layout
{
    /// <summary>
    /// The on-screen touch controls on the reference canvas, for each UiFormat: the steering
    /// stick on the left (it starts wherever the thumb lands in its zone) and the buttons on the
    /// right, clear of the HUD's panels and of the sightline. TouchOverlay draws these nodes and
    /// TouchControls hit-tests fingers against the same rectangles.
    /// </summary>
    public static class TouchLayout
    {
        /// <summary>Group: where a finger landing becomes the steering stick.</summary>
        public const string StickZone = "touchStickZone";

        /// <summary>Ring: where the stick waits while no finger is on it, drawn faintly.</summary>
        public const string StickHome = "touchStickHome";

        /// <summary>Ring and disc the overlay moves to the finger while one is on the stick.</summary>
        public const string StickBase = "touchStickBase";
        public const string StickKnob = "touchStickKnob";

        public const string Jump = "touchJump";
        public const string JumpLabel = "touchJumpLabel";
        public const string JumpCharge = "touchJumpCharge";
        public const string Grab = "touchGrab";
        public const string GrabLabel = "touchGrabLabel";
        public const string Throw = "touchThrow";
        public const string ThrowLabel = "touchThrowLabel";
        public const string View = "touchView";
        public const string ViewLabel = "touchViewLabel";
        public const string Pause = "touchPause";
        public const string PauseLabel = "touchPauseLabel";

        /// <summary>The buttons' nodes in TouchButton order.</summary>
        public static readonly string[] Buttons = { Jump, Grab, Throw, View, Pause };

        /// <summary>How far the knob travels from the stick's centre, in reference units.</summary>
        public const float StickRadius = 120f;

        /// <summary>The drawn sizes of the stick's base ring and its knob.</summary>
        public const float StickBaseSize = 300f;
        public const float StickKnobSize = 130f;

        private const uint ControlColor = 0x10161ECCu;
        private const uint LabelColor = 0xFFFFFFFFu;

        public static UiScreen Build(UiFormat format)
        {
            var s = new UiScreen("Touch");
            bool tall = format == UiFormat.Tall;

            // The stick's zone: the left of the screen under the top panels (landscape), or
            // the lower left (portrait)
            s.Group(StickZone, null, tall ? Area(0.5f, 0.45f, 0f) : Area(0.45f, 1f, 170f));
            s.Image(StickHome, null, tall ? UiPlace.BottomLeft(90f, 260f, StickBaseSize, StickBaseSize)
                : UiPlace.BottomLeft(160f, 190f, StickBaseSize, StickBaseSize), ToySprites.TouchRing, ControlColor);
            s.Image(StickBase, null, UiPlace.BottomLeft(160f, 190f, StickBaseSize, StickBaseSize), ToySprites.TouchRing, ControlColor).Hide();
            s.Image(StickKnob, null, UiPlace.BottomLeft(245f, 275f, StickKnobSize, StickKnobSize), ToySprites.TouchDisc, ControlColor).Hide();

            // The buttons: JUMP under the right thumb, GRAB and THROW beside it, the view and
            // pause buttons under the score panel
            Button(s, Jump, JumpLabel, "JUMP", tall ? UiPlace.BottomRight(80f, 280f, 240f, 240f) : UiPlace.BottomRight(120f, 190f, 240f, 240f), 40);
            s.Image(JumpCharge, Jump, UiPlace.Stretch(), ToySprites.TouchRing, UiColors.Accent).Hide();
            Button(s, Grab, GrabLabel, "GRAB", tall ? UiPlace.BottomRight(340f, 200f, 170f, 170f) : UiPlace.BottomRight(400f, 170f, 170f, 170f), 30);
            Button(s, Throw, ThrowLabel, "THROW", tall ? UiPlace.BottomRight(110f, 560f, 170f, 170f) : UiPlace.BottomRight(380f, 400f, 170f, 170f), 28);
            Button(s, View, ViewLabel, "VIEW", UiPlace.TopRight(150f, 150f, 110f, 110f), 22);
            Button(s, Pause, PauseLabel, "II", UiPlace.TopRight(24f, 150f, 110f, 110f), 32);

            return s;
        }

        private static void Button(UiScreen s, string id, string labelId, string label, UiPlace place, int fontSize)
        {
            s.Image(id, null, place, ToySprites.TouchDisc, ControlColor);
            s.Text(labelId, id, UiPlace.Stretch(), label, fontSize, LabelColor, UiAlign.Center, true);
        }

        /// <summary>
        /// A zone standing on the bottom-left corner: fractions of the canvas across and up,
        /// less an inset from the top.
        /// </summary>
        private static UiPlace Area(float maxX, float maxY, float insetTop)
        {
            return new UiPlace
            {
                AnchorMinX = 0f, AnchorMinY = 0f, AnchorMaxX = maxX, AnchorMaxY = maxY,
                PivotX = 0f, PivotY = 0f, X = 0f, Y = 0f, W = 0f, H = -insetTop
            };
        }
    }
}
