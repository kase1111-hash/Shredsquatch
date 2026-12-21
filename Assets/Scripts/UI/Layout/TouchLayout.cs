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

        // The buttons' sizes. A phone's canvas can be drawn at a third of its units (a 360 px
        // wide portrait screen shows a 1080-unit canvas), and there these are about 90, 65 and
        // 45 CSS px across: JUMP the right thumb's main target, GRAB and THROW an easy press
        // beside it, VIEW and PAUSE still more than the 44 px a fingertip needs.
        private const float JumpSize = 270f;
        private const float ActionSize = 196f;
        private const float SmallSize = 136f;

        // Between two controls, and between a control and the HUD or the sightline
        private const float Gap = 16f;

        // From the canvas's top to the bottom of the HUD's top-left corner (the mode line)
        private const float TopLeftHud = 168f;

        // JUMP's insets from the bottom-right corner. Landscape keeps it above the speed panel
        // (whose top is 138 up); portrait has the corner to itself.
        private const float WideJumpRight = 20f;
        private const float WideJumpBottom = 154f;
        private const float TallJumpRight = 24f;
        private const float TallJumpBottom = 40f;

        // The stick ring's bottom-left corner
        private const float TallStickLeft = 48f;
        private const float TallStickBottom = 40f;
        private const float WideStickLeft = 150f;
        private const float WideStickBottom = 172f;

        /// <summary>
        /// Where world labels' edge captions go on one side while the touch controls show, clear of
        /// them: from bottom up to ceiling, inset this much further in from the edge. Upright they
        /// stack from above the side's controls up to the balance meter (on the shorter canvases
        /// the right's buttons leave no room there). Sideways the screen is too
        /// short for that, as the controls fill both lower corners and the panels, warnings and
        /// meters the rest, so they start in from the edge past the side's controls, above the
        /// meters, with room for one caption (the tallest, two lines, is 97.5).
        /// </summary>
        public static void CaptionRoom(UiFormat format, bool rightSide, float canvasHeight,
            out float bottom, out float inset, out float ceiling)
        {
            if (format == UiFormat.Tall)
            {
                bottom = Gap + (rightSide ? TallJumpBottom + JumpSize + Gap + ActionSize : TallStickBottom + StickBaseSize);
                inset = 0f;
                ceiling = canvasHeight * 0.5f - HudLayout.PhoneTallMetersDrop - CaptionClearance;
            }
            else
            {
                bottom = HudLayout.PhoneWideMetersTop + Gap;
                inset = Gap + (rightSide ? WideJumpRight + JumpSize + Gap + ActionSize : WideStickLeft + StickBaseSize)
                    - Shredsquatch.UI.LabelPlacement.CaptionInset;
                ceiling = bottom + WideCaptionRoom;
            }
        }

        // A caption's room sideways (one, up to two lines), and its clearance under a meter
        private const float WideCaptionRoom = 100f;
        private const float CaptionClearance = 8f;

        public static UiScreen Build(UiFormat format)
        {
            var s = new UiScreen("Touch");
            bool tall = format == UiFormat.Tall;

            // The stick's zone and where its ring waits. Landscape: the left half, short of the
            // sightline and of the distance panel and mode line above. Portrait: the bottom half,
            // under the sightline and short of the buttons at the right. The ring sits in from the
            // corner, where a resting left thumb finds it (in landscape just above the powerups,
            // whose stack reaches 170 up).
            s.Group(StickZone, null, tall
                ? Zone(1f, 0.5f, TallJumpRight + JumpSize + Gap + ActionSize + Gap, HudLayout.SightlineBelow + Gap)
                : Zone(0.5f, 1f, HudLayout.SightlineHalfWidth + Gap, TopLeftHud + Gap));
            UiPlace home = tall ? UiPlace.BottomLeft(TallStickLeft, TallStickBottom, StickBaseSize, StickBaseSize)
                : UiPlace.BottomLeft(WideStickLeft, WideStickBottom, StickBaseSize, StickBaseSize);
            s.Image(StickHome, null, home, ToySprites.TouchRing, ControlColor);

            // The overlay moves these to the finger: kept on the bottom-left corner, so their
            // position is the finger's in canvas units less half their size
            s.Image(StickBase, null, home, ToySprites.TouchRing, ControlColor).Hide();
            float knobInset = (StickBaseSize - StickKnobSize) * 0.5f;
            s.Image(StickKnob, null, UiPlace.BottomLeft(home.X + knobInset, home.Y + knobInset, StickKnobSize, StickKnobSize),
                ToySprites.TouchDisc, ControlColor).Hide();

            // JUMP under the right thumb, GRAB and THROW beside it. Landscape: GRAB and THROW
            // stacked to the left of JUMP, from a gap above its foot. Portrait: GRAB to the left
            // and THROW above, an L round JUMP that the thumb reaches from the corner.
            float right = tall ? TallJumpRight : WideJumpRight;
            float bottom = tall ? TallJumpBottom : WideJumpBottom;
            Button(s, Jump, JumpLabel, "JUMP", UiPlace.BottomRight(right, bottom, JumpSize, JumpSize), 44);
            s.Image(JumpCharge, Jump, UiPlace.Stretch(), ToySprites.TouchRing, UiColors.Accent).Hide();
            if (tall)
            {
                Button(s, Grab, GrabLabel, "GRAB", UiPlace.BottomRight(right + JumpSize + Gap, bottom, ActionSize, ActionSize), 34);
                Button(s, Throw, ThrowLabel, "THROW", UiPlace.BottomRight(right, bottom + JumpSize + Gap, ActionSize, ActionSize), 32);
            }
            else
            {
                float grab = bottom + Gap;
                Button(s, Grab, GrabLabel, "GRAB", UiPlace.BottomRight(right + JumpSize + Gap, grab, ActionSize, ActionSize), 34);
                Button(s, Throw, ThrowLabel, "THROW", UiPlace.BottomRight(right + JumpSize + Gap, grab + ActionSize + Gap, ActionSize, ActionSize), 32);
            }

            // The view and pause buttons under the score panel (its bottom is 132 from the top)
            Button(s, View, ViewLabel, "VIEW", UiPlace.TopRight(24f + SmallSize + Gap, 148f, SmallSize, SmallSize), ViewFont);
            Button(s, Pause, PauseLabel, "II", UiPlace.TopRight(24f, 148f, SmallSize, SmallSize), 38);

            return s;
        }

        /// <summary>
        /// VIEW's label: 31 units is 10.3 CSS px on the smallest phones (a third of a px a unit),
        /// and "VIEW" in bold, 2.56 ems, is 79 units across the 136 of its disc.
        /// </summary>
        public const int ViewFont = 31;

        private static void Button(UiScreen s, string id, string labelId, string label, UiPlace place, int fontSize)
        {
            s.Image(id, null, place, ToySprites.TouchDisc, ControlColor);
            s.Text(labelId, id, UiPlace.Stretch(), label, fontSize, LabelColor, UiAlign.Center, true);
        }

        /// <summary>
        /// A zone standing on the bottom-left corner: fractions of the canvas across and up, less
        /// insets from its right and top edges.
        /// </summary>
        private static UiPlace Zone(float maxX, float maxY, float insetRight, float insetTop)
        {
            return new UiPlace
            {
                AnchorMinX = 0f, AnchorMinY = 0f, AnchorMaxX = maxX, AnchorMaxY = maxY,
                PivotX = 0f, PivotY = 0f, X = 0f, Y = 0f, W = -insetRight, H = -insetTop
            };
        }
    }
}
