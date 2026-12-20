using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using Shredsquatch.Art;
using Shredsquatch.Procedural;

namespace Shredsquatch.Terrain
{
    /// <summary>
    /// The ski runs' and cliffs' share of building a chunk: the trees that line the tree runs, the
    /// rock on the cliff faces, and the fences, strings of lights and marker poles along the
    /// groomed runs. Where they go comes from hashes of the seed and world position, and nothing
    /// here draws from the shared seeded stream. They do keep off this chunk's coins and rails
    /// (NearCoin, ReserveRail), which come from that stream, so they follow wherever this build's
    /// coins and rails fell: a chunk rebuilt mid-run can differ where its coins and rails do.
    /// </summary>
    public partial class TerrainGenerator
    {
        /// <summary>The most tree-run edge trees one chunk plants: each is an Instantiate.</summary>
        private const int MaxEdgeTreesPerChunk = 80;

        /// <summary>
        /// Edge trees planted a frame. A chunk's edge trees go in over the frames after it is
        /// built, so its own frame (already planting its scattered trees) does not pay for them.
        /// </summary>
        private const int EdgeTreesPerFrame = 16;

        /// <summary>Share of the edge trees that are birches, when there are pines and birches to choose from.</summary>
        private const float EdgeBirchShare = 0.15f;

        /// <summary>No edge tree stands this near a coin: the lowest boughs of a big pine reach about this far.</summary>
        private const float CoinKeepOut = 3f;

        // A rail's ground: half the longest rail (the 10 m pipe) and room to get on and off it,
        // along it; room for the rider either side of it
        private const float RailReachAlong = 5f + 4f;
        private const float RailReachAcross = 2.5f;

        private readonly List<TreeRunTree> _edgeTrees = new List<TreeRunTree>();
        private readonly List<GameObject> _edgePines = new List<GameObject>();
        private readonly List<GameObject> _edgeBirches = new List<GameObject>();
        private GameObject[] _edgeTreeSource;

        /// <summary>An edge tree waiting to be planted, and the chunk it was planned for.</summary>
        private struct PendingEdgeTree
        {
            public TerrainChunk Chunk;
            public Vector2Int Coord;
            public GameObject Prefab;
            public Vector3 Position;
            public float Yaw;
            public float Scale;
        }

        private readonly Queue<PendingEdgeTree> _pendingEdgeTrees = new Queue<PendingEdgeTree>();

        // The coins SpawnCoins has put on the chunk being built (chunk-local), so the edge trees,
        // forest bands and ground items keep off them. Cleared at the end of GenerateChunk.
        private readonly List<Vector2> _coinSpots = new List<Vector2>();
        private TerrainChunk _coinSpotsChunk;

        // The neighbouring chunks' prop squares, for the chunk being built
        private NeighbourPropSquares _neighbourProps;
        private TerrainChunk _neighbourPropsChunk;

        // The colliders of the cliff rock being built
        private readonly List<CliffArt.RockCollider> _cliffColliders = new List<CliffArt.RockCollider>();

        // Each part switches itself off (with one warning) if it ever throws: the slope is complete without it
        private bool _treeRunEdgesFailed;
        private bool _cliffFacesFailed;
        private bool _runLiningFailed;

        /// <summary>
        /// The trees that line this chunk's tree runs and the rock faces of its cliff jumps. It runs
        /// after everything that draws from _seededRandom and never draws from it itself. It reads
        /// the coin spots and rail reservations that SpawnCoins and SpawnRails leave behind, so the
        /// edge trees stand clear of them.
        /// </summary>
        private void SpawnRunFeatures(TerrainChunk chunk, Vector2Int coord, TerrainZone zone)
        {
            // The coin spots stay in place for the forest bands and ground items that come after
            // this; GenerateChunk clears them once the chunk is built (ClearCoinSpots)
            if (chunk == null || _features == null || !_features.Enabled) return;

            SpawnTreeRunEdges(chunk, coord);
            AddCliffFaces(chunk, coord);
        }

        /// <summary>
        /// Forgets the coins SpawnCoins put on the chunk just built. NearCoin is valid from
        /// SpawnCoins until GenerateChunk calls this at the end of the chunk's build.
        /// </summary>
        private void ClearCoinSpots()
        {
            _coinSpots.Clear();
            _coinSpotsChunk = null;
        }

        /// <summary>
        /// A row of real trees down each side of every tree-run corridor on this chunk, so the run
        /// is a narrow lane through thick forest. They are the tree prefabs (tagged Tree), so
        /// riding into one crashes like any tree, and the Sasquatch smashes through them. Where
        /// they stand is settled now, clear of reserved ground, the coins and rails already
        /// placed and the props next door; they are planted over the next frames (PlantEdgeTrees).
        /// </summary>
        private void SpawnTreeRunEdges(TerrainChunk chunk, Vector2Int coord)
        {
            if (_treeRunEdgesFailed || !RunLayout.Enabled(_features) || !RefreshEdgeTreePrefabs()) return;

            try
            {
                double originX = coord.x * (double)_chunkSize;
                double originZ = coord.y * (double)_chunkSize;
                double half = _chunkSize * 0.5;

                _edgeTrees.Clear();
                RunLayout.TreeRunEdgeTrees(_seed, _features, originX - half, originZ - half, originX + half, originZ + half, _edgeTrees);

                int planted = 0;
                for (int i = 0; i < _edgeTrees.Count && planted < MaxEdgeTreesPerChunk; i++)
                {
                    TreeRunTree tree = _edgeTrees[i];
                    float x = (float)(tree.X - originX);
                    float z = (float)(tree.Z - originZ);
                    if (IsReserved(chunk, x, z) || NearCoin(chunk, x, z) || NeighbourPropReserved(chunk, x, z)
                        || GlacierClearsTrees(tree.X, tree.Z))
                    {
                        continue;
                    }

                    GameObject prefab = PickEdgeTree(tree.Pick);
                    if (prefab == null) continue;

                    _pendingEdgeTrees.Enqueue(new PendingEdgeTree
                    {
                        Chunk = chunk,
                        Coord = coord,
                        Prefab = prefab,
                        Position = new Vector3(x, chunk.SampleHeight(x, z), z),
                        Yaw = tree.Yaw,
                        Scale = tree.Scale
                    });
                    planted++;
                }
            }
            catch (Exception ex)
            {
                _treeRunEdgesFailed = true;
                Debug.LogWarning("[TerrainGenerator] Tree-run edge trees switched off: " + ex.Message);
            }
            finally
            {
                _edgeTrees.Clear();
            }
        }

        /// <summary>
        /// Plants up to budget of the edge trees waiting. Those of a chunk that has been unloaded
        /// or rebuilt since it was planned are dropped.
        /// </summary>
        private void PlantEdgeTrees(int budget)
        {
            if (_pendingEdgeTrees.Count == 0) return;

            try
            {
                while (budget > 0 && _pendingEdgeTrees.Count > 0)
                {
                    PendingEdgeTree tree = _pendingEdgeTrees.Dequeue();
                    if (tree.Chunk == null || tree.Prefab == null) continue;
                    if (!_chunks.TryGetValue(tree.Coord, out TerrainChunk current) || current != tree.Chunk) continue;

                    tree.Chunk.SpawnObject(tree.Prefab, tree.Position, Quaternion.Euler(0f, tree.Yaw, 0f), Vector3.one * tree.Scale);
                    budget--;
                }
            }
            catch (Exception ex)
            {
                _treeRunEdgesFailed = true;
                _pendingEdgeTrees.Clear();
                Debug.LogWarning("[TerrainGenerator] Tree-run edge trees switched off: " + ex.Message);
            }
        }

        /// <summary>Notes a coin SpawnCoins has put on the chunk, so its edge trees keep off it.</summary>
        private void ReserveCoin(TerrainChunk chunk, Vector3 localPos)
        {
            if (_coinSpotsChunk != chunk)
            {
                _coinSpots.Clear();
                _coinSpotsChunk = chunk;
            }
            _coinSpots.Add(new Vector2(localPos.x, localPos.z));
        }

        private bool NearCoin(TerrainChunk chunk, float localX, float localZ)
        {
            if (_coinSpotsChunk != chunk) return false;

            for (int i = 0; i < _coinSpots.Count; i++)
            {
                float dx = localX - _coinSpots[i].x;
                float dz = localZ - _coinSpots[i].y;
                if (dx * dx + dz * dz < CoinKeepOut * CoinKeepOut) return true;
            }
            return false;
        }

        /// <summary>
        /// Reserves the ground of a rail SpawnRails has placed (chunk-local), so the edge trees
        /// and the fences, lights and ground cover built after it keep off it. Rails stand well
        /// inside their chunk, so this never reaches a neighbour's ground.
        /// </summary>
        private void ReserveRail(Vector3 localPos, Quaternion rotation)
        {
            Vector3 forward = rotation * Vector3.forward;
            var dir = new Vector2(forward.x, forward.z);
            if (dir.sqrMagnitude < 1e-6f) dir = new Vector2(0f, 1f);
            dir.Normalize();

            _reservations.Add(new ParkReservation
            {
                Origin = new Vector2(localPos.x, localPos.z) - dir * RailReachAlong,
                Dir = dir,
                Length = 2f * RailReachAlong,
                HalfWidthStart = RailReachAcross,
                HalfWidthEnd = RailReachAcross
            });
        }

        /// <summary>
        /// True where a prop of a neighbouring chunk keeps its square (chunk-local point). The
        /// chunk's own props are in _reservations; the edge trees and the fence and light spans
        /// reach up to the chunk's edges and over them, onto the neighbours' ground.
        /// </summary>
        private bool NeighbourPropReserved(TerrainChunk chunk, float localX, float localZ)
        {
            if (_propsFailed || _features == null || chunk == null) return false;

            double originX = chunk.ChunkCoord.x * (double)_chunkSize;
            double originZ = chunk.ChunkCoord.y * (double)_chunkSize;
            if (_neighbourPropsChunk != chunk)
            {
                if (_propCover == null) _propCover = PropCover;
                if (_neighbourProps == null) _neighbourProps = new NeighbourPropSquares(_propCover);

                double half = _chunkSize * 0.5;
                _neighbourProps.Begin(_seed, _features, originX - half, originZ - half, originX + half, originZ + half);
                _neighbourPropsChunk = chunk;
            }

            return _neighbourProps.Contains(originX + localX, originZ + localZ);
        }

        /// <summary>
        /// Sorts the tree prefabs into the ones that line a tree run: evergreens, with a few birches.
        /// Dead trees are left out (a lane of them reads as a burnt forest), unless they are all
        /// there is. False when there are no trees at all.
        /// </summary>
        private bool RefreshEdgeTreePrefabs()
        {
            if (_treePrefabs == null || _treePrefabs.Length == 0) return false;

            if (_edgeTreeSource != _treePrefabs)
            {
                _edgeTreeSource = _treePrefabs;
                _edgePines.Clear();
                _edgeBirches.Clear();

                for (int i = 0; i < _treePrefabs.Length; i++)
                {
                    GameObject prefab = _treePrefabs[i];
                    if (prefab == null) continue;

                    string name = prefab.name;
                    if (Names(name, "Birch")) _edgeBirches.Add(prefab);
                    else if (!Names(name, "Dead") && !Names(name, "Fallen") && !Names(name, "Stump")) _edgePines.Add(prefab);
                }

                if (_edgePines.Count == 0 && _edgeBirches.Count == 0)
                {
                    for (int i = 0; i < _treePrefabs.Length; i++)
                    {
                        if (_treePrefabs[i] != null) _edgePines.Add(_treePrefabs[i]);
                    }
                }
            }

            return _edgePines.Count + _edgeBirches.Count > 0;
        }

        private static bool Names(string name, string word)
        {
            return name != null && name.IndexOf(word, StringComparison.OrdinalIgnoreCase) >= 0;
        }

        private GameObject PickEdgeTree(float pick)
        {
            bool birch = _edgeBirches.Count > 0 && (_edgePines.Count == 0 || pick < EdgeBirchShare);
            List<GameObject> pool = birch ? _edgeBirches : _edgePines;
            if (pool.Count == 0) return null;

            int index = Mathf.Clamp((int)(pick * 7919f) % pool.Count, 0, pool.Count - 1);
            return pool[index];
        }

        /// <summary>
        /// The rock of the cliff jumps on this chunk (CliffArt): a snow-capped ridge either side
        /// of each lip, bands and boulders on the table above it and strata flush in the face
        /// below. One object for the looks, and a box collider for each solid piece, tagged Rock
        /// on the Obstacles layer like the mountain's other rocks, so riding into one is riding
        /// into rock. Nothing solid stands below a lip, where riders land.
        /// </summary>
        private const float CliffRockShowDistance = 400f;

        private void AddCliffFaces(TerrainChunk chunk, Vector2Int coord)
        {
            if (_cliffFacesFailed || !_features.Drops || !_features.Cliffs) return;

            try
            {
                _cliffColliders.Clear();
                ArtModel model = CliffArt.BuildRocks(_seed, _features, coord.x, coord.y, _chunkSize,
                    (x, z) => ParkFeatureBuilder.GroundHeight(chunk, x, z), _cliffColliders);

                // A cliff is a landmark: keep its rock in view well past the ground cover's range
                GroundDetail detail = GroundDetail.Build(model, _terrainMaterial, chunk.gameObject.layer, CliffRockShowDistance);
                if (detail == null) return;

                detail.gameObject.name = "CliffRocks";
                chunk.AdoptObject(detail.gameObject, Vector3.zero, Quaternion.identity);
                AddCliffRockColliders(detail.transform);
            }
            catch (Exception ex)
            {
                _cliffFacesFailed = true;
                Debug.LogWarning("[TerrainGenerator] Cliff rock faces switched off: " + ex.Message);
            }
            finally
            {
                _cliffColliders.Clear();
            }
        }

        // One box per solid piece, under the rock's object (in the chunk's space, as it is)
        private void AddCliffRockColliders(Transform parent)
        {
            if (_cliffColliders.Count == 0) return;

            int layer = LayerMask.NameToLayer("Obstacles");
            for (int i = 0; i < _cliffColliders.Count; i++)
            {
                CliffArt.RockCollider rock = _cliffColliders[i];
                var solid = new GameObject("CliffRockSolid");
                if (layer >= 0) solid.layer = layer;
                solid.tag = "Rock";
                solid.transform.SetParent(parent, false);
                solid.transform.localPosition = new Vector3(rock.Centre.X, rock.Centre.Y, rock.Centre.Z);
                solid.transform.localRotation = Quaternion.LookRotation(
                    new Vector3(rock.Forward.X, rock.Forward.Y, rock.Forward.Z),
                    new Vector3(rock.Up.X, rock.Up.Y, rock.Up.Z));

                BoxCollider box = solid.AddComponent<BoxCollider>();
                box.size = new Vector3(rock.HalfSize.X * 2f, rock.HalfSize.Y * 2f, rock.HalfSize.Z * 2f);
            }
        }

        /// <summary>
        /// Slope fencing, strings of lights and bamboo markers along this chunk's groomed runs, as
        /// one object (a few meshes, one per colour) with no colliders: looked at, never hit. It
        /// keeps off reserved ground and the neighbours' props, so it runs while the chunk's park
        /// reservations are in place.
        /// </summary>
        private void AddRunLining(TerrainChunk chunk, Vector2Int coord)
        {
            try
            {
                if (_runLiningFailed || chunk == null || !RunLayout.Enabled(_features)) return;

                ArtModel model = RunLiningArt.Build(_seed, _features, coord.x, coord.y, _chunkSize,
                    (x, z) => ParkFeatureBuilder.GroundHeight(chunk, x, z),
                    (x, z) => IsReserved(chunk, x, z) || NeighbourPropReserved(chunk, x, z));

                GroundDetail detail = GroundDetail.Build(model, _terrainMaterial, chunk.gameObject.layer);
                if (detail == null) return;

                detail.gameObject.name = "RunLining";

                // The bulbs glow, so they cast no shadow, and nor do the thin posts and wires
                // that carry them (a wire's shadow is only shimmer)
                Transform root = detail.transform;
                for (int i = 0; i < root.childCount; i++)
                {
                    Transform part = root.GetChild(i);
                    if (!part.name.StartsWith("Bulb", StringComparison.Ordinal) && part.name != RunLiningArt.LightPostPart) continue;

                    MeshRenderer renderer = part.GetComponent<MeshRenderer>();
                    if (renderer != null) renderer.shadowCastingMode = ShadowCastingMode.Off;
                }

                chunk.AdoptObject(detail.gameObject, Vector3.zero, Quaternion.identity);
            }
            catch (Exception ex)
            {
                _runLiningFailed = true;
                Debug.LogWarning("[TerrainGenerator] Run fences and lights switched off: " + ex.Message);
            }
            finally
            {
                // The last of the chunk's building to ask about its neighbours' props
                _neighbourPropsChunk = null;
            }
        }

        /// <summary>True on a run or just beside it, where the scattered trees and rocks must not stand.</summary>
        private bool RunClearsTrees(double wx, double wz)
        {
            return _features != null && RunLayout.ClearsTrees(_seed, _features, wx, wz);
        }

        /// <summary>True on a groomed run's snow, which is kept clean of drifts, grass and twigs.</summary>
        private bool RunBlocksScatter(double wx, double wz)
        {
            return _features != null && RunLayout.IsOnGroomedRun(_seed, _features, wx, wz);
        }
    }
}
