using Shredsquatch.Terrain;

namespace Shredsquatch.Audio
{
    /// <summary>
    /// Where the light show's carol belongs (MusicTrack.Carol): it is made on the way down to the show, never at the start,
    /// and it plays for as long as one is in it. GameAudioDirector asks each frame of a ride. Engine-free.
    /// </summary>
    public static class LightShowSounds
    {
        /// <summary>The carol is begun this far above the show (m): half a minute at a good pace, for forty seconds of music made a few milliseconds a frame.</summary>
        public const float ReadyAhead = 900f;

        /// <summary>It is heard at course z: from the show's first metre to its last.</summary>
        public static bool Hears(double z) => CourseMap.SectionAt(z) == CourseSection.LightShow;

        /// <summary>The rider at course z is near enough for it to be made.</summary>
        public static bool IsNear(double z) => LightShowLayout.Reaches(z, z + ReadyAhead);
    }
}
