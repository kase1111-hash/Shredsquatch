using System;
using Shredsquatch.Core;

namespace Shredsquatch.Tricks
{
    /// <summary>
    /// The combo (batch 8, the player's Bug 1): only a trick (a spin, a grab or a flip) is a link; a
    /// plain air pays at x1 and neither extends nor refreshes a combo; a trick whose air began within
    /// ChainWindow of the last link's landing chains; the same trick as the last link adds no link but
    /// keeps the chain alive; a sketchy landing still links; a crash ends it. No engine.
    /// </summary>
    public static class ComboRules
    {
        /// <summary>Seconds from the last link's landing to the next air's start within which a trick chains.</summary>
        public const float ChainWindow = Constants.Combo.ChainWindow;

        /// <summary>A landing links only with a trick in it.</summary>
        public static bool IsLink(bool spin, bool grab, bool flip) => spin || grab || flip;

        /// <summary>Whether an air that began at airStart chains on to the combo.</summary>
        public static bool Chains(in ComboState s, float airStart) => s.Count > 0 && airStart - s.LastLinkTime <= ChainWindow;

        /// <summary>A landing that paid: steps the combo. name is the trick's name as shown.</summary>
        public static ComboStep Land(ref ComboState s, bool isLink, string name, float airStart, float now)
        {
            if (!isLink) return ComboStep.None;
            ComboStep step;
            if (!Chains(s, airStart)) { s.Count = 1; step = ComboStep.Started; }
            else if (string.Equals(name, s.LastLinkName, StringComparison.Ordinal)) step = ComboStep.Repeated;
            else { s.Count++; step = ComboStep.Extended; }
            s.LastLinkTime = now;
            s.LastLinkName = name;
            return step;
        }

        /// <summary>On the snow past the window since the last link: the combo is over.</summary>
        public static bool Lapsed(in ComboState s, float now) => s.Count > 0 && now - s.LastLinkTime > ChainWindow;

        /// <summary>The combo's multiplier: 1, 1.5, 2, 2.5, then Constants.Combo.MaxMultiplier.</summary>
        public static float Multiplier(int count) => count switch
        {
            <= 1 => 1f,
            2 => 1.5f,
            3 => 2f,
            4 => 2.5f,
            _ => Constants.Combo.MaxMultiplier
        };

        /// <summary>A spin's share of its points on its uses-th use in one combo: full twice, then a half, a quarter, a tenth.</summary>
        public static float RepeatFactor(int uses) => uses switch
        {
            <= 2 => 1f,
            3 => Constants.Combo.RepeatPenalty50,
            4 => Constants.Combo.RepeatPenalty25,
            _ => Constants.Combo.RepeatPenaltyMin
        };
    }
}
