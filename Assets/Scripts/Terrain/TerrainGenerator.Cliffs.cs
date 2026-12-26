using System;
using System.Collections.Generic;
using UnityEngine;
using Shredsquatch.Art;
using Shredsquatch.Core;
using Shredsquatch.Procedural;

namespace Shredsquatch.Terrain
{
    /// <summary>
    /// The share of the cliff section (CourseSection.Cliffs, CliffSectionLayout) in building a chunk. TerrainGenerator.Sections.cs
    /// calls these three and says when. They run for every chunk of the mountain, so a chunk that does not
    /// reach the section is turned away first. The snow itself is CourseMap's and the long rails come with
    /// everyone's (RailLineLayout). Here a chunk gets its lip's rock (through the queue all rock faces share),
    /// the coins and poles that mark the landing lanes, and the trees, boulders and cabins between them.
    ///
    /// The chunk's own frame only lays its coins and notes its work. The rest waits for frames that
    /// built no chunk, one piece a frame: the trees' models, drawing them, the boulders, cabins and poles, the
    /// one solid of all there is to hit, then CourseTrunksPerFrame trunk capsules a frame. The ski jumps in the last lip's
    /// lanes come first (TerrainGenerator.SkiJump.cs).
    /// </summary>
    public partial class TerrainGenerator
    {
        /// <summary>How far off the fields and the poles are drawn (m), and on the light tree line (LightTreeLine).</summary>
        private const float CliffsShow = 288f, CliffsLightShow = 176f;

        private readonly List<CliffsWork> _cliffsWork = new List<CliffsWork>();
        private readonly List<TerrainFeatures.TrailCoin> _cliffsCoins = new List<TerrainFeatures.TrailCoin>();

        private enum CliffsStep { Trees, DrawTrees, Field, Solid, Trunks }

        /// <summary>One chunk's dressing on its way.</summary>
        private sealed class CliffsWork
        {
            public TerrainChunk Chunk;
            public CliffsStep Step;
            public List<TreeLineTree> Trees = new List<TreeLineTree>();
            public List<CliffBoulder> Boulders = new List<CliffBoulder>();
            public List<CliffCabin> Cabins = new List<CliffCabin>();
            public List<CliffPole> Poles = new List<CliffPole>();
            public TreeLineArt.ChunkTrees Built;
            public CliffFieldArt.Built Field;
            public GameObject Holder;
            public int NextTrunk;
        }

        partial void Cliffs_AddChunk(TerrainChunk chunk, Vector2Int coord)
        {
            if (chunk == null || _features == null || !_features.Enabled || !_features.Sections) return;

            double originX = coord.x * (double)_chunkSize, originZ = coord.y * (double)_chunkSize, half = _chunkSize * 0.5;
            Cliffs_QueueFace(chunk, coord, originX, originZ);
            if (!CourseReaches(CourseSection.Cliffs, originZ - half, originZ + half)) return;

            var work = new CliffsWork { Chunk = chunk };
            double minX = originX - half, minZ = originZ - half, maxX = originX + half, maxZ = originZ + half;
            CliffSectionLayout.PiecesInRect(_seed, _features, minX, minZ, maxX, maxZ, work.Trees, work.Boulders, work.Cabins);
            _cliffsCoins.Clear();
            CliffSectionLayout.MarkersInRect(_seed, _features, minX, minZ, maxX, maxZ, work.Poles, _cliffsCoins);
            if (work.Trees.Count + work.Boulders.Count + work.Cabins.Count + work.Poles.Count > 0) _cliffsWork.Add(work);

            SkiJump_AddChunk(chunk, minX, minZ, maxX, maxZ);

            for (int i = 0; _coinPrefab != null && i < _cliffsCoins.Count; i++)
            {
                float x = (float)(_cliffsCoins[i].X - originX), z = (float)(_cliffsCoins[i].Z - originZ);
                var at = new Vector3(x, chunk.SampleSurfaceHeight(x, z) + Constants.Powerup.CoinLift, z);
                chunk.SpawnObject(_coinPrefab, at, Quaternion.identity, Vector3.one);
                ReserveCoin(chunk, at);
            }
        }

        // The rock of the one lip this chunk builds, from its side to its side
        private void Cliffs_QueueFace(TerrainChunk chunk, Vector2Int coord, double originX, double originZ)
        {
            if (!CliffTerraces.TryGetFaceRow(coord.y, _chunkSize, out int cycle, out int row)) return;

            int first = (int)Math.Round((originX - _chunkSize * 0.5) / CliffTerraces.Cell);
            int last = (int)Math.Round((originX + _chunkSize * 0.5) / CliffTerraces.Cell);
            RockFaces_Queue(chunk, () =>
            {
                Func<double, double, double> snow = RockFaces_Snow(chunk);
                RockFaceSpec spec = CliffTerraces.Face(_seed, cycle, row, first, last, originX, originZ, snow, LightTreeLine);
                RockFaces_SetGround(spec, snow);
                return spec;
            });
        }

        partial void Cliffs_Continue()
        {
            if (SkiJump_Continue()) return;

            while (_cliffsWork.Count > 0 && _cliffsWork[0].Chunk == null) _cliffsWork.RemoveAt(0);
            if (_cliffsWork.Count == 0) return;

            CliffsWork work = _cliffsWork[0];
            TerrainChunk chunk = work.Chunk;
            bool light = LightTreeLine;
            float show = light ? CliffsLightShow : CliffsShow;
            double originX = chunk.ChunkCoord.x * (double)_chunkSize, originZ = chunk.ChunkCoord.y * (double)_chunkSize;
            int layer = chunk.gameObject.layer;

            switch (work.Step)
            {
                case CliffsStep.Trees:
                    work.Step = CliffsStep.DrawTrees;
                    if (work.Trees.Count == 0) break;
                    work.Built = TreeLineArt.Build(work.Trees, originX, originZ, (x, z) => chunk.SampleSurfaceHeight(x, z),
                        light ? TreeLineArt.LowMaxTriangles : TreeLineArt.MaxTriangles, light);
                    break;

                case CliffsStep.DrawTrees:
                    work.Step = CliffsStep.Field;
                    if (work.Built == null) break;
                    chunk.AdoptObject(CourseDetail(work.Built.Canopy, layer, show, !light), Vector3.zero, Quaternion.identity);
                    chunk.AdoptObject(CourseDetail(work.Built.Understorey, layer, show, false), Vector3.zero, Quaternion.identity);
                    break;

                case CliffsStep.Field:
                    work.Step = CliffsStep.Solid;
                    work.Field = CliffFieldArt.Build(work.Boulders, work.Cabins, work.Poles, originX, originZ,
                        (x, z) => chunk.SampleSurfaceHeight((float)(x - originX), (float)(z - originZ)));
                    chunk.AdoptObject(CourseDetail(work.Field.Field, layer, show, !light), Vector3.zero, Quaternion.identity);
                    chunk.AdoptObject(CourseDetail(work.Field.Markers, layer, show, false), Vector3.zero, Quaternion.identity);
                    break;

                case CliffsStep.Solid:
                    work.Step = CliffsStep.Trunks;
                    CliffFieldSolid.Build(work.Field, chunk);
                    work.Field = null;
                    break;

                default:
                    if (!Cliffs_AddTrunks(work, CourseTrunksPerFrame)) _cliffsWork.RemoveAt(0);
                    break;
            }
        }

        // Up to budget of the chunk's trunk capsules, on one object tagged Rock. False once there are no more
        private static bool Cliffs_AddTrunks(CliffsWork work, int budget)
        {
            List<ForestArt.Trunk> trunks = work.Built?.Trunks;
            if (trunks == null || work.NextTrunk >= trunks.Count) return false;

            if (work.Holder == null)
            {
                work.Holder = new GameObject("CliffTrunks") { tag = "Rock" };
                int obstacles = LayerMask.NameToLayer("Obstacles");
                if (obstacles >= 0) work.Holder.layer = obstacles;
                work.Chunk.AdoptObject(work.Holder, Vector3.zero, Quaternion.identity);
            }
            for (; budget > 0 && work.NextTrunk < trunks.Count; budget--)
            {
                ForestArt.Trunk trunk = trunks[work.NextTrunk++];
                CapsuleCollider capsule = work.Holder.AddComponent<CapsuleCollider>();
                capsule.direction = 1;
                capsule.center = new Vector3(trunk.X, trunk.Y, trunk.Z);
                capsule.radius = trunk.Radius;
                capsule.height = trunk.Height;
            }
            return work.NextTrunk < trunks.Count;
        }

        partial void Cliffs_ForgetChunk(TerrainChunk chunk)
        {
            SkiJump_ForgetChunk(chunk);
            for (int i = _cliffsWork.Count - 1; i >= 0; i--)
            {
                if (_cliffsWork[i].Chunk == chunk || _cliffsWork[i].Chunk == null) _cliffsWork.RemoveAt(i);
            }
        }
    }
}
