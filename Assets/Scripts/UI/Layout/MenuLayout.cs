namespace Shredsquatch.UI.Layout
{
    /// <summary>
    /// The menu screens on a 1920x1080 reference canvas: title, pause, game over and settings.
    /// Every selectable row is a Button node; the lists below give their order for navigation.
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
        public static readonly string[] OverItems = { OverAgain, OverMenu };

        // Settings
        public const string SetMaster = "setMaster";
        public const string SetMusic = "setMusic";
        public const string SetSfx = "setSfx";
        public const string SetLook = "setLook";
        public const string SetHaptics = "setHaptics";
        public const string SetSkin = "setSkin";
        public const string SetTrail = "setTrail";
        public const string SetBack = "setBack";
        public const string SetHint = "setHint";
        public static readonly string[] SettingsItems =
        {
            SetMaster, SetMusic, SetSfx, SetLook, SetHaptics, SetSkin, SetTrail, SetBack
        };

        /// <summary>Suffix of the value text that sits at the right of a settings row.</summary>
        public const string ValueSuffix = "Value";

        /// <summary>Suffix of the bar that sits under a settings row's label.</summary>
        public const string BarSuffix = "Bar";

        private const float ItemHeight = 66f;
        private const float ItemPitch = 80f;
        private const int ItemFont = 34;

        // Settings has twice the rows of the other pages, so they are a little tighter: on an
        // ultrawide screen the canvas is only about 935 px tall
        private const float SettingHeight = 62f;
        private const float SettingPitch = 72f;
        private const float SettingsCentreY = -36f;

        public static UiScreen BuildTitle()
        {
            var s = new UiScreen("Title");

            s.Panel("titleDim", null, UiPlace.Stretch(), UiColors.ScreenDim);
            s.Text("titleLogo", null, UiPlace.TopStretch(40f, 96f, 160f), "SHREDSQUATCH", 136, UiColors.White, UiAlign.Center, true);
            s.Text("titleTagline", null, UiPlace.TopCenter(0f, 262f, 1200f, 44f), "Shred far. Squatch hard.", 34, UiColors.Ice, UiAlign.Center);
            s.Text(TitleNextUnlock, null, UiPlace.TopStretch(60f, 330f, 34f), "", 24, UiColors.Gold, UiAlign.Center);

            // Centre column: the menu
            s.Group("titleMenu", null, UiPlace.Center(0f, -80f, 560f, 3f * ItemPitch + ItemHeight));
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

            s.Text("titleControls", null, UiPlace.BottomStretch(40f, 92f, 36f),
                "A/D steer    W tuck    S brake    SPACE jump (hold to charge)    Q/E spin    1-4 grab    ESC or P pause", 24, UiColors.White, UiAlign.Center);
            s.Text("titleNavHint", null, UiPlace.BottomStretch(40f, 48f, 30f),
                "W/S or stick: choose      A/D: change      ENTER, SPACE or (A): select", 20, UiColors.Dim, UiAlign.Center);
            s.Text(TitleVersion, null, UiPlace.BottomRight(24f, 14f, 320f, 24f), "", 18, UiColors.Dim, UiAlign.Right);

            return s;
        }

        public static UiScreen BuildPause()
        {
            var s = new UiScreen("Pause");

            s.Panel("pauseDim", null, UiPlace.Stretch(), UiColors.ScreenDim);
            s.Text("pauseTitle", null, UiPlace.TopCenter(0f, 150f, 1200f, 120f), "PAUSED", 104, UiColors.White, UiAlign.Center, true);
            s.Text(PauseStats, null, UiPlace.TopStretch(60f, 280f, 40f), "", 28, UiColors.Ice, UiAlign.Center);

            s.Group("pauseMenu", null, UiPlace.Center(0f, -90f, 560f, 3f * ItemPitch + ItemHeight));
            s.Button(PauseResume, "pauseMenu", UiPlace.TopStretch(0f, 0f, ItemHeight), "RESUME", ItemFont, UiColors.Button, UiColors.White);
            s.Button(PauseRestart, "pauseMenu", UiPlace.TopStretch(0f, ItemPitch, ItemHeight), "RESTART", ItemFont, UiColors.Button, UiColors.White);
            s.Button(PauseSettings, "pauseMenu", UiPlace.TopStretch(0f, 2f * ItemPitch, ItemHeight), "SETTINGS", ItemFont, UiColors.Button, UiColors.White);
            s.Button(PauseEnd, "pauseMenu", UiPlace.TopStretch(0f, 3f * ItemPitch, ItemHeight), "END RUN", ItemFont, UiColors.Button, UiColors.White);

            s.Text("pauseNavHint", null, UiPlace.BottomStretch(40f, 60f, 30f),
                "ESC or (B): resume      W/S or stick: choose      ENTER, SPACE or (A): select", 20, UiColors.Dim, UiAlign.Center);

            return s;
        }

        public static UiScreen BuildGameOver()
        {
            var s = new UiScreen("GameOver");

            s.Panel("overDim", null, UiPlace.Stretch(), UiColors.ScreenDark);
            s.Text(OverTitle, null, UiPlace.TopStretch(40f, 70f, 150f), "SQUATCHED!", 128, UiColors.White, UiAlign.Center, true);
            s.Text(OverSubtitle, null, UiPlace.TopStretch(60f, 226f, 44f), "", 32, UiColors.Ice, UiAlign.Center);

            // Left: the run's numbers, labels and values as two aligned columns. Nine lines of
            // 30 px text are about 310 px, which is what the panel has under its title.
            s.Panel("overStatsPanel", null, UiPlace.Center(-320f, -60f, 600f, 400f), UiColors.Panel);
            s.Text("overStatsTitle", "overStatsPanel", UiPlace.TopStretch(28f, 16f, 36f), "THIS RUN", 26, UiColors.Ice, UiAlign.Left, true);
            s.Text(OverLabels, "overStatsPanel", UiPlace.Stretch(28f, 20f, 28f, 64f),
                "Distance\nTrick score\nTricks landed\nBest combo\nTop speed\nCoins\nTime\nBonus\nTotal score", 30, UiColors.Dim, UiAlign.TopLeft);
            s.Text(OverValues, "overStatsPanel", UiPlace.Stretch(28f, 20f, 28f, 64f), "", 30, UiColors.White, UiAlign.TopRight, true);

            // Right: what the run earned
            s.Panel("overNewsPanel", null, UiPlace.Center(320f, -60f, 600f, 400f), UiColors.Panel);
            s.Text(OverBadge, "overNewsPanel", UiPlace.TopStretch(28f, 16f, 44f), "", 34, UiColors.Gold, UiAlign.Left, true);
            s.Text(OverNews, "overNewsPanel", UiPlace.Stretch(28f, 20f, 28f, 72f), "", 26, UiColors.White, UiAlign.TopLeft);

            s.Button(OverAgain, null, UiPlace.BottomCenter(-210f, 120f, 390f, ItemHeight), "RIDE AGAIN", ItemFont, UiColors.Button, UiColors.White);
            s.Button(OverMenu, null, UiPlace.BottomCenter(210f, 120f, 390f, ItemHeight), "MENU", ItemFont, UiColors.Button, UiColors.White);
            s.Text("overNavHint", null, UiPlace.BottomStretch(40f, 60f, 30f),
                "R or (A): ride again      M or (B): menu", 20, UiColors.Dim, UiAlign.Center);

            return s;
        }

        public static UiScreen BuildSettings()
        {
            var s = new UiScreen("Settings");

            s.Panel("setDim", null, UiPlace.Stretch(), UiColors.ScreenDark);
            s.Text("setTitle", null, UiPlace.TopCenter(0f, 100f, 1200f, 104f), "SETTINGS", 88, UiColors.White, UiAlign.Center, true);

            float menuHeight = (SettingsItems.Length - 1) * SettingPitch + SettingHeight;
            s.Group("setMenu", null, UiPlace.Center(0f, SettingsCentreY, 760f, menuHeight));
            SettingRow(s, SetMaster, 0, "MASTER VOLUME", true);
            SettingRow(s, SetMusic, 1, "MUSIC", true);
            SettingRow(s, SetSfx, 2, "SOUND EFFECTS", true);
            SettingRow(s, SetLook, 3, "LOOK SENSITIVITY", true);
            SettingRow(s, SetHaptics, 4, "CONTROLLER RUMBLE", false);

            // What the player has unlocked: a name to step through rather than a level
            SettingRow(s, SetSkin, 5, "SASQUATCH", false, 420f);
            SettingRow(s, SetTrail, 6, "BOARD TRAIL", false, 420f);
            s.Button(SetBack, "setMenu", UiPlace.TopStretch(0f, 7f * SettingPitch, SettingHeight), "BACK", ItemFont, UiColors.Button, UiColors.White);

            // Under the rows: how many skins or trails are unlocked and where the next one is,
            // while one of those two rows is under the cursor
            s.Text(SetHint, null, UiPlace.Center(0f, SettingsCentreY - menuHeight * 0.5f - 30f, 1100f, 32f), "", 22, UiColors.Dim, UiAlign.Center);

            s.Text("setNavHint", null, UiPlace.BottomStretch(40f, 60f, 30f),
                "W/S or stick: choose      A/D: change      ESC or (B): back", 20, UiColors.Dim, UiAlign.Center);

            return s;
        }

        private static void SettingRow(UiScreen s, string id, int index, string label, bool hasBar, float valueWidth = 160f)
        {
            UiNode row = s.Button(id, "setMenu", UiPlace.TopStretch(0f, index * SettingPitch, SettingHeight), label, 28, UiColors.Button, UiColors.White);
            row.Align = UiAlign.Left;

            s.Text(id + ValueSuffix, id, UiPlace.RightCenter(24f, 0f, valueWidth, 40f), "", 28, UiColors.White, UiAlign.Right, true);
            if (hasBar)
            {
                s.Bar(id + BarSuffix, id, UiPlace.RightCenter(196f, 0f, 220f, 10f), UiColors.Track, UiColors.Ice);
            }
        }
    }
}
