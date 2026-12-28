using System;
using UnityEngine;
using UnityEngine.Rendering;
using Shredsquatch.Art;
using Shredsquatch.Core;
using Shredsquatch.Player;
using Shredsquatch.Terrain;

namespace Shredsquatch.Rendering
{
    /// <summary>
    /// The snow falling all round the view: clumps, stars and grains of it, more of one or another with
    /// the time of day, in a storm and in heavy snow (SnowfallMix), blown by the wind, lit by the sky and caught in the
    /// headlamp's beam. One mesh that never changes in one draw; the shader does the moving from a
    /// handful of numbers set here each frame (SnowfallAir, SnowfallRules). It is always full, so a run's
    /// start, a new place and a moved world need nothing. None falls under a roof. EnvironmentController
    /// makes it. Looks only: without its shader there is no snowfall.
    /// </summary>
    [DefaultExecutionOrder(940)]   // after the camera is placed: the flakes face it
    public class Snowfall : MonoBehaviour
    {
        private const string ShaderName = "Shredsquatch/Snowfall";
        private const float RoofFade = 0.25f;           // s to thin out under a roof, and to come back
        private const float SteadyScreen = 0.4f;        // s a new screen shape lasts before the flakes are made for it
        private const float LongestStep = 0.1f;
        private const float LeastLight = 0.18f;         // a flake is just seen on the darkest night
        private const float LampGlow = 0.6f;
        private const float StormGrey = 0.85f;
        private const float Whiter = 0.15f;

        public static Snowfall Instance { get; private set; }

        // With domain reload off in the editor, statics outlive the objects they point at
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Instance = null;
        }

        private static readonly int BoxId = Shader.PropertyToID("_SnowBox");
        private static readonly int OffsetId = Shader.PropertyToID("_SnowOffset");
        private static readonly int PhaseId = Shader.PropertyToID("_SnowPhase");
        private static readonly int KindId = Shader.PropertyToID("_SnowKind");
        private static readonly int MoveId = Shader.PropertyToID("_SnowMove");
        private static readonly int ShowId = Shader.PropertyToID("_SnowShow");
        private static readonly int EyeId = Shader.PropertyToID("_SnowEye");
        private static readonly int RightId = Shader.PropertyToID("_SnowRight");
        private static readonly int UpId = Shader.PropertyToID("_SnowUp");
        private static readonly int ForwardId = Shader.PropertyToID("_SnowForward");
        private static readonly int LitId = Shader.PropertyToID("_SnowLit");
        private static readonly int ShadeId = Shader.PropertyToID("_SnowShade");
        private static readonly int LampId = Shader.PropertyToID("_SnowLamp");

        private readonly SnowfallAir _air = new SnowfallAir();
        private readonly Vector4[] _box = new Vector4[SnowfallRules.Kinds];
        private readonly Vector4[] _offset = new Vector4[SnowfallRules.Kinds];
        private readonly Vector4[] _phase = new Vector4[SnowfallRules.Kinds];
        private readonly Vector4[] _kind = new Vector4[SnowfallRules.Kinds];
        private readonly Vector4[] _move = new Vector4[SnowfallRules.Kinds];
        private readonly Vector4[] _show = new Vector4[SnowfallRules.Kinds];

        private Mesh _mesh;
        private Material _material;
        private Texture2D _atlas;
        private MeshRenderer _renderer;
        private Camera _camera;
        private GameManager _manager;
        private float _madeFor;         // the aspect
        private float _newScreen;       // s the screen has had another one
        private bool _light;
        private bool _failed;

        /// <summary>
        /// Whether snow keeps falling while the run is paused, on the clock on the wall: for a game played
        /// inside the pause. Off, a pause holds every flake where it is.
        /// </summary>
        public bool RunsWhilePaused { get; set; }

        /// <summary>How much of the snow is falling: 1 in the open, 0 under a roof.</summary>
        public float Share { get; private set; } = 1f;

        /// <summary>What draws it; null without its shader.</summary>
        public MeshRenderer Renderer => _renderer;

        /// <summary>A snowfall on an object of its own under parent.</summary>
        public static Snowfall Create(Transform parent)
        {
            var go = new GameObject("Snowfall");
            go.transform.SetParent(parent, false);
            return go.AddComponent<Snowfall>();
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;

            try
            {
                Build();
            }
            catch (Exception e)
            {
                Fail(e);
            }
        }

        private void Start()
        {
            EnsureSubscribed();
        }

        private void OnDestroy()
        {
            if (_manager != null)
            {
                _manager.OnRunStarted -= HandleMoved;
                _manager.OnReturnedToMenu -= HandleMoved;
                _manager = null;
            }
            if (_mesh != null) Destroy(_mesh);
            if (_material != null) Destroy(_material);
            if (_atlas != null) Destroy(_atlas);
            if (Instance == this) Instance = null;
        }

        private void EnsureSubscribed()
        {
            if (_manager != null || GameManager.Instance == null) return;
            _manager = GameManager.Instance;
            _manager.OnRunStarted += HandleMoved;
            _manager.OnReturnedToMenu += HandleMoved;
        }

        // The rider is put down at the start line: that was no journey
        private void HandleMoved() => _air.Cut();

        private void Build()
        {
            Shader shader = Shader.Find(ShaderName);
            if (shader == null || !shader.isSupported) throw new InvalidOperationException("no shader to draw it with");

            // Its red says how much light a spot gets, not a colour: no display curve is undone
            _atlas = new Texture2D(FlakeAtlas.Size, FlakeAtlas.Size, TextureFormat.RGBA32, FlakeAtlas.Levels, true)
            {
                name = "FlakeAtlas",
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Trilinear,
                anisoLevel = 1,
                hideFlags = HideFlags.DontSave
            };
            byte[][] levels = FlakeAtlas.BuildAll();
            for (int i = 0; i < levels.Length; i++) _atlas.SetPixelData(levels[i], i);
            _atlas.Apply(false, true);

            _material = new Material(shader)
            {
                name = "Snowfall",
                mainTexture = _atlas,
                renderQueue = (int)RenderQueue.Transparent
            };

            _light = TerrainGenerator.LightTreeLine;
            _mesh = new Mesh { name = "Snowfall" };
            gameObject.AddComponent<MeshFilter>().sharedMesh = _mesh;
            _renderer = gameObject.AddComponent<MeshRenderer>();
            _renderer.sharedMaterial = _material;
            _renderer.shadowCastingMode = ShadowCastingMode.Off;
            _renderer.receiveShadows = false;
            _renderer.lightProbeUsage = LightProbeUsage.Off;
            _renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
            _renderer.motionVectorGenerationMode = MotionVectorGenerationMode.ForceNoMotion;
            _renderer.enabled = false;

            _camera = Camera.main;
            MakeFlakes(_camera != null ? _camera.aspect : (float)Screen.width / Mathf.Max(1, Screen.height));
        }

        // The mesh for a screen of this shape: a wider one needs more flakes for the same air
        private void MakeFlakes(float aspect)
        {
            _madeFor = SnowfallRules.SafeAspect(aspect);
            _newScreen = 0f;
            _air.Shape(_madeFor);

            const MeshUpdateFlags Plain = MeshUpdateFlags.DontRecalculateBounds | MeshUpdateFlags.DontValidateIndices
                | MeshUpdateFlags.DontNotifyMeshUsers | MeshUpdateFlags.DontResetBoneBounds;
            int quads = SnowfallRules.Quads(_madeFor, _light);
            int vertices = quads * 4, indices = quads * 6;
            _mesh.Clear();
            _mesh.SetVertexBufferParams(vertices,
                new VertexAttributeDescriptor(VertexAttribute.Position, VertexAttributeFormat.Float32, 3),
                new VertexAttributeDescriptor(VertexAttribute.Color, VertexAttributeFormat.UNorm8, 4),
                new VertexAttributeDescriptor(VertexAttribute.TexCoord0, VertexAttributeFormat.UNorm8, 4));
            _mesh.SetVertexBufferData(SnowfallRules.Build(quads), 0, 0, vertices, 0, Plain);
            _mesh.SetIndexBufferParams(indices, IndexFormat.UInt32);
            _mesh.SetIndexBufferData(SnowfallRules.Triangles(quads), 0, 0, indices, Plain);

            // Never culled: it is always round the rider
            var everywhere = new Bounds(Vector3.zero, new Vector3(1e6f, 1e6f, 1e6f));
            _mesh.subMeshCount = 1;
            _mesh.SetSubMesh(0, new SubMeshDescriptor(0, indices) { vertexCount = vertices, bounds = everywhere }, Plain);
            _mesh.bounds = everywhere;

            for (int i = 0; i < SnowfallRules.Kinds; i++)
            {
                ref readonly SnowfallRules.Kind kind = ref SnowfallRules.Of((SnowKind)i);
                _box[i] = new Vector4(_air.Side(i), _air.Height(i), _air.Side(i), kind.Sways);
                _kind[i] = new Vector4(kind.Depth, kind.MinSize, kind.MaxSize, kind.Alpha);
                _show[i].y = kind.Cap;
                _phase[i].w = (SnowKind)i == SnowKind.Classic ? 1f : 0f;
            }
            _material.SetVectorArray(BoxId, _box);
        }

        private void LateUpdate()
        {
            EnsureSubscribed();
            if (_failed) return;

            try
            {
                if (_camera == null) _camera = Camera.main;
                if (_camera == null) return;
                Fall();
            }
            catch (Exception e)
            {
                Fail(e);
            }
        }

        private void Fall()
        {
            // Under a roof it does not snow, and what came in with the rider thins out
            IndoorZone zone = IndoorZone.Overhead;
            bool roofed = zone != null && zone.Kind != IndoorKind.OpenAir;
            bool paused = Time.timeScale <= 0f;
            float dt = Mathf.Min(paused && RunsWhilePaused ? Time.unscaledDeltaTime : Time.deltaTime, LongestStep);
            Share = Mathf.MoveTowards(Share, roofed ? 0f : 1f, dt / RoofFade);

            // A phone turned or a window pulled wider: once it has settled, flakes to suit
            float aspect = _camera.aspect;
            if (!SnowfallRules.NeedsAnother(_madeFor, aspect)) _newScreen = 0f;
            else if ((_newScreen += Time.unscaledDeltaTime) > SteadyScreen) MakeFlakes(aspect);

            EnvironmentController sky = EnvironmentController.Instance;
            float storm = sky != null ? sky.StormShare : 0f;
            Transform view = _camera.transform;
            Vector3 eye = view.position, forward = view.forward, right = view.right, up = view.up;
            double x = eye.x, y = CourseOrigin.CourseY(eye.y), z = CourseOrigin.CourseZ(eye.z);
            _air.Step(dt, x, y, z, sky != null ? sky.WindX : 0f, storm);

            bool drawn = Share > 0f;
            if (_renderer.enabled != drawn) _renderer.enabled = drawn;
            if (!drawn) return;

            // Among other see-through things it is drawn as if it were at the lens: last
            transform.position = eye;

            bool title = _manager == null || _manager.CurrentState == GameState.MainMenu;
            float km = sky != null && sky.DayKm.HasValue ? sky.DayKm.Value : title ? 0f : _manager.CurrentRun.Distance;
            SnowfallMix mix = SnowfallMix.At(km, storm);
            if (sky != null) mix = mix.With(sky.SnowShare);
            var ahead = new Vec3(forward.x, forward.y, forward.z);
            for (int i = 0; i < SnowfallRules.Kinds; i++)
            {
                ref readonly SnowfallRules.Kind kind = ref SnowfallRules.Of((SnowKind)i);
                Vec3 offset = _air.Offset(i, ahead), phase = _air.Phase(i, x, y, z, offset), past = _air.Past(i) * SnowfallRules.Shutter;
                _offset[i] = new Vector4(offset.X, offset.Y, offset.Z, kind.Sway);
                _phase[i] = new Vector4(phase.X, phase.Y, phase.Z, _phase[i].w);
                _move[i] = new Vector4(past.X, past.Y, past.Z, kind.Stretch);
                _kind[i].w = kind.Alpha * Share;
                _show[i].x = mix[(SnowKind)i];
            }
            _material.SetVectorArray(OffsetId, _offset);
            _material.SetVectorArray(PhaseId, _phase);
            _material.SetVectorArray(KindId, _kind);
            _material.SetVectorArray(MoveId, _move);
            _material.SetVectorArray(ShowId, _show);

            _material.SetVector(EyeId, new Vector4(eye.x, eye.y, eye.z, _air.Clock));
            _material.SetVector(RightId, new Vector4(right.x, right.y, right.z, Mathf.Tan(_camera.fieldOfView * 0.5f * Mathf.Deg2Rad)));
            _material.SetVector(UpId, up);
            _material.SetVector(ForwardId, forward);

            SnowLight light = sky != null ? sky.SnowLightNow : new SnowLight { Lit = Color.white, Shade = new Color(0.5f, 0.6f, 0.8f) };
            _material.SetVector(LitId, Lights(light.Lit, LeastLight, storm));
            _material.SetVector(ShadeId, Lights(light.Shade, LeastLight * 0.5f, storm));
            Vector3 lamp = sky != null ? sky.HeadlampForward : forward;
            _material.SetVector(LampId, new Vector4(lamp.x, lamp.y, lamp.z, sky != null ? LampGlow * sky.HeadlampShare : 0f));
        }

        // Linear light, brought up to a least brightness in its own hue. A storm lets no sun through to
        // colour it: there the flakes are white against the grey cloud they fall from. And always a
        // little whiter than the snow on the ground, or they are lost against it
        private static Vector4 Lights(Color light, float least, float storm)
        {
            float most = Mathf.Max(light.r, Mathf.Max(light.g, light.b));
            light = Color.Lerp(light, new Color(1.15f * most, 1.16f * most, 1.2f * most), StormGrey * storm);
            light = Color.Lerp(light, Color.white, Whiter);
            most = Mathf.Max(light.r, Mathf.Max(light.g, light.b));
            if (most >= least) return new Vector4(light.r, light.g, light.b, 1f);
            if (most < 1e-4f) return new Vector4(least * 0.8f, least * 0.88f, least, 1f);
            float up = least / most;
            return new Vector4(light.r * up, light.g * up, light.b * up, 1f);
        }

        private void Fail(Exception e)
        {
            _failed = true;
            Share = 0f;
            if (_renderer != null) _renderer.enabled = false;
            Debug.LogWarning("[Snowfall] No falling snow for the rest of the session: " + e.Message);
        }
    }
}
