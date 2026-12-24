namespace Shredsquatch.Film
{
    /// <summary>What one of the two does with its arms (as SasquatchBoardAct, in the same order).</summary>
    public enum SasquatchFilmAct
    {
        None,
        Wave,
        Howl,
        FistPump,
        Throw,
        Laugh,
        Wiggle,
        Beckon
    }

    /// <summary>As SasquatchBoardGrab, in the same order.</summary>
    public enum SasquatchFilmGrab
    {
        None,
        Mute,
        Tail,
        Method
    }

    /// <summary>As SasquatchBoardFall, in the same order.</summary>
    public enum SasquatchFilmFall
    {
        None,
        Tumble,
        Sit,
        GetUp
    }

    /// <summary>What one of them looks at.</summary>
    public enum SasquatchFilmLook
    {
        Ahead,
        Friend,
        Camera,
        Sky
    }

    /// <summary>One of the two at this moment, in course metres and degrees: everything a figure needs to be posed.</summary>
    public struct SasquatchFilmRider
    {
        public double Z;            // course metres down the hill
        public double U;            // metres right of the reel's line
        public double Speed;        // m/s down the hill
        public double Heading;      // degrees right of the fall line
        public double Lean;         // degrees, + into a right turn

        public double Crouch;       // 0..1, winding up for a hop
        public bool Tucking, Braking;

        public SasquatchFilmAct Act;
        public double ActTime;
        public SasquatchFilmLook Look;

        public SasquatchFilmGrab Grab;
        public double Spin;         // degrees turned about its own axis, + to the right
        public double Flip;         // degrees of a backflip

        public double Wobble;       // 0..1: about to go
        public SasquatchFilmFall Fall;
        public double FallProgress; // 0..1 through that phase of the fall

        /// <summary>0..1: how far its hand is on the way to its friend's.</summary>
        public double Reach;
    }
}
