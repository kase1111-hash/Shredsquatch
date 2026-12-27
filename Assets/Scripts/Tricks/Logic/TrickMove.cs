using Shredsquatch.Core;

namespace Shredsquatch.Tricks
{
    /// <summary>
    /// What counts as doing the same thing again, as one number: a spin's tier, the number of flips and
    /// whether it was a rodeo. Which way a flip went and which grab was held do not matter; grabs alone are all
    /// one move, and so are the grinds on one kind of thing. No engine, no text.
    /// </summary>
    public static class TrickMove
    {
        /// <summary>No trick.</summary>
        public const int None = 0;
        /// <summary>A grab and nothing else.</summary>
        public const int Grab = 1;

        private const int FirstGrind = 100, FirstAir = 1000;

        /// <summary>An air: the spin's paid tier (0: none; a rodeo has none of its own), its flips, a rodeo or not, a grab or not.</summary>
        public static int Air(int spinTier, int flips, bool rodeo, bool grab)
        {
            if (spinTier <= 0 && flips <= 0) return grab ? Grab : None;
            return FirstAir + flips * 16 + (rodeo ? 0 : spinTier) * 2 + (rodeo ? 1 : 0);
        }

        /// <summary>A grind: the three park boxes are one kind, the cables one, and the logs and fallen trees one.</summary>
        public static int Grind(RailType type) => FirstGrind + (int)KindOf(type);

        private static RailType KindOf(RailType type)
        {
            switch (type)
            {
                case RailType.FlatBox:
                case RailType.DownBox: return RailType.FunBox;
                case RailType.ChairliftCable: return RailType.Cable;
                case RailType.LogPile: return RailType.FallenPine;
                default: return type;
            }
        }
    }

    /// <summary>The run's last few moves (Constants.Combo.RepeatMemory), for the marks down on doing the same one over and over. The end of a combo leaves them.</summary>
    public sealed class MoveMemory
    {
        private readonly int[] _moves = new int[Constants.Combo.RepeatMemory];
        private int _next;

        /// <summary>How many times this move stands among them.</summary>
        public int Count(int move)
        {
            int n = 0;
            for (int i = 0; i < _moves.Length; i++)
            {
                if (_moves[i] == move) n++;
            }
            return n;
        }

        public void Add(int move)
        {
            _moves[_next] = move;
            _next = (_next + 1) % _moves.Length;
        }

        /// <summary>A new run.</summary>
        public void Clear()
        {
            System.Array.Clear(_moves, 0, _moves.Length);
            _next = 0;
        }
    }
}
