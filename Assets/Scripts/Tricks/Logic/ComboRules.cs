using Shredsquatch.Core;

namespace Shredsquatch.Tricks
{
    /// <summary>
    /// The combo (batch 8, the player's Bug 1): only a trick (a spin, a grab, a flip, or a grind of some
    /// length) is a link; a plain air pays at x1 and neither extends nor refreshes a combo; a trick whose air
    /// began within ChainWindow of the last link's landing chains; the same move as the last link (TrickMove)
    /// adds no link but keeps the chain alive; a sketchy landing still links; a crash ends it. It does not run
    /// out on a rail. A move done over and over pays less and less (RepeatFactor). No engine.
    /// </summary>
    public static class ComboRules
    {
        /// <summary>Seconds from the last link's landing to the next air's start within which a trick chains.</summary>
        public const float ChainWindow = Constants.Combo.ChainWindow;

        /// <summary>A landing links only with a trick in it.</summary>
        public static bool IsLink(bool spin, bool grab, bool flip) => spin || grab || flip;

        /// <summary>Whether an air that began at airStart chains on to the combo.</summary>
        public static bool Chains(in ComboState s, float airStart) => s.Count > 0 && airStart - s.LastLinkTime <= ChainWindow;

        /// <summary>A landing that paid: steps the combo. move is the trick's (TrickMove).</summary>
        public static ComboStep Land(ref ComboState s, bool isLink, int move, float airStart, float now)
        {
            if (!isLink) return ComboStep.None;
            ComboStep step;
            if (!Chains(s, airStart)) { s.Count = 1; step = ComboStep.Started; }
            else if (move == s.LastMove) step = ComboStep.Repeated;
            else { s.Count++; step = ComboStep.Extended; }
            s.LastLinkTime = now;
            s.LastMove = move;
            return step;
        }

        /// <summary>On the snow past the window since the last link: the combo is over.</summary>
        public static bool Lapsed(in ComboState s, float now) => s.Count > 0 && now - s.LastLinkTime > ChainWindow;

        /// <summary>On a rail or a box: the window waits, and starts afresh when the grind is over.</summary>
        public static void Hold(ref ComboState s, float now)
        {
            if (s.Count > 0) s.LastLinkTime = now;
        }

        /// <summary>The combo's multiplier: 1, 1.5, 2, 2.5, then Constants.Combo.MaxMultiplier.</summary>
        public static float Multiplier(int count) => count switch
        {
            <= 1 => 1f,
            2 => 1.5f,
            3 => 2f,
            4 => 2.5f,
            _ => Constants.Combo.MaxMultiplier
        };

        /// <summary>
        /// A move's share of its points by how often it stands among the run's last few (MoveMemory): full with none
        /// or one, then a half, a quarter, a tenth. fresh: it starts a new combo, and is never marked down below a half.
        /// </summary>
        public static float RepeatFactor(int before, bool fresh)
        {
            if (before <= 1) return 1f;
            if (before == 2 || fresh) return Constants.Combo.RepeatPenalty50;
            return before == 3 ? Constants.Combo.RepeatPenalty25 : Constants.Combo.RepeatPenaltyMin;
        }
    }
}
