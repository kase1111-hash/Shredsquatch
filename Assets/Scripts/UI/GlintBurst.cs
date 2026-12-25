using UnityEngine;
using UnityEngine.UI;

namespace Shredsquatch.UI
{
    /// <summary>
    /// A short spray of gold, silver and pink glints over the whole screen (GlintSpray moves them), one
    /// picture for them all. It makes its own canvas, runs on real time, so a paused game does not hold it, and
    /// takes itself away when it is over.
    /// </summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class GlintBurst : MaskableGraphic
    {
        private const int SortingOrder = 45;        // over the menus and the HUD
        private const float LongestStep = 0.05f;    // a hitch as it starts must not swallow it

        private static readonly Color32[] s_colours =
        {
            new Color32(255, 205, 64, 255), new Color32(226, 236, 255, 255), new Color32(255, 128, 190, 255)
        };

        private float _seconds;
        private float _reach;
        private Texture _picture;

        public override Texture mainTexture => _picture != null ? _picture : base.mainTexture;

        /// <summary>Throw one up from a place on the screen, as shares of its width and height, reach of its smaller side across.</summary>
        public static void Throw(Transform parent, float x, float y, float reach)
        {
            Canvas canvas = UiFactory.CreateCanvas("Glints Canvas", SortingOrder, parent);
            Destroy(canvas.GetComponent<GraphicRaycaster>());

            var go = new GameObject("Glints", typeof(RectTransform));
            go.layer = canvas.gameObject.layer;
            var rect = (RectTransform)go.transform;
            rect.SetParent(canvas.transform, false);
            rect.anchorMin = rect.anchorMax = new Vector2(x, y);
            rect.sizeDelta = Vector2.zero;

            var burst = go.AddComponent<GlintBurst>();
            burst.raycastTarget = false;
            burst.maskable = false;
            burst._picture = UiFactory.GetSprite(ToySprites.Glint).texture;
            float scale = canvas.scaleFactor > 0f ? canvas.scaleFactor : 1f;
            burst._reach = Mathf.Min(Screen.width, Screen.height) / scale * reach;
        }

        private void Update()
        {
            _seconds += Mathf.Min(Time.unscaledDeltaTime, LongestStep);
            if (_seconds >= GlintSpray.Seconds)
            {
                Destroy(canvas != null ? canvas.gameObject : gameObject);
                return;
            }
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper vertices)
        {
            vertices.Clear();
            for (int i = 0; i < GlintSpray.Count; i++)
            {
                SprayedGlint glint = GlintSpray.At(i, _seconds, _reach);
                if (glint.Alpha <= 0.004f) continue;

                Color32 color = s_colours[glint.Colour];
                color.a = (byte)(Mathf.Clamp01(glint.Alpha) * 255f);
                float cos = Mathf.Cos(glint.Turn) * glint.Half, sin = Mathf.Sin(glint.Turn) * glint.Half;
                int first = vertices.currentVertCount;
                vertices.AddVert(new Vector3(glint.X - cos + sin, glint.Y - sin - cos), color, new Vector2(0f, 0f));
                vertices.AddVert(new Vector3(glint.X - cos - sin, glint.Y - sin + cos), color, new Vector2(0f, 1f));
                vertices.AddVert(new Vector3(glint.X + cos - sin, glint.Y + sin + cos), color, new Vector2(1f, 1f));
                vertices.AddVert(new Vector3(glint.X + cos + sin, glint.Y + sin - cos), color, new Vector2(1f, 0f));
                vertices.AddTriangle(first, first + 1, first + 2);
                vertices.AddTriangle(first + 2, first + 3, first);
            }
        }
    }
}
