using System;
using System.Collections.Generic;
using UnityEngine;
using Shredsquatch.Art;
using Shredsquatch.Core;

namespace Shredsquatch.Terrain
{
    /// <summary>
    /// The rock faces that hang from vertical steps in the snow (CliffStep's drops and cliff jumps, and
    /// whatever else queues one). A chunk only notes the faces it owns while it is built; they are made
    /// on frames that built no chunk, one step a frame (the cap to ride on first), long before the rider
    /// is near: a chunk is loaded hundreds of metres ahead. Switches itself off with one warning if it
    /// ever throws.
    /// </summary>
    public partial class TerrainGenerator
    {
        private readonly List<RockFaceWork> _rockFaceWork = new List<RockFaceWork>();
        private readonly List<DropFeature> _rockFaceDrops = new List<DropFeature>();
        private bool _rockFacesFailed;

        private sealed class RockFaceWork
        {
            public TerrainChunk Chunk;
            public Func<RockFaceSpec> Spec;
            public RockFaceArt.Built Built;
            public RockFaceBuilder Face;
            public bool Drawn;
        }

        /// <summary>Queues the face of every drop and cliff whose lip's middle stands on this chunk.</summary>
        private void RockFaces_AddDrops(TerrainChunk chunk, Vector2Int coord)
        {
            if (_rockFacesFailed || chunk == null || _features == null || !_features.Enabled || !_features.Drops) return;

            try
            {
                double originX = coord.x * (double)_chunkSize, originZ = coord.y * (double)_chunkSize, half = _chunkSize * 0.5;
                _rockFaceDrops.Clear();
                CliffStep.InRect(_seed, _features, originX - half, originZ - half, originX + half, originZ + half, _rockFaceDrops);
                int faces = _rockFaceDrops.Count;
                for (int i = 0; i < faces; i++)
                {
                    DropFeature drop = _rockFaceDrops[i];
                    RockFaces_Queue(chunk, () => CliffStep.Face(_seed, _features, in drop, RockFaces_Snow(chunk), originX, originZ, LightTreeLine, faces));
                }
            }
            catch (Exception ex)
            {
                RockFaces_Fail(ex);
            }
        }

        /// <summary>
        /// Builds a rock face on this chunk, soon. spec is asked for the outline when its turn comes
        /// (StepOutline.Build over RockFaces_Snow, in the chunk's space); where it leaves Ground or
        /// OriginY unset they are filled in. The face goes when the chunk does.
        /// </summary>
        private void RockFaces_Queue(TerrainChunk chunk, Func<RockFaceSpec> spec)
        {
            if (chunk != null && spec != null) _rockFaceWork.Add(new RockFaceWork { Chunk = chunk, Spec = spec });
        }

        /// <summary>
        /// The drawn snow's height at a course (x, z), in this chunk's own heights, past its edges too: the
        /// planes between the grid's vertices, each worked out once by the generator's own formula.
        /// </summary>
        private Func<double, double, double> RockFaces_Snow(TerrainChunk chunk)
        {
            double originX = chunk.ChunkCoord.x * (double)_chunkSize, originZ = chunk.ChunkCoord.y * (double)_chunkSize;
            double spacing = VertexSpacing;
            var known = new Dictionary<Vector2Int, float>();

            // The formula answers in the world's heights; the chunk's own height at a vertex they share
            // gives the step between the two
            float at = (float)originX, down = CourseOrigin.WorldZ(originZ);
            float lift = chunk.SampleSurfaceHeight(0f, 0f) - ModelledGroundHeight(at, down);

            float Vertex(int i, int j)
            {
                var key = new Vector2Int(i, j);
                if (!known.TryGetValue(key, out float y))
                {
                    y = ModelledGroundHeight((float)(originX + i * spacing), CourseOrigin.WorldZ(originZ + j * spacing)) + lift;
                    known.Add(key, y);
                }
                return y;
            }

            return (x, z) =>
            {
                double gx = (x - originX) / spacing, gz = (z - originZ) / spacing;
                int i = (int)Math.Floor(gx), j = (int)Math.Floor(gz);
                return TerrainSurface.PlanarHeight(Vertex(i, j), Vertex(i + 1, j), Vertex(i, j + 1), Vertex(i + 1, j + 1),
                    (float)(gx - i), (float)(gz - j));
            };
        }

        /// <summary>One step of the first waiting face, on a frame that built no chunk.</summary>
        private void RockFaces_Continue()
        {
            if (_rockFacesFailed || _rockFaceWork.Count == 0) return;

            try
            {
                RockFaceWork work = _rockFaceWork[0];
                if (work.Chunk == null || (work.Built != null && work.Face == null))
                {
                    _rockFaceWork.RemoveAt(0);      // the chunk has gone
                }
                else if (work.Built == null)
                {
                    RockFaceSpec spec = work.Spec();
                    if (spec != null)
                    {
                        spec.OriginY = CourseOrigin.CourseY(work.Chunk.transform.position.y);
                        if (spec.Ground == null) RockFaces_SetGround(spec, RockFaces_Snow(work.Chunk));
                    }
                    work.Built = RockFaceArt.Build("RockFace_" + work.Chunk.ChunkCoord.x + "_" + work.Chunk.ChunkCoord.y, spec);
                    work.Face = RockFaceBuilder.Begin(work.Built, work.Chunk);
                }
                else if (!work.Drawn)
                {
                    work.Face.Draw(work.Built, _terrainMaterial);
                    work.Drawn = true;
                }
                else
                {
                    work.Face.AddSolid(work.Built);
                    _rockFaceWork.RemoveAt(0);
                }
            }
            catch (Exception ex)
            {
                RockFaces_Fail(ex);
            }
        }

        private static void RockFaces_SetGround(RockFaceSpec spec, Func<double, double, double> snow)
        {
            double originX = spec.OriginX, originZ = spec.OriginZ;
            spec.Ground = (x, z) => (float)snow(originX + x, originZ + z);
        }

        private void RockFaces_Fail(Exception ex)
        {
            _rockFacesFailed = true;
            _rockFaceWork.Clear();
            Debug.LogWarning("[TerrainGenerator] Rock faces switched off: " + ex.Message);
        }
    }
}
