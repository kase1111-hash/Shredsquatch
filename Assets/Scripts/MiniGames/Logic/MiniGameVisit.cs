using Shredsquatch.Core;

namespace Shredsquatch.MiniGames
{
    /// <summary>
    /// Each game once to its place: which lake has been fished on, and which of the games in which lodge have been
    /// played, and won. The next lake and the next lodge have them all again. GameManager holds the run's own, and
    /// writes it into the kept run. The curling remembers its lake by itself (CurlingVisit). Engine-free.
    /// </summary>
    public sealed class MiniGameVisit
    {
        // The mask has a bit for each game played, by its number, and as far up again one for each that was won
        private const int WonShift = 16;
        private const int AllOfTheLodge = 1 << (int)MiniGameKind.Darts | 1 << (int)MiniGameKind.Marshmallow | 1 << (int)MiniGameKind.Shuffleboard;

        private int _lakeCycle = -1, _lakeLane;
        private int _lodgeCycle = -1, _lodgeLane, _lodgeMask;

        /// <summary>One of the lodge's three.</summary>
        public static bool IsInTheLodge(MiniGameKind kind)
        {
            return kind == MiniGameKind.Darts || kind == MiniGameKind.Marshmallow || kind == MiniGameKind.Shuffleboard;
        }

        /// <summary>The game has not been played on this lake, or in this lodge. False for one that is not kept here.</summary>
        public bool MayPlay(MiniGameKind kind, int cycle, int lane)
        {
            if (kind == MiniGameKind.IceFishing) return cycle != _lakeCycle || lane != _lakeLane;
            return IsInTheLodge(kind) && (cycle != _lodgeCycle || lane != _lodgeLane || (_lodgeMask & 1 << (int)kind) == 0);
        }

        /// <summary>It has had its game now. won: and the player won it.</summary>
        public void Note(MiniGameKind kind, int cycle, int lane, bool won = false)
        {
            if (kind == MiniGameKind.IceFishing)
            {
                _lakeCycle = cycle;
                _lakeLane = lane;
                return;
            }
            if (!IsInTheLodge(kind)) return;

            if (cycle != _lodgeCycle || lane != _lodgeLane) _lodgeMask = 0;
            _lodgeCycle = cycle;
            _lodgeLane = lane;
            _lodgeMask |= 1 << (int)kind;
            if (won) _lodgeMask |= 1 << (int)kind + WonShift;
        }

        /// <summary>All three games of the last lodge were won.</summary>
        public bool SweptTheLodge => _lodgeCycle >= 0 && (_lodgeMask >> WonShift & AllOfTheLodge) == AllOfTheLodge;

        /// <summary>A new run.</summary>
        public void Forget()
        {
            _lakeCycle = _lodgeCycle = -1;
            _lakeLane = _lodgeLane = _lodgeMask = 0;
        }

        /// <summary>Write down what has been played.</summary>
        public void Keep(KeptRun run)
        {
            run.FishedCycle = _lakeCycle;
            run.FishedLane = _lakeLane;
            run.LodgeGameCycle = _lodgeCycle;
            run.LodgeGameLane = _lodgeLane;
            run.LodgeGameMask = _lodgeMask;
        }

        /// <summary>A kept run is ridden on.</summary>
        public void Restore(KeptRun run)
        {
            Forget();
            if (run.FishedCycle >= 0) Note(MiniGameKind.IceFishing, run.FishedCycle, run.FishedLane);
            if (run.LodgeGameCycle < 0) return;
            _lodgeCycle = run.LodgeGameCycle;
            _lodgeLane = run.LodgeGameLane;
            _lodgeMask = run.LodgeGameMask;
        }
    }
}
