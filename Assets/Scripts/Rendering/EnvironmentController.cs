using UnityEngine;
using Shredsquatch.Core;
using Shredsquatch.Player;
using Shredsquatch.Terrain;
using Shredsquatch.UI;

namespace Shredsquatch.Rendering
{
    /// <summary>
    /// Turns the mountain's day into light, fog and weather: applies SkyModel to the sun, the
    /// ambient light, the fog and the sky as the rider descends, switches on the headlamp at
    /// night, and has snow falling (Snowfall, a blizzard in Storm mode). The weather of the display page, or
    /// the mountain's own, comes on top (WeatherRules), and where it closes the view the camera draws no further
    /// than there is anything to see. The day
    /// repeats every DayCycle.DayKm; each part of it is announced once, the first time the
    /// rider gets there in a run. In a tunnel it is dimmer, in the tunnel's own colour (TunnelShade).
    /// The sky's backdrop and the headlamp follow the slope's grade.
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

        private const float DayReflections = 0.6f;      // the scene's reflections are its daytime sky
        private const float NightReflections = 0.1f;
        private const float FilmLook = 5f;              // metres: a camera looks at somebody about this far off
        private const float HeadlampReach = 10f;        // metres: the headlamp is aimed for the snow this far ahead

        private Light _headlamp;
        private SkyBackdrop _sky;
        private bool _snapSky;

        // What is currently applied; eased toward the model so restarts and mode changes don't snap
        private SkyState _applied;
        private bool _hasApplied;
        private float _appliedStorm;
        private readonly TunnelShade _tunnel = new TunnelShade();
        private readonly FestiveLamps _showLamps = new FestiveLamps();
        private PlayerController _rider;
        private bool _announcePhases;

        // The weather asked for, and what is there of it now, eased like the sky (the visibility is the sky's)
        private WeatherNow _weather;
        private float _appliedOvercast;
        private float _appliedSnow;
        private float _appliedDrift;
        private float _stormWind;
        private double _courseZ;
        private float _fullFar;         // how far the camera draws in clear weather, as the scene has it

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

        /// <summary>
        /// The closing film's own day (SasquatchFilmClock), in km as a run would have come to it; its nights are
        /// clear, and there is no storm in it. Null: the run's.
        /// </summary>
        public float? DayKm { get; set; }

        /// <summary>The light of the hour at once, behind something that hides the change.</summary>
        public void SnapSky() => _snapSky = true;

        /// <summary>
        /// Sideways wind on the snowfall, the smoke and the clouds in m/s (+X = blowing right). Storm mode sets it, and a
        /// snowstorm adds a drift of its own to it. Only for looks: what pushes the rider is StormDirector's.
        /// </summary>
        public float WindX
        {
            get => _stormWind + _appliedDrift;
            set => _stormWind = value;
        }

        /// <summary>
        /// Snow in the air of its own, besides the weather's: how far one sees at most (m), how far the sky closes over
        /// and how heavily it snows (0-1). The thicker of the two counts, and it eases in and out with the sky. It holds
        /// until it is set again: ClearHaze takes it away.
        /// </summary>
        public void SetHaze(float visibilityCap, float overcast, float snow)
        {
            HazeCap = Mathf.Max(1f, visibilityCap);
            HazeOvercast = Mathf.Clamp01(overcast);
            HazeSnow = Mathf.Clamp01(snow);
        }

        public void ClearHaze() => SetHaze(float.MaxValue, 0f, 0f);

        private float HazeCap = float.MaxValue, HazeOvercast, HazeSnow;

        /// <summary>How much of a storm the sky shows right now, 0-1.</summary>
        public float StormShare => _appliedStorm;

        /// <summary>How far the sky is closed over, by cloud, fog or a storm, 0-1.</summary>
        public float OvercastShare => Mathf.Max(_appliedStorm, _appliedOvercast);

        /// <summary>How heavily it snows on top of the flakes that always fall, 0-1.</summary>
        public float SnowShare => _appliedSnow;

        /// <summary>What the mountain's own weather is rolled from: another number each run, kept with it (KeptRun).</summary>
        public int WeatherSeed { get; set; } = NewWeatherSeed();

        // Never 0, which a kept run has that was written down before there was any weather
        private static int NewWeatherSeed() => System.Guid.NewGuid().GetHashCode() | 1;

        /// <summary>How far the light has gone over to that of the tunnel the rider is in (TunnelShadeRules), 0 (outside) to 1.</summary>
        public float TunnelDepth => _tunnel.Depth;

        /// <summary>How much the light show's lights fall on the rider, 0 (elsewhere) to 1.</summary>
        public float ShowGlowShare => _showLamps.Share;

        /// <summary>How bright the headlamp burns, 0 (off) to 1, and where it points.</summary>
        public float HeadlampShare => _headlamp != null && _headlamp.enabled ? _applied.Night : 0f;
        public Vector3 HeadlampForward => _headlamp != null ? _headlamp.transform.forward : Vector3.forward;

        /// <summary>
        /// The light on the snow ahead as it is this frame, storm and all, for snow dust and other
        /// unlit snow (linear colours). A plain bright day until the first frame.
        /// </summary>
        public SnowLight SnowLightNow { get; private set; } = new SnowLight
        {
            Lit = new Color(0.95f, 0.95f, 0.95f, 1f),
            Shade = new Color(0.4f, 0.45f, 0.55f, 1f)
        };

        /// <summary>How far the rider can see out on the mountain right now, in metres (after storm and night; a tunnel's own haze is not in it).</summary>
        public float Visibility => _hasApplied ? _applied.Visibility : SkyModel.DawnVisibility;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(this);
                return;
            }
            Instance = this;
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
            if (_camera != null) _fullFar = _camera.farClipPlane;

            BuildHeadlamp();
            if (_snowfall) Snowfall.Create(transform);
            if (_backdrop) _sky = SkyBackdrop.Create(_camera);

            if (GameManager.Instance != null)
            {
                GameManager.Instance.OnRunStarted += HandleRunStarted;
                GameManager.Instance.OnRunContinued += HandleRunContinued;
                GameManager.Instance.OnRunKept += HandleRunKept;
                GameManager.Instance.OnReturnedToMenu += HandleReturnedToMenu;
            }

            FollowTheSlope(1f);
            Apply(Target(out float storm), storm, 1f);
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;

            if (GameManager.Instance != null)
            {
                GameManager.Instance.OnRunStarted -= HandleRunStarted;
                GameManager.Instance.OnRunContinued -= HandleRunContinued;
                GameManager.Instance.OnRunKept -= HandleRunKept;
                GameManager.Instance.OnReturnedToMenu -= HandleReturnedToMenu;
            }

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

        // The time of day it is there began before the run was cut off: it is no news
        private void HandleRunContinued(KeptRun run)
        {
            if (GameManager.Instance != null) _day.Reach(GameManager.Instance.CurrentRun.Distance);
            if (run.WeatherSeed != 0) WeatherSeed = run.WeatherSeed;
        }

        private void HandleRunKept(KeptRun run) => run.WeatherSeed = WeatherSeed;

        private void HandleRunStarted()
        {
            // A new run starts at dawn of the first day; no "MIDDAY" banner for the rewind, and
            // none left waiting from the last run
            _day.Reset();
            _banners.Clear();
            _announcePhases = true;
            WeatherSeed = NewWeatherSeed();

            // Once the rider has been moved to the start: the sky starts at dawn instead of
            // swinging back to it from wherever the last run ended
            _snapSky = true;
        }

        private void HandleReturnedToMenu()
        {
            // The rider is put back at the start line under the title: the dawn sky at once, as
            // at a run start, but no phase banners
            _day.Reset();
            _banners.Clear();
            _snapSky = true;
        }

        private void LateUpdate()
        {
            SkyState target = Target(out float storm);

            // Unscaled: the sky keeps settling behind the pause and title screens
            float k = _snapSky ? 1f : 1f - Mathf.Exp(-_blendSpeed * Time.unscaledDeltaTime);
            StepTunnel(_snapSky);
            _snapSky = false;
            FollowTheSlope(k);
            Apply(target, storm, k);
            LightTheRider();

            AnnouncePhaseChanges();
        }

        // The light show's lamps on whoever is riding: the player, or in the film whoever its camera is looking at
        private void LightTheRider()
        {
            if (_camera == null) return;
            GameManager gm = GameManager.Instance;
            bool riding = DayKm.HasValue || (gm != null && gm.CurrentState != GameState.MainMenu);
            Transform view = _camera.transform;
            Vector3 at = view.position + view.forward * FilmLook;
            if (riding && !DayKm.HasValue)
            {
                if (_rider == null) _rider = FindFirstObjectByType<PlayerController>();
                if (_rider != null) at = _rider.transform.position;
            }
            _showLamps.Step(transform, at, CourseOrigin.CourseZ(at.z), riding ? _applied.Night : 0f);
        }

        // The film has a day of its own and its rider is nobody's: no tunnel there
        private void StepTunnel(bool snap)
        {
            IndoorZone over = DayKm.HasValue ? null : IndoorZone.Overhead;
            _tunnel.Step(over != null ? over.Under : UnderKind.None, over != null ? over.Shade : 0f,
                Mathf.Min(Time.unscaledDeltaTime, 0.1f), snap);
        }

        /// <summary>The sky the model asks for right now, and how stormy it is (0-1).</summary>
        private SkyState Target(out float storm)
        {
            GameManager gm = GameManager.Instance;
            storm = 0f;
            _weather = default;
            if (gm == null) return SkyModel.Evaluate(0f, false);

            // The title screen always shows the top of the mountain at dawn
            bool inMenu = gm.CurrentState == GameState.MainMenu;
            float distance = DayKm ?? (inMenu ? 0f : gm.CurrentRun.Distance);
            SkyState state = SkyModel.Evaluate(distance, gm.Progress.NightModeUnlocked || DayKm.HasValue);

            // The air is clear over the light show, headlamp or not, and nearly so along the ice river (but not in a storm)
            if (!inMenu && _camera != null)
            {
                double courseZ = CourseOrigin.CourseZ(_camera.transform.position.z);
                state.Visibility = IceRiverSight.Over(LightShowSight.Over(state.Visibility, courseZ), courseZ);
                _courseZ = courseZ;
            }

            if (!inMenu && !DayKm.HasValue) storm = Weather(gm, ref state);
            return state;
        }

        // The weather over the rider and whatever haze has been set, by the thicker of the two. Storm mode has a weather
        // of its own: there the player's fog can only be the thicker one. How much of a storm it looks like comes back
        private float Weather(GameManager gm, ref SkyState state)
        {
            if (gm.CurrentMode == GameMode.Storm)
            {
                float sight = Mathf.Min(state.Visibility, SkyModel.StormVisibility);
                _weather = new WeatherNow { Visibility = WeatherRules.Thicken(GameSettings.Fog, sight), Overcast = 1f, Storm = 1f };
            }
            else
            {
                _weather = WeatherRules.At(GameSettings.Weather, GameSettings.Fog, WeatherSeed, gm.CurrentRun.Distance * 1000.0, _courseZ, state.Visibility);
            }

            state.Visibility = Mathf.Min(_weather.Visibility, HazeCap);
            _weather.Overcast = Mathf.Max(_weather.Overcast, HazeOvercast);
            _weather.Snow = Mathf.Max(_weather.Snow, HazeSnow);
            return _weather.Storm;
        }

        // Beside the sky's own easing. k: 1 snaps
        private void EaseWeather(float k)
        {
            if (!_hasApplied) k = 1f;
            _appliedOvercast = Mathf.Lerp(_appliedOvercast, _weather.Overcast, k);
            _appliedSnow = Mathf.Lerp(_appliedSnow, _weather.Snow, k);
            _appliedDrift = Mathf.Lerp(_appliedDrift, _weather.Drift, k);
        }

        /// <summary>
        /// How far the camera draws: past where the fog hides everything there is nothing worth drawing, once the sky is closed
        /// as well. Not in a tunnel, whose dark haze is not the bright sky's behind it. The backdrop follows the far plane by itself.
        /// </summary>
        private void DrawAsFarAsOneSees(float overcast, float sight, float tunnel)
        {
            if (_camera == null || _fullFar <= 0f) return;

            // The light show's tree is steered by from far up the hill: its lights are drawn on the near side of the fog
            float least = overcast > 0f && LightShowLayout.Reaches(_courseZ, _courseZ + LightShowGlow.FarReach)
                ? LightShowGlow.FarDrawn * 1.1f : WeatherRules.LeastDrawn;
            float far = WeatherRules.DrawnTo(Mathf.Max(sight, _applied.Visibility), overcast * (1f - tunnel), _fullFar, least);
            float drawn = _camera.farClipPlane;
            if (Mathf.Abs(drawn - far) > 0.5f || far == _fullFar && drawn != far) _camera.farClipPlane = far;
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
            EaseWeather(k);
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
                _applied.DiscElevation = Mathf.Lerp(_applied.DiscElevation, target.DiscElevation, k);
                _applied.DiscShow = Mathf.Lerp(_applied.DiscShow, target.DiscShow, k);
                _applied.Moon = target.Moon;
                _applied.MoonNight = target.MoonNight;
                _appliedStorm = Mathf.Lerp(_appliedStorm, storm, k);
            }

            // A storm greys everything out and takes the edge off the sun. Fog and cloud by themselves are paler, and
            // leave more of the hour's colour
            float overcast = OvercastShare;
            Color horizon = ToColor(_applied.Horizon);
            Color ambient = ToColor(_applied.Ambient);
            Color equator = ToColor(_applied.Equator);
            Color ground = ToColor(_applied.Ground);
            float grey = horizon.grayscale * Mathf.Lerp(1.15f, 0.92f, _appliedStorm);
            horizon = Color.Lerp(horizon, new Color(grey, grey, grey * 1.03f), Mathf.Max(0.75f * _appliedStorm, 0.65f * overcast));
            ambient = Color.Lerp(ambient, ambient * 0.85f, _appliedStorm);
            equator = Color.Lerp(equator, equator * 0.85f, _appliedStorm);
            ground = Color.Lerp(ground, ground * 0.85f, _appliedStorm);

            // In a tunnel all of that is pulled down to its own light. The sky keeps the hour's: it is seen through the
            // mouths and through the holes in the ice, bright
            float depth = _tunnel.Depth;
            Color haze = horizon;
            float sight = _applied.Visibility;
            if (depth > 0f)
            {
                ref readonly TunnelLook look = ref _tunnel.Look;
                ambient = ToColor(TunnelShadeRules.Ambient(FromColor(ambient), look, depth));
                equator = ToColor(TunnelShadeRules.Ambient(FromColor(equator), look, depth));
                ground = ToColor(TunnelShadeRules.Ambient(FromColor(ground), look, depth));
                haze = ToColor(TunnelShadeRules.Haze(FromColor(horizon), look, depth));
                sight = TunnelShadeRules.Sight(sight, look, depth);
            }

            if (_sun != null)
            {
                _sun.transform.rotation = Quaternion.Euler(_applied.LightElevation, _applied.LightAzimuth, 0f);
                _sun.color = ToColor(_applied.LightColor);
                _sun.intensity = _applied.LightIntensity * Mathf.Min(Mathf.Lerp(1f, 0.55f, _appliedStorm), Mathf.Lerp(1f, 0.75f, overcast)) * TunnelShadeRules.Left(_tunnel.Look.Sun, depth);
            }

            ApplyAmbient(ambient, equator, ground);

            float facing = SkyModel.SlopeFacing(_applied.LightElevation, _applied.LightAzimuth, _appliedGrade);
            SnowLightNow = SnowLight.From(ambient, equator, _sun != null ? _sun.color : Color.black,
                _sun != null ? _sun.intensity : 0f, facing);

            if (_driveFog)
            {
                RenderSettings.fogColor = haze;
                RenderSettings.fogDensity = SkyModel.FogDensity(sight);

                // In case the scene is switched to linear fog later
                RenderSettings.fogStartDistance = sight * 0.3f;
                RenderSettings.fogEndDistance = sight * 2f;
            }

            if (_camera != null)
            {
                _camera.backgroundColor = horizon;
            }
            DrawAsFarAsOneSees(overcast, sight, depth);

            if (_sky != null)
            {
                // The sky meets the land in the fog's own colour, storm and all
                SkyColor fog = FromColor(horizon);
                _sky.Blow(Time.deltaTime, WindX);
                _sky.Show(SkyDome.Overcast(_applied, fog, overcast), 1f - overcast, _appliedGrade);
            }

            // The scene's default reflection is its daytime sky. Left at full strength the snow
            // keeps a daylight-blue sheen at grazing angles at night and in a storm
            RenderSettings.reflectionIntensity =
                Mathf.Lerp(DayReflections, NightReflections, _applied.Night) * Mathf.Lerp(1f, 0.5f, overcast)
                * TunnelShadeRules.Left(_tunnel.Look.Sheen, depth);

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

        private static SkyColor FromColor(Color c) => new SkyColor(c.r, c.g, c.b);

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
