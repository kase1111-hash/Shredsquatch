using System.Collections.Generic;
using UnityEngine;
using Shredsquatch.Art;
using Shredsquatch.Player;
using Shredsquatch.Procedural;
using Shredsquatch.Tricks;

namespace Shredsquatch.Terrain
{
    /// <summary>
    /// The mine shafts' share of building a chunk (BigRideLayout, MineShaft). Each part of a shaft belongs to the chunk it begins
    /// in: its solids are made with the chunk, its models on frames that built none, a step a frame. The mountain over it (MineMountain) is
    /// made whole by the chunk its first metre is in, before anything else that waits: its solid first, then its model and its meshes. The two
    /// rails belong to the chunk they begin in and come first; when both are whole each piece of one is told of the piece beside
    /// it (GrindSurface.Twin), which is what a rider who slips toward it is caught by. A fault switches the mines off (BigRides_Fail).
    /// </summary>
    public partial class TerrainGenerator
    {
        private readonly List<MineWork> _mineWork = new List<MineWork>();

        /// <summary>What is still to be made for one chunk: the rails of a shaft, the models of its parts, or the mountain over it.</summary>
        private sealed class MineWork
        {
            public TerrainChunk Chunk;
            public RailLineBuilder.Job Left, Right;

            public MineShaft Shaft;
            public MineShaftBuilder Builder;
            public int Part;
            public bool Inside;
            public ArtModel Model;

            public bool IsMountain, Modelled, Begun;
            public RockFaceArt.Built Mountain;
            public RockFaceBuilder Face;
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

                // Before all that waits, but for what is half made
                if (part == 0) _mineWork.Insert(_mineWork[0].Begun ? 1 : 0, new MineWork { Chunk = chunk, Shaft = shaft, IsMountain = true });
            }
        }

        partial void Mine_Continue()
        {
            if (_mineWork.Count == 0) return;

            MineWork work = _mineWork[0];
            work.Begun = true;
            if (work.Chunk == null || !(work.IsMountain ? Mine_Mountain(work) : work.Left != null ? Mine_Rails(work) : Mine_Models(work))) _mineWork.RemoveAt(0);
        }

        // What there is of the mountain to ride against, then its model, then drawing it, as a great rock (TerrainGenerator.GreatRocks); false once it is whole
        private bool Mine_Mountain(MineWork work)
        {
            if (work.Mountain == null)
            {
                work.Mountain = MineMountainArt.Body("MineMountain", in work.Shaft.Ride, work.Shaft);
                work.Face = RockFaceBuilder.Begin(work.Mountain, work.Chunk, true);
                if (work.Face == null) return false;

                // Judged by the speed into it, as any rock is: a rider who only brushes it slides along
                work.Face.gameObject.name = "MineMountain";
                work.Face.gameObject.AddComponent<LodgeWall>();
                work.Face.AddSolid(work.Mountain);
                return true;
            }
            if (work.Face == null) return false;

            if (!work.Modelled)
            {
                MineMountainArt.Look(work.Mountain, in work.Shaft.Ride, work.Shaft, LightTreeLine);
                work.Modelled = true;
                return true;
            }

            GroundDetail look = GroundDetail.Build(work.Mountain.Model, SnowMaterial, PlainMaterial, work.Face.gameObject.layer,
                LightTreeLine ? GreatRockShowDistanceLight : GreatRockShowDistance, !LightTreeLine);
            work.Mountain.Model.Release();
            if (look != null) look.transform.SetParent(work.Face.transform, false);
            return false;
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
            work.Model.Release();
            work.Model = null;
            if (work.Inside) return false;
            work.Inside = true;
            return true;
        }

        partial void Mine_ForgetChunk(TerrainChunk chunk)
        {
            for (int i = _mineWork.Count - 1; i >= 0; i--)
            {
                if (_mineWork[i].Chunk != chunk && _mineWork[i].Chunk != null) continue;
                _mineWork[i].Model?.Release();
                _mineWork[i].Mountain?.Model.Release();
                _mineWork.RemoveAt(i);
            }
        }
    }
}
