using System;
using System.Collections.Generic;
using UnityEngine;
using Shredsquatch.Art;
using Shredsquatch.Player;
using Shredsquatch.Procedural;

namespace Shredsquatch.Terrain
{
    /// <summary>
    /// The frozen lake's share of building a chunk (CourseSection.Lake, LakeLayout): the fishers' shacks with
    /// their holes in the ice, the poles and signs that mark thin ice, the trees of its points, the reeds, and
    /// the cracks, rims and ridges drawn on the ice. The ice itself is the chunk's own mesh
    /// (TerrainGenerator.Glacier.cs), the coins come with everyone's, and the skating, the curling and the
    /// walkways belong to others. TerrainGenerator.Sections.cs calls these three and says when.
    ///
    /// The chunk's own frame only notes the work. It waits for frames that built no chunk, one piece a
    /// frame: first what there is to hit (the shacks), then what a rider has to see coming (the poles and
    /// signs), then the rest.
    /// </summary>
    public partial class TerrainGenerator
    {
        /// <summary>How far off the villages, trees and signs are drawn, and the small things (m); then both on the light tree line (LightTreeLine).</summary>
        private const float LakeShow = 288f, LakeSmallShow = 220f, LakeLightShow = 200f, LakeLightSmallShow = 140f;

        /// <summary>The most triangles of trees on one chunk of the lake, and on the light tree line.</summary>
        private const int LakeTreeTriangles = 12000, LakeLightTreeTriangles = 6000;

        private readonly List<LakeWork> _lakeWork = new List<LakeWork>();

        private enum LakeStep { Shacks, Marks, Village, Trees, DrawTrees, Trunks, Ice, Reeds }

        /// <summary>One chunk's dressing on its way.</summary>
        private sealed class LakeWork
        {
            public TerrainChunk Chunk;
            public LakeStep Step;
            public List<LakeShack> Shacks = new List<LakeShack>();
            public List<LakeHole> Holes = new List<LakeHole>();
            public List<LakePole> Poles = new List<LakePole>();
            public List<LakeSign> Signs = new List<LakeSign>();
            public List<TreeLineTree> Trees = new List<TreeLineTree>();
            public TreeLineArt.ChunkTrees Built;
            public GameObject Holder;
            public int NextTrunk;
        }

        partial void Lake_AddChunk(TerrainChunk chunk, Vector2Int coord)
        {
            if (chunk == null || !LakeLayout.On(_features)) return;
            double half = _chunkSize * 0.5, minX = coord.x * (double)_chunkSize - half, minZ = coord.y * (double)_chunkSize - half;
            double maxX = minX + _chunkSize, maxZ = minZ + _chunkSize;
            if (!LakeLayout.Reaches(minZ, maxZ)) return;

            var work = new LakeWork { Chunk = chunk };
            LakeLayout.ShacksInRect(_seed, minX, minZ, maxX, maxZ, work.Shacks);
            LakeLayout.HolesInRect(_seed, minX, minZ, maxX, maxZ, work.Holes);
            LakeLayout.PolesInRect(_seed, minX, minZ, maxX, maxZ, work.Poles);
            LakeLayout.SignsInRect(_seed, minX, minZ, maxX, maxZ, work.Signs);
            LakeLayout.TreesInRect(_seed, minX, minZ, maxX, maxZ, work.Trees);
            _lakeWork.Add(work);
        }

        partial void Lake_Continue()
        {
            while (_lakeWork.Count > 0 && _lakeWork[0].Chunk == null) _lakeWork.RemoveAt(0);
            if (_lakeWork.Count == 0) return;

            LakeWork work = _lakeWork[0];
            TerrainChunk chunk = work.Chunk;
            bool light = LightTreeLine;
            float show = light ? LakeLightShow : LakeShow, small = light ? LakeLightSmallShow : LakeSmallShow;
            double originX = chunk.ChunkCoord.x * (double)_chunkSize, originZ = chunk.ChunkCoord.y * (double)_chunkSize, half = _chunkSize * 0.5;
            int layer = chunk.gameObject.layer;
            Func<float, float, float> ground = (x, z) => chunk.SampleSurfaceHeight(x, z);

            // A step with nothing to do for this chunk leaves the frame to the next one
            for (bool done = false; !done;)
            {
                switch (work.Step)
                {
                    case LakeStep.Shacks:
                        work.Step = LakeStep.Marks;
                        if (work.Shacks.Count == 0) break;
                        Lake_AddShackSolids(work.Shacks, chunk, originX, originZ, light);
                        done = true;
                        break;

                    case LakeStep.Marks:
                        work.Step = LakeStep.Village;
                        if (work.Poles.Count + work.Signs.Count == 0) break;
                        chunk.AdoptObject(CourseDetail(LakeMarkArt.Build(work.Poles, work.Signs, originX, originZ, ground), layer, show, false),
                            Vector3.zero, Quaternion.identity);
                        done = true;
                        break;

                    case LakeStep.Village:
                        work.Step = LakeStep.Trees;
                        if (work.Shacks.Count + work.Holes.Count == 0) break;
                        ArtModel village = LakeShackArt.Build(work.Shacks, work.Holes, originX, originZ, ground, light);
                        GameObject drawn = CourseDetail(village, layer, show, !light);
                        TownBuilder.RegisterGlow(village, PlainMaterial);
                        chunk.AdoptObject(drawn, Vector3.zero, Quaternion.identity);
                        done = true;
                        break;

                    case LakeStep.Trees:
                        work.Step = LakeStep.DrawTrees;
                        if (work.Trees.Count == 0) break;
                        work.Built = TreeLineArt.Build(work.Trees, originX, originZ, (x, z) => chunk.SampleSurfaceHeight(x, z),
                            light ? LakeLightTreeTriangles : LakeTreeTriangles, light);
                        done = true;
                        break;

                    case LakeStep.DrawTrees:
                        work.Step = LakeStep.Trunks;
                        if (work.Built == null) break;
                        chunk.AdoptObject(CourseDetail(work.Built.Canopy, layer, show, !light), Vector3.zero, Quaternion.identity);
                        chunk.AdoptObject(CourseDetail(work.Built.Understorey, layer, show, false), Vector3.zero, Quaternion.identity);
                        done = true;
                        break;

                    case LakeStep.Trunks:
                        if (!Lake_AddTrunks(work, CourseTrunksPerFrame)) work.Step = LakeStep.Ice;
                        done = work.Built != null;
                        break;

                    case LakeStep.Ice:
                        work.Step = LakeStep.Reeds;
                        ArtModel ice = LakeIceArt.Build(_seed, originX - half, originZ - half, originX + half, originZ + half, originX, originZ, ground, light);
                        chunk.AdoptObject(CourseDetail(ice, layer, small, false), Vector3.zero, Quaternion.identity);
                        done = true;
                        break;

                    default:
                        var reeds = new List<LakeReeds>();
                        LakeDressing.ReedsInRect(_seed, originX - half, originZ - half, originX + half, originZ + half, reeds);
                        chunk.AdoptObject(CourseDetail(LakeMarkArt.BuildReeds(reeds, originX, originZ, ground, light), layer, small, false),
                            Vector3.zero, Quaternion.identity);
                        _lakeWork.RemoveAt(0);
                        done = true;
                        break;
                }
            }
        }

        // One box a shack, a wall like the lodge's: a touch slides the rider along, only a square hit throws them
        private static void Lake_AddShackSolids(List<LakeShack> shacks, TerrainChunk chunk, double originX, double originZ, bool light)
        {
            var holder = new GameObject("LakeShacks");
            holder.AddComponent<LodgeWall>();
            chunk.AdoptObject(holder, Vector3.zero, Quaternion.identity);
            for (int i = 0; i < shacks.Count; i++)
            {
                LakeShack shack = shacks[i];
                if (light && shack.Extra) continue;
                float x = (float)(shack.X - originX), z = (float)(shack.Z - originZ), height = (float)shack.Height;
                var solid = new GameObject("LakeShack") { tag = "Rock", layer = StructureBuilder.ObstaclesLayer };
                solid.transform.SetParent(holder.transform, false);
                solid.transform.localPosition = new Vector3(x, chunk.SampleSurfaceHeight(x, z) + height * 0.5f, z);
                solid.transform.localRotation = Quaternion.Euler(0f, (float)shack.Yaw * Mathf.Rad2Deg, 0f);
                // A little into the ice: the board must not find a gap under it
                BoxCollider box = solid.AddComponent<BoxCollider>();
                box.center = new Vector3(0f, -0.2f, 0f);
                box.size = new Vector3((float)shack.Width, height + 0.4f, (float)shack.Length);
            }
        }

        // Up to budget of the chunk's trunk capsules, on one object tagged Rock. False once there are no more
        private static bool Lake_AddTrunks(LakeWork work, int budget)
        {
            List<ForestArt.Trunk> trunks = work.Built?.Trunks;
            if (trunks == null || work.NextTrunk >= trunks.Count) return false;

            if (work.Holder == null)
            {
                work.Holder = new GameObject("LakeTrunks") { tag = "Rock", layer = StructureBuilder.ObstaclesLayer };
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

        partial void Lake_ForgetChunk(TerrainChunk chunk)
        {
            for (int i = _lakeWork.Count - 1; i >= 0; i--)
            {
                if (_lakeWork[i].Chunk == chunk || _lakeWork[i].Chunk == null) _lakeWork.RemoveAt(i);
            }
        }
    }
}
