using System;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Shredsquatch.Core
{
    /// <summary>
    /// A player's picture, decoded and ready to be fitted on a board: solid pixels the right way up, no
    /// longer than Longest on a side, and a small JPG of just them to keep. Whatever else was in the file
    /// he chose (where the photo was taken, say) is not kept.
    /// </summary>
    public sealed class BoardPicture
    {
        /// <summary>The long side at most, in pixels: a little over a face's own length, which leaves some room to zoom.</summary>
        public const int Longest = 1536;

        private const int Quality = 90;

        /// <summary>R, G, B, A, bottom row first.</summary>
        public readonly byte[] Pixels;
        public readonly int Width, Height;

        /// <summary>The JPG to keep.</summary>
        public readonly byte[] File;

        private BoardPicture(byte[] pixels, int width, int height, byte[] file)
        {
            Pixels = pixels;
            Width = width;
            Height = height;
            File = file;
        }

        /// <summary>
        /// Decode a file. Null when it cannot be, and state says why. clean is for a file the game or its page
        /// made itself, which is kept as it is instead of being pressed into a JPG once more.
        /// </summary>
        public static BoardPicture Read(byte[] file, bool clean, out PictureState state)
        {
            state = PictureState.NotAPicture;
            if (file == null || file.Length == 0) return null;
            if (file.Length > PictureFile.MaxBytes)
            {
                state = PictureState.TooBig;
                return null;
            }
            PictureInfo info = PictureFile.Inspect(file);
            if (info.Kind == PictureKind.None) return null;
            if (!PictureFile.Fits(info))
            {
                state = PictureState.TooBig;
                return null;
            }

            Texture2D texture = null;
            try
            {
                texture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                // A file it cannot read leaves a small stand-in, so the size is asked too
                if (!texture.LoadImage(file, false) || texture.width != info.Width || texture.height != info.Height) return null;

                int width = info.Width, height = info.Height;
                byte[] pixels = Solid(texture.GetPixels32());
                byte[] sized = PictureFile.Shrink(pixels, ref width, ref height, Longest);
                byte[] upright = PictureFile.Upright(sized, ref width, ref height, info.Orientation);

                byte[] kept = file;
                if (!clean || upright != pixels || info.Kind != PictureKind.Jpeg) kept = Press(upright, width, height);
                state = PictureState.Ready;
                return new BoardPicture(upright, width, height, kept);
            }
            catch (Exception e)
            {
                // Out of memory on a small device, most likely
                Debug.LogWarning("[BoardPicture] A picture could not be read: " + e.Message);
                state = PictureState.Failed;
                return null;
            }
            finally
            {
                Discard(texture);
            }
        }

        /// <summary>The picture as a texture to show on a page. The caller destroys it.</summary>
        public Texture2D ToTexture()
        {
            var texture = new Texture2D(Width, Height, TextureFormat.RGBA32, true)
            {
                name = "Board Picture",
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Trilinear,
                ignoreMipmapLimit = true
            };
            texture.SetPixelData(Pixels, 0);
            texture.Apply(true, true);
            return texture;
        }

        private static byte[] Press(byte[] pixels, int width, int height)
        {
            var texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
            try
            {
                texture.SetPixelData(pixels, 0);
                texture.Apply(false, false);
                return texture.EncodeToJPG(Quality);
            }
            finally
            {
                Discard(texture);
            }
        }

        // What shows through a sticker or a logo with no background is white
        private static byte[] Solid(Color32[] from)
        {
            var to = new byte[from.Length * 4];
            for (int i = 0, at = 0; i < from.Length; i++, at += 4)
            {
                Color32 c = from[i];
                if (c.a < 255)
                {
                    int white = 255 * (255 - c.a);
                    c.r = (byte)((c.r * c.a + white) / 255);
                    c.g = (byte)((c.g * c.a + white) / 255);
                    c.b = (byte)((c.b * c.a + white) / 255);
                }
                to[at] = c.r;
                to[at + 1] = c.g;
                to[at + 2] = c.b;
                to[at + 3] = 255;
            }
            return to;
        }

        private static void Discard(Texture2D texture)
        {
            if (texture == null) return;
            if (Application.isPlaying) Object.Destroy(texture);
            else Object.DestroyImmediate(texture);
        }
    }
}
