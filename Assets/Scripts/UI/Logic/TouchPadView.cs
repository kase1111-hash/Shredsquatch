namespace Shredsquatch.UI
{
    /// <summary>The on-screen buttons, in the order TouchLayout.Buttons lists their nodes.</summary>
    public enum TouchButton
    {
        Jump,
        Grab,
        Throw,
        View,
        Pause
    }

    /// <summary>
    /// What the on-screen controls should look like this frame: where the stick is and which
    /// buttons are down. TouchControls fills it in from its TouchPad and TouchOverlay draws it.
    /// Positions are in reference units on the canvas, from its bottom-left corner. Engine-free.
    /// </summary>
    public struct TouchPadView
    {
        /// <summary>A finger is on the stick; while not, the stick waits at its home.</summary>
        public bool StickActive;

        /// <summary>The centre of the stick's base, and of its knob, while a finger is on it.</summary>
        public float BaseX, BaseY;
        public float KnobX, KnobY;

        /// <summary>How far the knob can travel from the base's centre.</summary>
        public float StickRadius;

        /// <summary>Which buttons a finger is holding down.</summary>
        public bool Jump, Grab, Throw, View, Pause;

        /// <summary>A finger on THROW is dragging the view round to aim.</summary>
        public bool Aiming;

        /// <summary>How far the jump is charged, 0 to 1 (for a ring round JUMP).</summary>
        public float JumpCharge;

        public bool IsDown(TouchButton button)
        {
            switch (button)
            {
                case TouchButton.Jump: return Jump;
                case TouchButton.Grab: return Grab;
                case TouchButton.Throw: return Throw;
                case TouchButton.View: return View;
                case TouchButton.Pause: return Pause;
                default: return false;
            }
        }
    }
}
