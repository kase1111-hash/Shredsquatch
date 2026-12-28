using System.Collections.Generic;
using Shredsquatch.MiniGames;

namespace Shredsquatch.Core
{
    public enum GameState
    {
        MainMenu,
        Playing,
        Paused,
        GameOver,
        Film        // the closing film, after the credits of a finish on Extreme (SasquatchFilmDirector)
    }

    /// <summary>How the mountain is played. Saved by number: add new modes at the end.</summary>
    public enum GameMode
    {
        Standard,
        Avalanche,
        Storm,
        Ghost,      // the mountain again, against the rider's own best run
        Rescue,     // ski rescue: tow the injured down to the lodge, one after another
        DogSled     // dogsled racing: laps of the mountain, from one ice river to the next
    }

    /// <summary>How a run finished. Add new reasons at the end.</summary>
    public enum RunEndReason
    {
        Caught,   // the Sasquatch got the rider
        Quit,     // ended, restarted or abandoned from the pause menu
        Crevasse, // fell into a crevasse on the glacier and was squashed in the dark
        Coffee,   // bought the coffee that finishes the game (CoffeeRules): the credits follow
        PatientHurt, // ski rescue: the rider wrecked with an injured skier on the sled
        Buried      // the avalanche's wall of snow caught up
    }

    /// <summary>
    /// Things on the slope that pay points when they are hit (knocked over, popped, switched off,
    /// stunned). Saved nowhere, but keep the order: add new kinds at the end.
    /// </summary>
    public enum ScoreTargetKind
    {
        Snowman,        // knocked down
        WarningSign,    // hit: points pop up above it
        InfoSign,       // trail and run signs
        Balloon,        // popped
        ChristmasTree,  // its lights go out
        Sasquatch,      // stunned by a snowball or a pellet
        Bear,           // caught up with and tagged in a chase
        Mogul,          // the business mogul, mugged
        SlalomGate      // a slalom gate ridden through
    }

    /// <summary>
    /// Where a run's points came from. RunStats keeps a count and a total for each, and together
    /// the totals are the trick score. Add new sources at the end.
    /// </summary>
    public enum ScoreSource
    {
        Other,            // anything without a source of its own
        Trick,            // tricks landed
        Grind,            // rails, cables, benches and ledges
        Coin,             // coins picked up
        PerfectPop,       // a jump timed on the lip
        SlalomBonus,      // a clean or a fast slalom course
        Escape,           // left the Sasquatch behind
        GiveUp,           // wore the Sasquatch out
        ChairHop,         // over a chairlift's chair
        CabinHop,         // over a gondola's cabin
        CarHop,           // over a car in town
        PlowHop,          // over a snow plow
        TrafficCloseCall, // a car passed very close
        RockCloseCall,    // a boulder or a falling icicle passed very close
        BoulderHop,       // over a rolling boulder
        Sweat,            // every 10 km
        Rescue,           // an injured skier brought to the lodge
        Snowman,          // from here on, one for each ScoreTargetKind, in its order
        WarningSign,
        InfoSign,
        Balloon,
        ChristmasTree,
        SasquatchStun,
        Bear,
        Mogul,
        SlalomGate,       // the last of the target kinds
        Curling = 26,     // a game of curling played to its end
        HockeyPass = 27,  // ridden right through a hockey game without touching anybody
        HockeyGoal = 28,  // the puck in a goal off the rider's board
        SnowGauntlet = 29, // a snow gauntlet on the ice river ridden to its end
        GauntletHit = 30, // a snowball of the rider's that found one of its throwers
        IceFishing = 31,  // the mini games (MiniGamePay.SourceOf), each played to its end
        Darts = 32,
        Toasting = 33,
        Shuffleboard = 34,
        SecondRail = 35,  // off one rail of a mine shaft and on to the other
        SleighPass = 36,  // past a sleigh on the slope, close
        JumpGap = 37,     // a marked gap cleared
        MooseDodge = 38   // a moose charged, and missed
    }

    public enum TimeOfDay
    {
        Dawn,      // 0-3 km of every day (DayCycle)
        Midday,    // 3-6 km
        Dusk,      // 6-10 km
        Night      // from 10 km to the day's end (DayCycle.DayKm), then a new dawn
    }

    [System.Serializable]
    public class RunStats
    {
        public float Distance;
        public int TrickCount;           // air tricks landed; grinds have a count of their own
        public int TrickScore;
        public float MaxSpeed;
        public int MaxCombo;
        public int CoinsCollected;
        public double RunSeconds;        // the clock: a float loses whole seconds over an hour of frames
        public int Wipeouts;
        public float CleanSince;         // km: where the stretch being ridden without a wipeout began
        public float BestCleanStretch;   // km: the longest stretch a wipeout has ended so far
        public int TargetsHit;           // snowmen, signs, balloons, tree lights and stuns that paid points
        public int TargetPoints;         // what they paid (already inside TrickScore)
        public int CoinsSpent;           // on coffees; CoinsCollected never goes down
        public int CoinsSpentOnGear;     // at the bike shop, from this run's own coins
        public int BikePrice;            // what the snow bike bought in this run cost, wherever the coins came from
        public int Coffees;
        public int Throws;               // snowballs and pellets thrown
        public int Hits;                 // ...of them, the ones something reacted to
        public float BestAir;            // seconds: the longest time in the air
        public int Grabs;
        public int BestTrick;            // points: the best single trick
        public int Grinds;               // grinds landed
        public float GrindMetres;        // paid for, landed or not
        public float LongestGrind;       // metres, landed or not
        public int NearMisses;           // brushed past a tree or a rock and rode on
        public int Slaloms;              // courses finished
        public int CleanSlaloms;         // ...of them, the ones with no gate missed
        public int Flocks;               // birds put up out of a tree
        public int Herds;                // elk herds scattered
        public int Foxes;                // foxes that broke cover
        public int Powerups;             // golden boards, nitros and repellents picked up
        public int Rescued;              // injured skiers brought in (ski rescue)
        public int RescueScore;          // points: for those, and for how far the last one got
        public bool Towing;              // a skier is on the sled, or was when the run ended...
        public float RescueMetresLeft;   // ...and this is how far short of the lodge
        public int CurlingGames;         // games of curling played to the last stone
        public int CurlingWins;          // ...of them, the ones won
        public int GauntletGames;        // snow gauntlets ridden to their end
        public int GauntletWins;         // ...of them, the ones won
        public int GauntletTaken;        // snowballs the rider was hit by in them
        public int MiniGameWins;         // ice fishing, darts, marshmallows and shuffleboard won
        public int BiggestFish;          // grams: the heaviest one landed
        public int DogLaps;              // dogsled racing: laps ridden to their end
        public int DogPlace;             // ...the place in the last of them, 1 the first; 0 before there is one
        public int BestDogLap;           // ...and the quickest of them, in hundredths of a second; 0 for none

        // Points and how often they came, by ScoreSource
        private readonly int[] _points = new int[SourceCount];
        private readonly int[] _times = new int[SourceCount];

        // Room for the highest number, whether or not every one below it is taken (GetValues comes in order)
        private static readonly int SourceCount = LastSource() + 1;

        private static int LastSource()
        {
            var all = (ScoreSource[])System.Enum.GetValues(typeof(ScoreSource));
            return (int)all[all.Length - 1];
        }

        /// <summary>The run's clock in seconds, as a float.</summary>
        public float RunTime
        {
            get => (float)RunSeconds;
            set => RunSeconds = value;
        }

        public void Reset()
        {
            Distance = 0f;
            TrickCount = 0;
            TrickScore = 0;
            MaxSpeed = 0f;
            MaxCombo = 0;
            CoinsCollected = 0;
            RunSeconds = 0.0;
            Wipeouts = 0;
            CleanSince = 0f;
            BestCleanStretch = 0f;
            TargetsHit = 0;
            TargetPoints = 0;
            CoinsSpent = 0;
            CoinsSpentOnGear = 0;
            BikePrice = 0;
            Coffees = 0;
            Throws = 0;
            Hits = 0;
            BestAir = 0f;
            Grabs = 0;
            BestTrick = 0;
            Grinds = 0;
            GrindMetres = 0f;
            LongestGrind = 0f;
            NearMisses = 0;
            Slaloms = 0;
            CleanSlaloms = 0;
            Flocks = 0;
            Herds = 0;
            Foxes = 0;
            Powerups = 0;
            Rescued = 0;
            RescueScore = 0;
            Towing = false;
            RescueMetresLeft = 0f;
            CurlingGames = 0;
            CurlingWins = 0;
            GauntletGames = 0;
            GauntletWins = 0;
            GauntletTaken = 0;
            MiniGameWins = 0;
            BiggestFish = 0;
            DogLaps = 0;
            DogPlace = 0;
            BestDogLap = 0;
            System.Array.Clear(_points, 0, _points.Length);
            System.Array.Clear(_times, 0, _times.Length);
        }

        /// <summary>
        /// Points of any kind go into the trick score here, and are remembered under their source.
        /// The score stops at int.MaxValue instead of wrapping.
        /// </summary>
        public void AddPoints(ScoreSource source, int points)
        {
            if (points <= 0) return;

            int added = TrickScore <= int.MaxValue - points ? points : int.MaxValue - TrickScore;
            TrickScore += added;
            _points[(int)source] += added;
            _times[(int)source]++;
        }

        /// <summary>The points one source has paid in this run.</summary>
        public int PointsFrom(ScoreSource source) => _points[(int)source];

        /// <summary>How many times one source has paid in this run.</summary>
        public int TimesFrom(ScoreSource source) => _times[(int)source];

        /// <summary>
        /// Become the same as another run's stats, sources and all. RunStatsCopyTests fills every field, so one
        /// that is added and forgotten here is found there.
        /// </summary>
        public void CopyFrom(RunStats other)
        {
            if (other == null || other == this) return;
            Distance = other.Distance;
            TrickCount = other.TrickCount;
            TrickScore = other.TrickScore;
            MaxSpeed = other.MaxSpeed;
            MaxCombo = other.MaxCombo;
            CoinsCollected = other.CoinsCollected;
            RunSeconds = other.RunSeconds;
            Wipeouts = other.Wipeouts;
            CleanSince = other.CleanSince;
            BestCleanStretch = other.BestCleanStretch;
            TargetsHit = other.TargetsHit;
            TargetPoints = other.TargetPoints;
            CoinsSpent = other.CoinsSpent;
            CoinsSpentOnGear = other.CoinsSpentOnGear;
            BikePrice = other.BikePrice;
            Coffees = other.Coffees;
            Throws = other.Throws;
            Hits = other.Hits;
            BestAir = other.BestAir;
            Grabs = other.Grabs;
            BestTrick = other.BestTrick;
            Grinds = other.Grinds;
            GrindMetres = other.GrindMetres;
            LongestGrind = other.LongestGrind;
            NearMisses = other.NearMisses;
            Slaloms = other.Slaloms;
            CleanSlaloms = other.CleanSlaloms;
            Flocks = other.Flocks;
            Herds = other.Herds;
            Foxes = other.Foxes;
            Powerups = other.Powerups;
            Rescued = other.Rescued;
            RescueScore = other.RescueScore;
            Towing = other.Towing;
            RescueMetresLeft = other.RescueMetresLeft;
            CurlingGames = other.CurlingGames;
            CurlingWins = other.CurlingWins;
            GauntletGames = other.GauntletGames;
            GauntletWins = other.GauntletWins;
            GauntletTaken = other.GauntletTaken;
            MiniGameWins = other.MiniGameWins;
            BiggestFish = other.BiggestFish;
            DogLaps = other.DogLaps;
            DogPlace = other.DogPlace;
            BestDogLap = other.BestDogLap;
            SetSources(other._points, other._times);
        }

        /// <summary>The points and the counts of every source, by number, in arrays of their own: for a run that is written down.</summary>
        public void CopySources(out int[] points, out int[] times)
        {
            points = (int[])_points.Clone();
            times = (int[])_times.Clone();
        }

        /// <summary>
        /// Put back what CopySources gave. An array of another length was written before a source was added (or
        /// after): what is missing is 0, what there is no room for is left out. The trick score is not touched.
        /// </summary>
        public void SetSources(int[] points, int[] times)
        {
            Fill(_points, points);
            Fill(_times, times);
        }

        private static void Fill(int[] into, int[] from)
        {
            int count = from != null ? System.Math.Min(from.Length, into.Length) : 0;
            if (count > 0) System.Array.Copy(from, into, count);
            System.Array.Clear(into, count, into.Length - count);
        }

        /// <summary>The source a target's points are kept under.</summary>
        public static ScoreSource SourceOf(ScoreTargetKind kind) => ScoreSource.Snowman + (int)kind;

        /// <summary>
        /// A target paid points: count it. The points themselves go into TrickScore through
        /// GameManager.AddBonusScore, so the run total already includes them.
        /// </summary>
        public void RecordTarget(int points)
        {
            if (TargetsHit < int.MaxValue) TargetsHit++;
            if (points <= 0) return;
            TargetPoints = TargetPoints <= int.MaxValue - points ? TargetPoints + points : int.MaxValue;
        }

        /// <summary>Coins given all at once, for something won. They are worth no points of their own.</summary>
        public void AddCoins(int coins)
        {
            if (coins > 0) CoinsCollected = CoinsCollected <= int.MaxValue - coins ? CoinsCollected + coins : int.MaxValue;
        }

        /// <summary>The coins still in the rider's pocket: what a coffee is paid from.</summary>
        public int CoinsHeld => CoinsCollected - CoinsSpent - CoinsSpentOnGear;

        /// <summary>
        /// Ask for a coffee: judged on the run as it stands and its difficulty (CoffeeRules.Judge) and, if it is sold,
        /// paid for. The coin bonus and the lifetime coins go by CoinsCollected and lose nothing.
        /// mayFinish false: a coffee like any other, however far the run has come.
        /// </summary>
        public CoffeeSale BuyCoffee(bool mayFinish = true, Difficulty difficulty = Difficulty.Normal)
        {
            CoffeeSale sale = CoffeeRules.Judge(CoinsHeld, Distance, TrickScore, difficulty);
            if (sale == CoffeeSale.SoldAndDone && !mayFinish) sale = CoffeeSale.Sold;
            if (sale == CoffeeSale.Sold || sale == CoffeeSale.SoldAndDone)
            {
                CoinsSpent += CoffeeRules.Price;
                Coffees++;
            }
            return sale;
        }

        /// <summary>The share of the throws that hit something, 0..1 (0 with nothing thrown).</summary>
        public float HitRate => Throws <= 0 ? 0f : Hits >= Throws ? 1f : (float)Hits / Throws;

        /// <summary>The rider was in the air this long (seconds).</summary>
        public void RecordAir(float seconds)
        {
            if (seconds > BestAir) BestAir = seconds;
        }

        /// <summary>A grind of this length (metres) was landed.</summary>
        public void RecordGrind(float metres)
        {
            Grinds++;
            RecordGrindMetres(metres);
        }

        /// <summary>
        /// Metres ground that count without a grind landed: the part of a long line ridden before
        /// falling off it, which is paid for too.
        /// </summary>
        public void RecordGrindMetres(float metres)
        {
            if (!(metres > 0f)) return;
            GrindMetres += metres;
            if (metres > LongestGrind) LongestGrind = metres;
        }

        /// <summary>
        /// The rider went down: the stretch without a wipeout ends here and a new one begins.
        /// </summary>
        public void RecordWipeout()
        {
            Wipeouts++;

            float stretch = Distance - CleanSince;
            if (stretch > BestCleanStretch) BestCleanStretch = stretch;
            CleanSince = Distance;
        }

        /// <summary>
        /// The run's longest stretch without a wipeout, in km. The one being ridden counts, so a
        /// run with no wipeout at all is one stretch as long as the run.
        /// </summary>
        public float LongestCleanStretch
        {
            get
            {
                float current = Distance - CleanSince;
                float longest = current > BestCleanStretch ? current : BestCleanStretch;
                return longest > 0f ? longest : 0f;
            }
        }

        /// <summary>Downhill distance over time on the board, in km/h (0 until the clock has run).</summary>
        public float AverageSpeedKmh => RunTime > 0f ? Distance / RunTime * 3600f : 0f;

        /// <summary>
        /// No-crash streak: +0.1 for every whole km of the longest stretch without a wipeout,
        /// up to x2. The longest stretch rather than the last one, because most runs end with
        /// the wipeout that lets the Sasquatch catch up.
        /// </summary>
        public float StreakMultiplier
        {
            get
            {
                // The nudge keeps a stretch of 3 km (stored as 2.9999998) from counting as 2
                double wholeKm = System.Math.Floor(LongestCleanStretch + 1e-4);
                double multiplier = 1.0 + Constants.Score.StreakBonusPerKm * wholeKm;
                return multiplier < Constants.Score.StreakMultiplierMax
                    ? (float)multiplier
                    : Constants.Score.StreakMultiplierMax;
            }
        }

        /// <summary>
        /// Speed bonus: x1.5 for a run that averaged 100 km/h or more down the mountain. Short
        /// runs do not count: a few fast seconds are not an average.
        /// </summary>
        public float SpeedMultiplier =>
            Distance >= Constants.Score.FastRunMinDistanceKm && AverageSpeedKmh >= Constants.Score.FastRunAverageKmh
                ? Constants.Score.FastRunMultiplier
                : 1f;

        /// <summary>Ten coins in one run double trick and grind points for the rest of it.</summary>
        public bool CoinBonusActive => CoinsCollected >= Constants.Score.CoinBonusCoins;

        /// <summary>What the coin bonus multiplies trick and grind points by right now.</summary>
        public float CoinTrickMultiplier => CoinBonusActive ? Constants.Score.CoinBonusTrickMultiplier : 1f;

        /// <summary>Distance x (1 + tricks / 10,000), before the run's multipliers.</summary>
        public float CalculateBaseScore()
        {
            return Distance * (1f + TrickScore / 10000f);
        }

        /// <summary>
        /// Total run score: the base score times the no-crash streak and the speed bonus. (The
        /// coin bonus is already in the trick score it doubled.)
        /// </summary>
        public float CalculateTotalScore()
        {
            return CalculateBaseScore() * StreakMultiplier * SpeedMultiplier;
        }

        /// <summary>The total score as players read it: a thousand times the sum above, in whole points.</summary>
        public int ShownTotalScore => (int)System.Math.Min(int.MaxValue, System.Math.Round(CalculateTotalScore() * 1000.0));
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
    /// bests are overwritten, so the game-over screen can still tell a new best from an old one. The
    /// bests are those of the run's difficulty.
    /// </summary>
    public class RunResult
    {
        public float PreviousBestDistance;
        public int PreviousBestTrickScore;
        public bool NewBestDistance;
        public bool NewBestTrickScore;
        public int PreviousBestRescueScore;
        public int PreviousBestRescued;
        public bool NewBestRescue;      // a higher rescue score than the difficulty's best
        public int PreviousBestDogLap;  // hundredths of a second, 0 for none
        public bool NewBestDogLap;      // a quicker lap than the difficulty's best
        public readonly List<string> Unlocks = new List<string>();
    }

    /// <summary>The steps of the story that opens dogsled racing, saved by number (PlayerProgress.DogStory).</summary>
    public static class DogStorySteps
    {
        public const int Unheard = 0;
        public const int Told = 1;      // somebody at the lodge worries about a dog
        public const int Found = 2;     // and it has been found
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

        /// <summary>What the results say of the run that opened the ghost's mode. Said nowhere before that.</summary>
        public const string GhostUnlock = "Ghost Mode. Race your best run.";

        /// <summary>...and of the one that opened Extreme. Said nowhere before that either.</summary>
        public const string ExtremeUnlock = "Extreme. One more way down.";

        // The best on any difficulty: what unlocks things. Each difficulty's own is BestDistanceOn and BestTrickScoreOn
        public float BestDistance;
        public int BestTrickScore;
        public float BestDistanceNormal;
        public float BestDistanceEasy;
        public float BestDistanceHard;
        public float BestDistanceExtreme;
        public int BestTrickScoreNormal;
        public int BestTrickScoreEasy;
        public int BestTrickScoreHard;
        public int BestTrickScoreExtreme;

        // Ski rescue's own, by difficulty: that mode counts toward no other best. BestRescueScoreOn and BestRescuedOn
        public int BestRescueScoreEasy;
        public int BestRescueScoreNormal;
        public int BestRescueScoreHard;
        public int BestRescueScoreExtreme;
        public int BestRescuedEasy;
        public int BestRescuedNormal;
        public int BestRescuedHard;
        public int BestRescuedExtreme;
        public int BestCombo;
        public int TotalRuns;
        public float TotalDistance;         // km, all runs
        public int TotalCoins;              // every coin ever collected: it never goes down
        public int CoinsPaid;               // ...and what of them has been spent, on anything
        public bool SnowBikeUnlocked;       // bought at the lodge's shop
        public bool NightModeUnlocked;      // 10km
        public bool AvalancheModeUnlocked;  // 15km
        public bool StormModeUnlocked;      // 20km
        public bool GoldenSasquatchUnlocked; // 30km
        public bool GhostModeUnlocked;      // not by distance: a run ended by the coffee opens it

        // The difficulties a run was ended on by the coffee. A save from before these were kept has none, even
        // with the ghost open: it cannot say which it was, and Hard's asked for less then
        public bool BeatenEasy;
        public bool BeatenNormal;
        public bool BeatenHard;
        public bool BeatenExtreme;

        // The mini games' records, of any difficulty: 0 is none yet
        public int BestFishGrams;           // the heaviest fish ever landed...
        public int BestFishKind;            // ...and what it was, by the fishing's own numbers
        public int BestDarts;
        public int BestToast;
        public int BestShuffle;

        // Dogsled racing: how far the rider is with what opens it (DogStory), and the quickest lap of each difficulty in
        // hundredths of a second, 0 for none
        public int DogStory;
        public int BestDogLapEasy;
        public int BestDogLapNormal;
        public int BestDogLapHard;
        public int BestDogLapExtreme;
        public string[] UnlockedSkins = System.Array.Empty<string>();
        public string[] UnlockedTrails = System.Array.Empty<string>();

        /// <summary>The coins saved up over all the runs that are over: what the lodge's bike shop is paid from.</summary>
        public int Purse => System.Math.Max(0, TotalCoins - CoinsPaid);

        /// <summary>
        /// Buy the snow bike with the coins saved up and then this run's own (BikeShopRules.Split). False,
        /// and nothing is taken, when it is already owned or the coins fall short.
        /// </summary>
        public bool BuySnowBike(RunStats run)
        {
            int held = run != null ? run.CoinsHeld : 0;
            if (SnowBikeUnlocked || !BikeShopRules.Split(Purse, held, out int fromPurse, out int fromPocket)) return false;
            CoinsPaid += fromPurse;
            if (run != null)
            {
                run.CoinsSpentOnGear += fromPocket;
                run.BikePrice = BikeShopRules.Price;
            }
            SnowBikeUnlocked = true;
            return true;
        }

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
                GameMode.Ghost => GhostModeUnlocked,
                GameMode.Standard => true,
                GameMode.Rescue => true,
                GameMode.DogSled => DogStory >= DogStorySteps.Found,
                _ => false
            };
        }

        /// <summary>Whether a difficulty can be ridden: all of them from the start but Extreme, which the finish on Hard opens.</summary>
        public bool IsDifficultyUnlocked(Difficulty difficulty)
        {
            return difficulty != Difficulty.Extreme || BeatenHard || BeatenExtreme;
        }

        /// <summary>Whether a run of this difficulty was ended by the coffee.</summary>
        public bool HasBeaten(Difficulty difficulty)
        {
            switch (difficulty)
            {
                case Difficulty.Easy: return BeatenEasy;
                case Difficulty.Hard: return BeatenHard;
                case Difficulty.Extreme: return BeatenExtreme;
                default: return BeatenNormal;
            }
        }

        private void KeepBeaten(Difficulty difficulty)
        {
            switch (difficulty)
            {
                case Difficulty.Easy: BeatenEasy = true; break;
                case Difficulty.Hard: BeatenHard = true; break;
                case Difficulty.Extreme: BeatenExtreme = true; break;
                default: BeatenNormal = true; break;
            }
        }

        /// <summary>The distance a mode unlocks at, or 0 when it is not distance that unlocks it.</summary>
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
        /// The longest run of a difficulty. The best of all belongs to one of them: when it is none of
        /// the others' it is Normal's, which is also how a save from before there was a choice reads.
        /// </summary>
        public float BestDistanceOn(Difficulty difficulty)
        {
            switch (difficulty)
            {
                case Difficulty.Easy: return BestDistanceEasy;
                case Difficulty.Hard: return BestDistanceHard;
                case Difficulty.Extreme: return BestDistanceExtreme;
                default:
                    return BestDistanceEasy < BestDistance && BestDistanceHard < BestDistance && BestDistanceExtreme < BestDistance
                        ? BestDistance : BestDistanceNormal;
            }
        }

        /// <summary>The highest trick score of a difficulty, found as BestDistanceOn finds the longest run.</summary>
        public int BestTrickScoreOn(Difficulty difficulty)
        {
            switch (difficulty)
            {
                case Difficulty.Easy: return BestTrickScoreEasy;
                case Difficulty.Hard: return BestTrickScoreHard;
                case Difficulty.Extreme: return BestTrickScoreExtreme;
                default:
                    return BestTrickScoreEasy < BestTrickScore && BestTrickScoreHard < BestTrickScore && BestTrickScoreExtreme < BestTrickScore
                        ? BestTrickScore : BestTrickScoreNormal;
            }
        }

        /// <summary>The highest rescue score of a difficulty.</summary>
        public int BestRescueScoreOn(Difficulty difficulty)
        {
            switch (difficulty)
            {
                case Difficulty.Easy: return BestRescueScoreEasy;
                case Difficulty.Hard: return BestRescueScoreHard;
                case Difficulty.Extreme: return BestRescueScoreExtreme;
                default: return BestRescueScoreNormal;
            }
        }

        /// <summary>The most skiers brought in on one run of a difficulty.</summary>
        public int BestRescuedOn(Difficulty difficulty)
        {
            switch (difficulty)
            {
                case Difficulty.Easy: return BestRescuedEasy;
                case Difficulty.Hard: return BestRescuedHard;
                case Difficulty.Extreme: return BestRescuedExtreme;
                default: return BestRescuedNormal;
            }
        }

        /// <summary>The quickest dogsled lap of a difficulty in hundredths of a second, 0 for none.</summary>
        public int BestDogLapOn(Difficulty difficulty)
        {
            switch (difficulty)
            {
                case Difficulty.Easy: return BestDogLapEasy;
                case Difficulty.Hard: return BestDogLapHard;
                case Difficulty.Extreme: return BestDogLapExtreme;
                default: return BestDogLapNormal;
            }
        }

        /// <summary>A dogsled lap was ridden in this many hundredths of a second. True when it is the difficulty's quickest yet.</summary>
        public bool KeepDogLap(int lap, Difficulty difficulty)
        {
            int best = BestDogLapOn(difficulty);
            if (lap <= 0 || (best > 0 && lap >= best)) return false;
            switch (difficulty)
            {
                case Difficulty.Easy: BestDogLapEasy = lap; break;
                case Difficulty.Hard: BestDogLapHard = lap; break;
                case Difficulty.Extreme: BestDogLapExtreme = lap; break;
                default: BestDogLapNormal = lap; break;
            }
            return true;
        }

        /// <summary>Go one step further in the story that opens dogsled racing (DogStorySteps). Only the next step counts; true when it did.</summary>
        public bool TellDogStory(int step)
        {
            if (step != DogStory + 1 || step > DogStorySteps.Found) return false;
            DogStory = step;
            return true;
        }

        /// <summary>
        /// A fish was landed. True when it is the heaviest yet. Two of a weight are the one of the higher number,
        /// as SaveMerge has it, so that it does not matter which came first.
        /// </summary>
        public bool KeepFish(int grams, int kind)
        {
            if (grams <= 0 || grams < BestFishGrams || (grams == BestFishGrams && kind <= BestFishKind)) return false;
            bool heavier = grams > BestFishGrams;
            BestFishGrams = grams;
            BestFishKind = kind;
            return heavier;
        }

        /// <summary>
        /// A mini game was played to its end with this score. True when it is the best yet. The fishing's record is its
        /// heaviest fish (KeepFish), and the curling has none.
        /// </summary>
        public bool KeepMiniGame(MiniGameKind kind, int score)
        {
            switch (kind)
            {
                case MiniGameKind.Darts: return Raise(ref BestDarts, score);
                case MiniGameKind.Marshmallow: return Raise(ref BestToast, score);
                case MiniGameKind.Shuffleboard: return Raise(ref BestShuffle, score);
                default: return false;
            }
        }

        /// <summary>The best score of a mini game, in grams for the fishing; 0 for one without a record.</summary>
        public int BestOf(MiniGameKind kind)
        {
            switch (kind)
            {
                case MiniGameKind.IceFishing: return BestFishGrams;
                case MiniGameKind.Darts: return BestDarts;
                case MiniGameKind.Marshmallow: return BestToast;
                case MiniGameKind.Shuffleboard: return BestShuffle;
                default: return 0;
            }
        }

        private static bool Raise(ref int best, int score)
        {
            if (score <= best) return false;
            best = score;
            return true;
        }

        private void KeepRescueBests(RunStats run, Difficulty difficulty)
        {
            int score = System.Math.Max(run.RescueScore, BestRescueScoreOn(difficulty));
            int rescued = System.Math.Max(run.Rescued, BestRescuedOn(difficulty));
            switch (difficulty)
            {
                case Difficulty.Easy:
                    BestRescueScoreEasy = score;
                    BestRescuedEasy = rescued;
                    break;
                case Difficulty.Hard:
                    BestRescueScoreHard = score;
                    BestRescuedHard = rescued;
                    break;
                case Difficulty.Extreme:
                    BestRescueScoreExtreme = score;
                    BestRescuedExtreme = rescued;
                    break;
                default:
                    BestRescueScoreNormal = score;
                    BestRescuedNormal = rescued;
                    break;
            }
        }

        private void KeepBests(RunStats run, Difficulty difficulty)
        {
            // Normal's are written down before the best of all moves on and no longer says them
            BestDistanceNormal = BestDistanceOn(Difficulty.Normal);
            BestTrickScoreNormal = BestTrickScoreOn(Difficulty.Normal);

            float distance = System.Math.Max(run.Distance, BestDistanceOn(difficulty));
            int score = System.Math.Max(run.TrickScore, BestTrickScoreOn(difficulty));
            switch (difficulty)
            {
                case Difficulty.Easy:
                    BestDistanceEasy = distance;
                    BestTrickScoreEasy = score;
                    break;
                case Difficulty.Hard:
                    BestDistanceHard = distance;
                    BestTrickScoreHard = score;
                    break;
                case Difficulty.Extreme:
                    BestDistanceExtreme = distance;
                    BestTrickScoreExtreme = score;
                    break;
                default:
                    BestDistanceNormal = distance;
                    BestTrickScoreNormal = score;
                    break;
            }
        }

        /// <summary>
        /// Fold a finished run into the saved bests and totals, and report what it changed. A new best is
        /// one of the run's own difficulty; what a distance unlocks counts from any. A run that ended
        /// with the coffee opens the race against the ghost, and on Hard Extreme too. A ski rescue has bests of its own: its
        /// distance and its trick score count toward nothing but the totals (GameModes.CountsForBests).
        /// </summary>
        public RunResult RecordRun(RunStats run, RunEndReason reason = RunEndReason.Caught, Difficulty difficulty = Difficulty.Normal,
            GameMode mode = GameMode.Standard)
        {
            var result = new RunResult
            {
                PreviousBestDistance = BestDistanceOn(difficulty),
                PreviousBestTrickScore = BestTrickScoreOn(difficulty),
                PreviousBestRescueScore = BestRescueScoreOn(difficulty),
                PreviousBestRescued = BestRescuedOn(difficulty),
                PreviousBestDogLap = BestDogLapOn(difficulty)
            };
            if (run == null) return result;

            // A run that never left the start line is not a record
            bool counts = GameModes.CountsForBests(mode);
            result.NewBestDistance = counts && run.Distance > result.PreviousBestDistance && run.Distance > 0f;
            result.NewBestTrickScore = counts && run.TrickScore > result.PreviousBestTrickScore;
            result.NewBestRescue = mode == GameMode.Rescue && run.RescueScore > result.PreviousBestRescueScore;

            for (int i = 0; counts && i < Unlocks.Length; i++)
            {
                float threshold = Unlocks[i].DistanceKm;
                if (BestDistance < threshold && run.Distance >= threshold)
                {
                    result.Unlocks.Add(Unlocks[i].Description);
                }
            }

            if (reason == RunEndReason.Coffee && !GhostModeUnlocked)
            {
                GhostModeUnlocked = true;
                result.Unlocks.Insert(0, GhostUnlock);     // first: the panel shows only so many
            }
            if (reason == RunEndReason.Coffee)
            {
                bool wasOpen = IsDifficultyUnlocked(Difficulty.Extreme);
                KeepBeaten(difficulty);
                if (!wasOpen && IsDifficultyUnlocked(Difficulty.Extreme)) result.Unlocks.Insert(0, ExtremeUnlock);
            }

            if (counts)
            {
                KeepBests(run, difficulty);
                CheckUnlocks(run.Distance);
                if (run.TrickScore > BestTrickScore) BestTrickScore = run.TrickScore;
            }
            if (mode == GameMode.Rescue) KeepRescueBests(run, difficulty);
            if (mode == GameMode.DogSled) result.NewBestDogLap = KeepDogLap(run.BestDogLap, difficulty);
            if (run.MaxCombo > BestCombo) BestCombo = run.MaxCombo;

            TotalRuns++;
            if (run.Distance > 0f) TotalDistance += run.Distance;
            if (run.CoinsCollected > 0 && TotalCoins <= int.MaxValue - run.CoinsCollected)
            {
                TotalCoins += run.CoinsCollected;
                // What was spent on the way does not come home
                CoinsPaid += run.CoinsSpent + run.CoinsSpentOnGear;
            }

            return result;
        }
    }
}
