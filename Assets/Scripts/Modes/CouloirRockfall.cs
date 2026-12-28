using System.Collections.Generic;
using UnityEngine;
using Shredsquatch.Art;
using Shredsquatch.Audio;
using Shredsquatch.Audio.Synth;
using Shredsquatch.Core;
using Shredsquatch.Player;
using Shredsquatch.Terrain;
using Shredsquatch.UI;

namespace Shredsquatch.Modes
{
    /// <summary>
    /// The couloir's rockfall, in the modes that have one (FallsIn). Rocks break loose ahead of the rider in groups
    /// of clearly different sizes and roll down their gully, or spill off its walls: each group is announced by an
    /// alarm and a ROCKFALL warning that shows the way past, rumbles louder as the rider closes on it, and
    /// knocks the rider down if they meet a rock of it. RockfallSim decides everything; this gives the rocks
    /// bodies (RollingRockBodies), breaks them on the boulders lying on the gully's floor, and acts on what happens.
    /// </summary>
    public class CouloirRockfall : MonoBehaviour
    {
        [SerializeField] private int _seed = 42;
        [SerializeField] private int _closeCallPoints = 300;
        [SerializeField] private int _threadPoints = 600;
        [SerializeField] private int _hopPoints = 2500;

        private const float WarningVolume = 0.6f;
        private const float FadeTime = 2f;              // s a rock shrinks away before it times out
        private const float MinKnockdownKmh = 30f;
        private const float MinBurst = 0.9f;            // m: rocks at least this big throw off splinters as they break loose
        private const int LooseChips = 4, LandedChips = 5, LandedPuffs = 6, BrokenChips = 9, BrokenPuffs = 8;
        private const float LandedRise = 2.2f;          // m/s: a rock off a wall bounds up again
        private const float ImpactRange = 110f;         // m: rocks landing or breaking further off are not heard
        private const float ImpactGap = 0.15f;          // s between two such sounds
        private const float HeapSlack = 1f;             // m: the snow is not as even as a tunnel's hump
        private const float SolidShare = 0.5f;          // of its radius: how near a rock's middle comes to a boulder on the floor before it breaks on it

        private RockfallSim _sim;
        private RollingRockBodies _bodies;
        private readonly IndoorHold _sheltered = new IndoorHold(1f);
        private const float StepShare = 0.5f;
        private readonly Collider[] _solids = new Collider[8];
        private float _lastImpact = -10f;
        private bool _oddTurn;

        private Transform _rider;
        private SnowboardPhysics _physics;
        private CrashHandler _crash;
        private TerrainGenerator _terrain;
        private bool _terrainSought;
        private int _groundMask;
        private int _solidMask;
        private bool _active;

        /// <summary>True once SetPlayer has been given a rider.</summary>
        public bool HasPlayer => _rider != null;

        /// <summary>The rockfall itself (null until the terrain is known): its rocks, or one started on cue with RockfallSim.Launch.</summary>
        public RockfallSim Sim => _sim;

        private void Awake()
        {
            _groundMask = LayerMask.GetMask("Ground");
            if (_groundMask == 0) _groundMask = ~0;
            _solidMask = LayerMask.GetMask("Obstacles");
            _bodies = new RollingRockBodies(transform, RockTone.Pale, "RockfallBoulder");
            CourseOrigin.Shifted += HandleShifted;
        }

        /// <summary>
        /// Whether rocks fall in the couloirs of a run. GameModes.HasRockfall says which modes have them.
        /// </summary>
        public static bool FallsIn(GameManager run) => run != null && GameModes.HasRockfall(run.CurrentMode, run.CurrentDifficulty);

        // The world moved: the boulders, and the snow under them, go with it
        private void HandleShifted(Vector3 delta)
        {
            _sim?.SetOrigin(CourseOrigin.OffsetZ);
            _bodies.Shift(delta);
        }

        private void Start()
        {
            if (GameManager.Instance != null)
            {
                GameManager.Instance.OnRunStarted += HandleRunStarted;
            }
        }

        private void OnDestroy()
        {
            CourseOrigin.Shifted -= HandleShifted;
            _bodies?.Dispose();
            if (GameManager.Instance != null)
            {
                GameManager.Instance.OnRunStarted -= HandleRunStarted;
            }
        }

        public void SetPlayer(GameObject player)
        {
            _rider = player != null ? player.transform : null;
            _physics = player != null ? player.GetComponent<SnowboardPhysics>() : null;
            _crash = player != null ? player.GetComponent<CrashHandler>() : null;
            _terrainSought = false;
        }

        private void HandleRunStarted()
        {
            _terrainSought = false;
            _sheltered.Reset();
            _bodies.Clear();
            SetDifficulty();
            if (_sim != null) _sim.Reset();
            // (from Hard on there may be two of a shape about: more groups, and some off two walls)
            if (FallsIn(GameManager.Instance)) _bodies.Warm(Difficulties.IsHardOrMore(GameManager.Instance.CurrentDifficulty) ? 2 : 1);
        }

        // Fewer rocks to a group on Easy; from Hard on more of them, sooner, and off both walls
        private void SetDifficulty()
        {
            if (_sim != null && GameManager.Instance != null) _sim.SetDifficulty(GameManager.Instance.CurrentDifficulty);
        }

        /// <summary>
        /// The rider's terrain (as their CrevasseWatcher knows it), looked for once per rider and
        /// run, and a rockfall on its seed.
        /// </summary>
        private bool EnsureSim()
        {
            if (_terrain == null)
            {
                if (_terrainSought) return false;
                _terrainSought = true;
                CrevasseWatcher watcher = _rider != null ? _rider.GetComponent<CrevasseWatcher>() : null;
                _terrain = watcher != null ? watcher.Terrain : null;
                if (_terrain == null) _terrain = FindAnyObjectByType<TerrainGenerator>();
                if (_terrain == null) return false;
            }

            int courseSeed = _terrain.Seed;
            if (_sim == null || _sim.CourseSeed != courseSeed)
            {
                _sim = new RockfallSim(_seed, courseSeed) { Covered = InATunnel };
                _sim.SetOrigin(CourseOrigin.OffsetZ);
                SetDifficulty();
                _bodies.Clear();
            }
            return true;
        }

        private void Update()
        {
            GameManager gm = GameManager.Instance;
            bool run = FallsIn(gm) && _rider != null && _physics != null && EnsureSim();

            if (!run || gm.CurrentState == GameState.MainMenu || gm.CurrentState == GameState.Film)
            {
                if (_active)
                {
                    _active = false;
                    _bodies.Clear();
                }
                return;
            }

            // Paused or on the results screen: leave the rocks where they are
            if (gm.CurrentState != GameState.Playing) return;
            _active = true;

            // In a tunnel, and for a moment after: none break loose, and those on their way are gone (they would
            // roll straight through its walls)
            if (_sheltered.Step(IndoorZone.Sheltered, Time.deltaTime))
            {
                _sim.Clear();
                _bodies.Clear();
                return;
            }

            Vector3 riderPosition = _rider.position;
            Vector3 velocity = _physics.Velocity;
            bool down = _crash != null && (_crash.IsInRagdoll || _crash.IsRecovering || _crash.IsInvincible);

            // How high the rider is only matters with a rock about
            var rider = new AvalancheRider
            {
                X = riderPosition.x,
                Z = riderPosition.z,
                Speed = Mathf.Max(0f, velocity.z),
                LateralSpeed = velocity.x,
                Altitude = _physics.IsGrounded || _sim.Boulders.Count == 0 ? 0f : HeightAboveGround(riderPosition),
                Vulnerable = !down,
                Heap = _sim.Boulders.Count == 0 ? 0f : HeapUnder(riderPosition)
            };

            _sim.Step(Time.deltaTime, rider);

            // One alarm a group
            if (_sim.SpawnedGroups.Count > 0) Play(SoundId.BoulderWarning, WarningVolume);
            HandleEvents(riderPosition, rider);
            BreakOnTheFloor(riderPosition);
            SyncBodies(riderPosition, Time.deltaTime);
            Warn();
        }

        private void HandleEvents(Vector3 riderPosition, AvalancheRider rider)
        {
            IReadOnlyList<BoulderEvent> events = _sim.Events;
            for (int i = 0; i < events.Count; i++)
            {
                BoulderEvent e = events[i];
                switch (e.Outcome)
                {
                    case BoulderOutcome.Hit:
                        Play(SoundId.BoulderImpact);
                        Shake(4f);
                        if (_crash != null)
                        {
                            // Hit from the front, a little to the side it came at
                            _crash.Knockdown(riderPosition + new Vector3(e.Side * 0.5f, 0.5f, 1f),
                                Mathf.Max(MinKnockdownKmh, ClosingSpeed(e.Id, rider) * 3.6f));
                        }
                        break;

                    case BoulderOutcome.NearMiss:
                        Shake(1.5f);
                        Score("Close Call", _closeCallPoints, ScoreSource.RockCloseCall);
                        break;

                    case BoulderOutcome.Threaded:
                        Shake(1.5f);
                        Score("Threaded", _threadPoints, ScoreSource.RockCloseCall);
                        break;

                    case BoulderOutcome.Hopped:
                        Score("Boulder Hop", _hopPoints, ScoreSource.BoulderHop);
                        break;
                }
            }
        }

        // How fast a boulder and the rider meet (m/s); the rider's own speed if it is gone
        private float ClosingSpeed(int id, AvalancheRider rider)
        {
            IReadOnlyList<RockfallBoulder> boulders = _sim.Boulders;
            for (int i = 0; i < boulders.Count; i++)
            {
                if (boulders[i].Id != id) continue;
                float wx = boulders[i].VX - rider.LateralSpeed;
                float wz = boulders[i].VZ - rider.Speed;
                return Mathf.Sqrt(wx * wx + wz * wz);
            }
            return rider.Speed;
        }

        private void Score(string bonusName, int points, ScoreSource source)
        {
            // A bonus, not a trick: it must not raise "tricks landed" on the results screen
            GameManager.Instance?.AddBonusScore(points, source);
            if (HUDController.Instance != null) HUDController.Instance.ShowBonus(bonusName, points);
            Play(SoundId.TrickSmall);
        }

        /// <summary>
        /// Rocks that have rolled into a boulder lying on the gully's floor, or up against the hood of a tunnel that leans into it: a crack, splinters and a burst of powder where
        /// each was, and it is gone. Every rock is looked at every other frame.
        /// </summary>
        private void BreakOnTheFloor(Vector3 riderPosition)
        {
            if (_solidMask == 0) return;
            _oddTurn = !_oddTurn;
            IReadOnlyList<RockfallBoulder> boulders = _sim.Boulders;
            for (int i = boulders.Count - 1; i >= 0; i--)
            {
                RockfallBoulder b = boulders[i];
                if ((b.Id & 1) == 0 == _oddTurn || !b.Landed || b.Age < RollingRockBodies.GrowTime) continue;
                if (!_bodies.TryGet(b.Id, out Vector3 at) || !(OnAHood(b.X, b.Z, b.Radius * SolidShare) || OnSolidRock(at, b.Radius))) continue;

                _bodies.Burst(b.Id, BrokenChips, BrokenPuffs);
                PlayImpact(at, b.Radius, riderPosition);
                _sim.Break(b.Id);
            }
        }

        // A mouth is never where the rocks are: whoever gets there is out of their way. The bank of a jump gap's landing breaks them too
        private bool OnAHood(float x, float z, float radius) => SnowTunnelLayout.On(_terrain.Features) && SnowTunnelThrough.StopsRock(_terrain.Seed, x, CourseOrigin.CourseZ(z))
            || JumpGapLips.StopsRock(_terrain.Seed, _terrain.Features, x, CourseOrigin.CourseZ(z), radius);

        // From Hard on a rock rolls right over whatever is stands no higher over the snow than StepShare of its radius
        private bool OnSolidRock(Vector3 at, float radius)
        {
            int count = Physics.OverlapSphereNonAlloc(at, radius * SolidShare, _solids, _solidMask, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                if (_solids[i] != null && _solids[i].CompareTag("Rock") && !(_sim.RollsOver && StandsNoHigher(_solids[i].bounds, StepShare * radius))) return true;
            }
            return false;
        }

        private bool StandsNoHigher(in Bounds stone, float step) =>
            _terrain.TryGetSurfaceHeight(stone.center.x, stone.center.z, out float snow) && stone.max.y - snow <= step;

        /// <summary>
        /// Every rock's body where the sim has the rock, on the snow there; splinters and a thump from those that
        /// break loose and those that land.
        /// </summary>
        private void SyncBodies(Vector3 riderPosition, float dt)
        {
            IReadOnlyList<RockfallBoulder> boulders = _sim.Boulders;
            _bodies.Begin();
            for (int i = 0; i < boulders.Count; i++)
            {
                RockfallBoulder b = boulders[i];
                bool known = SnowAt(b.X, b.Z, b.Radius, out float ground, out Vector3 normal);
                _bodies.Put(b.Id, b.Variant, b.Radius, RollingRockBodies.Grown(b.Age, RockfallSim.MaxAge, FadeTime),
                    b.X, b.Z, b.VX, b.VZ, b.Fall, known, ground, normal, riderPosition.y, dt);
            }

            IReadOnlyList<int> spawned = _sim.Spawned;
            for (int i = 0; i < spawned.Count; i++)
            {
                if (RadiusOf(spawned[i]) >= MinBurst) _bodies.Burst(spawned[i], LooseChips, 1);
            }

            IReadOnlyList<int> landed = _sim.Landed;
            for (int i = 0; i < landed.Count; i++)
            {
                _bodies.Throw(landed[i], LandedRise);
                _bodies.Burst(landed[i], LandedChips, LandedPuffs);
                if (_bodies.TryGet(landed[i], out Vector3 at)) PlayImpact(at, RadiusOf(landed[i]), riderPosition);
            }

            _bodies.End(riderPosition, dt);
            if (_bodies.Rumble > 0f && GameAudioDirector.Instance != null) GameAudioDirector.Instance.AddRumble(_bodies.Rumble);
            if (_bodies.Shake > 0f) Shake(_bodies.Shake * 1.2f);
        }

        // The drawn snow under a rock, and which way it faces (the gully's floor is level across); false where no chunk is loaded
        private bool SnowAt(float x, float z, float radius, out float height, out Vector3 normal)
        {
            height = 0f;
            normal = Vector3.up;
            if (_terrain == null || !_terrain.TryGetSurfaceHeight(x, z, out height)) return false;
            float step = Mathf.Max(1f, radius);
            if (_terrain.TryGetSurfaceHeight(x, z + step, out float further))
            {
                // Up the ridges of a snow tunnel's hood as far as it gets (OnAHood)
                height += (float)SnowTunnelLayout.FlankAt(_terrain.Seed, _terrain.Features, x, CourseOrigin.CourseZ(z));
                further += (float)SnowTunnelLayout.FlankAt(_terrain.Seed, _terrain.Features, x, CourseOrigin.CourseZ(z + step));
                normal = new Vector3(0f, step, height - further).normalized;
            }
            return true;
        }

        private float RadiusOf(int id)
        {
            IReadOnlyList<RockfallBoulder> boulders = _sim.Boulders;
            for (int i = 0; i < boulders.Count; i++)
            {
                if (boulders[i].Id == id) return boulders[i].Radius;
            }
            return 0f;
        }

        // A rock meeting the snow or another rock: louder the bigger and the nearer
        private void PlayImpact(Vector3 at, float radius, Vector3 riderPosition)
        {
            if (Time.time - _lastImpact < ImpactGap) return;
            float volume = Mathf.InverseLerp(ImpactRange, 10f, Vector3.Distance(at, riderPosition))
                * Mathf.Lerp(0.35f, 1f, radius / RockfallFormation.LeaderMax);
            if (volume < 0.03f) return;
            _lastImpact = Time.time;
            Play(SoundId.BoulderImpact, volume);
        }

        /// <summary>
        /// What the sim has to tell the rider: rocks on their line light the side the way past is on, with an
        /// arrow (both sides for a rock by itself: pick one and go); rocks that will pass close by are a plain
        /// alarm on their side (an arrow there would read as "go this way").
        /// </summary>
        private void Warn()
        {
            RockfallWarning warning = _sim.Warning;
            if (warning.Any && HUDController.Instance != null)
                HUDController.Instance.ShowHazard(warning.Left, warning.Right, HazardText.Label("ROCKFALL", warning.Left, warning.Right, warning.Arrows), warning.Arrows);
        }

        private float HeightAboveGround(Vector3 position)
        {
            // Over the snow, so that a rider up on a roof is over whatever rolls by under it
            Vector3 origin = position + Vector3.up * 0.2f;
            if (RoofDeck.TryGround(origin, 40f, _groundMask, out RaycastHit hit))
            {
                return Mathf.Max(0f, origin.y - hit.point.y - 0.2f);
            }
            return 0f;
        }

        // How much of a snow tunnel's hump is under the rider, on it or in the air over it: 0 for one in the tunnel or beside it
        private float HeapUnder(Vector3 position)
        {
            if (!SnowTunnelLayout.On(_terrain.Features)) return 0f;
            double z = CourseOrigin.CourseZ(position.z);
            if (!SnowTunnelLayout.TryLine(_terrain.Seed, position.x, z, out SnowTunnel tunnel)) return 0f;
            float heap = (float)tunnel.HeapAt(position.x, z);
            return heap > 0f && HeightAboveGround(position) > heap - HeapSlack ? heap : 0f;
        }

        // A rock down the middle of a snow tunnel rolls in at the mouth, under the hump (SnowAt)
        private bool InATunnel(float x, float z)
        {
            if (_terrain == null || !SnowTunnelLayout.On(_terrain.Features)) return false;
            double courseZ = CourseOrigin.CourseZ(z);
            return SnowTunnelLayout.TryLine(_terrain.Seed, x, courseZ, out SnowTunnel tunnel) && tunnel.Covers(x, courseZ);
        }

        private static void Play(SoundId sound, float volume = 1f)
        {
            if (AudioManager.Instance != null) AudioManager.Instance.Play(sound, volume);
        }

        private static void Shake(float intensity)
        {
            if (GameFeedback.Instance != null) GameFeedback.Instance.TriggerScreenShake(intensity);
        }
    }
}
