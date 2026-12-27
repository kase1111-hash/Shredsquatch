using System;

namespace Shredsquatch.UI
{
    /// <summary>
    /// 3, 2, 1 before a stopped ride goes on, so that nobody is put back on a fast board with their thumb still on
    /// the menu. Real seconds: the game's own clock stands still meanwhile. Engine-free.
    /// </summary>
    public sealed class CountIn
    {
        public const int From = 3;
        public const float SecondsEach = 0.6f;

        /// <summary>Slower than this (km/h) the rider is as good as standing, and rides on at once.</summary>
        public const float StandingKmh = 10f;

        // A frame that took longer than this (s) counts for no more, or a hitch would swallow a number
        private const float LongestFrame = 0.1f;

        private static readonly string[] Words = { string.Empty, "1", "2", "3" };

        private float _time;

        /// <summary>Whether a rider at this speed needs the count.</summary>
        public static bool Needed(float kmh) => kmh >= StandingKmh;

        public void Start() => _time = 0f;

        /// <summary>Count on by one frame. True when it is through.</summary>
        public bool Step(float seconds)
        {
            if (seconds > 0f) _time += Math.Min(seconds, LongestFrame);
            return _time >= From * SecondsEach;
        }

        /// <summary>The number up now: 3, 2, 1.</summary>
        public int Shown => Math.Max(1, From - (int)(_time / SecondsEach));

        /// <summary>...as text, the same string every time.</summary>
        public string Word => Words[Shown];
    }
}
