using UnityEngine;
using UnityEngine.UI;
using Shredsquatch.UI.Layout;

namespace Shredsquatch.UI
{
    /// <summary>
    /// Keeps a canvas at the scale its layouts are solved for (UiLayoutSolver.CanvasSize): the
    /// reference canvas matched half to the screen's width and half to its height, but never
    /// shorter than a landscape layout needs or narrower than a portrait one does. CanvasScaler's
    /// own Scale With Screen Size knows no such floor, so the scaler is left at Constant Pixel
    /// Size and this sets its factor, and again whenever the screen changes size (a phone turned,
    /// a window resized).
    /// </summary>
    [DefaultExecutionOrder(-200)]   // before the HUD and the menus look at the screen's shape
    [RequireComponent(typeof(CanvasScaler))]
    public sealed class UiCanvasFit : MonoBehaviour
    {
        private CanvasScaler _scaler;
        private Canvas _canvas;
        private int _width;
        private int _height;

        // Straight away when added (UiFactory.CreateCanvas), and whenever a hidden canvas shows
        // again: it missed any change while it was off
        private void OnEnable()
        {
            Fit(true);
        }

        private void Update()
        {
            Fit(false);
        }

        private void Fit(bool force)
        {
            // A window with no size (minimised) keeps the scale it had
            int width = Screen.width;
            int height = Screen.height;
            if (width <= 0 || height <= 0) return;
            if (!force && width == _width && height == _height) return;

            if (_scaler == null) _scaler = GetComponent<CanvasScaler>();
            if (_canvas == null) _canvas = GetComponent<Canvas>();
            if (_scaler == null) return;

            _width = width;
            _height = height;
            UiLayoutSolver.CanvasSize(width, height, out _, out _, out float scale);
            _scaler.scaleFactor = scale;

            // The scaler hands its factor to the canvas when the canvases next render; give it
            // now too, so anything that reads Canvas.scaleFactor this frame (WorldLabels turning
            // screen points into canvas units) already has the new one
            if (_canvas != null && _canvas.isRootCanvas) _canvas.scaleFactor = scale;
        }
    }
}
