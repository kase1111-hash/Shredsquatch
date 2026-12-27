namespace Shredsquatch.Tricks
{
    /// <summary>
    /// The take-off guard for flips and rodeos (the steer's pattern): a direction already held as the
    /// air begins (forward held to tuck, back to brake, a bumper held to carve) does nothing until let go
    /// (the stick back inside Release, the bumper up) and pushed again. One pushed for the jump itself is let
    /// through (TakeoffPresses.Free).
    /// </summary>
    public struct FlipGuard
    {
        /// <summary>A direction or a bumper held as the air began, still waiting to be let go.</summary>
        public bool Forward, Back, Left, Right;

        /// <summary>The air begins: block what is already held.</summary>
        public void Arm(float flipAxis, bool leftHeld, bool rightHeld)
        {
            Forward = flipAxis > FlipRules.Release;
            Back = flipAxis < -FlipRules.Release;
            Left = leftHeld;
            Right = rightHeld;
        }

        /// <summary>+1 a fresh push forward, -1 back, else 0; unblocks a direction let go.</summary>
        public int Push(float flipAxis)
        {
            if (float.IsNaN(flipAxis)) flipAxis = 0f;
            if (Forward && !(flipAxis > FlipRules.Release)) Forward = false;
            if (Back && !(flipAxis < -FlipRules.Release)) Back = false;
            if (flipAxis > FlipRules.Push && !Forward) return 1;
            if (flipAxis < -FlipRules.Push && !Back) return -1;
            return 0;
        }

        /// <summary>+1 RB/E, -1 LB/Q held fresh, 0 none or both; unblocks a bumper let go.</summary>
        public int Rodeo(bool leftHeld, bool rightHeld)
        {
            if (Left && !leftHeld) Left = false;
            if (Right && !rightHeld) Right = false;
            bool l = leftHeld && !Left, r = rightHeld && !Right;
            if (l == r) return 0;
            return r ? 1 : -1;
        }
    }
}
