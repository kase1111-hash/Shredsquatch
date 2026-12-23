using System;
using System.Collections.Generic;
using Shredsquatch.Terrain;

namespace Shredsquatch.Modes
{
    /// <summary>The kinds of vehicle in Hollypine's streets.</summary>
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

    /// <summary>One vehicle on a town street, in world metres. VZ is + downhill (the downhill lane), - uphill.</summary>
    public struct TownVehicle
    {
        public int Id;
        public VehicleKind Kind;
        /// <summary>The town's cycle, the street index and the lane: +1 downhill (on the street's +x side), -1 uphill.</summary>
        public int Cycle, Street, Lane;
        public float X, Z, VZ;
        /// <summary>The body (m): half length, half width, and the roof's height (what a hop must clear).</summary>
        public float HalfLength, HalfWidth, Roof;
        public float Age;
        public int Paint;
        /// <summary>Meeting state: overlapping the rider now, dipped under the roof in this overlap, done with the rider, horn sounded.</summary>
        public bool Overlapping, Dipped, Resolved, Honked;
        /// <summary>How far down the slope of the rider it was when last looked at (m), so drawing level between two steps still counts; 0 before the first look.</summary>
        public float Gap;
    }

    /// <summary>A vehicle meeting the rider during a step.</summary>
    public struct VehicleEvent
    {
        public int Id;
        public VehicleKind Kind;
        public VehicleOutcome Outcome;
        /// <summary>-1 when the vehicle was on the rider's -x side, +1 on the +x side.</summary>
        public float Side;
        /// <summary>m/s along the street at the moment of the event.</summary>
        public float ClosingSpeed;
        /// <summary>The vehicle's centre then (world m).</summary>
        public float X, Z;
    }

    /// <summary>
    /// Hollypine's traffic: cars and vans both ways and snow plows downhill on every street near the
    /// rider, as RockfallSim's boulders but rectangles in lanes. Vehicles avoid nothing and stop for
    /// nothing; the rider meets them by distance (no colliders): Hit (under HopFactor * Roof while
    /// their footprints overlap, if vulnerable), Hopped (stayed above it the whole overlap),
    /// CloseCall (passed within CloseCallMargin without touching) and Horn (a car about to meet the
    /// rider). Pure and deterministic from its seed; TownLayout gives the streets. Allocates nothing
    /// per step once its lists have grown.
    /// </summary>
    public sealed class TrafficSim
    {
        /// <summary>Streets whose centre is within this of the rider's x carry traffic (m).</summary>
        public const float LiveReach = 60f;
        /// <summary>The spawn horizon ahead of the rider: fog + AheadOverFog, clamped (m).</summary>
        public const float AheadMin = 110f, AheadMax = 230f, AheadOverFog = 30f;
        /// <summary>Gaps between spawns in an uphill lane (m of horizon travel).</summary>
        public const float GapMin = 70f, GapMax = 150f;
        /// <summary>Gaps in a downhill lane: the rider overtakes all of these.</summary>
        public const float DownGapMin = 110f, DownGapMax = 220f;
        /// <summary>The horizon creeps on even when the rider stops (m/s).</summary>
        public const float MinHorizonSpeed = 6f;
        public const float UpMin = 8f, UpMax = 12f, DownMin = 9f, DownMax = 13f, PlowMin = 5.5f, PlowMax = 6.5f;
        public const float PlowShare = 0.15f;
        public const float VanShare = 0.25f;
        public const int MaxActive = 8;
        public const float DespawnBehind = 40f, MaxAge = 60f;
        public const float HopFactor = 0.9f;
        public const float CloseCallMargin = 1.5f;
        /// <summary>Seconds to contact at which a car sounds its horn.</summary>
        public const float HornTime = 1.2f;
        /// <summary>Seconds to contact at which Warning reports a vehicle.</summary>
        public const float WarnTime = 2.5f;
        public const float RiderRadius = 0.5f;
        /// <summary>Somebody crossing keeps this far from a vehicle's nose and tail (m).</summary>
        public const float CrossingMargin = 3f;

        /// <summary>Bodies (m): half length, half width, roof height.</summary>
        public const float CarHalfLength = 2.2f, CarHalfWidth = 0.9f, CarRoof = 1.45f;
        public const float VanHalfLength = 2.5f, VanHalfWidth = 1.0f, VanRoof = 1.85f;
        /// <summary>The plow's blade is 3.5 m wide.</summary>
        public const float PlowHalfLength = 3.6f, PlowHalfWidth = 1.75f, PlowRoof = 2.6f;

        private const int Paints = 6;

        private readonly List<TownVehicle> _vehicles = new List<TownVehicle>();
        private readonly List<VehicleEvent> _events = new List<VehicleEvent>();
        private readonly Dictionary<long, float> _laneNext = new Dictionary<long, float>();
        private readonly List<long> _laneKeys = new List<long>();
        private readonly int _seed, _townSeed;
        private uint _rng;
        private int _nextId;
        private float _horizon;
        private int _horizonCycle = int.MinValue;

        /// <summary>The fog's visibility (m), set each frame from the sky: the spawn horizon follows it.</summary>
        public float Fog = 120f;

        /// <summary>A sim rolling its own dice from seed, on the streets of the town of townSeed (the course's seed).</summary>
        public TrafficSim(int seed, int townSeed)
        {
            _seed = seed;
            _townSeed = townSeed;
            Reset();
        }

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
            _vehicles.Clear();
            _events.Clear();
            _laneNext.Clear();
            _rng = unchecked((uint)_seed * 2654435761u) | 1u;
            _nextId = 1;
            _horizonCycle = int.MinValue;
        }

        /// <summary>
        /// Moves every vehicle dt seconds, meets each with the rider, spawns new ones on the live
        /// streets while the rider is in a town, and drops those gone out of range.
        /// </summary>
        public void Step(float dt, AvalancheRider rider)
        {
            _events.Clear();
            if (!(dt > 0f)) return;
            if (TownLayout.TryGetTown(rider.Z + OriginZ, out int cycle, out _)) Schedule(dt, rider, cycle);

            float ahead = SpawnAhead;
            for (int i = _vehicles.Count - 1; i >= 0; i--)
            {
                TownVehicle b = _vehicles[i];
                float dx = b.X - rider.X, dz = b.Z - rider.Z;
                float wz = b.VZ - rider.Speed, wx = -rider.LateralSpeed;
                b.Z += b.VZ * dt;
                b.Age += dt;
                Resolve(ref b, rider, dx, dz, wx, wz, dt);

                double bv = b.Z + OriginZ - TownLayout.TownStart(b.Cycle);
                bool gone = b.Z < rider.Z - DespawnBehind || b.Z > rider.Z + ahead + 60f || b.Age > MaxAge
                    || bv < -5 || bv > TownLayout.RoadEnd + 5 || Math.Abs(b.X - rider.X) > LiveReach + 60f;
                if (gone) _vehicles.RemoveAt(i);
                else _vehicles[i] = b;
            }
        }

        /// <summary>
        /// Puts a vehicle on street `street` lane `lane` (+1 downhill) of a cycle's town at z now,
        /// moving at speed m/s with its lane (for tests and scripted moments); not counted against
        /// MaxActive, and a plow in an uphill lane drives uphill. Returns its id.
        /// </summary>
        public int Launch(int cycle, int street, int lane, VehicleKind kind, float z, float speed)
        {
            lane = lane >= 0 ? 1 : -1;
            float cx = (float)TownLayout.StreetCentreX(_townSeed, cycle, street);
            TownVehicle b = Body(cycle, street, lane, kind, cx, z);
            b.VZ = lane * Math.Abs(speed);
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
            _horizon = Math.Max(_horizon + Math.Max(MinHorizonSpeed, rider.Speed) * dt, rider.Z + ahead * 0.5f);
            _horizon = Math.Min(_horizon, rider.Z + ahead);

            int k0 = TownLayout.NearestStreet(_townSeed, cycle, rider.X - LiveReach);
            int k1 = TownLayout.NearestStreet(_townSeed, cycle, rider.X + LiveReach);
            for (int k = k0; k <= k1; k++)
            {
                double cx = TownLayout.StreetCentreX(_townSeed, cycle, k);
                if (Math.Abs(cx - rider.X) > LiveReach) continue;
                for (int lane = -1; lane <= 1; lane += 2)
                {
                    long key = ((long)cycle << 40) ^ ((long)k << 2) ^ (lane > 0 ? 1 : 0);
                    if (!_laneNext.TryGetValue(key, out float next)) next = _horizon + Range(0, GapMax);
                    if (_horizon >= next)
                    {
                        if (_vehicles.Count < MaxActive) Spawn(cycle, k, lane, (float)cx, next);
                        next += lane > 0 ? Range(DownGapMin, DownGapMax) : Range(GapMin, GapMax);
                    }
                    _laneNext[key] = next;
                }
            }
        }

        private void Spawn(int cycle, int k, int lane, float cx, float z)
        {
            double v = z + OriginZ - TownLayout.TownStart(cycle);
            if (v < 0 || v > TownLayout.RoadEnd) return;

            VehicleKind kind = VehicleKind.Car;
            if (lane > 0 && Next01() < PlowShare && !PlowOn(cycle, k)) kind = VehicleKind.Plow;
            else if (Next01() < VanShare) kind = VehicleKind.Van;

            TownVehicle b = Body(cycle, k, lane, kind, cx, z);
            b.VZ = kind == VehicleKind.Plow ? Range(PlowMin, PlowMax) : lane > 0 ? Range(DownMin, DownMax) : -Range(UpMin, UpMax);
            _vehicles.Add(b);
        }

        // A vehicle of a kind in a lane, standing still
        private TownVehicle Body(int cycle, int k, int lane, VehicleKind kind, float cx, float z)
        {
            return new TownVehicle
            {
                Id = _nextId++,
                Kind = kind,
                Cycle = cycle,
                Street = k,
                Lane = lane,
                X = cx + lane * (float)TownLayout.LaneCentre,
                Z = z,
                HalfLength = kind == VehicleKind.Plow ? PlowHalfLength : kind == VehicleKind.Van ? VanHalfLength : CarHalfLength,
                HalfWidth = kind == VehicleKind.Plow ? PlowHalfWidth : kind == VehicleKind.Van ? VanHalfWidth : CarHalfWidth,
                Roof = kind == VehicleKind.Plow ? PlowRoof : kind == VehicleKind.Van ? VanRoof : CarRoof,
                Paint = Math.Min(Paints - 1, (int)(Next01() * Paints))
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

            float rel = Math.Max(Math.Abs(wz), Math.Abs(wx));
            int steps = 1 + (int)(rel * dt / 0.5f);
            for (int s = 1; s <= steps; s++)
            {
                float t = dt * s / steps;
                float px = dx + wx * t, pz = dz + wz * t;
                float ox = Math.Max(0f, Math.Abs(px) - b.HalfWidth), oz = Math.Max(0f, Math.Abs(pz) - b.HalfLength);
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
                            Emit(b, VehicleOutcome.Hit, px, Math.Abs(wz));
                            return;
                        }
                    }
                }
                else if (b.Overlapping)
                {
                    b.Resolved = true;
                    if (!b.Dipped) Emit(b, VehicleOutcome.Hopped, px, Math.Abs(wz));
                    return;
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
                            Emit(b, VehicleOutcome.CloseCall, px, Math.Abs(wz));
                        }
                        return;
                    }
                }
                b.Gap = pz;
            }

            // Horn: a car (not a plow) about to meet a rider in its path
            if (!b.Honked && b.Kind != VehicleKind.Plow && wz != 0f && Math.Abs(dx) < b.HalfWidth + 1f && wz * dz < 0f && Math.Abs(dz / wz) < HornTime)
            {
                b.Honked = true;
                Emit(b, VehicleOutcome.Horn, dx, Math.Abs(wz));
            }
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
                float dx = b.X - rider.X, dz = b.Z - rider.Z, wz = b.VZ - rider.Speed;
                if (Math.Abs(dx) > b.HalfWidth + RiderRadius + 2f || wz * dz >= 0f) continue;
                float t = Math.Abs(dz) / Math.Abs(wz);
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
                float ox = Math.Max(0f, Math.Abs(b.X - x) - b.HalfWidth);
                float oz = Math.Max(0f, Math.Abs(b.Z - z) - b.HalfLength);
                float d = (float)Math.Sqrt(ox * ox + oz * oz);
                if (d < best) best = d;
            }
            return best;
        }

        /// <summary>
        /// May somebody cross the street centred on x at z (world m) in the next seconds? Not while a vehicle
        /// of it is within CrossingMargin of there, or would be before the time is up.
        /// </summary>
        public bool CrossingClear(float x, float z, float seconds)
        {
            for (int i = 0; i < _vehicles.Count; i++)
            {
                TownVehicle b = _vehicles[i];
                if (Math.Abs(b.X - x) > (float)TownLayout.LaneOuter) continue;
                float reach = b.HalfLength + CrossingMargin, now = b.Z - z, then = now + b.VZ * seconds;
                if (Math.Min(now, then) <= reach && Math.Max(now, then) >= -reach) return false;
            }
            return true;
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
