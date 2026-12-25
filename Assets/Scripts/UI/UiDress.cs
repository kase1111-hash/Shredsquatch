using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using Shredsquatch.UI.Layout;

namespace Shredsquatch.UI
{
    /// <summary>
    /// The snow, the line and the hair on one row or panel of a menu (RowDress). Pictures laid over the node's own
    /// Image, which keeps the colour the game gives it; they take no clicks, and follow the node's size when the
    /// page is laid out anew.
    /// </summary>
    public sealed class UiDress : UIBehaviour
    {
        private RectTransform _rect;
        private Image _slab;
        private Image _rim;
        private Image _snow;
        private Image _hair;        // a row's only
        private Outline _edge;      // round a row's label
        private bool _panel;
        private bool _lit;
        private float _width = -1f;
        private float _height = -1f;

        internal void Wear(Image slab, Image rim, Image snow, Image hair, bool panel)
        {
            _rect = (RectTransform)transform;
            _slab = slab;
            _rim = rim;
            _snow = snow;
            _hair = hair;
            _panel = panel;
            Fit();
        }

        internal void Label(Outline edge)
        {
            _edge = edge;
        }

        /// <summary>The cursor is on this row.</summary>
        public bool Lit => _lit;

        internal void SetLit(bool lit)
        {
            _lit = lit;
            if (_hair != null && _hair.enabled != lit) _hair.enabled = lit;
            if (_edge != null && _edge.enabled != lit) _edge.enabled = lit;
            if (_rim != null) _rim.color = UiFactory.ToColor(_panel ? RowDress.RimPanel : lit ? RowDress.RimLit : RowDress.RimIdle);
        }

        // A page is laid out anew while it is hidden too, and says nothing of it then
        protected override void OnEnable()
        {
            base.OnEnable();
            Fit();
        }

        protected override void OnRectTransformDimensionsChange()
        {
            Fit();
        }

        internal void Fit()
        {
            // Before it is dressed, and while the page has no size
            if (_rect == null || _snow == null) return;
            Rect at = _rect.rect;
            if (at.width <= 0f || at.height <= 0f || (at.width == _width && at.height == _height)) return;
            _width = at.width;
            _height = at.height;

            float scale = RowDress.Scale(_height, _panel);
            _slab.pixelsPerUnitMultiplier = 1f / scale;
            _rim.pixelsPerUnitMultiplier = 1f / scale;
            Put(_snow, RowDress.Snow(_width, _height, scale), scale);
            if (_hair != null) Put(_hair, RowDress.Hair(_width, _height, scale), RowDress.HairScale(scale));
        }

        private static void Put(Image image, UiRect at, float scale)
        {
            RectTransform rect = image.rectTransform;
            rect.anchorMin = rect.anchorMax = Vector2.zero;
            rect.pivot = new Vector2(0.5f, 0f);
            rect.anchoredPosition = new Vector2(at.X + at.W * 0.5f, at.Y);
            // A hair less than a whole strip, or a second row of tiles is begun over it
            float length = RowDress.StripLength(at.W, scale, image.sprite != null ? image.sprite.texture.width : 1);
            rect.sizeDelta = new Vector2(length, at.H * 0.999f);
            rect.localScale = new Vector3(Mathf.Sign(rect.localScale.x) * at.W / length, 1f, 1f);
            image.pixelsPerUnitMultiplier = 1f / scale;
        }
    }
}
