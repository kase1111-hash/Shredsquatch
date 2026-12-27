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
    /// Avalanche Mode. Boulders roll down from behind the rider in waves: each wave is announced
    /// by an alarm and a warning on the side of the screen it will pass, rumbles louder as it
    /// closes, flattens the trees in its path, breaks on a crag, and wipes the rider out if it catches them.
    /// AvalancheSim decides everything; this gives the boulders bodies (RollingRockBodies) and acts on what happens.
    /// Each boulder brings one to three smaller rocks down in its own track, for looks alone: they never reach
    /// further out than it does, so what misses the rider misses with all of them.
    /// </summary>
    public class AvalancheDirector : MonoBehaviour
    {
        [SerializeField] private int _seed = 42;
        [SerializeField] private int _closeCallPoints = 300;
        [SerializeField] private int _hopPoints = 2500;

        private const float WarnLateralRange = 14f;     // boulders passing further away are not worth a warning
        private const float BehindMargin = 0.5f;        // closer to the lane than this: "it's right behind you"
        private const float WarningVolume = 0.7f;       // the alarm is dense for its peak level
        private const float GroundProbeHeight = 60f;
        private const float GroundProbeDepth = 200f;
        private const float SmashSoundRange = 70f;
        private const float CragShare = 0.5f;           // of its radius: how near a boulder's middle comes to a crag before it breaks on it
        private const int BurstChips = 9, BurstPuffs = 10;
        private const float FadeTime = 2f;              // s: the same for the rare one that times out before it gets that far
        private const float FadeDistance = 25f;         // shrinks away over the last metres before it is removed
        private const float HeapSlack = 1f;             // m: the snow is not as even as a tunnel's hump

        private AvalancheSim _sim;
        private RollingRockBodies _bodies;
        private readonly Collider[] _overlaps = new Collider[16];

        private TerrainGenerator _terrain;
        private Transform _rider;
        private SnowboardPhysics _physics;
        private CrashHandler _crash;
        private int _groundMask;
        private bool _active;
        private readonly IndoorHold _indoors = new IndoorHold(WindShelter.AfterSeconds);   // no boulders in the lodge
        private float _lastSmashSound = -10f;

        private void Awake()
        {
            _sim = new AvalancheSim(_seed) { Blocked = OnCrag, Covered = InATunnel };
            _bodies = new RollingRockBodies(transform, RockTone.Dark, "Boulder");
            _groundMask = LayerMask.GetMask("Ground");
            if (_groundMask == 0) _groundMask = ~0;
            CourseOrigin.Shifted += HandleShifted;
        }

        // The world moved: the boulders, and the snow under them, go with it
        private void HandleShifted(Vector3 delta)
        {
            _sim.Shift(delta.z);
            _bodies.Shift(delta);
        }

        private void Start()
        {
            if (GameManager.Instance != null)
            {
                GameManager.Instance.OnRunStarted += HandleRunStarted;
                GameManager.Instance.OnRunContinued += HandleRunContinued;
            }
        }

        private void OnDestroy()
        {
            CourseOrigin.Shifted -= HandleShifted;
            if (GameManager.Instance != null)
            {
                GameManager.Instance.OnRunStarted -= HandleRunStarted;
                GameManager.Instance.OnRunContinued -= HandleRunContinued;
            }

            _bodies?.Dispose();
        }

        public void SetPlayer(GameObject player)
        {
            _rider = player != null ? player.transform : null;
            _physics = player != null ? player.GetComponent<SnowboardPhysics>() : null;
            _crash = player != null ? player.GetComponent<CrashHandler>() : null;
        }

        /// <summary>The terrain whose crags, mine shafts, A-frame cabins, snow belts' cabins, trick park stumps, resort houses and river's front edge of ice the boulders break on.</summary>
        public void SetTerrain(TerrainGenerator terrain)
        {
            _terrain = terrain;
        }

        private bool OnCrag(float x, float z, float radius)
        {
            if (_terrain == null) return false;
            double courseZ = CourseOrigin.CourseZ(z);
            return CragLayout.Blocks(_terrain.Seed, _terrain.Features, x, courseZ, radius * CragShare)
                || BigRideLayout.BlocksStone(_terrain.Seed, _terrain.Features, x, courseZ, radius * CragShare)
                || AFrameLayout.Blocks(_terrain.Seed, _terrain.Features, x, courseZ, radius * CragShare)
                || SnowBeltLayout.Blocks(_terrain.Seed, _terrain.Features, x, courseZ, radius * CragShare)
                || SummitLayout.Blocks(_terrain.Seed, _terrain.Features, x, courseZ, radius * CragShare)
                || TrickParkLayout.BlocksStump(_terrain.Seed, _terrain.Features, x, courseZ, radius * CragShare)
                || ResortLayout.BlocksStone(_terrain.Seed, _terrain.Features, x, courseZ, radius * CragShare)
                || RiverFloors.MeetsTheFront(_terrain.Seed, _terrain.Features, x, courseZ, radius);
        }

        /// <summary>The boulders on their way are gone: the rider rides on after standing still among them (the curling).</summary>
        public void ClearSlope()
        {
            if (_sim != null) _sim.Clear();
            if (_bodies != null) _bodies.Clear();
        }

        // Nothing is on its way at a rider who has only just been put down again
        private void HandleRunContinued(KeptRun run)
        {
            ClearSlope();
        }

        private void HandleRunStarted()
        {
            if (_sim != null)
            {
                _sim.SetDifficulty(GameManager.Instance != null ? GameManager.Instance.CurrentDifficulty : Difficulty.Normal);
                _sim.Reset();
            }
            _indoors.Reset();
            _bodies.Clear();
            if (GameManager.Instance != null && GameManager.Instance.CurrentMode == GameMode.Avalanche) _bodies.Warm();
        }

        private void Update()
        {
            GameManager gm = GameManager.Instance;
            bool run = gm != null && gm.CurrentMode == GameMode.Avalanche && _rider != null && _physics != null && _sim != null;

            if (!run || gm.CurrentState == GameState.MainMenu || gm.CurrentState == GameState.Film)
            {
                if (_active)
                {
                    _active = false;
                    _bodies.Clear();
                }
                return;
            }

            // Paused or on the results screen: leave the boulders where they are
            if (gm.CurrentState != GameState.Playing) return;
            _active = true;

            // In a building or a narrow tunnel, and for a moment after: none is sent, and those on their way are gone
            // (they know nothing of walls and would roll straight through the halls)
            if (_indoors.Step(IndoorZone.Current != null || IndoorZone.Sheltered, Time.deltaTime))
            {
                _sim.Clear();
                _bodies.Clear();
                return;
            }

            Vector3 riderPosition = _rider.position;
            Vector3 velocity = _physics.Velocity;
            bool down = _crash != null && (_crash.IsInRagdoll || _crash.IsRecovering || _crash.IsInvincible);

            var rider = new AvalancheRider
            {
                X = riderPosition.x,
                Z = riderPosition.z,
                Speed = Mathf.Max(0f, velocity.z),
                LateralSpeed = velocity.x,
                Altitude = _physics.IsGrounded ? 0f : HeightAboveGround(riderPosition),
                Vulnerable = !down,
                Under = RideLevels.RiderUnderIce,
                Heap = HeapUnder(riderPosition)
            };

            _sim.Step(Time.deltaTime, rider, gm.CurrentRun.Distance);

            if (_sim.Spawned.Count > 0 && !rider.Under) Play(SoundId.BoulderWarning, WarningVolume);
            HandleEvents(riderPosition);
            BreakOnCrags(riderPosition);
            SyncBodies(riderPosition, Time.deltaTime);
            Warn(rider);
        }

        private void HandleEvents(Vector3 riderPosition)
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
                            // Hit from behind, a little to the side it came down
                            _crash.Knockdown(riderPosition + new Vector3(e.Side * 0.5f, 0.5f, -1f), 90f);
                        }
                        break;

                    case BoulderOutcome.NearMiss:
                        Shake(1.5f);
                        Score("Close Call", _closeCallPoints, ScoreSource.RockCloseCall);
                        break;

                    case BoulderOutcome.Hopped:
                        Score("Boulder Hop", _hopPoints, ScoreSource.BoulderHop);
                        break;
                }
            }
        }

        // Those that rolled into a crag: a crack and a burst of powder where each was. SyncBodies takes the bodies away
        private void BreakOnCrags(Vector3 riderPosition)
        {
            IReadOnlyList<Boulder> broken = _sim.Broken;
            for (int i = 0; i < broken.Count; i++)
            {
                // No body yet: sent this very frame, far up the hill
                int id = BodyOf(broken[i].Id, 0);
                if (!_bodies.TryGet(id, out Vector3 at)) continue;

                float distance = Vector3.Distance(at, riderPosition);
                if (distance < SmashSoundRange) Play(SoundId.BoulderImpact, Mathf.InverseLerp(SmashSoundRange, 10f, distance));
                _bodies.Burst(id, BurstChips, BurstPuffs);
            }
        }

        private void Score(string bonusName, int points, ScoreSource source)
        {
            // A bonus, not a trick: it must not raise "tricks landed" on the results screen
            GameManager.Instance?.AddBonusScore(points, source);
            if (HUDController.Instance != null) HUDController.Instance.ShowBonus(bonusName, points);
            Play(SoundId.TrickSmall);
        }

        /// <summary>
        /// Put a body on every boulder, roll it over the snow and let it flatten trees; and on the lesser rocks
        /// that come down behind it.
        /// </summary>
        private void SyncBodies(Vector3 riderPosition, float dt)
        {
            IReadOnlyList<Boulder> boulders = _sim.Boulders;
            _bodies.Begin();
            for (int i = 0; i < boulders.Count; i++)
            {
                Boulder b = boulders[i];
                bool known = SnowAt(b.X, b.Z, riderPosition.y, out float ground, out Vector3 normal);

                // Shrinks into the distance instead of popping out of existence
                float ahead = b.Z - riderPosition.z;
                float scale = Mathf.Min(Mathf.InverseLerp(AvalancheSim.DespawnAhead, AvalancheSim.DespawnAhead - FadeDistance, ahead),
                    Mathf.InverseLerp(AvalancheSim.MaxAge, AvalancheSim.MaxAge - FadeTime, b.Age));

                Vector3 position = _bodies.Put(BodyOf(b.Id, 0), b.Id * 3, b.Radius, scale, b.X, b.Z, 0f, b.Speed, HopOver(b.X, b.Z, b.Radius),
                    known, ground, normal, riderPosition.y, dt);
                SmashTrees(position, b.Radius, riderPosition);

                int followers = AvalancheFollowers.Count(b.Id);
                for (int k = 1; k <= followers; k++)
                {
                    AvalancheFollower f = AvalancheFollowers.Of(b, k);
                    float x = b.X + f.X, z = b.Z + f.Z;
                    if (_terrain != null) x = RiverFloors.BesideTheRamp(_terrain.Seed, _terrain.Features, b.X, x, CourseOrigin.CourseZ(z));
                    bool there = RideLevels.TryOpen(_terrain, x, z, out float grounded);

                    // No drawn snow known there: on the slope the boulder is on
                    if (!there && known) grounded = ground - f.Z * normal.z / Mathf.Max(0.2f, normal.y);
                    _bodies.Put(BodyOf(b.Id, k), f.Variant, f.Radius, scale, x, z, 0f, b.Speed, HopOver(x, z, f.Radius),
                        there || known, grounded, normal, riderPosition.y, dt);
                }
            }

            _bodies.End(riderPosition, dt);
            if (_bodies.Rumble > 0f && GameAudioDirector.Instance != null) GameAudioDirector.Instance.AddRumble(_bodies.Rumble);
            if (_bodies.Shake > 0f) Shake(_bodies.Shake * 1.2f);
        }

        // The body of a boulder (0) or of the kth rock that follows it
        private static int BodyOf(int boulder, int k) => boulder * (AvalancheFollowers.Most + 1) + k;

        /// <summary>
        /// Tell the rider which side the boulders still behind them are coming down.
        /// </summary>
        private void Warn(AvalancheRider rider)
        {
            HUDController hud = HUDController.Instance;
            if (hud == null || rider.Under) return;

            bool left = false;
            bool right = false;
            bool behind = false;
            IReadOnlyList<Boulder> boulders = _sim.Boulders;
            for (int i = 0; i < boulders.Count; i++)
            {
                Boulder b = boulders[i];
                if (b.Resolved || _sim.PassesBelow(b, rider)) continue;

                float offset = b.X - rider.X;
                float reach = b.Radius + AvalancheSim.RiderRadius;
                if (Mathf.Abs(offset) > WarnLateralRange) continue;

                if (Mathf.Abs(offset) < reach + BehindMargin) behind = true;
                else if (offset < 0f) left = true;
                else right = true;
            }

            if (behind)
            {
                // One is coming down the rider's own line: both sides, with arrows, because they
                // have to pick one and go. (Never for a rock on each side: the gap between two
                // boulders is exactly where the rider should stay.)
                hud.ShowHazard(true, true, "BEHIND YOU", true);
            }
            else if (left || right)
            {
                hud.ShowHazard(left, right, "BOULDER", false);
            }
        }

        private void SmashTrees(Vector3 position, float radius, Vector3 riderPosition)
        {
            int count = Physics.OverlapSphereNonAlloc(position, radius, _overlaps, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                Collider hit = _overlaps[i];
                if (hit == null) continue;

                // The collider may sit on a part of the tree (the pine's is on its foliage, and
                // every part carries the tag): take the whole tree, not the part that was touched
                Transform part = hit.transform;
                if (!part.CompareTag("Tree"))
                {
                    part = part.parent;
                    if (part == null || !part.CompareTag("Tree")) continue;
                }
                while (part.parent != null && part.parent.CompareTag("Tree")) part = part.parent;
                GameObject tree = part.gameObject;

                // Out of the way at once (Destroy only lands at the end of the frame)
                tree.SetActive(false);
                Destroy(tree);

                if (Time.time - _lastSmashSound > 0.4f && Vector3.Distance(position, riderPosition) < SmashSoundRange)
                {
                    _lastSmashSound = Time.time;
                    Play(SoundId.BoulderImpact, Mathf.InverseLerp(SmashSoundRange, 10f, Vector3.Distance(position, riderPosition)));
                }
            }
        }

        // Over a hole in the river's ice they fly: as high as a rock its size is thrown by the lip
        private float HopOver(float x, float z, float radius)
        {
            return _terrain != null ? RiverFloors.HopOver(_terrain.Seed, _terrain.Features, x, CourseOrigin.CourseZ(z), 0.6f + 0.4f * radius) : 0f;
        }

        // The snow, and on the river the top of the ice: a ray would go down its holes
        private bool SnowAt(float x, float z, float nearY, out float height, out Vector3 normal)
        {
            if (RideLevels.TryIce(_terrain, x, z, out _) && RideLevels.TryOpen(_terrain, x, z, out height))
            {
                float up = RideLevels.TryOpen(_terrain, x, z - 2f, out float above) ? above : height;
                normal = new Vector3(0f, 2f, Mathf.Clamp(up - height, 0f, 2f)).normalized;
                return true;
            }

            var origin = new Vector3(x, nearY + GroundProbeHeight, z);
            if (RoofDeck.TryGround(origin, GroundProbeDepth, _groundMask, out RaycastHit hit))
            {
                // On a ridge of the couloir over the tunnel that goes through it, not down in it
                height = hit.point.y;
                if (_terrain != null) height += (float)SnowTunnelThrough.CutAt(_terrain.Seed, _terrain.Features, x, CourseOrigin.CourseZ(z));
                normal = hit.normal;
                return true;
            }
            height = 0f;
            normal = Vector3.up;
            return false;
        }

        private float HeightAboveGround(Vector3 position)
        {
            // On the river over the ice, for the boulders roll on that and never go down a hole
            if (RideLevels.At(_terrain, position.x, position.y, position.z) == RiverLevel.Top && RideLevels.TryOpen(_terrain, position.x, position.z, out float ice))
                return Mathf.Max(0f, position.y - ice);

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
            if (_terrain == null || !SnowTunnelLayout.On(_terrain.Features)) return 0f;
            double z = CourseOrigin.CourseZ(position.z);
            if (!SnowTunnelLayout.TryLine(_terrain.Seed, position.x, z, out SnowTunnel tunnel)) return 0f;
            float heap = (float)tunnel.HeapAt(position.x, z);
            return heap > 0f && HeightAboveGround(position) > heap - HeapSlack ? heap : 0f;
        }

        // A boulder in line with a snow tunnel rolls in at the mouth, under the hump (SnowAt)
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
