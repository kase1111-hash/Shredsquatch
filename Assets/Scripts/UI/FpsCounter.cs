using UnityEngine;
using UnityEngine.UI;
using Shredsquatch.Core;
using Shredsquatch.UI.Layout;

namespace Shredsquatch.UI
{
    /// <summary>
    /// The FPS counter picked in Settings (GameSettings.ShowFps): one small line over the HUD and
    /// the menus alike, on a canvas of its own that takes no clicks. Nothing is built until it is
    /// first shown, and the text is only written when the number has changed (FpsMeter).
    /// </summary>
    public sealed class FpsCounter : MonoBehaviour
    {
        // Over everything else on the screen: the HUD is 10, the touch controls 12, the menus 20
        private const int SortingOrder = 40;
        private const string Unit = " FPS";

        private readonly FpsMeter _meter = new FpsMeter();

        // The texts for the numbers it nearly always shows, each made once
        private readonly string[] _texts = new string[301];

        private Canvas _canvas;
        private UiView _view;
        private UiFormat _format;
        private bool _phone;
        private bool _menu;

        // Asked once, and the pixel ratio again when the screen's size changes, as the HUD does
        private bool _coarsePointer;
        private float _pixelRatio = 1f;
        private int _ratioWidth;
        private int _ratioHeight;

        /// <summary>Whether the counter is on the screen.</summary>
        public bool IsShown => _canvas != null && _canvas.enabled;

        /// <summary>Its words, or nothing before the first number.</summary>
        public string Text
        {
            get
            {
                Text label = _view != null ? _view.Label(FpsLayout.Counter) : null;
                return label != null ? label.text : string.Empty;
            }
        }

        private void Start()
        {
            _coarsePointer = WebPage.TouchFirst;
        }

        private void OnDestroy()
        {
            if (_canvas != null) Destroy(_canvas.gameObject);
        }

        // Late, so a menu that opened this frame is already up
        private void LateUpdate()
        {
            bool show = GameSettings.ShowFps;
            if (show != IsShown) Show(show);
            if (!show) return;

            Place();
            if (_meter.Add(Time.unscaledDeltaTime)) _view.SetText(FpsLayout.Counter, Words(_meter.Shown));
        }

        private void Show(bool show)
        {
            if (show && _canvas == null) Build();
            if (_canvas == null) return;

            _meter.Reset();
            _view.SetText(FpsLayout.Counter, string.Empty);
            _canvas.enabled = show;
        }

        private void Build()
        {
            _canvas = UiFactory.CreateCanvas("FPS Canvas", SortingOrder);
            var raycaster = _canvas.GetComponent<GraphicRaycaster>();
            if (raycaster != null) raycaster.enabled = false;

            _format = UiFormats.ForScreen(Screen.width, Screen.height);
            _view = UiFactory.Build(FpsLayout.Build(_format, _phone, _menu), _canvas.transform);
        }

        /// <summary>Follow the screen's shape, the phone choice, and a menu coming or going.</summary>
        private void Place()
        {
            // A window with no size (minimised) has no shape to follow
            if (Screen.width <= 0 || Screen.height <= 0) return;

            if (_coarsePointer && (Screen.width != _ratioWidth || Screen.height != _ratioHeight))
            {
                _ratioWidth = Screen.width;
                _ratioHeight = Screen.height;
                _pixelRatio = WebPage.PixelRatio;
            }

            UiFormat format = UiFormats.ForScreen(Screen.width, Screen.height);
            bool phone = UiFormats.IsPhone(Screen.width, Screen.height, _pixelRatio, _coarsePointer);
            bool menu = GameFlowUI.Instance != null && GameFlowUI.Instance.IsMenuUp;
            if (format == _format && phone == _phone && menu == _menu) return;

            _format = format;
            _phone = phone;
            _menu = menu;
            UiFactory.Relayout(_view, FpsLayout.Build(format, phone, menu));
        }

        private string Words(int rate)
        {
            if (rate < 0) return string.Empty;
            if (rate >= _texts.Length) return rate + Unit;
            return _texts[rate] ?? (_texts[rate] = rate + Unit);
        }
    }
}
