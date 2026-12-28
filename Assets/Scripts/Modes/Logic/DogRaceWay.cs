using System;
using System.Collections.Generic;
using Shredsquatch.Terrain;

namespace Shredsquatch.Modes
{
    /// <summary>
    /// One lap of the way the dogsleds take, worked out once and then only read: the course x of its middle every Step metres, and how much room there
    /// is for sleds beside each other there. DogRaceLine keeps the last few and answers from them.
    ///
    /// A lap's way runs from the middle of one ice river to the middle of the next, so that two of them meet where nothing is in the way. Each section
    /// has the ways through it a rider would take: the river's bank, the lake's safe line, the floor of a gully, a lane between the trees, the gullies
    /// through the cliffs, a side of the park, the lodge's hall, a pavement, a back lane of the town, the ice between two columns of crevasses, the
    /// drive under the lights and a frozen creek. Of those the set is taken that asks for the gentlest turns, each eased into the next, and wherever
    /// something still stands too near (DogRaceGround) the way swings round it. Where there is no way round on a leg, the one beside it is tried.
    ///
    /// A pure function of the seed, the settings, the cycle and the lane. Worked out in steps, so that a race can have the next lap's ready without a
    /// hitch. Engine-free.
    /// </summary>
    public sealed class DogRaceWay
    {
        /// <summary>The way is kept every so many metres, and its laps meet so far into the rivers (m).</summary>
        public const double Step = 4, Seam = 1000;

        /// <summary>Samples in a lap, both ends counted.</summary>
        public const int Count = (int)(CourseMap.CycleLength / Step) + 1;

        /// <summary>The way's middle runs so far from the middle of the river, along its bank (m).</summary>
        public const double Bank = 50;

        /// <summary>So much is left between the middle of any sled and whatever is solid (m), and how far apart two sleds beside each other keep.</summary>
        public const double Room = 1.69, Beside = 3.6;

        // ...and this where the way is only rounded off
        private const double Least = 1.64;

        /// <summary>The outermost sleds beside the way's middle: -1 to its -x side, up to 2 to the other.</summary>
        public const int FirstColumn = -1, LastColumn = 2;

        // The way swings round a thing on a grid of so many metres, leaving a little more room if it can, and starts and ends the swing so far from it
        private const double Grid = 0.5;
        private static readonly double[] Rooms = { 2.3, 1.95, 1.72 };
        private const int Lead = 26;
        private static readonly double[] Swings = { 7, 14, 28, 56 };

        // Of the time a way takes from one line to another, the share at each end in which it turns
        private const double Turn = 0.22;

        // Sleds beside each other close up and draw apart by so much a metre (m)
        private const double Merge = 0.10;

        private struct Leg
        {
            public Func<double, double> X;
            public double From, To;
            public string Name;
            public int Key;     // tells the ways through one section apart
        }

        public readonly int Seed, Cycle, Lane;
        public readonly double Middle, StartZ;
        private readonly TerrainFeatureSettings _s;
        private double[] _x;
        private double _above, _below;      // a sample more at either end
        private float[][] _beside;

        private DogRaceGround _ground;
        private List<Leg> _legs;
        private double[] _swing, _laid;
        private IEnumerator<bool> _work;
        private readonly List<int> _shut = new List<int>();     // legs with no way through after all

        /// <summary>Everything is worked out.</summary>
        public bool Ready { get; private set; }

        /// <summary>How much of it is worked out, 0 to 1. It never falls, though a leg may have to be laid again.</summary>
        public double Share => Ready ? 1 : _share;
        private double _share;

        // Clearing the way takes most of the time, rounding it off and measuring beside it the rest
        private const double Cleared = 0.72, Rounded = 0.82;

        private void At(int i, double from, double to) => _share = Math.Max(_share, from + (to - from) * Math.Max(0, i - First) / (Count - First));

        /// <summary>Metres of the way that had no way round what stands on it: none, unless a layout is changed under it.</summary>
        public int Stuck { get; private set; }

        /// <summary>The way from the middle of cycle's river to the next one's. Cycle -1 is only the last stretch before the first river's middle.</summary>
        public DogRaceWay(int seed, TerrainFeatureSettings s, int cycle, int lane)
        {
            Seed = seed;
            _s = s;
            Cycle = cycle;
            Lane = lane;
            Middle = lane * CourseMap.LodgeLanePitch;
            StartZ = SeamZ(cycle);
        }

        /// <summary>Course z of the first sample of cycle's lap.</summary>
        public static double SeamZ(int cycle) => CourseMap.HighCountryZ + cycle * CourseMap.CycleLength + (IceRiverLayout.Start(0) - CourseMap.HighCountryZ) + Seam;

        /// <summary>The cycle whose lap a course z is in.</summary>
        public static int CycleAt(double z) => (int)Math.Floor((z - SeamZ(0)) / CourseMap.CycleLength);

        #region Read

        /// <summary>Course x of the way at z, column sleds to its side, and how it runs: metres across for a metre down.</summary>
        public double X(double z, int column, out double slope)
        {
            double at = (z - StartZ) / Step;
            int i = (int)Math.Floor(at);
            i = Math.Max(0, Math.Min(Count - 2, i));
            double t = Math.Max(0, Math.Min(1, at - i));

            // Through the four samples round it, so that neither the way nor its heading ever jumps
            double b = At(i, column), c = At(i + 1, column);
            double a = i > 0 ? At(i - 1, column) : _above + b - _x[0], d = i + 2 < Count ? At(i + 2, column) : _below + c - _x[Count - 1];
            double m0 = (c - a) * 0.5, m1 = (d - b) * 0.5, t2 = t * t, t3 = t2 * t;
            slope = ((6 * t2 - 6 * t) * (b - c) + (3 * t2 - 4 * t + 1) * m0 + (3 * t2 - 2 * t) * m1) / Step;
            return Middle + (2 * t3 - 3 * t2 + 1) * b + (t3 - 2 * t2 + t) * m0 + (-2 * t3 + 3 * t2) * c + (t3 - t2) * m1;
        }

        private double At(int i, int column)
        {
            if (column == 0) return _x[i];
            float[] beside = _beside[column - FirstColumn];
            return _x[i] + (column < 0 ? -beside[i] : beside[i]);
        }

        #endregion

        #region Worked out

        /// <summary>Works it all out at once.</summary>
        public DogRaceWay Finish()
        {
            while (!Ready) Advance();
            return this;
        }

        /// <summary>Works out the next piece of it: a thousand or so to a lap.</summary>
        public void Advance()
        {
            if (Ready) return;
            if (_work == null) _work = Work();
            if (_work.MoveNext()) return;
            _work = null;
            _ground = null;
            _legs = null;
            _swing = _laid = null;
            _seen = null;
            _costs = _nexts = null;
            _from = null;
            _aside = null;
            _reach = null;
            Ready = true;
        }

        // Everything there is to do, in pieces that take about as long as each other
        private IEnumerator<bool> Work()
        {
            _x = new double[Count];
            _laid = new double[Count];
            _beside = new[] { new float[Count], null, new float[Count], new float[Count] };
            _swing = new double[Count];

            // Clear of everything, on other legs if there is no way through on these
            for (bool through = false; !through;)
            {
                _legs = Legs();
                int same = LayAgain();
                Begin();
                Stuck = 0;
                through = true;
                yield return true;
                for (int i = Math.Max(First, same); i < Count && through; i = _next)
                {
                    // Never a look without one at what lies ahead: a swing may reach far down
                    At(i, 0, Cleared);
                    while (LooksAhead(i)) yield return true;
                    foreach (bool more in Clear(i)) yield return more;
                    if (Stuck == 0 || _sharp) continue;
                    if (_shut.Count >= MostShut || !ShutLeg()) _sharp = true;
                    through = false;
                }
            }

            // Rounder
            Begin();
            for (int i = Math.Max(2, First); i < Count - 2; i++)
            {
                while (LooksAhead(i)) yield return true;
                if (!Bends(i)) continue;
                At(i, Cleared, Rounded);
                i = Round(i);
                yield return true;
            }

            // And how much room there is beside it
            Begin();
            for (int i = First; i < Count; i++)
            {
                while (LooksAhead(i)) yield return true;
                MeasureBeside(i);
                if (!Enough()) continue;
                At(i, Rounded, 1);
                yield return true;
            }
            for (int column = FirstColumn; column <= LastColumn; column++) if (column != 0) Spread(_beside[column - FirstColumn]);
        }

        // Places looked at since the last piece was done, and how many make one
        private const int Piece = 400;
        private int _looked;

        private bool Enough()
        {
            if (_looked < Piece) return false;
            _looked = 0;
            return true;
        }

        private bool Taken(double x, double z, double room)
        {
            _looked++;
            return _ground.Blocked(x, z, room);
        }

        // The first race has nothing behind it: above the boulders before the first river nobody asks
        private int First => Cycle < 0 ? (int)((CourseMap.SectionStart(CourseSection.Boulders, 0) - StartZ) / Step) : 0;

        // From the top again
        private void Begin()
        {
            // The snow gathered the first time down is still known the next: it is kept for as long as the lap is worked at
            if (_ground == null) _ground = new DogRaceGround(Seed, _s, Middle);
        }

        // So many ways through a section are given up for the one beside them
        private const int MostShut = 5;

        // ...and then sharper turns are taken too
        private bool _sharp;

        // The leg the way is stuck on is not taken again. False when it is the only one its section has
        private bool ShutLeg()
        {
            double z = StartZ + _stuckAt * Step;
            foreach (Leg leg in _legs)
            {
                if (z > leg.To + 20) continue;
                if (_shut.Contains(leg.Key)) return false;
                _shut.Add(leg.Key);
                return true;
            }
            return false;
        }

        private int _stuckAt;

        // The strip of snow looked over last. A swing round something may reach far into what comes next, and the look back is as long as the smoothing's
        private const double Ahead = 1200, Back = 200;
        private int _strip = int.MinValue;

        // One strip more, and true, while there is one to look over before the piece from sample i on
        private bool LooksAhead(int i)
        {
            double z = StartZ + i * Step;
            int last = DogRaceGround.StripOf(z + Ahead);
            _strip = Math.Max(_strip, DogRaceGround.StripOf(z - Back) - 1);
            if (_strip >= last) return false;
            if (_ground.LooksUp(_strip + 1)) return true;
            _ground.Gather(++_strip, int.MaxValue);
            return true;
        }

        // The legs laid out, and as much of the way taken over as was cleared on the same ones before. The first sample to go on from
        private int LayAgain()
        {
            var before = (double[])_laid.Clone();
            Lay();
            int same = 0;
            while (same < Count && _laid[same] == before[same]) same++;
            if (same >= Count) same = 0;

            // Not from the middle of a swing
            for (int k = _swings.Count - 1; k >= 0; k--) if (_swings[k].b >= same) same = Math.Min(same, _swings[k].a);
            _swings.RemoveAll(swing => swing.b >= same);
            Array.Copy(_laid, same, _x, same, Count - same);
            return same;
        }

        private readonly List<(int a, int b)> _swings = new List<(int a, int b)>();

        // The legs, each eased into the next
        private void Lay()
        {
            // A little more than the lap: the laps above and below it run on the same two banks, and so the smoothing and the headings of all meet
            const int Pad = 8;
            int leg = 0, count = Count + 2 * Pad;
            var laid = new double[count];
            for (int i = 0; i < count; i++)
            {
                double z = StartZ + (i - Pad) * Step;
                while (leg + 1 < _legs.Count && z >= _legs[leg + 1].From) leg++;
                double x = _legs[leg].X(z);
                if (leg + 1 < _legs.Count && z > _legs[leg].To)
                {
                    double w = Eased((z - _legs[leg].To) / (_legs[leg + 1].From - _legs[leg].To));
                    x += (_legs[leg + 1].X(z) - x) * w;
                }
                laid[i] = x - Middle;
            }

            // The kinks in the layouts' own lines, taken off
            var smooth = new double[count];
            for (int pass = 0; pass < 2; pass++)
            {
                for (int i = 0; i < count; i++)
                {
                    int reach = Math.Min(3, Math.Min(i, count - 1 - i));
                    double sum = 0;
                    for (int k = -reach; k <= reach; k++) sum += laid[i + k];
                    smooth[i] = sum / (2 * reach + 1);
                }
                Array.Copy(smooth, laid, count);
            }
            Array.Copy(laid, Pad, _laid, 0, Count);
            _above = laid[Pad - 1];
            _below = laid[Pad + Count];
        }

        // From 0 to 1: level at both ends, a straight run between
        private static double Eased(double t)
        {
            if (t <= 0) return 0;
            if (t >= 1) return 1;
            double most = 1 / (1 - Turn);
            if (t < Turn) return most * t * t / (2 * Turn);
            if (t > 1 - Turn) return 1 - most * (1 - t) * (1 - t) / (2 * Turn);
            return most * (t - Turn * 0.5);
        }

        #endregion

        #region The legs

        // One way after another down the lap, of all there are the ones that turn the least
        private List<Leg> Legs()
        {
            int c = Cycle, next = Cycle + 1;
            var stages = new List<List<Leg>>();
            int side = c < 0 ? 0 : SideOf(Seed, c, Lane);
            if (c >= 0)
            {
                stages.Add(One(BankLeg(c, side)));
                stages.Add(One(Of("lake", CourseSection.Lake, c, 110, 1120, z => LakeLayout.SafeX(Seed, Middle, z))));
                stages.Add(Gullies(c));
                stages.Add(Lanes(c));
                for (int row = 0; row < CliffTerraces.Rows; row++) stages.Add(Channels(c, row));
                stages.Add(new List<Leg> { Park(c, -29), Park(c, 29), Park(c, -18), Park(c, 18), Park(c, -36), Park(c, 36) });
                LodgePlan plan = LodgeLayout.PlanAt(Seed, c, Lane);
                stages.Add(One(Of("lodge", CourseSection.Lodge, c, 84, 640, z => plan.CentreX + plan.Side * ThroughLodge(z - plan.StartZ))));
                double street = ResortLayout.StreetX(ResortLayout.StreetOf(Middle));
                stages.Add(new List<Leg> { Resort(c, street - 11.2), Resort(c, street + 11.2), Resort(c, street - 32), Resort(c, street + 32) });
                stages.Add(Alleys(next));
                stages.Add(Ice(next));
            }
            stages.Add(One(Drive(next)));
            stages.Add(Creeks(next));
            stages.Add(One(BankLeg(next, SideOf(Seed, next, Lane))));
            return Gentlest(stages);
        }

        /// <summary>The side of cycle's river the race runs down: -1 or 1.</summary>
        public static int SideOf(int seed, int cycle, int lane)
        {
            var way = new DogRaceWay(seed, null, cycle - 1, lane);
            List<Leg> legs = way.Gentlest(new List<List<Leg>>
            {
                One(way.Drive(cycle)), way.Creeks(cycle), new List<Leg> { way.BankLeg(cycle, -1), way.BankLeg(cycle, 1) }
            });
            return legs[2].X(IceRiverLayout.Start(cycle)) < way.Middle ? -1 : 1;
        }

        private static List<Leg> One(Leg leg) => new List<Leg> { leg };

        private static Leg Of(string name, CourseSection section, int cycle, double from, double to, Func<double, double> x)
        {
            double start = CourseMap.SectionStart(section, cycle);
            return new Leg { Name = name, From = start + from, To = start + to, X = x, Key = (int)((start + from) * 1000 + Math.Round(x(start + from)) % 1000) };
        }

        private Leg BankLeg(int cycle, int side)
        {
            double start = IceRiverLayout.Start(cycle);
            return Of("bank", CourseSection.IceRiver, cycle, 20, 2186, z => IceRiverLayout.LineX(Seed, cycle, Lane, z - start) + side * Bank);
        }

        private List<Leg> Gullies(int cycle)
        {
            var found = new List<Leg>();
            double top = CourseMap.SectionStart(CourseSection.Couloir, cycle);
            int middle = CourseMap.TryGetGully(Seed, Middle, top + 400, out CouloirGully near) ? near.Index : 0;
            for (int index = middle - 1; index <= middle + 1; index++)
            {
                int gully = index;
                found.Add(Of("gully", CourseSection.Couloir, cycle, 150, 1290, z => CourseMap.GullyCentreX(Seed, cycle, gully, z)));
            }
            return found;
        }

        private List<Leg> Lanes(int cycle)
        {
            var found = new List<Leg>();
            double top = CourseMap.SectionStart(CourseSection.TreeLine, cycle);
            int middle = CourseMap.LaneAt(Seed, cycle, Middle, top + 200);
            for (int m = middle - 4; m <= middle + 4; m++)
            {
                int module = m;
                if (SnowTunnelLayout.TryGet(Seed, SnowTunnelPlace.TreeLine, cycle, module, out _)) continue;
                found.Add(Of("trees", CourseSection.TreeLine, cycle, 40, 1316, z => CourseMap.LaneCentreX(Seed, cycle, module, z)));
            }
            return found;
        }

        private List<Leg> Channels(int cycle, int row)
        {
            var found = new List<Leg>();
            double lip = CliffTerraces.RowV(row);
            int near = CliffTerraces.WayBefore(Seed, cycle, row, Middle);
            for (int index = near - 3; index <= near + 4; index++)
            {
                // Below the last of them lie the bowls of the ski jumps: past those before going over to the park
                CliffWay way = CliffTerraces.Way(Seed, cycle, row, index);
                if (way.Kind != CliffWayKind.Channel) continue;
                double x = way.X;
                found.Add(Of("cliff", CourseSection.Cliffs, cycle, lip - CliffTerraces.MostChannel - 14, lip + (row == SkiJumpLayout.Row ? 262 : 28), z => x));
            }
            return found;
        }

        private Leg Park(int cycle, double u) => Of("park", CourseSection.TrickPark, cycle, 90, 700, z => Middle + u);
        private Leg Resort(int cycle, double x) => Of("resort", CourseSection.Resort, cycle, 24, 750, z => x);

        private List<Leg> Alleys(int cycle)
        {
            var found = new List<Leg>();
            int near = TownAlley.AlleyAt(Seed, cycle, Middle);
            for (int alley = near - 2; alley <= near + 2; alley++)
            {
                double x = TownAlley.CentreX(Seed, cycle, alley);
                found.Add(Of("town", CourseSection.Town, cycle, 14, TownLayout.LastBlockEnd + 6, z => x));
            }
            return found;
        }

        private List<Leg> Ice(int cycle)
        {
            var found = new List<Leg>();
            double top = CourseMap.SectionStart(CourseSection.Glacier, cycle);
            double end = GlacierLayout.FieldEnd(Seed, GlacierLayout.BandOf(top + 10)) - top;
            int near = (int)Math.Round(Middle / SnowTunnelLayout.GlacierPitch);
            for (int line = near - 2; line <= near + 2; line++)
            {
                if (SnowTunnelLayout.TryGet(Seed, SnowTunnelPlace.Glacier, cycle, line, out _)) continue;
                double x = line * SnowTunnelLayout.GlacierPitch;
                found.Add(Of("ice", CourseSection.Glacier, cycle, 60, end - 60, z => x));
            }
            return found;
        }

        private Leg Drive(int cycle)
        {
            double top = CourseMap.SectionStart(CourseSection.LightShow, cycle);
            int lane = LightShowLayout.LaneOf(Middle);
            return Of("lights", CourseSection.LightShow, cycle, 70, 936, z => LightShowLayout.LaneX(lane) + LightShowLayout.DriveU(Seed, cycle, lane, z - top));
        }

        private List<Leg> Creeks(int cycle)
        {
            var found = new List<Leg>();
            double top = CourseMap.SectionStart(CourseSection.Boulders, cycle);
            int near = BoulderCreeks.NearestCreek(Seed, cycle, Middle, 400);
            for (int n = near - 2; n <= near + 2; n++)
            {
                int creek = n;
                found.Add(Of("creek", CourseSection.Boulders, cycle, 64, 852, z => BoulderCreeks.CreekX(Seed, cycle, creek, z - top)));
            }
            return found;
        }

        // Through the lodge down the hall, past the fire on one side and out by the coffee: metres into the section, and to the plan's right
        private static readonly double[] LodgeV = { 0, 60, 300, 334, 345, 470, 500, 640, 760 };
        private static readonly double[] LodgeX = { 0, -2, -2, -5, -3.5, -3.5, -2, 0, 0 };

        private static double ThroughLodge(double v)
        {
            if (v <= LodgeV[0]) return LodgeX[0];
            for (int i = 1; i < LodgeV.Length; i++)
            {
                if (v < LodgeV[i]) return LodgeX[i - 1] + (LodgeX[i] - LodgeX[i - 1]) * TerrainFeatures.Smooth(LodgeV[i - 1], LodgeV[i], v);
            }
            return LodgeX[LodgeX.Length - 1];
        }

        // The set that turns the least, one leg of each stage
        private List<Leg> Gentlest(List<List<Leg>> stages)
        {
            var cost = new double[stages.Count][];
            var from = new int[stages.Count][];
            for (int k = 0; k < stages.Count; k++)
            {
                cost[k] = new double[stages[k].Count];
                from[k] = new int[stages[k].Count];
                for (int j = 0; j < stages[k].Count; j++)
                {
                    Leg to = stages[k][j];
                    double off = (to.X(to.From) - Middle) / 400, shut = _shut.Contains(to.Key) ? 100 : 0;
                    cost[k][j] = k > 0 ? double.MaxValue : 0;
                    for (int i = 0; k > 0 && i < stages[k - 1].Count; i++)
                    {
                        Leg last = stages[k - 1][i];
                        double lean = (to.X(to.From) - last.X(last.To)) / (to.From - last.To), all = cost[k - 1][i] + lean * lean + lean * lean * lean * lean * 100 + off * off * 0.05 + shut;
                        if (all >= cost[k][j]) continue;
                        cost[k][j] = all;
                        from[k][j] = i;
                    }
                }
            }
            int at = 0, stage = stages.Count - 1;
            for (int j = 1; j < cost[stage].Length; j++) if (cost[stage][j] < cost[stage][at]) at = j;
            var chosen = new List<Leg>();
            for (; stage >= 0; at = from[stage][at], stage--) chosen.Insert(0, stages[stage][at]);
            return chosen;
        }

        /// <summary>The legs taken, for whoever looks into it: name, first and last course z.</summary>
        public string Describe()
        {
            string text = _shut.Count + " shut; ";
            foreach (Leg leg in Legs()) text += leg.Name + " " + (leg.X(leg.From) - Middle).ToString("0") + ".." + (leg.X(leg.To) - Middle).ToString("0") + "; ";
            return text;
        }

        #endregion

        #region Round what stands in the way

        // True at sample i with a swing of so much: on something, or too near it
        private bool Blocked(int i, double swing, double room) => Blocked(i, swing, swing, swing, room);

        // The same with the swings of the samples above and below it told apart. A trunk is thinner than the way from sample to sample is long, so it is
        // looked for a third of the way to both of them too
        private bool Blocked(int i, double above, double swing, double below, double room)
        {
            double x = Middle + _x[i] + swing, z = StartZ + i * Step;
            if (Taken(x, z, room)) return true;
            double up = i > 0 ? _x[i - 1] + above - _x[i] - swing : 0, down = i + 1 < Count ? _x[i + 1] + below - _x[i] - swing : 0;
            double lean = (down - up) / 6, bend = (down + up) / 18;
            return Taken(x + bend - lean, z - Step / 3, room) || Taken(x + bend + lean, z + Step / 3, room);
        }

        // Looks at samples from the given one on until there was something to swing the way round, and does. The next to look at is _next's
        private IEnumerable<bool> Clear(int from)
        {
            _next = Math.Min(Count, from + 16);
            int i = from;
            while (i < _next && !Blocked(i, 0, Room)) i++;
            if (i == _next)
            {
                if (Enough()) yield return true;
                yield break;
            }

            // The last of it that is blocked before the way has been clear for the length of a swing
            int last = i;
            for (int k = i + 1; k < Count && k <= last + Lead; k++) if (Blocked(k, 0, Room)) last = k;
            _next = last + 1;
            int a = Math.Max(1, i - Lead), b = Math.Min(Count - 2, last + Lead);
            double widest = Widest(CourseMap.SectionAt(StartZ + i * Step));
            int cells = (b - a + 1) * 7 * Wide;
            if (_seen == null || _seen.Length < cells) _seen = new byte[cells + cells / 2];
            foreach (double room in Rooms)
            {
                Array.Clear(_seen, 0, cells);
                foreach (double swing in Swings)
                {
                    if (swing > widest) continue;
                    foreach (bool more in Swing(a, b, swing, room, 4)) yield return more;
                    if (_round) yield break;
                }
            }

            // Slower, but through
            if (_sharp)
            {
                foreach (bool more in Swing(a, b, Math.Min(28, widest), Rooms[Rooms.Length - 1], 7)) yield return more;
                if (_round) yield break;
            }
            if (Stuck == 0) _stuckAt = i;
            Stuck += (last - i + 1) * (int)Step;
        }

        private int _next;
        private bool _round;

        // What was looked at for the swings tried so far, at every sample and at the two thirds of the way down to it: 1 free, 2 not
        // (there on a grid three times as fine, as a swing leans by whole cells from sample to sample)
        private const int MostHalf = (int)(56 / Grid), Wide = 2 * MostHalf + 1;
        private byte[] _seen;

        // Nothing is gained by looking for a way past the walls of a gully or a house
        private static double Widest(CourseSection section) => section == CourseSection.Lodge ? 14 : section == CourseSection.Couloir ? 28 : 56;

        // Whether a swing is on something a third of the way (1), two thirds (2) or all the way (3) from the sample above row's to it: so many cells aside
        // there, or for the first two so many thirds of one
        private bool Seen(int a, int row, int third, int aside, double room)
        {
            int at = row * 7 * Wide + (third == 3 ? MostHalf + aside : ((third * 3) - 2) * Wide + 3 * MostHalf + 1 + aside);
            if (_seen[at] == 0)
            {
                int i = a + row;
                double x = _x[i], z = StartZ + (i - 1 + third / 3.0) * Step;
                if (third < 3)
                {
                    double t = third / 3.0, b = _x[i - 1], c = _x[i];
                    x = b + (c - b) * t - t * (1 - t) * 0.25 * ((i > 1 ? _x[i - 2] : b) - b - c + (i + 1 < Count ? _x[i + 1] : c));
                }
                _seen[at] = (byte)(Taken(Middle + x + aside * (third < 3 ? Grid / 3 : Grid), z, room) ? 2 : 1);
            }
            return _seen[at] == 2;
        }

        // The gentlest swing from sample a to b that is nowhere on anything, none at either end, leaning by up to sharp cells from sample to sample. _round
        // says whether there is one so wide
        private IEnumerable<bool> Swing(int a, int b, double most, double room, int sharp)
        {
            int n = b - a + 1, half = (int)(most / Grid), wide = 2 * half + 1;
            _round = false;
            int leans = 2 * sharp + 1, bend = sharp / 2;
            int states = wide * leans;
            float[] cost = Sized(ref _costs, states), next = Sized(ref _nexts, states);
            sbyte[] from = Sized(ref _from, n * states);
            for (int k = 0; k < states; k++) cost[k] = float.MaxValue;
            cost[half * leans + sharp] = 0;
            for (int row = 1; row < n; row++)
            {
                int i = a + row;
                for (int k = 0; k < states; k++) next[k] = float.MaxValue;
                double run = (_x[i] - _x[i - 1]) / Step;
                bool any = false;
                for (int w = 0; w < wide; w++)
                {
                    // The way itself is good wherever it is clear at all: a swing begins and ends on it
                    if (row == n - 1 && w != half || Seen(a, row, 3, w - half, w == half ? Room : room)) continue;
                    for (int lean = -sharp; lean <= sharp; lean++)
                    {
                        int before = w - lean;
                        if (before < 0 || before >= wide) continue;
                        float best = float.MaxValue;
                        int bestLean = 0;
                        for (int old = Math.Max(-sharp, lean - bend); old <= Math.Min(sharp, lean + bend); old++)
                        {
                            float c = cost[before * leans + old + sharp];
                            if (c == float.MaxValue) continue;
                            c += 6f * (lean - old) * (lean - old);
                            if (c >= best) continue;
                            best = c;
                            bestLean = old;
                        }
                        if (best == float.MaxValue) continue;
                        int near = 3 * (w - half) - 2 * lean, far = 3 * (w - half) - lean;
                        if (Seen(a, row, 1, near, near == 0 ? Room : room) || Seen(a, row, 2, far, far == 0 ? Room : room)) continue;
                        double slope = Math.Abs(run + lean * Grid / Step), off = (w - half) * Grid;
                        next[w * leans + lean + sharp] = best + (float)(0.02 * off * off + lean * lean + (slope > 0.4 ? 600 * (slope - 0.4) * (slope - 0.4) : 0));
                        from[(row * wide + w) * leans + lean + sharp] = (sbyte)bestLean;
                        any = true;
                    }
                }
                if (!any) yield break;
                if (Enough()) yield return true;
                float[] swap = cost;
                cost = next;
                next = swap;
            }

            int at = half, end = sharp;
            for (int lean = 0; lean < leans; lean++) if (cost[half * leans + lean] < cost[half * leans + end]) end = lean;
            if (cost[half * leans + end] == float.MaxValue) yield break;
            double[] swing = Sized(ref _aside, n);
            swing[0] = 0;
            for (int row = n - 1, lean = end - sharp; row > 0; row--)
            {
                swing[row] = (at - half) * Grid;
                int old = from[(row * wide + at) * leans + lean + sharp];
                at -= lean;
                lean = old;
            }

            // Rounded off, everywhere as far as there is room for it
            int[] reach = Sized(ref _reach, n);
            for (int row = 0; row < n; row++) reach[row] = MostRounded;
            for (int turn = 0; turn <= 3 * MostRounded; turn++)
            {
                for (int row = 0; row < n; row++)
                {
                    double sum = 0, weight = 0;
                    for (int k = -reach[row]; k <= reach[row]; k++)
                    {
                        double w = reach[row] + 1 - Math.Abs(k);
                        sum += w * (row + k < 0 || row + k >= n ? 0 : swing[row + k]);
                        weight += w;
                    }
                    _swing[row] = sum / weight;
                }
                bool clear = true;
                for (int row = 0; row < n; row++)
                {
                    if (!Blocked(a + row, row > 0 ? _swing[row - 1] : 0, _swing[row], row + 1 < n ? _swing[row + 1] : 0, Least)) continue;
                    clear = false;
                    for (int k = Math.Max(0, row - 1); k <= Math.Min(n - 1, row + 1); k++) reach[k] = Math.Max(0, reach[k] - 1);
                    row++;
                }
                if (Enough()) yield return true;
                if (!clear) continue;
                for (int row = 0; row < n; row++) _x[a + row] += _swing[row];
                _swings.Add((a, b));
                _round = true;
                yield break;
            }
        }

        // What a swing is worked out in, kept for the next one
        private float[] _costs, _nexts;
        private sbyte[] _from;
        private double[] _aside;
        private int[] _reach;

        private static T[] Sized<T>(ref T[] kept, int count)
        {
            if (kept == null || kept.Length < count) kept = new T[count + count / 2];
            return kept;
        }

        // A swing's corners are the mean of so many samples to either side
        private const int MostRounded = 5;

        // Where it still turns sharply it is drawn out like a bent lath, as far as there is room for it
        private const double Sharp = 0.012;

        // The bend at sample i and those right below it. The last sample it was drawn out to
        private int Round(int i)
        {
            int a = Math.Max(2, i - 8), last = i;
            for (int k = i + 1; k < Count - 2 && k <= last + 8; k++) if (Bends(k)) last = k;
            int b = Math.Min(Count - 3, last + 8);
            for (int turn = 0; turn < 40; turn++)
            {
                double most = 0;
                for (int k = a; k <= b; k++)
                {
                    double move = (4 * (_x[k - 1] + _x[k + 1]) - _x[k - 2] - _x[k + 2]) / 6 - _x[k];
                    if (Math.Abs(move) < 0.004 || Blocked(k, 0, move, 0, Least) || Blocked(k - 1, 0, 0, move, Least) || Blocked(k + 1, move, 0, 0, Least)) continue;
                    _x[k] += move;
                    most = Math.Max(most, Math.Abs(move));
                }
                if (most < 0.01) break;
            }
            return b;
        }

        private bool Bends(int i) => Math.Abs(_x[i - 1] - 2 * _x[i] + _x[i + 1]) > Sharp * Step * Step;

        #endregion

        #region Beside each other

        // How far to either side of the way there is nothing, as far as the outermost sled would be
        private void MeasureBeside(int i)
        {
            const double Look = 0.9, Spare = 0.12;
            for (int side = -1; side <= 1; side += 2)
            {
                double most = side < 0 ? Beside : 2 * Beside, clear = OnBank(StartZ + i * Step) && !Blocked(i, side * Beside, Room) ? Beside : 0;
                while (clear < most - 1e-3 && !Blocked(i, side * (clear + Look + Spare), Room)) clear += Look;
                if (side < 0) _beside[0][i] = (float)clear;
                else
                {
                    _beside[2][i] = (float)Math.Min(Beside, clear);
                    _beside[3][i] = (float)clear;
                }
            }
        }

        // At the head of the lap's last river a pole of its board stands between two columns: a sled goes by it at its full distance, or in the middle
        private void Spread(float[] beside)
        {
            Ease(beside);
            double pole = CourseMap.SectionStart(CourseSection.IceRiver, Cycle + 1) + DogRaceGround.SignPoleV;
            int from = (int)((pole - StartZ - 8) / Step), to = from + 5;
            bool full = true;
            for (int i = from; i <= to; i++) full &= beside[i] > Beside - 0.1;
            if (full) return;
            for (int i = from; i <= to; i++) beside[i] = 0;
            Ease(beside);
        }

        // On the bank from the row of the start on every column has its own way, whatever stands between them
        private static bool OnBank(double z)
        {
            CourseSpan at = CourseMap.SpanAt(z);
            return at.Section == CourseSection.IceRiver && z > at.Start + 12 && z < at.Start + DogRaceGround.RiverOpenFrom;
        }

        // Never wider than there is room, and never drawing in or out in a hurry
        private static void Ease(float[] beside)
        {
            const float Most = (float)(Merge * Step);
            for (int i = 1; i < Count; i++) beside[i] = Math.Min(beside[i], beside[i - 1] + Most);
            for (int i = Count - 2; i >= 0; i--) beside[i] = Math.Min(beside[i], beside[i + 1] + Most);

            // The least of the nearest, and then their mean: rounder, and still nowhere wider
            var least = new float[Count];
            for (int i = 0; i < Count; i++)
            {
                float low = beside[i];
                for (int k = Math.Max(0, i - 2); k <= Math.Min(Count - 1, i + 2); k++) low = Math.Min(low, beside[k]);
                least[i] = low;
            }
            for (int i = 0; i < Count; i++)
            {
                int reach = Math.Min(2, Math.Min(i, Count - 1 - i));
                float sum = 0;
                for (int k = -reach; k <= reach; k++) sum += least[i + k];
                beside[i] = sum / (2 * reach + 1);
            }
        }

        #endregion
    }
}
