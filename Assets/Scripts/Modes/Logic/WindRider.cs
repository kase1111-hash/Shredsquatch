namespace Shredsquatch.Modes
{
    /// <summary>What WindModel needs to know of the rider the wind blows on, this frame.</summary>
    public struct WindRider
    {
        /// <summary>The board's speed, m/s.</summary>
        public float SpeedMs;

        /// <summary>The nose in degrees from straight downhill (+ = right).</summary>
        public float HeadingDeg;

        public bool Tucking;
        public bool Braking;

        /// <summary>How deep the board is set on its edge in a deep carve, 0-1 (SnowboardPhysics.CarveDepth).</summary>
        public float Carve;

        /// <summary>Off the snow.</summary>
        public bool Airborne;

        /// <summary>On a rail, a box or a cable, or hopping along one.</summary>
        public bool Grinding;

        /// <summary>Wiped out, or getting up.</summary>
        public bool Down;

        /// <summary>Standing up on the snow and running straight at this speed.</summary>
        public static WindRider Standing(float speedMs) => new WindRider { SpeedMs = speedMs };
    }
}
