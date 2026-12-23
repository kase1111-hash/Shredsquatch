namespace Shredsquatch.UI
{
    /// <summary>
    /// Storm Mode's wind in words: the arrows after (or before) the mode's name on the HUD, and what to do
    /// about it, said once. Engine-free.
    /// </summary>
    public static class WindText
    {
        /// <summary>Arrows for a wind: the steady one, one that is about to gust, and a gust.</summary>
        public const int Steady = 1;
        public const int Coming = 2;
        public const int Most = 3;

        /// <summary>The steady wind shows from this much of it on.</summary>
        public const float ShowFrom = 0.15f;

        public const string ComingLabel = "GUST COMING";
        public const string GustLabel = "GUST";

        /// <summary>Seconds the advice stays up.</summary>
        public const float AdviceSeconds = 3.5f;

        /// <summary>What to do, for a wind that pushes right or left.</summary>
        public static string Advice(bool pushesRight)
            => pushesRight ? "The wind pushes right. Steer left!" : "The wind pushes left. Steer right!";

        /// <summary>
        /// "STORM MODE  &gt;&gt;" for a wind that pushes right, "&lt;&lt;  STORM MODE" for one that pushes left, so the
        /// arrows stand on the side they point to. 0 is the name alone.
        /// </summary>
        public static string Label(string words, int wind)
        {
            if (wind == 0) return words;
            return wind > 0 ? words + "  " + new string('>', wind) : new string('<', -wind) + "  " + words;
        }

        /// <summary>Label for every wind from -Most to Most, in that order.</summary>
        public static string[] Labels(string words)
        {
            var labels = new string[2 * Most + 1];
            for (int i = 0; i < labels.Length; i++) labels[i] = Label(words, i - Most);
            return labels;
        }
    }
}
