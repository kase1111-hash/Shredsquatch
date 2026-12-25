using System;
using System.Collections.Generic;
using UnityEngine;
using Shredsquatch.Art;
using Shredsquatch.Core;
using Shredsquatch.Procedural;

namespace Shredsquatch.Terrain
{
    /// <summary>
    /// The A-frame cabins' share of building a chunk (AFrameLayout, AFrameArt). A chunk's own frame only asks which
    /// cabins stand on it; frames that built no chunk then make them, all of a chunk's in two steps: what a rider meets and the
    /// smoke over the stovepipes, then the look. A fault switches the cabins off with one warning.
    /// </summary>
    public partial class TerrainGenerator
    {
        /// <summary>How far off the cabins are drawn (m), and on light settings.</summary>
        private const float AFrameShowDistance = 320f, AFrameShowDistanceLight = 200f;

        private const string AFramesName = "AFrames";

        private readonly List<AFrameWork> _aframeWork = new List<AFrameWork>();
        private ChimneySmoke _chimneySmoke;
        private bool _aframesFailed;

        // One chunk's cabins on their way
        private sealed class AFrameWork
        {
            public TerrainChunk Chunk;
            public readonly List<AFrameCabin> Cabins = new List<AFrameCabin>();
            public AFrameArt.Built Built;
        }

        // The cabins whose middle is in this chunk, queued for the frames to come
        private void AFrames_AddChunk(TerrainChunk chunk, Vector2Int coord)
        {
            if (_aframesFailed || chunk == null || !AFrameLayout.Enabled(_features)) return;

            try
            {
                double originX = coord.x * (double)_chunkSize, originZ = coord.y * (double)_chunkSize, half = _chunkSize * 0.5;
                var work = new AFrameWork { Chunk = chunk };
                AFrameLayout.InRect(_seed, _features, originX - half, originZ - half, originX + half, originZ + half, work.Cabins);
                if (work.Cabins.Count > 0) _aframeWork.Add(work);
            }
            catch (Exception ex)
            {
                AFrames_Fail(ex);
            }
        }

        // One step of the first chunk's cabins still on their way, on a frame that built no chunk
        private void AFrames_Continue()
        {
            if (_aframesFailed || _aframeWork.Count == 0) return;

            try
            {
                AFrameWork work = _aframeWork[0];
                TerrainChunk chunk = work.Chunk;
                if (chunk == null)
                {
                    _aframeWork.RemoveAt(0);
                }
                else if (work.Built == null)
                {
                    work.Built = AFrameArt.Build(work.Cabins, chunk.ChunkCoord.x * (double)_chunkSize, chunk.ChunkCoord.y * (double)_chunkSize, RockFaces_Snow(chunk), LightTreeLine);
                    AFrameSolid.Build(work.Built, chunk);
                    foreach (Vec3 top in work.Built.Chimneys) GetChimneySmoke().Add(chunk.transform, new Vector3(top.X, top.Y, top.Z));
                }
                else
                {
                    _aframeWork.RemoveAt(0);
                    GroundDetail look = GroundDetail.Build(work.Built.Model, SnowMaterial, PlainMaterial, chunk.gameObject.layer,
                        LightTreeLine ? AFrameShowDistanceLight : AFrameShowDistance, !LightTreeLine);
                    if (look == null) return;
                    look.gameObject.name = AFramesName;
                    chunk.AdoptObject(look.gameObject, Vector3.zero, Quaternion.identity);
                }
            }
            catch (Exception ex)
            {
                AFrames_Fail(ex);
            }
        }

        // The one that draws all the smoke, and the steam over the resort's springs; made for the first of either
        private ChimneySmoke GetChimneySmoke()
        {
            if (_chimneySmoke == null)
            {
                var smoke = new GameObject("ChimneySmoke");
                smoke.transform.SetParent(transform, false);
                _chimneySmoke = smoke.AddComponent<ChimneySmoke>();
            }
            return _chimneySmoke;
        }

        // Drops what was still to do for a chunk that is going away, and its smoke (its finished cabins are its own)
        private void AFrames_ForgetChunk(TerrainChunk chunk)
        {
            if (_chimneySmoke != null) _chimneySmoke.Forget(chunk.transform);
            for (int i = _aframeWork.Count - 1; i >= 0; i--)
            {
                if (_aframeWork[i].Chunk == chunk || _aframeWork[i].Chunk == null) _aframeWork.RemoveAt(i);
            }
        }

        private void AFrames_Fail(Exception ex)
        {
            _aframesFailed = true;
            _aframeWork.Clear();
            Debug.LogWarning("[TerrainGenerator] A-frame cabins switched off: " + ex.Message);
        }
    }
}
