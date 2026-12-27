namespace Shredsquatch.UI
{
    /// <summary>
    /// Every line the game says to a player riding with the on-screen touch controls, in place of
    /// the keys and gamepad names: the first-runs tutorial, the throwing toys' hints, the menus'
    /// footers and what a row that takes two taps says after the first. The prompts fit the HUD's
    /// prompt panel (two lines of 28 px text, each line at most 58 characters, under its 840 px);
    /// the footers are one line each of at most 72 characters, which a tall screen wraps.
    /// TutorialPrompts, ToyHints and GameFlowUI pick these while ControlScheme.Touch is on.
    /// Engine-free.
    /// </summary>
    public static class TouchText
    {
        // The first-runs tutorial (TutorialPrompts), step by step
        public const string TutorialSteer = "Slide your left thumb to steer, hold it out wide to carve\nPush it up, or hold JUMP, to tuck and go faster";
        public const string TutorialJump = "Tap JUMP for a small hop, hold it for a big jump\nOn a kicker, let go in the green band at the lip";
        public const string TutorialAir = "In the air: slide sideways to spin, hold GRAB\nPush up or down to flip. Rodeos need a gamepad";
        public const string TutorialTrees = "Trees and rocks: brush past slowly, or wipe out at speed\nPull the stick down to brake";

        /// <summary>On the first box or rail: steering balances, in short nudges (held, it tips the rider off).</summary>
        public const string TutorialBalance = "Sliding! Nudge the stick a little and early\nto keep the BALANCE marker in the middle";

        // The throwing toys' hints (ToyHints). There is no crosshair button on the screen, so the
        // throw hint teaches throwing, aiming and the view only
        public const string ToyThrow = "THROW: tap short, hold far. Drag it to aim";
        public const string ToyView = "VIEW changes the view";
        public const string ToyStun = "Hold THROW and drag to look back\nA long throw at the Sasquatch dazes it";

        /// <summary>THROW's label while a finger on it drags the view round to aim.</summary>
        public const string AimLabel = "AIM";

        // The menus' footers (GameFlowUI): the title's controls and toys, and how to work each page
        public const string TitleControls = "Thumb: steer, up tucks, down brakes    JUMP: tap to hop, hold for more";
        public const string TitleToyControls = "Drag to look    THROW: tap short, hold far, drag to aim    VIEW: camera";
        public const string TitleNav = "Tap to choose      Tap < or > to change it";
        public const string PauseNav = "Tap RESUME to ride on      RESTART and END RUN take two taps";
        public const string ResultsNav = "Tap RIDE AGAIN or MENU";
        public const string ReceiptNav = "Drag a long slip to read it      Tap CONTINUE to ride on";
        public const string CreditsNav = "Hold the screen to go faster";
        public const string GearNav = "Tap < or > to change a design, a button to open its page";
        public const string HatNav = "Tap < or > to change the hat, a colour to mix your own";
        public const string HairNav = "Tap < or > to change the hair, the colour to mix your own";
        public const string GoggleNav = "Tap < or > to change the goggles, a colour to mix your own";
        public const string GloveNav = "Tap < or > to change the gloves, a colour to mix your own";
        public const string BootsNav = "Tap a colour to mix your own";
        public const string ClothesNav = "Tap < or > to change a style, a colour to mix your own";
        public const string RideNav = "Tap < or > to change the ride, a colour to mix your own";
        public const string ShopNav = "Tap a button to choose";
        public const string TintNav = "Drag on the wheel and along the bars";
        public const string PictureNav = "USE IT keeps the picture      CANCEL leaves the board as it was";
        public const string CurlingNav = "Drag: point your stone     Hold the big button: throw and sweep";
        public const string MiniGameNav = "Drag: move     Hold the big button";
        public const string FilmNav = "Drag: look round     Two fingers: nearer, farther";
        public const string GlossaryNav = "Tap a word to see it";
        public const string CardNav = "Tap NEXT or PREVIOUS, or ALL WORDS for the list";
        public const string SettingsNav = "Tap < or > to change a setting, or a bar's left or right side";

        // The rows that end something take two taps (GameFlowUI): the first arms the row and it
        // says this in place of its name, the second, within a few seconds, does what it says
        public const string ConfirmRestart = "TAP AGAIN TO RESTART";
        public const string ConfirmEnd = "TAP AGAIN TO END RUN";

        /// <summary>QUIT and RESET share their rows with RIDE and BACK, which leaves them no room to say what for.</summary>
        public const string ConfirmQuit = "TAP AGAIN";
        public const string ConfirmReset = "TAP AGAIN";

        /// <summary>The lines above, for checks that every one of them fits.</summary>
        public static readonly string[] Prompts =
        {
            TutorialSteer, TutorialJump, TutorialAir, TutorialTrees, TutorialBalance, ToyThrow, ToyView, ToyStun
        };

        public static readonly string[] Footers =
        {
            TitleControls, TitleToyControls, TitleNav, PauseNav, ResultsNav, SettingsNav, ReceiptNav, CreditsNav,
            GearNav, HatNav, HairNav, GoggleNav, GloveNav, BootsNav, ClothesNav, RideNav, ShopNav, TintNav, PictureNav, CurlingNav, MiniGameNav,
            GlossaryNav, CardNav
        };

        /// <summary>What the rows that take two taps say after the first, for checks on them.</summary>
        public static readonly string[] Confirms = { ConfirmRestart, ConfirmEnd, ConfirmQuit, ConfirmReset };

        /// <summary>A line as the keys and gamepad say it, or as touch does.</summary>
        public static string Pick(bool touch, string keys, string touchLine)
        {
            return touch ? touchLine : keys;
        }
    }
}
