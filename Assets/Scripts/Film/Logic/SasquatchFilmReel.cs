using Shredsquatch.Terrain;

namespace Shredsquatch.Film
{
    /// <summary>The kinds of ground the two of them ride down.</summary>
    public enum SasquatchFilmPlace
    {
        Run,
        Glacier,
        LightShow,
        Lake,
        Resort,
        Moguls,
        TrickPark
    }

    /// <summary>One stretch of clear mountain: down a groomed run, down a light show's drive, or straight down one of the course's sections.</summary>
    public struct SasquatchFilmReel
    {
        public SasquatchFilmPlace Place;

        /// <summary>Which of SasquatchFilmSpots it is.</summary>
        public int Spot;

        /// <summary>A run's track (its line winds), when Place is Run.</summary>
        public int Track;

        /// <summary>The line's course x, when it is not a run. A light show's is the middle of its lane, which the drive winds about.</summary>
        public double X;

        /// <summary>Course z the two set off at, and the last they may reach.</summary>
        public double StartZ, EndZ;

        public double Length => EndZ - StartZ;

        /// <summary>The middle of the line at z.</summary>
        public double LineX(int seed, double z)
        {
            switch (Place)
            {
                case SasquatchFilmPlace.Run: return RunLayout.CentreX(seed, Track, z);
                case SasquatchFilmPlace.LightShow: return DriveX(seed, z);
                default: return X;
            }
        }

        // The drive is looked for this far to either side, at places this far apart (m)
        private const double DriveReach = 26, DriveStep = 1;

        // The middle of the packed snow between the lights; X where there is none
        private double DriveX(int seed, double z)
        {
            double packed = 0, at = 0;
            for (double u = -DriveReach; u <= DriveReach; u += DriveStep)
            {
                double here = LightShowLayout.Packed(seed, X + u, z);
                packed += here;
                at += here * u;
            }
            return packed > 0 ? X + at / packed : X;
        }
    }
}
