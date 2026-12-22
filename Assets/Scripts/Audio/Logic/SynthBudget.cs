namespace Shredsquatch.Audio
{
    /// <summary>
    /// How long a frame may spend making sounds in the background. The time set for a run is for 60
    /// frames a second; at 120 or 240 a frame is shorter and gets its share, so the sounds take as
    /// much of every second, and are ready as soon, at any frame rate. No UnityEngine.
    /// </summary>
    public static class SynthBudget
    {
        /// <summary>The frame (seconds) the budget is set for.</summary>
        public const float FullFrame = 1f / 60f;

        /// <summary>The least share of the budget a frame gets, however short.</summary>
        public const float LeastShare = 0.2f;

        /// <summary>Milliseconds for a frame this long (real seconds): all of the budget from FullFrame up.</summary>
        public static float Milliseconds(float budget, float frameSeconds)
        {
            float share = frameSeconds / FullFrame;
            if (!(share < 1f)) return budget;
            return budget * (share > LeastShare ? share : LeastShare);
        }
    }
}
