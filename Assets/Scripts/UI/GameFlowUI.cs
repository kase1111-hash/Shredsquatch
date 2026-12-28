using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using Shredsquatch.Audio;
using Shredsquatch.Audio.Synth;
using Shredsquatch.Core;
using Shredsquatch.Lake.Curling;
using Shredsquatch.MiniGames;
using Shredsquatch.Modes;
using Shredsquatch.Progression;
using Shredsquatch.Sasquatch;
using Shredsquatch.Slalom;
using Shredsquatch.UI.Layout;
using Shredsquatch.Wildlife;
using RiderPreview = Shredsquatch.Player.RiderPreview;

namespace Shredsquatch.UI
{
    /// <summary>
    /// The screens around a run: title, pause, game over, settings, the receipt and credits of
    /// a coffee (GameFlowUI.Ending), and the rider's gear (GameFlowUI.Gear). Built in code from
    /// MenuLayout on its own canvas and driven by the game state, so the scene needs no menu
    /// objects. Works with keyboard, gamepad and mouse, and owns the pause key while it exists.
    /// The settings and gear pages show the chosen rider beside their rows (RiderPreview renders
    /// only while one of them is open).
    /// </summary>
    [DefaultExecutionOrder(100)]   // after gameplay: a key that closes a menu is not also read as a jump
    public partial class GameFlowUI : MonoBehaviour
    {
        public static GameFlowUI Instance { get; private set; }

        private enum Page
        {
            None,
            Title,
            Pause,
            GameOver,
            Settings,
            Display,
            Receipt,
            Credits,
            Gear,
            Hat,
            Clothes,
            Tint,
            Picture,
            Curling,
            Ride,
            Shop,
            Film,
            Hair,
            Goggles,
            Gloves,
            Boots,
            MiniGame,
            Catch,
            CountIn,
            Glossary,
            Card,
            SledCamp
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
        private const string LastModeKey = "LastMode";              // an index into Modes
        private const string LastDifficultyKey = "LastDifficulty";  // a Difficulty's number

        // How long a row armed by a first tap waits for the second, in real time (see Arm)
        private const float ConfirmSeconds = 3f;

        private static readonly GameMode[] Modes = { GameMode.Standard, GameMode.Avalanche, GameMode.Storm, GameMode.Ghost, GameMode.Rescue, GameMode.DogSled };

        private Canvas _canvas;
        private readonly Dictionary<Page, UiView> _views = new Dictionary<Page, UiView>();
        private readonly Dictionary<Page, CanvasGroup> _groups = new Dictionary<Page, CanvasGroup>();
        private readonly Dictionary<Page, List<string>> _items = new Dictionary<Page, List<string>>();

        private Page _screen = Page.None;
        private Page _settingsReturn = Page.Title;
        private int _selected;
        private int _overTitleFont;         // the layout's own size for the results title, before FitOverTitle
        private float _fadeDuration = FadeTime;
        private float _inputLockedUntil;
        private float _repeatAt;
        private int _repeatDirection;
        private bool _requireRelease;   // a direction held while a page opened does not count as a press
        private bool _stepIsRepeat;     // the last horizontal step came from holding the key down
        private bool _soundFailed;

        private GameMode _mode = GameMode.Standard;
        private Difficulty _difficulty = Difficulty.Normal;
        private float _hintFlash;

        private AchievementManager _achievements;
        private readonly List<string> _runAchievements = new List<string>();
        private int _runBearsTagged;
        private int _runMogulsMugged;
        private int _runEscapes;
        private int _runGiveUps;
        private int _runSlaloms;
        private int _runCleanSlaloms;

        // The results' news lines: every candidate in priority order, and the ones shown
        private readonly string[] _newsCandidates = new string[4];
        private readonly string[] _newsPicked = new string[ResultsNews.MaxNewsLines];
        private readonly StringBuilder _builder = new StringBuilder(256);

        // The rider preview: its picture, the box it is fitted into, and the preview told to render
        private RawImage _preview;
        private RectTransform _previewBox;
        private Texture _previewTexture;
        private RiderPreview _previewSource;
        private bool _previewFailed;

        /// <summary>The mode the title screen will start.</summary>
        public GameMode SelectedMode => _mode;

        /// <summary>...and how hard.</summary>
        public Difficulty SelectedDifficulty => _difficulty;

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
                gm.OnReturnedToMenu += HandleReturnedToMenu;
                gm.OnTargetScored += HandleTargetScored;
                gm.OnCoffeeSale += HandleCoffeeSale;
                gm.OnBikeShop += HandleBikeShop;
                gm.OnSledCamp += HandleSledCamp;
                gm.OnRunKept += HandleRunKept;
                gm.OnRunContinued += HandleRunContinued;
                gm.OnProgressReplaced += HandleProgressReplaced;
                gm.MenuOwnsPause = true;

                int saved = PlayerPrefs.GetInt(LastModeKey, 0);
                if (saved >= 0 && saved < Modes.Length && gm.Progress.IsModeUnlocked(Modes[saved]))
                {
                    _mode = Modes[saved];
                }
                _difficulty = Difficulties.ResolveListed(PlayerPrefs.GetInt(LastDifficultyKey, 0), gm.Progress);

                HandleStateChanged(gm.CurrentState);
            }

            // A bear tagged on the run is named on its results, and so are the Sasquatches shaken
            // off and the slaloms ridden
            WildlifeEvents.Happened += HandleWildlife;
            ChaseEvents.Happened += HandleChase;
            SlalomEvents.OnNews += HandleSlalom;

            // The on-screen pause button, and the footers' words for the controls in use
            ControlScheme.PauseRequested += HandlePauseRequested;
            ControlScheme.Changed += HandleSchemeChanged;
            GearSettings.Changed += HandleGearChanged;
            RefreshControlHints();

            // Asked once and kept, so the pages cannot flip between versions as the player
            // switches controls; LateUpdate lays them out for a phone if this is one
            _coarsePointer = WebPage.TouchFirst;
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
                gm.OnReturnedToMenu -= HandleReturnedToMenu;
                gm.OnTargetScored -= HandleTargetScored;
                gm.OnCoffeeSale -= HandleCoffeeSale;
                gm.OnBikeShop -= HandleBikeShop;
                gm.OnSledCamp -= HandleSledCamp;
                gm.OnRunKept -= HandleRunKept;
                gm.OnRunContinued -= HandleRunContinued;
                gm.OnProgressReplaced -= HandleProgressReplaced;
                gm.MenuOwnsPause = false;
            }

            WildlifeEvents.Happened -= HandleWildlife;
            ChaseEvents.Happened -= HandleChase;
            SlalomEvents.OnNews -= HandleSlalom;
            ControlScheme.PauseRequested -= HandlePauseRequested;
            ControlScheme.Changed -= HandleSchemeChanged;
            GearSettings.Changed -= HandleGearChanged;

            SetAchievementManager(null);
            LetTouchGo();
            SetPreviewActive(false);
            DestroyGearPages();
            CloseCast();
            DropCardPicture();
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
            ClearRunNews();
        }

        private void HandleReturnedToMenu()
        {
            // The film comes between a run and its results, which have its news to tell yet
            if (GameManager.Instance != null && GameManager.Instance.CurrentState == GameState.Film) return;
            ClearRunNews();
        }

        private void ClearRunNews()
        {
            _runBearsTagged = 0;
            _runMogulsMugged = 0;
            _runEscapes = 0;
            _runGiveUps = 0;
            _runSlaloms = 0;
            _runCleanSlaloms = 0;
        }

        private void HandleChase(ChaseNews news)
        {
            if (news.Moment == ChaseMoment.Escaped) _runEscapes = news.Escapes;
            else if (news.Moment == ChaseMoment.GaveUp) _runGiveUps = news.GiveUps;
        }

        private void HandleSlalom(SlalomNews news)
        {
            if (news.Moment != SlalomMoment.Finished) return;
            _runSlaloms++;
            if (news.Clean) _runCleanSlaloms++;
        }

        private void HandleTargetScored(TargetScore score)
        {
            if (score.Kind == ScoreTargetKind.Mogul) _runMogulsMugged++;
        }

        private void HandleWildlife(WildlifeNews news)
        {
            if (news.Moment == WildlifeMoment.BearTagged) _runBearsTagged++;
        }

        /// <summary>A menu page is up (title, pause, results or settings), over the game or not. The count before a ride goes on is none.</summary>
        public bool IsMenuUp => _screen != Page.None && !IsCountingIn;

        #region Building

        private void Build()
        {
            UiFactory.EnsureEventSystem();
            _canvas = UiFactory.CreateCanvas("Menu Canvas", SortingOrder);

            // Laid out for the screen's shape now, in the standard versions until Start knows
            // whether this is a phone; LateUpdate follows both from then on
            _format = UiFormats.ForScreen(Screen.width, Screen.height);
            _phone = false;
            AddScreen(Page.Title, PageLayout(Page.Title, _format, _phone), MenuLayout.TitleItemsCutOff);
            _items[Page.Title].Remove(MenuLayout.TitleContinue);    // until there is a run to ride on (PlaceContinueRow)
            _views[Page.Title].Clickable(MenuLayout.TitleEncore).Hovered = () => HoverItem(Page.Title, MenuLayout.TitleEncore);
            _views[Page.Title].Clickable(MenuLayout.TitleEncore).Clicked = () => ClickItem(Page.Title, MenuLayout.TitleEncore);
            AddScreen(Page.Pause, PageLayout(Page.Pause, _format, _phone), MenuLayout.PauseItems);
            AddScreen(Page.GameOver, PageLayout(Page.GameOver, _format, _phone), MenuLayout.OverItems);
            AddScreen(Page.Settings, PageLayout(Page.Settings, _format, _phone), MenuLayout.SettingsItems);
            AddScreen(Page.Display, PageLayout(Page.Display, _format, _phone), MenuLayout.DisplayItems);
            AddScreen(Page.Receipt, PageLayout(Page.Receipt, _format, _phone), MenuLayout.ReceiptItems);
            AddScreen(Page.Credits, PageLayout(Page.Credits, _format, _phone), MenuLayout.CreditsItems);
            AddScreen(Page.Gear, PageLayout(Page.Gear, _format, _phone), MenuLayout.GearItems);
            AddScreen(Page.Hat, PageLayout(Page.Hat, _format, _phone), MenuLayout.HatItems);
            AddScreen(Page.Clothes, PageLayout(Page.Clothes, _format, _phone), MenuLayout.ClothesItems);
            AddScreen(Page.Tint, PageLayout(Page.Tint, _format, _phone), MenuLayout.TintItems);
            AddScreen(Page.Picture, PageLayout(Page.Picture, _format, _phone), MenuLayout.PictureItems);
            AddScreen(Page.Curling, PageLayout(Page.Curling, _format, _phone), MenuLayout.CurlItems);
            AddScreen(Page.Ride, PageLayout(Page.Ride, _format, _phone), MenuLayout.RideItems);
            AddScreen(Page.Shop, PageLayout(Page.Shop, _format, _phone), MenuLayout.ShopItems);
            AddScreen(Page.Film, PageLayout(Page.Film, _format, _phone), MenuLayout.FilmItems);
            AddScreen(Page.MiniGame, PageLayout(Page.MiniGame, _format, _phone), MenuLayout.MiniItems);
            AddScreen(Page.Hair, PageLayout(Page.Hair, _format, _phone), MenuLayout.HairItems);
            AddScreen(Page.Goggles, PageLayout(Page.Goggles, _format, _phone), MenuLayout.GoggleItems);
            AddScreen(Page.Gloves, PageLayout(Page.Gloves, _format, _phone), MenuLayout.GloveItems);
            AddScreen(Page.Boots, PageLayout(Page.Boots, _format, _phone), MenuLayout.BootsItems);
            AddScreen(Page.Catch, PageLayout(Page.Catch, _format, _phone), MenuLayout.CatchItems);
            AddScreen(Page.CountIn, PageLayout(Page.CountIn, _format, _phone), MenuLayout.CountInItems);
            AddScreen(Page.SledCamp, PageLayout(Page.SledCamp, _format, _phone), MenuLayout.CampItems);
            PlaceEndingPages();

            KeepOverTitleSize();
            _views[Page.Title].SetText(MenuLayout.TitleVersion, "v" + Constants.Version.Number);
            TitlePicture.Over(_views[Page.Title].Label(LogoNode));
            BuildPreview(_views[Page.Settings]);
            BuildGearPages();
            BuildCurlingPage();
            BuildMiniGamePage();
            BuildFilmPage();

#if UNITY_WEBGL && !UNITY_EDITOR
            // A browser tab has nothing to quit to (PageLayout gives its half of the row to the ride)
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

        /// <summary>
        /// The rider preview's picture: a RawImage centred in the preview box, sized to the
        /// texture when one arrives. Off until then (with no texture it would be a white box).
        /// </summary>
        private void BuildPreview(UiView view)
        {
            _previewBox = view.Rect(MenuLayout.SetPreview);
            if (_previewBox == null) return;

            var go = new GameObject("Picture", typeof(RectTransform));
            go.layer = _previewBox.gameObject.layer;
            var rect = (RectTransform)go.transform;
            rect.SetParent(_previewBox, false);
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = Vector2.zero;
            rect.sizeDelta = _previewBox.rect.size;

            _preview = go.AddComponent<RawImage>();
            _preview.raycastTarget = false;
            _preview.enabled = false;
        }

        #endregion

        #region Screen shape

        // The shape the pages are laid out for (UiFormat.Tall for a phone held upright), and
        // whether in their versions for a phone's small screen
        private UiFormat _format;
        private bool _phone;

        // Whether the browser's main pointer is a finger (WebPage.TouchFirst), read once in Start.
        // With the screen's size it makes the phone choice (UiFormats.IsPhone). Never true
        // outside a web build, so the Editor, the desktop and the tests have the standard pages
        private bool _coarsePointer;

        // The page's drawing pixels to a CSS px (WebPage.PixelRatio), asked again only when the
        // screen's size changes, since asking makes the browser work out its layout
        private float _pixelRatio = 1f;
        private int _ratioWidth;
        private int _ratioHeight;

        /// <summary>
        /// Follows the screen's shape and size: when it crosses UiFormats.TallBelowAspect (a phone
        /// turned, a window dragged narrow), or the phone choice changes (a browser window on a
        /// tablet resized), every page is re-placed where it stands, open or not, and then what
        /// this class places over the layouts itself: the colour chip beside its name, and the
        /// rider picture in a box that has changed shape. Kept apart from the input handling in
        /// Update.
        /// </summary>
        private void LateUpdate()
        {
            // A window with no size (minimised) has no shape to follow
            if (_canvas == null || Screen.width <= 0 || Screen.height <= 0) return;

            UiFormat format = UiFormats.ForScreen(Screen.width, Screen.height);
            if (_coarsePointer && (Screen.width != _ratioWidth || Screen.height != _ratioHeight))
            {
                _ratioWidth = Screen.width;
                _ratioHeight = Screen.height;
                _pixelRatio = WebPage.PixelRatio;
            }
            bool phone = UiFormats.IsPhone(Screen.width, Screen.height, _pixelRatio, _coarsePointer);
            if (format == _format && phone == _phone) return;

            _format = format;
            _phone = phone;
            foreach (KeyValuePair<Page, UiView> page in _views)
            {
                UiFactory.Relayout(page.Value, PageLayout(page.Key, format, phone));
            }

            if (_views.TryGetValue(Page.Settings, out UiView settings) && settings.IsActive(MenuLayout.SetColourChip))
            {
                PlaceChip(settings, MenuLayout.SetColour + MenuLayout.ValueSuffix);
            }
            FitPreview();
            PlaceEndingPages();
            PlaceGearPages();
            PlaceMiniGamePage();
            KeepOverTitleSize();
            FitOverTitle();
        }

        /// <summary>The results title's font size as laid out, asked for after every layout, before a long one shrinks it.</summary>
        private void KeepOverTitleSize()
        {
            Text title = _views.TryGetValue(Page.GameOver, out UiView over) ? over.Label(MenuLayout.OverTitle) : null;
            if (title != null) _overTitleFont = title.fontSize;
        }

        /// <summary>A title as long as "340 m SHORT OF THE LODGE" is written smaller to stay on its line, any other at the layout's size.</summary>
        private void FitOverTitle()
        {
            Text title = _views.TryGetValue(Page.GameOver, out UiView over) ? over.Label(MenuLayout.OverTitle) : null;
            if (title == null) return;
            int size = AnnounceRules.TitleSize(_overTitleFont, title.rectTransform.rect.width, title.text.Length);
            if (title.fontSize != size) title.fontSize = size;
        }

        private UiScreen PageLayout(Page page, UiFormat format, bool phone)
        {
            switch (page)
            {
                case Page.Title: return TitleLayout(format, phone);
                case Page.Pause: return MenuLayout.BuildPause(format, phone);
                case Page.GameOver: return MenuLayout.BuildGameOver(format, phone);
                case Page.Catch: return MenuLayout.BuildCatch(format, phone);
                case Page.Settings: return MenuLayout.BuildSettings(format, phone);
                case Page.Display: return MenuLayout.BuildDisplay(format, phone);
                case Page.Receipt: return MenuLayout.BuildReceipt(format, phone);
                case Page.Credits: return MenuLayout.BuildCredits(format, phone);
                case Page.Gear: return MenuLayout.BuildGear(format, phone);
                case Page.Hat: return MenuLayout.BuildHat(format, phone);
                case Page.Clothes: return MenuLayout.BuildClothes(format, phone);
                case Page.Hair: return MenuLayout.BuildHair(format, phone);
                case Page.Goggles: return MenuLayout.BuildGoggle(format, phone);
                case Page.Gloves: return MenuLayout.BuildGlove(format, phone);
                case Page.Boots: return MenuLayout.BuildBoots(format, phone);
                case Page.Tint: return MenuLayout.BuildTint(format, phone);
                case Page.Ride: return MenuLayout.BuildRide(format, phone);
                case Page.Shop: return MenuLayout.BuildShop(format, phone);
                case Page.Picture: return MenuLayout.BuildPicture(format, phone, PicturePicker.Source.HasFolder);
                case Page.Curling: return MenuLayout.BuildCurling(format, phone);
                case Page.MiniGame: return MenuLayout.BuildMiniGame(format, phone);
                case Page.Film: return MenuLayout.BuildFilm(format, phone);
                case Page.CountIn: return MenuLayout.BuildCountIn(format, phone);
                case Page.Glossary: return MenuLayout.BuildGlossary(format, phone);
                case Page.Card: return MenuLayout.BuildCard(format, phone);
                case Page.SledCamp: return MenuLayout.BuildSledCamp(format, phone);
                default: return null;
            }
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
                    Show(PausedPage());
                    break;
                case GameState.GameOver:
                    if (!BeginCatch()) Show(EndPage());
                    break;
                case GameState.Film:
                    Show(Page.Film);
                    break;
                default:
                    ReadyViewForRun();
                    Show(Page.None);
                    break;
            }
        }

        private void Show(Page screen, string selectedItem = null)
        {
            // Leaving settings is the moment its changes are worth a disk write
            if ((_screen == Page.Settings || _screen == Page.Display) && screen != _screen) GameSettings.Save();
            if (IsGearPage(_screen) && screen != _screen) SaveGear();
            if (_screen == Page.Picture && screen != Page.Picture) EndPicture();
            if (_screen == Page.Credits && screen != Page.Credits) CloseCast();
            if (_screen == Page.Card && screen != Page.Card) DropCardPicture();

            // A row armed by a tap waits on its own page only
            Disarm();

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
            KeepLefts(null);
            MovePreview(screen);
            SetPreviewActive(PreviewBoxOf(screen) != null);
            if (screen == Page.None) return;

            // Its rows are in order before the cursor is put on one
            if (screen == Page.Title)
            {
                PlaceEncore();
                PlaceContinueRow();
            }
            if (selectedItem != null) _selected = Mathf.Max(0, _items[screen].IndexOf(selectedItem));

            bool ending = screen == Page.GameOver || screen == Page.Credits;
            _fadeDuration = ending ? GameOverFadeTime : FadeTime;
            _groups[screen].alpha = 0f;
            // A mashed jump button must not buy a bike either, nor take a sled
            _inputLockedUntil = ending || screen == Page.Shop || screen == Page.SledCamp ? Time.unscaledTime + GameOverInputDelay
                : screen == Page.Receipt ? Time.unscaledTime + ReceiptInputDelay
                : screen == Page.Film ? Time.unscaledTime + FilmInputDelay
                : screen == Page.Curling ? Time.unscaledTime + CurlingInputDelay
                : screen == Page.MiniGame ? Time.unscaledTime + MiniGameInputDelay : 0f;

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
                case Page.Display:
                    RefreshDisplay();
                    break;
                case Page.Receipt:
                    RefreshReceipt();
                    break;
                case Page.Credits:
                    RefreshCredits();
                    break;
                case Page.Gear:
                case Page.Hat:
                case Page.Clothes:
                case Page.Hair:
                case Page.Goggles:
                case Page.Gloves:
                case Page.Boots:
                case Page.Tint:
                case Page.Picture:
                case Page.Ride:
                    RefreshGearPage();
                    break;
                case Page.Curling:
                    RefreshCurling();
                    break;
                case Page.MiniGame:
                    RefreshMiniGame();
                    break;
                case Page.Film:
                    RefreshFilm();
                    break;
                case Page.Shop:
                    RefreshShop();
                    break;
                case Page.Card:
                    RefreshCard();
                    break;
                case Page.SledCamp:
                    RefreshSledCamp();
                    break;
            }

            RefreshControlHints();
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

            // The line under the title's rows is about the difficulty while the cursor is on it, about a
            // run that was cut off on CONTINUE and DROP IN, and about the mode anywhere else
            if (_screen == Page.Title)
            {
                _hintFlash = 0f;
                RefreshModeHint();
            }
            // The line under the settings rows describes the row the cursor is on, and a flash of
            // it was about the row the cursor was on before
            else if (_screen == Page.Settings)
            {
                _hintFlash = 0f;
                RefreshSettingsHint();
                AimPreview();
            }
            else if (_screen == Page.Display)
            {
                RefreshDisplayHint();
            }
            else if (IsGearPage(_screen))
            {
                _hintFlash = 0f;
                RefreshGearHint();
            }
        }

        private void RefreshTitle()
        {
            GameManager gm = GameManager.Instance;
            if (gm == null) return;

            UiView view = _views[Page.Title];
            PlayerProgress progress = gm.Progress;

            _builder.Length = 0;
            AppendAchievementCount(_builder);
            view.SetText(MenuLayout.TitleRecordLabels, RecordsText.Labels(progress));
            view.SetText(MenuLayout.TitleRecordValues, RecordsText.Values(progress, _builder.ToString()));

            view.SetText(MenuLayout.TitleNextUnlock, gm.RunCutShort ? RunEndText.CutShort
                : BikeShopText.SaysCanBuy(progress) ? BikeShopText.CanBuy
                : progress.TryGetNextUnlock(out DistanceUnlock next)
                ? "NEXT UNLOCK: " + next.Description + " at " + UiText.Whole(next.DistanceKm) + " km"
                : "Everything unlocked. The mountain is yours.");

            RefreshBoard(view);
            RefreshMode();
            RefreshTitleRide();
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
            GameManager gm = GameManager.Instance;
            if (_mode == GameMode.DogSled && gm != null)
            {
                RefreshLaps(view, gm.Progress);
                return;
            }

            LeaderboardManager board = LeaderboardManager.Instance;
            List<LeaderboardEntry> entries = board != null ? board.GetTopEntries(LeaderboardType.Distance, BoardEntries, _difficulty) : null;
            view.SetText(MenuLayout.TitleBoardTitle, DifficultyText.Board(_difficulty));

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
            string name = DifficultyText.Name(_mode).ToUpperInvariant();

            view.SetText(MenuLayout.TitleMode, unlocked ? "<  " + name + "  >" : "<  " + name + "  (LOCKED)  >");
            view.SetText(MenuLayout.TitleDifficulty, DifficultyText.Row(_difficulty));
            RefreshModeHint();
            if (_mode == GameMode.DogSled && unlocked) PrepareRace();
        }

        private void RefreshModeHint()
        {
            GameManager gm = GameManager.Instance;
            if (gm == null) return;

            bool aboutMode = CurrentItem() != MenuLayout.TitleDifficulty;
            bool unlocked = gm.Progress.IsModeUnlocked(_mode);
            UiView view = _views[Page.Title];
            string cutOff = CutOffHint(gm, unlocked);
            if (cutOff != null)
            {
                view.SetText(MenuLayout.TitleModeHint, cutOff);
                view.SetTextColor(MenuLayout.TitleModeHint, UiFactory.ToColor(UiColors.Dim));
                return;
            }
            view.SetText(MenuLayout.TitleModeHint, aboutMode ? ModeDescription(_mode, gm, unlocked)
                : _mode == GameMode.DogSled ? DogRaceText.DifficultyLine(_difficulty) : AvalancheText.DifficultyLine(_mode, _difficulty));
            view.SetTextColor(MenuLayout.TitleModeHint, UiFactory.ToColor(aboutMode && !unlocked ? UiColors.Warning : UiColors.Dim));
        }

        private string ModeDescription(GameMode mode, GameManager gm, bool unlocked)
        {
            PlayerProgress progress = gm.Progress;
            if (!unlocked)
            {
                return mode + " Mode unlocks at " + UiText.Whole(PlayerProgress.ModeUnlockDistance(mode))
                    + " km (your best: " + UiText.Km(progress.BestDistance) + ")";
            }

            return mode switch
            {
                GameMode.Avalanche => AvalancheText.ModeLine(_difficulty),
                GameMode.Storm => "A blizzard: you can barely see, and the wind pushes you. Steer into it.",
                GameMode.Ghost => GhostText.Hint(gm.BestTapeFor(_difficulty) != null),
                GameMode.Rescue => RescueText.Hint,
                GameMode.DogSled => DogRaceText.Hint,
                _ => "The mountain, the tricks, and something that wants to catch you."
            };
        }

        private void RefreshPause()
        {
            GameManager gm = GameManager.Instance;
            if (gm == null) return;

            RunStats run = gm.CurrentRun;
            _views[Page.Pause].SetText(MenuLayout.PauseStats,
                UiText.Km(run.Distance) + "      " + RunSoFar(gm) + "      " + DifficultyText.Mode(gm.CurrentMode, gm.CurrentDifficulty));
        }

        // What the mode is about, beside the distance: the tricks, or in a race the lap and the place
        private static string RunSoFar(GameManager gm)
        {
            DogRaceDirector race = gm.CurrentMode == GameMode.DogSled ? DogRaceDirector.Instance : null;
            return race != null && race.IsOn ? DogRaceText.SoFar(race.Clock.Lap, race.Place) : UiText.Number(gm.CurrentRun.TrickScore) + " trick score";
        }

        private void RefreshGameOver()
        {
            GameManager gm = GameManager.Instance;
            if (gm == null) return;

            UiView view = _views[Page.GameOver];
            RunStats run = gm.CurrentRun;
            RunResult result = gm.LastRunResult ?? new RunResult();
            RunEndReason reason = gm.LastEndReason;

            // Caught, squashed in a crevasse, or ended by the rider
            bool race = gm.CurrentMode == GameMode.DogSled;
            view.SetText(MenuLayout.OverTitle, race ? DogRaceText.Headline(run.DogLaps, run.DogPlace)
                : reason == RunEndReason.PatientHurt ? RescueText.Headline(run.RescueMetresLeft) : RunEndText.Title(reason));
            FitOverTitle();
            view.SetTextColor(MenuLayout.OverTitle, UiFactory.ToColor(race && run.DogLaps > 0 && run.DogPlace == 1 ? UiColors.Gold : RunEndText.TitleColor(reason)));
            view.SetText(MenuLayout.OverSubtitle, RunEndText.Subtitle(reason, UiText.Km(run.Distance)));

            view.SetText(MenuLayout.OverStatsTitle, DifficultyText.Heading(MenuLayout.OverStatsHeading, gm.CurrentDifficulty));
            view.SetText(MenuLayout.OverLabels, ResultsText.Labels(run));
            view.SetText(MenuLayout.OverValues, ResultsText.Values(run));

            bool rescue = gm.CurrentMode == GameMode.Rescue;
            string badge = result.NewBestDistance ? "NEW BEST DISTANCE!"
                : (result.NewBestTrickScore ? "NEW BEST TRICK SCORE!"
                : (result.NewBestRescue ? RescueText.NewBest : result.NewBestDogLap ? DogRaceText.NewBest : "RUN REPORT"));
            view.SetText(MenuLayout.OverBadge, badge);
            view.SetTextColor(MenuLayout.OverBadge,
                UiFactory.ToColor(result.NewBestDistance || result.NewBestTrickScore || result.NewBestRescue || result.NewBestDogLap ? UiColors.Gold : UiColors.Ice));

            _builder.Length = 0;
            if (rescue)
            {
                // The skiers are what counts, not how far down it went
                _builder.Append(RescueText.Results(run, result, reason, gm.CurrentDifficulty)).Append('\n');
            }
            else if (race)
            {
                _builder.Append(DogRaceText.Results(run, result, gm.CurrentDifficulty)).Append('\n');
            }
            else if (result.NewBestDistance)
            {
                if (result.PreviousBestDistance > 0f)
                {
                    _builder.Append(DifficultyText.On("Previous best", gm.CurrentDifficulty)).Append(": ").Append(UiText.Km(result.PreviousBestDistance)).Append('\n');
                }
            }
            else
            {
                _builder.Append(DifficultyText.On("Best", gm.CurrentDifficulty)).Append(": ")
                    .Append(UiText.Km(gm.Progress.BestDistanceOn(gm.CurrentDifficulty))).Append('\n');
            }
            if (result.NewBestTrickScore && result.NewBestDistance)
            {
                _builder.Append("New best trick score too\n");
            }

            int rank = rescue || race ? 0 : FindRank(run.Distance, gm.CurrentDifficulty);
            if (rank > 0) _builder.Append("Leaderboard rank #").Append(rank).Append('\n');

            // The run's news, two lines at most, in this order: the Sasquatches shaken off
            // ("Escaped the Sasquatch!"), the bears tagged ("Tagged a bear!"), the slaloms ridden
            // ("Rode a clean slalom!") and the business moguls bumped ("Mugged the business mogul!")
            _newsCandidates[0] = ChaseText.News(_runEscapes, _runGiveUps);
            _newsCandidates[1] = WildlifeText.BearsTagged(_runBearsTagged);
            _newsCandidates[2] = SlalomMeter.News(_runSlaloms, _runCleanSlaloms);
            _newsCandidates[3] = MogulText.Mugged(_runMogulsMugged);
            int newsLines = rescue || race ? 0 : ResultsNews.Pick(_newsCandidates, _newsPicked);
            for (int i = 0; i < newsLines; i++) _builder.Append(_newsPicked[i]).Append('\n');

            for (int i = 0; i < result.Unlocks.Count; i++)
            {
                _builder.Append("\nUnlocked: ").Append(result.Unlocks[i]);
            }
            // The panel has room for a handful of lines (one fewer achievement for each line the
            // news took, never fewer than two); summarise the rest
            int shownAchievements = ResultsNews.ShownAchievements(rescue ? RescueText.ResultLines : race ? DogRaceText.ResultLines : newsLines);
            for (int i = 0; i < _runAchievements.Count && i < shownAchievements; i++)
            {
                _builder.Append("\nAchievement: ").Append(_runAchievements[i]);
            }
            if (_runAchievements.Count > shownAchievements)
            {
                _builder.Append("\n...and ").Append(_runAchievements.Count - shownAchievements).Append(" more");
            }
            if (!rescue && !race && result.Unlocks.Count == 0 && _runAchievements.Count == 0 && BikeShopText.SaysCanBuy(gm.Progress))
            {
                _builder.Append('\n').Append(BikeShopText.CanBuyResults);
            }
            else if (!rescue && !race && result.Unlocks.Count == 0 && _runAchievements.Count == 0
                && gm.Progress.TryGetNextUnlock(out DistanceUnlock next))
            {
                _builder.Append("\nNext unlock at ").Append(UiText.Whole(next.DistanceKm)).Append(" km:\n").Append(next.Description);
            }
            view.SetText(MenuLayout.OverNews, _builder.ToString());
        }

        /// <summary>Where this run's distance sits on its difficulty's local board, or 0 when it is not on it.</summary>
        private static int FindRank(float distance, Difficulty difficulty)
        {
            LeaderboardManager board = LeaderboardManager.Instance;
            if (board == null || distance <= 0f) return 0;

            List<LeaderboardEntry> entries = board.GetTopEntries(LeaderboardType.Distance, 100, difficulty);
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
            RiderSkinDefinition rider = CurrentRider(best);
            view.SetText(MenuLayout.SetRider + MenuLayout.ValueSuffix,
                ChoiceLabel(rider.Name, Cosmetics.UnlockedCount(Cosmetics.RiderSkins, best) > 1));
            RefreshColour(view, rider);

            SkinDefinition skin = Cosmetics.Skin(Cosmetics.Resolve(GameSettings.SasquatchSkin, best));
            view.SetText(MenuLayout.SetSkin + MenuLayout.ValueSuffix,
                ChoiceLabel(skin.Name, Cosmetics.UnlockedCount(Cosmetics.Skins, best) > 1));

            TrailDefinition trail = Cosmetics.Trail(Cosmetics.Resolve(GameSettings.BoardTrail, best));
            view.SetText(MenuLayout.SetTrail + MenuLayout.ValueSuffix,
                ChoiceLabel(trail.Name, Cosmetics.UnlockedCount(Cosmetics.Trails, best) > 1));

            RefreshSettingsHint();
        }

        /// <summary>
        /// The colour row: the toy colour's name with a chip of the plastic beside it, for an
        /// outfit made of it; dimmed, naming the outfits that are, for one that is not. The
        /// preview's caption says what the outfit throws.
        /// </summary>
        private void RefreshColour(UiView view, RiderSkinDefinition rider)
        {
            ToyColorDefinition toy = CurrentToyColor();
            bool coloured = rider.UsesToyColor;
            string valueId = MenuLayout.SetColour + MenuLayout.ValueSuffix;

            view.SetText(valueId, coloured
                ? ChoiceLabel(toy.Name, Cosmetics.ToyColors.Length > 1)
                : SettingsText.ColourOnly());
            Color ink = UiFactory.ToColor(coloured ? UiColors.White : UiColors.Dim);
            view.SetTextColor(MenuLayout.SetColour, ink);
            view.SetTextColor(valueId, ink);

            // The chip: the plastic's darker edge round its face, and a glint
            view.SetColor(MenuLayout.SetColourChip, UiFactory.ToColor(toy.Shade));
            view.SetColor(MenuLayout.SetColourFace, UiFactory.ToColor(toy.Plastic));
            view.SetActive(MenuLayout.SetColourChip, coloured);
            if (coloured) PlaceChip(view, valueId);

            view.SetText(MenuLayout.SetPreviewName, rider.Name.ToUpperInvariant());
            view.SetText(MenuLayout.SetPreviewNote, SettingsText.Throws(rider, toy));
        }

        /// <summary>Sit the colour chip just left of the colour's name, whatever its length.</summary>
        private static void PlaceChip(UiView view, string valueId)
        {
            RectTransform chip = view.Rect(MenuLayout.SetColourChip);
            Text value = view.Label(valueId);
            if (chip == null || value == null) return;

            float right = MenuLayout.ValueInset + value.preferredWidth + MenuLayout.ChipGap;
            chip.anchoredPosition = new Vector2(-right, 0f);
        }

        private static RiderSkinDefinition CurrentRider(float best)
        {
            return Cosmetics.RiderSkin(Cosmetics.Resolve(GameSettings.RiderSkin, best));
        }

        private static ToyColorDefinition CurrentToyColor()
        {
            return Cosmetics.Toy(Cosmetics.Resolve(GameSettings.RiderColor));
        }

        /// <summary>A choice row's value: arrows either side only when there is something to step to.</summary>
        private static string ChoiceLabel(string name, bool canChange)
        {
            return SettingsText.Choice(name, canChange);
        }

        private static float BestDistance()
        {
            GameManager gm = GameManager.Instance;
            return gm != null ? gm.Progress.BestDistance : 0f;
        }

        /// <summary>
        /// Under the settings rows: for the skin and trail rows, how many are unlocked and where
        /// the next one is; for DISPLAY, what its page holds. Locked ones are skipped when stepping, so this is where they show.
        /// </summary>
        private void RefreshSettingsHint()
        {
            UiView view = _views[Page.Settings];
            float best = BestDistance();

            string hint = string.Empty;
            switch (_screen == Page.Settings ? CurrentItem() : null)
            {
                case MenuLayout.SetRider:
                    hint = CurrentRider(best).Blurb;
                    break;
                case MenuLayout.SetColour:
                    hint = SettingsText.ColourHint(CurrentRider(best));
                    break;
                case MenuLayout.SetSkin:
                    hint = UnlockHint("skins", Cosmetics.Skins, 0, best);
                    break;
                case MenuLayout.SetTrail:
                    // "None" is not a trail to unlock
                    hint = UnlockHint("trails", Cosmetics.Trails, 1, best);
                    break;
                case MenuLayout.SetDisplay:
                    hint = DisplayText.PageHint;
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

        #region Rider preview

        /// <summary>
        /// Ask the rider preview to render while a page that shows it is up, and to stop when that
        /// goes: it costs a camera render every frame. Safe to call every frame.
        /// </summary>
        private void SetPreviewActive(bool on)
        {
            RiderPreview source = on ? RiderPreview.Instance : null;
            if (source != _previewSource)
            {
                // A preview that was replaced (or that the page is leaving) stops rendering
                if (_previewSource != null) TellPreview(_previewSource, false);
                if (source != null) TellPreview(source, true);
                _previewSource = source;
            }

            if (source == null) ShowPreviewTexture(null);
        }

        private void UpdatePreview()
        {
            // The preview may be made (or remade) after the page opened
            SetPreviewActive(true);
            if (_previewSource == null || _previewFailed) return;
            AimPreview();

            Texture texture;
            try
            {
                texture = _previewSource.PreviewTexture;
            }
            catch (System.Exception ex)
            {
                NoteFailure(ref _previewFailed, "The rider preview", ex);
                texture = null;
            }
            ShowPreviewTexture(texture);
        }

        private void ShowPreviewTexture(Texture texture)
        {
            if (_preview == null) return;

            if (texture != _previewTexture)
            {
                _previewTexture = texture;
                _preview.texture = texture;
                FitPreview();
            }

            bool show = texture != null;
            if (_preview.enabled != show) _preview.enabled = show;
        }

        /// <summary>The whole picture, as big as the box allows, centred: nothing of the rider is cut off.</summary>
        private void FitPreview()
        {
            if (_previewTexture == null || _previewBox == null) return;

            Vector2 box = _previewBox.rect.size;
            float width = _previewTexture.width;
            float height = _previewTexture.height;
            if (width <= 0f || height <= 0f || box.x <= 0f || box.y <= 0f) return;

            float scale = Mathf.Min(box.x / width, box.y / height);
            _preview.rectTransform.sizeDelta = new Vector2(width * scale, height * scale);
        }

        /// <summary>
        /// Start or stop the preview's render. The settings page works without its picture: if
        /// the preview ever fails, it is noted once and the box stays empty.
        /// </summary>
        private void TellPreview(RiderPreview preview, bool visible)
        {
            if (_previewFailed && visible) return;

            try
            {
                preview.SetVisible(visible);
            }
            catch (System.Exception ex)
            {
                NoteFailure(ref _previewFailed, "The rider preview", ex);
            }
        }

        #endregion

        #region Touch and the web page

        // The pause and results pages' footers have no constants in MenuLayout
        private const string PauseNavHint = "pauseNavHint";
        private const string OverNavHint = "overNavHint";

        // The footers' words for the keys and gamepad, as the layout has them, kept aside while
        // the touch words stand in
        private readonly Dictionary<string, string> _keyHints = new Dictionary<string, string>();

        /// <summary>
        /// The on-screen pause button: pauses the run being ridden, or about to be after 3, 2, 1,
        /// as the pause key does, and does nothing while a page is up (on the pause page, RESUME is the way back).
        /// </summary>
        private void HandlePauseRequested()
        {
            StopCountIn();
            GameManager gm = GameManager.Instance;
            if (gm == null || _screen != Page.None || gm.CurrentState != GameState.Playing) return;
            PauseRun(gm);
        }

        /// <summary>
        /// Pauses the run if the page was hidden since the last frame (another tab or app, a
        /// locked phone), and says whether it did. A phone does not always blur the window first,
        /// and a hidden page stops drawing, so this is the first moment the game can know. Outside
        /// a web build it never fires.
        /// </summary>
        private bool WatchPageHidden(GameManager gm)
        {
            if (!WebPage.TakeHidden()) return false;
            if (_screen == Page.Curling && CurlingDirector.Instance != null) CurlingDirector.Instance.LookAway();
            if (_screen == Page.MiniGame && MiniGameDirector.Instance != null) MiniGameDirector.Instance.LookAway();
            if (IsCountingIn)
            {
                StopCountIn();
                return true;
            }
            if (_screen != Page.None || gm.CurrentState != GameState.Playing) return false;

            PauseRun(gm);
            return true;
        }

        /// <summary>
        /// The footers name the controls in use: the keys, mouse and gamepad as the layout words
        /// them, or the on-screen touch controls. Every page is set, shown or not, and a text that
        /// is already right is left alone.
        /// </summary>
        private void RefreshControlHints()
        {
            bool touch = ControlScheme.Touch;
            SetControlHint(Page.Title, MenuLayout.TitleControls, TouchText.TitleControls, touch);
            SetControlHint(Page.Title, MenuLayout.TitleToyControls, TouchText.TitleToyControls, touch);
            SetControlHint(Page.Title, MenuLayout.TitleNavHint, TouchText.TitleNav, touch);
            SetControlHint(Page.Pause, PauseNavHint, TouchText.PauseNav, touch);
            SetControlHint(Page.GameOver, OverNavHint, TouchText.ResultsNav, touch);
            SetControlHint(Page.Settings, MenuLayout.SetNavHint, TouchText.SettingsNav, touch);
            SetControlHint(Page.Display, MenuLayout.DispNavHint, TouchText.SettingsNav, touch);
            SetControlHint(Page.Receipt, MenuLayout.ReceiptNavHint, TouchText.ReceiptNav, touch);
            SetControlHint(Page.Credits, MenuLayout.CreditsNavHint, TouchText.CreditsNav, touch);
            SetControlHint(Page.Gear, MenuLayout.GearNavHint, TouchText.GearNav, touch);
            SetControlHint(Page.Hat, MenuLayout.HatNavHint, TouchText.HatNav, touch);
            SetControlHint(Page.Clothes, MenuLayout.ClothesNavHint, TouchText.ClothesNav, touch);
            SetControlHint(Page.Hair, MenuLayout.HairNavHint, TouchText.HairNav, touch);
            SetControlHint(Page.Goggles, MenuLayout.GoggleNavHint, TouchText.GoggleNav, touch);
            SetControlHint(Page.Gloves, MenuLayout.GloveNavHint, TouchText.GloveNav, touch);
            SetControlHint(Page.Boots, MenuLayout.BootsNavHint, TouchText.BootsNav, touch);
            SetControlHint(Page.Ride, MenuLayout.RideNavHint, TouchText.RideNav, touch);
            SetControlHint(Page.Shop, MenuLayout.ShopNavHint, TouchText.ShopNav, touch);
            SetControlHint(Page.Tint, MenuLayout.TintNavHint, TouchText.TintNav, touch);
            SetControlHint(Page.Picture, MenuLayout.PicNavHint, TouchText.PictureNav, touch);
            SetControlHint(Page.Curling, MenuLayout.CurlNavHint, TouchText.CurlingNav, touch);
            SetControlHint(Page.MiniGame, MenuLayout.MiniNavHint, TouchText.MiniGameNav, touch);
            SetControlHint(Page.Film, MenuLayout.FilmNavHint, TouchText.FilmNav, touch);
            SetControlHint(Page.Glossary, MenuLayout.GlossaryNavHint, TouchText.GlossaryNav, touch);
            SetControlHint(Page.Card, MenuLayout.CardNavHint, TouchText.CardNav, touch);
            SetControlHint(Page.SledCamp, MenuLayout.CampNavHint, TouchText.ShopNav, touch);
        }

        private void SetControlHint(Page page, string id, string touchText, bool touch)
        {
            if (!_views.TryGetValue(page, out UiView view)) return;
            Text label = view.Label(id);
            if (label == null) return;

            if (touch)
            {
                if (label.text == touchText) return;
                _keyHints[id] = label.text;
                label.text = touchText;
            }
            else if (label.text == touchText && _keyHints.TryGetValue(id, out string keys))
            {
                label.text = keys;
            }
        }

        /// <summary>
        /// The player changed controls: the footers follow, and a row a tap armed goes back to its
        /// own words when the keys, mouse or gamepad take over.
        /// </summary>
        private void HandleSchemeChanged()
        {
            if (!ControlScheme.Touch) Disarm();
            RefreshControlHints();
        }

        // The row a first tap armed (RESTART, END RUN, QUIT or RESET), on which page, its own words to
        // put back, and until when it waits for the second tap
        private string _armed;
        private Page _armedPage;
        private string _armedText;
        private float _armedUntil;

        /// <summary>What a row that ends something says after its first tap, or null for a row that acts on one.</summary>
        private static string ConfirmText(string id)
        {
            switch (id)
            {
                case MenuLayout.PauseRestart: return ControlScheme.Touch ? TouchText.ConfirmRestart : PauseText.ConfirmRestart;
                case MenuLayout.PauseEnd: return ControlScheme.Touch ? TouchText.ConfirmEnd : PauseText.ConfirmEnd;
                case MenuLayout.TitleQuit: return TouchText.ConfirmQuit;
                case MenuLayout.GearReset: return ControlScheme.Touch ? TouchText.ConfirmReset : GearText.Sure;
                default: return null;
            }
        }

        /// <summary>
        /// RESET asks everyone twice, keys, mouse and gamepad too: the colours a player mixed are gone with it,
        /// and it lies beside BACK. So do RESTART and END RUN once there is a run to lose.
        /// </summary>
        private static bool AsksTwice(GameManager gm, string id)
        {
            if (id == MenuLayout.GearReset) return true;
            return (id == MenuLayout.PauseRestart || id == MenuLayout.PauseEnd) && gm != null && gm.CurrentRun.Distance > WorthAskingKm;
        }

        // A run this far down the mountain (km) is not thrown away by one press
        private const float WorthAskingKm = 1f;

        private bool IsArmed(Page screen, string id)
        {
            return _armed == id && _armedPage == screen && Time.unscaledTime < _armedUntil;
        }

        /// <summary>
        /// The first tap on RESTART, END RUN or QUIT: a finger that slips off RESUME must not
        /// throw the run away, so the row only says to tap again ("TAP AGAIN TO END RUN"), and
        /// waits ConfirmSeconds for it in real time (the pause page has the game's clock stopped).
        /// A tap on another row, a key or gamepad press, a page change, the time running out or
        /// the controls leaving touch take it back (Disarm).
        /// </summary>
        private void Arm(Page screen, string id, string confirm)
        {
            Disarm();

            UiView view = _views[screen];
            Text label = view.Label(id);
            _armed = id;
            _armedPage = screen;
            _armedText = label != null ? label.text : null;
            _armedUntil = Time.unscaledTime + ConfirmSeconds;
            view.SetText(id, confirm);
            if (IsGearPage(screen)) RefreshGearHint();
            PlayUi(SoundId.UiMove);
        }

        /// <summary>An armed row says its own words again and takes a first tap again. Safe to call any time.</summary>
        private void Disarm()
        {
            if (_armed == null) return;

            if (_armedText != null && _views.TryGetValue(_armedPage, out UiView view)) view.SetText(_armed, _armedText);
            _armed = null;
            _armedText = null;
            if (IsGearPage(_screen)) RefreshGearHint();
        }

        /// <summary>
        /// A click or tap on a row. The rows that step through values (the title's difficulty
        /// and mode, and the settings) step back for a tap left of the middle of their value and on for one right
        /// of it, so a phone can step both ways (a tap on "&lt;" goes back, one on "&gt;" goes on);
        /// any other row does what selecting it does. On touch, a row that ends something takes
        /// a second tap (Arm).
        /// </summary>
        private void ActivateClicked(Page screen, string id)
        {
            string confirm = ControlScheme.Touch || AsksTwice(GameManager.Instance, id) ? ConfirmText(id) : null;
            if (confirm != null && !IsArmed(screen, id))
            {
                Arm(screen, id, confirm);
                return;
            }

            // The second tap on an armed row, or a tap on any other row, takes the arming back
            Disarm();
            if (IsBarRow(id)) return;
            if (!StepsByTap(screen, id))
            {
                Activate(id);
                return;
            }

            // A tap steps a level either way, so neither end wraps round: a tap on the right of a
            // full bar leaves it full (confirming the row with a key, which only steps on, wraps)
            Adjust(id, TapDirection(_views[screen], id));
        }

        private static bool StepsByTap(Page screen, string id)
        {
            if (screen == Page.Title) return id == MenuLayout.TitleMode || id == MenuLayout.TitleDifficulty;
            if (screen == Page.Display) return id != MenuLayout.DispBack;
            if (IsGearPage(screen)) return StepsGearByTap(id);
            return screen == Page.Settings && id != MenuLayout.SetDisplay && id != MenuLayout.SetBack;
        }

        /// <summary>-1 for a click left of the middle of the row's value, +1 anywhere else (and when it cannot tell).</summary>
        private int TapDirection(UiView view, string id)
        {
            RectTransform row = view.Rect(id);
            UiClickable clickable = view.Clickable(id);
            if (row == null || clickable == null) return 1;

            // An overlay canvas is in screen pixels already and takes no camera
            Camera eventCamera = _canvas != null && _canvas.renderMode != RenderMode.ScreenSpaceOverlay
                ? _canvas.worldCamera
                : null;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(row, clickable.ClickPosition, eventCamera, out Vector2 local))
            {
                return 1;
            }

            return local.x < ValueMiddle(view, id, row) ? -1 : 1;
        }

        /// <summary>
        /// Where a stepping row splits into back and on, across the row in its own space: the
        /// middle of its bar for a level (the volumes, the look speed), otherwise the middle of
        /// its value's words as drawn. A choice's "&lt;  CLASSIC  &gt;" sits at the right end of its
        /// row and the title's "&lt;  STANDARD  &gt;" fills its row, so either way a tap on "&lt;"
        /// steps back and one on "&gt;" steps on.
        /// </summary>
        private static float ValueMiddle(UiView view, string id, RectTransform row)
        {
            RectTransform bar = view.Rect(id + MenuLayout.BarSuffix);
            if (bar != null) return row.InverseTransformPoint(bar.TransformPoint(bar.rect.center)).x;

            Text value = view.Label(id + MenuLayout.ValueSuffix);
            if (value == null) value = view.Label(id);
            if (value == null) return row.rect.center.x;

            RectTransform box = value.rectTransform;
            var middle = new Vector3(WordsMiddle(value), box.rect.center.y, 0f);
            return row.InverseTransformPoint(box.TransformPoint(middle)).x;
        }

        /// <summary>The middle of a text's words as drawn across its box, in the text's own space.</summary>
        private static float WordsMiddle(Text text)
        {
            Rect box = text.rectTransform.rect;
            float width = Mathf.Min(text.preferredWidth, box.width);
            switch (text.alignment)
            {
                case TextAnchor.UpperLeft:
                case TextAnchor.MiddleLeft:
                case TextAnchor.LowerLeft:
                    return box.xMin + width * 0.5f;
                case TextAnchor.UpperRight:
                case TextAnchor.MiddleRight:
                case TextAnchor.LowerRight:
                    return box.xMax - width * 0.5f;
                default:
                    return box.center.x;
            }
        }

        #endregion

        #region Input

        private void Update()
        {
            GameManager gm = GameManager.Instance;
            if (gm == null) return;

            float now = Time.unscaledTime;
            float dt = Time.unscaledDeltaTime;

            // A row armed by a tap waits ConfirmSeconds for its second tap, and no longer
            if (_armed != null && now >= _armedUntil) Disarm();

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
                    else if (IsGearPage(_screen)) RefreshGearHint();
                }
            }

            if (PreviewBoxOf(_screen) != null) UpdatePreview();
            if (_screen == Page.Picture) UpdatePicture();
            LoadPicturesOnce();
            UpdateGearSave(dt);
            UpdateEndingPages(dt);
            UpdateCatchTitle();

            Keyboard keyboard = Keyboard.current;
            Gamepad gamepad = Gamepad.current;

            // Asked every frame, menus or not, so a hide is never saved up for a later run
            if (WatchPageHidden(gm)) return;

#if UNITY_WEBGL && !UNITY_EDITOR
            KeepEscapeWhileUsed(gm);

            // A key pressed in the frame the run pauses must not also work the pause menu
            if (WatchBrowserLetGo(gm)) return;
#endif

            // The pause key works without any screen up. On the web a browser can keep for itself
            // the Esc that frees a locked pointer or leaves fullscreen (Chrome, Edge and Firefox
            // do), and WatchBrowserLetGo pauses the run instead
            bool pausePressed = (keyboard != null && (keyboard.escapeKey.wasPressedThisFrame || keyboard.pKey.wasPressedThisFrame))
                || (gamepad != null && gamepad.startButton.wasPressedThisFrame);

            if (IsCountingIn)
            {
                UpdateCountIn(gm, pausePressed, dt);
                return;
            }

            if (WatchSequence(gm, keyboard, gamepad, now)) return;

            if (_screen == Page.None)
            {
                if (pausePressed && gm.CurrentState == GameState.Playing) PauseRun(gm);
                return;
            }

            if (_screen == Page.Catch)
            {
                UpdateCatch(keyboard, gamepad, dt);
                return;
            }

            // Played on the page itself: a direction is held to point with, and SPACE to throw
            if (_screen == Page.Curling)
            {
                UpdateCurling(gm, keyboard, gamepad, pausePressed, now);
                return;
            }
            if (_screen == Page.MiniGame)
            {
                UpdateMiniGame(gm, keyboard, gamepad, pausePressed, now);
                return;
            }
            if (_screen == Page.Film)
            {
                UpdateFilm(gm, keyboard, gamepad, pausePressed, now, dt);
                return;
            }

            if (now < _inputLockedUntil) return;

            bool back = pausePressed || (gamepad != null && gamepad.buttonEast.wasPressedThisFrame);
            if (back)
            {
                Disarm();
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

            string row = CurrentItem();
            if (confirm && AsksTwice(gm, row) && !IsArmed(_screen, row))
            {
                Arm(_screen, row, ConfirmText(row));
                return;
            }

            // Any other press takes back the arming of a row; the second one on it does what it says
            if (up || down || leftHeld || rightHeld || confirm) Disarm();

            int horizontal = HorizontalStep(leftHeld, rightHeld, now);
            if (_screen == Page.Receipt || _screen == Page.Credits)
            {
                // One button each, and nothing to step through
                if (confirm) Activate(CurrentItem());
                return;
            }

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
            else if (_screen == Page.Glossary || _screen == Page.Card)
            {
                StepGlossary(horizontal, up ? -1 : down ? 1 : 0, _stepIsRepeat);
            }
            else
            {
                if (up) MoveSelection(-1);
                else if (down) MoveSelection(1);
                if (horizontal != 0 && _screen != Page.Shop && _screen != Page.SledCamp) Adjust(CurrentItem(), horizontal, false, _stepIsRepeat);
            }

            if (confirm) Activate(CurrentItem());
        }

        private void PauseRun(GameManager gm)
        {
            gm.PauseGame();
            PlayUi(SoundId.UiPause);
        }

#if UNITY_WEBGL && !UNITY_EDITOR
        // Whether the browser really holds the pointer (Assets/Plugins/WebGL/WebGLBridge.jslib).
        // Cursor.lockState cannot say: Unity keeps it Locked after the browser lets go, so that
        // the next click on the game locks the pointer again.
        [System.Runtime.InteropServices.DllImport("__Internal")]
        private static extern int IsPointerLocked();

        // Whether the page fills the screen through the page's fullscreen button (same file)
        [System.Runtime.InteropServices.DllImport("__Internal")]
        private static extern int IsFullscreen();

        private bool _pointerWasLocked;
        private bool _wasFullscreen;

        /// <summary>
        /// Pauses the run when the browser frees the mouse or leaves fullscreen in the middle of
        /// it or of the count before it goes on, and says whether it did. A mouse that was never
        /// locked is not let go of: a lock may come during the count, late, or not at all.
        /// The Esc that does either may never reach the game, so
        /// without this the run would go on with no mouse look and no cursor, or with the player
        /// suddenly out of fullscreen. The touch controls never lock the pointer, so on touch only
        /// fullscreen is watched.
        /// </summary>
        private bool WatchBrowserLetGo(GameManager gm)
        {
            bool riding = IsCountingIn || (_screen == Page.None && gm.CurrentState == GameState.Playing);

            // The camera frees the pointer when the player switches to touch mid-run: that is not
            // the browser letting go, so the lock is forgotten, never missed
            bool touch = ControlScheme.Touch;
            if (touch) _pointerWasLocked = false;
            bool locked = riding && !touch && IsPointerLocked() != 0;
            bool fullscreen = riding && IsFullscreen() != 0;
            bool letGo = riding && ((_pointerWasLocked && !locked) || (_wasFullscreen && !fullscreen));
            _pointerWasLocked = locked;
            _wasFullscreen = fullscreen;
            if (letGo && IsCountingIn) StopCountIn();
            else if (letGo) PauseRun(gm);
            return letGo;
        }

        [System.Runtime.InteropServices.DllImport("__Internal")]
        private static extern void KeepEscapeKey(int keep);

        private int _escapeKept = -1;

        /// <summary>
        /// Marks Esc presses as used while Esc does something here: riding, and on the pause,
        /// settings and results pages. A page that shows the game in a frame (the play page does)
        /// can take an unused Esc as the player leaving the game and move the focus away, which
        /// pauses the run, so resuming with Esc would pause it again. The results page keeps Esc
        /// through its first moments too, when Esc does nothing yet, so that an Esc pressed as the
        /// rider is caught cannot take the focus away. On the title Esc does nothing, so it is
        /// left to the page.
        /// </summary>
        private void KeepEscapeWhileUsed(GameManager gm)
        {
            bool used = _screen == Page.None ? gm.CurrentState == GameState.Playing : _screen != Page.Title;
            int keep = used ? 1 : 0;
            if (keep == _escapeKept) return;
            _escapeKept = keep;
            KeepEscapeKey(keep);
        }

        /// <summary>
        /// Clicking away from the game or switching tabs pauses a run. The game keeps running
        /// in the background, so the rider would otherwise ride on with no one steering.
        /// </summary>
        private void OnApplicationFocus(bool hasFocus)
        {
            if (hasFocus || Instance != this) return;

            // The tab may be closed next, and a hidden page draws no more frames to count down in
            if (_gearSaveIn > 0f) SaveGear();

            StopCountIn();
            GameManager gm = GameManager.Instance;
            if (gm != null && _screen == Page.None && gm.CurrentState == GameState.Playing) PauseRun(gm);
        }
#endif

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
            ActivateClicked(screen, id);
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
                case Page.Display:
                    LeaveDisplay();
                    break;
                case Page.Gear:
                case Page.Hat:
                case Page.Clothes:
                case Page.Hair:
                case Page.Goggles:
                case Page.Gloves:
                case Page.Boots:
                case Page.Tint:
                case Page.Picture:
                case Page.Ride:
                    BackFromGear();
                    break;
                case Page.Glossary:
                case Page.Card:
                    BackFromGlossary();
                    break;
                case Page.Shop:
                    LeaveShop(gm);
                    break;
                case Page.SledCamp:
                    LeaveSledCamp(gm);
                    break;
                case Page.Pause:
                    PlayUi(SoundId.UiPause);
                    RideOn(gm);
                    break;
                case Page.GameOver:
                    PlayUi(SoundId.UiBack);
                    gm.ReturnToMenu();
                    break;
                case Page.Receipt:
                    ContinueFromReceipt(gm);
                    break;
                case Page.Credits:
                    PlayUi(SoundId.UiBack);
                    AfterCredits(gm);
                    break;
            }
        }

        private void Activate(string id)
        {
            if (string.IsNullOrEmpty(id)) return;
            GameManager gm = GameManager.Instance;
            if (gm == null || ActivateCurling(id) || ActivateMiniGame(id) || ActivateGlossary(id)) return;

            switch (id)
            {
                case MenuLayout.TitleContinue:
                    ContinueCutOffRun(gm);
                    break;
                case MenuLayout.TitlePlay:
                    StartSelectedMode(gm);
                    break;
                case MenuLayout.TitleEncore:
                    PlayEncore(gm);
                    break;
                case MenuLayout.TitleDifficulty:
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
                    RideOn(gm);
                    break;
                case MenuLayout.PauseRestart:
                    PlayUi(SoundId.UiSelect);
                    gm.StartRun(gm.CurrentMode, gm.CurrentDifficulty);
                    break;
                case MenuLayout.PauseEnd:
                    PlayUi(SoundId.UiSelect);
                    gm.EndRun(RunEndReason.Quit);
                    break;

                case MenuLayout.OverAgain:
                    PlayUi(SoundId.UiSelect);
                    gm.StartRun(gm.CurrentMode, gm.CurrentDifficulty);
                    break;
                case MenuLayout.OverMenu:
                    PlayUi(SoundId.UiBack);
                    gm.ReturnToMenu();
                    break;

                case MenuLayout.SetDisplay:
                    PlayUi(SoundId.UiSelect);
                    Show(Page.Display);
                    break;
                case MenuLayout.ReceiptContinue:
                    ContinueFromReceipt(gm);
                    break;
                case MenuLayout.CreditsSkip:
                    SkipCredits();
                    break;

                case MenuLayout.SetBack:
                    PlayUi(SoundId.UiBack);
                    LeaveSettings();
                    break;
                case MenuLayout.DispBack:
                    LeaveDisplay();
                    break;
                default:
                    if (ActivateShop(gm, id) || ActivateSledCamp(gm, id) || ActivateGear(id)) break;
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
            // Whatever the row came to stand on: one that is not open is never started
            _difficulty = Difficulties.ResolveListed((int)_difficulty, gm.Progress);
            PlayerPrefs.SetInt(LastDifficultyKey, (int)_difficulty);
            gm.StartRun(_mode, _difficulty);
        }

        /// <summary>
        /// Change the value of the row under the cursor: the difficulty or the mode on the title, a slider, toggle
        /// or choice (rider, colour, skin, trail) in settings, a choice on the display page.
        /// </summary>
        private void Adjust(string id, int direction, bool wrap = false, bool repeat = false)
        {
            if (string.IsNullOrEmpty(id) || direction == 0) return;

            if (StepAcrossEncore(id, direction, repeat) || StepAcrossThree(id, direction, repeat) || StepToOtherHalf(id, repeat)) return;
            if (IsGearPage(_screen))
            {
                AdjustGear(id, direction, repeat);
                return;
            }

            switch (id)
            {
                case MenuLayout.TitleMode:
                    // A choice, not a slider: holding the key must not spin through it
                    if (repeat) break;
                    GameManager game = GameManager.Instance;
                    _mode = GameModes.Next(Modes, _mode, direction, game != null ? game.Progress : null);
                    _hintFlash = 0f;
                    RefreshMode();
                    RefreshBoard(_views[Page.Title]);
                    PlayUi(SoundId.UiMove);
                    break;

                case MenuLayout.TitleDifficulty:
                    // A choice too, and whose runs the board lists
                    if (repeat) break;
                    GameManager manager = GameManager.Instance;
                    _difficulty = Difficulties.Next(_difficulty, direction, manager != null ? manager.Progress : null);
                    _hintFlash = 0f;
                    RefreshMode();
                    RefreshBoard(_views[Page.Title]);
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
                    if (GameSettings.Haptics && GameFeedback.Instance != null) GameFeedback.Instance.TestBuzz();
                    break;

                case MenuLayout.SetRider:
                {
                    // A choice, like the mode row: holding the key must not spin through it
                    if (repeat) break;
                    float best = BestDistance();
                    RiderSkinType current = Cosmetics.Resolve(GameSettings.RiderSkin, best);
                    RiderSkinType next = Cosmetics.Next(current, direction, best);
                    if (next == current)
                    {
                        NothingElseUnlocked();
                        break;
                    }
                    GameSettings.RiderSkin = next;
                    AfterSettingChanged();
                    break;
                }
                case MenuLayout.SetColour:
                {
                    if (repeat) break;

                    // Only an outfit made of toy plastic has a colour to change; the hint says which
                    if (!CurrentRider(BestDistance()).UsesToyColor)
                    {
                        NothingElseUnlocked();
                        break;
                    }
                    ToyColor current = Cosmetics.Resolve(GameSettings.RiderColor);
                    ToyColor next = Cosmetics.Next(current, direction);
                    if (next == current)
                    {
                        NothingElseUnlocked();
                        break;
                    }
                    GameSettings.RiderColor = next;
                    AfterSettingChanged();
                    break;
                }
                case MenuLayout.SetSkin:
                {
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

                case MenuLayout.SetDisplay:
                case MenuLayout.SetBack:
                    // Side by side in one row: across goes from the one to the other
                    if (!repeat) MoveSelection(id == MenuLayout.SetDisplay ? 1 : -1);
                    break;

                case MenuLayout.DispView:
                case MenuLayout.DispMotion:
                case MenuLayout.DispLimit:
                case MenuLayout.DispEdges:
                case MenuLayout.DispFps:
                case MenuLayout.DispWeather:
                case MenuLayout.DispFog:
                    if (!repeat) AdjustDisplay(id, direction);
                    break;
            }
        }

        /// <summary>
        /// A choice row with nothing else to pick (one skin unlocked, or a colour for an outfit
        /// that has none): point at the line that says why instead of silently doing nothing.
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
            else if (_screen == Page.Display) RefreshDisplay();
            else if (IsGearPage(_screen)) RefreshGearPage();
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
                NoteFailure(ref _soundFailed, "A menu sound", ex);
            }
        }

        /// <summary>Something the menus can do without (a sound, the rider preview) failed: say so once.</summary>
        private static void NoteFailure(ref bool failed, string what, System.Exception ex)
        {
            if (!failed) Debug.LogWarning("[GameFlowUI] " + what + " failed: " + ex.Message);
            failed = true;
        }

        #endregion
    }
}
