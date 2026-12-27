using System;
using System.Collections.Generic;
using Shredsquatch.Art;
using Shredsquatch.Core;
using Shredsquatch.Terrain;

namespace Shredsquatch.Modes
{
    /// <summary>
    /// The couloir's rockfall, as AvalancheSim's boulders but from ahead: once the rider is
    /// StartInto metres into a couloir (and not in its last StopBefore), every interval a group of rocks,
    /// one great one and ever smaller ones, breaks loose ahead of them and rolls down their gully, or
    /// spills off one of its walls (from Hard on, now and then off both), aimed where the rider will be. It breaks loose so far ahead that there
    /// are WarningSeconds to the first rock, however fast the rider is, and there is always a way past: a clear
    /// lane through a rolling group (RockfallFormation) or beside it in the gully's middle, the whole far side of the floor from one off a wall,
    /// and BothGate metres down the middle between two spills. How much comes down on a difficulty is RockfallLevel's.
    /// Rocks keep to their gully round its bends and to their places in the group. The rider meets them by
    /// distance (bodies have no colliders) with AvalancheSim's rules, but a group only once: one hit,
    /// or one bonus when the last of it is past. Pure and deterministic from its seed; the course's
    /// gullies come from CourseMap with the terrain's seed. CouloirRockfall gives the rocks bodies and acts on
    /// the events.
    /// </summary>
    public sealed class RockfallSim
    {
        // Where in a couloir rocks fall: from StartInto metres in to StopBefore short of its end
        public const double StartInto = 150, StopBefore = 260;

        // When: FirstDelay s after the rider passes StartInto, then every interval, from
        // MaxInterval in the first cycle's couloir down to MinInterval from the fourth's on
        public const float FirstDelay = 1.5f;
        public const float MaxInterval = 9f, MinInterval = 5.5f, IntervalJitter = 1f;

        // Where a rolling group starts: its nearest rock WarningSeconds before the rider meets it, but
        // never nearer or further ahead than this (m)
        public const float WarningSeconds = 3.8f, AheadMin = 95f, AheadMax = 170f;

        // Where one off a wall starts: every rock is down DownBefore metres before the rider, and it is never nearer than this (m)
        public const float WallAheadMin = 80f, DownBefore = 15f;

        // How they move (m/s down the slope) and how many groups come off the walls, most often the wall the rider is nearer
        public const float RollMin = 10f, RollMax = 14f, WallShare = 0.4f, NearWallShare = 0.8f;

        // For a slow rider, where the level has the rocks wait for them (RockfallLevel.OfRider): the slowest a group rolls (m/s), and how far ahead it
        // starts at the least: so far that they meet it within SlowSeconds, but never nearer than AheadSlow (m)
        public const float RollSlow = 4f, SlowSeconds = 9f, AheadSlow = 60f;

        // The rocks of a spill let go of the wall within this long of one another, and take this long over the fall to reach their places (s)
        public const float MaxDelay = 0.35f, Settle = 0.35f;

        // How groups are aimed (m of scatter, share of the rider's drift allowed for) and the least closing
        // speed (m/s) an aim allows for
        public const float AimSpread = 4f, LeadFactor = 0.6f, MinClosing = 4f;

        // The share of rolling groups aimed to have a rock on the rider's very line, the tries at it, and how far from the
        // gully's middle there is always a way past a group (m): the floor's fallen boulders stand further out
        public const float OnLineShare = 0.8f, MiddleLane = 3.5f;
        private const int AimTries = 6;

        // Groups and rocks about at once; a group that is due waits for room
        public const int MaxGroups = 2, MaxRocks = MaxGroups * RockfallFormation.MaxRocks;

        // The same from Hard on
        public const int HardGroups = 3, HardRocks = HardGroups * RockfallFormation.MaxRocks;

        // Off both walls: the way left open between the two strips (m), how far from the gully's middle its own middle is, and
        // how narrow a strip may be
        public const float BothGate = 8f, BothOff = 1f;
        private const float LeastStrip = 7.5f;

        // A group is at least this many rocks
        public const int MinGroup = 3;

        // Gone once this far behind the rider (m), or this old (s), or out of the couloir
        public const float DespawnBehind = 40f, MaxAge = 20f;

        // The rider is warned of rocks they will meet within this long (s), this near across (m)
        public const float WarnSeconds = 4.5f, WarnAcross = 14f;

        // A rock keeps this far inside its gully's floor (m)
        public const float FloorMargin = 2f;

        // How a rock drops off a wall (m/s2), and how high over the snow it is out of the rider's reach (m)
        private const float Gravity = 9.81f, OverHead = 2.4f;

        // A rock off a wall starts this far out from the rock (m); a wall lower than LowWall gives none
        private const float WallGap = 0.3f, LowWall = 5f;

        // How long a group that found no room waits before it tries again (s)
        private const float RetryDelay = 1f;

        // Two groups lie this far from one another as one breaks loose (m); and a slow rider may soon be this fast (m/s)
        private const float GroupsApart = 4f, SoonAsFast = 25f;

        // A rock passing this much further out than touching is on the rider's line; a way out has WayMargin
        // more than touching to either side of its middle, and is WayInside from the floor's edge (m)
        private const float OnLineMargin = 0.4f, WayMargin = 0.8f, WayInside = 1f;

        // Metres across the gully a metre square to it comes to where it bends most (28 degrees)
        private const float Slant = 1.13f;

        // The rider is told to go the other way only once that is this much shorter (m)
        private const float WarnHold = 1.5f;

        // How long the warning reckons with the rider's drift going on (s)
        private const float DriftSeconds = 0.3f;

        private readonly List<RockfallBoulder> _boulders = new List<RockfallBoulder>();
        private readonly List<RockfallGroup> _groups = new List<RockfallGroup>();
        private readonly List<BoulderEvent> _events = new List<BoulderEvent>();
        private readonly List<int> _spawned = new List<int>();
        private readonly List<int> _spawnedGroups = new List<int>();
        private readonly List<int> _landed = new List<int>();
        private readonly List<RockfallSlot> _slots = new List<RockfallSlot>();
        private readonly int _seed;
        private readonly int _courseSeed;
        private ArtRandom _random;
        private float _nextIn;
        private int _timedCycle;
        private int _nextId;
        private int _nextGroup;
        private RockfallLevel _level = RockfallLevel.For(Difficulty.Normal);

        public RockfallSim(int seed, int courseSeed)
        {
            _seed = seed;
            _courseSeed = courseSeed;
            Reset();
        }

        /// <summary>
        /// Whether a rock at (x, z) rolls through a snow tunnel, under its roof: a rider who is up on the hump there never meets it.
        /// Null: there are no tunnels.
        /// </summary>
        public Func<float, float, bool> Covered { get; set; }

        /// <summary>The seed the course's gullies are found with (the terrain's).</summary>
        public int CourseSeed => _courseSeed;

        public IReadOnlyList<RockfallBoulder> Boulders => _boulders;

        /// <summary>The groups the rocks are in, a launched rock being one by itself.</summary>
        public IReadOnlyList<RockfallGroup> Groups => _groups;

        /// <summary>What meeting the rider came to during the last Step: at most one a group, ever.</summary>
        public IReadOnlyList<BoulderEvent> Events => _events;

        /// <summary>Ids of rocks that broke loose during the last Step.</summary>
        public IReadOnlyList<int> Spawned => _spawned;

        /// <summary>Ids of groups that broke loose during the last Step.</summary>
        public IReadOnlyList<int> SpawnedGroups => _spawnedGroups;

        /// <summary>Ids of rocks that came down off a wall onto the snow during the last Step.</summary>
        public IReadOnlyList<int> Landed => _landed;

        /// <summary>What to tell the rider now, as of the last Step.</summary>
        public RockfallWarning Warning { get; private set; }

        /// <summary>The course z of the sim's z 0: its rocks and its rider are in the world, the couloir is on the course.</summary>
        public double OriginZ { get; private set; }

        /// <summary>The world's origin is at originZ on the course now (it moves on a long run): every rock keeps its place on the course.</summary>
        public void SetOrigin(double originZ)
        {
            float dz = (float)(OriginZ - originZ);
            OriginZ = originZ;
            if (dz == 0f) return;
            for (int i = 0; i < _boulders.Count; i++)
            {
                RockfallBoulder b = _boulders[i];
                b.Z += dz;
                _boulders[i] = b;
            }
        }

        public void Reset()
        {
            _boulders.Clear();
            _groups.Clear();
            _events.Clear();
            _spawned.Clear();
            _spawnedGroups.Clear();
            _landed.Clear();
            Warning = default;
            _random = new ArtRandom(_seed);
            _nextIn = FirstDelay;
            _timedCycle = -1;
            _nextId = 1;
            _nextGroup = 1;
        }

        /// <summary>
        /// The rider is in a tunnel: every rock out is gone, with nothing to pay and nothing to warn of, and the clock of the next
        /// group stands still until Step is called again.
        /// </summary>
        public void Clear()
        {
            _boulders.Clear();
            _groups.Clear();
            _events.Clear();
            _spawned.Clear();
            _spawnedGroups.Clear();
            _landed.Clear();
            Warning = default;
        }

        /// <summary>A run's difficulty (RockfallLevel). Reset keeps it.</summary>
        public void SetDifficulty(Difficulty difficulty) => _level = RockfallLevel.For(difficulty);

        /// <summary>Its rocks roll over the low stones on the gully's floor instead of breaking on them.</summary>
        public bool RollsOver => _level.Great;

        /// <summary>Seconds between groups in a cycle's couloir, before jitter: MaxInterval in the first, MinInterval from the fourth.</summary>
        public static float Interval(int cycle)
        {
            float t = cycle <= 0 ? 0f : Math.Min(1f, cycle / 3f);
            return MaxInterval + (MinInterval - MaxInterval) * t;
        }

        /// <summary>How many rocks a group has in a cycle's couloir: 3-4 in the first, 4-5, 4-6, and 5-7 from the fourth.</summary>
        public static void GroupSize(int cycle, out int min, out int max)
        {
            min = cycle <= 0 ? MinGroup : (cycle < 3 ? 4 : 5);
            max = cycle <= 0 ? 4 : Math.Min(7, 4 + cycle);
        }

        // True where rocks fall for a rider at (x, z): on a gully of a couloir, from StartInto
        // metres in to StopBefore short of its end. gully is the one the rider is on
        private bool InRockfall(double x, double z, out int cycle, out CouloirGully gully)
        {
            gully = default;
            cycle = CourseMap.CycleOf(z);
            if (CourseMap.SectionAt(z) != CourseSection.Couloir) return false;

            double v = z - CourseMap.SectionStart(CourseSection.Couloir, cycle);
            if (v < StartInto || v > CourseMap.CouloirLength - StopBefore) return false;
            return CourseMap.TryGetGully(_courseSeed, x, z, out gully);
        }

        /// <summary>
        /// Starts one rock now at (x, z) moving (vx, vz) m/s, whatever else is rolling: for a
        /// scripted moment or a test. It is not in Spawned; it is a group by itself, meets the rider and goes by the same
        /// rules as the rest. Returns its id.
        /// </summary>
        public int Launch(float x, float z, float vx, float vz, float radius, bool fromWall = false)
        {
            var boulder = new RockfallBoulder
            {
                Id = _nextId++,
                X = x,
                Z = z,
                VX = vx,
                VZ = vz,
                Across = vx,
                Pace = vz,
                Radius = Math.Max(0.1f, radius),
                FromWall = fromWall,
                Landed = true,
                Launched = true,
                GroupId = _nextGroup++
            };
            boulder.Variant = boulder.Id % RollingRockArt.Variants;
            _boulders.Add(boulder);
            _groups.Add(new RockfallGroup { Id = boulder.GroupId, Count = 1, Alive = 1, Left = 1, Launched = true, CourseZ = z + OriginZ, VZ = vz, FromWall = fromWall });
            return boulder.Id;
        }

        /// <summary>
        /// A rock has met something solid on the gully's floor and is in pieces: it is gone, and there is that
        /// much more room for the rider. False if there is no such rock.
        /// </summary>
        public bool Break(int id)
        {
            for (int i = 0; i < _boulders.Count; i++)
            {
                if (_boulders[i].Id != id) continue;
                RemoveAt(i);
                return true;
            }
            return false;
        }

        public void Step(float dt, AvalancheRider rider)
        {
            _events.Clear();
            _spawned.Clear();
            _spawnedGroups.Clear();
            _landed.Clear();
            if (dt <= 0f) return;

            Schedule(dt, rider);

            for (int i = 0; i < _groups.Count; i++)
            {
                RockfallGroup g = _groups[i];
                g.CourseZ += g.VZ * (double)dt;
                g.Age += dt;
                _groups[i] = g;
            }

            for (int i = _boulders.Count - 1; i >= 0; i--)
            {
                RockfallBoulder b = _boulders[i];
                bool falling = b.Fall > 0f;
                if (falling && b.Age + dt > b.Delay)
                {
                    b.FallSpeed += Gravity * dt;
                    b.Fall = Math.Max(0f, b.Fall - b.FallSpeed * dt);
                }

                float toX = 0f, toZ = 0f;
                if (b.Launched)
                {
                    // Round the gully's bends with the gully
                    double courseZ = b.Z + OriginZ;
                    b.VX = b.Across + (float)((CourseMap.AlongGully(_courseSeed, b.X, courseZ, courseZ + b.VZ * dt) - b.X) / dt);
                }
                else
                {
                    // To where its place in the group will be
                    Place(b, _groups[GroupAt(b.GroupId)].CourseZ, b.Age + dt, out toX, out toZ);
                    b.VX = (toX - b.X) / dt;
                    b.VZ = (toZ - b.Z) / dt;
                }

                // Where it is from the rider, and how it moves from them, before this step
                float dx = b.X - rider.X;
                float dz = b.Z - rider.Z;
                float wx = b.VX - rider.LateralSpeed;
                float wz = b.VZ - rider.Speed;

                b.X = b.Launched ? b.X + b.VX * dt : toX;
                b.Z = b.Launched ? b.Z + b.VZ * dt : toZ;
                b.Age += dt;
                if (falling && b.Fall <= 0f && !b.Landed)
                {
                    b.Landed = true;
                    _landed.Add(b.Id);
                }

                if (!b.Resolved && Resolve(ref b, rider, dx, dz, wx, wz, dt)) Settled(b.GroupId);
                _boulders[i] = b;

                if (b.Z < rider.Z - DespawnBehind || b.Age > MaxAge || CourseMap.SectionAt(b.Z + OriginZ) != CourseSection.Couloir)
                {
                    RemoveAt(i);
                }
            }

            PayOut();
            Warning = Warn(rider);
        }

        // Where a rock of a group is, age seconds after they broke loose, the group's middle being at groupZ on the course then
        private void Place(in RockfallBoulder b, double groupZ, float age, out float x, out float z)
        {
            float lane = b.Lane + RockfallFormation.OffsetX(b.Phase, age);
            if (b.FromWall)
            {
                // Out from the edge as it falls, quick at first, and into its place just after it is down
                float t = (age - b.Delay) / (FallTime(b.Drop) + Settle);
                t = 1f - Clamp(t, 0f, 1f);
                lane += (b.EdgeLane - lane) * t * t;
            }
            double courseZ = groupZ + b.SlotZ + RockfallFormation.OffsetZ(b.Phase, age);
            z = (float)(courseZ - OriginZ);
            x = (float)(CourseMap.GullyCentreX(_courseSeed, b.Cycle, b.Gully, courseZ) + lane);
        }

        /// <summary>Seconds a rock takes to fall drop metres.</summary>
        public static float FallTime(float drop) => MathF.Sqrt(2f * Math.Max(0f, drop) / Gravity);

        private int GroupAt(int id)
        {
            for (int i = 0; i < _groups.Count; i++)
            {
                if (_groups[i].Id == id) return i;
            }
            return -1;
        }

        // A rock is gone; one that never met the rider will not now
        private void RemoveAt(int i)
        {
            int at = GroupAt(_boulders[i].GroupId);
            RockfallGroup g = _groups[at];
            g.Alive--;
            if (!_boulders[i].Resolved) g.Left--;
            _groups[at] = g;
            _boulders.RemoveAt(i);
        }

        // A rock has met the rider
        private void Settled(int group)
        {
            int at = GroupAt(group);
            RockfallGroup g = _groups[at];
            g.Left--;
            _groups[at] = g;
        }

        // A group all of whose rocks have met the rider pays its one bonus, the best of what it came to; one with no rocks left is gone
        private void PayOut()
        {
            for (int i = _groups.Count - 1; i >= 0; i--)
            {
                RockfallGroup g = _groups[i];
                if (g.Left <= 0 && !g.Spent)
                {
                    g.Spent = true;
                    if (g.Hopped) Emit(g.MetId, BoulderOutcome.Hopped, g.MetSide);
                    else if (g.PassedLeft && g.PassedRight) Emit(g.MetId, BoulderOutcome.Threaded, g.MetSide);
                    else if (g.Near) Emit(g.MetId, BoulderOutcome.NearMiss, g.MetSide);
                    _groups[i] = g;
                }
                if (g.Alive <= 0) _groups.RemoveAt(i);
            }
        }

        // The clock for the next group runs while the rider is where rocks fall
        private void Schedule(float dt, AvalancheRider rider)
        {
            if (!InRockfall(rider.X, rider.Z + OriginZ, out int cycle, out CouloirGully gully)) return;

            // A couloir's first group comes FirstDelay after the rider first gets far enough in
            if (cycle != _timedCycle)
            {
                _timedCycle = cycle;
                _nextIn = FirstDelay;
            }

            _nextIn -= dt;
            if (_nextIn > 0f) return;

            int room = _level.Rocks - _boulders.Count;
            if (_groups.Count < _level.Groups && room >= MinGroup && Spawn(rider, gully, cycle, room))
            {
                _nextIn = Interval(cycle) * _level.Interval + _random.Range(-IntervalJitter, IntervalJitter);
            }
            else
            {
                _nextIn = RetryDelay;
            }
        }

        // One group down the rider's gully: rolling from ahead, or off one of its walls
        private bool Spawn(AvalancheRider rider, in CouloirGully gully, int cycle, int room)
        {
            bool wall = _random.Next() < WallShare;
            float vz = _random.Range(RollMin, RollMax);
            if (_level.OfRider > 0f) vz = InStep(rider, Math.Min(vz, Math.Max(RollSlow, _level.OfRider * rider.Speed)));
            float aim = _random.Range(-AimSpread, AimSpread);
            float side = _random.Next() < 0.5f ? -1f : 1f;
            bool nearWall = _random.Next() < NearWallShare;
            GroupSize(cycle, out int min, out int max);
            int count = Math.Min(Math.Min(_random.Range(min, max + 1) + _level.Extra, _level.Most), room);

            // (Easy and Normal draw no number for it: their rockfall is what it always was)
            bool both = _level.BothWalls > 0f && _random.Next() < _level.BothWalls;
            if (both && room < Math.Max(2 * MinGroup, count)) return false;

            // How far ahead, for the rider's speed now
            float closing = Math.Max(MinClosing, rider.Speed - vz);
            float least = Least(closing), ahead = Clamp(closing * WarningSeconds, least, AheadMax);
            float half = 0.5f * RockfallFormation.Depth(count) + RockfallFormation.JostleZ;
            if (!FloorAt(gully, rider.Z + ahead + half + OriginZ, out CouloirGully floor)) return false;

            // Aimed where the rider's drift will have taken them when they meet it
            // (measured across the gully: a rider who only follows its bends is not drifting)
            double riderZ = rider.Z + OriginZ;
            float lane = (float)(rider.X - CourseMap.GullyCentreX(_courseSeed, gully.Cycle, gully.Index, riderZ));
            float target = lane + Drift(rider, riderZ) * (ahead / closing) * LeadFactor;
            float left = (float)(floor.FloorLeftX - floor.CentreX), right = (float)(floor.FloorRightX - floor.CentreX);

            float drop = 0f;
            both = both && floor.LeftFaceHeight >= LowWall && floor.RightFaceHeight >= LowWall;
            if (wall || both)
            {
                if (nearWall) side = target < 0f ? -1f : 1f;
                drop = (float)(both ? Math.Max(floor.LeftFaceHeight, floor.RightFaceHeight) : side < 0f ? floor.LeftFaceHeight : floor.RightFaceHeight);
                wall = drop >= LowWall;
            }
            // All of a spill is down before the rider gets there
            if (wall) ahead = Math.Max(Math.Min(WallAheadMin, least), closing * (FallTime(drop) + MaxDelay) + DownBefore);
            if (_level.Apart > 0f && MeetsWithAnother(rider, vz, ahead, 2f * half)) return false;
            if (both) return SpawnBoth(gully, floor, count, vz, riderZ + ahead + half, left, right, side, target);

            // The way through a rolling group is on the side nearer the gully's middle; a spill leaves the side away from its wall
            int open = wall || Math.Abs(target) < 0.5f ? (side < 0f ? 1 : -1) : (target > 0f ? -1 : 1);
            RockfallFormation.Fill(ref _random, count, wall, open, _slots, out float gate, _level.Great);

            float middle;
            if (wall)
            {
                // Along the foot of the wall: the far side of the floor stays clear
                middle = side < 0f ? left + FloorMargin + RockfallFormation.WallHalfWidth : right - FloorMargin - RockfallFormation.WallHalfWidth;
            }
            else
            {
                // Mostly so that one of its rocks comes right down the rider's line, but always with a way
                // past it down the middle, which the floor's fallen boulders keep clear of
                float keep = RockfallFormation.HalfWidth + FloorMargin;
                float from = Math.Min(left + keep, 0.5f * (left + right)), to = Math.Max(right - keep, 0.5f * (left + right));
                middle = Clamp(-gate, from, to);
                for (int t = 0; t < AimTries; t++)
                {
                    float at = _random.Next() < OnLineShare ? target - _slots[_random.Range(0, _slots.Count)].X : target + aim;
                    at = Clamp(at, from, to);
                    if (!LeavesTheMiddle(at)) continue;
                    middle = at;
                    break;
                }
            }

            var group = new RockfallGroup
            {
                Id = _nextGroup++,
                Count = _slots.Count,
                Alive = _slots.Count,
                Left = _slots.Count,
                Cycle = gully.Cycle,
                Gully = gully.Index,
                Lane = middle,
                CourseZ = riderZ + ahead + half,
                VZ = vz,
                GateX = gate,
                FromWall = wall,
                WallSide = wall ? (int)side : 0
            };
            _groups.Add(group);
            _spawnedGroups.Add(group.Id);

            AddRocks(group, floor, middle, wall ? (int)side : 0, drop);
            return true;
        }

        // Off both walls at once: a strip of rocks along the foot of each, and BothGate clear between them, its middle no
        // further than MiddleLane from the gully's and away from where the rider is heading. At most MaxRocks, half off each
        private bool SpawnBoth(in CouloirGully gully, in CouloirGully floor, int count, float vz, double courseZ, float left, float right, float side, float target)
        {
            float off = Math.Min(MiddleLane, 0.5f * (right - left) - FloorMargin - 0.5f * BothGate - LeastStrip);
            if (off <= 0f) return false;
            float gate = (target > 0f ? -1f : 1f) * _random.Range(Math.Min(BothOff, off), off);

            var group = new RockfallGroup
            {
                Id = _nextGroup++,
                Cycle = gully.Cycle,
                Gully = gully.Index,
                CourseZ = courseZ,
                VZ = vz,
                GateX = gate,
                FromWall = true
            };
            int at = _groups.Count;
            _groups.Add(group);
            _spawnedGroups.Add(group.Id);
            for (int s = -1; s <= 1; s += 2)
            {
                // The great one comes off the wall drawn, the odd rock with it
                bool first = s == (int)side;
                float strip = s < 0 ? gate - 0.5f * BothGate - left - FloorMargin : right - FloorMargin - gate - 0.5f * BothGate;
                float half = 0.5f * Math.Min(2f * RockfallFormation.WallHalfWidth, strip);
                RockfallFormation.Fill(ref _random, Math.Max(MinGroup, first ? (count + 1) / 2 : count / 2), true, -s, _slots, out _, first, half, count);
                AddRocks(group, floor, s < 0 ? left + FloorMargin + half : right - FloorMargin - half, s, (float)(s < 0 ? floor.LeftFaceHeight : floor.RightFaceHeight));
                group.Count += _slots.Count;
            }
            group.Alive = group.Left = group.Count;
            _groups[at] = group;
            return true;
        }

        // The rocks laid out in _slots, their middle on this lane: rolling (side 0), or on the edge of the wall on that side, drop metres up
        private void AddRocks(in RockfallGroup group, in CouloirGully floor, float middle, int side, float drop)
        {
            for (int i = 0; i < _slots.Count; i++)
            {
                RockfallSlot slot = _slots[i];
                var b = new RockfallBoulder
                {
                    Id = _nextId++,
                    Pace = group.VZ,
                    Radius = slot.Radius,
                    FromWall = side != 0,
                    Landed = side == 0,
                    Variant = slot.Variant,
                    GroupId = group.Id,
                    Cycle = group.Cycle,
                    Gully = group.Gully,
                    Lane = middle + slot.X,
                    SlotZ = slot.Z,
                    Phase = slot.Phase
                };
                if (side != 0)
                {
                    // On the edge of the rock, over the snow at its foot; the great one goes first
                    b.EdgeLane = side < 0
                        ? Math.Min((float)(floor.RockLeftX - floor.CentreX) + CouloirFaces.Guide + slot.Radius + WallGap, (float)(floor.FloorLeftX - floor.CentreX))
                        : Math.Max((float)(floor.RockRightX - floor.CentreX) - CouloirFaces.Guide - slot.Radius - WallGap, (float)(floor.FloorRightX - floor.CentreX));
                    b.Drop = b.Fall = drop;
                    b.Delay = i == 0 ? 0f : _random.Range(0f, MaxDelay);
                }
                Place(b, group.CourseZ, 0f, out b.X, out b.Z);
                _boulders.Add(b);
                _spawned.Add(b.Id);
            }
        }

        // The nearest a rolling group starts to a rider who closes on it this fast (m)
        private float Least(float closing) => _level.OfRider > 0f ? Clamp(closing * SlowSeconds, AheadSlow, AheadMin) : AheadMin;

        // The speed for a new group that never brings it into another: no faster than one further down than it starts, no slower than one nearer, or one that a rider who
        // has fallen will be passed by
        private float InStep(in AvalancheRider rider, float vz)
        {
            float closing = Math.Max(MinClosing, rider.Speed - vz), ahead = Clamp(closing * WarningSeconds, Least(closing), AheadMax);
            float slowest = 0f, fastest = float.MaxValue;
            for (int i = 0; i < _groups.Count; i++)
            {
                float gap = GapTo(_groups[i], rider);
                if (gap > ahead) fastest = Math.Min(fastest, _groups[i].VZ);
                else if (gap > 0f || _groups[i].VZ > rider.Speed) slowest = Math.Max(slowest, _groups[i].VZ);
            }
            return Math.Min(Math.Max(vz, slowest), fastest);
        }

        // Whether a group that starts ahead metres down, deep metres long, would lie on another, or the rider meet it within the level's Apart of
        // meeting another, at their speed now or at the one they soon ride at
        private bool MeetsWithAnother(in AvalancheRider rider, float vz, float ahead, float deep)
        {
            for (int i = 0; i < _groups.Count; i++)
            {
                RockfallGroup g = _groups[i];
                float half = HalfDeep(g), gap = GapTo(g, rider);
                if (ahead < gap + half + GroupsApart && ahead + deep > gap - half - GroupsApart) return true;
            }
            return MeetsWithAnother(rider, rider.Speed, vz, ahead, deep) || (rider.Speed < SoonAsFast && MeetsWithAnother(rider, SoonAsFast, vz, ahead, deep));
        }

        private static float HalfDeep(in RockfallGroup g) => 0.5f * RockfallFormation.Depth(g.Count) + RockfallFormation.JostleZ;

        // How far down the slope from the rider a group's middle is (m)
        private float GapTo(in RockfallGroup g, in AvalancheRider rider) => (float)(g.CourseZ - OriginZ) - rider.Z;

        private bool MeetsWithAnother(in AvalancheRider rider, float speed, float vz, float ahead, float deep)
        {
            float closing = speed - vz;
            if (closing < MinClosing) return false;
            for (int i = 0; i < _groups.Count; i++)
            {
                RockfallGroup g = _groups[i];
                float other = speed - g.VZ;
                if (g.Left <= 0 || other <= 0.5f) continue;
                float half = HalfDeep(g), gap = GapTo(g, rider);
                if (ahead / closing < (gap + half) / other + _level.Apart && (ahead + deep) / closing > (gap - half) / other - _level.Apart) return true;
            }
            return false;
        }

        // Whether a rider can get past the laid out group, its middle on this lane, without leaving the gully's middle
        private bool LeavesTheMiddle(float middle)
        {
            for (float lane = -MiddleLane; lane <= MiddleLane; lane += 0.5f)
            {
                bool clear = true;
                for (int i = 0; clear && i < _slots.Count; i++)
                {
                    float reach = (_slots[i].Radius + AvalancheSim.RiderRadius) * Slant + RockfallFormation.JostleX + OnLineMargin;
                    clear = Math.Abs(middle + _slots[i].X - lane) >= reach;
                }
                if (clear) return true;
            }
            return false;
        }

        // How fast the rider drifts across the gully (m/s), its bends apart
        private float Drift(in AvalancheRider rider, double riderZ)
        {
            float bend = (float)(CourseMap.AlongGully(_courseSeed, rider.X, riderZ, riderZ + 1) - rider.X) * rider.Speed;
            return rider.LateralSpeed - bend;
        }

        /// <summary>
        /// Where across the slope a rock will be from the rider when the two draw level (m, + to their
        /// right), both keeping to the gully as they are now, one off a wall being where it is falling to; false when they
        /// are not closing. along is how far apart they are down the slope now.
        /// </summary>
        public bool Meets(in RockfallBoulder b, in AvalancheRider rider, out float along, out float offset)
        {
            along = b.Z - rider.Z;
            offset = 0f;
            float gain = b.Pace - rider.Speed;
            if (along * gain >= 0f) return false;

            double riderZ = rider.Z + OriginZ;
            float here = b.Launched
                ? (float)CourseMap.AlongGully(_courseSeed, b.X, b.Z + OriginZ, riderZ)
                : (float)CourseMap.GullyCentreX(_courseSeed, b.Cycle, b.Gully, riderZ) + b.Lane;
            offset = here - rider.X + (b.Across - Drift(rider, riderZ)) * (-along / gain);
            return true;
        }

        // How far across the gully from a rock's place it can touch the rider: a group's jostles about it, and
        // where a gully bends it is met at a slant
        private static float Reach(in RockfallBoulder b)
        {
            float touch = b.Radius + AvalancheSim.RiderRadius;
            return b.Launched ? touch : touch * Slant + RockfallFormation.JostleX;
        }

        // As Meets, for the warning. A rider steering clear of a group is not going to keep on across it: their
        // drift counts for no more than DriftSeconds, so that they are shown the lane nearest to where they are, and are done once in it
        private bool WillPass(in RockfallBoulder b, in AvalancheRider rider, out float along, out float offset)
        {
            if (!Meets(b, rider, out along, out offset)) return false;
            if (b.Launched) return true;
            float after = along / (rider.Speed - b.Pace) - DriftSeconds;
            if (after > 0f) offset += Drift(rider, rider.Z + OriginZ) * after;
            return true;
        }

        // Rocks on the rider's line that they will soon meet: which way out is the shorter. Otherwise, the sides others will pass on
        private RockfallWarning Warn(in AvalancheRider rider)
        {
            var passing = new RockfallWarning();
            for (int i = 0; i < _groups.Count; i++)
            {
                RockfallGroup g = _groups[i];
                if (g.Left <= 0 || g.Spent) continue;

                bool onLine = false;
                for (int k = 0; k < _boulders.Count; k++)
                {
                    RockfallBoulder b = _boulders[k];
                    if (b.GroupId != g.Id || b.Resolved || PassesBelow(b, rider) || !WillPass(b, rider, out float along, out float offset)) continue;
                    if (Math.Abs(along) > WarnSeconds * Math.Abs(b.Pace - rider.Speed) || Math.Abs(offset) >= WarnAcross) continue;

                    if (Math.Abs(offset) < Reach(b) + OnLineMargin) onLine = true;
                    else if (offset < 0f) passing.Left = true;
                    else passing.Right = true;
                }
                if (!onLine) continue;

                // One rock: either way. A group: the nearer way that is clear of all of it
                var warning = new RockfallWarning { Left = true, Right = true, Arrows = true };
                if (g.Launched) return warning;
                float left = WayOut(g, rider, -1f), right = WayOut(g, rider, 1f);
                if (left == float.MaxValue && right == float.MaxValue) return warning;
                if (g.WarnSide != 0)
                {
                    // Not to and fro
                    if (g.WarnSide < 0) right += WarnHold;
                    else left += WarnHold;
                }
                g.WarnSide = left < right ? -1 : 1;
                _groups[i] = g;
                warning.Left = g.WarnSide < 0;
                warning.Right = g.WarnSide > 0;
                return warning;
            }
            return passing;
        }

        // Metres to the nearest lane on that side of the rider's line clear of all of a group's rocks; MaxValue if the floor ends first
        private float WayOut(in RockfallGroup g, in AvalancheRider rider, float side)
        {
            // From under a wall that is coming down there is only one way
            if (g.WallSide != 0 && g.WallSide == Math.Sign(side)) return float.MaxValue;

            double riderZ = rider.Z + OriginZ;
            if (!FloorAt(new CouloirGully { Cycle = g.Cycle, Index = g.Gully }, riderZ, out CouloirGully floor)) return float.MaxValue;

            // Every rock's offset has the same drift in it: measure the floor's edge with the first one's
            float way = 0f;
            float edge = float.MaxValue;
            bool moved = true;
            for (int pass = 0; moved && pass <= RockfallFormation.MaxRocks; pass++)
            {
                moved = false;
                for (int k = 0; k < _boulders.Count; k++)
                {
                    RockfallBoulder b = _boulders[k];
                    if (b.GroupId != g.Id || b.Resolved || !WillPass(b, rider, out _, out float offset)) continue;
                    if (edge == float.MaxValue)
                    {
                        double wall = side < 0f ? floor.FloorLeftX : floor.FloorRightX;
                        edge = side * ((float)(wall - floor.CentreX) - b.Lane + offset) - WayInside;
                    }
                    float at = side * offset, clear = Reach(b) + WayMargin;
                    if (Math.Abs(at - way) >= clear) continue;
                    way = at + clear + 1e-3f;
                    moved = true;
                }
            }
            return way <= edge ? way : float.MaxValue;
        }

        // The gully's own floor at z (it swings down the couloir)
        private bool FloorAt(in CouloirGully gully, double z, out CouloirGully floor)
        {
            double centre = CourseMap.GullyCentreX(_courseSeed, gully.Cycle, gully.Index, z);
            return CourseMap.TryGetGully(_courseSeed, centre, z, out floor) && floor.Index == gully.Index && floor.Cycle == gully.Cycle;
        }

        // Under the hump of a snow tunnel the rider is on
        private bool PassesBelow(in RockfallBoulder b, in AvalancheRider rider) => rider.Heap > 0f && Covered != null && Covered(b.X, b.Z);

        // Once, true: the rock touches the rider during this step (a hit, or a hop over it), or
        // draws level with them along the slope without touching (close or not)
        private bool Resolve(ref RockfallBoulder b, in AvalancheRider rider, float dx, float dz, float wx, float wz, float dt)
        {
            int at = GroupAt(b.GroupId);
            RockfallGroup g = _groups[at];
            float reach = b.Radius + AvalancheSim.RiderRadius;

            // Two circles on the snow: closest during the step
            float ww = wx * wx + wz * wz;
            float t = ww > 1e-6f ? Clamp(-(dx * wx + dz * wz) / ww, 0f, dt) : 0f;
            float cx = dx + wx * t;
            float cz = dz + wz * t;
            if (cx * cx + cz * cz < reach * reach && b.Fall < OverHead)
            {
                b.Resolved = true;
                if (PassesBelow(b, rider)) return true;
                if (rider.Altitude >= 2f * b.Radius * AvalancheSim.HopClearance)
                {
                    g.Hopped = true;
                    g.MetId = b.Id;
                    g.MetSide = cx;
                }
                else if (rider.Vulnerable && !g.Spent)
                {
                    // Down: the rest of the group has nothing more to say
                    g.Spent = true;
                    Emit(b.Id, BoulderOutcome.Hit, cx);
                }
                _groups[at] = g;
                return true;
            }

            float after = dz + wz * dt;
            if ((dz > 0f && after <= 0f) || (dz < 0f && after >= 0f))
            {
                b.Resolved = true;
                if (!rider.Vulnerable || PassesBelow(b, rider)) return true;
                float offset = dx + wx * (-dz / wz);
                if (offset < 0f) g.PassedLeft = true;
                else g.PassedRight = true;
                if (Math.Abs(offset) - reach < AvalancheSim.NearMissMargin)
                {
                    g.Near = true;
                    if (!g.Hopped)
                    {
                        g.MetId = b.Id;
                        g.MetSide = offset;
                    }
                }
                else if (g.MetId == 0)
                {
                    g.MetId = b.Id;
                    g.MetSide = offset;
                }
                _groups[at] = g;
                return true;
            }
            return false;
        }

        private void Emit(int id, BoulderOutcome outcome, float offset)
        {
            _events.Add(new BoulderEvent { Id = id, Outcome = outcome, Side = offset < 0f ? -1f : 1f });
        }

        private static float Clamp(float v, float min, float max)
        {
            return v < min ? min : (v > max ? max : v);
        }
    }
}
