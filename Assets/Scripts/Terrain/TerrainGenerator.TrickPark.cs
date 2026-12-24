using System;
using System.Collections.Generic;
using UnityEngine;
using Shredsquatch.Art;
using Shredsquatch.Core;
using Shredsquatch.Procedural;

namespace Shredsquatch.Terrain
{
    /// <summary>
    /// The share of the trick park (CourseSection.TrickPark, TrickParkLayout) in building a chunk.
    /// TerrainGenerator.Sections.cs calls the three partial methods and says when. A chunk's own frame only
    /// plans: its items, and its coins (placed then, while the coin spots are in place). The rest waits for
    /// frames that built no chunk, one piece a frame: the art a few items at a time (TrickParkArt), then
    /// drawing it, then the holders and their meshes, then a few colliders and zones a frame
    /// (TrickParkBuilder). Chunks are built well ahead of the rider, so all of it stands long before they
    /// get there. Nothing here draws from the shared seeded stream. A fault switches the park's dressing
    /// off with one warning (as the town's).
    /// </summary>
    public partial class TerrainGenerator
    {
        /// <summary>Colliders and takeoff zones of the trick park added on a frame that built no chunk.</summary>
        private const int TrickParkPiecesPerFrame = 24;

        // The items and coins of the chunk being planned
        private readonly List<TrickParkItem> _trickParkItems = new List<TrickParkItem>();
        private readonly List<TrickParkCoin> _trickParkCoins = new List<TrickParkCoin>();

        // Chunks whose park is still on its way, first come first served
        private readonly List<TrickParkWork> _trickParkWork = new List<TrickParkWork>();

        // The collider meshes made for a chunk, which go when it does
        private readonly Dictionary<TerrainChunk, List<Mesh>> _trickParkMeshes = new Dictionary<TerrainChunk, List<Mesh>>();

        private bool _trickParkFailed;

        /// <summary>One chunk's park on its way: its items, its art, then its solids.</summary>
        private sealed class TrickParkWork
        {
            public TerrainChunk Chunk;
            public List<TrickParkItem> Items;
            public Func<double, double, float> Ground;
            public double OriginX, OriginZ;
            public bool Light;
            public bool Drawn;
            public TrickParkArt.ChunkBuild Art;
            public TrickParkBuilder.ParkSolids Solids;
        }

        partial void TrickPark_AddChunk(TerrainChunk chunk, Vector2Int coord)
        {
            if (_trickParkFailed || chunk == null || !TrickParkLayout.Enabled(_features)) return;

            try
            {
                double originX = coord.x * (double)_chunkSize, originZ = coord.y * (double)_chunkSize, half = _chunkSize * 0.5;
                if (originZ + half <= CourseMap.HighCountryZ) return;

                _trickParkItems.Clear();
                TrickParkLayout.ItemsInRect(_seed, _features, originX - half, originZ - half, originX + half, originZ + half, _trickParkItems);
                if (_trickParkItems.Count == 0) return;

                TrickPark_PlaceCoins(chunk, originX, originZ, half);
                _trickParkWork.Add(new TrickParkWork
                {
                    Chunk = chunk,
                    Items = new List<TrickParkItem>(_trickParkItems),
                    Ground = TrickPark_GroundOf(chunk, originX, originZ),
                    OriginX = originX,
                    OriginZ = originZ,
                    Light = LightTreeLine
                });
            }
            catch (Exception ex)
            {
                TrickPark_Fail(ex);
            }
            finally
            {
                _trickParkItems.Clear();
                _trickParkCoins.Clear();
            }
        }

        partial void TrickPark_Continue()
        {
            if (_trickParkFailed || _trickParkWork.Count == 0) return;

            try
            {
                TrickPark_NextPiece();
            }
            catch (Exception ex)
            {
                TrickPark_Fail(ex);
            }
        }

        partial void TrickPark_ForgetChunk(TerrainChunk chunk)
        {
            for (int i = _trickParkWork.Count - 1; i >= 0; i--)
            {
                if (_trickParkWork[i].Chunk == chunk || _trickParkWork[i].Chunk == null) _trickParkWork.RemoveAt(i);
            }

            if (ReferenceEquals(chunk, null) || !_trickParkMeshes.TryGetValue(chunk, out List<Mesh> meshes)) return;
            _trickParkMeshes.Remove(chunk);
            for (int i = 0; i < meshes.Count; i++)
            {
                if (meshes[i] != null) Destroy(meshes[i]);
            }
        }

        private void TrickPark_Fail(Exception ex)
        {
            _trickParkFailed = true;
            _trickParkWork.Clear();
            Debug.LogWarning("[TerrainGenerator] Trick park switched off: " + ex.Message);
        }

        private void TrickPark_PlaceCoins(TerrainChunk chunk, double originX, double originZ, double half)
        {
            if (_coinPrefab == null) return;

            _trickParkCoins.Clear();
            TrickParkLayout.CoinsInRect(_seed, _features, originX - half, originZ - half, originX + half, originZ + half, _trickParkCoins);
            for (int i = 0; i < _trickParkCoins.Count; i++)
            {
                TrickParkCoin coin = _trickParkCoins[i];
                float x = (float)(coin.X - originX), z = (float)(coin.Z - originZ);
                var localPos = new Vector3(x, chunk.SampleSurfaceHeight(x, z) + (float)coin.Lift + Constants.Powerup.CoinLift, z);
                chunk.SpawnObject(_coinPrefab, localPos, Quaternion.identity, Vector3.one);
                ReserveCoin(chunk, localPos);
            }
        }

        // The first waiting chunk one piece on
        private void TrickPark_NextPiece()
        {
            while (_trickParkWork.Count > 0)
            {
                TrickParkWork work = _trickParkWork[0];
                if (work.Chunk == null)
                {
                    _trickParkWork.RemoveAt(0);
                    continue;
                }

                if (!work.Drawn)
                {
                    if (work.Art == null) work.Art = new TrickParkArt.ChunkBuild(work.Items, work.OriginX, work.OriginZ, work.Ground, work.Light);
                    if (!work.Art.Done)
                    {
                        work.Art.Step();
                        return;
                    }

                    // Drawn once, then the built models are let go
                    work.Drawn = true;
                    TrickPark_Draw(work.Chunk, work.Art.Solids, work.Art.Flat, work.Light);
                    work.Art = null;
                    return;
                }

                if (work.Solids == null)
                {
                    work.Solids = TrickParkBuilder.BuildChunkSolids(work.Chunk.transform, work.Items, work.OriginX, work.OriginZ,
                        work.Ground, GetParkMaterials(), PlainMaterial);
                    _trickParkMeshes[work.Chunk] = work.Solids.Meshes;
                }
                else
                {
                    TrickParkBuilder.AddPending(work.Solids, TrickParkPiecesPerFrame);
                }
                if (work.Solids.Done) _trickParkWork.RemoveAt(0);
                return;
            }
        }

        // The chunk's art drawn: the solids with shadows (not in the light look), what is painted on the snow without
        private void TrickPark_Draw(TerrainChunk chunk, ArtModel solids, ArtModel flat, bool light)
        {
            float show = light ? TrickParkArt.LightShowDistance : TrickParkArt.ShowDistance;
            TrickPark_Detail(chunk, solids, show, !light);
            TrickPark_Detail(chunk, flat, show, false);
            TownBuilder.RegisterGlow(solids, PlainMaterial);
        }

        private void TrickPark_Detail(TerrainChunk chunk, ArtModel model, float show, bool castShadows)
        {
            GroundDetail detail = GroundDetail.Build(model, SnowMaterial, PlainMaterial, chunk.gameObject.layer, show, castShadows);
            if (detail == null) return;

            // The chunk's from here on, whatever happens next
            chunk.AdoptObject(detail.gameObject, Vector3.zero, Quaternion.identity);
            detail.gameObject.name = model.Name;

            Transform band = detail.transform.Find(TrickParkArt.BandPart);
            Material takeoff = band != null ? ParkFeatureBuilder.TakeoffMaterial(GetParkMaterials()) : null;
            Renderer renderer = takeoff != null ? band.GetComponent<Renderer>() : null;
            if (renderer != null) renderer.sharedMaterial = takeoff;
        }

        /// <summary>
        /// The snow's height (chunk-local) at a course x and z, as the chunk's mesh has it, and past the
        /// chunk's edges where its neighbour will build it: a bank or a landing may reach over one.
        /// </summary>
        private Func<double, double, float> TrickPark_GroundOf(TerrainChunk chunk, double originX, double originZ)
        {
            int seed = _seed;
            TerrainFeatureSettings features = _features;
            return (x, z) => ParkFeatureBuilder.StructureGroundHeight(chunk, seed, features, (float)(x - originX), (float)(z - originZ));
        }
    }
}
