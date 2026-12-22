using System;
using System.Collections.Generic;
using UnityEngine;
using Shredsquatch.Art;
using Shredsquatch.Core;
using Shredsquatch.Player;
using Shredsquatch.Procedural;

namespace Shredsquatch.Terrain
{
    /// <summary>
    /// The share of the boulder field (CourseSection.Boulders, BoulderFieldLayout) in building a chunk. TerrainGenerator.Sections.cs
    /// calls these three and says when. They run for every chunk of the mountain, so each turns away a
    /// chunk that does not reach the section first. A chunk's own frame only plans and places the coins; the
    /// rest waits for frames that built no chunk, one piece a frame: the solids first
    /// (the ramps' decks, then BoulderSolidsPerFrame boulders at a time), then the boulders' art a few at a time,
    /// the creeks' edges a stretch at a time, and the drawing of each. Nothing here draws from the shared
    /// seeded stream.
    /// </summary>
    public partial class TerrainGenerator
    {
        /// <summary>Boulders made solid on a frame that built no chunk.</summary>
        private const int BoulderSolidsPerFrame = 48;

        /// <summary>The creeks' edges are drawn in this many stretches of the chunk, one a frame.</summary>
        private const int BoulderEdgeSteps = 8;

        /// <summary>How far off the boulders and the ramps are drawn (m), on the full and the light quality.</summary>
        private const float BoulderShowDistance = 288f, BoulderLightShowDistance = 176f;

        /// <summary>A solid boulder's ball is this share of its radius: its corners are cut, so none is hit beside it.</summary>
        private const float BoulderBall = 0.92f;

        // The coins of the chunk being planned, x then z
        private readonly List<double> _boulderCoins = new List<double>();

        // Chunks whose boulders are still on their way, first come first served
        private readonly List<BoulderWork> _boulderWork = new List<BoulderWork>();

        // The ramps' collider meshes, which go when their chunk does
        private readonly Dictionary<TerrainChunk, List<Mesh>> _boulderMeshes = new Dictionary<TerrainChunk, List<Mesh>>();

        /// <summary>One chunk's boulder field on its way.</summary>
        private sealed class BoulderWork
        {
            public TerrainChunk Chunk;
            public double OriginX, OriginZ;
            public Func<double, double, float> Ground;
            public bool Light;
            public readonly List<BoulderRock> Rocks = new List<BoulderRock>();
            public readonly List<BoulderRamp> Ramps = new List<BoulderRamp>();

            public int NextRamp, NextRock, NextEdge;
            public GameObject Solids;
            public BoulderArt.ChunkBuild Art;
            public bool ArtDrawn;
            public ModelBuilder Ice;
        }

        partial void Boulders_AddChunk(TerrainChunk chunk, Vector2Int coord)
        {
            if (chunk == null || _features == null || !_features.Enabled || !_features.Sections) return;

            double originX = coord.x * (double)_chunkSize, originZ = coord.y * (double)_chunkSize, half = _chunkSize * 0.5;
            if (!BoulderFieldLayout.Reaches(originZ - half, originZ + half)) return;

            var work = new BoulderWork
            {
                Chunk = chunk, OriginX = originX, OriginZ = originZ,
                Ground = TownGroundOf(chunk, originX, originZ),
                Light = LightTreeLine
            };
            BoulderFieldLayout.RocksInRect(_seed, _features, originX - half, originZ - half, originX + half, originZ + half, work.Rocks);
            CragLayout.ClearRocks(_seed, _features, work.Rocks);
            BoulderFieldLayout.RampsInRect(_seed, _features, originX - half, originZ - half, originX + half, originZ + half, work.Ramps);
            _boulderWork.Add(work);

            BouldersPlaceCoins(chunk, originX, originZ, half);
        }

        partial void Boulders_Continue()
        {
            while (_boulderWork.Count > 0)
            {
                BoulderWork work = _boulderWork[0];
                if (work.Chunk == null)
                {
                    _boulderWork.RemoveAt(0);
                    continue;
                }
                if (BouldersNextPiece(work)) _boulderWork.RemoveAt(0);
                return;
            }
        }

        partial void Boulders_ForgetChunk(TerrainChunk chunk)
        {
            for (int i = _boulderWork.Count - 1; i >= 0; i--)
            {
                if (_boulderWork[i].Chunk == chunk || _boulderWork[i].Chunk == null) _boulderWork.RemoveAt(i);
            }

            if (chunk == null || !_boulderMeshes.TryGetValue(chunk, out List<Mesh> meshes)) return;
            _boulderMeshes.Remove(chunk);
            for (int i = 0; i < meshes.Count; i++)
            {
                if (meshes[i] != null) Destroy(meshes[i]);
            }
        }

        // The trails down the creeks and the heads the ramps lead to
        private void BouldersPlaceCoins(TerrainChunk chunk, double originX, double originZ, double half)
        {
            if (_coinPrefab == null) return;

            _boulderCoins.Clear();
            BoulderFieldLayout.CoinsInRect(_seed, _features, originX - half, originZ - half, originX + half, originZ + half, _boulderCoins);
            for (int i = 0; i + 1 < _boulderCoins.Count; i += 2)
            {
                float x = (float)(_boulderCoins[i] - originX), z = (float)(_boulderCoins[i + 1] - originZ);
                var localPos = new Vector3(x, chunk.SampleSurfaceHeight(x, z) + Constants.Powerup.CoinLift, z);
                chunk.SpawnObject(_coinPrefab, localPos, Quaternion.identity, Vector3.one);
                ReserveCoin(chunk, localPos);
            }
        }

        // One piece of a chunk's boulder field; true when it was the last
        private bool BouldersNextPiece(BoulderWork work)
        {
            if (work.NextRamp < work.Ramps.Count)
            {
                BouldersAddRampSolid(work, work.Ramps[work.NextRamp++]);
                return false;
            }

            if (work.NextRock < work.Rocks.Count)
            {
                BouldersAddSolids(work);
                return false;
            }

            if (!work.ArtDrawn)
            {
                if (work.Art == null) work.Art = new BoulderArt.ChunkBuild(work.Rocks, work.OriginX, work.OriginZ, work.Ground, work.Light);
                if (!work.Art.Done)
                {
                    work.Art.Step();
                    return false;
                }

                // Drawn once, then the built models are let go
                work.ArtDrawn = true;
                BoulderArt.ChunkBuild art = work.Art;
                work.Art = null;
                BouldersDraw(work, art.Tall, true);
                BouldersDraw(work, art.Low, false);
                return false;
            }

            if (work.Ice == null)
            {
                work.Ice = new ModelBuilder("BoulderIce");
                for (int i = 0; i < work.Ramps.Count; i++)
                {
                    BoulderRamp ramp = work.Ramps[i];
                    BoulderRampArt.Add(work.Ice, in ramp, work.OriginX, work.OriginZ, work.Ground, work.Light);
                }
                return false;
            }

            int step = work.NextEdge++;
            if (step < BoulderEdgeSteps)
            {
                int cells = _chunkResolution - 1;
                BoulderCreekArt.AddEdges(work.Ice, _seed, work.OriginX, work.OriginZ, _chunkSize, cells,
                    cells * step / BoulderEdgeSteps, cells * (step + 1) / BoulderEdgeSteps, work.Ground);
                return false;
            }
            BouldersDraw(work, work.Ice.Build(), false);
            return true;
        }

        private void BouldersDraw(BoulderWork work, ArtModel model, bool castShadows)
        {
            GroundDetail detail = GroundDetail.Build(model, SnowMaterial, PlainMaterial, work.Chunk.gameObject.layer,
                work.Light ? BoulderLightShowDistance : BoulderShowDistance, castShadows);
            if (detail == null) return;

            detail.gameObject.name = model.Name;
            work.Chunk.AdoptObject(detail.gameObject, Vector3.zero, Quaternion.identity);
        }

        // The next few boulders made solid: balls on one holder, tagged so that hitting one fast is a crash
        private void BouldersAddSolids(BoulderWork work)
        {
            int added = 0;
            for (; work.NextRock < work.Rocks.Count && added < BoulderSolidsPerFrame; work.NextRock++)
            {
                BoulderRock rock = work.Rocks[work.NextRock];
                if (!rock.Solid) continue;

                if (work.Solids == null)
                {
                    work.Solids = new GameObject("BoulderSolids");
                    int obstacles = LayerMask.NameToLayer("Obstacles");
                    if (obstacles >= 0) work.Solids.layer = obstacles;
                    work.Solids.tag = "Rock";
                    work.Chunk.AdoptObject(work.Solids, Vector3.zero, Quaternion.identity);
                }

                // Its top at the boulder's own, whatever part of the ball is then under the snow
                var ball = work.Solids.AddComponent<SphereCollider>();
                ball.radius = (float)rock.Radius * BoulderBall;
                ball.center = new Vector3((float)(rock.X - work.OriginX),
                    work.Ground(rock.X, rock.Z) + (float)rock.Height - ball.radius, (float)(rock.Z - work.OriginZ));
                added++;
            }
        }

        // One ramp's deck: ridden like the ground, icy underfoot, with its own takeoff
        private void BouldersAddRampSolid(BoulderWork work, BoulderRamp ramp)
        {
            Mesh mesh = ArtMeshFactory.BuildMesh("BoulderRampSolid", BoulderRampArt.Solid(in ramp, work.OriginX, work.OriginZ, work.Ground), forCollider: true);
            if (!_boulderMeshes.TryGetValue(work.Chunk, out List<Mesh> meshes))
            {
                meshes = new List<Mesh>();
                _boulderMeshes[work.Chunk] = meshes;
            }
            meshes.Add(mesh);

            var root = new GameObject("BoulderRamp");
            work.Chunk.AdoptObject(root, Vector3.zero, Quaternion.identity);
            int ground = LayerMask.NameToLayer("Ground");
            if (ground >= 0) root.layer = ground;
            root.AddComponent<IceDeck>();
            root.AddComponent<MeshCollider>().sharedMesh = mesh;

            Vec3 lip = BoulderRampArt.Lip(in ramp, work.OriginX, work.OriginZ, work.Ground, out float angle);
            ParkFeatureBuilder.AddTakeoffZone(root.transform, new TakeoffSpec
            {
                Ramp = JumpController.RampType.MediumRamp,
                Lip = new Vector3(lip.X, lip.Y, lip.Z),
                Yaw = Mathf.Atan2((float)ramp.DirX, (float)ramp.DirZ) * Mathf.Rad2Deg,
                DeckAngle = angle,
                DeckLength = BoulderTakeoffLength,
                Width = (float)ramp.Width,
                NoStripe = true,
                NoBand = true       // the lime is part of the ramp's own art
            }, GetParkMaterials());
        }

        /// <summary>The length of the ramp's deck, back from the lip, that its takeoff counts as (m): the curve's steeper half.</summary>
        private const float BoulderTakeoffLength = 6f;
    }
}
