using System;
using System.Collections.Generic;
using Shredsquatch.Terrain;

namespace Shredsquatch.Modes
{
    /// <summary>
    /// The couloir's rockfall, as AvalancheSim's boulders but from ahead: once the rider is
    /// StartInto metres into a couloir (and not in its last StopBefore), every interval a boulder
    /// starts rolling down the rider's gully 95-115 m ahead, beyond the night's 80 m, or comes off
    /// a wall 55-70 m ahead, aimed where the rider will be. Boulders keep to their gully
    /// round its bends; one off a wall drops from the rock's edge first. The rider
    /// meets them by distance (bodies have no colliders) with AvalancheSim's rules and outcomes:
    /// Hit, NearMiss, Hopped. Pure and deterministic from its seed; the course's gullies come from
    /// CourseMap with the terrain's seed. CouloirRockfall gives the boulders bodies and acts on
    /// the events.
    /// </summary>
    public sealed class RockfallSim
    {
        // Where in a couloir boulders fall: from StartInto metres in to StopBefore short of its end
        public const double StartInto = 150, StopBefore = 200;

        // When: FirstDelay s after the rider passes StartInto, then every interval, from
        // MaxInterval in the first cycle's couloir down to MinInterval from the fourth's on
        public const float FirstDelay = 1.5f;
        public const float MaxInterval = 9f, MinInterval = 5.5f, IntervalJitter = 1f;

        // Where they start (m ahead of the rider): down the gully, or off a wall
        public const float AheadMin = 95f, AheadMax = 115f, WallAheadMin = 55f, WallAheadMax = 70f;

        // How they move (m/s down the slope, and across it off a wall) and how many come off the walls
        public const float RollMin = 10f, RollMax = 14f, MaxAcross = 12f, WallShare = 0.4f;

        // Their size (m), how they are aimed (m of scatter, share of the rider's drift allowed for)
        // and the least closing speed (m/s) an aim allows for
        public const float MinRadius = 0.9f, MaxRadius = 1.5f, AimSpread = 4f, LeadFactor = 0.6f, MinClosing = 4f;

        // Boulders alive at once; a boulder that is due waits for room
        public const int MaxActive = 4;

        // Gone once this far behind the rider (m), or this old (s), or out of the couloir
        public const float DespawnBehind = 40f, MaxAge = 20f;

        // How a boulder drops off a wall (m/s2), and how high over the snow it is out of the rider's reach (m)
        private const float Gravity = 9.81f, OverHead = 2.4f;

        // A boulder off a wall starts this far out from the rock (m)
        private const float WallGap = 0.3f;

        // A rolling boulder keeps this far inside its gully's floor (m)
        private const float FloorMargin = 2f;

        // How long a boulder that found no room waits before it tries again (s)
        private const float RetryDelay = 1f;

        private readonly List<RockfallBoulder> _boulders = new List<RockfallBoulder>();
        private readonly List<BoulderEvent> _events = new List<BoulderEvent>();
        private readonly List<int> _spawned = new List<int>();
        private readonly int _seed;
        private readonly int _courseSeed;
        private uint _rng;
        private float _nextIn;
        private int _timedCycle;
        private int _nextId;

        public RockfallSim(int seed, int courseSeed)
        {
            _seed = seed;
            _courseSeed = courseSeed;
            Reset();
        }

        /// <summary>The seed the course's gullies are found with (the terrain's).</summary>
        public int CourseSeed => _courseSeed;

        public IReadOnlyList<RockfallBoulder> Boulders => _boulders;

        /// <summary>Boulders that met the rider during the last Step.</summary>
        public IReadOnlyList<BoulderEvent> Events => _events;

        /// <summary>Ids of boulders that broke loose during the last Step.</summary>
        public IReadOnlyList<int> Spawned => _spawned;

        /// <summary>The course z of the sim's z 0: its boulders and its rider are in the world, the couloir is on the course.</summary>
        public double OriginZ { get; private set; }

        /// <summary>The world's origin is at originZ on the course now (it moves on a long run): every boulder keeps its place on the course.</summary>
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
            _events.Clear();
            _spawned.Clear();
            _rng = unchecked((uint)_seed * 2654435761u) | 1u;
            _nextIn = FirstDelay;
            _timedCycle = -1;
            _nextId = 1;
        }

        /// <summary>Seconds between boulders in a cycle's couloir, before jitter: MaxInterval in the first, MinInterval from the fourth.</summary>
        public static float Interval(int cycle)
        {
            float t = cycle <= 0 ? 0f : Math.Min(1f, cycle / 3f);
            return MaxInterval + (MinInterval - MaxInterval) * t;
        }

        // True where boulders fall for a rider at (x, z): on a gully of a couloir, from StartInto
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
        /// Starts a boulder now at (x, z) moving (vx, vz) m/s, whatever else is rolling: for a
        /// scripted moment or a test. It is not in Spawned; it meets the rider and goes by the same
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
                Radius = Math.Max(0.1f, radius),
                FromWall = fromWall
            };
            _boulders.Add(boulder);
            return boulder.Id;
        }

        public void Step(float dt, AvalancheRider rider)
        {
            _events.Clear();
            _spawned.Clear();
            if (dt <= 0f) return;

            Schedule(dt, rider);

            for (int i = _boulders.Count - 1; i >= 0; i--)
            {
                RockfallBoulder b = _boulders[i];

                // Round the gully's bends with the gully
                double courseZ = b.Z + OriginZ;
                b.VX = b.Across + (float)((CourseMap.AlongGully(_courseSeed, b.X, courseZ, courseZ + b.VZ * dt) - b.X) / dt);
                if (b.Fall > 0f)
                {
                    b.FallSpeed += Gravity * dt;
                    b.Fall = Math.Max(0f, b.Fall - b.FallSpeed * dt);
                }

                // Where it is from the rider, and how it moves from them, before this step
                float dx = b.X - rider.X;
                float dz = b.Z - rider.Z;
                float wx = b.VX - rider.LateralSpeed;
                float wz = b.VZ - rider.Speed;

                b.X += b.VX * dt;
                b.Z += b.VZ * dt;
                b.Roll += (float)Math.Sqrt(b.VX * b.VX + b.VZ * b.VZ) * dt / b.Radius;
                b.Age += dt;

                if (!b.Resolved) Resolve(ref b, rider, dx, dz, wx, wz, dt);

                if (b.Z < rider.Z - DespawnBehind || b.Age > MaxAge || CourseMap.SectionAt(b.Z + OriginZ) != CourseSection.Couloir)
                {
                    _boulders.RemoveAt(i);
                }
                else
                {
                    _boulders[i] = b;
                }
            }
        }

        // The clock for the next boulder runs while the rider is where boulders fall
        private void Schedule(float dt, AvalancheRider rider)
        {
            if (!InRockfall(rider.X, rider.Z + OriginZ, out int cycle, out CouloirGully gully)) return;

            // A couloir's first boulder comes FirstDelay after the rider first gets far enough in
            if (cycle != _timedCycle)
            {
                _timedCycle = cycle;
                _nextIn = FirstDelay;
            }

            _nextIn -= dt;
            if (_nextIn > 0f) return;

            if (_boulders.Count < MaxActive && Spawn(rider, gully))
            {
                _nextIn = Interval(cycle) + Range(-IntervalJitter, IntervalJitter);
            }
            else
            {
                _nextIn = RetryDelay;
            }
        }

        // One boulder down the rider's gully: rolling from ahead, or off one of its walls
        private bool Spawn(AvalancheRider rider, in CouloirGully gully)
        {
            bool wall = Next01() < WallShare;
            float ahead = wall ? Range(WallAheadMin, WallAheadMax) : Range(AheadMin, AheadMax);
            float vz = Range(RollMin, RollMax);
            float radius = Range(MinRadius, MaxRadius);
            float aim = Range(-AimSpread, AimSpread);
            float side = Next01() < 0.5f ? -1f : 1f;

            // Aimed where the rider's drift will have taken them when they meet it, on the floor
            float z = rider.Z + ahead;
            if (!FloorAt(gully, z + OriginZ, out CouloirGully floor)) return false;
            float arrival = ahead / Math.Max(MinClosing, rider.Speed - vz);
            // (measured across the gully: a rider who only follows its bends is not drifting)
            double riderZ = rider.Z + OriginZ;
            float along = (float)CourseMap.AlongGully(_courseSeed, rider.X, riderZ, z + OriginZ);
            float bend = (float)(CourseMap.AlongGully(_courseSeed, rider.X, riderZ, riderZ + 1) - rider.X) * rider.Speed;
            float target = along + (rider.LateralSpeed - bend) * arrival * LeadFactor + aim;
            target = Clamp(target, (float)floor.FloorLeftX + FloorMargin, (float)floor.FloorRightX - FloorMargin);

            float x = target, vx = 0f, fall = 0f;
            if (wall)
            {
                // Off the edge of the rock on one side, across to the target as the rider gets there
                x = side < 0f
                    ? Math.Min((float)floor.RockLeftX + CouloirFaces.Guide + radius + WallGap, (float)floor.FloorLeftX)
                    : Math.Max((float)floor.RockRightX - CouloirFaces.Guide - radius - WallGap, (float)floor.FloorRightX);
                fall = (float)(side < 0f ? floor.LeftFaceHeight : floor.RightFaceHeight);
                vx = Clamp((target - x) / arrival, -MaxAcross, MaxAcross);
            }

            var boulder = new RockfallBoulder
            {
                Id = _nextId++,
                X = x,
                Z = z,
                VX = vx,
                VZ = vz,
                Across = vx,
                Fall = fall,
                Radius = radius,
                FromWall = wall
            };
            _boulders.Add(boulder);
            _spawned.Add(boulder.Id);
            return true;
        }

        /// <summary>
        /// Where across the slope a boulder will be from the rider when the two draw level (m, + to their
        /// right), both keeping to the gully as they are now; false when they are not closing. along is how
        /// far apart they are down the slope now.
        /// </summary>
        public bool Meets(in RockfallBoulder b, in AvalancheRider rider, out float along, out float offset)
        {
            along = b.Z - rider.Z;
            offset = 0f;
            float gain = b.VZ - rider.Speed;
            if (along * gain >= 0f) return false;

            double riderZ = rider.Z + OriginZ;
            float here = (float)CourseMap.AlongGully(_courseSeed, b.X, b.Z + OriginZ, riderZ);
            float bend = (float)(CourseMap.AlongGully(_courseSeed, rider.X, riderZ, riderZ + 1) - rider.X) * rider.Speed;
            offset = here - rider.X + (b.Across - (rider.LateralSpeed - bend)) * (-along / gain);
            return true;
        }

        // The gully's own floor at z (it swings down the couloir)
        private bool FloorAt(in CouloirGully gully, double z, out CouloirGully floor)
        {
            double centre = CourseMap.GullyCentreX(_courseSeed, gully.Cycle, gully.Index, z);
            return CourseMap.TryGetGully(_courseSeed, centre, z, out floor) && floor.Index == gully.Index && floor.Cycle == gully.Cycle;
        }

        // Once: the boulder touches the rider during this step (a hit, or a hop over it), or
        // draws level with them along the slope without touching (close or not)
        private void Resolve(ref RockfallBoulder b, AvalancheRider rider, float dx, float dz, float wx, float wz, float dt)
        {
            float reach = b.Radius + AvalancheSim.RiderRadius;

            // Two circles on the snow: closest during the step
            float ww = wx * wx + wz * wz;
            float t = ww > 1e-6f ? Clamp(-(dx * wx + dz * wz) / ww, 0f, dt) : 0f;
            float cx = dx + wx * t;
            float cz = dz + wz * t;
            if (cx * cx + cz * cz < reach * reach && b.Fall < OverHead)
            {
                b.Resolved = true;
                if (rider.Altitude >= 2f * b.Radius * AvalancheSim.HopClearance)
                {
                    Emit(b.Id, BoulderOutcome.Hopped, cx);
                }
                else if (rider.Vulnerable)
                {
                    Emit(b.Id, BoulderOutcome.Hit, cx);
                }
                return;
            }

            float after = dz + wz * dt;
            if ((dz > 0f && after <= 0f) || (dz < 0f && after >= 0f))
            {
                b.Resolved = true;
                float offset = dx + wx * (-dz / wz);
                if (Math.Abs(offset) - reach < AvalancheSim.NearMissMargin && rider.Vulnerable)
                {
                    Emit(b.Id, BoulderOutcome.NearMiss, offset);
                }
            }
        }

        private void Emit(int id, BoulderOutcome outcome, float offset)
        {
            _events.Add(new BoulderEvent { Id = id, Outcome = outcome, Side = offset < 0f ? -1f : 1f });
        }

        private static float Clamp(float v, float min, float max)
        {
            return v < min ? min : (v > max ? max : v);
        }

        private float Next01()
        {
            // xorshift32, as AvalancheSim
            _rng ^= _rng << 13;
            _rng ^= _rng >> 17;
            _rng ^= _rng << 5;
            return (_rng >> 8) * (1f / 16777216f);
        }

        private float Range(float min, float max)
        {
            return min + (max - min) * Next01();
        }
    }
}
