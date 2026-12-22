using Shredsquatch.Core;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Shredsquatch.Rendering
{
    /// <summary>
    /// How many pixels a browser draws for one of the page's (ViewPlan.Ratio): the pages start the game
    /// at one, which looks blocky on a phone, and this raises it to what the screen shows and the device
    /// can bear. On a phone or tablet ViewGuard watches the pace and takes it back down where it must.
    /// Outside a web build it does nothing.
    /// </summary>
    [RequireComponent(typeof(ViewSurface))]
    public sealed class ViewSharpness : MonoBehaviour
    {
        // The page's size is asked of its layout, so not every frame
        private const float LookSeconds = 0.25f;

        private readonly ViewGuard _guard = new ViewGuard();
        private ViewSurface _surface;
        private bool _onPage;
        private bool _touch;
        private double _ratio;      // as last set, 0 before the first time
        private float _nextLook;

        private void Awake()
        {
            _surface = GetComponent<ViewSurface>();
            _onPage = Application.platform == RuntimePlatform.WebGLPlayer;
            _touch = WebPage.TouchFirst;
            enabled = _onPage;
        }

        private void OnApplicationFocus(bool focused) => _guard.Restart();
        private void OnApplicationPause(bool paused) => _guard.Restart();

        private void Update()
        {
            bool riding = GameManager.Instance != null && GameManager.Instance.CurrentState == GameState.Playing;
            if (_touch) _guard.Frame(Time.unscaledDeltaTime, riding && Time.timeScale > 0f, _ratio, _surface.IsOn);

            if (Time.unscaledTime < _nextLook) return;
            _nextLook = Time.unscaledTime + LookSeconds;

            // A window on a computer may be dragged larger in the middle of a run; a phone's page waits
            if (_touch && _ratio > 0 && !ViewGuard.MayApply(riding, Fingers())) return;

            if (_guard.Pending)
            {
                _guard.Apply();
                _surface.SamplesAllowed = _guard.Samples;
            }

            WebPage.CanvasSize(out float width, out float height);
            double ratio = ViewPlan.Ratio(WebPage.DeviceRatio, width, height, _touch, _guard.Cap, GameSettings.SmoothEdges);
            if (ratio == _ratio) return;
            _ratio = ratio;
            WebPage.SetPixelRatio((float)ratio);
        }

        private static int Fingers()
        {
            if (Touchscreen.current == null) return 0;
            int down = 0;
            var touches = Touchscreen.current.touches;
            for (int i = 0; i < touches.Count; i++)
            {
                if (touches[i].isInProgress) down++;
            }
            return down;
        }
    }
}
