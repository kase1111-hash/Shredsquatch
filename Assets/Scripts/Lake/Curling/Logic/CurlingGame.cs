using System;
using Shredsquatch.Art;

namespace Shredsquatch.Lake.Curling
{
    public enum CurlingPhase
    {
        /// <summary>The card that says what it is: PLAY or RIDE ON.</summary>
        Card = 0,
        /// <summary>The Keeper crouches behind a stone and draws it back.</summary>
        KeeperReady = 1,
        KeeperSlide = 2,
        /// <summary>The player points the stone.</summary>
        Aim = 3,
        /// <summary>The button is held and the bar moves.</summary>
        Weight = 4,
        /// <summary>The player's stone slides, and may be swept.</summary>
        Slide = 5,
        /// <summary>A moment to see how the stones lie.</summary>
        Settle = 6,
        /// <summary>All six are thrown: the score, and RIDE ON.</summary>
        Result = 7,
        /// <summary>3, 2, 1 over the view the rider had.</summary>
        Countdown = 8,
        /// <summary>The run goes on.</summary>
        Done = 9
    }

    /// <summary>What happened in a game since it was last asked: for the sounds, the Keeper and the pay.</summary>
    [Flags]
    public enum CurlingNews
    {
        None = 0,
        KeeperThrew = 1,
        PlayerThrew = 2,
        /// <summary>Two stones met (CurlingGame.Knock says how hard).</summary>
        Knock = 4,
        /// <summary>A stone was taken off.</summary>
        StoneOut = 8,
        /// <summary>The button was let go too soon to throw.</summary>
        TooShort = 16,
        /// <summary>The player's stone came to rest closest of all.</summary>
        PlayerClosest = 32,
        KeeperClosest = 64,
        /// <summary>The last stone is down and the score stands. Comes once a game.</summary>
        Finished = 128,
        /// <summary>3, 2 or 1 has just come up.</summary>
        Count = 256,
        PlayerTurn = 512
    }

    /// <summary>What sweeping would do for the stone on its way.</summary>
    public enum CurlingCoach
    {
        None = 0,
        Sweep = 1,
        LetItSlide = 2,
        TooFast = 3
    }

    /// <summary>
    /// One game against the Keeper of the ice, from the card to the countdown: whose turn it is, the aim, the
    /// weight bar, the sweeping, the score. Six stones, the Keeper's first and the player's last. Everything is
    /// done with one button (hold to throw and let go, hold to sweep); pointing and the curl are extras. The
    /// caller gives it the time that went by and whether the button is held, and shows what it says. Engine-free;
    /// makes no garbage once begun.
    /// </summary>
    public sealed class CurlingGame
    {
        public const float KeeperReadySeconds = 2.2f;
        public const float SettleSeconds = 1.5f;
        public const float ResultDelay = 0.8f;
        public const float CountSeconds = 0.7f;
        public const int CountFrom = 3;

        /// <summary>Holding the button while the Keeper's stone slides hurries it along this much.</summary>
        public const float Hurry = 2.5f;

        /// <summary>The farthest a stone may point to either side (radians): both sides of the rings and a little more.</summary>
        public const float MaxAim = 0.13f;

        /// <summary>How fast the aim turns while a direction is held (radians/s at full), and how long it takes to get there.</summary>
        public const float TurnRate = 0.09f;
        private const float TurnRamp = 0.5f, TurnSlowest = 0.25f;

        public readonly CurlingSim Sim = new CurlingSim();

        private ArtRandom _random;
        private CurlingThrow _keeperThrow;
        private CurlingNews _news;
        private float _inPhase;
        private int _counted;       // beats of the countdown gone by
        private float _turning;
        private bool _armed;        // the button has been seen up since the phase began
        private int _outs;

        public CurlingLevel Level { get; private set; } = CurlingLevel.Normal;
        public CurlingPhase Phase { get; private set; } = CurlingPhase.Done;

        /// <summary>Seconds since the phase began.</summary>
        public float InPhase => _inPhase;

        /// <summary>LEAVE THE GAME? is up: everything waits for the answer.</summary>
        public bool Asking { get; private set; }

        /// <summary>The player looked away (another tab, a call): everything waits for a tap.</summary>
        public bool Waiting { get; private set; }

        /// <summary>The player's aim (radians, + right) and the way the stone will curl.</summary>
        public float Aim { get; private set; }
        public int Curl { get; private set; } = 1;

        /// <summary>The weight bar, 0-1.</summary>
        public float Bar { get; private set; }

        /// <summary>The button is held and the ice is being swept.</summary>
        public bool Sweeping { get; private set; }

        /// <summary>The Keeper's stone is being hurried along.</summary>
        public bool Hurrying { get; private set; }

        /// <summary>The score as the stones lie, brought up to date whenever they have come to rest.</summary>
        public CurlingScore Score { get; private set; }

        /// <summary>How hard the last knock was (m/s).</summary>
        public float Knock { get; private set; }

        /// <summary>The game was played to its last stone.</summary>
        public bool PlayedOut { get; private set; }

        /// <summary>Where the last stone ended, for a word about it.</summary>
        public CurlingStone LastStone => Sim.Thrown > 0 ? Sim.Stones[Sim.Current] : default;

        /// <summary>Whose stone is next, or on its way.</summary>
        public CurlingSide Turn => ((Phase == CurlingPhase.KeeperSlide || Phase == CurlingPhase.Slide || Phase == CurlingPhase.Settle
            ? Sim.Thrown - 1 : Sim.Thrown) & 1) == 0 ? CurlingSide.Keeper : CurlingSide.Player;

        /// <summary>The player's stones not thrown yet, and the Keeper's.</summary>
        public int PlayerLeft => CurlingRink.StonesEach - Sim.Thrown / 2;
        public int KeeperLeft => CurlingRink.StonesEach - (Sim.Thrown + 1) / 2;

        /// <summary>1-3: the number of the player's stone being thrown.</summary>
        public int PlayerStone => Math.Min(CurlingRink.StonesEach, CurlingRink.StonesEach - PlayerLeft + (Phase == CurlingPhase.Slide || Phase == CurlingPhase.Settle ? 0 : 1));

        /// <summary>3, 2, 1 while it counts down, else 0.</summary>
        public int CountShown => Phase == CurlingPhase.Countdown ? Math.Max(1, CountFrom - (int)(_inPhase / CountSeconds)) : 0;

        /// <summary>The card is up, or a question, or the score: the big button plays no part.</summary>
        public bool Playing => Phase >= CurlingPhase.KeeperReady && Phase <= CurlingPhase.Settle;

        /// <summary>The throw as the player has it pointed, at a weight that goes to the middle: what the line on the ice shows.</summary>
        public CurlingThrow Pointed => new CurlingThrow(Aim, CurlingSim.SpeedFor(CurlingRink.TeeDistance), Curl);

        /// <summary>Put the card up.</summary>
        public void Begin(CurlingLevel level, int seed)
        {
            Level = level;
            _random = new ArtRandom(seed);
            Sim.Clear();
            Score = CurlingScore.Of(Sim);
            _news = CurlingNews.None;
            _outs = 0;
            Asking = Waiting = PlayedOut = Sweeping = Hurrying = false;
            Bar = Aim = 0f;
            Curl = 1;
            Enter(CurlingPhase.Card);
        }

        /// <summary>No game: six stones waiting.</summary>
        public void Clear()
        {
            Sim.Clear();
            Score = CurlingScore.Of(Sim);
            _news = CurlingNews.None;
            Asking = Waiting = false;
            Enter(CurlingPhase.Done);
        }

        /// <summary>PLAY on the card.</summary>
        public void Play()
        {
            if (Phase == CurlingPhase.Card) NextTurn();
        }

        /// <summary>
        /// RIDE ON or the leave key. From the card and from the score the ride begins again at once; in the
        /// middle of a game it asks first. Asking twice takes the question back.
        /// </summary>
        public void Leave()
        {
            if (Phase == CurlingPhase.Card || Phase == CurlingPhase.Result) Enter(CurlingPhase.Countdown);
            else if (Playing) Ask(!Asking);
        }

        /// <summary>LEAVE THE GAME? answered.</summary>
        public void Answer(bool leave)
        {
            if (!Asking) return;
            Ask(false);
            if (leave) Enter(CurlingPhase.Countdown);
        }

        private void Ask(bool asking)
        {
            Asking = asking;
            DropBar();
        }

        /// <summary>The player looked away, or came back. A bar being held is dropped and throws nothing.</summary>
        public void Wait(bool waiting)
        {
            if (waiting && Phase == CurlingPhase.Done) return;
            Waiting = waiting;
            DropBar();
        }

        /// <summary>The bar goes back to nothing, and a button held on is not a new press.</summary>
        private void DropBar()
        {
            _armed = false;
            Sweeping = Hurrying = false;
            if (Phase != CurlingPhase.Weight) return;
            Enter(CurlingPhase.Aim);
        }

        /// <summary>Which way the next stone curls: -1 left, +1 right. Its aim follows, so that it still comes to where it pointed.</summary>
        public void SetCurl(int side)
        {
            side = side < 0 ? -1 : 1;
            if (Phase != CurlingPhase.Aim || side == Curl) return;
            Aim = Math.Clamp(Aim + (Curl - side) * DriftAngle, -MaxAim, MaxAim);
            Curl = side;
        }

        public void SwapCurl() => SetCurl(-Curl);

        /// <summary>Turn the aim by so much (a drag).</summary>
        public void PointBy(float radians)
        {
            if (Phase == CurlingPhase.Aim && !Asking && !Waiting) Aim = Math.Clamp(Aim + radians, -MaxAim, MaxAim);
        }

        /// <summary>What happened since this was last asked.</summary>
        public CurlingNews TakeNews()
        {
            CurlingNews news = _news;
            _news = CurlingNews.None;
            return news;
        }

        /// <summary>
        /// Let time go by. turn (-1 to 1) is the direction held, button whether the one big button is.
        /// </summary>
        public void Advance(float seconds, float turn, bool button)
        {
            if (Phase == CurlingPhase.Done || Asking || Waiting || seconds <= 0f) return;

            _inPhase += seconds;
            if (!button) _armed = true;
            bool held = button && _armed;

            switch (Phase)
            {
                case CurlingPhase.KeeperReady:
                    if (_inPhase >= KeeperReadySeconds)
                    {
                        Sim.Throw(CurlingSide.Keeper, _keeperThrow);
                        _news |= CurlingNews.KeeperThrew;
                        Enter(CurlingPhase.KeeperSlide);
                    }
                    break;
                case CurlingPhase.KeeperSlide:
                    Hurrying = held;
                    Slide(seconds * (held ? Hurry : 1f), false);
                    break;
                case CurlingPhase.Aim:
                    Point(turn, seconds);
                    if (held)
                    {
                        Bar = 0f;
                        Enter(CurlingPhase.Weight);
                        _armed = true;
                    }
                    break;
                case CurlingPhase.Weight:
                    // The stone may still be pointed with the bar moving: thumbs are quick
                    Point(turn, seconds);
                    if (button) Bar = CurlingBar.At(_inPhase, Level.FillSeconds);
                    else LetGo();
                    break;
                case CurlingPhase.Slide:
                    Sweeping = held && Sim.Stones[Sim.Current].State == CurlingStoneState.Moving;
                    Slide(seconds, Sweeping);
                    break;
                case CurlingPhase.Settle:
                    if (_inPhase >= SettleSeconds) NextTurn();
                    break;
                case CurlingPhase.Countdown:
                    int count = (int)(_inPhase / CountSeconds);
                    if (count >= CountFrom) Enter(CurlingPhase.Done);
                    else if (count > _counted) _news |= CurlingNews.Count;
                    _counted = count;
                    break;
            }
        }

        private void Point(float turn, float seconds)
        {
            if (MathF.Abs(turn) < 0.1f)
            {
                _turning = 0f;
                return;
            }

            // Slow at first, so a tap is a touch and a hold goes across
            _turning += seconds;
            float pace = TurnSlowest + (1f - TurnSlowest) * Math.Min(1f, _turning / TurnRamp);
            Aim = Math.Clamp(Aim + Math.Clamp(turn, -1f, 1f) * TurnRate * pace * seconds, -MaxAim, MaxAim);
        }

        private void LetGo()
        {
            if (_inPhase < CurlingBar.ShortestPress)
            {
                _news |= CurlingNews.TooShort;
                Bar = 0f;
                Enter(CurlingPhase.Aim);
                return;
            }

            Sim.Throw(CurlingSide.Player, new CurlingThrow(Aim, CurlingBar.Speed(Bar), Curl));
            ThrowStopsAt = StopsAt;
            _news |= CurlingNews.PlayerThrew;
            Enter(CurlingPhase.Slide);
        }

        private void Slide(float seconds, bool swept)
        {
            Sim.Advance(seconds, swept);

            float knock = Sim.TakeKnock();
            if (knock > 0f)
            {
                Knock = knock;
                _news |= CurlingNews.Knock;
            }

            int outs = 0;
            for (int i = 0; i < Sim.Thrown; i++)
            {
                if (Sim.Stones[i].State == CurlingStoneState.Out) outs++;
            }
            if (outs > _outs) _news |= CurlingNews.StoneOut;
            _outs = outs;

            if (Sim.Moving) return;

            Sweeping = Hurrying = false;
            Score = CurlingScore.Of(Sim);
            if (Score.Closest == Sim.Current)
            {
                _news |= Sim.Stones[Sim.Current].Side == CurlingSide.Player ? CurlingNews.PlayerClosest : CurlingNews.KeeperClosest;
            }
            Enter(CurlingPhase.Settle);
        }

        private void NextTurn()
        {
            if (Sim.Thrown >= CurlingRink.Stones)
            {
                PlayedOut = true;
                _news |= CurlingNews.Finished;
                Enter(CurlingPhase.Result);
                return;
            }

            if ((Sim.Thrown & 1) == 0)
            {
                _keeperThrow = CurlingKeeper.Plan(Sim, Level, ref _random);
                Enter(CurlingPhase.KeeperReady);
                return;
            }

            Aim = Math.Clamp(-Curl * DriftAngle + _random.Range(-Level.StartAim, Level.StartAim), -MaxAim, MaxAim);
            Bar = 0f;
            _news |= CurlingNews.PlayerTurn;
            Enter(CurlingPhase.Aim);
        }

        private void Enter(CurlingPhase phase)
        {
            Phase = phase;
            _inPhase = 0f;
            _counted = 0;
            _turning = 0f;
            _armed = false;
            Sweeping = Hurrying = false;
            if (phase == CurlingPhase.Countdown) _news |= CurlingNews.Count;
        }

        /// <summary>What a right-handed curl turns the aim to the left by, for a stone that goes to the middle.</summary>
        private static readonly float DriftAngle = -CurlingSim.AimAt(0f, CurlingRink.TeeZ, CurlingSim.SpeedFor(CurlingRink.TeeDistance), 1);

        /// <summary>Where the stone on its way will stop if nobody sweeps from here on (nothing in its way).</summary>
        public float StopsAt
        {
            get
            {
                if (Sim.Thrown == 0) return 0f;
                CurlingStone stone = Sim.Stones[Sim.Current];
                return stone.Z + CurlingSim.Reach(stone.Speed);
            }
        }

        /// <summary>Where the player's last stone would have stopped as it was thrown, with no sweeping.</summary>
        public float ThrowStopsAt { get; private set; }

        /// <summary>
        /// The mark on the picture of the rings: where the stone being pointed would come to rest if it were let go
        /// just right, or where the one on its way will if nobody sweeps. False when there is neither, or the level
        /// keeps it to itself.
        /// </summary>
        public bool TryMark(out float x, out float z)
        {
            x = z = 0f;
            if (!Level.StopShown) return false;
            if (Phase == CurlingPhase.Aim || Phase == CurlingPhase.Weight)
            {
                CurlingThrow how = Pointed;
                CurlingSim.Stop(new CurlingStone
                {
                    State = CurlingStoneState.Moving,
                    Z = CurlingRink.ReleaseZ,
                    VelocityX = how.Speed * MathF.Sin(how.Aim),
                    VelocityZ = how.Speed * MathF.Cos(how.Aim),
                    Curl = how.Curl
                }, out x, out z);
                return true;
            }
            if (Phase != CurlingPhase.Slide || Sim.Stones[Sim.Current].State != CurlingStoneState.Moving) return false;
            CurlingSim.Stop(Sim.Stones[Sim.Current], out x, out z);
            return true;
        }

        /// <summary>A word for the sweeper: would it help?</summary>
        public CurlingCoach Coach
        {
            get
            {
                if (Phase != CurlingPhase.Slide || Sim.Stones[Sim.Current].State != CurlingStoneState.Moving) return CurlingCoach.None;
                float stops = StopsAt;
                if (stops < CurlingRink.TeeZ - 0.35f) return CurlingCoach.Sweep;
                return stops > CurlingRink.OutZ ? CurlingCoach.TooFast : CurlingCoach.LetItSlide;
            }
        }
    }
}
