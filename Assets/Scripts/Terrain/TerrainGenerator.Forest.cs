using System;
using System.Collections.Generic;
using UnityEngine;
using Shredsquatch.Art;
using Shredsquatch.Procedural;

namespace Shredsquatch.Terrain
{
    /// <summary>
    /// The forest's share of building a chunk: the bands of trees down both sides of the groomed
    /// runs and the thickets in the groves (ForestLayout), drawn as a few merged meshes
    /// (ForestArt) with one object of trunk colliders, and the kinds of the scattered trees
    /// (TreeMix). Nothing here draws from the shared seeded stream.
    /// </summary>
    public partial class TerrainGenerator
    {
        /// <summary>
        /// The forest is drawn while the camera is within this of a chunk's trees (m): further than
        /// the ground cover, as the trees are tall and line the runs ahead.
        /// </summary>
        private const float ForestShowDistance = 320f;

        /// <summary>The trees stand this far into the snow (m), so no foot shows a gap on a slope.</summary>
        private const float ForestSink = 0.05f;

        // The forest's trees of the chunk being built
        private readonly List<ForestLayout.Tree> _forestTrees = new List<ForestLayout.Tree>();

        // The scattered trees' prefabs by kind, and the prefab array they were sorted from
        private readonly List<GameObject> _forestConifers = new List<GameObject>();
        private readonly List<GameObject> _forestBirches = new List<GameObject>();
        private readonly List<GameObject> _forestDeadTrees = new List<GameObject>();
        private GameObject[] _forestSortedFrom;

        // Switches itself off (with one warning) if it ever throws: the slope is complete without it
        private bool _forestFailed;

        /// <summary>
        /// The forest bands along this chunk's groomed runs and the thickets in its groves: two
        /// merged objects (the canopy casts shadows; trunks, saplings and snow do not) and one
        /// object holding a capsule for the trunk of every tree of 4 m or more, tagged Rock on the
        /// Obstacles layer, so riding into one crashes. The trees keep off reserved ground, the
        /// park lines, the coins and the neighbouring chunks' props, so this runs while those are
        /// in place.
        /// </summary>
        private void AddForest(TerrainChunk chunk, Vector2Int coord)
        {
            if (_forestFailed || chunk == null) return;

            GameObject canopy = null, understorey = null, trunks = null;
            try
            {
                double originX = coord.x * (double)_chunkSize;
                double originZ = coord.y * (double)_chunkSize;
                double half = _chunkSize * 0.5;

                _forestTrees.Clear();
                ForestLayout.Plan(_seed, _features, originX - half, originZ - half, originX + half, originZ + half,
                    (x, z) => GroveCover((float)x, (float)z),
                    (x, z) => ForestBlocked(chunk, (float)(x - originX), (float)(z - originZ)),
                    _forestTrees);
                if (_forestTrees.Count == 0) return;

                ForestArt.ChunkForest forest = ForestArt.Build(_forestTrees, originX, originZ,
                    (x, z) => chunk.SampleSurfaceHeight(x, z) - ForestSink);

                canopy = ForestDetail(forest.Canopy, chunk.gameObject.layer, true);
                understorey = ForestDetail(forest.Understorey, chunk.gameObject.layer, false);
                trunks = ForestTrunks(forest.Trunks);

                // All three together, so a chunk never has trees it cannot hit or trunks it cannot see
                chunk.AdoptObject(canopy, Vector3.zero, Quaternion.identity);
                chunk.AdoptObject(understorey, Vector3.zero, Quaternion.identity);
                chunk.AdoptObject(trunks, Vector3.zero, Quaternion.identity);
            }
            catch (Exception ex)
            {
                _forestFailed = true;
                Debug.LogWarning("[TerrainGenerator] Forest bands switched off: " + ex.Message);

                // Nothing half built stays behind (the chunk skips what has gone when it is cleared)
                if (canopy != null) Destroy(canopy);
                if (understorey != null) Destroy(understorey);
                if (trunks != null) Destroy(trunks);
            }
            finally
            {
                _forestTrees.Clear();
            }
        }

        /// <summary>
        /// True where no forest tree may stand (chunk-local): reserved ground, the snow the park
        /// lines are ridden along, the coins and the neighbours' props.
        /// </summary>
        private bool ForestBlocked(TerrainChunk chunk, float localX, float localZ)
        {
            return IsReserved(chunk, localX, localZ) || OnParkLine(localX, localZ) || NearCoin(chunk, localX, localZ)
                || NeighbourPropReserved(chunk, localX, localZ);
        }

        // One of the forest's merged objects, named after its model; null when it is empty
        private GameObject ForestDetail(ArtModel model, int layer, bool castShadows)
        {
            GroundDetail detail = GroundDetail.Build(model, SnowMaterial, PlainMaterial, layer, ForestShowDistance, castShadows);
            model.Release();
            if (detail == null) return null;

            detail.gameObject.name = model.Name;
            return detail.gameObject;
        }

        // One capsule per trunk, all on one object in the chunk's space; null when there are none
        private static GameObject ForestTrunks(List<ForestArt.Trunk> trunks)
        {
            if (trunks == null || trunks.Count == 0) return null;

            var solid = new GameObject("ForestTrunks");
            int layer = LayerMask.NameToLayer("Obstacles");
            if (layer >= 0) solid.layer = layer;
            solid.tag = "Rock";

            for (int i = 0; i < trunks.Count; i++)
            {
                ForestArt.Trunk trunk = trunks[i];
                CapsuleCollider capsule = solid.AddComponent<CapsuleCollider>();
                capsule.direction = 1;      // upright
                capsule.center = new Vector3(trunk.X, trunk.Y, trunk.Z);
                capsule.radius = trunk.Radius;
                capsule.height = trunk.Height;
            }
            return solid;
        }

        /// <summary>
        /// Takes the kinds of the scattered trees from the prefab registry's own arrays (nulls left
        /// out), for the prefab array SetPrefabsFromRegistry has just made of them.
        /// </summary>
        private void ForestSetTreeKinds(GameObject[] conifers, GameObject[] birches, GameObject[] dead)
        {
            ForestFill(_forestConifers, conifers);
            ForestFill(_forestBirches, birches);
            ForestFill(_forestDeadTrees, dead);
            _forestSortedFrom = _treePrefabs;
        }

        /// <summary>
        /// Sorts the scattered trees' prefabs by kind when the prefab array is not the one they
        /// were sorted from (one set in the Inspector, say): by name, as the tree-run edges do. A
        /// birch says Birch; a dead tree says Dead, Fallen or Stump; every other tree is an evergreen.
        /// </summary>
        private void ForestSortTreePrefabs()
        {
            if (_forestSortedFrom == _treePrefabs) return;

            _forestSortedFrom = _treePrefabs;
            _forestConifers.Clear();
            _forestBirches.Clear();
            _forestDeadTrees.Clear();
            if (_treePrefabs == null) return;

            for (int i = 0; i < _treePrefabs.Length; i++)
            {
                GameObject prefab = _treePrefabs[i];
                if (prefab == null) continue;

                string name = prefab.name;
                if (Names(name, "Birch")) _forestBirches.Add(prefab);
                else if (Names(name, "Dead") || Names(name, "Fallen") || Names(name, "Stump")) _forestDeadTrees.Add(prefab);
                else _forestConifers.Add(prefab);
            }
        }

        /// <summary>
        /// The prefab of scattered tree number index of a chunk: its kind from the draw mix (the
        /// zone's shares, over the kinds there are prefabs of), and which of that kind's prefabs
        /// from a hash of the chunk and the index. Null when there is no prefab at all.
        /// </summary>
        private GameObject ForestPickTree(float mix, int zone, Vector2Int coord, int index)
        {
            TreeMix.Kind kind = TreeMix.Pick(mix, zone, _forestConifers.Count, _forestBirches.Count, _forestDeadTrees.Count);
            List<GameObject> pool = kind == TreeMix.Kind.Birch ? _forestBirches
                : (kind == TreeMix.Kind.Dead ? _forestDeadTrees : _forestConifers);
            if (pool.Count == 0) return null;

            return pool[TreeMix.PrefabIndex(_seed, coord.x, coord.y, index, pool.Count)];
        }

        private static void ForestFill(List<GameObject> list, GameObject[] prefabs)
        {
            list.Clear();
            if (prefabs == null) return;

            for (int i = 0; i < prefabs.Length; i++)
            {
                if (prefabs[i] != null) list.Add(prefabs[i]);
            }
        }
    }
}
