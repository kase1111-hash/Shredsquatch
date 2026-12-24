using System.Collections.Generic;
using UnityEngine;

namespace Shredsquatch.Terrain
{
    /// <summary>
    /// The resort's share of building a chunk (CourseSection.Resort, ResortLayout). TerrainGenerator.Sections.cs
    /// calls these three and says when; the coins, the long rails and the people come with everyone's.
    ///
    /// The chunk's own frame only notes the work. It waits for frames that built no chunk, one piece a
    /// frame: first what there is to hit, then what a rider has to see coming, then the rest. The
    /// resort is open snow, so there is no piece of work yet and a chunk's turn ends as it comes.
    /// </summary>
    public partial class TerrainGenerator
    {
        private readonly List<ResortWork> _resortWork = new List<ResortWork>();

        /// <summary>One chunk's dressing on its way.</summary>
        private sealed class ResortWork
        {
            public TerrainChunk Chunk;
        }

        partial void Resort_AddChunk(TerrainChunk chunk, Vector2Int coord)
        {
            if (chunk == null || !ResortLayout.On(_features)) return;
            double half = _chunkSize * 0.5, minZ = coord.y * (double)_chunkSize - half;
            if (!ResortLayout.Reaches(minZ, minZ + _chunkSize)) return;

            _resortWork.Add(new ResortWork { Chunk = chunk });
        }

        partial void Resort_Continue()
        {
            while (_resortWork.Count > 0 && _resortWork[0].Chunk == null) _resortWork.RemoveAt(0);
            if (_resortWork.Count == 0) return;

            _resortWork.RemoveAt(0);
        }

        partial void Resort_ForgetChunk(TerrainChunk chunk)
        {
            for (int i = _resortWork.Count - 1; i >= 0; i--)
            {
                if (_resortWork[i].Chunk == chunk || _resortWork[i].Chunk == null) _resortWork.RemoveAt(i);
            }
        }
    }
}
