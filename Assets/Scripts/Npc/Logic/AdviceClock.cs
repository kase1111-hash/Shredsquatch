namespace Shredsquatch.Npc
{
    /// <summary>
    /// When those at the start who have something to tell a rider (PersonSpot.Advice) say it: one tip a stage, in order down the
    /// hill, each once a run and far enough apart to be read. Also whose turn it is on which run, so that somebody who
    /// rides again hears something new. Engine-free, allocates nothing.
    /// </summary>
    public sealed class AdviceClock
    {
        /// <summary>The first tip comes this long after the start, the next ones this long after the one before, and each stays up this long (s).</summary>
        public const float First = 0.4f, Gap = 3.2f, Seconds = 3.5f;

        /// <summary>A tip is for a rider this near uphill of who has it, or this little past them (m).</summary>
        public const float Ahead = 45f, Past = 2f;

        /// <summary>The attendant by the belt, then the ski patrol or a granny, then the ski teacher or a kid of the class.</summary>
        public const int Stages = 3;

        // The last stage that has spoken; past the last one nobody has anything left to say
        private int _said = Stages;
        private float _next;

        /// <summary>A run sets off.</summary>
        public void Start(float now)
        {
            _said = 0;
            _next = now + First;
        }

        /// <summary>Nobody has anything to say until the next Start.</summary>
        public void Stop()
        {
            _said = Stages;
        }

        /// <summary>Whether the one of this stage may speak now to a rider this many metres uphill of them (below 0: past them).</summary>
        public bool IsDue(int stage, float metresAhead, float now)
        {
            return stage > _said && stage <= Stages && now >= _next && metresAhead <= Ahead && metresAhead >= -Past;
        }

        public void Said(int stage, float now)
        {
            if (stage > _said) _said = stage;
            _next = now + Gap;
        }

        /// <summary>Who speaks at a stage on a run (0 is a player's first): every third time it is the granny, and the kid, but never both on one run.</summary>
        public static AdviceVoice VoiceOf(int stage, int run)
        {
            int third = (run < 0 ? 0 : run) % 3;
            if (stage == 2) return third == 2 ? AdviceVoice.Granny : AdviceVoice.Patrol;
            if (stage == 3) return third == 1 ? AdviceVoice.Kid : AdviceVoice.Teacher;
            return AdviceVoice.Attendant;
        }

        /// <summary>How many times this voice has had its turn before that run: which of its lines comes next, with none left out.</summary>
        public static int TurnOf(AdviceVoice voice, int run)
        {
            if (run < 0) run = 0;
            switch (voice)
            {
                case AdviceVoice.Granny: return run / 3;
                case AdviceVoice.Patrol: return run - run / 3;
                case AdviceVoice.Kid: return (run + 1) / 3;
                case AdviceVoice.Teacher: return run - (run + 1) / 3;
                default: return run;
            }
        }
    }
}
