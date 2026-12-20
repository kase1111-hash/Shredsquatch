namespace Shredsquatch.UI.Layout
{
    /// <summary>
    /// The in-run HUD on a 1920x1080 reference canvas. The centre of the screen is the rider's
    /// sightline and stays empty: stats sit in the corners, popups above the horizon, meters below it.
    /// </summary>
    public static class HudLayout
    {
        // Node ids HUDController looks up
        public const string Vignette = "vignette";
        public const string Distance = "distance";
        public const string Best = "best";
        public const string ModeLabel = "modeLabel";
        public const string Score = "score";
        public const string ScoreLabel = "scoreLabel";
        public const string Coins = "coins";
        public const string Speed = "speed";
        public const string SpeedBar = "speedBar";
        public const string ChasePanel = "chasePanel";
        public const string ChaseLabel = "chaseLabel";
        public const string ChaseDistance = "chaseDistance";
        public const string ChaseBar = "chaseBar";
        public const string BearPanel = "bearPanel";
        public const string BearLabel = "bearLabel";
        public const string BearDistance = "bearDistance";
        public const string BearBar = "bearBar";
        public const string Announce = "announce";
        public const string AnnounceSub = "announceSub";
        public const string TrickName = "trickName";
        public const string TrickPoints = "trickPoints";
        public const string Combo = "combo";
        public const string Balance = "balance";
        public const string BalanceMarker = "balanceMarker";
        public const string Charge = "charge";
        public const string ChargeBar = "chargeBar";
        public const string Toast = "toast";
        public const string ToastTitle = "toastTitle";
        public const string ToastText = "toastText";
        public const string Prompt = "prompt";
        public const string PromptText = "promptText";
        public const string HazardLeft = "hazardLeft";
        public const string HazardLeftMark = "hazardLeftMark";
        public const string HazardLeftLabel = "hazardLeftLabel";
        public const string HazardRight = "hazardRight";
        public const string HazardRightMark = "hazardRightMark";
        public const string HazardRightLabel = "hazardRightLabel";
        public const string Crosshair = "crosshair";
        public const string CrosshairArc = "crosshairArc";
        public const string CrosshairRing = "crosshairRing";
        public const string CrosshairDot = "crosshairDot";
        public const string CrosshairHit = "crosshairHit";

        /// <summary>
        /// The sightline: the middle of the screen, where the slope ahead is, which nothing but the
        /// crosshair may cover. It reaches this far either side of the centre, and this far below
        /// and above it.
        /// </summary>
        public const float SightlineHalfWidth = 300f;
        public const float SightlineBelow = 150f;
        public const float SightlineAbove = 90f;

        /// <summary>
        /// The crosshair's box. It sits on the screen centre, and at 2560x1080 the combo popup's
        /// bottom edge is only 19.7 px above that, so the box (and the hit marker's punch inside
        /// it) stays under 38 px.
        /// </summary>
        public const float CrosshairSize = 36f;

        /// <summary>The chase panel's caption, and what it says while the Sasquatch is dazed.</summary>
        public const string ChaseName = "SASQUATCH";
        public const string ChaseDazed = "SASQUATCH  DAZED";

        /// <summary>
        /// The bear meter's caption, what it says while a throw has the bear down, and what it says
        /// for a moment after a chase ends without a tag.
        /// </summary>
        public const string BearName = "BEAR";
        public const string BearStumbled = "BEAR  STUMBLED";
        public const string BearGotAway = "BEAR  GOT AWAY";

        /// <summary>Hazard marks: arrows for "you are being pushed, or must go, this way".</summary>
        public const string MarkLeft = "<<<";
        public const string MarkRight = ">>>";

        /// <summary>...and a plain alarm for "something is on this side", which arrows would misstate.</summary>
        public const string MarkAlert = "! ! !";

        public static readonly string[] PowerupRows = { "puGolden", "puNitro", "puRepellent" };
        public static readonly string[] PowerupTimeIds = { "puGoldenTime", "puNitroTime", "puRepellentTime" };
        public static readonly string[] PowerupBarIds = { "puGoldenBar", "puNitroBar", "puRepellentBar" };
        public static readonly string[] PowerupLabels = { "GOLDEN BOARD  x2", "NITRO TUCK", "YETI REPELLENT" };
        public static readonly uint[] PowerupColors = { UiColors.Gold, UiColors.Accent, UiColors.Safe };

        /// <summary>The caption over the trick score; the HUD adds the multiplier in force ("TRICK SCORE x2").</summary>
        public const string ScoreCaption = "TRICK SCORE";

        /// <summary>Fraction of the balance track at each end where the rider is about to fall.</summary>
        public const float BalanceDangerFraction = 0.14f;

        /// <summary>The landscape HUD (UiFormat.Wide).</summary>
        public static UiScreen Build()
        {
            return Build(UiFormat.Wide);
        }

        /// <summary>
        /// The HUD for a canvas of this format. The portrait one has the same nodes in the same
        /// order under the same parents, only placed (and some texts sized) for a tall screen,
        /// so a built HUD is re-placed where it stands when the phone turns (UiFactory.Relayout).
        /// </summary>
        public static UiScreen Build(UiFormat format)
        {
            UiScreen s = BuildWide();
            if (format == UiFormat.Tall) PlaceTall(s);
            return s;
        }

        private static UiScreen BuildWide()
        {
            var s = new UiScreen("HUD");

            // Full-screen danger tint, underneath everything else
            s.Image(Vignette, null, UiPlace.Stretch(), "vignette", UiColors.Danger).Hide();

            // Top left: how far
            s.Panel("distancePanel", null, UiPlace.TopLeft(24f, 20f, 340f, 112f), UiColors.Panel);
            s.Text(Distance, "distancePanel", UiPlace.TopLeft(18f, 6f, 310f, 64f), "0.00 km", 54, UiColors.White, UiAlign.Left, true);
            s.Text(Best, "distancePanel", UiPlace.TopLeft(20f, 72f, 310f, 30f), "BEST 0.00 km", 22, UiColors.Dim, UiAlign.Left);
            s.Text(ModeLabel, null, UiPlace.TopLeft(28f, 138f, 340f, 30f), "", 22, UiColors.Accent, UiAlign.Left, true).Outlined().Hide();

            // Top right: style
            s.Panel("scorePanel", null, UiPlace.TopRight(24f, 20f, 340f, 112f), UiColors.Panel);
            s.Text(Coins, "scorePanel", UiPlace.TopLeft(18f, 10f, 150f, 26f), "0 COINS", 20, UiColors.Gold, UiAlign.Left, true);
            s.Text(ScoreLabel, "scorePanel", UiPlace.TopRight(18f, 10f, 170f, 26f), ScoreCaption, 20, UiColors.Dim, UiAlign.Right);
            s.Text(Score, "scorePanel", UiPlace.TopRight(18f, 40f, 304f, 60f), "0", 50, UiColors.White, UiAlign.Right, true);

            // Top centre: the chase (appears when the Sasquatch does)
            s.Panel(ChasePanel, null, UiPlace.TopCenter(0f, 20f, 560f, 70f), UiColors.Panel).Hide();
            s.Text(ChaseLabel, ChasePanel, UiPlace.TopLeft(18f, 8f, 300f, 30f), ChaseName, 22, UiColors.White, UiAlign.Left, true);
            s.Text(ChaseDistance, ChasePanel, UiPlace.TopRight(18f, 8f, 220f, 30f), "800 m", 22, UiColors.White, UiAlign.Right, true);
            s.Bar(ChaseBar, ChasePanel, UiPlace.BottomStretch(18f, 12f, 14f), UiColors.Track, UiColors.Safe);

            // ...and under it, the bear the rider chases (appears with a chase): one slim row in
            // the gap above the announcements, in honey, fuller the closer the rider gets
            s.Panel(BearPanel, null, UiPlace.TopCenter(0f, 96f, 560f, 32f), UiColors.Panel).Hide();
            s.Text(BearLabel, BearPanel, UiPlace.LeftCenter(14f, 0f, 170f, 24f), BearName, 18, LabelStyle.BearColor, UiAlign.Left, true);
            s.Bar(BearBar, BearPanel, UiPlace.Stretch(190f, 11f, 104f, 11f), UiColors.Track, LabelStyle.BearColor);
            s.Text(BearDistance, BearPanel, UiPlace.RightCenter(14f, 0f, 84f, 24f), "80 m", 18, UiColors.White, UiAlign.Right, true);

            // Left, under the distance: unlock toasts
            s.Panel(Toast, null, UiPlace.TopLeft(24f, 178f, 420f, 70f), UiColors.PanelStrong).Hide();
            s.Text(ToastTitle, Toast, UiPlace.TopLeft(16f, 8f, 388f, 24f), "ACHIEVEMENT UNLOCKED", 18, UiColors.Gold, UiAlign.Left, true);
            s.Text(ToastText, Toast, UiPlace.TopLeft(16f, 32f, 388f, 32f), "", 26, UiColors.White, UiAlign.Left, true);

            // Above the horizon: announcements, then the trick popup, hung from the top edge so
            // they clear the chase panel on short (ultrawide) canvases too. The boxes are narrower
            // than the gap between the corner panels, so keep announcement titles short.
            s.Text(Announce, null, UiPlace.TopCenter(0f, 132f, 880f, 96f), "", 72, UiColors.White, UiAlign.Center, true).Outlined().Hide();
            s.Text(AnnounceSub, null, UiPlace.TopCenter(0f, 234f, 920f, 44f), "", 30, UiColors.White, UiAlign.Center).Outlined().Hide();
            s.Text(TrickName, null, UiPlace.TopCenter(0f, 296f, 1200f, 60f), "", 48, UiColors.Gold, UiAlign.Center, true).Outlined().Hide();
            s.Text(TrickPoints, null, UiPlace.TopCenter(0f, 356f, 600f, 48f), "", 38, UiColors.White, UiAlign.Center, true).Outlined().Hide();
            s.Text(Combo, null, UiPlace.TopCenter(0f, 406f, 600f, 42f), "", 32, UiColors.Accent, UiAlign.Center, true).Outlined().Hide();

            // Screen edges: hazard warnings (boulders, gusts)
            s.Panel(HazardLeft, null, UiPlace.LeftCenter(40f, 40f, 250f, 100f), UiColors.DangerPanel).Hide();
            s.Text(HazardLeftMark, HazardLeft, UiPlace.TopStretch(0f, 4f, 54f), MarkLeft, 44, UiColors.White, UiAlign.Center, true);
            s.Text(HazardLeftLabel, HazardLeft, UiPlace.BottomStretch(0f, 8f, 32f), "BOULDER", 24, UiColors.White, UiAlign.Center, true);
            s.Panel(HazardRight, null, UiPlace.RightCenter(40f, 40f, 250f, 100f), UiColors.DangerPanel).Hide();
            s.Text(HazardRightMark, HazardRight, UiPlace.TopStretch(0f, 4f, 54f), MarkRight, 44, UiColors.White, UiAlign.Center, true);
            s.Text(HazardRightLabel, HazardRight, UiPlace.BottomStretch(0f, 8f, 32f), "BOULDER", 24, UiColors.White, UiAlign.Center, true);

            // Below the horizon: grind balance, then jump charge. Both sit on bare snow, so each
            // gets its own dark backing.
            s.Panel(Balance, null, UiPlace.BottomCenter(0f, 262f, 500f, 70f), UiColors.Panel).Hide();
            s.Text("balanceLabel", Balance, UiPlace.TopStretch(0f, 6f, 24f), "BALANCE", 18, UiColors.Dim, UiAlign.Center, true);
            s.Panel("balanceTrack", Balance, UiPlace.BottomStretch(20f, 12f, 18f), UiColors.Track);
            s.Panel("balanceDangerLeft", "balanceTrack", UiPlace.Span(0f, 0f, BalanceDangerFraction, 1f), UiColors.DangerZone);
            s.Panel("balanceDangerRight", "balanceTrack", UiPlace.Span(1f - BalanceDangerFraction, 0f, 1f, 1f), UiColors.DangerZone);
            s.Panel("balanceCentre", "balanceTrack", UiPlace.Center(0f, 0f, 3f, 18f), UiColors.White);
            s.Panel(BalanceMarker, "balanceTrack", UiPlace.Center(0f, 0f, 12f, 30f), UiColors.Gold);

            s.Panel(Charge, null, UiPlace.BottomCenter(0f, 206f, 500f, 44f), UiColors.Panel).Hide();
            s.Text("chargeLabel", Charge, UiPlace.LeftCenter(20f, 0f, 70f, 24f), "JUMP", 18, UiColors.Dim, UiAlign.Left, true);
            s.Bar(ChargeBar, Charge, UiPlace.Stretch(96f, 15f, 20f, 15f), UiColors.Track, UiColors.Accent);

            // Bottom centre: how-to prompts
            s.Panel(Prompt, null, UiPlace.BottomCenter(0f, 64f, 880f, 96f), UiColors.Panel).Hide();
            s.Text(PromptText, Prompt, UiPlace.Stretch(20f, 8f, 20f, 8f), "", 28, UiColors.White, UiAlign.Center);

            // Bottom left: active powerups, stacked upward
            s.Group("powerups", null, UiPlace.BottomLeft(24f, 20f, 360f, 150f));
            for (int i = 0; i < PowerupRows.Length; i++)
            {
                string row = PowerupRows[i];
                s.Panel(row, "powerups", UiPlace.BottomStretch(0f, i * 52f, 46f), UiColors.Panel).Hide();
                s.Text(row + "Label", row, UiPlace.TopLeft(14f, 4f, 250f, 26f), PowerupLabels[i], 20, PowerupColors[i], UiAlign.Left, true);
                s.Text(PowerupTimeIds[i], row, UiPlace.TopRight(14f, 4f, 80f, 26f), "0.0s", 20, UiColors.White, UiAlign.Right);
                s.Bar(PowerupBarIds[i], row, UiPlace.BottomStretch(14f, 7f, 8f), UiColors.Track, PowerupColors[i]);
            }

            // Bottom right: how fast
            s.Panel("speedPanel", null, UiPlace.BottomRight(24f, 20f, 300f, 118f), UiColors.Panel);
            s.Text(Speed, "speedPanel", UiPlace.BottomRight(96f, 24f, 190f, 86f), "0", 76, UiColors.White, UiAlign.Right, true);
            s.Text("speedUnit", "speedPanel", UiPlace.BottomRight(18f, 36f, 72f, 30f), "km/h", 24, UiColors.Dim, UiAlign.Left);
            s.Bar(SpeedBar, "speedPanel", UiPlace.BottomStretch(18f, 10f, 10f), UiColors.Track, UiColors.Ice);

            // The screen centre, where throws go: a ring and dot in the ammunition's colour while
            // the crosshair is on or aim is held, a reload arc round it while the next throw gets
            // ready, and four ticks for a moment when a throw hits something. Drawn last, on top.
            s.Group(Crosshair, null, UiPlace.Center(0f, 0f, CrosshairSize, CrosshairSize)).Hide();
            s.Image(CrosshairArc, Crosshair, UiPlace.Stretch(), ToySprites.CrossArc, UiColors.White).Hide();
            s.Image(CrosshairRing, Crosshair, UiPlace.Stretch(), ToySprites.CrossRing, UiColors.White);
            s.Image(CrosshairDot, Crosshair, UiPlace.Center(0f, 0f, 8f, 8f), ToySprites.CrossDot, UiColors.White);
            s.Image(CrosshairHit, Crosshair, UiPlace.Stretch(), ToySprites.CrossHit, UiColors.Gold).Hide();

            return s;
        }

        /// <summary>
        /// The portrait HUD, for canvases 900 to 1610 wide and 1288 to 2304 tall. The lower part
        /// of the screen is the thumbs' (TouchLayout), so only passing things go below the
        /// sightline. Distance, speed and score share the top edge; under them the mode sits at
        /// the left and the touch VIEW and PAUSE buttons at the right.
        ///
        /// The popups hang from the screen's centre as a column over the sightline, so they keep
        /// their place above the slope ahead. The toast, the powerups and the hazard warnings
        /// hang from the top corners instead: on a narrow, tall canvas the corners are far above
        /// the centre, and these sit over the column; on a wider, squarer one they come down
        /// beside it, where the canvas has the width. The column's rows are narrow enough for
        /// those lanes to pass them (PhoneLayoutTests sweeps the whole range).
        /// </summary>
        private static void PlaceTall(UiScreen s)
        {
            // Top edge: distance, speed and score side by side, which fits the narrowest canvas
            s.Move("distancePanel", UiPlace.TopLeft(24f, 20f, 320f, 112f));
            s.Move(Distance, UiPlace.TopLeft(18f, 6f, 290f, 64f));
            s.Move(Best, UiPlace.TopLeft(20f, 72f, 290f, 30f));
            s.Move(ModeLabel, UiPlace.TopLeft(28f, 138f, 316f, 30f));

            s.Move("speedPanel", UiPlace.TopCenter(0f, 20f, 180f, 112f));
            s.Move(Speed, UiPlace.TopStretch(8f, 0f, 66f)).Sized(54).Aligned(UiAlign.Center);
            s.Move("speedUnit", UiPlace.TopStretch(8f, 64f, 22f)).Sized(18).Aligned(UiAlign.Center);

            // A size down for the coins and the caption, which share a narrower panel's top line
            // ("1234 COINS" and "TRICK SCORE x1.5" keep a gap between them)
            s.Move("scorePanel", UiPlace.TopRight(24f, 20f, 320f, 112f));
            s.Move(Coins, UiPlace.TopLeft(16f, 10f, 128f, 26f)).Sized(18);
            s.Move(ScoreLabel, UiPlace.TopRight(16f, 10f, 160f, 26f)).Sized(18);
            s.Move(Score, UiPlace.TopRight(16f, 40f, 288f, 60f));

            // The column over the sightline, bottom up from just above it: combo, points, trick,
            // the announcement's line and title, then the bear and chase meters on top
            s.Move(Combo, Column(96f, 420f, 38f)).Sized(30);
            s.Move(TrickPoints, Column(136f, 420f, 42f)).Sized(34);
            s.Move(TrickName, Column(180f, 700f, 50f)).Sized(40);
            s.Move(AnnounceSub, Column(236f, 640f, 32f)).Sized(24);
            s.Move(Announce, Column(270f, 560f, 70f)).Sized(56);

            s.Move(BearPanel, Column(348f, 340f, 30f));
            s.Move(BearLabel, UiPlace.LeftCenter(12f, 0f, 150f, 22f)).Sized(16);
            s.Move(BearBar, UiPlace.Stretch(170f, 10f, 82f, 10f));
            s.Move(BearDistance, UiPlace.RightCenter(12f, 0f, 64f, 22f)).Sized(16);

            s.Move(ChasePanel, Column(384f, 340f, 64f));
            s.Move(ChaseLabel, UiPlace.TopLeft(16f, 6f, 210f, 28f)).Sized(20);
            s.Move(ChaseDistance, UiPlace.TopRight(16f, 6f, 90f, 28f)).Sized(20);
            s.Move(ChaseBar, UiPlace.BottomStretch(16f, 10f, 12f));

            // The left lane under the mode: toasts, then the powerups (top down now), then the
            // left hazard warning, level with the right one under the touch buttons
            s.Move(Toast, UiPlace.TopLeft(24f, 184f, 340f, 70f));
            s.Move(ToastTitle, UiPlace.TopLeft(16f, 8f, 308f, 24f));
            s.Move(ToastText, UiPlace.TopLeft(16f, 32f, 308f, 32f)).Sized(24);

            s.Move("powerups", UiPlace.TopLeft(24f, 262f, 340f, 150f));
            for (int i = 0; i < PowerupRows.Length; i++)
            {
                string row = PowerupRows[i];
                s.Move(row, UiPlace.TopStretch(0f, i * 52f, 46f));
                s.Move(row + "Label", UiPlace.TopLeft(12f, 4f, 236f, 26f)).Sized(18);
                s.Move(PowerupTimeIds[i], UiPlace.TopRight(12f, 4f, 72f, 26f)).Sized(18);
                s.Move(PowerupBarIds[i], UiPlace.BottomStretch(12f, 7f, 8f));
            }

            s.Move(HazardLeft, UiPlace.TopLeft(24f, 420f, 250f, 100f));
            s.Move(HazardRight, UiPlace.TopRight(24f, 420f, 250f, 100f));

            // Under the sightline and over the thumbs: the prompt (two lines of 28 px fit its
            // 880), then the jump charge and the grind balance, each clear of the JUMP, GRAB and
            // THROW buttons at every width
            s.Move(Prompt, Column(-254f, 880f, 96f));
            s.Move(Charge, Column(-306f, 420f, 44f));
            s.Move(Balance, Column(-384f, 420f, 70f));
        }

        /// <summary>A box centred across the canvas with its bottom this far above the centre.</summary>
        private static UiPlace Column(float bottom, float w, float h)
        {
            return UiPlace.Center(0f, bottom + h * 0.5f, w, h);
        }
    }
}
