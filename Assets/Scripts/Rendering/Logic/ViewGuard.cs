namespace Shredsquatch.Rendering
{
    /// <summary>
    /// Watches how fast a phone draws and has the view drawn less finely where it cannot keep up: two
    /// pixels for one, then one and a half, then one, then no samples (ViewPlan). One way and for as
    /// long as the game is open, since going back up would only bring the slow frames back. It judges
    /// by the mean of 240 frames of play, never by loading, a hidden page or a single hitch. What it
    /// decides waits until Apply: the picture is made anew then, which must not happen in a run or
    /// under a finger (MayApply). No UnityEngine.
    ///
    /// A frame rate limit cannot fool it: the lowest there is (FrameRateRules.Limits) is far above
    /// SlowRate, and a phone that saves its battery draws 30 a second, which is above it too.
    /// </summary>
    public sealed class ViewGuard
    {
        /// <summary>Played frames to a judgement.</summary>
        public const int Frames = 240;

        /// <summary>Fewer frames a second than this, on average, is too slow.</summary>
        public const double SlowRate = 28;

        /// <summary>Seconds of play passed over at its start and after every break: the world still loads round the rider.</summary>
        public const double SettleSeconds = 3;

        /// <summary>A frame longer than this is a hitch (a page that was away, a load), not the pace.</summary>
        public const double HitchSeconds = 0.25;

        private const double HalfStep = 1.5;

        private double _settle = SettleSeconds;
        private double _sum;
        private int _count;
        private double _nextCap = ViewPlan.MostRatio;
        private bool _nextSamples = true;

        /// <summary>The most pixels for one CSS px, as last applied.</summary>
        public double Cap { get; private set; } = ViewPlan.MostRatio;

        /// <summary>Whether the view may have its samples, as last applied.</summary>
        public bool Samples { get; private set; } = true;

        /// <summary>A step is decided and waits for Apply. Nothing is judged meanwhile: it would be judging the old picture.</summary>
        public bool Pending => _nextCap != Cap || _nextSamples != Samples;

        /// <summary>
        /// One drawn frame: how long it took, whether it was a frame of play, and the ratio and
        /// samples the picture has now, so that a step always changes something.
        /// </summary>
        public void Frame(double seconds, bool playing, double ratioNow, bool samplesNow)
        {
            if (Pending) return;
            if (!playing || !(seconds > 0))
            {
                Restart();
                return;
            }
            if (seconds > HitchSeconds) return;
            if (_settle > 0)
            {
                _settle -= seconds;
                return;
            }

            _sum += seconds;
            if (++_count < Frames) return;

            bool slow = _sum * SlowRate > _count;
            _sum = 0;
            _count = 0;
            if (slow) StepDown(ratioNow, samplesNow);
        }

        /// <summary>The next frame of play starts a new judgement (the page was away, another scene).</summary>
        public void Restart()
        {
            _settle = SettleSeconds;
            _sum = 0;
            _count = 0;
        }

        /// <summary>What was decided holds from now on. The caller asks MayApply first.</summary>
        public void Apply()
        {
            Cap = _nextCap;
            Samples = _nextSamples;
            Restart();
        }

        /// <summary>
        /// Whether the picture may be made anew now: not while a run is being ridden, and not while a
        /// finger is down, whose place on the screen would change under it.
        /// </summary>
        public static bool MayApply(bool riding, int fingers) => !riding && fingers <= 0;

        private void StepDown(double ratioNow, bool samplesNow)
        {
            if (ratioNow > HalfStep) _nextCap = HalfStep;
            else if (ratioNow > 1) _nextCap = 1;
            else if (samplesNow) _nextSamples = false;
        }
    }
}
