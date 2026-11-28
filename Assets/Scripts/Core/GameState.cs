using System.Collections.Generic;

namespace Shredsquatch.Core
{
    public enum GameState
    {
        MainMenu,
        Playing,
        Paused,
        GameOver
    }

    public enum GameMode
    {
        Standard,
        Avalanche,
        Storm
    }

    /// <summary>How a run finished.</summary>
    public enum RunEndReason
    {
        Caught,   // the Sasquatch got the rider
        Quit      // ended, restarted or abandoned from the pause menu
    }

    public enum TimeOfDay
    {
        Dawn,      // 0-3km
        Midday,    // 3-6km
        Dusk,      // 6-10km
        Night      // 10km+
    }

    [System.Serializable]
    public class RunStats
    {
        public float Distance;
        public int TrickCount;
        public int TrickScore;
        public float MaxSpeed;
        public int MaxCombo;
        public int CoinsCollected;
        public float RunTime;

        public void Reset()
        {
            Distance = 0f;
            TrickCount = 0;
            TrickScore = 0;
            MaxSpeed = 0f;
            MaxCombo = 0;
            CoinsCollected = 0;
            RunTime = 0f;
        }

        public float CalculateTotalScore()
        {
            // Total Run Score: Distance x (1 + Tricks/10000)
            return Distance * (1f + TrickScore / 10000f);
        }
    }

    /// <summary>
    /// A reward earned by riding a personal-best distance.
    /// </summary>
    public readonly struct DistanceUnlock
    {
        public readonly float DistanceKm;
        public readonly string Description;

        public DistanceUnlock(float distanceKm, string description)
        {
            DistanceKm = distanceKm;
            Description = description;
        }
    }

    /// <summary>
    /// What a finished run changed in the saved progress. Captured when the run ends, before the
    /// bests are overwritten, so the game-over screen can still tell a new best from an old one.
    /// </summary>
    public class RunResult
    {
        public float PreviousBestDistance;
        public int PreviousBestTrickScore;
        public bool NewBestDistance;
        public bool NewBestTrickScore;
        public readonly List<string> Unlocks = new List<string>();
    }

    [System.Serializable]
    public class PlayerProgress
    {
        /// <summary>Rewards by personal-best distance, nearest first.</summary>
        public static readonly DistanceUnlock[] Unlocks =
        {
            new DistanceUnlock(5f, "Classic Yeti and Abominable skins"),
            new DistanceUnlock(10f, "Night Mode headlamp"),
            new DistanceUnlock(15f, "Avalanche Mode and the Fire trail"),
            new DistanceUnlock(20f, "Storm Mode and the Rainbow trail"),
            new DistanceUnlock(25f, "Lightning trail"),
            new DistanceUnlock(30f, "Golden Sasquatch")
        };

        public float BestDistance;
        public int BestTrickScore;
        public int BestCombo;
        public int TotalRuns;
        public float TotalDistance;         // km, all runs
        public int TotalCoins;
        public bool NightModeUnlocked;      // 10km
        public bool AvalancheModeUnlocked;  // 15km
        public bool StormModeUnlocked;      // 20km
        public bool GoldenSasquatchUnlocked; // 30km
        public string[] UnlockedSkins = System.Array.Empty<string>();
        public string[] UnlockedTrails = System.Array.Empty<string>();

        public PlayerProgress()
        {
            // Ensure arrays are initialized even after JSON deserialization
            UnlockedSkins ??= System.Array.Empty<string>();
            UnlockedTrails ??= System.Array.Empty<string>();
        }

        public void CheckUnlocks(float distance)
        {
            if (distance > BestDistance)
            {
                BestDistance = distance;
            }

            // Check distance-based unlocks
            if (distance >= 10f) NightModeUnlocked = true;
            if (distance >= 15f) AvalancheModeUnlocked = true;
            if (distance >= 20f) StormModeUnlocked = true;
            if (distance >= 30f) GoldenSasquatchUnlocked = true;
        }

        public bool IsModeUnlocked(GameMode mode)
        {
            return mode switch
            {
                GameMode.Avalanche => AvalancheModeUnlocked,
                GameMode.Storm => StormModeUnlocked,
                _ => true
            };
        }

        /// <summary>The distance a mode unlocks at, or 0 when it is always available.</summary>
        public static float ModeUnlockDistance(GameMode mode)
        {
            return mode switch
            {
                GameMode.Avalanche => 15f,
                GameMode.Storm => 20f,
                _ => 0f
            };
        }

        /// <summary>The next reward still ahead of the best distance, if any.</summary>
        public bool TryGetNextUnlock(out DistanceUnlock unlock)
        {
            for (int i = 0; i < Unlocks.Length; i++)
            {
                if (BestDistance < Unlocks[i].DistanceKm)
                {
                    unlock = Unlocks[i];
                    return true;
                }
            }

            unlock = default;
            return false;
        }

        /// <summary>
        /// Fold a finished run into the saved bests and totals, and report what it changed.
        /// </summary>
        public RunResult RecordRun(RunStats run)
        {
            var result = new RunResult
            {
                PreviousBestDistance = BestDistance,
                PreviousBestTrickScore = BestTrickScore
            };
            if (run == null) return result;

            // A run that never left the start line is not a record
            result.NewBestDistance = run.Distance > BestDistance && run.Distance > 0f;
            result.NewBestTrickScore = run.TrickScore > BestTrickScore;

            for (int i = 0; i < Unlocks.Length; i++)
            {
                float threshold = Unlocks[i].DistanceKm;
                if (result.PreviousBestDistance < threshold && run.Distance >= threshold)
                {
                    result.Unlocks.Add(Unlocks[i].Description);
                }
            }

            CheckUnlocks(run.Distance);
            if (run.TrickScore > BestTrickScore) BestTrickScore = run.TrickScore;
            if (run.MaxCombo > BestCombo) BestCombo = run.MaxCombo;

            TotalRuns++;
            if (run.Distance > 0f) TotalDistance += run.Distance;
            if (run.CoinsCollected > 0 && TotalCoins <= int.MaxValue - run.CoinsCollected)
            {
                TotalCoins += run.CoinsCollected;
            }

            return result;
        }
    }
}
