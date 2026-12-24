using System;

namespace Shredsquatch.Core
{
    /// <summary>
    /// What becomes of a kept run when the game is opened again. It is written in two places: beside the
    /// player's progress, in one file that always agrees with itself but in a browser only reaches the disk a
    /// moment later, if the page lives that long, and on the web in the page's own storage as well, at once and
    /// every time. So the page's copy can be the newer one, or of a run the file never heard of, or of one whose
    /// end the file has already counted. These rules choose, so that every run counts once: never twice, and
    /// never not at all.
    /// </summary>
    public static class KeptRunRules
    {
        /// <summary>A run must have come this far (km) to be kept. One given up nearer to the start never counted.</summary>
        public const float LeastKm = 0.05f;

        // The runs counted last are remembered in the progress's file, the newest first. One would do for one
        // page at a time; two tabs of the game take turns
        private const int MostBanked = 8;
        private const char Between = ';';

        // Further than anybody rides: not a place that was written down. The mountain has no sides, and a long run
        // can drift some kilometres across it
        private const double WidestX = 1e5, FurthestZ = 1e7;

        /// <summary>
        /// The run that was cut off, null when there is none: the file's copy, unless the page's is of the same
        /// run and was written later, or of another one that is not counted yet. Then the file's run was the
        /// one before it, whose end never reached the disk: that one is also, to be counted first.
        /// </summary>
        public static KeptRun Pick(KeptRun file, KeptRun page, string banked, out KeptRun also)
        {
            also = null;
            if (!IsSound(file) || IsBanked(banked, file.RunId)) file = null;
            if (!IsSound(page) || IsBanked(banked, page.RunId)) page = null;

            if (page == null) return file;
            if (file == null) return page;
            if (file.RunId == page.RunId) return page.Serial > file.Serial ? page : file;
            also = file;
            return page;
        }

        /// <summary>Whether a run was counted, going by the list in the progress's file.</summary>
        public static bool IsBanked(string banked, string runId)
        {
            if (string.IsNullOrEmpty(banked) || string.IsNullOrEmpty(runId)) return false;
            return Array.IndexOf(banked.Split(Between), runId) >= 0;
        }

        /// <summary>The list with one more run counted.</summary>
        public static string AddBanked(string banked, string runId)
        {
            if (string.IsNullOrEmpty(runId) || IsBanked(banked, runId)) return banked ?? string.Empty;
            if (string.IsNullOrEmpty(banked)) return runId;
            string[] before = banked.Split(Between);
            int most = Math.Min(before.Length, MostBanked - 1);
            return runId + Between + string.Join(Between.ToString(), before, 0, most);
        }

        /// <summary>Whether there is a run in it at all.</summary>
        public static bool IsSound(KeptRun run)
        {
            return run != null && run.Stats != null
                && run.Stats.Distance >= 0f && !float.IsInfinity(run.Stats.Distance)
                && run.Stats.RunSeconds >= 0.0 && !double.IsInfinity(run.Stats.RunSeconds);
        }

        /// <summary>
        /// Whether the run can be ridden on: not lost already, and written down by this game on this mountain
        /// (seed, null when there is none to compare). Otherwise it can still be counted.
        /// </summary>
        public static bool CanRideOn(KeptRun run, int? seed)
        {
            if (!IsSound(run) || run.Over || run.Version != KeptRun.CurrentVersion) return false;
            if (seed.HasValue && run.Seed != seed.Value) return false;
            if (!Enum.IsDefined(typeof(GameMode), run.Mode)) return false;
            // Written so that a NaN fails
            return Math.Abs(run.X) <= WidestX
                && run.Metres >= 0.0 && run.Metres <= FurthestZ
                && Math.Abs(run.StartCourseZ) <= FurthestZ
                && run.CourseZ >= run.StartCourseZ && run.CourseZ <= FurthestZ;
        }

        /// <summary>
        /// A run from the page's copy can have bought the snow bike a moment before the page closed, and the
        /// progress not have it: take the coins and hand over the bike as the shop did (PlayerProgress.BuySnowBike).
        /// True when that was needed.
        /// </summary>
        public static bool SettleBike(KeptRun run, PlayerProgress progress)
        {
            if (run?.Stats == null || progress == null || run.Stats.BikePrice <= 0 || progress.SnowBikeUnlocked) return false;
            progress.CoinsPaid += Math.Max(0, run.Stats.BikePrice - run.Stats.CoinsSpentOnGear);
            progress.SnowBikeUnlocked = true;
            return true;
        }
    }
}
