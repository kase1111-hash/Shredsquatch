using System;
using System.Collections.Generic;
using UnityEngine;
using Shredsquatch.Art;
using Shredsquatch.Procedural;

namespace Shredsquatch.Terrain
{
    /// <summary>
    /// The ski jumps' (SkiJumpLayout, SkiJumpSite) share in building a chunk, called by the cliff section's
    /// (TerrainGenerator.Cliffs.cs), whose snow has their hills in it. A chunk builds what stands on it, on frames that built no
    /// chunk, a step a frame: first what is ridden and what is solid, with the table's take-off, then the art, then the lamps of
    /// the board. Everything solid is a SoftWall: a rider who looks up at the board is led past, never put down.
    /// </summary>
    public partial class TerrainGenerator
    {
        private readonly List<SkiJumpWork> _skiJumpWork = new List<SkiJumpWork>();
        private readonly List<SkiJumpItem> _skiJumpItems = new List<SkiJumpItem>();

        private enum SkiJumpStep { Solids, Art, Screens }

        private sealed class SkiJumpWork
        {
            public TerrainChunk Chunk;
            public SkiJumpStep Step;
            public List<SkiJumpItem> Items;
            public Func<double, double, float> Ground;
        }

        private void SkiJump_AddChunk(TerrainChunk chunk, double minX, double minZ, double maxX, double maxZ)
        {
            _skiJumpItems.Clear();
            SkiJumpSite.ItemsInRect(_seed, _features, minX, minZ, maxX, maxZ, _skiJumpItems);
            if (_skiJumpItems.Count == 0) return;

            Func<double, double, double> snow = RockFaces_Snow(chunk);
            _skiJumpWork.Add(new SkiJumpWork
            {
                Chunk = chunk, Items = new List<SkiJumpItem>(_skiJumpItems), Ground = (x, z) => (float)snow(x, z)
            });
            _skiJumpItems.Clear();
        }

        // One step of the first waiting chunk; false when none waits
        private bool SkiJump_Continue()
        {
            while (_skiJumpWork.Count > 0 && _skiJumpWork[0].Chunk == null) _skiJumpWork.RemoveAt(0);
            if (_skiJumpWork.Count == 0) return false;

            SkiJumpWork work = _skiJumpWork[0];
            TerrainChunk chunk = work.Chunk;
            double originX = chunk.ChunkCoord.x * (double)_chunkSize, originZ = chunk.ChunkCoord.y * (double)_chunkSize;
            bool light = LightTreeLine;
            switch (work.Step)
            {
                case SkiJumpStep.Solids:
                    work.Step = SkiJumpStep.Art;
                    SkiJumpBodies.Build(chunk, work.Items, originX, originZ, work.Ground, GetParkMaterials());
                    break;

                case SkiJumpStep.Art:
                    work.Step = SkiJumpStep.Screens;
                    SkiJumpArt.Build(work.Items, originX, originZ, work.Ground, light, out ArtModel solids, out ArtModel flat);
                    float show = light ? SkiJumpArt.LightShowDistance : SkiJumpArt.ShowDistance;
                    SkiJump_Draw(chunk, solids, show, !light);
                    SkiJump_Draw(chunk, flat, show, false);
                    break;

                default:
                    _skiJumpWork.RemoveAt(0);
                    for (int i = 0; i < work.Items.Count; i++)
                    {
                        if (work.Items[i].Kind != SkiJumpItemKind.Board) continue;
                        SkiJumpItem board = work.Items[i];
                        var at = new Vector3((float)(board.X - originX), SkiJumpArt.ScreenFoot(in board, work.Ground), (float)(board.Z - originZ) - SkiJumpArt.ScreenOut);
                        chunk.AdoptObject(SkiJumpBoard.Build(PlainMaterial, chunk.gameObject.layer, light).gameObject, at, Quaternion.identity);
                    }
                    break;
            }
            return true;
        }

        private void SkiJump_Draw(TerrainChunk chunk, ArtModel model, float show, bool castShadows)
        {
            GroundDetail detail = GroundDetail.Build(model, SnowMaterial, PlainMaterial, chunk.gameObject.layer, show, castShadows);
            if (detail == null) return;
            chunk.AdoptObject(detail.gameObject, Vector3.zero, Quaternion.identity);
            detail.gameObject.name = model.Name;
        }

        private void SkiJump_ForgetChunk(TerrainChunk chunk)
        {
            for (int i = _skiJumpWork.Count - 1; i >= 0; i--)
            {
                if (_skiJumpWork[i].Chunk == chunk || _skiJumpWork[i].Chunk == null) _skiJumpWork.RemoveAt(i);
            }
        }
    }
}
