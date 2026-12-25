using System;
using Shredsquatch.Core;

namespace Shredsquatch.UI
{
    /// <summary>
    /// The words of the gear pages: what the rows show, the line about the row under the cursor
    /// and the caption under the rider. The lines are at most MaxHint characters, which every version
    /// of the pages has room for. No UnityEngine.
    /// </summary>
    public static class GearText
    {
        /// <summary>The most characters a line under the rows has.</summary>
        public const int MaxHint = 92;

        /// <summary>The most characters of a file's name on the picture page.</summary>
        public const int MaxFileName = 14;

        public const string YourPicture = "MY PICTURE";
        public const string YourOwn = "YOUR OWN";
        public const string Original = "ORIGINAL";

        #region Rows

        public static string Top(BoardTop top) => top == BoardTop.Picture ? YourPicture : Gear.Tops[(int)Gear.Resolve(top)].Name;

        public static string Base(BoardBase face) => face == BoardBase.Picture ? YourPicture : Gear.Bases[(int)Gear.Resolve(face)].Name;

        public static string Hat(HatStyle hat) => Gear.Hats[(int)Gear.Resolve(hat)].Name;

        public static string Goggles(GoggleStyle goggles) => Gear.Goggles[(int)Gear.Resolve(goggles)].Name;

        public static string Gloves(GloveStyle gloves) => Gear.Gloves[(int)Gear.Resolve(gloves)].Name;

        public static string Hair(HairStyle hair) => Gear.Hairs[(int)Gear.Resolve(hair)].Name;

        public static string Jacket(JacketStyle jacket) => Gear.Jackets[(int)Gear.Resolve(jacket)].Name;

        public static string Pants(PantsStyle pants) => Gear.Pants[(int)Gear.Resolve(pants)].Name;

        /// <summary>"PUFFER" over "CARGO", under the rider who has them on.</summary>
        public static string Clothes(JacketStyle jacket, PantsStyle pants) => Jacket(jacket) + "\n" + Pants(pants);

        /// <summary>The name of a hat's two colours, or that the player mixed them himself.</summary>
        public static string HatColours(uint main, uint trim)
        {
            int pair = Gear.HatColorIndex(main, trim);
            return pair < 0 ? YourOwn : Gear.HatColors[pair].Name;
        }

        /// <summary>"3 OF 8": a skin tone has a number and no name. YOUR OWN for a colour that is none of them.</summary>
        public static string SkinTone(uint rgb)
        {
            int at = Gear.SkinToneIndex(rgb);
            return at < 0 ? YourOwn : at + 1 + " OF " + Gear.SkinTones.Length;
        }

        /// <summary>What a row with a colour chip says beside it: the colour's name once one is picked.</summary>
        public static string Colour(bool picked, uint rgb) => picked ? ColourWheel.Name(rgb) : Original;

        /// <summary>"BOOTS COLOUR", at the top of a piece's page.</summary>
        public static string ColourTitle(GearSlot slot)
        {
            switch (slot)
            {
                case GearSlot.Boots: return "BOOTS COLOUR";
                case GearSlot.Bindings: return "BINDINGS COLOUR";
                case GearSlot.Straps: return "STRAPS COLOUR";
                case GearSlot.Hat: return "HAT COLOUR";
                case GearSlot.Jacket: return "JACKET COLOUR";
                case GearSlot.JacketTrim: return "JACKET TRIM";
                case GearSlot.Pants: return "PANTS COLOUR";
                case GearSlot.PantsTrim: return "PANTS TRIM";
                case GearSlot.BikeFrame: return "FRAME COLOUR";
                case GearSlot.BikeSkis: return "SKI COLOUR";
                case GearSlot.BikeSeat: return "SEAT COLOUR";
                case GearSlot.GoggleFrame: return "GOGGLE FRAME";
                case GearSlot.GoggleLens: return "GOGGLE LENS";
                case GearSlot.Glove: return "GLOVE COLOUR";
                case GearSlot.GloveTrim: return "GLOVE TRIM";
                case GearSlot.Hair: return "HAIR COLOUR";
                case GearSlot.Skin: return "SKIN TONE";
                default: return "TRIM COLOUR";
            }
        }

        public static string PictureTitle(bool top) => top ? "TOP PICTURE" : "BASE PICTURE";

        /// <summary>"214", the hue in whole degrees; the other two bars show a percentage.</summary>
        public static string Hue(float degrees) => ((int)Math.Round(degrees) % 360).ToString();

        /// <summary>"DARK GREEN  #1F5A2C", under the wheel's rows.</summary>
        public static string ColourLine(uint rgb) => ColourWheel.Name(rgb) + "   " + ColourWheel.Hex(rgb);

        /// <summary>"2.5x".</summary>
        public static string Zoom(float zoom)
        {
            int tenths = (int)Math.Round(zoom * 10f);
            return tenths / 10 + "." + tenths % 10 + "x";
        }

        /// <summary>A file's name for the row it is chosen in, in capitals, cut where it is too long.</summary>
        public static string FileName(string name)
        {
            if (string.IsNullOrEmpty(name)) return string.Empty;
            string upper = name.ToUpperInvariant();
            return upper.Length <= MaxFileName ? upper : upper.Substring(0, MaxFileName - 2) + "..";
        }

        #endregion

        #region Outfits

        /// <summary>Whether the outfit lets the player's hat on: some have headgear that is part of them.</summary>
        public static bool TakesHat(RiderSkinType rider)
        {
            return rider == RiderSkinType.Classic || rider == RiderSkinType.LostHiker || rider == RiderSkinType.NeonRad;
        }

        /// <summary>
        /// Whether the outfit lets the player's goggles, gloves and hair on: where his hat goes on, so do they
        /// (RiderOutfitArt.TakesExtras).
        /// </summary>
        public static bool TakesExtras(RiderSkinType rider) => TakesHat(rider);

        /// <summary>Whether the outfit has the player's skin tone (RiderOutfitArt.TakesSkin): the same outfits again.</summary>
        public static bool TakesSkin(RiderSkinType rider) => TakesHat(rider);

        /// <summary>
        /// Whether the hat page's colours change anything: on every hat it lists, and on the classic rider's
        /// own, which is one of them. Another outfit's own hat keeps its colours.
        /// </summary>
        public static bool HatTakesColours(RiderSkinType rider, HatStyle hat)
        {
            return hat != HatStyle.OutfitsOwn || rider == RiderSkinType.Classic;
        }

        /// <summary>Whether the outfit wears the player's jacket and pants: the others are costumes from the neck down.</summary>
        public static bool TakesClothes(RiderSkinType rider) => rider == RiderSkinType.Classic;

        /// <summary>Whether the outfit shows the board, the boots and the bindings: a toy is one piece from helmet to base.</summary>
        public static bool ShowsGear(RiderSkinType rider) => rider != RiderSkinType.ToySoldier;

        /// <summary>Under the rider: what is looked at, or on two lines that this outfit keeps its own on.</summary>
        public static string Caption(RiderSkinDefinition rider, bool hat, string shown)
        {
            if (hat ? TakesHat(rider.Type) : ShowsGear(rider.Type)) return shown;
            return OutfitsOwn(rider, hat);
        }

        /// <summary>The same for the goggles, the gloves, the hair or the skin; whose names them as the line does ("GLOVES").</summary>
        public static string ExtrasCaption(RiderSkinDefinition rider, string whose, string shown)
        {
            if (TakesExtras(rider.Type)) return shown;
            return rider.Name.ToUpperInvariant() + (rider.Type == RiderSkinType.ToySoldier ? "\nWEARS HIS OWN" : "\nKEEPS ITS " + whose);
        }

        public const string TheGoggles = "GOGGLES";
        public const string TheGloves = "GLOVES";
        public const string TheHair = "HAIR";
        public const string TheSkin = "SKIN";

        /// <summary>The same for the jacket and the pants.</summary>
        public static string ClothesCaption(RiderSkinDefinition rider, string shown)
        {
            if (TakesClothes(rider.Type)) return shown;
            return rider.Name.ToUpperInvariant() + "\nKEEPS ITS CLOTHES";
        }

        private static string OutfitsOwn(RiderSkinDefinition rider, bool hat)
        {
            string name = rider.Name.ToUpperInvariant();
            if (rider.Type == RiderSkinType.ToySoldier) return name + "\nWEARS HIS OWN";
            return name + (hat ? "\nKEEPS ITS OWN HAT" : "\nWEARS ITS OWN");
        }

        #endregion

        #region MY GEAR and the pages that open from it

        public const string OwnPictureHint = "Put a picture of your own here, from this device";
        public const string OwnPictureAgainHint = "Fit your picture again, or put another one here";
        public const string ResetHint = "Everything as it came. Your pictures are kept";
        public const string Sure = "SURE?";
        public const string ResetArmedHint = "Once more puts everything back as it came";
        public const string ResetDoneHint = "Everything is as it came";

        public static string TopHint(BoardTop top) => top == BoardTop.Picture ? "Your own picture" : Gear.Tops[(int)Gear.Resolve(top)].Blurb;

        public static string BaseHint(BoardBase face) => face == BoardBase.Picture ? "Your own picture" : Gear.Bases[(int)Gear.Resolve(face)].Blurb;

        public static string HatHint(HatStyle hat) => Gear.Hats[(int)Gear.Resolve(hat)].Blurb;

        public static string GogglesHint(GoggleStyle goggles) => Gear.Goggles[(int)Gear.Resolve(goggles)].Blurb;

        public static string GlovesHint(GloveStyle gloves) => Gear.Gloves[(int)Gear.Resolve(gloves)].Blurb;

        public static string HairHint(HairStyle hair) => Gear.Hairs[(int)Gear.Resolve(hair)].Blurb;

        public static string JacketHint(JacketStyle jacket) => Gear.Jackets[(int)Gear.Resolve(jacket)].Blurb;

        public static string PantsHint(PantsStyle pants) => Gear.Pants[(int)Gear.Resolve(pants)].Blurb;

        public static string PictureHint(bool has) => has ? OwnPictureAgainHint : OwnPictureHint;

        public static string ColourHint(GearSlot slot, bool picked)
        {
            switch (slot)
            {
                case GearSlot.Boots: return picked ? "The same boots under every outfit" : "The colour the outfit comes with, until you mix one";
                case GearSlot.Bindings: return "The plates and the high backs";
                case GearSlot.Straps: return "Over the toes and the ankles";
                case GearSlot.Hat: return "Mix the hat's own colour";
                case GearSlot.Jacket: return "The jacket's own colour";
                case GearSlot.JacketTrim: return "The second colour of the jacket: its pattern, its cuffs or its lining";
                case GearSlot.Pants: return "The pants' own colour";
                case GearSlot.PantsTrim: return "The second colour of the pants: their pattern, patches or pockets";
                case GearSlot.BikeFrame: return "The snow bike's frame and its front fork";
                case GearSlot.BikeSkis: return "The two skis under the bike and the little ones on your boots";
                case GearSlot.BikeSeat: return "The seat and the grips you hold on to";
                case GearSlot.GoggleFrame: return "The frame and the strap";
                case GearSlot.GoggleLens: return "What you see the mountain through";
                case GearSlot.Glove: return "The gloves' own colour";
                case GearSlot.GloveTrim: return "The cuff, or the strap at the wrist";
                case GearSlot.Hair: return "Your own colour, or one no hair has ever had";
                case GearSlot.Skin: return "The face and the ears, and the fingertips in FINGERLESS gloves";
                default: return "The cuff, the ball on top and the stripes";
            }
        }

        public const string HatPairsHint = "Two colours that go together. Or mix your own below";
        public const string BootsHint = "Boots, bindings and straps, each in a colour of its own";
        public const string NoStyleHint = "Nothing here to colour yet: pick a style first";
        public const string ClothesHint = "Eight jackets and eight pairs of pants, in your own colours";
        public const string ClothesWaitHint = "Only the Classic outfit wears these. It is under RIDER in SETTINGS";
        public const string SkinWaitHint = "This outfit keeps its own. CLASSIC, LOST HIKER and NEON RAD wear yours";
        public const string NoTrimHint = "These pants are all one colour: pick another style first";
        public const string NoHatHint = "The outfit's own has its own colours: pick a style first";

        #endregion

        #region A picture

        public const string FitHint = "Drag it, or use the bars. What is under the board is what you ride";
        public const string FitTouchHint = "Drag it, pinch it, or use the bars. What is under the board is what you ride";
        public const string NeedPicture = "Choose a picture first";
        public const string TurnHint = "A quarter turn";
        public const string FlipHint = "The other way round, as in a mirror";
        public const string AcrossFullHint = "The picture is just as wide as the board. Zoom in to push it";
        public const string AlongFullHint = "The picture is just as long as the board. Zoom in to push it";
        public const string UseHint = "Keep it, and ride it";
        public const string CancelHint = "Leave the board as it was";
        public const string FolderHint = "Put your pictures in this folder, then step through them here";
        public const string NoFilesHint = "No pictures in the folder yet. OPEN FOLDER shows you where to put them";
        public const string FilesHint = "The pictures in the folder";
        public const string BrowserHint = "A JPG, a PNG or a WebP. It stays on this device: nothing is sent anywhere";
        public const string BrowserPadHint = "A browser opens your files for a tap, a click or ENTER only, not for a gamepad";
        public const string FileHint = "A JPG or a PNG from this computer";

        public const string Reading = "Reading the picture...";
        public const string NotAPicture = "That file is not a picture this can read";
        public const string TooBig = "That picture is too big (25 MB at most)";
        public const string Failed = "That picture could not be read. Try a smaller one";
        public const string CannotOpen = "This page cannot open pictures";
        public const string NotKept = "It could not be kept: it is on the board until you leave the game";

        /// <summary>What to say about a picture that is on its way or did not come, or null.</summary>
        public static string State(PictureState state)
        {
            switch (state)
            {
                case PictureState.Reading: return Reading;
                case PictureState.NotAPicture: return NotAPicture;
                case PictureState.TooBig: return TooBig;
                case PictureState.Failed: return Failed;
                case PictureState.CannotOpen: return CannotOpen;
                default: return null;
            }
        }

        /// <summary>Whether it is bad news, to say in the warning colour.</summary>
        public static bool IsTrouble(PictureState state)
        {
            return state == PictureState.NotAPicture || state == PictureState.TooBig || state == PictureState.Failed || state == PictureState.CannotOpen;
        }

        /// <summary>The label of the row that opens the file window, and the line in the empty square.</summary>
        public const string Choose = "CHOOSE A PICTURE";
        public const string ChooseAgain = "ANOTHER PICTURE";
        public const string Empty = "YOUR PICTURE\nGOES HERE";

        #endregion

        /// <summary>The lines above, for checks that every one of them fits.</summary>
        public static readonly string[] Hints =
        {
            OwnPictureHint, OwnPictureAgainHint, ResetHint, ResetArmedHint, ResetDoneHint, HatPairsHint, NoHatHint, NoStyleHint, BootsHint, ClothesHint, ClothesWaitHint, SkinWaitHint, NoTrimHint,
            FitHint, FitTouchHint, NeedPicture, TurnHint, FlipHint, AcrossFullHint, AlongFullHint, UseHint, CancelHint, FolderHint, NoFilesHint, FilesHint, BrowserHint, BrowserPadHint, FileHint, Reading,
            NotAPicture, TooBig, Failed, CannotOpen, NotKept
        };
    }
}
