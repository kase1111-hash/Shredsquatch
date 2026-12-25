using Shredsquatch.Core;

namespace Shredsquatch.Lake.Curling
{
    /// <summary>
    /// One game to a lake: remembers the lake whose ice the last stone was thrown on, so its mat asks no second
    /// time in the same run, and the next lake's does. A game left before its first stone leaves the mat open.
    /// Engine-free.
    /// </summary>
    public sealed class CurlingVisit
    {
        private bool _played;
        private int _cycle, _lane;

        public bool MayPlay(int cycle, int lane) => !_played || cycle != _cycle || lane != _lane;

        /// <summary>A stone was thrown on this lake.</summary>
        public void Note(int cycle, int lane)
        {
            _played = true;
            _cycle = cycle;
            _lane = lane;
        }

        /// <summary>A new run.</summary>
        public void Forget() => _played = false;

        /// <summary>Write down the lake that has had its game.</summary>
        public void Keep(KeptRun run)
        {
            run.CurledCycle = _played ? _cycle : -1;
            run.CurledLane = _played ? _lane : -1;
        }

        /// <summary>A kept run is ridden on: the lake it was played on asks no second time.</summary>
        public void Restore(KeptRun run)
        {
            if (run.CurledCycle >= 0) Note(run.CurledCycle, run.CurledLane);
            else Forget();
        }
    }

    /// <summary>What the mat answers a rider.</summary>
    public enum CurlingWelcome
    {
        /// <summary>Not on the mat's snow, in the air, down, or already told.</summary>
        Nothing = 0,
        Play = 1,
        TooFast = 2,
        /// <summary>A hurt skier is on the sled: home first.</summary>
        Towing = 3
    }

    /// <summary>When the mat above the sheet starts a game.</summary>
    public static class CurlingMatRules
    {
        /// <summary>The rider has slowed down enough to step off (km/h).</summary>
        public const float SlowKmh = 25f;

        public static CurlingWelcome Ask(bool grounded, bool down, bool towing, float kmh)
        {
            if (!grounded || down) return CurlingWelcome.Nothing;
            if (towing) return CurlingWelcome.Towing;
            return kmh <= SlowKmh ? CurlingWelcome.Play : CurlingWelcome.TooFast;
        }
    }
}
