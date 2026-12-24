using System;

namespace Shredsquatch.Audio
{
    /// <summary>
    /// Keeps one sound that cannot be made (no memory for it, say) from taking the ones after it along.
    /// AudioManager makes them all in one coroutine, and an exception ends a coroutine: whatever had not
    /// been made by then would be missing for the rest of the session. So each piece of the work runs in here:
    /// a failure is told once, and what failed MostTries times is let be, rather than tried on every
    /// frame that asks for it. Engine-free.
    /// </summary>
    public sealed class SynthGuard
    {
        /// <summary>Times a sound is tried: a second time later on, when there may be room for it.</summary>
        public const int MostTries = 2;

        private readonly byte[] _failures;
        private readonly Action<string> _warn;

        public SynthGuard(int count, Action<string> warn)
        {
            _failures = new byte[Math.Max(0, count)];
            _warn = warn;
        }

        /// <summary>Whether this one is still worth trying.</summary>
        public bool Allows(int index) => index >= 0 && index < _failures.Length && _failures[index] < MostTries;

        /// <summary>
        /// Do a piece of the work on one sound. False if it threw, which counts as one of its tries, or if it has
        /// had them all; finished is what the work returned.
        /// </summary>
        public bool Run(int index, string name, Func<bool> work, out bool finished)
        {
            finished = false;
            if (!Allows(index)) return false;
            try
            {
                finished = work();
                return true;
            }
            catch (Exception e)
            {
                if (_failures[index]++ == 0) _warn?.Invoke($"The sound {name} could not be made: {e.GetType().Name}: {e.Message}");
                return false;
            }
        }
    }
}
