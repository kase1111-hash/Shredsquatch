using System.Collections.Generic;
using UnityEngine;

namespace Shredsquatch.Terrain
{
    /// <summary>
    /// The light show's share of building a chunk (CourseSection.LightShow, LightShowLayout). TerrainGenerator.Sections.cs
    /// calls these three and says when; the coins, the long rails and the people come with everyone's.
    ///
    /// The chunk's own frame only notes the work. It waits for frames that built no chunk, one piece a
    /// frame: first what there is to hit, then what a rider has to see coming, then the rest. The
    /// light show is open snow, so there is no piece of work yet and a chunk's turn ends as it comes.
    /// </summary>
    public partial class TerrainGenerator
    {
        private readonly List<LightShowWork> _lightShowWork = new List<LightShowWork>();

        /// <summary>One chunk's dressing on its way.</summary>
        private sealed class LightShowWork
        {
            public TerrainChunk Chunk;
        }

        partial void LightShow_AddChunk(TerrainChunk chunk, Vector2Int coord)
        {
            if (chunk == null || !LightShowLayout.On(_features)) return;
            double half = _chunkSize * 0.5, minZ = coord.y * (double)_chunkSize - half;
            if (!LightShowLayout.Reaches(minZ, minZ + _chunkSize)) return;

            _lightShowWork.Add(new LightShowWork { Chunk = chunk });
        }

        partial void LightShow_Continue()
        {
            while (_lightShowWork.Count > 0 && _lightShowWork[0].Chunk == null) _lightShowWork.RemoveAt(0);
            if (_lightShowWork.Count == 0) return;

            _lightShowWork.RemoveAt(0);
        }

        partial void LightShow_ForgetChunk(TerrainChunk chunk)
        {
            for (int i = _lightShowWork.Count - 1; i >= 0; i--)
            {
                if (_lightShowWork[i].Chunk == chunk || _lightShowWork[i].Chunk == null) _lightShowWork.RemoveAt(i);
            }
        }
    }
}
