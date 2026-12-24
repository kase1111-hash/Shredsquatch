using System;
using System.Collections.Generic;
using Shredsquatch.Terrain;

namespace Shredsquatch.Modes
{
    /// <summary>The kinds of vehicle in the streets.</summary>
    public enum VehicleKind
    {
        /// <summary>A small car, both ways.</summary>
        Car = 0,
        /// <summary>A van, taller than a car, both ways.</summary>
        Van = 1,
        /// <summary>A snow plow: slow and wide, downhill only, at most one per street.</summary>
        Plow = 2
    }

    /// <summary>How a vehicle met the rider.</summary>
    public enum VehicleOutcome
    {
        /// <summary>It knocked the rider down: under HopFactor of its roof while their footprints overlapped.</summary>
        Hit = 0,
        /// <summary>It passed within CloseCallMargin without touching.</summary>
        CloseCall = 1,
        /// <summary>The rider stayed above it the whole time their footprints overlapped.</summary>
        Hopped = 2,
        /// <summary>A car (never a plow) about to meet the rider in its path sounded its horn.</summary>
        Horn = 3
    }

    /// <summary>
    /// One vehicle, in world metres: on a street, straight up or down the hill (Axis 0), or on a road
    /// across it (Axis 1). It drives one way for life and never turns.
    /// </summary>
    public struct TownVehicle
    {
        public int Id;
        public VehicleKind Kind;
        /// <summary>The cycle its place is in, and its street (Axis 1: the number of its pair, CrossCar).</summary>
        public int Cycle, Street;
        /// <summary>On a street: +1, +2 downhill (on the street's +x side, outwards), -1, -2 uphill (StreetPlan). On a road across: +1 bound for +x, -1 for -x.</summary>
        public int Lane;
        /// <summary>0: along z, on a street. 1: along x, on the road across at Crossing, Place in its pair.</summary>
        public int Axis, Crossing, Place;
        public float X, Z, VX, VZ;
        /// <summary>The speed it was dealt (m/s): what it drives at with nothing in its way.</summary>
        public float Cruise;
        /// <summary>The body (m): half length, half width, and the roof's height (what a hop must clear).</summary>
        public float HalfLength, HalfWidth, Roof;
        public float Age;
        /// <summary>Its paint, and any number to tell its shape by.</summary>
        public int Paint, Look;
        /// <summary>Put there by hand (Launch): it stops for no light and no other vehicle.</summary>
        public bool Free;
        /// <summary>Slowing down, or held: its brake lights are on.</summary>
        public bool Braking;
        /// <summary>One more than the crossing it has made up its mind to drive over; 0 for none.</summary>
        public int Committed;
        /// <summary>Meeting state: overlapping the rider now, dipped under the roof in this overlap, done with the rider, horn sounded.</summary>
        public bool Overlapping, Dipped, Resolved, Honked;
        /// <summary>
        /// On a street: how far down the slope of the rider it was when last looked at (m), so drawing level
        /// between two steps still counts; 0 before the first look. On a road across: the nearest it has come
        /// to the rider on its way past (m).
        /// </summary>
        public float Gap;

        /// <summary>The way it points along its axis.</summary>
        public int Heading => Lane >= 0 ? 1 : -1;
        /// <summary>Half its reach along x and along z (m).</summary>
        public float HalfX => Axis == 0 ? HalfWidth : HalfLength;
        public float HalfZ => Axis == 0 ? HalfLength : HalfWidth;
    }

    /// <summary>A vehicle meeting the rider during a step.</summary>
    public struct VehicleEvent
    {
        public int Id;
        public VehicleKind Kind;
        public VehicleOutcome Outcome;
        /// <summary>-1 when the vehicle was on the rider's -x side, +1 on the +x side.</summary>
        public float Side;
        /// <summary>m/s between them at the moment of the event (on a street, along it).</summary>
        public float ClosingSpeed;
        /// <summary>The vehicle's centre then (world m).</summary>
        public float X, Z;
    }

    /// <summary>
    /// The traffic of the places with streets (StreetPlans: Hollypine first): one fleet, in whichever of
    /// them the rider is. On every street near the rider cars and vans both ways and snow plows downhill,
    /// spawned as the rider comes; they keep their distance, stop at the lines when the signals say so,
    /// queue, and pull away on their green (Drive). On the roads across, CrossTraffic's cars, which are
    /// where the run's clock says and always meet green. None of them minds the rider, who meets them by
    /// distance (no colliders): Hit (under HopFactor * Roof while their footprints overlap, if vulnerable),
    /// Hopped (stayed above it the whole overlap), CloseCall (passed within CloseCallMargin without
    /// touching) and Horn (a car about to meet the rider). Pure and deterministic from its seed and the
    /// clock it is given. Allocates nothing per step once its lists have grown.
    /// </summary>
    public sealed class TrafficSim
    {
        /// <summary>The spawn horizon ahead of the rider: fog + AheadOverFog, clamped (m).</summary>
        public const float AheadMin = 110f, AheadMax = 230f, AheadOverFog = 30f;
        /// <summary>The horizon creeps on even when the rider stops (m/s); once it is as far ahead as it goes, the cars that come up keep coming at this pace.</summary>
        public const float MinHorizonSpeed = 6f;
        /// <summary>Gone this far behind the rider (m), and after so long whatever it is doing (s: a car may wait at several lights).</summary>
        public const float DespawnBehind = 40f, MaxAge = 180f;
        public const float HopFactor = 0.9f;
        public const float CloseCallMargin = 1.5f;
        /// <summary>Seconds to contact at which a car on a street sounds its horn, and one that crosses.</summary>
        public const float HornTime = 1.2f, CrossHornTime = 1.6f;
        /// <summary>No two horns within this long of each other (s), those on the streets and those that cross each for themselves.</summary>
        public const float HornGap = 1f;
        /// <summary>What crosses sounds its horn, and is warned of, when it would miss the rider by no more than this (s).</summary>
        public const float CrossSlack = 0.4f;
        /// <summary>Seconds to contact at which Warning reports a vehicle.</summary>
        public const float WarnTime = 2.5f;
        public const float RiderRadius = 0.5f;
        /// <summary>Somebody crossing keeps this far from a vehicle's nose and tail (m), or from one held at a red light.</summary>
        public const float CrossingMargin = 3f, HeldMargin = 1f;

        // ---- Driving --------------------------------------------------------------------------------
        /// <summary>Pulling away, a car and a plow, and braking (m/s2).</summary>
        public const float CarPull = 2.5f, PlowPull = 1.5f, Brake = 4f;
        /// <summary>One that would have to brake harder than this (m/s2) for a light that turns yellow drives on.</summary>
        public const float HardBrake = 5.5f;
        /// <summary>Metres between two that stand, and between a nose and its line.</summary>
        public const float StandGap = 2f, LineGap = 0.2f;
        /// <summary>A car has its tail out of the crossing this long before the road across turns green (s), or it does not go.</summary>
        public const float ClearEarly = 0.5f;
        /// <summary>Nothing new is put within this of another in the lane, bumper to bumper (m).</summary>
        public const float SpawnClear = 15f;

        // ---- What crosses ---------------------------------------------------------------------------
        /// <summary>The roads across that are live: from this far up the hill of the rider to this far down it (m).</summary>
        public const float CrossBehind = 25f, CrossAhead = 150f;
        /// <summary>How far along them (m): the shops hide what is further off. From CornerAhead before a road, where a rider begins to look round the corners, as far as the fog lets them see, up to CrossFar.</summary>
        public const float CrossReach = 100f, CrossFar = 160f, CornerAhead = 35f;

        /// <summary>Bodies (m): half length, half width, roof height.</summary>
        public const float CarHalfLength = 2.2f, CarHalfWidth = 0.9f, CarRoof = 1.45f;
        public const float VanHalfLength = 2.5f, VanHalfWidth = 1.0f, VanRoof = 1.85f;
        /// <summary>The plow's blade is 3.5 m wide.</summary>
        public const float PlowHalfLength = 3.6f, PlowHalfWidth = 1.75f, PlowRoof = 2.6f;

        private const int Paints = 6;

        // Ranks kept over the cap, so that one at the edge of it does not come and go
        private const int CrossSpare = 4;

        /// <summary>How far past either end of the streets a car drives before it is gone (m).</summary>
        public const float PastTheEnd = 5f;

        private readonly List<TownVehicle> _vehicles = new List<TownVehicle>();
        private readonly List<VehicleEvent> _events = new List<VehicleEvent>();
        private readonly Dictionary<long, float> _laneNext = new Dictionary<long, float>();
        private readonly List<long> _laneKeys = new List<long>();
        private readonly int _seed, _townSeed;
        private readonly IReadOnlyList<StreetPlan> _plans;
        private readonly CrossCar[] _found = new CrossCar[32];
        private readonly int[] _rank = new int[32];
        private StreetPlan _plan;
        private double _clock;
        private float _hillHorn, _crossHorn;
        private uint _rng;
        private int _nextId;
        private float _horizon;
        private int _horizonCycle = int.MinValue;

        /// <summary>The fog's visibility (m), set each frame from the sky: the spawn horizon follows it.</summary>
        public float Fog = 120f;

        /// <summary>Fewer cars on the roads across (StreetRates.LightMaxCross), for a phone.</summary>
        public bool Light;

        /// <summary>
        /// A sim rolling its own dice from seed, on the streets of the course of townSeed: of every place in
        /// plans, StreetPlans.All when none are given.
        /// </summary>
        public TrafficSim(int seed, int townSeed, IReadOnlyList<StreetPlan> plans = null)
        {
            _seed = seed;
            _townSeed = townSeed;
            _plans = plans ?? StreetPlans.All;
            _plan = _plans[0];
            Reset();
        }

        /// <summary>The streets it drives: of the place the rider is in, or was in last.</summary>
        public StreetPlan Plan => _plan;

        /// <summary>The course seed whose streets this sim drives.</summary>
        public int TownSeed => _townSeed;

        /// <summary>How far ahead of the rider vehicles appear (m).</summary>
        public float SpawnAhead => Math.Max(AheadMin, Math.Min(AheadMax, Fog + AheadOverFog));

        public IReadOnlyList<TownVehicle> Vehicles => _vehicles;

        /// <summary>Vehicles that met the rider during the last Step.</summary>
        public IReadOnlyList<VehicleEvent> Events => _events;

        /// <summary>The course z of the sim's z 0: its vehicles and its rider are in the world, the town is on the course.</summary>
        public double OriginZ { get; private set; }

        /// <summary>The world's origin is at originZ on the course now (it moves on a long run): everything keeps its place on the course.</summary>
        public void SetOrigin(double originZ)
        {
            float dz = (float)(OriginZ - originZ);
            OriginZ = originZ;
            if (dz == 0f) return;

            for (int i = 0; i < _vehicles.Count; i++)
            {
                TownVehicle b = _vehicles[i];
                b.Z += dz;
                _vehicles[i] = b;
            }
            _horizon += dz;
            _laneKeys.Clear();
            foreach (long key in _laneNext.Keys) _laneKeys.Add(key);
            for (int i = 0; i < _laneKeys.Count; i++) _laneNext[_laneKeys[i]] += dz;
        }

        /// <summary>No vehicles, the dice back at their start.</summary>
        public void Reset()
        {
            _events.Clear();
            Clear();
            _rng = unchecked((uint)_seed * 2654435761u) | 1u;
            _nextId = 1;
        }

        private void Clear()
        {
            _vehicles.Clear();
            _laneNext.Clear();
            _horizonCycle = int.MinValue;
            _hillHorn = _crossHorn = HornGap;
        }

        // The place the rider is in, if any
        private bool TryPlan(double z, out StreetPlan plan, out int cycle)
        {
            for (int i = 0; i < _plans.Count; i++)
            {
                plan = _plans[i];
                if (plan.TryGet(z, out cycle)) return true;
            }
            plan = null;
            cycle = -1;
            return false;
        }

        /// <summary>
        /// Moves every vehicle through the dt seconds that end at runSeconds on the run's clock (which the
        /// signals and all that crosses go by), meets each with the rider, spawns new ones on the live streets
        /// while the rider is among them, and drops those gone out of range. In another place than before, it
        /// begins afresh there.
        /// </summary>
        public void Step(float dt, double runSeconds, AvalancheRider rider)
        {
            _events.Clear();
            if (!(dt > 0f)) return;

            _clock = runSeconds;
            _hillHorn += dt;
            _crossHorn += dt;
            bool here = TryPlan(rider.Z + OriginZ, out StreetPlan plan, out int cycle);
            // From above the first crossing is seen before its street begins: what crosses is there by then, not made in sight
            bool near = here || TryPlan(rider.Z + OriginZ + StreetPlans.Approach, out plan, out cycle);
            if (near && plan != _plan)
            {
                Clear();
                _plan = plan;
            }
            if (here) Schedule(dt, rider, cycle);
            Drive(dt);
            CrossCars(dt, rider, near, cycle);

            float ahead = SpawnAhead;
            for (int i = _vehicles.Count - 1; i >= 0; i--)
            {
                TownVehicle b = _vehicles[i];
                float dx = b.X - rider.X, dz = b.Z - rider.Z;
                float wx = b.VX - rider.LateralSpeed, wz = b.VZ - rider.Speed;
                b.X += b.VX * dt;
                b.Z += b.VZ * dt;
                b.Age += dt;
                Resolve(ref b, rider, dx, dz, wx, wz, dt);
                if (b.Axis == 0 && Gone(b, rider, ahead)) _vehicles.RemoveAt(i);
                else _vehicles[i] = b;
            }
        }

        private bool Gone(in TownVehicle b, in AvalancheRider rider, float ahead)
        {
            double v = b.Z + OriginZ - _plan.Start(b.Cycle);
            return b.Z < rider.Z - DespawnBehind || b.Z > rider.Z + ahead + 60f || b.Age > MaxAge
                || v < -PastTheEnd || v > _plan.RoadEnd + PastTheEnd || Math.Abs(b.X - rider.X) > (float)_plan.LiveReach + 60f;
        }

        /// <summary>
        /// Puts a vehicle on street `street` lane `lane` (+1 downhill) of a cycle's town at z now,
        /// moving at speed m/s with its lane (for tests and scripted moments); not counted against
        /// the cap, it stops for nothing, and a plow in an uphill lane drives uphill. Returns its id.
        /// </summary>
        public int Launch(int cycle, int street, int lane, VehicleKind kind, float z, float speed)
        {
            if (lane == 0) lane = 1;
            float cx = (float)_plan.CentreX(_townSeed, cycle, street);
            TownVehicle b = Body(cycle, street, lane, kind, cx, z);
            b.Cruise = Math.Abs(speed);
            b.VZ = b.Heading * b.Cruise;
            b.Free = true;
            _vehicles.Add(b);
            return b.Id;
        }

        private void Schedule(float dt, AvalancheRider rider, int cycle)
        {
            float ahead = SpawnAhead;
            if (cycle != _horizonCycle)
            {
                _horizonCycle = cycle;
                _horizon = rider.Z + ahead;
                _laneNext.Clear();
            }
            float creep = Math.Max(_horizon + Math.Max(MinHorizonSpeed, rider.Speed) * dt, rider.Z + ahead * 0.5f);
            _horizon = Math.Min(creep, rider.Z + ahead);
            // A rider who waits at a light: the streets do not run dry before them
            float idle = Math.Max(0f, Math.Min(creep - _horizon, (MinHorizonSpeed - Math.Max(0f, rider.Speed)) * dt));

            StreetRates rates = _plan.Rates;
            double reach = _plan.LiveReach;
            int k0 = _plan.NearestStreet(_townSeed, cycle, rider.X - reach);
            int k1 = _plan.NearestStreet(_townSeed, cycle, rider.X + reach);
            int lanes = _plan.LanesEachWay;
            for (int k = k0; k <= k1; k++)
            {
                double cx = _plan.CentreX(_townSeed, cycle, k);
                if (Math.Abs(cx - rider.X) > reach) continue;
                for (int lane = -lanes; lane <= lanes; lane++)
                {
                    if (lane == 0) continue;
                    long key = ((long)cycle << 40) ^ ((long)k << 4) ^ (lane + 7);
                    if (!_laneNext.TryGetValue(key, out float next)) next = _horizon + Range(0, rates.UpGapMax);
                    if (lane < 0) next -= idle;
                    if (_horizon >= next)
                    {
                        if (OnTheHill() < rates.MaxHill) Spawn(cycle, k, lane, (float)cx, next);
                        next += lane > 0 ? Range(rates.DownGapMin, rates.DownGapMax) : Range(rates.UpGapMin, rates.UpGapMax);
                    }
                    _laneNext[key] = next;
                }
            }
        }

        private int OnTheHill()
        {
            int count = 0;
            for (int i = 0; i < _vehicles.Count; i++) count += _vehicles[i].Axis == 0 ? 1 : 0;
            return count;
        }

        private void Spawn(int cycle, int k, int lane, float cx, float z)
        {
            double v = z + OriginZ - _plan.Start(cycle);
            if (v < 0 || v > _plan.RoadEnd) return;

            StreetRates rates = _plan.Rates;
            VehicleKind kind = VehicleKind.Car;
            if (lane > 0 && Next01() < rates.PlowShare && !PlowOn(cycle, k)) kind = VehicleKind.Plow;
            else if (Next01() < rates.VanShare) kind = VehicleKind.Van;

            TownVehicle b = Body(cycle, k, lane, kind, cx, z);
            b.Cruise = kind == VehicleKind.Plow ? Range(rates.PlowMin, rates.PlowMax) : lane > 0 ? Range(rates.DownMin, rates.DownMax) : Range(rates.UpMin, rates.UpMax);

            // Never in the middle of a crossing, nor on top of another
            OffTheCrossing(ref b);
            if (!RoomFor(b)) return;
            b.VZ = b.Heading * SpeedFor(b, _vehicles.Count, b.Cruise, 0.05f, out _);
            _vehicles.Add(b);
        }

        // One that would stand across a crossing's lines waits its turn in front of them
        private void OffTheCrossing(ref TownVehicle b)
        {
            StreetCrossing c = _plan.Crossing;
            double top0 = _plan.Start(b.Cycle) - OriginZ;
            for (int i = 0; i < _plan.Crossings; i++)
            {
                double top = top0 + _plan.CrossingV(i), from = top + c.StopDown, to = top + c.StopUp;
                if (b.Z + b.HalfLength < from || b.Z - b.HalfLength > to) continue;
                b.Z = (float)(b.Heading > 0 ? from - 1 - b.HalfLength : to + 1 + b.HalfLength);
                return;
            }
        }

        private bool RoomFor(in TownVehicle b)
        {
            for (int i = 0; i < _vehicles.Count; i++)
            {
                TownVehicle o = _vehicles[i];
                if (SameLane(b, o) && Math.Abs(o.Z - b.Z) < o.HalfLength + b.HalfLength + SpawnClear) return false;
            }
            return true;
        }

        private static bool SameLane(in TownVehicle a, in TownVehicle b)
        {
            return a.Axis == 0 && b.Axis == 0 && a.Lane == b.Lane && a.Street == b.Street && a.Cycle == b.Cycle;
        }

        #region Driving

        // Every vehicle on a street takes its speed for this step from where all of them stand now; they are
        // moved after that
        private void Drive(float dt)
        {
            for (int i = 0; i < _vehicles.Count; i++)
            {
                TownVehicle b = _vehicles[i];
                if (b.Axis != 0 || b.Free) continue;
                float was = Math.Abs(b.VZ);
                float pull = b.Kind == VehicleKind.Plow ? PlowPull : CarPull;
                float now = SpeedFor(b, i, Math.Min(b.Cruise, was + pull * dt), dt, out b.Committed);
                b.Braking = now < 0.3f || now < was - 0.5f * dt;
                b.VZ = b.Heading * now;
                _vehicles[i] = b;
            }
        }

        // How fast it may go, no faster than most: behind what is before it, and up to a line it may not cross.
        // committed: the crossing it goes over (TownVehicle.Committed). self: its place in the list; one that is
        // only about to be put there comes last, stands still, and is given a speed it can stop from
        private float SpeedFor(in TownVehicle b, int self, float most, float dt, out int committed)
        {
            committed = b.Committed;
            float speed = Math.Abs(b.VZ), going = self < _vehicles.Count ? speed : most;

            int before = Before(b, self, out float room);
            if (before >= 0) most = Math.Min(most, Slowed(speed, room - StandGap, Math.Abs(_vehicles[before].VZ), dt));

            int crossing = NextLine(b, out float line);
            if (crossing < 0 || committed == crossing + 1) return most;
            if (line <= going * going / (2f * Brake) + going * dt + 0.5f && MayCross(b, crossing, line, going, before, room))
            {
                committed = crossing + 1;
                return most;
            }
            return Math.Min(most, Slowed(speed, line - LineGap, 0f, dt));
        }

        // The nearest before it in its lane, and the metres between them, bumper to bumper; -1 for none
        private int Before(in TownVehicle b, int self, out float room)
        {
            int before = -1;
            room = float.PositiveInfinity;
            for (int i = 0; i < _vehicles.Count; i++)
            {
                TownVehicle o = _vehicles[i];
                if (i == self || !SameLane(b, o)) continue;
                float on = b.Heading * (o.Z - b.Z);
                if (on < 0f || (on == 0f && i > self)) continue;
                on -= o.HalfLength + b.HalfLength;
                if (on >= room) continue;
                room = on;
                before = i;
            }
            return before;
        }

        // The next crossing it has not driven into yet, and how far its nose is from the line there; -1 for none
        private int NextLine(in TownVehicle b, out float line)
        {
            StreetCrossing c = _plan.Crossing;
            double nose = b.Z + b.Heading * b.HalfLength + OriginZ - _plan.Start(b.Cycle);
            int next = -1;
            line = float.PositiveInfinity;
            for (int i = 0; i < _plan.Crossings; i++)
            {
                float to = (float)(b.Heading * (_plan.CrossingV(i) + (b.Heading > 0 ? c.StopDown : c.StopUp) - nose));
                if (to < 0f || to >= line) continue;
                line = to;
                next = i;
            }
            return next;
        }

        // Over the crossing: not on red, not on yellow unless it can hardly stop any more, only with its tail out
        // of the way before anything crosses, and only with room for all of it on the far side. That last has no
        // exception for one before it that is moving: it may stop
        private bool MayCross(in TownVehicle b, int crossing, float line, float speed, int before, float room)
        {
            StreetSignalTiming signals = _plan.Signals;
            double phase = _plan.Phase(_clock, b.Street, crossing);
            StreetLight light = signals.Hill(phase);
            if (light == StreetLight.Red) return false;
            if (light == StreetLight.Yellow && line >= speed * speed / (2f * HardBrake)) return false;

            StreetCrossing c = _plan.Crossing;
            float over = line + (float)(b.Heading > 0 ? c.RoadTo - c.StopDown : c.StopUp - c.RoadFrom) + 2f * b.HalfLength;
            if (room < over + StandGap) return false;

            float cruise = b.Cruise;
            if (before >= 0 && room < 60f) cruise = Math.Min(cruise, _vehicles[before].Cruise);
            float pull = b.Kind == VehicleKind.Plow ? PlowPull : CarPull;
            return SecondsFor(over, speed, cruise, pull) + ClearEarly <= signals.ToCrossGreen(phase);
        }

        // Seconds to drive so far from a speed, pulling away up to cruise
        private static float SecondsFor(float metres, float speed, float cruise, float pull)
        {
            if (speed >= cruise) return metres / Math.Max(0.1f, cruise);
            float gaining = (cruise * cruise - speed * speed) / (2f * pull);
            if (gaining >= metres) return ((float)Math.Sqrt(speed * speed + 2f * pull * metres) - speed) / pull;
            return (cruise - speed) / pull + (metres - gaining) / cruise;
        }

        // The speed for the next dt seconds of one that must be down to end m/s in so many metres: Brake, begun
        // in time; harder when it has less than that
        private static float Slowed(float speed, float metres, float end, float dt)
        {
            if (metres <= 0f) return Math.Max(0f, Math.Min(end, speed) - Brake * dt);
            float step = Brake * dt;
            float safe = (float)Math.Sqrt(step * step + end * end + 2f * Brake * metres) - step;
            if (safe >= speed) return safe;
            float need = Math.Max(Brake, (speed * speed - end * end) / (2f * metres));
            return Math.Max(0f, Math.Max(safe, speed - 1.1f * need * dt));
        }

        #endregion

        // What crosses near the rider, as CrossTraffic has it at the start of this step: those there already
        // are put in their places, the rest come and go. The nearest are always among them
        private void CrossCars(float dt, in AvalancheRider rider, bool here, int cycle)
        {
            int most = here ? Math.Min(Light ? _plan.Rates.LightMaxCross : _plan.Rates.MaxCross, _found.Length - CrossSpare) : 0;
            int found = 0;
            if (most > 0)
            {
                double z = rider.Z + OriginZ;
                float reach = NearARoad(cycle, z) ? Math.Max(CrossReach, Math.Min(CrossFar, Fog)) : CrossReach;
                found = CrossTraffic.Near(_plan, _townSeed, cycle, _clock, rider.X, z, CrossBehind, CrossAhead, reach, most + CrossSpare, _found);
            }

            int there = 0;
            for (int j = 0; j < found; j++) _rank[j] = -1;
            for (int i = _vehicles.Count - 1; i >= 0; i--)
            {
                TownVehicle b = _vehicles[i];
                if (b.Axis != 1) continue;
                int j = b.Cycle == cycle ? RankOf(b, found) : -1;
                if (j < 0)
                {
                    RemoveCross(i, found);
                    continue;
                }
                _rank[j] = i;
                there++;
                Place(ref b, _found[j], dt);
                _vehicles[i] = b;
            }

            for (int j = 0; j < Math.Min(found, most); j++)
            {
                if (_rank[j] >= 0) continue;
                if (there == most)
                {
                    // One of those there is over the cap: the last of them makes room
                    int last = found - 1;
                    while (_rank[last] < 0) last--;
                    RemoveCross(_rank[last], found);
                    _rank[last] = -1;
                    there--;
                }
                CrossCar car = _found[j];
                VehicleKind kind = CrossTraffic.KindOf(_plan, _townSeed, cycle, car, Paints, out int paint, out int look);
                TownVehicle b = Shaped(kind);
                b.Id = _nextId++;
                b.Cycle = cycle;
                b.Street = car.Pair;
                b.Lane = car.Way;
                b.Axis = 1;
                b.Crossing = car.Crossing;
                b.Place = car.Place;
                b.Paint = paint;
                b.Look = look;
                b.Z = (float)(CrossTraffic.ZAt(_plan, cycle, car.Crossing, car.Way) - OriginZ);
                Place(ref b, car, dt);
                _rank[j] = _vehicles.Count;
                _vehicles.Add(b);
                there++;
            }
        }

        private void Place(ref TownVehicle b, in CrossCar car, float dt)
        {
            b.Cruise = (float)CrossTraffic.Speed(_plan);
            b.VX = b.Lane * b.Cruise;
            b.X = car.X - b.VX * dt;
        }

        private int RankOf(in TownVehicle b, int found)
        {
            for (int j = 0; j < found; j++)
            {
                CrossCar c = _found[j];
                if (c.Pair == b.Street && c.Crossing == b.Crossing && c.Way == b.Lane && c.Place == b.Place) return j;
            }
            return -1;
        }

        private void RemoveCross(int at, int found)
        {
            _vehicles.RemoveAt(at);
            for (int j = 0; j < found; j++)
            {
                if (_rank[j] > at) _rank[j]--;
            }
        }

        // A road across is so near before the rider, or beside them, that they can look along it
        private bool NearARoad(int cycle, double z)
        {
            StreetCrossing c = _plan.Crossing;
            double v = z - _plan.Start(cycle);
            for (int i = 0; i < _plan.Crossings; i++)
            {
                double top = _plan.CrossingV(i);
                if (v > top + c.RoadFrom - CornerAhead && v < top + c.RoadTo + CrossBehind) return true;
            }
            return false;
        }

        // A vehicle of a kind in a street's lane, standing still
        private TownVehicle Body(int cycle, int k, int lane, VehicleKind kind, float cx, float z)
        {
            TownVehicle b = Shaped(kind);
            b.Id = _nextId++;
            b.Look = b.Id;
            b.Cycle = cycle;
            b.Street = k;
            b.Lane = lane;
            b.X = cx + (float)_plan.LaneOffset(lane);
            b.Z = z;
            b.Paint = Math.Min(Paints - 1, (int)(Next01() * Paints));
            return b;
        }

        private static TownVehicle Shaped(VehicleKind kind)
        {
            return new TownVehicle
            {
                Kind = kind,
                HalfLength = kind == VehicleKind.Plow ? PlowHalfLength : kind == VehicleKind.Van ? VanHalfLength : CarHalfLength,
                HalfWidth = kind == VehicleKind.Plow ? PlowHalfWidth : kind == VehicleKind.Van ? VanHalfWidth : CarHalfWidth,
                Roof = kind == VehicleKind.Plow ? PlowRoof : kind == VehicleKind.Van ? VanRoof : CarRoof
            };
        }

        private bool PlowOn(int cycle, int k)
        {
            for (int i = 0; i < _vehicles.Count; i++)
            {
                TownVehicle b = _vehicles[i];
                if (b.Kind == VehicleKind.Plow && b.Cycle == cycle && b.Street == k) return true;
            }
            return false;
        }

        // The vehicle's rectangle against the rider's circle, sub-stepped every 0.5 m of relative travel
        private void Resolve(ref TownVehicle b, AvalancheRider rider, float dx, float dz, float wx, float wz, float dt)
        {
            if (b.Resolved) return;

            float closing = b.Axis == 0 ? Math.Abs(wz) : (float)Math.Sqrt(wx * wx + wz * wz);
            float rel = Math.Max(Math.Abs(wz), Math.Abs(wx));
            int steps = 1 + (int)(rel * dt / 0.5f);
            for (int s = 1; s <= steps; s++)
            {
                float t = dt * s / steps;
                float px = dx + wx * t, pz = dz + wz * t;
                float ox = Math.Max(0f, Math.Abs(px) - b.HalfX), oz = Math.Max(0f, Math.Abs(pz) - b.HalfZ);
                bool over = ox * ox + oz * oz < RiderRadius * RiderRadius;
                if (over)
                {
                    b.Overlapping = true;
                    if (rider.Altitude < HopFactor * b.Roof)
                    {
                        b.Dipped = true;
                        if (rider.Vulnerable)
                        {
                            b.Resolved = true;
                            Emit(b, VehicleOutcome.Hit, px, closing);
                            return;
                        }
                    }
                }
                else if (b.Overlapping)
                {
                    b.Resolved = true;
                    if (!b.Dipped) Emit(b, VehicleOutcome.Hopped, px, closing);
                    return;
                }
                else if (b.Axis == 1)
                {
                    // Neither runs along the other's way: once they draw apart again, how near was it?
                    float off = (float)Math.Sqrt(ox * ox + oz * oz);
                    if (b.Gap == 0f || off < b.Gap) b.Gap = off;
                    else if (off > b.Gap + Apart)
                    {
                        if (b.Gap - RiderRadius < CloseCallMargin)
                        {
                            b.Resolved = true;
                            if (rider.Vulnerable && rider.Altitude < HopFactor * b.Roof + 1f) Emit(b, VehicleOutcome.CloseCall, px, closing);
                            return;
                        }
                        b.Gap = off;
                    }
                    continue;
                }
                else
                {
                    // Drawn level without touching: close or not
                    float before = b.Gap != 0f ? b.Gap : dz;
                    if ((before > 0f && pz <= 0f) || (before < 0f && pz >= 0f))
                    {
                        b.Resolved = true;
                        if (ox - RiderRadius < CloseCallMargin && rider.Vulnerable && rider.Altitude < HopFactor * b.Roof + 1f)
                        {
                            Emit(b, VehicleOutcome.CloseCall, px, closing);
                        }
                        return;
                    }
                }
                b.Gap = pz;
            }

            // Horn: a car (not a plow) about to meet a rider in its path
            if (b.Honked || b.Kind == VehicleKind.Plow) return;
            if (b.Axis == 1)
            {
                if (_crossHorn < HornGap || !Meets(b, dx, dz, wx, wz, out float seconds) || seconds >= CrossHornTime) return;
                _crossHorn = 0f;
            }
            else
            {
                if (_hillHorn < HornGap || wz == 0f || Math.Abs(dx) >= b.HalfWidth + 1f || wz * dz >= 0f || Math.Abs(dz / wz) >= HornTime) return;
                _hillHorn = 0f;
            }
            b.Honked = true;
            Emit(b, VehicleOutcome.Horn, dx, closing);
        }

        // Metres two must draw apart again before their nearest is known
        private const float Apart = 0.75f;

        // Will what crosses and the rider be over the same snow, or miss each other by less than CrossSlack
        // seconds, if both go on as they do? seconds: until then
        private static bool Meets(in TownVehicle b, float dx, float dz, float wx, float wz, out float seconds)
        {
            Within(dx, wx, b.HalfX + RiderRadius, out float x0, out float x1);
            Within(dz, wz, b.HalfZ + RiderRadius, out float z0, out float z1);
            seconds = Math.Max(0f, Math.Max(x0, z0));
            return x0 - z1 < CrossSlack && z0 - x1 < CrossSlack && x1 > 0f && z1 > 0f;
        }

        // From when to when an offset d that changes at w m/s is within reach of 0
        private static void Within(float d, float w, float reach, out float from, out float to)
        {
            if (Math.Abs(w) < 1e-3f)
            {
                bool inside = Math.Abs(d) < reach;
                from = inside ? float.NegativeInfinity : float.PositiveInfinity;
                to = inside ? float.PositiveInfinity : float.NegativeInfinity;
                return;
            }
            float a = (-reach - d) / w, c = (reach - d) / w;
            from = Math.Min(a, c);
            to = Math.Max(a, c);
        }

        /// <summary>The soonest unresolved vehicle in the rider's path due within WarnTime, or -1; side as Events (-1 on the rider's -x side).</summary>
        public int Warning(AvalancheRider rider, out float side, out VehicleKind kind)
        {
            side = 0f;
            kind = VehicleKind.Car;
            int best = -1;
            float soonest = WarnTime;
            for (int i = 0; i < _vehicles.Count; i++)
            {
                TownVehicle b = _vehicles[i];
                if (b.Resolved) continue;
                float dx = b.X - rider.X, dz = b.Z - rider.Z, wz = b.VZ - rider.Speed, t;
                if (b.Axis == 1)
                {
                    if (!Meets(b, dx, dz, b.VX - rider.LateralSpeed, wz, out t)) continue;
                }
                else
                {
                    if (Math.Abs(dx) > b.HalfWidth + RiderRadius + 2f || wz * dz >= 0f) continue;
                    t = Math.Abs(dz) / Math.Abs(wz);
                }
                if (t < soonest)
                {
                    soonest = t;
                    best = b.Id;
                    side = dx < 0f ? -1f : 1f;
                    kind = b.Kind;
                }
            }
            return best;
        }

        /// <summary>Metres from (x, z) to the nearest vehicle's footprint (0 inside one), +Infinity when there is none.</summary>
        public float NearestDistance(float x, float z)
        {
            float best = float.PositiveInfinity;
            for (int i = 0; i < _vehicles.Count; i++)
            {
                TownVehicle b = _vehicles[i];
                float ox = Math.Max(0f, Math.Abs(b.X - x) - b.HalfX);
                float oz = Math.Max(0f, Math.Abs(b.Z - z) - b.HalfZ);
                float d = (float)Math.Sqrt(ox * ox + oz * oz);
                if (d < best) best = d;
            }
            return best;
        }

        /// <summary>
        /// May somebody cross the street centred on x at z (world m) in the next seconds? Not while a vehicle
        /// of it is within CrossingMargin of there, or would be before the time is up. One that a red light
        /// holds on its side of there for all that time is no matter, once it is HeldMargin off.
        /// </summary>
        public bool CrossingClear(float x, float z, float seconds)
        {
            for (int i = 0; i < _vehicles.Count; i++)
            {
                TownVehicle b = _vehicles[i];
                if (b.Axis != 0 || Math.Abs(b.X - x) > (float)_plan.LaneOuter) continue;
                float now = b.Z - z, then = now + b.VZ * seconds;
                bool held = HeldBefore(b, z, seconds);
                float reach = b.HalfLength + (held ? HeldMargin : CrossingMargin);
                if (held) then = now;
                if (Math.Min(now, then) <= reach && Math.Max(now, then) >= -reach) return false;
            }
            return true;
        }

        // Its light is red, its line lies before z, and it stays there that long
        private bool HeldBefore(in TownVehicle b, float z, float seconds)
        {
            if (b.Free) return false;
            int crossing = NextLine(b, out float line);
            if (crossing < 0 || b.Committed == crossing + 1) return false;
            float stops = b.Z + b.Heading * (b.HalfLength + line);
            if (b.Heading * (z - stops) < 0f) return false;
            return _plan.Signals.ToHillGreen(_plan.Phase(_clock, b.Street, crossing)) >= seconds;
        }

        private void Emit(in TownVehicle b, VehicleOutcome o, float offset, float closing)
        {
            _events.Add(new VehicleEvent { Id = b.Id, Kind = b.Kind, Outcome = o, Side = offset < 0f ? -1f : 1f, ClosingSpeed = closing, X = b.X, Z = b.Z });
        }

        private float Next01()
        {
            _rng ^= _rng << 13;
            _rng ^= _rng >> 17;
            _rng ^= _rng << 5;
            return (_rng >> 8) * (1f / 16777216f);
        }

        private float Range(float a, float b)
        {
            return a + (b - a) * Next01();
        }
    }
}
