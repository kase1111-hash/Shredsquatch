using System;
using Shredsquatch.Art;
using Shredsquatch.Core;

namespace Shredsquatch.MiniGames
{
    /// <summary>A game the ride stops for. Append only: a kept run has them in its mask by number (MiniGameVisit).</summary>
    public enum MiniGameKind
    {
        None = 0,
        /// <summary>On the lake, with a director and a page of its own (CurlingDirector).</summary>
        Curling = 1,
        /// <summary>On the lake, beside the fishing village.</summary>
        IceFishing = 2,
        // In the lodge's game corner
        Darts = 3,
        Marshmallow = 4,
        Shuffleboard = 5
    }

    public enum MiniGameOutcome
    {
        Lost = 0,
        Even = 1,
        Won = 2
    }

    /// <summary>What happened in a game since it was last asked: for the sounds (MiniGameSounds), the page and the pay.</summary>
    [Flags]
    public enum MiniGameNews
    {
        None = 0,
        /// <summary>A dart leaves a hand.</summary>
        Throw = 1,
        /// <summary>...and sticks.</summary>
        Thud = 2,
        /// <summary>...in the middle.</summary>
        Bullseye = 4,
        /// <summary>A fish has the hook (or plays with it).</summary>
        Bite = 8,
        /// <summary>One click of the reel.</summary>
        Reel = 16,
        /// <summary>A fish comes up through the hole.</summary>
        Splash = 32,
        /// <summary>The line broke.</summary>
        Snap = 64,
        /// <summary>The marshmallow caught fire.</summary>
        Flare = 128,
        /// <summary>A puck is let go.</summary>
        Slide = 256,
        /// <summary>Two pucks meet (MiniGameView.Force says how hard).</summary>
        Knock = 512,
        /// <summary>The button was let go too soon to do anything.</summary>
        TooShort = 1024,
        /// <summary>It is the player's turn.</summary>
        YourTurn = 2048,
        /// <summary>Something went well.</summary>
        Good = 4096,
        /// <summary>...or did not.</summary>
        Poor = 8192,

        /// <summary>
        /// Something counted, and Result says how it stands: from the first of these on this place has had its game,
        /// and what has been done so far stays done (GameManager.NoteMiniGame), whether the player goes on or not.
        /// </summary>
        Scored = 16384,

        // MiniGameSession's own; a game says neither
        /// <summary>It was played to its end, and is to be paid for. Comes once a game.</summary>
        Finished = 32768,
        /// <summary>3, 2 or 1 has just come up.</summary>
        Count = 65536
    }

    /// <summary>What the player does with a game: a direction, a drag, and one big button.</summary>
    public struct MiniGameInput
    {
        /// <summary>The direction held, -1 to 1 each way (+ right, + up).</summary>
        public float X, Y;

        /// <summary>How far a finger or the mouse was dragged since the last step, as a share of the screen's height (+ right, + up).</summary>
        public float DragX, DragY;

        public bool Button;
    }

    /// <summary>How a game went, or how it stands: a game in progress says so too.</summary>
    public struct MiniGameResult
    {
        public MiniGameKind Kind;
        public MiniGameOutcome Outcome;

        /// <summary>The player's score, in the game's own points; grams of fish on the ice.</summary>
        public int Score;

        /// <summary>...and what it was measured against: the other side's, or the one to reach.</summary>
        public int Against;

        /// <summary>Ice fishing: the heaviest fish landed (grams), and what it was. 0 with none.</summary>
        public int BestGrams, BestKind;

        /// <summary>Darts: the player has hit the middle.</summary>
        public bool Bullseye;
    }

    /// <summary>One side's panel on the page.</summary>
    public struct MiniGameTally
    {
        /// <summary>Whose, or what: "YOU", "TO WIN". Null leaves the panel out.</summary>
        public string Name;
        public string Value;

        /// <summary>Darts, pucks or marshmallows still to come, and how many there were: small marks under the value. 0 of 0 draws none.</summary>
        public int Left, Of;

        public MiniGameTally(string name, string value, int left = 0, int of = 0)
        {
            Name = name;
            Value = value;
            Left = left;
            Of = of;
        }
    }

    /// <summary>
    /// What the one page of all the games shows. Told every frame, so its words are constants or made when they
    /// change (MiniGameText.Number keeps the small numbers).
    /// </summary>
    public struct MiniGameView
    {
        /// <summary>The line across the top, and a smaller one under it (or null).</summary>
        public string Headline, Hint;

        public MiniGameTally Player, Other;

        /// <summary>What the big button would do now; null while it does nothing.</summary>
        public string Button;

        /// <summary>The bar, 0 to 1, with its green part. Not drawn without HasBar.</summary>
        public bool HasBar;
        public float Bar, GreenFrom, GreenTo;

        /// <summary>How hard the last Thud, Splash, Slide or Knock was, 0 to 1: its loudness.</summary>
        public float Force;
    }

    /// <summary>
    /// The inside of one game: its rules, its clock and what is to be seen. It knows nothing of cards, questions and
    /// countdowns (MiniGameSession), of the run or of the engine. The same seed and the same input give the same
    /// game, and how the time is cut into steps must not decide it. Nothing in here makes garbage once begun.
    /// </summary>
    public interface IMiniGame
    {
        MiniGameKind Kind { get; }

        /// <summary>A new game, from the very start. It is stepped from now on.</summary>
        void Begin(Difficulty difficulty, int seed);

        /// <summary>Let time go by.</summary>
        void Step(float seconds, in MiniGameInput input);

        /// <summary>
        /// A question came up or the player looked away: whatever the button was held for is put down, and nothing
        /// comes of it. The next step's button is a new press.
        /// </summary>
        void Drop();

        /// <summary>The last of it lies still. It is stepped a little longer, with nothing held.</summary>
        bool Over { get; }

        /// <summary>How it stands, or how it went.</summary>
        MiniGameResult Result { get; }

        /// <summary>What happened since this was last asked.</summary>
        MiniGameNews TakeNews();

        /// <summary>What the page shows. It comes in empty.</summary>
        void Tell(ref MiniGameView view);

        /// <summary>
        /// Where the picture is taken from, in the space of the game's set (IMiniGameSet.Root): y up. tall: a phone held upright.
        /// </summary>
        void Stage(bool tall, out Vec3 eye, out Vec3 look, out float fieldOfView);
    }
}
