using System;
using System.Collections.Generic;
using UnityEngine;
using Shredsquatch.Art;
using Shredsquatch.Player;
using Shredsquatch.Procedural;
using Shredsquatch.Rendering;

namespace Shredsquatch.Terrain
{
    /// <summary>
    /// What hangs and stands in the ice river's tunnel: icicles, ribs and frozen falls (IcicleLayout, IcicleArt), and the clear blue ice
    /// a rider dodges (ClearIceLayout, ClearIceArt). A chunk's own frame builds what can be ridden into and lays the coins under the arches; frames that
    /// built no chunk then draw it, IciclePiece metres of the tunnel at a time. A river's things all belong to the chunk its lane's middle
    /// is in. The icicles that fall are IcicleDirector's. A fault switches all of it off with one warning.
    /// </summary>
    public partial class TerrainGenerator
    {
        /// <summary>Metres of tunnel in one piece, and how far off it is drawn: under the ice the haze has it by then. Less far on light settings.</summary>
        private const float IciclePiece = 64f, IcicleShowDistance = 210f, IcicleShowDistanceLight = 140f;

        private const string ClearIceName = "ClearIce";

        private readonly List<IcicleWork> _icicleWork = new List<IcicleWork>();
        private readonly List<ClearIce> _clearIce = new List<ClearIce>();
        private bool _iciclesFailed;

        // One piece of a tunnel still to be drawn
        private sealed class IcicleWork
        {
            public TerrainChunk Chunk;
            public int Cycle, Lane;
            public float From, To;
            public Func<double, double, double> Snow;
        }

        // The rivers whose middle runs through this chunk: their clear ice to ride into now, and the rest queued
        private void Icicles_AddChunk(TerrainChunk chunk, Vector2Int coord)
        {
            if (_iciclesFailed || chunk == null || !IceRiverLayout.On(_features)) return;

            double originX = coord.x * (double)_chunkSize, originZ = coord.y * (double)_chunkSize, half = _chunkSize * 0.5;
            if (!IceRiverLayout.Reaches(originZ - half, originZ + half)) return;

            try
            {
                Func<double, double, double> snow = null;
                for (int cycle = Math.Max(0, CourseMap.CycleOf(originZ - half)); cycle <= CourseMap.CycleOf(originZ + half); cycle++)
                {
                    double from = Math.Max(originZ - half - IceRiverLayout.Start(cycle), IcicleLayout.HangFrom - 2), to = Math.Min(originZ + half - IceRiverLayout.Start(cycle), IcicleLayout.HangTo + 1);
                    if (from >= to) continue;
                    for (int lane = IceRiverLayout.LaneOf(originX - half); lane <= IceRiverLayout.LaneOf(originX + half); lane++)
                    {
                        double middle = lane * IceRiverLayout.LanePitch;
                        if (middle < originX - half || middle >= originX + half) continue;
                        if (snow == null) snow = RockFaces_Snow(chunk);
                        Icicles_AddSolids(chunk, cycle, lane, from, to, originX, originZ, snow);
                        for (double v = from; v < to - 0.01; v += IciclePiece)
                        {
                            _icicleWork.Add(new IcicleWork { Chunk = chunk, Cycle = cycle, Lane = lane, From = (float)v, To = (float)Math.Min(to, v + IciclePiece), Snow = snow });
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Icicles_Fail(ex);
            }
        }

        private void Icicles_AddSolids(TerrainChunk chunk, int cycle, int lane, double from, double to, double originX, double originZ, Func<double, double, double> snow)
        {
            Icicles_Between(cycle, lane, from, to);
            if (_clearIce.Count == 0) return;

            var built = new RockFaceArt.Built { Model = new ArtModel { Name = ClearIceName } };
            _cragCoins.Clear();
            for (int i = 0; i < _clearIce.Count; i++)
            {
                ClearIce ice = _clearIce[i];
                ClearIceArt.AddSolids(in ice, originX, originZ, snow, built);
                if (_coinPrefab != null) ClearIceLayout.AddCoins(in ice, _cragCoins);
            }

            // Judged by the speed into it, as the crags are: who only brushes it slides along
            var root = new GameObject(ClearIceName);
            root.layer = chunk.gameObject.layer;
            chunk.AdoptObject(root, Vector3.zero, Quaternion.identity);
            root.AddComponent<LodgeWall>();
            root.AddComponent<RockFaceBuilder>().AddSolid(built);
            Crags_LayCoins(chunk);
        }

        // Fills _clearIce with a tunnel's formations whose middles lie between two places down it
        private void Icicles_Between(int cycle, int lane, double from, double to)
        {
            _clearIce.Clear();
            ClearIce[] all = ClearIceLayout.All(_seed, cycle, lane);
            for (int i = 0; i < all.Length; i++) if (all[i].V >= from && all[i].V < to) _clearIce.Add(all[i]);
        }

        // One piece, on a frame that built no chunk
        private void Icicles_Continue()
        {
            if (_iciclesFailed || _icicleWork.Count == 0) return;

            try
            {
                IcicleWork work = _icicleWork[0];
                _icicleWork.RemoveAt(0);
                TerrainChunk chunk = work.Chunk;
                if (chunk == null) return;

                bool light = LightTreeLine;
                double originX = chunk.ChunkCoord.x * (double)_chunkSize, originZ = chunk.ChunkCoord.y * (double)_chunkSize;
                var model = new ArtModel { Name = "Icicles_" + chunk.ChunkCoord.y + "_" + (int)work.From };
                ArtPart pale = IcicleArt.NewPale(), deep = IcicleArt.NewDeep(), glass = ClearIceArt.NewGlass();
                model.Parts.Add(pale);
                model.Parts.Add(deep);
                model.Parts.Add(glass);
                IcicleArt.AddTunnel(pale, deep, _seed, work.Cycle, work.Lane, work.From, work.To, originX, originZ, work.Snow, light);
                Icicles_Between(work.Cycle, work.Lane, work.From, work.To);
                for (int i = 0; i < _clearIce.Count; i++)
                {
                    ClearIce ice = _clearIce[i];
                    ClearIceArt.Add(in ice, originX, originZ, work.Snow, glass, pale, deep, null, light);
                }
                ClearIceArt.Finish(glass);

                GroundDetail look = GroundDetail.Build(model, SnowMaterial, PlainMaterial, chunk.gameObject.layer, light ? IcicleShowDistanceLight : IcicleShowDistance, false);
                if (look == null) return;
                look.gameObject.name = "Icicles";
                chunk.AdoptObject(look.gameObject, Vector3.zero, Quaternion.identity);

                // Solid blue on light settings: what is seen through costs a weak machine most
                Transform seenThrough = light ? null : look.transform.Find(ClearIceArt.GlassPart);
                if (seenThrough != null) seenThrough.GetComponent<Renderer>().sharedMaterial = ClearIceMaterial.Glass(PlainMaterial);
            }
            catch (Exception ex)
            {
                Icicles_Fail(ex);
            }
        }

        // Drops what was still to be drawn for a chunk that is going away (what it has is its own)
        private void Icicles_ForgetChunk(TerrainChunk chunk)
        {
            for (int i = _icicleWork.Count - 1; i >= 0; i--)
            {
                if (_icicleWork[i].Chunk == chunk || _icicleWork[i].Chunk == null) _icicleWork.RemoveAt(i);
            }
        }

        private void Icicles_Fail(Exception ex)
        {
            _iciclesFailed = true;
            _icicleWork.Clear();
            Debug.LogWarning("[TerrainGenerator] Icicles switched off: " + ex.Message);
        }
    }
}
