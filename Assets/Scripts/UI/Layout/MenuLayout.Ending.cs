namespace Shredsquatch.UI.Layout
{
    /// <summary>
    /// The two pages of a coffee: the till receipt, over the paused run, and the credits. Each
    /// comes in the same four versions as the other pages.
    /// </summary>
    public static partial class MenuLayout
    {
        // Receipt
        public const string ReceiptWindow = "receiptWindow";
        public const string ReceiptPaper = "receiptPaper";
        public const string ReceiptHead = "receiptHead";
        public const string ReceiptLabels = "receiptLabels";
        public const string ReceiptValues = "receiptValues";
        public const string ReceiptLeftLabels = "receiptLeftLabels";
        public const string ReceiptLeftValues = "receiptLeftValues";
        public const string ReceiptRightLabels = "receiptRightLabels";
        public const string ReceiptRightValues = "receiptRightValues";
        public const string ReceiptFoot = "receiptFoot";
        public const string ReceiptContinue = "receiptContinue";
        public const string ReceiptNavHint = "receiptNavHint";
        public static readonly string[] ReceiptItems = { ReceiptContinue };

        /// <summary>Over the first line of the receipt: the paper's margin and the shop's name.</summary>
        public const float ReceiptTop = 64f;

        /// <summary>Under its last line.</summary>
        public const float ReceiptBottom = 18f;

        /// <summary>A line and the words under the lines: what the paper holds besides ReceiptText.Lines.</summary>
        public const int ReceiptFootLines = 2;

        // Between the head of a slip and the top of the screen, when the head shows; upright on a
        // phone the FPS counter is up there (FpsLayout)
        private const float SlipHeadroom = 16f;
        private const float TallPhoneSlipHeadroom = 56f;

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
        /// The paper stands on the slot of the till it comes out of, at the bottom of a window that
        /// reaches up to the top of the screen and cuts off what is outside it (GameFlowUI gives it
        /// the mask). Here the paper is as tall as fits; GameFlowUI makes it as long as what has
        /// been printed, which can be longer, and slides it. All of its texts are one size, so
        /// their lines run level.
        /// </summary>
        private static UiScreen WideReceipt()
        {
            var s = new UiScreen("Receipt");

            s.Panel("receiptDim", null, UiPlace.Stretch(), UiColors.ScreenDim);
            s.Group(ReceiptWindow, null, UiPlace.Stretch());
            s.Panel(ReceiptPaper, ReceiptWindow, Standing(SlipHeadroom), UiColors.Paper);
            s.Text(ReceiptHead, ReceiptPaper, UiPlace.TopStretch(24f, 16f, 40f), "", 32, UiColors.Ink, UiAlign.Center, true).NoShadow();
            foreach (string labels in new[] { ReceiptLabels, ReceiptLeftLabels, ReceiptRightLabels })
            {
                s.Text(labels, ReceiptPaper, UiPlace.Stretch(), "", 26, UiColors.Ink, UiAlign.TopLeft).NoShadow();
            }
            foreach (string values in new[] { ReceiptValues, ReceiptLeftValues, ReceiptRightValues })
            {
                s.Text(values, ReceiptPaper, UiPlace.Stretch(), "", 26, UiColors.Ink, UiAlign.TopRight, true).NoShadow();
            }
            s.Text(ReceiptFoot, ReceiptPaper, UiPlace.Stretch(), "", 26, UiColors.Ink, UiAlign.Top).NoShadow();
            s.Panel("receiptSlot", null, UiPlace.Stretch(), UiColors.PaperEdge);
            PlaceSlip(s, 82f, new Slip { Width = 800f, Single = 584f, Side = 28f, Gap = 56f, Headroom = SlipHeadroom, FontSize = 26 });

            s.Button(ReceiptContinue, null, UiPlace.RightCenter(40f, 0f, 320f, ItemHeight), "CONTINUE", ItemFont, UiColors.Button, UiColors.White);
            s.Text(ReceiptNavHint, null, UiPlace.BottomStretch(40f, 44f, 30f),
                "UP, DOWN or wheel: read a long slip      ENTER, SPACE or (A): continue", 20, UiColors.Dim, UiAlign.Center);
            return s;
        }

        /// <summary>A slip's measures, across: the paper, the lines in one column, and the two columns of counts.</summary>
        private struct Slip
        {
            public float Width;
            public float Single;    // the one column, in the middle of the paper
            public float Side;      // from the paper's edge to a column of counts
            public float Gap;       // between the two columns
            public float Headroom;
            public int FontSize;
        }

        /// <summary>The till's slot this high over the bottom of the screen, the paper on it and its window from there up.</summary>
        private static void PlaceSlip(UiScreen s, float slotY, Slip slip)
        {
            s.Move("receiptSlot", UiPlace.BottomCenter(0f, slotY, slip.Width + 20f, SlotHeight));
            s.Move(ReceiptWindow, Band(0f, slip.Width, 0f, slotY + SlotHeight + SlotGap, 1f, 0f));
            s.Move(ReceiptPaper, Standing(slip.Headroom));

            float single = (slip.Width - slip.Single) * 0.5f;
            float half = (slip.Width + slip.Gap) * 0.5f;
            PlaceLines(s, ReceiptLabels, single, single, slip.FontSize);
            PlaceLines(s, ReceiptValues, single, single, slip.FontSize);
            PlaceLines(s, ReceiptLeftLabels, slip.Side, half, slip.FontSize);
            PlaceLines(s, ReceiptLeftValues, slip.Side, half, slip.FontSize);
            PlaceLines(s, ReceiptRightLabels, half, slip.Side, slip.FontSize);
            PlaceLines(s, ReceiptRightValues, half, slip.Side, slip.FontSize);
            PlaceLines(s, ReceiptFoot, single, single, slip.FontSize);
        }

        private static void PlaceLines(UiScreen s, string id, float left, float right, int fontSize)
        {
            s.Move(id, UiPlace.Stretch(left, ReceiptBottom, right, ReceiptTop)).Sized(fontSize);
        }

        /// <summary>The paper in its window: held at its foot, on the window's own, and as tall as shows its head.</summary>
        private static UiPlace Standing(float headroom)
        {
            UiPlace place = UiPlace.Stretch(0f, 0f, 0f, headroom);
            place.PivotY = 0f;
            place.Y = 0f;
            return place;
        }

        /// <summary>Upright: the button and the footer under the till.</summary>
        private static void PlaceTallReceipt(UiScreen s)
        {
            PlaceSlip(s, 190f, new Slip { Width = 848f, Single = 644f, Side = 28f, Gap = 46f, Headroom = SlipHeadroom, FontSize = 28 });
            s.Move(ReceiptContinue, UiPlace.BottomCenter(0f, 112f, 390f, ItemHeight));
            s.Move(ReceiptNavHint, UiPlace.BottomStretch(TallSide, 48f, TallFooter20)).Wrapped();
        }

        /// <summary>A phone held sideways: the slip takes the canvas's height over the footer, the button stands beside it.</summary>
        private static void PlaceWidePhoneReceipt(UiScreen s)
        {
            PlaceSlip(s, 54f, new Slip { Width = 910f, Single = 704f, Side = 28f, Gap = 50f, Headroom = SlipHeadroom, FontSize = WidePhoneText });
            s.Move(ReceiptContinue, UiPlace.RightCenter(40f, 0f, 280f, WidePhoneRow)).Sized(WidePhoneRowFont);
            s.Move(ReceiptNavHint, UiPlace.BottomStretch(40f, 10f, 38f)).Sized(WidePhoneText);
        }

        /// <summary>A phone held upright: a slip almost as wide as the canvas, over a fingertip's button.</summary>
        private static void PlaceTallPhoneReceipt(UiScreen s)
        {
            PlaceSlip(s, 236f, new Slip { Width = 880f, Single = 764f, Side = 20f, Gap = 32f, Headroom = TallPhoneSlipHeadroom, FontSize = TallPhoneText });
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
