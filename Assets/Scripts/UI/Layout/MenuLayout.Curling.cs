using Shredsquatch.Lake.Curling;

namespace Shredsquatch.UI.Layout
{
    /// <summary>
    /// The curling's page: over the lake, not over a dimmed picture, for the game is played in the world behind
    /// it. Its layers take turns (the card, the game, the question, the score, the wait, the count) and are shown
    /// and hidden by GameFlowUI. It comes in the same four versions as the other pages.
    /// </summary>
    public static partial class MenuLayout
    {
        // The card
        public const string CurlCard = "curlCard";
        public const string CurlCardText = "curlCardText";
        public const string CurlPlay = "curlPlay";
        public const string CurlRide = "curlRide";

        // The game: what it says, the picture of the rings, the stones to come, the bar and the buttons
        public const string CurlGame = "curlGame";
        public const string CurlPad = "curlPad";
        public const string CurlHeadline = "curlHeadline";
        public const string CurlMap = "curlMap";
        public const string CurlMark = "curlMark";
        public const string CurlStone = "curlStone";        // + 0..5, in the order they are thrown
        public const string CurlLeft = "curlLeft";
        public const string CurlYours = "curlYours";        // + 0..2, the player's stones to come
        public const string CurlKeepers = "curlKeepers";    // + 0..2, the Keeper's
        public const string CurlBar = "curlBar";
        public const string CurlGreen = "curlGreen";
        public const string CurlNeedle = "curlNeedle";
        public const string CurlHold = "curlHold";
        public const string CurlTurn = "curlTurn";
        public const string CurlLeave = "curlLeave";
        public const string CurlNavHint = "curlNavHint";

        // LEAVE THE GAME?
        public const string CurlAsk = "curlAsk";
        public const string CurlStay = "curlStay";
        public const string CurlGo = "curlGo";

        // The score
        public const string CurlEnd = "curlEnd";
        public const string CurlEndTitle = "curlEndTitle";
        public const string CurlEndText = "curlEndText";
        public const string CurlDone = "curlDone";

        // The player looked away, and the count back into the ride
        public const string CurlWait = "curlWait";
        public const string CurlWaitText = "curlWaitText";
        public const string CurlCount = "curlCount";

        public static readonly string[] CurlCardItems = { CurlPlay, CurlRide };
        public static readonly string[] CurlAskItems = { CurlStay, CurlGo };
        public static readonly string[] CurlEndItems = { CurlDone };
        public static readonly string[] CurlGameItems = { CurlTurn, CurlLeave };

        /// <summary>Everything on the page that a click or a tap works, but for the one that is held.</summary>
        public static readonly string[] CurlItems = { CurlPlay, CurlRide, CurlTurn, CurlLeave, CurlStay, CurlGo, CurlDone };

        /// <summary>How many metres of ice the picture of the rings is across.</summary>
        public const float CurlMapMetres = 4.8f;

        /// <summary>The picture's side in every version, and a stone's and the mark's size on it.</summary>
        public const float CurlMapSize = 264f;
        private const float CurlMapStone = 30f, CurlMapMark = 42f;

        /// <summary>The needle's width, and how far it stands out over and under the bar.</summary>
        public const float CurlNeedleWidth = 12f;
        private const float CurlNeedleOver = 12f;

        // The sides' colours here and on the ice (CurlingArt)
        public const uint CurlGold = 0xFFCA29FF;
        public const uint CurlRed = 0xE23A3CFF;
        private const uint CurlIceColour = 0xEAF3FBFF, CurlOuter = 0x2970DBFF, CurlInner = 0x1AA89EFF;
        public const uint CurlGreenColour = 0x35C75AFF;

        /// <summary>The landscape curling (UiFormat.Wide).</summary>
        public static UiScreen BuildCurling()
        {
            return BuildCurling(UiFormat.Wide);
        }

        public static UiScreen BuildCurling(UiFormat format)
        {
            return BuildCurling(format, false);
        }

        /// <summary>The page for a screen of this shape, in its phone version when phone is true.</summary>
        public static UiScreen BuildCurling(UiFormat format, bool phone)
        {
            UiScreen s = WideCurling();
            if (format == UiFormat.Tall)
            {
                PlaceTallCurling(s);
                if (phone) PlaceTallPhoneCurling(s);
            }
            else if (phone)
            {
                PlaceWidePhoneCurling(s);
            }
            return s;
        }

        private static UiScreen WideCurling()
        {
            var s = new UiScreen("Curling");

            // The whole screen turns the aim: under everything else, and nothing to see
            s.Group(CurlGame, null, UiPlace.Stretch()).Hide();
            s.Panel(CurlPad, CurlGame, UiPlace.Stretch(), UiColors.Clear);

            s.Panel("curlTop", CurlGame, UiPlace.TopCenter(0f, 30f, 900f, 84f), UiColors.Panel);
            s.Text(CurlHeadline, "curlTop", UiPlace.Stretch(16f, 4f, 16f, 4f), "", 46, UiColors.White, UiAlign.Center, true);

            // The rings from above, with every stone on them
            s.Panel(CurlMap, CurlGame, UiPlace.TopLeft(36f, 30f, CurlMapSize, CurlMapSize), CurlIceColour);
            float metre = CurlMapSize / CurlMapMetres;
            s.Image("curlRing0", CurlMap, UiPlace.Center(0f, 0f, 3.66f * metre, 3.66f * metre), ToySprites.TouchDisc, CurlOuter);
            s.Image("curlRing1", CurlMap, UiPlace.Center(0f, 0f, 2.44f * metre, 2.44f * metre), ToySprites.TouchDisc, CurlIceColour);
            s.Image("curlRing2", CurlMap, UiPlace.Center(0f, 0f, 1.22f * metre, 1.22f * metre), ToySprites.TouchDisc, CurlInner);
            s.Image("curlRing3", CurlMap, UiPlace.Center(0f, 0f, 0.36f * metre, 0.36f * metre), ToySprites.TouchDisc, CurlIceColour);
            for (int i = 0; i < 6; i++)
            {
                s.Image(CurlStone + i, CurlMap, UiPlace.Center(0f, 0f, CurlMapStone, CurlMapStone), ToySprites.Chip, (i & 1) == 0 ? CurlRed : CurlGold).Hide();
            }
            s.Image(CurlMark, CurlMap, UiPlace.Center(0f, 0f, CurlMapMark, CurlMapMark), ToySprites.TouchRing, UiColors.Accent).Hide();

            // The stones still to come
            s.Panel(CurlLeft, CurlGame, UiPlace.TopLeft(36f, 302f, CurlMapSize, 100f), UiColors.Panel);
            s.Text("curlYoursName", CurlLeft, UiPlace.TopLeft(14f, 6f, 130f, 44f), "YOU", 28, UiColors.White, UiAlign.Left, true);
            s.Text("curlKeepersName", CurlLeft, UiPlace.TopLeft(14f, 50f, 130f, 44f), "KEEPER", 28, UiColors.White, UiAlign.Left, true);
            for (int i = 0; i < 3; i++)
            {
                s.Image(CurlYours + i, CurlLeft, UiPlace.TopRight(14f + 36f * (2 - i), 13f, 30f, 30f), ToySprites.Chip, CurlGold);
                s.Image(CurlKeepers + i, CurlLeft, UiPlace.TopRight(14f + 36f * (2 - i), 57f, 30f, 30f), ToySprites.Chip, CurlRed);
            }

            s.Button(CurlLeave, CurlGame, UiPlace.TopRight(36f, 30f, 240f, ItemHeight), "RIDE ON", ItemFont, UiColors.Button, UiColors.White);

            // The bar over the button: the green part is where a stone stops in the rings
            s.Panel(CurlBar, CurlGame, UiPlace.BottomCenter(0f, 232f, 720f, 52f), UiColors.PanelStrong).Hide();
            s.Panel(CurlGreen, CurlBar, UiPlace.Span(CurlingBar.GreenFrom, 0f, CurlingBar.GreenTo, 1f), CurlGreenColour);
            s.Panel(CurlNeedle, CurlBar, NeedleAt(0f), UiColors.White);
            s.Button(CurlHold, CurlGame, UiPlace.BottomCenter(0f, 84f, 560f, 116f), CurlingText.HoldToThrow, 48, UiColors.ButtonSelected, UiColors.White);
            s.Button(CurlTurn, CurlGame, UiPlace.BottomCenter(450f, 96f, 300f, 92f), CurlingText.CurlsRight, 34, UiColors.Button, UiColors.White);
            s.Panel("curlFoot", CurlGame, UiPlace.BottomStretch(0f, 0f, 60f), UiColors.Panel);
            s.Text(CurlNavHint, "curlFoot", UiPlace.Stretch(20f, 6f, 20f, 6f),
                "A, D or stick: point     W or (X): curl     hold SPACE or (A): throw, sweep     ESC or (B): ride on",
                22, UiColors.White, UiAlign.Center);

            // The card
            s.Group(CurlCard, null, UiPlace.Stretch());
            s.Panel("curlCardPanel", CurlCard, UiPlace.RightCenter(90f, 0f, 840f, 640f), UiColors.PanelStrong);
            s.Text("curlCardTitle", "curlCardPanel", UiPlace.TopStretch(30f, 30f, 92f), "CURLING", 80, UiColors.Gold, UiAlign.Center, true);
            s.Text(CurlCardText, "curlCardPanel", UiPlace.TopStretch(40f, 138f, 320f), CurlingText.Card, 38, UiColors.White, UiAlign.Center);
            s.Button(CurlPlay, "curlCardPanel", UiPlace.BottomCenter(-195f, 48f, 360f, 96f), "PLAY", 46, UiColors.Button, UiColors.White);
            s.Button(CurlRide, "curlCardPanel", UiPlace.BottomCenter(195f, 48f, 360f, 96f), "RIDE ON", 46, UiColors.Button, UiColors.White);

            // The score
            s.Group(CurlEnd, null, UiPlace.Stretch()).Hide();
            s.Panel("curlEndPanel", CurlEnd, UiPlace.BottomCenter(0f, 40f, 1180f, 270f), UiColors.PanelStrong);
            s.Text(CurlEndTitle, "curlEndPanel", UiPlace.TopStretch(20f, 14f, 84f), "", 66, UiColors.Gold, UiAlign.Center, true);
            s.Text(CurlEndText, "curlEndPanel", UiPlace.TopStretch(20f, 100f, 48f), "", 34, UiColors.White, UiAlign.Center);
            s.Button(CurlDone, "curlEndPanel", UiPlace.BottomCenter(0f, 24f, 420f, 84f), "RIDE ON", 42, UiColors.Button, UiColors.White);

            // LEAVE THE GAME?
            s.Panel(CurlAsk, null, UiPlace.Stretch(), UiColors.ScreenDim).Hide();
            s.Panel("curlAskPanel", CurlAsk, UiPlace.Center(0f, 0f, 840f, 330f), UiColors.PanelStrong);
            s.Text("curlAskTitle", "curlAskPanel", UiPlace.TopStretch(20f, 40f, 84f), "LEAVE THE GAME?", 60, UiColors.White, UiAlign.Center, true);
            s.Button(CurlStay, "curlAskPanel", UiPlace.BottomCenter(-195f, 48f, 360f, 110f), "KEEP PLAYING", 40, UiColors.Button, UiColors.White);
            s.Button(CurlGo, "curlAskPanel", UiPlace.BottomCenter(195f, 48f, 360f, 110f), "RIDE ON", 40, UiColors.Button, UiColors.White);

            s.Panel(CurlWait, null, UiPlace.Stretch(), UiColors.ScreenDim).Hide();
            s.Text(CurlWaitText, CurlWait, UiPlace.Center(0f, 0f, 880f, 160f), "", 60, UiColors.White, UiAlign.Center, true);

            s.Text(CurlCount, null, UiPlace.Center(0f, 60f, 400f, 340f), "", 260, UiColors.White, UiAlign.Center, true).Outlined().Hide();
            return s;
        }

        /// <summary>The needle, this far along the bar (0-1).</summary>
        public static UiPlace NeedleAt(float along)
        {
            UiPlace place = UiPlace.Span(along, 0f, along, 1f);
            place.W = CurlNeedleWidth;
            place.H = 2f * CurlNeedleOver;
            return place;
        }

        /// <summary>Upright: the rings on the left under the headline, the buttons one over another at the foot.</summary>
        private static void PlaceTallCurling(UiScreen s)
        {
            s.Move("curlTop", UiPlace.TopCenter(0f, 130f, 840f, 84f));
            s.Move(CurlMap, UiPlace.TopLeft(30f, 238f, CurlMapSize, CurlMapSize));
            s.Move(CurlLeft, UiPlace.TopLeft(30f, 510f, CurlMapSize, 100f));
            s.Move(CurlLeave, UiPlace.TopRight(30f, 36f, 240f, 78f));

            s.Move(CurlBar, UiPlace.BottomCenter(0f, 414f, 760f, 58f));
            s.Move(CurlTurn, UiPlace.BottomCenter(0f, 110f, 400f, 92f));
            s.Move(CurlHold, UiPlace.BottomCenter(0f, 232f, 640f, 140f)).Sized(52);
            s.Move("curlFoot", UiPlace.BottomStretch(0f, 0f, 92f));
            s.Find(CurlNavHint).Wrapped();

            s.Move("curlCardPanel", UiPlace.BottomCenter(0f, 70f, 840f, 600f));
            s.Move(CurlCardText, UiPlace.TopStretch(30f, 130f, 300f));
            s.Move("curlEndPanel", UiPlace.BottomCenter(0f, 90f, 840f, 300f));
            s.Move(CurlEndTitle, UiPlace.TopStretch(10f, 18f, 84f)).Sized(58);
            s.Move(CurlEndText, UiPlace.TopStretch(10f, 108f, 48f)).Sized(32);
        }

        /// <summary>A phone held sideways: everything a thumb works is a thumb high, and nothing is written small.</summary>
        private static void PlaceWidePhoneCurling(UiScreen s)
        {
            s.Move("curlTop", UiPlace.TopCenter(0f, 24f, 900f, 100f));
            s.Find(CurlHeadline).Sized(52);
            s.Move(CurlLeave, UiPlace.TopRight(30f, 24f, 270f, 122f)).Sized(40);
            s.Move(CurlBar, UiPlace.BottomCenter(0f, 246f, 760f, 64f));
            s.Move(CurlHold, UiPlace.BottomCenter(0f, 76f, 600f, 150f)).Sized(54);
            s.Move(CurlTurn, UiPlace.BottomRight(30f, 90f, 330f, 122f)).Sized(40);
            s.Find(CurlNavHint).Sized(WidePhoneText);
            s.Find("curlYoursName").Sized(WidePhoneText);
            s.Find("curlKeepersName").Sized(WidePhoneText);
            // Under the corner where a phone has its frame counter
            s.Move(CurlMap, UiPlace.TopLeft(36f, 56f, CurlMapSize, CurlMapSize));
            s.Move(CurlLeft, UiPlace.TopLeft(36f, 328f, CurlMapSize, 100f));

            s.Move("curlCardPanel", UiPlace.RightCenter(60f, 0f, 900f, 780f));
            s.Move(CurlCardText, UiPlace.TopStretch(30f, 134f, 410f)).Sized(46);
            s.Move(CurlPlay, UiPlace.BottomCenter(-215f, 44f, 400f, 150f)).Sized(54);
            s.Move(CurlRide, UiPlace.BottomCenter(215f, 44f, 400f, 150f)).Sized(54);

            s.Move("curlEndPanel", UiPlace.BottomCenter(0f, 30f, 1180f, 310f));
            s.Find(CurlEndText).Sized(38);
            s.Move(CurlDone, UiPlace.BottomCenter(0f, 20f, 460f, 124f)).Sized(48);

            s.Move("curlAskPanel", UiPlace.Center(0f, 0f, 920f, 390f));
            s.Move(CurlStay, UiPlace.BottomCenter(-215f, 44f, 400f, 150f)).Sized(44);
            s.Move(CurlGo, UiPlace.BottomCenter(215f, 44f, 400f, 150f)).Sized(44);
        }

        /// <summary>A phone held upright: the same, one thing under another.</summary>
        private static void PlaceTallPhoneCurling(UiScreen s)
        {
            s.Move("curlTop", UiPlace.TopCenter(0f, 178f, 860f, 104f));
            s.Find(CurlHeadline).Sized(52);
            s.Move(CurlMap, UiPlace.TopLeft(20f, 300f, CurlMapSize, CurlMapSize));
            s.Move(CurlLeft, UiPlace.TopLeft(20f, 572f, CurlMapSize, 100f));
            s.Move(CurlLeave, UiPlace.TopRight(20f, 40f, 280f, 122f)).Sized(42);

            s.Move(CurlBar, UiPlace.BottomCenter(0f, 474f, 820f, 72f));
            s.Move(CurlHold, UiPlace.BottomCenter(0f, 262f, 720f, 180f)).Sized(60);
            s.Move(CurlTurn, UiPlace.BottomCenter(0f, 118f, 440f, 122f)).Sized(42);
            s.Move("curlFoot", UiPlace.BottomStretch(0f, 0f, 100f));
            s.Find("curlYoursName").Sized(TallPhoneText);
            s.Find("curlKeepersName").Sized(TallPhoneText);
            s.Move(CurlNavHint, UiPlace.Stretch(20f, 6f, 20f, 6f)).Sized(TallPhoneText);

            s.Move("curlCardPanel", UiPlace.BottomCenter(0f, 50f, 860f, 700f));
            s.Move(CurlCardText, UiPlace.TopStretch(24f, 130f, 340f)).Sized(42);
            s.Move(CurlPlay, UiPlace.BottomCenter(-205f, 44f, 390f, 150f)).Sized(56);
            s.Move(CurlRide, UiPlace.BottomCenter(205f, 44f, 390f, 150f)).Sized(56);

            s.Move("curlEndPanel", UiPlace.BottomCenter(0f, 60f, 860f, 350f));
            s.Move(CurlEndText, UiPlace.TopStretch(10f, 108f, 60f)).Sized(38);
            s.Move(CurlDone, UiPlace.BottomCenter(0f, 28f, 520f, 136f)).Sized(52);

            s.Move("curlAskPanel", UiPlace.Center(0f, 0f, 860f, 390f));
            s.Move(CurlStay, UiPlace.BottomCenter(-205f, 44f, 390f, 150f)).Sized(44);
            s.Move(CurlGo, UiPlace.BottomCenter(205f, 44f, 390f, 150f)).Sized(44);
        }
    }
}
