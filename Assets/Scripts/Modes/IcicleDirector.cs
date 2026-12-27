using System.Collections.Generic;
using UnityEngine;
using Shredsquatch.Audio;
using Shredsquatch.Audio.Synth;
using Shredsquatch.Core;
using Shredsquatch.Player;
using Shredsquatch.Terrain;
using Shredsquatch.UI;

namespace Shredsquatch.Modes
{
    /// <summary>
    /// The icicles that come down on a rider in the ice river's tunnel, in the modes that have them (GameModes.HasIcicles). IcicleSim
    /// decides everything; this tells it where the rider is and whether they are under the ice (IceRiverLayout.LevelAt), gives the
    /// icicles bodies (IcicleBodies) over the drawn snow, and acts on what happens: a crack overhead and a warning with the way past, a thump and splinters,
    /// a fall for whoever meets one, a bonus for a close one. A fault switches it off for the session with one warning.
    /// </summary>
    public class IcicleDirector : MonoBehaviour
    {
        [SerializeField] private int _seed = 47;
        [SerializeField] private int _closeCallPoints = 300;

        private const float MinKnockdownKmh = 30f;
        private const float HearRange = 90f;            // m: one that lands further off is not heard
        private const float SoundGap = 0.12f;           // s between two sounds of a kind
        private const float ShakeRange = 24f;           // m: one that lands nearer than this shakes the picture

        private IcicleSim _sim;
        private IcicleBodies _bodies;
        private float _lastCrack = -10f, _lastLanding = -10f;

        private Transform _rider;
        private SnowboardPhysics _physics;
        private CrashHandler _crash;
        private TerrainGenerator _terrain;
        private bool _terrainSought, _failed, _active;

        public bool HasPlayer => _rider != null;

        /// <summary>The icicles themselves (null until the terrain is known).</summary>
        public IcicleSim Sim => _sim;

        /// <summary>Icicles that have a body now, hanging ones and all.</summary>
        public int BodyCount => _bodies != null ? _bodies.Count : 0;

        private void Awake()
        {
            _bodies = new IcicleBodies(transform);
            CourseOrigin.Shifted += HandleShifted;
        }

        private void Start()
        {
            if (GameManager.Instance != null) GameManager.Instance.OnRunStarted += HandleRunStarted;
        }

        private void OnDestroy()
        {
            CourseOrigin.Shifted -= HandleShifted;
            _bodies?.Dispose();
            if (GameManager.Instance != null) GameManager.Instance.OnRunStarted -= HandleRunStarted;
        }

        // The sim has them on the course; only their bodies are in the world
        private void HandleShifted(Vector3 delta) => _bodies.Shift(delta);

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
            _bodies.Clear();
            _sim?.Reset();
            SetDifficulty();
        }

        private void SetDifficulty()
        {
            if (_sim != null && GameManager.Instance != null) _sim.SetDifficulty(GameManager.Instance.CurrentDifficulty);
        }

        // The rider's terrain, looked for once per rider and run, and icicles for its rivers
        private bool EnsureSim()
        {
            if (_terrain == null)
            {
                if (_terrainSought) return false;
                _terrainSought = true;
                CrevasseWatcher watcher = _rider.GetComponent<CrevasseWatcher>();
                _terrain = watcher != null ? watcher.Terrain : null;
                if (_terrain == null) _terrain = FindAnyObjectByType<TerrainGenerator>();
                if (_terrain == null) return false;
            }

            if (_sim == null || _sim.CourseSeed != _terrain.Seed)
            {
                _sim = new IcicleSim(_seed, _terrain.Seed, _terrain.Features);
                SetDifficulty();
                _bodies.Clear();
            }
            return true;
        }

        private void Update()
        {
            if (_failed) return;
            try
            {
                Tick(Time.deltaTime);
            }
            catch (System.Exception ex)
            {
                _failed = true;
                _bodies.Clear();
                Debug.LogWarning("[IcicleDirector] Falling icicles switched off: " + ex.Message);
            }
        }

        private void Tick(float dt)
        {
            GameManager gm = GameManager.Instance;
            bool run = gm != null && GameModes.HasIcicles(gm.CurrentMode, gm.CurrentDifficulty) && _rider != null && _physics != null && EnsureSim();
            if (!run || gm.CurrentState == GameState.MainMenu || gm.CurrentState == GameState.Film)
            {
                Leave();
                return;
            }

            // Paused or on the results screen: they stay where they are
            if (gm.CurrentState != GameState.Playing) return;

            Vector3 at = _rider.position;
            double courseZ = CourseOrigin.CourseZ(at.z);
            if (!IceRiverLayout.On(_terrain.Features) || !IceRiverLayout.TryGetPlace(courseZ, out _, out _))
            {
                Leave();
                return;
            }
            _active = true;
            if (AudioManager.Instance != null) AudioManager.Instance.PrepareIceRiverClips();

            bool known = _terrain.TryGetSurfaceHeight(at.x, at.z, out float ground);
            bool under = known && IceRiverLayout.LevelAt(_terrain.Seed, _terrain.Features, at.x, at.y, courseZ, ground) == RiverLevel.Under;
            bool down = _crash != null && (_crash.IsInRagdoll || _crash.IsRecovering || _crash.IsInvincible);
            Vector3 velocity = _physics.Velocity;
            _sim.Step(dt, new IcicleRider
            {
                X = at.x, CourseZ = courseZ, Speed = Mathf.Max(0f, velocity.z), LateralSpeed = velocity.x,
                Altitude = known ? Mathf.Max(0f, at.y - ground - 0.2f) : 0f, Vulnerable = !down, Under = under
            });

            Act(at, velocity);
            Sync(dt);
            IcicleWarning warning = _sim.Warning;
            if (warning.Any && HUDController.Instance != null)
                HUDController.Instance.ShowHazard(warning.Left, warning.Right, HazardText.Label("ICICLES", warning.Left, warning.Right, warning.Arrows), warning.Arrows);
        }

        private void Leave()
        {
            if (!_active) return;
            _active = false;
            _sim?.Clear();
            _bodies.Clear();
        }

        // What happened since the bodies were put: they are still where it happened
        private void Act(Vector3 rider, Vector3 velocity)
        {
            IReadOnlyList<int> cracked = _sim.Cracked, landed = _sim.Landed, gone = _sim.Gone;
            for (int i = 0; i < cracked.Count; i++) _bodies.Crack(cracked[i]);
            if (cracked.Count > 0 && Time.time - _lastCrack > SoundGap)
            {
                _lastCrack = Time.time;
                Play(SoundId.IcicleCrack, 0.8f);
            }

            IReadOnlyList<IcicleEvent> events = _sim.Events;
            for (int i = 0; i < events.Count; i++)
            {
                IcicleEvent e = events[i];
                switch (e.Outcome)
                {
                    case IcicleOutcome.Hit:
                        Play(SoundId.IcicleShatter);
                        Shake(4f);

                        // Hit from the front, a little to the side it came down on
                        if (_crash != null) _crash.Knockdown(rider + new Vector3(e.Side * 0.4f, 1f, 1f), Mathf.Max(MinKnockdownKmh, velocity.magnitude * 3.6f));
                        break;

                    case IcicleOutcome.Broken:
                        Play(SoundId.IcicleShatter, 0.7f);
                        Shake(1f);
                        break;

                    case IcicleOutcome.NearMiss:
                        Shake(1.5f);
                        if (GameManager.Instance != null) GameManager.Instance.AddBonusScore(_closeCallPoints, ScoreSource.RockCloseCall);
                        if (HUDController.Instance != null) HUDController.Instance.ShowBonus("Close Call", _closeCallPoints);
                        Play(SoundId.TrickSmall);
                        break;
                }
            }

            for (int i = 0; i < landed.Count; i++)
            {
                _bodies.Land(landed[i]);
                if (!_bodies.TryGet(landed[i], out Vector3 at)) continue;
                float distance = Vector3.Distance(at, rider);
                if (distance < ShakeRange) Shake(1.4f * (1f - distance / ShakeRange));
                float volume = Mathf.InverseLerp(HearRange, 8f, distance);
                if (volume < 0.05f || Time.time - _lastLanding < SoundGap) continue;
                _lastLanding = Time.time;
                Play(SoundId.IcicleShatter, 0.75f * volume);
            }

            // Those the rider went through go on with them; the others fall where they are, unless they are behind
            for (int i = 0; i < gone.Count; i++)
            {
                if (_bodies.TryGet(gone[i], out Vector3 at) && at.z > rider.z - 4f) _bodies.Shatter(gone[i], (at - rider).sqrMagnitude < 9f ? velocity * 0.5f : Vector3.zero);
            }
        }

        // Every icicle's body where the sim has it, over the bed as it is drawn
        private void Sync(float dt)
        {
            _bodies.Begin();
            IReadOnlyList<FallingIcicle> icicles = _sim.Icicles;
            for (int i = 0; i < icicles.Count; i++)
            {
                FallingIcicle c = icicles[i];
                float z = CourseOrigin.WorldZ(c.CourseZ);
                if (!_terrain.TryGetSurfaceHeight(c.X, z, out float floor)) continue;
                Vector3 normal = Vector3.up;
                if (_terrain.TryGetSurfaceHeight(c.X, z + 1f, out float further)) normal = new Vector3(0f, 1f, floor - further).normalized;
                _bodies.Put(in c, new Vector3(c.X, floor, z), normal, dt);
            }
            _bodies.End(dt);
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
