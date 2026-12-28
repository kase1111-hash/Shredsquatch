using System;
using System.Collections.Generic;

namespace Shredsquatch.Terrain
{
    /// <summary>The two kinds of lift line: open chairs beside the runs, and a gondola's cabins climbing from a town.</summary>
    public enum LiftKind
    {
        /// <summary>Open chairs beside a groomed run.</summary>
        Chairlift = 0,
        /// <summary>Cabins climbing from a town.</summary>
        Gondola = 1
    }

    /// <summary>
    /// The ski lifts, fixed by the seed: chairlifts beside the runs of the mountain stretch and a
    /// gondola climbing from every town. The stretch is cut into pieces of up to seven segments, at a
    /// place of each track's own so that the stations do not stand in rows; each piece rolls for a
    /// chairlift 30 m or 60 m to one side of the run, wherever the longest one fits, about 1.4 km as a
    /// rule and up to 2.6. A gondola climbs straight up the fall line from the town's station lot
    /// (TownLayout.TryGetStationLot), or from just above the town when there is no lot: up to 2 km over
    /// the mountain from the first town, the length of the moguls from the others. Terminals and towers are seated on clear ground; lift kickers sit
    /// under the up-going cable. Lines are built once per (seed, settings) and shared (a locked memo).
    /// Neither query ever calls TerrainFeatures.IsReserved or BlocksPark (they are part of them):
    /// lifts place themselves with IsReservedByTerrain, StructureLayout, TownLayout,
    /// SectionLayouts and SlalomLayout.BlocksPark only.
    /// </summary>
    public static class LiftLayout
    {
        /// <summary>Run segments a chairlift may stand beside (z 768 to 6912; the first town's gondolas have the rest).</summary>
        public const int FirstSegment = 2, LastSegment = 17;
        /// <summary>A piece of a track is at most this many segments long.</summary>
        public const int MaxSegments = 7;
        /// <summary>A piece of a track shorter than this (in segments) gets no line.</summary>
        public const int MinSegments = 2;
        /// <summary>A place further from the run than another must seat a line this much longer to be taken.</summary>
        public const double LongerBy = 1.25;
        /// <summary>The chance a piece of a track has a chairlift.</summary>
        public const double ChairChance = 0.9;
        /// <summary>The chance a track has a gondola up from a town (a tuning knob; every track tries).</summary>
        public const double GondolaChance = 1.0;
        /// <summary>A chairlift's distance across from its run's base line; the far one is the fallback.</summary>
        public const double LineOffset = 30, FarLineOffset = 60;
        /// <summary>A gondola's tries across from the track's base line: near, then far.</summary>
        public const double GondolaNearOffset = 30, GondolaFarOffset = 90;
        /// <summary>Terminals start this far inside their piece's ends.</summary>
        public const double TerminalInset = 24;
        /// <summary>A blocked terminal moves inward in these steps, up to TerminalSteps of them.</summary>
        public const double TerminalStep = 8;
        public const int TerminalSteps = 16;
        /// <summary>A terminal's pad is checked clear on a 3x3 grid this far apart.</summary>
        public const double PadCheck = 8;
        /// <summary>Half size of the ground reserved round each terminal.</summary>
        public const double PadHalf = 12;
        /// <summary>BlocksPark's terminal pad half size, and its widening of the kicker footprints.</summary>
        public const double ParkPadHalf = 20, ParkKickerGrow = 8;
        /// <summary>A tower's foot is checked clear on a 3x3 grid this far apart.</summary>
        public const double TowerCheck = 3;
        /// <summary>Chairlift tower spacing, its jitter, and the shortest and longest span.</summary>
        public const double ChairSpacing = 60, ChairJitter = 4, MinChairSpan = 36, MaxChairSpan = 150;
        /// <summary>Gondola support spacing, its jitter, and the shortest and longest span.</summary>
        public const double GondolaSpacing = 100, GondolaJitter = 6, MinGondolaSpan = 60, MaxGondolaSpan = 180;
        /// <summary>Lines shorter than these are not built.</summary>
        public const double MinChairLength = 500, MinGondolaLength = 800;
        /// <summary>The longest a gondola may be: from the first town, over the open mountain, and from the others, over the moguls.</summary>
        public const double FirstGondolaLength = 2000, GondolaLength = 1200;
        /// <summary>A gondola's bottom terminal's gap above the town when there is no station lot.</summary>
        public const double GondolaBaseGap = 20;
        /// <summary>A line stops this far short of a lodge's along-slope half on its side.</summary>
        public const double LodgeKeep = 20;
        /// <summary>Half the distance between the two cables.</summary>
        public const double ChairGauge = 2.5, GondolaGauge = 3.0;
        /// <summary>Half width of the cut reserved under a line.</summary>
        public const double CutHalfWidth = 6;
        /// <summary>Every KickerEvery-th span (from span 0, the station ramp) may have a kicker, at KickerChance, at most MaxKickers.</summary>
        public const int KickerEvery = 4, MaxKickers = 7;
        public const double KickerChance = 0.5;
        /// <summary>A kicker's lip is this far downhill of its span's upper support.</summary>
        public const double ChairLipAfter = 16, GondolaLipAfter = 18;
        /// <summary>A kicker's footprint runs from KickerRunUp above its entry to KickerLandKeep past its lip, KickerMargin wider than its body.</summary>
        public const double KickerRunUp = 8, KickerLandKeep = 30, KickerMargin = 2;
        /// <summary>The kickers' sizes (ParkPiece.KickerMedium under chairs, KickerLarge under gondolas): entry to lip, and body half width.</summary>
        public const double MedZLip = 6.108, MedBodyHalf = 9.688, LargeZLip = 7.765, LargeBodyHalf = 13.043;
        /// <summary>Carriers: metres apart along the loop, and m/s.</summary>
        public const double ChairCarrierSpacing = 48, ChairCarrierSpeed = 2.5, GondolaCarrierSpacing = 80, GondolaCarrierSpeed = 5;

        public const int SaltChairOn = 200, SaltChairSide = 201, SaltTowerJitter = 202, SaltKicker = 203,
            SaltCarrierPhase = 204, SaltGondolaOn = 205, SaltGondolaSide = 206, SaltLook = 207, SaltChairCut = 208;

        // A gondola's own cells for the jitter, kicker, phase and look salts (apart from the chairs' segments)
        private const int GondolaCell = 0x100000;

        // The z a chairlift's pieces (pads and kickers grown for the park included) stay inside
        private const double ChairZoneMin = FirstSegment * RunLayout.SegmentLength;
        private const double ChairZoneMax = (LastSegment + 1) * RunLayout.SegmentLength;

        // A chairlift's reach across from its track's base line: the far offset, the up cable and
        // a park-grown kicker footprint
        private const double ChairReach = ChairGauge + MedBodyHalf + KickerMargin + ParkKickerGrow;
        private const double ChairBandMin = LineOffset - ChairReach;
        private const double ChairBandMax = FarLineOffset + ChairReach;

        // A gondola climbs from at most this far below a town's start (a station lot is at most
        // v 110 with a 40 m half length) and reaches this far above it
        private const double GondolaZoneBelow = 160;
        private const double GondolaZoneMore = GondolaBaseGap + TerminalStep * 2 + ParkPadHalf + 8;

        // How far in the first and last pieces' ends are moved at most, and the length that leaves them (m)
        private const double EndStagger = 600, StaggerKeep = 640;

        // The lengths the first town's gondola tries, longest first, and the others'
        private static readonly double[] FirstLengths = { FirstGondolaLength, 1800, 1600, 1400, 1080 };
        private static readonly double[] LaterLengths = { GondolaLength, 1080 };

        // How far above a town the gondolas from it may reach
        private static double GondolaZoneAbove(int cycle)
        {
            return (cycle == 0 ? FirstGondolaLength : GondolaLength) + GondolaZoneMore;
        }

        // Memo entry kinds
        private const int TagSegment = 0, TagPiece = 1, TagGondola = 2;
        private const int MemoLimit = 40000;

        private static readonly double[] TowerShifts = { 0, 6, -6, 12, -12, 18, -18, 24, -24 };

        private static readonly object Gate = new object();
        private static readonly Dictionary<Fingerprint, Dictionary<long, LiftLine>> Memos = new Dictionary<Fingerprint, Dictionary<long, LiftLine>>();
        private static readonly List<Fingerprint> MemoOrder = new List<Fingerprint>();

        /// <summary>True when the settings build lifts at all.</summary>
        public static bool Enabled(TerrainFeatureSettings s) => s != null && s.Enabled && s.Lifts;

        /// <summary>
        /// The chairlift whose piece holds this run segment, if it was built. Deterministic per
        /// (seed, settings); the same instance is returned for every segment of the piece. False
        /// when lifts are off (Enabled, Lifts, Runs), outside segments FirstSegment to LastSegment, or no line fitted.
        /// </summary>
        public static bool TryGetChairlift(int seed, TerrainFeatureSettings s, int track, int segment, out LiftLine line)
        {
            line = null;
            if (!Enabled(s) || !s.Runs || segment < FirstSegment || segment > LastSegment) return false;

            Fingerprint key = Fingerprint.Of(seed, s);
            lock (Gate)
            {
                line = ChairAt(MemoFor(key), seed, s, track, segment);
            }
            return line != null;
        }

        /// <summary>
        /// The gondola that climbs from town cycle townCycle beside this track, if it fitted. Its
        /// bottom terminal stands in the town's station lot (TownLayout.TryGetStationLot) when the
        /// town has one near the track, else about 20 m above CourseMap.SectionStart(Town, cycle).
        /// False when lifts or the course's sections are off.
        /// </summary>
        public static bool TryGetGondola(int seed, TerrainFeatureSettings s, int track, int townCycle, out LiftLine line)
        {
            line = null;
            if (!Enabled(s) || !s.Sections || townCycle < 0) return false;

            Fingerprint key = Fingerprint.Of(seed, s);
            lock (Gate)
            {
                line = GondolaAt(MemoFor(key), seed, s, track, townCycle);
            }
            return line != null;
        }

        /// <summary>
        /// Appends every line that reaches into the rectangle (its cut, pads or kickers), each once;
        /// returns how many were appended. Allocates nothing past the caller's list once the lines
        /// are known.
        /// </summary>
        public static int LinesInRect(int seed, TerrainFeatureSettings s, double minX, double minZ, double maxX, double maxZ,
            List<LiftLine> into)
        {
            if (!Enabled(s) || into == null || !(maxX >= minX) || !(maxZ >= minZ)) return 0;
            if (maxX - minX > 1e5 || maxZ - minZ > 1e5) return 0;

            int added = 0;
            Fingerprint key = Fingerprint.Of(seed, s);
            lock (Gate)
            {
                Dictionary<long, LiftLine> memo = MemoFor(key);
                double reach = FarLineOffset + ChairReach;

                // The lift at the start. It is not in IsReserved or BlocksPark here: SummitLayout keeps its ground
                LiftLine summit = SummitLayout.Reaches(minZ, maxZ) ? SummitLayout.Lift(s) : null;
                if (summit != null && Meets(summit, minX, minZ, maxX, maxZ))
                {
                    into.Add(summit);
                    added++;
                }

                // Chairlifts: each piece's line once, by walking a track's segments in order
                if (s.Runs)
                {
                    int t0 = RunLayout.TrackOf(minX - reach), t1 = RunLayout.TrackOf(maxX + reach);
                    int g0 = Math.Max(FirstSegment, RunLayout.SegmentOf(minZ - ParkPadHalf));
                    int g1 = Math.Min(LastSegment, RunLayout.SegmentOf(maxZ + ParkPadHalf));
                    for (int t = t0; t <= t1; t++)
                    {
                        LiftLine last = null;
                        for (int g = g0; g <= g1; g++)
                        {
                            LiftLine line = ChairAt(memo, seed, s, t, g);
                            if (line == null || ReferenceEquals(line, last)) continue;
                            last = line;
                            if (!Meets(line, minX, minZ, maxX, maxZ)) continue;
                            into.Add(line);
                            added++;
                        }
                    }
                }

                // Gondolas: the towns whose climb meets the rectangle
                if (s.Sections)
                {
                    double gondolaReach = GondolaFarOffset + 48 + ChairReach + 4;
                    int t0 = RunLayout.TrackOf(minX - gondolaReach), t1 = RunLayout.TrackOf(maxX + gondolaReach);
                    int c0 = Math.Max(0, CycleNear(minZ));
                    int c1 = CycleNear(maxZ + GondolaZoneAbove(0) + GondolaZoneBelow);
                    for (int c = c0; c <= c1; c++)
                    {
                        double start = TownLayout.TownStart(c);
                        if (start - GondolaZoneAbove(c) > maxZ || start + GondolaZoneBelow < minZ) continue;
                        for (int t = t0; t <= t1; t++)
                        {
                            LiftLine line = GondolaAt(memo, seed, s, t, c);
                            if (line == null || !Meets(line, minX, minZ, maxX, maxZ)) continue;
                            into.Add(line);
                            added++;
                        }
                    }
                }
            }
            return added;
        }

        /// <summary>
        /// True on a lift line's cut (|x - X| &lt;= 6), its station pads (+-12) and its kicker
        /// footprints: trees, rocks, coins, rails and props keep off. Part of
        /// TerrainFeatures.IsReserved. False when lifts are off (Enabled, Lifts).
        /// </summary>
        public static bool IsReserved(int seed, TerrainFeatureSettings s, double wx, double wz)
        {
            return Covers(seed, s, wx, wz, PadHalf, 0);
        }

        /// <summary>IsReserved with wider pads (+-20) and kicker footprints (+8): park lines keep off. Part of TerrainFeatures.BlocksPark.</summary>
        public static bool BlocksPark(int seed, TerrainFeatureSettings s, double wx, double wz)
        {
            return Covers(seed, s, wx, wz, ParkPadHalf, ParkKickerGrow);
        }

        private static bool Covers(int seed, TerrainFeatureSettings s, double x, double z, double pad, double grow)
        {
            if (!Enabled(s) || double.IsNaN(x) || double.IsNaN(z) || Math.Abs(x) > 1e7 || Math.Abs(z) > 1e7) return false;

            int track = RunLayout.TrackOf(x);
            bool chairZone = s.Runs && z >= ChairZoneMin && z < ChairZoneMax;
            if (chairZone)
            {
                // Most of the mountain is far from any line's band: no memo touched
                double dx = Math.Abs(x - RunLayout.BaseX(track));
                chairZone = dx >= ChairBandMin && dx <= ChairBandMax;
            }

            int cycle = -1;
            if (s.Sections)
            {
                int c = CycleNear(z);
                if (c >= 0)
                {
                    double start = TownLayout.TownStart(c);
                    if (z >= start - GondolaZoneAbove(c) && z <= start + GondolaZoneBelow) cycle = c;
                }
            }
            if (!chairZone && cycle < 0) return false;

            Fingerprint key = Fingerprint.Of(seed, s);
            lock (Gate)
            {
                Dictionary<long, LiftLine> memo = MemoFor(key);
                if (chairZone)
                {
                    LiftLine line = ChairAt(memo, seed, s, track, RunLayout.SegmentOf(z));
                    if (line != null && line.Reserves(x, z, pad, grow)) return true;
                }
                if (cycle >= 0)
                {
                    for (int t = track - 1; t <= track + 1; t++)
                    {
                        LiftLine line = GondolaAt(memo, seed, s, t, cycle);
                        if (line != null && line.Reserves(x, z, pad, grow)) return true;
                    }
                }
            }
            return false;
        }

        // The town cycle whose gondola zone may hold z (the zone starts GondolaZoneAbove above the town)
        private static int CycleNear(double z)
        {
            double first = TownLayout.TownStart(0);
            int cycle = (int)Math.Floor((z - (first - GondolaZoneAbove(1))) / CourseMap.CycleLength);
            return cycle < 0 && z >= first - GondolaZoneAbove(0) ? 0 : cycle;
        }

        private static bool Meets(LiftLine line, double minX, double minZ, double maxX, double maxZ)
        {
            double half = Math.Abs(line.KickerX - line.X) + line.KickerBodyHalf + KickerMargin + ParkKickerGrow;
            if (half < ParkPadHalf) half = ParkPadHalf;
            return line.X + half >= minX && line.X - half <= maxX
                && line.BottomZ + ParkPadHalf >= minZ && line.TopZ - ParkPadHalf <= maxZ;
        }

        #region Chairlifts

        // The memoised line of (track, segment): its piece's line, or null
        private static LiftLine ChairAt(Dictionary<long, LiftLine> memo, int seed, TerrainFeatureSettings s, int track, int segment)
        {
            if (segment < FirstSegment || segment > LastSegment) return null;

            long segKey = Key(TagSegment, track, segment);
            if (memo.TryGetValue(segKey, out LiftLine known)) return known;

            // The track's piece [pt, pb] holding the segment, cut at a place of the track's own
            int first = LastSegment - (int)(TerrainFeatures.U01(seed, track, 0, SaltChairCut) * MaxSegments);
            int pb = segment > first ? LastSegment : first - MaxSegments * ((first - segment) / MaxSegments);
            int pt = segment > first ? first + 1 : Math.Max(FirstSegment, pb - MaxSegments + 1);

            LiftLine line = null;
            if (pb - pt + 1 >= MinSegments)
            {
                long pieceKey = Key(TagPiece, track, pt);
                if (!memo.TryGetValue(pieceKey, out line))
                {
                    line = BuildChair(seed, s, track, pt, pb);
                    memo[pieceKey] = line;
                }
            }

            memo[segKey] = line;
            return line;
        }

        private static LiftLine BuildChair(int seed, TerrainFeatureSettings s, int track, int pt, int pb)
        {
            if (TerrainFeatures.U01(seed, track, pt, SaltChairOn) >= ChairChance) return null;

            // The longest of the four places, unless one nearer the run is nearly as long
            LiftLine best = null;
            int first = TerrainFeatures.U01(seed, track, pt, SaltChairSide) < 0.5 ? 1 : -1;
            for (int k = 0; k < 4; k++)
            {
                int side = (k & 1) == 0 ? first : -first;
                double offset = k < 2 ? LineOffset : FarLineOffset;
                double x = RunLayout.BaseX(track) + side * offset;
                double from = pt * RunLayout.SegmentLength + TerminalInset;
                double to = (pb + 1) * RunLayout.SegmentLength - TerminalInset;

                // The first and the last piece of every track end at the same z: those ends are moved in by a roll
                double room = Math.Max(0, Math.Min(EndStagger, to - from - StaggerKeep));
                if (pt == FirstSegment) from += room * TerrainFeatures.U01(seed, track, 1, SaltChairCut);
                if (pb == LastSegment) to -= room * TerrainFeatures.U01(seed, track, 2, SaltChairCut);

                // A lodge on this side stops a near line short: it keeps the longest stretch clear
                // of them. A far line passes outside the lodges.
                if (k < 2 && !ClipAroundLodges(seed, s, track, side, ref from, ref to)) continue;

                if (best != null && to - from <= best.Length * LongerBy) continue;
                LiftLine line = Seat(seed, s, LiftKind.Chairlift, track, pt, pt, side, x, from, to, TerminalSteps, false);
                if (line != null && (best == null || line.Length > best.Length * LongerBy)) best = line;
            }
            return best;
        }

        private static bool ClipAroundLodges(int seed, TerrainFeatureSettings s, int track, int side, ref double from, ref double to)
        {
            int c0 = (int)Math.Floor((from - 60) / StructureLayout.LodgeCellLength);
            int c1 = (int)Math.Floor((to + 60) / StructureLayout.LodgeCellLength);
            double bestA = from, bestB = from, a = from;
            for (int c = c0; c <= c1; c++)
            {
                if (!StructureLayout.TryGetLodge(seed, s, track, c, out Structure lodge) || lodge.Side != side) continue;
                double lo = lodge.Z - StructureLayout.LodgeHalfAlong - LodgeKeep;
                double hi = lodge.Z + StructureLayout.LodgeHalfAlong + LodgeKeep;
                if (hi < a || lo > to) continue;
                if (lo - a > bestB - bestA)
                {
                    bestA = a;
                    bestB = lo;
                }
                a = Math.Max(a, hi);
            }
            if (to - a > bestB - bestA)
            {
                bestA = a;
                bestB = to;
            }
            from = bestA;
            to = bestB;
            return to - from >= MinChairLength;
        }

        #endregion

        #region Gondolas

        private static LiftLine GondolaAt(Dictionary<long, LiftLine> memo, int seed, TerrainFeatureSettings s, int track, int cycle)
        {
            long key = Key(TagGondola, track, cycle);
            if (memo.TryGetValue(key, out LiftLine line)) return line;
            line = BuildGondola(seed, s, track, cycle);
            memo[key] = line;
            return line;
        }

        private static LiftLine BuildGondola(int seed, TerrainFeatureSettings s, int track, int cycle)
        {
            int cell = cycle + GondolaCell;
            if (TerrainFeatures.U01(seed, track, cell, SaltGondolaOn) >= GondolaChance) return null;

            double townStart = TownLayout.TownStart(cycle);
            int first = TerrainFeatures.U01(seed, track, cell, SaltGondolaSide) < 0.5 ? 1 : -1;
            LiftLine best = null;
            for (int k = 0; k < 4; k++)
            {
                int side = (k & 1) == 0 ? first : -first;
                double offset = k < 2 ? GondolaNearOffset : GondolaFarOffset;
                double near = RunLayout.BaseX(track) + side * offset;

                double x, bottom;
                bool inLot = TownLayout.TryGetStationLot(seed, cycle, near, out double lotX, out double lotZ, out _, out double lotHalfZ);
                int bottomSteps;
                if (inLot)
                {
                    // The bottom station stands in the lot, as far down it as its pad allows
                    x = lotX;
                    bottom = lotZ;
                    bottomSteps = 1 + (int)Math.Max(0, Math.Floor((lotHalfZ - PadHalf) / TerminalStep));
                }
                else
                {
                    x = near;
                    bottom = townStart - GondolaBaseGap;
                    bottomSteps = 3;
                }

                // A gondola must reach its town: a lodge on the near side is not clipped round, it moves the line
                int lineSide = x >= RunLayout.BaseX(track) ? 1 : -1;
                double[] lengths = cycle == 0 ? FirstLengths : LaterLengths;
                for (int i = 0; i < lengths.Length; i++)
                {
                    double top = bottom - lengths[i];
                    if (Math.Abs(x - RunLayout.BaseX(track)) < 60 && LodgeOnSide(seed, s, track, lineSide, top, bottom)) continue;

                    LiftLine line = Seat(seed, s, LiftKind.Gondola, track, cycle, cell, lineSide, x, top, bottom, bottomSteps, inLot);
                    if (line == null) continue;
                    if (best == null || line.Length > best.Length * LongerBy) best = line;
                    break;
                }
            }
            return best;
        }

        private static bool LodgeOnSide(int seed, TerrainFeatureSettings s, int track, int side, double top, double bottom)
        {
            int c0 = (int)Math.Floor((top - 60) / StructureLayout.LodgeCellLength);
            int c1 = (int)Math.Floor((bottom + 60) / StructureLayout.LodgeCellLength);
            for (int c = c0; c <= c1; c++)
            {
                if (StructureLayout.TryGetLodge(seed, s, track, c, out Structure lodge) && lodge.Side == side
                    && lodge.Z + StructureLayout.LodgeHalfAlong + LodgeKeep > top && lodge.Z - StructureLayout.LodgeHalfAlong - LodgeKeep < bottom)
                {
                    return true;
                }
            }
            return false;
        }

        #endregion

        #region Seating

        // Terminals, towers and kickers on clear ground between from and to (the line's ends), or
        // null when the line does not fit there. lotBottom: the bottom terminal stands in a town's
        // station lot, which the town keeps clear for it.
        private static LiftLine Seat(int seed, TerrainFeatureSettings s, LiftKind kind, int track, int key, int cell,
            int side, double x, double from, double to, int bottomSteps, bool lotBottom)
        {
            bool chair = kind == LiftKind.Chairlift;
            double minLength = chair ? MinChairLength : MinGondolaLength;
            double minSpan = chair ? MinChairSpan : MinGondolaSpan;
            double maxSpan = chair ? MaxChairSpan : MaxGondolaSpan;
            double spacing = chair ? ChairSpacing : GondolaSpacing;
            double jitter = chair ? ChairJitter : GondolaJitter;
            if (to - from < minLength) return null;

            // Terminals: the first clear pad inward from each end
            double top = double.NaN, bottom = double.NaN;
            for (int k = 0; k < TerminalSteps && double.IsNaN(top); k++)
            {
                double z = from + TerminalStep * k;
                if (SpotClear(seed, s, !chair, x, z, PadCheck)) top = z;
            }
            for (int k = 0; k < bottomSteps && double.IsNaN(bottom); k++)
            {
                double z = to - TerminalStep * k;
                if (SpotClear(seed, s, !chair && !lotBottom, x, z, PadCheck)) bottom = z;
            }
            if (double.IsNaN(top) || double.IsNaN(bottom) || bottom - top < minLength) return null;

            // Towers: evenly spread with a little jitter, each moved along the line to clear
            // ground or left out
            double length = bottom - top;
            int n = Math.Max(2, (int)Math.Round(length / spacing));
            var supports = new List<double>(n + 1) { top };
            for (int i = 1; i < n; i++)
            {
                double nominal = top + length * i / n
                    + jitter * (2 * TerrainFeatures.U01(seed, track * 64 + i, cell, SaltTowerJitter) - 1);
                double previous = supports[supports.Count - 1];
                for (int j = 0; j < TowerShifts.Length; j++)
                {
                    double z = nominal + TowerShifts[j];
                    if (z - previous < minSpan || bottom - z < minSpan) continue;
                    if (SpotClear(seed, s, !chair, x, z, TowerCheck))
                    {
                        supports.Add(z);
                        break;
                    }
                }
            }
            supports.Add(bottom);
            if (!SpansFit(seed, s, x, chair ? ChairGauge : GondolaGauge, supports, minSpan, maxSpan))
            {
                // A gondola that cannot reach its town is none; a chairlift is as long as it can be
                if (!chair) return null;
                supports = LongestStretch(seed, s, x, supports);
                if (supports == null || supports[supports.Count - 1] - supports[0] < minLength) return null;
            }

            double[] supportZ = supports.ToArray();
            double phase = TerrainFeatures.U01(seed, track, cell, SaltCarrierPhase);
            int look = Math.Min(3, (int)(TerrainFeatures.U01(seed, track, cell, SaltLook) * 4));
            var probe = new LiftLine(kind, track, key, side, x, supportZ, Array.Empty<int>(), phase, look);

            // Kickers: span 0 (the station ramp), then every KickerEvery-th span at KickerChance,
            // each only on a clear footprint under the up cable
            var kickers = new List<int>(MaxKickers);
            double half = probe.KickerBodyHalf + KickerMargin;
            for (int j = 0; j <= probe.Spans - 2 && kickers.Count < MaxKickers; j += KickerEvery)
            {
                if (j > 0 && TerrainFeatures.U01(seed, track * 64 + j, cell, SaltKicker) >= KickerChance) continue;
                double lip = probe.KickerLipZ(j);
                bool clear = true;
                for (double z = lip - probe.KickerZLip - KickerRunUp; z <= lip + KickerLandKeep && clear; z += 4)
                {
                    for (int k = -1; k <= 1 && clear; k++)
                    {
                        double kx = probe.KickerX + k * half;
                        if (!Clear(seed, s, !chair, kx, z) || SlalomLayout.BlocksPark(seed, s, kx, z)) clear = false;
                    }
                }
                if (clear) kickers.Add(j);
            }

            return new LiftLine(kind, track, key, side, x, supportZ, kickers.ToArray(), phase, look);
        }

        private static bool SpansFit(int seed, TerrainFeatureSettings s, double x, double gauge, List<double> supports, double minSpan, double maxSpan)
        {
            for (int i = 1; i < supports.Count; i++)
            {
                double span = supports[i] - supports[i - 1];
                if (span > maxSpan || span < minSpan || OverCabin(seed, s, x, gauge, supports[i - 1], supports[i])) return false;
            }
            return true;
        }

        // Would the cables between two supports pass over a snowed-in cabin? Its roof is there to be jumped off, and a
        // chair hangs about as low as it stands high
        private static bool OverCabin(int seed, TerrainFeatureSettings s, double x, double gauge, double from, double to)
        {
            const double Room = 2;
            double half = gauge + StructureLayout.CabinRoofHalfWidth + Room, roof = StructureLayout.CabinZLip + StructureLayout.CabinEave;
            _under.Clear();
            StructureLayout.StructuresInRect(seed, s, x - half, from - roof, x + half, to, _under);
            for (int i = 0; i < _under.Count; i++) if (_under[i].Kind == StructureKind.Cabin) return true;
            return false;
        }

        private static readonly List<Structure> _under = new List<Structure>();     // under Gate

        // The longest part of a chairlift with no span too long or over a cabin, both of its ends with room for a station; null for none
        private static List<double> LongestStretch(int seed, TerrainFeatureSettings s, double x, List<double> supports)
        {
            int bestFrom = 0, bestTo = 0;
            for (int from = 0; from < supports.Count - 1; from++)
            {
                int reach = from;
                while (reach + 1 < supports.Count && supports[reach + 1] - supports[reach] <= MaxChairSpan
                    && supports[reach + 1] - supports[reach] >= MinChairSpan
                    && !OverCabin(seed, s, x, ChairGauge, supports[reach], supports[reach + 1])) reach++;
                if (supports[reach] - supports[from] <= supports[bestTo] - supports[bestFrom]
                    || !SpotClear(seed, s, false, x, supports[from], PadCheck)) continue;
                while (reach > from && !SpotClear(seed, s, false, x, supports[reach], PadCheck)) reach--;
                if (supports[reach] - supports[from] <= supports[bestTo] - supports[bestFrom]) continue;
                bestFrom = from;
                bestTo = reach;
            }
            return bestTo > bestFrom ? supports.GetRange(bestFrom, bestTo - bestFrom + 1) : null;
        }

        private static bool SpotClear(int seed, TerrainFeatureSettings s, bool keepOutOfTown, double x, double z, double r)
        {
            for (int i = -1; i <= 1; i++)
            {
                for (int j = -1; j <= 1; j++)
                {
                    if (!Clear(seed, s, keepOutOfTown, x + i * r, z + j * r)) return false;
                }
            }
            return true;
        }

        private static bool Clear(int seed, TerrainFeatureSettings s, bool keepOutOfTown, double x, double z)
        {
            if (TerrainFeatures.IsReservedByTerrain(seed, s, x, z) || StructureLayout.IsReserved(seed, s, x, z)
                || SectionLayouts.IsReserved(seed, s, x, z)) return false;
            return !keepOutOfTown || !TownLayout.IsReserved(seed, s, x, z);
        }

        #endregion

        #region Memo

        private static long Key(int tag, int track, int cell)
        {
            return ((long)track << 32) | (uint)((cell & 0x0FFFFFFF) | (tag << 28));
        }

        private static Dictionary<long, LiftLine> MemoFor(Fingerprint key)
        {
            if (Memos.TryGetValue(key, out Dictionary<long, LiftLine> memo))
            {
                if (memo.Count > MemoLimit) memo.Clear();
                return memo;
            }

            // Two seeds or settings at once at most (a run and a test, a menu and a run)
            if (MemoOrder.Count >= 2)
            {
                Memos.Remove(MemoOrder[0]);
                MemoOrder.RemoveAt(0);
            }
            memo = new Dictionary<long, LiftLine>();
            Memos[key] = memo;
            MemoOrder.Add(key);
            return memo;
        }

        // Everything a line depends on: the seed, every switch and every chance
        private struct Fingerprint : IEquatable<Fingerprint>
        {
            public int Seed;
            public int Flags;
            public int ChuteLaneChance, DropChanceForest, DropChanceExtreme, CliffChanceForest,
                       CliffChanceExtreme, ParkLineChance, CabinChance, LodgeChance;

            public static Fingerprint Of(int seed, TerrainFeatureSettings s)
            {
                Fingerprint f;
                f.Seed = seed;
                f.Flags = (s.Enabled ? 1 : 0) | (s.Rollers ? 2 : 0) | (s.Chutes ? 4 : 0) | (s.Drops ? 8 : 0)
                    | (s.ParkLines ? 16 : 0) | (s.Cliffs ? 32 : 0) | (s.Runs ? 64 : 0) | (s.Glacier ? 128 : 0)
                    | (s.Structures ? 256 : 0) | (s.Relief ? 512 : 0) | (s.Sections ? 1024 : 0) | (s.RollerGrowth ? 2048 : 0)
                    | (s.Lifts ? 4096 : 0) | (s.Slalom ? 8192 : 0) | (s.BigRides ? 16384 : 0) | (s.SnowTunnels ? 32768 : 0)
                    | (s.Hills ? 65536 : 0);
                f.ChuteLaneChance = BitConverter.SingleToInt32Bits(s.ChuteLaneChance);
                f.DropChanceForest = BitConverter.SingleToInt32Bits(s.DropChanceForest);
                f.DropChanceExtreme = BitConverter.SingleToInt32Bits(s.DropChanceExtreme);
                f.CliffChanceForest = BitConverter.SingleToInt32Bits(s.CliffChanceForest);
                f.CliffChanceExtreme = BitConverter.SingleToInt32Bits(s.CliffChanceExtreme);
                f.ParkLineChance = BitConverter.SingleToInt32Bits(s.ParkLineChance);
                f.CabinChance = BitConverter.SingleToInt32Bits(s.CabinChance);
                f.LodgeChance = BitConverter.SingleToInt32Bits(s.LodgeChance);
                return f;
            }

            public bool Equals(Fingerprint o)
            {
                return Seed == o.Seed && Flags == o.Flags && ChuteLaneChance == o.ChuteLaneChance
                    && DropChanceForest == o.DropChanceForest && DropChanceExtreme == o.DropChanceExtreme
                    && CliffChanceForest == o.CliffChanceForest && CliffChanceExtreme == o.CliffChanceExtreme
                    && ParkLineChance == o.ParkLineChance && CabinChance == o.CabinChance && LodgeChance == o.LodgeChance;
            }

            public override bool Equals(object obj) => obj is Fingerprint o && Equals(o);

            public override int GetHashCode()
            {
                unchecked
                {
                    int h = Seed;
                    h = h * 397 ^ Flags;
                    h = h * 397 ^ ChuteLaneChance;
                    h = h * 397 ^ DropChanceForest;
                    h = h * 397 ^ DropChanceExtreme;
                    h = h * 397 ^ CliffChanceForest;
                    h = h * 397 ^ CliffChanceExtreme;
                    h = h * 397 ^ ParkLineChance;
                    h = h * 397 ^ CabinChance;
                    h = h * 397 ^ LodgeChance;
                    return h;
                }
            }
        }

        #endregion
    }
}
