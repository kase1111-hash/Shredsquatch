using System;
using System.Collections.Generic;
using UnityEngine;
using Shredsquatch.Art;
using Shredsquatch.Core;
using Shredsquatch.Procedural;

namespace Shredsquatch.Terrain
{
    /// <summary>
    /// The town's share of building a chunk (TownLayout, TownArt, TownBuilder). A chunk's own
    /// frame only plans: its items and its coins (placed then, while the coin spots are in
    /// place). The rest waits for frames that built no chunk (Town_ContinueDressing), one piece a
    /// frame: the art TownArt.ItemsPerStep items at a time, then drawing it, then the holders and
    /// the roofs' and cars' colliders, then TownCollidersPerFrame colliders, grind lines and takeoff
    /// zones a frame. Chunks are loaded 2 km ahead, and most of a town's memory is its art, which is drawn
    /// to 288 m at the most: so only chunks within TownNear of the rider are begun, the nearest first, and
    /// all of it is still in place long before the rider gets there. Nothing here draws from the shared seeded stream. A fault switches
    /// the town's dressing off with one warning (as the course dressing).
    /// </summary>
    public partial class TerrainGenerator
    {
        /// <summary>Colliders, grind lines and takeoff zones added on a frame that built no chunk.</summary>
        private const int TownCollidersPerFrame = 48;

        /// <summary>
        /// A chunk's town waits until the chunk's middle is this near the rider (m). Even its nearest corner is
        /// then 280 m further than it is drawn from, 7 s at 40 m/s, and a chunk takes a few dozen idle frames.
        /// </summary>
        public const float TownNear = 750f;

        /// <summary>How far in from a chunk's edge the snow's slope is read, to carry it past the edge (m).</summary>
        private const float TownSlopeStep = 4f;

        // The items and coins of the chunk being planned
        private readonly List<TownItem> _townItems = new List<TownItem>();
        private readonly List<TownCoin> _townCoins = new List<TownCoin>();

        // Chunks whose town is still on its way or not begun
        private readonly List<TownWork> _townWork = new List<TownWork>();

        // The roofs' and the cars' collider meshes, which go when their chunk does
        private readonly Dictionary<TerrainChunk, Mesh[]> _townMeshes = new Dictionary<TerrainChunk, Mesh[]>();

        private bool _townFailed;

        /// <summary>One chunk's town on its way: its items, its art, then its solids.</summary>
        private sealed class TownWork
        {
            public TerrainChunk Chunk;
            public List<TownItem> Items;
            public Func<double, double, float> Ground;
            public bool Light;
            public TownArt.ChunkBuild Art;
            public bool Drawn;
            public TownBuilder.TownSolids Solids;
        }

        /// <summary>The light town (lighter shapes, one model a chunk, drawn less far, no shadows): as the light tree line.</summary>
        private static bool TownLight => LightTreeLine;

        /// <summary>
        /// Plans the chunk's town while its coin spots are in place: its items, queued for the
        /// frames to come, and its coins, placed now. Builds nothing else.
        /// </summary>
        partial void Town_AddDressing(TerrainChunk chunk, Vector2Int coord)
        {
            if (_townFailed || chunk == null || _features == null || !_features.Enabled || !_features.Sections) return;

            try
            {
                double originX = coord.x * (double)_chunkSize;
                double originZ = coord.y * (double)_chunkSize;
                double half = _chunkSize * 0.5;

                _townItems.Clear();
                TownLayout.ItemsInRect(_seed, originX - half, originZ - half, originX + half, originZ + half, _townItems);
                TownPlaceCoins(chunk, originX, originZ, half);
                if (_townItems.Count == 0) return;

                _townWork.Add(new TownWork
                {
                    Chunk = chunk,
                    Items = new List<TownItem>(_townItems),
                    Ground = TownGroundOf(chunk, originX, originZ),
                    Light = TownLight
                });
            }
            catch (Exception ex)
            {
                TownFail(ex);
            }
            finally
            {
                _townItems.Clear();
                _townCoins.Clear();
            }
        }

        /// <summary>One piece of the town still to do, on a frame that built no chunk.</summary>
        partial void Town_ContinueDressing()
        {
            if (_townFailed) return;

            try
            {
                TownNextPiece();
            }
            catch (Exception ex)
            {
                TownFail(ex);
            }
        }

        /// <summary>
        /// Forgets what was still to do for a chunk that is going away, and lets its roofs' and cars'
        /// collider meshes go with it (the chunk destroys the objects it adopted).
        /// </summary>
        partial void Town_ForgetDressing(TerrainChunk chunk)
        {
            try
            {
                for (int i = _townWork.Count - 1; i >= 0; i--)
                {
                    if (_townWork[i].Chunk == chunk || _townWork[i].Chunk == null) _townWork.RemoveAt(i);
                }

                if (chunk != null) TownDropMeshes(chunk);
            }
            catch (Exception ex)
            {
                TownFail(ex);
            }
        }

        private void TownDropMeshes(TerrainChunk chunk)
        {
            if (!_townMeshes.TryGetValue(chunk, out Mesh[] meshes)) return;
            _townMeshes.Remove(chunk);
            foreach (Mesh mesh in meshes)
            {
                if (mesh != null) Destroy(mesh);
            }
        }

        private void TownFail(Exception ex)
        {
            _townFailed = true;
            _townWork.Clear();
            Debug.LogWarning("[TerrainGenerator] Town dressing switched off: " + ex.Message);
        }

        // The chunk's coins: the back-lane trails and the coins over the benches, at their lift over the snow
        private void TownPlaceCoins(TerrainChunk chunk, double originX, double originZ, double half)
        {
            if (_coinPrefab == null) return;

            _townCoins.Clear();
            TownLayout.CoinsInRect(_seed, originX - half, originZ - half, originX + half, originZ + half, _townCoins);
            for (int i = 0; i < _townCoins.Count; i++)
            {
                TownCoin coin = _townCoins[i];
                float x = (float)(coin.X - originX), z = (float)(coin.Z - originZ);
                var localPos = new Vector3(x, chunk.SampleSurfaceHeight(x, z) + (float)coin.Lift + Constants.Powerup.CoinLift, z);
                chunk.SpawnObject(_coinPrefab, localPos, Quaternion.identity, Vector3.one);
                ReserveCoin(chunk, localPos);
            }
        }

        // The chunk to go on with: the one that is begun, else the nearest to the rider within TownNear; -1 for
        // none. With no rider yet, first come first served
        private int TownNextChunk()
        {
            int best = -1;
            float nearest = TownNear;
            for (int i = 0; i < _townWork.Count; i++)
            {
                TownWork work = _townWork[i];
                if (work.Chunk == null)
                {
                    _townWork.RemoveAt(i--);
                    continue;
                }
                if (_player == null || work.Art != null || work.Drawn) return i;

                float away = HorizontalDistanceToChunk(work.Chunk.ChunkCoord);
                if (away > nearest) continue;
                nearest = away;
                best = i;
            }
            return best;
        }

        // That chunk one piece on
        private void TownNextPiece()
        {
            int at = TownNextChunk();
            if (at < 0) return;

            TownWork work = _townWork[at];
            if (!work.Drawn)
            {
                if (work.Art == null)
                {
                    work.Art = new TownArt.ChunkBuild(_seed, work.Items,
                        work.Chunk.ChunkCoord.x * (double)_chunkSize, work.Chunk.ChunkCoord.y * (double)_chunkSize,
                        work.Ground, work.Light, _chunkSize);
                }

                if (!work.Art.Done)
                {
                    work.Art.Step();
                    return;
                }

                // Drawn once, then the built models are let go
                work.Drawn = true;
                TownDraw(work.Chunk, work.Art.Solids, work.Art.Flat, work.Light);
                work.Art = null;
                return;
            }

            if (work.Solids == null)
            {
                TownBuilder.TownSolids solids = TownBuilder.BuildChunkSolids(work.Chunk.transform, work.Items,
                    work.Chunk.ChunkCoord.x * (double)_chunkSize, work.Chunk.ChunkCoord.y * (double)_chunkSize,
                    work.Ground, GetParkMaterials());
                work.Solids = solids;
                if (solids.GroundMesh != null || solids.CarMesh != null)
                {
                    // A chunk is built once, but its meshes must never be lost if it were built again
                    TownDropMeshes(work.Chunk);
                    _townMeshes[work.Chunk] = new[] { solids.GroundMesh, solids.CarMesh };
                }
                if (solids.Done) _townWork.RemoveAt(at);
                return;
            }

            TownBuilder.AddPending(work.Solids, TownCollidersPerFrame);
            if (work.Solids.Done || work.Solids.Rock == null) _townWork.RemoveAt(at);
        }

        // The chunk's art drawn: the solids with shadows (not in the light town), the flat things without
        private void TownDraw(TerrainChunk chunk, ArtModel solids, ArtModel flat, bool light)
        {
            float show = light ? TownArt.LightShowDistance : TownArt.ShowDistance;
            int layer = chunk.gameObject.layer;

            GameObject solid = null, flatObject = null;
            try
            {
                solid = TownDetail(solids, layer, show, !light);
                flatObject = TownDetail(flat, layer, show, false);
                chunk.AdoptObject(solid, Vector3.zero, Quaternion.identity);
                chunk.AdoptObject(flatObject, Vector3.zero, Quaternion.identity);
            }
            catch
            {
                // Nothing half built stays behind
                if (solid != null) Destroy(solid);
                if (flatObject != null) Destroy(flatObject);
                throw;
            }

            TownBuilder.RegisterGlow(solids, PlainMaterial);
            TownBuilder.RegisterGlow(flat, PlainMaterial);
        }

        // One of the town's merged objects, named after its model, its lime band in the takeoff
        // material when there is one; null when the model is empty
        private GameObject TownDetail(ArtModel model, int layer, float showDistance, bool castShadows)
        {
            GroundDetail detail = GroundDetail.Build(model, SnowMaterial, PlainMaterial, layer, showDistance, castShadows);
            if (detail == null) return null;

            detail.gameObject.name = model.Name;
            Material takeoff = GetParkMaterials()?.Takeoff;
            if (takeoff != null)
            {
                Transform band = detail.transform.Find(TownArt.BandPart);
                Renderer renderer = band != null ? band.GetComponent<Renderer>() : null;
                if (renderer != null) renderer.sharedMaterial = takeoff;
            }
            return detail.gameObject;
        }

        /// <summary>
        /// The snow's height (chunk-local) at a world x and z, as the chunk draws it, carried on at
        /// its slope past the chunk's edges (a shop or a terrace may reach over one).
        /// </summary>
        private Func<double, double, float> TownGroundOf(TerrainChunk chunk, double originX, double originZ)
        {
            float half = _chunkSize * 0.5f;
            return (wx, wz) => TownSurface(chunk, (float)(wx - originX), (float)(wz - originZ), half);
        }

        private static float TownSurface(TerrainChunk chunk, float x, float z, float half)
        {
            if (chunk == null) return 0f;

            float cx = Mathf.Clamp(x, -half, half), cz = Mathf.Clamp(z, -half, half);
            float h = chunk.SampleSurfaceHeight(cx, cz);

            float dx = x - cx;
            if (dx != 0f)
            {
                float inner = chunk.SampleSurfaceHeight(cx - Mathf.Sign(dx) * TownSlopeStep, cz);
                h += (h - inner) / TownSlopeStep * Mathf.Abs(dx);
            }

            float dz = z - cz;
            if (dz != 0f)
            {
                float inner = chunk.SampleSurfaceHeight(cx, cz - Mathf.Sign(dz) * TownSlopeStep);
                h += (h - inner) / TownSlopeStep * Mathf.Abs(dz);
            }
            return h;
        }
    }
}
