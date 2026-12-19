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

        /// <summary>Write pending changes to disk (call when leaving the settings screen).</summary>
        public static void Save()
        {
            PlayerPrefs.Save();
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
        }
    }
}
