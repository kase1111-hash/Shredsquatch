using UnityEngine;
using Shredsquatch.Art;
using Shredsquatch.Core;
using Shredsquatch.Player;

namespace Shredsquatch.Sasquatch
{
    /// <summary>
    /// The Sasquatch's body (SasquatchBodyArt) and coats (SasquatchCoat) as Unity meshes and textures: each made
    /// the first time one is worn and shared by every Sasquatch from then on, the hunt's, the film's and the
    /// credits'. One that cannot be made is null, and is not tried again.
    /// </summary>
    public static class SasquatchLook
    {
        private const int Pieces = (int)SasquatchPiece.FootRight + 1;
        private const int Skins = (int)SasquatchSkinType.Golden + 1;

        private static readonly Mesh[] _meshes = new Mesh[Pieces];
        private static readonly Texture2D[] _coats = new Texture2D[Skins];
        private static Texture2D _eye;
        private static bool _failed;

        // With domain reload off in the editor, statics outlive the objects they point at
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            System.Array.Clear(_meshes, 0, _meshes.Length);
            System.Array.Clear(_coats, 0, _coats.Length);
            _eye = null;
            _failed = false;
        }

        public static Mesh Mesh(SasquatchPiece piece)
        {
            int i = (int)piece;
            if (_meshes[i] != null || _failed) return _meshes[i];
            try
            {
                _meshes[i] = RiderBody.MeshOf("Sasquatch_" + piece, SasquatchBodyArt.Build(piece));
            }
            catch (System.Exception ex)
            {
                Fail(ex);
            }
            return _meshes[i];
        }

        /// <summary>The picture a skin's body wears: about 0.7 MB with its mipmaps, so only those that are worn are made.</summary>
        public static Texture2D Coat(SasquatchSkinType skin)
        {
            int i = Mathf.Clamp((int)skin, 0, Skins - 1);
            if (_coats[i] != null || _failed) return _coats[i];
            try
            {
                _coats[i] = Picture("SasquatchCoat_" + skin, SasquatchCoat.Of(skin).Paint(), SasquatchCoat.Width, SasquatchCoat.Height, TextureWrapMode.Repeat);
            }
            catch (System.Exception ex)
            {
                Fail(ex);
            }
            return _coats[i];
        }

        public static Texture2D Eye()
        {
            if (_eye != null || _failed) return _eye;
            try
            {
                _eye = Picture("SasquatchEye", SasquatchCoat.PaintEye(), SasquatchCoat.EyeSize, SasquatchCoat.EyeSize, TextureWrapMode.Clamp);
            }
            catch (System.Exception ex)
            {
                Fail(ex);
            }
            return _eye;
        }

        private static void Fail(System.Exception ex)
        {
            _failed = true;
            Debug.LogWarning("[SasquatchLook] Could not make the Sasquatch's body, it stays plain: " + ex.Message);
        }

        private static Texture2D Picture(string name, byte[] pixels, int width, int height, TextureWrapMode down)
        {
            var texture = new Texture2D(width, height, TextureFormat.RGBA32, true, false)
            {
                name = name,
                wrapModeU = TextureWrapMode.Clamp,
                wrapModeV = down,
                filterMode = FilterMode.Trilinear,
                anisoLevel = 4
            };
            texture.SetPixelData(pixels, 0);
            texture.Apply(true, true);
            return texture;
        }
    }
}
