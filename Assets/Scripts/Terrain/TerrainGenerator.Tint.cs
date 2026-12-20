using UnityEngine;

namespace Shredsquatch.Terrain
{
    public partial class TerrainGenerator
    {
        private Material _tintMaterial;         // the ground's own copy of the snow material, made once
        private Texture2D _tintPalette;         // its base map: GroundTint's palette
        private bool _tintMaterialFailed;       // the copy could not be made: the ground stays plain
        private bool _tintFailed;               // a tint could not be built: every chunk gets the plain texel
        private float[] _tintScratch;           // two floats per vertex, reused chunk after chunk
        private Vector2[] _tintUVs;             // the same as vectors; Mesh.uv copies it, so it is reused too
        private System.Func<double, double, double> _tintGrove;

        /// <summary>
        /// The material every chunk's ground is drawn with: a copy of the snow material whose base
        /// map is the ground tint's palette (GroundTint) and whose base colour is white, so the
        /// palette alone gives the colour and its plain texel is the snow's own. Made once. Never
        /// _terrainMaterial itself: the park pieces, drifts, props and critters are made from it
        /// and would take on the palette. If the copy cannot be made, the ground is drawn with
        /// _terrainMaterial, plain as it always was, and a warning says so once.
        /// </summary>
        private Material ChunkGroundMaterial()
        {
            if (_tintMaterial != null) return _tintMaterial;
            if (_tintMaterialFailed) return _terrainMaterial;

            Texture2D palette = null;
            Material material = null;
            try
            {
                if (_terrainMaterial == null) throw new System.InvalidOperationException("there is no snow material to copy");

                palette = TintBuildPalette();
                material = new Material(_terrainMaterial) { name = "SnowGround" };

                // URP Lit samples _BaseMap with UV0 and no keyword; the built-in shaders call it _MainTex
                string baseMap = material.HasProperty("_BaseMap") ? "_BaseMap"
                    : material.HasProperty("_MainTex") ? "_MainTex" : null;
                if (baseMap == null) throw new System.InvalidOperationException("the snow material has no base map");

                material.SetTexture(baseMap, palette);
                material.SetTextureScale(baseMap, Vector2.one);
                material.SetTextureOffset(baseMap, Vector2.zero);
                if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", Color.white);
                if (material.HasProperty("_Color")) material.SetColor("_Color", Color.white);

                _tintPalette = palette;
                _tintMaterial = material;
                return material;
            }
            catch (System.Exception ex)
            {
                _tintMaterialFailed = true;
                TintDestroy(material);
                TintDestroy(palette);
                Debug.LogWarning("[TerrainGenerator] Ground tint switched off, the ground is plain snow: " + ex.Message);
                return _terrainMaterial;
            }
        }

        /// <summary>
        /// Palette coordinates (UV0) for each of a chunk's vertices, row by row, from its apron
        /// height map (map[x + 1, y + 1] is vertex (x, y)): GroundTint.Build, with the grove cover
        /// the trees themselves stand by. Null only while the ground is drawn without the palette,
        /// when UV0 means nothing. Once the ground has the palette this always returns one UV per
        /// vertex, since a null or short array would leave the chunk's 0-1 grid in UV0 and stretch
        /// the whole palette across it: if the tint cannot be built (said once, and not tried
        /// again) every vertex gets the plain snow's texel. The array is reused for the next chunk;
        /// TerrainChunk hands it straight to Mesh.uv, which copies it.
        /// </summary>
        private Vector2[] BuildGroundTint(Vector2Int coord, float[,] apronMap)
        {
            if (_tintMaterial == null) return null;

            int count = _chunkResolution * _chunkResolution;
            if (!_tintFailed)
            {
                try
                {
                    if (_tintScratch == null || _tintScratch.Length != 2 * count) _tintScratch = new float[2 * count];
                    if (_tintGrove == null) _tintGrove = (x, z) => GroveCover((float)x, (float)z);

                    GroundTint.Build(_seed, _features, coord.x, coord.y, _chunkSize, apronMap, _heightMultiplier,
                        _tintGrove, _tintScratch);
                    return TintVectors(_tintScratch, count);
                }
                catch (System.Exception ex)
                {
                    _tintFailed = true;
                    Debug.LogWarning("[TerrainGenerator] Ground tint switched off, the ground is plain snow: " + ex.Message);
                }
            }

            float[] plain = _tintScratch != null && _tintScratch.Length == 2 * count ? _tintScratch : new float[2 * count];
            GroundTint.FillPlain(plain);
            return TintVectors(plain, count);
        }

        /// <summary>
        /// Destroys the ground's material and palette. TerrainGenerator.OnDestroy should call it,
        /// as it destroys the park materials.
        /// </summary>
        private void TintRelease()
        {
            TintDestroy(_tintMaterial);
            TintDestroy(_tintPalette);
            _tintMaterial = null;
            _tintPalette = null;
        }

        private Vector2[] TintVectors(float[] uv, int count)
        {
            if (_tintUVs == null || _tintUVs.Length != count) _tintUVs = new Vector2[count];
            for (int i = 0; i < count; i++)
            {
                _tintUVs[i] = new Vector2(uv[2 * i], uv[2 * i + 1]);
            }
            return _tintUVs;
        }

        /// <summary>The palette as an sRGB texture with no mipmaps, clamped and filtered, as the snow tracks' is.</summary>
        private static Texture2D TintBuildPalette()
        {
            var palette = new Texture2D(GroundTint.Columns, GroundTint.Rows, TextureFormat.RGBA32, false)
            {
                name = "SnowGroundPalette",
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };

            var pixels = new Color32[GroundTint.Columns * GroundTint.Rows];
            for (int row = 0; row < GroundTint.Rows; row++)
            {
                for (int column = 0; column < GroundTint.Columns; column++)
                {
                    GroundTint.Texel(column, row, out float r, out float g, out float b);
                    pixels[row * GroundTint.Columns + column] = new Color32(TintByte(r), TintByte(g), TintByte(b), 255);
                }
            }

            palette.SetPixels32(pixels);
            palette.Apply(false, true);
            return palette;
        }

        private static byte TintByte(float value)
        {
            return (byte)Mathf.RoundToInt(Mathf.Clamp01(value) * 255f);
        }

        private static void TintDestroy(Object thing)
        {
            if (thing == null) return;
            if (Application.isPlaying) Destroy(thing);
            else DestroyImmediate(thing);
        }
    }
}
