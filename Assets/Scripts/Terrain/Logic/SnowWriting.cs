using System;
using System.Collections.Generic;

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

    /// <summary>One piece of writing on the slope, in course metres.</summary>
    public readonly struct SnowWritingPlace
    {
        public readonly SnowNote Note;

        /// <summary>The middle of it, and which way of it the dog stands: -1 to the left as one rides down, +1 to the right.</summary>
        public readonly double X, Z;
        public readonly int DogSide;

        public SnowWritingPlace(SnowNote note, double x, double z, int dogSide)
        {
            Note = note;
            X = x;
            Z = z;
            DogSide = dogSide;
        }

        public bool HasDog => Note == SnowNote.Thanks;

        /// <summary>Where the dog stands: beside the last line, the one a rider comes to first.</summary>
        public double DogX => X + DogSide * (SnowWriting.HalfWidth(Note) + SnowWriting.DogOff);
        public double DogZ => Z - 0.25 * SnowWriting.HalfLength(Note);

        /// <summary>True within so many metres of the writing's own box.</summary>
        public bool Near(double x, double z, double beside, double above, double below)
        {
            double half = SnowWriting.HalfLength(Note);
            return Math.Abs(x - X) <= SnowWriting.HalfWidth(Note) + beside && z >= Z - half - above && z <= Z + half + below;
        }
    }

    /// <summary>
    /// A secret: names in yellow snow, for the people who came before. One place to each chunk's width of the mountain, about
    /// two kilometres down for the first and half a kilometre on for the second, so that whoever rides by has a chance of
    /// one. Nothing a player reads tells of it (SecretsSecrecyTests).
    ///
    /// It is laid after everything else and nothing moves for it: it looks for open snow and is left out where there is none.
    /// Only what is scattered (TerrainFeatures.IsReserved) keeps off it, and nothing here may ask that one.
    /// A pure function of the seed, the settings and the place, worked out once and kept. No engine.
    /// </summary>
    public static class SnowWriting
    {
        /// <summary>The lines as they are read, the furthest down the slope first.</summary>
        private static readonly string[] ThanksLines = { "THANKS,", "CHRIS PIRIH" }, MakersLines = { "KASE BRANHAM", "+ CLAUDE" };

        public static string[] Lines(SnowNote note) => note == SnowNote.Thanks ? ThanksLines : MakersLines;

        /// <summary>The writing lies in one chunk (m), and there is one to every so many across the slope.</summary>
        public const double Pitch = 256;

        /// <summary>The course z of the chunks it is looked for in: their middles.</summary>
        public static double RowZ(SnowNote note) => note == SnowNote.Thanks ? 2048 : 2560;

        /// <summary>How big a letter is on the snow (m): long down the slope, as on a road, to be read from a rider's height.</summary>
        public static double LetterWide(SnowNote note) => note == SnowNote.Thanks ? 2.1 : 1.4;
        public static double LetterLong(SnowNote note) => note == SnowNote.Thanks ? 17.0 : 12.0;
        public static double LineGap(SnowNote note) => note == SnowNote.Thanks ? 5.0 : 3.5;

        /// <summary>Half the room it takes across the slope and down it (m).</summary>
        public static double HalfWidth(SnowNote note) => note == SnowNote.Thanks ? 16 : 12.5;
        public static double HalfLength(SnowNote note) => LetterLong(note) + 0.5 * LineGap(note);

        /// <summary>Scattered things keep this far off it beside, above and below (m): above, for it has to be seen.</summary>
        public const double KeepBeside = 4, KeepAbove = 26, KeepBelow = 6, DogOff = 2.4;

        /// <summary>It is laid no further from the middle of its chunk than this (m).</summary>
        public const double Across = 74, Along = 72;

        public const int SaltSpot = 780;

        private const int Tries = 64, MemoLimit = 600;

        // Of so many open places the one that is read best is taken: by a rider this far above it (m), whose eye is this high
        private const int Choices = 14;
        private static readonly double[] ReadFrom = { 22, 42 };
        private const double Eye = 2.6, LookEvery = 5;

        private struct Asked : IEquatable<Asked>
        {
            public LayoutKey Of;
            public SnowNote Note;
            public int Column;

            public bool Equals(Asked o) => Note == o.Note && Column == o.Column && Of.Equals(o.Of);
            public override bool Equals(object obj) => obj is Asked o && Equals(o);
            public override int GetHashCode() => unchecked((Of.GetHashCode() * 397 ^ (int)Note) * 397 ^ Column);
        }

        private static readonly object Gate = new object();
        private static readonly Dictionary<Asked, SnowWritingPlace?> Known = new Dictionary<Asked, SnowWritingPlace?>();

        public static bool Enabled(TerrainFeatureSettings s) => s != null && s.Enabled && s.SnowWriting;

        /// <summary>The writing of a column of chunks (its middle at x = Pitch times column), if there is open snow for it.</summary>
        public static bool TryGet(int seed, TerrainFeatureSettings s, SnowNote note, int column, out SnowWritingPlace place)
        {
            place = default;
            if (!Enabled(s)) return false;

            var asked = new Asked { Of = LayoutKey.For(seed, s), Note = note, Column = column };
            SnowWritingPlace? found;
            lock (Gate)
            {
                if (!Known.TryGetValue(asked, out found))
                {
                    found = Look(seed, s, note, column);
                    if (Known.Count >= MemoLimit) Known.Clear();
                    Known[asked] = found;
                }
            }
            if (!found.HasValue) return false;
            place = found.Value;
            return true;
        }

        /// <summary>
        /// The snow's height at a place on the course, by which the best read of the open places is taken: the mountain's own
        /// (TerrainGenerator, before it builds anything), or null for the slope without its noise. Forgets what was found before.
        /// </summary>
        public static void SetGround(Func<double, double, double> ground)
        {
            lock (Gate)
            {
                _ground = ground;
                Known.Clear();
            }
        }

        /// <summary>Whose ground it goes by now, for whoever set it to take it back.</summary>
        public static bool GoesBy(Func<double, double, double> ground) => ReferenceEquals(_ground, ground);

        private static Func<double, double, double> _ground;

        /// <summary>
        /// How tall the writing looks to who rides down to it (as a part of its distance): what of it is not behind a swell of the
        /// snow. Both lines have to be read, so one that is hidden is not made up for by the other. More is better read.
        /// </summary>
        public static double Shows(in SnowWritingPlace place, Func<double, double, double> ground)
        {
            double half = HalfLength(place.Note), top = place.Z - half, near = 0, far = 0;
            foreach (double from in ReadFrom)
            {
                double eye = ground(place.X, top - from) + Eye, lowest = double.MaxValue;
                for (double z = top - from + LookEvery; z < top; z += LookEvery) lowest = Math.Min(lowest, (eye - ground(place.X, z)) / (z - top + from));
                const int steps = 8;
                for (int i = 0; i <= steps; i++)
                {
                    double v = 2 * half * i / steps, down = (eye - ground(place.X, top + v)) / (from + v);
                    if (i > 0 && down < lowest)
                    {
                        if (2 * i <= steps) near += lowest - down;
                        else far += lowest - down;
                    }
                    lowest = Math.Min(lowest, down);
                }
            }
            return 2 * Math.Sqrt(near * far) / ReadFrom.Length;
        }

        private static SnowWritingPlace? Look(int seed, TerrainFeatureSettings s, SnowNote note, int column)
        {
            Func<double, double, double> ground = _ground ?? ((x, z) => TerrainFeatures.HeightOffset(seed, s, x, z) - CourseMap.Drop(z));
            SnowWritingPlace? best = null;
            double most = 0;
            int open = 0;
            for (int t = 0; t < Tries; t++)
            {
                double x = column * Pitch + (2 * TerrainFeatures.U01(seed, column, t * 4 + (int)note, SaltSpot) - 1) * Across;
                double z = RowZ(note) + (2 * TerrainFeatures.U01(seed, column, ~(t * 4 + (int)note), SaltSpot) - 1) * Along;

                // Never straight down the line a run starts on: it is there to be found, not to be shown
                if (Math.Abs(x) < 22) continue;
                int side = TerrainFeatures.U01(seed, column, t, SaltSpot + 1) < 0.5 ? -1 : 1;
                var place = new SnowWritingPlace(note, x, z, side);
                if (!IsOpen(seed, s, in place)) continue;
                double shows = Shows(in place, ground);
                if (best == null || shows > most)
                {
                    best = place;
                    most = shows;
                }
                if (++open == Choices) break;
            }
            return best;
        }

        // Free of everything that is laid out by rule, the dog's place and the way to it too
        private static bool IsOpen(int seed, TerrainFeatureSettings s, in SnowWritingPlace place)
        {
            const double step = 4;
            double wide = HalfWidth(place.Note) + DogOff + 1.5, half = HalfLength(place.Note);
            for (double z = place.Z - half - 12; z <= place.Z + half + 6; z += step)
            {
                for (double x = place.X - wide; x <= place.X + wide; x += step)
                {
                    if (TerrainFeatures.IsReservedApartFromGaps(seed, s, x, z)) return false;
                    // Nor on a run with trees, fences or lamps down its sides
                    RunKind run = RunLayout.KindAt(seed, s, x, z, out _, out _);
                    if (run != RunKind.None && run != RunKind.Open && RunLayout.ClearsTrees(seed, s, x, z)) return false;
                }
            }
            return true;
        }

        /// <summary>A writing whose box is within so many metres of a place, the leftmost if there are two.</summary>
        public static bool TryNear(int seed, TerrainFeatureSettings s, double x, double z, double beside, double above, double below, out SnowWritingPlace place)
        {
            place = default;
            if (!Enabled(s)) return false;
            for (int n = 0; n < 2; n++)
            {
                var note = (SnowNote)n;
                double reach = Along + HalfLength(note);
                if (z < RowZ(note) - reach - above || z > RowZ(note) + reach + below) continue;
                int first = (int)Math.Round((x - beside - HalfWidth(note) - Across) / Pitch), last = (int)Math.Round((x + beside + HalfWidth(note) + Across) / Pitch);
                for (int column = first; column <= last; column++)
                {
                    if (TryGet(seed, s, note, column, out place) && place.Near(x, z, beside, above, below)) return true;
                }
            }
            place = default;
            return false;
        }

        /// <summary>True where scattered things must not stand: on it, beside it with the dog, and just above it. Part of TerrainFeatures.IsReserved.</summary>
        public static bool IsReserved(int seed, TerrainFeatureSettings s, double x, double z) => TryNear(seed, s, x, z, KeepBeside, KeepAbove, KeepBelow, out _);
    }
}
