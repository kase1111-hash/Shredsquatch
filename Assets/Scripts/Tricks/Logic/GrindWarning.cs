namespace Shredsquatch.Tricks
{
    /// <summary>
    /// What a rider about to come off a rail hears and sees (GrindTilt.Teetering): knocks that come
    /// faster as the time runs out, the meter flashing in time with nothing else, and a tick shortly
    /// before a sharp bend. The numbers and the beat; what makes the noise is elsewhere. Engine-free.
    /// </summary>
    public sealed class GrindWarning
    {
        /// <summary>Knocks a second as the warning starts, and as it runs out.</summary>
        public const float SlowKnocks = 5f, FastKnocks = 9f;
        /// <summary>Times a second the meter flashes: no more than three, which is hard on nobody's eyes.</summary>
        public const float Flashes = 3f;
        /// <summary>A bend of a rail this sharp (degrees) is told ahead and felt in the hands: about one knot in four.</summary>
        public const float SharpBend = 4f;
        /// <summary>It is told this long (s) before the board is on it.</summary>
        public const float BendNotice = 0.45f;

        private float _wait;

        /// <summary>One frame. True when a knock is due: at once as the rider starts to teeter, then on and on until they stop.</summary>
        public bool Step(bool teetering, float warnLeft, float dt)
        {
            // Runs on after a warning is over: one that flickers does not start a drum roll
            _wait -= dt;
            if (!teetering)
            {
                if (_wait < 0f) _wait = 0f;
                return false;
            }
            if (_wait > 0f) return false;
            _wait = KnockGap(warnLeft);
            return true;
        }

        /// <summary>A new grind: nothing left over from the last.</summary>
        public void Reset() => _wait = 0f;

        /// <summary>Seconds from one knock to the next with so much of the warning left (1 to 0).</summary>
        public static float KnockGap(float warnLeft)
        {
            float left = warnLeft < 0f ? 0f : warnLeft > 1f ? 1f : warnLeft;
            return 1f / (FastKnocks + (SlowKnocks - FastKnocks) * left);
        }

        /// <summary>Whether a meter flashing since so many seconds ago is lit now. Lit first.</summary>
        public static bool Lit(float seconds) => (int)(seconds * Flashes * 2f) % 2 == 0;

        /// <summary>How far ahead (m) bends are looked for at a speed.</summary>
        public static float NoticeMetres(float kmh) => kmh / 3.6f * BendNotice;
    }
}
