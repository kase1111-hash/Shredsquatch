using System;

namespace Shredsquatch.Modes
{
    /// <summary>What the HUD's mark says of the ghost.</summary>
    public enum GhostCueKind
    {
        None,       // it is ahead, where one sees it
        Level,      // it is alongside, and out of the view
        Behind      // the rider is ahead of it
    }

    /// <summary>
    /// The HUD's one mark for the ghost, for when a look down the slope does not show it. No view of the
    /// rider shows what is behind them, and an upright screen, or the rider's own eyes, not even what is
    /// beside them. So: nothing while it is in sight ahead, a mark to the side while it is level and out of
    /// the view, and one pointing back while it is behind, plainest while it is close. Engine-free.
    /// </summary>
    public sealed class GhostCue
    {
        /// <summary>It is behind from here (m), and is not again until it is as far ahead.</summary>
        public const double BehindAt = 1.0;

        /// <summary>Further ahead than this (m) it is in the view of anyone who looks down the slope.</summary>
        public const double LevelTo = 8.0;

        /// <summary>The faintest the mark gets, of 1, and how far behind (m) it is there.</summary>
        public const double Faintest = 0.5, FaintestAt = 150.0;

        private const double Holds = 0.25;          // seconds it has to be out of the view, or back in it
        private const double FadeSeconds = 0.2;

        private bool _hidden;
        private double _held;

        /// <summary>What to show. It stays while it fades: nothing is to be seen once Strength is 0.</summary>
        public GhostCueKind Kind { get; private set; }

        /// <summary>How plain it is, of 1.</summary>
        public double Strength { get; private set; }

        /// <summary>Nothing is shown, at once.</summary>
        public void Reset()
        {
            Kind = GhostCueKind.None;
            Strength = 0.0;
            _hidden = false;
            _held = 0.0;
        }

        /// <summary>One frame on: how far ahead the ghost is (m), and whether the figure is in the view.</summary>
        public GhostCueKind Step(double gap, bool figureInView, double dt)
        {
            _held = _hidden == !figureInView ? 0.0 : _held + dt;
            if (_held >= Holds)
            {
                _hidden = !_hidden;
                _held = 0.0;
            }

            GhostCueKind now = Wanted(gap);
            if (now != GhostCueKind.None) Kind = now;
            double want = now == GhostCueKind.Behind ? 1.0 - (1.0 - Faintest) * Math.Min(1.0, Math.Max(0.0, -gap / FaintestAt))
                : now == GhostCueKind.Level ? 1.0 : 0.0;

            double most = dt / FadeSeconds;
            Strength += Math.Max(-most, Math.Min(most, want - Strength));
            if (now == GhostCueKind.None && Strength <= 0.0) Kind = GhostCueKind.None;
            return Kind;
        }

        /// <summary>The ghost is gone: one frame of the mark going too.</summary>
        public void Leave(double dt)
        {
            Strength = Math.Max(0.0, Strength - dt / FadeSeconds);
            if (Strength <= 0.0) Kind = GhostCueKind.None;
        }

        private GhostCueKind Wanted(double gap)
        {
            bool wasBehind = Kind == GhostCueKind.Behind;
            if (gap < (wasBehind ? BehindAt : -BehindAt)) return GhostCueKind.Behind;
            return _hidden && gap < LevelTo ? GhostCueKind.Level : GhostCueKind.None;
        }
    }
}
