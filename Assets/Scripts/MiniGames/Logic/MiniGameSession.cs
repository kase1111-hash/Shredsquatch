using System;
using System.Collections.Generic;
using Shredsquatch.Core;

namespace Shredsquatch.MiniGames
{
    public enum MiniGamePhase
    {
        /// <summary>The card that says what there is to play and how: PLAY or RIDE ON.</summary>
        Card = 0,
        Play = 1,
        /// <summary>It is over: the score, and RIDE ON.</summary>
        Result = 2,
        /// <summary>3, 2, 1 over the view the rider had.</summary>
        Countdown = 3,
        /// <summary>The run goes on.</summary>
        Done = 4
    }

    /// <summary>
    /// What is the same round every mini game, from its card to the countdown: which one is picked, the question
    /// before leaving, the wait for a player who looked away, the score, and another one if there is one. The game
    /// itself is an IMiniGame. The caller gives it the time that went by (unscaled: the run stands still) and what
    /// the player holds, and shows what it says. Engine-free; makes no garbage while a game is on.
    /// </summary>
    public sealed class MiniGameSession
    {
        /// <summary>After the last throw, before the score covers it.</summary>
        public const float SettleSeconds = 1.2f;
        public const float CountSeconds = 0.7f;
        public const int CountFrom = 3;

        private readonly List<IMiniGame> _offered = new List<IMiniGame>(4);
        private Difficulty _difficulty;
        private int _seed;
        private int _picked;
        private MiniGameNews _news;
        private float _inPhase, _settled;
        private int _counted;       // beats of the countdown gone by
        private bool _armed;        // the button has been seen up since the game began or was held up

        public MiniGamePhase Phase { get; private set; } = MiniGamePhase.Done;

        /// <summary>Seconds since the phase began.</summary>
        public float InPhase => _inPhase;

        /// <summary>LEAVE THE GAME? is up: everything waits for the answer.</summary>
        public bool Asking { get; private set; }

        /// <summary>The player looked away (another tab, a call): everything waits for a tap.</summary>
        public bool Waiting { get; private set; }

        /// <summary>The game on the card, being played, or just over. Null when nothing is offered.</summary>
        public IMiniGame Game => _picked < _offered.Count ? _offered[_picked] : null;

        /// <summary>...and which it is.</summary>
        public MiniGameKind Kind => Game != null ? Game.Kind : MiniGameKind.None;

        /// <summary>The games on the card, in their order, and the one that is picked.</summary>
        public IReadOnlyList<IMiniGame> Offered => _offered;
        public int Picked => _picked;

        /// <summary>The game that was on last was played to its end.</summary>
        public bool PlayedOut { get; private set; }

        /// <summary>The game is on, and no question over it.</summary>
        public bool Playing => Phase == MiniGamePhase.Play && !Asking && !Waiting;

        /// <summary>3, 2, 1 while it counts down, else 0.</summary>
        public int CountShown => Phase == MiniGamePhase.Countdown ? Math.Max(1, CountFrom - (int)(_inPhase / CountSeconds)) : 0;

        /// <summary>Put the card up, with one game on it or with a choice. Those that have been played here already are the caller's to leave out.</summary>
        public void Begin(Difficulty difficulty, int seed, params IMiniGame[] games)
        {
            _offered.Clear();
            for (int i = 0; i < games.Length; i++)
            {
                if (games[i] != null) _offered.Add(games[i]);
            }
            _difficulty = difficulty;
            _seed = seed;
            _picked = 0;
            _news = MiniGameNews.None;
            Asking = Waiting = PlayedOut = false;
            Enter(_offered.Count > 0 ? MiniGamePhase.Card : MiniGamePhase.Done);
        }

        /// <summary>No game any more.</summary>
        public void Clear()
        {
            _offered.Clear();
            _picked = 0;
            _news = MiniGameNews.None;
            Asking = Waiting = false;
            Enter(MiniGamePhase.Done);
        }

        /// <summary>Another of the games on the card.</summary>
        public void Pick(int index)
        {
            if (Phase == MiniGamePhase.Card && index >= 0 && index < _offered.Count) _picked = index;
        }

        /// <summary>PLAY on the card.</summary>
        public void Play()
        {
            if (Phase != MiniGamePhase.Card || Game == null) return;
            PlayedOut = false;
            // Each of the lodge's games has its own luck
            Game.Begin(_difficulty, unchecked(_seed + (int)Game.Kind * 7919));
            Enter(MiniGamePhase.Play);
        }

        /// <summary>There is another game here after this one.</summary>
        public bool MayGoOn => Phase == MiniGamePhase.Result && _offered.Count > 1;

        /// <summary>From the score to the card again, with the games that are left.</summary>
        public void Another()
        {
            if (!MayGoOn) return;
            _offered.RemoveAt(_picked);
            _picked = 0;
            Enter(MiniGamePhase.Card);
        }

        /// <summary>
        /// RIDE ON or the leave key. From the card and from the score the ride begins again at once; in the middle
        /// of a game it asks first, and asking twice takes the question back. One that is over goes to its score.
        /// </summary>
        public void Leave()
        {
            if (Phase == MiniGamePhase.Card || Phase == MiniGamePhase.Result) Enter(MiniGamePhase.Countdown);
            else if (Phase != MiniGamePhase.Play) return;
            else if (Game.Over) Finish();
            else Ask(!Asking);
        }

        /// <summary>LEAVE THE GAME? answered.</summary>
        public void Answer(bool leave)
        {
            if (!Asking) return;
            Ask(false);
            if (leave) Enter(MiniGamePhase.Countdown);
        }

        private void Ask(bool asking)
        {
            Asking = asking;
            PutDown();
        }

        /// <summary>The player looked away, or came back.</summary>
        public void Wait(bool waiting)
        {
            if (waiting && Phase == MiniGamePhase.Done) return;
            Waiting = waiting;
            PutDown();
        }

        private void PutDown()
        {
            _armed = false;
            if (Phase == MiniGamePhase.Play && Game != null) Game.Drop();
        }

        /// <summary>What happened since this was last asked: the game's news and the session's own.</summary>
        public MiniGameNews TakeNews()
        {
            MiniGameNews news = _news;
            _news = MiniGameNews.None;
            return news;
        }

        /// <summary>What the page shows of the game.</summary>
        public void Tell(out MiniGameView view)
        {
            view = default;
            if (Phase == MiniGamePhase.Play || Phase == MiniGamePhase.Result) Game.Tell(ref view);
        }

        /// <summary>Let time go by with this held.</summary>
        public void Advance(float seconds, in MiniGameInput input)
        {
            if (Phase == MiniGamePhase.Done || Asking || Waiting || !(seconds > 0f)) return;

            _inPhase += seconds;
            if (Phase == MiniGamePhase.Play)
            {
                StepGame(seconds, input);
            }
            else if (Phase == MiniGamePhase.Countdown)
            {
                int count = (int)(_inPhase / CountSeconds);
                if (count >= CountFrom) Enter(MiniGamePhase.Done);
                else if (count > _counted) _news |= MiniGameNews.Count;
                _counted = count;
            }
        }

        private void StepGame(float seconds, in MiniGameInput input)
        {
            bool over = Game.Over;
            MiniGameInput held = over ? default : input;
            // The press that started the game, or answered the question, is no throw
            if (!input.Button) _armed = true;
            held.HeldOver = held.Button && !_armed;
            held.Button = held.Button && _armed;
            Game.Step(seconds, in held);
            _news |= Game.TakeNews() & ~(MiniGameNews.Finished | MiniGameNews.Count);
            if (!over) return;

            _settled += seconds;
            if (_settled >= SettleSeconds) Finish();
        }

        private void Finish()
        {
            PlayedOut = true;
            _news |= MiniGameNews.Finished;
            Enter(MiniGamePhase.Result);
        }

        private void Enter(MiniGamePhase phase)
        {
            Phase = phase;
            _inPhase = _settled = 0f;
            _counted = 0;
            _armed = false;
            if (phase == MiniGamePhase.Countdown) _news |= MiniGameNews.Count;
        }
    }
}
