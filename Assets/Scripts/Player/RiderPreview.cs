using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using Shredsquatch.Art;
using Shredsquatch.Core;
using Shredsquatch.Procedural;

namespace Shredsquatch.Player
{
    /// <summary>
    /// A small turntable of a rider in the chosen skin and colour, rendered to a texture for the
    /// settings page. Off (nothing rendered) unless the page asks for it.
    /// </summary>
    /// <remarks>
    /// The figure is a stand-in built with the rider's own body and outfit code (not a copy of the
    /// rider), on a stage far below and behind the mountain, beyond the reach of the game camera.
    /// Its camera sees only the stage, and its two lights reach only a few metres, so the world
    /// and the stage never light or show each other. While shown it carves gently from side to
    /// side and every few seconds raises its arm and throws (or shoulders the toy rifle and fires
    /// a burst), so the outfit is seen in motion with all of its gear.
    /// </remarks>
    public class RiderPreview : MonoBehaviour
    {
        public static RiderPreview Instance { get; private set; }

        // With domain reload off in the editor, statics outlive the objects they point at
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Instance = null;
        }

        private const int TextureWidth = 384;
        private const int TextureHeight = 512;

        // Far below and uphill of the start, where no terrain is ever made
        private static readonly Vector3 StagePosition = new Vector3(0f, -5000f, -5000f);

        // Framing: the whole rider, ears and spikes included, with the board turning inside the frame
        private static readonly Vector3 CameraPosition = new Vector3(0f, 1.08f, 4.5f);
        private static readonly Vector3 CameraTarget = new Vector3(0f, 0.97f, 0f);
        private const float FieldOfView = 30f;

        private static readonly Vector3 KeyLightPosition = new Vector3(1.4f, 2.4f, 2.1f);
        private static readonly Color KeyLightColor = new Color(1f, 0.94f, 0.86f);
        private const float KeyLightIntensity = 7f;
        private static readonly Vector3 RimLightPosition = new Vector3(-1.7f, 1.9f, -1.6f);
        private static readonly Color RimLightColor = new Color(0.68f, 0.8f, 1f);
        private const float RimLightIntensity = 5f;
        private const float LightRange = 6f;

        private const float TurnDegreesPerSecond = 24f;
        private const float StartAngle = 28f;        // a three-quarter view to begin with
        private const float CarveRate = 0.9f;        // radians per second of the side-to-side sway

        // One showcase every few seconds: ride, raise the arm, throw (or fire a burst), lower it
        private const float CycleSeconds = 7f;
        private const float AimFrom = 3.4f;
        private const float AimTo = 6f;
        private const float ThrowAt = 4.7f;
        private static readonly float[] ShotsAt = { 4.6f, 4.85f, 5.1f };

        // The same thresholds as the rider's: the rifle comes off the back once the arms are
        // most of the way up; the snowball shows once the hand is, and again after a throw
        private const float RifleDrawnWeight = 0.4f;
        private const float SnowballHeldWeight = 0.6f;
        private const float SnowballRegrowSeconds = 0.3f;

        private RenderTexture _texture;
        private Transform _stage;
        private Transform _turntable;
        private Transform _rig;
        private Transform _board;
        private Camera _camera;
        private RiderPoseSolver _solver;
        private RiderBody _body;
        private RiderOutfit _outfit;
        private readonly List<Renderer> _renderers = new List<Renderer>();

        private bool _visible;
        private bool _failed;
        private bool _shootsPellets;
        private float _time;
        private float _sinceThrow;

        /// <summary>
        /// The picture to show: transparent until the preview is first shown. Made on first use,
        /// so a game that never opens the settings page never makes it.
        /// </summary>
        public Texture PreviewTexture => EnsureTexture();

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(this);
                return;
            }
            Instance = this;
        }

        private void OnDestroy()
        {
            GameSettings.Changed -= Refresh;
            if (_outfit != null) _outfit.RemoveGear();

            if (_camera != null) _camera.targetTexture = null;
            if (_texture != null)
            {
                _texture.Release();
                Destroy(_texture);
                _texture = null;
            }

            if (Instance == this) Instance = null;
        }

        /// <summary>Start or stop rendering the preview (the settings page is open or closed).</summary>
        public void SetVisible(bool visible)
        {
            if (visible == _visible) return;
            _visible = visible;

            if (visible && _stage == null && !_failed) Build();
            if (_stage == null) return;

            if (visible)
            {
                // Every opening starts the show from the top, riding, in a three-quarter view
                _time = 0f;
                _sinceThrow = SnowballRegrowSeconds;
                _solver.Reset();
                Refresh();
                if (_failed) return;
                Animate(0f);
            }

            _stage.gameObject.SetActive(visible);
            _camera.enabled = visible;
        }

        private void LateUpdate()
        {
            if (!_visible || _stage == null) return;

            // The page is open over a paused game too
            Animate(Mathf.Min(Time.unscaledDeltaTime, 0.05f));
        }

        private void Build()
        {
            try
            {
                BuildStage();
                GameSettings.Changed += Refresh;
            }
            catch (System.Exception ex)
            {
                _failed = true;
                Debug.LogWarning("[RiderPreview] Could not build the rider preview; the settings page shows none: " + ex.Message);
                if (_stage != null) Destroy(_stage.gameObject);
                _stage = null;
                _camera = null;
            }
        }

        private void BuildStage()
        {
            _stage = new GameObject("RiderPreviewStage").transform;
            _stage.gameObject.layer = gameObject.layer;
            _stage.SetParent(transform, false);
            _stage.SetPositionAndRotation(StagePosition, Quaternion.identity);
            _stage.gameObject.SetActive(false);

            _turntable = NewChild("Turntable", _stage);
            _rig = NewChild("RiderRig", _turntable);

            // The rider's shader, so the figure looks just like the rider (URP Lit when there is
            // no rider yet)
            Material template = RiderAnimator.OutfitTemplate;
            var starter = new ArtPart { Name = "Rider", Color = new ArtColor(0.5f, 0.5f, 0.5f), Smoothness = 0.5f };
            Material material = ArtMeshFactory.GetMaterial(starter, template);

            _board = ProceduralRig.CreatePart("Snowboard", PrimitiveType.Cube, _rig, material);
            _board.localScale = new Vector3(RiderProportions.BoardWidth, RiderProportions.BoardThickness, RiderProportions.BoardLength);

            _solver = new RiderPoseSolver();
            _body = new RiderBody(_rig, _board, material);
            _outfit = new RiderOutfit(_body, template, null, false);

            var cameraObject = new GameObject("PreviewCamera");
            cameraObject.layer = _stage.gameObject.layer;
            cameraObject.transform.SetParent(_stage, false);
            cameraObject.transform.localPosition = CameraPosition;
            cameraObject.transform.localRotation = Quaternion.LookRotation(CameraTarget - CameraPosition, Vector3.up);

            _camera = cameraObject.AddComponent<Camera>();
            _camera.enabled = false;
            _camera.clearFlags = CameraClearFlags.SolidColor;
            _camera.backgroundColor = new Color(0f, 0f, 0f, 0f);
            _camera.fieldOfView = FieldOfView;
            _camera.nearClipPlane = 0.5f;
            _camera.farClipPlane = 12f;
            _camera.allowHDR = false;
            _camera.allowMSAA = true;
            _camera.useOcclusionCulling = false;
            _camera.depth = -10f;
            _camera.targetTexture = EnsureTexture();

            AddLight("KeyLight", KeyLightPosition, KeyLightColor, KeyLightIntensity);
            AddLight("RimLight", RimLightPosition, RimLightColor, RimLightIntensity);
        }

        private Transform NewChild(string name, Transform parent)
        {
            var child = new GameObject(name);
            child.layer = parent.gameObject.layer;
            child.transform.SetParent(parent, false);
            return child.transform;
        }

        private void AddLight(string name, Vector3 position, Color color, float intensity)
        {
            Transform t = NewChild(name, _stage);
            t.localPosition = position;

            // A short reach, so nothing of the world is lit by it (it is kilometres away anyway)
            Light light = t.gameObject.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = color;
            light.intensity = intensity;
            light.range = LightRange;
            light.shadows = LightShadows.None;
            light.renderMode = LightRenderMode.ForcePixel;
        }

        /// <summary>Dress the figure as the settings say. Cheap when nothing changed.</summary>
        private void Refresh()
        {
            if (_outfit == null || _failed) return;

            GameManager game = GameManager.Instance;
            float best = game != null ? game.Progress.BestDistance : 0f;
            RiderSkinType skin = Cosmetics.Resolve(GameSettings.RiderSkin, best);
            ToyColorDefinition toy = Cosmetics.Toy(Cosmetics.Resolve(GameSettings.RiderColor));

            // Every settings change comes through here: a figure that cannot be dressed must not
            // take the settings screen down with it
            try
            {
                _shootsPellets = Cosmetics.RiderSkin(skin).ShootsPellets;
                bool changed = _outfit.Wear(RiderOutfit.LookOf(skin), RiderOutfit.ToArt(toy.Plastic), RiderOutfit.ToArt(toy.Shade));
                if (changed) NoShadows();
            }
            catch (System.Exception ex)
            {
                _failed = true;
                Debug.LogWarning("[RiderPreview] Could not dress the preview as " + skin + "; the settings page shows none: " + ex.Message);
                _visible = false;
                _stage.gameObject.SetActive(false);
                _camera.enabled = false;
                ClearTexture();
            }
        }

        // Nothing on the stage casts or takes the world's shadows: no shadow map is drawn for the
        // preview, and the figure looks the same whatever the time of day
        private void NoShadows()
        {
            _stage.GetComponentsInChildren(true, _renderers);
            for (int i = 0; i < _renderers.Count; i++)
            {
                _renderers[i].shadowCastingMode = ShadowCastingMode.Off;
                _renderers[i].receiveShadows = false;
            }
            _renderers.Clear();
        }

        private void Animate(float dt)
        {
            float previous = _time % CycleSeconds;
            _time += dt;
            _sinceThrow = Mathf.Min(_sinceThrow + dt, SnowballRegrowSeconds + 1f);
            float t = _time % CycleSeconds;

            _turntable.localRotation = Quaternion.Euler(0f, StartAngle + _time * TurnDegreesPerSecond, 0f);

            bool aiming = t >= AimFrom && t < AimTo;
            if (t > previous)
            {
                if (_shootsPellets)
                {
                    for (int i = 0; i < ShotsAt.Length; i++)
                    {
                        if (previous < ShotsAt[i] && t >= ShotsAt[i]) _solver.Shoot();
                    }
                }
                else if (previous < ThrowAt && t >= ThrowAt)
                {
                    _solver.Throw();
                    _sinceThrow = 0f;
                }
            }

            float carve = Mathf.Sin(_time * CarveRate);
            var input = new RiderPoseInput
            {
                Grounded = true,
                SpeedKmh = 45f,
                Lean = 9f * carve,
                Steer = 0.7f * carve,
                Aiming = aiming,
                Rifle = _shootsPellets
            };
            RiderPose pose = _solver.Step(input, dt);

            _rig.localPosition = pose.RigPosition;
            _rig.localRotation = pose.RigRotation;
            _board.localPosition = pose.BoardPosition;
            _board.localRotation = pose.BoardRotation;
            _body.Place(pose);

            bool drawn = _shootsPellets && pose.AimWeight > RifleDrawnWeight;
            bool snowball = !_shootsPellets && aiming && pose.AimWeight > SnowballHeldWeight && _sinceThrow >= SnowballRegrowSeconds;
            _outfit.SetGearState(drawn, snowball);
        }

        private RenderTexture EnsureTexture()
        {
            if (_texture != null) return _texture;

            _texture = new RenderTexture(TextureWidth, TextureHeight, 16, RenderTextureFormat.ARGB32)
            {
                name = "RiderPreview",
                antiAliasing = 2,
                useMipMap = false,
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };
            _texture.Create();
            ClearTexture();
            return _texture;
        }

        private void ClearTexture()
        {
            if (_texture == null) return;

            RenderTexture previous = RenderTexture.active;
            RenderTexture.active = _texture;
            GL.Clear(true, true, new Color(0f, 0f, 0f, 0f));
            RenderTexture.active = previous;
        }
    }
}
