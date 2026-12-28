using System;
using System.Collections.Generic;
using Shredsquatch.Core;

namespace Shredsquatch.Modes
{
    /// <summary>One boulder rolling down the fall line (world X across the slope, Z downhill).</summary>
    public struct Boulder
    {
        public int Id;
        public float X;
        public float Z;
        public float Speed;         // m/s downhill
        public float Closing;       // m/s faster than the rider until it reaches them
        public float Radius;        // m
        public float Roll;          // radians turned so far, for the visual
        public bool Resolved;       // has already reached the rider's line (hit, dodged or hopped)
        public float Age;
    }

    public enum BoulderOutcome
    {
        Hit,        // rolled over the rider
        NearMiss,   // passed within arm's reach
        Hopped,     // the rider was in the air above it
        Threaded    // the rider went between the rocks of a group (the couloir's rockfall only)
    }

    /// <summary>What happened when a boulder reached the rider's line.</summary>
    public struct BoulderEvent
    {
        public int Id;
        public BoulderOutcome Outcome;
        public float Side;          // -1 the boulder passed on the rider's left, +1 on the right
    }

    /// <summary>The rider as the avalanche sees them.</summary>
    public struct AvalancheRider
    {
        public float X;
        public float Z;
        public float Speed;             // m/s downhill
        public float LateralSpeed;      // m/s across the slope (+X)
        public float Altitude;          // m above the snow
        public bool Vulnerable;         // false while already down or still invincible
        public bool Under;              // the river's ice is between them and the boulders: those pass over
        public float Heap;              // m of a snow tunnel's hump under them: what is no higher rolls through it below them

        /// <summary>True when a boulder that rolls on the mountain's own snow goes through the hump under them.</summary>
        public bool IsOver(float radius) => Heap >= 2f * radius * AvalancheSim.HopClearance;
    }

    /// <summary>
    /// Avalanche Mode's boulders: when they come, where they roll and whether one catches the
    /// rider. Engine-free and deterministic for a seed; AvalancheDirector gives the boulders
    /// bodies, puts them on the terrain and acts on the events.
    ///
    /// Boulders come in waves from behind, faster than the rider, each holding a straight line
    /// down the slope. A wave always leaves a gap wide enough to stand in, close enough to reach.
    /// </summary>
    public sealed class AvalancheSim
    {
        // Schedule
        public const float StartDistanceKm = 0.4f;
        public const float FullDifficultyKm = 8f;
        public const float FirstWaveDelay = 3f;         // s after reaching StartDistanceKm
        public const float MaxInterval = 9.5f;          // s between waves at the start
        public const float MinInterval = 4.5f;          // ...and at full difficulty
        public const float IntervalJitter = 1f;
        public const int MaxWaveSize = 3;
        public const int MaxActive = 9;                 // boulders alive at once; a wave waits for room

        // Rolling
        public const float SpawnBehind = 75f;           // m uphill of the rider
        public const float MinClosingSpeed = 16f;       // m/s faster than the rider
        public const float MaxClosingSpeed = 22f;
        public const float MinSpeed = 28f;              // m/s; a stopped rider still gets run down
        public const float MinRadius = 1.4f;
        public const float MaxRadius = 2f;              // (LaneSpacing - MinGap) / 2, so a wave always leaves MinGap between neighbours
        public const float DespawnAhead = 120f;         // m past the rider
        public const float MaxAge = 25f;

        // Fairness
        public const float RiderRadius = 0.5f;
        public const float NearMissMargin = 2.5f;       // m of clear snow that still counts as close
        public const float HopClearance = 0.8f;         // fraction of the diameter the rider must clear
        public const float LaneSpacing = 9f;            // m between boulders of one wave
        public const float MinGap = 5f;                 // m of clear snow between two boulders of a wave
        public const float AimSpread = 5f;              // m of scatter around where the rider is heading
        public const float LeadFactor = 0.6f;           // how much of the rider's sideways drift is anticipated

        /// <summary>On Extreme the waves come this much of the time after one another that they do elsewhere.</summary>
        public const float ExtremeInterval = 0.75f;

        private readonly List<Boulder> _boulders = new List<Boulder>();
        private readonly List<BoulderEvent> _events = new List<BoulderEvent>();
        private readonly List<int> _spawned = new List<int>();
        private readonly List<Boulder> _broken = new List<Boulder>();
        private readonly int _seed;
        private uint _rng;
        private float _nextWaveIn;
        private bool _started;
        private int _nextId;
        private float _intervalScale = 1f;

        public AvalancheSim(int seed)
        {
            _seed = seed;
            Reset();
        }

        public IReadOnlyList<Boulder> Boulders => _boulders;

        /// <summary>Boulders that reached the rider during the last Step.</summary>
        public IReadOnlyList<BoulderEvent> Events => _events;

        /// <summary>Ids of boulders created during the last Step.</summary>
        public IReadOnlyList<int> Spawned => _spawned;

        /// <summary>Boulders that broke on something solid during the last Step, as they were when they met it.</summary>
        public IReadOnlyList<Boulder> Broken => _broken;

        /// <summary>
        /// Whether something solid stands at (x, z) for a boulder of a radius: one that rolls into it breaks there,
        /// before the rider or past them. Null: nothing stands in the way.
        /// </summary>
        public Func<float, float, float, bool> Blocked { get; set; }

        /// <summary>
        /// Whether a boulder at (x, z) rolls through a snow tunnel, under its roof: a rider who is on the hump there, however low on
        /// its side, never meets it. Null: there are no tunnels.
        /// </summary>
        public Func<float, float, bool> Covered { get; set; }

        /// <summary>
        /// No wave is sent while this is set, and the clock of the next one stands still; the boulders that are out
        /// roll on. For when the snow itself is close behind the rider (AvalancheFront.IsClose).
        /// </summary>
        public bool Hold { get; set; }

        /// <summary>Seconds until the next wave, once the avalanche has started.</summary>
        public float NextWaveIn => _nextWaveIn;

        /// <summary>Seconds the most recent wave needed to reach the rider when it was sent.</summary>
        public float ArrivalTime { get; private set; }

        /// <summary>
        /// Seconds until a boulder draws level with the rider (negative once it has).
        /// </summary>
        public static float TimeToReach(Boulder boulder, AvalancheRider rider)
        {
            float closing = Math.Max(1f, Math.Max(MinSpeed, rider.Speed + boulder.Closing) - rider.Speed);
            return (rider.Z - boulder.Z) / closing;
        }

        /// <summary>True when a boulder goes through the snow tunnel's hump the rider is on, below them or out of their sight.</summary>
        public bool PassesBelow(in Boulder b, in AvalancheRider rider)
        {
            return rider.IsOver(b.Radius) || (rider.Heap > 0f && Covered != null && Covered(b.X, b.Z));
        }

        /// <summary>The world has moved by dz along the slope: every boulder with it.</summary>
        public void Shift(float dz)
        {
            for (int i = 0; i < _boulders.Count; i++)
            {
                Boulder b = _boulders[i];
                b.Z += dz;
                _boulders[i] = b;
            }
        }

        public void Reset()
        {
            Clear();
            _rng = unchecked((uint)_seed * 2654435761u) | 1u;
            _nextWaveIn = FirstWaveDelay;
            _started = false;
            _nextId = 1;
        }

        /// <summary>A run's difficulty: the same on all but Extreme, where the waves come sooner. Reset keeps it.</summary>
        public void SetDifficulty(Difficulty difficulty)
        {
            _intervalScale = difficulty == Core.Difficulty.Extreme ? ExtremeInterval : 1f;
        }

        /// <summary>
        /// The rider is in a building: every boulder out is gone, with nothing to pay, and the clock of
        /// the next wave stands still until Step is called again.
        /// </summary>
        public void Clear()
        {
            _boulders.Clear();
            _events.Clear();
            _spawned.Clear();
            _broken.Clear();
        }

        /// <summary>0 at the start of the avalanche, 1 from FullDifficultyKm on.</summary>
        public static float Difficulty(float distanceKm)
        {
            float t = (distanceKm - StartDistanceKm) / (FullDifficultyKm - StartDistanceKm);
            return t < 0f ? 0f : (t > 1f ? 1f : t);
        }

        /// <summary>Seconds between waves at a distance, before jitter.</summary>
        public static float WaveInterval(float distanceKm)
        {
            return MaxInterval + (MinInterval - MaxInterval) * Difficulty(distanceKm);
        }

        public void Step(float dt, AvalancheRider rider, float distanceKm)
        {
            _events.Clear();
            _spawned.Clear();
            _broken.Clear();
            if (dt <= 0f) return;

            if (distanceKm >= StartDistanceKm)
            {
                _started = true;
            }

            if (_started && !Hold)
            {
                _nextWaveIn -= dt;
                if (_nextWaveIn <= 0f)
                {
                    if (_boulders.Count + MaxWaveSize <= MaxActive)
                    {
                        SpawnWave(rider, distanceKm);
                        _nextWaveIn = WaveInterval(distanceKm) * _intervalScale + Range(-IntervalJitter, IntervalJitter);
                    }
                    else
                    {
                        _nextWaveIn = 1f;
                    }
                }
            }

            for (int i = _boulders.Count - 1; i >= 0; i--)
            {
                Boulder b = _boulders[i];
                float previousZ = b.Z;

                // Until it reaches the rider a boulder gains on them at a fixed rate, whatever they
                // do: every wave arrives a known time after its warning, in the order it was sent.
                // Past them it never slows and keeps pulling away at least as fast, so a rider who
                // tucks afterwards cannot catch it up and ride through it.
                b.Speed = b.Resolved
                    ? Math.Max(b.Speed, rider.Speed + b.Closing)
                    : Math.Max(MinSpeed, rider.Speed + b.Closing);

                b.Z += b.Speed * dt;
                b.Roll += b.Speed * dt / b.Radius;
                b.Age += dt;

                // Rock in its way shelters whoever is below it
                if (Blocked != null && Blocked(b.X, b.Z, b.Radius))
                {
                    _broken.Add(b);
                    _boulders.RemoveAt(i);
                    continue;
                }

                if (!b.Resolved)
                {
                    // Both move during the step, so measure against where the rider is now
                    float reach = b.Radius + RiderRadius;
                    float before = previousZ - rider.Z;
                    float now = b.Z - rider.Z;

                    if (before > reach)
                    {
                        // Already clear ahead without ever drawing level: the rider was put
                        // back up the hill (a recovery teleport). Nothing left to decide.
                        b.Resolved = true;
                    }
                    else
                    {
                        // Two circles on the snow: they touch when the centres are within reach
                        // of each other at the closest point of this step
                        float offset = b.X - rider.X;
                        float along = before > 0f ? before : (now < 0f ? now : 0f);

                        if (offset * offset + along * along < reach * reach)
                        {
                            b.Resolved = true;
                            if (rider.Under || PassesBelow(b, rider))
                            {
                                // Over their heads, or under the hump they are on: nothing was hopped, and nothing was close
                            }
                            else if (rider.Altitude >= 2f * b.Radius * HopClearance)
                            {
                                Emit(b.Id, BoulderOutcome.Hopped, offset);
                            }
                            else if (rider.Vulnerable)
                            {
                                Emit(b.Id, BoulderOutcome.Hit, offset);
                            }
                        }
                        else if (now >= 0f)
                        {
                            // Level without touching: decide once whether it was close
                            b.Resolved = true;
                            if (Math.Abs(offset) - reach < NearMissMargin && rider.Vulnerable && !rider.Under && !PassesBelow(b, rider))
                            {
                                Emit(b.Id, BoulderOutcome.NearMiss, offset);
                            }
                        }
                    }
                }

                if (b.Z > rider.Z + DespawnAhead || b.Age > MaxAge)
                {
                    _boulders.RemoveAt(i);
                }
                else
                {
                    _boulders[i] = b;
                }
            }
        }

        private void Emit(int id, BoulderOutcome outcome, float offset)
        {
            _events.Add(new BoulderEvent { Id = id, Outcome = outcome, Side = offset < 0f ? -1f : 1f });
        }

        private void SpawnWave(AvalancheRider rider, float distanceKm)
        {
            float difficulty = Difficulty(distanceKm);

            // 1 boulder early on, up to MaxWaveSize late
            int count = 1 + (int)(difficulty * (MaxWaveSize - 1) + Next01() * 0.999f);
            if (count > MaxWaveSize) count = MaxWaveSize;

            float closing = MinClosingSpeed + (MaxClosingSpeed - MinClosingSpeed) * Next01();
            float speed = Math.Max(MinSpeed, rider.Speed + closing);

            // Aim the wave at where the rider's drift will have taken them when it arrives
            float arrival = SpawnBehind / Math.Max(1f, speed - rider.Speed);
            ArrivalTime = arrival;
            float centre = rider.X + rider.LateralSpeed * arrival * LeadFactor + Range(-AimSpread, AimSpread);

            // Lanes fan out either side of the centre: 0, +1, -1, ...
            for (int i = 0; i < count; i++)
            {
                int lane = (i + 1) / 2 * ((i & 1) == 1 ? 1 : -1);
                float radius = MinRadius + (MaxRadius - MinRadius) * Next01();

                var boulder = new Boulder
                {
                    Id = _nextId++,
                    X = centre + lane * LaneSpacing,
                    Z = rider.Z - SpawnBehind - i * 6f,     // staggered so they arrive one after another
                    Speed = speed,
                    Closing = closing,
                    Radius = radius
                };
                _boulders.Add(boulder);
                _spawned.Add(boulder.Id);
            }
        }

        private float Next01()
        {
            // xorshift32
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
