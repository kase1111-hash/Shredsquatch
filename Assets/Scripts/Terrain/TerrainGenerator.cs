using UnityEngine;
using System.Collections.Generic;
using Shredsquatch.Art;
using Shredsquatch.Core;
using Shredsquatch.Procedural;

namespace Shredsquatch.Terrain
{
    /// <summary>
    /// Builds the mountain chunk by chunk around the rider. The features that dress a chunk live
    /// in partial files beside this one: TerrainGenerator.Props.cs (snowmen, signs, trees with
    /// lights, balloons), TerrainGenerator.Runs.cs (ski runs, tree runs, cliff jumps) and
    /// TerrainGenerator.Glacier.cs (ice and crevasses). None of them draws from the shared seeded
    /// stream: each uses TerrainFeatures.Hash/U01 so the trees and rocks stay where they were.
    /// </summary>
    public partial class TerrainGenerator : MonoBehaviour, IRecoverable
    {
        [Header("Chunk Settings")]
        [SerializeField] private float _chunkSize = 256f;
        [SerializeField] private int _chunkResolution = 129;
        [SerializeField] private float _loadDistance = 2000f;
        [SerializeField] private float _unloadDistance = 2500f;

        [Header("Height Settings")]
        [SerializeField] private float _heightMultiplier = 100f;
        [SerializeField] private AnimationCurve _heightCurve;

        [Header("Noise Settings")]
        [SerializeField] private int _seed = 42;
        [SerializeField] private float _noiseScale = 100f;
        [SerializeField] private int _octaves = 4;
        [SerializeField] private float _persistence = 0.5f;
        [SerializeField] private float _lacunarity = 2f;
        [Tooltip("No longer read: CourseMap sets the grade (its bunny slope is 0.15)")]
        [SerializeField] private float _slopeBias = 0.15f;

        [Header("Prefabs")]
        [SerializeField] private GameObject _chunkPrefab;
        [SerializeField] private Material _terrainMaterial;
        [Tooltip("The snow with its pattern (Shredsquatch/Snow Ground). Empty, or a shader the device cannot run: plain snow")]
        [SerializeField] private Material _snowGroundMaterial;

        [Header("Obstacle Prefabs")]
        [SerializeField] private GameObject[] _treePrefabs;
        [SerializeField] private GameObject[] _rockPrefabs;
        [SerializeField] private GameObject[] _rampPrefabs;
        [SerializeField] private GameObject[] _railPrefabs;
        [SerializeField] private GameObject _coinPrefab;

        [Header("Terrain Features")]
        [SerializeField] private TerrainFeatureSettings _features = new TerrainFeatureSettings();
        [Tooltip("Also spawn the registry ramp prefabs. Off: they are broken (Medium blocks, Large gives no bonus, Cliff is a Rock crash wall) and park kickers replace them.")]
        [SerializeField] private bool _spawnLegacyRamps = false;
        [Tooltip("Scatter drifts, grass, pebbles and twigs over the snow. They are only looked at, never hit.")]
        [SerializeField] private bool _groundDetail = true;

        [Header("References")]
        [SerializeField] private Transform _player;

        // Chunk management
        private Dictionary<Vector2Int, TerrainChunk> _chunks = new Dictionary<Vector2Int, TerrainChunk>();
        private Queue<Vector2Int> _chunksToGenerate = new Queue<Vector2Int>();
        private HashSet<Vector2Int> _queuedChunks = new HashSet<Vector2Int>(); // For O(1) lookup
        private readonly List<Vector2Int> _chunksToRemove = new List<Vector2Int>();

        // Seeded random for deterministic generation
        private System.Random _seededRandom;

        // Park features of the chunk being generated (chunk-local) and their shared materials
        private readonly List<ParkReservation> _reservations = new List<ParkReservation>();
        private ParkMaterials _parkMaterials;

        // The snow the chunk's park lines are ridden along, gaps between pieces and run-outs
        // included (chunk-local). Only the forest and the ground items keep off it (OnParkLine):
        // everything else reads _reservations alone, so it stays where it was.
        private readonly List<ParkReservation> _parkLines = new List<ParkReservation>();

        // The course's coin trails of the chunk being generated (TerrainFeatures.CoinTrailsInRect), reused
        private readonly List<TerrainFeatures.TrailCoin> _trailCoins = new List<TerrainFeatures.TrailCoin>();
        private bool _coinTrailsFailed;

        // TODO: Implement object pooling for terrain obstacles (trees, rocks, ramps, coins, rails) — currently uses Instantiate/Destroy
        private Transform _chunkContainer;
        private bool _initialized;

        private float VertexSpacing => _chunkSize / Mathf.Max(1, _chunkResolution - 1);

        private void Start()
        {
            EnsureInitialized();
            RideLevels.Meet(this);

            // Register with error recovery system
            if (ErrorRecoveryManager.Instance != null)
            {
                ErrorRecoveryManager.Instance.RegisterRecoverable(this);
            }

            // Initial chunk generation around player
            SafeExecution.Try(UpdateChunks, "TerrainGenerator.InitialUpdate");
        }

        /// <summary>
        /// Set up the container, material and seeded random. Safe to call more than once;
        /// GenerateInitialChunks may run from SceneInitializer before this component's Start.
        /// </summary>
        private void EnsureInitialized()
        {
            if (_initialized) return;
            _initialized = true;

            _chunkContainer = new GameObject("TerrainChunks").transform;
            CourseOrigin.Shifted += HandleShifted;

            // Create default snow material if none assigned
            if (_terrainMaterial == null)
            {
                Shader shader = Shader.Find("Universal Render Pipeline/Lit");
                if (shader == null) shader = Shader.Find("Standard");
                _terrainMaterial = new Material(shader);
                _terrainMaterial.color = new Color(0.95f, 0.97f, 1f);
            }

            // Use daily seed for leaderboards, or custom seed
            if (_seed == 0)
            {
                _seed = System.DateTime.Now.DayOfYear + System.DateTime.Now.Year * 1000;
            }

            // Initialize seeded random for deterministic procedural generation
            _seededRandom = new System.Random(_seed);

            if (Mathf.Abs(_slopeBias - (float)CourseMap.BunnyGrade) > 1e-4f)
            {
                Debug.LogWarning("[TerrainGenerator] _slopeBias is no longer read: CourseMap sets the grade");
            }

            SnowWriting_Begin();
        }

        private void OnDestroy()
        {
            CourseOrigin.Shifted -= HandleShifted;
            SnowWriting_End();

            if (ErrorRecoveryManager.Instance != null)
            {
                ErrorRecoveryManager.Instance.UnregisterRecoverable(this);
            }

            if (_chunkContainer != null)
            {
                Destroy(_chunkContainer.gameObject);
            }

            if (_parkMaterials != null)
            {
                DestroyMaterial(_parkMaterials.Kicker);
                DestroyMaterial(_parkMaterials.Marker);
                _parkMaterials = null;
            }

            TintRelease();
            SnowRelease();
        }

        private static void DestroyMaterial(Material material)
        {
            if (material != null)
            {
                Destroy(material);
            }
        }

        private void Update()
        {
            // The closing film rides it too, with the player's rider going along unseen
            GameState? state = GameManager.Instance?.CurrentState;
            if (state == GameState.Playing || state == GameState.Film)
            {
                UpdateChunks();
                Fences_Continue();

                // A frame that built a chunk has paid enough; its edge trees and the course
                // dressing's leftover work wait for the next
                if (!ProcessChunkQueue())
                {
                    PlantEdgeTrees(EdgeTreesPerFrame);
                    ContinueCourseDressing();
                    RockFaces_Continue();
                    Ws0_ContinueTown();
                    Sections_Continue();
                    RailLines_Continue();
                    BigRides_Continue();
                    SnowTunnels_Continue();
                    GreatRocks_Continue();
                    Crags_Continue();
                    AFrames_Continue();
                    Belts_Continue();
                    JumpGaps_Continue();
                    MountainTerms_Continue();
                    SnowWriting_Continue();
                }
            }
        }

        /// <summary>Everything within reach of the rider is made (as of the last Update).</summary>
        public bool IsSettled => _chunksToGenerate.Count == 0;

        private void UpdateChunks()
        {
            if (_player == null) return;

            Vector2Int playerChunk = GetChunkCoord(_player.position);
            float loadRadius = LoadRadius;

            // Calculate visible range in chunks
            int chunkRange = Mathf.CeilToInt(loadRadius / _chunkSize);

            // Find chunks to load. Loading uses the same (horizontal, circular) distance test as
            // unloading, with UnloadRadius > LoadRadius. Loading a square while unloading a circle
            // made the corner chunks load and unload every frame, regenerating meshes nonstop.
            for (int x = -chunkRange; x <= chunkRange; x++)
            {
                for (int z = -chunkRange; z <= chunkRange; z++)
                {
                    Vector2Int coord = new Vector2Int(playerChunk.x + x, playerChunk.y + z);

                    // Only generate chunks ahead and around (not too far behind)
                    if (z < -2) continue; // Don't generate far behind player

                    if (HorizontalDistanceToChunk(coord) > loadRadius) continue;

                    if (!_chunks.ContainsKey(coord))
                    {
                        QueueChunk(coord);
                    }
                }
            }

            // Unload far chunks
            float unloadRadius = UnloadRadius;
            _chunksToRemove.Clear();
            foreach (var kvp in _chunks)
            {
                if (HorizontalDistanceToChunk(kvp.Key) > unloadRadius)
                {
                    _chunksToRemove.Add(kvp.Key);
                }
            }

            foreach (var coord in _chunksToRemove)
            {
                UnloadChunk(coord);
            }
        }

        // Always reach past the chunk under the rider, whatever the inspector says
        private float LoadRadius => Mathf.Max(_loadDistance, _chunkSize);

        // Keep a full chunk of hysteresis so chunks on the boundary don't thrash
        private float UnloadRadius => Mathf.Max(_unloadDistance, LoadRadius + _chunkSize);

        private float HorizontalDistanceToChunk(Vector2Int coord)
        {
            Vector3 center = GetChunkWorldPosition(coord);
            float dx = center.x - _player.position.x;
            float dz = center.z - _player.position.z;
            return Mathf.Sqrt(dx * dx + dz * dz);
        }

        private void QueueChunk(Vector2Int coord)
        {
            // Use HashSet for O(1) lookup instead of O(n) Queue.Contains
            if (_queuedChunks.Add(coord))
            {
                _chunksToGenerate.Enqueue(coord);
            }
        }

        /// <summary>
        /// Build the next queued chunk the rider still needs. True when one was built this frame.
        /// </summary>
        private bool ProcessChunkQueue()
        {
            // One chunk a frame: a forest chunk plants a few dozen trees, and two at once shows
            // as a hitch
            int chunksPerFrame = 1;

            while (_chunksToGenerate.Count > 0 && chunksPerFrame > 0)
            {
                Vector2Int coord = _chunksToGenerate.Dequeue();
                _queuedChunks.Remove(coord); // Keep HashSet in sync

                // The rider may have moved on since this chunk was queued
                if (_player != null && HorizontalDistanceToChunk(coord) > UnloadRadius) continue;

                if (!_chunks.ContainsKey(coord))
                {
                    GenerateChunk(coord);
                    chunksPerFrame--;
                }
            }

            return chunksPerFrame == 0;
        }

        private void GenerateChunk(Vector2Int coord)
        {
            EnsureInitialized();

            // Instantiate chunk
            GameObject chunkObj;
            if (_chunkPrefab != null)
            {
                chunkObj = Instantiate(_chunkPrefab, _chunkContainer);
            }
            else
            {
                chunkObj = new GameObject($"Chunk_{coord.x}_{coord.y}");
                chunkObj.transform.parent = _chunkContainer;
                chunkObj.AddComponent<MeshFilter>();
                chunkObj.AddComponent<MeshRenderer>();
                chunkObj.AddComponent<MeshCollider>();
            }

            TerrainChunk chunk = chunkObj.GetComponent<TerrainChunk>();
            if (chunk == null)
            {
                chunk = chunkObj.AddComponent<TerrainChunk>();
            }

            // The ground's own copy of the snow material (TerrainGenerator.Tint.cs): never the
            // _terrainMaterial itself, which the park pieces, drifts and props are made from
            chunk.Initialize(coord, _chunkSize, ChunkGroundMaterial());

            // Position chunk
            Vector3 worldPos = GetChunkWorldPosition(coord);
            chunkObj.transform.position = worldPos;

            try
            {
                // Generate heightmap with downhill slope bias. NoiseGenerator samples by vertex
                // index, so the offset must advance by (resolution - 1) vertices per chunk for
                // neighbouring chunks to line up seamlessly.
                Vector2 noiseOffset = new Vector2(coord.x, coord.y) * (_chunkResolution - 1);
                float[,] apronMap = GenerateHeightMap(coord, noiseOffset);
                float[,] heightMap = ExtractInterior(apronMap);

                // Height curve is already applied in GenerateHeightMap (before the slope bias). The apron
                // gives border vertices the same normals as the neighbouring chunk's matching vertices.
                // On the glacier the mesh also gets its ice and its crevasse holes.
                // Ground colour per vertex (earth on steep ground, forest floor under the groves) as
                // coordinates into the ground material's palette; null leaves the plain snow
                Vector2[] tint = BuildGroundTint(coord, apronMap);
                GenerateChunkMesh(chunk, coord, heightMap, apronMap, tint);
                SnowTunnels_AddLid(chunk, coord, apronMap);

                // Spawn obstacles based on distance/zone
                SpawnObstacles(chunk, coord, heightMap);

                // Last, while this chunk's park reservations and coin spots are still in place. The
                // forest bands and the ground items (TerrainGenerator.Forest.cs, .GroundItems.cs)
                // come before the run lining, whose finally clears the neighbouring chunks' prop
                // squares.
                if (_groundDetail) AddGroundDetail(chunk, coord);
                AddForest(chunk, coord);
                AddGroundItems(chunk, coord);
                AddPlants(chunk, coord);
                Fog_AddChunk(chunk, coord);
                AddCourseDressing(chunk, coord);
                AddRunLining(chunk, coord);
                AddGlacierDetail(chunk, coord);

                // The town, the lift lines and the slalom courses, each behind its own guard
                Ws0_AddTown(chunk, coord);
                Ws0_AddLifts(chunk, coord);
                Ws0_AddSlalom(chunk, coord);

                // The boulder field, the cliffs, the trick park and the Alpine Lodge
                Sections_Add(chunk, coord);
                RailLines_AddChunk(chunk, coord);
                BigRides_AddChunk(chunk, coord);
                SnowTunnels_AddChunk(chunk, coord);
                GreatRocks_AddChunk(chunk, coord);
                Crags_AddChunk(chunk, coord);
                AFrames_AddChunk(chunk, coord);
                Belts_AddChunk(chunk, coord);
                Summit_AddChunk(chunk, coord);
                JumpGaps_AddChunk(chunk, coord);
                MountainTerms_AddChunk(chunk, coord);
                SnowWriting_AddChunk(chunk, coord);
            }
            catch (System.Exception ex)
            {
                // Kept as far as it got: a chunk left out here would stand about unowned and be built
                // again on the next frame, and the one after
                Debug.LogError($"[TerrainGenerator] Chunk {coord} was not finished: {ex.Message}\n{ex.StackTrace}");
            }
            finally
            {
                // The coin spots were only for this chunk's planting
                ClearCoinSpots();
            }

            _chunks[coord] = chunk;
        }

        // Seams for the course sections' dressing, which TerrainGenerator.Course.cs implements. They
        // are partial methods: while they have no bodies, they and their calls compile to nothing.

        /// <summary>
        /// The course sections' dressing of a chunk: the couloir's rock solids and the tree line's
        /// trees. Runs after the ground items, while this chunk's reservations and coin spots are in place.
        /// </summary>
        partial void AddCourseDressing(TerrainChunk chunk, Vector2Int coord);

        /// <summary>Spreads the dressing's leftover work (trunk capsules, rock colliders) over frames that built no chunk.</summary>
        partial void ContinueCourseDressing();

        /// <summary>Drops whatever the dressing still meant to do for a chunk that is going away (before it is cleared).</summary>
        partial void ForgetCourseDressing(TerrainChunk chunk);

        // The huts and the lift's top at the start, built at once: only the first chunk has them
        partial void Summit_AddChunk(TerrainChunk chunk, Vector2Int coord);

        // What the mountain guide names that belongs to no other system: the moraine's stones, the scree, the cornice
        partial void MountainTerms_AddChunk(TerrainChunk chunk, Vector2Int coord);
        partial void MountainTerms_Continue();
        partial void MountainTerms_ForgetChunk(TerrainChunk chunk);

        // Seams for the town (TerrainGenerator.Town.cs, workstream G) and for the lift lines and
        // slalom courses (workstream H, TerrainGenerator.Lifts.cs / .Slalom.cs if it uses them).
        // Each is called through a guard: the first exception is logged once and that seam is not
        // called again this session, so a fault there never stops the terrain streaming.

        /// <summary>The town's dressing of a chunk: streets, shops, parked cars, benches, ledges, coins. Runs after the glacier detail.</summary>
        partial void Town_AddDressing(TerrainChunk chunk, Vector2Int coord);

        /// <summary>Spreads the town dressing's leftover work over frames that built no chunk.</summary>
        partial void Town_ContinueDressing();

        /// <summary>Drops whatever the town dressing still meant to do for a chunk that is going away (before it is cleared).</summary>
        partial void Town_ForgetDressing(TerrainChunk chunk);

        /// <summary>The lift lines' part of a chunk, if any (LiftDirector builds the lines themselves).</summary>
        partial void Lifts_AddChunk(TerrainChunk chunk, Vector2Int coord);

        /// <summary>Drops the lift lines' part of a chunk that is going away (before it is cleared).</summary>
        partial void Lifts_ForgetChunk(TerrainChunk chunk);

        /// <summary>The slalom courses' part of a chunk, if any (SlalomDirector builds the courses themselves).</summary>
        partial void Slalom_AddChunk(TerrainChunk chunk, Vector2Int coord);

        /// <summary>Drops the slalom courses' part of a chunk that is going away (before it is cleared).</summary>
        partial void Slalom_ForgetChunk(TerrainChunk chunk);

        private bool _ws0TownFailed;
        private bool _ws0LiftsFailed;
        private bool _ws0SlalomFailed;

        private void Ws0_AddTown(TerrainChunk chunk, Vector2Int coord)
        {
            if (_ws0TownFailed) return;
            try { Town_AddDressing(chunk, coord); }
            catch (System.Exception e) { Ws0_SeamFailed(ref _ws0TownFailed, "town", e); }
        }

        private void Ws0_ContinueTown()
        {
            if (_ws0TownFailed) return;
            try { Town_ContinueDressing(); }
            catch (System.Exception e) { Ws0_SeamFailed(ref _ws0TownFailed, "town", e); }
        }

        private void Ws0_ForgetTown(TerrainChunk chunk)
        {
            if (_ws0TownFailed) return;
            try { Town_ForgetDressing(chunk); }
            catch (System.Exception e) { Ws0_SeamFailed(ref _ws0TownFailed, "town", e); }
        }

        private void Ws0_AddLifts(TerrainChunk chunk, Vector2Int coord)
        {
            if (_ws0LiftsFailed) return;
            try { Lifts_AddChunk(chunk, coord); }
            catch (System.Exception e) { Ws0_SeamFailed(ref _ws0LiftsFailed, "lifts", e); }
        }

        private void Ws0_ForgetLifts(TerrainChunk chunk)
        {
            if (_ws0LiftsFailed) return;
            try { Lifts_ForgetChunk(chunk); }
            catch (System.Exception e) { Ws0_SeamFailed(ref _ws0LiftsFailed, "lifts", e); }
        }

        private void Ws0_AddSlalom(TerrainChunk chunk, Vector2Int coord)
        {
            if (_ws0SlalomFailed) return;
            try { Slalom_AddChunk(chunk, coord); }
            catch (System.Exception e) { Ws0_SeamFailed(ref _ws0SlalomFailed, "slalom", e); }
        }

        private void Ws0_ForgetSlalom(TerrainChunk chunk)
        {
            if (_ws0SlalomFailed) return;
            try { Slalom_ForgetChunk(chunk); }
            catch (System.Exception e) { Ws0_SeamFailed(ref _ws0SlalomFailed, "slalom", e); }
        }

        private static void Ws0_SeamFailed(ref bool failed, string seam, System.Exception e)
        {
            failed = true;
            Debug.LogWarning($"[TerrainGenerator] The {seam} seam failed and is off for this session: {e}");
        }

        /// <summary>
        /// Heights for the chunk's vertices plus a one-vertex apron ring from the neighbouring chunks:
        /// map[x + 1, y + 1] is vertex (x, y). Widening the noise map by 2 shifts its centre by exactly
        /// one sample, so the same offset lines the interior up with the chunk's own vertices.
        /// </summary>
        private float[,] GenerateHeightMap(Vector2Int coord, Vector2 offset)
        {
            int size = _chunkResolution + 2;
            float[,] heightMap = NoiseGenerator.GenerateNoiseMap(
                size,
                size,
                _seed,
                _noiseScale,
                _octaves,
                _persistence,
                _lacunarity,
                offset
            );

            // Shape the noise, then subtract the course's drop so the mountain keeps descending
            // toward +Z at the course's grade. Values are in normalized units (multiplied by
            // _heightMultiplier in the chunk), so the drop is divided by the multiplier here.
            double heightScale = _heightMultiplier > 0f ? 1.0 / _heightMultiplier : 0.0;
            bool useCurve = _heightCurve != null && _heightCurve.length > 0;

            // Terrain features (metres) are pure functions of world XZ. Their positions come from
            // integer global vertex indices, so the two chunks sharing an edge evaluate bit-identical
            // coordinates (and heights) there. Same world positions as the mesh vertices.
            bool useFeatures = _features != null && _features.Enabled && _heightMultiplier > 0f;
            int span = Mathf.Max(1, _chunkResolution - 1);
            double spacing = (double)_chunkSize / span;
            double half = _chunkSize * 0.5;
            int baseX = coord.x * span;
            int baseZ = coord.y * span;

            for (int ya = 0; ya < size; ya++)
            {
                // Vertex row y (= ya - 1) sits at chunk-local Z = -chunkSize/2 + y * spacing
                int y = ya - 1;
                double wz = (baseZ + y) * spacing - half;

                // The course's base slope (CourseMap.Drop, the exact integral of its grade), from the vertex's own world z in
                // doubles, so two chunks agree to the bit along their shared edge
                float drop = (float)(CourseMap.Drop(wz) * heightScale);

                for (int xa = 0; xa < size; xa++)
                {
                    int x = xa - 1;
                    float shaped = useCurve ? _heightCurve.Evaluate(heightMap[xa, ya]) : heightMap[xa, ya];
                    if (useFeatures) shaped = CourseMap.SettleNoise(_features, shaped, (baseX + x) * spacing - half, wz);
                    float feature = useFeatures
                        ? (float)(TerrainFeatures.HeightOffset(_seed, _features, (baseX + x) * spacing - half, wz) / _heightMultiplier)
                        : 0f;
                    heightMap[xa, ya] = shaped - drop + feature;
                }
            }

            return heightMap;
        }

        private float[,] ExtractInterior(float[,] apronMap)
        {
            float[,] interior = new float[_chunkResolution, _chunkResolution];
            for (int y = 0; y < _chunkResolution; y++)
            {
                for (int x = 0; x < _chunkResolution; x++)
                {
                    interior[x, y] = apronMap[x + 1, y + 1];
                }
            }
            return interior;
        }

        private void SpawnObstacles(TerrainChunk chunk, Vector2Int coord, float[,] heightMap)
        {
            _reservations.Clear();
            _parkLines.Clear();

            float distance = coord.y * _chunkSize / 1000f; // Approximate km

            // Determine zone
            TerrainZone zone = GetZone(distance);

            // Park features first, so the scattered obstacles below can keep clear of them
            SpawnParkFeatures(chunk, zone);

            // Snowmen, signs, decorated trees and balloons: they reserve their spots the same way
            SpawnChunkProps(chunk, coord, zone);

            // Tree density based on zone
            float treeDensity = GetTreeDensity(zone);
            SpawnTrees(chunk, heightMap, treeDensity, zone);

            // Rocks
            float rockDensity = GetRockDensity(zone);
            SpawnRocks(chunk, heightMap, rockDensity);

            // Ramps (less frequent)
            SpawnRamps(chunk, heightMap, zone);

            // Coin lines along downhill paths
            SpawnCoins(chunk, heightMap, zone);

            // Rails (sparse, increase with zone)
            SpawnRails(chunk, heightMap, zone);

            // Tree-run edges and cliff faces, after everything that draws from the seeded stream
            SpawnRunFeatures(chunk, coord, zone);

            // The course's coin trails down the couloir's gullies and the tree line's tunnels (hashes only)
            SpawnCoinTrails(chunk, coord);
        }

        /// <summary>
        /// The coins of the course's trails that stand in this chunk (TerrainFeatures.CoinTrailsInRect):
        /// down the middle of the couloir's gully floors, along the tree line's tunnels and across the frozen
        /// lake, the light show and the resort, CoinLift over the snow as drawn, each kept off reserved ground (all but those
        /// a section's own layout laid) and out of the jump gaps' ramps (TerrainFeatures.KeepsTrailOff), and noted as a coin spot. Hash placed,
        /// after every draw from the seeded stream, so nothing else moves.
        /// </summary>
        private void SpawnCoinTrails(TerrainChunk chunk, Vector2Int coord)
        {
            if (_coinPrefab == null || _coinTrailsFailed) return;

            double originX = coord.x * (double)_chunkSize;
            double originZ = coord.y * (double)_chunkSize;
            double half = _chunkSize * 0.5;
            if (originZ + half <= CourseMap.HighCountryZ) return;

            try
            {
                _trailCoins.Clear();
                TerrainFeatures.CoinTrailsInRect(_seed, originX - half, originZ - half, originX + half, originZ + half, _trailCoins);
                for (int i = 0; i < _trailCoins.Count; i++)
                {
                    float x = (float)(_trailCoins[i].X - originX);
                    float z = (float)(_trailCoins[i].Z - originZ);
                    if (TerrainFeatures.LaysOwnCoins(CourseMap.SectionAt(_trailCoins[i].Z)) ? !LakeLayout.On(_features) : OnParkFeature(x, z)) continue;
                    if (TerrainFeatures.KeepsTrailOff(_seed, _features, _trailCoins[i].X, _trailCoins[i].Z)) continue;

                    var localPos = new Vector3(x, chunk.SampleSurfaceHeight(x, z) + Constants.Powerup.CoinLift, z);
                    chunk.SpawnObject(_coinPrefab, localPos, Quaternion.identity, Vector3.one);
                    ReserveCoin(chunk, localPos);
                }
            }
            catch (System.Exception ex)
            {
                // The chunk is whole without them: say so once and stop trying
                _coinTrailsFailed = true;
                Debug.LogWarning("[TerrainGenerator] Coin trails switched off: " + ex.Message);
            }
            finally
            {
                _trailCoins.Clear();
            }
        }

        /// <summary>
        /// The small things on the snow (GroundScatter), as one object owned by the chunk. They
        /// keep off park features and landings like everything else that is scattered.
        /// </summary>
        private void AddGroundDetail(TerrainChunk chunk, Vector2Int coord)
        {
            try
            {
                // On the snow as drawn (the planar triangles), so nothing floats over a mogul's crest
                ArtModel model = GroundScatter.Build(_seed, coord.x, coord.y, _chunkSize,
                    chunk.SampleSurfaceHeight, (x, z) => IsScatterBlocked(chunk, x, z));

                // Nothing in the scatter is tall enough for a shadow that reads: they only shimmer
                GroundDetail detail = GroundDetail.Build(model, SnowMaterial, PlainMaterial, chunk.gameObject.layer,
                    GroundDetail.DefaultShowDistance, castShadows: false);
                model.Release();
                if (detail != null) chunk.AdoptObject(detail.gameObject, Vector3.zero, Quaternion.identity);
            }
            catch (System.Exception ex)
            {
                // The slope is complete without it: say so once and stop trying
                _groundDetail = false;
                Debug.LogWarning("[TerrainGenerator] Ground detail switched off: " + ex.Message);
            }
        }

        private void SpawnParkFeatures(TerrainChunk chunk, TerrainZone zone)
        {
            if (_features == null || !_features.Enabled) return;

            // Plain try/catch rather than SafeExecution: repeated SafeExecution errors trip
            // ErrorRecoveryManager into AttemptRecovery, which rebuilds every chunk.
            try
            {
                ParkFeatureBuilder.SpawnChunkFeatures(chunk, _seed, _features, (int)zone, GetParkMaterials(), _reservations, _parkLines);
            }
            catch (System.Exception e)
            {
                // Said without LogException, which counts towards a recovery. The slope goes on without them.
                Debug.LogError($"[TerrainGenerator] Park features left out of chunk {chunk.ChunkCoord}: {e.Message}\n{e.StackTrace}");
            }
        }

        /// <summary>
        /// True where scattered obstacles must not spawn: this chunk's park features (bodies and
        /// landings) and the terrain features' reserved areas (chute floors, drop run-ups and landings).
        /// </summary>
        private bool IsReserved(TerrainChunk chunk, float localX, float localZ)
        {
            return OnParkFeature(localX, localZ) || _features != null && TerrainFeatures.IsReserved(
                _seed,
                _features,
                chunk.ChunkCoord.x * (double)_chunkSize + localX,
                chunk.ChunkCoord.y * (double)_chunkSize + localZ);
        }

        // One of this chunk's park features, or its landing (chunk-local)
        private bool OnParkFeature(float localX, float localZ)
        {
            for (int i = 0; i < _reservations.Count; i++)
            {
                if (_reservations[i].Contains(localX, localZ)) return true;
            }
            return false;
        }

        /// <summary>
        /// True on the snow one of this chunk's park lines is ridden along (chunk-local): between
        /// its pieces, where their reservations leave gaps, and past its last. The forest and the
        /// ground items keep off it.
        /// </summary>
        private bool OnParkLine(float localX, float localZ)
        {
            for (int i = 0; i < _parkLines.Count; i++)
            {
                if (_parkLines[i].Contains(localX, localZ)) return true;
            }
            return false;
        }

        /// <summary>True where the ground scatter must not go: reserved ground, groomed runs and ice.</summary>
        private bool IsScatterBlocked(TerrainChunk chunk, float localX, float localZ)
        {
            if (IsReserved(chunk, localX, localZ)) return true;

            double wx = chunk.ChunkCoord.x * (double)_chunkSize + localX;
            double wz = chunk.ChunkCoord.y * (double)_chunkSize + localZ;
            return RunBlocksScatter(wx, wz) || GlacierBlocksScatter(wx, wz);
        }

        /// <summary>
        /// True where the scattered trees and rocks must not stand: runs, the glacier's ice, and the
        /// course sections that dress themselves (SectionClearsScatter).
        /// </summary>
        private bool IsTreeCleared(double wx, double wz)
        {
            return RunClearsTrees(wx, wz) || GlacierClearsTrees(wx, wz) || SectionClearsScatter(wz);
        }

        // Most sections past the first town are dressed by the course (no scattered trees, rocks, ramps or rails)
        private static bool SectionClearsScatter(double worldZ)
        {
            return CourseMap.HasFlagAt(worldZ, SectionFlags.NoScatter);
        }

        // The seeded coin lines would cross the town's streets, the couloir's walls and the tree line's trunks: such sections have their own trails
        private static bool SectionKeepsCoinsOff(double worldZ)
        {
            return CourseMap.HasFlagAt(worldZ, SectionFlags.NoCoins);
        }

        /// <summary>The park materials (tinted copies of the terrain material), created on first use; for the town, lifts and kickers built outside this class.</summary>
        public ParkMaterials ParkMaterials => GetParkMaterials();

        /// <summary>Park materials are tinted copies of the terrain material, created once.</summary>
        private ParkMaterials GetParkMaterials()
        {
            if (_parkMaterials == null)
            {
                _parkMaterials = new ParkMaterials
                {
                    Kicker = MakeParkMaterial(0.80f, 0.88f, 0.97f),
                    Marker = MakeParkMaterial(1f, 0.35f, 0.05f)
                };
            }
            return _parkMaterials;
        }

        private Material MakeParkMaterial(float r, float g, float b)
        {
            return PlainMaterial != null ? new Material(PlainMaterial) { color = new Color(r, g, b) } : null;
        }

        // Helper methods for seeded random
        private float SeededRandomRange(float min, float max)
        {
            return (float)(_seededRandom.NextDouble() * (max - min) + min);
        }

        private int SeededRandomRange(int min, int maxExclusive)
        {
            return _seededRandom.Next(min, maxExclusive);
        }

        // How thickly the slope is planted where a zone's density is 1, per hectare (100 m x 100 m).
        // Trees are thinned by the grove noise below to roughly half this over a whole chunk.
        private const float TreesPerHectare = 24f;
        private const float RocksPerHectare = 2.5f;

        // Trees stand in groves with open glades between them. A grove is some 60 to 90 m across.
        private const float GroveScale = 1f / 75f;
        private const float GroveEdgeLow = 0.40f;       // below this: glade, only stragglers
        private const float GroveEdgeHigh = 0.60f;      // above this: every tree stands
        private const float GladeStragglers = 0.08f;    // share of trees that stand in a glade anyway

        private float ChunkHectares => _chunkSize * _chunkSize / 10000f;

        /// <summary>
        /// Share (0-1) of the trees that stand at a world position. The noise is read in world
        /// space so a grove runs on across chunk edges, and the seed only shifts it by a small
        /// amount: Perlin noise loses its detail when it is sampled millions of units out.
        /// </summary>
        private float GroveCover(float worldX, float worldZ)
        {
            float shift = Mathf.Abs(_seed % 4096) * 0.731f;
            float grove = Mathf.PerlinNoise(worldX * GroveScale + shift, worldZ * GroveScale + shift * 1.618f);
            float t = Mathf.Clamp01((grove - GroveEdgeLow) / (GroveEdgeHigh - GroveEdgeLow));
            return Mathf.Max(GladeStragglers, t * t * (3f - 2f * t));
        }

        /// <summary>
        /// The trees scattered over the chunk's groves. Which kind each one is (evergreen, birch or
        /// dead) follows the zone's mix (TreeMix) from the one draw that used to pick a prefab, so
        /// the seeded stream moves on exactly as it always has: as many draws, in the same order.
        /// </summary>
        private void SpawnTrees(TerrainChunk chunk, float[,] heightMap, float density, TerrainZone zone)
        {
            if (_treePrefabs == null || _treePrefabs.Length == 0) return;

            ForestSortTreePrefabs();
            int treeCount = Mathf.RoundToInt(density * TreesPerHectare * ChunkHectares);
            float half = _chunkSize / 2;
            float originX = chunk.ChunkCoord.x * _chunkSize;
            float originZ = chunk.ChunkCoord.y * _chunkSize;

            for (int i = 0; i < treeCount; i++)
            {
                float x = SeededRandomRange(0f, _chunkSize);
                float z = SeededRandomRange(0f, _chunkSize);

                // Sample height at this position
                float height = chunk.SampleHeight(x - half, z - half);

                Vector3 localPos = new Vector3(x - half, height, z - half);
                Quaternion rotation = Quaternion.Euler(0, SeededRandomRange(0, 360), 0);
                float scale = SeededRandomRange(0.8f, 1.5f);

                // One draw for the kind of tree, where a draw once picked the prefab (both take one
                // sample of the stream); which of the kind's prefabs comes from a hash instead
                float mix = SeededRandomRange(0f, 1f);
                float stands = SeededRandomRange(0f, 1f);

                // Skip only after the last draw so the seeded stream stays unchanged
                if (stands > GroveCover(originX + localPos.x, originZ + localPos.z)) continue;
                if (IsReserved(chunk, localPos.x, localPos.z)) continue;
                if (IsTreeCleared(originX + (double)localPos.x, originZ + (double)localPos.z)) continue;

                GameObject prefab = ForestPickTree(mix, (int)zone, chunk.ChunkCoord, i);
                if (prefab == null) continue;

                chunk.SpawnObject(prefab, localPos, rotation, Vector3.one * scale);
            }
        }

        private void SpawnRocks(TerrainChunk chunk, float[,] heightMap, float density)
        {
            if (_rockPrefabs == null || _rockPrefabs.Length == 0) return;

            int rockCount = Mathf.RoundToInt(density * RocksPerHectare * ChunkHectares);

            for (int i = 0; i < rockCount; i++)
            {
                float x = SeededRandomRange(0f, _chunkSize);
                float z = SeededRandomRange(0f, _chunkSize);

                float height = chunk.SampleHeight(x - _chunkSize / 2, z - _chunkSize / 2);

                Vector3 localPos = new Vector3(x - _chunkSize / 2, height, z - _chunkSize / 2);
                Quaternion rotation = Quaternion.Euler(
                    SeededRandomRange(-10, 10),
                    SeededRandomRange(0, 360),
                    SeededRandomRange(-10, 10)
                );
                float scale = SeededRandomRange(0.5f, 2f);

                GameObject prefab = _rockPrefabs[SeededRandomRange(0, _rockPrefabs.Length)];
                if (IsReserved(chunk, localPos.x, localPos.z)) continue;
                if (IsTreeCleared(chunk.ChunkCoord.x * (double)_chunkSize + localPos.x,
                    chunk.ChunkCoord.y * (double)_chunkSize + localPos.z)) continue;

                chunk.SpawnObject(prefab, localPos, rotation, Vector3.one * scale);
            }
        }

        private void SpawnRamps(TerrainChunk chunk, float[,] heightMap, TerrainZone zone)
        {
            if (_rampPrefabs == null || _rampPrefabs.Length == 0) return;

            // Ramps are sparse
            int rampCount = zone switch
            {
                TerrainZone.Tutorial => 1,
                TerrainZone.Forest => 2,
                TerrainZone.Extreme => 3,
                _ => 1
            };

            for (int i = 0; i < rampCount; i++)
            {
                if (_seededRandom.NextDouble() > 0.3) continue; // 30% chance per potential ramp

                float x = SeededRandomRange(_chunkSize * 0.2f, _chunkSize * 0.8f);
                float z = SeededRandomRange(_chunkSize * 0.2f, _chunkSize * 0.8f);

                float height = chunk.SampleHeight(x - _chunkSize / 2, z - _chunkSize / 2);

                Vector3 localPos = new Vector3(x - _chunkSize / 2, height, z - _chunkSize / 2);
                // Ramps face downhill (positive Z)
                Quaternion rotation = Quaternion.Euler(0, SeededRandomRange(-20, 20), 0);

                GameObject prefab = _rampPrefabs[SeededRandomRange(0, _rampPrefabs.Length)];

                // Legacy ramps still consume their draws when disabled, keeping later layouts stable
                if (!_spawnLegacyRamps || IsReserved(chunk, localPos.x, localPos.z)) continue;
                if (SectionClearsScatter(chunk.ChunkCoord.y * (double)_chunkSize + localPos.z)) continue;

                chunk.SpawnObject(prefab, localPos, rotation, Vector3.one);
            }
        }

        private void SpawnCoins(TerrainChunk chunk, float[,] heightMap, TerrainZone zone)
        {
            if (_coinPrefab == null) return;

            // Number of coin lines per chunk, increases with zone
            int lineCount = zone switch
            {
                TerrainZone.Tutorial => 2,
                TerrainZone.Forest => 3,
                TerrainZone.Extreme => 2,
                _ => 2
            };

            for (int line = 0; line < lineCount; line++)
            {
                if (_seededRandom.NextDouble() > 0.4) continue; // 40% chance per line

                // Pick a random X lane, coins run downhill (Z)
                float x = SeededRandomRange(_chunkSize * 0.15f, _chunkSize * 0.85f);
                float zStart = SeededRandomRange(0f, _chunkSize * 0.3f);
                int coinCount = SeededRandomRange(5, 10);
                float spacing = SeededRandomRange(8f, 14f);

                for (int i = 0; i < coinCount; i++)
                {
                    float z = zStart + i * spacing;
                    if (z >= _chunkSize) break;

                    // CoinLift over the snow as it is drawn (the moguls included)
                    float height = chunk.SampleSurfaceHeight(x - _chunkSize / 2, z - _chunkSize / 2) + Constants.Powerup.CoinLift;

                    Vector3 localPos = new Vector3(x - _chunkSize / 2, height, z - _chunkSize / 2);
                    if (SectionKeepsCoinsOff(chunk.ChunkCoord.y * (double)_chunkSize + localPos.z)) continue;
                    if (IsReserved(chunk, localPos.x, localPos.z)) continue;

                    chunk.SpawnObject(_coinPrefab, localPos, Quaternion.identity, Vector3.one);
                    ReserveCoin(chunk, localPos);
                }
            }
        }

        // Set when a scattered rail fails to build: the rest of the session places none
        private bool _railBuildFailed;

        /// <summary>
        /// Scattered rails: contact grind lines pitched to the snow with a ride-on ramp
        /// (RailBuilder). The prefab only names the kind. The seeded draws are exactly as they
        /// always were, so everything placed after the rails lands where it did.
        /// </summary>
        private void SpawnRails(TerrainChunk chunk, float[,] heightMap, TerrainZone zone)
        {
            if (_railPrefabs == null || _railPrefabs.Length == 0) return;

            // Rails are sparse, appear after tutorial
            int railCount = zone switch
            {
                TerrainZone.Tutorial => 0,
                TerrainZone.Forest => 2,
                TerrainZone.Extreme => 3,
                _ => 1
            };

            RailBuilder.BeginChunk();
            for (int i = 0; i < railCount; i++)
            {
                if (_seededRandom.NextDouble() > 0.25) continue; // 25% chance per rail

                float x = SeededRandomRange(_chunkSize * 0.2f, _chunkSize * 0.8f);
                float z = SeededRandomRange(_chunkSize * 0.2f, _chunkSize * 0.8f);

                float height = chunk.SampleHeight(x - _chunkSize / 2, z - _chunkSize / 2);
                Vector3 localPos = new Vector3(x - _chunkSize / 2, height, z - _chunkSize / 2);

                // Rails run roughly downhill with slight angle variation
                int yaw = SeededRandomRange(-30, 30);
                GameObject prefab = _railPrefabs[SeededRandomRange(0, _railPrefabs.Length)];

                // Nothing below draws from _seededRandom
                if (_railBuildFailed) continue;
                if (IsReserved(chunk, localPos.x, localPos.z)) continue;
                if (SectionClearsScatter(chunk.ChunkCoord.y * (double)_chunkSize + localPos.z)) continue;

                try
                {
                    RailKind kind = RailArt.KindOf(prefab != null ? prefab.name : null);
                    RailSpec spec = RailArt.Spec(kind);
                    Vector3 dir = Quaternion.Euler(0f, yaw, 0f) * Vector3.forward;
                    Vector3 rampStart = localPos - dir * (spec.Length * 0.5f + spec.EntryRamp);
                    Vector3 lineEnd = localPos + dir * (spec.Length * 0.5f);
                    if (IsReserved(chunk, rampStart.x, rampStart.z) || IsReserved(chunk, lineEnd.x, lineEnd.z)) continue;

                    if (!RailBuilder.TryBuild(chunk, kind, localPos, yaw, RailTemplate(prefab), out ParkReservation reserved)) continue;
                    _reservations.Add(reserved);
                }
                catch (System.Exception e)
                {
                    _railBuildFailed = true;
                    Debug.LogWarning("[TerrainGenerator] Scattered rails failed and are off for this session: " + e.Message);
                }
            }
        }

        /// <summary>The material a rail's art is tinted from: the prefab's own, else the park marker material.</summary>
        private Material RailTemplate(GameObject prefab)
        {
            if (prefab != null)
            {
                MeshRenderer renderer = prefab.GetComponentInChildren<MeshRenderer>();
                if (renderer != null && renderer.sharedMaterial != null) return renderer.sharedMaterial;
            }
            return GetParkMaterials().Marker;
        }

        private void UnloadChunk(Vector2Int coord)
        {
            if (_chunks.TryGetValue(coord, out TerrainChunk chunk))
            {
                ForgetCourseDressing(chunk);
                Ws0_ForgetTown(chunk);
                Ws0_ForgetLifts(chunk);
                Ws0_ForgetSlalom(chunk);
                Sections_Forget(chunk);
                RailLines_ForgetChunk(chunk);
                Fences_ForgetChunk(chunk);
                BigRides_ForgetChunk(chunk);
                SnowTunnels_ForgetChunk(chunk);
                GreatRocks_ForgetChunk(chunk);
                Crags_ForgetChunk(chunk);
                AFrames_ForgetChunk(chunk);
                Belts_ForgetChunk(chunk);
                JumpGaps_ForgetChunk(chunk);
                MountainTerms_ForgetChunk(chunk);
                SnowWriting_ForgetChunk(chunk);
                Fog_ForgetChunk(chunk);
                chunk.Clear();
                Destroy(chunk.gameObject);
                _chunks.Remove(coord);
            }
        }

        // The world moved (CourseOrigin): the chunks go with it, and everything on them as their children
        private void HandleShifted(Vector3 delta)
        {
            if (this == null) return;
            foreach (KeyValuePair<Vector2Int, TerrainChunk> loaded in _chunks)
            {
                if (loaded.Value != null) loaded.Value.transform.position = GetChunkWorldPosition(loaded.Key);
            }
        }

        // The chunk under a world position. Chunk coordinates count along the course, wherever the
        // world has moved to.
        private Vector2Int GetChunkCoord(Vector3 position)
        {
            // Chunks are centred on coord * size, so round (not floor) to find the one underfoot
            return new Vector2Int(
                Mathf.RoundToInt(position.x / _chunkSize),
                (int)System.Math.Round(CourseOrigin.CourseZ(position.z) / _chunkSize)
            );
        }

        // Where a chunk stands in the world. Its vertices keep the course's own heights, so the
        // chunk stands as far above them as the world has been raised.
        private Vector3 GetChunkWorldPosition(Vector2Int coord)
        {
            return new Vector3(
                coord.x * _chunkSize,
                CourseOrigin.WorldY(0.0),
                CourseOrigin.WorldZ(coord.y * (double)_chunkSize)
            );
        }

        // A world z measured from the middle of the chunk at row
        private float ChunkLocalZ(float worldZ, int row)
        {
            return (float)(CourseOrigin.CourseZ(worldZ) - row * (double)_chunkSize);
        }

        private enum TerrainZone
        {
            Tutorial,  // 0-2km
            Forest,    // 2-5km
            Extreme    // 5km+
        }

        private TerrainZone GetZone(float distanceKm)
        {
            if (distanceKm < 2f) return TerrainZone.Tutorial;
            if (distanceKm < 5f) return TerrainZone.Forest;
            return TerrainZone.Extreme;
        }

        private float GetTreeDensity(TerrainZone zone)
        {
            return zone switch
            {
                TerrainZone.Tutorial => 0.3f,
                TerrainZone.Forest => 1.0f,
                TerrainZone.Extreme => 0.6f,
                _ => 0.5f
            };
        }

        private float GetRockDensity(TerrainZone zone)
        {
            return zone switch
            {
                TerrainZone.Tutorial => 0.2f,
                TerrainZone.Forest => 0.5f,
                TerrainZone.Extreme => 1.0f,
                _ => 0.4f
            };
        }

        public void SetSeed(int seed)
        {
            _seed = seed;
            _seededRandom = new System.Random(_seed);
        }

        public void SetPlayerReference(Transform player)
        {
            _player = player;
        }

        /// <summary>The seed every feature layout is hashed from (the daily seed when the inspector says 0).</summary>
        public int Seed
        {
            get
            {
                EnsureInitialized();
                return _seed;
            }
        }

        /// <summary>The terrain feature switches (runs, cliffs, glacier and the rest) this mountain is built with.</summary>
        public TerrainFeatureSettings Features => _features;

        public float ChunkSize => _chunkSize;

        /// <summary>
        /// The snow's own material, for snow that lies on the ground and stays there: drifts, caps, the
        /// ground itself (null before the generator has initialised).
        /// </summary>
        public Material SnowMaterial => SnowCover();

        /// <summary>
        /// The plain white material under it, with no pattern of the ground's: what every painted part is
        /// copied from, and what snow on something that moves wears.
        /// </summary>
        public Material PlainMaterial => _terrainMaterial;

        /// <summary>
        /// Height of the ground at world (x, z), from the chunk that is loaded there. False where no
        /// chunk is loaded yet (height is then 0). Within a few centimetres of the drawn snow on
        /// smooth ground; on the moguls up to 21 cm off (mean 3.9 cm): anything that must stand on
        /// the drawn snow uses TryGetSurfaceHeight.
        /// </summary>
        public bool TryGetGroundHeight(float worldX, float worldZ, out float height)
        {
            Vector2Int coord = GetChunkCoord(new Vector3(worldX, 0f, worldZ));
            if (!_chunks.TryGetValue(coord, out TerrainChunk chunk) || chunk == null)
            {
                height = 0f;
                return false;
            }

            height = CourseOrigin.WorldY(chunk.SampleHeight(worldX - coord.x * _chunkSize, ChunkLocalZ(worldZ, coord.y)));
            return true;
        }

        /// <summary>
        /// Set prefab arrays from PrefabRegistry.
        /// </summary>
        public void SetPrefabsFromRegistry(Configuration.PrefabRegistry registry)
        {
            if (registry == null) return;

            _treePrefabs = registry.GetAllTrees();

            // The registry keeps evergreens, birches and dead trees apart, so the tree mix takes
            // its kinds from there rather than from the prefabs' names
            ForestSetTreeKinds(registry.PineTrees, registry.BirchTrees, registry.DeadTrees);

            _rockPrefabs = registry.GetAllRocks();
            _rampPrefabs = registry.GetAllRamps();
            _railPrefabs = registry.GetAllRails();
            _coinPrefab = registry.CoinPrefab;
        }

        /// <summary>
        /// Generate terrain chunks immediately around the player.
        /// Call after setting the player reference to ensure ground exists before gameplay starts.
        /// </summary>
        public void GenerateInitialChunks()
        {
            if (_player == null) return;

            EnsureInitialized();
            UpdateChunks();

            // Process all queued chunks immediately (not frame-limited)
            while (_chunksToGenerate.Count > 0)
            {
                Vector2Int coord = _chunksToGenerate.Dequeue();
                _queuedChunks.Remove(coord);

                // Left over from where the rider was before being put here
                if (HorizontalDistanceToChunk(coord) > UnloadRadius) continue;

                if (!_chunks.ContainsKey(coord))
                {
                    GenerateChunk(coord);
                }
            }

            // And every chunk's edge trees now, before the rider sets off among them
            PlantEdgeTrees(int.MaxValue);

            Debug.Log($"[TerrainGenerator] Generated {_chunks.Count} initial chunks");
        }

        /// <summary>How many chunks are loaded right now.</summary>
        public int LoadedChunkCount => _chunks.Count;

        /// <summary>
        /// Start the mountain again for a new run: every loaded chunk is thrown away and the
        /// ones around the rider are built fresh, from the start of the seeded stream.
        /// Without this a chunk that was still loaded kept what the last run did to it (its
        /// collected coins stayed gone), and one that had been unloaded came back with its
        /// trees somewhere else, because the stream had moved on.
        /// </summary>
        public void RebuildForNewRun()
        {
            if (_player == null) return;

            EnsureInitialized();

            _chunksToGenerate.Clear();
            _queuedChunks.Clear();

            var loaded = new List<Vector2Int>(_chunks.Keys);
            for (int i = 0; i < loaded.Count; i++)
            {
                UnloadChunk(loaded[i]);
            }
            _chunks.Clear();

            _seededRandom = new System.Random(_seed);

            GenerateInitialChunks();
            _rebuiltFrame = Time.frameCount;
        }

        private int _rebuiltFrame = -1;     // when the whole mountain was last built again

        /// <summary>
        /// IRecoverable implementation - clear bad chunks and reset generation state.
        /// </summary>
        public void AttemptRecovery()
        {
            // The game manager's own recovery goes back to the title, which has just built it all again
            if (_rebuiltFrame == Time.frameCount) return;

            // Clear the generation queue
            _chunksToGenerate.Clear();
            _queuedChunks.Clear();

            // Try to clear all chunks safely
            var chunksToRemove = new List<Vector2Int>(_chunks.Keys);
            foreach (var coord in chunksToRemove)
            {
                SafeExecution.Try(() => UnloadChunk(coord), "RecoveryUnloadChunk");
            }

            // Re-initialize seeded random
            _seededRandom = new System.Random(_seed);

            _chunks.Clear();

            // Rebuild the ground under the player immediately so they aren't left over a void
            if (_player != null)
            {
                SafeExecution.Try(GenerateInitialChunks, "RecoveryRegenerate");
            }

            Debug.Log("[TerrainGenerator] Recovery complete - terrain reset");
        }
    }
}
