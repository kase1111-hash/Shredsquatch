using Shredsquatch.UI.Layout;

namespace Shredsquatch.MiniGames
{
    /// <summary>What is said while marshmallows are toasted. Short, for somebody who has only just learnt to read. Engine-free.</summary>
    public static class ToastText
    {
        // What there is to do, in this order (ToastGame.Say), to somebody with a finger and to somebody with keys or a pad
        public const string HoldTheButton = "HOLD THE BUTTON TO TURN";
        public const string HoldTheKey = "HOLD SPACE OR (A) TO TURN";
        public const string Nearer = "NEARER TO THE FIRE";
        public const string Back = "BACK A LITTLE";
        public const string JustRight = "PERFECT! KEEP TURNING";
        public const string PullOut = "GOLDEN! PULL IT OUT";
        public const string Finished = "DONE! PULL IT OUT";
        public const string Burns = "FIRE! BLOW IT OUT!";
        public const string Next = "A FRESH ONE!";
        public const string TimeUp = "TIME IS UP!";
        public const string Done = "ALL THREE TOASTED!";

        public const string Perfect = "PERFECT! ";
        public const string Fine = "MMM! ";
        public const string Pale = "STILL PALE: ";
        public const string Black = "A LITTLE BLACK: ";
        public const string SoSo = "NOT BAD: ";

        // The big button
        public const string HoldToTurn = "HOLD TO TURN";
        public const string Blow = "BLOW!";

        // The bar's two ends
        public const string Cold = "COLD";
        public const string Hot = "HOT";

        public const string ToWin = "TO WIN";

        private static readonly string[] Seconds = new string[(int)ToastGame.PlaySeconds + 2];

        public static string Clock(float left)
        {
            if (left <= 0f) return null;
            int whole = (int)left + 1;
            if (whole >= Seconds.Length) whole = Seconds.Length - 1;
            return Seconds[whole] ?? (Seconds[whole] = whole == 1 ? "1 SECOND LEFT" : whole + " SECONDS LEFT");
        }

        /// <summary>One has come out: how it was, and what it is worth. Made once a marshmallow.</summary>
        public static string Out(int points, float average, float middle)
        {
            string how = points >= 95 ? Perfect : points >= 80 ? Fine : points >= 60 ? SoSo : average < middle ? Pale : Black;
            return how + UiText.Number(points);
        }
    }
}
