using System;
using Shredsquatch.Art;
using Shredsquatch.Core;

namespace Shredsquatch.MiniGames
{
    public enum ShufflePhase
    {
        /// <summary>Whoever's turn it is comes to the table, the next puck before them.</summary>
        StepUp,
        /// <summary>Pointing it, or thinking about it.</summary>
        Aim,
        /// <summary>The button is held, and the bar goes up and down.</summary>
        Hold,
        Slide,
        /// <summary>Everything lies still, and is looked at.</summary>
        Rest,
        Over
    }

    /// <summary>
    /// Table shuffleboard against Granny: four pucks each by turns, and hers is the first. Point it, hold, let go
    /// in the green; near the far edge counts most, over it counts nothing, and whoever is in the way is knocked on. What is still on
    /// the table at the end is added up. Space: ShuffleTable's. Steps of a fixed length inside, so that a slow picture
    /// plays the same game. Engine-free, no garbage.
    /// </summary>
    public sealed class ShuffleGame : IMiniGame
    {
        public const int Each = ShuffleSim.Each;

        /// <summary>While her turn is hurried the time goes this much faster.</summary>
        public const float Hurry = 2.6f;

        public const float StepUpSeconds = 0.75f, RestSeconds = 1.35f;
        private const float Tick = 1f / 240f, TellSeconds = 1.2f;

        /// <summary>The way points this far to the side at the far edge, at the most (m).</summary>
        public const float AimMost = 0.30f;

        // How quick the arrows point it, and a finger across the screen's height (m at the far edge)
        private const float Points = 0.34f, DragPoints = 1.3f;

        // She looks along the table this long at least, and thinks about one push in so many ticks
        private const float ThinkSeconds = 1.1f, PushSeconds = 0.32f;
        private const int TicksAThought = 14;

        // What she only thinks about goes in longer steps
        private const float Thought = 1f / 90f;

        private readonly ShuffleSim _mind = new ShuffleSim();
        private ArtRandom _random;
        private MiniGameNews _news;
        private float _rest;        // of a tick
        private bool _down, _fresh, _hers;
        private float _aim, _held, _told, _hersToldAim, _bestAim, _bestSpeed, _best, _force, _more;
        private int _thoughts, _ticks;
        private string _said;

        public ShuffleSim Sim { get; } = new ShuffleSim();

        public MiniGameKind Kind => MiniGameKind.Shuffleboard;

        public ShuffleLevel Level { get; private set; } = ShuffleLevel.Normal;
        public ShufflePhase Phase { get; private set; } = ShufflePhase.Over;
        public float InPhase { get; private set; }

        /// <summary>The puck that is pushed now, 0 to 7: hers are the even ones.</summary>
        public int Now { get; private set; }
        public bool MyTurn => ShuffleSim.IsMine(Now);
        public bool Hurrying { get; private set; }
        public float Clock { get; private set; }

        /// <summary>Where the puck points at the far edge (m to the right), with the sway of the hand in it.</summary>
        public float Aim => MyTurn ? Math.Clamp(_aim + Level.Sway * MathF.Sin(Clock * 1.7f) * (Phase == ShufflePhase.Aim || Phase == ShufflePhase.Hold ? 1f : 0f), -AimMost, AimMost) : _hersToldAim;

        public float Bar => Phase == ShufflePhase.Hold ? Level.BarAt(_held) : 0f;

        /// <summary>The hand behind the puck goes back and forward: 0 at rest, below it drawn back, 1 when it has pushed.</summary>
        public float Reach
        {
            get
            {
                if (Phase == ShufflePhase.Hold) return -0.6f * Math.Min(1f, _held * 3f);
                if (Phase == ShufflePhase.Aim && !MyTurn && InPhase > ThinkSeconds) return -0.6f * Math.Min(1f, (InPhase - ThinkSeconds) / PushSeconds);
                return Phase == ShufflePhase.Slide ? Math.Min(1f, InPhase * 7f) : 0f;
            }
        }

        public bool Over => Phase == ShufflePhase.Over;

        public MiniGameResult Result
        {
            get
            {
                int mine = Sim.Score(true), hers = Sim.Score(false);
                return new MiniGameResult
                {
                    Kind = MiniGameKind.Shuffleboard, Score = mine, Against = hers,
                    Outcome = mine > hers ? MiniGameOutcome.Won : mine == hers ? MiniGameOutcome.Even : MiniGameOutcome.Lost
                };
            }
        }

        public void Begin(Difficulty difficulty, int seed)
        {
            Level = ShuffleLevel.For(difficulty);
            _random = new ArtRandom(seed);
            for (int i = 0; i < 4; i++) _random.Next();
            _news = MiniGameNews.None;
            Sim.Clear();
            _rest = Clock = _aim = _told = _force = _more = 0f;
            _down = true;
            _fresh = Hurrying = false;
            _said = null;
            Now = 0;
            StepUp();
        }

        private void Enter(ShufflePhase phase)
        {
            Phase = phase;
            InPhase = 0f;
        }

        private void StepUp()
        {
            Hurrying = false;
            _hersToldAim = 0f;
            _held = 0f;
            if (MyTurn) _news |= MiniGameNews.YourTurn;
            Enter(ShufflePhase.StepUp);
        }

        public void Drop()
        {
            _fresh = false;
            _down = true;
            Hurrying = false;
            if (Phase != ShufflePhase.Hold) return;
            // Nothing comes of it: it is pointed once more
            _held = 0f;
            Enter(ShufflePhase.Aim);
        }

        public void Step(float seconds, in MiniGameInput input)
        {
            if (!input.Button) _fresh = true;
            bool button = input.Button && _fresh;
            // Pointed before it is pushed, not while
            if (MyTurn && Phase == ShufflePhase.Aim && !button) _aim = Math.Clamp(_aim + input.DragX * DragPoints, -AimMost, AimMost);

            _rest += seconds;
            while (_rest >= Tick)
            {
                _rest -= Tick;
                bool pressed = button && !_down, let = !button && _down;
                _down = button;
                // Held on her turn it hurries her, and is let go before it does anything else
                if (!MyTurn && pressed) _hers = true;
                if (!button) _hers = false;
                Hurrying = _hers && !MyTurn && Phase != ShufflePhase.Over;
                One(pressed && !_hers, let, button && !_hers, input.X);
                _more = Hurrying ? _more + Hurry - 1f : 0f;
                for (; _more >= 1f; _more -= 1f) One(false, false, false, 0f);
            }
        }

        private void One(bool pressed, bool let, bool held, float x)
        {
            Clock += Tick;
            InPhase += Tick;
            _told = Math.Max(0f, _told - Tick);
            switch (Phase)
            {
                case ShufflePhase.StepUp:
                    // Whoever is quick points it already
                    if (MyTurn && !held) Turn(x);
                    if (InPhase < StepUpSeconds) break;
                    _best = float.MinValue;
                    _thoughts = 0;
                    Enter(ShufflePhase.Aim);
                    break;
                case ShufflePhase.Aim:
                    if (!MyTurn)
                    {
                        Think();
                        break;
                    }
                    Turn(x);
                    if (!pressed) break;
                    _held = 0f;
                    Enter(ShufflePhase.Hold);
                    break;
                case ShufflePhase.Hold:
                    if (let) LetGo();
                    else if (held) _held += Tick;
                    break;
                case ShufflePhase.Slide:
                    Sim.Step(Tick);
                    if (Sim.Knocked > 0.05f)
                    {
                        _news |= MiniGameNews.Knock;
                        _force = Math.Min(1f, Sim.Knocked / 2.5f);
                    }
                    if (Sim.Moving) break;
                    Settle();
                    break;
                case ShufflePhase.Rest:
                    Sim.Step(Tick);
                    if (InPhase < RestSeconds) break;
                    if (Now + 1 >= ShuffleSim.All) Enter(ShufflePhase.Over);
                    else
                    {
                        Now++;
                        StepUp();
                    }
                    break;
            }
        }

        private void Turn(float x) => _aim = Math.Clamp(_aim + x * Points * Tick, -AimMost, AimMost);

        private void LetGo()
        {
            if (_held < ShuffleLevel.ShortestPress)
            {
                _news |= MiniGameNews.TooShort;
                _said = ShuffleText.Longer;
                _told = TellSeconds;
                _held = 0f;
                Enter(ShufflePhase.Aim);
                return;
            }
            Push(Aim, ShuffleLevel.Speed(Level.BarAt(_held)));
        }

        private void Push(float aim, float speed)
        {
            Sim.Push(Now, aim, speed);
            _force = Math.Clamp((speed - 2f) / 2.6f, 0.2f, 1f);
            _news |= MiniGameNews.Slide;
            Enter(ShufflePhase.Slide);
        }

        // One push after another goes through her head: the way the pucks would lie is worth what she would have more than the player
        private void Think()
        {
            _ticks++;
            if (_thoughts < Level.Thinks && _ticks % TicksAThought == 0)
            {
                float aim = _random.Range(-0.85f, 0.85f) * AimMost, to = _random.Range(ShuffleTable.TwoZ + 0.1f, ShuffleTable.Length - 0.1f);
                float speed = ShuffleSim.SpeedFor(to);
                // Every third is a hard one, right at a puck of the player's
                if (_thoughts % 3 == 2 && At(out int target))
                {
                    aim = Sim.Pucks[target].X * (ShuffleTable.Length - ShuffleTable.StartZ) / Math.Max(1f, Sim.Pucks[target].Z - ShuffleTable.StartZ);
                    speed = _random.Range(4f, 4.7f);
                }
                float worth = Worth(aim, speed);
                if (worth > _best)
                {
                    _best = worth;
                    _bestAim = aim;
                    _bestSpeed = speed;
                }
                _thoughts++;
            }
            _hersToldAim += ((_best > float.MinValue ? _bestAim : 0f) - _hersToldAim) * Math.Min(1f, 5f * Tick);
            if (InPhase < ThinkSeconds + PushSeconds || _thoughts < Level.Thinks) return;

            float off = Off() * Level.AimOff, wrong = 1f + Off() * Level.SpeedOff;
            _hersToldAim = Math.Clamp(_bestAim + off, -ShuffleTable.Half, ShuffleTable.Half);
            Push(_hersToldAim, _bestSpeed * wrong);
        }

        // -1 to 1, mostly about the middle
        private float Off() => _random.Next() + _random.Next() - 1f;

        // The player's puck that counts most
        private bool At(out int target)
        {
            target = -1;
            for (int i = 1; i < ShuffleSim.All; i += 2)
            {
                if (Sim.PointsOf(i) > 0 && (target < 0 || Sim.Pucks[i].Z > Sim.Pucks[target].Z)) target = i;
            }
            return target >= 0;
        }

        private float Worth(float aim, float speed)
        {
            _mind.CopyFrom(Sim);
            _mind.Push(Now, aim, speed);
            for (int i = 0; i < 900 && _mind.Moving; i++) _mind.Step(Thought);
            // Level on points she would rather have hers lie safe
            Puck p = _mind.Pucks[Now];
            return _mind.Score(false) - _mind.Score(true) - (p.State == PuckState.OnTable ? 0.6f * Math.Max(0f, p.Z - 8.75f) : 0.3f);
        }

        private void Settle()
        {
            Sim.TakeShort();
            Puck p = Sim.Pucks[Now];
            int points = Sim.PointsOf(Now);
            bool knocked = false;
            for (int i = 0; i < Now; i++) knocked |= ShuffleSim.IsMine(i) != MyTurn && Sim.Pucks[i].State != PuckState.OnTable && Sim.Pucks[i].Gone < InPhase && Sim.Pucks[i].Gone > 0f;
            switch (p.State)
            {
                case PuckState.Gutter: _said = knocked ? ShuffleText.KnockedOff : ShuffleText.Gutter; break;
                case PuckState.Fallen: _said = knocked ? ShuffleText.KnockedOff : ShuffleText.Over; break;
                case PuckState.Short: _said = ShuffleText.TooShort; break;
                default: _said = points > 0 ? ShuffleText.Points(points) : knocked ? ShuffleText.KnockedOff : ShuffleText.NoPoints; break;
            }
            if (MyTurn)
            {
                _news |= MiniGameNews.Scored | (points >= 3 || knocked ? MiniGameNews.Good : points == 0 ? MiniGameNews.Poor : MiniGameNews.None);
                if (points == ShuffleTable.Most) _news |= MiniGameNews.Bullseye;
            }
            Enter(ShufflePhase.Rest);
        }

        public MiniGameNews TakeNews()
        {
            MiniGameNews news = _news;
            _news = MiniGameNews.None;
            return news;
        }

        // Of the pucks a side has, those not pushed yet
        private int ToCome(bool mine)
        {
            int pushed = Phase >= ShufflePhase.Slide ? Now + 1 : Now;
            return Each - (mine ? pushed / 2 : (pushed + 1) / 2);
        }

        public void Tell(ref MiniGameView view)
        {
            int mine = Sim.Score(true), hers = Sim.Score(false), left = ToCome(true);
            view.Player = new MiniGameTally(MiniGameText.You, MiniGameText.Number(mine), left, Each);
            view.Other = new MiniGameTally(ShuffleText.Rival, MiniGameText.Number(hers), ToCome(false), Each);
            view.Force = _force;
            if (!Over && MyTurn && Phase < ShufflePhase.Slide) view.Hint = ShuffleText.Hint(left, mine - hers);

            switch (Phase)
            {
                case ShufflePhase.StepUp:
                    view.Headline = MyTurn ? ShuffleText.YourTurn : ShuffleText.RivalsTurn;
                    break;
                case ShufflePhase.Aim:
                    view.Headline = !MyTurn ? ShuffleText.RivalsTurn : _told > 0f ? _said : ShuffleText.Point;
                    break;
                case ShufflePhase.Hold:
                    view.Headline = ShuffleText.LetGoGreen;
                    break;
                case ShufflePhase.Slide:
                    view.Headline = ShuffleText.Slides;
                    break;
                default:
                    view.Headline = _said;
                    break;
            }

            if (!MyTurn)
            {
                view.Button = Over ? null : ShuffleText.HoldToHurry;
                return;
            }
            if (Phase != ShufflePhase.Aim && Phase != ShufflePhase.Hold) return;
            view.Button = Phase == ShufflePhase.Hold ? ShuffleText.LetGo : ShuffleText.Hold;
            view.HasBar = true;
            view.Bar = Bar;
            view.GreenFrom = ShuffleLevel.GreenFrom;
            view.GreenTo = ShuffleLevel.GreenTo;
        }

        public void Stage(bool tall, out Vec3 eye, out Vec3 look, out float fieldOfView) => ShuffleLook.Stage(this, tall, out eye, out look, out fieldOfView);
    }
}
