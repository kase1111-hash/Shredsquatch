using System;
using System.Collections.Generic;
using UnityEngine;
using Shredsquatch.Art;

namespace Shredsquatch.Terrain
{
    /// <summary>
    /// The resort's share of building a chunk (CourseSection.Resort, ResortLayout, ResortArt, ResortBuilder).
    /// TerrainGenerator.Sections.cs calls these three and says when; the coins, the traffic, the folding signs and the people come
    /// with everyone's.
    ///
    /// The chunk's own frame only notes the work. It waits for frames that built no chunk, one piece a frame: first what there is
    /// to hit and to ride, then the blocks (many share a mesh that is there already; another is drawn up over some frames), then the
    /// chunk's small things. Chunks load 2 km ahead and the resort is drawn to 300 m, so only chunks within TownNear of the rider are begun, the
    /// nearest first.
    /// </summary>
    public partial class TerrainGenerator
    {
        private readonly List<ResortWork> _resortWork = new List<ResortWork>();

        // The ridden decks' meshes, which go when their chunk does
        private readonly Dictionary<TerrainChunk, Mesh> _resortDecks = new Dictionary<TerrainChunk, Mesh>();

        /// <summary>One chunk's dressing on its way.</summary>
        private sealed class ResortWork
        {
            public TerrainChunk Chunk;
            public List<ResortItem> Items;
            public double OriginX, OriginZ;
            public Func<double, double, float> Ground;
            public bool Light, Solid;
            /// <summary>The item to look at next for a block.</summary>
            public int Next;
            /// <summary>The small things, once the blocks stand.</summary>
            public ResortArt.PropsBuild Props;
        }

        partial void Resort_AddChunk(TerrainChunk chunk, Vector2Int coord)
        {
            if (chunk == null || !ResortLayout.On(_features)) return;
            double originX = coord.x * (double)_chunkSize, originZ = coord.y * (double)_chunkSize, half = _chunkSize * 0.5;
            if (!ResortLayout.Reaches(originZ - half, originZ + half)) return;

            var items = new List<ResortItem>();
            ResortLayout.ItemsInRect(_seed, originX - half, originZ - half, originX + half, originZ + half, items);
            if (items.Count == 0) return;
            _resortWork.Add(new ResortWork
            {
                Chunk = chunk, Items = items, OriginX = originX, OriginZ = originZ, Ground = TownGroundOf(chunk, originX, originZ), Light = LightTreeLine
            });
        }

        partial void Resort_Continue()
        {
            int at = ResortNextChunk();
            if (at < 0) return;

            ResortWork work = _resortWork[at];
            if (!work.Solid)
            {
                work.Solid = true;
                Mesh decks = ResortBuilder.BuildSolids(work.Chunk, work.Items, work.OriginX, work.OriginZ, work.Ground, GetParkMaterials());
                if (decks == null) return;
                // A chunk is built once, but its mesh must never be lost if it were built again
                ResortDropDecks(work.Chunk);
                _resortDecks[work.Chunk] = decks;
                return;
            }

            Material material = ResortLook.GetMaterial(PlainMaterial);
            while (work.Next < work.Items.Count)
            {
                ResortItem item = work.Items[work.Next];
                if (item.Kind != ResortItemKind.Street || ResortBlock(work, item, material)) work.Next++;
                if (item.Kind == ResortItemKind.Street) return;
            }

            if (work.Props == null) work.Props = new ResortArt.PropsBuild(_seed, work.Items, work.OriginX, work.OriginZ, work.Ground, work.Light);
            if (!work.Props.Done)
            {
                work.Props.Step();
                return;
            }

            _resortWork.RemoveAt(at);
            ResortPiece piece = ResortPiece.Own(work.Props.Model, material, work.Chunk.gameObject.layer, work.Light);
            if (piece != null) work.Chunk.AdoptObject(piece.gameObject, Vector3.zero, Quaternion.identity);
            for (int i = 0; i < work.Items.Count; i++)
            {
                ResortItem item = work.Items[i];
                if (item.Kind != ResortItemKind.Pool) continue;
                GetChimneySmoke().AddSteam(work.Chunk.transform,
                    new Vector3((float)(item.X - work.OriginX), work.Ground(item.X, item.Z), (float)(item.Z - work.OriginZ)));
            }
        }

        // One block, its origin on the snow in the middle of the boulevard at the top of the crossing; set by the snow further down
        // it, because over the first one the slope is still easing off. False while it is still being drawn up
        private bool ResortBlock(ResortWork work, in ResortItem street, Material material)
        {
            const double Down = 60;
            var style = new ResortArt.Style(
                ResortLayout.LookOf(_seed, street.Cycle, street.Street, -1, street.Block), ResortLayout.ApartmentsFirst(_seed, street.Cycle, street.Street, -1, street.Block),
                ResortLayout.LookOf(_seed, street.Cycle, street.Street, 1, street.Block), ResortLayout.ApartmentsFirst(_seed, street.Cycle, street.Street, 1, street.Block),
                work.Light);
            if (!ResortLook.Ready(style)) return false;
            float y = work.Ground(street.X, street.MinZ + Down) + ResortArt.Slope * (float)Down;
            ResortPiece piece = ResortPiece.Block(style, material, work.Chunk.gameObject.layer);
            work.Chunk.AdoptObject(piece.gameObject, new Vector3((float)(street.X - work.OriginX), y, (float)(street.MinZ - work.OriginZ)), Quaternion.identity);
            return true;
        }

        // The chunk to go on with: the one that is begun, else the nearest to the rider within TownNear; -1 for none
        private int ResortNextChunk()
        {
            int best = -1;
            float nearest = TownNear;
            for (int i = 0; i < _resortWork.Count; i++)
            {
                ResortWork work = _resortWork[i];
                if (work.Chunk == null)
                {
                    _resortWork.RemoveAt(i--);
                    continue;
                }
                if (_player == null || work.Solid) return i;

                float away = HorizontalDistanceToChunk(work.Chunk.ChunkCoord);
                if (away > nearest) continue;
                nearest = away;
                best = i;
            }
            return best;
        }

        partial void Resort_ForgetChunk(TerrainChunk chunk)
        {
            for (int i = _resortWork.Count - 1; i >= 0; i--)
            {
                if (_resortWork[i].Chunk == chunk || _resortWork[i].Chunk == null) _resortWork.RemoveAt(i);
            }
            if (chunk != null) ResortDropDecks(chunk);
        }

        private void ResortDropDecks(TerrainChunk chunk)
        {
            if (!_resortDecks.TryGetValue(chunk, out Mesh mesh)) return;
            _resortDecks.Remove(chunk);
            if (mesh != null) Destroy(mesh);
        }
    }
}
