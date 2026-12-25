using System.Collections.Generic;
using UnityEngine;
using Shredsquatch.Art;
using Shredsquatch.Tricks;

namespace Shredsquatch.Terrain
{
    /// <summary>
    /// The mine shafts' share of building a chunk (BigRideLayout, MineShaft). Each part of a shaft belongs to the chunk it begins
    /// in: its solids are made with the chunk, its models on frames that built none, a step a frame. The two
    /// rails belong to the chunk they begin in and come first; when both are whole each piece of one is told of the piece beside
    /// it (GrindSurface.Twin), which is what a rider who slips toward it is caught by. A fault switches the mines off (BigRides_Fail).
    /// </summary>
    public partial class TerrainGenerator
    {
        private readonly List<MineWork> _mineWork = new List<MineWork>();

        /// <summary>What is still to be made for one chunk: the rails of a shaft, or the models of its parts.</summary>
        private sealed class MineWork
        {
            public TerrainChunk Chunk;
            public RailLineBuilder.Job Left, Right;

            public MineShaft Shaft;
            public MineShaftBuilder Builder;
            public int Part;
            public bool Inside;
            public ArtModel Model;
        }

        partial void Mine_AddChunk(TerrainChunk chunk, Vector2Int coord, in BigRide ride)
        {
            double originX = coord.x * (double)_chunkSize, originZ = coord.y * (double)_chunkSize, half = _chunkSize * 0.5;
            if (ride.X < originX - half || ride.X >= originX + half) return;

            // The chunk's own stretch of the strip
            double top = originZ - half - ride.Z, bottom = originZ + half - ride.Z;
            MineShaft shaft = null;
            if (MineShaftShape.RailFrom >= top && MineShaftShape.RailFrom < bottom)
            {
                shaft = new MineShaft(in ride, RockFaces_Snow(chunk), originX, originZ);
                _mineWork.Add(new MineWork
                {
                    Chunk = chunk,
                    Left = new RailLineBuilder.Job(chunk.transform, shaft.Rail(-1, LightTreeLine), SnowMaterial, PlainMaterial),
                    Right = new RailLineBuilder.Job(chunk.transform, shaft.Rail(1, LightTreeLine), SnowMaterial, PlainMaterial)
                });
            }

            for (int part = 0; part < MineShaft.Parts; part++)
            {
                MineShaft.PartOf(part, out _, out double from, out _);
                if (from < top || from >= bottom) continue;

                if (shaft == null) shaft = new MineShaft(in ride, RockFaces_Snow(chunk), originX, originZ);
                MineShaftBuilder builder = MineShaftBuilder.Begin(shaft, part, chunk);
                _mineWork.Add(new MineWork { Chunk = chunk, Shaft = shaft, Builder = builder, Part = part });
            }
        }

        partial void Mine_Continue()
        {
            if (_mineWork.Count == 0) return;

            MineWork work = _mineWork[0];
            if (work.Chunk == null || !(work.Left != null ? Mine_Rails(work) : Mine_Models(work))) _mineWork.RemoveAt(0);
        }

        // One piece of the left rail, then of the right one; false once both are whole and joined
        private static bool Mine_Rails(MineWork work)
        {
            if (work.Left.Step() || work.Right.Step()) return true;

            List<GrindSurface> left = work.Left.Pieces, right = work.Right.Pieces;
            for (int i = 0; i < left.Count && i < right.Count; i++)
            {
                if (left[i] == null || right[i] == null) continue;
                left[i].Twin = right[i];
                right[i].Twin = left[i];
            }
            return false;
        }

        // A model, then drawing it: the outside, then the inside of a part that has one; false once there is no more
        private bool Mine_Models(MineWork work)
        {
            if (work.Builder == null) return false;

            if (work.Model == null)
            {
                work.Model = work.Inside ? MineShaftArt.Inner(work.Shaft, work.Part, LightTreeLine) : MineShaftArt.Outer(work.Shaft, work.Part, LightTreeLine);
                return work.Model != null;
            }

            work.Builder.Draw(work.Model, SnowMaterial, PlainMaterial, work.Inside, LightTreeLine);
            work.Model = null;
            if (work.Inside) return false;
            work.Inside = true;
            return true;
        }

        partial void Mine_ForgetChunk(TerrainChunk chunk)
        {
            for (int i = _mineWork.Count - 1; i >= 0; i--)
            {
                if (_mineWork[i].Chunk == chunk || _mineWork[i].Chunk == null) _mineWork.RemoveAt(i);
            }
        }
    }
}
