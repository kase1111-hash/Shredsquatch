namespace Shredsquatch.UI.Layout
{
    /// <summary>
    /// The menu screens on a 1920x1080 reference canvas: title, pause, game over and settings here,
    /// the display, gear and ending pages in this class's other files.
    /// Every selectable row is a Button node; the lists below give their order for navigation.
    ///
    /// Each page also comes upright (UiFormat.Tall, canvases 900 to 1610 wide): the same nodes
    /// in one column, so a page that is up when the phone turns is re-placed where it stands
    /// (UiFactory.Relayout). Footer lines wrap to two lines there, as the narrow canvas needs.
    ///
    /// And each format has a version for a phone (UiFormats.IsPhone), where a canvas unit is a
    /// third of a CSS pixel or so: the same nodes again, moved and resized so that every row is
    /// a fingertip (40 px) tall, rows stacked one over another are 4 px apart and no text is
    /// under 10 px on the smallest phone listed for that way up. Four versions in all: Wide,
    /// Tall, Wide phone and Tall phone.
    /// </summary>
    public static partial class MenuLayout
    {
        // Title
        public const string TitlePlay = "titlePlay";
        public const string TitleDifficulty = "titleDifficulty";
        public const string TitleMode = "titleMode";
        public const string TitleSettings = "titleSettings";
        public const string TitleQuit = "titleQuit";
        public const string TitleModeHint = "titleModeHint";
        public const string TitleNextUnlock = "titleNextUnlock";
        public const string TitleRecordValues = "titleRecordValues";
        public const string TitleBoardTitle = "titleBoardTitle";
        public const string TitleBoardRuns = "titleBoardRuns";
        public const string TitleBoardModes = "titleBoardModes";
        public const string TitleVersion = "titleVersion";
        public const string TitleControls = "titleControls";
        public const string TitleToyControls = "titleToyControls";
        public const string TitleNavHint = "titleNavHint";
        public static readonly string[] TitleItems = { TitlePlay, TitleDifficulty, TitleMode, TitleGear, TitleSettings, TitleGuide, TitleRide, TitleQuit };

        // Pause
        public const string PauseResume = "pauseResume";
        public const string PauseRestart = "pauseRestart";
        public const string PauseSettings = "pauseSettings";
        public const string PauseEnd = "pauseEnd";
        public const string PauseStats = "pauseStats";
        public static readonly string[] PauseItems = { PauseResume, PauseRestart, PauseGear, PauseSettings, PauseGuide, PauseEnd };

        // Game over
        public const string OverTitle = "overTitle";
        public const string OverStatsTitle = "overStatsTitle";
        public const string OverStatsHeading = "THIS RUN";
        public const string OverSubtitle = "overSubtitle";
        public const string OverLabels = "overLabels";
        public const string OverValues = "overValues";
        public const string OverBadge = "overBadge";
        public const string OverNews = "overNews";
        public const string OverAgain = "overAgain";
        public const string OverMenu = "overMenu";
        public const string OverStatsPanel = "overStatsPanel";
        public const string OverNewsPanel = "overNewsPanel";
        public static readonly string[] OverItems = { OverAgain, OverMenu };

        /// <summary>
        /// The results rows, top to bottom. ResultsText writes a value for each, and leaves out
        /// the targets row (and its value) for a run that hit nothing.
        /// </summary>
        public static readonly string[] OverRows =
        {
            "Distance", "Trick score", "Tricks landed", "Grinds", "Best combo", "Targets hit",
            "Top speed", "Coins", "Time", "Bonus", "Total score"
        };
        public const int OverTargetsRow = 5;

        // Settings
        public const string SetMaster = "setMaster";
        public const string SetMusic = "setMusic";
        public const string SetSfx = "setSfx";
        public const string SetLook = "setLook";
        public const string SetHaptics = "setHaptics";
        public const string SetRider = "setRider";
        public const string SetColour = "setColour";
        public const string SetSkin = "setSkin";
        public const string SetTrail = "setTrail";
        public const string SetBack = "setBack";
        public const string SetHint = "setHint";
        public const string SetTitle = "setTitle";
        public const string SetNavHint = "setNavHint";
        public static readonly string[] SettingsItems =
        {
            SetMaster, SetMusic, SetSfx, SetLook, SetHaptics, SetRider, SetColour, SetSkin, SetTrail,
            SetDisplay, SetBack
        };

        /// <summary>The swatch beside the colour's name: a chip of the plastic, its darker edge and a glint.</summary>
        public const string SetColourChip = "setColourChip";
        public const string SetColourFace = "setColourFace";
        public const string SetColourShine = "setColourShine";
        public const float ChipSize = 30f;

        /// <summary>Between the colour chip and the name it sits beside.</summary>
        public const float ChipGap = 12f;

        /// <summary>From a settings row's right edge to its value text.</summary>
        public const float ValueInset = 24f;

        /// <summary>The rider preview beside the rows: a turntable picture, the outfit's name and what it throws.</summary>
        public const string SetPreviewPanel = "setPreviewPanel";
        public const string SetPreviewStage = "setPreviewStage";
        public const string SetPreview = "setPreview";
        public const string SetPreviewName = "setPreviewName";
        public const string SetPreviewNote = "setPreviewNote";

        /// <summary>Suffix of the value text that sits at the right of a settings row.</summary>
        public const string ValueSuffix = "Value";

        /// <summary>Suffix of the bar that sits under a settings row's label.</summary>
        public const string BarSuffix = "Bar";

        private const float ItemHeight = 66f;
        private const float ItemPitch = 80f;
        private const int ItemFont = 34;
        private const float MenuHeight = 3f * ItemPitch + ItemHeight;

        // Settings has more than twice the rows of the other pages, so they are tighter: on an
        // ultrawide screen the canvas is only about 935 px tall, and ten rows, the title, the
        // hint and the footer fit it with a few pixels to spare at this pitch
        private const float SettingHeight = 56f;
        private const float SettingPitch = 64f;
        private const float SettingsCentreY = -19f;
        private const float SettingsTitleInset = 60f;
        private const float SettingsHintGap = 20f;
        private const float ChoiceValueWidth = 420f;

        // Rows, of which the last holds two buttons, DISPLAY and BACK (HalfRow)
        private static int SettingsRowCount => SettingsItems.Length - 1;
        private static float SettingsMenuHeight => (SettingsRowCount - 1) * SettingPitch + SettingHeight;

        // The settings rows by kind: the levels (a number, and a bar but for the rumble, which is
        // on or off) and the choices (a name to step through)
        private static readonly string[] LevelRows = { SetMaster, SetMusic, SetSfx, SetLook, SetHaptics };
        private static readonly string[] BarRows = { SetMaster, SetMusic, SetSfx, SetLook };
        private static readonly string[] ChoiceRows = { SetRider, SetColour, SetSkin, SetTrail };

        // The rows and the rider preview side by side, the pair centred on the screen
        private const float SettingsRowsWidth = 760f;
        private const float SettingsRowsX = -190f;
        private const float PreviewWidth = 340f;
        private const float PreviewHeight = 520f;
        private const float PreviewX = 400f;

        // Upright: text runs this far in from the canvas's sides, a footer line of 24 px gets
        // two lines' height (the built-in font's line is 1.15 x its size) and one of 20 px too
        private const float TallSide = 40f;
        private const float TallFooter24 = 58f;
        private const float TallFooter20 = 48f;

        // A phone held sideways: the smallest listed (640x360, a 360x640 phone turned) draws a
        // canvas unit at a third of a CSS px, so a row of 120 units is 40 px tall, the 12 between
        // rows 4 px and a text of 30 10 px. The canvas is from 935 to 1288 units tall.
        private const float WidePhoneRow = 120f;
        private const float WidePhonePitch = 132f;
        private const int WidePhoneRowFont = 40;
        private const int WidePhoneText = 30;
        private const int WidePhoneSettingFont = 32;
        private const float WidePhoneMenuHeight = 3f * WidePhonePitch + WidePhoneRow;

        // Settings sideways on a phone: two columns of five rows
        private const float WidePhoneSettingsHeight = 4f * WidePhonePitch + WidePhoneRow;

        // A phone held upright: the smallest listed (360x640) draws a unit at a third of a CSS
        // px, so a row of 124 is 41 px, the 13 between rows 4.3 px and a text of 31 10.3 px (a
        // third of 30 would be 10 exactly, right on the line). The canvas is from about 1290 to
        // 2700 units tall, so the title's and the settings' rows take a share of it (Band).
        private const float TallPhoneRow = 124f;
        private const float TallPhoneGap = 13f;
        private const float TallPhonePitch = TallPhoneRow + TallPhoneGap;
        private const int TallPhoneRowFont = 48;
        private const int TallPhoneText = 31;
        private const int TallPhoneNumbers = 30;    // the results' eleven rows, still 10 px on the smallest phone
        private const int TallPhoneSettingFont = 32;
        private const float TallPhoneMenuHeight = 3f * TallPhonePitch + TallPhoneRow;

        // BACK a size over the settings above it, as on a desktop (34 to their 28)
        private const int TallPhoneBackFont = 40;

        // The results page's two panels on a phone: wide enough that the longest line of news
        // ("Unlocked: " and the longest unlock, 43 characters) fits on its one line at 30 or 31
        // with the room the tests allow a character (half its size)
        private const float PhoneOverPadding = 24f;
        private const float WidePhoneOverPanel = 700f;
        private const float WidePhoneOverX = 360f;
        private const float TallPhoneOverPanel = 740f;

        /// <summary>The landscape title page (UiFormat.Wide).</summary>
        public static UiScreen BuildTitle()
        {
            return BuildTitle(UiFormat.Wide);
        }

        public static UiScreen BuildTitle(UiFormat format)
        {
            return BuildTitle(format, false);
        }

        /// <summary>The page for a screen of this shape, in its phone version when phone is true.</summary>
        public static UiScreen BuildTitle(UiFormat format, bool phone)
        {
            UiScreen s = WideTitle();
            if (format == UiFormat.Tall)
            {
                PlaceTallTitle(s);
                if (phone) PlaceTallPhoneTitle(s);
            }
            else if (phone)
            {
                PlaceWidePhoneTitle(s);
            }
            s.Find(TitleContinue).Sized(s.Find(TitlePlay).FontSize);
            return s;
        }

        private static UiScreen WideTitle()
        {
            var s = new UiScreen("Title");

            s.Panel("titleDim", null, UiPlace.Stretch(), UiColors.ScreenDim);
            s.Text("titleLogo", null, UiPlace.TopStretch(40f, 96f, 160f), "SHREDSQUATCH", 136, UiColors.White, UiAlign.Center, true);
            s.Text("titleTagline", null, UiPlace.TopCenter(0f, 262f, 1200f, 44f), "Shred far. Squatch hard.", 34, UiColors.Ice, UiAlign.Center);
            s.Text(TitleNextUnlock, null, UiPlace.TopStretch(60f, 330f, 34f), "", 24, UiColors.Gold, UiAlign.Center);

            // Centre column: the menu
            s.Group("titleMenu", null, UiPlace.Center(0f, -80f, 560f, MenuHeight));
            // Three rows are shared by two buttons each: a fifth fits a phone only by making room for it, which the
            // title does while it has CONTINUE to offer (BuildTitle with cutOff, MenuLayout.Continue)
            UiPlace first = UiPlace.TopStretch(0f, 0f, ItemHeight);
            s.Button(TitleContinue, "titleMenu", first, CutOffText.Row(0f), ItemFont, UiColors.Button, UiColors.White).Hide();
            s.Button(TitlePlay, "titleMenu", HalfRow(first, false, ItemPitch - ItemHeight), "DROP IN", ItemFont, UiColors.Button, UiColors.White);
            s.Button(TitleDifficulty, "titleMenu", HalfRow(first, true, ItemPitch - ItemHeight), "<  NORMAL  >", ItemFont, UiColors.Button, UiColors.White);
            s.Button(TitleMode, "titleMenu", UiPlace.TopStretch(0f, ItemPitch, ItemHeight), "<  STANDARD  >", ItemFont, UiColors.Button, UiColors.White);
            UiPlace shared = UiPlace.TopStretch(0f, 2f * ItemPitch, ItemHeight);
            s.Button(TitleGear, "titleMenu", shared, "MY GEAR", ItemFont, UiColors.Button, UiColors.White);
            s.Button(TitleSettings, "titleMenu", shared, "SETTINGS", ItemFont, UiColors.Button, UiColors.White);
            s.Button(TitleGuide, "titleMenu", shared, GuideLabel, ItemFont, UiColors.Button, UiColors.White);
            PlaceThree(s, new[] { TitleGear, TitleSettings, TitleGuide }, shared, ItemPitch - ItemHeight, ItemFont);
            UiPlace last = UiPlace.TopStretch(0f, 3f * ItemPitch, ItemHeight);
            s.Button(TitleRide, "titleMenu", HalfRow(last, false, ItemPitch - ItemHeight), BikeShopText.TitleButton(Core.RideKind.Snowboard), ItemFont, UiColors.Button, UiColors.White);
            s.Button(TitleQuit, "titleMenu", HalfRow(last, true, ItemPitch - ItemHeight), "QUIT", ItemFont, UiColors.Button, UiColors.White);
            s.Button(TitleEncore, "titleMenu", last, EncoreLabel, ItemFont, UiColors.Button, UiColors.White).Hide();
            s.Text(TitleModeHint, null, UiPlace.Center(0f, -272f, 900f, 36f), "", 24, UiColors.Dim, UiAlign.Center);

            // Left column: the player's own records
            s.Panel("titleRecordsPanel", null, UiPlace.LeftCenter(50f, -80f, 440f, 306f), UiColors.Panel);
            s.Text("titleRecordsTitle", "titleRecordsPanel", UiPlace.TopStretch(22f, 14f, 34f), "YOUR MOUNTAIN", 24, UiColors.Ice, UiAlign.Left, true);
            s.Text("titleRecordLabels", "titleRecordsPanel", UiPlace.Stretch(22f, 14f, 22f, 60f),
                "Best distance\nBest trick score\nBest combo\nRuns\nTotal distance\nCoins saved\nAchievements", 26, UiColors.Dim, UiAlign.TopLeft);
            s.Text(TitleRecordValues, "titleRecordsPanel", UiPlace.Stretch(22f, 14f, 22f, 60f), "", 26, UiColors.White, UiAlign.TopRight, true);

            // Right column: the local leaderboard
            s.Panel("titleBoardPanel", null, UiPlace.RightCenter(50f, -80f, 440f, 306f), UiColors.Panel);
            s.Text(TitleBoardTitle, "titleBoardPanel", UiPlace.TopStretch(22f, 14f, 34f), "TOP RUNS", 24, UiColors.Ice, UiAlign.Left, true);
            s.Text(TitleBoardRuns, "titleBoardPanel", UiPlace.Stretch(22f, 14f, 22f, 60f), "", 26, UiColors.White, UiAlign.TopLeft, true);
            s.Text(TitleBoardModes, "titleBoardPanel", UiPlace.Stretch(22f, 14f, 22f, 60f), "", 26, UiColors.Dim, UiAlign.TopRight);

            // The footer: riding keys, then the throwing toys' keys, then how to work the menu
            s.Text(TitleControls, null, UiPlace.BottomStretch(40f, 118f, 32f),
                "A/D steer    W/S tuck/brake, flip in air    SPACE jump    Q/E carve/rodeo    1-4 grab    ESC or P pause", 24, UiColors.White, UiAlign.Center);
            s.Text(TitleToyControls, null, UiPlace.BottomStretch(40f, 84f, 30f),
                "F/LMB throw: tap short, hold far    RMB aim    C crosshair    V view", 24, UiColors.Ice, UiAlign.Center);
            s.Text(TitleNavHint, null, UiPlace.BottomStretch(40f, 48f, 30f),
                "W/S or stick: choose      A/D: change      ENTER, SPACE or (A): select", 20, UiColors.Dim, UiAlign.Center);
            s.Text(TitleVersion, null, UiPlace.BottomRight(24f, 14f, 320f, 24f), "", 18, UiColors.Dim, UiAlign.Right);

            return s;
        }

        /// <summary>
        /// Upright: a smaller logo at the top, the menu and its mode line about the middle, the
        /// records and the top runs side by side under them, the footer at the bottom.
        /// </summary>
        private static void PlaceTallTitle(UiScreen s)
        {
            s.Move("titleLogo", UiPlace.TopStretch(TallSide, 40f, 110f)).Sized(92);
            s.Move("titleTagline", UiPlace.TopStretch(TallSide, 152f, 40f)).Sized(30);
            s.Move(TitleNextUnlock, UiPlace.TopStretch(TallSide, 198f, 56f)).Wrapped();

            s.Move("titleMenu", UiPlace.Center(0f, 184f, 560f, MenuHeight));
            s.Move(TitleModeHint, UiPlace.Center(0f, -10f, 820f, 58f)).Wrapped();
            s.Move("titleRecordsPanel", UiPlace.Center(-218f, -212f, 420f, 306f));
            s.Move("titleBoardPanel", UiPlace.Center(218f, -212f, 420f, 306f));

            s.Move(TitleControls, UiPlace.BottomStretch(TallSide, 168f, TallFooter24)).Wrapped();
            s.Move(TitleToyControls, UiPlace.BottomStretch(TallSide, 104f, TallFooter24)).Wrapped();
            s.Move(TitleNavHint, UiPlace.BottomStretch(TallSide, 48f, TallFooter20)).Wrapped();
        }

        /// <summary>
        /// A phone held sideways: a smaller logo, a menu of fingertip rows with its mode line
        /// under it, the records and the top runs either side of it, the footer at the bottom.
        /// </summary>
        private static void PlaceWidePhoneTitle(UiScreen s)
        {
            s.Move("titleLogo", UiPlace.TopStretch(40f, 10f, 92f)).Sized(80);
            s.Move("titleTagline", UiPlace.TopCenter(0f, 102f, 1200f, 38f)).Sized(WidePhoneText);
            s.Move(TitleNextUnlock, UiPlace.TopStretch(60f, 140f, 38f)).Sized(WidePhoneText);

            // The menu and its mode line as one block, centred between the lines above (178 units
            // from the top) and the footer (144 from the bottom). The rows are wider than on a
            // desktop: "<  AVALANCHE  (LOCKED)  >" in 40 px capitals is about 620 across
            s.Move("titleMenu", UiPlace.Center(0f, 7f, 640f, WidePhoneMenuHeight));
            PlaceRows(s, TitleRows, WidePhonePitch, WidePhoneRow, WidePhoneRowFont);
            s.Move(TitleModeHint, UiPlace.Center(0f, -272f, 1500f, 38f)).Sized(WidePhoneText);

            // The records and the top runs level with the menu, at the sides: on the narrowest
            // landscape canvas (1610 wide) 33 units clear of it either side
            s.Move("titleRecordsPanel", UiPlace.LeftCenter(32f, 7f, 420f, 330f));
            s.Move("titleBoardPanel", UiPlace.RightCenter(32f, 7f, 420f, 330f));
            PhoneRecordTexts(s, 22f, WidePhoneText);

            // Closer to the sides than on a desktop, so the riding keys' line (102 characters)
            // stays on one line on that narrowest canvas
            s.Move(TitleControls, UiPlace.BottomStretch(24f, 108f, 36f)).Sized(WidePhoneText);
            s.Move(TitleToyControls, UiPlace.BottomStretch(24f, 70f, 36f)).Sized(WidePhoneText);
            s.Move(TitleNavHint, UiPlace.BottomStretch(24f, 32f, 36f)).Sized(WidePhoneText);
            s.Move(TitleVersion, UiPlace.BottomRight(24f, 6f, 320f, 24f));
        }

        /// <summary>
        /// A phone held upright: the logo, the tagline and the next unlock at the top, the footer
        /// at the bottom, and between them the menu, its mode line, and the records and the top
        /// runs side by side. The canvas is anything from about 1290 to 2700 units tall, so the
        /// middle is placed by shares of its height (Band): the menu from 46 % of the height (and
        /// 80 units) up to 75 % (and 100), a quarter of it for each row; the mode line just under
        /// it; the records hung from 28 % (and 224). On the smallest phone (1786 tall) the rows
        /// are 121 units, 40.8 px; on a taller canvas they grow and so do the spaces between.
        /// </summary>
        private static void PlaceTallPhoneTitle(UiScreen s)
        {
            s.Move("titleLogo", UiPlace.TopStretch(TallSide, 16f, 84f)).Sized(72);
            s.Move("titleTagline", UiPlace.TopStretch(TallSide, 100f, 38f)).Sized(TallPhoneText);
            s.Move(TitleNextUnlock, UiPlace.TopStretch(TallSide, 140f, 72f)).Sized(TallPhoneText);

            s.Move("titleMenu", Band(0f, 820f, 0.46f, 80f, 0.75f, 100f));
            ShareRows(s, TitleRows, TallPhoneRowFont);
            s.Move(TitleModeHint, Band(0f, 820f, 0.46f, 0f, 0.46f, 72f)).Sized(TallPhoneText);

            // A little wider than the desktop's panels, for the numbers at the larger size
            s.Move("titleRecordsPanel", Band(-219f, 426f, 0.28f, -100f, 0.28f, 224f));
            s.Move("titleBoardPanel", Band(219f, 426f, 0.28f, -100f, 0.28f, 224f));
            PhoneRecordTexts(s, 18f, TallPhoneText);

            s.Move(TitleControls, UiPlace.BottomStretch(TallSide, 184f, 72f)).Sized(TallPhoneText);
            s.Move(TitleToyControls, UiPlace.BottomStretch(TallSide, 108f, 72f)).Sized(TallPhoneText);
            s.Move(TitleNavHint, UiPlace.BottomStretch(TallSide, 32f, 72f)).Sized(TallPhoneText);
            s.Move(TitleVersion, UiPlace.BottomRight(24f, 4f, 320f, 24f));
        }

        /// <summary>
        /// The records' and the top runs' texts at a phone's size: each panel's title over its
        /// seven lines (labels and values in two columns), inset this far from the panel's sides.
        /// </summary>
        private static void PhoneRecordTexts(UiScreen s, float inset, int fontSize)
        {
            foreach (string title in new[] { "titleRecordsTitle", TitleBoardTitle })
            {
                s.Move(title, UiPlace.TopStretch(inset, 14f, 36f)).Sized(fontSize);
            }
            foreach (string lines in new[] { "titleRecordLabels", TitleRecordValues, TitleBoardRuns, TitleBoardModes })
            {
                s.Move(lines, UiPlace.Stretch(inset, 14f, inset, 58f)).Sized(fontSize);
            }
        }

        /// <summary>The landscape pause page (UiFormat.Wide).</summary>
        public static UiScreen BuildPause()
        {
            return BuildPause(UiFormat.Wide);
        }

        public static UiScreen BuildPause(UiFormat format)
        {
            return BuildPause(format, false);
        }

        /// <summary>The page for a screen of this shape, in its phone version when phone is true.</summary>
        public static UiScreen BuildPause(UiFormat format, bool phone)
        {
            UiScreen s = WidePause();
            if (format == UiFormat.Tall)
            {
                PlaceTallPause(s);
                if (phone) PlaceTallPhonePause(s);
            }
            else if (phone)
            {
                PlaceWidePhonePause(s);
            }
            return s;
        }

        private static UiScreen WidePause()
        {
            var s = new UiScreen("Pause");

            s.Panel("pauseDim", null, UiPlace.Stretch(), UiColors.ScreenDim);
            s.Text("pauseTitle", null, UiPlace.TopCenter(0f, 150f, 1200f, 120f), "PAUSED", 104, UiColors.White, UiAlign.Center, true);
            s.Text(PauseStats, null, UiPlace.TopStretch(60f, 280f, 40f), "", 28, UiColors.Ice, UiAlign.Center);

            s.Group("pauseMenu", null, UiPlace.Center(0f, -90f, 560f, MenuHeight));
            s.Button(PauseResume, "pauseMenu", UiPlace.TopStretch(0f, 0f, ItemHeight), "RESUME", ItemFont, UiColors.Button, UiColors.White);
            s.Button(PauseRestart, "pauseMenu", UiPlace.TopStretch(0f, ItemPitch, ItemHeight), "RESTART", ItemFont, UiColors.Button, UiColors.White);
            UiPlace shared = UiPlace.TopStretch(0f, 2f * ItemPitch, ItemHeight);
            s.Button(PauseGear, "pauseMenu", shared, "MY GEAR", ItemFont, UiColors.Button, UiColors.White);
            s.Button(PauseSettings, "pauseMenu", shared, "SETTINGS", ItemFont, UiColors.Button, UiColors.White);
            s.Button(PauseGuide, "pauseMenu", shared, GuideLabel, ItemFont, UiColors.Button, UiColors.White);
            PlaceThree(s, new[] { PauseGear, PauseSettings, PauseGuide }, shared, ItemPitch - ItemHeight, ItemFont);
            s.Button(PauseEnd, "pauseMenu", UiPlace.TopStretch(0f, 3f * ItemPitch, ItemHeight), "END RUN", ItemFont, UiColors.Button, UiColors.White);

            s.Text("pauseNavHint", null, UiPlace.BottomStretch(40f, 60f, 30f),
                "ESC or (B): resume      W/S or stick: choose      ENTER, SPACE or (A): select", 20, UiColors.Dim, UiAlign.Center);

            return s;
        }

        /// <summary>Upright: the title, the run so far and the menu as one block about the middle.</summary>
        private static void PlaceTallPause(UiScreen s)
        {
            s.Move("pauseTitle", UiPlace.Center(0f, 300f, 820f, 120f));
            s.Move(PauseStats, UiPlace.Center(0f, 196f, 820f, 66f)).Wrapped();
            s.Move("pauseMenu", UiPlace.Center(0f, -40f, 560f, MenuHeight));
            s.Move("pauseNavHint", UiPlace.BottomStretch(TallSide, 48f, TallFooter20)).Wrapped();
        }

        /// <summary>
        /// A phone held sideways: the title and the run so far higher up and smaller, the menu's
        /// fingertip rows centred between them and the footer.
        /// </summary>
        private static void PlaceWidePhonePause(UiScreen s)
        {
            s.Move("pauseTitle", UiPlace.TopCenter(0f, 30f, 1200f, 100f)).Sized(84);
            s.Move(PauseStats, UiPlace.TopStretch(60f, 136f, 38f)).Sized(WidePhoneText);

            // Midway between the run so far (174 units from the top) and the footer (68 from the bottom)
            s.Move("pauseMenu", UiPlace.Center(0f, -53f, 640f, WidePhoneMenuHeight));
            PlaceRows(s, PauseRows, WidePhonePitch, WidePhoneRow, WidePhoneRowFont);

            s.Move("pauseNavHint", UiPlace.BottomStretch(40f, 30f, 38f)).Sized(WidePhoneText);
        }

        /// <summary>
        /// A phone held upright: as upright on a desktop, the title over the run so far over the
        /// menu as one block about the middle, with rows that take the canvas's width.
        /// </summary>
        private static void PlaceTallPhonePause(UiScreen s)
        {
            s.Move("pauseTitle", UiPlace.Center(0f, 380f, 820f, 120f));
            s.Move(PauseStats, UiPlace.Center(0f, 268f, 820f, 72f)).Sized(TallPhoneText);
            s.Move("pauseMenu", UiPlace.Center(0f, -60f, 820f, TallPhoneMenuHeight));
            PlaceRows(s, PauseRows, TallPhonePitch, TallPhoneRow, TallPhoneRowFont);
            s.Move("pauseNavHint", UiPlace.BottomStretch(TallSide, 40f, 72f)).Sized(TallPhoneText);
        }

        /// <summary>A menu's rows down its group from the top, at a phone's pitch, height and font size.</summary>
        private static void PhoneRows(UiScreen s, string[] items, float pitch, float height, int fontSize)
        {
            for (int i = 0; i < items.Length; i++)
            {
                s.Move(items[i], UiPlace.TopStretch(0f, i * pitch, height)).Sized(fontSize);
            }
        }

        /// <summary>The landscape results page (UiFormat.Wide).</summary>
        public static UiScreen BuildGameOver()
        {
            return BuildGameOver(UiFormat.Wide);
        }

        public static UiScreen BuildGameOver(UiFormat format)
        {
            return BuildGameOver(format, false);
        }

        /// <summary>The page for a screen of this shape, in its phone version when phone is true.</summary>
        public static UiScreen BuildGameOver(UiFormat format, bool phone)
        {
            UiScreen s = WideGameOver();
            if (format == UiFormat.Tall)
            {
                PlaceTallGameOver(s);
                if (phone) PlaceTallPhoneGameOver(s);
            }
            else if (phone)
            {
                PlaceWidePhoneGameOver(s);
            }
            return s;
        }

        private static UiScreen WideGameOver()
        {
            var s = new UiScreen("GameOver");

            s.Panel("overDim", null, UiPlace.Stretch(), UiColors.ScreenDark);
            s.Text(OverTitle, null, UiPlace.TopStretch(40f, 70f, 150f), "SQUATCHED!", 128, UiColors.White, UiAlign.Center, true);
            s.Text(OverSubtitle, null, UiPlace.TopStretch(60f, 226f, 44f), "", 32, UiColors.Ice, UiAlign.Center);

            // Left: the run's numbers, labels and values as two aligned columns. Eleven lines
            // of 30 px text are about 380 px, which is what the panel has under its title.
            s.Panel(OverStatsPanel, null, UiPlace.Center(-320f, -42f, 600f, 466f), UiColors.Panel);
            s.Text(OverStatsTitle, OverStatsPanel, UiPlace.TopStretch(28f, 16f, 36f), OverStatsHeading, 26, UiColors.Ice, UiAlign.Left, true);
            s.Text(OverLabels, OverStatsPanel, UiPlace.Stretch(28f, 20f, 28f, 64f),
                string.Join("\n", OverRows), 30, UiColors.Dim, UiAlign.TopLeft);
            s.Text(OverValues, OverStatsPanel, UiPlace.Stretch(28f, 20f, 28f, 64f), "", 30, UiColors.White, UiAlign.TopRight, true);

            // Right: what the run earned
            s.Panel(OverNewsPanel, null, UiPlace.Center(320f, -42f, 600f, 466f), UiColors.Panel);
            s.Text(OverBadge, OverNewsPanel, UiPlace.TopStretch(28f, 16f, 44f), "", 34, UiColors.Gold, UiAlign.Left, true);
            s.Text(OverNews, OverNewsPanel, UiPlace.Stretch(28f, 20f, 28f, 72f), "", 26, UiColors.White, UiAlign.TopLeft);

            s.Button(OverAgain, null, UiPlace.BottomCenter(-210f, 120f, 390f, ItemHeight), "RIDE AGAIN", ItemFont, UiColors.Button, UiColors.White);
            s.Button(OverMenu, null, UiPlace.BottomCenter(210f, 120f, 390f, ItemHeight), "MENU", ItemFont, UiColors.Button, UiColors.White);
            s.Text("overNavHint", null, UiPlace.BottomStretch(40f, 60f, 30f),
                "R or (A): ride again      M or (B): menu", 20, UiColors.Dim, UiAlign.Center);

            return s;
        }

        /// <summary>
        /// Upright: the title over the run's numbers over what it earned, as one block about the
        /// middle (each panel a little shorter than side by side; eleven rows of 28 px still fit),
        /// and the two buttons at the bottom, under the thumbs.
        /// </summary>
        private static void PlaceTallGameOver(UiScreen s)
        {
            s.Move(OverTitle, UiPlace.Center(0f, 552f, 820f, 104f)).Sized(88);
            s.Move(OverSubtitle, UiPlace.Center(0f, 463f, 820f, 66f)).Sized(28).Wrapped();

            s.Move(OverStatsPanel, UiPlace.Center(0f, 208f, 600f, 432f));
            s.Move(OverLabels, UiPlace.Stretch(28f, 16f, 28f, 60f)).Sized(28);
            s.Move(OverValues, UiPlace.Stretch(28f, 16f, 28f, 60f)).Sized(28);
            s.Move(OverNewsPanel, UiPlace.Center(0f, -224f, 600f, 420f));

            s.Move(OverAgain, UiPlace.BottomCenter(-203f, 112f, 390f, ItemHeight));
            s.Move(OverMenu, UiPlace.BottomCenter(203f, 112f, 390f, ItemHeight));
            s.Move("overNavHint", UiPlace.BottomStretch(TallSide, 48f, TallFooter20)).Wrapped();
        }

        /// <summary>
        /// A phone held sideways: the title higher and smaller, the two panels centred between the
        /// subtitle and the buttons, and the buttons a fingertip tall over the footer. Eleven lines
        /// of 30 units fill 380 of the 406 the numbers have, and what the run earned has room for
        /// eleven, as on a desktop. The panels are wider than a desktop's so that the longest line
        /// of news ("Unlocked: Classic Yeti and Abominable skins", which never wraps) fits at 30.
        /// </summary>
        private static void PlaceWidePhoneGameOver(UiScreen s)
        {
            s.Move(OverTitle, UiPlace.TopStretch(40f, 12f, 100f)).Sized(84);
            s.Move(OverSubtitle, UiPlace.TopStretch(60f, 114f, 38f)).Sized(WidePhoneText);

            s.Move(OverStatsPanel, UiPlace.Center(-WidePhoneOverX, 20f, WidePhoneOverPanel, 480f));
            s.Move(OverStatsTitle, UiPlace.TopStretch(PhoneOverPadding, 14f, 36f)).Sized(WidePhoneText);
            s.Move(OverLabels, UiPlace.Stretch(PhoneOverPadding, 16f, PhoneOverPadding, 58f)).Sized(WidePhoneText);
            s.Move(OverValues, UiPlace.Stretch(PhoneOverPadding, 16f, PhoneOverPadding, 58f)).Sized(WidePhoneText);
            s.Move(OverNewsPanel, UiPlace.Center(WidePhoneOverX, 20f, WidePhoneOverPanel, 480f));
            s.Move(OverNews, UiPlace.Stretch(PhoneOverPadding, 16f, PhoneOverPadding, 64f)).Sized(WidePhoneText);

            s.Move(OverAgain, UiPlace.BottomCenter(-210f, 76f, 390f, WidePhoneRow)).Sized(WidePhoneRowFont);
            s.Move(OverMenu, UiPlace.BottomCenter(210f, 76f, 390f, WidePhoneRow)).Sized(WidePhoneRowFont);
            s.Move("overNavHint", UiPlace.BottomStretch(40f, 22f, 38f)).Sized(WidePhoneText);
        }

        /// <summary>
        /// A phone held upright: as upright on a desktop, the title over the run's numbers over
        /// what it earned, and the two buttons over the footer, under the thumbs. The block is
        /// centred between the canvas's top and the buttons, which is 112 units over the middle
        /// whatever the height: on the squarest upright canvas (1290 tall) it fills that space to
        /// within 7 units of either end. The numbers are eleven lines of 30 units and what the run
        /// earned has room for ten of 31, and each panel is wide enough
        /// for the longest line of news, which never wraps.
        /// </summary>
        private static void PlaceTallPhoneGameOver(UiScreen s)
        {
            s.Move(OverTitle, UiPlace.Center(0f, 596f, 820f, 84f)).Sized(72);
            s.Move(OverSubtitle, UiPlace.Center(0f, 516f, 820f, 72f)).Sized(TallPhoneText);

            s.Move(OverStatsPanel, UiPlace.Center(0f, 256f, TallPhoneOverPanel, 444f));
            s.Move(OverStatsTitle, UiPlace.TopStretch(PhoneOverPadding, 12f, 36f)).Sized(TallPhoneText);
            s.Move(OverLabels, UiPlace.Stretch(PhoneOverPadding, 10f, PhoneOverPadding, 54f)).Sized(TallPhoneNumbers);
            s.Move(OverValues, UiPlace.Stretch(PhoneOverPadding, 10f, PhoneOverPadding, 54f)).Sized(TallPhoneNumbers);
            s.Move(OverNewsPanel, UiPlace.Center(0f, -193f, TallPhoneOverPanel, 442f));
            s.Move(OverNews, UiPlace.Stretch(PhoneOverPadding, 16f, PhoneOverPadding, 68f)).Sized(TallPhoneText);

            s.Move(OverAgain, UiPlace.BottomCenter(-212f, 100f, 400f, TallPhoneRow)).Sized(TallPhoneRowFont);
            s.Move(OverMenu, UiPlace.BottomCenter(212f, 100f, 400f, TallPhoneRow)).Sized(TallPhoneRowFont);
            s.Move("overNavHint", UiPlace.BottomStretch(TallSide, 20f, 72f)).Sized(TallPhoneText);
        }

        /// <summary>The landscape settings page (UiFormat.Wide).</summary>
        public static UiScreen BuildSettings()
        {
            return BuildSettings(UiFormat.Wide);
        }

        public static UiScreen BuildSettings(UiFormat format)
        {
            return BuildSettings(format, false);
        }

        /// <summary>The page for a screen of this shape, in its phone version when phone is true.</summary>
        public static UiScreen BuildSettings(UiFormat format, bool phone)
        {
            UiScreen s = WideSettings();
            if (format == UiFormat.Tall)
            {
                PlaceTallSettings(s);
                if (phone) PlaceTallPhoneSettings(s);
            }
            else if (phone)
            {
                PlaceWidePhoneSettings(s);
            }
            return s;
        }

        private static UiScreen WideSettings()
        {
            var s = new UiScreen("Settings");

            s.Panel("setDim", null, UiPlace.Stretch(), UiColors.ScreenDark);
            s.Text(SetTitle, null, UiPlace.TopCenter(0f, SettingsTitleInset, 1200f, 104f), "SETTINGS", 88, UiColors.White, UiAlign.Center, true);

            s.Group("setMenu", null, UiPlace.Center(SettingsRowsX, SettingsCentreY, SettingsRowsWidth, SettingsMenuHeight));
            SettingRow(s, SetMaster, 0, "MASTER VOLUME", true);
            SettingRow(s, SetMusic, 1, "MUSIC", true);
            SettingRow(s, SetSfx, 2, "SOUND EFFECTS", true);
            SettingRow(s, SetLook, 3, "LOOK SENSITIVITY", true);
            SettingRow(s, SetHaptics, 4, "CONTROLLER RUMBLE", false);

            // Choices: a name to step through rather than a level. The rider's outfit and its
            // toy colour come first, then what the player has unlocked
            SettingRow(s, SetRider, 5, "RIDER", false, ChoiceValueWidth);
            SettingRow(s, SetColour, 6, "COLOUR", false, ChoiceValueWidth);
            SettingRow(s, SetSkin, 7, "SASQUATCH", false, ChoiceValueWidth);
            SettingRow(s, SetTrail, 8, "BOARD TRAIL", false, ChoiceValueWidth);

            // The last row's two halves: on to the display page, and back
            UiPlace last = UiPlace.TopStretch(0f, (SettingsRowCount - 1) * SettingPitch, SettingHeight);
            s.Button(SetDisplay, "setMenu", HalfRow(last, false, SettingPitch - SettingHeight), "DISPLAY", ItemFont, UiColors.Button, UiColors.White);
            s.Button(SetBack, "setMenu", HalfRow(last, true, SettingPitch - SettingHeight), "BACK", ItemFont, UiColors.Button, UiColors.White);

            // The colour's swatch: GameFlowUI moves it to sit just left of the colour's name
            s.Image(SetColourChip, SetColour, UiPlace.RightCenter(200f, 0f, ChipSize, ChipSize), ToySprites.Chip, UiColors.White);
            s.Image(SetColourFace, SetColourChip, UiPlace.Stretch(3f, 3f, 3f, 3f), ToySprites.Chip, UiColors.White);
            s.Image(SetColourShine, SetColourChip, UiPlace.Stretch(), ToySprites.ChipShine, UiColors.White);

            // Beside the rows: the rider as they will look, turning on a little stage
            s.Panel(SetPreviewPanel, null, UiPlace.Center(PreviewX, SettingsCentreY, PreviewWidth, PreviewHeight), UiColors.Panel);
            s.Image(SetPreviewStage, SetPreviewPanel, UiPlace.Stretch(14f, 96f, 14f, 14f), ToySprites.Glow, UiColors.Glow);
            s.Group(SetPreview, SetPreviewPanel, UiPlace.Stretch(14f, 96f, 14f, 14f));
            s.Text(SetPreviewName, SetPreviewPanel, UiPlace.BottomStretch(14f, 46f, 40f), "", 30, UiColors.White, UiAlign.Center, true);
            s.Text(SetPreviewNote, SetPreviewPanel, UiPlace.BottomStretch(14f, 14f, 30f), "", 20, UiColors.Ice, UiAlign.Center, true);

            // Under the rows: what the row under the cursor is about (the outfit's blurb, how
            // many skins or trails are unlocked and where the next one is)
            s.Text(SetHint, null, UiPlace.Center(SettingsRowsX, SettingsCentreY - SettingsMenuHeight * 0.5f - SettingsHintGap, 1100f, 32f),
                "", 22, UiColors.Dim, UiAlign.Center);

            s.Text(SetNavHint, null, UiPlace.BottomStretch(40f, 60f, 30f),
                "W/S or stick: choose      A/D: change      ESC or (B): back", 20, UiColors.Dim, UiAlign.Center);

            return s;
        }

        /// <summary>
        /// Upright: one block about the middle, the title over the rider over the rows. The rider
        /// gets a wide, short panel with the picture at its left and the caption beside it; the
        /// rows take the canvas's width (less a margin), their insides as in landscape.
        /// </summary>
        private static void PlaceTallSettings(UiScreen s)
        {
            s.Move(SetTitle, UiPlace.Center(0f, 539f, 820f, 84f)).Sized(72);

            s.Move(SetPreviewPanel, UiPlace.Center(0f, 341f, 852f, 280f));
            s.Move(SetPreviewStage, UiPlace.LeftCenter(14f, 0f, 189f, 252f));
            s.Move(SetPreview, UiPlace.LeftCenter(14f, 0f, 189f, 252f));
            s.Move(SetPreviewName, UiPlace.LeftCenter(220f, 22f, 612f, 44f)).Sized(32).Aligned(UiAlign.Left);
            s.Move(SetPreviewNote, UiPlace.LeftCenter(220f, -24f, 612f, 30f)).Sized(22).Aligned(UiAlign.Left);

            s.Move("setMenu", UiPlace.Center(0f, -131f, 852f, SettingsMenuHeight));
            s.Move(SetHint, UiPlace.Center(0f, -485f, 820f, 52f)).Wrapped();
            s.Move(SetNavHint, UiPlace.BottomStretch(TallSide, 40f, TallFooter20)).Wrapped();
        }

        /// <summary>
        /// A phone held sideways: ten rows a fingertip tall do not fit one column, so they make two
        /// beside the rider, the five levels at the left and the four choices, and DISPLAY and BACK
        /// side by side under them, at the right. A level's bar runs along the bottom of its row, under its name and number, so a
        /// tap left of the row's middle turns it down and one right of it turns it up.
        /// </summary>
        private static void PlaceWidePhoneSettings(UiScreen s)
        {
            s.Move(SetTitle, UiPlace.TopCenter(0f, 12f, 1200f, 72f)).Sized(60);

            // The rows (two columns, 1144 across) and the rider (386) side by side, 28 apart, the
            // pair centred across: on the narrowest landscape canvas (1610) 26 units from either
            // side. The rows and the hint under them are centred between the title and the footer
            s.Move("setMenu", UiPlace.Center(-207f, 12f, 1144f, WidePhoneSettingsHeight));
            for (int i = 0; i < LevelRows.Length; i++)
            {
                s.Move(LevelRows[i], UiPlace.TopLeft(0f, i * WidePhonePitch, 500f, WidePhoneRow)).Sized(WidePhoneSettingFont);
                s.Move(LevelRows[i] + ValueSuffix, UiPlace.RightCenter(ValueInset, 0f, 120f, 44f)).Sized(WidePhoneSettingFont);
            }
            foreach (string id in BarRows)
            {
                s.Move(id + BarSuffix, UiPlace.BottomStretch(ValueInset, 12f, 12f));
            }
            for (int i = 0; i < ChoiceRows.Length; i++)
            {
                s.Move(ChoiceRows[i], UiPlace.TopRight(0f, i * WidePhonePitch, 620f, WidePhoneRow)).Sized(WidePhoneSettingFont);
                s.Move(ChoiceRows[i] + ValueSuffix, UiPlace.RightCenter(ValueInset, 0f, ChoiceValueWidth, 44f)).Sized(WidePhoneSettingFont);
            }
            float lastRow = ChoiceRows.Length * WidePhonePitch;
            s.Move(SetDisplay, UiPlace.TopRight(316f, lastRow, 304f, WidePhoneRow)).Sized(WidePhoneRowFont);
            s.Move(SetBack, UiPlace.TopRight(0f, lastRow, 304f, WidePhoneRow)).Sized(WidePhoneRowFont);

            // The rider as tall as the rows, its 3:4 picture over its caption
            s.Move(SetPreviewPanel, UiPlace.Center(586f, 12f, 386f, WidePhoneSettingsHeight));
            s.Move(SetPreviewStage, UiPlace.TopCenter(0f, 14f, 354f, 472f));
            s.Move(SetPreview, UiPlace.TopCenter(0f, 14f, 354f, 472f));
            s.Move(SetPreviewName, UiPlace.BottomStretch(14f, 66f, 44f)).Sized(WidePhoneSettingFont);
            s.Move(SetPreviewNote, UiPlace.BottomStretch(14f, 18f, 40f)).Sized(WidePhoneText);

            s.Move(SetHint, UiPlace.Center(-207f, -341f, 1144f, 38f)).Sized(WidePhoneText);
            s.Move(SetNavHint, UiPlace.BottomStretch(40f, 22f, 38f)).Sized(WidePhoneText);
        }

        /// <summary>
        /// A phone held upright: the title and the rider at the top, the hint and the footer at
        /// the bottom, and the ten rows sharing all the height between them (Band), a tenth each:
        /// on the smallest phone (1786 tall) 120 units a row, 40.2 px. A level's bar sits between
        /// its name and its number, as upright on a desktop.
        /// </summary>
        private static void PlaceTallPhoneSettings(UiScreen s)
        {
            s.Move(SetTitle, UiPlace.TopCenter(0f, 10f, 820f, 54f)).Sized(46);

            s.Move(SetPreviewPanel, UiPlace.TopCenter(0f, 72f, 852f, 208f));
            s.Move(SetPreviewStage, UiPlace.LeftCenter(14f, 0f, 135f, 180f));
            s.Move(SetPreview, UiPlace.LeftCenter(14f, 0f, 135f, 180f));
            s.Move(SetPreviewName, UiPlace.LeftCenter(166f, 24f, 660f, 40f)).Sized(TallPhoneSettingFont);
            s.Move(SetPreviewNote, UiPlace.LeftCenter(166f, -22f, 660f, 38f)).Sized(TallPhoneText);

            // From 290 units under the top (the rider's panel ends at 280) to 170 over the bottom
            // (the hint's top is at 160)
            s.Move("setMenu", Band(0f, 852f, 0f, 170f, 1f, -290f));
            int last = SettingsRowCount - 1;
            for (int i = 0; i < last; i++)
            {
                s.Move(SettingsItems[i], ShareRow(i, SettingsRowCount)).Sized(TallPhoneSettingFont);
            }
            s.Move(SetDisplay, HalfRow(ShareRow(last, SettingsRowCount), false, TallPhoneGap)).Sized(TallPhoneBackFont);
            s.Move(SetBack, HalfRow(ShareRow(last, SettingsRowCount), true, TallPhoneGap)).Sized(TallPhoneBackFont);
            foreach (string id in LevelRows)
            {
                s.Move(id + ValueSuffix, UiPlace.RightCenter(ValueInset, 0f, 160f, 44f)).Sized(TallPhoneSettingFont);
            }
            foreach (string id in BarRows)
            {
                s.Move(id + BarSuffix, UiPlace.RightCenter(196f, 0f, 220f, 14f));
            }
            foreach (string id in ChoiceRows)
            {
                s.Move(id + ValueSuffix, UiPlace.RightCenter(ValueInset, 0f, ChoiceValueWidth, 44f)).Sized(TallPhoneSettingFont);
            }

            s.Move(SetHint, UiPlace.BottomStretch(TallSide, 88f, 72f)).Sized(TallPhoneText);
            s.Move(SetNavHint, UiPlace.BottomStretch(TallSide, 10f, 72f)).Sized(TallPhoneText);
        }

        /// <summary>
        /// A box x units right of its parent's middle and this wide, whose bottom edge sits at
        /// bottomShare of the parent's height plus bottom units and whose top edge sits at
        /// topShare of it plus top (Y up). A part placed this way moves, and grows, with the
        /// height of the canvas, which upright on a phone is anything from about 1290 to 2700.
        /// </summary>
        private static UiPlace Band(float x, float width, float bottomShare, float bottom, float topShare, float top)
        {
            return new UiPlace
            {
                AnchorMinX = 0.5f, AnchorMinY = bottomShare, AnchorMaxX = 0.5f, AnchorMaxY = topShare,
                PivotX = 0.5f, PivotY = 0.5f,
                X = x, Y = (bottom + top) * 0.5f, W = width, H = top - bottom
            };
        }

        /// <summary>
        /// Row index of count, from the top, in a group whose height follows the canvas's (Band):
        /// an equal share of the group each, the full width, gap apart.
        /// </summary>
        private static UiPlace ShareRow(int index, int count, float gap = TallPhoneGap)
        {
            return new UiPlace
            {
                AnchorMinX = 0f, AnchorMinY = (count - 1 - index) / (float)count,
                AnchorMaxX = 1f, AnchorMaxY = (count - index) / (float)count,
                PivotX = 0.5f, PivotY = 0.5f,
                X = 0f, Y = 0f, W = 0f, H = -gap
            };
        }

        private static void SettingRow(UiScreen s, string id, int index, string label, bool hasBar, float valueWidth = 160f)
        {
            UiNode row = s.Button(id, "setMenu", UiPlace.TopStretch(0f, index * SettingPitch, SettingHeight), label, 28, UiColors.Button, UiColors.White);
            row.Align = UiAlign.Left;

            s.Text(id + ValueSuffix, id, UiPlace.RightCenter(ValueInset, 0f, valueWidth, 40f), "", 28, UiColors.White, UiAlign.Right, true);
            if (hasBar)
            {
                s.Bar(id + BarSuffix, id, UiPlace.RightCenter(196f, 0f, 220f, 10f), UiColors.Track, UiColors.Ice);
            }
        }
    }
}
