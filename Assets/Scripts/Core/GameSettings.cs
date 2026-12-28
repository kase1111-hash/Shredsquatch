using System;
using UnityEngine;

namespace Shredsquatch.Core
{
    /// <summary>
    /// Player-adjustable options, kept in PlayerPrefs. Systems read the properties directly and
    /// listen to Changed when they need to push a value somewhere (audio volumes, rumble).
    /// </summary>
    public static class GameSettings
    {
        // The volume keys predate this class (AudioManager wrote them), so saved values carry over
        private const string MasterKey = "MasterVolume";
        private const string MusicKey = "MusicVolume";
        private const string SfxKey = "SFXVolume";
        private const string LookKey = "LookSensitivity";
        private const string HapticsKey = "Haptics";
        private const string SkinKey = "SasquatchSkin";
        private const string TrailKey = "BoardTrail";
        private const string RiderSkinKey = "RiderSkin";
        private const string RiderColorKey = "RiderColor";
        private const string CameraViewKey = "CameraView";
        private const string FrameRateLimitKey = "FrameRateLimit";
        private const string ShowFpsKey = "ShowFps";
        private const string SmoothEdgesKey = "SmoothEdges";
        private const string CalmCameraKey = "CalmCamera";
        private const string WeatherKey = "Weather";
        private const string FogKey = "FogLevel";

        public const float MinLookSensitivity = 0.2f;
        public const float MaxLookSensitivity = 3f;

        private static bool _loaded;
        private static float _masterVolume = 1f;
        private static float _musicVolume = 0.7f;
        private static float _sfxVolume = 1f;
        private static float _lookSensitivity = 1f;
        private static bool _haptics = true;
        private static SasquatchSkinType _sasquatchSkin = SasquatchSkinType.Default;
        private static BoardTrailType _boardTrail = BoardTrailType.None;
        private static RiderSkinType _riderSkin = RiderSkinType.Classic;
        private static ToyColor _riderColor = ToyColor.Green;
        private static bool _thirdPerson;
        private static bool _viewChosen;
        private static bool _defaultThirdPerson;
        private static int _frameRateLimit = FrameRateRules.Default;
        private static bool _showFps;
        private static bool _smoothEdges = true;
        private static bool _calmCamera;
        private static WeatherChoice _weather = WeatherChoice.Natural;
        private static FogChoice _fog = FogChoice.Natural;

        /// <summary>Raised after any setting changes.</summary>
        public static event Action Changed;

        public static float MasterVolume
        {
            get { EnsureLoaded(); return _masterVolume; }
            set { EnsureLoaded(); Set(ref _masterVolume, Mathf.Clamp01(value), MasterKey); }
        }

        public static float MusicVolume
        {
            get { EnsureLoaded(); return _musicVolume; }
            set { EnsureLoaded(); Set(ref _musicVolume, Mathf.Clamp01(value), MusicKey); }
        }

        public static float SfxVolume
        {
            get { EnsureLoaded(); return _sfxVolume; }
            set { EnsureLoaded(); Set(ref _sfxVolume, Mathf.Clamp01(value), SfxKey); }
        }

        /// <summary>Multiplier on the camera's mouse and stick look speed.</summary>
        public static float LookSensitivity
        {
            get { EnsureLoaded(); return _lookSensitivity; }
            set { EnsureLoaded(); Set(ref _lookSensitivity, Mathf.Clamp(value, MinLookSensitivity, MaxLookSensitivity), LookKey); }
        }

        public static bool Haptics
        {
            get { EnsureLoaded(); return _haptics; }
            set
            {
                EnsureLoaded();
                if (_haptics == value) return;
                _haptics = value;
                PlayerPrefs.SetInt(HapticsKey, value ? 1 : 0);
                Changed?.Invoke();
            }
        }

        /// <summary>
        /// The Sasquatch skin the player picked. It is the choice as saved: what is actually
        /// worn is Cosmetics.Resolve of it, which falls back while the choice is locked.
        /// </summary>
        public static SasquatchSkinType SasquatchSkin
        {
            get { EnsureLoaded(); return _sasquatchSkin; }
            set
            {
                EnsureLoaded();
                if (_sasquatchSkin == value) return;
                _sasquatchSkin = value;
                PlayerPrefs.SetInt(SkinKey, (int)value);
                Changed?.Invoke();
            }
        }

        /// <summary>The board trail the player picked (as saved; see SasquatchSkin).</summary>
        public static BoardTrailType BoardTrail
        {
            get { EnsureLoaded(); return _boardTrail; }
            set
            {
                EnsureLoaded();
                if (_boardTrail == value) return;
                _boardTrail = value;
                PlayerPrefs.SetInt(TrailKey, (int)value);
                Changed?.Invoke();
            }
        }

        /// <summary>
        /// The rider's outfit as picked (as saved; what is worn is Cosmetics.Resolve of it, which
        /// falls back to the classic outfit for a number that is no outfit).
        /// </summary>
        public static RiderSkinType RiderSkin
        {
            get { EnsureLoaded(); return _riderSkin; }
            set
            {
                EnsureLoaded();
                if (_riderSkin == value) return;
                _riderSkin = value;
                PlayerPrefs.SetInt(RiderSkinKey, (int)value);
                Changed?.Invoke();
            }
        }

        /// <summary>The toy soldier's plastic colour as picked (as saved; see RiderSkin).</summary>
        public static ToyColor RiderColor
        {
            get { EnsureLoaded(); return _riderColor; }
            set
            {
                EnsureLoaded();
                if (_riderColor == value) return;
                _riderColor = value;
                PlayerPrefs.SetInt(RiderColorKey, (int)value);
                Changed?.Invoke();
            }
        }

        /// <summary>
        /// Ride with the camera behind the rider instead of in their eyes. Toggled in a run
        /// (the view key) or on the display page; remembered for the next one. DefaultThirdPerson
        /// until the player has picked one, and picking the view that is shown already counts.
        /// </summary>
        public static bool ThirdPerson
        {
            get { EnsureLoaded(); return _viewChosen ? _thirdPerson : _defaultThirdPerson; }
            set
            {
                bool shown = ThirdPerson;
                if (_viewChosen && shown == value) return;
                _thirdPerson = value;
                _viewChosen = true;
                PlayerPrefs.SetInt(CameraViewKey, value ? 1 : 0);
                if (shown != value) Changed?.Invoke();
            }
        }

        /// <summary>
        /// The view for a player who has not picked one: behind the rider on an upright phone (GameFlowUI says so
        /// as a run starts), else through the rider's eyes. Never saved, and no choice of the player's.
        /// </summary>
        public static bool DefaultThirdPerson
        {
            get => _defaultThirdPerson;
            set
            {
                bool shown = ThirdPerson;
                _defaultThirdPerson = value;
                if (ThirdPerson != shown) Changed?.Invoke();
            }
        }

        // With domain reload off in the editor, statics outlive the play session that set them
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetDefaults()
        {
            _defaultThirdPerson = false;
        }

        /// <summary>The most frames drawn a second: 60, 120 or 240 (FrameRateRules.Limits). FrameRateLimiter keeps to it.</summary>
        public static int FrameRateLimit
        {
            get { EnsureLoaded(); return _frameRateLimit; }
            set
            {
                EnsureLoaded();
                int limit = FrameRateRules.Resolve(value);
                if (_frameRateLimit == limit) return;
                _frameRateLimit = limit;
                PlayerPrefs.SetInt(FrameRateLimitKey, limit);
                Changed?.Invoke();
            }
        }

        /// <summary>Show the frames drawn a second on the screen (FpsCounter).</summary>
        public static bool ShowFps
        {
            get { EnsureLoaded(); return _showFps; }
            set
            {
                EnsureLoaded();
                if (_showFps == value) return;
                _showFps = value;
                PlayerPrefs.SetInt(ShowFpsKey, value ? 1 : 0);
                Changed?.Invoke();
            }
        }

        /// <summary>
        /// Draw the edges of things smooth, and on a phone's web page as sharp as its screen shows them
        /// (ViewSurface, ViewSharpness). On until the player turns it off for speed.
        /// </summary>
        public static bool SmoothEdges
        {
            get { EnsureLoaded(); return _smoothEdges; }
            set
            {
                EnsureLoaded();
                if (_smoothEdges == value) return;
                _smoothEdges = value;
                PlayerPrefs.SetInt(SmoothEdgesKey, value ? 1 : 0);
                Changed?.Invoke();
            }
        }

        /// <summary>
        /// CAMERA MOTION: CALM. The picture does not shake, lean, roll or widen with the ride, and the red at its
        /// edges is weaker and steady. Off until the player asks for it.
        /// </summary>
        public static bool CalmCamera
        {
            get { EnsureLoaded(); return _calmCamera; }
            set
            {
                EnsureLoaded();
                if (_calmCamera == value) return;
                _calmCamera = value;
                PlayerPrefs.SetInt(CalmCameraKey, value ? 1 : 0);
                Changed?.Invoke();
            }
        }

        /// <summary>The weather to ride in, the mountain's own until the player picks one (WeatherRules). Storm Mode keeps its blizzard.</summary>
        public static WeatherChoice Weather
        {
            get { EnsureLoaded(); return _weather; }
            set
            {
                EnsureLoaded();
                WeatherChoice weather = WeatherChoices.Weather((int)value);
                if (_weather == weather) return;
                _weather = weather;
                PlayerPrefs.SetInt(WeatherKey, (int)weather);
                Changed?.Invoke();
            }
        }

        /// <summary>
        /// How thick the fog is at least, in every weather and every mode. Where it closes the view less is drawn, which
        /// helps a slow machine (EnvironmentController).
        /// </summary>
        public static FogChoice Fog
        {
            get { EnsureLoaded(); return _fog; }
            set
            {
                EnsureLoaded();
                FogChoice fog = WeatherChoices.Fog((int)value);
                if (_fog == fog) return;
                _fog = fog;
                PlayerPrefs.SetInt(FogKey, (int)fog);
                Changed?.Invoke();
            }
        }

        /// <summary>True once the player has ever picked a view (V, VIEW or the settings row): from then on nobody picks one for them.</summary>
        public static bool ViewChosen
        {
            get { EnsureLoaded(); return _viewChosen; }
        }

        /// <summary>Write pending changes to disk (call when leaving the settings screen).</summary>
        public static void Save()
        {
            PlayerPrefs.Save();
        }

        /// <summary>The next reader reads PlayerPrefs again. Nobody is told (Reload does that).</summary>
        internal static void Forget()
        {
            _loaded = false;
        }

        /// <summary>
        /// Read everything again from PlayerPrefs, for whoever changed it there (AccountSave, tests), and have
        /// everyone who listens look again: what is worn also hangs on the player's best distance.
        /// </summary>
        public static void Reload()
        {
            Forget();
            EnsureLoaded();
            Changed?.Invoke();
        }

        private static void Set(ref float field, float value, string key)
        {
            if (Mathf.Approximately(field, value)) return;
            field = value;
            PlayerPrefs.SetFloat(key, value);
            Changed?.Invoke();
        }

        private static void EnsureLoaded()
        {
            if (_loaded) return;
            _loaded = true;

            _masterVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(MasterKey, 1f));
            _musicVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(MusicKey, 0.7f));
            _sfxVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(SfxKey, 1f));
            _lookSensitivity = Mathf.Clamp(PlayerPrefs.GetFloat(LookKey, 1f), MinLookSensitivity, MaxLookSensitivity);
            _haptics = PlayerPrefs.GetInt(HapticsKey, 1) != 0;
            _sasquatchSkin = (SasquatchSkinType)PlayerPrefs.GetInt(SkinKey, (int)SasquatchSkinType.Default);
            _boardTrail = (BoardTrailType)PlayerPrefs.GetInt(TrailKey, (int)BoardTrailType.None);
            _riderSkin = (RiderSkinType)PlayerPrefs.GetInt(RiderSkinKey, (int)RiderSkinType.Classic);
            _riderColor = (ToyColor)PlayerPrefs.GetInt(RiderColorKey, (int)ToyColor.Green);
            _viewChosen = PlayerPrefs.HasKey(CameraViewKey);
            _thirdPerson = PlayerPrefs.GetInt(CameraViewKey, 0) != 0;
            _frameRateLimit = FrameRateRules.Resolve(PlayerPrefs.GetInt(FrameRateLimitKey, FrameRateRules.Default));
            _showFps = PlayerPrefs.GetInt(ShowFpsKey, 0) != 0;
            _smoothEdges = PlayerPrefs.GetInt(SmoothEdgesKey, 1) != 0;
            _calmCamera = PlayerPrefs.GetInt(CalmCameraKey, 0) != 0;
            _weather = WeatherChoices.Weather(PlayerPrefs.GetInt(WeatherKey, (int)WeatherChoice.Natural));
            _fog = WeatherChoices.Fog(PlayerPrefs.GetInt(FogKey, (int)FogChoice.Natural));
        }
    }
}
