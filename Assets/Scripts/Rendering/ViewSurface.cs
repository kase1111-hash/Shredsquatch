using Shredsquatch.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Shredsquatch.Rendering
{
    /// <summary>
    /// Smooth edges (GameSettings.SmoothEdges) for the main camera. Elsewhere the camera's own samples
    /// do it. In a browser the pipeline draws to the page's canvas with one sample a pixel, whatever it
    /// is asked for, but a picture off the screen may have four: there the camera draws into one as
    /// large as the screen, and a canvas behind every other lays it on the screen.
    /// If the picture cannot be made the camera draws to the screen as it always did, and a warning says
    /// so once. A camera that something else has given a picture of its own is left alone.
    /// </summary>
    // Before the menus and the HUD measure the screen (UiCanvasFit, -200), so a new size is met whole
    [DefaultExecutionOrder(-300)]
    public sealed class ViewSurface : MonoBehaviour
    {
        /// <summary>The shader the finished view is laid on the screen with (always in the build).</summary>
        public const string ShaderName = "Shredsquatch/View";

        // Behind the HUD (10) and everything else there is
        private const int SortingOrder = -1000;

        private Camera _camera;
        private bool _foundMsaa;
        private RenderTexture _texture;
        private Canvas _canvas;
        private RawImage _image;
        private Material _material;
        private bool _failed;
        private bool _samples = true;
        private bool _offScreen;

        /// <summary>The camera draws into the picture off the screen now.</summary>
        public bool IsOn => _texture != null && _camera != null && _camera.targetTexture == _texture;

        /// <summary>The picture, null while the camera draws to the screen.</summary>
        public RenderTexture Texture => _texture;

        /// <summary>Whether this device can spare the samples (ViewGuard). True until told.</summary>
        public bool SamplesAllowed
        {
            get => _samples;
            set
            {
                if (_samples == value) return;
                _samples = value;
                Refresh();
            }
        }

        /// <summary>Whether smooth edges take a picture off the screen, as in a browser. For the tests, which run in none.</summary>
        public bool OffScreen
        {
            get => _offScreen;
            set
            {
                if (_offScreen == value) return;
                _offScreen = value;
                Refresh();
            }
        }

        private void Awake()
        {
            _offScreen = Application.platform == RuntimePlatform.WebGLPlayer;
            GameSettings.Changed += Refresh;
        }

        private void OnDestroy()
        {
            GameSettings.Changed -= Refresh;
            LetGo();
            if (_camera != null) _camera.allowMSAA = _foundMsaa;
            if (_material != null) Destroy(_material);
        }

        private void Update()
        {
            // The screen's size, and whose picture the camera has, change without a word
            if (_texture != null)
            {
                if (_camera == null || _camera.targetTexture != _texture || !_texture.IsCreated()
                    || ViewPlan.MustRemake(_texture.width, _texture.height, Screen.width, Screen.height)) Refresh();
            }
            else if (_offScreen && !_failed && Wanted())
            {
                Refresh();
            }
        }

        /// <summary>The camera whose view gets smooth edges. The one before goes back to how it was.</summary>
        public void SetCamera(Camera camera)
        {
            if (_camera == camera) return;
            LetGo();
            if (_camera != null) _camera.allowMSAA = _foundMsaa;
            _camera = camera;
            if (_camera != null) _foundMsaa = _camera.allowMSAA;
            Refresh();
        }

        /// <summary>Set the camera up for the setting and the screen as they are now. Safe to call any time.</summary>
        public void Refresh()
        {
            if (_camera == null)
            {
                LetGo();
                return;
            }

            bool smooth = GameSettings.SmoothEdges && _samples;
            if (_camera.allowMSAA != smooth) _camera.allowMSAA = smooth;

            if (!_offScreen || _failed || !Wanted())
            {
                LetGo();
                return;
            }
            if (IsOn && _texture.IsCreated()
                && !ViewPlan.MustRemake(_texture.width, _texture.height, Screen.width, Screen.height)) return;

            try
            {
                LetGo();
                Make(Screen.width, Screen.height);
            }
            catch (System.Exception ex)
            {
                _failed = true;
                LetGo();
                Debug.LogWarning("[ViewSurface] Smooth edges switched off, the view is drawn straight to the screen: " + ex.Message);
            }
        }

        // The setting is on, the screen is not too large, and nobody else has the camera
        private bool Wanted()
        {
            return _camera != null && (_camera.targetTexture == null || _camera.targetTexture == _texture)
                && ViewPlan.Wanted(Screen.width, Screen.height, GameSettings.SmoothEdges && _samples);
        }

        private void Make(int width, int height)
        {
            _texture = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32)
            {
                name = "View",
                antiAliasing = ViewPlan.Samples,
                useMipMap = false,
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp
            };
            if (!_texture.Create()) throw new System.InvalidOperationException("the picture could not be made");

            if (_canvas == null) BuildCanvas();
            _image.texture = _texture;
            _canvas.enabled = true;
            _camera.targetTexture = _texture;
        }

        private void BuildCanvas()
        {
            Shader shader = Shader.Find(ShaderName);
            if (shader == null || !shader.isSupported) throw new System.InvalidOperationException("its shader does not run here");
            if (_material == null) _material = new Material(shader) { name = "View" };

            // A canvas of its own with no raycaster: the view takes no touches
            var holder = new GameObject("View", typeof(RectTransform));
            holder.transform.SetParent(transform, false);
            _canvas = holder.AddComponent<Canvas>();
            _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            _canvas.sortingOrder = SortingOrder;

            var picture = new GameObject("Picture", typeof(RectTransform));
            var rect = (RectTransform)picture.transform;
            rect.SetParent(holder.transform, false);
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;

            _image = picture.AddComponent<RawImage>();
            _image.raycastTarget = false;
            _image.material = _material;
        }

        // Back to the screen, and the picture's memory given back
        private void LetGo()
        {
            if (_canvas != null) _canvas.enabled = false;
            if (_image != null) _image.texture = null;
            if (_texture == null) return;
            if (_camera != null && _camera.targetTexture == _texture) _camera.targetTexture = null;
            _texture.Release();
            Destroy(_texture);
            _texture = null;
        }
    }
}
