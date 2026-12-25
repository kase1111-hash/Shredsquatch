using System;
using Shredsquatch.Art;
using Shredsquatch.Core;

namespace Shredsquatch.MiniGames
{
    public enum FishingPhase
    {
        /// <summary>The bait hangs under the hole, and is made to dance.</summary>
        Jig = 0,
        /// <summary>A fish looks at it. Hands off.</summary>
        Nibble = 1,
        /// <summary>It has it: now.</summary>
        Bite = 2,
        Reel = 3,
        /// <summary>Out of the hole, held up and hung beside the others.</summary>
        Land = 4,
        Over = 5
    }

    /// <summary>One of those that hang on the rack.</summary>
    public struct FishingCaught
    {
        public FishingCatch Fish;
        public int Grams;
    }

    /// <summary>
    /// Ice fishing: as many kilos as can be landed before the time is up. Taps with a little time between them bring a
    /// fish; it looks, nibbles, and bites; pressed in time it is on the hook, and then the reel is held while it rests and let
    /// go while it pulls, or the line breaks. Whoever leans the rod against the way it swims tires it sooner.
    /// Space: the origin is the hole, x to the right, y up, z away from who fishes. Steps of a fixed length inside, so
    /// that a slow picture plays the same game. Engine-free; a line of text a fish is all the garbage.
    /// </summary>
    public sealed class FishingGame : IMiniGame
    {
        public const float PlaySeconds = 75f;

        /// <summary>A fish that is on the hook when the time is up may still be landed in this long (s).</summary>
        public const float ExtraSeconds = 14f;

        public const float LandSeconds = 1.9f;
        private const float Tick = 1f / 120f;

        // Taps this far apart are the dance a fish likes (s)
        private const float TapFrom = 0.38f, TapTo = 1.25f;
        private const float TapBrings = 0.135f, HurriedTap = 0.07f, ComesAnyway = 0.045f, TellSeconds = 1.5f;

        /// <summary>From this much interest on there is a certain fish, and its shadow comes nearer.</summary>
        public const float ShadowFrom = 0.5f;

        // Whoever was still tapping when the fish came is forgiven (s)
        private const float HandsOffIn = 0.45f;

        private const float ReelSpeed = 2.2f, LineOut = 1.5f, TensionRate = 3.6f;

        /// <summary>The bar's green part while the line is out: below it slack, above it near breaking.</summary>
        public const float SlackBelow = 0.16f, TightAbove = 0.92f;

        private ArtRandom _random;
        private MiniGameNews _news;
        private float _rest;            // of a tick
        private bool _down, _fresh;
        private float _sinceTap, _rhythm;
        private int _taps;
        private float _wait, _dip1, _dip2;
        private float _over, _slack, _turn, _pullTo, _clicked;
        private int _bestGrams, _bestKind, _total;
        private bool _booted, _snagged;
        private string _said, _landText, _totalText, _targetText;
        private float _told;

        public MiniGameKind Kind => MiniGameKind.IceFishing;

        public FishingLevel Level { get; private set; } = FishingLevel.Normal;
        public FishingPhase Phase { get; private set; } = FishingPhase.Over;
        public float InPhase { get; private set; }

        /// <summary>Seconds left on the clock; it does not run while a fish is held up.</summary>
        public float Left { get; private set; }

        /// <summary>How near a fish is, 0 to 1.</summary>
        public float Interest { get; private set; }

        /// <summary>The rod's tip is lifted, 0 to 1: a moment after each tap.</summary>
        public float Lift { get; private set; }

        /// <summary>The float goes under, 0 to 1: a little for a nibble, all the way for a bite.</summary>
        public float Dip { get; private set; }

        /// <summary>What is looking at the bait or on the hook.</summary>
        public FishingCatch Fish { get; private set; }
        public int Grams { get; private set; }

        /// <summary>The line: how much of it is out (m), how much there was, and how tight it is (over 1 it breaks).</summary>
        public float LineLeft { get; private set; }
        public float LineAtFirst { get; private set; } = 1f;
        public float Tension { get; private set; }

        /// <summary>The fish on the hook: how hard it pulls just now (0 to 1), and to which side it swims (-1 to 1).</summary>
        public float Pulls { get; private set; }
        public float Swims { get; private set; }

        /// <summary>How far round the hole the fish has swum that comes to the bait (radians from +z toward +x). Where it stops to look, it stays.</summary>
        public float Round { get; private set; }

        /// <summary>The rod's lean, -1 to 1.</summary>
        public float Lean { get; private set; }

        public bool Reeling { get; private set; }

        /// <summary>The seconds that have gone by in all: for what only moves.</summary>
        public float Clock { get; private set; }

        private readonly FishingCaught[] _caught = new FishingCaught[MostShown];
        public const int MostShown = 6;

        /// <summary>How many hang on the rack, and the i-th of them. When there is no room left the lightest goes in the bucket.</summary>
        public int Caught { get; private set; }
        public FishingCaught At(int i) => _caught[i];

        /// <summary>The one that came out last: where it hangs now, or -1 (it went into the bucket).</summary>
        public int LastHangs { get; private set; } = -1;

        public bool Over => Phase == FishingPhase.Over;

        public MiniGameResult Result => new MiniGameResult
        {
            Kind = MiniGameKind.IceFishing,
            Outcome = _total >= Level.Target ? MiniGameOutcome.Won : _total >= Level.Target * 0.7f ? MiniGameOutcome.Even : MiniGameOutcome.Lost,
            Score = _total, Against = Level.Target, BestGrams = _bestGrams, BestKind = _bestKind
        };

        public void Begin(Difficulty difficulty, int seed)
        {
            Level = FishingLevel.For(difficulty);
            _random = new ArtRandom(seed);
            for (int i = 0; i < 4; i++) _random.Next();
            _news = MiniGameNews.None;
            _rest = _told = Clock = 0f;
            _down = true;
            _fresh = false;
            _bestGrams = _bestKind = _total = 0;
            _booted = false;
            _said = _landText = null;
            _totalText = FishingText.Total(0);
            _targetText = FishingText.Total(Level.Target);
            Caught = 0;
            LastHangs = -1;
            Left = PlaySeconds;
            Lean = Lift = Dip = 0f;
            Bait(0f);
        }

        private void Enter(FishingPhase phase)
        {
            Phase = phase;
            InPhase = 0f;
        }

        // The bait goes down again
        private void Bait(float interest)
        {
            Interest = interest;
            Fish = FishingCatch.None;
            Grams = 0;
            _sinceTap = TapTo;
            _rhythm = 0f;
            _taps = 0;
            Tension = 0f;
            Reeling = false;
            Enter(FishingPhase.Jig);
        }

        private void Say(string what)
        {
            _said = what;
            _told = TellSeconds;
        }

        public void Drop()
        {
            _fresh = false;
            _down = true;
        }

        public void Step(float seconds, in MiniGameInput input)
        {
            if (!input.Button) _fresh = true;
            bool button = input.Button && _fresh;
            // A finger that goes this share of the screen's height to the side leans the rod all the way
            Lean = Math.Clamp(Lean + input.DragX / 0.16f, -1f, 1f);

            _rest += seconds;
            while (_rest >= Tick)
            {
                _rest -= Tick;
                bool pressed = button && !_down;
                _down = button;
                One(pressed, button, input.X);
            }
        }

        private void One(bool pressed, bool held, float x)
        {
            Clock += Tick;
            InPhase += Tick;
            _told = Math.Max(0f, _told - Tick);
            Lift = Math.Max(0f, Lift - Tick * 3.2f);
            Lean += x != 0f ? Math.Clamp(x - Lean, -4f * Tick, 4f * Tick) : -Lean * Math.Min(1f, 1.3f * Tick);

            if (Phase == FishingPhase.Jig || Phase == FishingPhase.Nibble && InPhase < 0.3f) Round += 1.15f * Tick;

            bool fights = Phase == FishingPhase.Reel;
            if (Phase < FishingPhase.Land) Left -= Tick;
            if (Left <= 0f && Phase < FishingPhase.Bite || Left <= -ExtraSeconds && fights)
            {
                Say(FishingText.TimeUp);
                Finish();
                return;
            }

            switch (Phase)
            {
                case FishingPhase.Jig: Jig(pressed); break;
                case FishingPhase.Nibble: Nibble(pressed); break;
                case FishingPhase.Bite: Bite(pressed); break;
                case FishingPhase.Reel: Reel(held); break;
                case FishingPhase.Land:
                    if (InPhase < LandSeconds) break;
                    if (Left > 0f) Bait(0f);
                    else Finish();
                    break;
            }
        }

        private void Finish()
        {
            Fish = FishingCatch.None;
            Tension = Dip = 0f;
            Reeling = false;
            Enter(FishingPhase.Over);
        }

        private void Jig(bool pressed)
        {
            _sinceTap += Tick;
            Dip = 0.25f * Lift;
            Interest += ComesAnyway * Tick;
            if (pressed)
            {
                Lift = 1f;
                bool first = _taps == 0, good = first || _sinceTap >= TapFrom;
                if (good && !first && _sinceTap <= TapTo)
                {
                    // Best of all with most of a second between them
                    _rhythm += 1f - Math.Min(1f, Math.Abs(_sinceTap - 0.8f) / 0.5f);
                }
                Interest = Math.Max(0f, Interest + (good ? TapBrings : -HurriedTap));
                if (!good) Say(FishingText.Slower);
                else if (_said == FishingText.Slower) _told = 0f;
                _taps++;
                _sinceTap = 0f;
            }
            if (Interest >= ShadowFrom && Fish == FishingCatch.None)
            {
                Fish = FishingKinds.Pick(ref _random, _taps > 1 ? 0.8f * _rhythm / (_taps - 1) : 0f, !_booted, out int grams);
                Grams = grams;
            }
            if (Interest < 1f) return;

            Interest = 1f;
            _wait = _random.Range(0.95f, 2.6f);
            _dip1 = _random.Range(0.25f, 0.5f) * _wait;
            _dip2 = _random.Range(0.6f, 0.85f) * _wait;
            _told = 0f;
            Enter(FishingPhase.Nibble);
        }

        private void Nibble(bool pressed)
        {
            Dip = 0.32f * Math.Max(Bump(InPhase - _dip1), Bump(InPhase - _dip2));
            if (pressed && InPhase > HandsOffIn)
            {
                _news |= MiniGameNews.Poor;
                Say(FishingText.TooSoon);
                Lift = 1f;
                Bait(0.45f);
                return;
            }
            if (InPhase < _wait) return;
            _news |= MiniGameNews.Bite;
            Enter(FishingPhase.Bite);
        }

        private static float Bump(float since) => since <= 0f || since >= 0.22f ? 0f : MathF.Sin(MathF.PI * since / 0.22f);

        private void Bite(bool pressed)
        {
            Dip = Math.Min(1f, InPhase * 9f);
            if (pressed)
            {
                _news |= MiniGameNews.Good;
                LineAtFirst = LineLeft = 4.5f + 0.75f * Grams / 1000f;
                Tension = 0.45f;
                _over = _slack = _clicked = 0f;
                Pulls = 0f;
                _pullTo = 0f;
                _turn = 0.7f;
                Swims = 0f;
                _snagged = Fish == FishingCatch.Boot;
                Enter(FishingPhase.Reel);
                return;
            }
            if (InPhase < Level.BiteSeconds) return;
            _news |= MiniGameNews.Poor;
            Say(FishingText.TooLate);
            Bait(0.3f);
        }

        private float _swimsTo;

        private void Reel(bool held)
        {
            float strength = FishingKinds.Strength(Grams);
            _turn -= Tick;
            if (_turn <= 0f)
            {
                bool rests = _pullTo > 0.5f;
                _pullTo = rests || _snagged ? 0.15f : 1f;
                _turn = rests ? _random.Range(1.0f, 1.9f) * (1f - 0.3f * strength) : _random.Range(0.65f, 1.2f) * (0.7f + 0.6f * strength);
                if (!rests) _swimsTo = _swimsTo > 0f ? -_random.Range(0.6f, 1f) : _swimsTo < 0f ? _random.Range(0.6f, 1f) : _random.Next() < 0.5f ? -0.9f : 0.9f;
            }
            Pulls += (_pullTo - Pulls) * Math.Min(1f, 6f * Tick);
            Swims += (_swimsTo - Swims) * Math.Min(1f, 2.6f * Tick);

            // Leant the other way than it swims, the rod takes some of it
            float against = Math.Max(0f, -Lean * Math.Sign(Swims)) * Math.Min(1f, Math.Abs(Swims) * 1.5f);
            float pull = Pulls * (0.35f + 0.65f * strength) * Level.Pull * (1f - 0.42f * against);

            Reeling = held;
            float to = held ? 0.52f + 1.20f * pull : 0.05f + 0.50f * pull;
            Tension += (to - Tension) * Math.Min(1f, TensionRate * Tick);
            LineLeft = Math.Min(LineAtFirst + 2.5f, LineLeft - (held ? ReelSpeed * Math.Max(0.12f, 1f - 0.8f * pull) : -LineOut * pull) * Tick);
            Dip = 1f;

            if (held && (_clicked += Tick) >= 0.11f)
            {
                _clicked = 0f;
                _news |= MiniGameNews.Reel;
            }

            _over = Tension > 1f ? _over + Tick : Math.Max(0f, _over - 2f * Tick);
            _slack = Tension < SlackBelow ? _slack + Tick : 0f;
            if (_over >= Level.SnapSeconds)
            {
                _news |= MiniGameNews.Snap | MiniGameNews.Poor;
                Say(FishingText.Snapped);
                Lift = 1f;
                Bait(0f);
            }
            else if (_slack >= Level.SlackSeconds)
            {
                _news |= MiniGameNews.Poor;
                Say(FishingText.Slipped);
                Bait(0.2f);
            }
            else if (LineLeft <= 0f)
            {
                Land();
            }
        }

        private void Land()
        {
            LineLeft = 0f;
            Reeling = false;
            Tension = 0.3f;
            bool boot = Fish == FishingCatch.Boot;
            bool best = Grams > _bestGrams && _bestGrams > 0;
            _landText = FishingText.Caught(Fish, Grams, best);
            _news |= MiniGameNews.Splash | (boot ? MiniGameNews.Poor : MiniGameNews.Good | MiniGameNews.Scored);
            if (boot) _booted = true;
            if (Grams > _bestGrams)
            {
                _bestGrams = Grams;
                _bestKind = (int)Fish;
            }
            _total += Grams;
            _totalText = FishingText.Total(_total);
            HangUp();
            Enter(FishingPhase.Land);
        }

        // Beside the others; when there is no room left the lightest makes it
        private void HangUp()
        {
            var fish = new FishingCaught { Fish = Fish, Grams = Grams };
            LastHangs = Caught;
            if (Caught < MostShown)
            {
                _caught[Caught++] = fish;
                return;
            }
            int lightest = 0;
            for (int i = 1; i < MostShown; i++)
            {
                if (_caught[i].Grams < _caught[lightest].Grams) lightest = i;
            }
            LastHangs = -1;
            if (_caught[lightest].Grams >= Grams) return;
            _caught[lightest] = fish;
            LastHangs = lightest;
        }

        public MiniGameNews TakeNews()
        {
            MiniGameNews news = _news;
            _news = MiniGameNews.None;
            return news;
        }

        /// <summary>The reel should be let go now: it is about to break.</summary>
        public bool Straining => Phase == FishingPhase.Reel && Tension > TightAbove;

        public void Tell(ref MiniGameView view)
        {
            view.Player = new MiniGameTally(FishingText.You, _totalText);
            view.Other = new MiniGameTally(FishingText.ToWin, _targetText);
            view.Force = Fish == FishingCatch.None ? 0.4f : 0.35f + 0.65f * FishingKinds.Strength(Grams);
            view.Hint = Over ? null : FishingText.Hint(Left, _total >= Level.Target, Phase == FishingPhase.Reel);

            switch (Phase)
            {
                case FishingPhase.Jig:
                    view.Headline = _told > 0f ? _said : Fish != FishingCatch.None ? FishingText.Coming : FishingText.Wiggle;
                    view.Button = FishingText.Tap;
                    break;
                case FishingPhase.Nibble:
                    view.Headline = FishingText.Wait;
                    view.Button = FishingText.Still;
                    break;
                case FishingPhase.Bite:
                    view.Headline = FishingText.Bite;
                    view.Button = FishingText.Press;
                    break;
                case FishingPhase.Reel:
                    view.Headline = Tension > TightAbove ? FishingText.LetOut : _slack > 0.5f ? FishingText.Tighter : FishingText.Reel;
                    view.Button = Tension > TightAbove ? FishingText.LetGo : FishingText.Hold;
                    // A little of the bar is past what the line takes: the needle is seen to get there
                    view.HasBar = true;
                    view.Bar = Math.Clamp(Tension / 1.15f, 0f, 1f);
                    view.GreenFrom = SlackBelow / 1.15f;
                    view.GreenTo = TightAbove / 1.15f;
                    break;
                case FishingPhase.Land:
                    view.Headline = _landText;
                    break;
                default:
                    view.Headline = FishingText.TimeUp;
                    break;
            }
        }

        public void Stage(bool tall, out Vec3 eye, out Vec3 look, out float fieldOfView)
        {
            FishingLook.Stage(this, tall, out eye, out look, out fieldOfView);
        }
    }
}
