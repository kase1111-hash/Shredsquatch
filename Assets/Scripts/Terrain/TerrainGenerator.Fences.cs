using System;
using System.Collections.Generic;
using UnityEngine;
using Shredsquatch.Player;

namespace Shredsquatch.Terrain
{
    /// <summary>
    /// The solid side of the fences along the runs (RunLiningArt's orange fencing, GroundItemsLayout's split
    /// rails). A chunk only keeps where its boxes go; the colliders are made when the rider comes within
    /// FenceNear of the chunk, a few a frame, and taken away once it is left behind, so the mountain
    /// out of reach carries none. They are the chunk's children and go with it. A fault switches the
    /// solid fences off with one warning: the fences are then only looked at.
    /// </summary>
    public partial class TerrainGenerator
    {
        /// <summary>A chunk's fences are solid while the rider is this near its edge (m), and until they are this far from it.</summary>
        private const float FenceNear = 150f, FenceFar = 230f;
        /// <summary>Most boxes made in one frame.</summary>
        private const int FenceBoxesPerFrame = 6;

        private readonly List<FenceWork> _fences = new List<FenceWork>();
        private bool _fencesFailed;

        /// <summary>One chunk's fences of one kind: where they are solid, and the colliders so far.</summary>
        private sealed class FenceWork
        {
            public TerrainChunk Chunk;
            public List<FenceBox> Boxes;
            public FenceMaterial Material;
            public Transform Root;
            public int Made;
        }

        private void Fences_Add(TerrainChunk chunk, List<FenceBox> boxes, FenceMaterial material)
        {
            if (_fencesFailed || chunk == null || boxes == null || boxes.Count == 0) return;
            _fences.Add(new FenceWork { Chunk = chunk, Boxes = boxes, Material = material });
        }

        // Every frame: chunks come and go within reach, and the nearest work still to do gets a few boxes
        private void Fences_Continue()
        {
            if (_fencesFailed || _player == null || _fences.Count == 0) return;

            try
            {
                Vector3 rider = _player.position;
                float half = _chunkSize * 0.5f, nearest = float.MaxValue;
                FenceWork next = null;
                for (int i = 0; i < _fences.Count; i++)
                {
                    FenceWork work = _fences[i];
                    if (work.Chunk == null) continue;
                    Vector3 at = work.Chunk.transform.position;
                    float away = Mathf.Max(Mathf.Abs(rider.x - at.x), Mathf.Abs(rider.z - at.z)) - half;
                    if (away > FenceFar)
                    {
                        if (work.Root != null) Destroy(work.Root.gameObject);
                        work.Root = null;
                        work.Made = 0;
                    }
                    else if (away < FenceNear && work.Made < work.Boxes.Count && away < nearest)
                    {
                        nearest = away;
                        next = work;
                    }
                }
                if (next == null) return;

                if (next.Root == null) next.Root = FenceSolids.Root(next.Chunk.transform, next.Material).transform;
                for (int n = 0; n < FenceBoxesPerFrame && next.Made < next.Boxes.Count; n++)
                {
                    FenceSolids.AddBox(next.Root, next.Boxes[next.Made++]);
                }
            }
            catch (Exception ex)
            {
                _fencesFailed = true;
                _fences.Clear();
                Debug.LogWarning("[TerrainGenerator] Solid fences switched off: " + ex.Message);
            }
        }

        private void Fences_ForgetChunk(TerrainChunk chunk)
        {
            for (int i = _fences.Count - 1; i >= 0; i--)
            {
                if (_fences[i].Chunk == chunk || _fences[i].Chunk == null) _fences.RemoveAt(i);
            }
        }
    }
}
