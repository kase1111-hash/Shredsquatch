using System;
using System.Collections.Generic;
using Shredsquatch.Npc;

namespace Shredsquatch.Terrain
{
    /// <summary>
    /// One ski jump and where its parts lie, all in course metres. z runs down the hill; a place beside its line is u,
    /// the metres to +x of X.
    /// </summary>
    public struct SkiJumpPlace
    {
        /// <summary>The lap of the high country, and the 512 m lane (the lodge's) it is in.</summary>
        public int Cycle, Lane;

        /// <summary>Course x of the middle of the whole jump.</summary>
        public double X;

        /// <summary>The edge of the table: every distance is measured from here.</summary>
        public double LipZ;

        /// <summary>The start gate, where the tracks begin, and where the table leaves the snow.</summary>
        public double GateZ, TableZ;

        /// <summary>Where the landing hill turns steep, and where its bend has run out.</summary>
        public double HillZ, HillEndZ;

        /// <summary>The red line: SkiJumpLayout.KPoint metres from the edge.</summary>
        public double KPointZ;

        /// <summary>The board over the outrun, and the outrun's end, which is the section's.</summary>
        public double BoardZ, OutrunEndZ;

        /// <summary>The side the judges look from (-1 or 1). The start tower and the crowd are on the other.</summary>
        public int JudgeSide;

        /// <summary>Half the width of the table (m): a take-off counts from there.</summary>
        public double TableHalf => SkiJumpLayout.TableHalf;

        /// <summary>Metres from the edge of the table at a course z, and from the jump's middle line at a course x.</summary>
        public double Metres(double z) => z - LipZ;
        public double Across(double x) => x - X;
    }

    /// <summary>
    /// The ski jumps of the cliff section: in every 512 m lane (CourseMap.LodgeLane) the jump lane of the last lip that
    /// lies nearest its middle is one. The mountain gives the in-run (the approach to that lip, straight and steep) and the knoll
    /// (the landing under it); below that the snow is cut down to a landing hill of 31 degrees, a bend and a long
    /// outrun (Cut, which CliffTerraces takes where it lies lower than its own snow). A cut never makes a wall where there was
    /// none: the bowl it leaves is a stadium. SkiJumpSite says what is built and painted there.
    ///
    /// Pure functions of the seed, the cycle and the place. CliffTerraces asks this for the cut, so nothing here may ask it for a
    /// height: only for its ways and the plane of Drop. Nor may anything here ask TerrainFeatures.IsReserved or BlocksPark, which ask this.
    /// </summary>
    public static class SkiJumpLayout
    {
        /// <summary>The jumps stand this far apart across the mountain (m).</summary>
        public const double LanePitch = CourseMap.LodgeLanePitch;

        /// <summary>Of the four lips the last: only from there is the hill long enough.</summary>
        public const int Row = CliffTerraces.Rows - 1;

        /// <summary>The red line on the hill, and the green one a very good jump reaches (m from the edge).</summary>
        public const double KPoint = 120, HillSize = 160;

        // ---- The table --------------------------------------------------------------------------

        /// <summary>The table: half its width, its length on the snow, and the straight end of it that is painted (m).</summary>
        public const double TableHalf = 6, TableLength = 12, TableStraight = 4.5;

        /// <summary>The fall a metre of the straight end: nearly level, as the real ones are.</summary>
        public const double TableGrade = 0.105;

        // ---- The tracks: ice, and faster than any snow --------------------------------------------

        /// <summary>The tracks bring a board up to this speed (m/s; 118 km/h), and so many m/s a second faster than the snow would.</summary>
        public const double TracksSpeed = 118 / 3.6, TracksPull = 9;

        /// <summary>A board this near their middle is in them (m).</summary>
        public const double TracksReach = 2.5;

        /// <summary>True in the tracks, from the start gate to the edge.</summary>
        public static bool InTracks(in SkiJumpPlace place, double x, double z)
            => z >= place.GateZ && z < place.LipZ && Math.Abs(place.Across(x)) <= TracksReach;

        /// <summary>What the tracks add to a board's speed (m/s) in dt seconds, from the start gate to the edge: nothing beside them, nor above their speed.</summary>
        public static double TracksPush(in SkiJumpPlace place, double x, double z, double speed, double dt)
        {
            if (!InTracks(in place, x, z) || !(speed < TracksSpeed) || !(dt > 0)) return 0;
            return Math.Min(TracksSpeed - speed, TracksPull * dt);
        }

        // ---- The hill: metres below the row's own line (RowV), whatever the lip's own jog ----------

        private const double Knoll = 60, KnollEase = 16, Bend = 60;
        public const double HillGrade = 0.60, OutrunGrade = CliffTerraces.LandingGrade;

        /// <summary>The hill is level across to here (m from the middle), and rises to either side from there on, a bank a board rides.</summary>
        public const double Floor = 20, BankGrade = 0.60;

        /// <summary>Nothing of the cut lies further than this from the middle (m).</summary>
        public const double Reach = 56;

        private const double GateBefore = 106;      // the start gate stands this far above the edge...
        private const double GateFrom = 808;        // ...but not higher in the section: the landings under the lip above end there
        private const double BoardAt = 262;         // below the row's line, past anybody's flight
        private const double InRunHalf = 26;        // kept free of scattered things, the start tower in it

        // How long the hill keeps its full grade: whatever brings it down to the plane at the section's end
        private static readonly double Straight = StraightLength();

        private static double StraightLength()
        {
            double foot = CliffTerraces.RowV(Row) + CliffTerraces.Cell, end = CourseMap.CliffsLength - CliffTerraces.RowV(Row);
            double fall = CliffTerraces.Fall(CourseMap.CliffsLength) - CliffTerraces.Fall(foot) - CliffTerraces.FootBelow;
            double without = CliffTerraces.LandingGrade * (Knoll - CliffTerraces.Cell) + 0.5 * (CliffTerraces.LandingGrade + HillGrade) * KnollEase
                + 0.5 * (HillGrade + OutrunGrade) * Bend + OutrunGrade * (end - Knoll - KnollEase - Bend);
            return (fall - without) / (HillGrade - OutrunGrade);
        }

        // The jumps asked for last, one to a slot
        private sealed class Known
        {
            public int Seed;
            public SkiJumpPlace Place;
        }

        private const int Slots = 32;
        private static readonly Known[] Remembered = new Known[Slots];

        private static bool Enabled(TerrainFeatureSettings s) => s != null && s.Enabled && s.Sections;

        /// <summary>The lane a course x belongs to.</summary>
        public static int LaneOf(double x) => (int)Math.Round(CourseMap.LodgeLane(x) / LanePitch);

        /// <summary>The jump of a lane.</summary>
        public static SkiJumpPlace At(int seed, int cycle, int lane)
        {
            int slot = (lane + cycle * 7) & (Slots - 1);
            Known known = Remembered[slot];
            if (known != null && known.Seed == seed && known.Place.Cycle == cycle && known.Place.Lane == lane) return known.Place;

            known = new Known { Seed = seed, Place = Work(seed, cycle, lane) };
            Remembered[slot] = known;
            return known.Place;
        }

        private static SkiJumpPlace Work(int seed, int cycle, int lane)
        {
            CliffWay way = WayOf(seed, cycle, lane);
            double start = CourseMap.SectionStart(CourseSection.Cliffs, cycle), row = start + CliffTerraces.RowV(Row);
            double left = way.X - CliffTerraces.Way(seed, cycle, Row, way.Index - 1).X, right = CliffTerraces.Way(seed, cycle, Row, way.Index + 1).X - way.X;
            return new SkiJumpPlace
            {
                Cycle = cycle, Lane = lane, X = way.X, LipZ = way.LipZ,
                GateZ = Math.Max(way.LipZ - GateBefore, start + GateFrom), TableZ = way.LipZ - TableLength,
                HillZ = row + Knoll, HillEndZ = row + Knoll + KnollEase + Straight + Bend, KPointZ = way.LipZ + KPoint,
                BoardZ = row + BoardAt, OutrunEndZ = start + CourseMap.CliffsLength,
                // Where the channel beside it is further off
                JudgeSide = left > right ? -1 : 1
            };
        }

        private static CliffWay WayOf(int seed, int cycle, int lane)
        {
            // Jump lanes are the odd ways, about 120 m apart
            double middle = lane * LanePitch;
            int before = CliffTerraces.WayBefore(seed, cycle, Row, middle);
            CliffWay best = default;
            double nearest = double.MaxValue;
            for (int i = before - 2; i <= before + 3; i++)
            {
                if ((i & 1) == 0) continue;
                CliffWay way = CliffTerraces.Way(seed, cycle, Row, i);
                double off = Math.Abs(way.X - middle);
                if (off >= nearest) continue;
                nearest = off;
                best = way;
            }
            return best;
        }

        /// <summary>
        /// The ski jump of the lane a course place is in. True anywhere in the cliff section, false outside it and when the settings are
        /// missing or switch the course's sections off.
        /// </summary>
        public static bool TryNear(int seed, TerrainFeatureSettings s, double x, double z, out SkiJumpPlace place)
        {
            place = default;
            if (!Enabled(s) || !(z >= CourseMap.HighCountryZ) || CourseMap.SectionAt(z) != CourseSection.Cliffs) return false;
            place = At(seed, CourseMap.CycleOf(z), LaneOf(x));
            return true;
        }

        /// <summary>True when a way down is a ski jump: its lane has no fence and its table stands on the edge.</summary>
        public static bool Is(int seed, in CliffWay way)
        {
            if (way.Kind != CliffWayKind.Jump || way.Row != Row) return false;
            return Math.Abs(At(seed, way.Cycle, LaneOf(way.X)).X - way.X) < 1;
        }

        /// <summary>
        /// Adds the jumps any part of which may stand in the course rectangle to output (not cleared first).
        /// </summary>
        public static void JumpsInRect(int seed, TerrainFeatureSettings s, double minX, double minZ, double maxX, double maxZ, List<SkiJumpPlace> output)
        {
            if (output == null || !Enabled(s) || !(maxX > minX) || !(maxZ > minZ) || maxZ <= CourseMap.HighCountryZ) return;
            int last = CourseMap.CycleOf(maxZ);
            for (int cycle = CourseMap.CycleOf(Math.Max(minZ, CourseMap.HighCountryZ)); cycle <= last; cycle++)
            {
                double start = CourseMap.SectionStart(CourseSection.Cliffs, cycle);
                if (start + CourseMap.CliffsLength <= minZ || start + GateFrom - FunnelLength - 4 >= maxZ) continue;
                int to = LaneOf(maxX + Reach);
                for (int lane = LaneOf(minX - Reach); lane <= to; lane++)
                {
                    SkiJumpPlace place = At(seed, cycle, lane);
                    if (place.X + Reach >= minX && place.X - Reach < maxX) output.Add(place);
                }
            }
        }

        /// <summary>The marks on the snow that gather riders to the gate begin this far above it (m).</summary>
        public const double FunnelLength = 40;

        // ---- The snow ------------------------------------------------------------------------------

        /// <summary>
        /// For CliffTerraces: the middle of the ski jump whose bowl a course x of a cycle may lie in, and false where it lies in none.
        /// </summary>
        public static bool TryBowl(int seed, int cycle, double x, out double across)
        {
            across = Math.Abs(x - At(seed, cycle, LaneOf(x)).X);
            return across < Reach;
        }

        /// <summary>The first v the cut reaches: above it the snow is the terraces' own.</summary>
        public const double CutFrom = CliffTerraces.FirstRow + (CliffTerraces.Rows - 1) * CliffTerraces.RowSpacing + Knoll;

        /// <summary>The bowl's height over the section's start at v, across metres from the jump's middle: the snow lies there or lower.</summary>
        public static double Cut(double v, double across)
        {
            double o = v - CliffTerraces.RowV(Row);
            double y = -CliffTerraces.Fall(CliffTerraces.RowV(Row) + CliffTerraces.Cell) - CliffTerraces.FootBelow - HillFall(o);
            return across > Floor ? y + BankGrade * (across - Floor) : y;
        }

        /// <summary>
        /// The snow at v where the terraces have it at under: cut down to the bowl, with a rounded rim where the two meet, so that it reads as
        /// shovelled snow and not as two planes in a sawtooth. The rounding dies away at the bowl's head, its foot and its reach.
        /// </summary>
        public static double Snow(double v, double across, double under)
        {
            double cut = Cut(v, across), snow = Math.Min(under, cut), apart = Math.Abs(under - cut);
            if (apart >= Rim) return snow;
            double share = TerrainFeatures.Smooth(CutFrom, CutFrom + 24, v) * (1 - TerrainFeatures.Smooth(CourseMap.CliffsLength - 50, CourseMap.CliffsLength - 4, v))
                * (1 - TerrainFeatures.Smooth(Reach - 14, Reach - 2, across));
            double near = 1 - apart / Rim;
            return snow - 0.25 * Rim * near * near * share;
        }

        // How near to each other (m) the bowl and the snow round it are blended
        private const double Rim = 4;

        // What the hill's middle has fallen since the foot of the lip, o metres below the row's line
        private static double HillFall(double o)
        {
            double fall = CliffTerraces.LandingGrade * (Math.Min(o, Knoll) - CliffTerraces.Cell);
            if (o <= Knoll) return fall;
            o -= Knoll;
            double part = Math.Min(o, KnollEase);
            fall += CliffTerraces.LandingGrade * part + (HillGrade - CliffTerraces.LandingGrade) * part * part / (2 * KnollEase);
            if (o <= KnollEase) return fall;
            o -= KnollEase;
            fall += HillGrade * Math.Min(o, Straight);
            if (o <= Straight) return fall;
            o -= Straight;
            part = Math.Min(o, Bend);
            fall += HillGrade * part - (HillGrade - OutrunGrade) * part * part / (2 * Bend);
            return o <= Bend ? fall : fall + OutrunGrade * (o - Bend);
        }

        /// <summary>
        /// How packed the snow is (0 to 1) at a course place in the cliff section: a groomer has been down the in-run and all over the hill
        /// and its banks, so that no earth shows on them however steep they are (GroundTint).
        /// </summary>
        public static double Packed(int seed, double x, double z)
        {
            if (!(z >= CourseMap.HighCountryZ)) return 0;
            int cycle = CourseMap.CycleOf(z);
            double v = z - CourseMap.SectionStart(CourseSection.Cliffs, cycle);
            if (v < GateFrom - FunnelLength || v > CourseMap.CliffsLength) return 0;
            SkiJumpPlace place = At(seed, cycle, LaneOf(x));
            double across = Math.Abs(x - place.X), half = z < place.LipZ ? TableHalf + 2 : Reach - 8;
            if (z < place.LipZ) return z < place.GateZ - 8 ? 0 : 1 - TerrainFeatures.Smooth(half, half + 4, across);
            return TerrainFeatures.Smooth(place.LipZ + 14, place.LipZ + 30, z) * (1 - TerrainFeatures.Smooth(half, half + 8, across));
        }

        // ---- What the rest of the mountain asks ---------------------------------------------------

        /// <summary>
        /// True where nothing scattered may stand: the in-run from its gate down, and the whole bowl to the section's end. room widens it (m).
        /// Part of CliffSectionLayout.IsReserved and BlocksPark, which have looked at the section already.
        /// </summary>
        public static bool Reserves(int seed, int cycle, double x, double v, double room)
        {
            if (v < GateFrom - FunnelLength - room) return false;
            SkiJumpPlace place = At(seed, cycle, LaneOf(x));
            double start = CourseMap.SectionStart(CourseSection.Cliffs, cycle), across = Math.Abs(x - place.X);
            if (v < CliffTerraces.RowV(Row)) return across < InRunHalf + room && start + v > place.GateZ - FunnelLength - room;
            return across < Reach + room;
        }

        /// <summary>
        /// True where the trees, boulders and cabins of the fields under a lip have to go: on the hill the snow is cut away under them, and
        /// nobody shall come down in a wood beside the landing; above the gate (the fields of the lip before) riders gather for the in-run.
        /// inside: only this much (m) within the edge, for who asks about a place that a thing beyond it may reach over.
        /// </summary>
        public static bool Clears(int seed, int cycle, int row, double x, double v, double inside = 0)
        {
            if (row < Row - 1) return false;
            SkiJumpPlace place = At(seed, cycle, LaneOf(x));
            double across = Math.Abs(x - place.X) + inside;
            if (row == Row) return across < ClearHalf;
            return across < GatherHalf && CourseMap.SectionStart(CourseSection.Cliffs, cycle) + v > place.GateZ - FunnelLength - 8 + inside;
        }

        /// <summary>The fields' things keep this far from the middle (m): on the hill, and above the gate.</summary>
        public const double ClearHalf = 52, GatherHalf = 27;

        /// <summary>True on the table, and within room of anything solid that is built at a jump.</summary>
        public static bool Blocks(int seed, int cycle, double x, double z, double room)
        {
            SkiJumpPlace place = At(seed, cycle, LaneOf(x));
            if (z < place.GateZ - 8 - room || Math.Abs(x - place.X) > Reach) return false;
            return SkiJumpSite.Blocks(in place, x, z, room);
        }

        /// <summary>
        /// The crowd at the jumps in the rectangle, added to output, fewer when light. PeopleDirector asks this near the cliffs and gives the nearest a body.
        /// </summary>
        public static void PeopleInRect(int seed, TerrainFeatureSettings s, double minX, double minZ, double maxX, double maxZ, bool light, List<PersonSpot> output)
        {
            if (output == null || !Enabled(s) || maxZ <= CourseMap.HighCountryZ) return;
            int cycle = CourseMap.CycleOf(maxZ);
            double lip = CourseMap.SectionStart(CourseSection.Cliffs, cycle) + CliffTerraces.RowV(Row);
            if (maxZ < lip || minZ > lip + CourseMap.CliffsLength - CliffTerraces.RowV(Row)) return;
            int to = LaneOf(maxX + Reach);
            for (int lane = LaneOf(minX - Reach); lane <= to; lane++)
            {
                SkiJumpPlace place = At(seed, cycle, lane);
                for (int i = 0; i < SkiJumpSite.CrowdCount; i++)
                {
                    if (light && (i & 1) != 0) continue;
                    PersonSpot spot = SkiJumpSite.Spectator(seed, in place, i);
                    if (spot.X >= minX && spot.X < maxX && spot.Z >= minZ && spot.Z < maxZ) output.Add(spot);
                }
            }
        }
    }
}
