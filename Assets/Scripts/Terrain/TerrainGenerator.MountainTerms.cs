using System;
using System.Collections.Generic;
using UnityEngine;
using Shredsquatch.Art;
using Shredsquatch.Procedural;

namespace Shredsquatch.Terrain
{
    /// <summary>
    /// The cornices over the couloir's left walls, and the loose stones on its scree and on the moraine below the glacier (MountainTermArt). A chunk's own
    /// frame only asks whether it has any; frames that built no chunk then make them, a chunk's cornices in one and its stones in another. Things to look at:
    /// nothing here is solid or casts a shadow. A fault switches all of it off with one warning.
    /// </summary>
    public partial class TerrainGenerator
    {
        /// <summary>Metres. A cornice is seen before a rider comes in under it; stones are too small to be missed further off.</summary>
        private const float CorniceShowDistance = 420f, CorniceShowDistanceLight = 260f, StonesShowDistance = 300f, StonesShowDistanceLight = 180f;

        private readonly List<MountainTermWork> _mountainTermWork = new List<MountainTermWork>();
        private readonly List<CouloirGully> _corniceGullies = new List<CouloirGully>();
        private readonly List<ScreeLayout.Fan> _screeFans = new List<ScreeLayout.Fan>();
        private bool _mountainTermsFailed;

        // A chunk's cornices or its stones, still to be drawn
        private struct MountainTermWork
        {
            public TerrainChunk Chunk;
            public bool Cornice;
        }

        partial void MountainTerms_AddChunk(TerrainChunk chunk, Vector2Int coord)
        {
            if (_mountainTermsFailed || chunk == null || _features == null || !_features.Enabled || !_features.Sections) return;

            try
            {
                double originX = coord.x * (double)_chunkSize, originZ = coord.y * (double)_chunkSize, half = _chunkSize * 0.5;
                if (originZ + half <= CourseMap.HighCountryZ) return;

                bool cornice = false, stones = false;
                for (int cycle = Math.Max(0, CourseMap.CycleOf(originZ - half)); cycle <= CourseMap.CycleOf(originZ + half); cycle++)
                {
                    double couloir = CourseMap.SectionStart(CourseSection.Couloir, cycle);
                    cornice |= originZ - half < couloir + MountainTermArt.CorniceTo && originZ + half > couloir + MountainTermArt.CorniceFrom;
                    double ice = GlacierLayout.FieldEnd(_seed, cycle);
                    stones |= MoraineLayout.Enabled(_features) && originZ - half < ice + MoraineLayout.To && originZ + half > ice + MoraineLayout.From;
                }
                if (!stones)
                {
                    _screeFans.Clear();
                    ScreeLayout.InRect(_seed, _features, originX - half, originZ - half, originX + half, originZ + half, _screeFans);
                    stones = _screeFans.Count > 0;
                }
                if (cornice) _mountainTermWork.Add(new MountainTermWork { Chunk = chunk, Cornice = true });
                if (stones) _mountainTermWork.Add(new MountainTermWork { Chunk = chunk });
            }
            catch (Exception ex)
            {
                MountainTerms_Fail(ex);
            }
        }

        // One chunk's cornices or stones, on a frame that built no chunk
        partial void MountainTerms_Continue()
        {
            if (_mountainTermsFailed || _mountainTermWork.Count == 0) return;

            ArtModel model = null;
            try
            {
                // A cornice waits for the wall it hangs from
                int next = 0;
                while (next < _mountainTermWork.Count && _mountainTermWork[next].Cornice && Couloir_IsWaiting(_mountainTermWork[next].Chunk)) next++;
                if (next == _mountainTermWork.Count) return;

                MountainTermWork work = _mountainTermWork[next];
                _mountainTermWork.RemoveAt(next);
                TerrainChunk chunk = work.Chunk;
                if (chunk == null) return;

                bool light = LightTreeLine;
                model = new ArtModel { Name = (work.Cornice ? "Cornice_" : "LooseStones_") + chunk.ChunkCoord.x + "_" + chunk.ChunkCoord.y };
                if (work.Cornice) MountainTerms_AddCornices(model, chunk, light);
                else MountainTerms_AddStones(model, chunk, light);
                if (model.TriangleCount == 0) return;

                float shown = work.Cornice ? (light ? CorniceShowDistanceLight : CorniceShowDistance) : light ? StonesShowDistanceLight : StonesShowDistance;
                GroundDetail look = GroundDetail.Build(model, SnowMaterial, PlainMaterial, chunk.gameObject.layer, shown, false);
                if (look == null) return;
                look.gameObject.name = work.Cornice ? "Cornice" : "LooseStones";
                chunk.AdoptObject(look.gameObject, Vector3.zero, Quaternion.identity);
            }
            catch (Exception ex)
            {
                MountainTerms_Fail(ex);
            }
            finally
            {
                model?.Release();
            }
        }

        // The left walls of the gullies whose rock this chunk builds
        private void MountainTerms_AddCornices(ArtModel model, TerrainChunk chunk, bool light)
        {
            double originX = chunk.ChunkCoord.x * (double)_chunkSize, originZ = chunk.ChunkCoord.y * (double)_chunkSize, half = _chunkSize * 0.5;
            Func<double, double, double> snow = RockFaces_Snow(chunk);
            _corniceGullies.Clear();
            CouloirFaces.GulliesOf(_seed, originX - half, originX + half, originZ - half, originZ + half, _corniceGullies);
            for (int i = 0; i < _corniceGullies.Count; i++)
            {
                CouloirGully gully = _corniceGullies[i];
                if (!MountainTermArt.TryCornice(_seed, gully.Cycle, gully.Index, out double from, out double to)) continue;
                double minZ = Math.Max(from, originZ - half), maxZ = Math.Min(to, originZ + half);
                if (maxZ <= minZ) continue;
                RockFaceSpec wall = CouloirFaces.Line(_seed, gully.Cycle, gully.Index, -1, 1, minZ, maxZ, originX, originZ, snow, light);
                MountainTermArt.AddCornice(model, wall, minZ, maxZ, from, to, light);
            }
        }

        private void MountainTerms_AddStones(ArtModel model, TerrainChunk chunk, bool light)
        {
            double originX = chunk.ChunkCoord.x * (double)_chunkSize, originZ = chunk.ChunkCoord.y * (double)_chunkSize, half = _chunkSize * 0.5;
            Func<double, double, double> snow = RockFaces_Snow(chunk);
            MountainTermArt.AddMoraineStones(model, _seed, _features, originX - half, originZ - half, originX + half, originZ + half, originX, originZ, snow, light);
            _screeFans.Clear();
            ScreeLayout.InRect(_seed, _features, originX - half, originZ - half, originX + half, originZ + half, _screeFans);
            for (int i = 0; i < _screeFans.Count; i++)
            {
                ScreeLayout.Fan fan = _screeFans[i];
                MountainTermArt.AddScree(model, _seed, in fan, originX, originZ, snow, light);
            }
        }

        // Drops what was still to be drawn for a chunk that is going away (what it has is its own)
        partial void MountainTerms_ForgetChunk(TerrainChunk chunk)
        {
            for (int i = _mountainTermWork.Count - 1; i >= 0; i--)
            {
                if (_mountainTermWork[i].Chunk == chunk || _mountainTermWork[i].Chunk == null) _mountainTermWork.RemoveAt(i);
            }
        }

        private void MountainTerms_Fail(Exception ex)
        {
            _mountainTermsFailed = true;
            _mountainTermWork.Clear();
            Debug.LogWarning("[TerrainGenerator] Cornices and loose stones switched off: " + ex.Message);
        }
    }
}
