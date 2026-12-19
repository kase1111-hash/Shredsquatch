using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.InputSystem;
using Shredsquatch.Audio;
using Shredsquatch.Audio.Synth;
using Shredsquatch.Core;
using Shredsquatch.Progression;
using Shredsquatch.UI.Layout;

namespace Shredsquatch.UI
{
    /// <summary>
    /// The screens around a run: title, pause, game over and settings. Built in code from
    /// MenuLayout on its own canvas and driven by the game state, so the scene needs no menu
    /// objects. Works with keyboard, gamepad and mouse, and owns the pause key while it exists.
    /// </summary>
    [DefaultExecutionOrder(100)]   // after gameplay: a key that closes a menu is not also read as a jump
    public class GameFlowUI : MonoBehaviour
    {
        public static GameFlowUI Instance { get; private set; }

        private enum Page
        {
            None,
            Title,
            Pause,
            GameOver,
            Settings
        }

        private const int SortingOrder = 20;
        private const float FadeTime = 0.2f;
        private const float GameOverFadeTime = 0.6f;
        private const float GameOverInputDelay = 0.9f;  // a mashed jump key must not skip the results
        private const float RepeatDelay = 0.35f;
        private const float RepeatInterval = 0.07f;
        private const float VolumeStep = 0.05f;
        private const float LookStep = 0.1f;
        private const int BoardEntries = 5;
        private const string LastModeKey = "LastMode";

        private static readonly GameMode[] Modes = { GameMode.Standard, GameMode.Avalanche, GameMode.Storm };

        private Canvas _canvas;
        private readonly Dictionary<Page, UiView> _views = new Dictionary<Page, UiView>();
        private readonly Dictionary<Page, CanvasGroup> _groups = new Dictionary<Page, CanvasGroup>();
        private readonly Dictionary<Page, List<string>> _items = new Dictionary<Page, List<string>>();

        private Page _screen = Page.None;
        private Page _settingsReturn = Page.Title;
        private int _selected;
        private float _fadeDuration = FadeTime;
        private float _inputLockedUntil;
        private float _repeatAt;
        private int _repeatDirection;
        private bool _requireRelease;   // a direction held while a page opened does not count as a press
        private bool _stepIsRepeat;     // the last horizontal step came from holding the key down
        private bool _soundFailed;

        private GameMode _mode = GameMode.Standard;
        private float _hintFlash;

        private AchievementManager _achievements;
        private readonly List<string> _runAchievements = new List<string>();
        private readonly StringBuilder _builder = new StringBuilder(256);

        /// <summary>The mode the title screen will start.</summary>
        public GameMode SelectedMode => _mode;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;

            Build();
        }

        private void Start()
        {
            // A duplicate was destroyed in Awake before it built anything
            if (Instance != this) return;

            GameManager gm = GameManager.Instance;
            if (gm != null)
            {
                gm.OnStateChanged += HandleStateChanged;
                gm.OnRunStarted += HandleRunStarted;
                gm.MenuOwnsPause = true;

                int saved = PlayerPrefs.GetInt(LastModeKey, 0);
                if (saved >= 0 && saved < Modes.Length && gm.Progress.IsModeUnlocked(Modes[saved]))
                {
                    _mode = Modes[saved];
                }

                HandleStateChanged(gm.CurrentState);
            }
        }

        private void OnDestroy()
        {
            // A duplicate destroyed in Awake must not take the real one's pause key away
            if (Instance != this) return;
            Instance = null;

            GameManager gm = GameManager.Instance;
            if (gm != null)
            {
                gm.OnStateChanged -= HandleStateChanged;
                gm.OnRunStarted -= HandleRunStarted;
                gm.MenuOwnsPause = false;
            }

            SetAchievementManager(null);
            if (_canvas != null) Destroy(_canvas.gameObject);
        }

        /// <summary>
        /// Achievements unlocked during a run are listed on its results screen.
        /// </summary>
        public void SetAchievementManager(AchievementManager achievements)
        {
            if (_achievements != null) _achievements.OnAchievementUnlocked -= HandleAchievementUnlocked;
            _achievements = achievements;
            if (_achievements != null) _achievements.OnAchievementUnlocked += HandleAchievementUnlocked;
        }

        private void HandleAchievementUnlocked(Achievement achievement)
        {
            if (achievement != null) _runAchievements.Add(achievement.Name);
        }

        private void HandleRunStarted()
        {
            _runAchievements.Clear();
        }

        #region Building

        private void Build()
        {
            UiFactory.EnsureEventSystem();
            _canvas = UiFactory.CreateCanvas("Menu Canvas", SortingOrder);

            AddScreen(Page.Title, MenuLayout.BuildTitle(), MenuLayout.TitleItems);
            AddScreen(Page.Pause, MenuLayout.BuildPause(), MenuLayout.PauseItems);
            AddScreen(Page.GameOver, MenuLayout.BuildGameOver(), MenuLayout.OverItems);
            AddScreen(Page.Settings, MenuLayout.BuildSettings(), MenuLayout.SettingsItems);

            _views[Page.Title].SetText(MenuLayout.TitleVersion, "v" + Constants.Version.Number);

#if UNITY_WEBGL && !UNITY_EDITOR
            // A browser tab has nothing to quit to
            _views[Page.Title].SetActive(MenuLayout.TitleQuit, false);
            _items[Page.Title].Remove(MenuLayout.TitleQuit);
#endif
        }

        private void AddScreen(Page screen, UiScreen layout, string[] items)
        {
            UiView view = UiFactory.Build(layout, _canvas.transform);
            _views[screen] = view;
            _groups[screen] = view.Root.gameObject.AddComponent<CanvasGroup>();
            _items[screen] = new List<string>(items);

            for (int i = 0; i < items.Length; i++)
            {
                string id = items[i];
                UiClickable clickable = view.Clickable(id);
                if (clickable == null) continue;

                clickable.Hovered = () => HoverItem(screen, id);
                clickable.Clicked = () => ClickItem(screen, id);
            }

            view.Root.gameObject.SetActive(false);
        }

        #endregion

        #region Screens

        private void HandleStateChanged(GameState state)
        {
            switch (state)
            {
                case GameState.MainMenu:
                    Show(Page.Title);
                    break;
                case GameState.Paused:
                    Show(Page.Pause);
                    break;
                case GameState.GameOver:
                    Show(Page.GameOver);
                    break;
                default:
                    Show(Page.None);
                    break;
            }
        }

        private void Show(Page screen, string selectedItem = null)
        {
            // Leaving settings is the moment its changes are worth a disk write
            if (_screen == Page.Settings && screen != Page.Settings) GameSettings.Save();

            foreach (KeyValuePair<Page, UiView> pair in _views)
            {
                bool active = pair.Key == screen;
                if (pair.Value.Root.gameObject.activeSelf != active)
                {
                    pair.Value.Root.gameObject.SetActive(active);
                }
            }

            _screen = screen;
            _selected = 0;
            _repeatDirection = 0;
            _requireRelease = true;
            _hintFlash = 0f;
            if (screen == Page.None) return;

            if (selectedItem != null) _selected = Mathf.Max(0, _items[screen].IndexOf(selectedItem));

            _fadeDuration = screen == Page.GameOver ? GameOverFadeTime : FadeTime;
            _groups[screen].alpha = 0f;
            _inputLockedUntil = screen == Page.GameOver ? Time.unscaledTime + GameOverInputDelay : 0f;

            switch (screen)
            {
                case Page.Title:
                    RefreshTitle();
                    break;
                case Page.Pause:
                    RefreshPause();
                    break;
                case Page.GameOver:
                    RefreshGameOver();
                    break;
                case Page.Settings:
                    RefreshSettings();
                    break;
            }

            RefreshSelection();
        }

        private void RefreshSelection()
        {
            if (_screen == Page.None) return;

            UiView view = _views[_screen];
            List<string> items = _items[_screen];
            _selected = Mathf.Clamp(_selected, 0, Mathf.Max(0, items.Count - 1));

            for (int i = 0; i < items.Count; i++)
            {
                view.SetColor(items[i], UiFactory.ToColor(i == _selected ? UiColors.ButtonSelected : UiColors.Button));
            }

            // The line under the settings rows describes the row the cursor is on, and a flash of
            // it was about the row the cursor was on before
            if (_screen == Page.Settings)
            {
                _hintFlash = 0f;
                RefreshSettingsHint();
            }
        }

        private void RefreshTitle()
        {
            GameManager gm = GameManager.Instance;
            if (gm == null) return;

            UiView view = _views[Page.Title];
            PlayerProgress progress = gm.Progress;

            _builder.Length = 0;
            _builder.Append(UiText.Km(progress.BestDistance)).Append('\n');
            _builder.Append(UiText.Number(progress.BestTrickScore)).Append('\n');
            _builder.Append('x').Append(progress.BestCombo).Append('\n');
            _builder.Append(progress.TotalRuns).Append('\n');
            _builder.Append(UiText.Tenths(progress.TotalDistance)).Append(" km\n");
            _builder.Append(UiText.Number(progress.TotalCoins)).Append('\n');
            AppendAchievementCount(_builder);
            view.SetText(MenuLayout.TitleRecordValues, _builder.ToString());

            view.SetText(MenuLayout.TitleNextUnlock, progress.TryGetNextUnlock(out DistanceUnlock next)
                ? "NEXT UNLOCK: " + next.Description + " at " + UiText.Whole(next.DistanceKm) + " km"
                : "Everything unlocked. The mountain is yours.");

            RefreshBoard(view);
            RefreshMode();
        }

        private void AppendAchievementCount(StringBuilder builder)
        {
            if (_achievements == null)
            {
                builder.Append('-');
                return;
            }

            int unlocked = 0;
            int total = 0;
            foreach (Achievement achievement in _achievements.GetAllAchievements())
            {
                // Hidden ones only count once found
                if (achievement.Type == AchievementType.Hidden && !achievement.IsUnlocked) continue;
                total++;
                if (achievement.IsUnlocked) unlocked++;
            }
            builder.Append(unlocked).Append(" / ").Append(total);
        }

        private void RefreshBoard(UiView view)
        {
            LeaderboardManager board = LeaderboardManager.Instance;
            List<LeaderboardEntry> entries = board != null ? board.GetTopEntries(LeaderboardType.Distance, BoardEntries) : null;

            if (entries == null || entries.Count == 0)
            {
                view.SetText(MenuLayout.TitleBoardRuns, "No runs yet.\nDrop in!");
                view.SetText(MenuLayout.TitleBoardModes, string.Empty);
                return;
            }

            _builder.Length = 0;
            var modes = new StringBuilder(64);
            for (int i = 0; i < entries.Count; i++)
            {
                if (i > 0)
                {
                    _builder.Append('\n');
                    modes.Append('\n');
                }
                _builder.Append(i + 1).Append(".  ").Append(UiText.Km(entries[i].Score));
                modes.Append(entries[i].GameMode.ToString());
            }
            view.SetText(MenuLayout.TitleBoardRuns, _builder.ToString());
            view.SetText(MenuLayout.TitleBoardModes, modes.ToString());
        }

        private void RefreshMode()
        {
            GameManager gm = GameManager.Instance;
            if (gm == null) return;

            UiView view = _views[Page.Title];
            bool unlocked = gm.Progress.IsModeUnlocked(_mode);
            string name = _mode.ToString().ToUpperInvariant();

            view.SetText(MenuLayout.TitleMode, unlocked ? "<  " + name + "  >" : "<  " + name + "  (LOCKED)  >");
            view.SetText(MenuLayout.TitleModeHint, ModeDescription(_mode, gm.Progress, unlocked));
            view.SetTextColor(MenuLayout.TitleModeHint, UiFactory.ToColor(unlocked ? UiColors.Dim : UiColors.Warning));
        }

        private static string ModeDescription(GameMode mode, PlayerProgress progress, bool unlocked)
        {
            if (!unlocked)
            {
                return mode + " Mode unlocks at " + UiText.Whole(PlayerProgress.ModeUnlockDistance(mode))
                    + " km (your best: " + UiText.Km(progress.BestDistance) + ")";
            }

            return mode switch
            {
                GameMode.Avalanche => "Boulders roll down from behind. Watch the warnings and get out of their line.",
                GameMode.Storm => "A blizzard: you can barely see, and gusts shove you sideways.",
                _ => "The mountain, the tricks, and something that wants to catch you."
            };
        }

        private void RefreshPause()
        {
            GameManager gm = GameManager.Instance;
            if (gm == null) return;

            RunStats run = gm.CurrentRun;
            _views[Page.Pause].SetText(MenuLayout.PauseStats,
                UiText.Km(run.Distance) + "      " + UiText.Number(run.TrickScore) + " trick score      " + gm.CurrentMode);
        }

        private void RefreshGameOver()
        {
            GameManager gm = GameManager.Instance;
            if (gm == null) return;

            UiView view = _views[Page.GameOver];
            RunStats run = gm.CurrentRun;
            RunResult result = gm.LastRunResult ?? new RunResult();
            bool caught = gm.LastEndReason == RunEndReason.Caught;

            view.SetText(MenuLayout.OverTitle, caught ? "SQUATCHED!" : "RUN OVER");
            view.SetText(MenuLayout.OverSubtitle, caught
                ? "It caught you " + UiText.Km(run.Distance) + " down the mountain."
                : "You called it at " + UiText.Km(run.Distance) + ".");

            _builder.Length = 0;
            _builder.Append(UiText.Km(run.Distance)).Append('\n');
            _builder.Append(UiText.Number(run.TrickScore)).Append('\n');
            _builder.Append(run.TrickCount).Append('\n');
            _builder.Append('x').Append(run.MaxCombo).Append('\n');
            _builder.Append(UiText.Whole(run.MaxSpeed)).Append(" km/h\n");
            _builder.Append(run.CoinsCollected);
            if (run.CoinBonusActive)
            {
                // The coin bonus is already in the trick score it doubled; say that it applied
                _builder.Append(" (").Append(UiText.Times(run.CoinTrickMultiplier)).Append(" tricks)");
            }
            _builder.Append('\n');
            _builder.Append(UiText.Clock(run.RunTime)).Append('\n');
            AppendScoreBonuses(_builder, run);
            _builder.Append('\n');

            // Distance x (1 + tricks / 10,000) x the bonuses: small numbers, so keep a decimal
            _builder.Append(UiText.Tenths(run.CalculateTotalScore()));
            view.SetText(MenuLayout.OverValues, _builder.ToString());

            string badge = result.NewBestDistance ? "NEW BEST DISTANCE!"
                : (result.NewBestTrickScore ? "NEW BEST TRICK SCORE!" : "RUN REPORT");
            view.SetText(MenuLayout.OverBadge, badge);
            view.SetTextColor(MenuLayout.OverBadge,
                UiFactory.ToColor(result.NewBestDistance || result.NewBestTrickScore ? UiColors.Gold : UiColors.Ice));

            _builder.Length = 0;
            if (result.NewBestDistance)
            {
                if (result.PreviousBestDistance > 0f)
                {
                    _builder.Append("Previous best: ").Append(UiText.Km(result.PreviousBestDistance)).Append('\n');
                }
            }
            else
            {
                _builder.Append("Best: ").Append(UiText.Km(gm.Progress.BestDistance)).Append('\n');
            }
            if (result.NewBestTrickScore && result.NewBestDistance)
            {
                _builder.Append("New best trick score too\n");
            }

            int rank = FindRank(run.Distance);
            if (rank > 0) _builder.Append("Leaderboard rank #").Append(rank).Append('\n');

            for (int i = 0; i < result.Unlocks.Count; i++)
            {
                _builder.Append("\nUnlocked: ").Append(result.Unlocks[i]);
            }
            // The panel has room for a handful of lines; summarise the rest
            const int shownAchievements = 4;
            for (int i = 0; i < _runAchievements.Count && i < shownAchievements; i++)
            {
                _builder.Append("\nAchievement: ").Append(_runAchievements[i]);
            }
            if (_runAchievements.Count > shownAchievements)
            {
                _builder.Append("\n...and ").Append(_runAchievements.Count - shownAchievements).Append(" more");
            }
            if (result.Unlocks.Count == 0 && _runAchievements.Count == 0
                && gm.Progress.TryGetNextUnlock(out DistanceUnlock next))
            {
                _builder.Append("\nNext unlock at ").Append(UiText.Whole(next.DistanceKm)).Append(" km:\n").Append(next.Description);
            }
            view.SetText(MenuLayout.OverNews, _builder.ToString());
        }

        /// <summary>
        /// The multipliers the total score was given: "x1.3 streak  x1.5 speed", or "none".
        /// </summary>
        private static void AppendScoreBonuses(StringBuilder builder, RunStats run)
        {
            float streak = run.StreakMultiplier;
            float speed = run.SpeedMultiplier;
            bool hasStreak = streak > 1f;
            bool hasSpeed = speed > 1f;

            if (hasStreak) builder.Append(UiText.Times(streak)).Append(" streak");
            if (hasStreak && hasSpeed) builder.Append("  ");
            if (hasSpeed) builder.Append(UiText.Times(speed)).Append(" speed");
            if (!hasStreak && !hasSpeed) builder.Append("none");
        }

        /// <summary>Where this run's distance sits on the local board, or 0 when it is not on it.</summary>
        private static int FindRank(float distance)
        {
            LeaderboardManager board = LeaderboardManager.Instance;
            if (board == null || distance <= 0f) return 0;

            List<LeaderboardEntry> entries = board.GetTopEntries(LeaderboardType.Distance, 100);
            for (int i = 0; i < entries.Count; i++)
            {
                if (Mathf.Abs(entries[i].Score - distance) < 0.0005f) return i + 1;
            }
            return 0;
        }

        private void RefreshSettings()
        {
            UiView view = _views[Page.Settings];

            SetSlider(view, MenuLayout.SetMaster, GameSettings.MasterVolume, UiText.Percent(GameSettings.MasterVolume));
            SetSlider(view, MenuLayout.SetMusic, GameSettings.MusicVolume, UiText.Percent(GameSettings.MusicVolume));
            SetSlider(view, MenuLayout.SetSfx, GameSettings.SfxVolume, UiText.Percent(GameSettings.SfxVolume));

            float look = GameSettings.LookSensitivity;
            float lookFill = Mathf.InverseLerp(GameSettings.MinLookSensitivity, GameSettings.MaxLookSensitivity, look);
            SetSlider(view, MenuLayout.SetLook, lookFill, UiText.Tenths(look) + "x");

            view.SetText(MenuLayout.SetHaptics + MenuLayout.ValueSuffix, GameSettings.Haptics ? "ON" : "OFF");

            // What is worn, which is the saved choice only while that is unlocked
            float best = BestDistance();
            SkinDefinition skin = Cosmetics.Skin(Cosmetics.Resolve(GameSettings.SasquatchSkin, best));
            view.SetText(MenuLayout.SetSkin + MenuLayout.ValueSuffix,
                ChoiceLabel(skin.Name, Cosmetics.UnlockedCount(Cosmetics.Skins, best) > 1));

            TrailDefinition trail = Cosmetics.Trail(Cosmetics.Resolve(GameSettings.BoardTrail, best));
            view.SetText(MenuLayout.SetTrail + MenuLayout.ValueSuffix,
                ChoiceLabel(trail.Name, Cosmetics.UnlockedCount(Cosmetics.Trails, best) > 1));

            RefreshSettingsHint();
        }

        /// <summary>A choice row's value: arrows either side only when there is something to step to.</summary>
        private static string ChoiceLabel(string name, bool canChange)
        {
            string upper = name.ToUpperInvariant();
            return canChange ? "<  " + upper + "  >" : upper;
        }

        private static float BestDistance()
        {
            GameManager gm = GameManager.Instance;
            return gm != null ? gm.Progress.BestDistance : 0f;
        }

        /// <summary>
        /// Under the settings rows: for the skin and trail rows, how many are unlocked and where
        /// the next one is. Locked ones are skipped when stepping, so this is where they show.
        /// </summary>
        private void RefreshSettingsHint()
        {
            UiView view = _views[Page.Settings];
            float best = BestDistance();

            string hint = string.Empty;
            switch (_screen == Page.Settings ? CurrentItem() : null)
            {
                case MenuLayout.SetSkin:
                    hint = UnlockHint("skins", Cosmetics.Skins, 0, best);
                    break;
                case MenuLayout.SetTrail:
                    // "None" is not a trail to unlock
                    hint = UnlockHint("trails", Cosmetics.Trails, 1, best);
                    break;
            }

            view.SetText(MenuLayout.SetHint, hint);
            view.SetTextColor(MenuLayout.SetHint, UiFactory.ToColor(_hintFlash > 0f ? UiColors.Warning : UiColors.Dim));
        }

        private static string UnlockHint(string plural, CosmeticDefinition[] items, int notCounted, float best)
        {
            int total = items.Length - notCounted;
            int unlocked = Cosmetics.UnlockedCount(items, best) - notCounted;
            float nextKm = Cosmetics.NextUnlockKm(items, best);

            if (nextKm <= 0f) return "All " + total + " " + plural + " unlocked";

            return unlocked + " of " + total + " " + plural + " unlocked. Next at " + UiText.Whole(nextKm)
                + " km (your best: " + UiText.Km(best) + ")";
        }

        private static void SetSlider(UiView view, string id, float fill, string label)
        {
            view.SetFill(id + MenuLayout.BarSuffix, fill);
            view.SetText(id + MenuLayout.ValueSuffix, label);
        }

        #endregion

        #region Input

        private void Update()
        {
            GameManager gm = GameManager.Instance;
            if (gm == null) return;

            float now = Time.unscaledTime;
            float dt = Time.unscaledDeltaTime;

            if (_screen != Page.None)
            {
                CanvasGroup group = _groups[_screen];
                if (group.alpha < 1f)
                {
                    group.alpha = Mathf.MoveTowards(group.alpha, 1f, dt / Mathf.Max(0.01f, _fadeDuration));
                }
            }

            if (_hintFlash > 0f)
            {
                _hintFlash -= dt;
                if (_hintFlash <= 0f)
                {
                    if (_screen == Page.Title) RefreshMode();
                    else if (_screen == Page.Settings) RefreshSettingsHint();
                }
            }

            Keyboard keyboard = Keyboard.current;
            Gamepad gamepad = Gamepad.current;

            // The pause key works without any screen up
            // P as well as Esc: while the pointer is locked a browser keeps the first Esc for
            // itself (it releases the pointer), so on the web Esc alone takes two presses
            bool pausePressed = (keyboard != null && (keyboard.escapeKey.wasPressedThisFrame || keyboard.pKey.wasPressedThisFrame))
                || (gamepad != null && gamepad.startButton.wasPressedThisFrame);

            if (_screen == Page.None)
            {
                if (pausePressed && gm.CurrentState == GameState.Playing)
                {
                    gm.PauseGame();
                    PlayUi(SoundId.UiPause);
                }
                return;
            }

            if (now < _inputLockedUntil) return;

            bool back = pausePressed || (gamepad != null && gamepad.buttonEast.wasPressedThisFrame);
            if (back)
            {
                Back();
                return;
            }

            bool up = (keyboard != null && (keyboard.wKey.wasPressedThisFrame || keyboard.upArrowKey.wasPressedThisFrame))
                || (gamepad != null && (gamepad.dpad.up.wasPressedThisFrame || gamepad.leftStick.up.wasPressedThisFrame));
            bool down = (keyboard != null && (keyboard.sKey.wasPressedThisFrame || keyboard.downArrowKey.wasPressedThisFrame))
                || (gamepad != null && (gamepad.dpad.down.wasPressedThisFrame || gamepad.leftStick.down.wasPressedThisFrame));
            bool leftHeld = (keyboard != null && (keyboard.aKey.isPressed || keyboard.leftArrowKey.isPressed))
                || (gamepad != null && (gamepad.dpad.left.isPressed || gamepad.leftStick.left.isPressed));
            bool rightHeld = (keyboard != null && (keyboard.dKey.isPressed || keyboard.rightArrowKey.isPressed))
                || (gamepad != null && (gamepad.dpad.right.isPressed || gamepad.leftStick.right.isPressed));
            bool confirm = (keyboard != null && (keyboard.enterKey.wasPressedThisFrame || keyboard.spaceKey.wasPressedThisFrame))
                || (gamepad != null && gamepad.buttonSouth.wasPressedThisFrame);

            int horizontal = HorizontalStep(leftHeld, rightHeld, now);
            if (_screen == Page.GameOver)
            {
                // Its two buttons sit side by side, so any direction steps between them. No key
                // repeat here: the rider was probably still steering when they were caught.
                bool step = up || down
                    || (keyboard != null && (keyboard.aKey.wasPressedThisFrame || keyboard.dKey.wasPressedThisFrame
                        || keyboard.leftArrowKey.wasPressedThisFrame || keyboard.rightArrowKey.wasPressedThisFrame))
                    || (gamepad != null && (gamepad.dpad.left.wasPressedThisFrame || gamepad.dpad.right.wasPressedThisFrame
                        || gamepad.leftStick.left.wasPressedThisFrame || gamepad.leftStick.right.wasPressedThisFrame));
                if (step) MoveSelection(1);

                if (keyboard != null && keyboard.rKey.wasPressedThisFrame)
                {
                    Activate(MenuLayout.OverAgain);
                    return;
                }
                if (keyboard != null && keyboard.mKey.wasPressedThisFrame)
                {
                    Activate(MenuLayout.OverMenu);
                    return;
                }
            }
            else
            {
                if (up) MoveSelection(-1);
                else if (down) MoveSelection(1);
                if (horizontal != 0) Adjust(CurrentItem(), horizontal, false, _stepIsRepeat);
            }

            if (confirm) Activate(CurrentItem());
        }

        /// <summary>
        /// -1, 0 or +1: one step when left/right is first pressed, then repeating while held.
        /// </summary>
        private int HorizontalStep(bool leftHeld, bool rightHeld, float now)
        {
            int direction = leftHeld == rightHeld ? 0 : (leftHeld ? -1 : 1);
            if (direction == 0)
            {
                _repeatDirection = 0;
                _requireRelease = false;
                return 0;
            }

            if (_requireRelease) return 0;

            if (direction != _repeatDirection)
            {
                _repeatDirection = direction;
                _repeatAt = now + RepeatDelay;
                _stepIsRepeat = false;
                return direction;
            }

            if (now >= _repeatAt)
            {
                _repeatAt = now + RepeatInterval;
                _stepIsRepeat = true;
                return direction;
            }

            return 0;
        }

        private string CurrentItem()
        {
            List<string> items = _items[_screen];
            return items.Count > 0 ? items[Mathf.Clamp(_selected, 0, items.Count - 1)] : null;
        }

        private void MoveSelection(int step)
        {
            List<string> items = _items[_screen];
            if (items.Count == 0) return;

            _selected = (_selected + step + items.Count) % items.Count;
            RefreshSelection();
            PlayUi(SoundId.UiMove);
        }

        private void HoverItem(Page screen, string id)
        {
            if (screen != _screen) return;

            int index = _items[screen].IndexOf(id);
            if (index < 0 || index == _selected) return;

            _selected = index;
            RefreshSelection();
            PlayUi(SoundId.UiMove);
        }

        private void ClickItem(Page screen, string id)
        {
            if (screen != _screen || Time.unscaledTime < _inputLockedUntil) return;

            int index = _items[screen].IndexOf(id);
            if (index < 0) return;

            _selected = index;
            RefreshSelection();
            Activate(id);
        }

        private void Back()
        {
            GameManager gm = GameManager.Instance;

            switch (_screen)
            {
                case Page.Settings:
                    PlayUi(SoundId.UiBack);
                    LeaveSettings();
                    break;
                case Page.Pause:
                    PlayUi(SoundId.UiPause);
                    gm.ResumeGame();
                    break;
                case Page.GameOver:
                    PlayUi(SoundId.UiBack);
                    gm.ReturnToMenu();
                    break;
            }
        }

        private void Activate(string id)
        {
            if (string.IsNullOrEmpty(id)) return;
            GameManager gm = GameManager.Instance;
            if (gm == null) return;

            switch (id)
            {
                case MenuLayout.TitlePlay:
                    StartSelectedMode(gm);
                    break;
                case MenuLayout.TitleMode:
                    Adjust(id, 1);
                    break;
                case MenuLayout.TitleSettings:
                case MenuLayout.PauseSettings:
                    PlayUi(SoundId.UiSelect);
                    _settingsReturn = _screen;
                    Show(Page.Settings);
                    break;
                case MenuLayout.TitleQuit:
                    PlayUi(SoundId.UiBack);
                    Quit();
                    break;

                case MenuLayout.PauseResume:
                    PlayUi(SoundId.UiPause);
                    gm.ResumeGame();
                    break;
                case MenuLayout.PauseRestart:
                    PlayUi(SoundId.UiSelect);
                    gm.StartRun(gm.CurrentMode);
                    break;
                case MenuLayout.PauseEnd:
                    PlayUi(SoundId.UiSelect);
                    gm.EndRun(RunEndReason.Quit);
                    break;

                case MenuLayout.OverAgain:
                    PlayUi(SoundId.UiSelect);
                    gm.StartRun(gm.CurrentMode);
                    break;
                case MenuLayout.OverMenu:
                    PlayUi(SoundId.UiBack);
                    gm.ReturnToMenu();
                    break;

                case MenuLayout.SetBack:
                    PlayUi(SoundId.UiBack);
                    LeaveSettings();
                    break;
                default:
                    // A settings row: confirming nudges it up, wrapping at the top
                    Adjust(id, 1, true);
                    break;
            }
        }

        /// <summary>Back to the screen that opened settings, with the cursor on its SETTINGS row.</summary>
        private void LeaveSettings()
        {
            Show(_settingsReturn, _settingsReturn == Page.Pause ? MenuLayout.PauseSettings : MenuLayout.TitleSettings);
        }

        private void StartSelectedMode(GameManager gm)
        {
            if (!gm.Progress.IsModeUnlocked(_mode))
            {
                // Point at the reason instead of silently doing nothing
                PlayUi(SoundId.UiBack);
                _hintFlash = 1.2f;
                _views[Page.Title].SetTextColor(MenuLayout.TitleModeHint, UiFactory.ToColor(UiColors.Danger));
                return;
            }

            PlayerPrefs.SetInt(LastModeKey, System.Array.IndexOf(Modes, _mode));
            gm.StartRun(_mode);
        }

        /// <summary>
        /// Change the value of the row under the cursor: the mode on the title, a slider, toggle
        /// or choice (skin, trail) in settings.
        /// </summary>
        private void Adjust(string id, int direction, bool wrap = false, bool repeat = false)
        {
            if (string.IsNullOrEmpty(id) || direction == 0) return;

            switch (id)
            {
                case MenuLayout.TitleMode:
                    // A choice, not a slider: holding the key must not spin through it
                    if (repeat) break;
                    int index = System.Array.IndexOf(Modes, _mode);
                    _mode = Modes[(index + direction + Modes.Length) % Modes.Length];
                    _hintFlash = 0f;
                    RefreshMode();
                    PlayUi(SoundId.UiMove);
                    break;

                case MenuLayout.SetMaster:
                {
                    float next = Step(GameSettings.MasterVolume, direction * VolumeStep, 0f, 1f, wrap);
                    if (Mathf.Approximately(next, GameSettings.MasterVolume)) break;
                    GameSettings.MasterVolume = next;
                    AfterSettingChanged();
                    break;
                }
                case MenuLayout.SetMusic:
                {
                    float next = Step(GameSettings.MusicVolume, direction * VolumeStep, 0f, 1f, wrap);
                    if (Mathf.Approximately(next, GameSettings.MusicVolume)) break;
                    GameSettings.MusicVolume = next;
                    AfterSettingChanged();
                    break;
                }
                case MenuLayout.SetSfx:
                {
                    float next = Step(GameSettings.SfxVolume, direction * VolumeStep, 0f, 1f, wrap);
                    if (Mathf.Approximately(next, GameSettings.SfxVolume)) break;
                    GameSettings.SfxVolume = next;
                    AfterSettingChanged();
                    break;
                }
                case MenuLayout.SetLook:
                {
                    float next = Step(GameSettings.LookSensitivity, direction * LookStep,
                        GameSettings.MinLookSensitivity, GameSettings.MaxLookSensitivity, wrap);
                    if (Mathf.Approximately(next, GameSettings.LookSensitivity)) break;
                    GameSettings.LookSensitivity = next;
                    AfterSettingChanged();
                    break;
                }
                case MenuLayout.SetHaptics:
                    if (repeat) break;
                    GameSettings.Haptics = !GameSettings.Haptics;
                    AfterSettingChanged();
                    break;

                case MenuLayout.SetSkin:
                {
                    // A choice, like the mode row: holding the key must not spin through it
                    if (repeat) break;
                    float best = BestDistance();
                    SasquatchSkinType current = Cosmetics.Resolve(GameSettings.SasquatchSkin, best);
                    SasquatchSkinType next = Cosmetics.Next(current, direction, best);
                    if (next == current)
                    {
                        NothingElseUnlocked();
                        break;
                    }
                    GameSettings.SasquatchSkin = next;
                    AfterSettingChanged();
                    break;
                }
                case MenuLayout.SetTrail:
                {
                    if (repeat) break;
                    float best = BestDistance();
                    BoardTrailType current = Cosmetics.Resolve(GameSettings.BoardTrail, best);
                    BoardTrailType next = Cosmetics.Next(current, direction, best);
                    if (next == current)
                    {
                        NothingElseUnlocked();
                        break;
                    }
                    GameSettings.BoardTrail = next;
                    AfterSettingChanged();
                    break;
                }
            }
        }

        /// <summary>
        /// A skin or trail row with only one thing unlocked: point at the line that says when the
        /// next one comes instead of silently doing nothing.
        /// </summary>
        private void NothingElseUnlocked()
        {
            PlayUi(SoundId.UiBack);
            _hintFlash = 1.2f;
            RefreshSettingsHint();
        }

        private static float Step(float value, float delta, float min, float max, bool wrap)
        {
            float next = value + delta;
            if (wrap && next > max + 0.001f) return min;
            return Mathf.Clamp(Mathf.Round(next * 100f) / 100f, min, max);
        }

        private void AfterSettingChanged()
        {
            if (_screen == Page.Settings) RefreshSettings();
            PlayUi(SoundId.UiMove);
        }

        private static void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        /// <summary>
        /// Menu sounds are rendered on first use and are played just before the action they
        /// belong to. If one ever fails, RESUME must still resume: note it once and carry on.
        /// </summary>
        private void PlayUi(SoundId sound)
        {
            if (AudioManager.Instance == null) return;

            try
            {
                AudioManager.Instance.PlayUi(sound);
            }
            catch (System.Exception ex)
            {
                if (!_soundFailed) Debug.LogWarning("[GameFlowUI] A menu sound failed: " + ex.Message);
                _soundFailed = true;
            }
        }

        #endregion
    }
}
