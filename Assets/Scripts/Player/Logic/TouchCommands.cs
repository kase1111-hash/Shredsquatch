namespace Shredsquatch.Player
{
    /// <summary>
    /// What the on-screen touch controls ask of the rider this frame, in PlayerInput's own terms.
    /// TouchControls hands one to PlayerInput every frame before PlayerInput reads its actions,
    /// and PlayerInput adds it to what the keys, mouse and gamepad say. Engine-free.
    /// </summary>
    public struct TouchCommands
    {
        /// <summary>-1 (left) to 1 (right).</summary>
        public float Steer;

        public bool Tuck;
        public bool Brake;

        /// <summary>Jump went down this frame, is held, came up this frame.</summary>
        public bool JumpPressed;
        public bool JumpHeld;
        public bool JumpReleased;

        /// <summary>-1 to 1, only while airborne.</summary>
        public float Spin;

        /// <summary>0 for none, 1-4 for the grabs (as PlayerInput.GrabInput).</summary>
        public int Grab;

        /// <summary>A flip direction held this frame (as PlayerInput.FlipForward/FlipBackward).</summary>
        public bool FlipForward;
        public bool FlipBackward;

        /// <summary>How far to turn the view this frame, in degrees: yaw to the right, pitch up.</summary>
        public float LookYaw;
        public float LookPitch;

        /// <summary>A finger is turning the view (looking round or aiming a throw), moving or not.</summary>
        public bool Looking;

        /// <summary>A throw goes this frame: the finger came off THROW (snowballs), or went down on it (pellets).</summary>
        public bool ThrowPressed;

        /// <summary>Pellets keep firing, or a snowball goes this frame.</summary>
        public bool ThrowHeld;

        /// <summary>How hard a throw that goes this frame is, 0-1: a snowball by how long the finger was on THROW (ThrowCharge.Strength), a pellet 1.</summary>
        public float ThrowStrength;

        /// <summary>A finger is on THROW with a snowball to let go: the arm is drawn back.</summary>
        public bool ThrowCharging;

        public bool AimHeld;

        /// <summary>The view button went down this frame.</summary>
        public bool ViewToggled;

        /// <summary>
        /// -1 (left) or 1 (right) on the frame the stick has been held out at the rim long enough
        /// to start a deep carve that way (TouchPad.CarveHold), else 0. A press, as a bumper's
        /// (PlayerInput.BumperPressed); the carve then lasts while CarveHeld stays on that side.
        /// </summary>
        public int CarvePressed;

        /// <summary>
        /// -1 (left) or 1 (right) while the stick is out past TouchPad.CarveRelease that way, on the
        /// snow or off it, else 0. As a bumper held (PlayerInput.CarveHeld): it keeps a deep carve
        /// going but never starts one.
        /// </summary>
        public int CarveHeld;
    }
}
