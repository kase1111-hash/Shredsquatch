using System.Collections.Generic;
using UnityEngine;
using Shredsquatch.Audio;
using Shredsquatch.Audio.Synth;
using Shredsquatch.Core;
using Shredsquatch.Player;
using Shredsquatch.Procedural;
using Shredsquatch.UI;

namespace Shredsquatch.Modes
{
    /// <summary>
    /// Avalanche Mode. Boulders roll down from behind the rider in waves: each wave is announced
    /// by an alarm and a warning on the side of the screen it will pass, rumbles louder as it
    /// closes, flattens the trees in its path, and wipes the rider out if it catches them.
    /// AvalancheSim decides everything; this gives the boulders bodies and acts on what happens.
    /// </summary>
    public class AvalancheDirector : MonoBehaviour
    {
        [SerializeField] private int _seed = 42;
        [SerializeField] private Color _rockColor = new Color(0.42f, 0.4f, 0.38f);
        [SerializeField] private int _closeCallPoints = 300;
        [SerializeField] private int _hopPoints = 2500;

        private const float WarnLateralRange = 14f;     // boulders passing further away are not worth a warning
        private const float BehindMargin = 1.5f;        // closer to the lane than this: "it's right behind you"
        private const float RumbleRange = 90f;
        private const float ShakeRange = 9f;
        private const float GroundProbeHeight = 60f;
        private const float GroundProbeDepth = 200f;
        private const float SmashSoundRange = 70f;
        private const float FadeDistance = 25f;         // shrinks away over the last metres before it is removed

        private AvalancheSim _sim;
        private readonly Dictionary<int, Transform> _bodies = new Dictionary<int, Transform>();
        private readonly Stack<Transform> _pool = new Stack<Transform>();
        private readonly List<int> _stale = new List<int>();
        private readonly Collider[] _overlaps = new Collider[16];

        private Transform _rider;
        private SnowboardPhysics _physics;
        private CrashHandler _crash;
        private Material _rockMaterial;
        private int _groundMask;
        private bool _active;
        private float _lastSmashSound = -10f;

        private void Awake()
        {
            _sim = new AvalancheSim(_seed);
            _groundMask = LayerMask.GetMask("Ground");
            if (_groundMask == 0) _groundMask = ~0;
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
            if (GameManager.Instance != null)
            {
                GameManager.Instance.OnRunStarted -= HandleRunStarted;
            }

            if (_rockMaterial != null) Destroy(_rockMaterial);
        }

        public void SetPlayer(GameObject player)
        {
            _rider = player != null ? player.transform : null;
            _physics = player != null ? player.GetComponent<SnowboardPhysics>() : null;
            _crash = player != null ? player.GetComponent<CrashHandler>() : null;
        }

        private void HandleRunStarted()
        {
            if (_sim != null) _sim.Reset();
            ReleaseAllBodies();
        }

        private void Update()
        {
            GameManager gm = GameManager.Instance;
            bool run = gm != null && gm.CurrentMode == GameMode.Avalanche && _rider != null && _physics != null && _sim != null;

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

            var rider = new AvalancheRider
            {
                X = riderPosition.x,
                Z = riderPosition.z,
                Speed = Mathf.Max(0f, velocity.z),
                LateralSpeed = velocity.x,
                Altitude = _physics.IsGrounded ? 0f : HeightAboveGround(riderPosition),
                Vulnerable = !down
            };

            _sim.Step(Time.deltaTime, rider, gm.CurrentRun.Distance);

            if (_sim.Spawned.Count > 0) Play(SoundId.BoulderWarning);
            HandleEvents(riderPosition);
            SyncBodies(riderPosition);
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
                        Score("Close Call", _closeCallPoints);
                        break;

                    case BoulderOutcome.Hopped:
                        Score("Boulder Hop", _hopPoints);
                        break;
                }
            }
        }

        private void Score(string bonusName, int points)
        {
            GameManager.Instance?.AddTrickScore(points, 1);
            if (HUDController.Instance != null) HUDController.Instance.ShowBonus(bonusName, points);
            Play(SoundId.TrickSmall);
        }

        /// <summary>
        /// Put a body on every boulder, roll it over the snow and let it flatten trees.
        /// </summary>
        private void SyncBodies(Vector3 riderPosition)
        {
            IReadOnlyList<Boulder> boulders = _sim.Boulders;
            float nearest = float.MaxValue;

            _stale.Clear();
            foreach (KeyValuePair<int, Transform> pair in _bodies)
            {
                _stale.Add(pair.Key);
            }

            for (int i = 0; i < boulders.Count; i++)
            {
                Boulder b = boulders[i];
                _stale.Remove(b.Id);

                if (!_bodies.TryGetValue(b.Id, out Transform body))
                {
                    body = AcquireBody();
                    _bodies[b.Id] = body;
                    body.position = new Vector3(b.X, riderPosition.y, b.Z);
                }

                // It bounds a little as it rolls
                float ground = GroundHeight(b.X, b.Z, riderPosition.y, body.position.y - b.Radius);
                float hop = Mathf.Abs(Mathf.Sin(b.Roll * 0.35f)) * 0.3f * b.Radius;
                var position = new Vector3(b.X, ground + b.Radius + hop, b.Z);
                body.SetPositionAndRotation(position, Quaternion.Euler(b.Roll * Mathf.Rad2Deg, 0f, 0f));

                // Shrinks into the distance instead of popping out of existence
                float ahead = b.Z - riderPosition.z;
                float fade = Mathf.InverseLerp(AvalancheSim.DespawnAhead, AvalancheSim.DespawnAhead - FadeDistance, ahead);
                body.localScale = Vector3.one * (b.Radius * Mathf.Max(0.05f, fade));

                SmashTrees(position, b.Radius, riderPosition);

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
        /// Tell the rider which side the boulders still behind them are coming down.
        /// </summary>
        private void Warn(AvalancheRider rider)
        {
            HUDController hud = HUDController.Instance;
            if (hud == null) return;

            bool left = false;
            bool right = false;
            IReadOnlyList<Boulder> boulders = _sim.Boulders;
            for (int i = 0; i < boulders.Count; i++)
            {
                Boulder b = boulders[i];
                if (b.Resolved) continue;

                float offset = b.X - rider.X;
                float reach = b.Radius + AvalancheSim.RiderRadius;
                if (Mathf.Abs(offset) > WarnLateralRange) continue;

                // In its lane (or nearly): flag both sides, the rider has to pick one and go
                if (Mathf.Abs(offset) < reach + BehindMargin)
                {
                    left = true;
                    right = true;
                }
                else if (offset < 0f)
                {
                    left = true;
                }
                else
                {
                    right = true;
                }
            }

            if (left || right) hud.ShowHazard(left, right, left && right ? "BEHIND YOU" : "BOULDER");
        }

        private void SmashTrees(Vector3 position, float radius, Vector3 riderPosition)
        {
            int count = Physics.OverlapSphereNonAlloc(position, radius, _overlaps, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                Collider hit = _overlaps[i];
                if (hit == null) continue;

                // The collider is on the tagged tree or on a child of it
                GameObject tree = null;
                if (hit.CompareTag("Tree")) tree = hit.gameObject;
                else if (hit.transform.parent != null && hit.transform.parent.CompareTag("Tree")) tree = hit.transform.parent.gameObject;
                if (tree == null) continue;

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

        private float GroundHeight(float x, float z, float nearY, float fallback)
        {
            var origin = new Vector3(x, nearY + GroundProbeHeight, z);
            if (Physics.Raycast(origin, Vector3.down, out RaycastHit hit, GroundProbeDepth, _groundMask, QueryTriggerInteraction.Ignore))
            {
                return hit.point.y;
            }
            return fallback;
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

            if (_rockMaterial == null)
            {
                _rockMaterial = ProceduralRig.CreateMaterial(null, _rockColor);
            }

            // Unit-radius rock: a squashed sphere with two lumps so the roll is visible.
            // The parts have no colliders; AvalancheSim decides what the boulder hits.
            var root = new GameObject("Boulder").transform;
            root.SetParent(transform, false);

            Transform core = ProceduralRig.CreatePart("Core", PrimitiveType.Sphere, root, _rockMaterial);
            core.localScale = new Vector3(2f, 1.8f, 1.9f);

            Transform lumpA = ProceduralRig.CreatePart("Lump", PrimitiveType.Sphere, root, _rockMaterial);
            lumpA.localPosition = new Vector3(0.35f, 0.55f, 0.3f);
            lumpA.localScale = Vector3.one * 1.1f;

            Transform lumpB = ProceduralRig.CreatePart("Lump", PrimitiveType.Sphere, root, _rockMaterial);
            lumpB.localPosition = new Vector3(-0.4f, -0.45f, -0.35f);
            lumpB.localScale = Vector3.one * 1.0f;

            return root;
        }

        private void ReleaseBody(int id)
        {
            if (!_bodies.TryGetValue(id, out Transform body)) return;
            _bodies.Remove(id);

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
