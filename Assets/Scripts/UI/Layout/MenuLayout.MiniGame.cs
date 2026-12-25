using Shredsquatch.MiniGames;

namespace Shredsquatch.UI.Layout
{
    /// <summary>
    /// The one page of all the mini games but the curling: over the lodge or the lake, not over a dimmed picture, for
    /// they are played in the world behind it. Its words are MiniGameSession's and the game's own. Its layers take turns
    /// (the card with its choice of games, the game, the question, the score, the wait, the count) and are shown and hidden by
    /// GameFlowUI. It comes in the same four versions as the other pages.
    /// </summary>
    public static partial class MenuLayout
    {
        // The card: the games there are to choose from, what the picked one is, and how it is played
        public const string MiniCard = "miniCard";
        public const string MiniTitle = "miniCardTitle";
        public const string MiniNote = "miniCardNote";
        public const string MiniTab = "miniTab";            // + 0..2, in the order they are offered
        public const string MiniCardText = "miniCardText";
        public const string MiniPlay = "miniPlay";
        public const string MiniRide = "miniRide";

        // The game: what it says, how the two sides stand, the bar and the button
        public const string MiniGame = "miniGame";
        public const string MiniPad = "miniPad";
        public const string MiniHeadline = "miniHeadline";
        public const string MiniHint = "miniHint";
        public const string MiniHintPanel = "miniHintPanel";
        public const string MiniYou = "miniYou";
        public const string MiniOther = "miniOther";
        public const string MiniBar = "miniBar";
        public const string MiniGreen = "miniGreen";
        public const string MiniNeedle = "miniNeedle";
        // ...what is over it (what its ends are, and a row of small marks between), and the arrows beside it: for a game that says so (MiniGameView.LowLabel)
        public const string MiniScale = "miniScale";
        public const string MiniLow = "miniLow";
        public const string MiniHigh = "miniHigh";
        public const string MiniPip = "miniPip";            // + 0..7
        public const string MiniArrowLow = "miniArrowLow";
        public const string MiniArrowHigh = "miniArrowHigh";
        public const string MiniHold = "miniHold";
        public const string MiniLeave = "miniLeave";
        public const string MiniNavHint = "miniNavHint";

        // Of each side's panel: + its id
        public const string MiniSideName = "Name", MiniSideValue = "Value", MiniSideLeft = "Left";    // Left: + 0..5

        // LEAVE THE GAME?
        public const string MiniAsk = "miniAsk";
        public const string MiniStay = "miniStay";
        public const string MiniGo = "miniGo";

        // The score
        public const string MiniEnd = "miniEnd";
        public const string MiniEndTitle = "miniEndTitle";
        public const string MiniEndText = "miniEndText";
        public const string MiniEndBest = "miniEndBest";
        public const string MiniAnother = "miniAnother";
        public const string MiniDone = "miniDone";

        // The player looked away, and the count back into the ride
        public const string MiniWait = "miniWait";
        public const string MiniWaitText = "miniWaitText";
        public const string MiniCount = "miniCount";

        /// <summary>The most games one card offers, and the most marks of what is to come under a side's score.</summary>
        public const int MiniTabs = 3, MiniMarks = 6;

        public static readonly string[] MiniCardItems = { MiniPlay, MiniRide };
        public static readonly string[] MiniTabItems = { MiniTab + "0", MiniTab + "1", MiniTab + "2" };
        public static readonly string[] MiniAskItems = { MiniStay, MiniGo };
        public static readonly string[] MiniEndItems = { MiniAnother, MiniDone };

        /// <summary>...and with no other game left.</summary>
        public static readonly string[] MiniLastItems = { MiniDone };
        public static readonly string[] MiniGameItems = { MiniLeave };

        /// <summary>Everything on the page that a click or a tap works, but for the one that is held.</summary>
        public static readonly string[] MiniItems =
        {
            MiniTab + "0", MiniTab + "1", MiniTab + "2", MiniPlay, MiniRide, MiniLeave, MiniStay, MiniGo, MiniAnother, MiniDone
        };

        /// <summary>Between two of the card's tabs, and between ANOTHER GAME and RIDE ON.</summary>
        public const float MiniTabGap = 14f, MiniEndGap = 26f;

        private const float MiniMark = 26f, MiniMarkApart = 34f;

        /// <summary>The marks over the bar, how big the one it is about just now is drawn, and the bar with its arrows for a game that has them.</summary>
        public const int MiniPips = 8;
        public const float MiniPipSwell = 1.3f;

        /// <summary>A mark's colour: a marshmallow's side, from raw to black. By MiniGamePip.</summary>
        public static readonly uint[] MiniPipColours = { UiColors.Clear, 0xF4ECDCFF, 0xE4C693FF, 0xFFB01FFF, 0x7E4A2DFF };

        /// <summary>An arrow beside the bar: the way to go, and as long as there is none.</summary>
        public const uint MiniArrowLit = UiColors.Gold, MiniArrowIdle = 0xFFFFFF4D;

        /// <summary>The landscape page (UiFormat.Wide).</summary>
        public static UiScreen BuildMiniGame()
        {
            return BuildMiniGame(UiFormat.Wide);
        }

        public static UiScreen BuildMiniGame(UiFormat format)
        {
            return BuildMiniGame(format, false);
        }

        /// <summary>The page for a screen of this shape, in its phone version when phone is true.</summary>
        public static UiScreen BuildMiniGame(UiFormat format, bool phone)
        {
            UiScreen s = WideMiniGame();
            if (format == UiFormat.Tall)
            {
                PlaceTallMiniGame(s);
                if (phone) PlaceTallPhoneMiniGame(s);
            }
            else if (phone)
            {
                PlaceWidePhoneMiniGame(s);
            }
            return s;
        }

        private static UiScreen WideMiniGame()
        {
            var s = new UiScreen("MiniGame");

            // The whole screen leans, points and moves: under everything else, and nothing to see
            s.Group(MiniGame, null, UiPlace.Stretch()).Hide();
            s.Panel(MiniPad, MiniGame, UiPlace.Stretch(), UiColors.Clear);

            s.Panel("miniTop", MiniGame, UiPlace.TopCenter(0f, 30f, 900f, 84f), UiColors.Panel);
            s.Text(MiniHeadline, "miniTop", UiPlace.Stretch(16f, 4f, 16f, 4f), "", 46, UiColors.White, UiAlign.Center, true);
            s.Panel(MiniHintPanel, MiniGame, UiPlace.TopCenter(0f, 130f, 560f, 52f), UiColors.Panel).Hide();
            s.Text(MiniHint, MiniHintPanel, UiPlace.Stretch(12f, 4f, 12f, 4f), "", 28, UiColors.White, UiAlign.Center, true);

            MiniSide(s, MiniYou, 30f, CurlGold);
            MiniSide(s, MiniOther, 202f, CurlRed);

            s.Button(MiniLeave, MiniGame, UiPlace.TopRight(36f, 30f, 240f, ItemHeight), MiniGameText.RideOn, ItemFont, UiColors.Button, UiColors.White);

            s.Panel(MiniBar, MiniGame, UiPlace.BottomCenter(0f, 232f, 720f, 52f), UiColors.PanelStrong).Hide();
            s.Panel(MiniGreen, MiniBar, UiPlace.Span(0.4f, 0f, 0.7f, 1f), CurlGreenColour);
            s.Panel(MiniNeedle, MiniBar, NeedleAt(0f), UiColors.White);
            s.Panel(MiniScale, MiniGame, UiPlace.BottomCenter(0f, 298f, 720f, 46f), UiColors.PanelStrong).Hide();
            s.Text(MiniLow, MiniScale, UiPlace.Stretch(14f, 2f, 14f, 2f), "", 28, UiColors.Ice, UiAlign.Left, true);
            s.Text(MiniHigh, MiniScale, UiPlace.Stretch(14f, 2f, 14f, 2f), "", 28, UiColors.Accent, UiAlign.Right, true);
            for (int i = 0; i < MiniPips; i++) s.Image(MiniPip + i, MiniScale, MiniPipAt(i, 40f, 28f), ToySprites.Chip, UiColors.White);
            s.Image(MiniArrowLow, MiniGame, UiPlace.BottomCenter(-404f, 226f, 64f, 64f), ToySprites.Arrow, MiniArrowIdle).Hide();
            s.Image(MiniArrowHigh, MiniGame, UiPlace.BottomCenter(404f, 226f, 64f, 64f), ToySprites.Arrow, MiniArrowIdle).Hide();
            s.Button(MiniHold, MiniGame, UiPlace.BottomCenter(0f, 84f, 560f, 116f), "", 48, UiColors.ButtonSelected, UiColors.White);
            s.Panel("miniFoot", MiniGame, UiPlace.BottomStretch(0f, 0f, 60f), UiColors.Panel);
            s.Text(MiniNavHint, "miniFoot", UiPlace.Stretch(20f, 6f, 20f, 6f),
                "WASD, arrows, stick or a drag: move     SPACE or (A): the big button     ESC or (B): ride on", 22, UiColors.White, UiAlign.Center);

            // The card
            s.Group(MiniCard, null, UiPlace.Stretch());
            s.Panel("miniCardPanel", MiniCard, UiPlace.RightCenter(80f, 0f, 860f, 800f), UiColors.PanelStrong);
            for (int i = 0; i < MiniTabs; i++)
            {
                s.Button(MiniTab + i, "miniCardPanel", UiPlace.TopCenter((i - 1) * (258f + MiniTabGap), 36f, 258f, 78f), "", 26, UiColors.Button, UiColors.White);
            }
            // In the tabs' place when there is one game only
            s.Text(MiniNote, "miniCardPanel", UiPlace.TopStretch(30f, 44f, 60f), "", 30, UiColors.White, UiAlign.Center, true).Hide();
            s.Text(MiniTitle, "miniCardPanel", UiPlace.TopStretch(20f, 142f, 96f), "", 78, UiColors.Gold, UiAlign.Center, true);
            s.Text(MiniCardText, "miniCardPanel", UiPlace.TopStretch(30f, 252f, 260f), "", 38, UiColors.White, UiAlign.Center);
            s.Button(MiniPlay, "miniCardPanel", UiPlace.BottomCenter(0f, 160f, 520f, 104f), MiniGameText.Play, 50, UiColors.Button, UiColors.White);
            s.Button(MiniRide, "miniCardPanel", UiPlace.BottomCenter(0f, 36f, 520f, 92f), MiniGameText.RideOn, 42, UiColors.Button, UiColors.White);

            // The score
            s.Group(MiniEnd, null, UiPlace.Stretch()).Hide();
            s.Panel("miniEndPanel", MiniEnd, UiPlace.BottomCenter(0f, 40f, 1180f, 316f), UiColors.PanelStrong);
            s.Text(MiniEndTitle, "miniEndPanel", UiPlace.TopStretch(20f, 14f, 84f), "", 66, UiColors.Gold, UiAlign.Center, true);
            s.Text(MiniEndText, "miniEndPanel", UiPlace.TopStretch(20f, 100f, 48f), "", 34, UiColors.White, UiAlign.Center);
            s.Text(MiniEndBest, "miniEndPanel", UiPlace.TopStretch(20f, 148f, 44f), MiniGameText.NewBest, 32, UiColors.Gold, UiAlign.Center, true).Hide();
            s.Button(MiniAnother, "miniEndPanel", UiPlace.BottomCenter(-223f, 24f, 420f, 84f), MiniGameText.Another, 40, UiColors.Button, UiColors.White);
            s.Button(MiniDone, "miniEndPanel", UiPlace.BottomCenter(223f, 24f, 420f, 84f), MiniGameText.RideOn, 40, UiColors.Button, UiColors.White);

            // LEAVE THE GAME?
            s.Panel(MiniAsk, null, UiPlace.Stretch(), UiColors.ScreenDim).Hide();
            s.Panel("miniAskPanel", MiniAsk, UiPlace.Center(0f, 0f, 840f, 330f), UiColors.PanelStrong);
            s.Text("miniAskTitle", "miniAskPanel", UiPlace.TopStretch(20f, 40f, 84f), MiniGameText.Ask, 60, UiColors.White, UiAlign.Center, true);
            s.Button(MiniStay, "miniAskPanel", UiPlace.BottomCenter(-195f, 48f, 360f, 110f), "KEEP PLAYING", 40, UiColors.Button, UiColors.White);
            s.Button(MiniGo, "miniAskPanel", UiPlace.BottomCenter(195f, 48f, 360f, 110f), MiniGameText.RideOn, 40, UiColors.Button, UiColors.White);

            s.Panel(MiniWait, null, UiPlace.Stretch(), UiColors.ScreenDim).Hide();
            s.Text(MiniWaitText, MiniWait, UiPlace.Center(0f, 0f, 880f, 160f), "", 60, UiColors.White, UiAlign.Center, true);

            s.Text(MiniCount, null, UiPlace.Center(0f, 60f, 400f, 340f), "", 260, UiColors.White, UiAlign.Center, true).Outlined().Hide();
            return s;
        }

        // One side's panel: whose, the score, and a mark for each dart or puck still to come. Nearly
        // solid: the darts' own chalkboards hang behind the two scores
        private static void MiniSide(UiScreen s, string id, float top, uint colour)
        {
            s.Panel(id, MiniGame, UiPlace.TopLeft(36f, top, 264f, 152f), UiColors.PanelStrong).Hide();
            s.Text(id + MiniSideName, id, UiPlace.TopStretch(10f, 6f, 40f), "", 28, colour, UiAlign.Center, true);
            s.Text(id + MiniSideValue, id, UiPlace.TopStretch(10f, 44f, 66f), "", 56, UiColors.White, UiAlign.Center, true);
            for (int i = 0; i < MiniMarks; i++)
            {
                s.Image(id + MiniSideLeft + i, id, UiPlace.BottomCenter(MiniMarkX(i, MiniMarks), 10f, MiniMark, MiniMark), ToySprites.Chip, colour).Hide();
            }
        }

        /// <summary>Where mark i of so many lies, from the panel's middle.</summary>
        public static float MiniMarkX(int i, int of) => (i - 0.5f * (of - 1)) * MiniMarkApart;

        // Mark i of the row over the bar, so far from the next and so big
        private static UiPlace MiniPipAt(int i, float apart, float size) => UiPlace.Center((i - 0.5f * (MiniPips - 1)) * apart, 0f, size, size);

        // The bar, the row over it and an arrow at each end: over the button, all in the one place
        private static void PlaceMiniBar(UiScreen s, float up, float wide, float high, float row, int font, float pip, float arrow, float gap)
        {
            s.Move(MiniBar, UiPlace.BottomCenter(0f, up, wide, high));
            s.Move(MiniScale, UiPlace.BottomCenter(0f, up + high + 14f, wide, row));
            s.Find(MiniLow).Sized(font);
            s.Find(MiniHigh).Sized(font);
            for (int i = 0; i < MiniPips; i++) s.Move(MiniPip + i, MiniPipAt(i, pip * 1.42f, pip));
            float beside = 0.5f * (wide + arrow) + gap, foot = up + 0.5f * (high - arrow);
            s.Move(MiniArrowLow, UiPlace.BottomCenter(-beside, foot, arrow, arrow));
            s.Move(MiniArrowHigh, UiPlace.BottomCenter(beside, foot, arrow, arrow));
        }

        /// <summary>Upright: the two sides next to each other under the headline, the button at the foot.</summary>
        private static void PlaceTallMiniGame(UiScreen s)
        {
            s.Move("miniTop", UiPlace.TopCenter(0f, 130f, 840f, 84f));
            s.Move(MiniHintPanel, UiPlace.TopCenter(0f, 230f, 560f, 52f));
            s.Move(MiniYou, UiPlace.TopLeft(30f, 300f, 230f, 152f));
            s.Move(MiniOther, UiPlace.TopRight(30f, 300f, 230f, 152f));
            s.Move(MiniLeave, UiPlace.TopRight(30f, 36f, 240f, 78f));

            PlaceMiniBar(s, 300f, 700f, 58f, 50f, 30, 30f, 72f, 12f);
            s.Move(MiniHold, UiPlace.BottomCenter(0f, 118f, 640f, 140f)).Sized(52);
            s.Move("miniFoot", UiPlace.BottomStretch(0f, 0f, 92f));
            s.Find(MiniNavHint).Wrapped();

            s.Move("miniCardPanel", UiPlace.BottomCenter(0f, 70f, 860f, 780f));
            s.Move(MiniCardText, UiPlace.TopStretch(20f, 246f, 250f));
            s.Move("miniEndPanel", UiPlace.BottomCenter(0f, 90f, 860f, 350f));
            s.Move(MiniEndTitle, UiPlace.TopStretch(10f, 18f, 84f)).Sized(56);
            s.Move(MiniEndText, UiPlace.TopStretch(10f, 108f, 48f)).Sized(32);
            s.Move(MiniEndBest, UiPlace.TopStretch(10f, 160f, 44f));
            s.Move(MiniAnother, UiPlace.BottomCenter(-213f, 28f, 400f, 92f));
            s.Move(MiniDone, UiPlace.BottomCenter(213f, 28f, 400f, 92f));
        }

        /// <summary>A phone held sideways: everything a thumb works is a thumb high, and nothing is written small.</summary>
        private static void PlaceWidePhoneMiniGame(UiScreen s)
        {
            s.Move("miniTop", UiPlace.TopCenter(0f, 24f, 900f, 100f));
            s.Find(MiniHeadline).Sized(52);
            s.Move(MiniHintPanel, UiPlace.TopCenter(0f, 140f, 660f, 62f));
            s.Find(MiniHint).Sized(WidePhoneText);
            s.Move(MiniLeave, UiPlace.TopRight(30f, 24f, 270f, 122f)).Sized(40);
            PlaceMiniBar(s, 246f, 760f, 64f, 48f, WidePhoneText, 32f, 88f, 14f);
            s.Move(MiniHold, UiPlace.BottomCenter(0f, 76f, 600f, 150f)).Sized(54);
            s.Find(MiniNavHint).Sized(WidePhoneText);
            // Under the corner where a phone has its frame counter
            s.Move(MiniYou, UiPlace.TopLeft(36f, 56f, 264f, 156f));
            s.Move(MiniOther, UiPlace.TopLeft(36f, 230f, 264f, 156f));
            s.Find(MiniYou + MiniSideName).Sized(WidePhoneText);
            s.Find(MiniOther + MiniSideName).Sized(WidePhoneText);

            s.Move("miniCardPanel", UiPlace.RightCenter(50f, 0f, 960f, 880f));
            for (int i = 0; i < MiniTabs; i++) s.Move(MiniTab + i, UiPlace.TopCenter((i - 1) * (294f + MiniTabGap), 30f, 294f, 122f)).Sized(30);
            s.Move(MiniNote, UiPlace.TopStretch(30f, 60f, 70f)).Sized(38);
            s.Move(MiniTitle, UiPlace.TopStretch(20f, 160f, 98f)).Sized(80);
            s.Move(MiniCardText, UiPlace.TopStretch(20f, 262f, 210f)).Sized(44);
            s.Move(MiniPlay, UiPlace.BottomCenter(0f, 186f, 620f, 134f)).Sized(58);
            s.Move(MiniRide, UiPlace.BottomCenter(0f, 30f, 620f, 126f)).Sized(48);

            s.Move("miniEndPanel", UiPlace.BottomCenter(0f, 30f, 1180f, 356f));
            s.Find(MiniEndText).Sized(38);
            s.Move(MiniEndBest, UiPlace.TopStretch(20f, 152f, 48f)).Sized(36);
            s.Move(MiniAnother, UiPlace.BottomCenter(-243f, 20f, 460f, 124f)).Sized(46);
            s.Move(MiniDone, UiPlace.BottomCenter(243f, 20f, 460f, 124f)).Sized(46);

            s.Move("miniAskPanel", UiPlace.Center(0f, 0f, 920f, 390f));
            s.Move(MiniStay, UiPlace.BottomCenter(-215f, 44f, 400f, 150f)).Sized(44);
            s.Move(MiniGo, UiPlace.BottomCenter(215f, 44f, 400f, 150f)).Sized(44);
        }

        /// <summary>A phone held upright: the same, one thing under another.</summary>
        private static void PlaceTallPhoneMiniGame(UiScreen s)
        {
            s.Move("miniTop", UiPlace.TopCenter(0f, 178f, 860f, 104f));
            s.Find(MiniHeadline).Sized(52);
            s.Move(MiniHintPanel, UiPlace.TopCenter(0f, 298f, 700f, 70f));
            s.Find(MiniHint).Sized(TallPhoneText);
            s.Move(MiniYou, UiPlace.TopLeft(20f, 386f, 250f, 164f));
            s.Move(MiniOther, UiPlace.TopRight(20f, 386f, 250f, 164f));
            s.Move(MiniLeave, UiPlace.TopRight(20f, 40f, 280f, 122f)).Sized(42);
            s.Find(MiniYou + MiniSideName).Sized(TallPhoneText);
            s.Find(MiniOther + MiniSideName).Sized(TallPhoneText);

            PlaceMiniBar(s, 340f, 680f, 72f, 58f, 34, 34f, 92f, 10f);
            s.Move(MiniHold, UiPlace.BottomCenter(0f, 122f, 720f, 180f)).Sized(60);
            s.Move("miniFoot", UiPlace.BottomStretch(0f, 0f, 100f));
            s.Move(MiniNavHint, UiPlace.Stretch(20f, 6f, 20f, 6f)).Sized(TallPhoneText);

            s.Move("miniCardPanel", UiPlace.BottomCenter(0f, 40f, 880f, 960f));
            for (int i = 0; i < MiniTabs; i++) s.Move(MiniTab + i, UiPlace.TopCenter((i - 1) * (272f + MiniTabGap), 34f, 272f, 126f)).Sized(30);
            s.Move(MiniNote, UiPlace.TopStretch(20f, 60f, 70f)).Sized(38);
            s.Move(MiniTitle, UiPlace.TopStretch(20f, 180f, 104f));
            s.Move(MiniCardText, UiPlace.TopStretch(8f, 296f, 290f)).Sized(42);
            s.Move(MiniPlay, UiPlace.BottomCenter(0f, 200f, 640f, 146f)).Sized(60);
            s.Move(MiniRide, UiPlace.BottomCenter(0f, 34f, 640f, 132f)).Sized(50);

            s.Move("miniEndPanel", UiPlace.BottomCenter(0f, 60f, 880f, 400f));
            s.Move(MiniEndText, UiPlace.TopStretch(10f, 108f, 60f)).Sized(38);
            s.Move(MiniEndBest, UiPlace.TopStretch(10f, 170f, 52f)).Sized(38);
            s.Move(MiniAnother, UiPlace.BottomCenter(-214f, 28f, 402f, 136f)).Sized(42);
            s.Move(MiniDone, UiPlace.BottomCenter(214f, 28f, 402f, 136f)).Sized(42);

            s.Move("miniAskPanel", UiPlace.Center(0f, 0f, 860f, 390f));
            s.Move(MiniStay, UiPlace.BottomCenter(-205f, 44f, 390f, 150f)).Sized(44);
            s.Move(MiniGo, UiPlace.BottomCenter(205f, 44f, 390f, 150f)).Sized(44);
        }
    }
}
