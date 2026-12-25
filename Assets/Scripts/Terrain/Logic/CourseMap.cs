using System;

namespace Shredsquatch.Terrain
{
    /// <summary>
    /// The parts of the course. Append only: the numbers say nothing about the order a run meets
    /// them in (CourseMap.OrderOf does).
    /// </summary>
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
        Town = 5,
        /// <summary>A boulder field below the light show, crossed by narrow icy creeks.</summary>
        Boulders = 6,
        /// <summary>The steepest stretch: terraces that end in sheer lips.</summary>
        Cliffs = 7,
        /// <summary>The trick park, above the Alpine Lodge.</summary>
        TrickPark = 8,
        /// <summary>The Alpine Lodge, one to every lane of the slope.</summary>
        Lodge = 9,
        /// <summary>The frozen lake between the ice river and the couloir, one to every lane of the slope.</summary>
        Lake = 10,
        /// <summary>The Christmas light show below the glacier, ridden in full night on every lap.</summary>
        LightShow = 11,
        /// <summary>The mountain resort below the Alpine Lodge: streets, tall buildings and hot springs.</summary>
        Resort = 12,
        /// <summary>The ice river between the boulder field and the lake it feeds: ridden on top of its ice or in the tunnel under it.</summary>
        IceRiver = 13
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
    /// The course as pure functions of course position (plus the seed for the sections' own
    /// shapes), like TerrainFeatures: every chunk, prop, rider and test agrees on where each
    /// section is, how steep the slope is and what shape the snow takes. No UnityEngine.
    ///
    /// The run starts on the mountain. The bunny slope is the first BunnyEndZ metres at BunnyGrade;
    /// the grade then eases up to MainGrade by MainGradeZ. From HighCountryZ the course repeats a
    /// cycle of thirteen sections for ever, CycleLength metres in all. Each section is full width (the
    /// world is endless in x) and sets its own grade.
    ///
    /// Everything that differs from section to section stands in one table (Rows): where a section
    /// comes in the cycle, its length, grade, ramps, title and SectionFlags. Grade, Drop, Presence,
    /// the spans and every list elsewhere of "the sections where..." read it, so a section is added
    /// or changed in one place.
    ///
    /// Drop(z) is the exact integral of Grade(z): the height the base slope has lost by z. The terrain
    /// subtracts it from the base noise in place of a constant grade. SectionHeight adds the sections'
    /// own shapes (the couloir's walls, the mogul field) to the terrain features. Doubles throughout:
    /// chunk edges evaluate the same coordinates from integer vertex indices and so get bit-identical
    /// heights.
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
        public const double GlacierLength = 1440;

        /// <summary>The light show's length (m): four whole chunks.</summary>
        public const double LightShowLength = 1024;

        /// <summary>The boulder field's length (m).</summary>
        public const double BouldersLength = 1000;

        /// <summary>
        /// The ice river's length (m): nine whole chunks. No shorter and no longer: with it one Alpine Lodge goes on
        /// standing just past a hundred kilometres (see LakeLength).
        /// </summary>
        public const double IceRiverLength = 2304;

        /// <summary>
        /// The frozen lake's length (m): five whole chunks. With it one Alpine Lodge stands just past a
        /// hundred kilometres, so a section's length is never free: it moves that lodge.
        /// </summary>
        public const double LakeLength = 1280;

        /// <summary>The couloir section's length (m).</summary>
        public const double CouloirLength = 1400;

        /// <summary>The tree line section's length (m).</summary>
        public const double TreeLineLength = 1400;

        /// <summary>The cliff section's length (m).</summary>
        public const double CliffsLength = 1200;

        /// <summary>The trick park's length (m).</summary>
        public const double TrickParkLength = 800;

        /// <summary>The Alpine Lodge section's length (m), forecourt and exit terrace included.</summary>
        public const double LodgeLength = 720;

        /// <summary>
        /// The mountain resort's length (m): three whole chunks. With the light show's it keeps an Alpine Lodge
        /// just past a hundred kilometres (see LakeLength).
        /// </summary>
        public const double ResortLength = 768;

        /// <summary>The mogul field's length (m): last, so the gondolas above every later town cross moguls.</summary>
        public const double MogulsLength = 1200;

        /// <summary>Where each section begins within its cycle (m from the cycle's start): the ride order.</summary>
        public const double TownOffset = 0;
        public const double GlacierOffset = TownOffset + TownLength;            // 1200
        public const double LightShowOffset = GlacierOffset + GlacierLength;    // 2640
        public const double BouldersOffset = LightShowOffset + LightShowLength; // 3664
        public const double IceRiverOffset = BouldersOffset + BouldersLength;   // 4664
        public const double LakeOffset = IceRiverOffset + IceRiverLength;       // 6968
        public const double CouloirOffset = LakeOffset + LakeLength;            // 8248
        public const double TreeLineOffset = CouloirOffset + CouloirLength;     // 9648
        public const double CliffsOffset = TreeLineOffset + TreeLineLength;     // 11048
        public const double TrickParkOffset = CliffsOffset + CliffsLength;      // 12248
        public const double LodgeOffset = TrickParkOffset + TrickParkLength;    // 13048
        public const double ResortOffset = LodgeOffset + LodgeLength;           // 13768
        public const double MogulsOffset = ResortOffset + ResortLength;         // 14536

        /// <summary>One cycle, all thirteen sections (15,736 m). A day of the mountain is as long (DayCycle.DayKm).</summary>
        public const double CycleLength = MogulsOffset + MogulsLength;

        // ---- Section grades and the ramps between them ------------------------------------------

        /// <summary>The light show (about 9.1 degrees): a slow, easy ride between two hard sections.</summary>
        public const double LightShowGrade = 0.16;

        /// <summary>The boulder field: just under the main grade.</summary>
        public const double BouldersGrade = 0.22;

        /// <summary>
        /// The ice river (about 11.3 degrees): steep enough that its bed goes on falling where it climbs back
        /// out from under the ice (IceRiverLayout).
        /// </summary>
        public const double IceRiverGrade = 0.20;

        /// <summary>
        /// The frozen lake (about 2.3 degrees): the gentlest of the course and the least the rules allow. It
        /// reads as flat, and a rider who stops still starts again.
        /// </summary>
        public const double LakeGrade = 0.04;

        /// <summary>The couloir's floor: far steeper than the main grade (about 22.8 degrees).</summary>
        public const double CouloirGrade = 0.42;

        /// <summary>The tree line keeps the main grade.</summary>
        public const double TreeLineGrade = 0.23;

        /// <summary>The cliff section where it is fully there (about 24.2 degrees): the mean its terraces and lips fall by.</summary>
        public const double CliffsGrade = 0.45;

        /// <summary>The trick park (about 11.3 degrees).</summary>
        public const double TrickParkGrade = 0.20;

        /// <summary>The Alpine Lodge's floor: gentle (about 4.6 degrees), and still steep enough to start a stopped rider.</summary>
        public const double LodgeGrade = 0.08;

        /// <summary>The resort's streets (about 8.5 degrees): as gentle as the bunny slope, so tall buildings and pools sit easy.</summary>
        public const double ResortGrade = 0.15;

        /// <summary>The mogul field: a touch gentler than the main grade, so the bumps' uphill faces climb.</summary>
        public const double MogulsGrade = 0.20;

        /// <summary>The town's streets: as gentle as the moguls (about 11.3 degrees), so traffic and terraces sit easy.</summary>
        public const double TownGrade = 0.20;

        /// <summary>
        /// Each section's presence rises from 0 to 1 over its entry ramp and falls back over its exit
        /// ramp (smoothstep, metres, inside the section). The glacier has none: its ice fades on its own.
        /// </summary>
        public const double LightShowEntry = 100;
        public const double LightShowExit = 100;
        public const double BouldersEntry = 80;
        public const double BouldersExit = 80;
        public const double IceRiverEntry = 120;
        public const double IceRiverExit = 120;
        public const double LakeEntry = 120;
        public const double LakeExit = 120;
        public const double CouloirEntry = 200;
        public const double CouloirExit = 160;
        public const double TreeLineEntry = 120;
        public const double TreeLineExit = 100;
        public const double CliffsEntry = 160;
        public const double CliffsExit = 160;
        public const double TrickParkEntry = 100;
        public const double TrickParkExit = 80;
        public const double LodgeEntry = 100;
        public const double LodgeExit = 100;
        public const double ResortEntry = 96;
        public const double ResortExit = 96;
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

        // ---- The table ----------------------------------------------------------------------

        /// <summary>Everything about one section that is only a number, a name or a yes or no.</summary>
        private struct SectionRow
        {
            public CourseSection Section;
            public double Offset;       // m from its cycle's start
            public double Length;       // m
            public double Grade;        // drop per metre where it is fully there
            public double Entry, Exit;  // m of ramp (0, 0: fully there from end to end)
            public double DropIn, DropOut;  // m of extra fall over the entry and the exit ramp
            public string Title;        // its signs and its banner
            public SectionFlags Flags;
        }

        private const SectionFlags Wild = SectionFlags.NoScatter | SectionFlags.NoForest | SectionFlags.NoCoins | SectionFlags.NoRollers
            | SectionFlags.OwnGround | SectionFlags.Treeless | SectionFlags.Banner;

        // The high country's sections in ride order, first to last in a cycle. Everything else in this
        // class that depends on the section reads this; it must stand above every static that does.
        private static readonly SectionRow[] Rows =
        {
            new SectionRow
            {
                Section = CourseSection.Town, Offset = TownOffset, Length = TownLength, Grade = TownGrade, Entry = TownEntry, Exit = TownExit,
                Title = TownName,
                Flags = SectionFlags.NoScatter | SectionFlags.NoForest | SectionFlags.NoCoins | SectionFlags.NoRollers
                    | SectionFlags.NoProps | SectionFlags.Treeless | SectionFlags.Banner | SectionFlags.Built
            },
            new SectionRow
            {
                Section = CourseSection.Glacier, Offset = GlacierOffset, Length = GlacierLength, Grade = MainGrade,
                Title = "GLACIER",
                Flags = SectionFlags.None
            },
            new SectionRow
            {
                Section = CourseSection.LightShow, Offset = LightShowOffset, Length = LightShowLength, Grade = LightShowGrade,
                Entry = LightShowEntry, Exit = LightShowExit,
                Title = "LIGHT SHOW",
                Flags = Wild | SectionFlags.NoProps | SectionFlags.Built
            },
            new SectionRow
            {
                Section = CourseSection.Boulders, Offset = BouldersOffset, Length = BouldersLength, Grade = BouldersGrade,
                Entry = BouldersEntry, Exit = BouldersExit,
                Title = "BOULDER FIELD",
                Flags = Wild
            },
            new SectionRow
            {
                Section = CourseSection.IceRiver, Offset = IceRiverOffset, Length = IceRiverLength, Grade = IceRiverGrade,
                Entry = IceRiverEntry, Exit = IceRiverExit,
                Title = "ICE RIVER",
                Flags = Wild | SectionFlags.NoProps
            },
            new SectionRow
            {
                Section = CourseSection.Lake, Offset = LakeOffset, Length = LakeLength, Grade = LakeGrade,
                Entry = LakeEntry, Exit = LakeExit,
                Title = "FROZEN LAKE",
                Flags = Wild | SectionFlags.NoProps
            },
            new SectionRow
            {
                Section = CourseSection.Couloir, Offset = CouloirOffset, Length = CouloirLength, Grade = CouloirGrade,
                Entry = CouloirEntry, Exit = CouloirExit, DropIn = CouloirDropIn, DropOut = CouloirDropOut,
                Title = "THE COULOIR",
                Flags = Wild | SectionFlags.NoProps
            },
            new SectionRow
            {
                Section = CourseSection.TreeLine, Offset = TreeLineOffset, Length = TreeLineLength, Grade = TreeLineGrade,
                Entry = TreeLineEntry, Exit = TreeLineExit,
                Title = "TREE LINE",
                Flags = SectionFlags.NoScatter | SectionFlags.NoForest | SectionFlags.NoCoins | SectionFlags.NoProps
                    | SectionFlags.Treeless | SectionFlags.Banner
            },
            new SectionRow
            {
                Section = CourseSection.Cliffs, Offset = CliffsOffset, Length = CliffsLength, Grade = CliffsGrade,
                Entry = CliffsEntry, Exit = CliffsExit,
                Title = "THE CLIFFS",
                Flags = Wild | SectionFlags.NoProps
            },
            new SectionRow
            {
                Section = CourseSection.TrickPark, Offset = TrickParkOffset, Length = TrickParkLength, Grade = TrickParkGrade,
                Entry = TrickParkEntry, Exit = TrickParkExit,
                Title = "TRICK PARK",
                Flags = Wild | SectionFlags.NoProps | SectionFlags.Built
            },
            new SectionRow
            {
                Section = CourseSection.Lodge, Offset = LodgeOffset, Length = LodgeLength, Grade = LodgeGrade,
                Entry = LodgeEntry, Exit = LodgeExit,
                Title = "ALPINE LODGE",
                Flags = Wild | SectionFlags.NoProps | SectionFlags.Built
            },
            new SectionRow
            {
                Section = CourseSection.Resort, Offset = ResortOffset, Length = ResortLength, Grade = ResortGrade,
                Entry = ResortEntry, Exit = ResortExit,
                Title = "THE RESORT",
                Flags = Wild | SectionFlags.NoProps | SectionFlags.Built
            },
            new SectionRow
            {
                Section = CourseSection.Moguls, Offset = MogulsOffset, Length = MogulsLength, Grade = MogulsGrade,
                Entry = MogulsEntry, Exit = MogulsExit,
                Title = "MOGULS",
                Flags = SectionFlags.NoScatter | SectionFlags.NoForest | SectionFlags.NoRollers | SectionFlags.OwnGround
                    | SectionFlags.Treeless | SectionFlags.Banner
            }
        };

        /// <summary>How many sections a cycle has.</summary>
        public const int SectionsPerCycle = 13;

        /// <summary>
        /// Where a section comes in its cycle: 0 for the town, which is first, to 12 for the moguls. -1
        /// for the mountain, which is in none.
        /// </summary>
        public static int OrderOf(CourseSection section)
        {
            for (int i = 0; i < Rows.Length; i++)
            {
                if (Rows[i].Section == section) return i;
            }
            return -1;
        }

        /// <summary>The section that comes order-th in a cycle (0 to SectionsPerCycle - 1): the inverse of OrderOf.</summary>
        public static CourseSection SectionInOrder(int order)
        {
            if (order < 0 || order >= Rows.Length) throw new ArgumentOutOfRangeException(nameof(order));
            return Rows[order].Section;
        }

        /// <summary>True when the section has the flag (all of them, given several). The mountain has none.</summary>
        public static bool HasFlag(CourseSection section, SectionFlags flag)
        {
            int k = OrderOf(section);
            return k >= 0 && (Rows[k].Flags & flag) == flag;
        }

        /// <summary>HasFlag for the section z falls in.</summary>
        public static bool HasFlagAt(double z, SectionFlags flag)
        {
            if (z < HighCountryZ) return false;
            return (Rows[RowAt(z - CycleStart(CycleOf(z)))].Flags & flag) == flag;
        }

        /// <summary>
        /// True when any of [minZ, maxZ] is in a section with the flag: for a chunk's work, which may
        /// span several sections.
        /// </summary>
        public static bool AnyHasFlag(double minZ, double maxZ, SectionFlags flag)
        {
            if (maxZ < HighCountryZ) return false;
            int first = Math.Max(0, CycleOf(minZ)), last = CycleOf(maxZ);
            for (int cycle = first; cycle <= last; cycle++)
            {
                double start = CycleStart(cycle);
                for (int i = 0; i < Rows.Length; i++)
                {
                    if ((Rows[i].Flags & flag) != flag) continue;
                    double from = start + Rows[i].Offset;
                    if (from <= maxZ && from + Rows[i].Length > minZ) return true;
                }
            }
            return false;
        }

        // The row u metres into a cycle
        private static int RowAt(double u)
        {
            for (int i = 1; i < Rows.Length; i++)
            {
                if (u < Rows[i].Offset) return i - 1;
            }
            return Rows.Length - 1;
        }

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
            return Rows[RowAt(z - CycleStart(CycleOf(z)))].Section;
        }

        /// <summary>The section, cycle and bounds of the stretch z falls in.</summary>
        public static CourseSpan SpanAt(double z)
        {
            if (z < HighCountryZ)
            {
                return new CourseSpan { Section = CourseSection.Mountain, Cycle = -1, Start = double.NegativeInfinity, End = HighCountryZ };
            }

            int cycle = CycleOf(z);
            CourseSection section = Rows[RowAt(z - CycleStart(cycle))].Section;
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

            ref readonly SectionRow row = ref Rows[OrderOf(section)];
            double start = CycleStart(cycle) + row.Offset;
            return new CourseSpan { Section = section, Cycle = cycle, Start = start, End = start + row.Length };
        }

        /// <summary>True when the section, in any cycle, has some of [minZ, maxZ): the first thing to ask for a chunk.</summary>
        public static bool Reaches(CourseSection section, double minZ, double maxZ)
        {
            return maxZ > minZ && TryGetSpan(section, minZ, out CourseSpan span) && span.Start < maxZ;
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

            ref readonly SectionRow row = ref Rows[OrderOf(section)];
            return PresenceOf(z - CycleStart(CycleOf(z)) - row.Offset, row.Length, row.Entry, row.Exit);
        }

        /// <summary>The words on a section's entry signs and banner ("" for the mountain).</summary>
        public static string Title(CourseSection section)
        {
            int k = OrderOf(section);
            return k < 0 ? "" : Rows[k].Title;
        }

        /// <summary>A section's length in metres (double.PositiveInfinity for the mountain, which never ends behind the start).</summary>
        public static double LengthOf(CourseSection section)
        {
            int k = OrderOf(section);
            return k < 0 ? double.PositiveInfinity : Rows[k].Length;
        }

        /// <summary>Metres from a cycle's start to where the section begins (0 for the mountain, which is in no cycle).</summary>
        public static double OffsetOf(CourseSection section)
        {
            int k = OrderOf(section);
            return k < 0 ? 0 : Rows[k].Offset;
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
            ref readonly SectionRow row = ref Rows[RowAt(u)];
            double v = u - row.Offset;
            double grade = MainGrade + (row.Grade - MainGrade) * PresenceOf(v, row.Length, row.Entry, row.Exit);
            if (row.DropIn != 0) grade += row.DropIn * RampSlope(v, 0, row.Entry);
            if (row.DropOut != 0) grade += row.DropOut * RampSlope(v, row.Length - row.Exit, row.Exit);
            return grade;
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
            double extra = 0;
            for (int i = 0; i < Rows.Length; i++)
            {
                ref readonly SectionRow row = ref Rows[i];
                double v = u - row.Offset;
                if (v <= 0) break;

                extra += (row.Grade - MainGrade) * PresenceArea(v, row.Length, row.Entry, row.Exit);
                if (row.DropIn != 0) extra += row.DropIn * Smooth01(v / row.Entry);
                if (row.DropOut != 0) extra += row.DropOut * Smooth01((v - (row.Length - row.Exit)) / row.Exit);
            }
            return extra;
        }

        // ---- Shapes ----------------------------------------------------------------

        /// <summary>
        /// The high country's own shapes in metres, for TerrainFeatures.HeightOffset to add: each
        /// section with OwnGround has a method of its own, given v, the metres into the section. The
        /// couloir's walls are 0 on the gully floors, and every shape is 0 at both ends of its section
        /// so the snow never steps where two meet; the park and the lodge share the valley that runs
        /// through them (LodgeValley), and the light show and the resort are level across. The ice river's bed is
        /// its tunnel's floor, twelve metres down; the ice over it is built on top. 0 everywhere
        /// else. Called for every vertex: about 0.1 microseconds in the couloir and the moguls, a few
        /// nanoseconds elsewhere.
        /// </summary>
        public static double SectionHeight(int seed, double x, double z)
        {
            if (z < HighCountryZ) return 0;
            int cycle = CycleOf(z);
            double u = z - CycleStart(cycle);
            int k = RowAt(u);
            if ((Rows[k].Flags & SectionFlags.OwnGround) == 0) return 0;

            double v = u - Rows[k].Offset;
            switch (Rows[k].Section)
            {
                case CourseSection.LightShow: return LightShowHeight(seed, cycle, x, v);
                case CourseSection.Boulders: return BoulderHeight(seed, cycle, x, v);
                case CourseSection.IceRiver: return IceRiverHeight(seed, cycle, x, v);
                case CourseSection.Lake: return LakePointHeight(x, v);
                case CourseSection.Couloir: return CouloirWallAt(seed, cycle, x, v);
                case CourseSection.Cliffs: return CliffTerraceHeight(seed, cycle, x, v);
                case CourseSection.TrickPark: return LodgeValley(x, z) + ParkBowlHeight(seed, cycle, x, v);
                case CourseSection.Lodge: return LodgeValley(x, z) + LodgeFloorHeight(seed, cycle, x, v);
                case CourseSection.Resort: return ResortHeight(seed, cycle, x, v);
                case CourseSection.Moguls: return MogulAt(seed, cycle, x, z, v);
                default: return 0;
            }
        }

        /// <summary>
        /// How much room the rollers have at z: 1 on the mountain (fading to 0 over the last RollerFade
        /// metres before the first town) and through the sections that leave them be; 0 through those
        /// with NoRollers (they bring their own shapes), easing over RollerFade metres outside each,
        /// so no roller rides on a street, a growing wall or a mogul.
        /// </summary>
        public static double RollerRoom(double z)
        {
            if (z < HighCountryZ - RollerFade) return 1;

            // The first town's fade begins on the mountain, before the first cycle
            if (z < HighCountryZ) return 1 - RollersCovered(0, z - HighCountryZ);

            int cycle = CycleOf(z);
            double u = z - CycleStart(cycle);
            int k = RowAt(u);
            if ((Rows[k].Flags & SectionFlags.NoRollers) != 0) return 0;

            // Every section is far longer than RollerFade, so only the ones either side reach here;
            // before the first of a cycle stands the last of the cycle before
            double before = k > 0 ? RollersCovered(k - 1, u) : (cycle > 0 ? RollersCovered(Rows.Length - 1, u + CycleLength) : 0);
            double after = k + 1 < Rows.Length ? RollersCovered(k + 1, u) : RollersCovered(0, u - CycleLength);
            return 1 - Math.Max(before, after);
        }

        /// <summary>The rollers fade out over this many metres before the sections that clear them, and back in after them.</summary>
        public const double RollerFade = 100;

        private static double RollersCovered(int row, double u)
        {
            if ((Rows[row].Flags & SectionFlags.NoRollers) == 0) return 0;
            return Covered(u, Rows[row].Offset, Rows[row].Offset + Rows[row].Length, RollerFade);
        }

        // 1 inside [start, end), easing to 0 over fade metres either side (u, start and end in the same frame)
        private static double Covered(double u, double start, double end, double fade)
        {
            return Smooth01((u - (start - fade)) / fade) * (1 - Smooth01((u - end) / fade));
        }

        /// <summary>The base noise is back to all it was this far below the light show, the lake and the resort (m).</summary>
        public const double NoiseFade = 150;

        /// <summary>The middle of the base noise's 0 to 1: the plane it settles to where NoiseRoom is 0 (25 m on the scene's 50 m noise).</summary>
        public const double NoiseMid = 0.5;

        /// <summary>
        /// How much of the base noise's own hills the ground keeps at (x, z): 1 (all) everywhere but
        /// round the sections that are built on a plane, which falls at the section's grade alone. Three
        /// stretches of a cycle are settled (0): the light show, easing from LightShowNoiseAbove metres before
        /// it to LightShowNoiseFade into it; the ice river and the frozen lake in one, easing over LakeNoiseFade metres above the river; and
        /// the trick park, the Alpine Lodge and the resort in one, easing from ParkNoiseAbove metres before the
        /// park to ParkNoiseFade into it. The hills come back over NoiseFade metres below each.
        /// </summary>
        public static double NoiseRoom(double x, double z)
        {
            if (z < HighCountryZ) return 1;
            double u = z - CycleStart(CycleOf(z));
            if (u <= LightShowOffset - LightShowNoiseAbove || u >= MogulsOffset + NoiseFade) return 1;
            if (u < BouldersOffset) return 1 - Smooth01((u - (LightShowOffset - LightShowNoiseAbove)) / (LightShowNoiseAbove + LightShowNoiseFade));
            if (u < BouldersOffset + NoiseFade) return Smooth01((u - BouldersOffset) / NoiseFade);
            if (u <= IceRiverOffset - LakeNoiseFade) return 1;
            if (u < IceRiverOffset) return 1 - Smooth01((u - (IceRiverOffset - LakeNoiseFade)) / LakeNoiseFade);
            if (u < CouloirOffset + NoiseFade) return Smooth01((u - CouloirOffset) / NoiseFade);
            if (u <= TrickParkOffset - ParkNoiseAbove) return 1;
            if (u < LodgeOffset) return 1 - Smooth01((u - (TrickParkOffset - ParkNoiseAbove)) / (ParkNoiseAbove + ParkNoiseFade));
            return Smooth01((u - MogulsOffset) / NoiseFade);
        }

        /// <summary>
        /// The base noise (0 to 1, its curve already applied) as the ground at (x, z) takes it: all of
        /// it where NoiseRoom is 1, to the bit, and drawn in to NoiseMid as that falls to 0. Never drawn
        /// in to 0, which would dig a 25 m pit round every lodge. The one place both of the terrain's
        /// height functions do this. s off, or without Sections, keeps the noise whole.
        /// </summary>
        public static float SettleNoise(TerrainFeatureSettings s, float shaped, double x, double z)
        {
            if (z < HighCountryZ || s == null || !s.Enabled || !s.Sections) return shaped;
            double room = NoiseRoom(x, z);
            return room >= 1 ? shaped : (float)(NoiseMid + (shaped - NoiseMid) * room);
        }

        /// <summary>
        /// True when a section leaves the heightfield's cell (cellX, cellZ) out, so that something else
        /// can stand in the gap: missing from the drawn mesh and from its collider alike, as a
        /// crevasse's cells are (GlacierMesh.Plan). A cell is one 4 m quad of the course, as
        /// GlacierLayout.Quad cuts them: x from 4 cellX to 4 cellX + 4, z the same. Asked only where a
        /// section has OwnGround. No section leaves any out yet.
        /// </summary>
        public static bool CellHole(int seed, int cellX, int cellZ)
        {
            return false;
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

        // A section of this length, ramps a in and b out (0 for none): its presence v metres in
        private static double PresenceOf(double v, double length, double a, double b)
        {
            if (v < 0 || v >= length) return 0;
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
