using System;
using System.Collections.Generic;
using Shredsquatch.Art;
using Shredsquatch.Core;
using Shredsquatch.Terrain;

namespace Shredsquatch.Modes
{
    /// <summary>What an icicle that can fall is doing.</summary>
    public enum IcicleState
    {
        /// <summary>It hangs, and may never fall.</summary>
        Hanging = 0,
        /// <summary>It has cracked: it shakes, and lets go in a moment.</summary>
        Cracking = 1,
        Falling = 2,
        /// <summary>Its tip is in the bed: it stands there until the rider is past.</summary>
        Standing = 3
    }

    /// <summary>One icicle of a row (IcicleLayout.Rows).</summary>
    public struct FallingIcicle
    {
        public int Id, Row, Variant;
        public IcicleState State;

        /// <summary>Where it hangs and comes down, on the course.</summary>
        public float X;
        public double CourseZ;

        /// <summary>From root to tip, and its radius at the root (m).</summary>
        public float Length, Radius;

        /// <summary>How high its tip is over the bed (m); under 0 once it stands in it.</summary>
        public float Tip;

        /// <summary>m/s down, seconds in its state, seconds it waits after its row has cracked.</summary>
        public float Speed, Age, Delay;

        /// <summary>It is on the way it takes to the bed, or stands there: 0 as it cracks, 1 as it lands. What the ring on the bed is drawn with.</summary>
        public float Closing;

        /// <summary>It goes to pieces as it lands, and is in nobody's way.</summary>
        public bool Brittle;

        // The rider has met it, or is past it
        internal bool Done;
    }

    public enum IcicleOutcome
    {
        /// <summary>The rider met one: a fall.</summary>
        Hit,
        /// <summary>A slow rider bumped into one that stood: it is in pieces, nothing more.</summary>
        Broken,
        /// <summary>It went by, or came down, very close.</summary>
        NearMiss
    }

    public struct IcicleEvent
    {
        public int Id;
        public IcicleOutcome Outcome;
        /// <summary>-1: it was on the rider's left. 1: on their right.</summary>
        public float Side;
    }

    /// <summary>What to tell the rider: with arrows, the side the way past is on; without, the sides icicles come down on.</summary>
    public struct IcicleWarning
    {
        public bool Left, Right, Arrows;
        public bool Any => Left || Right;
    }

    /// <summary>The rider as the icicles need them. X as the world's (the course's own), CourseZ along the course.</summary>
    public struct IcicleRider
    {
        public float X;
        public double CourseZ;
        /// <summary>m/s down the slope and across it, and metres over the bed.</summary>
        public float Speed, LateralSpeed, Altitude;
        public bool Vulnerable;
        /// <summary>In the tunnel under the ice (RiverLevel.Under). On top nothing falls.</summary>
        public bool Under;
    }

    /// <summary>
    /// The icicles that break off the ceiling of the ice river's tunnel and come down in front of the rider. Ahead of them, too far
    /// off to be seen coming, a row of big ones is hung at every place of IcicleLayout.Rows, about where the rider will be. As they come
    /// near, by time and not by distance, some of the row crack, shake for WarnSeconds and let go; they are down MarginSeconds
    /// before the rider is there, and stand in the bed or go to pieces. One of them is on the rider's own line, and beside it there is always a clear lane
    /// 2 x LaneHalf wide that they can reach. In a shower row follows row, and the lanes of one lie in line, so that whoever has
    /// found the way rides through with icicles coming down on both sides of them. Each row can hurt once at most.
    ///
    /// Nothing here is saved, and nothing is left behind. Pure and deterministic from its seed; no engine. IcicleDirector gives them bodies and acts on the events.
    /// </summary>
    public sealed class IcicleSim
    {
        /// <summary>From the crack until it lets go (s), and how fast it falls (m/s2): a little more than real, for ice in a tunnel this high.</summary>
        public const float WarnSeconds = 0.9f, Gravity = 14f;

        /// <summary>A row is hung this far ahead (m).</summary>
        public const float HangAhead = 135f;

        /// <summary>Icicles in a row, metres between two, and how far each may be from its place.</summary>
        public const int RowCount = 6;
        public const float RowStep = 2.8f, Jitter = 0.4f, JitterAlong = 1.2f;

        /// <summary>Their sizes (m).</summary>
        public const float LengthMin = 3f, LengthMax = 4.4f, RadiusShare = 0.15f;

        /// <summary>The most there can be at once: a shower, and a row before and after it.</summary>
        public const int MaxOut = RowCount * (IcicleLayout.ShowerRows + 3);

        /// <summary>The rider's own half width, near enough (m), and the height under which a tip can touch them.</summary>
        public const float RiderHalf = 0.42f, RiderHeight = 1.8f;

        /// <summary>Slower than this (m/s) nobody is hurt by one that stands: it breaks. About 30 km/h.</summary>
        public const float SlowSpeed = 8.4f;

        /// <summary>A pass this much wider than touching is a near miss (m).</summary>
        public const float NearMargin = 1.1f;

        /// <summary>No icicle comes down further out than this from the river's middle (m): so that there is always bed left beside a row.</summary>
        public const float Furthest = 17f;

        /// <summary>How deep it stands in the bed, as a share of its length.</summary>
        public const float Sunk = 0.16f;

        /// <summary>In a shower the lane moves over by this much from one row to the next at most (m).</summary>
        public const float LaneShift = 1.1f;

        // An icicle further off the rider's line than this does not count as on it (m)
        private const float OnLine = 0.35f;

        // The share of the rider's drift that is reckoned with, and for how long at most (s)
        private const float DriftShare = 0.6f, DriftSeconds = 1f;

        // A row is judged by a rider at least this fast (m/s): one who stands is not dropped on
        private const float LeastSpeed = 6f;

        // Past the rider by this much it is gone (m); and gone after so long standing (s)
        private const float Behind = 14f, StandSeconds = 9f;

        // Those beside the rider come down up to this much later than the one in front of them (s)
        private const float LateMost = 0.55f;

        private readonly List<FallingIcicle> _icicles = new List<FallingIcicle>(MaxOut);
        private readonly List<IcicleEvent> _events = new List<IcicleEvent>();
        private readonly List<int> _cracked = new List<int>(), _landed = new List<int>(), _gone = new List<int>();
        private readonly int _seed, _courseSeed;
        private readonly TerrainFeatureSettings _settings;
        private Difficulty _difficulty = Difficulty.Normal;
        private int _cycle, _lane, _next, _nextId;
        private bool _inTunnel;
        private float _laneX;               // course x of the clear lane of the row that cracked last
        private int _laneRow;

        // By row: 0 hung, 1 cracked, 2 has hurt the rider, or is past; and whether it was near
        private readonly byte[] _rowState = new byte[MaxRows];
        private readonly bool[] _rowNear = new bool[MaxRows];
        private const int MaxRows = 64;

        public IcicleSim(int seed, int courseSeed, TerrainFeatureSettings settings)
        {
            _seed = seed;
            _courseSeed = courseSeed;
            _settings = settings;
            Reset();
        }

        /// <summary>The seed of the course's rivers (the terrain's).</summary>
        public int CourseSeed => _courseSeed;

        public IReadOnlyList<FallingIcicle> Icicles => _icicles;

        /// <summary>What meeting the rider came to during the last Step: at most one hit a row.</summary>
        public IReadOnlyList<IcicleEvent> Events => _events;

        /// <summary>Ids of the icicles that cracked, that came down and that are gone as of the last Step. One that breaks as it lands is in the last two, and no longer in Icicles.</summary>
        public IReadOnlyList<int> Cracked => _cracked;
        public IReadOnlyList<int> Landed => _landed;
        public IReadOnlyList<int> Gone => _gone;

        public IcicleWarning Warning { get; private set; }

        /// <summary>Course x of the middle of the clear lane through the row that cracked last. For a test, or whoever steers by it.</summary>
        public float LaneX => _laneX;

        public void Reset()
        {
            Clear();
            _nextId = 1;
        }

        /// <summary>The rider is out of the tunnel: all of them are gone, with nothing to pay and nothing to warn of.</summary>
        public void Clear()
        {
            _icicles.Clear();
            _events.Clear();
            _cracked.Clear();
            _landed.Clear();
            _gone.Clear();
            Warning = default;
            _inTunnel = false;
            _laneRow = -10;
        }

        public void SetDifficulty(Difficulty difficulty) => _difficulty = difficulty;

        #region By difficulty

        /// <summary>How many of a row come down at most.</summary>
        public static int FallsOf(Difficulty difficulty) => difficulty == Difficulty.Easy ? 2 : difficulty == Difficulty.Normal ? 3 : 4;

        /// <summary>Seconds an icicle on the rider's line is down before they are there.</summary>
        public static float MarginSeconds(Difficulty difficulty)
        {
            switch (difficulty)
            {
                case Difficulty.Easy: return 1.1f;
                case Difficulty.Normal: return 0.85f;
                case Difficulty.Hard: return 0.65f;
                default: return 0.5f;
            }
        }

        /// <summary>Half of the lane that is always clear beside it (m).</summary>
        public static float LaneHalf(Difficulty difficulty) => difficulty == Difficulty.Easy ? 3f : Difficulties.IsHardOrMore(difficulty) ? 2.3f : 2.6f;

        /// <summary>Rows of a shower that come down: on Easy only every other one.</summary>
        public static bool Falls(in IcicleRow row, Difficulty difficulty) => difficulty != Difficulty.Easy || row.Shower == 0 || row.Step % 2 == 0;

        #endregion

        public void Step(float dt, in IcicleRider rider)
        {
            _events.Clear();
            _cracked.Clear();
            _landed.Clear();
            _gone.Clear();
            Warning = default;
            if (dt <= 0f) return;

            if (!rider.Under || !IceRiverLayout.TryAt(_courseSeed, _settings, rider.X, rider.CourseZ, out RiverPlace place))
            {
                if (_inTunnel) Clear();
                return;
            }
            if (!_inTunnel || place.Cycle != _cycle || place.Lane != _lane) Enter(in place, in rider);

            IcicleRow[] rows = IcicleLayout.Rows(_courseSeed, _cycle, _lane);
            Hang(rows, in place, in rider);
            Crack(rows, in place, in rider);
            Move(dt, in rider);
            Warning = Warn(in rider);
        }

        // Into a tunnel: only rows far enough off to be hung unseen and to give fair warning are still to come
        private void Enter(in RiverPlace place, in IcicleRider rider)
        {
            Clear();
            _inTunnel = true;
            _cycle = place.Cycle;
            _lane = place.Lane;
            _next = 0;
            IcicleRow[] rows = IcicleLayout.Rows(_courseSeed, _cycle, _lane);
            float first = place.V + LeadSeconds(LengthMax, place.V) * Math.Max(rider.Speed, LeastSpeed) + 8f;
            while (_next < rows.Length && rows[_next].V < first) _next++;
            Array.Clear(_rowState, 0, MaxRows);
            Array.Clear(_rowNear, 0, MaxRows);
        }

        // From the crack until the rider is there
        private float LeadSeconds(float length, float v) => WarnSeconds + FallSeconds(IcicleLayout.RoomAt(v) - length) + MarginSeconds(_difficulty);

        /// <summary>Seconds a fall of so many metres takes.</summary>
        public static float FallSeconds(float metres) => (float)Math.Sqrt(2f * Math.Max(0f, metres) / Gravity);

        #region Hanging and cracking

        private void Hang(IcicleRow[] rows, in RiverPlace place, in IcicleRider rider)
        {
            for (; _next < rows.Length && _next < MaxRows && rows[_next].V < place.V + HangAhead; _next++)
            {
                if (_icicles.Count + RowCount > MaxOut) return;
                IcicleRow row = rows[_next];
                if (row.V < place.V + 5f) continue;
                if (!Falls(in row, _difficulty)) continue;

                // About where the rider will be, by the river's bends too
                var dice = new ArtRandom(unchecked(_seed * 31 + (_cycle * 64 + _next) * 7919 + _lane));
                float u = place.U + dice.Range(-0.7f, 0.7f) + (dice.Next() < 0.5f ? 0.5f : -0.5f) * RowStep;
                float outer = Furthest - (RowCount - 1) * 0.5f * RowStep;
                u = Math.Max(-outer, Math.Min(outer, u));
                float middle = IceRiverLayout.CentreX(_courseSeed, _cycle, _lane, row.V) + u;
                double z = IceRiverLayout.Start(_cycle) + row.V;
                for (int k = 0; k < RowCount; k++)
                {
                    float length = dice.Range(LengthMin, LengthMax);
                    _icicles.Add(new FallingIcicle
                    {
                        Id = _nextId, Row = _next, Variant = _nextId % IcicleArt.Variants, X = middle + (k - (RowCount - 1) * 0.5f) * RowStep + dice.Range(-Jitter, Jitter),
                        CourseZ = z + dice.Range(-JitterAlong, JitterAlong), Length = length, Radius = length * RadiusShare,
                        Tip = IcicleLayout.RoomAt(row.V) - length
                    });
                    _nextId++;
                }
            }
        }

        // The rider comes near a row: which of it let go, and where the lane past them is
        private void Crack(IcicleRow[] rows, in RiverPlace place, in IcicleRider rider)
        {
            float speed = Math.Max(rider.Speed, LeastSpeed);
            for (int i = 0; i < _icicles.Count; i++)
            {
                int r = _icicles[i].Row;
                if (_rowState[r] != 0) continue;
                float seconds = (rows[r].V - place.V) / speed;
                if (seconds > LeadSeconds(LengthMax, rows[r].V)) continue;
                _rowState[r] = 1;

                // Braked and gone again, or turned back: too late to be fair
                if (seconds < WarnSeconds + FallSeconds(IcicleLayout.RoomAt(rows[r].V) - LengthMin) + 0.3f) continue;
                LetGo(rows, r, in rider, Reckoned(in rider, seconds));
            }
        }

        // Where the rider will be across the slope so many seconds on: their drift counts for less and less
        private static float Reckoned(in IcicleRider rider, float seconds) => rider.X + rider.LateralSpeed * DriftShare * Math.Min(seconds, DriftSeconds);

        private void LetGo(IcicleRow[] rows, int row, in IcicleRider rider, float line)
        {
            float half = LaneHalf(_difficulty);
            
            // Of a shower the first row, and from Normal on one more further in, when the rider has found the way
            bool aimed = rows[row].Shower == 0 || rows[row].Step == 0 || (rows[row].Step == 3 && _difficulty != Difficulty.Easy);
            float middle = IceRiverLayout.CentreX(_courseSeed, _cycle, _lane, rows[row].V);

            // The one that comes down in front of them
            int onLine = -1;
            float nearest = 2f;
            for (int i = 0; aimed && i < _icicles.Count; i++)
            {
                float off = Math.Abs(_icicles[i].X - line);
                if (_icicles[i].Row != row || off >= nearest) continue;
                nearest = off;
                onLine = i;
            }

            // The lane: past that one on the side with more bed; else where the last row's was, if that is where they ride
            float lane = line;
            if (onLine >= 0)
            {
                float x = _icicles[onLine].X, away = half + _icicles[onLine].Radius + 0.05f;
                float side = Math.Abs(line - x) > 0.5f ? Math.Sign(line - x) : line > middle ? -1f : 1f;
                if (Math.Abs(x + side * away - middle) > Furthest + 3f) side = -side;
                lane = x + side * away;
            }
            else if (_laneRow == row - 1 && Math.Abs(line - _laneX) < 4f)
            {
                lane = Math.Max(_laneX - LaneShift, Math.Min(_laneX + LaneShift, line));
            }
            _laneX = lane;
            _laneRow = row;

            // Those next to the lane come down, nearest first, up to as many as the difficulty lets
            int left = FallsOf(_difficulty);
            if (onLine >= 0)
            {
                Loosen(onLine, 0f, false);
                left--;
            }
            for (; left > 0; left--)
            {
                int best = -1;
                float closest = float.MaxValue;
                for (int i = 0; i < _icicles.Count; i++)
                {
                    FallingIcicle c = _icicles[i];
                    if (c.Row != row || c.State != IcicleState.Hanging) continue;
                    float off = Math.Abs(c.X - lane);
                    if (off < half + c.Radius || off >= closest) continue;
                    closest = off;
                    best = i;
                }
                if (best < 0) break;
                var dice = new ArtRandom(unchecked(_icicles[best].Id * 131 + _seed));
                Loosen(best, dice.Range(0.05f, LateMost), dice.Next() < 0.4f);
            }
        }

        private void Loosen(int at, float delay, bool brittle)
        {
            FallingIcicle c = _icicles[at];
            c.State = IcicleState.Cracking;
            c.Age = 0f;
            c.Delay = delay;
            c.Brittle = brittle;
            _icicles[at] = c;
            _cracked.Add(c.Id);
        }

        #endregion

        #region Falling and meeting

        private void Move(float dt, in IcicleRider rider)
        {
            for (int i = _icicles.Count - 1; i >= 0; i--)
            {
                FallingIcicle c = _icicles[i];
                float before = c.Tip;
                bool gone = false;
                c.Age += dt;
                float room = IcicleLayout.RoomAt((float)(c.CourseZ - IceRiverLayout.Start(_cycle))), fall = FallSeconds(room - c.Length), warn = WarnSeconds + c.Delay;
                switch (c.State)
                {
                    case IcicleState.Cracking:
                        c.Closing = c.Age / (warn + fall);
                        if (c.Age < warn) break;
                        c.Age -= warn;
                        c.State = IcicleState.Falling;
                        goto case IcicleState.Falling;
                    case IcicleState.Falling:
                        // By the clock, so that the frame rate changes nothing
                        c.Speed = Gravity * c.Age;
                        c.Tip = room - c.Length - 0.5f * Gravity * c.Age * c.Age;
                        c.Closing = Math.Min(1f, (warn + c.Age) / (warn + fall));
                        if (c.Tip > 0f) break;
                        c.State = IcicleState.Standing;
                        c.Closing = 1f;
                        c.Age = 0f;
                        c.Speed = 0f;
                        c.Tip = -Sunk * c.Length;
                        _landed.Add(c.Id);
                        gone = c.Brittle;
                        break;
                    case IcicleState.Standing:
                        gone = c.Age > StandSeconds;
                        break;
                }

                if (!c.Done && c.State >= IcicleState.Falling) Meet(ref c, before, in rider, dt, ref gone);
                if (rider.CourseZ - c.CourseZ > Behind) gone = true;
                if (gone)
                {
                    if (c.State >= IcicleState.Falling) _gone.Add(c.Id);
                    _icicles.RemoveAt(i);
                }
                else _icicles[i] = c;
            }
        }

        private void Meet(ref FallingIcicle c, float before, in IcicleRider rider, float dt, ref bool gone)
        {
            // Closest during the step: the icicle comes straight down, the rider goes by
            float dx = c.X - rider.X, dz = (float)(c.CourseZ - rider.CourseZ), vx = rider.LateralSpeed, vz = rider.Speed;
            float vv = vx * vx + vz * vz, t = vv > 1e-6f ? Math.Max(0f, Math.Min(dt, (dx * vx + dz * vz) / vv)) : 0f;
            float cx = dx - vx * t, cz = dz - vz * t, reach = RiderHalf + 0.75f * c.Radius, off = (float)Math.Sqrt(cx * cx + cz * cz);

            // At their height: its tip under their head, its root over their feet
            float tip = before + (c.Tip - before) * (t / dt);
            bool level = tip < rider.Altitude + RiderHeight && tip + c.Length > rider.Altitude;
            if (off < reach && level)
            {
                c.Done = true;
                if (!rider.Vulnerable || _rowState[c.Row] == 2) return;
                gone = true;
                if (c.State == IcicleState.Standing && vv < SlowSpeed * SlowSpeed)
                {
                    Emit(c.Id, IcicleOutcome.Broken, cx);
                    return;
                }
                _rowState[c.Row] = 2;
                Emit(c.Id, IcicleOutcome.Hit, cx);
                return;
            }

            if (dz - vz * dt > 0f) return;
            c.Done = true;      // past it
            if (!rider.Vulnerable || !level || _rowState[c.Row] == 2 || _rowNear[c.Row] || off >= reach + NearMargin || vv < SlowSpeed * SlowSpeed) return;
            _rowNear[c.Row] = true;
            Emit(c.Id, IcicleOutcome.NearMiss, cx);
        }

        private void Emit(int id, IcicleOutcome outcome, float side)
        {
            _events.Add(new IcicleEvent { Id = id, Outcome = outcome, Side = side < 0f ? -1f : 1f });
        }

        #endregion

        // The next icicle in the rider's way that is coming down or stands there, and the nearer way past its row; else the sides the others come down on
        private IcicleWarning Warn(in IcicleRider rider)
        {
            var warning = new IcicleWarning();
            float speed = Math.Max(rider.Speed, LeastSpeed), nearest = float.MaxValue;
            int row = -1;
            for (int i = 0; i < _icicles.Count; i++)
            {
                FallingIcicle c = _icicles[i];
                if (c.State == IcicleState.Hanging || c.Done || c.Brittle || _rowState[c.Row] == 2) continue;
                float ahead = (float)(c.CourseZ - rider.CourseZ), off = c.X - (rider.X + rider.LateralSpeed * Math.Min(0.3f, ahead / speed));
                if (ahead < 0f || Math.Abs(off) > 9f) continue;
                if (Math.Abs(off) < RiderHalf + c.Radius + OnLine)
                {
                    if (ahead >= nearest) continue;
                    nearest = ahead;
                    row = c.Row;
                }
                else if (off < 0f) warning.Left = true;
                else warning.Right = true;
            }
            if (row < 0) return warning;

            float left = WayOut(row, in rider, -1f), right = WayOut(row, in rider, 1f);
            return new IcicleWarning { Arrows = true, Left = left <= right, Right = right < left };
        }

        // Metres to that side until all of a row's are passed clear
        private float WayOut(int row, in IcicleRider rider, float side)
        {
            float way = 0f;
            for (bool moved = true; moved;)
            {
                moved = false;
                for (int i = 0; i < _icicles.Count; i++)
                {
                    FallingIcicle c = _icicles[i];
                    if (c.Row != row || c.State == IcicleState.Hanging || c.Brittle || c.Done) continue;
                    float at = side * (c.X - rider.X), clear = RiderHalf + c.Radius + OnLine;
                    if (Math.Abs(at - way) >= clear) continue;
                    way = at + clear + 0.001f;
                    moved = true;
                }
            }
            return way;
        }
    }
}
