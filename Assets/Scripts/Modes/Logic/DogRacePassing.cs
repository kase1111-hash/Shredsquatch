namespace Shredsquatch.Modes
{
    /// <summary>
    /// Which passings of a dogsled race are worth telling: two teams side by side go by each other again and again, and a line for every time would
    /// be a flicker. One of each rival in a while, and never two lines on top of each other. Engine-free.
    /// </summary>
    public sealed class DogRacePassing
    {
        /// <summary>Seconds until the same rival is told of again, and between any two.</summary>
        public const float SameAgain = 8f, Apart = 2.5f;

        private readonly double[] _told = new double[DogRaceRules.Rivals];
        private double _last;

        public DogRacePassing() => Reset();

        public void Reset()
        {
            for (int i = 0; i < _told.Length; i++) _told[i] = double.NegativeInfinity;
            _last = double.NegativeInfinity;
        }

        /// <summary>A rival (0 to 2) and the rider have gone by each other now (seconds of the race). True when it is to be told.</summary>
        public bool Tell(int rival, double now)
        {
            if (rival < 0 || rival >= _told.Length || now - _last < Apart || now - _told[rival] < SameAgain) return false;
            _told[rival] = _last = now;
            return true;
        }
    }
}
