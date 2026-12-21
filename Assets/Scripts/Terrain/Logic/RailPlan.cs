namespace Shredsquatch.Terrain
{
    /// <summary>
    /// Where a scattered rail's grind line goes over the snow it stands on (ScatterRails.Plan), or
    /// why it cannot stand there. Heights are in the frame the snow samples were taken in.
    /// </summary>
    public struct RailPlan
    {
        /// <summary>The rail fits.</summary>
        public bool Ok;
        /// <summary>Why it does not: "pitch", "hump", "dip" or "ramp"; null when Ok.</summary>
        public string Reject;
        /// <summary>The line's pitch downhill (degrees, quantised to 0.5).</summary>
        public float PitchDeg;
        /// <summary>Metres the line is raised over the end-to-end plane so a hump under it stays clear (at most ScatterRails.MaxLift).</summary>
        public float Lift;
        /// <summary>The line's height at its uphill end.</summary>
        public float LineStartY;
        /// <summary>The line's height at its downhill end.</summary>
        public float LineEndY;
        /// <summary>The ride-on ramp's height where it starts, RampLift over the snow.</summary>
        public float RampStartY;
    }
}
