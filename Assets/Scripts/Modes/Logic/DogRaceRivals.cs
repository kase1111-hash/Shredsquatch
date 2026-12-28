using System;
using Shredsquatch.Core;
using Shredsquatch.Terrain;

namespace Shredsquatch.Modes
{
    /// <summary>What has gone wrong for a rival.</summary>
    public enum DogRaceSlip
    {
        None = 0,
        /// <summary>The team has pulled two ways, and the lines are in a knot.</summary>
        Tangle = 1,
        /// <summary>The sled has tipped on to one runner.</summary>
        Tip = 2,
        /// <summary>The dogs have smelled something.</summary>
        Nosy = 3
    }

    /// <summary>One rival, as it is now. Course metres.</summary>
    public struct DogRaceRival
    {
        /// <summary>Its sled, the runners under the musher. The team runs before it, up to DogRaceRivals.TeamLength further down.</summary>
        public double X, Z;

        /// <summary>Over the snow (km/h).</summary>
        public double Kmh;

        /// <summary>The way it goes: degrees off straight down the hill, to +x more than 0.</summary>
        public double Heading;

        /// <summary>The column of the way it rides in or is on its way to.</summary>
        public int Column;

        /// <summary>What is wrong, and for how many more seconds.</summary>
        public DogRaceSlip Slip;
        public double SlipLeft;

        /// <summary>It would be quicker, but for a sled in front.</summary>
        public bool Held;

        /// <summary>Rides since the start, and stands before it.</summary>
        public bool Riding;
    }

    /// <summary>
    /// The three rivals of a dogsled race. Each comes down the race's way (DogRaceLine) in a column of its own, at the pace each section is ridden at,
    /// a little quicker or slower by its own form there, and now and then makes a small mistake. A rival behind the rider finds a little more, one
    /// well ahead lets up a little. They never run into each other nor through the rider: where there is no room beside somebody they come to be
    /// behind them, and go by where there is.
    ///
    /// The dice are functions of the seed, the lap and the section, so the same race ridden the same way is the same race. Allocates nothing after
    /// Begin. Engine-free.
    /// </summary>
    public sealed class DogRaceRivals
    {
        public const int SaltForm = 810, SaltSlip = 811, SaltSlipAt = 812, SaltSlipKind = 813, SaltOrder = 814;

        /// <summary>From the runners to the leading dog's nose (m).</summary>
        public const double TeamLength = 9;

        /// <summary>A sled behind another keeps so far back (m), and beside each other two are this far apart or more.</summary>
        public const double Behind = TeamLength + 2.5, Apart = 2.4;

        // Nearer than this one of them is beside the other's team, and not behind it (m)
        private const double Clear = TeamLength + 0.8;

        // How quick each of the three is, against the pace of a section: one to beat, one to race and one to catch. Who is which is the dice's
        private static readonly double[] Strength = { 1.045, 1.0, 0.95 };

        // Metres behind or ahead of the rider at which a rival has let up or found all it will, and none of it nearer than so much
        private const double BandFull = 600, BandFrom = 40;

        // Nobody further ahead than this is anything to them (m)
        private const double Seen = 60;

        // m/s2, and metres across a second when it changes its column
        private const double PickUp = 2.2, Brake = 4.5, Shift = 2.6;

        // A slip: how long it lasts, and the share of its pace a sled has then
        private const double SlipLeast = 3, SlipMost = 7, SlipPace = 0.5;

        // Behind a rider who hardly moves this long, a rival goes round him wherever it can
        private const double Patience = 1.5;

        private const double LongestStep = 0.1;

        // Out of the gate everybody goes straight on past the poles below it (m into the river's section)
        private const double StraightOut = 56;

        private readonly DogRaceRival[] _rivals = new DogRaceRival[DogRaceRules.Rivals];
        private readonly double[] _off = new double[DogRaceRules.Rivals], _strength = new double[DogRaceRules.Rivals], _waited = new double[DogRaceRules.Rivals];
        private readonly int[] _slipped = new int[DogRaceRules.Rivals], _round = new int[DogRaceRules.Rivals];
        private int _seed, _lane, _cycle;
        private double _startZ;
        private TerrainFeatureSettings _s;
        private DogRaceLevel _level = DogRaceLevel.Normal;
        private bool _gone;

        public DogRaceRival this[int rival] => _rivals[rival];

        /// <summary>The column a rival keeps to when nobody is in its way: they stand so at the start, and ride so.</summary>
        public static int HomeColumn(int rival) => rival - 1;

        /// <summary>What a section is ridden at on Normal, on a first lap (km/h).</summary>
        public static double PaceOf(CourseSection section)
        {
            switch (section)
            {
                case CourseSection.IceRiver: return 65;
                case CourseSection.Lake: return 60;
                case CourseSection.Couloir: return 58;
                case CourseSection.TreeLine: return 55;
                case CourseSection.Cliffs: return 60;
                case CourseSection.TrickPark: return 62;
                case CourseSection.Lodge: return 50;
                case CourseSection.Resort: return 58;
                case CourseSection.Town: return 58;
                case CourseSection.Glacier: return 66;
                case CourseSection.LightShow: return 60;
                default: return 61;
            }
        }

        /// <summary>They stand in the row at cycle's river.</summary>
        public void Begin(int seed, TerrainFeatureSettings s, int cycle, int lane, Difficulty difficulty)
        {
            Know(seed, s, cycle, lane, difficulty);
            DogRacePlace place = DogRaceStart.At(seed, cycle, lane);
            for (int i = 0; i < _rivals.Length; i++)
            {
                _rivals[i] = new DogRaceRival { X = place.RivalX(i), Z = place.RowZ, Column = HomeColumn(i) };
                _off[i] = _rivals[i].X - DogRaceLine.XAt(seed, s, lane, place.RowZ);
            }
        }

        // Which race it is, and who is how quick in it
        private void Know(int seed, TerrainFeatureSettings s, int cycle, int lane, Difficulty difficulty)
        {
            _seed = seed;
            _s = s;
            _cycle = cycle;
            _lane = lane;
            _level = DogRaceLevel.For(difficulty);
            _gone = false;
            _startZ = IceRiverLayout.Start(cycle);
            int first = (int)(TerrainFeatures.Hash(seed, cycle, lane, SaltOrder) % 6);
            for (int i = 0; i < _rivals.Length; i++)
            {
                // One of the six orders there are
                int rank = (first & 1) == 0 ? (i + first / 2) % 3 : (5 - i - first / 2) % 3;
                _strength[i] = Strength[rank];
                _waited[i] = 0;
                _slipped[i] = -1;
                _round[i] = 0;
            }
        }

        /// <summary>Writes down where they are, for a run that is cut off.</summary>
        public void Keep(KeptRace race)
        {
            race.RivalZ = new double[_rivals.Length];
            race.RivalOff = (double[])_off.Clone();
            race.RivalKmh = new double[_rivals.Length];
            race.RivalSlipped = (int[])_slipped.Clone();
            for (int i = 0; i < _rivals.Length; i++)
            {
                race.RivalZ[i] = _rivals[i].Z;
                race.RivalKmh[i] = _rivals[i].Kmh;
            }
        }

        /// <summary>
        /// Puts them back where Keep found them, in place of Begin, for the race that began at the kept one's first river. False when it makes no sense:
        /// Begin then. It asks for the way where they are, so only once that is ready.
        /// </summary>
        public bool Restore(int seed, TerrainFeatureSettings s, int lane, Difficulty difficulty, KeptRace race)
        {
            int count = _rivals.Length;
            if (race?.RivalZ == null || race.RivalZ.Length != count || race.RivalOff == null || race.RivalOff.Length != count
                || race.RivalKmh == null || race.RivalKmh.Length != count || race.RivalSlipped == null || race.RivalSlipped.Length != count || race.Cycle < 0) return false;
            double start = IceRiverLayout.Start(race.Cycle);
            for (int i = 0; i < count; i++)
            {
                if (!(race.RivalZ[i] >= start) || !(race.RivalZ[i] < 1e7) || !(Math.Abs(race.RivalOff[i]) < 60) || !(race.RivalKmh[i] >= 0 && race.RivalKmh[i] < 200)) return false;
            }
            Know(seed, s, race.Cycle, lane, difficulty);
            for (int i = 0; i < count; i++)
            {
                DogRaceLine.TryAt(_seed, _s, _lane, race.RivalZ[i], 0, out double middle, out double slope);
                _off[i] = race.RivalOff[i];
                _slipped[i] = race.RivalSlipped[i];
                _rivals[i] = new DogRaceRival
                {
                    Z = race.RivalZ[i], X = middle + _off[i], Kmh = race.RivalKmh[i], Heading = Math.Atan(slope) * 180 / Math.PI, Column = HomeColumn(i), Riding = true
                };
            }
            _gone = true;
            return true;
        }

        /// <summary>A sled has run into this one: it drops to so much of its speed.</summary>
        public void Bumped(int rival, double keeps)
        {
            _rivals[rival].Kmh *= Math.Max(0, Math.Min(1, keeps));
        }

        /// <summary>
        /// Nobody is ever further off the rider than this, down the course or back up it (m): most of a lap, so that a race never needs the way of more
        /// laps than DogRaceLine keeps. Who is so far ahead waits there, and who is left so far behind is brought up, all of it far out of sight.
        /// </summary>
        public static double Furthest => 0.85 * DogRaceRules.LapLength;

        /// <summary>A rival's course z, brought within Furthest of the rider's, no two of them to the same place.</summary>
        public static double InReach(int rival, double z, double riderZ)
        {
            double apart = rival * 2 * Behind;
            return Math.Max(riderZ - Furthest - apart, Math.Min(riderZ + Furthest + apart, z));
        }

        /// <summary>GO.</summary>
        public void Go() => _gone = true;

        /// <summary>Time passes, with the rider's sled at (riderX, riderZ) at riderKmh.</summary>
        public void Step(double dt, double riderX, double riderZ, double riderKmh)
        {
            if (!_gone || !(dt > 0)) return;
            dt = Math.Min(dt, 1);
            int steps = (int)Math.Ceiling(dt / LongestStep);

            // Everybody is told by how far they are off the way where they are: across a slope that is not what they are apart in x
            double riderOff = riderX - DogRaceLine.XAt(_seed, _s, _lane, riderZ);
            for (int k = 0; k < steps; k++)
            {
                for (int i = 0; i < _rivals.Length; i++) Ride(i, dt / steps, riderOff, riderZ, riderKmh);
            }
        }

        #region One of them

        private void Ride(int i, double dt, double riderOff, double riderZ, double riderKmh)
        {
            ref DogRaceRival rival = ref _rivals[i];
            rival.Riding = true;
            if (rival.Z < riderZ) rival.Z = InReach(i, rival.Z, riderZ);
            if (!DogRaceLine.TryAt(_seed, _s, _lane, rival.Z, 0, out double middle, out double slope)) return;

            double wanted = Pace(i, ref rival, dt, riderZ);
            double run = DogRaceRules.CourseSpeed(1, slope, rival.Z);       // metres of course a second for a km/h
            Room(i, in rival, riderOff, riderZ, riderKmh * run, out double ahead, out double aheadRun, out bool rider, out bool here, out int column);

            // Behind somebody: no nearer than Behind, and no quicker than would come to that
            rival.Held = false;
            double most = double.MaxValue, gap = ahead - Behind;
            if (ahead < Seen)
            {
                double hold = gap <= 0 ? aheadRun * (here ? 0.6 : 0.75) : aheadRun + 0.8 * gap;
                if (hold < wanted * run)
                {
                    rival.Held = true;
                    wanted = hold / run;
                }

                // Whoever comes into its way right before it is not run into either: from there on the gap only grows
                if (here) most = Math.Max(0, gap) + aheadRun * dt * (gap > 0 ? 1 : 0.9);
            }
            _waited[i] = rival.Held && rider && riderKmh < 12 ? _waited[i] + dt : 0;

            // To its column, or round whoever sits in the way, and back only when it is by
            if (_waited[i] > Patience && _round[i] == 0) _round[i] = SideRound(riderOff, _off[i]);
            else if (rival.Z > riderZ + 3 || riderZ > rival.Z + Seen) _round[i] = 0;
            double target = _round[i] != 0 ? riderOff + _round[i] * (Apart + 0.1) : DogRaceLine.XAt(_seed, _s, _lane, rival.Z, column) - middle;
            if (rival.Z < _startZ + StraightOut) target = HomeColumn(i) * DogRaceWay.Beside;
            rival.Column = column;
            double to = _off[i] + Math.Max(-Shift * dt, Math.Min(Shift * dt, target - _off[i]));
            if (Free(i, to, rival.Z, riderOff, riderZ)) _off[i] = to;

            double kmh = rival.Kmh + Math.Max(-Brake * 3.6 * dt, Math.Min(PickUp * 3.6 * dt, wanted - rival.Kmh));
            double step = Math.Min(kmh * run * dt, most);
            if (step < kmh * run * dt) kmh = Math.Min(kmh, step / (run * dt));
            rival.Kmh = Math.Max(0, kmh);
            rival.Z += Math.Max(0, step);
            DogRaceLine.TryAt(_seed, _s, _lane, rival.Z, 0, out middle, out slope);
            rival.X = middle + _off[i];
            rival.Heading = Math.Atan(slope) * 180 / Math.PI;
        }

        // What it would ride at with nobody about
        private double Pace(int i, ref DogRaceRival rival, double dt, double riderZ)
        {
            CourseSpan span = CourseMap.SpanAt(rival.Z);
            int lap = Math.Max(0, DogRaceLapOf(rival.Z) - _cycle), key = span.Cycle * 16 + (int)span.Section, roll = key * 4 + i;
            double form = 1 + 0.05 * (TerrainFeatures.U01(_seed, key, i, SaltForm) - 0.5);
            double pace = PaceOf(span.Section) * _strength[i] * _level.PaceOn(lap) * form;

            // One mistake to a section at most, and none before the start is out of sight
            if (rival.SlipLeft > 0)
            {
                rival.SlipLeft = Math.Max(0, rival.SlipLeft - dt);
                if (rival.SlipLeft == 0) rival.Slip = DogRaceSlip.None;
                pace *= SlipPace;
            }
            else if (_slipped[i] != roll && TerrainFeatures.U01(_seed, key, i, SaltSlip) < _level.Slips
                && rival.Z >= span.Start + (0.25 + 0.6 * TerrainFeatures.U01(_seed, key, i, SaltSlipAt)) * span.Length)
            {
                _slipped[i] = roll;
                double dice = TerrainFeatures.U01(_seed, key, i, SaltSlipKind);
                rival.Slip = dice < 0.4 ? DogRaceSlip.Tangle : dice < 0.7 ? DogRaceSlip.Tip : DogRaceSlip.Nosy;
                rival.SlipLeft = SlipLeast + (SlipMost - SlipLeast) * (dice * 7 % 1);
            }

            if (rival.Z > riderZ + Furthest + i * 2 * Behind) return 0;
            double off = riderZ - rival.Z, much = Math.Max(0, Math.Min(1, (Math.Abs(off) - BandFrom) / (BandFull - BandFrom)));
            pace *= off > 0 ? 1 + _level.Chase * much : 1 - _level.Wait * much;
            return Math.Min(pace, DogRaceLine.SafeKmh(_seed, _s, _lane, rival.Z + rival.Kmh / 3.6));
        }

        // The lap a place on the course is in, by the river it began at
        private static int DogRaceLapOf(double z) => (int)Math.Floor((z - DogRaceRules.LapZ(0)) / DogRaceRules.LapLength);

        // Whoever is ahead in its way (metres, and how fast they run down the course), and the column it takes: its own, or one with nobody in it
        private void Room(int i, in DogRaceRival rival, double riderOff, double riderZ, double riderRun,
            out double ahead, out double aheadRun, out bool rider, out bool here, out int column)
        {
            // Where the columns come together some way on it is already behind whoever will be in its way there
            const double Look = 30, Further = 75;
            ahead = double.MaxValue;
            aheadRun = 0;
            rider = here = false;
            column = HomeColumn(i);
            double best = double.MaxValue, near = DogRaceLine.XAt(_seed, _s, _lane, rival.Z + 4);
            for (int k = DogRaceWay.FirstColumn; k <= DogRaceWay.LastColumn; k++)
            {
                double beside = DogRaceLine.XAt(_seed, _s, _lane, rival.Z + 4, k) - near;
                double cost = Math.Abs(k - HomeColumn(i)) * 1.0 + Math.Abs(beside - _off[i]) * 0.3 + (k > 1 ? 1 : 0);
                if (InTheWay(beside - riderOff, riderZ - rival.Z)) cost += 20;
                for (int j = 0; j < _rivals.Length; j++)
                {
                    if (j != i && InTheWay(beside - _off[j], _rivals[j].Z - rival.Z)) cost += 20;
                }
                if (cost >= best) continue;
                best = cost;
                column = k;
            }

            double own = double.NaN, late = double.NaN;
            for (int j = 0; j < _rivals.Length; j++)
            {
                if (j == i) continue;
                double gap = _rivals[j].Z - rival.Z;
                if (gap < 0 || gap == 0 && j > i || gap > Seen) continue;
                if (double.IsNaN(own))
                {
                    own = DogRaceLine.XAt(_seed, _s, _lane, rival.Z + Look, column);
                    late = DogRaceLine.XAt(_seed, _s, _lane, rival.Z + Further, column);
                }
                bool now = Math.Abs(_off[j] - _off[i]) < Apart;
                if (gap >= ahead) continue;
                if (!now && Math.Abs(DogRaceLine.XAt(_seed, _s, _lane, rival.Z + Look, _rivals[j].Column) - own) >= Apart
                    && Math.Abs(DogRaceLine.XAt(_seed, _s, _lane, rival.Z + Further, _rivals[j].Column) - late) >= Apart) continue;
                ahead = gap;
                here = now;
                aheadRun = _rivals[j].Kmh * DogRaceRules.CourseSpeed(1, 0, rival.Z);
            }
            double toRider = riderZ - rival.Z;
            if (toRider < 0 || toRider > Seen || toRider >= ahead || Math.Abs(_off[i] - riderOff) >= Apart) return;
            ahead = toRider;
            aheadRun = riderRun;
            rider = here = true;
        }

        // Somebody that much to a side and that much further down is in the way of who rides there
        private static bool InTheWay(double across, double down) => down > -Behind && down < 45 && Math.Abs(across) < Apart;

        // Nobody is moved sideways into anybody
        private bool Free(int i, double to, double z, double riderOff, double riderZ)
        {
            if (Math.Abs(riderZ - z) < Clear && Nearer(i, to, riderOff)) return false;
            for (int j = 0; j < _rivals.Length; j++)
            {
                if (j != i && Math.Abs(_rivals[j].Z - z) < Clear && Nearer(i, to, _off[j])) return false;
            }
            return true;
        }

        private bool Nearer(int i, double to, double other) => Math.Abs(to - other) < Apart && Math.Abs(to - other) < Math.Abs(_off[i] - other);

        // The side a rider who sits on the way is gone round: the one toward the middle, or where he is in the middle the one it is on already
        private static int SideRound(double riderOff, double off)
        {
            if (Math.Abs(riderOff) > 1) return riderOff > 0 ? -1 : 1;
            return off < riderOff ? -1 : 1;
        }

        #endregion
    }
}
