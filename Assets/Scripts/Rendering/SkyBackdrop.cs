using UnityEngine;
using UnityEngine.Rendering;
using Shredsquatch.Art;
using Shredsquatch.Terrain;

namespace Shredsquatch.Rendering
{
    /// <summary>
    /// Draws what SkyDome describes around the camera: the sky's gradient, the Milky Way (SkyMilkyWay) and the stars
    /// (SkyStars), the sun or the moon (SkyMoon), the drifting clouds of SkyClouds and the far mountains of SkyRanges, and in
    /// front of those the wooded foothills of SkyFoothills with their villages' lights (SkyVillageLights).
    /// EnvironmentController owns one and hands it the sky each frame.
    ///
    /// The layers are plain coloured meshes with no lighting and no fog, drawn after the solid
    /// world and before anything see-through, in a fixed order. They never write depth, so the
    /// mountain always covers them, and where there is no mountain they cover the camera's flat
    /// background colour. The foothills come last, so they cover the far ridges' lower slopes.
    ///
    /// Only what the hour changes is coloured anew: the dome and the clouds, and the ranges and the hills in the frames
    /// after them, so no one frame does all of it. The night's layers keep their colours, and only their strength changes.
    ///
    /// The meshes are built for the bunny slope (SkyModel.StartGrade), where every run starts.
    /// On a steeper slope the dome, the clouds, the ridges and the foothills are pitched forward together
    /// (SkyDome.TiltFor), so their horizon lies on that slope's. The stars, the Milky Way and the sun or moon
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

        // A sky that has moved more than this at once (a new run, the title) is redrawn all in one frame
        private const float JumpStep = 0.06f;

        private Camera _camera;
        private bool _linear;

        private Mesh _domeMesh;
        private Mesh _ridgeMesh;
        private Mesh _hillMesh;
        private Mesh _discMesh;
        private Mesh _moonMesh;
        private Mesh _cloudMesh;
        private Mesh _milkyWayMesh;
        private Mesh _villageMesh;
        private readonly Mesh[] _starMeshes = new Mesh[SkyStars.Groups];

        private Material _domeMaterial;
        private Material _ridgeMaterial;
        private Material _hillMaterial;
        private Material _discMaterial;
        private Material _moonMaterial;
        private Material _cloudMaterial;
        private Material _milkyWayMaterial;
        private Material _villageMaterial;
        private readonly Material[] _starMaterials = new Material[SkyStars.Groups];

        private MeshRenderer _discRenderer;
        private MeshRenderer _moonRenderer;
        private MeshRenderer _milkyWayRenderer;
        private MeshRenderer _villageRenderer;
        private readonly MeshRenderer[] _starRenderers = new MeshRenderer[SkyStars.Groups];
        private Transform _disc;
        private Transform _moon;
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
        private SkyFacets _ridgeShape;
        private SkyFacets _hillShape;
        private SkyColor[] _ridgeModel;
        private SkyColor[] _hillModel;
        private SkyMesh _moonShape;
        private int _moonNight = 1;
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

        // What is still to be redrawn for the sky last drawn: 2 the ranges and the hills, 1 the hills
        private int _due;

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
            DrawCurve();

            bool light = TerrainGenerator.LightTreeLine;
            SkyMesh dome = SkyDome.BuildDome();
            _ridgeShape = SkyRanges.Build(light);
            _hillShape = SkyFoothills.Build(light);
            _moonShape = SkyMoon.Build();
            _cloudShape = SkyClouds.Build();

            _domeModel = new SkyColor[dome.Vertices.Length];
            _ridgeModel = new SkyColor[_ridgeShape.VertexCount];
            _hillModel = new SkyColor[_hillShape.VertexCount];
            _cloudModel = new SkyColor[_cloudShape.Vertices.Length];
            _cloudAlphas = new float[_cloudShape.Vertices.Length];
            _domeColors = new Color[dome.Vertices.Length];
            _ridgeColors = new Color[_ridgeModel.Length];
            _hillColors = new Color[_hillModel.Length];
            _cloudColors = new Color[_cloudShape.Vertices.Length];

            _domeMesh = ToMesh("SkyDome", dome, true);
            _ridgeMesh = ToMesh("SkyRidges", _ridgeShape.Mesh, true);
            _hillMesh = ToMesh("SkyFoothills", _hillShape.Mesh, true);
            _milkyWayMesh = ToMesh("SkyMilkyWay", SkyMilkyWay.Build(light), false);
            _discMesh = ToMesh("SkyDisc", SkyDome.BuildDisc(), false);
            _moonMesh = ToMesh("SkyMoon", _moonShape, false);
            _cloudMesh = ToMesh("SkyClouds", _cloudShape, true);
            _villageMesh = ToMesh("SkyVillageLights", SkyVillageLights.Build(), false);

            // Two of a queue lie in different parts of the sky, or never show together
            _domeMaterial = NewMaterial(shader, FirstQueue);
            _milkyWayMaterial = NewMaterial(shader, FirstQueue + 1);
            _discMaterial = NewMaterial(shader, FirstQueue + 3);
            _moonMaterial = NewMaterial(shader, FirstQueue + 3);
            _cloudMaterial = NewMaterial(shader, FirstQueue + 4);
            _ridgeMaterial = NewMaterial(shader, FirstQueue + 5);
            _hillMaterial = NewMaterial(shader, FirstQueue + 6);
            _villageMaterial = NewMaterial(shader, FirstQueue + 7);

            _dome = AddLayer("Dome", _domeMesh, _domeMaterial).transform;
            _milkyWayRenderer = AddLayer("Milky Way", _milkyWayMesh, _milkyWayMaterial);
            for (int g = 0; g < SkyStars.Groups; g++)
            {
                _starMeshes[g] = ToMesh("SkyStars", SkyStars.Build(g, light), false);
                _starMaterials[g] = NewMaterial(shader, FirstQueue + 2);
                _starRenderers[g] = AddLayer("Stars", _starMeshes[g], _starMaterials[g]);
                _starRenderers[g].enabled = false;
            }
            _discRenderer = AddLayer("Disc", _discMesh, _discMaterial);
            _moonRenderer = AddLayer("Moon", _moonMesh, _moonMaterial);

            // Over the sun and the moon, and behind every peak
            _cloudRenderer = AddLayer("Clouds", _cloudMesh, _cloudMaterial);
            _clouds = _cloudRenderer.transform;
            _ridges = AddLayer("Ridges", _ridgeMesh, _ridgeMaterial).transform;

            // After the ridges, so the nearer hills cover the far ones' lower slopes, and after
            // the disc, so a low sun goes down behind them
            _hills = AddLayer("Foothills", _hillMesh, _hillMaterial).transform;

            // On the hills, and turned with them
            _villageRenderer = AddLayer("Village lights", _villageMesh, _villageMaterial);
            _villageRenderer.transform.SetParent(_hills, false);

            _disc = _discRenderer.transform;
            _moon = _moonRenderer.transform;
            _discRenderer.enabled = false;
            _moonRenderer.enabled = false;
            _cloudRenderer.enabled = false;
            _milkyWayRenderer.enabled = false;
            _villageRenderer.enabled = false;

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
            DestroyNow(_discMesh);
            DestroyNow(_moonMesh);
            DestroyNow(_cloudMesh);
            DestroyNow(_milkyWayMesh);
            DestroyNow(_villageMesh);
            DestroyNow(_domeMaterial);
            DestroyNow(_ridgeMaterial);
            DestroyNow(_hillMaterial);
            DestroyNow(_discMaterial);
            DestroyNow(_moonMaterial);
            DestroyNow(_cloudMaterial);
            DestroyNow(_milkyWayMaterial);
            DestroyNow(_villageMaterial);
            for (int g = 0; g < SkyStars.Groups; g++)
            {
                DestroyNow(_starMeshes[g]);
                DestroyNow(_starMaterials[g]);
            }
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

            // The stages that draw a figure into a picture of its own have no weather, and no lights of the night
            if (_cloudRenderer == null) return;
            bool stage = camera != _camera;
            _cloudRenderer.forceRenderingOff = stage;
            _milkyWayRenderer.forceRenderingOff = stage;
            _villageRenderer.forceRenderingOff = stage;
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

            ShowNight(sky, clear);
            ShowDisc(sky, clear);

            bool jump = !_hasDrawn || Moved(sky, clear, JumpStep);
            if (!jump)
            {
                // One thing a frame: the mountains, then the hills, and only then the sky again
                if (_due > 0)
                {
                    if (_due-- == 2) DrawRidges(_drawn, _drawnClear);
                    else DrawHills(_drawn, _drawnClear);
                    return;
                }
                if (!Moved(sky, clear, RedrawStep)
                    && Mathf.Abs(_tilt - _drawnTilt) <= TiltRedrawStep
                    && Mathf.Abs(Mathf.DeltaAngle(_turn, _drawnTurn)) <= TurnRedrawStep) return;
            }

            _drawn = sky;
            _drawnClear = clear;
            _drawnTilt = _tilt;
            _drawnTurn = _turn;
            _hasDrawn = true;

            SkyDome.ColorDome(sky, clear, _domeModel, _tilt);
            Convert(_domeModel, _domeColors);
            _domeMesh.SetColors(_domeColors);

            bool showClouds = SkyClouds.Strength(sky, clear) > 0.004f;
            if (_cloudRenderer.enabled != showClouds) _cloudRenderer.enabled = showClouds;
            if (showClouds)
            {
                SkyClouds.ColorClouds(_cloudShape, sky, clear, _turn, _tilt, _cloudModel, _cloudAlphas);
                Convert(_cloudModel, _cloudColors);
                for (int i = 0; i < _cloudColors.Length; i++) _cloudColors[i].a = _cloudAlphas[i];
                _cloudMesh.SetColors(_cloudColors);
            }

            _due = 2;
            if (jump)
            {
                DrawRidges(sky, clear);
                DrawHills(sky, clear);
                _due = 0;
            }
        }

        private void DrawRidges(SkyState sky, float clear)
        {
            _ridgeShape.Paint(sky, clear, _ridgeModel);
            Convert(_ridgeModel, _ridgeColors);
            _ridgeMesh.SetColors(_ridgeColors);
        }

        private void DrawHills(SkyState sky, float clear)
        {
            _hillShape.Paint(sky, clear, _hillModel);
            Convert(_hillModel, _hillColors);
            _hillMesh.SetColors(_hillColors);
        }

        // The night's lights keep their own colours: how strong they are is their materials', and that is all that changes.
        // The stars' groups glimmer slowly, each in its own time
        private void ShowNight(SkyState sky, float clear)
        {
            float stars = SkyDome.StarAlpha(sky, clear);
            for (int g = 0; g < SkyStars.Groups; g++)
            {
                Strengthen(_starRenderers[g], _starMaterials[g], stars > 0.004f ? stars * SkyStars.Twinkle(g, Time.unscaledTimeAsDouble) : 0f);
            }
            Strengthen(_milkyWayRenderer, _milkyWayMaterial, SkyMilkyWay.Strength(sky, clear));
            Strengthen(_villageRenderer, _villageMaterial, SkyVillageLights.Strength(sky, clear));
        }

        private static void Strengthen(MeshRenderer layer, Material material, float strength)
        {
            bool show = strength > 0.004f;
            if (layer.enabled != show) layer.enabled = show;
            if (show) material.color = new Color(1f, 1f, 1f, strength);
        }

        // The sun or the moon where it stands. The sun is a white mesh that fades at its edge; its colour and strength are
        // the material's (which Unity converts by itself). The moon has a face of its own and takes only the air's tint
        private void ShowDisc(SkyState sky, float clear)
        {
            float alpha = SkyDome.DiscAlpha(sky, clear);
            bool moon = sky.Moon > 0.5f, show = alpha > 0.004f;
            if (_discRenderer.enabled != (show && !moon)) _discRenderer.enabled = show && !moon;
            if (_moonRenderer.enabled != (show && moon)) _moonRenderer.enabled = show && moon;
            if (!show) return;

            if (moon && sky.MoonNight != _moonNight)
            {
                _moonNight = sky.MoonNight;
                SkyMoon.Paint(_moonNight, _moonShape, _moonShape.Colors, _moonShape.Alpha);
                _moonMesh.SetColors(Colors(_moonShape));
            }

            SkyColor face = moon ? SkyMoon.Tint(sky.DiscElevation) : SkyDome.DiscColor(sky);
            (moon ? _moonMaterial : _discMaterial).color = new Color(face.R, face.G, face.B, alpha);

            Vec3 toward = SkyDome.TowardDisc(sky);
            float size = Mathf.Tan(SkyDome.DiscRadius(sky) * Mathf.Deg2Rad);
            Transform disc = moon ? _moon : _disc;
            disc.localRotation = Quaternion.LookRotation(new Vector3(toward.X, toward.Y, toward.Z), Vector3.up);
            disc.localScale = new Vector3(size, size, 1f);
        }

        private bool Moved(SkyState sky, float clear, float step)
        {
            // The mountains are lit like the land, by the sky's ambient light as well as the sun,
            // so a change in the ambient alone redraws them too
            return Mathf.Abs(clear - _drawnClear) > step
                || Mathf.Abs(sky.LightElevation - _drawn.LightElevation) > step * 100f
                || Mathf.Abs(Mathf.DeltaAngle(sky.LightAzimuth, _drawn.LightAzimuth)) > step * 100f
                || Mathf.Abs(sky.DiscElevation - _drawn.DiscElevation) > step * 200f
                || Mathf.Abs(sky.LightIntensity - _drawn.LightIntensity) > step
                || Mathf.Abs(sky.Night - _drawn.Night) > step
                || Differs(sky.LightColor, _drawn.LightColor, step)
                || Differs(sky.Ambient, _drawn.Ambient, step)
                || Differs(sky.Horizon, _drawn.Horizon, step)
                || Differs(sky.Zenith, _drawn.Zenith, step);
        }

        private static bool Differs(SkyColor a, SkyColor b, float most)
        {
            // Night colours are small numbers and a small step in them shows, so the darker
            // the colour the finer the step
            float step = most * Mathf.Clamp(Mathf.Max(a.R, Mathf.Max(a.G, a.B)) * 2f, 0.1f, 1f);
            return Mathf.Abs(a.R - b.R) > step || Mathf.Abs(a.G - b.G) > step || Mathf.Abs(a.B - b.B) > step;
        }

        private void Convert(SkyColor[] from, Color[] to)
        {
            for (int i = 0; i < from.Length; i++) to[i] = Converted(from[i], 1f);
        }

        private Color Converted(SkyColor c, float alpha)
        {
            return _linear ? new Color(Linear(c.R), Linear(c.G), Linear(c.B), alpha) : new Color(c.R, c.G, c.B, alpha);
        }

        // The display curve (SkyModel.ToLinear) as a table with straight lines between, good to a millionth: there are tens
        // of thousands of colours to a sky, and the curve itself is dear
        private const int CurveSteps = 1024;
        private static float[] _curve;

        private static float Linear(float display)
        {
            float at = Mathf.Clamp01(display) * CurveSteps;
            int i = Mathf.Min((int)at, CurveSteps - 1);
            return _curve[i] + (_curve[i + 1] - _curve[i]) * (at - i);
        }

        private static void DrawCurve()
        {
            if (_curve != null) return;
            _curve = new float[CurveSteps + 1];
            for (int i = 0; i <= CurveSteps; i++) _curve[i] = SkyModel.ToLinear(i / (float)CurveSteps);
        }

        // A mesh's own colours, for the layers that keep them
        private Color[] Colors(SkyMesh source)
        {
            var colors = new Color[source.Vertices.Length];
            var white = new SkyColor(1f, 1f, 1f);
            for (int i = 0; i < colors.Length; i++)
            {
                colors[i] = Converted(source.Colors != null ? source.Colors[i] : white, source.Alpha != null ? source.Alpha[i] : 1f);
            }
            return colors;
        }

        private Mesh ToMesh(string name, SkyMesh source, bool recolored)
        {
            var vertices = new Vector3[source.Vertices.Length];
            for (int i = 0; i < vertices.Length; i++)
            {
                Vec3 v = source.Vertices[i];
                vertices[i] = new Vector3(v.X, v.Y, v.Z);
            }

            var mesh = new Mesh { name = name };
            if (recolored) mesh.MarkDynamic();
            mesh.SetVertices(vertices);
            mesh.SetColors(Colors(source));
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
