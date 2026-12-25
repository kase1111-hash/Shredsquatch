using UnityEngine;
using Shredsquatch.Art;
using Shredsquatch.Procedural;
using Shredsquatch.Rendering;

namespace Shredsquatch.Terrain
{
    /// <summary>
    /// The materials every ice river shares, made when the first one is come to and kept: the vault and the frozen walls, each one of IceRiverTile's
    /// pictures that is both its colour and the light in it, and the falling light. TerrainGenerator.IceRiver.cs paints the pictures some
    /// rows a frame before it builds anything that wears them.
    /// </summary>
    public static class IceRiverLook
    {
        // A frame's worth of a picture
        private const int Rows = 32;

        private static Material _vault, _wall, _light;
        private static Texture2D _vaultPicture, _wallPicture;
        private static byte[] _picture;
        private static int _row;
        private static bool _noLight;

        // With domain reload off in the editor, statics outlive the objects they point at
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            _vault = _wall = _light = null;
            _vaultPicture = _wallPicture = null;
            _picture = null;
            _row = 0;
            _noLight = false;
        }

        /// <summary>Paints on. False once both pictures are there.</summary>
        public static bool Paint()
        {
            if (_vaultPicture != null && _wallPicture != null) return false;
            if (_picture == null) _picture = new byte[IceRiverTile.Size * IceRiverTile.Size * 4];
            bool wall = _vaultPicture != null;
            IceRiverTile.Paint(_picture, wall, _row, Rows);
            _row += Rows;
            if (_row < IceRiverTile.Size) return true;

            _row = 0;
            Texture2D done = NewPicture(wall);
            if (wall) _wallPicture = done;
            else _vaultPicture = done;
            if (wall) _picture = null;
            return !wall;
        }

        /// <summary>The vault's material, or the walls', copied from the terrain's plain one the first time.</summary>
        public static Material Ice(bool wall, Material template)
        {
            Material material = wall ? _wall : _vault;
            if (material != null) return material;
            while (Paint()) { }
            Texture2D picture = wall ? _wallPicture : _vaultPicture;
            material = ProceduralRig.CreateMaterial(template, Color.white);
            material.name = wall ? "River wall" : "River vault";
            ArtMeshFactory.SetTexture(material, picture);
            if (material.HasProperty("_EmissionMap")) material.SetTexture("_EmissionMap", picture);
            if (material.HasProperty("_Smoothness")) material.SetFloat("_Smoothness", IceRiverTile.Smoothness);
            if (material.HasProperty("_Metallic")) material.SetFloat("_Metallic", 0f);
            ArtColor glow = IceRiverTile.GlowOver;
            ProceduralRig.SetEmission(material, new Color(glow.R, glow.G, glow.B));
            if (wall) _wall = material;
            else _vault = material;
            return material;
        }

        /// <summary>What the light through the holes is drawn with, or null in a build that has no shader which can add light.</summary>
        public static Material Light
        {
            get
            {
                if (_light != null || _noLight) return _light;
                _light = SoftTrailMaterial.Create(SoftTrailMaterial.FogQueue, "River light");
                if (_light != null && !SoftTrailMaterial.HasAdd)
                {
                    if (Application.isPlaying) Object.Destroy(_light);
                    else Object.DestroyImmediate(_light);
                    _light = null;
                }
                _noLight = _light == null;
                return _light;
            }
        }

        private static Texture2D NewPicture(bool wall)
        {
            var picture = new Texture2D(IceRiverTile.Size, IceRiverTile.Size, TextureFormat.RGBA32, true, false)
            {
                name = wall ? "River wall" : "River vault",
                wrapModeU = TextureWrapMode.Repeat,
                wrapModeV = wall ? TextureWrapMode.Clamp : TextureWrapMode.Repeat,
                filterMode = FilterMode.Bilinear,
                anisoLevel = 4,
                hideFlags = HideFlags.DontSave
            };
            picture.SetPixelData(_picture, 0);
            picture.Apply(true, true);
            return picture;
        }
    }
}
