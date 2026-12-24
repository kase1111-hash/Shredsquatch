namespace Shredsquatch.Tricks
{
    /// <summary>
    /// One air's flips and rodeo, engine-free. TrickController keeps one, resets it at each air's start,
    /// and steps it every frame of the air with FlipRules.Step.
    /// </summary>
    public struct FlipState
    {
        /// <summary>Where the flip is.</summary>
        public FlipPhase Phase;
        /// <summary>Degrees turned this air: + forward (front flip), - backward (back flip, rodeo).</summary>
        public float Pitch;
        /// <summary>0 until the air's first push, then +1 front or -1 back for the rest of the air.</summary>
        public int Direction;
        /// <summary>Seconds since the turn began from rest (the ease-in).</summary>
        public float EaseTime;
        /// <summary>0 no rodeo this air; +1 backside (RB, E); -1 frontside (LB, Q). The first bumper of the air picks it.</summary>
        public int RodeoSide;
        /// <summary>Signed degrees of yaw the rodeo itself has turned the rider this air (+ right).</summary>
        public float RodeoYaw;
        /// <summary>Finishing: the signed pitch it comes to rest at (a whole turn).</summary>
        public float PitchTarget;
        /// <summary>Finishing a rodeo: signed yaw still to turn to come round onto a whole half turn.</summary>
        public float YawLeft;
        /// <summary>Finishing a rodeo: degrees of YawLeft to each degree of pitch, so that both end together at any rate.</summary>
        public float YawFinishShare;

        /// <summary>A rodeo was started this air.</summary>
        public bool IsRodeo => RodeoSide != 0;
        /// <summary>Turning under a push or finishing to the next upright.</summary>
        public bool Turning => Phase == FlipPhase.Driving || Phase == FlipPhase.Finishing;
    }
}
