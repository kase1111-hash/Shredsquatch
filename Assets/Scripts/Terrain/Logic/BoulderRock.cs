namespace Shredsquatch.Terrain
{
    /// <summary>One boulder of the boulder field, on the course.</summary>
    public struct BoulderRock
    {
        /// <summary>Boulders this big (radius, m) and bigger are solid; the rest are only seen.</summary>
        public const double SolidFrom = 0.8;

        public double X, Z;

        /// <summary>Its radius across the snow (m), and how high it stands out of it.</summary>
        public double Radius, Height;

        /// <summary>Degrees it is turned.</summary>
        public float Yaw;

        /// <summary>Picks its shape and its stone.</summary>
        public int Variant;

        public bool Solid => Radius >= SolidFrom;
    }
}
