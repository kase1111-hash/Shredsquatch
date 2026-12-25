using System;
using UnityEngine;
using UnityEngine.UI;
using Shredsquatch.Art;

namespace Shredsquatch.UI
{
    /// <summary>
    /// The game's name as a picture of its hairy letters (TitleArt), painted the first time it is shown and kept.
    /// </summary>
    public static class TitlePicture
    {
        // The title's place is 1280 units wide on a desktop: 1.6 MB with its smaller sizes, on the graphics side only
        private const int PixelsWide = 1536;

        private static Texture2D _texture;
        private static bool _failed;

        // With domain reload off in the editor, statics outlive a play session
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            if (_texture != null) UnityEngine.Object.Destroy(_texture);
            _texture = null;
            _failed = false;
        }

        /// <summary>The letters, clear round them, or null if they could not be painted: then the name is written.</summary>
        public static Texture2D Texture
        {
            get
            {
                if (_texture != null || _failed) return _texture;
                try
                {
                    _texture = Make();
                }
                catch (Exception e)
                {
                    _failed = true;
                    Debug.LogException(e);
                }
                return _texture;
            }
        }

        private static Texture2D Make()
        {
            int height = PixelsWide * TitleArt.Height / TitleArt.Width;
            var texture = new Texture2D(PixelsWide, height, TextureFormat.RGBA32, true)
            {
                name = "Ui_Title",
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Trilinear,
                hideFlags = HideFlags.HideAndDontSave
            };
            // The top level only; Apply makes the smaller ones from it and lets go of the pixels
            texture.SetPixelData(TitleArt.Paint(PixelsWide, height), 0);
            texture.Apply(true, true);
            return texture;
        }

        /// <summary>
        /// Puts the letters where a text has the name, as large as its box lets them be, and stops the text from
        /// being drawn. The text's box stays what it was: it moves with the page, and takes the finger.
        /// Null, and the text as it was, without the picture.
        /// </summary>
        public static RawImage Over(Text text)
        {
            if (text == null) return null;
            Texture2D texture = Texture;
            if (texture == null) return null;

            var go = new GameObject("Letters", typeof(RectTransform));
            go.layer = text.gameObject.layer;
            var rect = (RectTransform)go.transform;
            rect.SetParent(text.transform, false);

            var picture = go.AddComponent<RawImage>();
            picture.texture = texture;
            picture.raycastTarget = false;
            var fitter = go.AddComponent<AspectRatioFitter>();
            fitter.aspectRatio = TitleArt.Aspect;
            fitter.aspectMode = AspectRatioFitter.AspectMode.FitInParent;

            text.enabled = false;
            return picture;
        }
    }
}
