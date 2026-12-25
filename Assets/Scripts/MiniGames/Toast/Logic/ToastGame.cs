using System;
using Shredsquatch.Art;
using Shredsquatch.Core;

namespace Shredsquatch.MiniGames
{
    public enum ToastPhase
    {
        /// <summary>A fresh one is put on the stick.</summary>
        Skewer,
        Toast,
        /// <summary>It is done, and goes on its biscuit.</summary>
        Away,
        Over
    }

    /// <summary>
    /// Toasting marshmallows: three of them, golden on all sides, before the time is up. The bar shows how hot it is where the
    /// marshmallow is held. In the green a side turns golden and never darker, however long it stays there; below it stays pale, and
    /// above it goes brown, black and up in flames. The fire breathes, so the stick has to follow it, and holding the button turns
    /// the next side to it. Now and then the fire flares up: whoever does not draw back then has a torch.
    /// Pulled all the way back it is done. Space: the middle of the hearth's edge on the floor, x to the right, y
    /// up, z into the fire. Steps of a fixed length inside, so that a slow picture plays the same game. Engine-free; a
    /// line of text a marshmallow is all the garbage.
    /// </summary>
    public sealed class ToastGame : IMiniGame
    {
        /// <summary>Marshmallows in a game, and the sides that are looked at one by one.</summary>
        public const int Each = 3, Sides = 8;

        public const float PlaySeconds = 45f, SkewerSeconds = 0.7f, AwaySeconds = 1.9f;
        private const float Tick = 1f / 120f;

        /// <summary>A side toasted this much is catching fire.</summary>
        public const float BurnsAt = 1.12f;

        /// <summary>No side gets darker than this: it is a coal.</summary>
        public const float Coal = 1.4f;

        /// <summary>The bar's right end: this hot.</summary>
        public const float BarTo = 1.2f;

        // The stick: how quick it turns (radians a second), and how quick the arrows bring it nearer
        private const float TurnSpeed = 3.1f, Slides = 1.25f, DragAcross = 0.30f;

        // ...which they do gently at first, this much of it: a tap is a small step on the bar, and a push goes the whole way
        private const float Gently = 0.16f, PushSeconds = 1.2f;

        /// <summary>A little out of the fire nothing happens to it any more, and all the way back it is taken off.</summary>
        public const float Safe = 0.16f, OutAt = 0.03f;
        private const float OutSeconds = 0.32f, OutFrom = 0.15f;

        /// <summary>The fire is heard this long before it flares up, and flares for this long (s).</summary>
        public const float CrackleSeconds = 1.0f, FlareSeconds = 1.25f;

        // Past the green a side gets this much darker than golden for all the heat that is too much, and this much quicker
        private const float Scorches = 3.2f, Hastens = 4f;

        private const float FromBarely = 0.32f, ToCharred = 0.20f;

        private ArtRandom _random;
        private MiniGameNews _news;
        private float _rest;        // of a tick
        private bool _down, _fresh, _blew;
        private float _spin, _push, _out, _fire, _breathA, _breathB;
        private readonly float[] _toasted = new float[Each * Sides];
        private readonly int[] _points = new int[Each];
        private int _total;
        private string _said;

        public MiniGameKind Kind => MiniGameKind.Marshmallow;

        public ToastLevel Level { get; private set; } = ToastLevel.Normal;
        public ToastPhase Phase { get; private set; } = ToastPhase.Over;
        public float InPhase { get; private set; }
        public float Left { get; private set; }

        /// <summary>Which of the three is on the stick, and how many are done.</summary>
        public int Now { get; private set; }
        public int Done { get; private set; }

        /// <summary>How near the fire it is held, 0 all the way back to 1 in the flames.</summary>
        public float Near { get; private set; }

        /// <summary>How far the stick is turned (radians): side i looks into the fire at -i eighths of a round.</summary>
        public float Angle { get; private set; }

        public bool Burning { get; private set; }

        /// <summary>Seconds since it was blown out, for the smoke; large when it was not.</summary>
        public float SinceBlown { get; private set; }

        /// <summary>The fire crackles, 0 to 1 while the flare comes, and flares, 0 to 1.</summary>
        public float Crackle { get; private set; }
        public float Flare { get; private set; }

        /// <summary>How much hotter than usual the fire burns by itself just now, or cooler: this share of it, up and down.</summary>
        public float Breath { get; private set; }

        /// <summary>How hot it is where the marshmallow is held: 0 none, 1 in the flames of a quiet fire. What the bar shows.</summary>
        public float Hot => Math.Max(0f, (Near - Safe) / (1f - Safe)) * (1f + Breath) * (1f + (Level.FlareHeat - 1f) * Flare);

        public float Clock { get; private set; }

        /// <summary>How toasted a side of the i-th marshmallow is.</summary>
        public float Toasted(int i, int side) => _toasted[i * Sides + (side & (Sides - 1))];
        public int Points(int i) => _points[i];

        public bool Over => Phase == ToastPhase.Over;

        public MiniGameResult Result => new MiniGameResult
        {
            Kind = MiniGameKind.Marshmallow, Score = _total, Against = Level.Target,
            Outcome = _total >= Level.Target ? MiniGameOutcome.Won : _total >= Level.Target - 30 ? MiniGameOutcome.Even : MiniGameOutcome.Lost
        };

        public void Begin(Difficulty difficulty, int seed)
        {
            Level = ToastLevel.For(difficulty);
            _random = new ArtRandom(seed);
            for (int i = 0; i < 4; i++) _random.Next();
            _news = MiniGameNews.None;
            _rest = Clock = Crackle = Flare = Breath = 0f;
            _down = true;
            _fresh = _blew = false;
            Array.Clear(_toasted, 0, _toasted.Length);
            Array.Clear(_points, 0, _points.Length);
            _total = Now = Done = 0;
            Left = PlaySeconds;
            _fire = NextFlare();
            _breathA = _random.Range(0f, 6.28f);
            _breathB = _random.Range(0f, 6.28f);
            Skewer();
        }

        private float NextFlare() => _random.Range(Level.FlareFrom, Level.FlareTo);

        private void Enter(ToastPhase phase)
        {
            Phase = phase;
            InPhase = 0f;
        }

        private void Skewer()
        {
            Near = 0.22f;
            Angle = _spin = _push = _out = 0f;
            Burning = false;
            SinceBlown = 99f;
            _said = Now > 0 ? ToastText.Next : null;
            Enter(ToastPhase.Skewer);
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
            if (Phase == ToastPhase.Toast) Near = Math.Clamp(Near + input.DragY / DragAcross, 0f, 1f);

            _rest += seconds;
            while (_rest >= Tick)
            {
                _rest -= Tick;
                bool pressed = button && !_down;
                _down = button;
                One(pressed, button, input.Y);
            }
        }

        private void One(bool pressed, bool held, float y)
        {
            if (Phase == ToastPhase.Over) return;
            Clock += Tick;
            InPhase += Tick;
            SinceBlown += Tick;
            Fire();
            if (Phase == ToastPhase.Skewer || Phase == ToastPhase.Toast) Left -= Tick;

            switch (Phase)
            {
                case ToastPhase.Skewer:
                    if (InPhase >= SkewerSeconds) Enter(ToastPhase.Toast);
                    break;
                case ToastPhase.Toast:
                    Slide(y);
                    Toast(pressed, held);
                    if (Left <= 0f || _out >= OutSeconds) TakeOff();
                    break;
                case ToastPhase.Away:
                    if (InPhase < AwaySeconds) break;
                    if (Done < Each && Left > 0f)
                    {
                        Now = Done;
                        Skewer();
                    }
                    else
                    {
                        _said = Done < Each ? ToastText.TimeUp : ToastText.Done;
                        Enter(ToastPhase.Over);
                    }
                    break;
            }
        }

        // It burns by itself, whatever is held into it: quiet, a crackle, a flare, and quiet again
        private void Fire()
        {
            _fire -= Tick;
            Crackle = _fire < CrackleSeconds && _fire > 0f ? 1f - _fire / CrackleSeconds : 0f;
            bool flares = _fire <= 0f && _fire > -FlareSeconds;
            Flare += ((flares ? 1f : 0f) - Flare) * Math.Min(1f, 3.5f * Tick);
            Breath = Level.Breath * (0.65f * MathF.Sin(0.9f * Level.Pace * Clock + _breathA) + 0.35f * MathF.Sin(2.1f * Level.Pace * Clock + _breathB));
            if (_fire <= -FlareSeconds) _fire = NextFlare();
        }

        // _push is how long it has gone one way, less than nothing for back
        private void Slide(float y)
        {
            if (Math.Abs(y) < 0.05f)
            {
                _push = 0f;
                return;
            }
            if (y > 0f != _push > 0f) _push = 0f;
            _push += y > 0f ? Tick : -Tick;
            float t = Math.Min(1f, Math.Abs(_push) / PushSeconds);
            Near = Math.Clamp(Near + y * Slides * (Gently + (1f - Gently) * t * t) * Tick, 0f, 1f);
        }

        private void Toast(bool pressed, bool held)
        {
            // Its first press blows a burning one out; the stick turns with the next
            if (Burning && pressed)
            {
                BlowOut();
                _blew = true;
            }
            if (!held) _blew = false;
            held &= !_blew;
            _spin += ((held && !Burning ? TurnSpeed : 0f) - _spin) * Math.Min(1f, 14f * Tick);
            Angle += _spin * Tick;
            if (Angle > 2f * MathF.PI) Angle -= 2f * MathF.PI;

            float hot = Hot, ends = Becomes(hot), quick = Level.Heat * Tick * (hot <= Level.GreenTo ? Math.Min(1f, hot / Level.GreenFrom) : 1f + Hastens * (hot - Level.GreenTo));
            bool caught = false;
            float most = 0f;
            for (int i = 0; i < Sides; i++)
            {
                float into = Math.Max(0f, MathF.Cos(Angle + i * 2f * MathF.PI / Sides)), at = _toasted[Now * Sides + i];
                // As dark as this heat makes it and no darker, and what is brown stays brown
                if (at < ends) at = Math.Min(ends, at + quick * into * MathF.Sqrt(into));
                if (Burning) at += 0.24f * (0.4f + 0.6f * into) * Tick;
                _toasted[Now * Sides + i] = at = Math.Min(Coal, at);
                if (at >= BurnsAt && into > 0.5f) caught = true;
                most = Math.Max(most, at);
            }
            // Only in a heat that burns a fresh side too, and a coal not again at once
            if (caught && !Burning && ends >= BurnsAt && SinceBlown > 1.2f)
            {
                Burning = true;
                _news |= MiniGameNews.Flare | MiniGameNews.Poor;
            }
            if (Burning && Near < Safe * 0.6f) BlowOut();

            _out = Near <= OutAt && most >= OutFrom ? _out + Tick : 0f;
        }

        /// <summary>How toasted a side gets at this heat, however long it is held there.</summary>
        public float Becomes(float hot)
        {
            if (hot < Level.GreenFrom) return Level.GoldFrom * hot / Level.GreenFrom;
            if (hot > Level.GreenTo) return Math.Min(Coal, Level.GoldTo + Scorches * (hot - Level.GreenTo));
            return Level.GoldFrom + (Level.GoldTo - Level.GoldFrom) * (0.3f + 0.5f * (hot - Level.GreenFrom) / (Level.GreenTo - Level.GreenFrom));
        }

        private void BlowOut()
        {
            Burning = false;
            SinceBlown = 0f;
        }

        private void TakeOff()
        {
            if (Burning) BlowOut();
            int points = Worth(Now, out float average);
            _points[Now] = points;
            _total += points;
            Done = Now + 1;
            _said = ToastText.Out(points, average, 0.5f * (Level.GoldFrom + Level.GoldTo));
            _news |= MiniGameNews.Scored | (points >= 80 ? MiniGameNews.Good : points < 60 ? MiniGameNews.Poor : MiniGameNews.None);
            if (points >= 95) _news |= MiniGameNews.Bullseye;
            Enter(ToastPhase.Away);
        }

        /// <summary>What the i-th is worth as it is, of 100: every side for itself.</summary>
        public int Worth(int i, out float average)
        {
            float sum = 0f;
            average = 0f;
            for (int k = 0; k < Sides; k++)
            {
                float at = _toasted[i * Sides + k];
                average += at / Sides;
                sum += WorthOf(at);
            }
            return (int)MathF.Round(100f * sum / Sides);
        }

        // 1 where it is golden, less and less toward raw and toward black
        private float WorthOf(float at)
        {
            if (at < Level.GoldFrom) return Math.Max(0f, 1f - (Level.GoldFrom - at) / FromBarely);
            return at > Level.GoldTo ? Math.Max(0f, 1f - (at - Level.GoldTo) / ToCharred) : 1f;
        }

        /// <summary>How toasted it is just where the fire is.</summary>
        public float Facing
        {
            get
            {
                float side = -Angle / (2f * MathF.PI) * Sides;
                int below = (int)MathF.Floor(side);
                float t = side - below, a = Toasted(Now, below), b = Toasted(Now, below + 1);
                return a + (b - a) * t;
            }
        }

        /// <summary>Every side of the one on the stick is golden, or as good as, or darker.</summary>
        public bool AllGolden
        {
            get
            {
                for (int i = 0; i < Sides; i++) if (_toasted[Now * Sides + i] < Level.GoldFrom - 0.07f) return false;
                return true;
            }
        }

        private float Darkest
        {
            get
            {
                float most = 0f;
                for (int i = 0; i < Sides; i++) most = Math.Max(most, _toasted[Now * Sides + i]);
                return most;
            }
        }

        public MiniGameNews TakeNews()
        {
            MiniGameNews news = _news;
            _news = MiniGameNews.None;
            return news;
        }

        public void Tell(ref MiniGameView view)
        {
            view.Player = new MiniGameTally(MiniGameText.You, MiniGameText.Number(_total), Each - Done, Each);
            view.Other = new MiniGameTally(ToastText.ToWin, MiniGameText.Number(Level.Target));
            view.Hint = Over ? null : ToastText.Clock(Left);
            view.Force = Flare;
            if (Phase != ToastPhase.Toast)
            {
                view.Headline = _said ?? ToastText.Closer;
                return;
            }

            float hot = Hot;
            view.HasBar = true;
            view.Bar = Math.Min(1f, hot / BarTo);
            view.GreenFrom = Level.GreenFrom / BarTo;
            view.GreenTo = Level.GreenTo / BarTo;
            view.Button = Burning ? ToastText.Blow : ToastText.HoldToTurn;
            if (Burning) view.Headline = ToastText.Burns;
            else if (AllGolden) view.Headline = Darkest > Level.GoldTo + 0.05f ? ToastText.Finished : ToastText.PullOut;
            // Never against the bar: who does as it says is in the green
            else if (hot > Level.GreenTo) view.Headline = Flare > 0.4f ? ToastText.Hot : ToastText.TooHot;
            else if (hot < Level.GreenFrom) view.Headline = ToastText.Closer;
            else if (Crackle > 0f) view.Headline = ToastText.Crackles;
            else if (_spin > 0.5f * TurnSpeed || Facing < Level.GoldFrom) view.Headline = ToastText.Toasting;
            else view.Headline = Facing > Level.GoldTo + 0.05f ? ToastText.Dark : ToastText.Turn;
        }

        public void Stage(bool tall, out Vec3 eye, out Vec3 look, out float fieldOfView) => ToastLook.Stage(this, tall, out eye, out look, out fieldOfView);
    }
}
