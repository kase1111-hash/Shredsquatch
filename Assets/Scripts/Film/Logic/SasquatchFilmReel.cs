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

    /// <summary>One stretch of clear mountain: down a groomed run, or straight down one of the course's sections.</summary>
    public struct SasquatchFilmReel
    {
        public SasquatchFilmPlace Place;

        /// <summary>Which of SasquatchFilmSpots it is.</summary>
        public int Spot;

        /// <summary>A run's track (its line winds), when Place is Run.</summary>
        public int Track;

        /// <summary>The line's course x, when it is not a run.</summary>
        public double X;

        /// <summary>Course z the two set off at, and the last they may reach.</summary>
        public double StartZ, EndZ;

        public double Length => EndZ - StartZ;

        /// <summary>The middle of the line at z.</summary>
        public double LineX(int seed, double z) => Place == SasquatchFilmPlace.Run ? RunLayout.CentreX(seed, Track, z) : X;
    }
}
