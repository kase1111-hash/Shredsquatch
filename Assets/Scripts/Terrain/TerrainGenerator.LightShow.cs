using System;
using System.Collections.Generic;
using UnityEngine;
using Shredsquatch.Art;
using Shredsquatch.Player;
using Shredsquatch.Procedural;
using Shredsquatch.Props;

namespace Shredsquatch.Terrain
{
    /// <summary>
    /// The light show's share of building a chunk (CourseSection.LightShow, LightShowLayout, LightShowArt): the arches, the bulbs along the
    /// drive, the canes, fences and wound trees as one mesh, the hedges that burst as objects of their own (LightShowHedge), and the
    /// giant tree and the workshop, whose meshes all of them share. One material for everything (LightShowBodies).
    /// TerrainGenerator.Sections.cs calls these three and says when; the coins and the people come with everyone's, the glow is LightShowLamps'.
    ///
    /// The chunk's own frame only notes the work. It waits for frames that built no chunk, one piece a
    /// frame: first what there is to hit, then the merged mesh a few things at a time, then the rest one by one. Only chunks near the
    /// rider are begun, the nearest first, as in the town.
    /// </summary>
    public partial class TerrainGenerator
    {
        /// <summary>
        /// A chunk's show waits until the chunk's middle is this near the rider, and is drawn from this far off (m); then both on the light tree line.
        /// One that waits straight ahead begins further off than it is drawn from, and the next lane but one is never built.
        /// </summary>
        private const float ShowNear = 500f, ShowDistance = 360f, ShowLightNear = 430f, ShowLightDistance = 280f;

        /// <summary>A frame's worth of triangles for the merged mesh. A model made for the first time ends the frame's work too.</summary>
        private const int ShowTrianglesPerFrame = 2500;

        private readonly List<LightShowWork> _lightShowWork = new List<LightShowWork>();

        // The chunks that have something of a show or are to get it
        private readonly List<TerrainChunk> _lightShowChunks = new List<TerrainChunk>();

        /// <summary>One chunk's dressing on its way.</summary>
        private sealed class LightShowWork
        {
            public TerrainChunk Chunk;
            public bool Begun, Drawn, Light;
            public readonly List<LightShowItem> Items = new List<LightShowItem>();
            public readonly List<LightShowSolid> Solids = new List<LightShowSolid>();
            public int Next;
            public ArtModel Merged;
            public List<ShowLamp> Lamps;
        }

        partial void LightShow_AddChunk(TerrainChunk chunk, Vector2Int coord)
        {
            if (chunk == null || !LightShowLayout.On(_features)) return;
            double half = _chunkSize * 0.5, minX = coord.x * (double)_chunkSize - half, minZ = coord.y * (double)_chunkSize - half;
            double maxX = minX + _chunkSize, maxZ = minZ + _chunkSize;
            if (!LightShowLayout.Reaches(minZ, maxZ)) return;

            var work = new LightShowWork { Chunk = chunk, Light = LightTreeLine };
            LightShowLayout.ItemsInRect(_seed, minX, minZ, maxX, maxZ, work.Light, work.Items);
            // A deck past a jump gap's ramp may lie over one of the drive's edge bulbs: then there is none (the plan cannot ask, as the gaps ask it)
            work.Items.RemoveAll(o => o.Kind == LightShowKind.EdgeBulb && JumpGapLips.BlocksLanding(_seed, _features, o.X, o.Z, 0.3));
            LightShowLayout.SolidsInRect(_seed, minX, minZ, maxX, maxZ, work.Light, work.Solids);
            if (work.Items.Count == 0) return;
            _lightShowWork.Add(work);
            _lightShowChunks.Add(chunk);
        }

        partial void LightShow_Continue()
        {
            int at = LightShow_NextChunk();
            if (at >= 0) LightShow_Step(at);
        }

        // Apart from the above, which runs every frame and would pay for the closure each time
        private void LightShow_Step(int at)
        {
            LightShowWork work = _lightShowWork[at];
            TerrainChunk chunk = work.Chunk;
            float half = _chunkSize * 0.5f;
            Func<float, float, float> ground = (x, z) => TownSurface(chunk, x, z, half);
            if (!work.Begun)
            {
                work.Begun = true;
                if (work.Solids.Count > 0)
                {
                    LightShow_AddSolids(work, ground);
                    return;
                }
            }

            if (!work.Drawn)
            {
                if (LightShow_Merge(work, ground)) return;
                work.Drawn = true;
                work.Next = 0;
                LightShow_Draw(work);
                return;
            }

            // Then what stands by itself, one at a time
            while (work.Next < work.Items.Count)
            {
                LightShowItem item = work.Items[work.Next++];
                if (LightShowArt.IsShared(item.Kind)) LightShow_AddShared(work, item, ground);
                else if (item.Bursts) LightShow_AddHedge(work, item, ground);
                else continue;
                return;
            }
            _lightShowWork.RemoveAt(at);
        }

        // The chunk to go on with: the one that is begun, else the nearest to the rider within reach; -1 for none. With no rider yet, first come first served
        private int LightShow_NextChunk()
        {
            int best = -1;
            float nearest = float.MaxValue;
            for (int i = 0; i < _lightShowWork.Count; i++)
            {
                LightShowWork work = _lightShowWork[i];
                if (work.Chunk == null)
                {
                    _lightShowWork.RemoveAt(i--);
                    continue;
                }
                if (_player == null || work.Begun) return i;

                float away = HorizontalDistanceToChunk(work.Chunk.ChunkCoord);
                if (away > (work.Light ? ShowLightNear : ShowNear) || away >= nearest) continue;
                nearest = away;
                best = i;
            }
            return best;
        }

        // A frame's worth of the merged mesh. False once there is no more of it
        private bool LightShow_Merge(LightShowWork work, Func<float, float, float> ground)
        {
            if (work.Merged == null)
            {
                work.Merged = LightShowArt.NewArt("LightShow");
                work.Lamps = new List<ShowLamp>();
            }

            TerrainChunk chunk = work.Chunk;
            double originX = chunk.ChunkCoord.x * (double)_chunkSize, originZ = chunk.ChunkCoord.y * (double)_chunkSize;
            int kept = LightShowArt.Kept, triangles = 0;
            bool any = false;
            while (work.Next < work.Items.Count)
            {
                LightShowItem item = work.Items[work.Next];
                if (item.Bursts || LightShowArt.IsShared(item.Kind))
                {
                    work.Next++;
                    continue;
                }
                if (LightShowArt.Kept != kept || triangles >= ShowTrianglesPerFrame) return true;

                LightShowModel model = LightShowArt.Model(item.Kind, item.Variant, work.Light);
                LightShowArt.Append(work.Merged.Parts[0], work.Lamps, model, item, originX, originZ, ground);
                triangles += model.Triangles;
                work.Next++;
                any = true;
            }
            return any;
        }

        private void LightShow_Draw(LightShowWork work)
        {
            TerrainChunk chunk = work.Chunk;
            GroundDetail detail = GroundDetail.Build(work.Merged, SnowMaterial, PlainMaterial, chunk.gameObject.layer, work.Light ? ShowLightDistance : ShowDistance, false);
            if (detail != null)
            {
                detail.gameObject.name = "LightShow";
                detail.transform.Find(LightShowArt.Part).GetComponent<Renderer>().sharedMaterial = LightShowBodies.MaterialOf(PlainMaterial);
                LightShowGlowSource.Add(detail.gameObject, work.Lamps);
                chunk.AdoptObject(detail.gameObject, Vector3.zero, Quaternion.identity);
            }
            work.Merged = null;
            work.Lamps = null;
        }

        private void LightShow_AddHedge(LightShowWork work, LightShowItem item, Func<float, float, float> ground)
        {
            TerrainChunk chunk = work.Chunk;
            float x = (float)(item.X - chunk.ChunkCoord.x * (double)_chunkSize), z = (float)(item.Z - chunk.ChunkCoord.y * (double)_chunkSize), y = ground(x, z);
            ArtModel art = LightShowArt.NewArt("LightShow" + item.Kind);
            var lamps = new List<ShowLamp>();
            LightShowArt.Append(art.Parts[0], lamps, LightShowArt.Model(item.Kind, item.Variant, work.Light), item, item.X, item.Z, (dx, dz) => ground(x + dx, z + dz) - y);
            GameObject hedge = LightShowHedge.Build(item, art.Parts[0], lamps, LightShowBodies.MaterialOf(PlainMaterial), PlainMaterial, chunk.gameObject.layer, !work.Light);
            if (hedge != null) chunk.AdoptObject(hedge, new Vector3(x, y, z), hedge.transform.localRotation);
        }

        // The giant tree or the workshop: the mesh all of them show, its lamps, and the workshop's works
        private void LightShow_AddShared(LightShowWork work, LightShowItem item, Func<float, float, float> ground)
        {
            TerrainChunk chunk = work.Chunk;
            int layer = chunk.gameObject.layer;
            double originX = chunk.ChunkCoord.x * (double)_chunkSize, originZ = chunk.ChunkCoord.y * (double)_chunkSize;
            float x = (float)(item.X - originX), z = (float)(item.Z - originZ);
            var holder = new GameObject("LightShow" + item.Kind) { layer = layer };
            var lamps = new List<ShowLamp>();
            LightShowArt.Append(null, lamps, LightShowArt.Model(item.Kind, item.Variant, work.Light), item, originX, originZ, ground);
            LightShowGlowSource.Add(holder, lamps);

            Renderer body = LightShow_Child(holder.transform, item.Kind.ToString(), LightShowBodies.Shared(item.Kind, work.Light), layer, !work.Light);
            Transform t = body.transform;
            t.localPosition = new Vector3(x, ground(x, z), z);
            t.localRotation = Quaternion.Euler(0f, (float)item.Yaw * Mathf.Rad2Deg, 0f);
            t.localScale = Vector3.one * item.Size;
            if (item.Kind == LightShowKind.Workshop)
            {
                const float front = LightShowArt.ShopDeep * 0.5f, plate = front + 0.7f;
                Transform cog = LightShow_Child(t, "Cog", LightShowBodies.Cog(false), layer, false).transform;
                Transform small = LightShow_Child(t, "SmallCog", LightShowBodies.Cog(true), layer, false).transform;
                Transform gifts = LightShow_Child(t, "BeltGifts", LightShowBodies.BeltGifts(), layer, false).transform;
                cog.localPosition = new Vector3(0f, LightShowArt.CogY, plate);
                small.localPosition = new Vector3(LightShowArt.SmallCogX, LightShowArt.CogY + LightShowArt.SmallCogUp, plate);
                gifts.localPosition = new Vector3(LightShowArt.BeltFrom, LightShowArt.BeltY, front - LightShowArt.BeltIn);
                t.gameObject.AddComponent<LightShowMill>().Init(body, cog, small, gifts);
            }
            chunk.AdoptObject(holder, Vector3.zero, Quaternion.identity);
        }

        private Renderer LightShow_Child(Transform parent, string name, Mesh mesh, int layer, bool shadows)
        {
            var child = new GameObject(name) { layer = layer };
            child.transform.SetParent(parent, false);
            child.AddComponent<MeshFilter>().sharedMesh = mesh;
            MeshRenderer renderer = child.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = LightShowBodies.MaterialOf(PlainMaterial);
            if (!shadows) renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return renderer;
        }

        // Houses are walls like the lodge's: a touch slides the rider along, only a square hit throws them. Trunks and the pole are trees
        private static void LightShow_AddSolids(LightShowWork work, Func<float, float, float> ground)
        {
            TerrainChunk chunk = work.Chunk;
            double originX = chunk.ChunkCoord.x * (double)chunk.Size, originZ = chunk.ChunkCoord.y * (double)chunk.Size;
            GameObject walls = null, trunks = null;
            foreach (LightShowSolid solid in work.Solids)
            {
                float x = (float)(solid.X - originX), z = (float)(solid.Z - originZ), y = ground(x, z);
                // Well into the snow: the hill falls away under a house, and the board must not find a gap
                float deep = Mathf.Min(3f, 0.6f + 0.25f * (float)solid.Reach);
                if (solid.Round)
                {
                    if (trunks == null)
                    {
                        trunks = new GameObject("LightShowTrunks") { tag = "Rock", layer = StructureBuilder.ObstaclesLayer };
                        chunk.AdoptObject(trunks, Vector3.zero, Quaternion.identity);
                    }
                    CapsuleCollider capsule = trunks.AddComponent<CapsuleCollider>();
                    capsule.direction = 1;
                    capsule.radius = solid.HalfWide;
                    capsule.height = solid.High + deep + solid.HalfWide;
                    capsule.center = new Vector3(x, y + (solid.High + solid.HalfWide - deep) * 0.5f, z);
                    continue;
                }

                if (walls == null)
                {
                    walls = new GameObject("LightShowWalls");
                    walls.AddComponent<LodgeWall>();
                    chunk.AdoptObject(walls, Vector3.zero, Quaternion.identity);
                }
                var wall = new GameObject("LightShowWall") { tag = "Rock", layer = StructureBuilder.ObstaclesLayer };
                wall.transform.SetParent(walls.transform, false);
                wall.transform.localPosition = new Vector3(x, y, z);
                wall.transform.localRotation = Quaternion.Euler(0f, (float)solid.Yaw * Mathf.Rad2Deg, 0f);
                BoxCollider box = wall.AddComponent<BoxCollider>();
                box.center = new Vector3(0f, (solid.High - deep) * 0.5f, 0f);
                box.size = new Vector3(2f * solid.HalfWide, solid.High + deep, 2f * solid.HalfLong);
            }
        }

        partial void LightShow_ForgetChunk(TerrainChunk chunk)
        {
            for (int i = _lightShowWork.Count - 1; i >= 0; i--)
            {
                if (_lightShowWork[i].Chunk == chunk || _lightShowWork[i].Chunk == null) _lightShowWork.RemoveAt(i);
            }

            if (_lightShowChunks.Count == 0) return;
            for (int i = _lightShowChunks.Count - 1; i >= 0; i--)
            {
                if (_lightShowChunks[i] == chunk || _lightShowChunks[i] == null) _lightShowChunks.RemoveAt(i);
            }
            // The last of them: what they shared goes with them
            if (_lightShowChunks.Count == 0) LightShowBodies.Release();
        }
    }
}
