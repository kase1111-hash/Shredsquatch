using System;
using System.Collections.Generic;
using UnityEngine;
using Shredsquatch.Art;
using Shredsquatch.Core;
using Shredsquatch.Procedural;

namespace Shredsquatch.Terrain
{
    /// <summary>
    /// The share of the Alpine Lodge (CourseSection.Lodge, LodgeLayout) in building a chunk. TerrainGenerator.Sections.cs
    /// calls these three and says when. They run for every chunk of the mountain, so each first turns
    /// away a chunk that does not reach the section. A chunk's own frame only plans and places the coins. The rest
    /// waits for frames that built no chunk: the solids and zones first (LodgeColliderBudget a frame), so
    /// nobody ever rides through a wall, then the art a share at a time, then drawing it in one frame.
    /// Nothing here draws from the shared seeded stream.
    /// </summary>
    public partial class TerrainGenerator
    {
        /// <summary>Colliders, zones and grind lines added on a frame that built no chunk.</summary>
        private const int LodgeColliderBudget = 48;

        /// <summary>A frame's share of the art: it stops at the first piece past either (triangles, pieces).</summary>
        private const int LodgeTrianglesPerFrame = 900, LodgePiecesPerFrame = 12;

        private readonly List<LodgePlan> _lodgePlans = new List<LodgePlan>();
        private readonly List<LodgeWork> _lodgeWork = new List<LodgeWork>();

        /// <summary>One chunk's lodge on its way.</summary>
        private sealed class LodgeWork
        {
            public TerrainChunk Chunk;
            public LodgePlan Plan;
            public List<LodgeLayout.CrestTree> Crest;
            public double OriginX, OriginZ, BaseY;
            public Func<double, double, float> Ground;
            public bool Light;
            public LodgeBuilder.LodgeSolids Solids;
            public LodgeHallArt.ChunkBuild Art;
        }

        partial void Lodge_AddChunk(TerrainChunk chunk, Vector2Int coord)
        {
            if (chunk == null || _features == null || !_features.Enabled || !_features.Sections) return;

            double originX = coord.x * (double)_chunkSize, originZ = coord.y * (double)_chunkSize, half = _chunkSize * 0.5;
            double minZ = originZ - half, maxZ = originZ + half;
            if (!Lodge_Reaches(minZ, maxZ)) return;

            _lodgePlans.Clear();
            LodgeLayout.PlansInRect(_seed, _features, originX - half, minZ, originX + half, maxZ, _lodgePlans);
            var crest = new List<LodgeLayout.CrestTree>();
            LodgeLayout.CrestTrees(_seed, _features, originX - half, minZ, originX + half, maxZ, crest);
            if (_lodgePlans.Count == 0 && crest.Count == 0) return;

            // Lanes are two chunks apart and centred on a chunk, so a chunk never has two lodges
            LodgePlan plan = _lodgePlans.Count > 0 ? _lodgePlans[0] : null;
            _lodgePlans.Clear();

            var work = new LodgeWork
            {
                Chunk = chunk,
                Plan = plan,
                Crest = crest,
                OriginX = originX,
                OriginZ = originZ,
                Ground = TownGroundOf(chunk, originX, originZ),
                Light = LightTreeLine
            };
            if (plan != null)
            {
                // The snow under the building is the plan's own floor, so one row of it says where the lodge stands
                double v = Lodge_LevelRow(minZ - plan.StartZ, maxZ - plan.StartZ);
                float x = (float)(plan.CentreX - originX), z = (float)(plan.StartZ + v - originZ);
                work.BaseY = chunk.SampleSurfaceHeight(x, z) - LodgeFloor.Height(v);
                Lodge_PlaceCoins(chunk, plan, work.BaseY, originX, originZ, half);
            }
            _lodgeWork.Add(work);
        }

        // Does any lodge section, with the trees above it on the crest, reach into these rows?
        private static bool Lodge_Reaches(double minZ, double maxZ)
        {
            for (int cycle = Math.Max(0, CourseMap.CycleOf(minZ)); cycle <= CourseMap.CycleOf(maxZ); cycle++)
            {
                double start = CourseMap.SectionStart(CourseSection.Lodge, cycle);
                if (maxZ > start - LodgeLayout.CrestAbove && minZ < start + CourseMap.LodgeLength) return true;
            }
            return false;
        }

        // A row of the terrain's vertices on this chunk, on the lodge's own floor when it has any of that
        private static double Lodge_LevelRow(double v0, double v1)
        {
            double low = Math.Max(v0, LodgeFloor.From), high = Math.Min(v1, LodgeFloor.To);
            if (high < low)
            {
                low = Math.Max(v0, 0);
                high = Math.Min(v1, CourseMap.LodgeLength);
            }
            double v = Math.Round((low + high) * 0.5 / LodgeFloor.Row) * LodgeFloor.Row;
            return Math.Max(low, Math.Min(high, v));
        }

        private void Lodge_PlaceCoins(TerrainChunk chunk, LodgePlan plan, double baseY, double originX, double originZ, double half)
        {
            if (_coinPrefab == null) return;

            foreach (LodgeCoin coin in plan.Coins)
            {
                float x = (float)(plan.CentreX + coin.X - originX), z = (float)(plan.StartZ + coin.V - originZ);
                if (z < -half || z >= half) continue;
                double deck = coin.OnRoof ? plan.DeckAt(coin.X, coin.V) : double.NaN;
                float under = double.IsNaN(deck) ? chunk.SampleSurfaceHeight(x, z) : (float)(baseY + deck);
                var localPos = new Vector3(x, under + (float)coin.Lift + Constants.Powerup.CoinLift, z);
                chunk.SpawnObject(_coinPrefab, localPos, Quaternion.identity, Vector3.one);
                ReserveCoin(chunk, localPos);
            }
        }

        partial void Lodge_Continue()
        {
            while (_lodgeWork.Count > 0)
            {
                LodgeWork work = _lodgeWork[0];
                if (work.Chunk == null)
                {
                    _lodgeWork.RemoveAt(0);
                    continue;
                }

                if (work.Solids == null || !work.Solids.Done)
                {
                    if (work.Solids == null)
                    {
                        work.Solids = new LodgeBuilder.LodgeSolids(work.Chunk, work.Plan, work.Crest, work.OriginX, work.OriginZ,
                            work.BaseY, work.Ground, GetParkMaterials(), _chunkSize);
                    }
                    work.Solids.Add(LodgeColliderBudget);
                    return;
                }

                if (work.Art == null)
                {
                    work.Art = new LodgeHallArt.ChunkBuild(work.Plan, work.Crest, work.OriginX, work.OriginZ, work.BaseY,
                        work.Ground, work.Light, _chunkSize);
                }
                if (!work.Art.Done)
                {
                    int from = work.Art.Model.TriangleCount;
                    for (int i = 0; i < LodgePiecesPerFrame && !work.Art.Done; i++)
                    {
                        work.Art.Step();
                        if (work.Art.Model.TriangleCount - from >= LodgeTrianglesPerFrame) break;
                    }
                    return;
                }

                // Off the list first, so a fault never has it drawn twice
                _lodgeWork.RemoveAt(0);
                Lodge_Draw(work);
                return;
            }
        }

        partial void Lodge_ForgetChunk(TerrainChunk chunk)
        {
            for (int i = _lodgeWork.Count - 1; i >= 0; i--)
            {
                if (_lodgeWork[i].Chunk == chunk || _lodgeWork[i].Chunk == null) _lodgeWork.RemoveAt(i);
            }
        }

        private void Lodge_Draw(LodgeWork work)
        {
            float show = work.Light ? LodgeHallArt.LightShowDistance : LodgeHallArt.ShowDistance;
            // The crest hides the next lodge, so its trees are drawn as far as there is anything to hide
            if (work.Plan == null) show = work.Light ? LodgeHallArt.LightCrestShowDistance : LodgeHallArt.CrestShowDistance;
            ArtModel model = work.Art.Model;
            GroundDetail detail = GroundDetail.Build(model, SnowMaterial, PlainMaterial, work.Chunk.gameObject.layer, show, !work.Light && work.Plan != null);
            if (detail == null) return;
            detail.gameObject.name = LodgeHallArt.ModelName;
            work.Chunk.AdoptObject(detail.gameObject, Vector3.zero, Quaternion.identity);

            // The windows dim by day with the town's; the signs, lamps and fires do not
            var windows = new ArtModel { Name = model.Name };
            for (int i = 0; i < model.Parts.Count; i++)
            {
                if (LodgeHallArt.GlowsWithTheTown(model.Parts[i].Name)) windows.Parts.Add(model.Parts[i]);
            }
            if (windows.Parts.Count > 0) TownBuilder.RegisterGlow(windows, PlainMaterial);
        }
    }
}
