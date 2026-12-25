using UnityEngine;
using System;
using System.Collections.Generic;
using Shredsquatch.Core;
using Shredsquatch.Lake.Curling;
using Shredsquatch.MiniGames;
using Shredsquatch.Modes;
using Shredsquatch.Npc;
using Shredsquatch.Player;
using Shredsquatch.Tricks;
using Shredsquatch.Sasquatch;
using Shredsquatch.Slalom;
using Shredsquatch.Wildlife;
using Shredsquatch.Yukigassen;

namespace Shredsquatch.Progression
{
    /// <summary>
    /// Manages achievement tracking, unlocking, and persistence. The animals' achievements hear
    /// of them through the wildlife news alone (WildlifeAchievements has their rules).
    /// </summary>
    public class AchievementManager : MonoBehaviour, IAchievementKeeper
    {
        public static AchievementManager Instance { get; private set; }

        [Header("Settings")]
        [SerializeField] private bool _showNotifications = true;

        // Achievement data
        private Dictionary<AchievementId, Achievement> _achievements;
        private AchievementSaveData _saveData;

        // Tracking stats for current session
        private int _totalTricksLanded;
        private int _totalRailMeters;
        private float _maxSpeedReached;
        private bool _escapedPulsingRed;

        // Wired references (for unsubscription)
        private TrickController _trickController;
        private Tricks.RailGrindController _railController;
        private SasquatchAI _sasquatch;

        // Events
        public event Action<Achievement> OnAchievementUnlocked;
        public event Action<AchievementId, float> OnAchievementProgress;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            DontDestroyOnLoad(gameObject);

            InitializeAchievements();
            LoadProgress();
        }

        private void Start()
        {
            SubscribeToEvents();
        }

        private void OnDestroy()
        {
            UnsubscribeFromEvents();
        }

        private void InitializeAchievements()
        {
            _achievements = new Dictionary<AchievementId, Achievement>
            {
                // Distance achievements
                [AchievementId.FirstRun] = new Achievement(
                    AchievementId.FirstRun,
                    "First Run",
                    "Complete your first run",
                    AchievementType.Single
                ),
                [AchievementId.Distance5K] = new Achievement(
                    AchievementId.Distance5K,
                    "5K Club",
                    "Reach 5 kilometers",
                    AchievementType.Single
                ),
                [AchievementId.Distance10K] = new Achievement(
                    AchievementId.Distance10K,
                    "10K Legend",
                    "Reach 10 kilometers",
                    AchievementType.Single
                ),
                [AchievementId.Distance20K] = new Achievement(
                    AchievementId.Distance20K,
                    "20K Master",
                    "Reach 20 kilometers",
                    AchievementType.Single
                ),
                [AchievementId.Distance30K] = new Achievement(
                    AchievementId.Distance30K,
                    "30K Immortal",
                    "Reach 30 kilometers",
                    AchievementType.Single
                ),

                // Trick achievements
                [AchievementId.TrickNovice] = new Achievement(
                    AchievementId.TrickNovice,
                    "Trick Novice",
                    "Land 100 tricks",
                    AchievementType.Cumulative,
                    LifetimeAchievements.TricksForNovice
                ),
                [AchievementId.TrickMaster] = new Achievement(
                    AchievementId.TrickMaster,
                    "Trick Master",
                    "Land 1,000 tricks",
                    AchievementType.Cumulative,
                    LifetimeAchievements.TricksForMaster
                ),
                [AchievementId.ComboKing] = new Achievement(
                    AchievementId.ComboKing,
                    "Combo King",
                    "Achieve a 10-trick combo",
                    AchievementType.Single
                ),

                // Rail achievements
                [AchievementId.RailRider] = new Achievement(
                    AchievementId.RailRider,
                    "Rail Rider",
                    "Grind for 1,000 total meters",
                    AchievementType.Cumulative,
                    LifetimeAchievements.RailMetersForRider
                ),

                // Game mode achievements
                [AchievementId.NightOwl] = new Achievement(
                    AchievementId.NightOwl,
                    "Night Owl",
                    "Ride through the night to dawn with the headlamp",
                    AchievementType.Single
                ),
                [AchievementId.AvalancheSurvivor] = new Achievement(
                    AchievementId.AvalancheSurvivor,
                    "Avalanche Survivor",
                    "Survive 5km in Avalanche Mode",
                    AchievementType.Single
                ),
                [AchievementId.StormChaser] = new Achievement(
                    AchievementId.StormChaser,
                    "Storm Chaser",
                    "Survive 5km in Storm Mode",
                    AchievementType.Single
                ),

                // Skill achievements
                [AchievementId.SpeedDemon] = new Achievement(
                    AchievementId.SpeedDemon,
                    "Speed Demon",
                    "Reach 135 km/h",
                    AchievementType.Single
                ),
                [AchievementId.CloseCall] = new Achievement(
                    AchievementId.CloseCall,
                    "Close Call",
                    "Escape when proximity bar is pulsing red",
                    AchievementType.Single
                ),

                // Unlock achievements
                [AchievementId.OldFriend] = new Achievement(
                    AchievementId.OldFriend,
                    "Old Friend",
                    "Unlock the Classic Yeti skin",
                    AchievementType.Single
                ),
                [AchievementId.GoldenLegend] = new Achievement(
                    AchievementId.GoldenLegend,
                    "Golden Legend",
                    "Unlock the Golden Sasquatch",
                    AchievementType.Single
                ),

                // Easter egg
                [AchievementId.GetMeOff] = new Achievement(
                    AchievementId.GetMeOff,
                    "Get Me Off This Mountain!",
                    "A nod to the classics",
                    AchievementType.Hidden
                ),

                // Wildlife
                [AchievementId.BearTag] = new Achievement(
                    AchievementId.BearTag,
                    "You're It!",
                    "Ride down a running bear and tag it",
                    AchievementType.Single
                ),
                [AchievementId.BearTracker] = new Achievement(
                    AchievementId.BearTracker,
                    "Bear Tracker",
                    "Tag " + WildlifeAchievements.BearsForTracker + " bears",
                    AchievementType.Cumulative,
                    WildlifeAchievements.BearsForTracker
                ),
                [AchievementId.Birdwatcher] = new Achievement(
                    AchievementId.Birdwatcher,
                    "Birdwatcher",
                    "Flush " + WildlifeAchievements.FlocksForBirdwatcher + " flocks of birds from the trees",
                    AchievementType.Cumulative,
                    WildlifeAchievements.FlocksForBirdwatcher
                ),
                [AchievementId.FoxSpotter] = new Achievement(
                    AchievementId.FoxSpotter,
                    "Sharp Eyes",
                    "Find a snow fox hiding in the snow",
                    AchievementType.Single
                ),

                // Characters
                [AchievementId.HostileTakeover] = new Achievement(
                    AchievementId.HostileTakeover,
                    "Hostile Takeover",
                    "Mug the business mogul",
                    AchievementType.Single
                ),

                // The chase and the slopes
                [AchievementId.EscapeArtist] = new Achievement(
                    AchievementId.EscapeArtist,
                    "Escape Artist",
                    "Escape the Sasquatch: get 1000 m clear",
                    AchievementType.Single
                ),
                [AchievementId.SlalomAce] = new Achievement(
                    AchievementId.SlalomAce,
                    "Slalom Ace",
                    "Ride a slalom course clean: all 10 gates",
                    AchievementType.Single
                ),

                // The patrol
                [AchievementId.SkiPatrol] = new Achievement(
                    AchievementId.SkiPatrol,
                    "Safe Hands",
                    "Bring in 3 hurt skiers in one Ski Rescue",
                    AchievementType.Single
                ),

                // The lake
                [AchievementId.CurlingWin] = new Achievement(
                    AchievementId.CurlingWin,
                    "Sweeping Victory",
                    "Win a game of curling on the lake",
                    AchievementType.Single
                ),

                // Long rail achievements
                [AchievementId.WholeRail] = new Achievement(
                    AchievementId.WholeRail,
                    "End to End",
                    "Ride a 250 m rail from start to finish",
                    AchievementType.Single
                ),

                // The shop at the lodge
                [AchievementId.SnowBike] = new Achievement(
                    AchievementId.SnowBike,
                    "No Wheels Needed",
                    "Get the snow bike at the Alpine Lodge",
                    AchievementType.Single
                ),

                // Somebody who hides. The name is the owner's own, and stands nowhere else in the game
                [AchievementId.NotWaldo] = new Achievement(
                    AchievementId.NotWaldo,
                    "You're not Waldo!",
                    "Tag the hiker in red and white stripes",
                    AchievementType.Single
                ),

                // The ice river
                [AchievementId.SnowGauntlet] = new Achievement(
                    AchievementId.SnowGauntlet,
                    "Snowball Champion",
                    "Win a snow gauntlet on the ice river",
                    AchievementType.Single
                ),
                [AchievementId.UnderTheIce] = new Achievement(
                    AchievementId.UnderTheIce,
                    "Under the Ice",
                    "Ride the ice river's tunnel from its head to its foot",
                    AchievementType.Single
                ),

                // The mine shafts
                [AchievementId.SecondRail] = new Achievement(
                    AchievementId.SecondRail,
                    "Second Chance",
                    "Fall off one rail in a mine shaft and land on the other",
                    AchievementType.Single
                ),

                // The games on the lake and in the lodge
                [AchievementId.GoneFishing] = new Achievement(
                    AchievementId.GoneFishing,
                    "Gone Fishing",
                    "Land a fish of " + MiniGameAchievements.BigFish / 1000 + " kg or more on the lake",
                    AchievementType.Single
                ),
                [AchievementId.Bullseye] = new Achievement(
                    AchievementId.Bullseye,
                    "Bullseye!",
                    "Hit the middle of the dartboard at the lodge",
                    AchievementType.Single
                ),
                [AchievementId.HouseChampion] = new Achievement(
                    AchievementId.HouseChampion,
                    "House Champion",
                    "Win all three games in one lodge",
                    AchievementType.Single
                ),

                // Everybody who lives on the mountain
                [AchievementId.WildlifeSpotter] = new Achievement(
                    AchievementId.WildlifeSpotter,
                    "Wildlife Spotter",
                    "See every kind of animal on the mountain",
                    AchievementType.Cumulative,
                    WildlifeAchievements.KindsForSpotter
                )
            };

            foreach (HighScoreAchievements.Step step in HighScoreAchievements.Steps)
            {
                _achievements[step.Id] = new Achievement(step.Id, step.Name, step.Description, AchievementType.Cumulative, step.Points);
            }
        }

        private void SubscribeToEvents()
        {
            if (GameManager.Instance != null)
            {
                GameManager.Instance.OnRunRecorded += OnRunRecorded;
                GameManager.Instance.OnRunKept += OnRunKept;
                GameManager.Instance.OnRunFound += OnRunFound;
                GameManager.Instance.OnDistanceChanged += OnDistanceChanged;
                GameManager.Instance.OnRunStarted += OnRunStarted;
                GameManager.Instance.OnTargetScored += OnTargetScored;
                GameManager.Instance.OnCurlingFinished += OnCurling;
                GameManager.Instance.OnMiniGameNoted += OnMiniGameNoted;
                GameManager.Instance.OnMiniGameFinished += OnMiniGameFinished;
                GameManager.Instance.OnYukigassenFinished += OnGauntlet;
                GameManager.Instance.OnSnowBikeBought += OnSnowBikeBought;
            }

            // The animals report what they do through one static event
            WildlifeEvents.Happened += OnWildlife;
            WildlifeSpotting.Spotted += OnSpotted;
            ChaseEvents.Happened += OnChase;
            SlalomEvents.OnNews += OnSlalom;
            RescueEvents.OnNews += OnRescue;
            HikerEvents.OnTagged += OnHikerTagged;
            RideFeats.OnDone += OnFeat;
        }

        /// <summary>
        /// Wire trick controller events. Call from SceneInitializer after player is spawned.
        /// </summary>
        public void SetTrickController(TrickController trickController)
        {
            // Unsubscribe from previous controller if any
            if (_trickController != null)
            {
                _trickController.OnTrickCompleted -= OnTrickCompleted;
                _trickController.OnComboUpdated -= OnComboUpdated;
            }

            _trickController = trickController;

            if (trickController != null)
            {
                trickController.OnTrickCompleted += OnTrickCompleted;
                trickController.OnComboUpdated += OnComboUpdated;
            }
        }

        /// <summary>
        /// Wire rail grind controller events. Call from SceneInitializer after player is spawned.
        /// Without this wiring, the RailRider achievement can never be unlocked.
        /// </summary>
        public void SetRailGrindController(Tricks.RailGrindController railController)
        {
            if (_railController != null)
            {
                _railController.OnGrindDistanceComplete -= OnGrindComplete;
                _railController.OnWholeRail -= OnWholeRail;
            }

            _railController = railController;

            if (railController != null)
            {
                railController.OnGrindDistanceComplete += OnGrindComplete;
                railController.OnWholeRail += OnWholeRail;
            }
        }

        /// <summary>
        /// Wire sasquatch events. Call from SceneInitializer after sasquatch is spawned.
        /// </summary>
        public void SetSasquatch(SasquatchAI sasquatch)
        {
            if (_sasquatch != null)
            {
                _sasquatch.OnDistanceChanged -= OnSasquatchDistanceChanged;
            }

            _sasquatch = sasquatch;

            if (sasquatch != null)
            {
                sasquatch.OnDistanceChanged += OnSasquatchDistanceChanged;
            }
        }

        private void UnsubscribeFromEvents()
        {
            if (GameManager.Instance != null)
            {
                GameManager.Instance.OnRunRecorded -= OnRunRecorded;
                GameManager.Instance.OnRunKept -= OnRunKept;
                GameManager.Instance.OnRunFound -= OnRunFound;
                GameManager.Instance.OnDistanceChanged -= OnDistanceChanged;
                GameManager.Instance.OnRunStarted -= OnRunStarted;
                GameManager.Instance.OnTargetScored -= OnTargetScored;
                GameManager.Instance.OnCurlingFinished -= OnCurling;
                GameManager.Instance.OnMiniGameNoted -= OnMiniGameNoted;
                GameManager.Instance.OnMiniGameFinished -= OnMiniGameFinished;
                GameManager.Instance.OnYukigassenFinished -= OnGauntlet;
                GameManager.Instance.OnSnowBikeBought -= OnSnowBikeBought;
            }

            WildlifeEvents.Happened -= OnWildlife;
            WildlifeSpotting.Spotted -= OnSpotted;
            ChaseEvents.Happened -= OnChase;
            SlalomEvents.OnNews -= OnSlalom;
            RescueEvents.OnNews -= OnRescue;
            HikerEvents.OnTagged -= OnHikerTagged;
            RideFeats.OnDone -= OnFeat;

            if (_trickController != null)
            {
                _trickController.OnTrickCompleted -= OnTrickCompleted;
                _trickController.OnComboUpdated -= OnComboUpdated;
            }

            if (_railController != null)
            {
                _railController.OnGrindDistanceComplete -= OnGrindComplete;
                _railController.OnWholeRail -= OnWholeRail;
            }

            if (_sasquatch != null)
            {
                _sasquatch.OnDistanceChanged -= OnSasquatchDistanceChanged;
            }
        }

        private void OnRunStarted()
        {
            // A close call has to happen within one run
            _wasInPulsingRed = false;

            // A player whose best was there before the achievements were gets them now
            _scoreSeen = 0;
            HighScoreAchievements.OnScore(GameManager.Instance.Progress.BestTrickScore, this);

            // Kinds of animal another device has seen, or that a run ended on before they were announced
            WildlifeAchievements.CountKinds(WildlifeSpotting.Load(), this);
        }

        // The score as it was looked at last. Points come from everywhere on the slope, and in the games the run is
        // paused for: whoever pays them, they are seen in the next frame
        private int _scoreSeen;

        private void Update()
        {
            GameManager game = GameManager.Instance;
            if (game == null || (game.CurrentState != GameState.Playing && game.CurrentState != GameState.Paused)) return;
            if (game.CurrentRun.TrickScore != _scoreSeen) CheckScore(game);
        }

        private void CheckScore(GameManager game)
        {
            _scoreSeen = game.CurrentRun.TrickScore;
            if (_saveData == null || !HighScoreAchievements.Counts(game.CurrentMode, game.LastSale)) return;
            HighScoreAchievements.OnScore(Math.Max(_scoreSeen, game.Progress.BestTrickScore), this);
        }

        private void OnRunRecorded()
        {
            // First run achievement
            TryUnlock(AchievementId.FirstRun);

            // Check distance achievements
            float distance = GameManager.Instance.CurrentRun.Distance;
            CheckDistanceAchievements(distance);

            // Points of the last moment, and those of a run that was cut off and is only written down now
            CheckScore(GameManager.Instance);

            // Check game mode achievements
            CheckGameModeAchievements(distance);

            // The purchase says so as it is made, but a page closed on that moment keeps the bike and not this
            if (GameManager.Instance.Progress.SnowBikeUnlocked) TryUnlock(AchievementId.SnowBike);

            // "Get me off this mountain!": bailing out of a run with the Sasquatch already hunting
            if (GameManager.Instance.LastEndReason == RunEndReason.Quit && _sasquatch != null && _sasquatch.IsActive)
            {
                TriggerEasterEgg();
            }

            // Save progress
            SaveProgress();
        }

        private void OnDistanceChanged(float distance)
        {
            // Unlock distance marks as they are passed, not only when the run ends
            CheckDistanceAchievements(distance);

            // Check speed: a top tuck is 120 km/h, and steep snow takes the board on to 125-140
            if (GameManager.Instance != null)
            {
                float speed = GameManager.Instance.CurrentRun.MaxSpeed;
                if (speed >= 135f)
                {
                    TryUnlock(AchievementId.SpeedDemon);
                }
            }
        }

        private void OnTrickCompleted(string trickName, int points)
        {
            _totalTricksLanded++;
            _saveData.TotalTricksLanded++;

            // Check cumulative trick achievements
            UpdateProgress(AchievementId.TrickNovice, _saveData.TotalTricksLanded);
            UpdateProgress(AchievementId.TrickMaster, _saveData.TotalTricksLanded);
        }

        private void OnComboUpdated(int comboCount)
        {
            if (comboCount >= 10)
            {
                TryUnlock(AchievementId.ComboKing);
            }
        }

        private void OnGrindComplete(float meters)
        {
            _saveData.TotalRailMeters += meters;
            UpdateProgress(AchievementId.RailRider, _saveData.TotalRailMeters);
        }

        /// <summary>A long rail ridden from end to end: the longest ones unlock End to End.</summary>
        private void OnWholeRail(float metres)
        {
            if (_saveData != null && metres >= Tricks.GrindLineRules.WholeSuper) TryUnlock(AchievementId.WholeRail);
        }

        /// <summary>
        /// The animals: a bear tagged, a flock flushed, a hidden fox found. A tag is rare and
        /// saved at once; flocks are saved with the run, like tricks.
        /// </summary>
        private void OnWildlife(WildlifeNews news)
        {
            if (_saveData == null) return;

            bool counted = WildlifeAchievements.Count(news.Moment, news.WasHidden,
                ref _saveData.TotalBearsTagged, ref _saveData.TotalFlocksFlushed, this);
            if (counted && news.Moment == WildlifeMoment.BearTagged) SaveProgress();
        }

        /// <summary>A kind of animal seen for the first time: one more for Wildlife Spotter, whose count is what WildlifeSpotting keeps.</summary>
        private void OnSpotted(AnimalKind kind, int count)
        {
            if (_saveData != null) WildlifeAchievements.CountKinds(WildlifeSpotting.Load(), this);
        }

        /// <summary>A target scored: mugging the business mogul unlocks Hostile Takeover (TryUnlock saves it at once).</summary>
        private void OnTargetScored(TargetScore score)
        {
            if (_saveData == null) return;

            MogulAchievements.OnTargetScored(score.Kind, this);
        }

        /// <summary>
        /// The chase: getting 1000 m clear unlocks Escape Artist (TryUnlock saves it at once). A
        /// Sasquatch that is lost, or a new one that comes on 450 m behind, is not a close call
        /// escaped, so the close call starts over.
        /// </summary>
        private void OnChase(ChaseNews news)
        {
            if (news.Moment == ChaseMoment.Escaped || news.Moment == ChaseMoment.GaveUp
                || news.Moment == ChaseMoment.Respawned)
            {
                _wasInPulsingRed = false;
            }
            if (_saveData == null) return;

            ChaseAchievements.OnChase(news.Moment, this);
        }

        /// <summary>A slalom ridden clean, every gate, unlocks Slalom Ace.</summary>
        private void OnSlalom(SlalomNews news)
        {
            if (_saveData == null) return;

            ChaseAchievements.OnSlalom(news.Moment, news.Clean, this);
        }

        /// <summary>The third hurt skier brought in on one run unlocks Safe Hands.</summary>
        private void OnRescue(RescueNews news)
        {
            if (_saveData == null) return;

            RescueAchievements.OnNews(in news, this);
        }

        /// <summary>The hiker who hides on the mountain, found with a throw or by riding into him.</summary>
        private void OnHikerTagged()
        {
            if (_saveData == null) return;

            HikerAchievements.OnTagged(this);
        }

        /// <summary>The Keeper of the ice beaten at curling unlocks Sweeping Victory.</summary>
        private void OnCurling(CurlingResult result)
        {
            if (_saveData == null) return;

            CurlingAchievements.OnFinished(result, this);
        }

        /// <summary>A big fish and a bullseye count as they happen, whether the game is played out or not.</summary>
        private void OnMiniGameNoted(MiniGameResult soFar)
        {
            if (_saveData == null) return;

            MiniGameAchievements.OnNoted(in soFar, this);
        }

        /// <summary>The last of one lodge's three games won unlocks House Champion.</summary>
        private void OnMiniGameFinished(MiniGameResult result)
        {
            if (_saveData == null) return;

            MiniGameAchievements.OnFinished(in result, GameManager.Instance.GameVisit.SweptTheLodge, this);
        }

        private void OnGauntlet(YukigassenScore score)
        {
            if (_saveData == null) return;

            RideAchievements.OnGauntlet(score.Result, this);
        }

        /// <summary>The ice river's tunnel ridden through, and the second rail of a mine shaft.</summary>
        private void OnFeat(RideFeat feat)
        {
            if (_saveData == null) return;

            RideAchievements.OnFeat(feat, this);
        }

        /// <summary>The snow bike bought at the lodge unlocks No Wheels Needed.</summary>
        private void OnSnowBikeBought()
        {
            if (_saveData == null) return;

            TryUnlock(AchievementId.SnowBike);
        }

        private bool _wasInPulsingRed;

        private void OnSasquatchDistanceChanged(float distance)
        {
            // Track if we were in pulsing red (<150m) and escaped to safe (>300m)
            if (distance < 150f)
            {
                _wasInPulsingRed = true;
            }
            else if (_wasInPulsingRed && distance > 300f)
            {
                TryUnlock(AchievementId.CloseCall);
                _wasInPulsingRed = false;
            }
        }

        // A ski rescue's kilometres count toward no best, and unlock none of these either
        private static bool DistanceCounts => GameManager.Instance == null || GameModes.CountsForBests(GameManager.Instance.CurrentMode);

        private void CheckDistanceAchievements(float distance)
        {
            if (!DistanceCounts) return;

            if (distance >= 5f) TryUnlock(AchievementId.Distance5K);
            if (distance >= 10f) TryUnlock(AchievementId.Distance10K);
            if (distance >= 20f) TryUnlock(AchievementId.Distance20K);
            if (distance >= 30f) TryUnlock(AchievementId.Distance30K);

            // Skin unlock achievements
            if (distance >= 5f) TryUnlock(AchievementId.OldFriend);
            if (distance >= 30f) TryUnlock(AchievementId.GoldenLegend);
        }

        private void CheckGameModeAchievements(float distance)
        {
            if (GameManager.Instance == null || !DistanceCounts) return;

            GameMode mode = GameManager.Instance.CurrentMode;

            // The night is the last of every day (DayCycle): a whole day down, the rider has ridden
            // through it, by the headlamp, to the next dawn
            if (GameManager.Instance.Progress.NightModeUnlocked && distance >= Shredsquatch.Rendering.DayCycle.DayKm)
            {
                TryUnlock(AchievementId.NightOwl);
            }

            // Game mode specific
            switch (mode)
            {
                case GameMode.Avalanche:
                    if (distance >= 5f) TryUnlock(AchievementId.AvalancheSurvivor);
                    break;
                case GameMode.Storm:
                    if (distance >= 5f) TryUnlock(AchievementId.StormChaser);
                    break;
            }
        }

        /// <summary>
        /// Try to unlock an achievement. Returns true if newly unlocked.
        /// </summary>
        public bool TryUnlock(AchievementId id)
        {
            if (!_achievements.TryGetValue(id, out var achievement))
                return false;

            if (achievement.IsUnlocked)
                return false;

            achievement.Unlock();
            _saveData.Add(id);

            Debug.Log($"[Achievement] Unlocked: {achievement.Name}");
            OnAchievementUnlocked?.Invoke(achievement);

            // Report to platform
            LeaderboardManager.Instance?.ReportAchievement(id.ToString());

            SaveProgress();
            return true;
        }

        /// <summary>
        /// Update progress on a cumulative achievement.
        /// </summary>
        public void UpdateProgress(AchievementId id, float currentValue)
        {
            if (!_achievements.TryGetValue(id, out var achievement))
                return;

            if (achievement.IsUnlocked)
                return;

            if (achievement.Type != AchievementType.Cumulative)
                return;

            achievement.CurrentProgress = currentValue;
            OnAchievementProgress?.Invoke(id, currentValue / achievement.TargetValue);

            if (currentValue >= achievement.TargetValue)
            {
                TryUnlock(id);
            }
        }

        /// <summary>
        /// Trigger the Easter egg achievement.
        /// </summary>
        public void TriggerEasterEgg()
        {
            TryUnlock(AchievementId.GetMeOff);
        }

        /// <summary>
        /// Get achievement by ID.
        /// </summary>
        public Achievement GetAchievement(AchievementId id)
        {
            return _achievements.TryGetValue(id, out var achievement) ? achievement : null;
        }

        /// <summary>
        /// Get all achievements.
        /// </summary>
        public IEnumerable<Achievement> GetAllAchievements()
        {
            return _achievements.Values;
        }

        /// <summary>How many are unlocked, of how many: a hidden one only counts once found.</summary>
        public void CountUnlocked(out int unlocked, out int total)
        {
            unlocked = total = 0;
            foreach (Achievement achievement in _achievements.Values)
            {
                if (achievement.IsUnlocked) unlocked++;
                if (achievement.IsUnlocked || achievement.Type != AchievementType.Hidden) total++;
            }
        }

        /// <summary>
        /// What there is toward one that is not unlocked yet. The lifetime counts and the bests know it from the
        /// first moment; CurrentProgress only once something has been added in this session.
        /// </summary>
        public float ProgressOf(AchievementId id)
        {
            if (!_achievements.TryGetValue(id, out Achievement achievement)) return 0f;

            GameManager game = GameManager.Instance;
            switch (id)
            {
                case AchievementId.TrickNovice:
                case AchievementId.TrickMaster: return _saveData != null ? _saveData.TotalTricksLanded : 0f;
                case AchievementId.RailRider: return _saveData != null ? _saveData.TotalRailMeters : 0f;
                case AchievementId.BearTracker: return _saveData != null ? _saveData.TotalBearsTagged : 0f;
                case AchievementId.Birdwatcher: return _saveData != null ? _saveData.TotalFlocksFlushed : 0f;
                case AchievementId.Score100K:
                case AchievementId.Score500K:
                case AchievementId.Score1M: return Math.Max(achievement.CurrentProgress, game != null ? game.Progress.BestTrickScore : 0);
                case AchievementId.Distance5K:
                case AchievementId.Distance10K:
                case AchievementId.Distance20K:
                case AchievementId.Distance30K:
                    return game != null ? Math.Max(game.Progress.BestDistance, DistanceCounts ? game.CurrentRun.Distance : 0f) : 0f;
                default: return achievement.Type == AchievementType.Cumulative ? achievement.CurrentProgress : 0f;
            }
        }

        /// <summary>
        /// What to go for now that this one is unlocked (AchievementGoals), and its progress in words or null.
        /// False with none left to name.
        /// </summary>
        public bool TryNextGoal(AchievementId unlocked, out Achievement next, out AchievementGoals.Goal goal, out string progress)
        {
            next = null;
            progress = null;
            if (!AchievementGoals.TryNext(unlocked, IsOpen, ShareOf, out goal)) return false;
            next = _achievements[goal.Id];
            progress = AchievementGoals.Progress(goal.Measure, ProgressOf(goal.Id), TargetOf(next));
            return true;
        }

        private bool IsOpen(AchievementId id)
        {
            return _achievements.TryGetValue(id, out Achievement achievement) && !achievement.IsUnlocked
                && achievement.Type != AchievementType.Hidden;
        }

        private float ShareOf(AchievementId id)
        {
            float target = _achievements.TryGetValue(id, out Achievement achievement) ? TargetOf(achievement) : 0f;
            return target > 0f ? Mathf.Clamp01(ProgressOf(id) / target) : 0f;
        }

        /// <summary>The distances unlock in one go and carry no target of their own: theirs are kilometres.</summary>
        private static float TargetOf(Achievement achievement)
        {
            switch (achievement.Id)
            {
                case AchievementId.Distance5K: return 5f;
                case AchievementId.Distance10K: return 10f;
                case AchievementId.Distance20K: return 20f;
                case AchievementId.Distance30K: return 30f;
                default: return achievement.TargetValue;
            }
        }

        /// <summary>
        /// Get unlock percentage.
        /// </summary>
        public float GetCompletionPercentage()
        {
            int unlocked = 0;
            int total = 0;

            foreach (var achievement in _achievements.Values)
            {
                if (achievement.Type != AchievementType.Hidden || achievement.IsUnlocked)
                {
                    total++;
                    if (achievement.IsUnlocked) unlocked++;
                }
            }

            return total > 0 ? (float)unlocked / total : 0f;
        }

        private void SaveProgress()
        {
            KeepCounts();
            PlayerPrefs.Save();
        }

        /// <summary>
        /// Put what has been counted so far into PlayerPrefs. Most of a run's tricks and grinds are otherwise only
        /// written once it is recorded. PlayerPrefs.Save is the caller's.
        /// </summary>
        internal void KeepCounts()
        {
            string json = JsonUtility.ToJson(_saveData);
            PlayerPrefs.SetString("Achievements", json);
        }

        // The run is written down as it is ridden, and what was counted on it goes along
        private void OnRunKept(KeptRun run)
        {
            if (_saveData == null) return;
            KeepCounts();
            run.LifeTricks = _saveData.TotalTricksLanded;
            run.LifeBears = _saveData.TotalBearsTagged;
            run.LifeFlocks = _saveData.TotalFlocksFlushed;
            run.LifeRailMeters = _saveData.TotalRailMeters;
        }

        private void OnRunFound(KeptRun run)
        {
            if (_saveData != null && _saveData.CatchUp(run)) KeepCounts();
        }

        /// <summary>
        /// Read the achievements from PlayerPrefs again, for whoever changed them there (AccountSave). What has
        /// come in is simply unlocked: nobody hears of it, as it was earned some other time.
        /// </summary>
        internal void Reload()
        {
            LoadProgress();
        }

        private void LoadProgress()
        {
            if (PlayerPrefs.HasKey("Achievements"))
            {
                try
                {
                    string json = PlayerPrefs.GetString("Achievements");
                    _saveData = JsonUtility.FromJson<AchievementSaveData>(json) ?? new AchievementSaveData();

                    // Restore unlocked state
                    foreach (var id in _saveData.UnlockedIds)
                    {
                        if (_achievements.TryGetValue(id, out var achievement))
                        {
                            achievement.Unlock();
                        }
                    }
                }
                catch (System.Exception ex)
                {
                    Debug.LogWarning($"[AchievementManager] Corrupt achievement data, resetting: {ex.Message}");
                    _saveData = new AchievementSaveData();
                }
            }
            else
            {
                _saveData = new AchievementSaveData();
            }

            // The kinds of animal seen are kept beside the hints, not in here
            _achievements[AchievementId.WildlifeSpotter].CurrentProgress = SpottingRules.Count(WildlifeSpotting.Load());
        }

        /// <summary>
        /// Reset all achievements (for testing).
        /// </summary>
        public void ResetAllAchievements()
        {
            foreach (var achievement in _achievements.Values)
            {
                achievement.Reset();
            }
            WildlifeSpotting.Forget();
            _saveData = new AchievementSaveData();
            SaveProgress();
            Debug.Log("[Achievement] All achievements reset");
        }
    }

    /// <summary>
    /// Achievement type.
    /// </summary>
    public enum AchievementType
    {
        Single,      // One-time unlock
        Cumulative,  // Progress over multiple runs
        Hidden       // Not shown until unlocked
    }

    /// <summary>
    /// Achievement data.
    /// </summary>
    [Serializable]
    public class Achievement
    {
        public AchievementId Id { get; private set; }
        public string Name { get; private set; }
        public string Description { get; private set; }
        public AchievementType Type { get; private set; }
        public float TargetValue { get; private set; }
        public float CurrentProgress { get; set; }
        public bool IsUnlocked { get; private set; }
        public DateTime UnlockTime { get; private set; }

        public Achievement(AchievementId id, string name, string description,
            AchievementType type, float targetValue = 1f)
        {
            Id = id;
            Name = name;
            Description = description;
            Type = type;
            TargetValue = targetValue;
            CurrentProgress = 0f;
            IsUnlocked = false;
        }

        public void Unlock()
        {
            if (IsUnlocked) return;
            IsUnlocked = true;
            UnlockTime = DateTime.Now;
            CurrentProgress = TargetValue;
        }

        public void Reset()
        {
            IsUnlocked = false;
            CurrentProgress = 0f;
        }
    }
}
