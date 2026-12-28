using System;

namespace Shredsquatch.Terrain
{
    /// <summary>What is written in the snow at a place.</summary>
    public enum SnowNote
    {
        /// <summary>To the one whose game this one grew out of. A dog stands beside it.</summary>
        Thanks = 0,
        /// <summary>From the two who made this one: smaller, and further down.</summary>
        Makers = 1
    }

    /// <summary>One piece of writing on the snow below a lodge, in course metres.</summary>
    public readonly struct SnowWritingPlace
    {
        public readonly SnowNote Note;

        /// <summary>Whose lodge it lies below: the lap, and which of the lodges side by side.</summary>
        public readonly int Cycle, Lane;

        /// <summary>The middle of it.</summary>
        public readonly double X, Z;

        /// <summary>Which way of it the dog stands: -1 to the left as one rides down, +1 to the right, where the coffee shop is.</summary>
        public readonly int DogSide;

        public SnowWritingPlace(SnowNote note, int cycle, int lane, double x, double z, int dogSide)
        {
            Note = note;
            Cycle = cycle;
            Lane = lane;
            X = x;
            Z = z;
            DogSide = dogSide;
        }

        public bool HasDog => Note == SnowNote.Thanks;

        /// <summary>Where the dog stands: just past the coffee shop, above the line a rider comes to first.</summary>
        public double DogX => X + DogSide * SnowWriting.DogAcross;
        public double DogZ => Z - SnowWriting.DogAbove;

        /// <summary>True within so many metres of the writing's own box.</summary>
        public bool Near(double x, double z, double beside, double above, double below)
        {
            double half = SnowWriting.HalfLength(Note);
            return Math.Abs(x - X) <= SnowWriting.HalfWidth(Note) + beside && z >= Z - half - above && z <= Z + half + below;
        }
    }

    /// <summary>
    /// A secret: names in yellow snow, for the people who came before. Both lie below every lodge, on the open snow under its
    /// stairs: the first where the stairs come out, the second below the belt there, on the way out of the grounds. Nothing a
    /// player reads tells of it (SecretsSecrecyTests).
    ///
    /// The lodge's own plan (LodgePlan) leaves that snow free, and nothing is scattered on the lodge's grounds
    /// (LodgeLayout.IsReserved). A pure function of the seed, the settings and the lodge. No engine.
    /// </summary>
    public static class SnowWriting
    {
        /// <summary>The lines as they are read, the furthest down the slope first.</summary>
        private static readonly string[] ThanksLines = { "THANKS,", "CHRIS PIRIH" }, MakersLines = { "KASE BRANHAM", "+ CLAUDE" };

        public static string[] Lines(SnowNote note) => note == SnowNote.Thanks ? ThanksLines : MakersLines;

        /// <summary>How far down the lodge's grounds the middle of it lies (m).</summary>
        public static double DownGrounds(SnowNote note) => note == SnowNote.Thanks ? 634 : 709;

        /// <summary>How big a letter is on the snow (m): long down the slope, as on a road, to be read from a rider's height.</summary>
        public static double LetterWide(SnowNote note) => note == SnowNote.Thanks ? 1.05 : 0.7;
        public static double LetterLong(SnowNote note) => note == SnowNote.Thanks ? 8.5 : 6.0;
        public static double LineGap(SnowNote note) => note == SnowNote.Thanks ? 2.5 : 1.75;

        /// <summary>Half the room it takes across the slope and down it (m).</summary>
        public static double HalfWidth(SnowNote note) => note == SnowNote.Thanks ? 7.5 : 6.25;
        public static double HalfLength(SnowNote note) => LetterLong(note) + 0.5 * LineGap(note);

        /// <summary>The dog's place from the middle of the first writing: so far across, and so far up the slope (m).</summary>
        public const double DogAcross = 7.5, DogAbove = 16;

        /// <summary>False with the sections off too: then there is no lodge for it to lie below.</summary>
        public static bool Enabled(TerrainFeatureSettings s) => s != null && s.Enabled && s.Sections && s.SnowWriting;

        /// <summary>The writing below one lodge: the lap's, and which of those side by side (CourseMap.LodgeLane).</summary>
        public static bool TryGet(int seed, TerrainFeatureSettings s, SnowNote note, int cycle, int lane, out SnowWritingPlace place)
        {
            place = default;
            if (!Enabled(s) || cycle < 0) return false;
            place = new SnowWritingPlace(note, cycle, lane, lane * CourseMap.LodgeLanePitch,
                CourseMap.SectionStart(CourseSection.Lodge, cycle) + DownGrounds(note), LodgePlan.SideOf(seed, cycle, lane));
            return true;
        }

        /// <summary>A writing whose box is within so many metres of a place, the first of the two if both are.</summary>
        public static bool TryNear(int seed, TerrainFeatureSettings s, double x, double z, double beside, double above, double below, out SnowWritingPlace place)
        {
            int lane = (int)Math.Round(x / CourseMap.LodgeLanePitch);
            for (int n = 0; n < 2; n++)
            {
                if (TryGet(seed, s, (SnowNote)n, CourseMap.CycleOf(z), lane, out place) && place.Near(x, z, beside, above, below)) return true;
            }
            place = default;
            return false;
        }
    }
}
