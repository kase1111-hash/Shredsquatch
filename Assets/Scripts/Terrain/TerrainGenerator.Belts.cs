using System;
using System.Collections.Generic;
using UnityEngine;
using Shredsquatch.Art;
using Shredsquatch.Procedural;

namespace Shredsquatch.Terrain
{
    /// <summary>
    /// The snow belts' share of building a chunk (SnowBeltLayout, SnowBeltArt). The one at the start is there with its chunk, for the rider
    /// is put down on it in the same frame; every other one is made by a frame that built no chunk, in two steps: what is
    /// ridden and run into, then the look. A fault switches the belts off with one warning.
    /// </summary>
    public partial class TerrainGenerator
    {
        /// <summary>How far off the arch and the cabin are drawn (m), and on light settings. The belt itself shows as long as its chunk does.</summary>
        private const float BeltShowDistance = 340f, BeltShowDistanceLight = 240f;

        private const string BeltsName = "SnowBelt";

        private readonly List<SnowBelt> _belts = new List<SnowBelt>();
        private readonly List<BeltWork> _beltWork = new List<BeltWork>();
        private SnowBeltScroller _beltScroller;
        private bool _beltsFailed;

        // One belt on its way
        private sealed class BeltWork
        {
            public TerrainChunk Chunk;
            public SnowBelt Belt;
            public SnowBeltArt.Built Built;
        }

        // The belts whose top is in this chunk
        private void Belts_AddChunk(TerrainChunk chunk, Vector2Int coord)
        {
            if (_beltsFailed || chunk == null || !SnowBeltLayout.Enabled(_features)) return;

            try
            {
                double originX = coord.x * (double)_chunkSize, originZ = coord.y * (double)_chunkSize, half = _chunkSize * 0.5;
                _belts.Clear();
                SnowBeltLayout.InRect(_seed, _features, originX - half, originZ - half, originX + half, originZ + half, _belts);
                foreach (SnowBelt belt in _belts)
                {
                    var work = new BeltWork { Chunk = chunk, Belt = belt };
                    if (belt.Place == SnowBeltPlace.Start)
                    {
                        while (!Belts_Step(work)) { }
                    }
                    else
                    {
                        _beltWork.Add(work);
                    }
                }
            }
            catch (Exception ex)
            {
                Belts_Fail(ex);
            }
        }

        // One step of the first belt still on its way, on a frame that built no chunk
        private void Belts_Continue()
        {
            if (_beltsFailed || _beltWork.Count == 0) return;

            try
            {
                if (_beltWork[0].Chunk == null || Belts_Step(_beltWork[0])) _beltWork.RemoveAt(0);
            }
            catch (Exception ex)
            {
                Belts_Fail(ex);
            }
        }

        // True when nothing is left to do for it
        private bool Belts_Step(BeltWork work)
        {
            TerrainChunk chunk = work.Chunk;
            if (work.Built == null)
            {
                if (_beltScroller == null) _beltScroller = SnowBeltScroller.Create(transform, PlainMaterial);
                work.Built = SnowBeltArt.Build(in work.Belt, chunk.ChunkCoord.x * (double)_chunkSize, chunk.ChunkCoord.y * (double)_chunkSize, RockFaces_Snow(chunk), LightTreeLine);
                SnowBeltSolid.Build(in work.Belt, work.Built, chunk, _beltScroller.Material);
                return false;
            }
            GroundDetail look = GroundDetail.Build(work.Built.Model, SnowMaterial, PlainMaterial, chunk.gameObject.layer,
                LightTreeLine ? BeltShowDistanceLight : BeltShowDistance, !LightTreeLine);
            if (look != null)
            {
                look.gameObject.name = BeltsName;
                chunk.AdoptObject(look.gameObject, Vector3.zero, Quaternion.identity);
            }
            return true;
        }

        // Drops what was still to do for a chunk that is going away (its finished belts are its own)
        private void Belts_ForgetChunk(TerrainChunk chunk)
        {
            for (int i = _beltWork.Count - 1; i >= 0; i--)
            {
                if (_beltWork[i].Chunk == chunk || _beltWork[i].Chunk == null) _beltWork.RemoveAt(i);
            }
        }

        private void Belts_Fail(Exception ex)
        {
            _beltsFailed = true;
            _beltWork.Clear();
            Debug.LogWarning("[TerrainGenerator] Snow belts switched off: " + ex.Message);
        }
    }
}
