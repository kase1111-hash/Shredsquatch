using System;
using System.Collections.Generic;
using Shredsquatch.Lifts;
using Shredsquatch.Props;
using Shredsquatch.Terrain;
using Shredsquatch.Tricks;

namespace Shredsquatch.Modes
{
    /// <summary>
    /// What a dogsled must not run into on one stretch of the course: every layout of the high country asked at once, in course metres. Each section
    /// answers for its own ground: rock, trunks, houses, walls and posts, thin ice and open water, crevasses, the lanes cars drive in, and the ramps
    /// that would throw a sled in the air. What is strewn over the open snow is looked up once for the whole stretch (Gather).
    ///
    /// Only what DogRaceLine works its way out with: it allocates, and is asked thousands of times while a way is found and never afterwards. Engine-free.
    /// </summary>
    public sealed class DogRaceGround
    {
        /// <summary>The races' shoulder beside the ice river: from here to here off the river's middle there is nothing but snow (m).</summary>
        public const double ShoulderFrom = 44, ShoulderTo = 57;

        /// <summary>The river's first metres and its last ones are open right across (m into the section).</summary>
        public const double RiverOpenTo = 56, RiverOpenFrom = 2180;

        /// <summary>The poles of the river's two outer boards: metres into the section, off the river's middle, and how thick they are (IceRiverArt's).</summary>
        public const double SignPoleV = 44.2, SignPoleIn = 32.2, SignPoleOut = 51.8, SignPole = 0.2;

        // How far from the lane's middle anything is looked up (m)
        private const double Look = 200;

        // A lift's tower, its terminals' half length and half width with the ramps beside them (m)
        private const double Tower = 1.0, TerminalLong = 9, TerminalWide = 6;

        private struct Thing
        {
            public double X, Z, Reach;
        }

        private readonly int _seed;
        private readonly TerrainFeatureSettings _s;
        private readonly double _middle;
        private readonly List<Thing> _things = new List<Thing>();
        private readonly List<LiftLine> _lifts = new List<LiftLine>(), _lines = new List<LiftLine>();
        private readonly List<PropPlan> _props = new List<PropPlan>();
        private readonly List<GroundItemsLayout.Item> _items = new List<GroundItemsLayout.Item>();
        private readonly List<ForestLayout.Tree> _wood = new List<ForestLayout.Tree>();
        private readonly List<TreeLineTree> _trees = new List<TreeLineTree>();
        private readonly List<BoulderRock> _rocks = new List<BoulderRock>();
        private readonly List<LightShowSolid> _lights = new List<LightShowSolid>();
        private double _lightsFrom = double.NaN, _lightsX;

        /// <param name="middle">The course x of the middle of the 512 m lane the race is in.</param>
        public DogRaceGround(int seed, TerrainFeatureSettings s, double middle)
        {
            _seed = seed;
            _s = s;
            _middle = middle;
        }

        #region What is strewn about

        /// <summary>The snow is looked over in strips this deep, the chunks' own (m), and which of them a course z is in.</summary>
        public const double Strip = 256;

        public static int StripOf(double z) => (int)Math.Floor(z / Strip + 0.5);

        /// <summary>Looks up the props, the trees, the rocks and the lifts of one strip, to be called for one after another down the hill. Whatever lies further up than so many of them is forgotten.</summary>
        public void Gather(int strip, int keep = 8)
        {
            double fromZ = (strip - 0.5) * Strip, toZ = fromZ + Strip, minX = _middle - Look, maxX = _middle + Look;
            double gone = toZ - (double)keep * Strip;
            int old = 0;
            while (old < _things.Count && _things[old].Z < gone) old++;
            _things.RemoveRange(0, old);
            _lifts.RemoveAll(lift => lift.BottomZ < gone);
            int first = _things.Count;
            _lines.Clear();
            LiftLayout.LinesInRect(_seed, _s, minX, fromZ, maxX, toZ, _lines);
            foreach (LiftLine line in _lines) if (!_lifts.Exists(known => known.X == line.X && known.TopZ == line.TopZ)) _lifts.Add(line);

            // How thick the trees stand is the generator's to say, not a layout's: whatever would stand there in the open, in between or in a wood counts
            _props.Clear();
            foreach (double cover in Covers) PropLayout.Plan(_seed, _s, minX, fromZ, maxX, toZ, (x, z) => cover, null, _props);
            foreach (PropPlan prop in _props)
            {
                // A sign turns on its post and a balloon bobs away: only these stay where they are
                if (prop.Kind == PropKind.ChristmasTree || prop.Kind == PropKind.Snowman) Add(prop.X, prop.Z, prop.Kind == PropKind.Snowman ? 0.8 : 0.6);
            }

            _items.Clear();
            for (int i = (int)Math.Floor(minX / Strip + 0.5); i <= (int)Math.Floor(maxX / Strip + 0.5); i++)
            {
                GroundItemsLayout.Plan(_seed, _s, i, strip, (float)Strip, (x, z) => 0, null, _items);
            }
            foreach (GroundItemsLayout.Item item in _items) Add(item.X, item.Z, Math.Sqrt(item.HalfLength * item.HalfLength + item.HalfWidth * item.HalfWidth));

            _wood.Clear();
            ForestLayout.Plan(_seed, _s, minX, fromZ, maxX, toZ, (x, z) => 1, null, _wood);
            foreach (ForestLayout.Tree tree in _wood) Add(tree.X, tree.Z, 0.5);
            GatherRails(minX, fromZ, maxX, toZ);
            _things.Sort(first, _things.Count - first, ByZ);

            _trees.RemoveRange(0, FirstBelow(_trees, gone));
            int trunk = _trees.Count;
            CourseMap.TreesInRect(_seed, minX, fromZ, maxX, toZ, _trees);
            _trees.Sort(trunk, _trees.Count - trunk, Down);
        }

        // The long rails down the open snow are walls to a sled: rows of fallen trees between the trunks, fences, fins and ropes over the ice. Each
        // is taken as a row of posts, close enough that nothing gets between them, with the ramp that leads up on to it
        private const double RailStep = 2, RailHalf = 0.9, RailRamp = 6;

        private void GatherRails(double minX, double fromZ, double maxX, double toZ)
        {
            _rails.Clear();
            RailLineLayout.LinesInRect(_seed, _s, minX, fromZ - RailLinePlan.MaxLength, maxX, toZ + RailRamp, _rails);
            foreach (RailLineSpec rail in _rails)
            {
                if (rail.High || rail.Tops != null) continue;
                for (int i = 0; i + 1 < rail.X.Length; i++)
                {
                    double ax = rail.X[i], az = rail.Z[i], bx = rail.X[i + 1] - ax, bz = rail.Z[i + 1] - az, length = Math.Sqrt(bx * bx + bz * bz);
                    if (!(length > 0.01)) continue;
                    for (double d = i == 0 ? -RailRamp : 0; ; d = Math.Min(length, d + RailStep))
                    {
                        double z = az + bz * d / length;
                        if (z >= fromZ && z < toZ && HasRails(CourseMap.SectionAt(z))) Add(ax + bx * d / length, z, RailHalf);
                        if (d >= length) break;
                    }
                }
            }
        }

        // The sections built from layouts of their own answer for their rails themselves
        private static bool HasRails(CourseSection section)
        {
            return section == CourseSection.TreeLine || section == CourseSection.Glacier || section == CourseSection.Moguls || section == CourseSection.Boulders;
        }

        private readonly List<RailLineSpec> _rails = new List<RailLineSpec>();

        private readonly List<(CourseSection section, int cycle, int lane)> _ramps = new List<(CourseSection, int, int)>();
        private double _rampsTo = double.NegativeInfinity;

        /// <summary>
        /// The ramps of a section are found a whole lane at a time, and that takes longest of all: they are asked for one lane at a call, ahead of the
        /// strip they stand in. True while there was one more to ask for.
        /// </summary>
        public bool LooksUp(int strip)
        {
            double toZ = (strip + 0.5) * Strip + 40;
            if (toZ > _rampsTo)
            {
                for (double z = toZ - Strip - 80; ; z = Math.Min(toZ, z + 80))
                {
                    CourseSpan span = CourseMap.SpanAt(z);
                    if (z >= CourseMap.HighCountryZ && span.Cycle >= 0 && JumpGapLips.Enabled(_s) && JumpGapLips.BuildsIn(span.Section) && _rampsOf != span.Start)
                    {
                        _rampsOf = span.Start;
                        JumpGapLips.LanesIn(_seed, span.Section, span.Cycle, _middle - Look - 40, _middle + Look + 40, out int first, out int last);
                        for (int lane = first; lane <= last; lane++) _ramps.Add((span.Section, span.Cycle, lane));
                    }
                    if (z >= toZ) break;
                }
                _rampsTo = toZ;
            }
            if (_ramps.Count == 0) return false;
            (CourseSection section, int cycle, int lane) next = _ramps[_ramps.Count - 1];
            _ramps.RemoveAt(_ramps.Count - 1);
            JumpGapLips.Of(_seed, _s, next.section, next.cycle, next.lane);
            return true;
        }

        private double _rampsOf = double.NaN;

        private static readonly double[] Covers = { 0.0, 0.5, 1.0 };
        private static readonly Comparer<Thing> ByZ = Comparer<Thing>.Create((a, b) => a.Z.CompareTo(b.Z));

        private void Add(double x, double z, double reach) => _things.Add(new Thing { X = x, Z = z, Reach = reach });

        // Nothing strewn reaches further than this from its middle (m)
        private const double MostReach = 12;

        private bool OnThing(double x, double z, double room)
        {
            int low = 0, high = _things.Count;
            while (low < high)
            {
                int mid = (low + high) / 2;
                if (_things[mid].Z < z - room - MostReach) low = mid + 1;
                else high = mid;
            }
            for (int i = low; i < _things.Count && _things[i].Z <= z + room + MostReach; i++)
            {
                double dx = _things[i].X - x, dz = _things[i].Z - z, r = _things[i].Reach + room;
                if (dx * dx + dz * dz < r * r) return true;
            }
            foreach (LiftLine lift in _lifts)
            {
                if (Math.Abs(x - lift.X) > 30 || z < lift.TopZ - 40 || z > lift.BottomZ + 40) continue;
                for (int i = 0; i < lift.SupportZ.Count; i++)
                {
                    bool end = i == 0 || i == lift.SupportZ.Count - 1;
                    double dx = Math.Max(0, Math.Abs(x - lift.X) - (end ? TerminalWide : Tower)), dz = Math.Max(0, Math.Abs(z - lift.SupportZ[i]) - (end ? TerminalLong : Tower));
                    if (dx * dx + dz * dz < room * room) return true;
                }

                // The snow ramps under the cable
                foreach (int span in lift.KickerSpans)
                {
                    double lip = lift.KickerLipZ(span);
                    if (z > lip - lift.KickerZLip - room && z < lip + room && Math.Abs(x - lift.KickerX) < lift.KickerBodyHalf + room) return true;
                }
            }
            return false;
        }

        #endregion

        /// <summary>True where a sled at (x, z) would have something it must not touch within room metres.</summary>
        public bool Blocked(double x, double z, double room)
        {
            if (z < CourseMap.HighCountryZ) return true;
            byte bare = room <= MostRoom ? BareAt(x, z) : Unbare;
            if (OnThing(x, z, room)) return true;
            if (bare == AllBare) return false;
            CourseSpan span = CourseMap.SpanAt(z);
            double v = z - span.Start;
            if ((bare & BareOfBuilt) == 0 && (CragLayout.BlocksWithGap(_seed, _s, x, z, room) || SnowBeltLayout.Blocks(_seed, _s, x, z, room)
                || OnRamp(x, z, room)))
            {
                return true;
            }
            if ((bare & BareOfSection) != 0) return (bare & Wooded) != 0 && OnTrunk(x, z, room + Trunk);
            switch (span.Section)
            {
                case CourseSection.IceRiver: return OnRiver(x, z, v, room);
                case CourseSection.Lake: return OnLake(x, z, room);
                case CourseSection.Couloir: return InCouloir(x, z, v, room);
                case CourseSection.TreeLine: return OnTrunk(x, z, room + Trunk) || AtTunnel(x, z, room);
                case CourseSection.Cliffs: return AtCliffs(x, v, z, room);
                case CourseSection.TrickPark: return Around(x, z, Math.Max(0, room - 1.5), InPark) || Around(x, z, room, OnCrest);
                case CourseSection.Lodge: return InLodge(x, span.Cycle, v, room);
                case CourseSection.Resort: return ResortLayout.BlocksStone(_seed, _s, x, z, room) || Around(x, z, room, InResort);
                case CourseSection.Town: return InTown(x, z, v, room);
                case CourseSection.Glacier: return GlacierLayout.NearCrevasse(_seed, _s, x, z, room) || AtTunnel(x, z, room);
                case CourseSection.LightShow: return AtLights(x, z, room);
                case CourseSection.Boulders: return AmongBoulders(x, z, v, room);
                default: return false;
            }
        }

        #region Bare snow

        // A way is found by looking at the same few metres of snow over and over. So the snow is told off in small squares, and one that has nothing near
        // it is not asked about again: nothing built (crags, belts, ramps), and nothing of its section's own
        private const double Square = 4;
        private const int Across = (int)(2 * Look / Square), Rows = 1024;

        // No question asks for more room than this of a bare square; from its middle it is told off with so much more that none in it can come out other (m)
        private const double MostRoom = 2.4, Round = 6;

        // Between the trees of the tree line there is always the question of the trunks yet
        private const byte Known = 1, BareOfBuilt = 2, BareOfSection = 4, Wooded = 8, AllBare = Known | BareOfBuilt | BareOfSection, Unbare = Known;
        private readonly byte[] _squares = new byte[Rows * Across];
        private readonly int[] _rowOf = new int[Rows];

        private byte BareAt(double x, double z)
        {
            int i = (int)Math.Floor((x - _middle + Look) / Square), row = (int)Math.Floor(z / Square);
            if (i < 0 || i >= Across) return Unbare;
            int at = row % Rows;
            if (_rowOf[at] != row)
            {
                _rowOf[at] = row;
                Array.Clear(_squares, at * Across, Across);
            }
            at = at * Across + i;
            if (_squares[at] == 0) _squares[at] = LookOver(_middle - Look + (i + 0.5) * Square, (row + 0.5) * Square);
            return _squares[at];
        }

        private byte LookOver(double x, double z)
        {
            // Where two sections meet every question is answered for itself
            CourseSpan span = CourseMap.SpanAt(z);
            if (CourseMap.SectionAt(z - Square) != span.Section || CourseMap.SectionAt(z + Square) != span.Section) return Unbare;
            byte bare = span.Section == CourseSection.TreeLine ? (byte)(Known | Wooded) : Known;
            if (!CragLayout.BlocksWithGap(_seed, _s, x, z, Round) && !SnowBeltLayout.Blocks(_seed, _s, x, z, Round)
                && !JumpGapLips.TryNear(_seed, _s, x, z, Round, Round, Round, out _) && !JumpGapLips.BlocksLanding(_seed, _s, x, z, Round))
            {
                bare |= BareOfBuilt;
            }
            if (IsBareOfSection(x, z, span)) bare |= BareOfSection;
            return bare;
        }

        private bool IsBareOfSection(double x, double z, CourseSpan span)
        {
            switch (span.Section)
            {
                case CourseSection.TreeLine: return !NearTunnel(x, z);
                case CourseSection.Glacier: return !NearTunnel(x, z) && !GlacierLayout.NearCrevasse(_seed, _s, x, z, Round);
                case CourseSection.Lodge: return !InLodge(x, span.Cycle, z - span.Start, Round);
                case CourseSection.LightShow: return !NearLights(x, z);
                case CourseSection.Couloir:
                    return CourseMap.TryGetGully(_seed, x, z, out CouloirGully gully) && x > gully.FloorLeftX + Round && x < gully.FloorRightX - Round
                        && !SnowTunnelThrough.TryNearest(_seed, x, z, 6 + Round, out _) && !OnCable(x, z, Round);
                case CourseSection.Moguls: return true;
                default: return false;
            }
        }

        private readonly List<SnowTunnel> _tunnels = new List<SnowTunnel>();

        private bool NearTunnel(double x, double z)
        {
            _tunnels.Clear();
            SnowTunnelLayout.InRect(_seed, _s, x - Round, z - Round - 4, x + Round, z + Round + 4, _tunnels);
            return _tunnels.Count > 0;
        }

        private readonly List<LightShowItem> _lit = new List<LightShowItem>();

        // What stands under the lights or bursts there, with the room that LightShowLayout.Blocks keeps from it
        private bool NearLights(double x, double z)
        {
            LookUpLights(x, z);
            foreach (LightShowSolid solid in _lights) if (solid.Distance(x, z) < Round + 2.2) return true;
            foreach (LightShowItem item in _lit)
            {
                double dx = item.X - x, dz = item.Z - z, r = item.Reach + Round + 2.2;
                if (dx * dx + dz * dz < r * r) return true;
            }
            return false;
        }

        #endregion

        // The ramps the jump gaps are ridden off, and what there is to land on past them. The snow run up against a ramp's sides may be ridden
        private bool OnRamp(double x, double z, double room)
        {
            return JumpGapLips.TryNear(_seed, _s, x, z, room - JumpGapLip.Flare, room, room, out _) || JumpGapLips.BlocksLanding(_seed, _s, x, z, room);
        }

        // The middle and eight places round it
        private static bool Around(double x, double z, double room, Func<double, double, bool> taken)
        {
            if (taken(x, z)) return true;
            if (room <= 0) return false;
            double slant = room * 0.7071;
            return taken(x - room, z) || taken(x + room, z) || taken(x, z - room) || taken(x, z + room)
                || taken(x - slant, z - slant) || taken(x + slant, z - slant) || taken(x - slant, z + slant) || taken(x + slant, z + slant);
        }

        #region Section by section

        private bool OnRiver(double x, double z, double v, double room)
        {
            if (v > RiverOpenFrom || !IceRiverLayout.On(_s)) return false;
            int cycle = CourseMap.CycleOf(z);
            double off = Math.Abs(x - IceRiverLayout.LineX(_seed, cycle, IceRiverLayout.LaneOf(x), v));
            if (v < RiverOpenTo)
            {
                // The poles of the two boards that show the way up on to the ice. Two columns of sleds pass the outer one to either side, 1.6 m from it
                double down = v - SignPoleV, across = Math.Min(Math.Abs(off - SignPoleIn), Math.Abs(off - SignPoleOut)), reach = SignPole + Math.Min(room, 1.58);
                return down * down + across * across < reach * reach;
            }
            if (off < ShoulderFrom + room || off > ShoulderTo - room) return true;

            // The wood's own edge is told from the ice's middle, which swings a little beside this line: its first trunks may stand nearer
            return off > ShoulderTo - room - 3 && IceRiverWood.NearTrunk(_seed, _s, x, z, room + Trunk);
        }

        // Thin ice, and whatever people have put or do on the thick
        private bool OnLake(double x, double z, double room)
        {
            double start = CourseMap.SectionStart(CourseSection.Lake, CourseMap.CycleOf(z));
            if (_lakeFor != start)
            {
                _lakeFor = start;
                _lake.Clear();
                LakeLayout.AreasInRect(_seed, _middle - Look, start, _middle + Look, start + CourseMap.LakeLength, _lake);
                _lake.RemoveAll(area => Array.IndexOf(LakeBusy, area.Kind) < 0);
            }
            foreach (LakeArea area in _lake) if (area.Contains(x, z, room)) return true;
            return Around(x, z, room, OnThinIce);
        }

        private readonly List<LakeArea> _lake = new List<LakeArea>();
        private double _lakeFor = double.NaN;

        private bool OnThinIce(double x, double z) => LakeLayout.Blocks(_seed, _s, x, z);

        private static readonly LakeAreaKind[] LakeBusy =
        {
            LakeAreaKind.Skating, LakeAreaKind.Hockey, LakeAreaKind.CurlingApron, LakeAreaKind.CurlingSheet, LakeAreaKind.Shacks, LakeAreaKind.RailSlot,
            LakeAreaKind.Cabins, LakeAreaKind.Board, LakeAreaKind.Rocks, LakeAreaKind.FishingApron, LakeAreaKind.FishingSpot
        };

        // The walls, the hoods of the tunnels through them, and the cables down some of the floors
        private bool InCouloir(double x, double z, double v, double room)
        {
            if (CourseMap.CouloirWall(_seed, x - room, z) > LowWall || CourseMap.CouloirWall(_seed, x + room, z) > LowWall) return true;

            // The hump and the bank between it and the rock, and the drift about it
            if (!SnowTunnelThrough.TryNearest(_seed, x, z, 6, out _)) return OnCable(x, z, room);
            for (int side = -1; side <= 1; side++) if (SnowTunnelLayout.Blocks(_seed, _s, x + side * (room - 1), z)) return true;
            return SnowTunnelHood.HeightAt(_seed, x - room, z) > LowDrift || SnowTunnelHood.HeightAt(_seed, x + room, z) > LowDrift || OnCable(x, z, room);
        }

        // Where the walls and the drifts rise out of the snow a sled rides over their lowest part (m)
        private const double LowWall = 1.2, LowDrift = 0.4;

        private readonly List<RailLineSpec> _cables = new List<RailLineSpec>();
        private double _cablesFor = double.NaN;

        private bool OnCable(double x, double z, double room)
        {
            int cycle = CourseMap.CycleOf(z);
            double start = CourseMap.SectionStart(CourseSection.Couloir, cycle);
            if (_cablesFor != start)
            {
                _cablesFor = start;
                _cables.Clear();
                CourseMap.CouloirRailLines(_seed, _s, _middle - Look - 60, start, _middle + Look + 60, start + CourseMap.CouloirLength, _cables);
            }
            foreach (RailLineSpec cable in _cables)
            {
                for (int i = 0; i + 1 < cable.X.Length; i++)
                {
                    if (z < cable.Z[i] - room || z > cable.Z[i + 1] + room) continue;
                    double ax = cable.X[i], az = cable.Z[i], bx = cable.X[i + 1] - ax, bz = cable.Z[i + 1] - az;
                    double t = Math.Max(0, Math.Min(1, ((x - ax) * bx + (z - az) * bz) / Math.Max(1e-9, bx * bx + bz * bz)));
                    double dx = ax + t * bx - x, dz = az + t * bz - z;
                    if (dx * dx + dz * dz < room * room) return true;
                }
            }
            return false;
        }

        // The humps of the tunnels, which run down the hill: to both sides, and above and below their ends
        private bool AtTunnel(double x, double z, double room)
        {
            return InTunnel(x, z) || InTunnel(x - room, z) || InTunnel(x + room, z) || InTunnel(x, z - room) || InTunnel(x, z + room);
        }

        private bool InTunnel(double x, double z) => SnowTunnelLayout.Blocks(_seed, _s, x, z);

        // The trunks of the tree line are as thick as this (m), and lie in the order they stand down the hill
        private const double Trunk = 0.35;

        private bool OnTrunk(double x, double z, double reach)
        {
            for (int i = FirstBelow(_trees, z - reach); i < _trees.Count && _trees[i].Z <= z + reach; i++)
            {
                double dx = _trees[i].X - x, dz = _trees[i].Z - z;
                if (dx * dx + dz * dz < reach * reach) return true;
            }
            return false;
        }

        private static int FirstBelow(List<TreeLineTree> trees, double z)
        {
            int low = 0, high = trees.Count;
            while (low < high)
            {
                int mid = (low + high) / 2;
                if (trees[mid].Z < z) low = mid + 1;
                else high = mid;
            }
            return low;
        }

        private static readonly Comparer<TreeLineTree> Down = Comparer<TreeLineTree>.Create((a, b) => a.Z.CompareTo(b.Z));


        // The lips, but for the middle of a gully through them: there a sled drops the step at its head
        private bool AtCliffs(double x, double v, double z, double room)
        {
            int cycle = CourseMap.CycleOf(z);
            for (int row = 0; row < CliffTerraces.Rows; row++)
            {
                double from = CliffTerraces.RowV(row) - CliffTerraces.MostChannel - 16, to = CliffTerraces.RowV(row) + 24;
                if (v < from || v > to) continue;
                int before = CliffTerraces.WayBefore(_seed, cycle, row, x);
                for (int index = before; index <= before + 1; index++)
                {
                    CliffWay way = CliffTerraces.Way(_seed, cycle, row, index);
                    if (way.Kind != CliffWayKind.Channel) continue;
                    if (Math.Abs(x - way.X) <= (way.Last - way.First) * 0.5 * CliffTerraces.Cell - room) return false;
                }
                // On the terrace above, before any gully begins to sink
                if (v < from + 8) return false;
                return true;
            }
            if (v > SkiJumpLayout.CutFrom && Math.Abs(CliffTerraces.Height(_seed, cycle, x + 2, v) - CliffTerraces.Height(_seed, cycle, x - 2, v)) > 4 * MostBank) return true;
            return Around(x, z, room, (px, pz) => CliffSectionLayout.Blocks(_seed, _s, px, pz));
        }

        // The bowls of the ski jumps: no sled is asked to cross a bank steeper than this (metres up for a metre across)
        private const double MostBank = 0.3;

        private bool InPark(double x, double z) => TrickParkLayout.BlocksRider(_seed, _s, x, z);
        private bool OnCrest(double x, double z) => LodgeLayout.BlocksRider(_seed, _s, x, z);

        // On the lodge's floor nothing at all: neither its walls nor the pads and ramps a board may ride
        private bool InLodge(double x, int cycle, double v, double room)
        {
            LodgePlan plan = LodgeLayout.PlanAt(_seed, cycle, LodgeLane);
            double dx = x - plan.CentreX;
            if (plan.FloorBlocked(dx, v, room)) return true;
            foreach (LodgeLine line in plan.Lines)
            {
                if (line.High || line.Kind == RailType.Ledge || line.Kind == RailType.CabinRidge) continue;
                double lineX = line.X0;
                if (v > line.V[0] - room && v < line.V[line.V.Length - 1] + room && Math.Abs(dx - lineX) < room) return true;
            }
            return false;
        }

        private int LodgeLane => (int)Math.Round(_middle / CourseMap.LodgeLanePitch);

        // Cars; the walls are asked about apart, and the folding signs are kept in while there is a race (FoldingSigns)
        private bool InResort(double x, double z)
        {
            double off = Math.Abs(x - ResortLayout.StreetX(ResortLayout.StreetOf(x)));
            return !(off > ResortLayout.LaneOuter) && ResortLayout.TryGetPlace(z, out _, out double v) && v >= ResortLayout.StreetFrom && v < ResortLayout.StreetTo;
        }

        // Its streets are the cars': a sled takes the back alleys, and goes round what stands in the plaza
        private bool InTown(double x, double z, double v, double room)
        {
            if (v < TownLayout.GateEnd)
            {
                if (TownLayout.InTrafficLane(_seed, x, z, room)) return true;
                return Around(x, z, room, (px, pz) => !TownLayout.IsOpenGround(_seed, px, pz));
            }
            if (v >= TownLayout.RoadEnd) return false;
            if (TownLayout.InTrafficLane(_seed, x, z, room)) return true;
            return Around(x, z, room, (px, pz) => !TownLayout.IsOpenGround(_seed, px, pz) || TownAlley.Blocks(_seed, px, pz, 0.1));
        }

        private bool AtLights(double x, double z, double room)
        {
            LookUpLights(x, z);
            foreach (LightShowSolid solid in _lights) if (solid.Distance(x, z) < room) return true;

            // What bursts when it is ridden into keeps its own distance, and is looked for a little up and down the hill
            return LightShowLayout.Blocks(_seed, _s, x - 0.3, z - 0.6) || LightShowLayout.Blocks(_seed, _s, x + 0.3, z + 0.6);
        }

        private void LookUpLights(double x, double z)
        {
            if (Math.Abs(z - _lightsFrom) <= 100 && Math.Abs(x - _lightsX) <= 100) return;
            _lightsFrom = z;
            _lightsX = x;
            _lights.Clear();
            _lit.Clear();
            LightShowLayout.SolidsInRect(_seed, x - 150, z - 150, x + 150, z + 150, false, _lights);
            LightShowLayout.ItemsInRect(_seed, x - 150, z - 150, x + 150, z + 150, false, _lit);
            _lit.RemoveAll(item => !item.Bursts || item.Kind <= LightShowKind.LastArch);
        }

        // The boulders and the ramps of ice between the creeks
        private bool AmongBoulders(double x, double z, double v, double room)
        {
            _rocks.Clear();
            BoulderFieldLayout.RocksInRect(_seed, _s, x - 12, z - 12, x + 12, z + 12, _rocks);
            foreach (BoulderRock rock in _rocks)
            {
                double dx = rock.X - x, dz = rock.Z - z, r = rock.Radius + room;
                if (dx * dx + dz * dz < r * r) return true;
            }
            return BoulderFieldLayout.Blocks(_seed, _s, x, z);
        }

        #endregion
    }
}
