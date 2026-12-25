using System;
using System.Collections.Generic;
using UnityEngine;

namespace Shredsquatch.Terrain
{
    /// <summary>
    /// The snow over the tunnels that go through the couloir's ridges (SnowTunnelLid): a small mesh of the chunk's own snow, shaded and coloured as if nothing
    /// had been cut away under it, and ground to ride. It is made with the chunk, for there is a hole in the mountain without it.
    /// </summary>
    public partial class TerrainGenerator
    {
        private const string SnowTunnelLidName = "SnowTunnelLid";

        private readonly List<(int X, int Y)> _snowTunnelLid = new List<(int X, int Y)>();
        private float[,] _snowTunnelCut;
        private float[] _snowTunnelTint;
        private bool _snowTunnelLidsFailed;

        private void SnowTunnels_AddLid(TerrainChunk chunk, Vector2Int coord, float[,] apronMap)
        {
            if (_snowTunnelLidsFailed || !SnowTunnelLayout.On(_features) || !(_heightMultiplier > 0f)) return;

            try
            {
                double half = _chunkSize * 0.5, middle = coord.y * (double)_chunkSize;
                if (CourseMap.SectionAt(middle - half) != CourseSection.Couloir && CourseMap.SectionAt(middle + half) != CourseSection.Couloir) return;

                int size = _chunkResolution + 2;
                if (_snowTunnelCut == null || _snowTunnelCut.GetLength(0) != size) _snowTunnelCut = new float[size, size];
                double spacing = VertexSpacing, firstX = coord.x * (double)_chunkSize - half - spacing, firstZ = middle - half - spacing;
                if (!SnowTunnelLid.Cut(_seed, _features, firstX, firstZ, spacing, _snowTunnelCut)) return;
                _snowTunnelLid.Clear();
                SnowTunnelLid.Squares(_seed, firstX, firstZ, spacing, _snowTunnelCut, _snowTunnelLid);
                if (_snowTunnelLid.Count == 0) return;

                // The mountain as it was
                var whole = new float[size, size];
                for (int x = 0; x < size; x++) for (int y = 0; y < size; y++) whole[x, y] = apronMap[x, y] + _snowTunnelCut[x, y] / _heightMultiplier;
                SnowTunnels_PutLid(chunk, coord, whole, spacing);
            }
            catch (Exception ex)
            {
                _snowTunnelLidsFailed = true;
                Debug.LogWarning("[TerrainGenerator] The snow over the couloir's tunnels switched off: " + ex.Message);
            }
        }

        private void SnowTunnels_PutLid(TerrainChunk chunk, Vector2Int coord, float[,] whole, double spacing)
        {
            Vector3[] slopes = chunk.ComputeApronNormals(whole, _chunkResolution, _chunkResolution, _heightMultiplier, null);
            bool tinted = _tintMaterial != null && !_tintFailed;
            if (tinted)
            {
                int count = _chunkResolution * _chunkResolution;
                if (_snowTunnelTint == null || _snowTunnelTint.Length != 2 * count) _snowTunnelTint = new float[2 * count];
                GroundTint.Build(_seed, _features, coord.x, coord.y, _chunkSize, whole, _heightMultiplier, _tintGrove, _snowTunnelTint, true);
            }

            var known = new Dictionary<int, int>();
            var points = new List<Vector3>();
            var normals = new List<Vector3>();
            var uvs = new List<Vector2>();
            var triangles = new List<int>(_snowTunnelLid.Count * 6);
            float edge = _chunkSize * -0.5f;
            int Corner(int x, int y)
            {
                int v = y * _chunkResolution + x;
                if (known.TryGetValue(v, out int at)) return at;
                known.Add(v, at = points.Count);
                points.Add(new Vector3(edge + x * (float)spacing, whole[x + 1, y + 1] * _heightMultiplier, edge + y * (float)spacing));
                normals.Add(slopes[v]);
                uvs.Add(tinted ? new Vector2(_snowTunnelTint[2 * v], _snowTunnelTint[2 * v + 1]) : new Vector2(GroundTint.PlainU, GroundTint.PlainV));
                return at;
            }

            // Cut in two the way the chunk's own squares are
            foreach ((int x, int y) in _snowTunnelLid)
            {
                int a = Corner(x, y), b = Corner(x + 1, y), c = Corner(x, y + 1), d = Corner(x + 1, y + 1);
                triangles.Add(a);
                triangles.Add(c);
                triangles.Add(d);
                triangles.Add(d);
                triangles.Add(b);
                triangles.Add(a);
            }

            var mesh = new Mesh { name = SnowTunnelLidName };
            mesh.SetVertices(points);
            mesh.SetNormals(normals);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateBounds();

            GameObject lid = SnowTunnelBodies.Lid(SnowTunnelLidName, mesh, ChunkGroundMaterial(), chunk.gameObject.layer);
            chunk.AdoptObject(lid, Vector3.zero, Quaternion.identity);
        }
    }
}
