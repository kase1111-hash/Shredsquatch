namespace Shredsquatch.Tricks
{
    /// <summary>
    /// The clocks of every direction that means one thing on the snow and another in the air: forward and
    /// back (tuck and brake, then flips), the bumpers (carves, then rodeos) and the steer (then spins).
    /// TrickController feeds it every frame and asks it as a jump that was let go leaves the snow. No engine.
    /// </summary>
    public struct TakeoffPresses
    {
        private PressClock _forward, _back, _left, _right, _steerLeft, _steerRight;

        /// <summary>One frame: PlayerInput's flip axis (+ forward), bumpers and steer (+ right).</summary>
        public void Feed(float flipAxis, bool leftHeld, bool rightHeld, float steer, float now)
        {
            _forward.Feed(flipAxis, now);
            _back.Feed(-flipAxis, now);
            _left.Feed(leftHeld ? 1f : 0f, now);
            _right.Feed(rightHeld ? 1f : 0f, now);
            _steerLeft.Feed(-steer, now);
            _steerRight.Feed(steer, now);
        }

        /// <summary>Lets the flips and rodeos through that were pushed for this jump (PressClock.Fresh); what was held for longer stays blocked.</summary>
        public void Free(ref FlipGuard guard, float now, float jumpLetGoAt)
        {
            if (_forward.Fresh(now, jumpLetGoAt)) guard.Forward = false;
            if (_back.Fresh(now, jumpLetGoAt)) guard.Back = false;
            if (_left.Fresh(now, jumpLetGoAt)) guard.Left = false;
            if (_right.Fresh(now, jumpLetGoAt)) guard.Right = false;
        }

        /// <summary>Whether the steer, held this way as the jump leaves (offRail: a rail or a box, where it is the balance too), was pushed for it: then it spins at once.</summary>
        public bool SteerFresh(float steer, float now, float jumpLetGoAt, bool offRail = false)
        {
            PressClock clock = steer < 0f ? _steerLeft : _steerRight;
            return offRail ? clock.FreshOffRail(now, jumpLetGoAt) : clock.Fresh(now, jumpLetGoAt);
        }
    }
}
