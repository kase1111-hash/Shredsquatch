using System;
using System.Collections.Generic;
using UnityEngine;
using Shredsquatch.Procedural;
using Shredsquatch.Rendering;

namespace Shredsquatch.Terrain
{
    /// <summary>
    /// The low places of a chunk that fog lies in (FogWispLayout), told to FogWisps, which draws the few near the camera.
    /// A fault switches the fog off with one warning.
    /// </summary>
    public partial class TerrainGenerator
    {
        private readonly List<FogWispSpot> _fogSpots = new List<FogWispSpot>();
        private FogWisps _fogWisps;
        private bool _fogFailed;

        private void Fog_AddChunk(TerrainChunk chunk, Vector2Int coord)
        {
            if (_fogFailed || chunk == null || _features == null) return;

            try
            {
                _fogSpots.Clear();
                FogWispLayout.Plan(_seed, _features, coord.x * (double)_chunkSize, coord.y * (double)_chunkSize, _chunkSize,
                    (x, z) => ItemsSnowHeight(chunk, x, z), _fogSpots);
                if (_fogSpots.Count == 0) return;

                if (_fogWisps == null)
                {
                    var fog = new GameObject("FogWisps");
                    fog.transform.SetParent(transform, false);
                    _fogWisps = fog.AddComponent<FogWisps>();
                }
                _fogWisps.Add(chunk.transform, _fogSpots.ToArray());
            }
            catch (Exception ex)
            {
                _fogFailed = true;
                Debug.LogWarning("[TerrainGenerator] Fog in the hollows switched off: " + ex.Message);
            }
        }

        private void Fog_ForgetChunk(TerrainChunk chunk)
        {
            if (_fogWisps != null) _fogWisps.Forget(chunk.transform);
        }
    }
}
