using UnityEngine;
using UnityEngine.Rendering;
using Shredsquatch.Art;

namespace Shredsquatch.Rendering
{
    /// <summary>
    /// Draws what SkyDome describes around the camera: the sky's gradient, the sun or moon,
    /// stars, the drifting clouds of SkyClouds and far ridgelines, and in front of the ridges the wooded foothills of
    /// SkyFoothills. EnvironmentController owns one and hands it the sky each frame.
    ///
    /// The layers are plain coloured meshes with no lighting and no fog, drawn after the solid
    /// world and before anything see-through, in a fixed order. They never write depth, so the
    /// mountain always covers them, and where there is no mountain they cover the camera's flat
    /// background colour. The foothills come last, so they cover the far ridges' lower slopes.
    ///
    /// The meshes are built for the bunny slope (SkyModel.StartGrade), where every run starts.
    /// On a steeper slope the dome, the clouds, the ridges and the foothills are pitched forward together
    /// (SkyDome.TiltFor), so their horizon lies on that slope's. The stars and the sun or moon
    /// belong to the sky, not to the slope, and are never pitched.
    /// </summary>
    public class SkyBackdrop : MonoBehaviour
    {
        // Unlit, takes vertex colours, blends by alpha, tests depth but does not write it.
        // It ships with every build (it is on the always-included list).
        private const string ShaderName = "Sprites/Default";

        // Just past the last solid thing (2500) and well before ordinary transparents (3000)
        private const int FirstQueue = 2501;

        // Of the camera's far plane. The dome's flat facets sit a little inside its radius.
        private const float RadiusFraction = 0.9f;

        // A sky that has moved less than this (in colour, 0-1, or degrees / 100) is not redrawn
        private const float RedrawStep = 0.0015f;

        // A pitch that has moved less than this (degrees) does not redraw the dome's glow
        private const float TiltRedrawStep = 0.15f;

        // Clouds that have drifted on by this much (degrees) since they were coloured are lit anew
        private const float TurnRedrawStep = 2f;

        private Camera _camera;
        private bool _linear;

        private Mesh _domeMesh;
        private Mesh _ridgeMesh;
        private Mesh _hillMesh;
        private Mesh _starMesh;
        private Mesh _discMesh;
        private Mesh _cloudMesh;

        private Material _domeMaterial;
        private Material _ridgeMaterial;
        private Material _hillMaterial;
        private Material _starMaterial;
        private Material _discMaterial;
        private Material _cloudMaterial;

        private MeshRenderer _starRenderer;
        private MeshRenderer _discRenderer;
        private Transform _disc;
        private Transform _hills;
        private Transform _dome;
        private Transform _ridges;
        private MeshRenderer _cloudRenderer;
        private Transform _clouds;

        // The clouds' drift, in degrees, and the drift their colours were last worked out for
        private float _turn;
        private float _drawnTurn;

        // The pitch for the slope ahead, in degrees and as a rotation, and the pitch the dome's
        // colours were last worked out for. Identity until a sky is shown.
        private float _tilt;
        private Quaternion _pitch = Quaternion.identity;
        private float _drawnTilt;

        private SkyColor[] _domeModel;
        private SkyColor[] _ridgeModel;
        private SkyColor[] _hillModel;
        private SkyMesh _cloudShape;
        private SkyColor[] _cloudModel;
        private float[] _cloudAlphas;
        private Color[] _domeColors;
        private Color[] _ridgeColors;
        private Color[] _hillColors;
        private Color[] _cloudColors;

        private SkyState _drawn;
        private float _drawnClear;
        private bool _hasDrawn;

        /// <summary>
        /// Builds the backdrop for a camera. Returns null (and the sky stays the flat background
        /// colour) if the shader it needs is not in the build.
        /// </summary>
        public static SkyBackdrop Create(Camera camera)
        {
            if (camera == null) return null;

            Shader shader = Shader.Find(ShaderName);
            if (shader == null)
            {
                Debug.LogWarning("[SkyBackdrop] Shader '" + ShaderName + "' is not available; the sky stays a flat colour");
                return null;
            }

            var go = new GameObject("Sky");
            var backdrop = go.AddComponent<SkyBackdrop>();
            backdrop.Build(camera, shader);
            return backdrop;
        }

        private void Build(Camera camera, Shader shader)
        {
            _camera = camera;

            // Mesh colours reach this shader as they are, and the project may render in linear
            // light: the model's colours are display colours and are converted on the way in
            _linear = QualitySettings.activeColorSpace == ColorSpace.Linear;

            SkyMesh dome = SkyDome.BuildDome();
            SkyMesh ridges = SkyDome.BuildRidges();
            SkyMesh hills = SkyFoothills.Build();
            SkyMesh stars = SkyDome.BuildStars();
            SkyMesh disc = SkyDome.BuildDisc();
            _cloudShape = SkyClouds.Build();

            _domeModel = new SkyColor[dome.Vertices.Length];
            _ridgeModel = new SkyColor[ridges.Vertices.Length];
            _hillModel = new SkyColor[hills.Vertices.Length];
            _cloudModel = new SkyColor[_cloudShape.Vertices.Length];
            _cloudAlphas = new float[_cloudShape.Vertices.Length];
            _domeColors = new Color[dome.Vertices.Length];
            _ridgeColors = new Color[ridges.Vertices.Length];
            _hillColors = new Color[hills.Vertices.Length];
            _cloudColors = new Color[_cloudShape.Vertices.Length];

            _domeMesh = ToMesh("SkyDome", dome, true);
            _ridgeMesh = ToMesh("SkyRidges", ridges, true);
            _hillMesh = ToMesh("SkyFoothills", hills, true);
            _starMesh = ToMesh("SkyStars", stars, false);
            _discMesh = ToMesh("SkyDisc", disc, false);
            _cloudMesh = ToMesh("SkyClouds", _cloudShape, true);

            _domeMaterial = NewMaterial(shader, FirstQueue);
            _starMaterial = NewMaterial(shader, FirstQueue + 1);
            _discMaterial = NewMaterial(shader, FirstQueue + 2);
            _cloudMaterial = NewMaterial(shader, FirstQueue + 3);
            _ridgeMaterial = NewMaterial(shader, FirstQueue + 4);
            _hillMaterial = NewMaterial(shader, FirstQueue + 5);

            _dome = AddLayer("Dome", _domeMesh, _domeMaterial).transform;
            _starRenderer = AddLayer("Stars", _starMesh, _starMaterial);
            _discRenderer = AddLayer("Disc", _discMesh, _discMaterial);

            // Over the sun and the moon, and behind every peak
            _cloudRenderer = AddLayer("Clouds", _cloudMesh, _cloudMaterial);
            _clouds = _cloudRenderer.transform;
            _ridges = AddLayer("Ridges", _ridgeMesh, _ridgeMaterial).transform;

            // After the ridges, so the nearer hills cover the far ones' lower slopes, and after
            // the disc, so a low sun goes down behind them
            _hills = AddLayer("Foothills", _hillMesh, _hillMaterial).transform;

            _disc = _discRenderer.transform;
            _starRenderer.enabled = false;
            _discRenderer.enabled = false;
            _cloudRenderer.enabled = false;

            Follow(camera);
        }

        private void OnEnable()
        {
            RenderPipelineManager.beginCameraRendering += HandleBeginCameraRendering;
        }

        private void OnDisable()
        {
            RenderPipelineManager.beginCameraRendering -= HandleBeginCameraRendering;
        }

        private void OnDestroy()
        {
            DestroyNow(_domeMesh);
            DestroyNow(_ridgeMesh);
            DestroyNow(_hillMesh);
            DestroyNow(_starMesh);
            DestroyNow(_discMesh);
            DestroyNow(_cloudMesh);
            DestroyNow(_domeMaterial);
            DestroyNow(_ridgeMaterial);
            DestroyNow(_hillMaterial);
            DestroyNow(_starMaterial);
            DestroyNow(_discMaterial);
            DestroyNow(_cloudMaterial);
        }

        private static void DestroyNow(Object asset)
        {
            if (asset != null) Destroy(asset);
        }

        // The sky is centred on whatever is looking at it, at the moment it looks: the camera
        // may still move after every LateUpdate has run
        private void HandleBeginCameraRendering(ScriptableRenderContext context, Camera camera)
        {
            if (camera == _camera) Follow(camera);

            // The stages that draw a figure into a picture of its own have no weather
            if (_cloudRenderer != null) _cloudRenderer.forceRenderingOff = camera != _camera;
        }

        private void LateUpdate()
        {
            if (_camera != null) Follow(_camera);
        }

        /// <summary>
        /// Lets the clouds drift on for that many seconds in a wind of windX (m/s across the slope). They only turn: a turn
        /// uploads nothing. Called before Show, which colours them.
        /// </summary>
        public void Blow(float seconds, float windX)
        {
            _turn = SkyClouds.Turn(_turn, seconds, windX);
        }

        // Pitched with the slope's horizon like the ridges, and turned about the slope's own up like the foothills
        private void TurnClouds()
        {
            Vec3 axis = SkyFoothills.ParallaxAxis;
            _clouds.localRotation = _pitch * Quaternion.AngleAxis(_turn, new Vector3(axis.X, axis.Y, axis.Z));
        }

        private void Follow(Camera camera)
        {
            Transform t = transform;
            t.position = camera.transform.position;

            float radius = Mathf.Max(10f, camera.farClipPlane * RadiusFraction);
            if (!Mathf.Approximately(t.localScale.x, radius))
            {
                t.localScale = new Vector3(radius, radius, radius);
            }

            // The foothills are nearer than the far ridges: as the rider crosses the mountain
            // they turn a little about the built slope's up, so the hills ahead slide against the
            // ridges. Then they are pitched with the dome and the ridges for the slope ahead.
            if (_hills != null)
            {
                Vec3 axis = SkyFoothills.ParallaxAxis;
                float turn = SkyFoothills.ParallaxDegrees(camera.transform.position.x);
                _hills.localRotation = _pitch * Quaternion.AngleAxis(turn, new Vector3(axis.X, axis.Y, axis.Z));
            }
        }

        /// <summary>
        /// Shows a sky over the bunny slope, as the title screen does: the other Show with
        /// SkyModel.StartGrade.
        /// </summary>
        public void Show(SkyState sky, float clear)
        {
            Show(sky, clear, SkyModel.StartGrade);
        }

        /// <summary>
        /// Shows a sky. clear is 1 in fair weather and 0 in a storm (no glow, sun, stars or
        /// ridges). The sky should already carry the weather's colours: see SkyDome.Overcast.
        /// grade is the slope the horizon should lie on, in metres down per metre forward (for
        /// the course, SkyDome.GradeAhead). The caller eases it: the backdrop turns at once.
        /// </summary>
        public void Show(SkyState sky, float clear, float grade)
        {
            if (_domeMesh == null) return;
            clear = Mathf.Clamp01(clear);

            float tilt = SkyDome.TiltFor(grade);
            if (float.IsNaN(tilt) || float.IsInfinity(tilt)) tilt = 0f;
            if (tilt != _tilt)
            {
                _tilt = tilt;
                _pitch = Quaternion.Euler(tilt, 0f, 0f);
                _dome.localRotation = _pitch;
                _ridges.localRotation = _pitch;
            }

            TurnClouds();

            if (_hasDrawn && !Moved(sky, clear)) return;
            _drawn = sky;
            _drawnClear = clear;
            _drawnTilt = _tilt;
            _drawnTurn = _turn;
            _hasDrawn = true;

            SkyDome.ColorDome(sky, clear, _domeModel, _tilt);
            Convert(_domeModel, _domeColors);
            _domeMesh.SetColors(_domeColors);

            SkyDome.ColorRidges(sky, clear, _ridgeModel);
            Convert(_ridgeModel, _ridgeColors);
            _ridgeMesh.SetColors(_ridgeColors);

            SkyFoothills.ColorFoothills(sky, clear, _hillModel);
            Convert(_hillModel, _hillColors);
            _hillMesh.SetColors(_hillColors);

            bool showClouds = SkyClouds.Strength(sky, clear) > 0.004f;
            if (_cloudRenderer.enabled != showClouds) _cloudRenderer.enabled = showClouds;
            if (showClouds)
            {
                SkyClouds.ColorClouds(_cloudShape, sky, clear, _turn, _tilt, _cloudModel, _cloudAlphas);
                Convert(_cloudModel, _cloudColors);
                for (int i = 0; i < _cloudColors.Length; i++) _cloudColors[i].a = _cloudAlphas[i];
                _cloudMesh.SetColors(_cloudColors);
            }

            // The stars and the disc are white meshes that fade at their edges; their colour
            // and strength are the material's (which Unity converts by itself)
            float stars = SkyDome.StarAlpha(sky, clear);
            bool showStars = stars > 0.004f;
            if (_starRenderer.enabled != showStars) _starRenderer.enabled = showStars;
            if (showStars) _starMaterial.color = new Color(1f, 1f, 1f, stars);

            float discAlpha = SkyDome.DiscAlpha(sky, clear);
            bool showDisc = discAlpha > 0.004f;
            if (_discRenderer.enabled != showDisc) _discRenderer.enabled = showDisc;
            if (showDisc)
            {
                SkyColor face = SkyDome.DiscColor(sky);
                _discMaterial.color = new Color(face.R, face.G, face.B, discAlpha);

                Vec3 toward = SkyDome.TowardLight(sky);
                float size = Mathf.Tan(SkyDome.DiscRadius(sky) * Mathf.Deg2Rad);
                _disc.localRotation = Quaternion.LookRotation(new Vector3(toward.X, toward.Y, toward.Z), Vector3.up);
                _disc.localScale = new Vector3(size, size, 1f);
            }
        }

        private bool Moved(SkyState sky, float clear)
        {
            // The foothills are lit like the land, by the sky's ambient light as well as the sun,
            // so a change in the ambient alone redraws them too
            return Mathf.Abs(clear - _drawnClear) > RedrawStep
                || Mathf.Abs(_tilt - _drawnTilt) > TiltRedrawStep
                || Mathf.Abs(Mathf.DeltaAngle(_turn, _drawnTurn)) > TurnRedrawStep
                || Mathf.Abs(sky.LightElevation - _drawn.LightElevation) > RedrawStep * 100f
                || Mathf.Abs(Mathf.DeltaAngle(sky.LightAzimuth, _drawn.LightAzimuth)) > RedrawStep * 100f
                || Mathf.Abs(sky.LightIntensity - _drawn.LightIntensity) > RedrawStep
                || Mathf.Abs(sky.Night - _drawn.Night) > RedrawStep
                || Differs(sky.LightColor, _drawn.LightColor)
                || Differs(sky.Ambient, _drawn.Ambient)
                || Differs(sky.Horizon, _drawn.Horizon)
                || Differs(sky.Zenith, _drawn.Zenith);
        }

        private static bool Differs(SkyColor a, SkyColor b)
        {
            // Night colours are small numbers and a small step in them shows, so the darker
            // the colour the finer the step
            float step = RedrawStep * Mathf.Clamp(Mathf.Max(a.R, Mathf.Max(a.G, a.B)) * 2f, 0.1f, 1f);
            return Mathf.Abs(a.R - b.R) > step || Mathf.Abs(a.G - b.G) > step || Mathf.Abs(a.B - b.B) > step;
        }

        private void Convert(SkyColor[] from, Color[] to)
        {
            for (int i = 0; i < from.Length; i++)
            {
                var color = new Color(from[i].R, from[i].G, from[i].B, 1f);
                to[i] = _linear ? color.linear : color;
            }
        }

        private static Mesh ToMesh(string name, SkyMesh source, bool recolored)
        {
            var vertices = new Vector3[source.Vertices.Length];
            var colors = new Color[source.Vertices.Length];
            for (int i = 0; i < vertices.Length; i++)
            {
                Vec3 v = source.Vertices[i];
                vertices[i] = new Vector3(v.X, v.Y, v.Z);
                colors[i] = new Color(1f, 1f, 1f, source.Alpha != null ? source.Alpha[i] : 1f);
            }

            var mesh = new Mesh { name = name };
            if (recolored) mesh.MarkDynamic();
            mesh.SetVertices(vertices);
            mesh.SetColors(colors);
            mesh.SetTriangles(source.Triangles, 0);

            // The camera is always inside the sky: it is never out of view
            mesh.bounds = new Bounds(Vector3.zero, new Vector3(2.2f, 2.2f, 2.2f));
            return mesh;
        }

        private static Material NewMaterial(Shader shader, int queue)
        {
            return new Material(shader) { name = "Sky", renderQueue = queue };
        }

        private MeshRenderer AddLayer(string name, Mesh mesh, Material material)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;

            var layer = go.AddComponent<MeshRenderer>();
            layer.sharedMaterial = material;
            layer.shadowCastingMode = ShadowCastingMode.Off;
            layer.receiveShadows = false;
            layer.lightProbeUsage = LightProbeUsage.Off;
            layer.reflectionProbeUsage = ReflectionProbeUsage.Off;
            return layer;
        }
    }
}
