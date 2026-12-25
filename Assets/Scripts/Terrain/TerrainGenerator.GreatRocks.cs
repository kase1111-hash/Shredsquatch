using System;
using System.Collections.Generic;
using UnityEngine;
using Shredsquatch.Art;
using Shredsquatch.Player;
using Shredsquatch.Procedural;

namespace Shredsquatch.Terrain
{
    /// <summary>
    /// The great rocks' share of building a chunk (GreatRockLayout, GreatRockArt). As the crags': a chunk's own frame only asks which of them have
    /// their uphill point in it and lays the coins that lead over and through them. Frames that built no chunk then make them, a rock
    /// in three steps, since one is worth four crags: what is ridden on and against, its model, and the meshes that are seen.
    /// A rock runs on over the next chunk down the slope, and goes when the chunk it starts in does. A fault switches them off with one warning.
    /// </summary>
    public partial class TerrainGenerator
    {
        /// <summary>Metres: they are landmarks, seen from as far off as chunks are loaded; less far on light settings.</summary>
        private const float GreatRockShowDistance = 560f, GreatRockShowDistanceLight = 400f;

        private const string GreatRockName = "GreatRock";

        private readonly List<GreatRock> _greatRocks = new List<GreatRock>();
        private readonly List<GreatRockWork> _greatRockWork = new List<GreatRockWork>();
        private bool _greatRocksFailed;

        // One great rock on its way and the chunk it belongs to
        private sealed class GreatRockWork
        {
            public TerrainChunk Chunk;
            public GreatRock Rock;
            public Func<double, double, double> Snow;
            public RockFaceArt.Built Built;
            public RockFaceBuilder Face;
            public bool Modelled;
        }

        // The great rocks whose point is in this chunk, queued for the frames to come
        private void GreatRocks_AddChunk(TerrainChunk chunk, Vector2Int coord)
        {
            if (_greatRocksFailed || chunk == null || !GreatRockLayout.Enabled(_features)) return;

            try
            {
                double originX = coord.x * (double)_chunkSize, originZ = coord.y * (double)_chunkSize, half = _chunkSize * 0.5;
                _greatRocks.Clear();
                GreatRockLayout.InRect(_seed, _features, originX - half, originZ - half, originX + half, originZ + half, _greatRocks);
                for (int i = 0; i < _greatRocks.Count; i++) _greatRockWork.Add(new GreatRockWork { Chunk = chunk, Rock = _greatRocks[i] });

                _cragCoins.Clear();
                if (_coinPrefab != null) GreatRockLayout.CoinsInRect(_seed, _features, originX - half, originZ - half, originX + half, originZ + half, _cragCoins);
                Crags_LayCoins(chunk);
            }
            catch (Exception ex)
            {
                GreatRocks_Fail(ex);
            }
            finally
            {
                _greatRocks.Clear();
            }
        }

        // One step of the first great rock still on its way, on a frame that built no chunk
        private void GreatRocks_Continue()
        {
            if (_greatRocksFailed || _greatRockWork.Count == 0) return;

            try
            {
                GreatRockWork work = _greatRockWork[0];
                TerrainChunk chunk = work.Chunk;
                if (chunk == null || work.Built != null && work.Face == null)
                {
                    _greatRockWork.RemoveAt(0);
                    return;
                }

                double originX = chunk.ChunkCoord.x * (double)_chunkSize, originZ = chunk.ChunkCoord.y * (double)_chunkSize;
                if (work.Built == null)
                {
                    work.Snow = RockFaces_Snow(chunk);
                    work.Built = GreatRockArt.Body(GreatRockName + "_" + work.Rock.Kind + "_" + chunk.ChunkCoord.x + "_" + chunk.ChunkCoord.y, in work.Rock, originX, originZ, work.Snow);
                    work.Face = RockFaceBuilder.Begin(work.Built, chunk, true);
                    if (work.Face == null) return;

                    // Judged by the speed into it, as the crags are: a rider who only brushes it slides along
                    work.Face.gameObject.name = GreatRockName;
                    work.Face.gameObject.AddComponent<LodgeWall>();
                    work.Face.AddSolid(work.Built);
                }
                else if (!work.Modelled)
                {
                    GreatRockArt.Look(work.Built, in work.Rock, originX, originZ, work.Snow, LightTreeLine);
                    work.Modelled = true;
                }
                else
                {
                    _greatRockWork.RemoveAt(0);
                    GroundDetail look = GroundDetail.Build(work.Built.Model, SnowMaterial, PlainMaterial, work.Face.gameObject.layer,
                        LightTreeLine ? GreatRockShowDistanceLight : GreatRockShowDistance, !LightTreeLine);
                    if (look != null) look.transform.SetParent(work.Face.transform, false);
                }
            }
            catch (Exception ex)
            {
                GreatRocks_Fail(ex);
            }
        }

        // Drops what was still to do for a chunk that is going away (its finished rocks are its own)
        private void GreatRocks_ForgetChunk(TerrainChunk chunk)
        {
            for (int i = _greatRockWork.Count - 1; i >= 0; i--)
            {
                if (_greatRockWork[i].Chunk == chunk || _greatRockWork[i].Chunk == null) _greatRockWork.RemoveAt(i);
            }
        }

        private void GreatRocks_Fail(Exception ex)
        {
            _greatRocksFailed = true;
            _greatRockWork.Clear();
            Debug.LogWarning("[TerrainGenerator] Great rocks switched off: " + ex.Message);
        }
    }
}
