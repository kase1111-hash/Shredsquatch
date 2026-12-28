namespace Shredsquatch.Modes
{
    /// <summary>
    /// Rocks that broke loose together. The group rolls down its gully as one and each of its rocks keeps to a
    /// place in it, so the way through never closes. It meets the rider as one too: one hit, or one bonus.
    /// </summary>
    public struct RockfallGroup
    {
        public int Id;
        public int Count;           // rocks it broke loose with
        public int Alive;           // rocks still about
        public int Left;            // rocks that have not met the rider yet
        public bool Launched;       // one rock on its own, by Launch
        public int Cycle, Gully;
        public float Lane;          // m right of the gully's middle: the group's own middle
        public double CourseZ;      // its middle down the slope, on the course
        public float VZ;            // its pace (m/s)
        public float Age;
        public float GateX;         // m right of the group's middle: the middle of the way through
        public bool FromWall;
        public int WallSide;        // -1 off the left wall, 1 off the right one, 0 rolling or off both

        // What meeting the rider has come to so far
        public bool Spent;          // it hit them, or has paid out
        public bool Hopped;
        public bool Near;
        public bool PassedLeft, PassedRight;
        public int MetId;           // the rock that counted, and the side it was on
        public float MetSide;
        public int WarnSide;        // the way the rider was last told to go: -1 left, 1 right, 0 not yet
    }

    /// <summary>What the rider should be told about the rocks they are closing on.</summary>
    public struct RockfallWarning
    {
        /// <summary>The sides of the screen to light.</summary>
        public bool Left, Right;

        /// <summary>Rocks are on the rider's own line: the sides lit are ways out. Otherwise they only say where rocks will pass.</summary>
        public bool Arrows;

        public bool Any => Left || Right;
    }
}
