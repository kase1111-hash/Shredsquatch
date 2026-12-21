using System;

namespace Shredsquatch.Player
{
    /// <summary>Every source making the rider tuck this frame (PlayerInput.TuckSources).</summary>
    [Flags]
    public enum TuckSource
    {
        /// <summary>None.</summary>
        None = 0,
        /// <summary>W, or the left stick forward (ControlRules.StickHold).</summary>
        Forward = 1,
        /// <summary>The gamepad's X held.</summary>
        Button = 2,
        /// <summary>Jump held (Space, A, the touch JUMP).</summary>
        Jump = 4,
        /// <summary>The touch stick pushed up.</summary>
        TouchStick = 8
    }

    /// <summary>
    /// The small rules PlayerInput reads the controls by, kept apart from the engine so they are
    /// tested without a gamepad: when the left stick counts as pushed forward (tuck) or back
    /// (brake), what makes the rider tuck, and which bumper is meant when both are down.
    /// Engine-free.
    /// </summary>
    public static class ControlRules
    {
        // The left stick counts as pushed forward (or back) past StickOn, and only if it points
        // within about 50 degrees of straight forward (along at least SectorOn times across), so
        // a hard carve with the thumb a little forward of sideways neither tucks nor brakes. Once
        // on it holds until the push falls under StickOff or leans past about 60 degrees from
        // straight (SectorOff), so a thumb resting near the line does not flicker.
        public const float StickOn = 0.5f;
        public const float StickOff = 0.4f;
        public const float SectorOn = 0.84f;    // tan(40 degrees): within 50 degrees of straight
        public const float SectorOff = 0.58f;   // tan(30 degrees): within 60 degrees of straight

        /// <summary>
        /// How far the flip axis (stick Y, W/S) must be pushed to flip in the air: the same line as
        /// the touch stick's (TouchPad.FlipPush), so the pad, the keys and the screen agree.
        /// </summary>
        public const float FlipPush = 0.5f;

        /// <summary>
        /// Whether the stick counts as pushed along one way this frame: along is its push that
        /// way (0-1; the other way is negative), across its push sideways, as the stick reads after
        /// its dead zone. wasOn is last frame's answer.
        /// </summary>
        public static bool StickHold(bool wasOn, float along, float across)
        {
            if (float.IsNaN(along) || float.IsNaN(across)) return false;
            float side = Math.Abs(across);
            if (wasOn) return along >= StickOff && along >= SectorOff * side;
            return along > StickOn && along >= SectorOn * side;
        }

        /// <summary>Every source of tuck this frame, as flags.</summary>
        public static TuckSource Tuck(bool forward, bool button, bool jumpHeld, bool touchStick)
        {
            TuckSource s = TuckSource.None;
            if (forward) s |= TuckSource.Forward;
            if (button) s |= TuckSource.Button;
            if (jumpHeld) s |= TuckSource.Jump;
            if (touchStick) s |= TuckSource.TouchStick;
            return s;
        }

        /// <summary>
        /// The bumper held, -1 left (LB, Q), +1 right (RB, E), 0 neither. With both down, the one
        /// pressed last (lastPressed, -1 or +1) wins, so rolling from one to the other switches at once.
        /// </summary>
        public static int BumperHeld(bool left, bool right, int lastPressed)
        {
            if (left && right) return lastPressed < 0 ? -1 : 1;
            if (left) return -1;
            if (right) return 1;
            return 0;
        }

        /// <summary>The bumper that went down this frame, -1 or +1; 0 for none, or both at once (no side meant).</summary>
        public static int BumperPressed(bool leftDown, bool rightDown)
        {
            if (leftDown == rightDown) return 0;
            return leftDown ? -1 : 1;
        }
    }
}
