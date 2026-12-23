using Shredsquatch.Terrain;

namespace Shredsquatch.Npc
{
    /// <summary>A stretch of the high country other riders ride, on the course.</summary>
    public struct NpcZone
    {
        public CourseSection Section;

        /// <summary>The section's first and last metre.</summary>
        public double Start;
        public double End;

        /// <summary>How many riders it wants at once.</summary>
        public int Count;

        /// <summary>The fastest they go, m/s.</summary>
        public float TopSpeed;

        /// <summary>Riders may come from behind the player here: there is room to pass.</summary>
        public bool Overtaking;

        /// <summary>Where its riders pull up: short of what comes next.</summary>
        public float StopZ => (float)(End - NpcZones.StopShort);
    }
}
