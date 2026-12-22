using System;
using UnityEngine;
using UnityEngine.Rendering;
using Shredsquatch.Art;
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
        /// The chunk's mesh: with the glacier's ice and crevasse holes, the boulder field's icy creeks
        /// and the cells a course section leaves out (CourseMap.CellHole). paletteUVs, when
        /// given, are the ground tint's palette coordinates, one per vertex.
        /// </summary>
        private void GenerateChunkMesh(TerrainChunk chunk, Vector2Int coord, float[,] heightMap, float[,] apronMap,
            Vector2[] paletteUVs = null)
        {
            GlacierCell[] glacier = PlanGlacier(coord, heightMap.GetLength(0));
            chunk.GenerateMesh(heightMap, _heightMultiplier, null, apronMap, glacier, glacier != null ? IceMaterial : null, paletteUVs);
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
                if (_iceMaterial == null)
                {
                    Material template = SnowTemplate();
                    if (template != _terrainMaterial)
                    {
                        _iceMaterial = _ownIce = new Material(template) { name = "GlacierIce" };
                        _ownIce.SetTexture("_BaseMap", Texture2D.whiteTexture);
                        _ownIce.SetColor("_BaseColor", new Color(IceColor.R, IceColor.G, IceColor.B));
                        _ownIce.SetColor("_EmissionColor", new Color(IceGlow.R, IceGlow.G, IceGlow.B));
                        _ownIce.SetFloat("_Smoothness", IceSmoothness);
                        _ownIce.SetFloat("_ClearCoatMask", 1f);
                        return _iceMaterial;
                    }
                    var look = new ArtPart { Name = "GlacierIce", Color = IceColor, Emission = IceGlow, Smoothness = IceSmoothness };
                    _iceMaterial = ArtMeshFactory.GetMaterial(look, PlainMaterial);
                }
                return _iceMaterial;
            }
        }

        /// <summary>Crevasse walls and marker wands for this chunk (looked at, never hit).</summary>
        private void AddGlacierDetail(TerrainChunk chunk, Vector2Int coord)
        {
            if (_glacierArtFailed || !GlacierLayout.Enabled(_features)) return;

            // No crevasse opens this high up the mountain
            double downhillEdge = coord.y * (double)_chunkSize + _chunkSize * 0.5;
            if (downhillEdge < GlacierLayout.StartZ + GlacierLayout.CrevasseInset) return;

            try
            {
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
