namespace Shredsquatch.Sleighs
{
    /// <summary>What goes down the run before the rider.</summary>
    public enum SleighKind
    {
        /// <summary>People out for a ride behind reindeer.</summary>
        Ride,
        Santa,
        /// <summary>A dogsled: a team of huskies, and a musher on the runners.</summary>
        Dogs
    }

    /// <summary>
    /// How much room each kind of sleigh takes (metres): the box of the sleigh and that of a pair before it, both round their own
    /// middles, for meeting it (SleighRules), and how far its team reaches ahead of it.
    /// </summary>
    public readonly struct SleighShape
    {
        public readonly float HalfWidth, HalfLength, Height;
        public readonly float PairHalfWidth, PairHalfLength, PairHeight;

        /// <summary>From the sleigh's middle: to its very back, and to where its runners leave the snow; and half of how far apart those are.</summary>
        public readonly float Back, RunnerBack, RunnerHalf;

        private readonly float _firstPair, _pairPitch, _nose;

        private SleighShape(float halfWidth, float halfLength, float height, float pairHalfWidth, float pairHalfLength, float pairHeight,
            float back, float runnerBack, float runnerHalf, float firstPair, float pairPitch, float nose)
        {
            HalfWidth = halfWidth;
            HalfLength = halfLength;
            Height = height;
            PairHalfWidth = pairHalfWidth;
            PairHalfLength = pairHalfLength;
            PairHeight = pairHeight;
            Back = back;
            RunnerBack = runnerBack;
            RunnerHalf = runnerHalf;
            _firstPair = firstPair;
            _pairPitch = pairPitch;
            _nose = nose;
        }

        /// <summary>From the middle to where the team begins: behind the first pair.</summary>
        public float TeamFrom => _firstPair - PairHalfLength;

        /// <summary>From the middle to the first noses of a team of so many pairs.</summary>
        public float Front(int pairs) => _firstPair + (pairs - 1) * _pairPitch + _nose;

        private static readonly SleighShape Sleigh = new SleighShape(SleighRules.SleighHalfWidth, SleighRules.SleighHalfLength, SleighRules.SleighHeight,
            SleighRules.PairHalfWidth, SleighRules.PairHalfLength, SleighRules.PairHeight, SleighRig.Back, SleighRig.RunnerBack, SleighRig.RunnerHalf,
            SleighRig.FirstPair, SleighRig.PairPitch, SleighRig.Nose);

        private static readonly SleighShape Dogsled = new SleighShape(0.55f, 1.35f, 1.8f, 0.72f, 0.85f, 1.05f,
            DogTeamRig.Back, DogTeamRig.RunnerBack, DogTeamRig.RunnerHalf, DogTeamRig.FirstPair, DogTeamRig.PairPitch, DogTeamRig.Nose);

        public static SleighShape Of(SleighKind kind) => kind == SleighKind.Dogs ? Dogsled : Sleigh;
    }
}
