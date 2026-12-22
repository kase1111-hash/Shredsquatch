using UnityEngine;
using Shredsquatch.Core;
using Shredsquatch.Procedural;
using Shredsquatch.UI;

namespace Shredsquatch.Rendering
{
    /// <summary>
    /// Turns the mountain's day into light, fog and weather: applies SkyModel to the sun, the
    /// ambient light, the fog and the sky as the rider descends, switches on the headlamp at
    /// night, and keeps snow falling around the camera (a blizzard in Storm mode). The day
    /// repeats every 12 km (DayCycle); each part of it is announced once, the first time the
    /// rider gets there in a run. The sky's backdrop and the headlamp follow the slope's grade.
    /// </summary>
    public class EnvironmentController : MonoBehaviour
    {
        public static EnvironmentController Instance { get; private set; }

        [Header("References (found automatically when empty)")]
        [SerializeField] private Light _sun;
        [SerializeField] private Camera _camera;

        [Header("Fog and sky")]
        [SerializeField] private bool _driveFog = true;
        [Tooltip("Fill the sky with the fog colour so the fogged slope fades into it without a seam.")]
        [SerializeField] private bool _solidSky = true;
        [Tooltip("Draw the sky over that colour: a gradient, the sun or moon, stars and far ridges.")]
        [SerializeField] private bool _backdrop = true;
        [SerializeField] private float _blendSpeed = 2.5f;

        [Header("Ambient light")]
        [Tooltip("Three ambient colours, written straight into the ambient probe: the sky's from above, a duller mix of sky and haze from the side, and the snow's bounce from below. Off: the sky's colour alone, from every side.")]
        [SerializeField] private bool _trilightAmbient = true;

        [Header("Snowfall")]
        [SerializeField] private bool _snowfall = true;
        [SerializeField] private float _snowRate = 160f;
        [SerializeField] private float _stormSnowRate = 650f;
        [SerializeField] private int _maxSnowflakes = 2400;

        // A spot light's reach falls with the square of the distance, and on the snow itself with
        // the cube (it meets the slope at a shallower and shallower angle), so the snow nearest
        // the rider takes far more of it than the snow ahead. The beam's bright core is kept
        // narrow for that reason: the light thins out toward the cone's lower edge about as fast
        // as the snow there comes closer. With the lamp 1.7 m up and the view level, intensity 70
        // then peaks at about 0.6 (in linear light: bright, not burnt out) on the snow 4 to 5 m
        // ahead, gives 0.1 where the beam's centre lands 10 m out, and lights a tree 20 m away
        // at about 0.2. Beyond that the headlamp's work is done by the fog: with it the rider
        // sees 80 m at night instead of 40. On steeper snow the lamp dips further by the extra
        // fall (AimHeadlamp), so the centre lands 9 to 10 m out on any grade the course has.
        [Header("Headlamp (night, once unlocked)")]
        [SerializeField] private float _headlampIntensity = 70f;
        [SerializeField] private float _headlampRange = 80f;
        [SerializeField] private float _headlampAngle = 44f;
        [SerializeField] private float _headlampInnerAngle = 6f;
        [Tooltip("Degrees below level on the bunny slope, which falls away at 8.5 degrees (less than that never meets it). On steeper snow the lamp dips further by the extra fall.")]
        [SerializeField] private float _headlampDip = 18f;

        private const float SnowBoxSize = 32f;          // Storm visibility is 50 m; flakes further out are specks
        private const float SnowBoxHeight = 6f;
        private const float SnowLeadSeconds = 1.6f;     // flakes are seeded where the rider will be
        private const float SnowFallSpeed = 3f;
        private const float SnowLifetime = 4f;
        private const float DayReflections = 0.6f;      // the scene's reflections are its daytime sky
        private const float NightReflections = 0.1f;
        private const float HeadlampReach = 10f;        // metres: the headlamp is aimed for the snow this far ahead

        private Light _headlamp;
        private SkyBackdrop _sky;
        private ParticleSystem _snow;
        private ParticleSystemRenderer _snowRenderer;
        private Material _snowMaterial;
        private Texture2D _snowTexture;
        private Vector3 _lastCameraPosition;
        private bool _hasLastCameraPosition;
        private bool _refillSnow;
        private bool _snapSky;

        // What is currently applied; eased toward the model so restarts and mode changes don't snap
        private SkyState _applied;
        private bool _hasApplied;
        private float _appliedStorm;
        private bool _announcePhases;

        // The slope the sky's backdrop lies on and the slope the headlamp is aimed at (metres
        // down per metre forward), eased like the sky
        private float _appliedGrade = SkyModel.StartGrade;
        private float _appliedLampGrade = SkyModel.StartGrade;

        // What the headlamp hangs from, the turn that came with it (FirstPersonCamera moves the
        // camera's lights onto its own holder), and the dip it was last given
        private Transform _headlampParent;
        private Quaternion _headlampRest = Quaternion.identity;
        private float _headlampAppliedDip;

        // The furthest the rider has got into the day this run, and the phase banner waiting
        // for the HUD's banner slot
        private readonly DayProgress _day = new DayProgress();
        private readonly PhaseBanners _banners = new PhaseBanners();

        /// <summary>Sideways wind on the snowfall in m/s (+X = blowing right). Set by Storm mode.</summary>
        public float WindX { get; set; }

        /// <summary>
        /// The light on the snow ahead as it is this frame, storm and all, for snow dust and other
        /// unlit snow (linear colours). A plain bright day until the first frame.
        /// </summary>
        public SnowLight SnowLightNow { get; private set; } = new SnowLight
        {
            Lit = new Color(0.95f, 0.95f, 0.95f, 1f),
            Shade = new Color(0.4f, 0.45f, 0.55f, 1f)
        };

        /// <summary>How far the rider can see right now, in metres (after storm and night).</summary>
        public float Visibility => _hasApplied ? _applied.Visibility : SkyModel.DawnVisibility;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(this);
                return;
            }
            Instance = this;
            CourseOrigin.Shifted += HandleShifted;
        }

        // The world moved: the air's snow goes with it, and so does what its wind is measured from
        private void HandleShifted(Vector3 delta)
        {
            _lastCameraPosition += delta;
            if (_snow == null) return;
            _snow.transform.position += delta;
            WorldShift.Move(_snow, delta);
        }

        private void Start()
        {
            if (_camera == null) _camera = Camera.main;
            if (_sun == null) _sun = FindSun();

            if (_driveFog)
            {
                // The fog mode stays whatever the scene uses: builds only keep the shader variants
                // for that mode, so only colour and density are driven here
                RenderSettings.fog = true;
            }

            if (_solidSky && _camera != null)
            {
                _camera.clearFlags = CameraClearFlags.SolidColor;
            }

            BuildHeadlamp();
            if (_snowfall) BuildSnow();
            if (_backdrop) _sky = SkyBackdrop.Create(_camera);

            if (GameManager.Instance != null)
            {
                GameManager.Instance.OnRunStarted += HandleRunStarted;
                GameManager.Instance.OnReturnedToMenu += HandleReturnedToMenu;
            }

            FollowTheSlope(1f);
            Apply(Target(out float storm), storm, 1f);
        }

        private void OnDestroy()
        {
            CourseOrigin.Shifted -= HandleShifted;
            if (Instance == this) Instance = null;

            if (GameManager.Instance != null)
            {
                GameManager.Instance.OnRunStarted -= HandleRunStarted;
                GameManager.Instance.OnReturnedToMenu -= HandleReturnedToMenu;
            }

            if (_snowMaterial != null) Destroy(_snowMaterial);
            if (_snowTexture != null) Destroy(_snowTexture);
            if (_sky != null) Destroy(_sky.gameObject);
        }

        private static Light FindSun()
        {
            if (RenderSettings.sun != null) return RenderSettings.sun;

            Light[] lights = FindObjectsByType<Light>(FindObjectsSortMode.None);
            Light best = null;
            for (int i = 0; i < lights.Length; i++)
            {
                if (lights[i].type != LightType.Directional) continue;
                if (best == null || lights[i].intensity > best.intensity) best = lights[i];
            }
            return best;
        }

        private void HandleRunStarted()
        {
            // A new run starts at dawn of the first day; no "MIDDAY" banner for the rewind, and
            // none left waiting from the last run
            _day.Reset();
            _banners.Clear();
            _announcePhases = true;
            _hasLastCameraPosition = false;

            // Once the rider has been moved to the start: the air there is filled with snow at
            // once (emptying it left a second and a half without any), and the sky starts at dawn
            // instead of swinging back to it from wherever the last run ended
            _refillSnow = true;
            _snapSky = true;
        }

        private void HandleReturnedToMenu()
        {
            // The rider is put back at the start line under the title: snow in the air there
            // and the dawn sky at once, as at a run start, but no phase banners
            _day.Reset();
            _banners.Clear();
            _hasLastCameraPosition = false;
            _refillSnow = true;
            _snapSky = true;
        }

        private void LateUpdate()
        {
            SkyState target = Target(out float storm);

            // Unscaled: the sky keeps settling behind the pause and title screens
            float k = _snapSky ? 1f : 1f - Mathf.Exp(-_blendSpeed * Time.unscaledDeltaTime);
            _snapSky = false;
            FollowTheSlope(k);
            Apply(target, storm, k);

            UpdateSnow();
            AnnouncePhaseChanges();
        }

        /// <summary>The sky the model asks for right now, and how stormy it is (0-1).</summary>
        private SkyState Target(out float storm)
        {
            GameManager gm = GameManager.Instance;
            storm = 0f;
            if (gm == null) return SkyModel.Evaluate(0f, false);

            // The title screen always shows the top of the mountain at dawn
            bool inMenu = gm.CurrentState == GameState.MainMenu;
            float distance = inMenu ? 0f : gm.CurrentRun.Distance;
            SkyState state = SkyModel.Evaluate(distance, gm.Progress.NightModeUnlocked);

            if (!inMenu && gm.CurrentMode == GameMode.Storm)
            {
                storm = 1f;
                state.Visibility = Mathf.Min(state.Visibility, SkyModel.StormVisibility);
            }

            return state;
        }

        /// <summary>
        /// Eases the slope the sky's backdrop lies on toward the course's mean grade over the
        /// next 400 m (SkyDome.GradeAhead; the bunny slope under the title), and the slope the
        /// headlamp is aimed at toward the mean grade over the next HeadlampReach metres. k is
        /// the sky's easing: 1 snaps.
        /// </summary>
        private void FollowTheSlope(float k)
        {
            float sky = SkyModel.StartGrade;
            float lamp = SkyModel.StartGrade;

            GameManager gm = GameManager.Instance;
            if (gm != null && gm.CurrentState != GameState.MainMenu && _camera != null)
            {
                double z = CourseOrigin.CourseZ(_camera.transform.position.z);
                sky = SkyDome.GradeAhead(z);
                lamp = SkyDome.GradeAhead(z, HeadlampReach);
            }

            _appliedGrade = Mathf.Lerp(_appliedGrade, sky, k);
            _appliedLampGrade = Mathf.Lerp(_appliedLampGrade, lamp, k);
            AimHeadlamp();
        }

        /// <summary>
        /// Dips the headlamp _headlampDip below level, and further by however much more the
        /// snow ahead falls than the bunny slope (SkyDome.TiltFor), so the beam's centre lands
        /// 9 to 10 m ahead on any grade. The views it hangs from are level.
        /// </summary>
        private void AimHeadlamp()
        {
            if (_headlamp == null) return;
            Transform lamp = _headlamp.transform;

            // Moved onto another parent (FirstPersonCamera adopts the camera's lights, turning
            // them by the holder's rest): keep that turn, under the dip
            if (lamp.parent != _headlampParent)
            {
                _headlampParent = lamp.parent;
                _headlampRest = lamp.localRotation * Quaternion.Inverse(Quaternion.Euler(_headlampAppliedDip, 0f, 0f));
            }

            float dip = _headlampDip + SkyDome.TiltFor(_appliedLampGrade);
            if (Mathf.Abs(dip - _headlampAppliedDip) < 0.01f) return;
            _headlampAppliedDip = dip;
            lamp.localRotation = _headlampRest * Quaternion.Euler(dip, 0f, 0f);
        }

        private void Apply(SkyState target, float storm, float k)
        {
            if (!_hasApplied)
            {
                _applied = target;
                _appliedStorm = storm;
                _hasApplied = true;
            }
            else
            {
                _applied.LightElevation = Mathf.Lerp(_applied.LightElevation, target.LightElevation, k);
                _applied.LightAzimuth = Mathf.LerpAngle(_applied.LightAzimuth, target.LightAzimuth, k);
                _applied.LightColor = SkyColor.Lerp(_applied.LightColor, target.LightColor, k);
                _applied.LightIntensity = Mathf.Lerp(_applied.LightIntensity, target.LightIntensity, k);
                _applied.Ambient = SkyColor.Lerp(_applied.Ambient, target.Ambient, k);
                _applied.Equator = SkyColor.Lerp(_applied.Equator, target.Equator, k);
                _applied.Ground = SkyColor.Lerp(_applied.Ground, target.Ground, k);
                _applied.Horizon = SkyColor.Lerp(_applied.Horizon, target.Horizon, k);
                _applied.Zenith = SkyColor.Lerp(_applied.Zenith, target.Zenith, k);
                _applied.Visibility = Mathf.Lerp(_applied.Visibility, target.Visibility, k);
                _applied.Night = Mathf.Lerp(_applied.Night, target.Night, k);
                _appliedStorm = Mathf.Lerp(_appliedStorm, storm, k);
            }

            // A storm greys everything out and takes the edge off the sun
            Color horizon = ToColor(_applied.Horizon);
            Color ambient = ToColor(_applied.Ambient);
            Color equator = ToColor(_applied.Equator);
            Color ground = ToColor(_applied.Ground);
            float grey = horizon.grayscale * 0.92f;
            horizon = Color.Lerp(horizon, new Color(grey, grey, grey * 1.03f), 0.75f * _appliedStorm);
            ambient = Color.Lerp(ambient, ambient * 0.85f, _appliedStorm);
            equator = Color.Lerp(equator, equator * 0.85f, _appliedStorm);
            ground = Color.Lerp(ground, ground * 0.85f, _appliedStorm);

            if (_sun != null)
            {
                _sun.transform.rotation = Quaternion.Euler(_applied.LightElevation, _applied.LightAzimuth, 0f);
                _sun.color = ToColor(_applied.LightColor);
                _sun.intensity = _applied.LightIntensity * Mathf.Lerp(1f, 0.55f, _appliedStorm);
            }

            ApplyAmbient(ambient, equator, ground);

            float facing = SkyModel.SlopeFacing(_applied.LightElevation, _applied.LightAzimuth, _appliedGrade);
            SnowLightNow = SnowLight.From(ambient, equator, _sun != null ? _sun.color : Color.black,
                _sun != null ? _sun.intensity : 0f, facing);

            if (_driveFog)
            {
                RenderSettings.fogColor = horizon;
                RenderSettings.fogDensity = SkyModel.FogDensity(_applied.Visibility);

                // In case the scene is switched to linear fog later
                RenderSettings.fogStartDistance = _applied.Visibility * 0.3f;
                RenderSettings.fogEndDistance = _applied.Visibility * 2f;
            }

            if (_camera != null)
            {
                _camera.backgroundColor = horizon;
            }

            if (_sky != null)
            {
                // The sky meets the land in the fog's own colour, storm and all
                var fog = new SkyColor(horizon.r, horizon.g, horizon.b);
                _sky.Show(SkyDome.Overcast(_applied, fog, _appliedStorm), 1f - _appliedStorm, _appliedGrade);
            }

            // The scene's default reflection is its daytime sky. Left at full strength the snow
            // keeps a daylight-blue sheen at grazing angles at night and in a storm
            RenderSettings.reflectionIntensity =
                Mathf.Lerp(DayReflections, NightReflections, _applied.Night) * Mathf.Lerp(1f, 0.5f, _appliedStorm);

            if (_headlamp != null)
            {
                GameManager gm = GameManager.Instance;
                bool unlocked = gm != null && gm.Progress.NightModeUnlocked;
                bool on = unlocked && _applied.Night > 0.05f;
                if (_headlamp.enabled != on) _headlamp.enabled = on;
                if (on) _headlamp.intensity = _headlampIntensity * _applied.Night;
            }
        }

        /// <summary>
        /// The ambient light, all the light the shade gets. It comes in three colours: the sky's
        /// from above (the snow's shade), a duller mix of sky and haze from the side (tree sides,
        /// trunks, the rider), so an upright face is not washed the sky's blue, and the warm
        /// bounce off the snow from below. They are written straight into the ambient probe
        /// (AmbientMode.Custom; AmbientGradient), so each direction gets exactly its colour:
        /// Unity's own trilight mode blurs the sky's colour into the side's, and the snow's shade
        /// came out greyer than the sky. A probe set from a script is used as it is, without any
        /// baking, so it follows the sky every frame. The three colours are kept in RenderSettings
        /// as well, for anything that reads them. With _trilightAmbient off the sky's colour
        /// lights every side alike (flat ambient). The mode is checked every frame, so the switch
        /// also works while the game runs.
        /// </summary>
        private void ApplyAmbient(Color sky, Color equator, Color ground)
        {
            UnityEngine.Rendering.AmbientMode mode = _trilightAmbient
                ? UnityEngine.Rendering.AmbientMode.Custom
                : UnityEngine.Rendering.AmbientMode.Flat;
            if (RenderSettings.ambientMode != mode) RenderSettings.ambientMode = mode;

            if (_trilightAmbient)
            {
                RenderSettings.ambientSkyColor = sky;
                RenderSettings.ambientEquatorColor = equator;
                RenderSettings.ambientGroundColor = ground;
                RenderSettings.ambientProbe = GradientProbe(sky, equator, ground);
            }
            else
            {
                RenderSettings.ambientLight = sky;
            }
        }

        // One channel of the probe at a time (main thread only)
        private static readonly float[] ProbeChannel = new float[AmbientGradient.Coefficients];

        /// <summary>
        /// The ambient probe for three colours (display values, as RenderSettings takes them):
        /// exactly sky's from above, equator's from every level direction and ground's from below,
        /// with a smooth curve between (AmbientGradient).
        /// </summary>
        public static UnityEngine.Rendering.SphericalHarmonicsL2 GradientProbe(Color sky, Color equator, Color ground)
        {
            Color up = ProbeColor(sky), side = ProbeColor(equator), down = ProbeColor(ground);
            var probe = new UnityEngine.Rendering.SphericalHarmonicsL2();
            for (int channel = 0; channel < 3; channel++)
            {
                AmbientGradient.Channel(up[channel], side[channel], down[channel], ProbeChannel);
                for (int i = 0; i < AmbientGradient.Coefficients; i++) probe[channel, i] = ProbeChannel[i];
            }
            return probe;
        }

        /// <summary>The ambient probe for one colour from every side (a display value, as RenderSettings takes it).</summary>
        public static UnityEngine.Rendering.SphericalHarmonicsL2 FlatProbe(Color color)
        {
            var probe = new UnityEngine.Rendering.SphericalHarmonicsL2();
            probe.AddAmbientLight(ProbeColor(color));
            return probe;
        }

        // The probe holds light as the project renders it: linear in a linear-space project, as
        // Unity converts the ambient colours it is given
        private static Color ProbeColor(Color display)
        {
            return QualitySettings.activeColorSpace == ColorSpace.Linear ? display.linear : display;
        }

        private static Color ToColor(SkyColor c)
        {
            return new Color(c.R, c.G, c.B, 1f);
        }

        private void BuildHeadlamp()
        {
            if (_camera == null) return;

            var go = new GameObject("Headlamp");
            go.transform.SetParent(_camera.transform, false);
            go.transform.localPosition = new Vector3(0f, 0.1f, 0f);

            // Dipped past the fall of the slope so the beam lands on the snow ahead. The cone's
            // lower edge then reaches the ground about 3 m out, which keeps the patch at the
            // rider's feet (where an inverse-square light would be blinding) out of it. Steeper
            // snow dips it further (AimHeadlamp).
            go.transform.localRotation = Quaternion.Euler(_headlampDip, 0f, 0f);
            _headlampParent = go.transform.parent;
            _headlampRest = Quaternion.identity;
            _headlampAppliedDip = _headlampDip;

            _headlamp = go.AddComponent<Light>();
            _headlamp.type = LightType.Spot;
            _headlamp.range = _headlampRange;
            _headlamp.spotAngle = _headlampAngle;
            _headlamp.innerSpotAngle = Mathf.Min(_headlampInnerAngle, _headlampAngle);
            _headlamp.color = new Color(1f, 0.96f, 0.86f);
            _headlamp.intensity = 0f;
            _headlamp.shadows = LightShadows.None;

            // Coins carry small lights of their own and a surface only takes a few: this one wins
            _headlamp.renderMode = LightRenderMode.ForcePixel;
            _headlamp.enabled = false;
        }

        #region Snowfall

        private void BuildSnow()
        {
            var go = new GameObject("Snowfall");
            go.transform.SetParent(transform, false);

            _snow = go.AddComponent<ParticleSystem>();

            // Flakes stay where they were born, so riding through them reads as speed
            ParticleSystem.MainModule main = _snow.main;
            main.loop = true;
            main.playOnAwake = true;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startLifetime = new ParticleSystem.MinMaxCurve(2.5f, SnowLifetime);

            // Each flake wanders a little its own way (the shape below gives it a random heading)
            main.startSpeed = new ParticleSystem.MinMaxCurve(0f, 0.8f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.025f, 0.05f);
            main.startColor = new Color(1f, 1f, 1f, 1f);
            main.gravityModifier = 0f;
            main.maxParticles = _maxSnowflakes;

            ParticleSystem.EmissionModule emission = _snow.emission;
            emission.enabled = true;
            emission.rateOverTime = _snowRate;

            ParticleSystem.ShapeModule shape = _snow.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(SnowBoxSize, SnowBoxHeight, SnowBoxSize);
            shape.randomDirectionAmount = 1f;

            // The fall and the wind. All three axes stay plain constants: the module refuses a
            // mix of curve modes, and they are assigned one at a time
            ParticleSystem.VelocityOverLifetimeModule velocity = _snow.velocityOverLifetime;
            velocity.enabled = true;
            velocity.space = ParticleSystemSimulationSpace.World;
            velocity.x = 0f;
            velocity.y = -SnowFallSpeed;
            velocity.z = 0f;

            var snowRenderer = go.GetComponent<ParticleSystemRenderer>();

            // Small opaque flakes: no transparent material to set up, and they catch the light.
            // Without a usable shader there is no snowfall rather than magenta squares.
            if (Shader.Find("Universal Render Pipeline/Lit") == null && Shader.Find("Standard") == null)
            {
                Debug.LogWarning("[EnvironmentController] No lit shader available for snowflakes; snowfall disabled");
                Destroy(go);
                _snow = null;
                return;
            }

            _snowMaterial = ProceduralRig.CreateMaterial(null, Color.white);
            ProceduralRig.SetEmission(_snowMaterial, new Color(0.55f, 0.58f, 0.62f));
            MakeFlakesRound(_snowMaterial);

            snowRenderer.renderMode = ParticleSystemRenderMode.Billboard;
            snowRenderer.sharedMaterial = _snowMaterial;

            // As fractions of the screen's height. Uncapped, a flake drifting past the lens fills
            // a quarter of the view for a frame. The floor keeps distant ones from flickering in
            // and out below a pixel.
            snowRenderer.maxParticleSize = 0.008f;
            snowRenderer.minParticleSize = 0.0016f;
            snowRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            snowRenderer.receiveShadows = false;
            _snowRenderer = snowRenderer;

            _snow.Play();
        }

        /// <summary>
        /// A billboard is a square. This gives the flake material a soft round dot to draw in it
        /// and blends it over the scene. It is done with the lit shader's own blend settings
        /// (plain material properties) rather than a keyword, so it needs no shader variant that
        /// a build might have left out. Without those properties the flakes stay square.
        /// </summary>
        private void MakeFlakesRound(Material material)
        {
            if (!material.HasProperty("_BaseMap") || !material.HasProperty("_Surface") ||
                !material.HasProperty("_SrcBlend") || !material.HasProperty("_DstBlend")) return;

            const int size = 32;
            _snowTexture = new Texture2D(size, size, TextureFormat.RGBA32, true)
            {
                name = "Snowflake",
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };

            var pixels = new Color32[size * size];
            float centre = (size - 1) * 0.5f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    // Solid to 60% of the radius, gone before the edge of the square
                    float r = Mathf.Sqrt((x - centre) * (x - centre) + (y - centre) * (y - centre)) / (size * 0.5f);
                    float t = Mathf.Clamp01((0.95f - r) / 0.35f);
                    byte alpha = (byte)Mathf.RoundToInt(255f * t * t * (3f - 2f * t));
                    pixels[y * size + x] = new Color32(255, 255, 255, alpha);
                }
            }
            _snowTexture.SetPixels32(pixels);
            _snowTexture.Apply(true, true);

            material.SetTexture("_BaseMap", _snowTexture);
            material.SetFloat("_Surface", 1f);
            material.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            material.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            if (material.HasProperty("_SrcBlendAlpha")) material.SetFloat("_SrcBlendAlpha", (float)UnityEngine.Rendering.BlendMode.One);
            if (material.HasProperty("_DstBlendAlpha")) material.SetFloat("_DstBlendAlpha", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            if (material.HasProperty("_ZWrite")) material.SetFloat("_ZWrite", 0f);
            material.SetOverrideTag("RenderType", "Transparent");
            material.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
        }

        private void UpdateSnow()
        {
            if (_snow == null || _camera == null) return;

            Vector3 position = _camera.transform.position;
            float dt = Time.deltaTime;

            // Seed the flakes ahead of the rider, along the way they are really moving
            Vector3 lead = Vector3.zero;
            if (_hasLastCameraPosition && dt > 0f)
            {
                Vector3 velocity = (position - _lastCameraPosition) / dt;
                if (velocity.sqrMagnitude < 80f * 80f)   // ignore teleports
                {
                    lead = velocity * SnowLeadSeconds;
                }
            }
            _lastCameraPosition = position;
            _hasLastCameraPosition = true;

            // High enough that the flakes fall into view on the way to the rider
            _snow.transform.position = position + lead + Vector3.up * (SnowFallSpeed * SnowLeadSeconds + SnowBoxHeight * 0.5f);

            // Under a roof it does not snow, and the flakes that came in with the rider are not drawn
            Player.IndoorZone zone = Player.IndoorZone.Current;
            bool roofed = zone != null && zone.Kind != Player.IndoorKind.OpenAir;
            if (_snowRenderer != null && _snowRenderer.enabled == roofed) _snowRenderer.enabled = !roofed;

            ParticleSystem.EmissionModule emission = _snow.emission;
            if (emission.enabled == roofed) emission.enabled = !roofed;
            emission.rateOverTime = Mathf.Lerp(_snowRate, _stormSnowRate, _appliedStorm);

            ParticleSystem.VelocityOverLifetimeModule drift = _snow.velocityOverLifetime;
            drift.x = WindX;

            if (_refillSnow)
            {
                // A new run: start with the air around the rider already full of falling snow
                _refillSnow = false;
                _snow.Simulate(SnowLifetime, true, true);
                _snow.Play();
            }
        }

        #endregion

        /// <summary>
        /// A banner for each part of the day the first time the rider gets there in a run:
        /// only the furthest point counts, so being put back over a phase and riding on through
        /// it again announces nothing. A banner waits for one already up (a section's name, a
        /// warning) to finish, and is dropped if that takes longer than PhaseBanners.MaxWaitSeconds.
        /// </summary>
        private void AnnouncePhaseChanges()
        {
            GameManager gm = GameManager.Instance;
            if (gm == null || gm.CurrentState != GameState.Playing) return;

            if (_day.Reach(gm.CurrentRun.Distance) && _announcePhases)
            {
                _banners.Queue(PhaseBanners.For(_day.Phase, _day.Day, gm.Progress.NightModeUnlocked), Time.time);
            }

            HUDController hud = HUDController.Instance;
            if (hud != null && _banners.TryTake(hud.IsAnnouncing, Time.time, out PhaseBanner banner))
            {
                hud.Announce(banner.Title, banner.Subtitle, banner.Seconds);
            }
        }
    }
}
