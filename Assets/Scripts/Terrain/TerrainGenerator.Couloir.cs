using System;
using System.Collections.Generic;
using UnityEngine;
using Shredsquatch.Art;
using Shredsquatch.Core;
using Shredsquatch.Player;

namespace Shredsquatch.Terrain
{
    /// <summary>
    /// The couloir's rock walls (CouloirFaces), a gully at a time: both its walls, three faces each, as one
    /// model, one cap collider for the ledges' edges and one smooth solid to slide along. A chunk only notes
    /// its gullies while it is built; the faces are made one a frame on frames that built no chunk, long
    /// before the rider is near. Switches itself off with one warning if it ever throws: the walls are then
    /// the snow's own steps, which nobody rides up either.
    /// </summary>
    public partial class TerrainGenerator
    {
        private readonly List<CouloirWork> _couloirWork = new List<CouloirWork>();
        private readonly List<CouloirGully> _couloirGullies = new List<CouloirGully>();
        private bool _couloirFailed;

        // One gully's walls on a chunk on their way: its faces, then the object, its look and its solid
        private sealed class CouloirWork
        {
            public TerrainChunk Chunk;
            public int Cycle, Gully;
            public Func<double, double, double> Snow;
            public RockFaceArt.Built Built;
            public RockFaceBuilder Face;
            public int Faces;
            public bool Drawn;
        }

        // Notes the gullies whose rock this chunk builds
        private void Couloir_Plan(TerrainChunk chunk, double originX, double originZ)
        {
            if (_couloirFailed) return;

            double half = _chunkSize * 0.5;
            _couloirGullies.Clear();
            CouloirFaces.GulliesOf(_seed, originX - half, originX + half, originZ - half, originZ + half, _couloirGullies);
            for (int i = 0; i < _couloirGullies.Count; i++)
            {
                _couloirWork.Add(new CouloirWork { Chunk = chunk, Cycle = _couloirGullies[i].Cycle, Gully = _couloirGullies[i].Index });
            }
        }

        // One step of the first waiting gully. False when there is nothing to do
        private bool Couloir_Continue()
        {
            if (_couloirFailed) return false;

            try
            {
                while (_couloirWork.Count > 0 && _couloirWork[0].Chunk == null) _couloirWork.RemoveAt(0);
                if (_couloirWork.Count == 0) return false;

                if (_couloirWork[0].Built == null) Couloir_NearestFirst();
                CouloirWork work = _couloirWork[0];
                if (work.Faces < 2 * CouloirFaces.Tiers)
                {
                    Couloir_AddFace(work);
                    work.Faces++;
                }
                else if (work.Face == null)
                {
                    work.Face = RockFaceBuilder.Begin(work.Built, work.Chunk);
                    if (work.Face == null) _couloirWork.RemoveAt(0);
                }
                else if (!work.Drawn)
                {
                    work.Face.Draw(work.Built, SnowMaterial, PlainMaterial);
                    double half = _chunkSize * 0.5, middle = work.Chunk.ChunkCoord.y * (double)_chunkSize;
                    work.Face.gameObject.AddComponent<CouloirSight>().Watch(_seed, work.Cycle, work.Gully, middle - half, middle + half);
                    work.Drawn = true;
                }
                else
                {
                    // Judged by the speed into it, as the lodge's walls: a rider who only brushes it slides along
                    work.Face.AddSolid(work.Built);
                    work.Face.gameObject.AddComponent<LodgeWall>();
                    _couloirWork.RemoveAt(0);
                }
                return true;
            }
            catch (Exception ex)
            {
                _couloirFailed = true;
                _couloirWork.Clear();
                Debug.LogWarning("[TerrainGenerator] The couloir's rock switched off: " + ex.Message);
                return false;
            }
        }

        // Before a gully is begun: the one nearest the rider goes first. A kept run goes on in the middle of the couloir, with all of its gullies waiting.
        private void Couloir_NearestFirst()
        {
            if (_player == null || _couloirWork.Count < 2) return;

            double x = _player.position.x, z = CourseOrigin.CourseZ(_player.position.z);
            int first = 0;
            double least = double.MaxValue;
            for (int i = 0; i < _couloirWork.Count; i++)
            {
                TerrainChunk chunk = _couloirWork[i].Chunk;
                if (chunk == null) continue;

                double row = chunk.ChunkCoord.y * (double)_chunkSize, half = _chunkSize * 0.5, at = Math.Clamp(z, row - half, row + half);
                double centre = CourseMap.GullyCentreX(_seed, _couloirWork[i].Cycle, _couloirWork[i].Gully, at);
                double away = (centre - x) * (centre - x) + (at - z) * (at - z);
                if (away >= least) continue;
                least = away;
                first = i;
            }
            (_couloirWork[0], _couloirWork[first]) = (_couloirWork[first], _couloirWork[0]);
        }

        // Whether some of a chunk's walls are still to be built
        private bool Couloir_IsWaiting(TerrainChunk chunk)
        {
            for (int i = 0; i < _couloirWork.Count; i++)
            {
                if (_couloirWork[i].Chunk == chunk) return true;
            }
            return false;
        }

        // The next of the gully's six faces: the left wall's from the floor up, then the right one's
        private void Couloir_AddFace(CouloirWork work)
        {
            TerrainChunk chunk = work.Chunk;
            if (work.Built == null)
            {
                work.Built = new RockFaceArt.Built
                {
                    Model = new ArtModel { Name = "CouloirRock_" + chunk.ChunkCoord.x + "_" + chunk.ChunkCoord.y + "_" + work.Gully }
                };
                work.Snow = Couloir_Snow(chunk);
            }

            int side = work.Faces < CouloirFaces.Tiers ? -1 : 1, tier = 1 + work.Faces % CouloirFaces.Tiers;
            double originX = chunk.ChunkCoord.x * (double)_chunkSize, originZ = chunk.ChunkCoord.y * (double)_chunkSize;
            double half = _chunkSize * 0.5;
            RockFaceSpec spec = CouloirFaces.Line(_seed, work.Cycle, work.Gully, side, tier, originZ - half, originZ + half,
                originX, originZ, work.Snow, LightTreeLine, SnowTunnelLayout.On(_features));
            if (spec == null) return;

            spec.OriginY = CourseOrigin.CourseY(chunk.transform.position.y);
            int cycle = work.Cycle, gully = work.Gully;
            if (tier == 1) spec.Drift = (x, z) => (float)ScreeLayout.DriftShare(_seed, _features, cycle, gully, side, originZ + z);
            CouloirFaces.AddTo(work.Built, spec, work.Cycle, work.Gully, side, tier);
        }

        // The drawn snow as it was before the tunnels through the ridges were cut out of it: what the rock stands on, and what hides its back
        private Func<double, double, double> Couloir_Snow(TerrainChunk chunk)
        {
            double originX = chunk.ChunkCoord.x * (double)_chunkSize, originZ = chunk.ChunkCoord.y * (double)_chunkSize;
            var snow = new DrawnSnow(originX, originZ, VertexSpacing, chunk.SampleSurfaceHeight(0f, 0f) + SnowTunnelThrough.CutAt(_seed, _features, originX, originZ),
                (x, z) => CourseOrigin.CourseY(ModelledGroundHeight((float)x, CourseOrigin.WorldZ(z))) + SnowTunnelThrough.CutAt(_seed, _features, x, z));
            return snow.At;
        }

        private void Couloir_Forget(TerrainChunk chunk)
        {
            for (int i = _couloirWork.Count - 1; i >= 0; i--)
            {
                if (_couloirWork[i].Chunk == chunk || _couloirWork[i].Chunk == null) _couloirWork.RemoveAt(i);
            }
        }
    }
}
