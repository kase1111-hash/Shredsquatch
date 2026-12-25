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

        private float _turn, _near, _dodge, _angle;
        private int _turns;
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
            float facing = Late(game.Facing, Of(0.40f, 0.28f, 0.15f));
            if (game.Phase != ToastPhase.Toast) return input;

            if (began)
            {
                // As near as each dares to
                _near = About(Of(0.68f, 0.62f, 0.60f), Of(0.30f, 0.18f, 0.06f));
                _turn = _dodge = 0f;
                _turns = 0;
            }

            if (game.Burning)
            {
                // It takes a moment to believe it
                _next -= Frame;
                input.Button = _next <= 0f;
                return input;
            }
            _next = About(Of(0.9f, 0.6f, 0.4f), 0.2f);

            // Back a little when the fire crackles: who hears it
            if (game.Crackle > 0f && _dodge == 0f) _dodge = Chance(Of(0.35f, 0.70f, 0.97f)) ? 1f : -1f;
            if (game.Crackle <= 0f && game.Flare < 0.2f) _dodge = 0f;
            bool back = _dodge > 0f && (game.Crackle > Of(0.7f, 0.5f, 0.3f) || game.Flare > 0.2f);

            // All round, and the last side is done: out with it. The clumsy one counts wrong now and then
            float middle = 0.5f * (game.Level.GoldFrom + game.Level.GoldTo);
            bool done = _turns >= 4 && _turn <= 0f;
            float to = done ? 0f : back ? ToastGame.Safe : _near;
            if (Math.Abs(game.Near - to) > 0.03f || done) input.Y = game.Near > to ? -1f : 1f;
            if (done) return input;

            if (_turn > 0f)
            {
                float on = game.Angle - _angle;
                _turn -= on < -1f ? on + 2f * MathF.PI : on;
                input.Button = _turn > 0f;
            }
            else if (facing > middle + About(Of(0f, -0.05f, -0.11f), Of(0.34f, 0.24f, 0.06f)))
            {
                // A quarter of the way round, more or less
                _turn = About(1.45f, Of(0.8f, 0.6f, 0.15f));
                _turns++;
            }
            _angle = game.Angle;
            return input;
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
