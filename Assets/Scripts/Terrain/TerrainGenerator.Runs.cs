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
    /// groomed runs. Everything is placed from hashes of the seed and world position, never from
    /// the shared seeded stream, so a chunk comes out the same however often it is rebuilt.
    /// </summary>
    public partial class TerrainGenerator
    {
        /// <summary>The most tree-run edge trees one chunk plants: each is an Instantiate on the chunk's frame.</summary>
        private const int MaxEdgeTreesPerChunk = 80;

        /// <summary>Share of the edge trees that are birches, when there are pines and birches to choose from.</summary>
        private const float EdgeBirchShare = 0.15f;

        private readonly List<TreeRunTree> _edgeTrees = new List<TreeRunTree>();
        private readonly List<GameObject> _edgePines = new List<GameObject>();
        private readonly List<GameObject> _edgeBirches = new List<GameObject>();
        private GameObject[] _edgeTreeSource;

        // Each part switches itself off (with one warning) if it ever throws: the slope is complete without it
        private bool _treeRunEdgesFailed;
        private bool _cliffFacesFailed;
        private bool _runLiningFailed;

        /// <summary>
        /// The trees that line this chunk's tree runs and the rock faces of its cliff jumps. It runs
        /// after everything that draws from _seededRandom and never draws from it itself.
        /// </summary>
        private void SpawnRunFeatures(TerrainChunk chunk, Vector2Int coord, TerrainZone zone)
        {
            if (chunk == null || _features == null || !_features.Enabled) return;

            SpawnTreeRunEdges(chunk, coord);
            AddCliffFaces(chunk, coord);
        }

        /// <summary>
        /// A row of real trees down each side of every tree-run corridor on this chunk, so the run
        /// is a narrow lane through thick forest. They are the tree prefabs (tagged Tree), so
        /// riding into one crashes like any tree, and the Sasquatch smashes through them.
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
                    if (IsReserved(chunk, x, z) || GlacierClearsTrees(tree.X, tree.Z)) continue;

                    GameObject prefab = PickEdgeTree(tree.Pick);
                    if (prefab == null) continue;

                    var position = new Vector3(x, chunk.SampleHeight(x, z), z);
                    chunk.SpawnObject(prefab, position, Quaternion.Euler(0f, tree.Yaw, 0f), Vector3.one * tree.Scale);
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
        /// Bands of dark rock stepping down the faces of the cliff jumps on this chunk, outcrops
        /// beside their lips and boulders beside their landings: one object, no colliders.
        /// </summary>
        private const float CliffRockShowDistance = 400f;

        private void AddCliffFaces(TerrainChunk chunk, Vector2Int coord)
        {
            if (_cliffFacesFailed || !_features.Drops || !_features.Cliffs) return;

            try
            {
                ArtModel model = CliffArt.BuildRocks(_seed, _features, coord.x, coord.y, _chunkSize,
                    (x, z) => ParkFeatureBuilder.GroundHeight(chunk, x, z));

                // A cliff is a landmark: keep its rock in view well past the ground cover's range
                GroundDetail detail = GroundDetail.Build(model, _terrainMaterial, chunk.gameObject.layer, CliffRockShowDistance);
                if (detail == null) return;

                detail.gameObject.name = "CliffRocks";
                chunk.AdoptObject(detail.gameObject, Vector3.zero, Quaternion.identity);
            }
            catch (Exception ex)
            {
                _cliffFacesFailed = true;
                Debug.LogWarning("[TerrainGenerator] Cliff rock faces switched off: " + ex.Message);
            }
        }

        /// <summary>
        /// Slope fencing, strings of lights and bamboo markers along this chunk's groomed runs, as
        /// one object (a few meshes, one per colour) with no colliders: looked at, never hit. It
        /// keeps off reserved ground, so it runs while the chunk's park reservations are in place.
        /// </summary>
        private void AddRunLining(TerrainChunk chunk, Vector2Int coord)
        {
            if (_runLiningFailed || chunk == null || !RunLayout.Enabled(_features)) return;

            try
            {
                ArtModel model = RunLiningArt.Build(_seed, _features, coord.x, coord.y, _chunkSize,
                    (x, z) => ParkFeatureBuilder.GroundHeight(chunk, x, z),
                    (x, z) => IsReserved(chunk, x, z));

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
