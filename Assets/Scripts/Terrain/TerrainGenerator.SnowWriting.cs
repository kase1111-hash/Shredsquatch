using System;
using System.Collections.Generic;
using UnityEngine;
using Shredsquatch.Art;
using Shredsquatch.Core;
using Shredsquatch.Procedural;

namespace Shredsquatch.Terrain
{
    /// <summary>
    /// The writing in the snow's share of building a chunk (SnowWriting, SnowWritingArt): one piece at most to a chunk, made by a
    /// frame that built no chunk. It is only something to see. A fault switches it off with one warning.
    /// </summary>
    public partial class TerrainGenerator
    {
        private const float SnowWritingShowDistance = 300f;
        private const int SnowWritingBeside = 4;     // columns of chunks beside the start's, and beside the rider's
        private const string SnowWritingName = "SnowWriting";

        private readonly List<(TerrainChunk Chunk, SnowWritingPlace Place, int Line)> _snowWritingWork = new List<(TerrainChunk, SnowWritingPlace, int)>();
        private int _snowWritingColumn, _snowWritingAhead;
        private bool _snowWritingFailed;

        private Func<double, double, double> _snowWritingGround;

        // Before the first chunk: it lies where this mountain shows it best (SnowWriting.Shows)
        private void SnowWriting_Begin()
        {
            _snowWritingGround ??= (x, z) => CourseOrigin.CourseY(ModelledGroundHeight((float)x, CourseOrigin.WorldZ(z)));
            SnowWriting.SetGround(_snowWritingGround);

            // Looked for now, while the mountain is made: a frame of the ride has no time for it
            if (!SnowWriting.Enabled(_features)) return;
            try
            {
                for (int n = 0; n < 2; n++)
                {
                    for (int column = -SnowWritingBeside; column <= SnowWritingBeside; column++) SnowWriting.TryGet(_seed, _features, (SnowNote)n, column, out _);
                }
            }
            catch (Exception ex)
            {
                SnowWriting_Fail(ex);
            }
        }

        private void SnowWriting_End()
        {
            if (_snowWritingGround != null && SnowWriting.GoesBy(_snowWritingGround)) SnowWriting.SetGround(null);
        }

        private void SnowWriting_AddChunk(TerrainChunk chunk, Vector2Int coord)
        {
            if (_snowWritingFailed || chunk == null || !SnowWriting.Enabled(_features)) return;

            try
            {
                double originX = coord.x * (double)_chunkSize, originZ = coord.y * (double)_chunkSize, half = _chunkSize * 0.5;
                for (int n = 0; n < 2; n++)
                {
                    var note = (SnowNote)n;
                    if (Math.Abs(originZ - SnowWriting.RowZ(note)) > half + SnowWriting.Along) continue;
                    int column = (int)Math.Round(originX / SnowWriting.Pitch);
                    if (!SnowWriting.TryGet(_seed, _features, note, column, out SnowWritingPlace place)) continue;
                    if (Math.Abs(place.X - originX) > half || Math.Abs(place.Z - originZ) > half) continue;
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
            if (_snowWritingFailed) return;
            if (_snowWritingWork.Count == 0)
            {
                SnowWriting_LookAhead();
                return;
            }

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

        // Whoever rides far to one side comes to columns that nobody looked at when the mountain was made: one a frame that has the time
        private void SnowWriting_LookAhead()
        {
            if (_player == null || !SnowWriting.Enabled(_features)) return;
            double z = CourseOrigin.CourseZ(_player.position.z);
            if (z > SnowWriting.RowZ(SnowNote.Makers)) return;

            int column = (int)Math.Round(_player.position.x / SnowWriting.Pitch);
            if (column != _snowWritingColumn)
            {
                _snowWritingColumn = column;
                _snowWritingAhead = 0;
            }
            int all = 2 * (2 * SnowWritingBeside + 1);
            if (_snowWritingAhead >= all) return;
            int n = _snowWritingAhead++;
            try
            {
                SnowWriting.TryGet(_seed, _features, (SnowNote)(n & 1), column - SnowWritingBeside + n / 2, out _);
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
