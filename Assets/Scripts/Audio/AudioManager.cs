using System.Collections;
using UnityEngine;
using Shredsquatch.Audio.Synth;
using Shredsquatch.Core;
using Stopwatch = System.Diagnostics.Stopwatch;

namespace Shredsquatch.Audio
{
    /// <summary>The player-centred loops AudioManager mixes by volume and pitch.</summary>
    public enum AudioLoop
    {
        Wind,
        Snow,
        Grind,
        Rumble,
        Storm
    }

    /// <summary>
    /// The game's sound engine. Every clip is synthesized at runtime by Shredsquatch.Audio.Synth
    /// (the project ships no recorded audio), a little each frame so start-up never stalls on it.
    /// Plays one-shots, mixes the looping beds and crossfades the music; what to play and when is
    /// GameAudioDirector's job. Volumes follow GameSettings.
    /// </summary>
    public class AudioManager : MonoBehaviour
    {
        public static AudioManager Instance { get; private set; }

        [Header("Mix")]
        [SerializeField] private float _musicLevel = 0.55f;      // music sits under the effects
        [SerializeField] private float _musicCrossfadeTime = 1.5f;
        [SerializeField] private float _loopFadeSpeed = 6f;      // per second, toward the target volume

        [Header("Generation")]
        [Tooltip("Milliseconds per frame spent synthesizing clips during a run, until all of them exist.")]
        [SerializeField] private float _generationBudgetMs = 4f;
        [Tooltip("The same on the menus, where a few slower frames go unnoticed and the run's sounds are still to come.")]
        [SerializeField] private float _menuGenerationBudgetMs = 12f;

        private const int MusicTrackCount = 3;
        private const int LoopCount = 5;
        private const float SilentVolume = 0.001f;

        private static readonly SoundId[] LoopSounds =
        {
            SoundId.WindLoop, SoundId.SnowLoop, SoundId.GrindLoop, SoundId.RumbleLoop, SoundId.StormLoop
        };

        // The menu theme has no drums, so at the same level it sounds as loud as the riding
        // track; it should sit under it
        private static readonly float[] TrackGain = { 0.85f, 1f, 1f };

        // What to synthesize first: the menu has to click and sing before anything else matters
        private static readonly SoundId[] FirstSounds =
        {
            SoundId.UiMove, SoundId.UiSelect, SoundId.UiBack, SoundId.UiPause, SoundId.RunStart
        };

        private readonly AudioClip[] _clips = new AudioClip[SoundSynth.Count];
        private readonly AudioClip[] _musicClips = new AudioClip[MusicTrackCount];

        private AudioSource _sfx;       // gameplay one-shots
        private AudioSource _ui;        // menu one-shots
        private AudioSource _pitched;   // one-shots played at a set pitch, kept apart so they don't bend the rest
        private readonly AudioSource[] _musicSources = new AudioSource[MusicTrackCount];
        private readonly float[] _musicWeights = new float[MusicTrackCount];
        private readonly AudioSource[] _loopSources = new AudioSource[LoopCount];
        private readonly float[] _loopTargets = new float[LoopCount];
        private readonly float[] _loopVolumes = new float[LoopCount];

        private int _musicTarget = -1;  // index into MusicTrack, or -1 for silence
        private int _musicCurrent = -1; // the track actually playing: the target, once it has been synthesized
        private float _musicDuck = 1f;
        private float _musicDuckTarget = 1f;

        /// <summary>True once every clip has been synthesized.</summary>
        public bool IsFullyGenerated { get; private set; }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            DontDestroyOnLoad(gameObject);

            CreateSources();
        }

        private void Start()
        {
            GameSettings.Changed += ApplyVolumes;
            ApplyVolumes();
            StartCoroutine(GenerateClips());
        }

        private void OnDestroy()
        {
            GameSettings.Changed -= ApplyVolumes;
            if (Instance == this) Instance = null;

            for (int i = 0; i < _clips.Length; i++)
            {
                if (_clips[i] != null) Destroy(_clips[i]);
            }
            for (int i = 0; i < _musicClips.Length; i++)
            {
                if (_musicClips[i] != null) Destroy(_musicClips[i]);
            }
        }

        private void CreateSources()
        {
            _sfx = CreateSource("SFX", false);
            _ui = CreateSource("UI", false);
            _pitched = CreateSource("Pitched SFX", false);

            for (int i = 0; i < MusicTrackCount; i++)
            {
                _musicSources[i] = CreateSource("Music " + (MusicTrack)i, true);
                _musicSources[i].priority = 0;   // never the voice that gets dropped
            }

            for (int i = 0; i < LoopCount; i++)
            {
                _loopSources[i] = CreateSource("Loop " + (AudioLoop)i, true);
            }
        }

        private AudioSource CreateSource(string sourceName, bool loop)
        {
            var sourceObj = new GameObject(sourceName);
            sourceObj.transform.SetParent(transform, false);

            var source = sourceObj.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.loop = loop;
            source.spatialBlend = 0f;
            source.volume = loop ? 0f : 1f;
            return source;
        }

        #region Clip generation

        /// <summary>
        /// Synthesize every clip a few milliseconds at a time, the menu's sounds first.
        /// </summary>
        private IEnumerator GenerateClips()
        {
            var watch = new Stopwatch();
            watch.Start();

            for (int i = 0; i < FirstSounds.Length; i++)
            {
                EnsureClip(FirstSounds[i]);
                if (OverBudget(watch))
                {
                    yield return null;
                    watch.Restart();
                }
            }

            yield return GenerateMusic(MusicTrack.Menu, watch);

            // Then what a run needs but cannot make on demand: the beds and the riding track.
            // (A one-shot that is asked for early is simply rendered on the spot.)
            for (int i = 0; i < LoopSounds.Length; i++)
            {
                EnsureClip(LoopSounds[i]);
                yield return null;
                watch.Restart();
            }

            yield return GenerateMusic(MusicTrack.Ride, watch);

            for (int i = 0; i < SoundSynth.Count; i++)
            {
                var id = (SoundId)i;
                if (SoundSynth.IsLoop(id)) continue;
                EnsureClip(id);
                if (OverBudget(watch))
                {
                    yield return null;
                    watch.Restart();
                }
            }

            EnsureClip(SoundId.BreathLoop);
            yield return null;
            watch.Restart();

            yield return GenerateMusic(MusicTrack.Chase, watch);

            IsFullyGenerated = true;
        }

        private bool OverBudget(Stopwatch watch)
        {
            GameManager gm = GameManager.Instance;
            bool riding = gm != null && gm.CurrentState == GameState.Playing;
            return watch.Elapsed.TotalMilliseconds >= (riding ? _generationBudgetMs : _menuGenerationBudgetMs);
        }

        private IEnumerator GenerateMusic(MusicTrack track, Stopwatch watch)
        {
            var renderer = new MusicRenderer(track);
            while (!renderer.Step(4))
            {
                if (OverBudget(watch))
                {
                    yield return null;
                    watch.Restart();
                }
            }

            _musicClips[(int)track] = CreateClip("Music_" + track, renderer.Samples, MusicRenderer.SampleRate);
            yield return null;
            watch.Restart();
        }

        /// <summary>The clip for a sound, synthesizing it now if the background pass hasn't reached it.</summary>
        public AudioClip EnsureClip(SoundId id)
        {
            int index = (int)id;
            if (index < 0 || index >= _clips.Length) return null;

            if (_clips[index] == null)
            {
                _clips[index] = CreateClip(id.ToString(), SoundSynth.Render(id), SoundSynth.SampleRate);
            }
            return _clips[index];
        }

        private static AudioClip CreateClip(string clipName, float[] samples, int sampleRate)
        {
            if (samples == null || samples.Length == 0) return null;

            AudioClip clip = AudioClip.Create(clipName, samples.Length, 1, sampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        #endregion

        #region One-shots

        /// <summary>Play a gameplay sound at the listener.</summary>
        public void Play(SoundId id, float volume = 1f)
        {
            AudioClip clip = EnsureClip(id);
            if (clip != null && _sfx != null) _sfx.PlayOneShot(clip, Mathf.Clamp01(volume));
        }

        /// <summary>
        /// Play a sound at a pitch (0.5-2). Sounds played this way share one pitch at a time, so
        /// keep it to short stingers such as the combo and coin ladders.
        /// </summary>
        public void PlayPitched(SoundId id, float pitch, float volume = 1f)
        {
            AudioClip clip = EnsureClip(id);
            if (clip == null || _pitched == null) return;

            _pitched.pitch = Mathf.Clamp(pitch, 0.5f, 2f);
            _pitched.PlayOneShot(clip, Mathf.Clamp01(volume));
        }

        /// <summary>Play a menu sound.</summary>
        public void PlayUi(SoundId id, float volume = 1f)
        {
            AudioClip clip = EnsureClip(id);
            if (clip != null && _ui != null) _ui.PlayOneShot(clip, Mathf.Clamp01(volume));
        }

        /// <summary>
        /// Set up a source on something in the world (the Sasquatch, a boulder) to play a sound
        /// from where it is. Volume falls off linearly from minDistance to silence at maxDistance.
        /// </summary>
        public AudioSource CreateWorldSource(GameObject host, SoundId id, bool loop, float minDistance, float maxDistance)
        {
            if (host == null) return null;

            AudioSource source = host.AddComponent<AudioSource>();
            ConfigureWorldSource(source, minDistance, maxDistance);
            source.loop = loop;
            source.clip = EnsureClip(id);
            source.volume = loop ? 0f : GameSettings.SfxVolume;
            return source;
        }

        public static void ConfigureWorldSource(AudioSource source, float minDistance, float maxDistance)
        {
            if (source == null) return;

            source.playOnAwake = false;
            source.spatialBlend = 1f;
            source.dopplerLevel = 0f;
            source.rolloffMode = AudioRolloffMode.Linear;
            source.minDistance = minDistance;
            source.maxDistance = maxDistance;
        }

        #endregion

        #region Loops and music

        /// <summary>
        /// Set how loud (0-1) and at what pitch a loop should be. It fades to the target and
        /// stops itself when silent.
        /// </summary>
        public void SetLoop(AudioLoop loop, float volume, float pitch = 1f)
        {
            int index = (int)loop;
            _loopTargets[index] = Mathf.Clamp01(volume);

            AudioSource source = _loopSources[index];
            if (source != null) source.pitch = Mathf.Clamp(pitch, 0.5f, 2f);
        }

        public void SilenceLoops()
        {
            for (int i = 0; i < LoopCount; i++)
            {
                _loopTargets[i] = 0f;
            }
        }

        /// <summary>Crossfade to a music track.</summary>
        public void PlayMusic(MusicTrack track)
        {
            _musicTarget = (int)track;
        }

        /// <summary>Fade the music out.</summary>
        public void StopMusic()
        {
            _musicTarget = -1;
        }

        /// <summary>Scale the music (1 = normal), e.g. to duck it under the pause menu.</summary>
        public void SetMusicDuck(float level)
        {
            _musicDuckTarget = Mathf.Clamp01(level);
        }

        private void Update()
        {
            // Unscaled: the mix keeps moving while the game is paused
            float dt = Time.unscaledDeltaTime;
            UpdateLoops(dt);
            UpdateMusic(dt);
        }

        private void UpdateLoops(float dt)
        {
            float sfxVolume = GameSettings.SfxVolume;

            for (int i = 0; i < LoopCount; i++)
            {
                AudioSource source = _loopSources[i];
                if (source == null) continue;

                _loopVolumes[i] = Mathf.MoveTowards(_loopVolumes[i], _loopTargets[i], _loopFadeSpeed * dt);
                float volume = _loopVolumes[i];

                if (volume > SilentVolume)
                {
                    if (source.clip == null)
                    {
                        // Not synthesized yet: stay silent rather than stall a frame mid-run
                        source.clip = _clips[(int)LoopSounds[i]];
                        if (source.clip == null) continue;
                    }

                    source.volume = volume * sfxVolume;
                    if (!source.isPlaying) source.Play();
                }
                else if (source.isPlaying)
                {
                    source.Stop();
                }
            }
        }

        private void UpdateMusic(float dt)
        {
            float fadeStep = _musicCrossfadeTime > 0f ? dt / _musicCrossfadeTime : 1f;
            _musicDuck = Mathf.MoveTowards(_musicDuck, _musicDuckTarget, dt * 2f);
            float level = _musicLevel * GameSettings.MusicVolume * _musicDuck;

            // Switch only once the wanted track has been synthesized. Until then whatever is
            // playing carries on: a run started in the first seconds keeps the menu theme for a
            // moment rather than fading into silence while the riding track is still being made
            if (_musicTarget < 0)
            {
                _musicCurrent = -1;
            }
            else
            {
                AudioSource target = _musicSources[_musicTarget];
                if (target != null && target.clip == null) target.clip = _musicClips[_musicTarget];
                if (target != null && target.clip != null) _musicCurrent = _musicTarget;
            }

            for (int i = 0; i < MusicTrackCount; i++)
            {
                AudioSource source = _musicSources[i];
                if (source == null) continue;

                _musicWeights[i] = Mathf.MoveTowards(_musicWeights[i], i == _musicCurrent ? 1f : 0f, fadeStep);
                float weight = _musicWeights[i];

                if (weight > SilentVolume)
                {
                    source.volume = weight * level * TrackGain[i];
                    if (!source.isPlaying) source.Play();
                }
                else if (source.isPlaying)
                {
                    source.Stop();
                }
            }
        }

        private void ApplyVolumes()
        {
            AudioListener.volume = GameSettings.MasterVolume;

            float sfxVolume = GameSettings.SfxVolume;
            if (_sfx != null) _sfx.volume = sfxVolume;
            if (_ui != null) _ui.volume = sfxVolume;
            if (_pitched != null) _pitched.volume = sfxVolume;
        }

        #endregion
    }
}
