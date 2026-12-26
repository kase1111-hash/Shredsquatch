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
    /// Toasting marshmallows: three of them, golden on all sides, before the time is up. Two things to do, both at once: hold the
    /// button, which turns the stick, and keep the needle in the green. The needle is where the marshmallow is held, from out of
    /// the fire (left) to the middle of the flames (right), and moves for the player only; the green is where the heat is right
    /// just now, and moves with the fire. In it a side turns golden and never darker, however long it stays there; short of it a
    /// side stays pale, and beyond it goes brown, black and up in flames. The fire breathes, so the stick has to follow it, and
    /// now and then it flares up: whoever does not draw back then has a torch. Golden all round, a short pull brings it home.
    /// What is said is one thing at a time, and stands long enough to be read. Space: the middle of the hearth's edge on the
    /// floor, x to the right, y up, z into the fire. Steps of a fixed length inside, so that a slow picture plays the same game.
    /// Engine-free; a line of text a marshmallow is all the garbage.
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

        // The stick: how quick it turns (radians a second), how much of the bar it goes in a second, and how far a drag has to go for all
        // of it (of the screen's height)
        private const float TurnSpeed = 3.1f, Slides = 0.40f, DragAcross = 0.40f;

        // It starts at this much of its speed and is soon at all of it: a tap is a small step, and nothing ever leaps
        private const float Gently = 0.55f, PushSeconds = 0.35f;

        /// <summary>A little out of the fire nothing happens to it any more, and all the way back it is taken off.</summary>
        public const float Safe = 0.16f, OutAt = 0.03f;

        // ...after a moment there: a pale one after a longer one, for somebody may only have gone back too far
        private const float OutSeconds = 0.32f, OutPaleSeconds = 0.8f, OutFrom = 0.15f;

        // Golden all round, and pulled back this far, it comes home by itself, this quick
        private const float PullsHome = 0.05f, HomeSpeed = 1.3f;

        /// <summary>Whatever it says to do stands this long (s), but for a fire, which waits for nothing.</summary>
        public const float SaysSeconds = 0.65f;

        // This long out of the green before it is said, and this long without turning: a slip is not worth a word
        private const float OffSeconds = 0.15f, StillSeconds = 0.2f;

        // A press from before the game, or from before a question, is no new one, but who is still holding on after this long means it
        private const float MeansIt = 0.5f;

        /// <summary>A side as good as golden is golden, and one this much over it is dark: for the marks, and for what is said.</summary>
        private const float AsGood = 0.015f, TooDark = 0.05f;

        /// <summary>The fire is heard this long before it flares up, and flares for this long (s).</summary>
        public const float CrackleSeconds = 1.0f, FlareSeconds = 1.25f;

        // ...and is up, and down again, in this long (s)
        private const float LeapSeconds = 0.75f;

        // Past the green a side gets this much darker than golden for all the heat that is too much (and Level.Scorch quicker)
        private const float Scorches = 3.2f;

        private const float FromBarely = 0.32f, ToCharred = 0.20f;

        private ArtRandom _random;
        private MiniGameNews _news;
        private float _rest;        // of a tick
        private bool _down, _fresh, _blew;
        private bool _home;
        private float _spin, _push, _out, _pulled, _old, _fire, _leap, _breathA, _breathB;
        private float _off, _still, _saysFor;
        private readonly float[] _toasted = new float[Each * Sides];
        private readonly int[] _points = new int[Each];
        private int _total;
        private string _said, _says;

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

        /// <summary>How hot it is where the marshmallow is held: 0 none, 1 in the flames of a quiet fire.</summary>
        public float Hot => Math.Max(0f, (Near - Safe) / (1f - Safe)) * Burns;

        /// <summary>How hot the fire burns now: 1 as a rule.</summary>
        private float Burns => (1f + Breath) * (1f + (Level.FlareHeat - 1f) * Flare);

        /// <summary>How near it has to be held just now for this heat.</summary>
        public float NearFor(float hot) => Safe + (1f - Safe) * hot / Burns;

        /// <summary>The green on the bar: from here to here it is held just right, as the fire burns now.</summary>
        public float GreenFrom => Math.Clamp(NearFor(Level.GreenFrom), 0f, 1f);
        public float GreenTo => Math.Clamp(NearFor(Level.GreenTo), 0f, 1f);

        /// <summary>It is held where the heat is right.</summary>
        public bool InGreen => Hot >= Level.GreenFrom && Hot <= Level.GreenTo;

        /// <summary>The player is turning it.</summary>
        public bool Turning { get; private set; }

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
            _rest = _old = _leap = Clock = Crackle = Flare = Breath = 0f;
            _down = true;
            _fresh = _blew = Turning = false;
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
            Angle = _spin = _push = _out = _pulled = _off = 0f;
            Burning = _home = false;
            SinceBlown = 99f;
            // The first thing there is to do can be done at once, and is not said twice
            _said = Now > 0 ? ToastText.Next : null;
            _says = Now > 0 ? null : ToastText.HoldTheButton;
            _saysFor = 0f;
            _still = StillSeconds;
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
            _old = input.HeldOver || input.Button && !_fresh ? _old + seconds : 0f;
            bool turns = button || _old >= MeansIt;
            // To the right and up are both nearer: whichever way the hand goes by itself is the right one
            if (Phase == ToastPhase.Toast) Move((input.DragX + input.DragY) / DragAcross);
            float push = Math.Clamp(input.X + input.Y, -1f, 1f);

            _rest += seconds;
            while (_rest >= Tick)
            {
                _rest -= Tick;
                bool pressed = button && !_down;
                _down = button;
                One(pressed, turns, push);
            }
        }

        private void One(bool pressed, bool held, float push)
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
                    Turn(held);
                    Say();
                    if (InPhase < SkewerSeconds) break;
                    Enter(ToastPhase.Toast);
                    if (_said == null) break;
                    // The news of a fresh one has been read: what there is to do now is new
                    _says = null;
                    Say();
                    break;
                case ToastPhase.Toast:
                    Slide(push);
                    Toast(pressed, held);
                    Say();
                    if (Left <= 0f || _out >= (_home ? 0.1f : AllGolden ? OutSeconds : OutPaleSeconds)) TakeOff();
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
            // Up and down no quicker than the stick can follow it, and with no jolt at either end
            _leap = Math.Clamp(_leap + (flares ? Tick : -Tick) / LeapSeconds, 0f, 1f);
            Flare = _leap * _leap * (3f - 2f * _leap);
            Breath = Level.Breath * (0.65f * MathF.Sin(0.9f * Level.Pace * Clock + _breathA) + 0.35f * MathF.Sin(2.1f * Level.Pace * Clock + _breathB));
            if (_fire <= -FlareSeconds) _fire = NextFlare();
        }

        // _push is how long it has gone one way, less than nothing for back
        private void Slide(float push)
        {
            if (_home)
            {
                Near = Math.Max(0f, Near - HomeSpeed * Tick);
                return;
            }
            if (Math.Abs(push) < 0.05f)
            {
                _push = 0f;
                return;
            }
            if (push > 0f != _push > 0f) _push = 0f;
            _push += push > 0f ? Tick : -Tick;
            Move(push * Slides * (Gently + (1f - Gently) * Math.Min(1f, Math.Abs(_push) / PushSeconds)) * Tick);
        }

        private void Move(float by)
        {
            if (by == 0f || _home) return;
            Near = Math.Clamp(Near + by, 0f, 1f);
            // One pull, not a little back now and a little back then
            if (by > 0f || !AllGolden) _pulled = 0f;
            else if ((_pulled -= by) >= PullsHome && !Burning) _home = true;
        }

        private void Turn(bool held)
        {
            Turning = held && !Burning;
            _spin += ((Turning ? TurnSpeed : 0f) - _spin) * Math.Min(1f, 14f * Tick);
            Angle += _spin * Tick;
            if (Angle > 2f * MathF.PI) Angle -= 2f * MathF.PI;
        }

        private void Toast(bool pressed, bool held)
        {
            // Its first press blows a burning one out; the stick turns with the next, or once it is held on
            if (Burning && pressed)
            {
                BlowOut();
                _blew = true;
            }
            if (!held || SinceBlown >= MeansIt) _blew = false;
            Turn(held && !_blew);

            float hot = Hot, ends = Becomes(hot), quick = Level.Heat * Tick * (hot <= Level.GreenTo ? Math.Min(1f, hot / Level.GreenFrom) : 1f + Level.Scorch * (hot - Level.GreenTo));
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

        // What there is to do, first things first: turn it, keep it in the green, and go on so. One thing at a time, till
        // it can have been read and done
        private void Say()
        {
            float hot = Hot;
            _still = Turning ? 0f : _still + Tick;
            _off = hot < Level.GreenFrom ? Math.Min(_off, 0f) - Tick : hot > Level.GreenTo ? Math.Max(_off, 0f) + Tick : 0f;
            _saysFor += Tick;

            string says = Burning ? ToastText.Burns
                : AllGolden ? Darkest > Level.GoldTo + TooDark ? ToastText.Finished : ToastText.PullOut
                : _still >= StillSeconds && !_blew ? ToastText.HoldTheButton
                : _off >= OffSeconds ? ToastText.Back
                : _off <= -OffSeconds ? ToastText.Nearer
                : ToastText.JustRight;
            if (says == _says) return;
            bool fire = Burning || _says == ToastText.Burns;
            if (_says != null && !fire && _saysFor < SaysSeconds) return;
            _says = says;
            _saysFor = 0f;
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
                for (int i = 0; i < Sides; i++) if (_toasted[Now * Sides + i] < Level.GoldFrom - AsGood) return false;
                return true;
            }
        }

        /// <summary>How the side that comes to the fire as the i-th looks: they come one after another as the stick is turned.</summary>
        public MiniGamePip Pip(int i)
        {
            float at = Toasted(Now, Sides - i);
            if (at > Level.GoldTo + TooDark) return MiniGamePip.Dark;
            if (at >= Level.GoldFrom - AsGood) return MiniGamePip.Golden;
            return at > 0.45f * Level.GoldFrom ? MiniGamePip.Warm : MiniGamePip.Pale;
        }

        /// <summary>...and which of them is at the fire now.</summary>
        public int PipAtTheFire => (int)MathF.Round(Angle / (2f * MathF.PI) * Sides) & (Sides - 1);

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
            if (Phase == ToastPhase.Toast || Phase == ToastPhase.Skewer && _said == null) view.Headline = _says;
            else view.Headline = _said;
            if (view.Headline == ToastText.HoldTheButton) view.HeadlineKeys = ToastText.HoldTheKey;
            if (Phase != ToastPhase.Toast && Phase != ToastPhase.Skewer)
            {
                // The button stays between two of them: a thumb that never left it holds the next one's too
                if (Phase != ToastPhase.Away || Done >= Each || Left <= 0f) return;
                view.Button = ToastText.HoldToTurn;
                view.ButtonLit = MiniGameButton.Idle;
                return;
            }

            // The bar is the way to the fire: the needle the hand, the green the fire's
            view.HasBar = true;
            view.Bar = Near;
            view.GreenFrom = GreenFrom;
            view.GreenTo = GreenTo;
            view.LowLabel = ToastText.Cold;
            view.HighLabel = ToastText.Hot;
            view.PipNow = PipAtTheFire;
            for (int i = 0; i < Sides; i++) view.SetPip(i, Pip(i));
            view.Button = Burning ? ToastText.Blow : ToastText.HoldToTurn;
            bool golden = AllGolden;
            view.ButtonLit = Burning ? MiniGameButton.Wanted : golden ? MiniGameButton.Idle : Turning ? MiniGameButton.Held : MiniGameButton.Wanted;
            if (Phase != ToastPhase.Toast || Burning) return;
            // The arrows wait for nothing: they are the needle and the green, and no words
            view.Lean = golden || Hot > Level.GreenTo ? -1 : Hot < Level.GreenFrom ? 1 : 0;
        }

        public void Stage(bool tall, out Vec3 eye, out Vec3 look, out float fieldOfView) => ToastLook.Stage(this, tall, out eye, out look, out fieldOfView);
    }
}
