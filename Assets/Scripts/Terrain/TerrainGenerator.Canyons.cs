using System;
using System.Collections.Generic;
using UnityEngine;
using Shredsquatch.Art;
using Shredsquatch.Core;
using Shredsquatch.Player;

namespace Shredsquatch.Terrain
{
    /// <summary>
    /// The canyons' rock and dressing on a chunk (CanyonFaces, CanyonArt; the cut itself is in the snow already). A chunk only notes
    /// the part of a canyon that is its own while it is built, and has the edge of the lip marked for take-offs. Frames that built no chunk then make the
    /// two walls, what stands between them, the solids and the model, a step a frame: the chunk is loaded half a
    /// kilometre before the rider is near, and until then the snow's own steps hold the sides. An exception reaches
    /// BigRides_Fail, which switches the canyons' rock off with one warning.
    /// </summary>
    public partial class TerrainGenerator
    {
        private const string CanyonRockName = "CanyonRock";

        private readonly List<CanyonWork> _canyonWork = new List<CanyonWork>();

        // One canyon's part of a chunk on its way
        private sealed class CanyonWork
        {
            public TerrainChunk Chunk;
            public BigRide Ride;
            public Func<double, double, double> Snow;
            public RockFaceArt.Built Built;
            public RockFaceBuilder Face;
            public int Step;
        }

        partial void Canyon_AddChunk(TerrainChunk chunk, Vector2Int coord, in BigRide ride)
        {
            // A canyon belongs to the chunks its middle line lies in: where its strip reaches over into the ones beside them, those have only the snow
            double originX = coord.x * (double)_chunkSize, originZ = coord.y * (double)_chunkSize, half = _chunkSize * 0.5;
            if (ride.X < originX - half || ride.X >= originX + half) return;
            _canyonWork.Add(new CanyonWork { Chunk = chunk, Ride = ride });

            // The lip in the middle of the mouth, on the chunk it lies in
            double lipZ = ride.Z + CanyonShape.LipV;
            if (lipZ < originZ - half || lipZ >= originZ + half) return;

            var root = new GameObject("CanyonLip");
            chunk.AdoptObject(root, new Vector3((float)(ride.X - originX), (float)RockFaces_Snow(chunk)(ride.X, lipZ), (float)(lipZ - originZ)), Quaternion.identity);
            ParkFeatureBuilder.AddTakeoffZone(root.transform, new TakeoffSpec
            {
                Ramp = JumpController.RampType.MediumRamp, Lip = Vector3.zero, DeckAngle = 0f, DeckLength = (float)CliffStep.Cell,
                Width = (float)(2 * CanyonShape.LipHalf), BandLength = 1f, NoStripe = true, NoBand = true
            }, GetParkMaterials());
        }

        partial void Canyon_Continue()
        {
            while (_canyonWork.Count > 0 && _canyonWork[0].Chunk == null) _canyonWork.RemoveAt(0);
            if (_canyonWork.Count == 0) return;

            CanyonWork work = _canyonWork[0];
            TerrainChunk chunk = work.Chunk;
            double originX = chunk.ChunkCoord.x * (double)_chunkSize, originZ = chunk.ChunkCoord.y * (double)_chunkSize, half = _chunkSize * 0.5;
            switch (work.Step++)
            {
                case 0:
                case 1:
                    if (work.Built == null)
                    {
                        work.Built = new RockFaceArt.Built
                        {
                            Model = new ArtModel { Name = CanyonRockName + "_" + chunk.ChunkCoord.x + "_" + chunk.ChunkCoord.y }
                        };
                        work.Snow = RockFaces_Snow(chunk);
                    }
                    RockFaceSpec spec = CanyonFaces.Line(in work.Ride, work.Step == 1 ? -1 : 1, originZ - half, originZ + half, originX, originZ, work.Snow, LightTreeLine);
                    if (spec == null) return;
                    spec.OriginY = CourseOrigin.CourseY(chunk.transform.position.y);
                    CanyonFaces.AddTo(work.Built, spec);
                    return;

                case 2:
                    CanyonArt.AddTo(work.Built, in work.Ride, originZ - half, originZ + half, originX, originZ, work.Snow, LightTreeLine);
                    return;

                case 3:
                    // What is ridden on and against first; judged by the speed into it, as the couloir's walls
                    // (its cap is the top of something built: whatever looks for the snow looks through the bridges to the floor)
                    work.Face = RockFaceBuilder.Begin(work.Built, chunk, true);
                    if (work.Face == null)
                    {
                        _canyonWork.RemoveAt(0);
                        return;
                    }
                    work.Face.gameObject.name = CanyonRockName;
                    work.Face.AddSolid(work.Built);
                    work.Face.gameObject.AddComponent<LodgeWall>();
                    return;

                default:
                    _canyonWork.RemoveAt(0);
                    work.Face.Draw(work.Built, SnowMaterial, PlainMaterial);
                    return;
            }
        }

        partial void Canyon_ForgetChunk(TerrainChunk chunk)
        {
            for (int i = _canyonWork.Count - 1; i >= 0; i--)
            {
                if (_canyonWork[i].Chunk == chunk || _canyonWork[i].Chunk == null) _canyonWork.RemoveAt(i);
            }
        }
    }
}
