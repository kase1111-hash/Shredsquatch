using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using Shredsquatch.Audio;
using Shredsquatch.Audio.Synth;
using Shredsquatch.Core;
using Shredsquatch.Lifts;
using Shredsquatch.Modes;
using Shredsquatch.Player;
using Shredsquatch.Powerups;
using Shredsquatch.Progression;
using Shredsquatch.Tricks;
using Shredsquatch.Sasquatch;
using Shredsquatch.Slalom;
using Shredsquatch.Throwing;
using Shredsquatch.Town;
using Shredsquatch.Toys;
using Shredsquatch.UI.Layout;
using Shredsquatch.Wildlife;
using Shredsquatch.Yukigassen;

namespace Shredsquatch.UI
{
    /// <summary>
    /// The in-run HUD. Builds itself from HudLayout on its own canvas, so nothing needs wiring in
    /// the scene: distance and best, trick score, last trick and coins, speed (gold while a stomp's boost
    /// runs), the Sasquatch chase meter with a danger tint, the bear meter under it while the rider
    /// chases a bear (the slalom row in its place on a slalom course), trick and combo popups with
    /// the landing's grade, callouts, the grind balance meter, the kicker's "JUMP!", powerup
    /// timers, announcements, the unlock pop-up, the ride's own line (RideNews), how-to prompts, hazard warnings, and the throwing
    /// crosshair with its reload arc and hit marker.
    /// </summary>
    public partial class HUDController : MonoBehaviour
    {
        public static HUDController Instance { get; private set; }

        [Header("Scene texts (replaced by the runtime HUD; only their font is reused)")]
        [SerializeField] private Text _distanceText;
        [SerializeField] private Text _speedText;
        [SerializeField] private Text _trickNameText;
        [SerializeField] private Text _totalTrickScoreText;

        [Header("Popups")]
        [SerializeField] private float _trickPopScale = 1.5f;
        [SerializeField] private float _trickFadeTime = 0.4f;
        [SerializeField] private float _trickDisplayTime = 2f;

        [Header("References")]
        [SerializeField] private PlayerController _player;
        [SerializeField] private TrickController _trickController;
        [SerializeField] private RailGrindController _railController;
        [SerializeField] private SasquatchAI _sasquatch;

        private const float SpeedBarMax = 130f;         // km/h at a full speed bar
        private const float FastSpeed = 100f;           // km/h where the speed bar turns hot
        private const int SortingOrder = 10;

        // Crosshair: the ring draws in while aim is held; a hit shows four ticks for a moment,
        // punched in a little (small enough to stay inside the crosshair's box)
        private const float AimRingScale = 0.72f;
        private const float RingEaseRate = 3f;          // scale per second
        private const float HitMarkSeconds = 0.2f;
        private const float HitPunch = 0.08f;

        // Chase meter colours from the HUD's palette: far off, nearer, close behind (ChaseGaps),
        // and while the Sasquatch is dazed; it is lost in the gold of a reward
        private static readonly Color SafeColor = UiFactory.ToColor(UiColors.Safe);
        private static readonly Color WarningColor = UiFactory.ToColor(UiColors.Warning);
        private static readonly Color DangerColor = UiFactory.ToColor(UiColors.Danger);
        private static readonly Color DazedColor = UiFactory.ToColor(UiColors.Ice);

        // The bear meter, in honey; its caption turns ice while a throw has the bear down and dim
        // once it got away. A tag is announced in the gold of a reward
        private static readonly Color BearColor = UiFactory.ToColor(LabelStyle.BearColor);
        private static readonly Color GotAwayColor = UiFactory.ToColor(UiColors.Dim);
        private static readonly Color RewardColor = UiFactory.ToColor(UiColors.Gold);

        // The landing's grade on the points, the slalom row's caption and bar, and the speed
        private static readonly Color WhiteColor = UiFactory.ToColor(UiColors.White);
        private static readonly Color TeeterColor = UiFactory.ToColor(UiColors.Danger), TeeterDark = new Color(0.25f, 0.02f, 0.02f, 0.9f);
        private static readonly Color AccentColor = UiFactory.ToColor(UiColors.Accent);
        private static readonly Color IceColor = UiFactory.ToColor(UiColors.Ice);
        private static readonly Color DimColor = UiFactory.ToColor(UiColors.Dim);
        private static readonly Color FallenColor = new Color(DimColor.r, DimColor.g, DimColor.b, 0.6f);
        private static readonly Color BearBarColor = UiFactory.ToColor(LabelStyle.BearColor);

        // Runtime HUD, the screen shape it is laid out for, and whether in its version for a phone
        private Canvas _canvas;
        private UiView _view;
        private UiFormat _format;
        private bool _phone;
        private HudLayout.PromptPlace _promptPlace;

        // The phone choice, made the way GameFlowUI makes it for the menus: the browser's main
        // pointer is a finger (WebPage.TouchFirst, asked once in Start and kept) and the screen in
        // CSS px is a phone's (UiFormats.IsPhone). The page's pixel ratio is asked again only when
        // the screen's size changes, since asking makes the browser work out its layout. Outside
        // a web build there is no finger, so the Editor, the desktop and the tests keep the
        // standard HUD
        private bool _coarsePointer;
        private float _pixelRatio = 1f;
        private int _ratioWidth;
        private int _ratioHeight;

        // The speed panel's GOLD SKIS tag is up
        private bool _shownGoldSkis;

        // Player parts, found from _player
        private JumpController _jump;
        private PowerupManager _powerups;
        private CrashHandler _crash;
        private SnowboardPhysics _physics;
        private AchievementManager _achievements;

        // Last values written to the texts, so they are only rebuilt when they change
        private int _shownDistance = -1;
        private int _shownSpeed = -1;
        private int _shownScore = -1;
        private int _shownCoins = -1;
        private int _shownChase = -1;
        private int _shownMultiplierTenths = -1;
        private readonly int[] _shownPowerupTenths = { -1, -1, -1 };

        // The race against the ghost: when the gap is written next, and what was written last
        private float _ghostGapIn;
        private string _shownGhostGap;

        // ...and the mark for a ghost that is not in sight ahead: what it shows (0 nothing, else a look of
        // its own for each kind and side) and how plain it was drawn
        private const int GhostCueSteps = 20;
        private int _shownGhostCue;
        private int _shownGhostCueStep = -1;

        // The ski rescue: the metres to the skier or the lodge, and the tow's row in the bear meter's place
        private float _rescueIn;
        private int _shownRescueMetres = -1;
        private bool _shownRescueTow;
        private bool _showingTow;
        private int _shownTowPercent = -1;

        // Popups
        private string _lastGrindName = "Grind";
        private float _trickTimer;
        private float _trickAge;
        private float _announceTimer;
        private float _announceDuration;
        private float _announceAge;
        private Color _announceColor = Color.white;
        private AnnounceSource _announceSource;
        private int _announceFont;          // the layout's own size for the title, before FitAnnouncement
        private float _promptTimer;

        // The unlock pop-up: what waits for it, with the moment each was unlocked, and the one it is on. Its
        // place as laid out is kept, since it slides in from beside the screen
        private const float LateSeconds = 0.5f;     // shown this long after its sound, it says so again
        private const float LateVolume = 0.55f;
        private const float ToastBeyond = 24f;      // units past the edge when out of sight
        private const float GlintAcross = 13f;
        private readonly UnlockPopup _unlock = new UnlockPopup();
        private readonly Queue<UnlockedAt> _unlocked = new Queue<UnlockedAt>();
        private Achievement _unlockShown;
        private RectTransform _toastRect, _medalRect, _glintRect;
        private Vector2 _toastPlace;

        private readonly struct UnlockedAt
        {
            public readonly Achievement Achievement;
            public readonly float Time;

            public UnlockedAt(Achievement achievement, float time)
            {
                Achievement = achievement;
                Time = time;
            }
        }

        // The score's last row, the score's jump, and the line for what is no trick
        private readonly LastTrickLine _lastTrick = new LastTrickLine();
        private readonly ScorePulse _scorePulse = new ScorePulse();
        private readonly RideNoteLine _rideNote = new RideNoteLine();
        private RectTransform _scoreRect, _lastTrickRect, _chaseHeadRect;
        private Color _rideNoteColor = Color.white;

        // Chase
        private readonly ChaseMeter _chaseMeter = new ChaseMeter();
        private bool _chaseVisible;
        private bool _chasedByWall;     // the panel has the avalanche's name and head
        private ChaseCaption _shownChaseCaption;
        private float _pulse;

        // The landing's grade comes in the same frame as its trick popup, in either order
        private int _popupFrame = -1;
        private int _popupPoints;
        private bool _hasPendingGrade;
        private LandingGrade _pendingGrade;
        private bool _pendingSmooth;
        private bool _pendingAgain;
        private BailReason _pendingBail;
        private int _pendingGradeFrame = -1;
        private int _pendingGradePoints;

        // The stomp's speed boost, and the kicker's "JUMP!": 0 hidden, 1 in the zone, 2 in the PERFECT window,
        // and HeldCue more while the jump is held ("LET GO!")
        private const int HeldCue = 2;
        private bool _shownBoost;
        private int _shownJumpCue;
        private int _shownPush;              // the balance meter's arrow: -1 left, +1 right
        private int _shownTeeter;            // ...and its warning's
        private float _teeterTime;           // seconds the warning has been showing

        // The snow gauntlet's row, there too: YOU and THEM
        private readonly YukigassenMeter _gauntlet = new YukigassenMeter();
        private bool _showingGauntlet;
        private string _shownYou, _shownThem;
        private int _shownGauntletLook = -1;

        // The slalom row, drawn into the bear meter's place while the rider is on a course
        private readonly SlalomMeter _slalom = new SlalomMeter();
        private bool _showingSlalom;
        private string _shownSlalomCaption;
        private int _shownSlalomTenths = -1;
        private int _shownSlalomLook = -1;

        // Bear chase: the meter's state, and what was last written to it
        private readonly BearMeter _bearMeter = new BearMeter();
        private bool _shownBearVisible;
        private BearCaption _shownBearCaption;
        private int _shownBearMetres = -1;

        // Hazards (boulders, gusts): each side clears itself unless refreshed
        private float _hazardLeftTimer;
        private float _hazardRightTimer;

        // Crosshair and hit marker
        private RectTransform _ringRect;
        private RectTransform _hitRect;
        private Image _arcImage;
        private float _ringScale = 1f;
        private float _hitTimer;
        private Color _hitColor = Color.white;
        private ScoreTargetKind _scoreKind;

        private GameManager _gameManager;   // the one subscribed to

        /// <summary>How close the Sasquatch is as a 0-1 danger level (0 beyond ChaseGaps.Danger).</summary>
        public float Danger { get; private set; }

        /// <summary>The chase meter is up: a Sasquatch is hunting, or one has just been lost.</summary>
        public bool IsChaseVisible => _chaseVisible;

        /// <summary>The bear meter is up: a bear chase is on, or one has just got away.</summary>
        public bool IsBearMeterVisible => _bearMeter.Visible;

        /// <summary>The slalom row is up in the bear meter's place: the rider is on a slalom course, or has just finished one.</summary>
        public bool IsSlalomRowVisible => _slalom.Visible;

        /// <summary>An announcement (the big centre text) is up.</summary>
        public bool IsAnnouncing => _announceTimer > 0f;

        /// <summary>
        /// The HUD is in its version for a phone (HudLayout.Build(format, true)): the browser's
        /// main pointer is a finger and the screen is a phone's (UiFormats.IsPhone). WorldLabels
        /// draws its words bigger to match. False outside a web build.
        /// </summary>
        public bool IsPhoneLayout => _phone;

        private void Awake()
        {
            if (Instance == null) Instance = this;
            BuildHud();
        }

        private void Start()
        {
            // Asked once and kept, as the menus do: a touch screen laptop stays a laptop
            _coarsePointer = WebPage.TouchFirst;

            // SetPlayer / SetTrickController / SetSasquatch subscribe when called; this covers
            // references assigned in the Inspector instead
            if (_trickController != null) SubscribeTricks(_trickController);
            if (_railController != null) SubscribeRails(_railController);
            if (_sasquatch != null) SubscribeSasquatch(_sasquatch);
            if (_player != null) AdoptPlayer(_player);

            _gameManager = GameManager.Instance;
            if (_gameManager != null)
            {
                _gameManager.OnStateChanged += HandleStateChanged;
                _gameManager.OnRunStarted += HandleRunStarted;
                _gameManager.OnRunContinued += HandleRunContinued;
                _gameManager.OnReturnedToMenu += HandleReturnedToMenu;
                _gameManager.OnBestDistanceBeaten += HandleBestBeaten;
                _gameManager.OnCoinCollected += HandleCoinCollected;
                _gameManager.OnCoffeeSale += HandleCoffeeSale;
                _gameManager.OnBikeShop += HandleBikeShop;
                _gameManager.OnTargetScored += HandleTargetScored;
                HandleStateChanged(_gameManager.CurrentState);
            }

            // Throws report where they land; a hit shows on the crosshair
            ToyEvents.ShotLandedAt += HandleShotLanded;

            // The animals report what they do: a bear chase starts, is won or gets away
            WildlifeEvents.Happened += HandleWildlife;

            // ...and so do the chase, the slalom courses, the town's traffic and the lifts
            ChaseEvents.Happened += HandleChase;
            SlalomEvents.OnNews += HandleSlalom;
            RescueEvents.OnNews += HandleRescue;
            RideNews.OnNote += HandleRideNote;
            HearDogRace(true);
            TrafficEvents.OnNews += HandleTraffic;
            LiftEvents.OnNews += HandleLift;

            // Subscribe to error recovery events for user-visible feedback
            if (ErrorRecoveryManager.Instance != null)
            {
                ErrorRecoveryManager.Instance.OnRecoveryStarted += OnErrorRecoveryStarted;
            }
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;

            UnsubscribeTricks();
            UnsubscribeRails();
            UnsubscribeSasquatch();
            UnsubscribeCrash();
            UnsubscribePowerups();
            UnsubscribeJump();
            SetAchievementManager(null);
            ToyEvents.ShotLandedAt -= HandleShotLanded;
            WildlifeEvents.Happened -= HandleWildlife;
            ChaseEvents.Happened -= HandleChase;
            SlalomEvents.OnNews -= HandleSlalom;
            RescueEvents.OnNews -= HandleRescue;
            RideNews.OnNote -= HandleRideNote;
            HearDogRace(false);
            TrafficEvents.OnNews -= HandleTraffic;
            LiftEvents.OnNews -= HandleLift;

            if (_gameManager != null)
            {
                _gameManager.OnStateChanged -= HandleStateChanged;
                _gameManager.OnRunStarted -= HandleRunStarted;
                _gameManager.OnRunContinued -= HandleRunContinued;
                _gameManager.OnReturnedToMenu -= HandleReturnedToMenu;
                _gameManager.OnBestDistanceBeaten -= HandleBestBeaten;
                _gameManager.OnCoinCollected -= HandleCoinCollected;
                _gameManager.OnCoffeeSale -= HandleCoffeeSale;
                _gameManager.OnBikeShop -= HandleBikeShop;
                _gameManager.OnTargetScored -= HandleTargetScored;
                _gameManager = null;
            }

            if (ErrorRecoveryManager.Instance != null)
            {
                ErrorRecoveryManager.Instance.OnRecoveryStarted -= OnErrorRecoveryStarted;
            }

            if (_canvas != null) Destroy(_canvas.gameObject);
        }

        private void BuildHud()
        {
            // The scene's four labels are superseded; keep their font so the look stays consistent
            Font font = null;
            HideSceneText(_distanceText, ref font);
            HideSceneText(_speedText, ref font);
            HideSceneText(_trickNameText, ref font);
            HideSceneText(_totalTrickScoreText, ref font);

            try
            {
                _canvas = UiFactory.CreateCanvas("HUD Canvas", SortingOrder);
                _format = UiFormats.ForScreen(Screen.width, Screen.height);
                _promptPlace = PromptPlaceFor(_format, _phone);

                // The standard version: the first frame's WatchFormat switches to the phone's
                // when the screen is a phone's (the pointer is only known from Start)
                _view = UiFactory.Build(HudLayout.Build(_format, _phone, _promptPlace), _canvas.transform, font);
                KeepAnnouncementSize();

                // Nothing on the HUD is clickable; don't let it swallow menu clicks
                var raycaster = _canvas.GetComponent<GraphicRaycaster>();
                if (raycaster != null) raycaster.enabled = false;

                // The reload arc fills round from the top, clockwise, as the next throw gets ready
                _arcImage = _view.Graphic(HudLayout.CrosshairArc);
                if (_arcImage != null)
                {
                    _arcImage.type = Image.Type.Filled;
                    _arcImage.fillMethod = Image.FillMethod.Radial360;
                    _arcImage.fillOrigin = (int)Image.Origin360.Top;
                    _arcImage.fillClockwise = true;
                    _arcImage.fillAmount = 0f;
                }
                _ringRect = _view.Rect(HudLayout.CrosshairRing);
                _hitRect = _view.Rect(HudLayout.CrosshairHit);
                _toastRect = _view.Rect(HudLayout.Toast);
                _medalRect = _view.Rect(HudLayout.ToastMedal);
                _glintRect = _view.Rect(HudLayout.ToastGlint);
                _scoreRect = _view.Rect(HudLayout.Score);
                _lastTrickRect = _view.Rect(HudLayout.LastTrick);
                _chaseHeadRect = _view.Rect(HudLayout.ChaseHead);
                KeepPlaces();
            }
            catch (System.Exception ex)
            {
                // Everything below talks to the view by id, and an empty view ignores every id:
                // a HUD that could not be built costs the player the HUD, not the run
                Debug.LogError("[HUD] Could not build the HUD: " + ex);
                _view = new UiView();
            }
        }

        /// <summary>
        /// Re-place the HUD when the screen changes shape across UiFormats.TallBelowAspect (a
        /// phone turned, a window dragged narrow) or the phone choice changes (a window on a
        /// tablet made phone-sized, the first frame on a phone). Checked in every state, so a
        /// HUD hidden under a menu is right when it shows again. The balance marker is put back
        /// on its track by UpdateMeters each frame, and the popups' punch is only their scale,
        /// which a relayout leaves alone.
        /// </summary>
        private void WatchFormat()
        {
            // A window with no size (minimised) has no shape to follow
            if (_view == null || _view.Root == null || Screen.width <= 0 || Screen.height <= 0) return;

            UiFormat format = UiFormats.ForScreen(Screen.width, Screen.height);
            bool phone = IsPhoneScreen();
            HudLayout.PromptPlace prompt = PromptPlaceFor(format, phone);
            if (format == _format && phone == _phone && prompt == _promptPlace) return;

            _format = format;
            _phone = phone;
            _promptPlace = prompt;
            UiFactory.Relayout(_view, HudLayout.Build(format, phone, prompt));
            KeepAnnouncementSize();
            FitAnnouncement();
            FitPrompt();
            KeepPlaces();
        }

        private static HudLayout.PromptPlace PromptPlaceFor(UiFormat format, bool phone)
        {
            UiLayoutSolver.CanvasSize(Screen.width, Screen.height, out _, out float height, out _);
            return HudLayout.PlaceOf(format, phone, height);
        }

        /// <summary>
        /// After every layout: where the unlock pop-up belongs, as it stands off that while it moves; the marks on
        /// the chase bar, which are the difficulty's; and what a phone says in fewer words.
        /// </summary>
        private void KeepPlaces()
        {
            if (_toastRect != null) _toastPlace = _toastRect.anchoredPosition;
            PlaceChaseMarks();
            _view.SetActive(HudLayout.LastLabel, !_phone);
            KeepRacePlaces();
            ShowLastTrick();
            if (!_unlock.Visible) return;
            WriteUnlock();
            MoveUnlock();
        }

        /// <summary>
        /// Whether the screen is a phone's, by the menus' rule (GameFlowUI.LateUpdate): only with
        /// a finger for a pointer, measured in CSS px, the page's pixel ratio asked again only
        /// when the screen's size has changed.
        /// </summary>
        private bool IsPhoneScreen()
        {
            if (_coarsePointer && (Screen.width != _ratioWidth || Screen.height != _ratioHeight))
            {
                _ratioWidth = Screen.width;
                _ratioHeight = Screen.height;
                _pixelRatio = WebPage.PixelRatio;
            }
            return UiFormats.IsPhone(Screen.width, Screen.height, _pixelRatio, _coarsePointer);
        }

        private static void HideSceneText(Text text, ref Font font)
        {
            if (text == null) return;
            if (font == null) font = text.font;
            text.gameObject.SetActive(false);
        }

        private void Update()
        {
            WatchFormat();

            GameManager gm = GameManager.Instance;
            if (gm == null || gm.CurrentState != GameState.Playing) return;

            float dt = Time.deltaTime;
            UpdateStats(gm);
            UpdateGhostGap(dt);
            UpdateGhostCue();
            UpdateRescue(gm, dt);
            UpdateDogRace(gm, dt);
            UpdateTrickPopup(dt);
            UpdateAnnouncement(dt);
            UpdateMeters();
            UpdatePowerups();
            UpdateChase(dt);
            UpdateEventRow(dt);
            UpdateUnlock(dt);
            UpdateRideNote(dt);
            UpdatePrompt(dt);
            UpdateHazards(dt);
            UpdateCrosshair(dt);
        }

        #region Stats

        private void UpdateStats(GameManager gm)
        {
            RunStats run = gm.CurrentRun;

            int hundredths = UiText.Hundredths(run.Distance);
            if (hundredths != _shownDistance)
            {
                _shownDistance = hundredths;
                _view.SetText(HudLayout.Distance, UiText.KmFromHundredths(hundredths));
            }

            int speed = _player != null ? Mathf.RoundToInt(_player.GetCurrentSpeedKmh()) : 0;

            // A stomp's short speed boost turns the speed gold while it runs
            bool boost = _physics != null && _physics.GetSpeedScale(SpeedSource.Stomp) > 1.001f;
            if (speed != _shownSpeed || boost != _shownBoost)
            {
                if (speed != _shownSpeed) _view.SetText(HudLayout.Speed, UiText.Whole(speed));
                if (boost != _shownBoost) _view.SetTextColor(HudLayout.Speed, boost ? RewardColor : WhiteColor);
                _shownSpeed = speed;
                _shownBoost = boost;
                _view.SetFill(HudLayout.SpeedBar, speed / SpeedBarMax);
                _view.SetFillColor(HudLayout.SpeedBar,
                    boost ? RewardColor : (speed >= FastSpeed ? AccentColor : IceColor));
            }

            // In a dogsled race the score's place is the last lap's (HUDController.DogRace)
            if (!_inRace && run.TrickScore != _shownScore)
            {
                _scorePulse.On(_shownScore, run.TrickScore);
                _shownScore = run.TrickScore;
                _view.SetText(HudLayout.Score, UiText.Number(run.TrickScore));
            }
            float dt = Time.deltaTime;
            if (_scorePulse.Update(dt)) SetScale(_scoreRect, _scorePulse.Scale);
            if (_lastTrick.Update(dt)) ColourLastTrick();

            // The coins still held: a coffee is paid from them
            int coins = run.CoinsHeld;
            if (coins != _shownCoins)
            {
                _shownCoins = coins;
                _view.SetText(HudLayout.Coins, UiText.Whole(coins));
            }

            // What a trick landed right now would be multiplied by: the Golden Board while it
            // lasts and the coin bonus once earned. Shown on the score's caption while above x1.
            float multiplier = run.CoinTrickMultiplier * (_powerups != null ? _powerups.TrickMultiplier : 1f);
            int multiplierTenths = Mathf.RoundToInt(multiplier * 10f);
            if (!_inRace && multiplierTenths != _shownMultiplierTenths)
            {
                _shownMultiplierTenths = multiplierTenths;
                bool boosted = multiplierTenths > 10;
                _view.SetText(HudLayout.ScoreLabel,
                    boosted ? HudLayout.ScoreCaption + " " + UiText.Times(multiplier) : HudLayout.ScoreCaption);
                _view.SetTextColor(HudLayout.ScoreLabel, UiFactory.ToColor(boosted ? UiColors.Gold : UiColors.Dim));
            }
        }

        /// <summary>A trick, or a fall, paid in full: the score's last row.</summary>
        private void HandleTrickScored(LastTrick trick)
        {
            if (_view != null && !_inRace && _lastTrick.On(trick)) ShowLastTrick();
        }

        private void ShowLastTrick()
        {
            if (_inRace) return;
            _view.SetText(HudLayout.LastTrick, LastTrickLine.Text(_lastTrick.Points, _phone));

            // The mark, and its caption where there is one, in the ice a smooth trick is told in
            Color mark = _lastTrick.Smooth && !_lastTrick.Dimmed ? IceColor : DimColor;
            _view.SetColor(HudLayout.LastIcon, mark);
            _view.SetTextColor(HudLayout.LastLabel, mark);
            ColourLastTrick();
        }

        private void ColourLastTrick()
        {
            Color plain = _lastTrick.Points <= 0 ? DimColor : _lastTrick.Dimmed ? FallenColor : WhiteColor;
            _view.SetTextColor(HudLayout.LastTrick, Color.Lerp(plain, RewardColor, _lastTrick.Gold));
            SetScale(_lastTrickRect, _lastTrick.Scale);
        }

        private static void SetScale(RectTransform rect, float scale)
        {
            if (rect != null) rect.localScale = new Vector3(scale, scale, 1f);
        }

        /// <summary>
        /// Where the mode's name stands, how far the ghost really is: rewritten a few times a second, so
        /// it can be read, and only when it has changed.
        /// </summary>
        private void UpdateGhostGap(float dt)
        {
            GhostRace race = GhostRace.Instance;
            if (race == null || !race.IsRacing) return;

            _ghostGapIn -= dt;
            if (_ghostGapIn > 0f) return;
            _ghostGapIn = GhostText.RefreshSeconds;

            GhostStanding standing = race.Standing;
            string gap = standing.IsOver
                ? GhostText.Beaten(standing.BeatenBy)
                : GhostText.Gap(standing.GapMetres, standing.GapSeconds);
            if (gap == _shownGhostGap) return;
            _shownGhostGap = gap;
            _view.SetText(HudLayout.ModeLabel, gap);
            _view.SetTextColor(HudLayout.ModeLabel, standing.IsOver ? RewardColor
                : GhostText.IsLevel(standing.GapMetres) ? WhiteColor
                : standing.GapMetres > 0.0 ? WarningColor : SafeColor);
        }

        /// <summary>
        /// The mark for a ghost one does not see down the slope (GhostCue), under the rider on the side it
        /// is on: pointing back while the rider is ahead of it, and out to the side while they are level.
        /// </summary>
        private void UpdateGhostCue()
        {
            GhostRace race = GhostRace.Instance;
            GhostCueKind kind = race != null && race.IsRacing ? race.Cue.Kind : GhostCueKind.None;
            int side = kind != GhostCueKind.None ? race.CueSide : 0;
            int look = kind == GhostCueKind.None ? 0 : side * (kind == GhostCueKind.Behind ? 2 : 1);
            if (look != _shownGhostCue)
            {
                _shownGhostCue = look;
                _shownGhostCueStep = -1;
                _view.SetActive(HudLayout.GhostCueLeft, look < 0);
                _view.SetActive(HudLayout.GhostCueRight, look > 0);
                RectTransform turned = _view.Rect(side < 0 ? HudLayout.GhostCueLeftArrow : HudLayout.GhostCueRightArrow);
                if (look != 0 && turned != null)
                {
                    // The sprite points to the right
                    float angle = kind == GhostCueKind.Behind ? -90f : side < 0 ? 180f : 0f;
                    turned.localRotation = Quaternion.Euler(0f, 0f, angle);
                }
            }
            if (look == 0) return;

            int step = Mathf.RoundToInt((float)race.Cue.Strength * GhostCueSteps);
            if (step == _shownGhostCueStep) return;
            _shownGhostCueStep = step;
            float share = step / (float)GhostCueSteps;
            Color arrow = IceColor, panel = UiFactory.ToColor(UiColors.Panel);
            arrow.a *= share;
            panel.a *= share;
            _view.SetColor(side < 0 ? HudLayout.GhostCueLeft : HudLayout.GhostCueRight, panel);
            _view.SetColor(side < 0 ? HudLayout.GhostCueLeftArrow : HudLayout.GhostCueRightArrow, arrow);
        }

        /// <summary>
        /// A ski rescue: where the mode's name stands, how far it is to the next skier or, with one on the
        /// sled, to the lodge, and an arrow to the side the skier is on while they are off the rider's line.
        /// </summary>
        private void UpdateRescue(GameManager gm, float dt)
        {
            RescueDirector rescue = RescueDirector.Instance;
            if (rescue == null || !rescue.IsOn) return;

            RescueRun run = rescue.Run;
            if (run.Placed && Mathf.Abs(rescue.SkierAside) > RescueText.ArrowBeyond)
            {
                ShowHazard(rescue.SkierAside < 0f, rescue.SkierAside > 0f, RescueText.Arrow);
            }

            _rescueIn -= dt;
            if (_rescueIn > 0f) return;
            _rescueIn = RescueText.RefreshSeconds;

            bool tow = run.State != RescueState.Searching;
            double metres = tow ? run.MetresToGo : run.MetresToSkier;
            int shown = RescueText.Shown(metres);
            if (shown == _shownRescueMetres && tow == _shownRescueTow) return;
            _shownRescueMetres = shown;
            _shownRescueTow = tow;
            _view.SetActive(HudLayout.ModeLabel, true);
            _view.SetText(HudLayout.ModeLabel, tow ? RescueText.ToLodge(metres) : RescueText.ToSkier(metres));
            _view.SetTextColor(HudLayout.ModeLabel, tow ? SafeColor : AccentColor);
        }

        // The storm's name with the wind's arrows, for every wind there is, and the one that is up
        private string[] _windLabels;
        private int _shownWind;

        /// <summary>
        /// Storm Mode's wind, as arrows on the line under the distance: the way it pushes (+ = right), and
        /// as many as it is strong, up to WindText.Most. 0 for none. Call it as often as you like.
        /// </summary>
        public void ShowWind(int wind)
        {
            wind = Mathf.Clamp(wind, -WindText.Most, WindText.Most);
            if (_view == null || _windLabels == null || wind == _shownWind) return;
            _shownWind = wind;
            _view.SetText(HudLayout.ModeLabel, _windLabels[wind + WindText.Most]);
            _view.SetTextColor(HudLayout.ModeLabel, Mathf.Abs(wind) > 1 ? WarningColor : AccentColor);
        }

        private void HandleRunStarted()
        {
            GameManager gm = GameManager.Instance;
            _coinBonusTold = false;

            _shownDistance = _shownSpeed = _shownScore = _shownCoins = _shownChase = _shownMultiplierTenths = -1;

            // The unlock pop-up is deliberately left alone: a run ended by RESTART has no results screen,
            // so what it unlocked is shown as the next run begins (see HandleStateChanged)

            Difficulty difficulty = gm != null ? gm.CurrentDifficulty : Difficulty.Normal;
            float best = gm != null ? gm.Progress.BestDistanceOn(difficulty) : 0f;
            _view.SetText(HudLayout.Best, best > 0f ? "BEST " + UiText.Km(best) : "FIRST RUN");
            _view.SetTextColor(HudLayout.Best, UiFactory.ToColor(UiColors.Dim));

            GameMode mode = gm != null ? gm.CurrentMode : GameMode.Standard;
            if (mode == GameMode.Rescue)
            {
                _view.SetText(HudLayout.Best, RescueText.Best(gm.Progress.BestRescuedOn(difficulty), gm.Progress.BestRescueScoreOn(difficulty)));
            }
            string label = DifficultyText.Hud(mode, difficulty);
            _view.SetActive(HudLayout.ModeLabel, label.Length > 0);
            _view.SetText(HudLayout.ModeLabel, label);
            _view.SetTextColor(HudLayout.ModeLabel, AccentColor);
            StartDogRace(gm, mode, difficulty);
            _windLabels = mode == GameMode.Storm ? WindText.Labels(label) : null;
            _shownWind = 0;
            _shownGhostGap = null;
            _ghostGapIn = GhostText.RefreshSeconds;
            _shownRescueMetres = -1;
            _rescueIn = RescueText.RefreshSeconds;
            _chaseMeter.Gaps = ChaseGaps.For(difficulty);
            PlaceChaseMarks();
            _lastTrick.Reset();
            ShowLastTrick();

            ResetTransients();
        }

        /// <summary>A run that was cut off is ridden on: what it was told before is not news again, and its best still stands.</summary>
        private void HandleRunContinued(KeptRun run)
        {
            _coinBonusTold = _gameManager.CurrentRun.CoinBonusActive;
            _lastTrick.Reset(_gameManager.CurrentRun.BestTrick);
            ShowLastTrick();
            if (run.BestBeaten) ShowBestBeaten();
        }

        /// <summary>
        /// Back on the title (error recovery comes here too): nothing from the run may be left
        /// up, half way through, when the next one starts.
        /// </summary>
        private void HandleReturnedToMenu()
        {
            ResetTransients();
        }

        /// <summary>Everything transient starts clean: popups, meters, warnings, the chase and the crosshair.</summary>
        private void ResetTransients()
        {
            _trickTimer = 0f;
            HideTrickPopup();
            _view.SetActive(HudLayout.Combo, false);
            _announceTimer = 0f;
            _view.SetActive(HudLayout.Announce, false);
            _view.SetActive(HudLayout.AnnounceSub, false);
            _rideNote.Clear();
            _view.SetActive(HudLayout.RideNote, false);
            _scorePulse.Reset();
            SetScale(_scoreRect, 1f);
            _promptTimer = 0f;
            _view.SetActive(HudLayout.Prompt, false);
            _view.SetActive(HudLayout.Balance, false);
            _view.SetActive(HudLayout.JumpCue, false);
            _shownJumpCue = 0;
            _view.SetActive(HudLayout.BalancePushLeft, false);
            _view.SetActive(HudLayout.BalancePushRight, false);
            _shownPush = 0;
            ShowTeeter(0);
            _view.SetActive(HudLayout.GhostCueLeft, false);
            _view.SetActive(HudLayout.GhostCueRight, false);
            _shownGhostCue = 0;
            ClearHazards();

            // No grade left waiting, and the speed back to its own colours
            _hasPendingGrade = false;
            _popupFrame = -1;
            _shownBoost = false;
            _view.SetTextColor(HudLayout.Speed, WhiteColor);
            _view.SetTextColor(HudLayout.TrickName, WhiteColor);
            _view.SetTextColor(HudLayout.TrickPoints, WhiteColor);

            // The Sasquatch goes back into hiding at the start of every run
            _chaseMeter.Reset();
            ResetChasePanel();

            // ...and any slalom row with it
            _slalom.Reset();
            _gauntlet.Reset();
            _showingGauntlet = false;
            _view.SetTextColor(HudLayout.BearDistance, WhiteColor);
            _showingSlalom = false;
            _shownSlalomCaption = null;
            _shownSlalomTenths = -1;
            _shownSlalomLook = -1;
            _showingTow = false;
            _view.SetFillColor(HudLayout.BearBar, BearBarColor);

            // ...and every bear chase with it
            _bearMeter.Reset();
            _shownBearVisible = false;
            _shownBearMetres = -1;
            _shownBearCaption = BearCaption.Bear;
            _view.SetActive(HudLayout.BearPanel, false);
            _view.SetText(HudLayout.BearLabel, HudLayout.BearName);
            _view.SetTextColor(HudLayout.BearLabel, BearColor);
            _view.SetFill(HudLayout.BearBar, 0f);
            _announceSource = AnnounceSource.General;

            for (int i = 0; i < HudLayout.PowerupRows.Length; i++)
            {
                _view.SetActive(HudLayout.PowerupRows[i], false);
                _shownPowerupTenths[i] = -1;
            }

            // ...and the gold skis' tag: a run starts without them
            ShowGoldSkis(false);

            ResetCrosshair();
        }

        private void ShowBestBeaten()
        {
            _view.SetText(HudLayout.Best, "NEW BEST!");
            _view.SetTextColor(HudLayout.Best, UiFactory.ToColor(UiColors.Gold));
        }

        private void HandleBestBeaten()
        {
            ShowBestBeaten();
            Announce("NEW BEST!", "Every metre from here is a record", 2.5f, UiFactory.ToColor(UiColors.Gold));
        }

        private void HandleCoinCollected(int coins)
        {
            TellCoinBonus();
        }

        // Once a run: as the coin that starts it is picked up, or back on the snow after winning enough of them at curling. A
        // race is not about tricks, and a lap's coins would put this over the lap's own line
        private void TellCoinBonus()
        {
            if (_inRace || _coinBonusTold || _gameManager == null || !_gameManager.CurrentRun.CoinBonusActive) return;
            _coinBonusTold = true;
            Announce("COIN BONUS!", HudLayout.CoinBonusLine(Constants.Score.CoinBonusCoins), 3f, UiFactory.ToColor(UiColors.Gold));
        }

        private bool _coinBonusTold;

        private void HandleCoffeeSale(CoffeeSale sale)
        {
            // A sale has its receipt; only a rider short of coins needs telling
            if (sale != CoffeeSale.TooPoor || _gameManager == null) return;
            ShowPrompt(CoffeeText.TooPoor(_gameManager.CurrentRun.CoinsHeld));
        }

        private void HandleBikeShop(BikeSale has)
        {
            // The shop has a page for a rider who can buy; one who cannot yet is told how far off it is
            if (has != BikeSale.TooPoor || _gameManager == null) return;
            ShowPrompt(BikeShopText.TooPoor(BikeShopRules.Saved(_gameManager.Progress.Purse, _gameManager.CurrentRun.CoinsHeld)));
        }

        /// <summary>
        /// Up again over the stopped slope for the 3, 2, 1 before the ride goes on (GameFlowUI), with the numbers
        /// of the run as it stands, or away again under the pause page.
        /// </summary>
        public void ShowForCountIn(bool on)
        {
            if (_canvas == null || _gameManager == null || _gameManager.CurrentState != GameState.Paused) return;
            if (_canvas.gameObject.activeSelf != on) _canvas.gameObject.SetActive(on);
            if (on) UpdateStats(_gameManager);
        }

        private void HandleStateChanged(GameState state)
        {
            // Only during the run. Under the pause menu its frozen popups would sit behind the
            // menu's own text, and the pause screen repeats the numbers that matter
            bool visible = state == GameState.Playing;
            if (_canvas != null && _canvas.gameObject.activeSelf != visible)
            {
                _canvas.gameObject.SetActive(visible);
            }
            if (visible) TellCoinBonus();

            if (state == GameState.GameOver)
            {
                // The results screen lists what the run unlocked; don't repeat it next run
                _unlocked.Clear();
                _unlock.Clear();
                _unlockShown = null;
                _view.SetActive(HudLayout.Toast, false);
            }
        }

        #endregion

        #region Tricks and grinds

        private void ShowTrick(string trickName, int points)
        {
            _view.SetText(HudLayout.TrickName, trickName);
            _view.SetText(HudLayout.TrickPoints, "+" + UiText.Number(points));
            _view.SetTextColor(HudLayout.TrickName, WhiteColor);
            _view.SetTextColor(HudLayout.TrickPoints, WhiteColor);
            _view.SetActive(HudLayout.TrickName, true);
            _view.SetActive(HudLayout.TrickPoints, true);

            _trickTimer = _trickDisplayTime;
            _trickAge = 0f;

            // The landing's grade may have come first this frame
            _popupFrame = Time.frameCount;
            _popupPoints = points;
            if (_hasPendingGrade && _pendingGradeFrame == _popupFrame)
            {
                _hasPendingGrade = false;
                ShowGrade(_pendingGrade, _pendingSmooth, _pendingAgain);
            }

            AnimateTrickPopup();
        }

        /// <summary>
        /// A word over the trick slot ("PERFECT POP", "SKETCHY"), with "+points" under it when
        /// points > 0. Shown 1.2 s; the next trick popup replaces it.
        /// </summary>
        public void ShowCallout(string word, int points)
        {
            ShowCallout(word, points, WhiteColor);
        }

        private void ShowCallout(string word, int points, Color color)
        {
            if (_view == null || string.IsNullOrEmpty(word)) return;

            _view.SetText(HudLayout.TrickName, word);
            _view.SetTextColor(HudLayout.TrickName, color);
            _view.SetActive(HudLayout.TrickName, true);
            bool paid = points > 0;
            if (paid)
            {
                _view.SetText(HudLayout.TrickPoints, "+" + UiText.Number(points));
                _view.SetTextColor(HudLayout.TrickPoints, WhiteColor);
            }
            _view.SetActive(HudLayout.TrickPoints, paid);

            // Not a trick's popup: a grade that follows does not rewrite it
            _popupFrame = -1;
            _trickTimer = LandingText.CalloutSeconds;
            _trickAge = 0f;
            AnimateTrickPopup();
        }

        /// <summary>
        /// How the landing went (TrickController.OnLanded): a stomp, a smooth trick, a sketchy landing or a trick
        /// marked down is written on the popup of the trick it paid, which comes in the same frame, before or after this.
        /// A sketchy landing or a bail with no popup gets its own callout.
        /// </summary>
        private void HandleLanded(LandingResult result)
        {
            if (_view == null) return;
            LandingGrade grade = result.Grade;
            if (grade == LandingGrade.Clean && !result.Smooth && !result.MarkedDown) return;

            _pendingBail = result.Bail;
            if (_popupFrame == Time.frameCount)
            {
                ShowGrade(grade, result.Smooth, result.MarkedDown);
                return;
            }

            _hasPendingGrade = true;
            _pendingGrade = grade;
            _pendingSmooth = result.Smooth;
            _pendingAgain = result.MarkedDown;
            _pendingGradeFrame = Time.frameCount;
            _pendingGradePoints = result.Points;
        }

        /// <summary>Write the grade on the trick popup that is up: "+1,234  STOMPED!" in gold, "SKETCHY" in amber, a clean "SMOOTH" in ice blue, a clean "AGAIN" dim.</summary>
        private void ShowGrade(LandingGrade grade, bool smooth, bool again)
        {
            if (grade == LandingGrade.Crash)
            {
                ShowBail(_pendingBail);
                return;
            }

            _view.SetText(HudLayout.TrickPoints, LandingText.Points(_popupPoints, grade, smooth, again));
            _view.SetTextColor(HudLayout.TrickPoints, grade == LandingGrade.Stomp ? RewardColor
                : grade == LandingGrade.Sketchy ? WarningColor : again ? DimColor : IceColor);
            _view.SetActive(HudLayout.TrickPoints, true);
        }

        /// <summary>A grade whose popup never came: its word alone, once the frame it came in is over.</summary>
        private void ShowPendingGrade()
        {
            if (!_hasPendingGrade || _pendingGradeFrame == Time.frameCount) return;
            _hasPendingGrade = false;

            switch (_pendingGrade)
            {
                case LandingGrade.Stomp:
                    ShowCallout(LandingText.Stomped, _pendingGradePoints, RewardColor);
                    break;
                case LandingGrade.Sketchy:
                    ShowCallout(LandingText.Sketchy, 0, WarningColor);
                    break;
                case LandingGrade.Crash:
                    ShowBail(_pendingBail);
                    break;
            }
        }

        // "BAIL", and under it what went wrong
        private void ShowBail(BailReason reason)
        {
            ShowCallout(LandingText.Bail, 0, DangerColor);
            _trickTimer = LandingText.BailSeconds;
            string why = LandingText.Reason(reason);
            if (why == null) return;
            _view.SetText(HudLayout.TrickPoints, why);
            _view.SetTextColor(HudLayout.TrickPoints, WhiteColor);
            _view.SetActive(HudLayout.TrickPoints, true);
        }

        private void HandlePerfectPop(int points)
        {
            ShowCallout(LandingText.PerfectPop, points, RewardColor);
        }

        /// <summary>
        /// Pop up a bonus that was scored outside the trick system (a boulder hop, a close call).
        /// </summary>
        public void ShowBonus(string bonusName, int points)
        {
            if (_view == null) return;
            if (points > 0) ShowTrick(bonusName, points);
            else ShowCallout(bonusName, 0);
        }

        private void CacheGrindName(string railName)
        {
            _lastGrindName = railName;
        }

        // The whole of a long rail: its points come straight after, under these words
        private void NameWholeRail(float metres)
        {
            _lastGrindName = "WHOLE RAIL!";
        }

        // Off one rail and caught by the other: said at once, while the grind goes on
        private void ShowSecondRail(int points)
        {
            ShowTrick("SECOND RAIL!", points);
        }

        private void ShowGrindScore(int points)
        {
            // Rail grinds and box slides score outside TrickController, so pop them up here
            if (points <= 0) return;
            bool transfer = _railController != null && _railController.LastWasTransfer;
            ShowTrick(transfer ? LandingText.RailToRail : _lastGrindName, points);
            if (_railController != null && _railController.LastWasMarkedDown)
            {
                _view.SetText(HudLayout.TrickPoints, LandingText.Points(points, LandingGrade.Clean, false, true));
                _view.SetTextColor(HudLayout.TrickPoints, DimColor);
            }
        }

        private void ShowGrindFail()
        {
            // Which way it went, so that the next time they know what to push against
            int side = _railController != null ? _railController.LastFallSide : 0;
            _view.SetText(HudLayout.TrickName, side == 0 ? "Slipped off" : side < 0 ? "Tipped off left" : "Tipped off right");
            // A fall off a long line keeps the metres ridden
            int kept = _railController != null ? _railController.LastFailPoints : 0;
            _view.SetText(HudLayout.TrickPoints, kept > 0 ? "+" + UiText.Number(kept) : "no points");
            _view.SetActive(HudLayout.TrickName, true);
            _view.SetActive(HudLayout.TrickPoints, true);
            _trickTimer = 1.2f;
            _trickAge = 0f;
            AnimateTrickPopup();
        }

        private void UpdateCombo(int comboCount)
        {
            bool show = comboCount > 1 && !_inRace;
            if (show) _view.SetText(HudLayout.Combo, "x" + comboCount + " COMBO");
            _view.SetActive(HudLayout.Combo, show);
        }

        private void HandleComboEnded(int comboCount)
        {
            _view.SetActive(HudLayout.Combo, false);
        }

        private void UpdateTrickPopup(float dt)
        {
            ShowPendingGrade();
            if (_trickTimer <= 0f) return;

            _trickTimer -= dt;
            _trickAge += dt;

            if (_trickTimer <= 0f)
            {
                HideTrickPopup();
            }
            else
            {
                AnimateTrickPopup();
            }
        }

        /// <summary>
        /// Punch the trick text in with a little overshoot, then fade it out at the end.
        /// </summary>
        private void AnimateTrickPopup()
        {
            float punch = Mathf.Exp(-9f * _trickAge) * Mathf.Cos(16f * _trickAge);
            float scale = 1f + (_trickPopScale - 1f) * punch;
            float alpha = _trickFadeTime > 0f ? Mathf.Clamp01(_trickTimer / _trickFadeTime) : 1f;

            SetPopupStyle(_view.Label(HudLayout.TrickName), scale, alpha);
            SetPopupStyle(_view.Label(HudLayout.TrickPoints), scale, alpha);
            SetPopupStyle(_view.Label(HudLayout.Combo), scale, 1f);
        }

        private static void SetPopupStyle(Text text, float scale, float alpha)
        {
            if (text == null) return;

            text.rectTransform.localScale = new Vector3(scale, scale, 1f);
            Color color = text.color;
            if (!Mathf.Approximately(color.a, alpha))
            {
                color.a = alpha;
                text.color = color;
            }
        }

        private void HideTrickPopup()
        {
            _view.SetActive(HudLayout.TrickName, false);
            _view.SetActive(HudLayout.TrickPoints, false);
            SetPopupStyle(_view.Label(HudLayout.Combo), 1f, 1f);
        }

        #endregion

        #region Announcements, toasts and prompts

        /// <summary>
        /// Big centre-top text for moments that matter: the Sasquatch appearing, a new best, a wipeout.
        /// </summary>
        public void Announce(string title, string subtitle = null, float seconds = 2.5f)
        {
            Announce(title, subtitle, seconds, Color.white);
        }

        public void Announce(string title, string subtitle, float seconds, Color color)
        {
            if (_view == null) return;

            _announceSource = AnnounceSource.General;
            _announceColor = color;
            _announceDuration = Mathf.Max(0.5f, seconds);
            _announceTimer = _announceDuration;
            _announceAge = 0f;

            _view.SetText(HudLayout.Announce, title ?? string.Empty);
            _view.SetActive(HudLayout.Announce, true);
            FitAnnouncement();

            bool hasSubtitle = !string.IsNullOrEmpty(subtitle);
            if (hasSubtitle) _view.SetText(HudLayout.AnnounceSub, subtitle);
            _view.SetActive(HudLayout.AnnounceSub, hasSubtitle);

            AnimateAnnouncement();
        }

        /// <summary>The title's font size as laid out, asked for after every layout, before a long title shrinks it.</summary>
        private void KeepAnnouncementSize()
        {
            Text title = _view.Label(HudLayout.Announce);
            if (title != null) _announceFont = title.fontSize;
        }

        /// <summary>Write a title too long for its box smaller (AnnounceRules.TitleSize), and any other at the layout's size.</summary>
        private void FitAnnouncement()
        {
            Text title = _view.Label(HudLayout.Announce);
            if (title == null) return;
            int size = AnnounceRules.TitleSize(_announceFont, title.rectTransform.rect.width, title.text.Length);
            if (title.fontSize != size) title.fontSize = size;
        }

        /// <summary>
        /// Announce for someone, if the slot may be theirs: the last line wins, but an animal's
        /// never covers the Sasquatch's while that is up (AnnounceRules). True when it showed.
        /// Shown only if AnnounceRules.MayReplace(IsAnnouncing, the current line's source, source).
        /// </summary>
        public bool AnnounceAs(AnnounceSource source, string title, string subtitle, float seconds, Color color)
        {
            if (_view == null || !AnnounceRules.MayReplace(IsAnnouncing, _announceSource, source)) return false;

            Announce(title, subtitle, seconds, color);
            _announceSource = source;
            return true;
        }

        private void UpdateAnnouncement(float dt)
        {
            if (_announceTimer <= 0f) return;

            _announceTimer -= dt;
            _announceAge += dt;

            if (_announceTimer <= 0f)
            {
                _view.SetActive(HudLayout.Announce, false);
                _view.SetActive(HudLayout.AnnounceSub, false);
            }
            else
            {
                AnimateAnnouncement();
            }
        }

        private void AnimateAnnouncement()
        {
            float punch = Mathf.Exp(-7f * _announceAge) * Mathf.Cos(12f * _announceAge);
            float scale = 1f + 0.35f * punch;
            float alpha = Mathf.Clamp01(_announceTimer / 0.4f);

            Text title = _view.Label(HudLayout.Announce);
            if (title != null)
            {
                title.rectTransform.localScale = new Vector3(scale, scale, 1f);
                title.color = new Color(_announceColor.r, _announceColor.g, _announceColor.b, alpha);
            }

            Text subtitle = _view.Label(HudLayout.AnnounceSub);
            if (subtitle != null)
            {
                Color color = subtitle.color;
                color.a = alpha;
                subtitle.color = color;
            }
        }

        /// <summary>
        /// An achievement was unlocked: it waits for the pop-up, which comes at once on the slope, and with the
        /// ride again after whatever it was unlocked in (a mini game, a shop).
        /// </summary>
        private void HandleAchievementUnlocked(Achievement achievement)
        {
            if (achievement == null || _view == null) return;

            // The coffee that ends the run says nothing of what it unlocks: the results page does
            GameManager gm = GameManager.Instance;
            if (gm != null && gm.LastSale == CoffeeSale.SoldAndDone) return;

            _unlocked.Enqueue(new UnlockedAt(achievement, Time.unscaledTime));
            _unlock.Add();
        }

        private void UpdateUnlock(float dt)
        {
            switch (_unlock.Update(dt))
            {
                case UnlockStep.Shown:
                {
                    if (_unlocked.Count == 0) break;
                    UnlockedAt next = _unlocked.Dequeue();
                    _unlockShown = next.Achievement;
                    WriteUnlock();
                    _view.SetActive(HudLayout.Toast, true);

                    // Its sound was played as it was unlocked; one that had to wait gets a quieter one with it
                    if (Time.unscaledTime - next.Time > LateSeconds && AudioManager.Instance != null)
                    {
                        AudioManager.Instance.Play(SoundId.Achievement, LateVolume);
                    }
                    break;
                }

                case UnlockStep.Turned:
                    WriteUnlock();
                    break;

                case UnlockStep.Hidden:
                    _view.SetActive(HudLayout.Toast, false);
                    _unlockShown = null;
                    break;
            }
            if (_unlock.Visible) MoveUnlock();
        }

        /// <summary>
        /// The side of the pop-up that is up: the achievement and what it was for, or how many there are and the one
        /// to go for next, with how far along it is.
        /// </summary>
        private void WriteUnlock()
        {
            if (_unlockShown == null) return;

            string title, name, sub;
            if (!_unlock.ShowsNext || _achievements == null)
            {
                title = _phone ? HudLayout.UnlockTitleShort : HudLayout.UnlockTitle;
                name = _unlockShown.Name;
                sub = _phone && AchievementGoals.TryFind(_unlockShown.Id, out AchievementGoals.Goal done) ? done.Short : _unlockShown.Description;
            }
            else
            {
                _achievements.CountUnlocked(out int unlocked, out int total);
                title = HudLayout.UnlockCount(unlocked, total, _phone);
                if (_achievements.TryNextGoal(_unlockShown.Id, out Achievement next, out AchievementGoals.Goal goal, out string progress))
                {
                    name = HudLayout.UnlockNext + next.Name;
                    sub = _phone ? progress ?? goal.Short : AchievementGoals.Line(next.Description, progress);
                }
                else
                {
                    // What only turns up by chance is never named, but it is missing all the same
                    name = unlocked >= total ? HudLayout.UnlockAll : HudLayout.UnlockNearly;
                    sub = unlocked >= total ? HudLayout.UnlockAllSub : HudLayout.UnlockNearlySub;
                }
            }
            _view.SetText(HudLayout.ToastTitle, title);
            _view.SetText(HudLayout.ToastText, name);
            _view.SetText(HudLayout.ToastSub, sub);
        }

        /// <summary>
        /// In from the screen's edge it stands at, and turned over about its own middle, though it hangs from a corner.
        /// </summary>
        private void MoveUnlock()
        {
            if (_toastRect == null) return;

            Vector2 size = _toastRect.sizeDelta, pivot = _toastRect.pivot;
            float away = (1f - _unlock.Slide) * (size.x + Mathf.Abs(_toastPlace.x) + ToastBeyond);
            _toastRect.anchoredPosition = _toastPlace
                + new Vector2(pivot.x < 0.5f ? -away : away, (0.5f - pivot.y) * size.y * (1f - _unlock.Turn));
            _toastRect.localScale = new Vector3(1f, _unlock.Turn, 1f);
            SetScale(_medalRect, _unlock.Medal);

            float glint = _unlock.Glint;
            bool gleams = glint >= 0f;
            _view.SetActive(HudLayout.ToastGlint, gleams);
            if (!gleams || _glintRect == null) return;
            _glintRect.anchoredPosition = new Vector2(Mathf.Lerp(-GlintAcross, GlintAcross, glint), Mathf.Lerp(GlintAcross, -GlintAcross, glint));
            SetScale(_glintRect, Mathf.Sin(Mathf.PI * glint));
        }

        /// <summary>A gap cleared, a moose dodged, an animal seen for the first time: a line of its own under the trick's.</summary>
        private void HandleRideNote(RideNote note)
        {
            if (_gameManager != null && _gameManager.CurrentState == GameState.Playing) _rideNote.Add(note);
        }

        private void UpdateRideNote(float dt)
        {
            if (_rideNote.Update(dt))
            {
                _view.SetActive(HudLayout.RideNote, _rideNote.Visible);
                if (_rideNote.Visible)
                {
                    _view.SetText(HudLayout.RideNote, RideNoteLine.Text(_rideNote.Current));
                    _rideNoteColor = UiFactory.ToColor(_rideNote.CurrentColour);
                }
            }
            if (!_rideNote.Visible) return;

            Color color = _rideNoteColor;
            color.a = _rideNote.Alpha;
            _view.SetTextColor(HudLayout.RideNote, color);
        }

        /// <summary>
        /// Show a how-to prompt at the bottom of the screen. An empty message hides it.
        /// </summary>
        public void ShowPrompt(string message, float seconds = 4f)
        {
            if (_view == null) return;

            if (string.IsNullOrEmpty(message) || seconds <= 0f)
            {
                _promptTimer = 0f;
                _view.SetActive(HudLayout.Prompt, false);
                return;
            }

            _view.SetText(HudLayout.PromptText, message);
            PromptWords = message;
            _view.SetActive(HudLayout.Prompt, true);
            _promptTimer = seconds;
            FitPrompt();
        }

        /// <summary>In the sky the panel is only as tall as its words, wrapped in the width there is; elsewhere it keeps its box.</summary>
        private void FitPrompt()
        {
            if (_promptPlace != HudLayout.PromptPlace.Sky) return;
            RectTransform panel = _view.Rect(HudLayout.Prompt);
            Text words = _view.Label(HudLayout.PromptText);
            if (panel != null && words != null)
                panel.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, words.preferredHeight + HudLayout.PromptPadding);
        }

        public bool IsPromptVisible => _promptTimer > 0f;

        /// <summary>What the prompt last put up says.</summary>
        public string PromptWords { get; private set; }

        /// <summary>
        /// Change what the prompt that is up says, keeping the time it has left; an empty message
        /// takes it down. With no prompt up nothing happens.
        /// </summary>
        public void RewordPrompt(string message)
        {
            if (_view == null || _promptTimer <= 0f) return;

            if (string.IsNullOrEmpty(message))
            {
                ShowPrompt(null);
                return;
            }

            _view.SetText(HudLayout.PromptText, message);
            PromptWords = message;
            FitPrompt();
        }

        private void UpdatePrompt(float dt)
        {
            if (_promptTimer <= 0f) return;

            _promptTimer -= dt;
            if (_promptTimer <= 0f)
            {
                _view.SetActive(HudLayout.Prompt, false);
            }
        }

        private void OnErrorRecoveryStarted()
        {
            Announce("RECOVERING...", null, 2f);
        }

        #endregion

        #region Meters

        private void UpdateMeters()
        {
            // On a kicker's run-in what to do with the jump: "JUMP!", or with it held "LET GO!", which is the
            // jump; gold in the PERFECT POP window. How far a held one has charged is the rider's to show:
            // they crouch (RiderPose), and a tick says it is full. Let go, the pop waits for the lip: nothing more to do
            int cue = _jump == null || _inRace || !_jump.InTakeoffZone || _jump.TakeoffArmed ? 0 : (_jump.InPerfectWindow ? 2 : 1) + (HoldsJump() ? HeldCue : 0);
            if (cue != _shownJumpCue)
            {
                _view.SetActive(HudLayout.JumpCue, cue != 0);
                if (cue != 0)
                {
                    bool held = cue > HeldCue;
                    _view.SetText(HudLayout.JumpCueText, held ? HudLayout.ReleaseCue : HudLayout.TakeoffCue);
                    _view.SetTextColor(HudLayout.JumpCueText, cue - (held ? HeldCue : 0) == 2 ? RewardColor : WhiteColor);
                }
                _shownJumpCue = cue;
            }

            // Grind balance: the marker moves the way the stick is pushed, so the player steers it
            // back to the middle (RailGrindController's balance runs the other way)
            bool grinding = _railController != null && _railController.IsGrinding;
            int teeter = 0;
            _view.SetActive(HudLayout.Balance, grinding);
            if (grinding)
            {
                float position = Mathf.Clamp01(0.5f - 0.5f * _railController.Balance);
                RectTransform marker = _view.Rect(HudLayout.BalanceMarker);
                if (marker != null)
                {
                    marker.anchorMin = new Vector2(position, 0.5f);
                    marker.anchorMax = new Vector2(position, 0.5f);
                }

                // About to come off: the whole meter flashes, the marker shakes in it, and the arrow swells
                // with every knock. Not a shade redder: something else altogether, from one frame to the next
                teeter = _railController.Teetering ? _railController.PushSide : 0;
                if (teeter != 0)
                {
                    _teeterTime = _shownTeeter == 0 ? 0f : _teeterTime + Time.deltaTime;
                    bool lit = GrindWarning.Lit(_teeterTime);
                    _view.SetColor(HudLayout.Balance, lit ? TeeterColor : TeeterDark);
                    _view.SetColor(HudLayout.BalanceMarker, lit ? WhiteColor : TeeterColor);
                    float swell = lit ? 1.12f : 0.94f;
                    RectTransform arrow = _view.Rect(HudLayout.BalanceTeeter);
                    if (arrow != null) arrow.localScale = new Vector3(swell, swell, 1f);
                    if (marker != null) marker.anchoredPosition = new Vector2(lit ? 2.5f : -2.5f, 0f);
                }

                // Turns red as the rider nears the edge, or stops correcting for too long
                float offCentre = Mathf.Abs(_railController.Balance);
                float edge = Mathf.InverseLerp(0.65f, 1f, offCentre);
                float risk = Mathf.Max(edge, _railController.IdleFallProgress);
                if (teeter == 0)
                {
                    _view.SetColor(HudLayout.BalanceMarker,
                        Color.Lerp(UiFactory.ToColor(UiColors.Gold), UiFactory.ToColor(UiColors.Danger), risk));
                }
            }

            // Once it is getting late, an arrow says which way to push
            if (teeter != _shownTeeter) ShowTeeter(teeter);
            int push = grinding && teeter == 0 ? _railController.PushSide : 0;
            if (push != _shownPush)
            {
                _view.SetActive(HudLayout.BalancePushLeft, push < 0);
                _view.SetActive(HudLayout.BalancePushRight, push > 0);
                _shownPush = push;
            }
        }

        // A held jump does not charge while a bump has the board off the snow: what the cue says stays for that
        private bool HoldsJump()
        {
            return _jump.IsCharging || (_shownJumpCue > HeldCue && _physics != null && !_physics.IsGrounded);
        }

        // The meter's warning, to push right (+1) or left (-1), or 0: the meter as it was
        private void ShowTeeter(int push)
        {
            _shownTeeter = push;
            _view.SetActive(HudLayout.BalanceTeeter, push != 0);
            _view.SetActive(HudLayout.BalanceLabel, push == 0);
            if (push != 0)
            {
                _view.SetText(HudLayout.BalanceTeeter, push > 0 ? HudLayout.TeeterRight : HudLayout.TeeterLeft);
                return;
            }
            _view.SetColor(HudLayout.Balance, UiFactory.ToColor(UiColors.Panel));
            RectTransform marker = _view.Rect(HudLayout.BalanceMarker);
            if (marker != null) marker.anchoredPosition = Vector2.zero;
        }

        private void UpdatePowerups()
        {
            // The gold skis' tag follows the run's skis: OnGoldSkis says so at once, and this
            // catches skis won before the HUD knew the rider
            bool gold = _powerups != null && _powerups.HasGoldSkis;
            if (gold != _shownGoldSkis) ShowGoldSkis(gold);

            if (_powerups == null) return;

            UpdatePowerupRow(0, _powerups.GoldenBoardActive, PowerupType.GoldenBoard, Constants.Powerup.GoldenBoardDuration);
            UpdatePowerupRow(1, _powerups.NitroActive, PowerupType.NitroTuck, Constants.Powerup.NitroDuration);
            UpdatePowerupRow(2, _powerups.RepellentActive, PowerupType.Repellent, Constants.Powerup.RepellentDuration);
        }

        private void HandleGoldSkis(bool has)
        {
            ShowGoldSkis(has);
        }

        private void ShowGoldSkis(bool shown)
        {
            _shownGoldSkis = shown;
            _view.SetActive(HudLayout.GoldSkis, shown);
        }

        private void UpdatePowerupRow(int index, bool active, PowerupType type, float duration)
        {
            string row = HudLayout.PowerupRows[index];
            _view.SetActive(row, active);
            if (!active)
            {
                _shownPowerupTenths[index] = -1;
                return;
            }

            float remaining = Mathf.Max(0f, _powerups.GetRemainingTime(type));
            _view.SetFill(HudLayout.PowerupBarIds[index], duration > 0f ? remaining / duration : 0f);

            int tenths = Mathf.CeilToInt(remaining * 10f);
            if (tenths != _shownPowerupTenths[index])
            {
                _shownPowerupTenths[index] = tenths;
                _view.SetText(HudLayout.PowerupTimeIds[index], (tenths / 10) + "." + (tenths % 10) + "s");
            }
        }

        #endregion

        #region Sasquatch chase

        private void OnSasquatchSpawn()
        {
            // A new Sasquatch: the meter starts afresh (a lost one's draining bar goes at once)
            _chaseMeter.Reset();
            if (_sasquatch != null && _sasquatch.IsActive)
            {
                _chaseMeter.Update(true, _sasquatch.ChaseGap, false, 0f);
            }
            ShowChase(0f);

            bool next = _sasquatch != null && _sasquatch.Generation > 0 && !_sasquatch.IsTheSameAgain;
            AnnounceAs(AnnounceSource.Sasquatch, ChaseText.SpawnTitle, next ? ChaseText.NextSubtitle : ChaseText.FirstSubtitle,
                ChaseText.SpawnSeconds, DangerColor);
        }

        private void UpdateProximity(float distance)
        {
            // Covers a Sasquatch wired in after it had already appeared
            if (!_chaseMeter.Visible && _sasquatch != null && _sasquatch.IsActive)
            {
                _chaseMeter.Update(true, _sasquatch.ChaseGap, _sasquatch.IsStunned, 0f);
                ShowChase(0f);
            }
        }

        /// <summary>In Avalanche Mode the wall of snow has broken loose (AvalancheDirector): it takes the Sasquatch's place on the meter.</summary>
        public void AnnounceAvalanche()
        {
            if (_view == null) return;
            _chaseMeter.Reset();
            AnnounceAs(AnnounceSource.Sasquatch, AvalancheText.SpawnTitle, AvalancheText.SpawnSubtitle, AvalancheText.SpawnSeconds, DangerColor);
        }

        // Whose name and head the panel has
        private void ShowChaser(bool wall)
        {
            if (wall == _chasedByWall) return;
            _chasedByWall = wall;
            _view.SetText(HudLayout.ChaseLabel, wall ? AvalancheText.MeterName : HudLayout.ChaseName);
            if (_view.Graphic(HudLayout.ChaseHead) is Image head) head.sprite = UiFactory.GetSprite(wall ? ToySprites.AvalancheHead : ToySprites.SquatchHead);
        }

        private void UpdateChase(float dt)
        {
            // Nothing is on the rider's heels in a dogsled race, and the panel is the race's
            if (_inRace) return;

            AvalancheFront wall = AvalancheDirector.Wall;
            if (wall != null)
            {
                ShowChaser(true);
                _chaseMeter.Update(true, wall.Gap, false, dt);
                ShowChase(dt);
                return;
            }
            if (_chasedByWall)
            {
                // Gone over the rider: nobody got away from anything
                _chaseMeter.Reset();
                ResetChasePanel();
            }

            bool hunting = _sasquatch != null && _sasquatch.IsActive;
            _chaseMeter.Update(hunting, hunting ? _sasquatch.ChaseGap : 0f, hunting && _sasquatch.IsStunned, dt);
            ShowChase(dt);
        }

        /// <summary>The chase news the HUD shows: an escape or a give-up (announced, the meter says LOST), and a step's bonus.</summary>
        private void HandleChase(ChaseNews news)
        {
            if (_view == null) return;

            GameManager gm = GameManager.Instance;
            if (gm == null || gm.CurrentState != GameState.Playing) return;

            switch (news.Moment)
            {
                case ChaseMoment.Escaped:
                    _chaseMeter.Lost();
                    ShowChase(0f);
                    AnnounceAs(AnnounceSource.Sasquatch, ChaseText.EscapedTitle, ChaseText.EscapedSubtitle(news.Points),
                        ChaseText.LostSeconds, RewardColor);
                    break;

                case ChaseMoment.GaveUp:
                    _chaseMeter.Lost();
                    ShowChase(0f);
                    AnnounceAs(AnnounceSource.Sasquatch, ChaseText.GaveUpTitle, ChaseText.GaveUpSubtitle(news.Points),
                        ChaseText.LostSeconds, RewardColor);
                    break;

                case ChaseMoment.SteppedUp:
                    AnnounceAs(AnnounceSource.Sasquatch, ChaseText.SweatTitle, ChaseText.SweatSubtitle,
                        ChaseText.SweatSeconds, RewardColor);
                    break;
            }
        }

        /// <summary>The chase panel back to hidden, its caption and colours their own.</summary>
        private void ResetChasePanel()
        {
            _chaseVisible = false;
            Danger = 0f;
            _shownChase = -1;
            _view.SetActive(HudLayout.ChasePanel, false);
            _view.SetActive(HudLayout.Vignette, false);
            ShowChaser(false);
            _shownChaseCaption = ChaseCaption.Hunting;
            _view.SetText(HudLayout.ChaseLabel, HudLayout.ChaseName);
            _view.SetTextColor(HudLayout.ChaseLabel, WhiteColor);
        }

        /// <summary>The ticks where this difficulty's meter turns amber and red (ChaseGaps), and the head where the bar ends.</summary>
        private void PlaceChaseMarks()
        {
            ChaseGaps gaps = _chaseMeter.Gaps;
            SetAlong(_view.Rect(HudLayout.ChaseTickWarn), gaps.FillOf(gaps.Warn));
            SetAlong(_view.Rect(HudLayout.ChaseTickDanger), gaps.FillOf(gaps.Danger));
            RideChaseBar();
        }

        private void RideChaseBar()
        {
            SetAlong(_chaseHeadRect, _chaseMeter.Fill);
        }

        private static void SetAlong(RectTransform rect, float along)
        {
            if (rect == null || Mathf.Approximately(rect.anchorMin.x, along)) return;
            rect.anchorMin = new Vector2(along, 0.5f);
            rect.anchorMax = new Vector2(along, 0.5f);
        }

        /// <summary>Write the chase meter to the view, touching the texts only when they change.</summary>
        private void ShowChase(float dt)
        {
            bool visible = _chaseMeter.Visible;
            if (visible != _chaseVisible)
            {
                _chaseVisible = visible;
                _view.SetActive(HudLayout.ChasePanel, visible);
            }
            if (!visible)
            {
                if (Danger > 0f)
                {
                    Danger = 0f;
                    _view.SetActive(HudLayout.Vignette, false);
                }
                return;
            }

            // A throw that dazes it stops it for a moment: the panel says so, in ice; once it is
            // lost, the panel says so in gold and its metres stay where they were
            ChaseCaption caption = _chaseMeter.Caption;
            if (caption != _shownChaseCaption)
            {
                _shownChaseCaption = caption;
                _view.SetText(HudLayout.ChaseLabel, ChaseMeter.Text(caption));
                _view.SetTextColor(HudLayout.ChaseLabel,
                    caption == ChaseCaption.Dazed ? DazedColor : (caption == ChaseCaption.Lost ? RewardColor : WhiteColor));
            }

            int metres = _chaseMeter.Metres;
            if (metres != _shownChase)
            {
                _shownChase = metres;
                _view.SetText(HudLayout.ChaseDistance, metres + " m");
            }

            // Fuller = closer
            _view.SetFill(HudLayout.ChaseBar, _chaseMeter.Fill);
            Color barColor = caption == ChaseCaption.Lost ? RewardColor
                : caption == ChaseCaption.Dazed ? DazedColor
                : (metres > _chaseMeter.Gaps.Warn ? SafeColor : (metres > _chaseMeter.Gaps.Danger ? WarningColor : DangerColor));
            _view.SetFillColor(HudLayout.ChaseBar, barColor);

            // ...and its head on the bar's end, in its own colours unless the bar has the news
            RideChaseBar();
            _view.SetColor(HudLayout.ChaseHead,
                caption == ChaseCaption.Lost ? RewardColor : caption == ChaseCaption.Dazed ? DazedColor : WhiteColor);

            Danger = _chaseMeter.Danger;

            // Close behind (ChaseGaps.Pulse) the panel and the screen edges pulse, faster the closer it gets
            // (with the calm camera the edges are faint and still: DangerGlow)
            _pulse += dt * DangerGlow.PulseRate(Danger);
            float beat = _chaseMeter.Pulsing ? 0.5f + 0.5f * Mathf.Sin(_pulse) : 0f;

            _view.SetColor(HudLayout.ChasePanel,
                Color.Lerp(UiFactory.ToColor(UiColors.Panel), UiFactory.ToColor(UiColors.DangerPanel), beat));

            bool tinted = Danger > 0.01f;
            _view.SetActive(HudLayout.Vignette, tinted);
            if (tinted)
            {
                float alpha = DangerGlow.Alpha(Danger, beat, GameSettings.CalmCamera);
                _view.SetColor(HudLayout.Vignette, new Color(DangerColor.r, DangerColor.g, DangerColor.b, alpha));
            }
        }

        #endregion

        #region Bear chase

        /// <summary>
        /// The bear meter, under the chase meter: up while a bear chase is on, fuller the closer
        /// the rider gets, saying so while a throw has the bear down, and for a moment after a
        /// chase ends without a tag. The bear is prey, not a threat: no tint and no pulse, and
        /// the danger level stays the Sasquatch's alone.
        /// </summary>
        private void UpdateEventRow(float dt)
        {
            WildlifeDirector wildlife = WildlifeDirector.Instance;
            BearStatus status = wildlife != null ? wildlife.Bear : default;
            _bearMeter.Update(status, dt);
            _slalom.Tick(dt);

            // On a slalom course the row is the slalom's; the bear meter keeps count underneath
            // and is drawn in full again once the course is done
            if (_slalom.Visible)
            {
                if (!_showingSlalom)
                {
                    _showingSlalom = true;
                    _showingTow = false;
                    _shownSlalomCaption = null;
                    _shownSlalomTenths = -1;
                    _shownSlalomLook = -1;
                    _shownBearVisible = true;
                    _view.SetActive(HudLayout.BearPanel, true);
                }
                ShowSlalom();
                return;
            }

            if (_showingSlalom)
            {
                _showingSlalom = false;
                _shownBearCaption = (BearCaption)(-1);
                _shownBearMetres = -1;
                _shownBearVisible = !_bearMeter.Visible;
                _view.SetFillColor(HudLayout.BearBar, BearBarColor);
            }
            if (!ShowTow() && !ShowGauntlet(dt)) ShowBearMeter();
        }

        /// <summary>
        /// In a snow gauntlet the row is its score, hits landed on the left and taken on the right, over how far down it the
        /// rider is. False when there is none: the row is the bear meter's, which keeps count underneath.
        /// </summary>
        private bool ShowGauntlet(float dt)
        {
            YukigassenDirector director = YukigassenDirector.Instance;
            YukigassenSim sim = director != null ? director.Sim : null;
            _gauntlet.Update(sim != null ? sim.Phase : YukigassenPhase.Off, sim != null ? sim.Score : default, sim != null ? sim.Progress : 0f, dt);
            if (_gauntlet.Visible)
            {
                if (!_showingGauntlet)
                {
                    _showingGauntlet = true;
                    _shownYou = _shownThem = null;
                    _shownGauntletLook = -1;
                    _shownBearVisible = true;
                    _view.SetActive(HudLayout.BearPanel, true);
                }
                if (!ReferenceEquals(_shownYou, _gauntlet.You)) _view.SetText(HudLayout.BearLabel, _shownYou = _gauntlet.You);
                if (!ReferenceEquals(_shownThem, _gauntlet.Them)) _view.SetText(HudLayout.BearDistance, _shownThem = _gauntlet.Them);
                int look = (int)_gauntlet.Standing + (_gauntlet.YouFlash ? 4 : 0) + (_gauntlet.ThemFlash ? 8 : 0);
                if (look != _shownGauntletLook)
                {
                    _shownGauntletLook = look;
                    _view.SetTextColor(HudLayout.BearLabel, _gauntlet.YouFlash ? RewardColor : WhiteColor);
                    _view.SetTextColor(HudLayout.BearDistance, _gauntlet.ThemFlash ? DangerColor : WhiteColor);
                    _view.SetFillColor(HudLayout.BearBar, _gauntlet.Standing == YukigassenResult.Won ? RewardColor
                        : _gauntlet.Standing == YukigassenResult.Lost ? DangerColor : IceColor);
                }
                _view.SetFill(HudLayout.BearBar, _gauntlet.Fill);
                return true;
            }

            if (_showingGauntlet)
            {
                _showingGauntlet = false;
                _shownBearCaption = (BearCaption)(-1);
                _shownBearMetres = -1;
                _shownBearVisible = !_bearMeter.Visible;
                _view.SetTextColor(HudLayout.BearDistance, WhiteColor);
                _view.SetFillColor(HudLayout.BearBar, BearBarColor);
            }
            return false;
        }

        /// <summary>
        /// With a hurt skier on the sled the row is how much of the way to the lodge is ridden (there are no
        /// bears in a ski rescue). False when there is none: the row is the bear meter's.
        /// </summary>
        private bool ShowTow()
        {
            RescueDirector rescue = RescueDirector.Instance;
            bool tow = rescue != null && rescue.IsOn && rescue.Run.State != RescueState.Searching;
            if (tow)
            {
                if (!_showingTow)
                {
                    _showingTow = true;
                    _shownTowPercent = -1;
                    _shownBearVisible = true;
                    _view.SetActive(HudLayout.BearPanel, true);
                    _view.SetText(HudLayout.BearLabel, RescueText.TowRow);
                    _view.SetTextColor(HudLayout.BearLabel, WhiteColor);
                    _view.SetFillColor(HudLayout.BearBar, SafeColor);
                }

                float share = (float)rescue.Run.TowShare;
                int percent = (int)(share * 100f);
                if (percent != _shownTowPercent)
                {
                    _shownTowPercent = percent;
                    _view.SetText(HudLayout.BearDistance, UiText.Percent(percent / 100f));
                    _view.SetFill(HudLayout.BearBar, share);
                }
                return true;
            }

            if (_showingTow)
            {
                _showingTow = false;
                _shownBearCaption = (BearCaption)(-1);
                _shownBearMetres = -1;
                _shownBearVisible = !_bearMeter.Visible;
                _view.SetFillColor(HudLayout.BearBar, BearBarColor);
            }
            return false;
        }

        /// <summary>What happens in a ski rescue, announced: a skier on board, one brought in or missed, and the wreck that ends it.</summary>
        private void HandleRescue(RescueNews news)
        {
            if (_view == null) return;

            GameManager gm = GameManager.Instance;
            if (gm == null || gm.CurrentState != GameState.Playing) return;

            string title = RescueText.Title(in news);
            if (title.Length == 0) return;

            // Straight away, not when the metres are next due
            _rescueIn = 0f;
            _shownRescueMetres = -1;
            if (news.Moment == RescueMoment.Delivered) ShowBonus(RescueText.Bonus, news.Points);
            AnnounceAs(AnnounceSource.Course, title, RescueText.Line(in news), RescueText.BannerSeconds,
                news.Moment == RescueMoment.Delivered ? RewardColor
                : news.Moment == RescueMoment.PickedUp ? SafeColor : WarningColor);
        }

        /// <summary>Write the slalom row into the bear meter's place, touching the texts only when they change.</summary>
        private void ShowSlalom()
        {
            string caption = _slalom.Caption;
            if (!ReferenceEquals(caption, _shownSlalomCaption))
            {
                _shownSlalomCaption = caption;
                _view.SetText(HudLayout.BearLabel, caption ?? string.Empty);
            }

            // Red while a miss flashes, the bar gold while the run is clean
            int look = (_slalom.Missing ? 1 : 0) + (_slalom.Clean ? 2 : 0);
            if (look != _shownSlalomLook)
            {
                _shownSlalomLook = look;
                _view.SetTextColor(HudLayout.BearLabel, _slalom.Missing ? DangerColor : WhiteColor);
                _view.SetFillColor(HudLayout.BearBar, _slalom.Clean ? RewardColor : IceColor);
            }

            int tenths = _slalom.Tenths;
            if (tenths != _shownSlalomTenths)
            {
                _shownSlalomTenths = tenths;
                _view.SetText(HudLayout.BearDistance, SlalomMeter.Time(tenths));
            }

            _view.SetFill(HudLayout.BearBar, _slalom.Fill);
        }

        /// <summary>
        /// The slalom news the HUD shows: the row follows the course, and the finish is announced.
        /// "MISSED" comes from a missed gate.
        /// </summary>
        private void HandleSlalom(SlalomNews news)
        {
            if (_view == null) return;

            GameManager gm = GameManager.Instance;
            if (gm == null || gm.CurrentState != GameState.Playing) return;

            bool following = _slalom.Visible;
            _slalom.Heard(news);

            if (news.Moment == SlalomMoment.Finished)
            {
                int passed = following ? _slalom.PassedGates : (news.Clean ? news.Gates : news.Streak);
                AnnounceAs(AnnounceSource.Course, SlalomMeter.FinishTitle(news.Clean),
                    SlalomMeter.FinishSubtitle(news.Points, passed, news.Gates, news.Seconds), 2.5f,
                    news.Clean ? RewardColor : IceColor);
            }
        }

        /// <summary>The town's traffic news the HUD shows: the hops and close calls, as bonuses. The horn, the scrape and a knockdown are heard, not shown.</summary>
        private void HandleTraffic(TrafficNews news)
        {
            if (_view == null) return;

            GameManager gm = GameManager.Instance;
            if (gm == null || gm.CurrentState != GameState.Playing) return;

            switch (news.Moment)
            {
                case TrafficMoment.CarHop: ShowBonus(LandingText.CarHop, news.Points); break;
                case TrafficMoment.PlowHop: ShowBonus(LandingText.PlowHop, news.Points); break;
                case TrafficMoment.CloseCall: ShowBonus(LandingText.CloseCall, news.Points); break;
            }
        }

        /// <summary>The lifts' news the HUD shows: a chair or a cabin hopped on the cable, as a bonus.</summary>
        private void HandleLift(LiftNews news)
        {
            if (_view == null) return;

            GameManager gm = GameManager.Instance;
            if (gm == null || gm.CurrentState != GameState.Playing) return;

            switch (news.Moment)
            {
                case LiftMoment.ChairHop: ShowBonus(LandingText.ChairHop, news.Points); break;
                case LiftMoment.CabinHop: ShowBonus(LandingText.CabinHop, news.Points); break;
            }
        }

        /// <summary>Write the meter's state to the view, touching only what changed.</summary>
        private void ShowBearMeter()
        {
            bool visible = _bearMeter.Visible;
            if (visible != _shownBearVisible)
            {
                _shownBearVisible = visible;
                _view.SetActive(HudLayout.BearPanel, visible);
            }
            if (!visible) return;

            BearCaption caption = _bearMeter.Caption;
            if (caption != _shownBearCaption)
            {
                _shownBearCaption = caption;
                Color color = caption == BearCaption.Stumbled ? DazedColor
                    : (caption == BearCaption.GotAway ? GotAwayColor : BearColor);
                _view.SetText(HudLayout.BearLabel, BearMeter.Text(caption));
                _view.SetTextColor(HudLayout.BearLabel, color);
            }

            int metres = _bearMeter.Metres;
            if (metres != _shownBearMetres)
            {
                _shownBearMetres = metres;
                _view.SetText(HudLayout.BearDistance, metres + " m");
            }

            _view.SetFill(HudLayout.BearBar, _bearMeter.Fill);
        }

        /// <summary>
        /// The animals' news the HUD shows: a bear breaking into a run (announced), tagged
        /// (announced, and the meter goes) or getting away (the meter says so a moment). The
        /// rest are for the sounds and the achievements.
        /// </summary>
        private void HandleWildlife(WildlifeNews news)
        {
            if (_view == null) return;

            GameManager gm = GameManager.Instance;
            if (gm == null || gm.CurrentState != GameState.Playing) return;

            switch (news.Moment)
            {
                case WildlifeMoment.BearAppeared:
                    AnnounceAs(AnnounceSource.Wildlife, WildlifeText.BearTitle, WildlifeText.BearSubtitle,
                        WildlifeText.BearSeconds, BearColor);
                    break;

                case WildlifeMoment.BearTagged:
                    _bearMeter.Tagged();
                    if (!_showingSlalom && !_showingGauntlet) ShowBearMeter();
                    AnnounceAs(AnnounceSource.Wildlife, WildlifeText.TaggedTitle, WildlifeText.TaggedSubtitle(news.Points),
                        WildlifeText.TaggedSeconds, RewardColor);
                    break;

                case WildlifeMoment.BearGotAway:
                    _bearMeter.GotAway();
                    if (!_showingSlalom && !_showingGauntlet) ShowBearMeter();
                    break;
            }
        }

        #endregion

        #region Hazards

        // How much the warning up on each side matters. Until it lapses, a lesser one does not
        // take the side over, whichever script calls last in the frame
        private int _hazardLeftPriority;
        private int _hazardRightPriority;
        private const float HazardSeconds = 0.25f;
        private bool _hazardLeftWay;
        private bool _hazardRightWay;

        // A way to go (HazardText.IsWay) stays up this long before a danger of the lowest priority turns it round
        private const float WayHoldSeconds = 0.4f;
        private float _wayTurnedAt = -10f;

        /// <summary>
        /// Warn about something on the left or right (or both). Call it every frame the warning
        /// applies; each side clears a moment after the calls stop. With arrows the panel points
        /// outward: right for the way a gust will push, or the ways out from under a boulder.
        /// Without, it is a plain alarm: a boulder is on that side, and an arrow there would
        /// read as "go this way". A side showing a warning of higher priority (a crevasse, which
        /// ends the run, over a gust or a boulder) keeps it for as long as it is refreshed. One that has
        /// turned to the other side takes its old arrow down at once: never the two together. A lesser danger's
        /// way to go (icicles, rocks, snowballs) does not turn within WayHoldSeconds of the last time.
        /// </summary>
        public void ShowHazard(bool left, bool right, string label, bool arrows = true, int priority = 0)
        {
            if (_view == null) return;

            bool way = arrows && left != right && HazardText.IsWay(label);
            if (way && !TurnWay(left, priority)) return;

            if (left && (_hazardLeftTimer <= 0f || priority >= _hazardLeftPriority))
            {
                _hazardLeftTimer = HazardSeconds;
                _hazardLeftWay = way;
                _hazardLeftPriority = priority;
                _view.SetText(HudLayout.HazardLeftMark, arrows ? HudLayout.MarkLeft : HudLayout.MarkAlert);
                _view.SetText(HudLayout.HazardLeftLabel, label);
                _view.SetActive(HudLayout.HazardLeft, true);
            }

            if (right && (_hazardRightTimer <= 0f || priority >= _hazardRightPriority))
            {
                _hazardRightTimer = HazardSeconds;
                _hazardRightWay = way;
                _hazardRightPriority = priority;
                _view.SetText(HudLayout.HazardRightMark, arrows ? HudLayout.MarkRight : HudLayout.MarkAlert);
                _view.SetText(HudLayout.HazardRightLabel, label);
                _view.SetActive(HudLayout.HazardRight, true);
            }
        }

        /// <summary>
        /// A way to go comes up: the opposite one goes. False when that one is to stay: it is of a worse danger,
        /// or turned only now.
        /// </summary>
        private bool TurnWay(bool left, int priority)
        {
            bool opposite = left ? _hazardRightWay && _hazardRightTimer > 0f : _hazardLeftWay && _hazardLeftTimer > 0f;
            if (!opposite)
            {
                if ((left ? _hazardLeftTimer : _hazardRightTimer) <= 0f) _wayTurnedAt = Time.time;
                return true;
            }

            int its = left ? _hazardRightPriority : _hazardLeftPriority;
            if (its > priority) return false;
            if (priority == 0 && Time.time - _wayTurnedAt < WayHoldSeconds)
            {
                if (left) _hazardRightTimer = HazardSeconds;
                else _hazardLeftTimer = HazardSeconds;
                return false;
            }
            DropHazard(!left);
            _wayTurnedAt = Time.time;
            return true;
        }

        private void DropHazard(bool left)
        {
            if (left) _hazardLeftTimer = 0f;
            else _hazardRightTimer = 0f;
            _view.SetActive(left ? HudLayout.HazardLeft : HudLayout.HazardRight, false);
        }

        private void UpdateHazards(float dt)
        {
            if (_hazardLeftTimer > 0f)
            {
                _hazardLeftTimer -= dt;
                if (_hazardLeftTimer <= 0f) _view.SetActive(HudLayout.HazardLeft, false);
            }

            if (_hazardRightTimer > 0f)
            {
                _hazardRightTimer -= dt;
                if (_hazardRightTimer <= 0f) _view.SetActive(HudLayout.HazardRight, false);
            }
        }

        private void ClearHazards()
        {
            _hazardLeftTimer = 0f;
            _hazardRightTimer = 0f;
            _hazardLeftPriority = 0;
            _hazardRightPriority = 0;
            _view.SetActive(HudLayout.HazardLeft, false);
            _view.SetActive(HudLayout.HazardRight, false);
        }

        #endregion

        #region Crosshair

        /// <summary>
        /// The ring and dot show while the crosshair is switched on or aim is held, in the colour
        /// of what is thrown (white snowballs, or the toy soldier's plastic), drawn in while
        /// aiming. Round them, the reload arc fills as the next throw gets ready. A throw that
        /// hits something flashes four ticks, even with the crosshair off.
        /// </summary>
        private void UpdateCrosshair(float dt)
        {
            ProjectileThrower thrower = ProjectileThrower.Local;
            bool show = thrower != null && thrower.isActiveAndEnabled && thrower.ShowCrosshair;

            if (_hitTimer > 0f) _hitTimer -= dt;
            bool marking = _hitTimer > 0f;

            bool visible = show || marking;
            _view.SetActive(HudLayout.Crosshair, visible);
            if (!visible) return;

            _view.SetActive(HudLayout.CrosshairRing, show);
            _view.SetActive(HudLayout.CrosshairDot, show);

            if (show)
            {
                Color ammo = thrower.AmmoColor;
                LabelStyle.Reticle(ammo.r, ammo.g, ammo.b, out float r, out float g, out float b);
                var reticle = new Color(r, g, b, 1f);
                _view.SetColor(HudLayout.CrosshairRing, reticle);
                _view.SetColor(HudLayout.CrosshairDot, reticle);

                // Tighter while aiming: aimed throws go where the dot is
                float target = thrower.IsAiming ? AimRingScale : 1f;
                if (!Mathf.Approximately(_ringScale, target))
                {
                    _ringScale = Mathf.MoveTowards(_ringScale, target, dt * RingEaseRate);
                    if (_ringRect != null) _ringRect.localScale = new Vector3(_ringScale, _ringScale, 1f);
                }

                // The arc gives way to the hit marker, which shares its ring of the box
                float ready = Mathf.Clamp01(thrower.ReadyFraction);
                bool reloading = ready < 0.999f && !marking;
                _view.SetActive(HudLayout.CrosshairArc, reloading);
                if (reloading && _arcImage != null)
                {
                    _arcImage.fillAmount = ready;
                    _view.SetColor(HudLayout.CrosshairArc, new Color(r, g, b, 0.9f));
                }
            }
            else
            {
                _view.SetActive(HudLayout.CrosshairArc, false);
            }

            _view.SetActive(HudLayout.CrosshairHit, marking);
            if (marking && _hitRect != null)
            {
                // 0 at the hit, 1 as it goes: a small punch, held, then a quick fade
                float t = 1f - _hitTimer / HitMarkSeconds;
                float punch = 1f + HitPunch * (1f - t) * (1f - t);
                _hitRect.localScale = new Vector3(punch, punch, 1f);
                float alpha = t < 0.6f ? 1f : Mathf.Clamp01((1f - t) / 0.4f);
                _view.SetColor(HudLayout.CrosshairHit, new Color(_hitColor.r, _hitColor.g, _hitColor.b, alpha));
            }
        }

        /// <summary>
        /// A throw landed. Only hits mark the crosshair: gold when the target it hit paid points,
        /// ice for a dazed Sasquatch, honey for a bear, white for something that reacted without
        /// paying (a rider who was hit, an animal startled or tripped). A target pays while the
        /// shot lands, so when the shot says it paid, the last score raised is that target's;
        /// payouts for anything else (props the rider rides through, other shots) never colour
        /// this shot's marker.
        /// </summary>
        private void HandleShotLanded(ShotLanded shot)
        {
            if (!shot.HitTarget || _view == null) return;

            GameManager gm = GameManager.Instance;
            if (gm == null || gm.CurrentState != GameState.Playing) return;

            _hitTimer = HitMarkSeconds;
            _hitColor = shot.Paid ? HitColor(_scoreKind) : Color.white;
        }

        private void HandleTargetScored(TargetScore score)
        {
            _scoreKind = score.Kind;
        }

        private static Color HitColor(ScoreTargetKind kind)
        {
            switch (kind)
            {
                case ScoreTargetKind.Sasquatch: return DazedColor;
                case ScoreTargetKind.Bear: return BearColor;
                default: return RewardColor;
            }
        }

        private void ResetCrosshair()
        {
            _hitTimer = 0f;
            _ringScale = 1f;
            if (_ringRect != null) _ringRect.localScale = Vector3.one;
            if (_hitRect != null) _hitRect.localScale = Vector3.one;
            _view.SetActive(HudLayout.CrosshairArc, false);
            _view.SetActive(HudLayout.CrosshairHit, false);
            _view.SetActive(HudLayout.Crosshair, false);
        }

        #endregion

        #region Runtime Wiring

        /// <summary>
        /// Set the player reference at runtime. The jump, powerup and crash components are read
        /// from the same object.
        /// </summary>
        public void SetPlayer(PlayerController player)
        {
            _player = player;
            AdoptPlayer(player);
        }

        private void AdoptPlayer(PlayerController player)
        {
            UnsubscribeCrash();
            UnsubscribePowerups();
            UnsubscribeJump();

            _jump = player != null ? player.GetComponent<JumpController>() : null;
            _powerups = player != null ? player.GetComponent<PowerupManager>() : null;
            _crash = player != null ? player.GetComponent<CrashHandler>() : null;
            _physics = player != null ? player.GetComponent<SnowboardPhysics>() : null;

            if (_crash != null) _crash.OnRagdollStart += HandleWipeout;
            if (_powerups != null) _powerups.OnGoldSkis += HandleGoldSkis;
            if (_jump != null) _jump.OnPerfectPop += HandlePerfectPop;
        }

        private void UnsubscribeJump()
        {
            if (_jump != null) _jump.OnPerfectPop -= HandlePerfectPop;
            _jump = null;
        }

        private void UnsubscribeCrash()
        {
            if (_crash != null) _crash.OnRagdollStart -= HandleWipeout;
            _crash = null;
        }

        private void UnsubscribePowerups()
        {
            if (_powerups != null) _powerups.OnGoldSkis -= HandleGoldSkis;
            _powerups = null;
        }

        /// <summary>What the HUD says when a rider goes through thin ice.</summary>
        public const string DunkTitle = "SPLASH!", DunkSubtitle = "Brrr! Speed is your friend.";

        private void HandleWipeout()
        {
            // Through the lake's thin ice (ThinIceWatcher): a splash, and what to do about it
            bool dunk = _crash != null && _crash.LastCause == WipeoutCause.Dunk;
            string title = dunk ? DunkTitle : "WIPEOUT!";

            // With the Sasquatch (or the avalanche) on the chase, the line is about it: no animal's covers it
            if (AvalancheDirector.Wall != null || (_sasquatch != null && _sasquatch.IsActive))
            {
                AnnounceAs(AnnounceSource.Sasquatch, title, ChaseText.WipeoutSubtitle, 1.6f, Color.white);
            }
            else
            {
                Announce(title, dunk ? DunkSubtitle : null, dunk ? 2.6f : 1.6f);
            }
        }

        /// <summary>
        /// Set the trick controller reference at runtime.
        /// </summary>
        public void SetTrickController(TrickController trickController)
        {
            UnsubscribeTricks();
            _trickController = trickController;
            if (_trickController != null) SubscribeTricks(_trickController);
        }

        private void SubscribeTricks(TrickController tricks)
        {
            // Start and the setter can both get here; never double up
            tricks.OnTrickCompleted -= ShowTrick;
            tricks.OnComboUpdated -= UpdateCombo;
            tricks.OnComboEnded -= HandleComboEnded;
            tricks.OnLanded -= HandleLanded;
            tricks.OnTrickScored -= HandleTrickScored;

            tricks.OnTrickCompleted += ShowTrick;
            tricks.OnComboUpdated += UpdateCombo;
            tricks.OnComboEnded += HandleComboEnded;
            tricks.OnLanded += HandleLanded;
            tricks.OnTrickScored += HandleTrickScored;
        }

        private void UnsubscribeTricks()
        {
            if (_trickController == null) return;
            _trickController.OnTrickCompleted -= ShowTrick;
            _trickController.OnComboUpdated -= UpdateCombo;
            _trickController.OnComboEnded -= HandleComboEnded;
            _trickController.OnLanded -= HandleLanded;
            _trickController.OnTrickScored -= HandleTrickScored;
        }

        /// <summary>
        /// Set the rail grind controller reference at runtime (grind and box slide popups, balance meter).
        /// </summary>
        public void SetRailGrindController(RailGrindController rails)
        {
            UnsubscribeRails();
            _railController = rails;
            if (_railController != null) SubscribeRails(_railController);
        }

        private void SubscribeRails(RailGrindController rails)
        {
            rails.OnGrindStart -= CacheGrindName;
            rails.OnWholeRail -= NameWholeRail;
            rails.OnGrindComplete -= ShowGrindScore;
            rails.OnGrindFail -= ShowGrindFail;
            rails.OnSecondRail -= ShowSecondRail;

            rails.OnGrindStart += CacheGrindName;
            rails.OnWholeRail += NameWholeRail;
            rails.OnGrindComplete += ShowGrindScore;
            rails.OnGrindFail += ShowGrindFail;
            rails.OnSecondRail += ShowSecondRail;
        }

        private void UnsubscribeRails()
        {
            if (_railController == null) return;
            _railController.OnGrindStart -= CacheGrindName;
            _railController.OnWholeRail -= NameWholeRail;
            _railController.OnGrindComplete -= ShowGrindScore;
            _railController.OnGrindFail -= ShowGrindFail;
            _railController.OnSecondRail -= ShowSecondRail;
        }

        /// <summary>
        /// Set the Sasquatch reference at runtime.
        /// </summary>
        public void SetSasquatch(SasquatchAI sasquatch)
        {
            UnsubscribeSasquatch();
            _sasquatch = sasquatch;
            if (_sasquatch != null) SubscribeSasquatch(_sasquatch);
        }

        private void SubscribeSasquatch(SasquatchAI sasquatch)
        {
            sasquatch.OnDistanceChanged -= UpdateProximity;
            sasquatch.OnSpawn -= OnSasquatchSpawn;

            sasquatch.OnDistanceChanged += UpdateProximity;
            sasquatch.OnSpawn += OnSasquatchSpawn;
        }

        private void UnsubscribeSasquatch()
        {
            if (_sasquatch == null) return;
            _sasquatch.OnDistanceChanged -= UpdateProximity;
            _sasquatch.OnSpawn -= OnSasquatchSpawn;
        }

        /// <summary>
        /// Show the pop-up for every achievement the manager unlocks.
        /// </summary>
        public void SetAchievementManager(AchievementManager achievements)
        {
            if (_achievements != null)
            {
                _achievements.OnAchievementUnlocked -= HandleAchievementUnlocked;
            }

            _achievements = achievements;

            if (_achievements != null)
            {
                _achievements.OnAchievementUnlocked += HandleAchievementUnlocked;
            }
        }

        #endregion
    }
}
