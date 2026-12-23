using Shredsquatch.Core;
using UnityEngine;

namespace Shredsquatch.Terrain
{
    public partial class TerrainGenerator
    {
        // How strongly the snow's pattern shows (SnowGround.shader). Looked at from 0.5 to 10.6 km down:
        // the grain and ripples show by day and by headlamp, and the mean colour stays within one level in
        // 255 of the plain snow's, so the ski tracks still match.
        private const float SnowGrainContrast = 0.12f;
        private const float SnowLean = 0.2f;
        private const float SnowCombLines = 0.05f;
        private const float SnowGlints = 0.9f;

        private static readonly int SnowPatternId = Shader.PropertyToID("_SnowPattern");

        private Material _snowTemplate;     // the snow with its pattern, made once; or _terrainMaterial
        private Material _snowCover;        // the same in the snow's own white, for drifts and caps
        private Texture2D _snowGrain, _snowWind;

        /// <summary>
        /// What the ground's material is copied from: _snowGroundMaterial with its two patterns
        /// (SnowTile) in it. _terrainMaterial, the plain snow, where there is none, where the device
        /// cannot run its shader or where the patterns cannot be made; a warning then says so once.
        /// </summary>
        private Material SnowTemplate()
        {
            if (_snowTemplate != null) return _snowTemplate;
            _snowTemplate = _terrainMaterial;
            if (_snowGroundMaterial == null) return _snowTemplate;

            Material patterned = null;
            try
            {
                Shader shader = _snowGroundMaterial.shader;
                if (shader == null || !shader.isSupported) throw new System.InvalidOperationException("its shader does not run here");

                // A phone's screen shows no difference between more samples than two
                int samples = WebPage.TouchFirst ? 2 : 4;
                _snowGrain = SnowTexture("SnowGrain", SnowTile.GrainSize, SnowTile.Grain(), samples);
                _snowWind = SnowTexture("SnowWind", SnowTile.WindSize, SnowTile.Wind(), samples);

                patterned = new Material(_snowGroundMaterial) { name = "SnowPattern" };
                patterned.SetTexture("_SnowGrain", _snowGrain);
                patterned.SetTexture("_SnowWind", _snowWind);
                Shader.SetGlobalVector(SnowPatternId, new Vector4(SnowGrainContrast, SnowLean, SnowCombLines, SnowGlints));
                _snowTemplate = patterned;
            }
            catch (System.Exception ex)
            {
                TintDestroy(patterned);
                SnowDestroyTextures();
                Debug.LogWarning("[TerrainGenerator] Snow pattern switched off, the snow is plain: " + ex.Message);
            }
            return _snowTemplate;
        }

        // The drifts' and caps' snow: the pattern, in _terrainMaterial's own colour. Null before the
        // generator has its materials.
        private Material SnowCover()
        {
            if (_snowCover != null) return _snowCover;
            if (_terrainMaterial == null) return null;

            Material template = SnowTemplate();
            if (template == _terrainMaterial) return _terrainMaterial;

            _snowCover = new Material(template) { name = "SnowCover" };
            if (_terrainMaterial.HasProperty("_BaseColor")) _snowCover.SetColor("_BaseColor", _terrainMaterial.GetColor("_BaseColor"));
            return _snowCover;
        }

        /// <summary>Destroys the snow's copies and patterns, never the two materials the scene gave. OnDestroy calls it.</summary>
        private void SnowRelease()
        {
            if (_snowTemplate != _terrainMaterial) TintDestroy(_snowTemplate);
            TintDestroy(_snowCover);
            TintDestroy(_ownIce);
            TintDestroy(_ownLakeIce);
            TintDestroy(_ownThinIce);
            SnowDestroyTextures();
            _snowTemplate = null;
            _snowCover = null;
            _ownIce = null;
            _iceMaterial = null;
            _ownLakeIce = null;
            _lakeIceMaterial = null;
            _ownThinIce = null;
            _thinIceMaterial = null;
        }

        private void SnowDestroyTextures()
        {
            TintDestroy(_snowGrain);
            TintDestroy(_snowWind);
            _snowGrain = null;
            _snowWind = null;
        }

        // Numbers, not colours, so linear; and its own mipmaps, whose mean is the first level's
        private static Texture2D SnowTexture(string name, int size, byte[] pixels, int samples)
        {
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, true, true)
            {
                name = name,
                wrapMode = TextureWrapMode.Repeat,
                filterMode = FilterMode.Trilinear,
                anisoLevel = samples
            };
            texture.SetPixelData(pixels, 0);
            texture.Apply(true, true);
            return texture;
        }
    }
}
