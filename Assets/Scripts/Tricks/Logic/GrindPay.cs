using System;

namespace Shredsquatch.Tricks
{
    /// <summary>How a grind that was ridden to its end counts in the combo and what it is paid with. No engine.</summary>
    public static class GrindPay
    {
        /// <summary>From this many metres a grind is a trick of the combo: a whole box, a bench, a shop's garden wall.</summary>
        public const float LinkMetres = 9f;

        /// <summary>The combo multiplies the points of a grind's first metres, up to here, and its small bonuses; the rest of a long rail pays as it is.</summary>
        public const float ComboMetres = 60f;

        /// <summary>
        /// The points of a grind: near, those the combo multiplies, and far, those of the metres past ComboMetres and
        /// the bonus for a whole long rail; others, what multiplies all of it (a repeat's share, a transfer, the Golden Board, the coins).
        /// </summary>
        public static int Points(int near, int far, float combo, float others)
        {
            return (int)MathF.Round((near * combo + far) * others);
        }

        /// <summary>
        /// Whether a grind is a transfer from the last one. leftByJump: that one ended with a jump; sameLine: this is
        /// the same rail or a piece of it; sinceLeft: seconds from that jump to this grind; touchedSnow: the board has been down in between.
        /// </summary>
        public static bool IsTransfer(bool leftByJump, bool sameLine, float sinceLeft, bool touchedSnow)
        {
            return leftByJump && !sameLine && (!touchedSnow || sinceLeft <= ComboRules.ChainWindow);
        }
    }

    /// <summary>What TrickController answers when a grind is about to be paid (LinkGrind).</summary>
    public struct GrindLink
    {
        /// <summary>The combo's multiplier; 1 for a grind too short to be a link.</summary>
        public float Combo;
        /// <summary>The share it pays as a move done over and over; 1 in full.</summary>
        public float Repeat;
        /// <summary>The combo as it stands with it; 0 for a grind that is no link.</summary>
        public int Count;
    }
}
