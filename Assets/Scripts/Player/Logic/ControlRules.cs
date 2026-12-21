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
    /// The control rules PlayerInput reads its devices by: when the left stick counts as held
    /// forward or back (a sector with hysteresis), which sources tuck, and which bumper is held or
    /// went down. Engine-free. Workstream A owns this file: the constants are final, the methods
    /// are stubs until it lands.
    /// </summary>
    public static class ControlRules
    {
        /// <summary>The stick counts as held forward or back once pushed past this along the axis...</summary>
        public const float StickOn = 0.5f;
        /// <summary>...and stays held until it falls under this.</summary>
        public const float StickOff = 0.4f;
        /// <summary>tan 40 degrees: to start a hold the stick must be within 50 degrees of straight.</summary>
        public const float SectorOn = 0.84f;
        /// <summary>tan 30 degrees: a hold keeps on within 60 degrees of straight.</summary>
        public const float SectorOff = 0.58f;
        /// <summary>The flip axis counts as a flip past this (the same line as TouchPad.FlipPush).</summary>
        public const float FlipPush = 0.5f;

        /// <summary>
        /// Whether the stick holds along an axis: when wasOn, while along &gt;= StickOff and along &gt;=
        /// SectorOff x |across|; otherwise once along &gt; StickOn and along &gt;= SectorOn x |across|.
        /// NaN gives false. Stub: false.
        /// </summary>
        public static bool StickHold(bool wasOn, float along, float across)
        {
            return false;
        }

        /// <summary>The tuck sources for these inputs, ORed together. Stub: None.</summary>
        public static TuckSource Tuck(bool forward, bool button, bool jumpHeld, bool touchStick)
        {
            return TuckSource.None;
        }

        /// <summary>The bumper held: -1 left, 1 right, 0 none; with both held, lastPressed wins. Stub: 0.</summary>
        public static int BumperHeld(bool left, bool right, int lastPressed)
        {
            return 0;
        }

        /// <summary>The bumper that went down this frame: -1 left, 1 right, 0 none or both at once. Stub: 0.</summary>
        public static int BumperPressed(bool leftDown, bool rightDown)
        {
            return 0;
        }
    }
}
