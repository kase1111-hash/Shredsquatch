using System;

namespace Shredsquatch.UI.Layout
{
    /// <summary>
    /// The MOUNTAIN GUIDE: a page with a button for each of its words, and a card for the word that was
    /// picked. Both are reached from the title and from pause, by GUIDE beside MY GEAR and SETTINGS, and come
    /// in the four versions every page has. The words are GlossaryText's.
    /// </summary>
    public static partial class MenuLayout
    {
        public const string TitleGuide = "titleGuide";
        public const string PauseGuide = "pauseGuide";
        public const string GuideLabel = "GUIDE";

        public const string GlossaryTitle = "glossaryTitle";
        public const string GlossaryNavHint = "glossaryNavHint";
        public const string GlossaryBack = "glossaryBack";
        private const string GlossaryMenu = "glossaryMenu";

        /// <summary>The words' buttons in the order of GlossaryText.Cards, then BACK.</summary>
        public static readonly string[] GlossaryItems = WordItems();

        public const string CardTitle = "cardTitle";
        public const string CardPicturePanel = "cardPicturePanel";
        public const string CardPicture = "cardPicture";
        public const string CardPanel = "cardPanel";
        public const string CardSay = "cardSay";
        public const string CardWhat = "cardWhat";
        public const string CardMeetHead = "cardMeetHead";
        public const string CardMeet = "cardMeet";
        public const string CardCareHead = "cardCareHead";
        public const string CardCare = "cardCare";
        public const string CardNavHint = "cardNavHint";
        public const string CardPrevious = "cardPrevious";
        public const string CardAll = "cardAll";
        public const string CardNext = "cardNext";
        private const string CardMenu = "cardMenu";
        public static readonly string[] CardItems = { CardPrevious, CardAll, CardNext };

        // GEAR, SETTINGS and GUIDE in the row the first two had, each as wide as its word needs
        private const float SettingsFrom = 0.345f, GuideFrom = 0.72f;

        private const float GlossaryGap = ItemPitch - ItemHeight;

        // Inside the card's panel
        private const float CardPad = 22f;
        private const float PictureRim = 6f;
        private const float PictureWidth = 800f + 2f * PictureRim, PictureHeight = 450f + 2f * PictureRim;     // 16:9 inside the rim

        /// <summary>The words' id: one button each.</summary>
        public static string WordItem(int index) => "word" + index;

        /// <summary>How many words lie side by side.</summary>
        public static int GlossaryColumns(UiFormat format) => format == UiFormat.Tall ? 2 : 4;

        private static string[] WordItems()
        {
            var items = new string[GlossaryText.Cards.Length + 1];
            for (int i = 0; i < GlossaryText.Cards.Length; i++) items[i] = WordItem(i);
            items[GlossaryText.Cards.Length] = GlossaryBack;
            return items;
        }

        /// <summary>The row MY GEAR | SETTINGS | GUIDE: three parts of the row that place spans.</summary>
        private static void PlaceThree(UiScreen s, string[] row, UiPlace place, float gap, int fontSize)
        {
            Part(s.Move(row[0], place).Sized(fontSize), 0f, SettingsFrom, gap);
            Part(s.Move(row[1], place).Sized(fontSize), SettingsFrom, GuideFrom, gap);
            Part(s.Move(row[2], place).Sized(fontSize), GuideFrom, 1f, gap);
        }

        #region The words

        /// <summary>The landscape page of words (UiFormat.Wide).</summary>
        public static UiScreen BuildGlossary() => BuildGlossary(UiFormat.Wide);

        public static UiScreen BuildGlossary(UiFormat format) => BuildGlossary(format, false);

        /// <summary>The page for a screen of this shape, in its phone version when phone is true.</summary>
        public static UiScreen BuildGlossary(UiFormat format, bool phone)
        {
            var s = new UiScreen("Glossary");
            s.Panel("glossaryDim", null, UiPlace.Stretch(), UiColors.ScreenDark);
            s.Text(GlossaryTitle, null, UiPlace.TopCenter(0f, SettingsTitleInset, 1200f, 104f), GlossaryText.PageTitle, 88, UiColors.White, UiAlign.Center, true);
            s.Group(GlossaryMenu, null, UiPlace.Stretch());
            foreach (GlossaryCard card in GlossaryText.Cards)
            {
                s.Button(WordItem((int)card.Term), GlossaryMenu, UiPlace.Stretch(), card.Name, 28, UiColors.Button, UiColors.White);
            }
            s.Button(GlossaryBack, GlossaryMenu, UiPlace.Stretch(), "BACK", ItemFont, UiColors.Button, UiColors.White);
            s.Text(GlossaryNavHint, null, UiPlace.BottomStretch(40f, 60f, 30f),
                "W/A/S/D or stick: choose      ENTER, SPACE or (A): open      ESC or (B): back", 20, UiColors.Dim, UiAlign.Center);

            int columns = GlossaryColumns(format);
            int rows = (GlossaryText.Cards.Length + columns - 1) / columns + 1;     // and BACK's
            float height = (rows - 1) * ItemPitch + ItemHeight;
            if (format == UiFormat.Tall)
            {
                if (phone)
                {
                    s.Move(GlossaryTitle, UiPlace.TopCenter(0f, 10f, 540f, 60f)).Sized(48);
                    s.Move(GlossaryMenu, Band(0f, 852f, 0f, 90f, 1f, -78f));
                    PlaceWords(s, columns, rows, i => ShareRow(i, rows), TallPhoneGap, 34, TallPhoneBackFont);
                    s.Move(GlossaryNavHint, UiPlace.BottomStretch(TallSide, 10f, 72f)).Sized(TallPhoneText).Wrapped();
                    return s;
                }
                s.Move(GlossaryTitle, UiPlace.TopCenter(0f, SettingsTitleInset, 820f, 104f)).Sized(72);
                s.Move(GlossaryMenu, UiPlace.Center(0f, -38f, 834f, height));
                PlaceWords(s, columns, rows, i => UiPlace.TopStretch(0f, i * ItemPitch, ItemHeight), GlossaryGap, 30, ItemFont);
                s.Move(GlossaryNavHint, UiPlace.BottomStretch(TallSide, 40f, TallFooter20)).Wrapped();
                return s;
            }
            if (phone)
            {
                const float Gap = 12.5f;
                s.Move(GlossaryTitle, UiPlace.TopCenter(0f, 12f, 1200f, 72f)).Sized(60);
                s.Move(GlossaryMenu, Band(0f, 1540f, 0f, 66f, 1f, -90f));
                PlaceWords(s, columns, rows, i => ShareRow(i, rows, Gap), Gap, 32, WidePhoneRowFont);
                s.Move(GlossaryNavHint, UiPlace.BottomStretch(40f, 22f, 38f)).Sized(WidePhoneText);
                return s;
            }
            s.Move(GlossaryMenu, UiPlace.Center(0f, -36f, 1362f, height));
            PlaceWords(s, columns, rows, i => UiPlace.TopStretch(0f, i * ItemPitch, ItemHeight), GlossaryGap, 28, ItemFont);
            return s;
        }

        /// <summary>The words along the rows, first to last, and BACK across the last row.</summary>
        private static void PlaceWords(UiScreen s, int columns, int rows, Func<int, UiPlace> row, float gap, int fontSize, int backFont)
        {
            for (int i = 0; i < GlossaryText.Cards.Length; i++)
            {
                UiNode word = s.Move(WordItem(i), row(i / columns)).Sized(fontSize);
                int column = i % columns;

                // Equal widths, gap apart (Part would leave the outer ones wider)
                float share = gap * (columns - 1) / columns;
                word.AnchorMinX = column / (float)columns;
                word.AnchorMaxX = (column + 1) / (float)columns;
                word.W = -share;
                word.X = column * gap / columns - share * 0.5f;
            }
            s.Move(GlossaryBack, row(rows - 1)).Sized(backFont);
        }

        #endregion

        #region A word's card

        /// <summary>The landscape card (UiFormat.Wide).</summary>
        public static UiScreen BuildCard() => BuildCard(UiFormat.Wide);

        public static UiScreen BuildCard(UiFormat format) => BuildCard(format, false);

        /// <summary>The card for a screen of this shape, in its phone version when phone is true.</summary>
        public static UiScreen BuildCard(UiFormat format, bool phone)
        {
            var s = new UiScreen("Card");
            s.Panel("cardDim", null, UiPlace.Stretch(), UiColors.ScreenDark);
            s.Text(CardTitle, null, UiPlace.Stretch(), "", 72, UiColors.White, UiAlign.Center, true);
            s.Panel(CardPicturePanel, null, UiPlace.Stretch(), UiColors.Panel);
            s.Group(CardPicture, CardPicturePanel, UiPlace.Stretch(PictureRim, PictureRim, PictureRim, PictureRim));
            s.Panel(CardPanel, null, UiPlace.Stretch(), UiColors.Panel);
            s.Text(CardSay, CardPanel, UiPlace.Stretch(), "", 26, UiColors.Ice, UiAlign.Left, true);
            s.Text(CardWhat, CardPanel, UiPlace.Stretch(), "", 28, UiColors.White, UiAlign.Left).Wrapped();
            s.Text(CardMeetHead, CardPanel, UiPlace.Stretch(), GlossaryText.MeetHead, 24, UiColors.Gold, UiAlign.Left, true);
            s.Text(CardMeet, CardPanel, UiPlace.Stretch(), "", 26, UiColors.White, UiAlign.Left).Wrapped();
            s.Text(CardCareHead, CardPanel, UiPlace.Stretch(), GlossaryText.CareHead, 24, UiColors.Gold, UiAlign.Left, true);
            s.Text(CardCare, CardPanel, UiPlace.Stretch(), "", 26, UiColors.White, UiAlign.Left).Wrapped();
            s.Group(CardMenu, null, UiPlace.Stretch());
            s.Button(CardPrevious, CardMenu, UiPlace.Stretch(), "PREVIOUS", ItemFont, UiColors.Button, UiColors.White);
            s.Button(CardAll, CardMenu, UiPlace.Stretch(), "ALL WORDS", ItemFont, UiColors.Button, UiColors.White);
            s.Button(CardNext, CardMenu, UiPlace.Stretch(), "NEXT", ItemFont, UiColors.Button, UiColors.White);
            s.Text(CardNavHint, null, UiPlace.BottomStretch(40f, 60f, 30f),
                "A/D or stick: next word      ENTER, SPACE or (A): select      ESC or (B): all words", 20, UiColors.Dim, UiAlign.Center);

            if (format == UiFormat.Tall && phone)
            {
                // One block, 1060 high, between the name and the footer: 1290 is the least a canvas has
                s.Move(CardTitle, UiPlace.TopCenter(0f, 10f, 540f, 60f)).Sized(48);
                s.Move(CardPicturePanel, UiPlace.Center(0f, 304f, PictureWidth, PictureHeight));
                s.Move(CardPanel, UiPlace.Center(0f, -163f, PictureWidth, 452f));
                PlaceCardTexts(s, 14f, 31, 31, 4, 2, 6f);
                s.Move(CardMenu, UiPlace.Center(0f, -463f, PictureWidth, TallPhoneRow));
                PlaceCardButtons(s, TallPhoneGap, TallPhoneBackFont);
                s.Move(CardNavHint, UiPlace.BottomStretch(TallSide, 10f, 72f)).Sized(TallPhoneText).Wrapped();
            }
            else if (format == UiFormat.Tall)
            {
                s.Move(CardTitle, UiPlace.TopCenter(0f, SettingsTitleInset, 820f, 90f));
                s.Move(CardPicturePanel, UiPlace.Center(0f, 226f, PictureWidth, PictureHeight));
                s.Move(CardPanel, UiPlace.Center(0f, -231f, PictureWidth, 424f));
                PlaceCardTexts(s, 16f, 28, 24, 4, 2, 10f);
                s.Move(CardMenu, UiPlace.Center(0f, -490f, PictureWidth, ItemHeight));
                PlaceCardButtons(s, GlossaryGap, ItemFont);
                s.Move(CardNavHint, UiPlace.BottomStretch(TallSide, 40f, TallFooter20)).Wrapped();
            }
            else if (phone)
            {
                s.Move(CardTitle, UiPlace.TopCenter(0f, 12f, 1200f, 66f)).Sized(54);
                s.Move(CardPicturePanel, UiPlace.Center(-362f, 56f, PictureWidth, PictureHeight));
                s.Move(CardPanel, UiPlace.Center(415f, 56f, 720f, 562f));
                PlaceCardTexts(s, 14f, WidePhoneText, WidePhoneText, 5, 3, 8f);
                s.Move(CardMenu, UiPlace.BottomCenter(0f, 72f, 1100f, WidePhoneRow));
                PlaceCardButtons(s, 14f, WidePhoneRowFont);
                s.Move(CardNavHint, UiPlace.BottomStretch(40f, 22f, 38f)).Sized(WidePhoneText);
            }
            else
            {
                s.Move(CardTitle, UiPlace.TopCenter(0f, SettingsTitleInset, 1200f, 90f));
                s.Move(CardPicturePanel, UiPlace.Center(-362f, 34f, PictureWidth, PictureHeight));
                s.Move(CardPanel, UiPlace.Center(415f, 34f, 720f, PictureHeight));
                PlaceCardTexts(s, 18f, 26, 24, 5, 2, 14f);
                s.Move(CardMenu, UiPlace.Center(0f, -256f, 860f, ItemHeight));
                PlaceCardButtons(s, GlossaryGap, ItemFont);
            }
            return s;
        }

        /// <summary>
        /// The panel's texts from its top, each as tall as the most lines its words can take: how it is said, what it
        /// is, where to meet it and what to mind.
        /// </summary>
        private static void PlaceCardTexts(UiScreen s, float top, int fontSize, int headFont, int whatLines, int otherLines, float gap)
        {
            float y = top;
            void Next(string id, int size, int lines, float after)
            {
                float height = lines * LineOf(size);
                s.Move(id, UiPlace.TopStretch(CardPad, y, height)).Sized(size);
                y += height + after;
            }
            Next(CardSay, fontSize, 1, gap * 0.5f);
            Next(CardWhat, fontSize, whatLines, gap);
            Next(CardMeetHead, headFont, 1, 0f);
            Next(CardMeet, fontSize, otherLines, gap);
            Next(CardCareHead, headFont, 1, 0f);
            Next(CardCare, fontSize, otherLines, 0f);
        }

        // A line of the built-in font is 1.15 of its size, and a box needs a unit to spare
        private static float LineOf(int fontSize) => (float)Math.Ceiling(fontSize * 1.16);

        private static void PlaceCardButtons(UiScreen s, float gap, int fontSize)
        {
            const float Third = 1f / 3f;
            UiPlace row = UiPlace.Stretch();
            Part(s.Move(CardPrevious, row).Sized(fontSize), 0f, Third, gap);
            Part(s.Move(CardAll, row).Sized(fontSize), Third, 2f * Third, gap);
            Part(s.Move(CardNext, row).Sized(fontSize), 2f * Third, 1f, gap);
        }

        #endregion
    }
}
