using System;
using System.Collections.Generic;
using Shredsquatch.Npc;

namespace Shredsquatch.Terrain
{
    public static partial class LakeLayout
    {
        // The lake's block, 410-429
        public const int SaltSide = 410;
        public const int SaltShore = 411;
        public const int SaltGate = 412;
        public const int SaltPatchEdge = 413;
        public const int SaltDrift = 414;
        public const int SaltArea = 415;
        public const int SaltShack = 416;
        public const int SaltFisher = 417;
        public const int SaltTree = 418;
        public const int SaltTreeShape = 419;
        public const int SaltCoin = 420;

        // What a cell is
        private const byte Snow = 0, Ice = 1, Thin = 2;

        // ---- The thin fields: all in whole cells ----------------------------------------------

        private const int Fields = 2, RowsPerField = 2;
        private static readonly double[] RowFrom = { 332, 416, 692, 776 };

        private static double FieldFrom(int field) => RowFrom[field * RowsPerField];

        // The patches reach this far either side of the lane's middle; past it the shore's own ice is thick
        private const double ThinHalf = 180;

        // Every gate but the safe line's
        private const double GateHalf = 8;

        // No two gates' middles, nor the last and the thick ice by the shore, are further apart than this
        private const double GatesApart = 86, GatesTight = 44;

        // ---- The shore -------------------------------------------------------------------------

        private const double CornerRadius = 70, ShoreWave = 34;

        // Metres to the edge of the ice of a lake with rounded corners, its shore wandering in and out
        private static double ShoreAcross(int seed, int cycle, int lane, double u, double v)
        {
            double middle = 0.5 * (IceFrom + IceTo);
            double dx = Math.Abs(u) - (IceHalf - CornerRadius), dv = Math.Abs(v - middle) - (0.5 * (IceTo - IceFrom) - CornerRadius);
            double ax = Math.Max(dx, 0), av = Math.Max(dv, 0);
            double edge = Math.Sqrt(ax * ax + av * av) + Math.Min(Math.Max(dx, dv), 0) - CornerRadius;
            if (edge > -2 * ShoreRagged && edge < 2 * ShoreRagged)
            {
                double wave = TerrainFeatures.ValueNoise(seed, u / ShoreWave + lane * 31, v / ShoreWave + cycle * 57, SaltShore);
                edge += ShoreRagged * (2 * wave - 1) * (1 - Math.Max(0, Math.Abs(edge) / ShoreRagged - 1));
            }
            // The banks up and down the lake only ever lose ice to the waves
            return Math.Max(edge, Math.Max(IceFrom - v, v - IceTo));
        }

        // ---- One lake --------------------------------------------------------------------------

        // The lakes asked for last: a chunk's edge may run down the line between two lanes, and a rider looks at one
        private static readonly LakePlan[] _plans = new LakePlan[6];
        private static int _nextPlan;

        private static LakePlan PlanAt(int seed, int cycle, int lane)
        {
            for (int i = 0; i < _plans.Length; i++)
            {
                LakePlan known = _plans[i];
                if (known != null && known.Seed == seed && known.Cycle == cycle && known.Lane == lane) return known;
            }
            var plan = new LakePlan(seed, cycle, lane);
            _plans[_nextPlan] = plan;
            _nextPlan = (_nextPlan + 1) % _plans.Length;
            return plan;
        }

        /// <summary>One lane's lake, everything on it laid out once. Never changed after that.</summary>
        private sealed class LakePlan
        {
            private const int Columns = 128, Rows = 320;
            private const double Quad = GlacierLayout.Quad;

            public readonly int Seed, Cycle, Lane, Side;
            public readonly List<LakeArea> Areas = new List<LakeArea>();
            public readonly List<LakePatch> Patches = new List<LakePatch>();
            public readonly List<LakeGate> Gates = new List<LakeGate>();
            public readonly List<LakeShack> Shacks = new List<LakeShack>();
            public readonly List<LakeHole> Holes = new List<LakeHole>();          // one to a fisher, in their order
            public readonly List<PersonSpot> Fishers = new List<PersonSpot>();
            public readonly List<LakePole> Poles = new List<LakePole>();
            public readonly List<LakeSign> Signs = new List<LakeSign>();
            public readonly List<TreeLineTree> Trees = new List<TreeLineTree>();
            public readonly List<TerrainFeatures.TrailCoin> Coins = new List<TerrainFeatures.TrailCoin>();

            private readonly double _x, _z;
            private readonly byte[] _cells = new byte[Columns * Rows];

            public LakePlan(int seed, int cycle, int lane)
            {
                Seed = seed;
                Cycle = cycle;
                Lane = lane;
                Side = LakeLayout.Side(seed, cycle, lane);
                _x = LaneX(lane);
                _z = CourseMap.SectionStart(CourseSection.Lake, cycle);

                PutAreas();
                PutPatches();
                PutVillage(0, 7, 5, 105, 530 + 80 * Roll(SaltArea, 3));
                PutVillage(1, 6, 4, -90, 1016 + 68 * Roll(SaltArea, 4));
                PutLoneShack();
                PutCells();
                PutMarkers();
                PutTrees();
                PutCoins();
            }

            public byte CellAt(double u, double v)
            {
                int column = (int)Math.Floor((u + 0.5 * CourseMap.LodgeLanePitch) / Quad), row = (int)Math.Floor(v / Quad);
                return column < 0 || column >= Columns || row < 0 || row >= Rows ? Snow : _cells[row * Columns + column];
            }

            public bool NearShack(double x, double z, double room)
            {
                foreach (LakeShack shack in Shacks) if (Near(shack.X, shack.Z, x, z, shack.Reach + room)) return true;
                return false;
            }

            public bool NearTree(double x, double z, double reach)
            {
                if (Math.Abs(x - _x) < BankTrees - TreeJitter - reach) return false;
                foreach (TreeLineTree tree in Trees) if (Near(tree.X, tree.Z, x, z, reach)) return true;
                return false;
            }

            // The course x of a place a metres to the plan's right of the lane's middle
            private double X(double a) => _x + Side * a;

            // One of this lake's own numbers, 0 to 1
            private double Roll(int salt, int what) => TerrainFeatures.U01(Seed, Lane * 1024 + what, Cycle, salt);

            // ---- Areas -------------------------------------------------------------------------

            private void PutAreas()
            {
                Area(LakeAreaKind.Board, 0, 20, 4, 58, 62);
                Area(LakeAreaKind.Walkway, 0, -6, 4, 50, 82);
                Area(LakeAreaKind.Skating, 0, 38, 23, 190, 280);
                if (Roll(SaltArea, 0) < 0.5) Area(LakeAreaKind.Skating, 1, -75, 23, 190, 280);
                Area(LakeAreaKind.RailSlot, 0, -120, 4, 300, 550);
                Area(LakeAreaKind.Shacks, 0, 105, 35, 500, 640);
                Area(LakeAreaKind.Hockey, 0, -30, 13, 540, 596);
                Area(LakeAreaKind.CurlingApron, 0, 46, 6, 880, 928);
                Area(LakeAreaKind.CurlingSheet, 0, 60, 2.4, 932, 962);
                Area(LakeAreaKind.Shacks, 1, -90, 40, 990, 1110);
                Area(LakeAreaKind.FishingApron, 0, -26, 6, 1060, 1108);
                Area(LakeAreaKind.FishingSpot, 0, -40, 4, 1112, 1122);

                // One shack by itself: out on the left past the last thin ice, or down by the far shore on the right
                double lone = Roll(SaltArea, 5);
                if (Roll(SaltArea, 1) < 0.5) Area(LakeAreaKind.Shacks, 2, -140 + 50 * lone, 5, 876 + 60 * Roll(SaltArea, 6), 0);
                else Area(LakeAreaKind.Shacks, 2, 100 + 50 * lone, 5, 1030 + 90 * Roll(SaltArea, 6), 0);

                int cabins = 3 + (int)(3 * Roll(SaltArea, 7));
                double from = 420 + 300 * Roll(SaltArea, 8);
                double point = Roll(SaltArea, 9) < 0.5 ? -236 : 236;
                Area(LakeAreaKind.Cabins, 0, point, 14, from, from + CabinRoom * cabins);
                PutRocks(point, from, from + CabinRoom * cabins);
            }

            // An arch on the near bank, well to one side of the boards, and tall rocks down both points, clear of the cabins
            private void PutRocks(double cabins, double cabinsFrom, double cabinsTo)
            {
                Area(LakeAreaKind.Rocks, 0, (Roll(SaltArea, 20) < 0.5 ? -1 : 1) * (80 + 45 * Roll(SaltArea, 21)), 16.5, 50, 80);
                for (int k = 0; k < 2 * RocksAPoint; k++)
                {
                    if (Roll(SaltArea, 22 + k) >= RockChance) continue;
                    double a = k % 2 == 0 ? RockAcross : -RockAcross, v = 130 + RockPitch * (k / 2) + 35 * Roll(SaltArea, 40 + k);
                    if (a * cabins > 0 && v < cabinsTo + CragLayout.Apart && v + RockRoom > cabinsFrom - CragLayout.Apart) continue;
                    Area(LakeAreaKind.Rocks, 1 + k, a, 7, v, v + RockRoom);
                }
            }

            private const double CabinRoom = 22;

            // The rocks of a point: one to this many metres at the most (further apart than CragLayout's cells are long), and the room for the longest
            private const int RocksAPoint = 6;
            private const double RockPitch = 170, RockRoom = 50, RockAcross = 238, RockChance = 0.72;

            private void Area(LakeAreaKind kind, int index, double a, double half, double from, double to)
            {
                if (to <= 0) to = from + 2 * half;
                Areas.Add(new LakeArea
                {
                    Kind = kind, Index = index, Cycle = Cycle, Lane = Lane, Side = Side,
                    CentreX = X(a), HalfWidth = half, StartZ = _z + from, EndZ = _z + to
                });
            }

            // ---- Thin ice ----------------------------------------------------------------------

            private void PutPatches()
            {
                for (int row = 0; row < Fields * RowsPerField; row++)
                {
                    double from = RowFrom[row], safe = Side * SafeAcross(from);
                    int before = Gates.Count;
                    PutGate(row, safe, SafeHalf, true);
                    GatesToShore(row, safe, 1);
                    GatesToShore(row, safe, -1);
                    Gates.Sort(before, Gates.Count - before, ByX);

                    double left = _x - ThinHalf;
                    for (int i = before; i <= Gates.Count; i++)
                    {
                        double right = i < Gates.Count ? OnCell(Gates[i].CentreX - Gates[i].HalfWidth, -1) : _x + ThinHalf;
                        Patches.Add(new LakePatch
                        {
                            MinX = left, MaxX = right, StartZ = _z + from, EndZ = _z + from + LongestPatch,
                            Field = row / RowsPerField, Row = row % RowsPerField
                        });
                        if (i < Gates.Count) left = OnCell(Gates[i].CentreX + Gates[i].HalfWidth, 1);
                    }
                }
            }

            private static readonly Comparer<LakeGate> ByX = Comparer<LakeGate>.Create((p, q) => p.CentreX.CompareTo(q.CentreX));

            // The edge of the cell x is in or on: the one further that way
            private double OnCell(double x, int way)
            {
                double cells = (x - _x) / Quad;
                return _x + (way > 0 ? Math.Ceiling(cells) : Math.Floor(cells)) * Quad;
            }

            private void PutGate(int row, double u, double half, bool safe)
            {
                Gates.Add(new LakeGate
                {
                    CentreX = _x + u, HalfWidth = half, StartZ = _z + RowFrom[row], EndZ = _z + RowFrom[row] + LongestPatch,
                    Field = row / RowsPerField, Row = row % RowsPerField, Safe = safe
                });
            }

            // More gates from the safe line's out to the shore, so that from anywhere above the row one is near
            private void GatesToShore(int row, double safe, int way)
            {
                double room = ThinHalf - way * safe;
                int fewest = (int)Math.Ceiling(room / (GatesApart - 3)), most = Math.Max(fewest, (int)Math.Floor(room / (GatesTight + 6)));
                int what = row * 2 + (way > 0 ? 1 : 0);
                int gaps = fewest + (int)((most - fewest + 1) * Roll(SaltGate, what));
                double apart = room / gaps, play = Math.Max(0, 0.5 * Math.Min(GatesApart - Quad - apart, apart - GatesTight));
                for (int i = 1; i < gaps; i++)
                {
                    double at = i * apart + play * (2 * Roll(SaltGate, 16 + what * 8 + i) - 1);
                    PutGate(row, Math.Round((safe + way * at) / Quad) * Quad, GateHalf, false);
                }
            }

            // ---- Shacks and fishers ------------------------------------------------------------

            private static readonly double[] ShackWidth = { 2.4, 2.4, 2.4, 1.8 }, ShackLength = { 3.0, 3.0, 2.8, 2.0 }, ShackHeight = { 2.5, 2.1, 2.2, 3.3 };
            private const int ShackKinds = 4, Paints = 6;
            private const int FishersPerVillage = 5, FishersLight = 3;

            // Shacks in a loose ring round a trodden snow spot, their doors toward it, a fisher in front of most
            private void PutVillage(int village, int shacks, int light, double a, double v)
            {
                int first = village * 32;
                double step = 2 * Math.PI / shacks, turn = step * Roll(SaltShack, first);
                int kind = (int)(ShackKinds * Roll(SaltShack, first + 1)), paint = (int)(Paints * Roll(SaltShack, first + 2));
                for (int i = 0; i < shacks; i++)
                {
                    // Out from the middle and round it, no two of them within 12 m of each other
                    double angle = turn + step * i + 0.06 * (2 * Roll(SaltShack, first + 4 + i * 2) - 1);
                    double out1 = 17.5 + 6 * Roll(SaltShack, first + 5 + i * 2);
                    PutShack(village, i, i >= light, X(a), _z + v, angle, out1, (kind + i) % ShackKinds, (paint + i) % Paints);
                    if (i < FishersPerVillage) PutFisher(Shacks[Shacks.Count - 1], i >= FishersLight);
                }
                _spots.Add((X(a), _z + v));
            }

            private readonly List<(double X, double Z)> _spots = new List<(double X, double Z)>();

            private void PutLoneShack()
            {
                foreach (LakeArea area in Areas)
                {
                    if (area.Kind != LakeAreaKind.Shacks || area.Index != 2) continue;
                    PutShack(2, 0, false, area.CentreX, 0.5 * (area.StartZ + area.EndZ), 2 * Math.PI * Roll(SaltShack, 80), 0,
                        (int)(ShackKinds * Roll(SaltShack, 81)), (int)(Paints * Roll(SaltShack, 82)));
                }
                PutFisher(Shacks[Shacks.Count - 1], false);
            }

            private void PutShack(int village, int index, bool extra, double x, double z, double angle, double out1, int kind, int paint)
            {
                Shacks.Add(new LakeShack
                {
                    X = x + out1 * Math.Sin(angle), Z = z + out1 * Math.Cos(angle), Yaw = Turned(angle + Math.PI),
                    Width = ShackWidth[kind], Length = ShackLength[kind], Height = ShackHeight[kind],
                    Kind = (LakeShackKind)kind, Paint = paint, Village = village, Index = index, Extra = extra
                });
            }

            private static double Turned(double angle) => angle - 2 * Math.PI * Math.Floor((angle + Math.PI) / (2 * Math.PI));

            // On a crate just out of the shack's door, a little to one side of it, the hole at their feet
            private void PutFisher(in LakeShack shack, bool extra)
            {
                double aheadX = Math.Sin(shack.Yaw), aheadZ = Math.Cos(shack.Yaw);
                int key = shack.Village * 32 + shack.Index;
                double aside = Roll(SaltFisher, key) < 0.5 ? -0.9 : 0.9;
                double x = shack.X + aheadX * 3.3 + aheadZ * aside, z = shack.Z + aheadZ * 3.3 - aheadX * aside;
                Holes.Add(new LakeHole { X = x + aheadX * 0.95, Z = z + aheadZ * 0.95, Village = shack.Village, Index = shack.Index, Extra = extra });

                PersonCast cast = Roll(SaltFisher, 96 + key) < 0.2 ? PersonCast.Kid : PersonCast.Town;
                int look = PersonLooks.Pick(cast, Roll(SaltFisher, 192 + key));
                Fishers.Add(new PersonSpot
                {
                    X = x, Z = z, Yaw = (float)shack.Yaw, Activity = PersonActivity.Sit, SeatHeight = CrateHeight, Fishing = true,
                    Look = look, Cast = PersonLooks.Get(look).Cast, RoomLeft = 1.4f, RoomRight = 1.4f,
                    Key = (int)(TerrainFeatures.Hash(Seed, Lane * 1024 + key, Cycle, SaltFisher) >> 1)
                });
            }

            // ---- Cells -------------------------------------------------------------------------

            private void PutCells()
            {
                // The shore is only looked for where it can be: out there it is all ice, and past it none
                const double inside = IceHalf - 2 * ShoreRagged - Quad, outside = IceHalf + 2 * ShoreRagged;
                for (int row = (int)(IceFrom / Quad); row < IceTo / Quad; row++)
                {
                    double v = (row + 0.5) * Quad;
                    bool middle = v > IceFrom + CornerRadius && v < IceTo - CornerRadius;
                    for (int column = 0; column < Columns; column++)
                    {
                        double u = (column + 0.5) * Quad - 0.5 * CourseMap.LodgeLanePitch;
                        if (Math.Abs(u) > outside) continue;
                        if ((middle && Math.Abs(u) < inside) || ShoreAcross(Seed, Cycle, Lane, u, v) < 0) _cells[row * Columns + column] = Ice;
                    }
                }

                foreach (LakeArea area in Areas)
                {
                    if (area.Kind == LakeAreaKind.CurlingApron || area.Kind == LakeAreaKind.FishingApron) Paint(area.CentreX - area.HalfWidth, area.CentreX + area.HalfWidth, area.StartZ, area.EndZ, Snow);
                }
                foreach (LakePatch patch in Patches) PaintThin(patch);
                foreach ((double x, double z) in _spots) PaintSpot(x, z);
                PutDrifts();
            }

            private int ColumnOf(double x) => (int)Math.Floor((x - _x + 0.5 * CourseMap.LodgeLanePitch) / Quad + 1e-6);
            private int RowOf(double z) => (int)Math.Floor((z - _z) / Quad + 1e-6);

            private void Paint(double minX, double maxX, double minZ, double maxZ, byte cell)
            {
                for (int row = RowOf(minZ); row < RowOf(maxZ); row++)
                {
                    for (int column = ColumnOf(minX); column < ColumnOf(maxX); column++) _cells[row * Columns + column] = cell;
                }
            }

            // Solid in the middle, its corners gone and its edge bitten into here and there
            private void PaintThin(in LakePatch patch)
            {
                int c0 = ColumnOf(patch.MinX), c1 = ColumnOf(patch.MaxX) - 1, r0 = RowOf(patch.StartZ), r1 = RowOf(patch.EndZ) - 1;
                for (int row = r0; row <= r1; row++)
                {
                    for (int column = c0; column <= c1; column++)
                    {
                        int edges = (column == c0 || column == c1 ? 1 : 0) + (row == r0 || row == r1 ? 1 : 0);
                        if (edges == 2) continue;
                        if (edges == 1 && TerrainFeatures.U01(Seed, Lane * Columns + column, Cycle * Rows + row, SaltPatchEdge) < 0.3) continue;
                        _cells[row * Columns + column] = Thin;
                    }
                }
            }

            private void PaintSpot(double x, double z)
            {
                const double reach = 8;
                for (int row = RowOf(z - reach); row <= RowOf(z + reach); row++)
                {
                    for (int column = ColumnOf(x - reach); column <= ColumnOf(x + reach); column++)
                    {
                        double cx = _x + (column + 0.5) * Quad - 0.5 * CourseMap.LodgeLanePitch, cz = _z + (row + 0.5) * Quad;
                        if (Near(cx, cz, x, z, reach)) _cells[row * Columns + column] = Snow;
                    }
                }
            }

            // ---- Drifts ------------------------------------------------------------------------

            // One place for a drift to every so many cells, each keeping to all but the last of them, so no two touch
            private const int DriftSlot = 8;
            private const double DriftChance = 0.85;
            private readonly List<(int Column, int Row)> _drift = new List<(int Column, int Row)>();

            // Long low drifts of 3 to 8 cells, all lying the way the wind blew: one or two rows, the lower one a step along
            private void PutDrifts()
            {
                int lean = Roll(SaltDrift, 0) < 0.5 ? 0 : 1;
                for (int j = 0; j * DriftSlot < Rows; j++)
                {
                    for (int i = 0; i * DriftSlot < Columns; i++)
                    {
                        int a = Lane * Columns + i, b = Cycle * Rows + j;
                        if (TerrainFeatures.U01(Seed, ~a, b, SaltDrift) >= DriftChance) continue;

                        uint shape = TerrainFeatures.Hash(Seed, ~a, ~b, SaltDrift);
                        int rows = (shape & 7) < 5 ? 2 : 1, length = rows == 1 ? 3 + (int)(shape >> 3 & 1) : 2 + (int)((shape >> 4 & 0xFF) % 3);
                        int column = (int)((shape >> 12 & 0xFF) % (uint)(DriftSlot - length - 1)), row = (int)((shape >> 20 & 0xFF) % (uint)(DriftSlot - rows));
                        _drift.Clear();
                        for (int r = 0; r < rows; r++)
                        {
                            for (int c = 0; c < length; c++)
                            {
                                _drift.Add((i * DriftSlot + column + c + (rows == 1 ? 0 : (r + lean) & 1), j * DriftSlot + row + r));
                            }
                        }
                        if (!_drift.TrueForAll(_mayDrift ??= MayDrift)) continue;
                        foreach ((int c, int r) in _drift) _cells[r * Columns + c] = Snow;
                    }
                }
            }

            private Predicate<(int Column, int Row)> _mayDrift;

            // On open thick ice, off the safe line and everybody's places, and never where it would slow a rider for the thin ice
            private bool MayDrift((int Column, int Row) cell)
            {
                if (cell.Column >= Columns || cell.Row >= Rows || _cells[cell.Row * Columns + cell.Column] != Ice) return false;
                double u = (cell.Column + 0.5) * Quad - 0.5 * CourseMap.LodgeLanePitch, v = (cell.Row + 0.5) * Quad;
                if (Math.Abs(u - Side * SafeAcross(v)) < SafeHalf + Quad) return false;
                for (int field = 0; field < Fields; field++)
                {
                    if (v > FieldFrom(field) - KeepFromThin - Quad && v < (field == 0 ? Field1To : Field2To)) return false;
                }
                foreach (LakeArea area in Areas) if (area.Contains(_x + u, _z + v, Quad)) return false;
                return ShoreAcross(Seed, Cycle, Lane, u, v) < -2 * Quad;
            }

            // ---- Poles, signs, trees, coins ----------------------------------------------------

            private const double PoleSpacing = 12;

            private void PutMarkers()
            {
                foreach (LakePatch patch in Patches)
                {
                    double width = patch.MaxX - patch.MinX;
                    int poles = Math.Max(1, (int)Math.Round(width / PoleSpacing));
                    for (int i = 0; i < poles; i++)
                    {
                        Poles.Add(new LakePole { X = patch.MinX + (i + 0.5) * width / poles, Z = patch.StartZ - 1, Kind = LakePoleKind.Thin });
                    }
                }
                foreach (LakeGate gate in Gates)
                {
                    for (int side = -1; side <= 1; side += 2)
                    {
                        Poles.Add(new LakePole { X = gate.CentreX + side * (gate.HalfWidth - 0.5), Z = gate.StartZ - 1, Kind = LakePoleKind.Gate });
                    }
                }

                Signs.Add(new LakeSign { X = X(20), Z = _z + 60, Kind = LakeSignKind.Ahead });
                for (int field = 0; field < Fields; field++)
                {
                    for (int i = 0; i < 2; i++)
                    {
                        // One beside the safe line, on the side with nobody, and one out toward either shore
                        double v = FieldFrom(field) - (i == 0 ? 90 : 40);
                        LakeSignKind kind = i == 0 ? LakeSignKind.ThinIce : LakeSignKind.KeepSpeed;
                        Signs.Add(new LakeSign { X = X(SafeAcross(v) + (field == 0 ? -18 : 18)), Z = _z + v, Kind = kind });
                        Signs.Add(new LakeSign { X = X(150), Z = _z + v, Kind = kind });
                        Signs.Add(new LakeSign { X = X(-150), Z = _z + v, Kind = kind });
                    }
                }
            }

            // In two loose rows down either point, clumps and clearings, and a few on the near bank
            private void PutTrees()
            {
                for (int side = -1; side <= 1; side += 2)
                {
                    for (int column = 0; BankTrees + column * TreeSpacing < 0.5 * CourseMap.LodgeLanePitch; column++)
                    {
                        double out1 = BankTrees + column * TreeSpacing;
                        bool point = out1 >= PointTrees;
                        for (int row = 0; ; row++)
                        {
                            double v = TreesFrom + row * TreeSpacing;
                            if (v > (point ? TreesTo : BankTo)) break;
                            int a = Lane * 64 + side * (column + 1), b = Cycle * 128 + row;
                            uint shape = TerrainFeatures.Hash(Seed, a, b, SaltTreeShape);
                            double u = side * out1 + TreeJitter * ((shape & 0xFF) / 127.5 - 1);
                            double at = v + TreeJitter * ((shape >> 8 & 0xFF) / 127.5 - 1);
                            double x = _x + u, z = _z + at;

                            double clump = point ? TerrainFeatures.ValueNoise(Seed, Lane * 2 + side, z / 60, SaltTree) : 0.4;
                            if (TerrainFeatures.U01(Seed, a, b, SaltTree) >= (clump > 0.45 ? 0.8 : 0.22)) continue;
                            if (ShoreAcross(Seed, Cycle, Lane, u, at) < ShoreClear || Kept(x, z, 4)) continue;

                            double tall = 9 + 8 * ((shape >> 16 & 0xFF) / 255.0);
                            Trees.Add(new TreeLineTree
                            {
                                X = x, Z = z, Height = tall, Role = tall > 13 ? TreeLineRole.Glade : TreeLineRole.Backing,
                                Variant = (int)(shape >> 24 & 7), Yaw = 360 * (shape >> 13 & 0xFF) / 256.0, Keep = (shape >> 5 & 0xFF) / 256f
                            });
                        }
                    }
                }
            }

            private bool Kept(double x, double z, double room)
            {
                foreach (LakeArea area in Areas) if (area.Contains(x, z, room)) return true;
                return false;
            }

            private void PutCoins()
            {
                // Down one of the first field's gates, not the safe line's, nor one under the rail
                int gates = 0;
                foreach (LakeGate gate in Gates) if (CoinGate(gate)) gates++;
                int pick = (int)(gates * Roll(SaltCoin, 0));
                foreach (LakeGate gate in Gates)
                {
                    if (CoinGate(gate) && pick-- == 0) Trail(gate.CentreX, gate.EndZ - 2 - (CoinCount - 1) * CoinSpacing);
                }

                // And over the middle of a patch of the second, wide enough that nobody rides it by chance
                int wide = 0;
                foreach (LakePatch patch in Patches) if (CoinPatch(patch)) wide++;
                pick = (int)(wide * Roll(SaltCoin, 1));
                foreach (LakePatch patch in Patches)
                {
                    if (CoinPatch(patch) && pick-- == 0) Trail(0.5 * (patch.MinX + patch.MaxX), patch.StartZ - 14);
                }
            }

            private bool CoinGate(in LakeGate gate) => gate.Field == 0 && gate.Row == 0 && !gate.Safe && Math.Abs(gate.CentreX - X(-120)) > 8;

            private static bool CoinPatch(in LakePatch patch) => patch.Field == 1 && patch.Row == 0 && patch.MaxX - patch.MinX >= 28;

            private void Trail(double x, double z)
            {
                for (int i = 0; i < CoinCount; i++) Coins.Add(new TerrainFeatures.TrailCoin { X = x, Z = z + i * CoinSpacing });
            }
        }

        // The trees' lattice: its first column on the bank and on the points (m from the lane's middle), its spacing, how far a tree strays
        private const double BankTrees = 152, PointTrees = 232, TreeSpacing = 16, TreeJitter = 1.9;
        private const double TreesFrom = 32, BankTo = 48, TreesTo = 1192;
    }
}
