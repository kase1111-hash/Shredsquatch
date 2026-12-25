namespace Shredsquatch.MiniGames
{
    /// <summary>
    /// Where a mini game is come upon: its mat on the snow or the floor, and the spot its set stands on. World x, course
    /// z (which does not move with the world's origin), metres. LodgeGamePlace and LakeGamePlace hand them out. Engine-free.
    /// </summary>
    public struct MiniGamePlace
    {
        /// <summary>Which lodge or lake: MiniGameVisit remembers by these.</summary>
        public int Cycle, Lane;

        /// <summary>The side of the room or the lake it is on, +1 or -1.</summary>
        public int Side;

        /// <summary>Where the set stands, and the way it faces, degrees from straight down the hill.</summary>
        public float X, Yaw;
        public double Z;

        /// <summary>The mat: riding on to it at an easy pace asks the question.</summary>
        public float MatFromX, MatToX;
        public double MatFromZ, MatToZ;

        public bool OnTheMat(float x, double z) => x >= MatFromX && x <= MatToX && z >= MatFromZ && z <= MatToZ;
    }
}
