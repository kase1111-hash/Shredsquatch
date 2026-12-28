using System;
using System.Collections.Generic;
using UnityEngine;
using Shredsquatch.Art;
using Shredsquatch.Core;
using Shredsquatch.Procedural;

namespace Shredsquatch.Terrain
{
    /// <summary>
    /// The writing in the snow's share of building a chunk (SnowWriting, SnowWritingArt): a line at a time, made by a frame that
    /// built no chunk. It is only something to see. A fault switches it off with one warning.
    /// </summary>
    public partial class TerrainGenerator
    {
        private const float SnowWritingShowDistance = 300f;
        private const string SnowWritingName = "SnowWriting";

        private readonly List<(TerrainChunk Chunk, SnowWritingPlace Place, int Line)> _snowWritingWork = new List<(TerrainChunk, SnowWritingPlace, int)>();
        private bool _snowWritingFailed;

        private void SnowWriting_AddChunk(TerrainChunk chunk, Vector2Int coord)
        {
            if (_snowWritingFailed || chunk == null || !SnowWriting.Enabled(_features)) return;

            try
            {
                double originX = coord.x * (double)_chunkSize, originZ = coord.y * (double)_chunkSize, half = _chunkSize * 0.5;
                int cycle = CourseMap.CycleOf(originZ), lane = (int)Math.Round(originX / CourseMap.LodgeLanePitch);
                for (int n = 0; n < 2; n++)
                {
                    var note = (SnowNote)n;
                    if (!SnowWriting.TryGet(_seed, _features, note, cycle, lane, out SnowWritingPlace place)) continue;
                    // The chunk its middle is in has all of it, also where its ends lie on the next one's snow
                    if (Math.Abs(place.X - originX) > half || place.Z < originZ - half || place.Z >= originZ + half) continue;
                    // The line that is come to first, first
                    for (int line = SnowWriting.Lines(note).Length - 1; line >= 0; line--) _snowWritingWork.Add((chunk, place, line));
                }
            }
            catch (Exception ex)
            {
                SnowWriting_Fail(ex);
            }
        }

        private void SnowWriting_Continue()
        {
            if (_snowWritingFailed || _snowWritingWork.Count == 0) return;

            try
            {
                (TerrainChunk chunk, SnowWritingPlace place, int line) = _snowWritingWork[0];
                _snowWritingWork.RemoveAt(0);
                if (chunk == null) return;

                Func<double, double, double> snow = RockFaces_Snow(chunk);
                ArtModel model = SnowWritingArt.Build(in place, _seed, chunk.ChunkCoord.x * (double)_chunkSize, chunk.ChunkCoord.y * (double)_chunkSize, (x, z) => (float)snow(x, z), line);
                GroundDetail look = GroundDetail.Build(model, SnowMaterial, PlainMaterial, chunk.gameObject.layer, SnowWritingShowDistance, castShadows: false);
                model.Release();
                if (look == null) return;
                look.gameObject.name = SnowWritingName;
                chunk.AdoptObject(look.gameObject, Vector3.zero, Quaternion.identity);
            }
            catch (Exception ex)
            {
                SnowWriting_Fail(ex);
            }
        }

        private void SnowWriting_ForgetChunk(TerrainChunk chunk)
        {
            for (int i = _snowWritingWork.Count - 1; i >= 0; i--)
            {
                if (_snowWritingWork[i].Chunk == chunk || _snowWritingWork[i].Chunk == null) _snowWritingWork.RemoveAt(i);
            }
        }

        private void SnowWriting_Fail(Exception ex)
        {
            _snowWritingFailed = true;
            _snowWritingWork.Clear();
            Debug.LogWarning("[TerrainGenerator] A detail of the open slope switched off: " + ex.Message);
        }
    }
}
