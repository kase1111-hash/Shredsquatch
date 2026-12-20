using System;

namespace Shredsquatch.Audio.Synth
{
    /// <summary>
    /// Playback rates for the sounds that climb along a streak. Speeding a clip up moves
    /// every note in it by the same interval, so each rung is an interval that puts the clip's
    /// notes back on notes of the soundtrack's key (A minor, the white keys). An even percentage
    /// per step would land between the notes and sound out of tune against the music.
    /// </summary>
    public static class PitchLadder
    {
        // Pitch classes, C = 0
        private const int B = 11;
        private const int C = 0;
        private const int E = 4;
        private const int G = 7;

        /// <summary>The two notes of the Coin sound, as pitch classes.</summary>
        public static readonly int[] CoinNotes = { B, E };

        /// <summary>The note of the ComboUp sound, as a pitch class.</summary>
        public const int ComboNote = E;

        /// <summary>The two notes of the ScorePop sound (a target hit), as pitch classes.</summary>
        public static readonly int[] TargetNotes = { G, C };

        // Semitones up from the clip as rendered. For the coin (B then E) these are the only
        // shifts within an octave that keep both notes on white keys: B-E, C-F, D-G, E-A, G-C,
        // A-D and B-E again
        private static readonly int[] CoinSteps = { 0, 1, 3, 5, 8, 10, 12 };

        // The combo note climbs the A minor pentatonic to its octave: E G A C D E
        private static readonly int[] ComboSteps = { 0, 3, 5, 8, 10, 12 };

        // For the score pop (G then C) the shifts within an octave that keep both notes on white
        // keys: G-C, A-D, B-E, C-F, D-G, E-A and G-C again
        private static readonly int[] TargetSteps = { 0, 2, 4, 5, 7, 9, 12 };

        public static int CoinRungs => CoinSteps.Length;
        public static int ComboRungs => ComboSteps.Length;
        public static int TargetRungs => TargetSteps.Length;

        /// <summary>Semitones above the rendered clip for the nth coin of a streak (0 = the first).</summary>
        public static int CoinSemitones(int streak)
        {
            return CoinSteps[Clamp(streak, CoinSteps.Length)];
        }

        /// <summary>Playback rate for the nth coin of a streak (0 = the first), 1 to 2.</summary>
        public static float Coin(int streak)
        {
            return Ratio(CoinSemitones(streak));
        }

        /// <summary>Semitones above the rendered clip for a combo of this many tricks (2 = its first link).</summary>
        public static int ComboSemitones(int combo)
        {
            return ComboSteps[Clamp(combo - 2, ComboSteps.Length)];
        }

        /// <summary>Playback rate for a combo that has just reached this many tricks, 1 to 2.</summary>
        public static float Combo(int combo)
        {
            return Ratio(ComboSemitones(combo));
        }

        /// <summary>Semitones above the rendered clip for the nth target hit of a streak (0 = the first).</summary>
        public static int TargetSemitones(int streak)
        {
            return TargetSteps[Clamp(streak, TargetSteps.Length)];
        }

        /// <summary>Playback rate for the score pop of the nth target hit of a streak (0 = the first), 1 to 2.</summary>
        public static float Target(int streak)
        {
            return Ratio(TargetSemitones(streak));
        }

        private static int Clamp(int index, int length)
        {
            return index < 0 ? 0 : (index >= length ? length - 1 : index);
        }

        private static float Ratio(int semitones)
        {
            return (float)Math.Pow(2.0, semitones / 12.0);
        }
    }
}
