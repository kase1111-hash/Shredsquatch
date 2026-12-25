using System;
using System.Collections.Generic;
using UnityEngine;
using Shredsquatch.Art;
using Shredsquatch.Procedural;

namespace Shredsquatch.Terrain
{
    /// <summary>
    /// The small plants on a chunk (PlantLayout, PlantArt): one merged object of at most six meshes, no shadows, hidden
    /// by distance like the ground cover, and one object with a capsule for each dwarf pine tall enough to hit. The rest
    /// is ridden straight through (PlantBrush). Nothing here draws from the shared seeded stream.
    /// </summary>
    public partial class TerrainGenerator
    {
        // The plants of the chunk being built
        private readonly List<PlantLayout.Plant> _plants = new List<PlantLayout.Plant>();

        // Switches itself off (with one warning) if it ever throws: the slope is complete without it
        private bool _plantsFailed;

        /// <summary>
        /// Plants the chunk. They keep off reserved ground, the park lines, the coins and the neighbouring chunks' props,
        /// so this runs while those are in place: after the ground items and before the run lining clears them.
        /// </summary>
        private void AddPlants(TerrainChunk chunk, Vector2Int coord)
        {
            if (_plantsFailed || chunk == null || _features == null) return;

            GameObject drawn = null, trunks = null;
            try
            {
                double originX = coord.x * (double)_chunkSize;
                double originZ = coord.y * (double)_chunkSize;
                double half = _chunkSize * 0.5;

                _plants.Clear();
                PlantLayout.Plan(_seed, _features, originX - half, originZ - half, originX + half, originZ + half,
                    (x, z) => GroveCover((float)x, (float)z),
                    (x, z) => PlantBlocked(chunk, x, z, (float)(x - originX), (float)(z - originZ)),
                    _plants);
                if (_plants.Count == 0) return;

                bool light = LightTreeLine;
                PlantArt.ChunkPlants built = PlantArt.Build(_plants, originX, originZ, (x, z) => ItemsSnowHeight(chunk, x, z),
                    light ? PlantArt.LightTriangles : PlantArt.MaxTriangles, light);
                GroundDetail detail = GroundDetail.Build(built.Model, SnowMaterial, PlainMaterial, chunk.gameObject.layer,
                    light ? PlantArt.LightShowDistance : PlantArt.ShowDistance, false);
                built.Model.Release();
                if (detail == null) return;

                drawn = detail.gameObject;
                drawn.name = "Plants";
                drawn.AddComponent<PlantBrush>().Init(
                    new PlantSpots(built.Drawn, originX, originZ, _chunkSize, (x, z) => chunk.SampleSurfaceHeight(x, z)), _player);

                trunks = ForestTrunks(built.Trunks);
                if (trunks != null) trunks.name = "PlantTrunks";

                chunk.AdoptObject(drawn, Vector3.zero, Quaternion.identity);
                chunk.AdoptObject(trunks, Vector3.zero, Quaternion.identity);
            }
            catch (Exception ex)
            {
                _plantsFailed = true;
                Debug.LogWarning("[TerrainGenerator] Plants switched off: " + ex.Message);
                if (drawn != null) Destroy(drawn);
                if (trunks != null) Destroy(trunks);
            }
            finally
            {
                _plants.Clear();
            }
        }

        /// <summary>
        /// True where no plant may stand: the mountain's reserved ground (PlantLayout.Reserved: a lake's shore and a creek's
        /// banks are open to them), the chunk's park features and the snow their lines are ridden along, its coins and the
        /// neighbours' props.
        /// </summary>
        private bool PlantBlocked(TerrainChunk chunk, double x, double z, float localX, float localZ)
        {
            return ItemsBlocked(chunk, localX, localZ) || PlantLayout.Reserved(_seed, _features, x, z);
        }
    }
}
