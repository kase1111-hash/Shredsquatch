using UnityEngine;
using UnityEngine.Serialization;
using System.Collections.Generic;
using Shredsquatch.Core;
using Shredsquatch.Player;
using Shredsquatch.Sasquatch;
using Shredsquatch.Terrain;

namespace Shredsquatch.Powerups
{
    public class PowerupSpawner : MonoBehaviour
    {
        [Header("Prefabs")]
        [SerializeField] private GameObject _goldenBoardPrefab;
        [SerializeField] private GameObject _nitroPrefab;
        [SerializeField] private GameObject _repellentPrefab;
        [SerializeField] private GameObject _coinPrefab;

        [Header("Spawn Settings")]
        [Tooltip("Power-ups' height over the snow (m)")]
        [FormerlySerializedAs("_spawnHeight")]
        [SerializeField] private float _powerupHeight = 1.5f;
        [Tooltip("Coins' height over the snow (m); the coin prefab lifts its centre 0.5 m more")]
        [SerializeField] private float _coinHeight = Constants.Powerup.CoinLift;
        [SerializeField] private float _coinLineLength = 50f;
        [SerializeField] private int _coinsPerLine = 10;

        [Header("References")]
        [SerializeField] private Transform _player;

        // Tracking
        private float _lastPowerupDistance;
        private double _lastCoinSpawnZ;     // on the course
        private List<GameObject> _spawnedPowerups = new List<GameObject>();

        // Seeded random for deterministic powerup spawning (leaderboard fairness)
        private System.Random _seededRandom;

        // The glacier's crevasses and the cabins and lodges: no pickup over a crevasse or close
        // enough to lure the rider in, none inside a building
        private TerrainGenerator _terrain;
        private bool _terrainSought;

        // Sideways steps (metres) tried, in order, to move a pickup clear of a crevasse, a
        // building's walls or a tree or rock
        private static readonly float[] Dodges = { 0f, 8f, -8f, 16f, -16f, 24f, -24f };

        // No pickup within this of anything a crash comes from (a tree or a rock), looked for
        // in a ball this far above the snow: a coin there would lead the rider into it
        private const float SolidClearance = 1.5f;
        private const float SolidProbeHeight = 1f;

        // Where the trees' and rocks' colliders are: Default (0) for the procedural factory's,
        // Obstacles (10) for the prefabs', the cliffs' and the buildings' solids
        private const int SolidMask = (1 << 0) | (1 << 10);
        private readonly Collider[] _solidHits = new Collider[16];

        /// <summary>Coins' height over the drawn snow (m): 0.5, so a coin's centre is 1.0 m up (decision 2).</summary>
        public float CoinHeight => _coinHeight;

        /// <summary>Power-ups' height over the drawn snow (m): 1.5 as before.</summary>
        public float PowerupHeight => _powerupHeight;

        private void Start()
        {
            // Use a fixed seed for deterministic powerup spawning (leaderboard fairness).
            // All players see the same powerups for the same run.
            _seededRandom = new System.Random(42);
            if (GameManager.Instance != null)
            {
                GameManager.Instance.OnRunStarted += Reset;
                GameManager.Instance.OnRunContinued += HandleRunContinued;

                // Nothing from the last run is left lying around the start line under the title
                GameManager.Instance.OnReturnedToMenu += Reset;
            }
            CourseOrigin.Shifted += HandleShifted;
        }

        // The world moved: the pickups lie where they lay on the snow
        private void HandleShifted(Vector3 delta)
        {
            for (int i = 0; i < _spawnedPowerups.Count; i++)
            {
                GameObject powerup = _spawnedPowerups[i];
                if (powerup == null) continue;
                if (powerup.TryGetComponent(out PowerupBase pickup)) pickup.Shift(delta);
                else powerup.transform.position += delta;
            }
        }

        private void OnDestroy()
        {
            CourseOrigin.Shifted -= HandleShifted;
            if (GameManager.Instance != null)
            {
                GameManager.Instance.OnRunStarted -= Reset;
                GameManager.Instance.OnRunContinued -= HandleRunContinued;
                GameManager.Instance.OnReturnedToMenu -= Reset;
            }
        }

        private void Update()
        {
            if (GameManager.Instance?.CurrentState != GameState.Playing)
                return;

            CheckPowerupSpawn();
            CheckCoinSpawn();
            CleanupDistantPowerups();
        }

        private void CheckPowerupSpawn()
        {
            if (_player == null) return;

            float currentDistance = GameManager.Instance.CurrentRun.Distance;
            float spawnInterval = GetPowerupSpawnInterval(currentDistance);

            if (currentDistance - _lastPowerupDistance >= spawnInterval)
            {
                SpawnRandomPowerup();
                _lastPowerupDistance = currentDistance;
            }
        }

        private void CheckCoinSpawn()
        {
            if (_player == null) return;

            double playerZ = CourseOrigin.CourseZ(_player.position.z);

            // A run put down far along the course does not lay the lines it has left behind
            while (_lastCoinSpawnZ + 200.0 < playerZ) _lastCoinSpawnZ += 100.0;

            // Spawn coins ahead of player
            if (playerZ > _lastCoinSpawnZ - 200f)
            {
                SpawnCoinLine(CourseOrigin.WorldZ(_lastCoinSpawnZ + 100.0));
                _lastCoinSpawnZ += 100.0;
            }
        }

        private float GetPowerupSpawnInterval(float distanceKm)
        {
            // Powerups spawn less frequently as distance increases
            if (distanceKm < 2f) return 0.2f;  // Every 200m
            if (distanceKm < 5f) return 0.3f;  // Every 300m
            return 0.5f;                        // Every 500m
        }

        private float SeededRandomRange(float min, float max)
        {
            return (float)(_seededRandom.NextDouble() * (max - min) + min);
        }

        private void SpawnRandomPowerup()
        {
            if (_player == null) return;

            // Determine powerup type (weighted) using seeded random for leaderboard fairness
            float roll = (float)_seededRandom.NextDouble();
            GameObject prefab;

            if (roll < 0.4f)
            {
                prefab = _goldenBoardPrefab;
            }
            else if (roll < 0.7f)
            {
                prefab = _nitroPrefab;
            }
            else
            {
                // Repellent only spawns after Sasquatch, and where there is one
                GameManager gm = GameManager.Instance;
                if (gm.CurrentRun.Distance >= ChaseTuning.For(gm.CurrentDifficulty).SpawnKm && GameModes.HasSasquatch(gm.CurrentMode, gm.CurrentDifficulty))
                {
                    prefab = _repellentPrefab;
                }
                else
                {
                    prefab = _goldenBoardPrefab;
                }
            }

            if (prefab == null) return;

            // Spawn position: ahead of player, seeded random X offset, resting on the terrain
            Vector3 spawnPos = _player.position;
            spawnPos.z += SeededRandomRange(100f, 200f);
            spawnPos.x += SeededRandomRange(-30f, 30f);

            // Never over or beside a crevasse, in a building or in a tree or rock: step sideways
            // clear of it, or leave this one out
            if (!TryDodge(ref spawnPos.x, spawnPos.z)) return;
            if (!OnSurface(spawnPos.x, spawnPos.z, _powerupHeight, out spawnPos)) return;

            GameObject powerup = Instantiate(prefab, spawnPos, Quaternion.identity);
            _spawnedPowerups.Add(powerup);
        }

        private void SpawnCoinLine(float zPosition)
        {
            if (_coinPrefab == null || _player == null) return;

            // Seeded random X position for the line
            float baseX = _player.position.x + SeededRandomRange(-20f, 20f);

            // Slight curve to the line
            float curveAmount = SeededRandomRange(-0.5f, 0.5f);

            // The whole line steps sideways clear of the crevasses, the buildings and the trees
            // and rocks; any coin still blocked is left out
            float dodge = CoinLineDodge(baseX, curveAmount, zPosition);

            for (int i = 0; i < _coinsPerLine; i++)
            {
                float t = _coinsPerLine > 1 ? i / (float)(_coinsPerLine - 1) : 0f;
                float x = baseX + dodge + Mathf.Sin(t * Mathf.PI) * curveAmount * 20f;
                float z = zPosition + t * _coinLineLength;
                if (Blocked(x, z)) continue;
                if (!OnSurface(x, z, _coinHeight, out Vector3 spawnPos)) continue;

                GameObject coin = Instantiate(_coinPrefab, spawnPos, Quaternion.identity);
                _spawnedPowerups.Add(coin);
            }
        }

        /// <summary>
        /// The first sideways step (Dodges) that keeps every coin of a line clear (Blocked);
        /// 0 when none does.
        /// </summary>
        private float CoinLineDodge(float baseX, float curveAmount, float zPosition)
        {
            for (int d = 0; d < Dodges.Length; d++)
            {
                bool clear = true;
                for (int i = 0; i < _coinsPerLine && clear; i++)
                {
                    float t = _coinsPerLine > 1 ? i / (float)(_coinsPerLine - 1) : 0f;
                    float x = baseX + Dodges[d] + Mathf.Sin(t * Mathf.PI) * curveAmount * 20f;
                    clear = !Blocked(x, zPosition + t * _coinLineLength);
                }
                if (clear) return Dodges[d];
            }
            return 0f;
        }

        /// <summary>
        /// Move x sideways by the first step (Dodges) that puts (x, z) clear (Blocked). False
        /// when none does.
        /// </summary>
        private bool TryDodge(ref float x, float z)
        {
            for (int d = 0; d < Dodges.Length; d++)
            {
                float candidate = x + Dodges[d];
                if (!Blocked(candidate, z))
                {
                    x = candidate;
                    return true;
                }
            }
            return false;
        }

        /// <summary>
        /// True where no pickup may go: over a crevasse or within GlacierLayout.KeepOut of one,
        /// inside a cabin's or a lodge's solid parts (StructureLayout.Blocks), or within
        /// SolidClearance of a tree or a rock.
        /// </summary>
        private bool Blocked(float x, float z)
        {
            return NearCrevasse(x, z) || InBuilding(x, z) || NearSolid(x, z);
        }

        /// <summary>False for stretches of slope no crevasse can come near (all of it above the glacier).</summary>
        private static bool MayNearCrevasse(double minZ, double maxZ)
        {
            return maxZ >= GlacierLayout.StartZ + GlacierLayout.SchrundInset - GlacierLayout.KeepOut;
        }

        /// <summary>True over a crevasse or within GlacierLayout.KeepOut of one.</summary>
        private bool NearCrevasse(float x, float z)
        {
            double courseZ = CourseOrigin.CourseZ(z);
            if (!MayNearCrevasse(courseZ, courseZ)) return false;

            TerrainGenerator terrain = FindTerrain();
            if (terrain == null) return false;
            return GlacierLayout.NearCrevasse(terrain.Seed, terrain.Features, x, courseZ, GlacierLayout.KeepOut);
        }

        /// <summary>True inside a cabin's walls, a lodge's footprint, the town's shops, parked cars, lanes and terraces, what the course's sections build, on a crag, in the way through one, at an A-frame cabin, along a long rail, at a snow belt's cabin, on a jump gap's ramp, or by a trunk of the ice river's wood, which may not be there to touch yet.</summary>
        private bool InBuilding(float x, float z)
        {
            TerrainGenerator terrain = FindTerrain();
            if (terrain == null) return false;
            double courseZ = CourseOrigin.CourseZ(z);
            return StructureLayout.Blocks(terrain.Seed, terrain.Features, x, courseZ)
                || TownLayout.Blocks(terrain.Seed, terrain.Features, x, courseZ)
                || SectionLayouts.Blocks(terrain.Seed, terrain.Features, x, courseZ)
                || CragLayout.IsReserved(terrain.Seed, terrain.Features, x, courseZ)
                || BigRideLayout.Blocks(terrain.Seed, terrain.Features, x, courseZ, 2.0)
                || AFrameLayout.IsReserved(terrain.Seed, terrain.Features, x, courseZ)
                || RailLineLayout.IsReserved(terrain.Seed, terrain.Features, x, courseZ)
                || SnowBeltLayout.Blocks(terrain.Seed, terrain.Features, x, courseZ, 2.0)
                || JumpGapLips.Blocks(terrain.Seed, terrain.Features, x, courseZ, 1.5)
                || SummitLayout.Blocks(terrain.Seed, terrain.Features, x, courseZ, 2.0)
                || IceRiverWood.NearTrunk(terrain.Seed, terrain.Features, x, courseZ, 2.0);
        }

        /// <summary>
        /// True when a collider tagged Tree or Rock (on it or on its parent, as CrashHandler tells
        /// an obstacle), or a solid fence, is within SolidClearance of the point SolidProbeHeight above the snow.
        /// Triggers (coins, targets) are passed over.
        /// </summary>
        private bool NearSolid(float x, float z)
        {
            if (_player == null) return false;

            Vector3 probe = new Vector3(x, 0f, z);
            probe.y = GroundHeightAt(probe) + SolidProbeHeight;
            int count = Physics.OverlapSphereNonAlloc(probe, SolidClearance, _solidHits, SolidMask, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                Collider hit = _solidHits[i];
                if (hit != null && IsSolid(hit.transform)) return true;
            }
            return false;
        }

        private static bool IsSolid(Transform t)
        {
            if (t.CompareTag("Tree") || t.CompareTag("Rock")) return true;
            if (t.GetComponentInParent<BounceFence>() != null) return true;     // a fence, or a rail's side

            // Colliders are sometimes on a child of the tagged prefab root
            Transform parent = t.parent;
            return parent != null && (parent.CompareTag("Tree") || parent.CompareTag("Rock"));
        }

        /// <summary>The rider's terrain (as their CrevasseWatcher knows it), looked for once.</summary>
        private TerrainGenerator FindTerrain()
        {
            if (_terrain == null && !_terrainSought)
            {
                _terrainSought = true;
                CrevasseWatcher watcher = _player != null ? _player.GetComponent<CrevasseWatcher>() : null;
                _terrain = watcher != null ? watcher.Terrain : null;
                if (_terrain == null) _terrain = FindAnyObjectByType<TerrainGenerator>();
            }
            return _terrain;
        }

        /// <summary>
        /// (x, z) lift metres over the snow as drawn and collided with, moguls included: the Ground layer's
        /// colliders, triggers and roofs passed over. False where nothing is there (the chunk not built yet).
        /// </summary>
        public bool OnSurface(float x, float z, float lift, out Vector3 at)
        {
            at = new Vector3(x, 0f, z);

            // What the ice river's layout lays lies on its bed: from above the ray would meet the ice
            TerrainGenerator terrain = FindTerrain();
            if (RideLevels.TryIce(terrain, x, z, out _))
            {
                if (!terrain.TryGetSurfaceHeight(x, z, out float bed)) return false;
                at.y = bed + lift;
                return true;
            }

            // The generated mountain spans hundreds of metres vertically, so cast from far above
            float fromY = _player != null ? _player.position.y : 0f;
            Vector3 origin = new Vector3(x, fromY + 300f, z);
            if (!RoofDeck.TryGround(origin, 900f, GroundMask, out RaycastHit hit))
                return false;

            at = hit.point + Vector3.up * lift;
            return true;
        }

        /// <summary>
        /// Terrain height at an XZ position. The generated mountain spans hundreds of
        /// metres vertically, so cast from far above. Falls back to the player's height.
        /// </summary>
        private float GroundHeightAt(Vector3 position)
        {
            Vector3 origin = new Vector3(position.x, _player.position.y + 300f, position.z);
            if (RoofDeck.TryGround(origin, 900f, GroundMask, out RaycastHit hit))
            {
                return hit.point.y;
            }
            return _player.position.y;
        }

        private static int GroundMask
        {
            get
            {
                int mask = LayerMask.GetMask("Ground");
                return mask != 0 ? mask : ~0;
            }
        }

        private void CleanupDistantPowerups()
        {
            if (_player == null) return;

            float cleanupDistance = 100f; // Behind player

            for (int i = _spawnedPowerups.Count - 1; i >= 0; i--)
            {
                GameObject powerup = _spawnedPowerups[i];

                if (powerup == null)
                {
                    _spawnedPowerups.RemoveAt(i);
                    continue;
                }

                // Remove if too far behind player
                if (powerup.transform.position.z < _player.position.z - cleanupDistance)
                {
                    Destroy(powerup);
                    _spawnedPowerups.RemoveAt(i);
                }
            }
        }

        private void Reset()
        {
            // Clear all spawned powerups
            foreach (var powerup in _spawnedPowerups)
            {
                if (powerup != null)
                {
                    Destroy(powerup);
                }
            }
            _spawnedPowerups.Clear();

            _lastPowerupDistance = 0f;
            _lastCoinSpawnZ = 0.0;
            // Re-seed random on run reset for deterministic replay
            _seededRandom = new System.Random(42);

            // A terrain that was missing is looked for again
            if (_terrain == null) _terrainSought = false;
        }

        // The way behind a kept run has had its power-ups: the next is as far off as after any other
        private void HandleRunContinued(KeptRun run)
        {
            _lastPowerupDistance = GameManager.Instance.CurrentRun.Distance;
        }

        public void SetPlayerReference(Transform player)
        {
            _player = player;
            if (_terrain == null) _terrainSought = false;
        }
    }
}
