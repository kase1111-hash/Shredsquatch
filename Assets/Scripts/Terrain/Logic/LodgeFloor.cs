using System;

namespace Shredsquatch.Terrain
{
    /// <summary>
    /// The Alpine Lodge's floor: treads that fall a shade over 5 cm a metre, and between them short banks
    /// of a metre and a half or so, which the lodge draws as flights of steps. All of it is the snow
    /// itself, so a board always slides. A function of the metres into the section (v) alone across
    /// the whole building, so every floor is flat from wall to wall. Banks start and end on the snow
    /// grid's rows (every 4 m), as the section does. Engine-free.
    /// </summary>
    public static class LodgeFloor
    {
        /// <summary>The first and last of the floor's own shape (m into the section): the base grade is LodgeGrade alone between them.</summary>
        public const double From = CourseMap.LodgeEntry, To = CourseMap.LodgeLength - CourseMap.LodgeExit;

        /// <summary>The floor runs level across this far either side of the lane's centre (m), and is plain snow again by Fade.</summary>
        public const double HalfWidth = 64, Fade = 96;

        /// <summary>Metres between the snow grid's rows.</summary>
        public const double Row = 4;

        /// <summary>One bank: where it starts and ends (m into the section) and how far it drops.</summary>
        public struct Bank
        {
            public double V0, V1, Drop;

            public Bank(double v0, double v1, double drop)
            {
                V0 = v0;
                V1 = v1;
                Drop = drop;
            }
        }

        /// <summary>The banks in riding order.</summary>
        public static readonly Bank[] Banks =
        {
            new Bank(124, 128, 1.5),    // the lobby's stairs
            new Bank(164, 168, 1.4),    // the hall
            new Bank(200, 204, 1.6),
            new Bank(248, 252, 1.6),
            new Bank(308, 316, 2.6),    // the courtyard's stair set
            new Bank(332, 336, 1.4),
            new Bank(388, 392, 1.6),    // the lower hall
            new Bank(436, 440, 1.6),
            new Bank(500, 508, 2.4),    // down into the coffee court
            new Bank(604, 612, 2.4)     // the way out
        };

        /// <summary>The grade of every tread: what the banks leave of the section's mean grade.</summary>
        public static readonly double TreadGrade = Tread();

        private static double Tread()
        {
            double drop = 0, length = 0;
            for (int i = 0; i < Banks.Length; i++)
            {
                drop += Banks[i].Drop;
                length += Banks[i].V1 - Banks[i].V0;
            }
            return (CourseMap.LodgeGrade * (To - From) - drop) / (To - From - length);
        }

        /// <summary>The floor over (or under) the section's own even slope at v, on the lane's middle (m). Exactly 0 up to From and from To on.</summary>
        public static double Offset(double v)
        {
            if (!(v > From) || v >= To) return 0;

            double gain = CourseMap.LodgeGrade - TreadGrade, off = 0, at = From;
            for (int i = 0; i < Banks.Length; i++)
            {
                Bank bank = Banks[i];
                if (v <= bank.V0) break;
                off += (bank.V0 - at) * gain;
                double run = bank.V1 - bank.V0, slope = CourseMap.LodgeGrade - bank.Drop / run;
                if (v < bank.V1) return off + (v - bank.V0) * slope;
                off += run * slope;
                at = bank.V1;
            }
            return off + (v - at) * gain;
        }

        /// <summary>How much of Offset the snow takes at dx from the lane's centre: 1 across the building, 0 from Fade out.</summary>
        public static double Share(double dx)
        {
            double t = (Math.Abs(dx) - HalfWidth) / (Fade - HalfWidth);
            if (t <= 0) return 1;
            if (t >= 1) return 0;
            return 1 - t * t * (3 - 2 * t);
        }

        /// <summary>
        /// The snow's height at v on the lane's middle, over the section's first row (m, so 0 at v 0 and
        /// falling), as the mesh draws it: straight between the grid's rows. Carries on past both ends.
        /// </summary>
        public static double Height(double v)
        {
            double row = Math.Floor(v / Row), t = v / Row - row;
            double a = AtRow(row * Row);
            return t <= 0 ? a : a + (AtRow((row + 1) * Row) - a) * t;
        }

        private static double AtRow(double v)
        {
            double start = CourseMap.SectionStart(CourseSection.Lodge, 0);
            return CourseMap.Drop(start) - CourseMap.Drop(start + v) + Offset(v);
        }
    }
}
