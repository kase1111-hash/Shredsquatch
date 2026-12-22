using System;
using System.Collections.Generic;
using UnityEngine;

namespace Shredsquatch.Terrain
{
    /// <summary>
    /// The long rails' share of building a chunk (RailLineLayout, RailLineBuilder). A chunk's own
    /// frame only asks which lines start in it; frames that built no chunk then make them, one small
    /// piece a frame (the plan, the model, drawing it, a grind surface). A line may run up to 120 m on
    /// over the next chunk down the slope: its heights come from the same snow whether that chunk is
    /// there yet or not, and it goes when the chunk it starts in does. A fault switches the long rails
    /// off with one warning. Nothing here draws from the shared seeded stream.
    /// </summary>
    public partial class TerrainGenerator
    {
        private readonly List<RailLineSpec> _railLines = new List<RailLineSpec>();
        private readonly List<RailLineWork> _railLineWork = new List<RailLineWork>();
        private bool _railLinesFailed;

        /// <summary>One long rail on its way and the chunk it belongs to.</summary>
        private sealed class RailLineWork
        {
            public TerrainChunk Chunk;
            public RailLineBuilder.Job Job;
        }

        // The lines that start in this chunk, queued for the frames to come
        private void RailLines_AddChunk(TerrainChunk chunk, Vector2Int coord)
        {
            if (_railLinesFailed || chunk == null || !RailLineLayout.Enabled(_features)) return;

            try
            {
                double originX = coord.x * (double)_chunkSize;
                double originZ = coord.y * (double)_chunkSize;
                double half = _chunkSize * 0.5;

                _railLines.Clear();
                RailLineLayout.LinesInRect(_seed, _features, originX - half, originZ - half, originX + half, originZ + half, _railLines);
                Func<double, double, double> ground = null;
                for (int i = 0; i < _railLines.Count; i++)
                {
                    if (ground == null) ground = RailLines_GroundOf(chunk, originX, originZ);
                    RailLineSpec spec = _railLines[i];
                    if (spec.Ground == null) spec.Ground = ground;
                    spec.OriginX = originX;
                    spec.OriginZ = originZ;
                    spec.Light = LightTreeLine;
                    _railLineWork.Add(new RailLineWork { Chunk = chunk, Job = new RailLineBuilder.Job(chunk.transform, spec, SnowMaterial, PlainMaterial) });
                }
            }
            catch (Exception ex)
            {
                RailLines_Fail(ex);
            }
            finally
            {
                _railLines.Clear();
            }
        }

        // One piece of the first line still on its way, on a frame that built no chunk
        private void RailLines_Continue()
        {
            if (_railLinesFailed || _railLineWork.Count == 0) return;

            try
            {
                RailLineWork work = _railLineWork[0];
                if (work.Chunk == null || !work.Job.Step()) _railLineWork.RemoveAt(0);
            }
            catch (Exception ex)
            {
                RailLines_Fail(ex);
            }
        }

        // Drops what was still to do for a chunk that is going away (its finished lines are its own)
        private void RailLines_ForgetChunk(TerrainChunk chunk)
        {
            for (int i = _railLineWork.Count - 1; i >= 0; i--)
            {
                if (_railLineWork[i].Chunk == chunk || _railLineWork[i].Chunk == null) _railLineWork.RemoveAt(i);
            }
        }

        private void RailLines_Fail(Exception ex)
        {
            _railLinesFailed = true;
            _railLineWork.Clear();
            Debug.LogWarning("[TerrainGenerator] Long rails switched off: " + ex.Message);
        }

        // The drawn snow's height in the chunk's own frame at a course x and z, on this chunk or off
        // it: the height the ground's mesh has at the four grid points round the spot, flat between
        // them as the mesh is. Grid points are asked for once a chunk.
        private Func<double, double, double> RailLines_GroundOf(TerrainChunk chunk, double originX, double originZ)
        {
            var known = new Dictionary<long, float>();
            float spacing = VertexSpacing;
            Transform frame = chunk.transform;
            double half = _chunkSize * 0.5;

            float Corner(int column, int row)
            {
                long key = ((long)column << 32) ^ (uint)row;
                if (known.TryGetValue(key, out float h)) return h;

                Vector3 at = frame.position;
                h = GroundHeightAt((float)(at.x - half + column * (double)spacing), (float)(at.z - half + row * (double)spacing)) - at.y;
                known[key] = h;
                return h;
            }

            return (x, z) =>
            {
                double gx = (x - originX + half) / spacing, gz = (z - originZ + half) / spacing;
                int column = (int)Math.Floor(gx), row = (int)Math.Floor(gz);
                return TerrainSurface.PlanarHeight(Corner(column, row), Corner(column + 1, row), Corner(column, row + 1),
                    Corner(column + 1, row + 1), (float)(gx - column), (float)(gz - row));
            };
        }
    }
}
