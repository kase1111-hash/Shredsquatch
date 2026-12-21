using System;

namespace Shredsquatch.Terrain
{
    /// <summary>The parts of the course, in the order a run meets them. Append only.</summary>
    public enum CourseSection
    {
        /// <summary>Everything before the high country: the start, the bunny slope, the forest and the extreme slopes.</summary>
        Mountain = 0,
        /// <summary>Today's ice field: one band of ice and then snow.</summary>
        Glacier = 1,
        /// <summary>Parallel gullies between rocky ridges.</summary>
        Couloir = 2,
        /// <summary>Tall forest in lanes: tunnels and tight glades.</summary>
        TreeLine = 3,
        /// <summary>A mogul field across the whole width.</summary>
        Moguls = 4,
        /// <summary>The ski town: streets down the fall line, shops, parked cars and traffic. First in every cycle.</summary>
        Town = 5
    }

    /// <summary>One stretch of one section: which section, which cycle, and where it begins and ends (world z, metres).</summary>
    public struct CourseSpan
    {
        /// <summary>Which section this stretch is.</summary>
        public CourseSection Section;

        /// <summary>The high-country cycle it belongs to (0 for the first), or -1 for the mountain.</summary>
        public int Cycle;

        /// <summary>World z of its first metre (double.NegativeInfinity for the mountain).</summary>
        public double Start;

        /// <summary>World z where the next section begins.</summary>
        public double End;

        /// <summary>End - Start in metres (double.PositiveInfinity for the mountain).</summary>
        public double Length => End - Start;

        /// <summary>True when z is in [Start, End).</summary>
        public bool Contains(double z) => z >= Start && z < End;
    }

    /// <summary>
    /// The course as pure functions of world position (plus the seed for the couloir, tree line and
    /// mogul shapes), like TerrainFeatures: every chunk, prop, rider and test agrees on where each
    /// section is, how steep the slope is and what shape the snow takes. No UnityEngine.
    ///
    /// The run starts on the mountain. The bunny slope is the first BunnyEndZ metres at BunnyGrade;
    /// the grade then eases up to MainGrade by MainGradeZ. From HighCountryZ the course repeats a
    /// cycle of five sections for ever: Town, Glacier, Couloir, TreeLine and Moguls, CycleLength
    /// metres in all. Each section is full width (the world is endless in x) and sets its own grade.
    ///
    /// Drop(z) is the exact integral of Grade(z): the height the base slope has lost by z. The terrain
    /// subtracts it from the base noise in place of a constant grade. SectionHeight adds the couloir's
    /// walls and the mogul field to the terrain features. Doubles throughout: chunk edges evaluate the
    /// same coordinates from integer vertex indices and so get bit-identical heights.
    /// </summary>
    public static partial class CourseMap
    {
        // ---- The mountain's grade -------------------------------------------------------------

        /// <summary>The bunny slope (the start lane and the onboarding park line) ends here (m).</summary>
        public const double BunnyEndZ = 600;

        /// <summary>The grade has eased up from BunnyGrade to MainGrade by here (m).</summary>
        public const double MainGradeZ = 1500;

        /// <summary>Drop per metre downhill on the bunny slope (about 8.5 degrees).</summary>
        public const double BunnyGrade = 0.15;

        /// <summary>Drop per metre downhill from MainGradeZ on, wherever a section does not set its own (about 13 degrees).</summary>
        public const double MainGrade = 0.23;

        // ---- The high country ----------------------------------------------------------------

        /// <summary>Where the first cycle (its town) begins (m).</summary>
        public const double HighCountryZ = 9000;

        /// <summary>The town section's length (m): the first section of every cycle.</summary>
        public const double TownLength = 1200;

        /// <summary>The glacier section's length (m): one of GlacierLayout's bands.</summary>
        public const double GlacierLength = 1280;

        /// <summary>The couloir section's length (m).</summary>
        public const double CouloirLength = 1200;

        /// <summary>The tree line section's length (m).</summary>
        public const double TreeLineLength = 1400;

        /// <summary>The mogul field's length (m).</summary>
        public const double MogulsLength = 1200;

        /// <summary>One cycle: town, glacier, couloir, tree line and moguls (6280 m).</summary>
        public const double CycleLength = TownLength + GlacierLength + CouloirLength + TreeLineLength + MogulsLength;

        /// <summary>Where each section begins within its cycle (m from the cycle's start).</summary>
        public const double TownOffset = 0;
        public const double GlacierOffset = TownOffset + TownLength;            // 1200
        public const double CouloirOffset = GlacierOffset + GlacierLength;      // 2480
        public const double TreeLineOffset = CouloirOffset + CouloirLength;     // 3680
        public const double MogulsOffset = TreeLineOffset + TreeLineLength;     // 5080

        // ---- Section grades and the ramps between them ------------------------------------------

        /// <summary>The couloir's floor: steeper than the main grade (about 16.7 degrees).</summary>
        public const double CouloirGrade = 0.30;

        /// <summary>The tree line keeps the main grade.</summary>
        public const double TreeLineGrade = 0.23;

        /// <summary>The mogul field: a touch gentler than the main grade, so the bumps' uphill faces climb.</summary>
        public const double MogulsGrade = 0.20;

        /// <summary>The town's streets: as gentle as the moguls (about 11.3 degrees), so traffic and terraces sit easy.</summary>
        public const double TownGrade = 0.20;

        /// <summary>
        /// Each section's presence rises from 0 to 1 over its entry ramp and falls back over its exit
        /// ramp (smoothstep, metres, inside the section). The glacier has none: its ice fades on its own.
        /// </summary>
        public const double CouloirEntry = 200;
        public const double CouloirExit = 160;
        public const double TreeLineEntry = 120;
        public const double TreeLineExit = 100;
        public const double MogulsEntry = 80;
        public const double MogulsExit = 80;
        public const double TownEntry = 150;
        public const double TownExit = 100;

        /// <summary>Extra height the couloir's floor drops over its entry ramp, as the walls rise round it (m).</summary>
        public const double CouloirDropIn = 12;

        /// <summary>Extra height the floor drops over the exit ramp, where the gully drops into the tree line (m).</summary>
        public const double CouloirDropOut = 8;

        /// <summary>The town's name: the course banner's title.</summary>
        public const string TownName = "HOLLYPINE";

        /// <summary>The words on the row of signs at the top of every town.</summary>
        public const string TownWelcome = "WELCOME TO HOLLYPINE";

        // Drop(z) beyond MainGradeZ is MainGrade * z - MainOffset (84 m)
        private const double MainOffset = (MainGrade - BunnyGrade) * (BunnyEndZ + MainGradeZ) * 0.5;

        // The extra height one whole cycle's sections drop beyond the main grade
        private static readonly double ExtraPerCycle = ExtraInCycle(CycleLength);

        // ---- Sections and cycles -----------------------------------------------------------

        /// <summary>The high-country cycle z falls in (0 for the first), or -1 on the mountain.</summary>
        public static int CycleOf(double z)
        {
            return z < HighCountryZ ? -1 : (int)Math.Floor((z - HighCountryZ) / CycleLength);
        }

        /// <summary>World z where a cycle (its town) begins.</summary>
        public static double CycleStart(int cycle)
        {
            return HighCountryZ + cycle * CycleLength;
        }

        /// <summary>True from HighCountryZ on.</summary>
        public static bool InHighCountry(double z)
        {
            return z >= HighCountryZ;
        }

        /// <summary>The section z falls in.</summary>
        public static CourseSection SectionAt(double z)
        {
            if (z < HighCountryZ) return CourseSection.Mountain;
            return SectionInCycle(z - CycleStart(CycleOf(z)));
        }

        /// <summary>The section, cycle and bounds of the stretch z falls in.</summary>
        public static CourseSpan SpanAt(double z)
        {
            if (z < HighCountryZ)
            {
                return new CourseSpan { Section = CourseSection.Mountain, Cycle = -1, Start = double.NegativeInfinity, End = HighCountryZ };
            }

            int cycle = CycleOf(z);
            CourseSection section = SectionInCycle(z - CycleStart(cycle));
            return Span(section, cycle);
        }

        /// <summary>
        /// The span of a section in a cycle. The mountain ignores the cycle: it runs from
        /// double.NegativeInfinity to HighCountryZ.
        /// </summary>
        public static CourseSpan Span(CourseSection section, int cycle)
        {
            if (section == CourseSection.Mountain)
            {
                return new CourseSpan { Section = section, Cycle = -1, Start = double.NegativeInfinity, End = HighCountryZ };
            }

            double start = CycleStart(cycle) + OffsetOf(section);
            return new CourseSpan { Section = section, Cycle = cycle, Start = start, End = start + LengthOf(section) };
        }

        /// <summary>World z where a section of a cycle begins (double.NegativeInfinity for the mountain).</summary>
        public static double SectionStart(CourseSection section, int cycle)
        {
            return Span(section, cycle).Start;
        }

        /// <summary>World z where a section of a cycle ends (HighCountryZ for the mountain).</summary>
        public static double SectionEnd(CourseSection section, int cycle)
        {
            return Span(section, cycle).End;
        }

        /// <summary>
        /// The span of a section that contains z or, if z is not in one, the next one down the slope.
        /// False only for the mountain at or past HighCountryZ (there is no more mountain).
        /// </summary>
        public static bool TryGetSpan(CourseSection section, double z, out CourseSpan span)
        {
            if (section == CourseSection.Mountain)
            {
                span = Span(section, -1);
                return z < HighCountryZ;
            }

            int cycle = Math.Max(0, CycleOf(z));
            span = Span(section, cycle);
            if (z >= span.End) span = Span(section, cycle + 1);
            return true;
        }

        /// <summary>
        /// How fully a section is present at z: 0 outside it, rising over its entry ramp to 1 and
        /// falling back over its exit ramp (smoothstep). The mountain is 1 before HighCountryZ and the
        /// glacier is 1 throughout its span: neither has ramps.
        /// </summary>
        public static double Presence(CourseSection section, double z)
        {
            if (section == CourseSection.Mountain) return z < HighCountryZ ? 1 : 0;
            if (z < HighCountryZ) return 0;

            double u = z - CycleStart(CycleOf(z));
            double v = u - OffsetOf(section);
            switch (section)
            {
                case CourseSection.Town: return PresenceOf(v, TownLength, TownEntry, TownExit);
                case CourseSection.Glacier: return v >= 0 && v < GlacierLength ? 1 : 0;
                case CourseSection.Couloir: return PresenceOf(v, CouloirLength, CouloirEntry, CouloirExit);
                case CourseSection.TreeLine: return PresenceOf(v, TreeLineLength, TreeLineEntry, TreeLineExit);
                case CourseSection.Moguls: return PresenceOf(v, MogulsLength, MogulsEntry, MogulsExit);
                default: return 0;
            }
        }

        /// <summary>The words on a section's entry signs and banner ("" for the mountain).</summary>
        public static string Title(CourseSection section)
        {
            switch (section)
            {
                case CourseSection.Town: return TownName;
                case CourseSection.Glacier: return "GLACIER";
                case CourseSection.Couloir: return "THE COULOIR";
                case CourseSection.TreeLine: return "TREE LINE";
                case CourseSection.Moguls: return "MOGULS";
                default: return "";
            }
        }

        /// <summary>A section's length in metres (double.PositiveInfinity for the mountain, which never ends behind the start).</summary>
        public static double LengthOf(CourseSection section)
        {
            switch (section)
            {
                case CourseSection.Town: return TownLength;
                case CourseSection.Glacier: return GlacierLength;
                case CourseSection.Couloir: return CouloirLength;
                case CourseSection.TreeLine: return TreeLineLength;
                case CourseSection.Moguls: return MogulsLength;
                default: return double.PositiveInfinity;
            }
        }

        private static double OffsetOf(CourseSection section)
        {
            switch (section)
            {
                case CourseSection.Town: return TownOffset;
                case CourseSection.Glacier: return GlacierOffset;
                case CourseSection.Couloir: return CouloirOffset;
                case CourseSection.TreeLine: return TreeLineOffset;
                case CourseSection.Moguls: return MogulsOffset;
                default: return 0;
            }
        }

        private static CourseSection SectionInCycle(double u)
        {
            if (u < GlacierOffset) return CourseSection.Town;
            if (u < CouloirOffset) return CourseSection.Glacier;
            if (u < TreeLineOffset) return CourseSection.Couloir;
            if (u < MogulsOffset) return CourseSection.TreeLine;
            return CourseSection.Moguls;
        }

        // ---- Grade and drop --------------------------------------------------------------

        /// <summary>
        /// The base slope's drop per metre downhill at z (positive: the snow falls toward +z). It
        /// leaves out the base noise and the terrain features (rollers, chutes, walls, moguls).
        /// </summary>
        public static double Grade(double z)
        {
            if (z <= BunnyEndZ) return BunnyGrade;
            if (z < MainGradeZ) return BunnyGrade + (MainGrade - BunnyGrade) * Smooth01((z - BunnyEndZ) / (MainGradeZ - BunnyEndZ));
            if (z < HighCountryZ) return MainGrade;

            double u = z - CycleStart(CycleOf(z));
            double v;
            if (u < GlacierOffset) return MainGrade + (TownGrade - MainGrade) * PresenceOf(u - TownOffset, TownLength, TownEntry, TownExit);
            if (u < CouloirOffset) return MainGrade;
            if (u < TreeLineOffset)
            {
                v = u - CouloirOffset;
                return MainGrade
                    + (CouloirGrade - MainGrade) * PresenceOf(v, CouloirLength, CouloirEntry, CouloirExit)
                    + CouloirDropIn * RampSlope(v, 0, CouloirEntry)
                    + CouloirDropOut * RampSlope(v, CouloirLength - CouloirExit, CouloirExit);
            }
            if (u < MogulsOffset)
            {
                v = u - TreeLineOffset;
                return MainGrade + (TreeLineGrade - MainGrade) * PresenceOf(v, TreeLineLength, TreeLineEntry, TreeLineExit);
            }
            v = u - MogulsOffset;
            return MainGrade + (MogulsGrade - MainGrade) * PresenceOf(v, MogulsLength, MogulsEntry, MogulsExit);
        }

        /// <summary>
        /// The mountain's grade without the sections' own: BunnyGrade, easing up to MainGrade by
        /// MainGradeZ, then MainGrade for ever. For shapes that scale with the slope but must not follow
        /// a section's ramps (the rollers' amplitude).
        /// </summary>
        public static double MountainGrade(double z)
        {
            if (z <= BunnyEndZ) return BunnyGrade;
            if (z < MainGradeZ) return BunnyGrade + (MainGrade - BunnyGrade) * Smooth01((z - BunnyEndZ) / (MainGradeZ - BunnyEndZ));
            return MainGrade;
        }

        /// <summary>
        /// How far the base slope has dropped by z (metres, the exact integral of Grade from 0; negative
        /// behind the start). The terrain's height is the base noise minus Drop plus the features.
        /// </summary>
        public static double Drop(double z)
        {
            if (z <= BunnyEndZ) return BunnyGrade * z;
            if (z < MainGradeZ)
            {
                double t = (z - BunnyEndZ) / (MainGradeZ - BunnyEndZ);
                return BunnyGrade * z + (MainGrade - BunnyGrade) * (MainGradeZ - BunnyEndZ) * SmoothArea(t);
            }

            double drop = MainGrade * z - MainOffset;
            if (z < HighCountryZ) return drop;

            int cycle = CycleOf(z);
            return drop + cycle * ExtraPerCycle + ExtraInCycle(z - CycleStart(cycle));
        }

        // The sections' drop beyond the main grade from a cycle's start to u metres into it
        private static double ExtraInCycle(double u)
        {
            double v = u - TownOffset;
            if (v <= 0) return 0;
            double extra = (TownGrade - MainGrade) * PresenceArea(v, TownLength, TownEntry, TownExit);

            v = u - CouloirOffset;
            if (v <= 0) return extra;
            extra += (CouloirGrade - MainGrade) * PresenceArea(v, CouloirLength, CouloirEntry, CouloirExit)
                + CouloirDropIn * Smooth01(v / CouloirEntry)
                + CouloirDropOut * Smooth01((v - (CouloirLength - CouloirExit)) / CouloirExit);

            v = u - TreeLineOffset;
            if (v <= 0) return extra;
            extra += (TreeLineGrade - MainGrade) * PresenceArea(v, TreeLineLength, TreeLineEntry, TreeLineExit);

            v = u - MogulsOffset;
            if (v <= 0) return extra;
            return extra + (MogulsGrade - MainGrade) * PresenceArea(v, MogulsLength, MogulsEntry, MogulsExit);
        }

        // ---- Shapes ----------------------------------------------------------------

        /// <summary>
        /// The high country's own shapes in metres, for TerrainFeatures.HeightOffset to add: the
        /// couloir's walls (0 on the gully floors) and the mogul field. 0 on the mountain, the town,
        /// the glacier and the tree line. Called for every vertex: about 0.1 microseconds in the couloir and the moguls,
        /// a few nanoseconds elsewhere.
        /// </summary>
        public static double SectionHeight(int seed, double x, double z)
        {
            if (z < HighCountryZ) return 0;
            int cycle = CycleOf(z);
            double u = z - CycleStart(cycle);
            if (u < CouloirOffset || (u >= TreeLineOffset && u < MogulsOffset)) return 0;
            if (u < TreeLineOffset) return CouloirWallAt(seed, cycle, x, u - CouloirOffset);
            return MogulAt(seed, cycle, x, z, u - MogulsOffset);
        }

        /// <summary>
        /// How much room the rollers have at z: 1 on the mountain (fading to 0 over the last RollerFade
        /// metres before the first town), the glacier and the tree line; 0 through the town, the
        /// couloir and the mogul field (they bring their own shapes), easing over RollerFade metres
        /// outside each, so no roller rides on a street, a growing wall or a mogul.
        /// </summary>
        public static double RollerRoom(double z)
        {
            if (z < HighCountryZ - RollerFade) return 1;

            // The first town's fade begins on the mountain, before the first cycle
            if (z < HighCountryZ) return 1 - Covered(z - HighCountryZ, TownOffset, TownOffset + TownLength);

            int cycle = CycleOf(z);
            double u = z - CycleStart(cycle);

            // This cycle's town, couloir and moguls, and the last cycle's moguls, which end where this cycle's town begins
            double covered = Math.Max(Covered(u, TownOffset, TownOffset + TownLength),
                Math.Max(Covered(u, CouloirOffset, TreeLineOffset), Covered(u, MogulsOffset, CycleLength)));
            if (cycle > 0) covered = Math.Max(covered, Covered(u, MogulsOffset - CycleLength, 0));
            return 1 - covered;
        }

        /// <summary>The rollers fade out over this many metres before the couloir and the moguls, and back in after them.</summary>
        public const double RollerFade = 100;

        // 1 inside [start, end), easing to 0 over RollerFade metres either side (u, start and end in the same frame)
        private static double Covered(double u, double start, double end)
        {
            return Smooth01((u - (start - RollerFade)) / RollerFade) * (1 - Smooth01((u - end) / RollerFade));
        }

        // ---- Helpers ----------------------------------------------------------------

        private static double Smooth01(double t)
        {
            t = t < 0 ? 0 : (t > 1 ? 1 : t);
            return t * t * (3 - 2 * t);
        }

        // The integral of Smooth01 from 0 to t, t in [0, 1]
        private static double SmoothArea(double t)
        {
            return t * t * t * (1 - 0.5 * t);
        }

        // The derivative of Smooth01((v - from) / length) with respect to v
        private static double RampSlope(double v, double from, double length)
        {
            double t = (v - from) / length;
            return t <= 0 || t >= 1 ? 0 : 6 * t * (1 - t) / length;
        }

        // A section of length L, ramps a in and b out: its presence v metres in
        private static double PresenceOf(double v, double length, double a, double b)
        {
            if (v <= 0 || v >= length) return 0;
            if (v < a) return Smooth01(v / a);
            if (v > length - b) return 1 - Smooth01((v - (length - b)) / b);
            return 1;
        }

        // The integral of PresenceOf from 0 to v
        private static double PresenceArea(double v, double length, double a, double b)
        {
            if (v <= 0) return 0;
            if (v < a) return a * SmoothArea(v / a);
            if (v <= length - b) return 0.5 * a + (v - a);
            if (v < length)
            {
                double w = (v - (length - b)) / b;
                return 0.5 * a + (length - b - a) + b * (w - SmoothArea(w));
            }
            return length - 0.5 * (a + b);
        }
    }
}
