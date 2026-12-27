namespace Shredsquatch.UI.Layout
{
    /// <summary>
    /// The in-run HUD on a 1920x1080 reference canvas. The centre of the screen is the rider's
    /// sightline and stays empty: stats sit in the corners, popups above the horizon, meters below it.
    /// Each format has a version for a phone (Build(format, true)), whose texts are big enough to
    /// read on one.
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
        public const string CoinIcon = "coinIcon";
        /// <summary>The score panel's last row: what the last trick was worth (LastTrickLine).</summary>
        public const string LastIcon = "lastIcon";
        public const string LastLabel = "lastLabel";
        public const string LastTrick = "lastTrick";
        public const string Speed = "speed";
        public const string SpeedBar = "speedBar";
        public const string ChasePanel = "chasePanel";
        public const string ChaseLabel = "chaseLabel";
        public const string ChaseDistance = "chaseDistance";
        public const string ChaseBar = "chaseBar";
        /// <summary>
        /// What stands on the chase bar: the Sasquatch's head riding its fill toward the rider at the far end, and
        /// a tick where it goes from far to near and from near to about to catch (ChaseGaps).
        /// </summary>
        public const string ChaseRun = "chaseRun";
        public const string ChaseTickWarn = "chaseTickWarn";
        public const string ChaseTickDanger = "chaseTickDanger";
        public const string ChaseRider = "chaseRider";
        public const string ChaseHead = "chaseHead";
        public const string BearPanel = "bearPanel";
        public const string BearLabel = "bearLabel";
        public const string BearDistance = "bearDistance";
        public const string BearBar = "bearBar";
        public const string Announce = "announce";
        public const string AnnounceSub = "announceSub";
        public const string TrickName = "trickName";
        public const string TrickPoints = "trickPoints";
        public const string Combo = "combo";
        /// <summary>Under the trick popup, a line of its own: a gap cleared, a moose dodged, an animal seen (RideNews).</summary>
        public const string RideNote = "rideNote";
        public const string Balance = "balance";
        public const string BalanceMarker = "balanceMarker";
        /// <summary>The arrows at the balance meter's ends: push this way, now.</summary>
        public const string BalancePushLeft = "balancePushLeft";
        public const string BalancePushRight = "balancePushRight";
        /// <summary>About to come off a rail: which way to push, large, over the whole meter's top.</summary>
        public const string BalanceTeeter = "balanceTeeter";
        public const string BalanceLabel = "balanceLabel";
        public const string TeeterRight = ">>  PUSH  >>", TeeterLeft = "<<  PUSH  <<";
        public const string JumpCue = "jumpCue";
        public const string JumpCueText = "jumpCueText";
        public const string GhostCueLeft = "paceCueLeft";
        public const string GhostCueLeftArrow = "paceCueLeftArrow";
        public const string GhostCueRight = "paceCueRight";
        public const string GhostCueRightArrow = "paceCueRightArrow";
        public const string Toast = "toast";
        public const string ToastTitle = "toastTitle";
        public const string ToastText = "toastText";
        public const string ToastSub = "toastSub";
        public const string ToastMedal = "toastMedal";
        /// <summary>A gleam that crosses the medal once.</summary>
        public const string ToastGlint = "toastGlint";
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
        public const string GoldSkis = "goldSkis";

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

        /// <summary>What the chase panel says for a moment after the Sasquatch escaped or gave up, its bar draining.</summary>
        public const string ChaseLost = "SASQUATCH  LOST";

        /// <summary>What JumpCue says in a kicker's takeoff zone.</summary>
        public const string TakeoffCue = "JUMP!";

        /// <summary>...and to a rider who holds the jump already: letting go is the jump.</summary>
        public const string ReleaseCue = "LET GO!";

        /// <summary>The ghost's marks are this far either side of the middle: clear of JumpCue between them.</summary>
        private const float GhostCueAside = 124f;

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

        /// <summary>The words by the last trick's points, where there is the width for them.</summary>
        public const string LastTrickCaption = "LAST TRICK";

        /// <summary>...and what stands for its points before there is one.</summary>
        public const string NoTrick = "-";

        /// <summary>The unlock pop-up's title, and on a phone, where that would be two lines.</summary>
        public const string UnlockTitle = "ACHIEVEMENT UNLOCKED", UnlockTitleShort = "UNLOCKED!";

        /// <summary>Its other side: how many there are, and what comes before the name of the next.</summary>
        public const string UnlockNext = "Next: ";
        public const string UnlockAll = "Every one of them!", UnlockAllSub = "Nothing left";
        public const string UnlockNearly = "Nearly all of them", UnlockNearlySub = "Keep riding";

        public static string UnlockCount(int unlocked, int total, bool narrow)
        {
            return unlocked + " OF " + total + (narrow ? "" : " UNLOCKED");
        }

        /// <summary>The caption over the trick score; the HUD adds the multiplier in force ("TRICK SCORE x2").</summary>
        public const string ScoreCaption = "TRICK SCORE";

        /// <summary>
        /// The speed panel's tag while the run has the gold skis (PowerupManager.HasGoldSkis). Two
        /// short words, so a narrow corner can stack them: landscape does, upright has the width
        /// for one line.
        /// </summary>
        public const string GoldSkisCaption = "GOLD SKIS";

        /// <summary>
        /// The coin bonus announcement's line, for the coin that starts the bonus
        /// (Constants.Score.CoinBonusCoins): "10 coins: double trick points for the rest of the
        /// run". Short enough for the phone's announcement line (PhoneLayoutTests).
        /// </summary>
        public static string CoinBonusLine(int coins)
        {
            return coins + " coins: double trick points for the rest of the run";
        }

        /// <summary>Fraction of the balance track at each end where the rider is about to fall.</summary>
        public const float BalanceDangerFraction = 0.2f;

        /// <summary>On a landscape phone the balance meter's top (the jump cue under it), from the canvas bottom.</summary>
        public const float PhoneWideMetersTop = 288f;

        /// <summary>On an upright phone the balance meter's bottom (the lowest meter), this far below the canvas centre.</summary>
        public const float PhoneTallMetersDrop = 388f;

        /// <summary>The landscape HUD (UiFormat.Wide).</summary>
        public static UiScreen Build()
        {
            return Build(UiFormat.Wide);
        }

        /// <summary>
        /// The HUD for a canvas of this format. The portrait one has the same nodes in the same
        /// order under the same parents, only placed (and some texts sized) for a tall screen,
        /// so a built HUD is re-placed where it stands when the phone turns (UiFactory.Relayout).
        /// This is the standard version, the same as Build(format, false).
        /// </summary>
        public static UiScreen Build(UiFormat format)
        {
            UiScreen s = BuildWide();
            if (format == UiFormat.Tall) PlaceTall(s);
            return s;
        }

        /// <summary>
        /// The HUD for a canvas of this format, in its version for a phone (phone true: the
        /// screen is a phone's by UiFormats.IsPhone) or the standard one (phone false: the same
        /// as Build(format)). The phone versions have the same nodes again, with every text 30
        /// units or more, so 10 CSS px or more on every phone the game is checked on
        /// (PhoneLayoutTests); they move what the bigger texts need room for. Any version of
        /// either format can be re-placed as any other (UiFactory.Relayout).
        /// </summary>
        public static UiScreen Build(UiFormat format, bool phone)
        {
            UiScreen s = Build(format);
            if (phone)
            {
                if (format == UiFormat.Tall) PlaceTallPhone(s);
                else PlaceWidePhone(s);
            }
            return s;
        }

        /// <summary>
        /// ...with the how-to prompt where a canvas this tall has room for it (PlaceOf). Upright that is off the
        /// slope: what the game draws. The versions above keep it low, where any canvas of the format has the room.
        /// </summary>
        public static UiScreen Build(UiFormat format, bool phone, PromptPlace prompt)
        {
            UiScreen s = Build(format, phone);
            if (format != UiFormat.Tall) return s;
            if (prompt == PromptPlace.Row) PlacePromptRow(s, phone);
            else if (prompt == PromptPlace.Sky) PlacePromptSky(s, phone);
            return s;
        }

        /// <summary>Where the how-to prompt lies.</summary>
        public enum PromptPlace
        {
            /// <summary>Low, under the sightline: sideways, and on a canvas too square for the others.</summary>
            Low,

            /// <summary>In the sky between the two lanes, narrow and as many lines tall as its words take.</summary>
            Sky,

            /// <summary>Right across under the lanes, over the chase meter, with the hazard warnings a row lower.</summary>
            Row
        }

        /// <summary>An upright canvas from this tall has a row to itself for the prompt between the lanes and the column...</summary>
        public const float PromptRowFrom = 1910f;

        /// <summary>...and one from this tall has room for it in the sky between the lanes, on a phone and otherwise.</summary>
        public const float PromptSkyFromPhone = 1412f, PromptSkyFrom = 1550f;

        /// <summary>Where the prompt goes on a canvas of this height.</summary>
        public static PromptPlace PlaceOf(UiFormat format, bool phone, float canvasHeight)
        {
            if (format != UiFormat.Tall) return PromptPlace.Low;
            if (canvasHeight >= PromptRowFrom) return PromptPlace.Row;
            return canvasHeight >= (phone ? PromptSkyFromPhone : PromptSkyFrom) ? PromptPlace.Sky : PromptPlace.Low;
        }

        /// <summary>What the prompt's panel is taller than its words.</summary>
        public const float PromptPadding = 16f;

        // The toast or the powerups end over it and the chase meter begins under it (the row ends 538 or 506 down,
        // the meter 547 on the shortest such canvas). The warnings go under the row, and at the edges a phone's
        // pass the wider meters of its column
        private static void PlacePromptRow(UiScreen s, bool phone)
        {
            s.Move(Prompt, phone ? UiPlace.TopCenter(0f, 450f, 880f, 88f) : UiPlace.TopCenter(0f, 424f, 880f, 82f));
            if (phone)
            {
                s.Move(HazardLeft, UiPlace.TopLeft(8f, 540f, 240f, 92f));
                s.Move(HazardRight, UiPlace.TopRight(8f, 540f, 240f, 92f));
                s.Move(HazardLeftMark, UiPlace.TopStretch(0f, 2f, 54f));
                s.Move(HazardRightMark, UiPlace.TopStretch(0f, 2f, 54f));
                s.Move(HazardLeftLabel, UiPlace.BottomStretch(0f, 1f, 36f));
                s.Move(HazardRightLabel, UiPlace.BottomStretch(0f, 1f, 36f));
                return;
            }
            s.Move(HazardLeft, UiPlace.TopLeft(24f, 508f, 250f, 100f));
            s.Move(HazardRight, UiPlace.TopRight(24f, 508f, 250f, 100f));
        }

        // All the room there is between the lanes, from under the speed panel to the chase meter: the HUD draws the
        // panel only as tall as its words, from the top (HUDController.FitPrompt)
        private static void PlacePromptSky(UiScreen s, bool phone)
        {
            float left = phone ? 456f : 372f, right = phone ? 332f : 352f;
            float top = phone ? 140f : 162f, over = (phone ? 408f : 448f) + 4f;
            s.Move(Prompt, new UiPlace
            {
                AnchorMinX = 0f, AnchorMinY = 0.5f, AnchorMaxX = 1f, AnchorMaxY = 1f, PivotX = 0.5f, PivotY = 1f,
                X = (left - right) * 0.5f, Y = -top, W = -(left + right), H = -(top + over)
            });
            s.Move(PromptText, UiPlace.Stretch(12f, PromptPadding * 0.5f, 12f, PromptPadding * 0.5f)).Wrapped();
        }

        private static UiScreen BuildWide()
        {
            var s = new UiScreen("HUD") { Plain = true };

            // Full-screen danger tint, underneath everything else
            s.Image(Vignette, null, UiPlace.Stretch(), "vignette", UiColors.Danger).Hide();

            // Top left: how far
            Plate(s, "distancePanel", null, UiPlace.TopLeft(24f, 20f, 340f, 112f), UiColors.Panel);
            s.Text(Distance, "distancePanel", UiPlace.TopLeft(18f, 6f, 310f, 64f), "0.00 km", 54, UiColors.White, UiAlign.Left, true);
            s.Text(Best, "distancePanel", UiPlace.TopLeft(20f, 72f, 310f, 30f), "BEST 0.00 km", 22, UiColors.Dim, UiAlign.Left);
            s.Text(ModeLabel, null, UiPlace.TopLeft(28f, 138f, 340f, 30f), "", 22, UiColors.Accent, UiAlign.Left, true).Outlined().Hide();

            // Top right: style
            Plate(s, "scorePanel", null, UiPlace.TopRight(24f, 20f, 340f, 112f), UiColors.Panel);
            s.Image(CoinIcon, "scorePanel", UiPlace.TopLeft(18f, 8f, 22f, 22f), ToySprites.Coin, UiColors.Gold);
            s.Text(Coins, "scorePanel", UiPlace.TopLeft(46f, 7f, 90f, 24f), "0", 20, UiColors.Gold, UiAlign.Left, true);
            s.Text(ScoreLabel, "scorePanel", UiPlace.TopRight(18f, 7f, 170f, 24f), ScoreCaption, 20, UiColors.Dim, UiAlign.Right);
            s.Text(Score, "scorePanel", UiPlace.TopRight(18f, 28f, 304f, 54f), "0", 50, UiColors.White, UiAlign.Right, true);
            s.Image(LastIcon, "scorePanel", UiPlace.TopLeft(18f, 84f, 20f, 20f), ToySprites.Spin, UiColors.Dim);
            s.Text(LastLabel, "scorePanel", UiPlace.TopLeft(46f, 82f, 130f, 24f), LastTrickCaption, 18, UiColors.Dim, UiAlign.Left);
            s.Text(LastTrick, "scorePanel", UiPlace.TopRight(18f, 82f, 140f, 24f), NoTrick, 20, UiColors.Dim, UiAlign.Right, true);

            // Top centre: the chase (appears when the Sasquatch does)
            Plate(s, ChasePanel, null, UiPlace.TopCenter(0f, 20f, 560f, 70f), UiColors.Panel).Hide();
            s.Text(ChaseLabel, ChasePanel, UiPlace.TopLeft(18f, 8f, 300f, 30f), ChaseName, 22, UiColors.White, UiAlign.Left, true);
            s.Text(ChaseDistance, ChasePanel, UiPlace.TopRight(18f, 8f, 220f, 30f), "800 m", 22, UiColors.White, UiAlign.Right, true);
            s.Bar(ChaseBar, ChasePanel, UiPlace.BottomStretch(18f, 12f, 14f), UiColors.Track, UiColors.Safe).WithSprite(ToySprites.Pill);
            s.Group(ChaseRun, ChasePanel, UiPlace.BottomStretch(18f, 6f, 26f));
            s.Panel(ChaseTickWarn, ChaseRun, ChaseTick(ChaseGaps.Normal.Warn), UiColors.Tick);
            s.Panel(ChaseTickDanger, ChaseRun, ChaseTick(ChaseGaps.Normal.Danger), UiColors.Tick);
            s.Image(ChaseRider, ChaseRun, ChaseEnd(22f), ToySprites.RiderMark, UiColors.White);
            s.Image(ChaseHead, ChaseRun, ChaseMark(0.5f, 26f), ToySprites.SquatchHead, UiColors.White);

            // ...and under it, the bear the rider chases (appears with a chase): one slim row in
            // the gap above the announcements, in honey, fuller the closer the rider gets
            Plate(s, BearPanel, null, UiPlace.TopCenter(0f, 96f, 560f, 32f), UiColors.Panel).Hide();
            s.Text(BearLabel, BearPanel, UiPlace.LeftCenter(14f, 0f, 170f, 24f), BearName, 18, LabelStyle.BearColor, UiAlign.Left, true);
            s.Bar(BearBar, BearPanel, UiPlace.Stretch(190f, 11f, 104f, 11f), UiColors.Track, LabelStyle.BearColor).WithSprite(ToySprites.Pill);
            s.Text(BearDistance, BearPanel, UiPlace.RightCenter(14f, 0f, 84f, 24f), "80 m", 18, UiColors.White, UiAlign.Right, true);

            // Left, under the distance: the unlock pop-up. A medal, then a title, the achievement and what it was for
            Plate(s, Toast, null, UiPlace.TopLeft(24f, 172f, 380f, 90f), UiColors.PanelStrong, UiColors.GoldLine).Hide();
            s.Image(ToastMedal, Toast, FromMiddle(UiPlace.TopLeft(12f, 19f, 52f, 52f)), ToySprites.Medal, UiColors.Gold);
            s.Image(ToastGlint, ToastMedal, UiPlace.Center(0f, -4f, 36f, 36f), ToySprites.Glint, UiColors.White).Hide();
            s.Text(ToastTitle, Toast, UiPlace.TopLeft(76f, 5f, 292f, 22f), UnlockTitle, 17, UiColors.Gold, UiAlign.Left, true);
            s.Text(ToastText, Toast, UiPlace.TopLeft(76f, 25f, 292f, 28f), "", 22, UiColors.White, UiAlign.Left, true);
            s.Text(ToastSub, Toast, UiPlace.TopLeft(76f, 52f, 292f, 37f), "", 16, UiColors.Dim, UiAlign.TopLeft).Wrapped();

            // Above the horizon: announcements, then the trick popup, hung from the top edge so
            // they clear the chase panel on short (ultrawide) canvases too. The boxes are narrower
            // than the gap between the corner panels, so keep announcement titles short;
            // the trick's name, which comes higher than they end, also clears the touch VIEW button at 5:4.
            s.Text(Announce, null, UiPlace.TopCenter(0f, 132f, 880f, 84f), "", 72, UiColors.White, UiAlign.Center, true).Outlined().Hide();
            s.Text(AnnounceSub, null, UiPlace.TopCenter(0f, 218f, 920f, 36f), "", 30, UiColors.White, UiAlign.Center).Outlined().Hide();
            s.Text(TrickName, null, UiPlace.TopCenter(0f, 262f, 980f, 50f), "", 46, UiColors.Gold, UiAlign.Center, true).Outlined().Hide();
            s.Text(TrickPoints, null, UiPlace.TopCenter(0f, 312f, 700f, 44f), "", 38, UiColors.White, UiAlign.Center, true).Outlined().Hide();
            s.Text(Combo, null, UiPlace.TopCenter(0f, 357f, 600f, 38f), "", 32, UiColors.Accent, UiAlign.Center, true).Outlined().Hide();

            // ...and last a quieter line for the ride itself: nothing above it ever moves for it
            s.Text(RideNote, null, UiPlace.TopCenter(0f, 398f, 640f, 34f), "", 26, UiColors.White, UiAlign.Center, true).Outlined().Hide();

            // Screen edges: hazard warnings (boulders, gusts)
            Plate(s, HazardLeft, null, UiPlace.LeftCenter(40f, 40f, 250f, 100f), UiColors.DangerPanel, UiColors.DangerLine).Hide();
            s.Text(HazardLeftMark, HazardLeft, UiPlace.TopStretch(0f, 4f, 54f), MarkLeft, 44, UiColors.White, UiAlign.Center, true);
            s.Text(HazardLeftLabel, HazardLeft, UiPlace.BottomStretch(0f, 8f, 32f), "BOULDER", 24, UiColors.White, UiAlign.Center, true);
            Plate(s, HazardRight, null, UiPlace.RightCenter(40f, 40f, 250f, 100f), UiColors.DangerPanel, UiColors.DangerLine).Hide();
            s.Text(HazardRightMark, HazardRight, UiPlace.TopStretch(0f, 4f, 54f), MarkRight, 44, UiColors.White, UiAlign.Center, true);
            s.Text(HazardRightLabel, HazardRight, UiPlace.BottomStretch(0f, 8f, 32f), "BOULDER", 24, UiColors.White, UiAlign.Center, true);

            // Below the horizon: grind balance, then the kicker's "JUMP!". Both sit on bare snow, so each
            // gets its own dark backing.
            Plate(s, Balance, null, UiPlace.BottomCenter(0f, 262f, 380f, 70f), UiColors.Panel).Hide();
            s.Text(BalanceLabel, Balance, UiPlace.TopStretch(0f, 6f, 24f), "BALANCE", 18, UiColors.Dim, UiAlign.Center, true);
            // Each stands at the end the marker has gone to and points back at the middle
            s.Text(BalancePushRight, Balance, UiPlace.TopLeft(16f, 3f, 70f, 30f), ">>", 26, UiColors.White, UiAlign.Center, true).Hide();
            s.Text(BalancePushLeft, Balance, UiPlace.TopRight(16f, 3f, 70f, 30f), "<<", 26, UiColors.White, UiAlign.Center, true).Hide();
            // ...until they are about to come off: then this takes the label's place, and theirs
            s.Text(BalanceTeeter, Balance, UiPlace.TopStretch(0f, 3f, 34f), TeeterRight, 32, UiColors.White, UiAlign.Center, true).Hide();
            s.Panel("balanceTrack", Balance, UiPlace.BottomStretch(20f, 12f, 18f), UiColors.Track).WithSprite(ToySprites.Pill);
            s.Panel("balanceDangerLeft", "balanceTrack", UiPlace.Span(0f, 0f, BalanceDangerFraction, 1f), UiColors.DangerZone).WithSprite(ToySprites.PillLeft);
            s.Panel("balanceDangerRight", "balanceTrack", UiPlace.Span(1f - BalanceDangerFraction, 0f, 1f, 1f), UiColors.DangerZone).WithSprite(ToySprites.PillRight);
            s.Panel("balanceCentre", "balanceTrack", UiPlace.Center(0f, 0f, 3f, 18f), UiColors.White);
            s.Panel(BalanceMarker, "balanceTrack", UiPlace.Center(0f, 0f, 12f, 30f), UiColors.Gold).WithSprite(ToySprites.Pill);

            Plate(s, JumpCue, null, UiPlace.BottomCenter(0f, 206f, 160f, 44f), UiColors.Panel).Hide();
            s.Text(JumpCueText, JumpCue, UiPlace.Stretch(), TakeoffCue, 28, UiColors.White, UiAlign.Center, true);

            // ...and either side of that word, a mark for a ghost that is not to be seen down the slope,
            // on the side it is on: its arrow (turned by HUDController) points back or out to the side
            Plate(s, GhostCueLeft, null, UiPlace.BottomCenter(-GhostCueAside, 206f, 72f, 44f), UiColors.Panel).Hide();
            s.Image(GhostCueLeftArrow, GhostCueLeft, UiPlace.Center(0f, 0f, 44f, 44f), ToySprites.Arrow, UiColors.Ice);
            Plate(s, GhostCueRight, null, UiPlace.BottomCenter(GhostCueAside, 206f, 72f, 44f), UiColors.Panel).Hide();
            s.Image(GhostCueRightArrow, GhostCueRight, UiPlace.Center(0f, 0f, 44f, 44f), ToySprites.Arrow, UiColors.Ice);

            // Bottom centre: how-to prompts
            Plate(s, Prompt, null, UiPlace.BottomCenter(0f, 64f, 880f, 96f), UiColors.Panel).Hide();
            s.Text(PromptText, Prompt, UiPlace.Stretch(20f, 8f, 20f, 8f), "", 28, UiColors.White, UiAlign.Center);

            // Bottom left: active powerups, stacked upward
            s.Group("powerups", null, UiPlace.BottomLeft(24f, 20f, 360f, 150f));
            for (int i = 0; i < PowerupRows.Length; i++)
            {
                string row = PowerupRows[i];
                Plate(s, row, "powerups", UiPlace.BottomStretch(0f, i * 52f, 46f), UiColors.Panel).Hide();
                s.Text(row + "Label", row, UiPlace.TopLeft(14f, 4f, 250f, 26f), PowerupLabels[i], 20, PowerupColors[i], UiAlign.Left, true);
                s.Text(PowerupTimeIds[i], row, UiPlace.TopRight(14f, 4f, 80f, 26f), "0.0s", 20, UiColors.White, UiAlign.Right);
                s.Bar(PowerupBarIds[i], row, UiPlace.BottomStretch(14f, 7f, 8f), UiColors.Track, PowerupColors[i]).WithSprite(ToySprites.Pill);
            }

            // Bottom right: how fast
            Plate(s, "speedPanel", null, UiPlace.BottomRight(24f, 20f, 300f, 118f), UiColors.Panel);
            s.Text(Speed, "speedPanel", UiPlace.BottomRight(96f, 24f, 190f, 86f), "0", 76, UiColors.White, UiAlign.Right, true);
            s.Text("speedUnit", "speedPanel", UiPlace.BottomRight(18f, 36f, 72f, 30f), "km/h", 24, UiColors.Dim, UiAlign.Left);
            s.Bar(SpeedBar, "speedPanel", UiPlace.BottomStretch(18f, 10f, 10f), UiColors.Track, UiColors.Ice).WithSprite(ToySprites.Pill);

            // ...and over the unit, while the run has the gold skis: the two words stacked
            s.Text(GoldSkis, "speedPanel", UiPlace.BottomRight(18f, 68f, 72f, 46f), GoldSkisCaption, 20, UiColors.Gold, UiAlign.Left, true)
                .Wrapped().Hide();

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

            // The speed panel reaches 22 lower than the corner panels, for the gold skis' tag on
            // one line under the bar (the bar stays where it was)
            s.Move("speedPanel", UiPlace.TopCenter(0f, 20f, 180f, 134f));
            s.Move(Speed, UiPlace.TopStretch(8f, 0f, 66f)).Sized(54).Aligned(UiAlign.Center);
            s.Move("speedUnit", UiPlace.TopStretch(8f, 64f, 22f)).Sized(18).Aligned(UiAlign.Center);
            s.Move(SpeedBar, UiPlace.TopStretch(18f, 92f, 10f));
            OneLine(s.Move(GoldSkis, UiPlace.TopStretch(8f, 106f, 24f)).Sized(18).Aligned(UiAlign.Center));

            // A size down for the coins and the caption, which share a narrower panel's top line
            // ("1234 COINS" and "TRICK SCORE x1.5" keep a gap between them)
            s.Move("scorePanel", UiPlace.TopRight(24f, 20f, 320f, 112f));
            s.Move(CoinIcon, UiPlace.TopLeft(16f, 8f, 20f, 20f));
            s.Move(Coins, UiPlace.TopLeft(42f, 6f, 80f, 24f)).Sized(18);
            s.Move(ScoreLabel, UiPlace.TopRight(16f, 6f, 160f, 24f)).Sized(18);
            s.Move(Score, UiPlace.TopRight(16f, 27f, 288f, 54f));
            s.Move(LastIcon, UiPlace.TopLeft(16f, 84f, 20f, 20f));
            s.Move(LastLabel, UiPlace.TopLeft(42f, 82f, 122f, 24f));
            s.Move(LastTrick, UiPlace.TopRight(16f, 82f, 130f, 24f)).Sized(18);

            // The column over the sightline, bottom up from just above it: the ride's line, combo, points,
            // trick, the announcement's line and title, then the bear and chase meters on top
            s.Move(RideNote, Column(92f, 560f, 32f));
            s.Move(Combo, Column(126f, 420f, 36f)).Sized(30);
            s.Move(TrickPoints, Column(164f, 620f, 40f)).Sized(34);   // "+1,234,567  STOMPED!  SMOOTH", as in the other versions
            s.Move(TrickName, Column(206f, 700f, 40f)).Sized(32);   // "Double Frontside Rodeo 1080 Nose Grab" on one line
            s.Move(AnnounceSub, Column(248f, 640f, 30f)).Sized(24);
            s.Move(Announce, Column(280f, 560f, 66f)).Sized(56);

            s.Move(BearPanel, Column(348f, 340f, 30f));
            s.Move(BearLabel, UiPlace.LeftCenter(12f, 0f, 150f, 22f)).Sized(16);
            s.Move(BearBar, UiPlace.Stretch(170f, 10f, 82f, 10f));
            s.Move(BearDistance, UiPlace.RightCenter(12f, 0f, 64f, 22f)).Sized(16);

            s.Move(ChasePanel, Column(384f, 340f, 64f));
            s.Move(ChaseLabel, UiPlace.TopLeft(16f, 6f, 210f, 28f)).Sized(20);
            s.Move(ChaseDistance, UiPlace.TopRight(16f, 6f, 90f, 28f)).Sized(20);
            s.Move(ChaseBar, UiPlace.BottomStretch(16f, 10f, 12f));
            PlaceChaseRun(s, UiPlace.BottomStretch(16f, 4f, 24f), 24f, 20f);

            // The left lane under the mode: toasts, then the powerups (top down now), then the
            // left hazard warning, level with the right one under the touch buttons
            s.Move(Toast, UiPlace.TopLeft(24f, 172f, 340f, 96f));
            s.Move(ToastMedal, FromMiddle(UiPlace.TopLeft(8f, 24f, 48f, 48f)));
            s.Move(ToastTitle, UiPlace.TopLeft(62f, 8f, 268f, 22f));
            s.Move(ToastText, UiPlace.TopLeft(62f, 29f, 268f, 28f)).Sized(20);
            s.Move(ToastSub, UiPlace.TopLeft(62f, 57f, 268f, 37f));

            s.Move("powerups", UiPlace.TopLeft(24f, 272f, 340f, 150f));
            for (int i = 0; i < PowerupRows.Length; i++)
            {
                string row = PowerupRows[i];
                s.Move(row, UiPlace.TopStretch(0f, i * 52f, 46f));
                s.Move(row + "Label", UiPlace.TopLeft(12f, 4f, 236f, 26f)).Sized(18);
                s.Move(PowerupTimeIds[i], UiPlace.TopRight(12f, 4f, 72f, 26f)).Sized(18);
                s.Move(PowerupBarIds[i], UiPlace.BottomStretch(12f, 7f, 8f));
            }

            s.Move(HazardLeft, UiPlace.TopLeft(24f, 426f, 250f, 100f));
            s.Move(HazardRight, UiPlace.TopRight(24f, 426f, 250f, 100f));

            // Under the sightline and over the thumbs: the prompt (two lines of 28 px fit its
            // 880; most canvases have room to take it off the slope: PlaceOf), then the jump cue and the grind balance, each clear of the JUMP, GRAB and
            // THROW buttons at every width
            s.Move(Prompt, Column(-254f, 880f, 96f));
            s.Move(JumpCue, Column(-306f, 160f, 44f));
            s.Move(GhostCueLeft, UiPlace.Center(-GhostCueAside, -284f, 72f, 44f));
            s.Move(GhostCueRight, UiPlace.Center(GhostCueAside, -284f, 72f, 44f));
            s.Move(Balance, Column(-384f, 380f, 70f));
        }

        /// <summary>
        /// The landscape HUD on a phone: canvases 935 to 1288 tall, drawn at a third of a CSS px
        /// a unit on the smallest listed phone (640x360), so every text is 30 units or more. The
        /// corners keep their panels; the popups close up under the meters and end above the
        /// sightline on the shortest canvas (377.5 down at 935). At 5:4 (1610 wide) the bottom
        /// holds the toast, the tutorial's prompt and the speed panel side by side, so the
        /// powerups, whose rows cannot be narrower than their words, go up the left edge under
        /// the mode, beside the popups, and the narrower toast (its title and name each on two
        /// lines) comes down to the corner.
        /// </summary>
        private static void PlaceWidePhone(UiScreen s)
        {
            // Top left: the distance (54 units already) over its best, then the mode, as wide as
            // "AVALANCHE EXTREME" and the storm's name with its arrows need
            s.Move(Best, UiPlace.TopLeft(20f, 72f, 310f, 36f)).Sized(31);
            s.Move(ModeLabel, UiPlace.TopLeft(28f, 138f, 390f, 36f)).Sized(31);

            // Top right: the panel grows to the left so the coins and the caption keep one line, and the last
            // trick, without its caption, goes under the coins beside the score
            s.Move("scorePanel", UiPlace.TopRight(24f, 20f, 500f, 112f));
            s.Move(CoinIcon, UiPlace.TopLeft(18f, 11f, 30f, 30f));
            s.Move(Coins, UiPlace.TopLeft(56f, 8f, 142f, 36f)).Sized(31);
            s.Move(ScoreLabel, UiPlace.TopRight(18f, 8f, 262f, 36f)).Sized(31);
            s.Move(Score, UiPlace.TopRight(18f, 46f, 284f, 60f));
            s.Move(LastIcon, UiPlace.TopLeft(18f, 65f, 30f, 30f));
            s.Move(LastLabel, UiPlace.TopLeft(56f, 62f, 10f, 36f)).Sized(31);
            s.Move(LastTrick, UiPlace.TopLeft(56f, 62f, 136f, 36f)).Sized(31).Aligned(UiAlign.Left);

            // Top centre: the chase over the bear, a little taller for their words
            s.Move(ChasePanel, UiPlace.TopCenter(0f, 20f, 556f, 72f));
            s.Move(ChaseLabel, UiPlace.TopLeft(18f, 6f, 348f, 36f)).Sized(31);
            s.Move(ChaseDistance, UiPlace.TopRight(18f, 6f, 150f, 36f)).Sized(31);
            s.Move(ChaseBar, UiPlace.BottomStretch(18f, 10f, 14f));
            PlaceChaseRun(s, UiPlace.BottomStretch(18f, 5f, 24f), 24f, 22f);
            s.Move(BearPanel, UiPlace.TopCenter(0f, 96f, 556f, 40f));
            s.Move(BearLabel, UiPlace.LeftCenter(14f, 0f, 300f, 36f)).Sized(31);
            s.Move(BearBar, UiPlace.Stretch(322f, 13f, 140f, 13f));
            s.Move(BearDistance, UiPlace.RightCenter(14f, 0f, 118f, 36f)).Sized(31);

            // The popups, closed up and a size down, 2 apart, narrow enough to pass the powerups
            // at 1610 wide
            s.Move(Announce, UiPlace.TopCenter(0f, 138f, 700f, 56f)).Sized(48);
            s.Move(AnnounceSub, UiPlace.TopCenter(0f, 194f, 704f, 35f)).Sized(30);
            s.Move(TrickName, UiPlace.TopCenter(0f, 230f, 704f, 37f)).Sized(32);
            s.Move(TrickPoints, UiPlace.TopCenter(0f, 268f, 600f, 36f)).Sized(31);
            s.Move(Combo, UiPlace.TopCenter(0f, 305f, 600f, 36f)).Sized(31);
            s.Move(RideNote, UiPlace.TopCenter(0f, 342f, 700f, 35f)).Sized(30);

            // Left edge under the mode: the powerups, top down
            s.Move("powerups", UiPlace.TopLeft(24f, 178f, 424f, 146f));
            for (int i = 0; i < PowerupRows.Length; i++)
            {
                string row = PowerupRows[i];
                s.Move(row, UiPlace.TopStretch(0f, i * 50f, 46f));
                s.Move(row + "Label", UiPlace.TopLeft(12f, 2f, 318f, 36f)).Sized(30);
                s.Move(PowerupTimeIds[i], UiPlace.TopRight(12f, 2f, 80f, 36f)).Sized(30);
                s.Move(PowerupBarIds[i], UiPlace.BottomStretch(12f, 2f, 6f));
            }

            // The hazard warnings 50 higher than on the desktop: under the powerups and over a
            // full stack of edge captions (WorldLabelLayout.PhoneCaptionScale) on the shortest canvas
            s.Move(HazardLeft, UiPlace.LeftCenter(40f, 90f, 250f, 100f));
            s.Move(HazardLeftLabel, UiPlace.BottomStretch(0f, 6f, 36f)).Sized(31);
            s.Move(HazardRight, UiPlace.RightCenter(40f, 90f, 250f, 100f));
            s.Move(HazardRightLabel, UiPlace.BottomStretch(0f, 6f, 36f)).Sized(31);

            // Under the sightline: the grind balance over the jump cue, ending below the
            // sightline (317.5 up at 935 tall), over the prompt, which takes the width between the
            // toast and the speed panel: 882 at 5:4, more on every listed phone, so a gamepad's
            // longer lines fit too. Its words wrap rather than run off it
            s.Move(Balance, UiPlace.BottomCenter(0f, PhoneWideMetersTop - 74f, 400f, 74f));
            s.Move(BalanceLabel, UiPlace.TopStretch(0f, 4f, 36f)).Sized(31);
            s.Move(BalancePushRight, UiPlace.TopLeft(16f, 4f, 70f, 36f)).Sized(31);
            s.Move(BalanceTeeter, UiPlace.TopStretch(0f, 3f, 38f)).Sized(36);
            s.Move(BalancePushLeft, UiPlace.TopRight(16f, 4f, 70f, 36f)).Sized(31);
            s.Move(JumpCue, UiPlace.BottomCenter(0f, 166f, 160f, 44f));
            s.Move(JumpCueText, UiPlace.Stretch()).Sized(31);
            s.Move(GhostCueLeft, UiPlace.BottomCenter(-GhostCueAside, 166f, 72f, 44f));
            s.Move(GhostCueRight, UiPlace.BottomCenter(GhostCueAside, 166f, 72f, 44f));
            s.Move(Prompt, UiPlace.BottomStretch(364f, 64f, 96f));
            s.Move(PromptText, UiPlace.Stretch(20f, 8f, 20f, 8f)).Sized(30).Wrapped();

            // Bottom left: the unlock pop-up, its medal at the end of a shorter title, and room for a name on two lines
            s.Move(Toast, UiPlace.BottomLeft(24f, 20f, 330f, 148f));
            s.Move(ToastMedal, FromMiddle(UiPlace.TopRight(10f, 6f, 44f, 44f)));
            s.Move(ToastTitle, UiPlace.TopLeft(16f, 3f, 256f, 36f)).Sized(30);
            s.Move(ToastText, UiPlace.TopLeft(16f, 38f, 298f, 69f)).Sized(30).Wrapped();
            OneLine(s.Move(ToastSub, UiPlace.TopLeft(16f, 108f, 298f, 36f)).Sized(30));

            // Bottom right: the speed a size down with the gold skis' tag stacked to its left and
            // the unit at its foot (on the number's baseline); the panel stays under JUMP
            s.Move("speedPanel", UiPlace.BottomRight(24f, 20f, 336f, 118f));
            s.Move(Speed, UiPlace.BottomRight(98f, 23f, 134f, 88f)).Sized(72);
            s.Move("speedUnit", UiPlace.BottomRight(14f, 35f, 80f, 36f)).Sized(31);
            s.Move(GoldSkis, UiPlace.BottomLeft(6f, 24f, 96f, 72f)).Sized(30);
        }

        /// <summary>
        /// The portrait HUD on a phone: canvases 900 to 1610 wide, drawn at a third of a CSS px a
        /// unit on the smallest listed phones, so every text is 30 units or more. The top row
        /// shares its 900 units between a narrower distance and score and a wider speed panel,
        /// whose tag gets a line under the number and its unit; the mode's line and the powerups
        /// climb to just under the panels and pass below the speed's, the
        /// toast (title and name each on two lines) goes to the right lane under VIEW and PAUSE,
        /// both hazard warnings under them, and the column over the sightline closes up a size
        /// down, with a slimmer chase panel on top, so it passes the lanes on squatter canvases.
        /// </summary>
        private static void PlaceTallPhone(UiScreen s)
        {
            // Top row: 24 + 300 + 16 + 220 + 16 + 300 + 24 = 900
            s.Move("distancePanel", UiPlace.TopLeft(24f, 20f, 300f, 112f));
            s.Move(Distance, UiPlace.TopLeft(14f, 6f, 278f, 64f));
            s.Move(Best, UiPlace.TopLeft(16f, 72f, 276f, 36f)).Sized(31);
            s.Move(ModeLabel, UiPlace.TopLeft(24f, 136f, 424f, 36f)).Sized(31);

            // The speed panel is no taller than the distance's: the unit stands beside the number, on its
            // baseline, so that the mode's long line (136 down) passes under it at 900 wide
            s.Move("speedPanel", UiPlace.TopCenter(0f, 20f, 220f, 112f));
            s.Move(Speed, UiPlace.TopLeft(8f, 1f, 116f, 63f)).Aligned(UiAlign.Right);
            s.Move("speedUnit", UiPlace.TopRight(10f, 23f, 80f, 36f)).Sized(31).Aligned(UiAlign.Left);
            s.Move(GoldSkis, UiPlace.TopStretch(8f, 64f, 36f)).Sized(31);
            s.Move(SpeedBar, UiPlace.TopStretch(18f, 101f, 7f));

            // The caption over the score over the coins and the last trick; VIEW and PAUSE hang from 148 down
            s.Move("scorePanel", UiPlace.TopRight(24f, 20f, 300f, 128f));
            s.Move(ScoreLabel, UiPlace.TopRight(16f, 4f, 268f, 36f)).Sized(31);
            s.Move(Score, UiPlace.TopRight(16f, 40f, 268f, 52f)).Sized(44);
            s.Move(CoinIcon, UiPlace.TopLeft(14f, 96f, 28f, 28f));
            s.Move(Coins, UiPlace.TopLeft(46f, 92f, 80f, 36f)).Sized(30);
            s.Move(LastIcon, UiPlace.TopLeft(127f, 96f, 28f, 28f));
            s.Move(LastLabel, UiPlace.TopLeft(158f, 92f, 10f, 36f)).Sized(30);
            s.Move(LastTrick, UiPlace.TopRight(14f, 92f, 128f, 36f)).Sized(30);

            // Left lane: the powerups, top down, from just under the mode
            s.Move("powerups", UiPlace.TopLeft(24f, 176f, 424f, 158f));
            for (int i = 0; i < PowerupRows.Length; i++)
            {
                string row = PowerupRows[i];
                s.Move(row, UiPlace.TopStretch(0f, i * 54f, 50f));
                s.Move(row + "Label", UiPlace.TopLeft(12f, 2f, 318f, 36f)).Sized(30);
                s.Move(PowerupTimeIds[i], UiPlace.TopRight(12f, 2f, 80f, 36f)).Sized(30);
                s.Move(PowerupBarIds[i], UiPlace.BottomStretch(12f, 4f, 6f));
            }

            // Right lane under VIEW and PAUSE: the toast
            s.Move(Toast, UiPlace.TopRight(24f, 292f, 278f, 156f));
            s.Move(ToastMedal, FromMiddle(UiPlace.TopRight(8f, 6f, 44f, 44f)));
            s.Move(ToastTitle, UiPlace.TopLeft(14f, 5f, 212f, 36f)).Sized(30);
            s.Move(ToastText, UiPlace.TopLeft(14f, 42f, 254f, 70f)).Sized(30).Wrapped();
            OneLine(s.Move(ToastSub, UiPlace.TopLeft(14f, 114f, 254f, 36f)).Sized(30));

            // Both hazard warnings under the lanes
            s.Move(HazardLeft, UiPlace.TopLeft(24f, 456f, 250f, 100f));
            s.Move(HazardRight, UiPlace.TopRight(24f, 456f, 250f, 100f));
            s.Move(HazardLeftLabel, UiPlace.BottomStretch(0f, 6f, 36f)).Sized(31);
            s.Move(HazardRightLabel, UiPlace.BottomStretch(0f, 6f, 36f)).Sized(31);

            // The column, closed up and a size down, 2 apart, the chase panel one line and a bar
            s.Move(RideNote, Column(90.1f, 640f, 34.8f)).Sized(30);
            s.Move(Combo, Column(125f, 420f, 36f)).Sized(31);
            s.Move(TrickPoints, Column(161f, 560f, 36f)).Sized(31);
            s.Move(TrickName, Column(197f, 640f, 35f)).Sized(30);
            s.Move(AnnounceSub, Column(232f, 700f, 35f)).Sized(30);
            s.Move(Announce, Column(267f, 560f, 51f)).Sized(44);

            s.Move(BearPanel, Column(319f, 500f, 38f));
            s.Move(BearLabel, UiPlace.LeftCenter(12f, 0f, 290f, 36f)).Sized(30);
            s.Move(BearBar, UiPlace.Stretch(306f, 12f, 130f, 12f));
            s.Move(BearDistance, UiPlace.RightCenter(12f, 0f, 114f, 36f)).Sized(30);

            s.Move(ChasePanel, Column(358f, 500f, 50f));
            s.Move(ChaseLabel, UiPlace.TopLeft(12f, 2f, 336f, 36f)).Sized(30);
            s.Move(ChaseDistance, UiPlace.TopRight(12f, 2f, 120f, 36f)).Sized(30);
            s.Move(ChaseBar, UiPlace.BottomStretch(12f, 5f, 8f));
            PlaceChaseRun(s, UiPlace.BottomStretch(12f, 0f, 18f), 18f, 18f);

            // Under the sightline: the prompt's words (wrapping rather than running off the
            // narrowest canvas), the jump cue and the balance
            s.Move(PromptText, UiPlace.Stretch(20f, 8f, 20f, 8f)).Sized(30).Wrapped();
            s.Move(JumpCueText, UiPlace.Stretch()).Sized(31);
            s.Move(Balance, Column(-PhoneTallMetersDrop, 400f, 74f));
            s.Move(BalanceLabel, UiPlace.TopStretch(0f, 4f, 36f)).Sized(31);
            s.Move(BalancePushRight, UiPlace.TopLeft(16f, 4f, 70f, 36f)).Sized(31);
            s.Move(BalanceTeeter, UiPlace.TopStretch(0f, 3f, 38f)).Sized(36);
            s.Move(BalancePushLeft, UiPlace.TopRight(16f, 4f, 70f, 36f)).Sized(31);
        }

        /// <summary>The same box hung by its middle, for what grows and shrinks in place.</summary>
        private static UiPlace FromMiddle(UiPlace place)
        {
            place.X += (0.5f - place.PivotX) * place.W;
            place.Y += (0.5f - place.PivotY) * place.H;
            place.PivotX = place.PivotY = 0.5f;
            return place;
        }

        /// <summary>
        /// A HUD panel: its corners softened, and a thin line round it (UiFactory draws that in the node's fill
        /// colour, and fades it with the panel).
        /// </summary>
        private static UiNode Plate(UiScreen s, string id, string parent, UiPlace place, uint color, uint line = UiColors.PanelLine)
        {
            UiNode plate = s.Panel(id, parent, place, color).WithSprite(ToySprites.HudPlate);
            plate.FillColor = line;
            return plate;
        }

        private static UiPlace ChaseTick(float gap)
        {
            UiPlace place = ChaseMark(ChaseGaps.Normal.FillOf(gap), 14f);
            place.W = 2f;
            return place;
        }

        /// <summary>A mark on the chase bar's middle line, this share along it.</summary>
        private static UiPlace ChaseMark(float along, float size)
        {
            UiPlace place = UiPlace.Center(0f, 0f, size, size);
            place.AnchorMinX = place.AnchorMaxX = along;
            return place;
        }

        /// <summary>The far end, where the rider is.</summary>
        private static UiPlace ChaseEnd(float size)
        {
            return UiPlace.RightCenter(0f, 0f, size, size);
        }

        /// <summary>The marks for another size of bar: its box, the head and the rider; the ticks are as high as the bar.</summary>
        private static void PlaceChaseRun(UiScreen s, UiPlace run, float head, float rider)
        {
            s.Move(ChaseRun, run);
            s.Move(ChaseHead, ChaseMark(0.5f, head));
            s.Move(ChaseRider, ChaseEnd(rider));
            float bar = s.Find(ChaseBar).H;
            s.Find(ChaseTickWarn).H = bar;
            s.Find(ChaseTickDanger).H = bar;
        }

        /// <summary>A box centred across the canvas with its bottom this far above the centre.</summary>
        private static UiPlace Column(float bottom, float w, float h)
        {
            return UiPlace.Center(0f, bottom + h * 0.5f, w, h);
        }

        /// <summary>A text kept on one line where the version it is placed over wraps it.</summary>
        private static void OneLine(UiNode text)
        {
            text.Wrap = false;
        }
    }
}
