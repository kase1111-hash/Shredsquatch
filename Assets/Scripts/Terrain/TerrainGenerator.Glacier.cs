using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using Shredsquatch.Art;
using Shredsquatch.Core;
using Shredsquatch.Procedural;

namespace Shredsquatch.Terrain
{
    public partial class TerrainGenerator
    {
        // Glacier ice: the snow material made pale blue and glossy, with a faint glow so the
        // ice still reads at night, when the glacier is ridden
        private static readonly ArtColor IceColor = new ArtColor(0.68f, 0.87f, 1.00f);
        private static readonly ArtColor IceGlow = new ArtColor(0.05f, 0.10f, 0.14f);
        private const float IceSmoothness = 0.75f;

        private Material _iceMaterial;
        private Material _ownIce;           // the same, when it is this generator's to destroy
        private bool _glacierMeshFailed;
        private bool _glacierArtFailed;

        /// <summary>
        /// The chunk's mesh: with the glacier's ice and crevasse holes, the boulder field's icy creeks, the frozen
        /// lake's ice, thick and thin (a chunk the lake reaches draws all its ice as the lake's),
        /// and the cells a course section leaves out (CourseMap.CellHole). paletteUVs, when
        /// given, are the ground tint's palette coordinates, one per vertex.
        /// </summary>
        private void GenerateChunkMesh(TerrainChunk chunk, Vector2Int coord, float[,] heightMap, float[,] apronMap,
            Vector2[] paletteUVs = null)
        {
            GlacierCell[] glacier = PlanGlacier(coord, heightMap.GetLength(0));
            double half = _chunkSize * 0.5, middle = coord.y * (double)_chunkSize;
            bool lake = glacier != null && LakeLayout.On(_features) && LakeLayout.Reaches(middle - half, middle + half);
            Material ice = glacier == null ? null : lake ? LakeIceMaterial : IceMaterial;
            chunk.GenerateMesh(heightMap, _heightMultiplier, null, apronMap, glacier, ice, paletteUVs, lake ? ThinIceMaterial : null);
        }

        /// <summary>Ice and holes for a chunk's cells; null where there are neither (the chunk is then built as ever).</summary>
        private GlacierCell[] PlanGlacier(Vector2Int coord, int resolution)
        {
            if (_glacierMeshFailed || _features == null || !_features.Enabled) return null;

            try
            {
                return GlacierMesh.Plan(_seed, _features, coord.x, coord.y, _chunkSize, resolution);
            }
            catch (Exception ex)
            {
                // The slope still works as plain snow: say so once and stop trying
                _glacierMeshFailed = true;
                Debug.LogWarning("[TerrainGenerator] Glacier ice and crevasses switched off: " + ex.Message);
                return null;
            }
        }

        /// <summary>
        /// Made once and shared by every glacier chunk: the snow's own shader with its cracks and glow
        /// switched on, or a plain material where that shader does not run.
        /// </summary>
        private Material IceMaterial
        {
            get
            {
                if (_iceMaterial == null) _iceMaterial = MakeIce("GlacierIce", IceColor, IceGlow, IceSmoothness, out _ownIce);
                return _iceMaterial;
            }
        }

        // The frozen lake's two: its thick ice, a shade greener and glossier than the glacier's, and thin ice,
        // the one thing on the mountain this dark. LakeIceArt says what they look like, and draws on them
        private Material _lakeIceMaterial, _ownLakeIce, _thinIceMaterial, _ownThinIce;

        private Material LakeIceMaterial
        {
            get
            {
                if (_lakeIceMaterial == null) _lakeIceMaterial = MakeIce("LakeIce", LakeIceArt.Thick, LakeIceArt.ThickGlow, LakeIceArt.ThickSmoothness, out _ownLakeIce);
                return _lakeIceMaterial;
            }
        }

        private Material ThinIceMaterial
        {
            get
            {
                if (_thinIceMaterial == null) _thinIceMaterial = MakeIce("ThinIce", LakeIceArt.Thin, default, LakeIceArt.ThinSmoothness, out _ownThinIce, false);
                return _thinIceMaterial;
            }
        }

        // own: the same, when it is this generator's to destroy. cracks: the shader's white ones all over it
        private Material MakeIce(string name, ArtColor color, ArtColor glow, float smoothness, out Material own, bool cracks = true)
        {
            own = null;
            Material template = SnowTemplate();
            if (template == _terrainMaterial)
            {
                var look = new ArtPart { Name = name, Color = color, Emission = glow, Smoothness = smoothness };
                return ArtMeshFactory.GetMaterial(look, PlainMaterial);
            }
            own = new Material(template) { name = name };
            own.SetTexture("_BaseMap", Texture2D.whiteTexture);
            own.SetColor("_BaseColor", new Color(color.R, color.G, color.B));
            own.SetColor("_EmissionColor", new Color(glow.R, glow.G, glow.B));
            own.SetFloat("_Smoothness", smoothness);
            own.SetFloat("_ClearCoatMask", cracks ? 1f : 0f);
            return own;
        }

        /// <summary>Crevasse walls and marker wands for this chunk (looked at, never hit), and the coins over its snow bridges.</summary>
        private void AddGlacierDetail(TerrainChunk chunk, Vector2Int coord)
        {
            if (_glacierArtFailed || !GlacierLayout.Enabled(_features)) return;

            // No crevasse opens this high up the mountain
            double downhillEdge = coord.y * (double)_chunkSize + _chunkSize * 0.5;
            if (downhillEdge < GlacierLayout.StartZ + GlacierLayout.CrevasseInset) return;

            try
            {
                LayBridgeCoins(chunk, coord);
                ArtModel model = CrevasseArt.Build(_seed, _features, coord.x, coord.y, _chunkSize,
                    _chunkResolution, chunk.SampleHeight);
                if (model.TriangleCount == 0) return;

                GroundDetail detail = GroundDetail.Build(model, SnowMaterial, PlainMaterial, chunk.gameObject.layer);
                if (detail == null) return;

                // Down a hole or thinner than a broom handle: nothing here needs a shadow
                foreach (MeshRenderer part in detail.GetComponentsInChildren<MeshRenderer>())
                {
                    part.shadowCastingMode = ShadowCastingMode.Off;
                }

                detail.gameObject.name = "Crevasses";
                chunk.AdoptObject(detail.gameObject, Vector3.zero, Quaternion.identity);
            }
            catch (Exception ex)
            {
                // The holes are still there and still deadly; only their walls and wands are missing
                _glacierArtFailed = true;
                Debug.LogWarning("[TerrainGenerator] Crevasse walls and wands switched off: " + ex.Message);
            }
        }

        private readonly List<TerrainFeatures.TrailCoin> _bridgeCoins = new List<TerrainFeatures.TrailCoin>();

        // The coins that lead over the snow bridges: each chunk lays its own
        private void LayBridgeCoins(TerrainChunk chunk, Vector2Int coord)
        {
            if (_coinPrefab == null) return;
            double originX = coord.x * (double)_chunkSize, originZ = coord.y * (double)_chunkSize, half = _chunkSize * 0.5;
            _bridgeCoins.Clear();
            GlacierLayout.BridgeCoinsInRect(_seed, _features, originX - half, originZ - half, originX + half, originZ + half, _bridgeCoins);
            for (int i = 0; i < _bridgeCoins.Count; i++)
            {
                float x = (float)(_bridgeCoins[i].X - originX), z = (float)(_bridgeCoins[i].Z - originZ);
                var at = new Vector3(x, chunk.SampleSurfaceHeight(x, z) + Constants.Powerup.CoinLift, z);
                chunk.SpawnObject(_coinPrefab, at, Quaternion.identity, Vector3.one);
                ReserveCoin(chunk, at);
            }
        }

        /// <summary>True on the ice, where no trees or rocks stand.</summary>
        private bool GlacierClearsTrees(double wx, double wz)
        {
            return _features != null && GlacierLayout.IceAmount(_seed, _features, wx, wz) > 0;
        }

        /// <summary>True where the ground scatter must not go because of the ice.</summary>
        private bool GlacierBlocksScatter(double wx, double wz)
        {
            return _features != null && GlacierLayout.IceAmount(_seed, _features, wx, wz) > 0;
        }
    }
}
