using System;
using Shredsquatch.UI.Layout;

namespace Shredsquatch.MiniGames
{
    /// <summary>What is said while somebody fishes. Constants, or made once when a fish is out of the water. Engine-free.</summary>
    public static class FishingText
    {
        public const string You = "YOUR KG", ToWin = "KG TO WIN";

        public const string Wiggle = "WIGGLE THE BAIT!";
        public const string Slower = "SLOWER! TAP... TAP... TAP";
        public const string Coming = "A SHADOW! KEEP IT UP!";
        public const string Wait = "IT SNIFFS AT IT... WAIT!";
        public const string Bite = "A BITE! PRESS NOW!";
        public const string TooSoon = "TOO SOON! IT SWAM OFF";
        public const string TooLate = "TOO LATE! BAIT GONE!";
        public const string Reel = "REEL IT IN!";
        public const string LetOut = "IT PULLS! LET GO!";
        public const string Tighter = "KEEP THE LINE TIGHT!";
        public const string Snapped = "THE LINE SNAPPED!";
        public const string Slipped = "IT SHOOK OFF THE HOOK!";
        public const string TimeUp = "TIME IS UP!";
        public const string Boot = "AN OLD BOOT! HA!";

        // The big button
        public const string Tap = "TAP TO WIGGLE";
        public const string Still = "DO NOT PRESS YET";
        public const string Press = "PRESS!";
        public const string Hold = "HOLD TO REEL";
        public const string LetGo = "LET GO!";

        private const string Full = "THAT IS ENOUGH! ANY MORE?";
        private const string LastOne = "TIME IS UP: LAND THIS ONE!";

        private static readonly string[] Seconds = new string[(int)FishingGame.PlaySeconds + 2];

        /// <summary>The smaller line: the clock, or that it is enough already.</summary>
        public static string Hint(float left, bool full, bool fighting)
        {
            if (left <= 0f) return fighting ? LastOne : null;
            // Said once in a while beside the clock, which has to be seen too
            if (full && left > 12f && (int)left % 10 >= 6) return Full;
            int whole = (int)left + 1;
            if (whole >= Seconds.Length) whole = Seconds.Length - 1;
            return Seconds[whole] ?? (Seconds[whole] = whole == 1 ? "1 SECOND LEFT" : whole + " SECONDS LEFT");
        }

        public static string Caught(FishingCatch fish, int grams, bool best)
        {
            if (fish == FishingCatch.Boot) return Boot;
            string name = FishingKinds.Name(fish) + "! " + UiText.Kilos(grams) + "!";
            return grams >= 5000 ? "WOW! " + name : best ? name + " BIGGEST!" : name;
        }

        /// <summary>"12.4" from grams, rounded down, for the big figures on the sides' panels: their unit is in the names.</summary>
        public static string Total(int grams) => UiText.Number(Math.Max(0, grams) / 1000) + "." + UiText.Number(Math.Max(0, grams) / 100 % 10);
    }
}
