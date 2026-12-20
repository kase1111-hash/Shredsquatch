namespace Shredsquatch.UI.Layout
{
    /// <summary>
    /// The menu screens on a 1920x1080 reference canvas: title, pause, game over and settings.
    /// Every selectable row is a Button node; the lists below give their order for navigation.
    ///
    /// Each page also comes upright (UiFormat.Tall, canvases 900 to 1610 wide): the same nodes
    /// in one column, so a page that is up when the phone turns is re-placed where it stands
    /// (UiFactory.Relayout). Footer lines wrap to two lines there, as the narrow canvas needs.
    /// </summary>
    public static class MenuLayout
    {
        // Title
        public const string TitlePlay = "titlePlay";
        public const string TitleMode = "titleMode";
        public const string TitleSettings = "titleSettings";
        public const string TitleQuit = "titleQuit";
        public const string TitleModeHint = "titleModeHint";
        public const string TitleNextUnlock = "titleNextUnlock";
        public const string TitleRecordValues = "titleRecordValues";
        public const string TitleBoardRuns = "titleBoardRuns";
        public const string TitleBoardModes = "titleBoardModes";
        public const string TitleVersion = "titleVersion";
        public const string TitleControls = "titleControls";
        public const string TitleToyControls = "titleToyControls";
        public const string TitleNavHint = "titleNavHint";
        public static readonly string[] TitleItems = { TitlePlay, TitleMode, TitleSettings, TitleQuit };

        // Pause
        public const string PauseResume = "pauseResume";
        public const string PauseRestart = "pauseRestart";
        public const string PauseSettings = "pauseSettings";
        public const string PauseEnd = "pauseEnd";
        public const string PauseStats = "pauseStats";
        public static readonly string[] PauseItems = { PauseResume, PauseRestart, PauseSettings, PauseEnd };

        // Game over
        public const string OverTitle = "overTitle";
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
        /// The results rows, top to bottom. GameFlowUI writes a value for each, and leaves out
        /// the targets row (and its value) for a run that hit nothing.
        /// </summary>
        public static readonly string[] OverRows =
        {
            "Distance", "Trick score", "Tricks landed", "Best combo", "Targets hit",
            "Top speed", "Coins", "Time", "Bonus", "Total score"
        };
        public const int OverTargetsRow = 4;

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
            SetMaster, SetMusic, SetSfx, SetLook, SetHaptics, SetRider, SetColour, SetSkin, SetTrail, SetBack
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
        private static float SettingsMenuHeight => (SettingsItems.Length - 1) * SettingPitch + SettingHeight;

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

        /// <summary>The landscape title page (UiFormat.Wide).</summary>
        public static UiScreen BuildTitle()
        {
            return BuildTitle(UiFormat.Wide);
        }

        public static UiScreen BuildTitle(UiFormat format)
        {
            UiScreen s = WideTitle();
            if (format == UiFormat.Tall) PlaceTallTitle(s);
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
            s.Button(TitlePlay, "titleMenu", UiPlace.TopStretch(0f, 0f, ItemHeight), "DROP IN", ItemFont, UiColors.Button, UiColors.White);
            s.Button(TitleMode, "titleMenu", UiPlace.TopStretch(0f, ItemPitch, ItemHeight), "<  STANDARD  >", ItemFont, UiColors.Button, UiColors.White);
            s.Button(TitleSettings, "titleMenu", UiPlace.TopStretch(0f, 2f * ItemPitch, ItemHeight), "SETTINGS", ItemFont, UiColors.Button, UiColors.White);
            s.Button(TitleQuit, "titleMenu", UiPlace.TopStretch(0f, 3f * ItemPitch, ItemHeight), "QUIT", ItemFont, UiColors.Button, UiColors.White);
            s.Text(TitleModeHint, null, UiPlace.Center(0f, -272f, 900f, 36f), "", 24, UiColors.Dim, UiAlign.Center);

            // Left column: the player's own records
            s.Panel("titleRecordsPanel", null, UiPlace.LeftCenter(50f, -80f, 440f, 306f), UiColors.Panel);
            s.Text("titleRecordsTitle", "titleRecordsPanel", UiPlace.TopStretch(22f, 14f, 34f), "YOUR MOUNTAIN", 24, UiColors.Ice, UiAlign.Left, true);
            s.Text("titleRecordLabels", "titleRecordsPanel", UiPlace.Stretch(22f, 14f, 22f, 60f),
                "Best distance\nBest trick score\nBest combo\nRuns\nTotal distance\nCoins\nAchievements", 26, UiColors.Dim, UiAlign.TopLeft);
            s.Text(TitleRecordValues, "titleRecordsPanel", UiPlace.Stretch(22f, 14f, 22f, 60f), "", 26, UiColors.White, UiAlign.TopRight, true);

            // Right column: the local leaderboard
            s.Panel("titleBoardPanel", null, UiPlace.RightCenter(50f, -80f, 440f, 306f), UiColors.Panel);
            s.Text("titleBoardTitle", "titleBoardPanel", UiPlace.TopStretch(22f, 14f, 34f), "TOP RUNS", 24, UiColors.Ice, UiAlign.Left, true);
            s.Text(TitleBoardRuns, "titleBoardPanel", UiPlace.Stretch(22f, 14f, 22f, 60f), "", 26, UiColors.White, UiAlign.TopLeft, true);
            s.Text(TitleBoardModes, "titleBoardPanel", UiPlace.Stretch(22f, 14f, 22f, 60f), "", 26, UiColors.Dim, UiAlign.TopRight);

            // The footer: riding keys, then the throwing toys' keys, then how to work the menu
            s.Text(TitleControls, null, UiPlace.BottomStretch(40f, 118f, 32f),
                "A/D steer    W tuck    S brake    SPACE jump (hold to charge)    Q/E spin    1-4 grab    ESC or P pause", 24, UiColors.White, UiAlign.Center);
            s.Text(TitleToyControls, null, UiPlace.BottomStretch(40f, 84f, 30f),
                "F/LMB throw    RMB aim    C crosshair    V view", 24, UiColors.Ice, UiAlign.Center);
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

        /// <summary>The landscape pause page (UiFormat.Wide).</summary>
        public static UiScreen BuildPause()
        {
            return BuildPause(UiFormat.Wide);
        }

        public static UiScreen BuildPause(UiFormat format)
        {
            UiScreen s = WidePause();
            if (format == UiFormat.Tall) PlaceTallPause(s);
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
            s.Button(PauseSettings, "pauseMenu", UiPlace.TopStretch(0f, 2f * ItemPitch, ItemHeight), "SETTINGS", ItemFont, UiColors.Button, UiColors.White);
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

        /// <summary>The landscape results page (UiFormat.Wide).</summary>
        public static UiScreen BuildGameOver()
        {
            return BuildGameOver(UiFormat.Wide);
        }

        public static UiScreen BuildGameOver(UiFormat format)
        {
            UiScreen s = WideGameOver();
            if (format == UiFormat.Tall) PlaceTallGameOver(s);
            return s;
        }

        private static UiScreen WideGameOver()
        {
            var s = new UiScreen("GameOver");

            s.Panel("overDim", null, UiPlace.Stretch(), UiColors.ScreenDark);
            s.Text(OverTitle, null, UiPlace.TopStretch(40f, 70f, 150f), "SQUATCHED!", 128, UiColors.White, UiAlign.Center, true);
            s.Text(OverSubtitle, null, UiPlace.TopStretch(60f, 226f, 44f), "", 32, UiColors.Ice, UiAlign.Center);

            // Left: the run's numbers, labels and values as two aligned columns. Ten lines of
            // 30 px text are about 345 px, which is what the panel has under its title.
            s.Panel(OverStatsPanel, null, UiPlace.Center(-320f, -42f, 600f, 440f), UiColors.Panel);
            s.Text("overStatsTitle", OverStatsPanel, UiPlace.TopStretch(28f, 16f, 36f), "THIS RUN", 26, UiColors.Ice, UiAlign.Left, true);
            s.Text(OverLabels, OverStatsPanel, UiPlace.Stretch(28f, 20f, 28f, 64f),
                string.Join("\n", OverRows), 30, UiColors.Dim, UiAlign.TopLeft);
            s.Text(OverValues, OverStatsPanel, UiPlace.Stretch(28f, 20f, 28f, 64f), "", 30, UiColors.White, UiAlign.TopRight, true);

            // Right: what the run earned
            s.Panel(OverNewsPanel, null, UiPlace.Center(320f, -42f, 600f, 440f), UiColors.Panel);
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
        /// middle (each panel a little shorter than side by side; ten rows of 28 px still fit),
        /// and the two buttons at the bottom, under the thumbs.
        /// </summary>
        private static void PlaceTallGameOver(UiScreen s)
        {
            s.Move(OverTitle, UiPlace.Center(0f, 552f, 820f, 104f)).Sized(88);
            s.Move(OverSubtitle, UiPlace.Center(0f, 463f, 820f, 66f)).Sized(28).Wrapped();

            s.Move(OverStatsPanel, UiPlace.Center(0f, 208f, 600f, 420f));
            s.Move(OverLabels, UiPlace.Stretch(28f, 16f, 28f, 60f)).Sized(28);
            s.Move(OverValues, UiPlace.Stretch(28f, 16f, 28f, 60f)).Sized(28);
            s.Move(OverNewsPanel, UiPlace.Center(0f, -224f, 600f, 420f));

            s.Move(OverAgain, UiPlace.BottomCenter(-203f, 112f, 390f, ItemHeight));
            s.Move(OverMenu, UiPlace.BottomCenter(203f, 112f, 390f, ItemHeight));
            s.Move("overNavHint", UiPlace.BottomStretch(TallSide, 48f, TallFooter20)).Wrapped();
        }

        /// <summary>The landscape settings page (UiFormat.Wide).</summary>
        public static UiScreen BuildSettings()
        {
            return BuildSettings(UiFormat.Wide);
        }

        public static UiScreen BuildSettings(UiFormat format)
        {
            UiScreen s = WideSettings();
            if (format == UiFormat.Tall) PlaceTallSettings(s);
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
            s.Button(SetBack, "setMenu", UiPlace.TopStretch(0f, 9f * SettingPitch, SettingHeight), "BACK", ItemFont, UiColors.Button, UiColors.White);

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
