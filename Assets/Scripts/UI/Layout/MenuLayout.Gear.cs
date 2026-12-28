namespace Shredsquatch.UI.Layout
{
    /// <summary>
    /// The pages of the rider's gear: MY GEAR (both faces of the board), and what opens from it: HAT, HAIR (and the skin tone),
    /// GOGGLES, GLOVES, CLOTHES and BOOTS (with the bindings and the straps), a colour page that every piece
    /// shares, and a page that fits the player's own picture on the board. They come in the same four versions as the
    /// other menus. The colour and the picture page have a square tool between the rows and the
    /// rider: the wheel, or the picture under the board's outline.
    /// </summary>
    public static partial class MenuLayout
    {
        #region Names

        /// <summary>The buttons to the gear on the title and the pause page, in the left half of SETTINGS' row.</summary>
        public const string TitleGear = "titleGear";
        public const string PauseGear = "pauseGear";

        // MY GEAR
        public const string GearTop = "gearTop";
        public const string GearBase = "gearBase";
        public const string GearTopPicture = "gearTopPicture";
        public const string GearBasePicture = "gearBasePicture";
        public const string GearHat = "gearHat";
        public const string GearHair = "gearHair";
        public const string GearGoggles = "gearGoggles";
        public const string GearGloves = "gearGloves";
        public const string GearClothes = "gearClothes";
        public const string GearBoots = "gearBoots";
        public const string GearReset = "gearReset";
        public const string GearBack = "gearBack";
        public const string GearTitle = "gearTitle";
        public const string GearHint = "gearHint";
        public const string GearNavHint = "gearNavHint";
        public const string GearPreview = "gearPreview";
        public const string GearCaption = "gearCaption";
        public static readonly string[] GearItems =
        {
            GearTop, GearBase, GearTopPicture, GearBasePicture, GearHat, GearHair, GearGoggles, GearGloves,
            GearClothes, GearBoots, GearReset, GearBack
        };

        // HAT
        public const string HatStyle = "hatStyle";
        public const string HatColours = "hatColours";
        public const string HatMain = "hatMain";
        public const string HatTrim = "hatTrim";
        public const string HatBack = "hatBack";
        public const string HatTitle = "hatTitle";
        public const string HatHint = "hatHint";
        public const string HatNavHint = "hatNavHint";
        public const string HatPreview = "hatPreview";
        public const string HatCaption = "hatCaption";
        public static readonly string[] HatItems = { HatStyle, HatColours, HatMain, HatTrim, HatBack };

        // HAIR, and the skin tone
        public const string HairStyle = "hairStyle";
        public const string HairMain = "hairMain";
        public const string HairSkin = "hairSkin";
        public const string HairBack = "hairBack";
        public const string HairTitle = "hairTitle";
        public const string HairHint = "hairHint";
        public const string HairNavHint = "hairNavHint";
        public const string HairPreview = "hairPreview";
        public const string HairCaption = "hairCaption";
        public static readonly string[] HairItems = { HairStyle, HairMain, HairSkin, HairBack };

        // GOGGLES
        public const string GoggleStyle = "goggleStyle";
        public const string GoggleFrame = "goggleFrame";
        public const string GoggleLens = "goggleLens";
        public const string GoggleBack = "goggleBack";
        public const string GoggleTitle = "goggleTitle";
        public const string GoggleHint = "goggleHint";
        public const string GoggleNavHint = "goggleNavHint";
        public const string GogglePreview = "gogglePreview";
        public const string GoggleCaption = "goggleCaption";
        public static readonly string[] GoggleItems = { GoggleStyle, GoggleFrame, GoggleLens, GoggleBack };

        // GLOVES
        public const string GloveStyle = "gloveStyle";
        public const string GloveMain = "gloveMain";
        public const string GloveTrim = "gloveTrim";
        public const string GloveBack = "gloveBack";
        public const string GloveTitle = "gloveTitle";
        public const string GloveHint = "gloveHint";
        public const string GloveNavHint = "gloveNavHint";
        public const string GlovePreview = "glovePreview";
        public const string GloveCaption = "gloveCaption";
        public static readonly string[] GloveItems = { GloveStyle, GloveMain, GloveTrim, GloveBack };

        // BOOTS
        public const string BootsMain = "bootsMain";
        public const string BootsBindings = "bootsBindings";
        public const string BootsStraps = "bootsStraps";
        public const string BootsBack = "bootsBack";
        public const string BootsTitle = "bootsTitle";
        public const string BootsHint = "bootsHint";
        public const string BootsNavHint = "bootsNavHint";
        public const string BootsPreview = "bootsPreview";
        public const string BootsCaption = "bootsCaption";
        public static readonly string[] BootsItems = { BootsMain, BootsBindings, BootsStraps, BootsBack };

        // CLOTHES
        public const string ClothesJacket = "clothesJacket";
        public const string ClothesJacketMain = "clothesJacketMain";
        public const string ClothesJacketTrim = "clothesJacketTrim";
        public const string ClothesPants = "clothesPants";
        public const string ClothesPantsMain = "clothesPantsMain";
        public const string ClothesPantsTrim = "clothesPantsTrim";
        public const string ClothesBack = "clothesBack";
        public const string ClothesTitle = "clothesTitle";
        public const string ClothesHint = "clothesHint";
        public const string ClothesNavHint = "clothesNavHint";
        public const string ClothesPreview = "clothesPreview";
        public const string ClothesCaption = "clothesCaption";
        public static readonly string[] ClothesItems =
        {
            ClothesJacket, ClothesJacketMain, ClothesJacketTrim, ClothesPants, ClothesPantsMain, ClothesPantsTrim, ClothesBack
        };

        // The colour of one piece
        public const string TintHue = "tintHue";
        public const string TintStrength = "tintStrength";
        public const string TintBright = "tintBright";
        public const string TintOriginal = "tintOriginal";
        public const string TintBack = "tintBack";
        public const string TintTitle = "tintTitle";
        public const string TintHint = "tintHint";
        public const string TintNavHint = "tintNavHint";
        public const string TintPreview = "tintPreview";

        /// <summary>The square the wheel is drawn in, the ring on it that shows the colour, and the colour within the ring.</summary>
        public const string TintWheel = "tintWheel";
        public const string TintMarker = "tintMarker";
        public const string TintMarkerFace = "tintMarkerFace";
        public static readonly string[] TintItems = { TintHue, TintStrength, TintBright, TintOriginal, TintBack };

        // The player's own picture on one face
        public const string PicPick = "picPick";
        public const string PicFolder = "picFolder";
        public const string PicZoom = "picZoom";
        public const string PicAcross = "picAcross";
        public const string PicAlong = "picAlong";
        public const string PicTurn = "picTurn";
        public const string PicFlip = "picFlip";
        public const string PicUse = "picUse";
        public const string PicCancel = "picCancel";
        public const string PicTitle = "picTitle";
        public const string PicHint = "picHint";
        public const string PicNavHint = "picNavHint";
        public const string PicPreview = "picPreview";

        /// <summary>The square the picture is fitted in, and what it says while there is none.</summary>
        public const string PicStage = "picStage";
        public const string PicEmpty = "picEmpty";
        public static readonly string[] PictureItems =
        {
            PicPick, PicFolder, PicZoom, PicAcross, PicAlong, PicTurn, PicFlip, PicUse, PicCancel
        };

        /// <summary>Suffix of the colour chip at the right of a row that has a colour, and of its face.</summary>
        public const string ChipSuffix = "Chip";
        public const string FaceSuffix = "Face";

        /// <summary>
        /// Suffixes of a colour bar's strip of colours, and of the mark on it: the mark slides within the
        /// bar's own width, so its middle never quite reaches the ends.
        /// </summary>
        public const string StripSuffix = "Strip";
        public const string MarkSuffix = "Mark";
        public const float MarkWidth = 14f;

        #endregion

        #region Sizes

        // The rows as they lie: two names in a row are its two halves
        private static readonly string[][] TitleRows = { new[] { TitlePlay, TitleDifficulty }, new[] { TitleMode }, new[] { TitleGear, TitleSettings, TitleGuide }, new[] { TitleRide, TitleQuit } };
        private static readonly string[][] PauseRows = { new[] { PauseResume }, new[] { PauseRestart }, new[] { PauseGear, PauseSettings, PauseGuide }, new[] { PauseEnd } };
        private static readonly string[][] GearRows =
        {
            new[] { GearTop }, new[] { GearBase }, new[] { GearTopPicture, GearBasePicture }, new[] { GearHat, GearHair },
            new[] { GearGoggles, GearGloves }, new[] { GearClothes, GearBoots }, new[] { GearReset, GearBack }
        };
        private static readonly string[][] HatRows = { new[] { HatStyle }, new[] { HatColours }, new[] { HatMain }, new[] { HatTrim }, new[] { HatBack } };
        private static readonly string[][] HairRows = { new[] { HairStyle }, new[] { HairMain }, new[] { HairSkin }, new[] { HairBack } };
        private static readonly string[][] GoggleRows = { new[] { GoggleStyle }, new[] { GoggleFrame }, new[] { GoggleLens }, new[] { GoggleBack } };
        private static readonly string[][] GloveRows = { new[] { GloveStyle }, new[] { GloveMain }, new[] { GloveTrim }, new[] { GloveBack } };
        private static readonly string[][] BootsRows = { new[] { BootsMain }, new[] { BootsBindings }, new[] { BootsStraps }, new[] { BootsBack } };
        private static readonly string[] JacketRows = { ClothesJacket, ClothesJacketMain, ClothesJacketTrim };
        private static readonly string[] PantsRows = { ClothesPants, ClothesPantsMain, ClothesPantsTrim };
        private static readonly string[][] ClothesRows =
        {
            new[] { ClothesJacket }, new[] { ClothesJacketMain }, new[] { ClothesJacketTrim },
            new[] { ClothesPants }, new[] { ClothesPantsMain }, new[] { ClothesPantsTrim }, new[] { ClothesBack }
        };
        private static readonly string[][] TintRows = { new[] { TintHue }, new[] { TintStrength }, new[] { TintBright }, new[] { TintOriginal, TintBack } };
        private static readonly string[][] PictureRows =
        {
            new[] { PicPick }, new[] { PicFolder }, new[] { PicZoom }, new[] { PicAcross }, new[] { PicAlong }, new[] { PicTurn, PicFlip }, new[] { PicUse, PicCancel }
        };

        // A phone has less height: the folder, which no phone has, and the two ways to push share rows
        private static readonly string[][] WidePhonePictureRows =
        {
            new[] { PicPick, PicFolder }, new[] { PicZoom }, new[] { PicAcross, PicAlong }, new[] { PicTurn, PicFlip }, new[] { PicUse, PicCancel }
        };
        private static readonly string[][] TallPhonePictureRows =
        {
            new[] { PicPick, PicFolder }, new[] { PicZoom }, new[] { PicAcross }, new[] { PicAlong }, new[] { PicTurn, PicFlip }, new[] { PicUse, PicCancel }
        };

        private static readonly string[] ValueRows =
        {
            GearTop, GearBase, HatStyle, HatColours, HairStyle, GoggleStyle, GloveStyle, ClothesJacket, ClothesPants, PicPick, RideWhat
        };
        private static readonly string[] ChipRows = 
        {
            BootsMain, BootsBindings, BootsStraps, HatMain, HatTrim, HairMain, HairSkin, GoggleFrame, GoggleLens, GloveMain, GloveTrim, ClothesJacketMain, ClothesJacketTrim, ClothesPantsMain, ClothesPantsTrim,
            RideFrame, RideSkis, RideSeat
        };
        private static readonly string[] TintBars = { TintHue, TintStrength, TintBright };
        private static readonly string[] PictureBars = { PicZoom, PicAcross, PicAlong };

        // What parts the jacket's rows, the pants' and BACK, over the gap every row has
        private const float ClothesGap = 14f;

        // Round a picture or the wheel inside its panel
        private const float ToolPad = 14f;

        private const float RowGap = SettingPitch - SettingHeight;

        // MY GEAR's seven rows, and the rider's panel beside them, which the other pages have as well
        private const float GearRowPitch = 74f;
        private const float GearRowHeight = 60f;
        private const float GearRowsHeight = 6f * GearRowPitch + GearRowHeight;
        private const float ClothesRowsHeight = 6f * SettingPitch + SettingHeight + 2f * ClothesGap;
        private const float TintRowsHeight = 3f * ItemPitch + ItemHeight;
        private const float PictureRowsHeight = 6f * SettingPitch + SettingHeight;

        // Landscape: the rows, the square tool and the rider side by side, 28 apart, centred on the screen
        private const float ToolGap = 28f;
        private const float ToolRowsWidth = 560f;
        private const float ToolSize = 440f;
        private const float ToolRowsX = -(ToolSize + ToolGap + PreviewWidth + ToolGap) * 0.5f;
        private const float ToolX = (ToolRowsWidth - PreviewWidth) * 0.5f;
        private const float ToolPreviewX = (ToolRowsWidth + ToolGap + ToolSize + ToolGap) * 0.5f;

        // A phone held sideways: the same three, over a canvas that can be as narrow as 1610
        private const float WidePhoneFourRows = 3f * WidePhonePitch + WidePhoneRow;
        private const float WidePhoneFiveRows = 4f * WidePhonePitch + WidePhoneRow;
        private const float WidePhoneToolRows = 640f;
        private const float WidePhoneTool = 516f;
        private const float WidePhonePreview = 386f;
        private const float WidePhoneToolGap = 22f;
        private const float WidePhoneY = 12f;

        // Upright: the rider at the left of a panel as wide as the rows, or beside the tool's square
        private const float TallWidth = 852f;
        private const float TallTool = 468f;
        private const float TallToolPreview = 372f;
        private const float TallToolX = (TallWidth - TallTool) * 0.5f;
        private const float TallToolPreviewX = -(TallWidth - TallToolPreview) * 0.5f;
        private const float TallPhoneTop = 72f;
        private const float TallPhonePanel = 460f;

        #endregion

        #region MY GEAR

        /// <summary>The landscape gear page (UiFormat.Wide).</summary>
        public static UiScreen BuildGear() => BuildGear(UiFormat.Wide);

        public static UiScreen BuildGear(UiFormat format) => BuildGear(format, false);

        /// <summary>The page for a screen of this shape, in its phone version when phone is true.</summary>
        public static UiScreen BuildGear(UiFormat format, bool phone)
        {
            var s = new UiScreen("Gear");
            GearPage(s, "gear", GearTitle, "MY GEAR", GearHint, GearNavHint);
            s.Group("gearMenu", null, UiPlace.Center(SettingsRowsX, SettingsCentreY, SettingsRowsWidth, GearRowsHeight));
            ChoiceRow(s, "gearMenu", GearTop, "BOARD TOP");
            ChoiceRow(s, "gearMenu", GearBase, "BOARD BASE");
            PlainRow(s, "gearMenu", GearTopPicture, "TOP PICTURE");
            PlainRow(s, "gearMenu", GearBasePicture, "BASE PICTURE");
            PlainRow(s, "gearMenu", GearHat, "HAT");
            PlainRow(s, "gearMenu", GearHair, HairAndSkin);
            PlainRow(s, "gearMenu", GearGoggles, "GOGGLES");
            PlainRow(s, "gearMenu", GearGloves, "GLOVES");
            PlainRow(s, "gearMenu", GearClothes, "CLOTHES");
            PlainRow(s, "gearMenu", GearBoots, "BOOTS");
            PlainRow(s, "gearMenu", GearReset, "RESET");
            PlainRow(s, "gearMenu", GearBack, "BACK");
            PlaceRows(s, GearRows, GearRowPitch, GearRowHeight, 28);
            BackSize(s, ItemFont, GearBack);
            RiderPanel(s, "gearPreviewPanel", GearPreview, GearCaption);

            UiPlace panel = UiPlace.Center(PreviewX, SettingsCentreY, PreviewWidth, GearRowsHeight);
            if (format == UiFormat.Tall) PlaceTallGear(s, phone);
            else if (phone) PlaceWidePhoneGear(s);
            else PlaceWideRider(s, "gear", panel, SettingsCentreY - GearRowsHeight * 0.5f - 30f);
            return s;
        }

        /// <summary>
        /// A phone held sideways: two columns of three rows beside the rider, the board at the left and what he
        /// wears at the right, over RESET and BACK.
        /// </summary>
        private static void PlaceWidePhoneGear(UiScreen s)
        {
            const float Left = 590f, Right = 530f, Between = 24f;
            const float Half = Left + Between + Right;
            s.Move("gearMenu", UiPlace.Center(-207f, WidePhoneY, Half, WidePhoneFourRows));
            for (int i = 0; i < 3; i++)
            {
                PlaceRow(s, GearRows[i], UiPlace.TopLeft(0f, i * WidePhonePitch, Left, WidePhoneRow), WidePhonePitch - WidePhoneRow, WidePhoneSettingFont);
                PlaceRow(s, GearRows[3 + i], UiPlace.TopRight(0f, i * WidePhonePitch, Right, WidePhoneRow), WidePhonePitch - WidePhoneRow, WidePhoneSettingFont);
            }
            PlaceRow(s, GearRows[6], UiPlace.TopStretch(0f, 3f * WidePhonePitch, WidePhoneRow), Between, WidePhoneSettingFont);
            s.Find(GearHair).Sized(WidePhoneText);      // the longest of the half rows at the right
            BackSize(s, WidePhoneRowFont, GearBack);
            PhoneRowInsides(s, WidePhoneSettingFont);
            PlaceWidePhoneRider(s, "gear", 586f, WidePhoneFourRows);
        }

        /// <summary>Upright: the rider with its caption beside it, over the seven rows.</summary>
        private static void PlaceTallGear(UiScreen s, bool phone)
        {
            if (!phone)
            {
                PlaceTallRider(s, "gear", GearRowsHeight);
                return;
            }

            // The rows share the height between the rider's panel and the hint, as the settings' do
            s.Move("gearMenu", Band(0f, TallWidth, 0f, 170f, 1f, -(TallPhoneTop + TallPhonePanel + 10f)));
            ShareRows(s, GearRows, TallPhoneSettingFont);
            BackSize(s, TallPhoneBackFont, GearBack);
            PhoneRowInsides(s, TallPhoneSettingFont);
            PlaceTallPhoneRider(s, "gear");
        }

        #endregion

        #region HAT

        /// <summary>The landscape hat page (UiFormat.Wide).</summary>
        public static UiScreen BuildHat() => BuildHat(UiFormat.Wide);

        public static UiScreen BuildHat(UiFormat format) => BuildHat(format, false);

        /// <summary>The page for a screen of this shape, in its phone version when phone is true.</summary>
        public static UiScreen BuildHat(UiFormat format, bool phone)
        {
            var s = new UiScreen("Hat");
            GearPage(s, "hat", HatTitle, "HAT", HatHint, HatNavHint);
            s.Group("hatMenu", null, UiPlace.Center(SettingsRowsX, SettingsCentreY, SettingsRowsWidth, ItemRowsHeight(HatRows)));
            ChoiceRow(s, "hatMenu", HatStyle, "STYLE");
            ChoiceRow(s, "hatMenu", HatColours, "COLOURS");
            ColourRow(s, "hatMenu", HatMain, "MAIN COLOUR");
            ColourRow(s, "hatMenu", HatTrim, "TRIM COLOUR");
            PlainRow(s, "hatMenu", HatBack, "BACK");
            RiderPanel(s, "hatPreviewPanel", HatPreview, HatCaption);

            PlaceFewRows(s, "hat", HatRows, HatBack, HatHint, format, phone);
            return s;
        }

        /// <summary>
        /// A page of three, four or five rows, BACK the last, beside the rider: the hat's, the ride's, the
        /// hair's and so on. Expects the parts named as GearPage and RiderPanel name them from the prefix.
        /// </summary>
        private static void PlaceFewRows(UiScreen s, string prefix, string[][] rows, string back, string hint, UiFormat format, bool phone)
        {
            PlaceRows(s, rows, ItemPitch, ItemHeight, 30);
            BackSize(s, ItemFont, back);

            if (format == UiFormat.Tall)
            {
                if (!phone)
                {
                    PlaceTallRider(s, prefix, ItemRowsHeight(rows));
                    return;
                }

                PlaceTallPhoneRider(s, prefix);
                if (rows.Length < 5)
                {
                    // There is height to spare: rows of the full size right under the rider
                    const float Top = TallPhoneTop + TallPhonePanel + 10f;
                    float height = (rows.Length - 1) * TallPhonePitch + TallPhoneRow;
                    s.Move(prefix + "Menu", UiPlace.TopCenter(0f, Top, TallWidth, height));
                    PlaceRows(s, rows, TallPhonePitch, TallPhoneRow, TallPhoneSettingFont);
                    HintUnder(s, hint, 1f, -(Top + height));
                }
                else
                {
                    // Rows a fingertip tall on the smallest phone, growing a little with a longer one
                    s.Move(prefix + "Menu", Band(0f, TallWidth, 0.81f, -875f, 1f, -(TallPhoneTop + TallPhonePanel + 10f)));
                    ShareRows(s, rows, TallPhoneSettingFont);
                    HintUnder(s, hint, 0.81f, -875f);
                }
                BackSize(s, TallPhoneBackFont, back);
                PhoneRowInsides(s, TallPhoneSettingFont);
            }
            else if (phone)
            {
                s.Move(prefix + "Menu", UiPlace.Center(-(WidePhonePreview + ToolGap) * 0.5f, WidePhoneY, SettingsRowsWidth, (rows.Length - 1) * WidePhonePitch + WidePhoneRow));
                PlaceRows(s, rows, WidePhonePitch, WidePhoneRow, WidePhoneSettingFont);
                BackSize(s, WidePhoneRowFont, back);
                PhoneRowInsides(s, WidePhoneSettingFont);
                PlaceWidePhoneRider(s, prefix, (SettingsRowsWidth + ToolGap) * 0.5f, WidePhoneFiveRows);
            }
            else
            {
                PlaceWideRider(s, prefix, UiPlace.Center(PreviewX, SettingsCentreY, PreviewWidth, GearRowsHeight), SettingsCentreY - GearRowsHeight * 0.5f - 30f);
            }
        }

        /// <summary>The height these rows have on a desktop.</summary>
        private static float ItemRowsHeight(string[][] rows) => (rows.Length - 1) * ItemPitch + ItemHeight;

        #endregion

        #region HAIR & SKIN

        private const string HairAndSkin = "HAIR & SKIN";

        /// <summary>The landscape page of the hair and the skin tone (UiFormat.Wide).</summary>
        public static UiScreen BuildHair() => BuildHair(UiFormat.Wide);

        public static UiScreen BuildHair(UiFormat format) => BuildHair(format, false);

        /// <summary>The page for a screen of this shape, in its phone version when phone is true.</summary>
        public static UiScreen BuildHair(UiFormat format, bool phone)
        {
            var s = new UiScreen("Hair");
            GearPage(s, "hair", HairTitle, HairAndSkin, HairHint, HairNavHint);
            s.Group("hairMenu", null, UiPlace.Center(SettingsRowsX, SettingsCentreY, SettingsRowsWidth, ItemRowsHeight(HairRows)));
            ChoiceRow(s, "hairMenu", HairStyle, "STYLE");
            ColourRow(s, "hairMenu", HairMain, "COLOUR");
            ColourRow(s, "hairMenu", HairSkin, "SKIN TONE");
            s.Find(HairSkin + ValueSuffix).Color = UiColors.White;      // arrows, as every row has that steps
            PlainRow(s, "hairMenu", HairBack, "BACK");
            RiderPanel(s, "hairPreviewPanel", HairPreview, HairCaption);

            PlaceFewRows(s, "hair", HairRows, HairBack, HairHint, format, phone);
            return s;
        }

        #endregion

        #region GOGGLES

        /// <summary>The landscape page of the goggles (UiFormat.Wide).</summary>
        public static UiScreen BuildGoggle() => BuildGoggle(UiFormat.Wide);

        public static UiScreen BuildGoggle(UiFormat format) => BuildGoggle(format, false);

        /// <summary>The page for a screen of this shape, in its phone version when phone is true.</summary>
        public static UiScreen BuildGoggle(UiFormat format, bool phone)
        {
            var s = new UiScreen("Goggle");
            GearPage(s, "goggle", GoggleTitle, "GOGGLES", GoggleHint, GoggleNavHint);
            s.Group("goggleMenu", null, UiPlace.Center(SettingsRowsX, SettingsCentreY, SettingsRowsWidth, ItemRowsHeight(GoggleRows)));
            ChoiceRow(s, "goggleMenu", GoggleStyle, "STYLE");
            ColourRow(s, "goggleMenu", GoggleFrame, "FRAME");
            ColourRow(s, "goggleMenu", GoggleLens, "LENS");
            PlainRow(s, "goggleMenu", GoggleBack, "BACK");
            RiderPanel(s, "gogglePreviewPanel", GogglePreview, GoggleCaption);

            PlaceFewRows(s, "goggle", GoggleRows, GoggleBack, GoggleHint, format, phone);
            return s;
        }

        #endregion

        #region GLOVES

        /// <summary>The landscape page of the gloves (UiFormat.Wide).</summary>
        public static UiScreen BuildGlove() => BuildGlove(UiFormat.Wide);

        public static UiScreen BuildGlove(UiFormat format) => BuildGlove(format, false);

        /// <summary>The page for a screen of this shape, in its phone version when phone is true.</summary>
        public static UiScreen BuildGlove(UiFormat format, bool phone)
        {
            var s = new UiScreen("Glove");
            GearPage(s, "glove", GloveTitle, "GLOVES", GloveHint, GloveNavHint);
            s.Group("gloveMenu", null, UiPlace.Center(SettingsRowsX, SettingsCentreY, SettingsRowsWidth, ItemRowsHeight(GloveRows)));
            ChoiceRow(s, "gloveMenu", GloveStyle, "STYLE");
            ColourRow(s, "gloveMenu", GloveMain, "COLOUR");
            ColourRow(s, "gloveMenu", GloveTrim, "TRIM");
            PlainRow(s, "gloveMenu", GloveBack, "BACK");
            RiderPanel(s, "glovePreviewPanel", GlovePreview, GloveCaption);

            PlaceFewRows(s, "glove", GloveRows, GloveBack, GloveHint, format, phone);
            return s;
        }

        #endregion

        #region BOOTS

        /// <summary>The landscape page of the boots, the bindings and the straps (UiFormat.Wide).</summary>
        public static UiScreen BuildBoots() => BuildBoots(UiFormat.Wide);

        public static UiScreen BuildBoots(UiFormat format) => BuildBoots(format, false);

        /// <summary>The page for a screen of this shape, in its phone version when phone is true.</summary>
        public static UiScreen BuildBoots(UiFormat format, bool phone)
        {
            var s = new UiScreen("Boots");
            GearPage(s, "boots", BootsTitle, "BOOTS", BootsHint, BootsNavHint);
            s.Group("bootsMenu", null, UiPlace.Center(SettingsRowsX, SettingsCentreY, SettingsRowsWidth, ItemRowsHeight(BootsRows)));
            ColourRow(s, "bootsMenu", BootsMain, "BOOTS");
            ColourRow(s, "bootsMenu", BootsBindings, "BINDINGS");
            ColourRow(s, "bootsMenu", BootsStraps, "STRAPS");
            PlainRow(s, "bootsMenu", BootsBack, "BACK");
            RiderPanel(s, "bootsPreviewPanel", BootsPreview, BootsCaption);

            PlaceFewRows(s, "boots", BootsRows, BootsBack, BootsHint, format, phone);
            return s;
        }

        #endregion

        #region CLOTHES

        /// <summary>The landscape clothes page (UiFormat.Wide).</summary>
        public static UiScreen BuildClothes() => BuildClothes(UiFormat.Wide);

        public static UiScreen BuildClothes(UiFormat format) => BuildClothes(format, false);

        /// <summary>
        /// The page for a screen of this shape, in its phone version when phone is true: the jacket and its
        /// two colours, then the pants and theirs. On a phone held sideways the two are side by side.
        /// </summary>
        public static UiScreen BuildClothes(UiFormat format, bool phone)
        {
            var s = new UiScreen("Clothes");
            GearPage(s, "clothes", ClothesTitle, "CLOTHES", ClothesHint, ClothesNavHint);
            s.Group("clothesMenu", null, UiPlace.Center(SettingsRowsX, SettingsCentreY, SettingsRowsWidth, ClothesRowsHeight));
            ChoiceRow(s, "clothesMenu", ClothesJacket, "JACKET");
            ColourRow(s, "clothesMenu", ClothesJacketMain, "COLOUR");
            ColourRow(s, "clothesMenu", ClothesJacketTrim, "TRIM");
            ChoiceRow(s, "clothesMenu", ClothesPants, "PANTS");
            ColourRow(s, "clothesMenu", ClothesPantsMain, "COLOUR");
            ColourRow(s, "clothesMenu", ClothesPantsTrim, "TRIM");
            PlainRow(s, "clothesMenu", ClothesBack, "BACK");
            PlaceRows(s, ClothesRows, SettingPitch, SettingHeight, 28);
            Lower(s, PantsRows, ClothesGap);
            Lower(s, new[] { ClothesBack }, 2f * ClothesGap);
            BackSize(s, ItemFont, ClothesBack);
            RiderPanel(s, "clothesPreviewPanel", ClothesPreview, ClothesCaption);

            if (format == UiFormat.Tall)
            {
                if (!phone)
                {
                    PlaceTallRider(s, "clothes", ClothesRowsHeight);
                    return s;
                }

                // As the hat's: from under the rider down to a share of the height, the hint right under them.
                // The outer groups give the middle one room, within what is left round the rows
                s.Move("clothesMenu", Band(0f, TallWidth, 0.22f, -93f, 1f, -(TallPhoneTop + TallPhonePanel + 10f + PhoneClothesGap)));
                ShareRows(s, ClothesRows, TallPhoneSettingFont);
                Lower(s, JacketRows, -PhoneClothesGap);
                Lower(s, new[] { ClothesBack }, PhoneClothesGap);
                BackSize(s, TallPhoneBackFont, ClothesBack);
                PhoneRowInsides(s, TallPhoneSettingFont);
                PlaceTallPhoneRider(s, "clothes");
                HintUnder(s, ClothesHint, 0.22f, -93f - PhoneClothesGap);
            }
            else if (phone)
            {
                const float Column = 560f, Between = 24f;
                s.Move("clothesMenu", UiPlace.Center(-207f, WidePhoneY, 2f * Column + Between, WidePhoneFourRows));
                for (int i = 0; i < JacketRows.Length; i++)
                {
                    s.Move(JacketRows[i], UiPlace.TopLeft(0f, i * WidePhonePitch, Column, WidePhoneRow)).Sized(WidePhoneSettingFont);
                    s.Move(PantsRows[i], UiPlace.TopRight(0f, i * WidePhonePitch, Column, WidePhoneRow)).Sized(WidePhoneSettingFont);
                }
                s.Move(ClothesBack, UiPlace.TopStretch(0f, 3f * WidePhonePitch, WidePhoneRow));
                BackSize(s, WidePhoneRowFont, ClothesBack);
                PhoneRowInsides(s, WidePhoneSettingFont);
                PlaceWidePhoneRider(s, "clothes", 586f, WidePhoneFourRows);
            }
            else
            {
                PlaceWideRider(s, "clothes", UiPlace.Center(PreviewX, SettingsCentreY, PreviewWidth, GearRowsHeight), SettingsCentreY - GearRowsHeight * 0.5f - 30f);
            }
            return s;
        }

        private const float PhoneClothesGap = 9f;

        /// <summary>Move rows that are placed down by this much, or up by less than nothing.</summary>
        private static void Lower(UiScreen s, string[] rows, float by)
        {
            foreach (string id in rows) s.Find(id).Y -= by;
        }

        #endregion

        #region A colour

        /// <summary>The landscape colour page (UiFormat.Wide).</summary>
        public static UiScreen BuildTint() => BuildTint(UiFormat.Wide);

        public static UiScreen BuildTint(UiFormat format) => BuildTint(format, false);

        /// <summary>The page for a screen of this shape, in its phone version when phone is true.</summary>
        public static UiScreen BuildTint(UiFormat format, bool phone)
        {
            var s = new UiScreen("Tint");
            GearPage(s, "tint", TintTitle, "COLOUR", TintHint, TintNavHint);
            s.Group("tintMenu", null, UiPlace.Center(ToolRowsX, SettingsCentreY, ToolRowsWidth, TintRowsHeight));
            StripRow(s, "tintMenu", TintHue, "HUE");
            StripRow(s, "tintMenu", TintStrength, "STRENGTH");
            StripRow(s, "tintMenu", TintBright, "BRIGHTNESS");
            PlainRow(s, "tintMenu", TintOriginal, "ORIGINAL");
            PlainRow(s, "tintMenu", TintBack, "BACK");
            PlaceRows(s, TintRows, ItemPitch, ItemHeight, 28);
            BackSize(s, ItemFont, TintBack);

            s.Panel("tintToolPanel", null, UiPlace.Center(ToolX, SettingsCentreY, ToolSize, ToolSize), UiColors.Panel);
            s.Group(TintWheel, "tintToolPanel", UiPlace.Stretch(ToolPad, ToolPad, ToolPad, ToolPad));
            s.Image(TintMarker, TintWheel, UiPlace.Center(0f, 0f, MarkerSize, MarkerSize), ToySprites.Chip, UiColors.White);
            s.Image(TintMarkerFace, TintMarker, UiPlace.Stretch(5f, 5f, 5f, 5f), ToySprites.Chip, UiColors.White);
            RiderPanel(s, "tintPreviewPanel", TintPreview, null);
            PlaceTool(s, "tint", "tintMenu", format, phone, TintRowsHeight);
            if (!phone) return s;

            if (format == UiFormat.Tall)
            {
                s.Move("tintMenu", UiPlace.TopCenter(0f, TallPhoneTop + TallToolPanelHeight(true) + 12f, TallWidth, 3f * TallPhonePitch + TallPhoneRow));
                PlaceRows(s, TintRows, TallPhonePitch, TallPhoneRow, TallPhoneSettingFont);
                BackSize(s, TallPhoneBackFont, TintBack);
                HintUnder(s, TintHint, 1f, -(TallPhoneTop + TallToolPanelHeight(true) + 12f + 3f * TallPhonePitch + TallPhoneRow));
            }
            else
            {
                PlaceRows(s, TintRows, WidePhonePitch, WidePhoneRow, WidePhoneSettingFont);
                BackSize(s, WidePhoneRowFont, TintBack);
            }
            s.Move(TintMarker, UiPlace.Center(0f, 0f, PhoneMarkerSize, PhoneMarkerSize));
            foreach (string id in TintBars)
            {
                PhoneBar(s, id, 34f, format == UiFormat.Tall ? TallPhoneSettingFont : WidePhoneSettingFont);
            }
            return s;
        }

        // The ring on the wheel: bigger where a fingertip hides it
        private const float MarkerSize = 44f;
        private const float PhoneMarkerSize = 60f;

        #endregion

        #region A picture

        /// <summary>The landscape picture page (UiFormat.Wide).</summary>
        public static UiScreen BuildPicture() => BuildPicture(UiFormat.Wide);

        public static UiScreen BuildPicture(UiFormat format) => BuildPicture(format, false);

        public static UiScreen BuildPicture(UiFormat format, bool phone) => BuildPicture(format, phone, true);

        /// <summary>
        /// The page for a screen of this shape, in its phone version when phone is true. Where the game
        /// has no folder of pictures to step through (a browser), the first row takes the folder's place too.
        /// </summary>
        public static UiScreen BuildPicture(UiFormat format, bool phone, bool folder)
        {
            var s = new UiScreen("Picture");
            GearPage(s, "pic", PicTitle, "PICTURE", PicHint, PicNavHint);
            s.Group("picMenu", null, UiPlace.Center(ToolRowsX, SettingsCentreY, ToolRowsWidth, PictureRowsHeight));
            ChoiceRow(s, "picMenu", PicPick, "PICTURE");
            PlainRow(s, "picMenu", PicFolder, "OPEN FOLDER");
            LevelRow(s, "picMenu", PicZoom, "ZOOM");
            LevelRow(s, "picMenu", PicAcross, "ACROSS");
            LevelRow(s, "picMenu", PicAlong, "ALONG");
            PlainRow(s, "picMenu", PicTurn, "TURN");
            PlainRow(s, "picMenu", PicFlip, "FLIP");
            PlainRow(s, "picMenu", PicUse, "USE IT");
            PlainRow(s, "picMenu", PicCancel, "CANCEL");
            PlaceRows(s, PictureRows, SettingPitch, SettingHeight, 28);

            s.Panel("picToolPanel", null, UiPlace.Center(ToolX, SettingsCentreY, ToolSize, ToolSize), UiColors.Panel);
            s.Group(PicStage, "picToolPanel", UiPlace.Stretch(ToolPad, ToolPad, ToolPad, ToolPad));
            s.Text(PicEmpty, "picToolPanel", UiPlace.Stretch(44f, 44f, 44f, 44f), "", 26, UiColors.Dim, UiAlign.Center);
            RiderPanel(s, "picPreviewPanel", PicPreview, null);
            PlaceTool(s, "pic", "picMenu", format, phone, PictureRowsHeight);

            if (phone) PlacePhonePicture(s, format);
            if (!folder) TakeFolderPlace(s);
            return s;
        }

        private static void PlacePhonePicture(UiScreen s, UiFormat format)
        {
            bool tall = format == UiFormat.Tall;
            int font = tall ? TallPhoneSettingFont : WidePhoneSettingFont;
            if (tall)
            {
                s.Move("picMenu", Band(0f, TallWidth, 0.49f, -462f, 1f, -(TallPhoneTop + TallToolPanelHeight(true) + 6f)));
                ShareRows(s, TallPhonePictureRows, font);
                HintUnder(s, PicHint, 0.49f, -462f);
            }
            else
            {
                s.Move("picMenu", UiPlace.Center(WidePhoneToolRowsX, WidePhoneY, WidePhoneToolRows, WidePhoneFiveRows));
                PlaceRows(s, WidePhonePictureRows, WidePhonePitch, WidePhoneRow, font);
            }
            s.Find(PicEmpty).Sized(tall ? TallPhoneText : WidePhoneText);
            PhoneRowInsides(s, font);
            // A half row has no room for the name of a file as well as its own; a phone has no files to name
            s.Move(PicPick + ValueSuffix, UiPlace.RightCenter(ValueInset, 0f, 120f, 44f));
            foreach (string id in PictureBars) PhoneBar(s, id, 14f, font);
        }

        /// <summary>The first row over the folder's place as well as its own.</summary>
        private static void TakeFolderPlace(UiScreen s)
        {
            UiNode pick = s.Find(PicPick), folder = s.Find(PicFolder);
            folder.Hide();
            if (pick.AnchorMaxX != folder.AnchorMaxX)
            {
                // Side by side: the whole row
                pick.AnchorMaxX = folder.AnchorMaxX;
                pick.W = 0f;
                pick.X = 0f;
            }
            else
            {
                pick.H += SettingPitch;
            }
        }

        #endregion

        #region Parts

        /// <summary>What these pages have: the backdrop, the title, the line about the row under the cursor and the footer.</summary>
        private static void GearPage(UiScreen s, string prefix, string title, string name, string hint, string nav)
        {
            s.Panel(prefix + "Dim", null, UiPlace.Stretch(), UiColors.ScreenDark);
            s.Text(title, null, UiPlace.TopCenter(0f, SettingsTitleInset, 1200f, 104f), name, 88, UiColors.White, UiAlign.Center, true);
            s.Text(hint, null, UiPlace.BottomStretch(40f, 100f, 32f), "", 22, UiColors.Dim, UiAlign.Center);
            s.Text(nav, null, UiPlace.BottomStretch(40f, 60f, 30f),
                "W/S or stick: choose      A/D: change      ENTER or (A): open      ESC or (B): back", 20, UiColors.Dim, UiAlign.Center);
        }

        /// <summary>The rider's panel: the picture on its lit stage, and under it a caption if it has one.</summary>
        private static void RiderPanel(UiScreen s, string panel, string picture, string caption)
        {
            float under = caption != null ? 74f : ToolPad;
            s.Panel(panel, null, UiPlace.Center(PreviewX, SettingsCentreY, PreviewWidth, ToolSize), UiColors.Panel);
            s.Image(picture + "Stage", panel, UiPlace.Stretch(ToolPad, under, ToolPad, ToolPad), ToySprites.Glow, UiColors.Glow);
            s.Group(picture, panel, UiPlace.Stretch(ToolPad, under, ToolPad, ToolPad));
            if (caption != null)
            {
                s.Text(caption, panel, UiPlace.BottomStretch(ToolPad, 12f, 54f), "", 20, UiColors.White, UiAlign.Center, true);
            }
        }

        private static void PlainRow(UiScreen s, string menu, string id, string label)
        {
            s.Button(id, menu, UiPlace.Stretch(), label, 28, UiColors.Button, UiColors.White);
        }

        /// <summary>A name at the left and what is chosen at the right.</summary>
        private static void ChoiceRow(UiScreen s, string menu, string id, string label)
        {
            s.Button(id, menu, UiPlace.Stretch(), label, 28, UiColors.Button, UiColors.White).Align = UiAlign.Left;
            s.Text(id + ValueSuffix, id, UiPlace.RightCenter(ValueInset, 0f, ChoiceValueWidth, 40f), "", 28, UiColors.White, UiAlign.Right, true);
        }

        /// <summary>A name at the left, and at the right the colour: its chip, and what it is called.</summary>
        private static void ColourRow(UiScreen s, string menu, string id, string label)
        {
            s.Button(id, menu, UiPlace.Stretch(), label, 28, UiColors.Button, UiColors.White).Align = UiAlign.Left;
            s.Image(id + ChipSuffix, id, UiPlace.RightCenter(ValueInset, 0f, GearChipSize, GearChipSize), ToySprites.Chip, UiColors.White);
            s.Image(id + ChipSuffix + FaceSuffix, id + ChipSuffix, UiPlace.Stretch(3f, 3f, 3f, 3f), ToySprites.Chip, UiColors.White);
            s.Text(id + ValueSuffix, id, UiPlace.RightCenter(ValueInset + GearChipSize + ChipGap, 0f, ColourNameWidth, 40f), "", 24, UiColors.Dim, UiAlign.Right, true);
        }

        private const float GearChipSize = 38f;
        private const float ColourNameWidth = 240f;

        /// <summary>A level with a bar that fills.</summary>
        private static void LevelRow(UiScreen s, string menu, string id, string label)
        {
            s.Button(id, menu, UiPlace.Stretch(), label, 28, UiColors.Button, UiColors.White).Align = UiAlign.Left;
            s.Text(id + ValueSuffix, id, UiPlace.RightCenter(ValueInset, 0f, 96f, 40f), "", 28, UiColors.White, UiAlign.Right, true);
            s.Bar(id + BarSuffix, id, UiPlace.RightCenter(134f, 0f, 220f, 12f), UiColors.Track, UiColors.Ice);
        }

        /// <summary>A level whose bar shows every colour it leads to, with a mark at the one there is.</summary>
        private static void StripRow(UiScreen s, string menu, string id, string label)
        {
            s.Button(id, menu, UiPlace.Stretch(), label, 28, UiColors.Button, UiColors.White).Align = UiAlign.Left;
            s.Text(id + ValueSuffix, id, UiPlace.RightCenter(ValueInset, 0f, 96f, 40f), "", 28, UiColors.White, UiAlign.Right, true);
            s.Group(id + BarSuffix, id, UiPlace.RightCenter(126f, 0f, 200f, 40f));   // clear of BRIGHTNESS
            s.Panel(id + StripSuffix, id + BarSuffix, UiPlace.Stretch(0f, 7f, 0f, 7f), UiColors.White);
            s.Panel(id + MarkSuffix, id + BarSuffix, UiPlace.LeftCenter(0f, 0f, MarkWidth, 40f), UiColors.Night);
            s.Panel(id + MarkSuffix + FaceSuffix, id + MarkSuffix, UiPlace.Stretch(3f, 3f, 3f, 3f), UiColors.White);
        }

        #endregion

        #region Placing

        /// <summary>One row, or two halves of one with this much between them.</summary>
        private static void PlaceRow(UiScreen s, string[] row, UiPlace place, float gap, int fontSize)
        {
            if (row.Length == 1)
            {
                s.Move(row[0], place).Sized(fontSize);
                return;
            }
            if (row.Length == 3)
            {
                PlaceThree(s, row, place, gap, fontSize);
                return;
            }
            // A half is anchored to the parent's middle, so a place that hangs in a corner is told in halves of itself
            if (place.AnchorMinX == place.AnchorMaxX)
            {
                float width = (place.W - gap) * 0.5f;
                float side = place.PivotX * 2f - 1f;    // -1 hung from the left, +1 from the right
                UiPlace first = place, second = place;
                first.W = second.W = width;
                if (side > 0f) first.X -= width + gap;
                else second.X += width + gap;
                s.Move(row[0], first).Sized(fontSize);
                s.Move(row[1], second).Sized(fontSize);
                return;
            }
            s.Move(row[0], HalfRow(place, false, gap)).Sized(fontSize);
            s.Move(row[1], HalfRow(place, true, gap)).Sized(fontSize);
        }

        /// <summary>Rows down their group from the top.</summary>
        private static void PlaceRows(UiScreen s, string[][] rows, float pitch, float height, int fontSize)
        {
            for (int i = 0; i < rows.Length; i++)
            {
                PlaceRow(s, rows[i], UiPlace.TopStretch(0f, i * pitch, height), pitch - height, fontSize);
            }
        }

        /// <summary>Rows that share the height of their group (ShareRow).</summary>
        private static void ShareRows(UiScreen s, string[][] rows, int fontSize, float gap = TallPhoneGap)
        {
            for (int i = 0; i < rows.Length; i++) PlaceRow(s, rows[i], ShareRow(i, rows.Length, gap), gap, fontSize);
        }

        /// <summary>BACK a size over the settings above it.</summary>
        private static void BackSize(UiScreen s, int fontSize, string back) => s.Find(back).Sized(fontSize);

        /// <summary>The values and chips inside the rows at a phone's size.</summary>
        private static void PhoneRowInsides(UiScreen s, int fontSize)
        {
            const float Chip = 60f;
            foreach (string id in ValueRows)
            {
                if (s.Find(id) != null) s.Move(id + ValueSuffix, UiPlace.RightCenter(ValueInset, 0f, ChoiceValueWidth, 44f)).Sized(fontSize);
            }
            foreach (string id in ChipRows)
            {
                if (s.Find(id) == null) continue;
                s.Move(id + ChipSuffix, UiPlace.RightCenter(ValueInset, 0f, Chip, Chip));
                s.Move(id + ValueSuffix, UiPlace.RightCenter(ValueInset + Chip + ChipGap, 0f, ColourNameWidth, 44f)).Sized(TallPhoneText);
            }
        }

        /// <summary>A bar along the bottom of its row, under the name and the number: as long as a finger can have it.</summary>
        private static void PhoneBar(UiScreen s, string id, float thick, int fontSize)
        {
            s.Move(id + ValueSuffix, UiPlace.RightCenter(ValueInset, 0f, 110f, 44f)).Sized(fontSize);
            s.Move(id + BarSuffix, UiPlace.BottomStretch(ValueInset, 8f, thick));
            if (s.Find(id + StripSuffix) == null) return;
            s.Move(id + StripSuffix, UiPlace.Stretch(0f, 4f, 0f, 4f));
            s.Move(id + MarkSuffix, UiPlace.LeftCenter(0f, 0f, MarkWidth, thick));
        }

        private static void PlaceWideRider(UiScreen s, string prefix, UiPlace panel, float hintY)
        {
            s.Move(prefix + "PreviewPanel", panel);
            s.Move(prefix + "Hint", UiPlace.Center(SettingsRowsX, hintY, 1100f, 32f));
        }

        /// <summary>A phone held sideways: the rider as tall as the rows, its 3:4 picture over a caption of two lines.</summary>
        private static void PlaceWidePhoneRider(UiScreen s, string prefix, float x, float height)
        {
            PlaceWidePhoneTexts(s, prefix, WidePhoneY - height * 0.5f - 32f);
            s.Move(prefix + "PreviewPanel", UiPlace.Center(x, WidePhoneY, WidePhonePreview, height));

            float picture = System.Math.Min(height - ToolPad - 92f, 472f);
            UiPlace place = UiPlace.TopCenter(0f, ToolPad, picture * 0.75f, picture);
            s.Move(prefix + "PreviewStage", place);
            s.Move(prefix + "Preview", place);
            s.Move(prefix + "Caption", UiPlace.BottomStretch(10f, 10f, 76f)).Sized(WidePhoneText);
        }

        private static void PlaceWidePhoneTexts(UiScreen s, string prefix, float hintY)
        {
            s.Move(prefix + "Title", UiPlace.TopCenter(0f, 12f, 1200f, 72f)).Sized(60);
            s.Move(prefix + "Hint", UiPlace.Center(0f, hintY, 1560f, 38f)).Sized(WidePhoneText);
            s.Move(prefix + "NavHint", UiPlace.BottomStretch(24f, 22f, 38f)).Sized(WidePhoneText);
        }

        /// <summary>Upright on a desktop: one block about the middle, the title over the rider over the rows over the hint.</summary>
        private static void PlaceTallRider(UiScreen s, string prefix, float rows)
        {
            const float Panel = 400f, PanelTop = 505f;
            PlaceTallTexts(s, prefix);
            s.Move(prefix + "PreviewPanel", UiPlace.Center(0f, PanelTop - Panel * 0.5f, TallWidth, Panel));
            PlaceRiderAtLeft(s, prefix, 279f, 372f, 28);

            float top = PanelTop - Panel - 12f;
            s.Move(prefix + "Menu", UiPlace.Center(0f, top - rows * 0.5f, TallWidth, rows));
            s.Move(prefix + "Hint", UiPlace.Center(0f, top - rows - 36f, 820f, 52f)).Wrapped();
        }

        private static void PlaceTallTexts(UiScreen s, string prefix)
        {
            s.Move(prefix + "Title", UiPlace.Center(0f, 558f, 820f, 84f)).Sized(72);
            s.Move(prefix + "NavHint", UiPlace.BottomStretch(TallSide, 36f, TallFooter20)).Wrapped();
        }

        private static void PlaceTallPhoneRider(UiScreen s, string prefix)
        {
            PlaceTallPhoneTexts(s, prefix);
            s.Move(prefix + "PreviewPanel", UiPlace.TopCenter(0f, TallPhoneTop, TallWidth, TallPhonePanel));
            PlaceRiderAtLeft(s, prefix, 324f, 432f, 36);
        }

        private static void PlaceTallPhoneTexts(UiScreen s, string prefix)
        {
            s.Move(prefix + "Title", UiPlace.TopCenter(0f, 10f, 820f, 54f)).Sized(46);
            s.Move(prefix + "Hint", UiPlace.BottomStretch(TallSide, 88f, 72f)).Sized(TallPhoneText).Wrapped();
            s.Move(prefix + "NavHint", UiPlace.BottomStretch(TallSide, 10f, 72f)).Sized(TallPhoneText).Wrapped();
        }

        /// <summary>The hint right under rows that end at this share of the canvas's height and so many units.</summary>
        private static void HintUnder(UiScreen s, string hint, float share, float y)
        {
            s.Move(hint, Band(0f, 820f, share, y - 82f, share, y - 10f));
        }

        private static void PlaceRiderAtLeft(UiScreen s, string prefix, float width, float height, int captionFont)
        {
            UiPlace picture = UiPlace.LeftCenter(ToolPad + 20f, 0f, width, height);
            s.Move(prefix + "PreviewStage", picture);
            s.Move(prefix + "Preview", picture);
            float left = ToolPad + 20f + width + 24f;
            s.Move(prefix + "Caption", UiPlace.LeftCenter(left, 0f, TallWidth - left - ToolPad, 120f)).Sized(captionFont).Aligned(UiAlign.Left);
        }

        private const float WidePhoneToolRowsX = -(WidePhoneTool + WidePhonePreview) * 0.5f - WidePhoneToolGap;

        private static float TallToolPanelHeight(bool phone) => phone ? TallPhonePanel + 18f : TallPhonePanel;

        /// <summary>
        /// The colour and the picture page: the rows, the square tool and the rider, side by side in
        /// landscape; upright the rider and the tool side by side over the rows.
        /// </summary>
        private static void PlaceTool(UiScreen s, string prefix, string menu, UiFormat format, bool phone, float rows)
        {
            string tool = prefix + "ToolPanel", rider = prefix + "PreviewPanel";
            if (format == UiFormat.Tall)
            {
                float height = TallToolPanelHeight(phone);
                if (phone)
                {
                    PlaceTallPhoneTexts(s, prefix);
                    s.Move(tool, UiPlace.TopCenter(TallToolX, TallPhoneTop, TallTool, height));
                    s.Move(rider, UiPlace.TopCenter(TallToolPreviewX, TallPhoneTop, TallToolPreview, height));
                }
                else
                {
                    const float Top = 505f;
                    PlaceTallTexts(s, prefix);
                    s.Move(tool, UiPlace.Center(TallToolX, Top - height * 0.5f, TallTool, height));
                    s.Move(rider, UiPlace.Center(TallToolPreviewX, Top - height * 0.5f, TallToolPreview, height));
                    float top = Top - height - 12f;
                    s.Move(menu, UiPlace.Center(0f, top - rows * 0.5f, TallWidth, rows));
                    s.Move(prefix + "Hint", UiPlace.Center(0f, top - rows - 36f, 820f, 52f)).Wrapped();
                }
                Square(s, prefix, System.Math.Min(TallTool, height) - 2f * ToolPad);
                Picture(s, prefix, TallToolPreview - 2f * ToolPad, height - 2f * ToolPad);
                return;
            }

            if (!phone)
            {
                s.Move(rider, UiPlace.Center(ToolPreviewX, SettingsCentreY, PreviewWidth, ToolSize));
                s.Move(prefix + "Hint", UiPlace.Center(0f, SettingsCentreY - ToolSize * 0.5f - 34f, 1396f, 32f));
                return;
            }

            float rowsHeight = prefix == "pic" ? WidePhoneFiveRows : WidePhoneFourRows;
            PlaceWidePhoneTexts(s, prefix, WidePhoneY - rowsHeight * 0.5f - 32f);
            s.Move(menu, UiPlace.Center(WidePhoneToolRowsX, WidePhoneY, WidePhoneToolRows, rowsHeight));
            const float ToolPlace = (WidePhoneToolRows - WidePhonePreview) * 0.5f;
            const float RiderPlace = (WidePhoneToolRows + WidePhoneTool) * 0.5f + WidePhoneToolGap;
            s.Move(tool, UiPlace.Center(ToolPlace, WidePhoneY, WidePhoneTool, rowsHeight));
            s.Move(rider, UiPlace.Center(RiderPlace, WidePhoneY, WidePhonePreview, rowsHeight));
            Square(s, prefix, WidePhoneTool - 2f * ToolPad);
            Picture(s, prefix, WidePhonePreview - 2f * ToolPad, rowsHeight - 2f * ToolPad);
        }

        // The wheel is a square; a picture's stage takes all its panel has
        private static void Square(UiScreen s, string prefix, float side)
        {
            if (prefix == "tint") s.Move(TintWheel, UiPlace.Center(0f, 0f, side, side));
        }

        /// <summary>The rider's 3:4 picture, as big as goes into this room.</summary>
        private static void Picture(UiScreen s, string prefix, float width, float height)
        {
            float w = System.Math.Min(width, height * 0.75f);
            UiPlace place = UiPlace.Center(0f, 0f, w, w / 0.75f);
            s.Move(prefix + "PreviewStage", place);
            s.Move(prefix + "Preview", place);
        }

        #endregion
    }
}
