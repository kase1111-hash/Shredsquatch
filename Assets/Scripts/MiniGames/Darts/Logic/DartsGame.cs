using System;
using Shredsquatch.Art;
using Shredsquatch.Core;

namespace Shredsquatch.MiniGames
{
    public enum DartsPhase
    {
        /// <summary>Whoever's turn it is comes up to the line, and the board is cleared.</summary>
        StepUp = 0,
        Aim = 1,
        Flight = 2,
        /// <summary>It sticks, and says what it is worth.</summary>
        Landed = 3,
        /// <summary>All three are in: what they made together.</summary>
        Total = 4,
        Over = 5
    }

    /// <summary>Where a dart went, metres from the board's middle, and what it made.</summary>
    public struct DartsHit
    {
        public float X, Y;
        public int Score;
    }

    /// <summary>
    /// Darts against the regular: three rounds of three each, the regular first, so that the player always knows
    /// what the last darts have to make. The player leans the dart to the middle, holds to steady the hand and lets
    /// go to throw; the dart goes exactly where the hand pointed. Space: the origin on the floor at the line, x to the right, y
    /// up, z to the board (DartsBoard). Engine-free, and no garbage but for a line of text at the end of a turn.
    /// </summary>
    public sealed class DartsGame : IMiniGame
    {
        public const int Rounds = 3, Each = 3;

        public const float FlightSeconds = 0.28f;
        private const float RegularStepsUp = 1.0f, PlayerStepsUp = 0.75f, RegularAims = 0.62f, LandedSeconds = 0.55f, TotalSeconds = 1.35f;

        /// <summary>The regular's turn goes by this much faster while the button is held.</summary>
        public const float Hurry = 2.6f;

        /// <summary>Held for less than this it is no throw, and says so for a while (s).</summary>
        public const float ShortestHold = 0.16f;
        private const float ToldSeconds = 1.6f;

        /// <summary>The bar runs full in this long (s).</summary>
        private const float BarSeconds = DartsHand.SettleSeconds + DartsHand.TireSeconds;

        private readonly DartsHit[] _hits = new DartsHit[Each];
        private ArtRandom _random;
        private DartsHand _hand;
        private MiniGameNews _news;
        private int _mine, _his;
        private bool _bullseye;
        private bool _fresh;        // the button has been seen up since the last throw
        private float _told;
        private int _need = int.MinValue;
        private string _needText, _totalText;

        public MiniGameKind Kind => MiniGameKind.Darts;

        public DartsLevel Level { get; private set; }
        public DartsPhase Phase { get; private set; }

        /// <summary>Seconds since the phase began.</summary>
        public float InPhase { get; private set; }

        /// <summary>The player's turn, not the regular's.</summary>
        public bool MyTurn { get; private set; }

        /// <summary>1 to 3.</summary>
        public int Round { get; private set; }

        /// <summary>How many of this turn's darts have left the hand, the one in the air included.</summary>
        public int Thrown { get; private set; }

        /// <summary>Where dart i of this turn stuck, or will.</summary>
        public DartsHit Hit(int i) => _hits[i];

        /// <summary>How long the button has been held (s), 0 when it is not.</summary>
        public float Held { get; private set; }

        /// <summary>Where the player's dart would go now.</summary>
        public float AimX { get; private set; }
        public float AimY { get; private set; }

        public bool Aiming => MyTurn && Phase == DartsPhase.Aim;
        public bool Hurrying { get; private set; }

        public bool Over => Phase == DartsPhase.Over;

        public MiniGameResult Result => new MiniGameResult
        {
            Kind = MiniGameKind.Darts,
            Outcome = _mine > _his ? MiniGameOutcome.Won : _mine == _his ? MiniGameOutcome.Even : MiniGameOutcome.Lost,
            Score = _mine, Against = _his, Bullseye = _bullseye
        };

        public void Begin(Difficulty difficulty, int seed)
        {
            Level = DartsLevel.For(difficulty);
            _random = new ArtRandom(seed);
            for (int i = 0; i < 4; i++) _random.Next();
            _news = MiniGameNews.None;
            _mine = _his = 0;
            _bullseye = _fresh = false;
            _told = 0f;
            _need = int.MinValue;
            _needText = _totalText = null;
            Round = 1;
            Turn(false);
        }

        private void Turn(bool mine)
        {
            MyTurn = mine;
            Thrown = 0;
            if (mine) _news |= MiniGameNews.YourTurn;
            Enter(DartsPhase.StepUp);
        }

        private void Enter(DartsPhase phase)
        {
            Phase = phase;
            InPhase = 0f;
            Held = 0f;
            if (phase != DartsPhase.Aim || !MyTurn) return;
            _hand.Take(ref _random);
            _hand.Point(Level, 0f, out float x, out float y);
            AimX = x;
            AimY = y;
        }

        public void Drop()
        {
            Held = 0f;
            _fresh = false;
            Hurrying = false;
        }

        public void Step(float seconds, in MiniGameInput input)
        {
            if (!input.Button) _fresh = true;
            bool button = input.Button && _fresh;

            // A press that hurried the regular along is not the hold for the player's first dart
            Hurrying = button && !MyTurn && !Over;
            if (Hurrying) seconds *= Hurry;
            _told = Math.Max(0f, _told - seconds);

            if (Aiming)
            {
                Aim(seconds, input, button);
                return;
            }
            if (button && !Hurrying) _fresh = false;

            while (seconds > 0f && !Over && !Aiming)
            {
                float left = Length() - InPhase;
                if (seconds < left)
                {
                    InPhase += seconds;
                    return;
                }
                seconds -= Math.Max(0f, left);
                Next();
            }
            if (Over) InPhase += seconds;
        }

        private void Aim(float seconds, in MiniGameInput input, bool button)
        {
            // What the hand did up to now counts for a dart let go now
            float height = 2f * DartsBoard.FaceZ * MathF.Tan(0.5f * _viewDegrees * MathF.PI / 180f);
            _hand.Step(seconds, input.X, input.Y, input.DragX * height, input.DragY * height);
            InPhase += seconds;

            bool letGo = !button && Held > 0f;
            if (button) Held += seconds;
            _hand.Point(Level, Held, out float x, out float y);
            AimX = x;
            AimY = y;
            if (!letGo) return;

            if (Held < ShortestHold)
            {
                Held = 0f;
                _told = ToldSeconds;
                _news |= MiniGameNews.TooShort;
                return;
            }
            Throw(x, y);
        }

        private void Throw(float x, float y)
        {
            _hits[Thrown] = new DartsHit { X = x, Y = y, Score = DartsBoard.Score(x, y) };
            Thrown++;
            // Not when the regular throws: a button that hurries him stays held through his turn
            if (MyTurn) _fresh = false;
            _told = 0f;
            _news |= MiniGameNews.Throw;
            Enter(DartsPhase.Flight);
        }

        private float Length()
        {
            switch (Phase)
            {
                case DartsPhase.StepUp: return MyTurn ? PlayerStepsUp : RegularStepsUp;
                case DartsPhase.Aim: return RegularAims;
                case DartsPhase.Flight: return FlightSeconds;
                case DartsPhase.Landed: return LandedSeconds;
                default: return TotalSeconds;
            }
        }

        private void Next()
        {
            switch (Phase)
            {
                case DartsPhase.StepUp:
                    Enter(DartsPhase.Aim);
                    break;
                case DartsPhase.Aim:
                    // Only the regular's ends by itself
                    float away = Level.Spread * MathF.Sqrt(-2f * MathF.Log(1f - _random.Next())), turn = 2f * MathF.PI * _random.Next();
                    away = Math.Min(away, DartsHand.LeanMost);
                    Throw(away * MathF.Cos(turn), away * MathF.Sin(turn));
                    break;
                case DartsPhase.Flight:
                    Land();
                    break;
                case DartsPhase.Landed:
                    Enter(DartsPhase.Aim);
                    break;
                default:
                    if (!MyTurn) Turn(true);
                    else if (Round < Rounds)
                    {
                        Round++;
                        Turn(false);
                    }
                    else Enter(DartsPhase.Over);
                    break;
            }
        }

        private void Land()
        {
            int score = _hits[Thrown - 1].Score;
            _news |= MiniGameNews.Thud;
            if (MyTurn)
            {
                _mine += score;
                _news |= MiniGameNews.Scored;
                if (score == DartsBoard.Bullseye)
                {
                    _bullseye = true;
                    _news |= MiniGameNews.Bullseye;
                }
                else if (score == 0) _news |= MiniGameNews.Poor;
            }
            else
            {
                _his += score;
            }

            if (Thrown < Each)
            {
                Enter(DartsPhase.Landed);
                return;
            }
            int total = 0;
            for (int i = 0; i < Each; i++) total += _hits[i].Score;
            _totalText = DartsText.Total(MyTurn, total);
            Enter(DartsPhase.Total);
        }

        public MiniGameNews TakeNews()
        {
            MiniGameNews news = _news;
            _news = MiniGameNews.None;
            return news;
        }

        /// <summary>The button may be let go: the hand is as steady as it gets.</summary>
        public bool IsSteady => Aiming && Held >= DartsHand.SettleSeconds && Held <= DartsHand.SettleSeconds + Level.SteadyFor;

        public void Tell(ref MiniGameView view)
        {
            view.Player = new MiniGameTally(MiniGameText.You, MiniGameText.Number(_mine), MyTurn && !Over ? Each - Thrown : 0, Each);
            view.Other = new MiniGameTally(DartsText.Regular, MiniGameText.Number(_his), MyTurn || Over ? 0 : Each - Thrown, Each);
            view.Force = Thrown > 0 && _hits[Thrown - 1].Score > 0 ? 0.8f : 0.45f;
            view.Hint = Hint();

            int score = Thrown > 0 ? _hits[Thrown - 1].Score : 0;
            switch (Phase)
            {
                case DartsPhase.StepUp:
                    view.Headline = MyTurn ? DartsText.YourTurn : DartsText.RegularsTurn;
                    break;
                case DartsPhase.Aim:
                    view.Headline = !MyTurn ? DartsText.RegularsTurn : _told > 0f ? DartsText.HoldLonger : Held <= 0f ? DartsText.Lean
                        : Held < DartsHand.SettleSeconds ? DartsText.Steady : IsSteady ? DartsText.LetGoNow : DartsText.Tired;
                    break;
                case DartsPhase.Landed:
                    view.Headline = DartsText.Points(score);
                    break;
                case DartsPhase.Total:
                    view.Headline = InPhase < 0.55f ? DartsText.Points(score) : _totalText;
                    break;
                case DartsPhase.Over:
                    view.Headline = _totalText;
                    break;
            }

            if (!MyTurn) view.Button = DartsText.HoldToHurry;
            else if (Phase == DartsPhase.Aim) view.Button = Held > 0f ? DartsText.LetGo : DartsText.Hold;

            view.HasBar = Aiming;
            view.Bar = Math.Min(1f, Held / BarSeconds / 1.2f);
            view.GreenFrom = DartsHand.SettleSeconds / BarSeconds / 1.2f;
            view.GreenTo = Math.Min(1f, (DartsHand.SettleSeconds + Level.SteadyFor) / BarSeconds / 1.2f);
        }

        // Which round it is, and at the end what it takes
        private string Hint()
        {
            if (Over) return null;
            if (Round < Rounds || !MyTurn) return DartsText.RoundOf(Round);
            int need = _his - _mine + 1;
            if (need != _need)
            {
                _need = need;
                _needText = DartsText.Need(need, Each - Thrown);
            }
            return _needText;
        }

        #region The camera

        // As last asked for: a drag moves the dart on the board as far as the finger moves on the screen
        private float _viewDegrees = 25f;

        public void Stage(bool tall, out Vec3 eye, out Vec3 look, out float fieldOfView)
        {
            if (!MyTurn && !(Phase == DartsPhase.Total && InPhase > 0.35f))
            {
                // From beside and behind the regular: who throws, and what at
                eye = tall ? new Vec3(-1.50f, 1.82f, -1.90f) : new Vec3(-1.80f, 1.74f, -0.80f);
                look = tall ? new Vec3(0.24f, 1.05f, 1.0f) : new Vec3(0.12f, 1.42f, 1.3f);
                fieldOfView = tall ? 62f : 46f;
                return;
            }
            if (Phase == DartsPhase.Over)
            {
                eye = tall ? new Vec3(0.35f, 1.75f, -2.00f) : new Vec3(-0.95f, 1.66f, -1.15f);
                look = tall ? new Vec3(0.52f, 1.10f, 1.9f) : new Vec3(0.45f, 1.28f, 1.9f);
                fieldOfView = tall ? 66f : 42f;
                return;
            }

            // Eye to eye with the board. All three in: a step nearer, to see them
            bool near = Phase == DartsPhase.Total;
            eye = near ? new Vec3(0f, DartsLook.Eye.Y, 0.75f) : DartsLook.Eye;
            look = new Vec3(0f, tall ? 1.60f : 1.665f, DartsBoard.Distance);
            fieldOfView = tall ? 34f : 25f;
            if (near) look = new Vec3(0f, tall ? 1.66f : 1.69f, DartsBoard.Distance);
            else _viewDegrees = fieldOfView;
        }

        #endregion
    }
}
