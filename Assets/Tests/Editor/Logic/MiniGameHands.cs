using System;
using Shredsquatch.Art;
using Shredsquatch.Core;
using Shredsquatch.MiniGames;

namespace Shredsquatch.Tests
{
    /// <summary>
    /// Hands that play the small games as people do: they see late, they press early or late, and they do not hit what
    /// they aim at. Three of them: clumsy, fair and good. What the difficulties are worth is measured with these.
    /// </summary>
    internal sealed class Hand
    {
        public const int Clumsy = 0, Fair = 1, Good = 2;
        public static readonly string[] Names = { "clumsy", "fair", "good" };

        public const float Frame = 1f / 60f;

        public readonly int Skill;
        private ArtRandom _random;

        public Hand(int skill, int seed)
        {
            Skill = skill;
            _random = new ArtRandom(seed * 131 + skill * 17 + 3);
            for (int i = 0; i < 4; i++) _random.Next();
        }

        public float Of(float clumsy, float fair, float good) => Skill == Clumsy ? clumsy : Skill == Fair ? fair : good;

        /// <summary>About the middle, never further off than spread, mostly nearer.</summary>
        public float About(float middle, float spread) => middle + spread * (_random.Next() + _random.Next() - 1f);
        public bool Chance(float share) => _random.Next() < share;

        // What was to be seen a while ago
        private readonly float[] _seen = new float[64];
        private int _at;
        public float Late(float now, float seconds)
        {
            _seen[_at & 63] = now;
            int back = Math.Min(Math.Min(63, _at), (int)(seconds / Frame));
            float then = _seen[(_at - back) & 63];
            _at++;
            return then;
        }

        #region Fishing

        private float _next, _side;
        private bool _reels;
        private FishingPhase _phase = FishingPhase.Over;

        /// <summary>One game of ice fishing to its end.</summary>
        public static FishingGame Fish(Difficulty difficulty, int skill, int seed)
        {
            var game = new FishingGame();
            game.Begin(difficulty, seed);
            var hand = new Hand(skill, seed);
            for (int i = 0; i < 60 * 240 && !game.Over; i++) game.Step(Frame, hand.Fishing(game));
            return game;
        }

        public MiniGameInput Fishing(FishingGame game)
        {
            var input = new MiniGameInput();
            bool began = game.Phase != _phase;
            _phase = game.Phase;
            _next -= Frame;
            float tension = Late(game.Tension, Of(0.40f, 0.24f, 0.14f)), swims = game.Swims;
            switch (game.Phase)
            {
                case FishingPhase.Jig:
                    if (began) _next = About(0.6f, 0.3f);
                    if (_next > 0f) break;
                    input.Button = true;
                    _next = About(Of(0.75f, 0.75f, 0.8f), Of(0.5f, 0.28f, 0.12f));
                    break;
                case FishingPhase.Nibble:
                    // Some press at the first twitch of the float
                    if (began) _next = Chance(Of(0.45f, 0.12f, 0.03f)) ? About(0.9f, 0.4f) : 99f;
                    input.Button = _next <= 0f;
                    break;
                case FishingPhase.Bite:
                    if (began) _next = About(Of(0.62f, 0.45f, 0.33f), Of(0.40f, 0.22f, 0.10f));
                    input.Button = _next <= 0f;
                    break;
                case FishingPhase.Reel:
                    if (began)
                    {
                        _reels = false;
                        _side = 0f;
                        _next = 0.2f;
                    }
                    if (tension > Of(0.95f, 0.86f, 0.88f)) _reels = false;
                    else if (tension < Of(0.50f, 0.58f, 0.70f)) _reels = true;
                    input.Button = _reels;
                    // Leaning the rod against the fish is what the good ones have found out, and the fair ones now and then
                    if (_next <= 0f)
                    {
                        _next = Of(0.5f, 0.4f, 0.25f);
                        _side = Chance(Of(0.10f, 0.55f, 0.95f)) ? -Math.Sign(swims) : 0f;
                    }
                    input.X = _side;
                    break;
            }
            return input;
        }

        #endregion

        #region Toasting

        private float _near, _dodge, _pause, _sure, _way;
        private ToastPhase _toast = ToastPhase.Over;

        /// <summary>One game of toasting to its end.</summary>
        public static ToastGame Toast(Difficulty difficulty, int skill, int seed)
        {
            var game = new ToastGame();
            game.Begin(difficulty, seed);
            var hand = new Hand(skill, seed);
            for (int i = 0; i < 60 * 120 && !game.Over; i++) game.Step(Frame, hand.Toasting(game));
            return game;
        }

        public MiniGameInput Toasting(ToastGame game)
        {
            var input = new MiniGameInput();
            bool began = game.Phase != _toast;
            _toast = game.Phase;
            // How far the needle is from the middle of the green, in halves of the green
            float from = game.GreenFrom, to = game.GreenTo;
            float off = Late((game.Near - 0.5f * (from + to)) / (0.5f * (to - from)), Of(0.42f, 0.28f, 0.16f));
            if (game.Phase != ToastPhase.Toast) return input;

            if (began)
            {
                // Where in the green each likes to be, and how soon it looks done to them
                _near = About(0f, Of(0.7f, 0.4f, 0.1f));
                _way = 0f;
                _sure = About(Of(0.9f, 0.4f, 0.2f), Of(0.9f, 0.4f, 0.1f));
                _dodge = _pause = 0f;
            }

            if (game.Burning)
            {
                // It takes a moment to believe it
                _next -= Frame;
                input.Button = _next <= 0f;
                return input;
            }
            _next = About(Of(0.9f, 0.6f, 0.4f), 0.2f);

            // To the green's near side when the fire crackles: who sees it draw in
            if (game.Crackle > 0f && _dodge == 0f) _dodge = Chance(Of(0.35f, 0.70f, 0.97f)) ? 1f : -1f;
            if (game.Crackle <= 0f && game.Flare < 0.2f) _dodge = 0f;
            bool back = _dodge > 0f && (game.Crackle > Of(0.7f, 0.5f, 0.4f) || game.Flare > 0.2f);

            // Golden all round, and it has been seen: out with it
            if (game.AllGolden) _sure -= Frame;
            if (_sure <= 0f)
            {
                input.Y = -1f;
                return input;
            }

            // A key held till it looks right again, and turned on and on with a stop now and then
            off -= back ? -0.6f : _near;
            if (Math.Abs(off) > Of(0.9f, 0.6f, 0.4f)) _way = -Math.Sign(off);
            else if (off * _way >= 0f || Math.Abs(off) < 0.2f) _way = 0f;
            input.X = _way;
            _pause -= Frame;
            if (_pause < -About(1.6f, 0.8f)) _pause = About(Of(1.2f, 0.6f, 0.25f), Of(1.2f, 0.5f, 0.2f));
            input.Button = _pause <= 0f;
            return input;
        }

        /// <summary>
        /// Somebody at the keys, all or nothing, who sees the bar and reads the line a third of a second late: a key is held (or tapped)
        /// till the needle is in the green, and the button is another matter.
        /// </summary>
        public enum Turns
        {
            /// <summary>Has understood it: turns all the time.</summary>
            Always,
            /// <summary>Turns while the line says so, to the letter: lets go when it speaks of something else.</summary>
            WhenTold,
            /// <summary>Turns once told to, but does one thing at a time: not while going nearer or back.</summary>
            BetweenMoves,
            Never
        }

        public static ToastGame ToastOnKeys(Difficulty difficulty, Turns turns, bool taps, int seed, Action<ToastGame, MiniGameView> look = null)
        {
            var game = new ToastGame();
            game.Begin(difficulty, seed);
            var hand = new Hand(Fair, seed);
            int late = (int)((0.25f + 0.10f * hand._random.Next()) / Frame), reads = late + (int)(0.25f / Frame);
            var seen = new MiniGameView[64];
            float key = 0f, down = 0f, rest = 0f;
            bool told = false;
            for (int i = 0; i < 60 * 120 && !game.Over; i++)
            {
                var view = new MiniGameView();
                game.Tell(ref view);
                look?.Invoke(game, view);
                seen[i & 63] = view;
                MiniGameView bar = seen[Math.Max(0, i - late) & 63];
                string line = seen[Math.Max(0, i - reads) & 63].Headline;
                var input = new MiniGameInput();
                if (game.Phase == ToastPhase.Toast && line == ToastText.Burns)
                {
                    input.Button = i / 12 % 2 == 0;
                    input.X = -1f;
                }
                else if (game.Phase == ToastPhase.Toast && game.AllGolden && (line == ToastText.PullOut || line == ToastText.Finished))
                {
                    input.X = -1f;
                }
                else if (game.Phase == ToastPhase.Toast)
                {
                    float way = !bar.HasBar ? 0f : bar.Bar < bar.GreenFrom ? 1f : bar.Bar > bar.GreenTo ? -1f : 0f;
                    if (!taps) input.X = way;
                    else if (down > 0f) input.X = key;
                    else if (rest <= 0f && way != 0f)
                    {
                        input.X = key = way;
                        down = hand.About(0.14f, 0.06f);
                        rest = hand.About(0.16f, 0.06f);
                    }
                    if (down > 0f) down -= Frame;
                    else rest -= Frame;

                    bool now = line == ToastText.HoldTheButton || line == ToastText.JustRight;
                    told |= now;
                    input.Button = turns == Turns.Always || turns == Turns.WhenTold && now || turns == Turns.BetweenMoves && told && input.X == 0f;
                }
                game.Step(Frame, input);
            }
            return game;
        }

        #endregion

        #region Shuffleboard

        private float _aimAt, _letAt;
        private ShufflePhase _shuffle = ShufflePhase.Over;

        /// <summary>One game of shuffleboard to its end.</summary>
        public static ShuffleGame Shuffle(Difficulty difficulty, int skill, int seed)
        {
            var game = new ShuffleGame();
            game.Begin(difficulty, seed);
            var hand = new Hand(skill, seed);
            for (int i = 0; i < 60 * 240 && !game.Over; i++) game.Step(Frame, hand.Shuffling(game));
            return game;
        }

        public MiniGameInput Shuffling(ShuffleGame game)
        {
            var input = new MiniGameInput();
            bool began = game.Phase != _shuffle;
            _shuffle = game.Phase;
            if (!game.MyTurn) return input;
            switch (game.Phase)
            {
                case ShufflePhase.Aim:
                    if (began)
                    {
                        // Beside one's own that lie there, or at one of hers; and in the green, nearer or further from its middle
                        _aimAt = (game.Now / 2 % 3 - 1) * 0.17f;
                        for (int i = 0; i < game.Now; i += 2)
                        {
                            Puck p = game.Sim.Pucks[i];
                            if (game.Sim.PointsOf(i) >= 2 && Chance(Of(0.2f, 0.5f, 0.6f))) _aimAt = p.X * 8.6f / (p.Z - ShuffleTable.StartZ);
                        }
                        _aimAt = Math.Clamp(_aimAt, -0.28f, 0.28f) + About(0f, Of(0.22f, 0.10f, 0.04f));
                        float middle = ShuffleLevel.BarFor(ShuffleSim.SpeedFor(Of(8.0f, 8.1f, 8.35f)));
                        // What is off in time is off on the bar, and more so on a quick one
                        _letAt = middle * game.Level.FillSeconds + About(0f, Of(0.42f, 0.18f, 0.06f));
                        _next = 2.5f;
                    }
                    _next -= Frame;
                    float off = _aimAt - game.Aim;
                    if (Math.Abs(off) > 0.015f && _next > 0f) input.X = Math.Sign(off);
                    else input.Button = true;
                    break;
                case ShufflePhase.Hold:
                    _letAt -= Frame;
                    input.Button = _letAt > 0f;
                    break;
            }
            return input;
        }

        #endregion
    }
}
