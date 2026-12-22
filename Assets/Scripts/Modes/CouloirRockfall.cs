using System.Collections.Generic;
using UnityEngine;
using Shredsquatch.Art;
using Shredsquatch.Audio;
using Shredsquatch.Audio.Synth;
using Shredsquatch.Core;
using Shredsquatch.Player;
using Shredsquatch.Procedural;
using Shredsquatch.Terrain;
using Shredsquatch.UI;

namespace Shredsquatch.Modes
{
    /// <summary>
    /// The couloir's rockfall in Standard runs. Boulders break loose ahead of the rider and roll
    /// down their gully, or come off its walls: each is announced by an alarm and a ROCKFALL
    /// warning, rumbles louder as the rider closes on it, and knocks the rider down if they meet
    /// it. RockfallSim decides everything; this gives the boulders bodies (pale, snow-dusted rock
    /// that glows a little, so it reads against the snow at night) and acts on what happens.
    /// </summary>
    public class CouloirRockfall : MonoBehaviour
    {
        [SerializeField] private int _seed = 42;
        [SerializeField] private Color _rockColor = new Color(0.60f, 0.58f, 0.55f);
        [SerializeField] private Color _dustColor = new Color(0.90f, 0.92f, 0.95f);
        [SerializeField] private int _closeCallPoints = 300;
        [SerializeField] private int _hopPoints = 2500;

        private const float WarnRange = 110f;           // m along the slope: boulders further off are not worth a warning
        private const float WarnLateralRange = 14f;     // m across, where the rider will meet it
        private const float OnLineMargin = 0.5f;        // closer to the rider's line than this: "it's coming at you"
        private const float WarningVolume = 0.6f;
        private const float RumbleRange = 90f;
        private const float ShakeRange = 9f;
        private const float GrowTime = 0.4f;            // s a boulder takes to break loose (grows from MinScale)
        private const float FadeTime = 2f;              // s it shrinks away before it times out
        private const float MinScale = 0.05f;
        private const float MinKnockdownKmh = 30f;

        // Their glow as a share of their colour: little, but enough to show in the dark and the fog
        private const float RockGlow = 0.12f;
        private const float DustGlow = 0.2f;
        private const float RockSmoothness = 0.15f;
        private const float DustSmoothness = 0.3f;

        private RockfallSim _sim;
        private readonly Dictionary<int, Transform> _bodies = new Dictionary<int, Transform>();
        private readonly Dictionary<int, float> _ground = new Dictionary<int, float>();
        private readonly Stack<Transform> _pool = new Stack<Transform>();
        private readonly List<int> _stale = new List<int>();

        private Transform _rider;
        private SnowboardPhysics _physics;
        private CrashHandler _crash;
        private TerrainGenerator _terrain;
        private bool _terrainSought;
        private Material _rockMaterial;
        private Material _dustMaterial;
        private int _groundMask;
        private bool _active;

        /// <summary>True once SetPlayer has been given a rider.</summary>
        public bool HasPlayer => _rider != null;

        /// <summary>The rockfall itself (null until the terrain is known): its boulders, or one started on cue with RockfallSim.Launch.</summary>
        public RockfallSim Sim => _sim;

        private void Awake()
        {
            _groundMask = LayerMask.GetMask("Ground");
            if (_groundMask == 0) _groundMask = ~0;
            CourseOrigin.Shifted += HandleShifted;
        }

        // The world moved: the boulders, and the snow under them, go with it
        private void HandleShifted(Vector3 delta)
        {
            _sim?.SetOrigin(CourseOrigin.OffsetZ);
            _stale.Clear();
            foreach (KeyValuePair<int, Transform> pair in _bodies)
            {
                if (pair.Value != null) pair.Value.position += delta;
                _stale.Add(pair.Key);
            }
            for (int i = 0; i < _stale.Count; i++) _ground[_stale[i]] += delta.y;
            _stale.Clear();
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
            // The materials are the art cache's, shared: they stay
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
            if (_sim != null) _sim.Reset();
            ReleaseAllBodies();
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
                _sim = new RockfallSim(_seed, courseSeed);
                _sim.SetOrigin(CourseOrigin.OffsetZ);
                ReleaseAllBodies();
            }
            return true;
        }

        private void Update()
        {
            GameManager gm = GameManager.Instance;
            bool run = gm != null && gm.CurrentMode == GameMode.Standard && _rider != null && _physics != null && EnsureSim();

            if (!run || gm.CurrentState == GameState.MainMenu)
            {
                if (_active)
                {
                    _active = false;
                    ReleaseAllBodies();
                }
                return;
            }

            // Paused or on the results screen: leave the boulders where they are
            if (gm.CurrentState != GameState.Playing) return;
            _active = true;

            Vector3 riderPosition = _rider.position;
            Vector3 velocity = _physics.Velocity;
            bool down = _crash != null && (_crash.IsInRagdoll || _crash.IsRecovering || _crash.IsInvincible);

            // How high the rider is only matters with a boulder about
            var rider = new AvalancheRider
            {
                X = riderPosition.x,
                Z = riderPosition.z,
                Speed = Mathf.Max(0f, velocity.z),
                LateralSpeed = velocity.x,
                Altitude = _physics.IsGrounded || _sim.Boulders.Count == 0 ? 0f : HeightAboveGround(riderPosition),
                Vulnerable = !down
            };

            _sim.Step(Time.deltaTime, rider);

            if (_sim.Spawned.Count > 0) Play(SoundId.BoulderWarning, WarningVolume);
            HandleEvents(riderPosition, rider);
            SyncBodies(riderPosition);
            Warn(rider);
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
        /// Put a body on every boulder and roll it over the snow: it breaks loose, rolls about the
        /// axis across its way, bounds a little, and shrinks away if it times out.
        /// </summary>
        private void SyncBodies(Vector3 riderPosition)
        {
            IReadOnlyList<RockfallBoulder> boulders = _sim.Boulders;
            float nearest = float.MaxValue;

            _stale.Clear();
            foreach (KeyValuePair<int, Transform> pair in _bodies)
            {
                _stale.Add(pair.Key);
            }

            for (int i = 0; i < boulders.Count; i++)
            {
                RockfallBoulder b = boulders[i];
                _stale.Remove(b.Id);

                if (!_bodies.TryGetValue(b.Id, out Transform body))
                {
                    body = AcquireBody();
                    _bodies[b.Id] = body;
                    _ground[b.Id] = riderPosition.y;
                }

                // Where no chunk is loaded, stay at the last height found (not at the body's own,
                // which includes the bounce and would climb every frame)
                float ground = _ground[b.Id];
                if (_terrain != null && _terrain.TryGetSurfaceHeight(b.X, b.Z, out float surface)) ground = surface;
                _ground[b.Id] = ground;

                float hop = Mathf.Abs(Mathf.Sin(b.Roll * 0.35f)) * 0.3f * b.Radius;
                var position = new Vector3(b.X, ground + b.Radius + hop, b.Z);
                var heading = new Vector3(b.VX, 0f, b.VZ);
                Vector3 axis = heading.sqrMagnitude > 1e-4f ? Vector3.Cross(Vector3.up, heading).normalized : Vector3.right;
                body.SetPositionAndRotation(position, Quaternion.AngleAxis(b.Roll * Mathf.Rad2Deg, axis));

                float grown = Mathf.Lerp(MinScale, 1f, b.Age / GrowTime);
                float fade = Mathf.InverseLerp(RockfallSim.MaxAge, RockfallSim.MaxAge - FadeTime, b.Age);
                body.localScale = Vector3.one * (b.Radius * Mathf.Max(MinScale, Mathf.Min(grown, fade)));

                float distance = Vector3.Distance(position, riderPosition);
                if (distance < nearest) nearest = distance;
            }

            for (int i = 0; i < _stale.Count; i++)
            {
                ReleaseBody(_stale[i]);
            }

            if (nearest < RumbleRange && GameAudioDirector.Instance != null)
            {
                GameAudioDirector.Instance.AddRumble(Mathf.InverseLerp(RumbleRange, 8f, nearest));
            }

            if (nearest < ShakeRange) Shake(Mathf.InverseLerp(ShakeRange, 3f, nearest) * 1.2f);
        }

        /// <summary>
        /// Warn about the boulders the rider is closing on: one that will meet them on their line
        /// lights both sides with arrows (pick one and go); one that will pass close by is a plain
        /// alarm on the side it is on now (an arrow there would read as "go this way").
        /// </summary>
        private void Warn(AvalancheRider rider)
        {
            HUDController hud = HUDController.Instance;
            if (hud == null) return;

            bool left = false;
            bool right = false;
            bool onLine = false;
            IReadOnlyList<RockfallBoulder> boulders = _sim.Boulders;
            for (int i = 0; i < boulders.Count; i++)
            {
                RockfallBoulder b = boulders[i];
                if (b.Resolved) continue;

                // Only one the rider and it are closing on, along the slope
                float along = b.Z - rider.Z;
                float gain = b.VZ - rider.Speed;
                if (Mathf.Abs(along) >= WarnRange || along * gain >= 0f) continue;

                // Where it will be across the slope when the two draw level
                float offset = b.X + b.VX * (-along / gain) - rider.X;
                if (Mathf.Abs(offset) >= WarnLateralRange) continue;

                if (Mathf.Abs(offset) < b.Radius + AvalancheSim.RiderRadius + OnLineMargin) onLine = true;
                else if (b.X < rider.X) left = true;
                else right = true;
            }

            if (onLine)
            {
                hud.ShowHazard(true, true, "ROCKFALL", true);
            }
            else if (left || right)
            {
                hud.ShowHazard(left, right, "ROCKFALL", false);
            }
        }

        private float HeightAboveGround(Vector3 position)
        {
            if (Physics.Raycast(position + Vector3.up * 0.2f, Vector3.down, out RaycastHit hit, 40f, _groundMask, QueryTriggerInteraction.Ignore))
            {
                return Mathf.Max(0f, hit.distance - 0.2f);
            }
            return 0f;
        }

        #region Bodies

        private Transform AcquireBody()
        {
            if (_pool.Count > 0)
            {
                Transform pooled = _pool.Pop();
                if (pooled != null)
                {
                    pooled.gameObject.SetActive(true);
                    return pooled;
                }
            }

            // Their own looks, not the avalanche's: pale rock dusted with snow, each glowing a
            // little, so a boulder shows in the headlamp and the fog (the art cache's materials)
            if (_rockMaterial == null) _rockMaterial = Look("RockfallRock", _rockColor, RockGlow, RockSmoothness);
            if (_dustMaterial == null) _dustMaterial = Look("RockfallSnow", _dustColor, DustGlow, DustSmoothness);

            // Unit-radius rock: a squashed sphere, a lump dusted with snow and a bare one, so the
            // roll is visible. The parts have no colliders; RockfallSim decides what the boulder hits.
            var root = new GameObject("RockfallBoulder").transform;
            root.SetParent(transform, false);

            Transform core = ProceduralRig.CreatePart("Core", PrimitiveType.Sphere, root, _rockMaterial);
            core.localScale = new Vector3(2f, 1.8f, 1.9f);

            Transform dust = ProceduralRig.CreatePart("Snow", PrimitiveType.Sphere, root, _dustMaterial);
            dust.localPosition = new Vector3(0.35f, 0.55f, 0.3f);
            dust.localScale = Vector3.one * 1.1f;

            Transform lump = ProceduralRig.CreatePart("Lump", PrimitiveType.Sphere, root, _rockMaterial);
            lump.localPosition = new Vector3(-0.4f, -0.45f, -0.35f);
            lump.localScale = Vector3.one * 1.0f;

            return root;
        }

        // The shared material of a colour glowing glow of itself (at most 1 a channel)
        private static Material Look(string name, Color color, float glow, float smoothness)
        {
            var part = new ArtPart
            {
                Name = name,
                Color = new ArtColor(color.r, color.g, color.b),
                Emission = new ArtColor(Mathf.Clamp01(color.r * glow), Mathf.Clamp01(color.g * glow), Mathf.Clamp01(color.b * glow)),
                Smoothness = smoothness,
                Metallic = 0f
            };
            return ArtMeshFactory.GetMaterial(part, null);
        }

        private void ReleaseBody(int id)
        {
            if (!_bodies.TryGetValue(id, out Transform body)) return;
            _bodies.Remove(id);
            _ground.Remove(id);

            if (body != null)
            {
                body.gameObject.SetActive(false);
                _pool.Push(body);
            }
        }

        private void ReleaseAllBodies()
        {
            foreach (KeyValuePair<int, Transform> pair in _bodies)
            {
                if (pair.Value == null) continue;
                pair.Value.gameObject.SetActive(false);
                _pool.Push(pair.Value);
            }
            _bodies.Clear();
            _ground.Clear();
        }

        #endregion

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
