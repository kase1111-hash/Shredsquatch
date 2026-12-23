using System;
using System.Collections.Generic;
using UnityEngine;
using Shredsquatch.Art;
using Shredsquatch.Core;
using Shredsquatch.Player;
using Shredsquatch.Procedural;

namespace Shredsquatch.Terrain
{
    /// <summary>
    /// The crags' share of building a chunk (CragLayout, CragArt). A chunk's own frame only asks which
    /// crags have their uphill point in it, and lays the coins through the arches and split boulders; frames that built no chunk then make them, a crag in two
    /// steps: its shape and the solid to ride into, then its look. A crag may run on over the
    /// next chunk down the slope: its heights come from the same snow whether that chunk is there yet or not,
    /// and it goes when the chunk it starts in does. A fault switches the crags off with one warning.
    /// </summary>
    public partial class TerrainGenerator
    {
        /// <summary>Metres: crags are the mountain's landmarks and are drawn as far off as chunks are loaded, less far on light settings.</summary>
        private const float CragShowDistance = 560f, CragShowDistanceLight = 400f;

        private const string CragName = "Crag";

        private readonly List<Crag> _crags = new List<Crag>();
        private readonly List<TerrainFeatures.TrailCoin> _cragCoins = new List<TerrainFeatures.TrailCoin>();
        private readonly List<CragWork> _cragWork = new List<CragWork>();
        private bool _cragsFailed;

        // One crag on its way and the chunk it belongs to
        private sealed class CragWork
        {
            public TerrainChunk Chunk;
            public Crag Crag;
            public RockFaceArt.Built Built;
            public RockFaceBuilder Face;
        }

        // The crags whose point is in this chunk, queued for the frames to come
        private void Crags_AddChunk(TerrainChunk chunk, Vector2Int coord)
        {
            if (_cragsFailed || chunk == null || !CragLayout.Enabled(_features)) return;

            try
            {
                double originX = coord.x * (double)_chunkSize, originZ = coord.y * (double)_chunkSize, half = _chunkSize * 0.5;
                _crags.Clear();
                CragLayout.InRect(_seed, _features, originX - half, originZ - half, originX + half, originZ + half, _crags);
                for (int i = 0; i < _crags.Count; i++) _cragWork.Add(new CragWork { Chunk = chunk, Crag = _crags[i] });

                // The coins that lead through the arches and the split boulders: each chunk lays its own
                _cragCoins.Clear();
                if (_coinPrefab != null) CragLayout.CoinsInRect(_seed, _features, originX - half, originZ - half, originX + half, originZ + half, _cragCoins);
                for (int i = 0; i < _cragCoins.Count; i++)
                {
                    float x = (float)(_cragCoins[i].X - originX), z = (float)(_cragCoins[i].Z - originZ);
                    var at = new Vector3(x, chunk.SampleSurfaceHeight(x, z) + Constants.Powerup.CoinLift, z);
                    chunk.SpawnObject(_coinPrefab, at, Quaternion.identity, Vector3.one);
                    ReserveCoin(chunk, at);
                }
            }
            catch (Exception ex)
            {
                Crags_Fail(ex);
            }
            finally
            {
                _crags.Clear();
            }
        }

        // One step of the first crag still on its way, on a frame that built no chunk
        private void Crags_Continue()
        {
            if (_cragsFailed || _cragWork.Count == 0) return;

            try
            {
                CragWork work = _cragWork[0];
                if (work.Chunk == null || work.Built != null && work.Face == null)
                {
                    _cragWork.RemoveAt(0);
                }
                else if (work.Built == null)
                {
                    TerrainChunk chunk = work.Chunk;
                    work.Built = CragArt.Build("Crag_" + chunk.ChunkCoord.x + "_" + chunk.ChunkCoord.y, in work.Crag,
                        chunk.ChunkCoord.x * (double)_chunkSize, chunk.ChunkCoord.y * (double)_chunkSize, RockFaces_Snow(chunk), LightTreeLine);
                    work.Face = RockFaceBuilder.Begin(work.Built, chunk);
                    if (work.Face == null) return;

                    // Judged by the speed into it, as the couloir's walls: a rider who only brushes it slides along
                    work.Face.gameObject.name = CragName;
                    work.Face.gameObject.AddComponent<LodgeWall>();
                    work.Face.AddSolid(work.Built);
                }
                else
                {
                    _cragWork.RemoveAt(0);
                    GroundDetail look = GroundDetail.Build(work.Built.Model, SnowMaterial, PlainMaterial, work.Face.gameObject.layer,
                        LightTreeLine ? CragShowDistanceLight : CragShowDistance, !LightTreeLine);
                    if (look != null) look.transform.SetParent(work.Face.transform, false);
                }
            }
            catch (Exception ex)
            {
                Crags_Fail(ex);
            }
        }

        // Drops what was still to do for a chunk that is going away (its finished crags are its own)
        private void Crags_ForgetChunk(TerrainChunk chunk)
        {
            for (int i = _cragWork.Count - 1; i >= 0; i--)
            {
                if (_cragWork[i].Chunk == chunk || _cragWork[i].Chunk == null) _cragWork.RemoveAt(i);
            }
        }

        private void Crags_Fail(Exception ex)
        {
            _cragsFailed = true;
            _cragWork.Clear();
            Debug.LogWarning("[TerrainGenerator] Crags switched off: " + ex.Message);
        }
    }
}
