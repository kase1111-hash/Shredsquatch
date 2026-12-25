using System;
using System.Collections.Generic;

namespace Shredsquatch.Terrain
{
    /// <summary>
    /// The places to jump from: five in every section of the high country for whichever way down it a rider takes (a lane: a street, a
    /// gully, a pair of creeks ...), one below the other, and on the open mountain above it every drop, cliff, cabin roof and canyon.
    ///
    /// Nearly all of them are there anyway and only get a name: the ends of roofs, the cracks in the ice, the holes in the river,
    /// the crests of the moguls. Where a section has nothing, JumpGapLips builds a small ramp. This layout asks all the others, so no
    /// placement may ask it. A pure function of the seed, the settings and the place, worked out once to a lane and kept.
    /// </summary>
    public static partial class JumpGapLayout
    {
        /// <summary>The gaps of one section down one lane.</summary>
        public const int PerLane = 5;

        /// <summary>Salts: which side of a street, and which of two like places.</summary>
        public const int SaltSide = 772;

        /// <summary>How far before its take-off line a jump counts, where nothing says otherwise (m).</summary>
        public const double Zone = 8;

        private const int MemoLimit = 3000;

        private struct Place : IEquatable<Place>
        {
            public LayoutKey Of;
            public CourseSection Section;
            public int Cycle, Lane;
            public bool Belts;

            public bool Equals(Place o) => Section == o.Section && Cycle == o.Cycle && Lane == o.Lane && Belts == o.Belts && Of.Equals(o.Of);
            public override bool Equals(object obj) => obj is Place o && Equals(o);
            public override int GetHashCode() => unchecked(((Of.GetHashCode() * 397 ^ (int)Section) * 397 ^ Cycle) * 397 ^ Lane);
        }

        private static readonly object Gate = new object();
        private static readonly Dictionary<Place, JumpGap[]> Known = new Dictionary<Place, JumpGap[]>();

        /// <summary>Whether the settings have jump gaps.</summary>
        public static bool Enabled(TerrainFeatureSettings s) => s != null && s.Enabled && s.JumpGaps;

        /// <summary>
        /// Adds the gaps whose take-off lies in the course rectangle [minX, maxX) x [minZ, maxZ) to output (not cleared first), none
        /// of them twice: two lanes may share one.
        /// </summary>
        public static void GapsInRect(int seed, TerrainFeatureSettings s, double minX, double minZ, double maxX, double maxZ, List<JumpGap> output)
        {
            if (output == null || !Enabled(s) || !(maxX > minX) || !(maxZ > minZ) || !(maxX - minX < 1e5) || !(maxZ - minZ < 1e5)) return;

            int before = output.Count;
            if (minZ < CourseMap.HighCountryZ) Mountain(seed, s, minX, minZ, maxX, Math.Min(maxZ, CourseMap.HighCountryZ), output);
            if (!s.Sections || maxZ <= CourseMap.HighCountryZ) return;

            int c1 = CourseMap.CycleOf(maxZ);
            for (int cycle = CourseMap.CycleOf(Math.Max(minZ, CourseMap.HighCountryZ)); cycle <= c1; cycle++)
            {
                for (int k = 0; k < High.Length; k++)
                {
                    CourseSection section = High[k];
                    if (CourseMap.SectionStart(section, cycle) >= maxZ || CourseMap.SectionEnd(section, cycle) <= minZ) continue;
                    LanesIn(seed, section, cycle, minX, maxX, out int first, out int last);
                    for (int lane = first; lane <= last; lane++)
                    {
                        foreach (JumpGap gap in Of(seed, s, section, cycle, lane))
                        {
                            if (gap.X < minX || gap.X >= maxX || gap.Z < minZ || gap.Z >= maxZ || Has(output, before, in gap)) continue;
                            output.Add(gap);
                        }
                    }
                }
            }
        }

        /// <summary>The sections with gaps, every one of the high country's.</summary>
        public static readonly CourseSection[] High =
        {
            CourseSection.Town, CourseSection.Glacier, CourseSection.LightShow, CourseSection.Boulders, CourseSection.IceRiver, CourseSection.Lake, CourseSection.Couloir,
            CourseSection.TreeLine, CourseSection.Cliffs, CourseSection.TrickPark, CourseSection.Lodge, CourseSection.Resort, CourseSection.Moguls
        };

        private static bool Has(List<JumpGap> gaps, int from, in JumpGap gap)
        {
            long key = gap.Key;
            for (int i = from; i < gaps.Count; i++) if (gaps[i].Key == key) return true;
            return false;
        }

        /// <summary>The gaps of a section's lane, down the hill. Shared by whoever asks: never written to.</summary>
        public static JumpGap[] Of(int seed, TerrainFeatureSettings s, CourseSection section, int cycle, int lane)
        {
            if (!Enabled(s) || !s.Sections || cycle < 0) return Array.Empty<JumpGap>();

            var place = new Place { Of = LayoutKey.For(seed, s), Section = section, Cycle = cycle, Lane = lane, Belts = s.SnowBelts };
            lock (Gate)
            {
                if (Known.TryGetValue(place, out JumpGap[] known)) return known;
            }
            var found = new List<JumpGap>(PerLane + 1);
            Find(seed, s, section, cycle, lane, found);
            found.Sort(Downhill);
            for (int i = 0; i < found.Count; i++)
            {
                JumpGap gap = found[i];
                gap.Section = section;
                gap.Cycle = cycle;
                gap.Lane = lane;
                gap.Index = i;
                if (gap.Name == null) gap.Name = NameOf(section, i);
                if (gap.DirX == 0 && gap.DirZ == 0) gap.DirZ = 1;
                if (gap.Zone <= 0) gap.Zone = Zone;
                found[i] = gap;
            }
            JumpGap[] made = found.ToArray();
            lock (Gate)
            {
                if (Known.Count >= MemoLimit) Known.Clear();
                Known[place] = made;
            }
            return made;
        }

        private static readonly Comparison<JumpGap> Downhill = (p, q) => p.Z != q.Z ? p.Z.CompareTo(q.Z) : p.X.CompareTo(q.X);

        #region Lanes

        /// <summary>The width of one lane of a section (m).</summary>
        public static double LaneWidth(CourseSection section)
        {
            switch (section)
            {
                case CourseSection.Town: return TownLayout.StreetSpacing;
                case CourseSection.Glacier: return GlacierLane;
                case CourseSection.LightShow: return LightShowLayout.LanePitch;
                case CourseSection.Boulders: return 2 * BoulderCreeks.Pitch;
                case CourseSection.IceRiver: return IceRiverLayout.LanePitch;
                case CourseSection.Couloir: return CourseMap.GullyPitch;
                case CourseSection.TreeLine: return JumpGapLips.TreeModules * CourseMap.TreeModuleWidth;
                case CourseSection.Cliffs: return 2 * CliffTerraces.WayPitch;
                case CourseSection.Resort: return ResortLayout.StreetPitch;
                case CourseSection.Moguls: return MogulLane;
                default: return CourseMap.LodgeLanePitch;       // the lake's, the trick park's and the lodge's
            }
        }

        /// <summary>The lanes of a section whose gaps can lie between two course x: a few more than that at each end, for a lane may have to look beyond its own ground.</summary>
        public static void LanesIn(int seed, CourseSection section, int cycle, double minX, double maxX, out int first, out int last)
        {
            if (JumpGapLips.BuildsIn(section))
            {
                JumpGapLips.LanesIn(seed, section, cycle, minX, maxX, out first, out last);
                if (section != CourseSection.Cliffs) return;
                // A lane of the cliffs wanders from lip to lip
                first -= 2;
                last += 2;
                return;
            }

            double pitch = LaneWidth(section), over = 0.5 * pitch;
            if (section == CourseSection.Town)
            {
                first = TownLayout.NearestStreet(seed, cycle, minX) - 1;
                last = TownLayout.NearestStreet(seed, cycle, maxX) + 1;
                return;
            }
            if (section == CourseSection.Glacier || section == CourseSection.Resort) over = 2.6 * pitch;
            else if (section == CourseSection.Boulders) over = 5.1 * pitch;
            first = (int)Math.Floor((minX - over) / pitch);
            last = (int)Math.Ceiling((maxX + over) / pitch);
        }

        #endregion

        #region Names

        // By section (its number in CourseSection), down the hill
        private static readonly string[][] Names =
        {
            null,
            new[] { "BLUE CRACK", "COLD GAP", "LADDER GAP", "DEEP BLUE GAP", "LAST CREVASSE" },
            new[] { "WIND LIP", "RAVEN GAP", "NARROWS GAP", "SHADOW GAP", "RUNOUT GAP" },
            new[] { "FIRST CLEARING", "MARTEN GAP", "PINE GAP", "OWL GAP", "LAST CLEARING" },
            new[] { "MOGUL HOP", "MOGUL DOUBLE", "MOGUL TRIPLE", "LONG TRIPLE", "THE QUAD" },
            new[] { "ROOFTOP GAP", "PLAZA DROP", "CHIMNEY GAP", "SKYLINE GAP", "LAST ROOF" },
            new[] { "CREEK GAP", "ROCK BELT", "SLAB GAP", "ICE WEDGE", "LAST CREEK" },
            new[] { "DROP IN", "FIRST TERRACE", "EAGLE LEDGE", "THE BIG ONE", "LAST TERRACE" },
            new[] { "FIRST TABLE", "LONG TABLE", "BIG TABLE", "THE THIRTY", "LAST TABLE" },
            new[] { "GARDEN GAP", "WING GAP", "SHOP ROOF GAP", "COFFEE GAP", "STAIR SET" },
            new[] { "SHORE GAP", "COLD FEET", "THIN ICE GAP", "PIKE GAP", "OPEN WATER" },
            new[] { "GIFT GAP", "CANDY GAP", "SLEIGH GAP", "NORTH POLE GAP", "STARLIGHT GAP" },
            null,
            new[] { "SKYLIGHT GAP", "BLUE HOLE", "WINDOW GAP", "BIG WINDOW", "LAST LIGHT" }
        };

        /// <summary>The name of a section's gap by its place down the hill. Null where the gaps are called by what they are.</summary>
        public static string NameOf(CourseSection section, int index)
        {
            string[] names = (int)section >= 0 && (int)section < Names.Length ? Names[(int)section] : null;
            return names == null ? null : names[Math.Max(0, Math.Min(names.Length - 1, index))];
        }

        /// <summary>What the gaps are called that are not named by their place.</summary>
        public const string LogFlume = "LOG FLUME", CrossStreet = "CROSS STREET GAP", UpperStreet = "UPPER STREET GAP", LowerStreet = "LOWER STREET GAP", Planter = "PLANTER GAP", BathHouse = "BATHHOUSE DROP",
            Handrail = "HANDRAIL GAP", SkiJump = "SKI JUMP", Cabin = "CABIN GAP", Ledge = "LEDGE GAP", Cliff = "CLIFF GAP", Canyon = "CANYON GAP";

        /// <summary>Every name a gap can have.</summary>
        public static IEnumerable<string> AllNames()
        {
            foreach (string[] names in Names) if (names != null) foreach (string name in names) yield return name;
            foreach (string name in new[] { LogFlume, CrossStreet, UpperStreet, LowerStreet, Planter, BathHouse, Handrail, SkiJump, Cabin, Ledge, Cliff, Canyon }) yield return name;
        }

        #endregion
    }
}
