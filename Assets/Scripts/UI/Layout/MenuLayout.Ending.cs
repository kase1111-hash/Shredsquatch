namespace Shredsquatch.UI.Layout
{
    /// <summary>
    /// The two pages of a coffee: the till receipt, over the paused run, and the credits. Each
    /// comes in the same four versions as the other pages.
    /// </summary>
    public static partial class MenuLayout
    {
        // Receipt
        public const string ReceiptPaper = "receiptPaper";
        public const string ReceiptHead = "receiptHead";
        public const string ReceiptLabels = "receiptLabels";
        public const string ReceiptValues = "receiptValues";
        public const string ReceiptFoot = "receiptFoot";
        public const string ReceiptContinue = "receiptContinue";
        public const string ReceiptNavHint = "receiptNavHint";
        public static readonly string[] ReceiptItems = { ReceiptContinue };

        /// <summary>Over the first line of the receipt: the paper's margin and the shop's name.</summary>
        public const float ReceiptTop = 64f;

        /// <summary>Under its last line.</summary>
        public const float ReceiptBottom = 18f;

        /// <summary>A line and the words under the lines: what the paper holds besides ReceiptText.MaxLines.</summary>
        public const int ReceiptFootLines = 2;

        // Credits
        public const string CreditsRoll = "creditsRoll";
        public const string CreditsPage = "creditsPage";
        public const string CreditsCentre = "creditsCentre";
        public const string CreditsLabels = "creditsLabels";
        public const string CreditsCounts = "creditsCounts";
        public const string CreditsValues = "creditsValues";
        public const string CreditsSkip = "creditsSkip";
        public const string CreditsNavHint = "creditsNavHint";
        public static readonly string[] CreditsItems = { CreditsSkip };

        /// <summary>What the credits' button says while they roll, and once they have come to rest.</summary>
        public const string CreditsSkipLabel = "SKIP";
        public const string CreditsDoneLabel = "CONTINUE";

        /// <summary>A line of the built-in font, times its size.</summary>
        public const float LineHeight = 1.15f;

        // The credits' columns: the counts end this far in from the right, as a share of the width
        private const float CreditsCountShare = 0.7f;

        // The till's slot, and the hair between it and the paper, which only keeps the two boxes apart
        private const float SlotHeight = 16f;
        private const float SlotGap = 0.25f;

        /// <summary>The landscape receipt (UiFormat.Wide).</summary>
        public static UiScreen BuildReceipt()
        {
            return BuildReceipt(UiFormat.Wide);
        }

        public static UiScreen BuildReceipt(UiFormat format)
        {
            return BuildReceipt(format, false);
        }

        /// <summary>The page for a screen of this shape, in its phone version when phone is true.</summary>
        public static UiScreen BuildReceipt(UiFormat format, bool phone)
        {
            UiScreen s = WideReceipt();
            if (format == UiFormat.Tall)
            {
                PlaceTallReceipt(s);
                if (phone) PlaceTallPhoneReceipt(s);
            }
            else if (phone)
            {
                PlaceWidePhoneReceipt(s);
            }
            return s;
        }

        /// <summary>
        /// The paper stands on the slot of the till it comes out of, at its full length: GameFlowUI
        /// makes it as long as what has been printed, standing on the same spot.
        /// </summary>
        private static UiScreen WideReceipt()
        {
            var s = new UiScreen("Receipt");

            s.Panel("receiptDim", null, UiPlace.Stretch(), UiColors.ScreenDim);
            s.Panel(ReceiptPaper, null, UiPlace.Center(0f, 0f, 640f, 700f), UiColors.Paper);
            s.Text(ReceiptHead, ReceiptPaper, UiPlace.TopStretch(24f, 16f, 40f), "", 32, UiColors.Ink, UiAlign.Center, true).NoShadow();
            s.Text(ReceiptLabels, ReceiptPaper, UiPlace.Stretch(28f, ReceiptBottom, 28f, ReceiptTop), "", 26, UiColors.Ink, UiAlign.TopLeft).NoShadow();
            s.Text(ReceiptValues, ReceiptPaper, UiPlace.Stretch(28f, ReceiptBottom, 28f, ReceiptTop), "", 26, UiColors.Ink, UiAlign.TopRight, true).NoShadow();
            s.Text(ReceiptFoot, ReceiptPaper, UiPlace.Stretch(28f, ReceiptBottom, 28f, ReceiptTop), "", 26, UiColors.Ink, UiAlign.Top).NoShadow();
            s.Panel("receiptSlot", null, UiPlace.Center(0f, 0f, 680f, SlotHeight), UiColors.PaperEdge);
            PlacePaper(s, 83f, 640f, 700f, 26);

            s.Button(ReceiptContinue, null, UiPlace.BottomCenter(0f, 110f, 390f, ItemHeight), "CONTINUE", ItemFont, UiColors.Button, UiColors.White);
            s.Text(ReceiptNavHint, null, UiPlace.BottomStretch(40f, 60f, 30f),
                "ENTER, SPACE or (A): continue", 20, UiColors.Dim, UiAlign.Center);
            return s;
        }

        /// <summary>The paper y units over the middle of the screen, the till's slot under it, its lines in this size.</summary>
        private static void PlacePaper(UiScreen s, float y, float width, float height, int fontSize)
        {
            s.Move(ReceiptPaper, UiPlace.Center(0f, y, width, height));
            s.Move("receiptSlot", UiPlace.Center(0f, y - (height + SlotHeight) * 0.5f - SlotGap, width + 40f, SlotHeight));
            s.Find(ReceiptLabels).Sized(fontSize);
            s.Find(ReceiptValues).Sized(fontSize);
            s.Find(ReceiptFoot).Sized(fontSize);
        }

        /// <summary>Upright: the paper in the middle, the button and the footer at the bottom.</summary>
        private static void PlaceTallReceipt(UiScreen s)
        {
            PlacePaper(s, 0f, 700f, 740f, 28);
            s.Move(ReceiptContinue, UiPlace.BottomCenter(0f, 112f, 390f, ItemHeight));
            s.Move(ReceiptNavHint, UiPlace.BottomStretch(TallSide, 48f, TallFooter20)).Wrapped();
        }

        /// <summary>A phone held sideways: the paper takes the canvas's height, so the button goes beside it.</summary>
        private static void PlaceWidePhoneReceipt(UiScreen s)
        {
            PlacePaper(s, 16f, 760f, 800f, WidePhoneText);
            s.Move(ReceiptContinue, UiPlace.RightCenter(40f, 0f, 320f, WidePhoneRow)).Sized(WidePhoneRowFont);
            s.Move(ReceiptNavHint, UiPlace.BottomStretch(40f, 20f, 38f)).Sized(WidePhoneText);
        }

        /// <summary>A phone held upright: a paper almost as wide as the canvas, over a fingertip's button.</summary>
        private static void PlaceTallPhoneReceipt(UiScreen s)
        {
            PlacePaper(s, 60f, 820f, 810f, TallPhoneText);
            s.Move(ReceiptContinue, UiPlace.BottomCenter(0f, 100f, 520f, TallPhoneRow)).Sized(TallPhoneRowFont);
            s.Move(ReceiptNavHint, UiPlace.BottomStretch(TallSide, 20f, 72f)).Sized(TallPhoneText);
        }

        /// <summary>The landscape credits (UiFormat.Wide).</summary>
        public static UiScreen BuildCredits()
        {
            return BuildCredits(UiFormat.Wide);
        }

        public static UiScreen BuildCredits(UiFormat format)
        {
            return BuildCredits(format, false);
        }

        /// <summary>The page for a screen of this shape, in its phone version when phone is true.</summary>
        public static UiScreen BuildCredits(UiFormat format, bool phone)
        {
            UiScreen s = WideCredits();
            if (format == UiFormat.Tall)
            {
                PlaceTallCredits(s);
                if (phone) PlaceTallPhoneCredits(s);
            }
            else if (phone)
            {
                PlaceWidePhoneCredits(s);
            }
            return s;
        }

        /// <summary>
        /// Four columns of text in one page, which GameFlowUI moves up the roll: they run past its
        /// ends, off the top of the screen and under the footer's strip, which is drawn after them in
        /// the backdrop's own colour. The backdrop lets nothing through, so the strip has no edge.
        /// </summary>
        private static UiScreen WideCredits()
        {
            var s = new UiScreen("Credits");

            s.Panel("creditsDim", null, UiPlace.Stretch(), UiColors.Night);
            s.Group(CreditsRoll, null, UiPlace.Stretch(0f, 111f, 0f, 0f));
            s.Group(CreditsPage, CreditsRoll, Column(1000f));
            s.Text(CreditsCentre, CreditsPage, UiPlace.Stretch(), "", 30, UiColors.Ice, UiAlign.Top, true).NoShadow();
            s.Text(CreditsLabels, CreditsPage, UiPlace.Stretch(), "", 30, UiColors.Dim, UiAlign.TopLeft).NoShadow();
            s.Text(CreditsCounts, CreditsPage, UiPlace.Span(0f, 0f, CreditsCountShare, 1f), "", 30, UiColors.White, UiAlign.TopRight).NoShadow();
            s.Text(CreditsValues, CreditsPage, UiPlace.Stretch(), "", 30, UiColors.White, UiAlign.TopRight, true).NoShadow();

            s.Panel("creditsStrip", null, UiPlace.BottomStretch(0f, 0f, 110f), UiColors.Night);
            s.Text(CreditsNavHint, "creditsStrip", UiPlace.Stretch(40f, 40f, 400f, 40f),
                "S, DOWN or stick: faster      ENTER, SPACE or (A): skip", 20, UiColors.Dim, UiAlign.Left);
            s.Button(CreditsSkip, "creditsStrip", UiPlace.RightCenter(40f, 0f, 320f, ItemHeight), CreditsSkipLabel, ItemFont, UiColors.Button, UiColors.White);
            return s;
        }

        /// <summary>A column this wide down the middle of its parent, as tall as it.</summary>
        private static UiPlace Column(float width) => Band(0f, width, 0f, 0f, 1f, 0f);

        private static void CreditsTextSize(UiScreen s, int fontSize)
        {
            s.Find(CreditsCentre).Sized(fontSize);
            s.Find(CreditsLabels).Sized(fontSize);
            s.Find(CreditsCounts).Sized(fontSize);
            s.Find(CreditsValues).Sized(fontSize);
        }

        /// <summary>Upright: the page takes the width, the button stands over the footer.</summary>
        private static void PlaceTallCredits(UiScreen s)
        {
            s.Move(CreditsRoll, UiPlace.Stretch(0f, 201f, 0f, 0f));
            s.Move(CreditsPage, Column(820f));
            s.Move("creditsStrip", UiPlace.BottomStretch(0f, 0f, 200f));
            s.Move(CreditsSkip, UiPlace.BottomCenter(0f, 112f, 390f, ItemHeight));
            s.Move(CreditsNavHint, UiPlace.BottomStretch(TallSide, 48f, TallFooter20)).Wrapped().Aligned(UiAlign.Center);
        }

        private static void PlaceWidePhoneCredits(UiScreen s)
        {
            s.Move(CreditsRoll, UiPlace.Stretch(0f, 161f, 0f, 0f));
            s.Move("creditsStrip", UiPlace.BottomStretch(0f, 0f, 160f));
            s.Move(CreditsSkip, UiPlace.RightCenter(40f, 0f, 320f, WidePhoneRow)).Sized(WidePhoneRowFont);
            s.Move(CreditsNavHint, UiPlace.Stretch(40f, 60f, 400f, 60f)).Sized(WidePhoneText);
            CreditsTextSize(s, WidePhoneText + 2);
        }

        private static void PlaceTallPhoneCredits(UiScreen s)
        {
            s.Move(CreditsRoll, UiPlace.Stretch(0f, 241f, 0f, 0f));
            s.Move("creditsStrip", UiPlace.BottomStretch(0f, 0f, 240f));
            s.Move(CreditsSkip, UiPlace.BottomCenter(0f, 100f, 520f, TallPhoneRow)).Sized(TallPhoneRowFont);
            s.Move(CreditsNavHint, UiPlace.BottomStretch(TallSide, 20f, 72f)).Sized(TallPhoneText);
            CreditsTextSize(s, TallPhoneText + 1);
        }
    }
}
