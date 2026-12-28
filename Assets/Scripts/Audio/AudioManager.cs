using System.Collections;
using UnityEngine;
using Shredsquatch.Audio.Synth;
using Shredsquatch.Core;
using Stopwatch = System.Diagnostics.Stopwatch;

namespace Shredsquatch.Audio
{
    /// <summary>The player-centred loops AudioManager mixes by volume and pitch. Add new ones at the end.</summary>
    public enum AudioLoop
    {
        Wind,
        Snow,
        Grind,
        Rumble,
        Storm,
        Ice,        // the board on glacier ice, crossfaded with Snow
        Stone,      // a curling stone sliding, and the broom in front of it
        Sweep,
        Belt        // a snow belt's motor under the board
    }

    /// <summary>
    /// The game's sound engine. Every clip is synthesized at runtime by Shredsquatch.Audio.Synth
    /// (the project ships no recorded audio), a little each frame so start-up never stalls on it.
    /// Plays one-shots (at the listener, at a pitch, or at a point in the world), the rider's voice,
    /// mixes the looping beds and crossfades the music; what to play and when is
    /// GameAudioDirector's (and ToyAudio's) job. Volumes follow GameSettings.
    /// </summary>
    public class AudioManager : MonoBehaviour
    {
        public static AudioManager Instance { get; private set; }

        [Header("Mix")]
        [SerializeField] private float _musicLevel = 0.55f;      // music sits under the effects
        [Tooltip("Seconds a change of music takes unless the caller says otherwise (a time-of-day change takes MusicChoice.DayFadeSeconds).")]
        [SerializeField] private float _musicCrossfadeTime = 1.5f;
        [SerializeField] private float _loopFadeSpeed = 6f;      // per second, toward the target volume

        [Header("Generation")]
        [Tooltip("Milliseconds per frame spent synthesizing clips during a run, until all of them exist (less in a frame shorter than a 60th, SynthBudget).")]
        [SerializeField] private float _generationBudgetMs = 4f;
        [Tooltip("The same on the menus, where a few slower frames go unnoticed and the run's sounds are still to come.")]
        [SerializeField] private float _menuGenerationBudgetMs = 12f;

        // One source and one clip per MusicTrack
        private static readonly int MusicTrackCount = System.Enum.GetValues(typeof(MusicTrack)).Length;
        private const int LoopCount = 9;
        private const float SilentVolume = 0.001f;

        // Sounds at a pitch take turns over a few sources, so a new pitch never bends one still sounding
        private const int PitchedVoiceCount = 4;

        // Sounds at a point in the world: at most this many at once; another cuts off the oldest
        private const int WorldVoiceCount = 8;

        /// <summary>A world sound is at full volume within this distance (m) unless told otherwise...</summary>
        public const float WorldMinDistance = 6f;

        /// <summary>... and silent beyond this one.</summary>
        public const float WorldMaxDistance = 80f;

        // The same clip restarted within this many seconds (a volley landing at once) stacks into
        // one loud, phasey blast, so the repeat is dropped
        private const float DefaultRepeatGap = 0.04f;

        // Lower is more important when the platform runs out of voices; 128 is the default
        private const int VoicePriority = 64;
        private const int MomentPriority = 32;
        public const int DefaultPriority = 128;

        // In AudioLoop order
        private static readonly SoundId[] LoopSounds =
        {
            SoundId.WindLoop, SoundId.SnowLoop, SoundId.GrindLoop, SoundId.RumbleLoop, SoundId.StormLoop, SoundId.IceLoop,
            SoundId.StoneLoop, SoundId.SweepLoop, SoundId.BeltLoop
        };

        // What to synthesize first: the menu has to click and sing before anything else matters
        private static readonly SoundId[] FirstSounds =
        {
            SoundId.UiMove, SoundId.UiSelect, SoundId.UiBack, SoundId.UiPause, SoundId.RunStart
        };

        private readonly AudioClip[] _clips = new AudioClip[SoundSynth.Count];
        private readonly AudioClip[] _musicClips = new AudioClip[MusicTrackCount];

        // One that cannot be made is passed over, not the end of the coroutine that makes the rest
        private readonly SynthGuard _clipGuard = new SynthGuard(SoundSynth.Count, Debug.LogWarning);
        private readonly SynthGuard _musicGuard = new SynthGuard(MusicTrackCount, Debug.LogWarning);

        private AudioSource _sfx;       // gameplay one-shots
        private AudioSource _ui;        // menu one-shots
        private AudioSource _voice;     // the rider's mouth: one line at a time
        private AudioSource _moment;    // one long scripted sound at a time (the crevasse fall, then the squash)
        private readonly AudioSource[] _pitched = new AudioSource[PitchedVoiceCount];
        private int _nextPitched;

        private readonly AudioSource[] _world = new AudioSource[WorldVoiceCount];
        private readonly float[] _worldStarted = new float[WorldVoiceCount];
        private readonly int[] _worldSerial = new int[WorldVoiceCount];
        private readonly Transform[] _worldFollow = new Transform[WorldVoiceCount];
        private readonly Vector3[] _worldOffset = new Vector3[WorldVoiceCount];
        private int _serial;
        private readonly float[] _lastPlayedAt = new float[SoundSynth.Count];

        private readonly AudioSource[] _musicSources = new AudioSource[MusicTrackCount];
        private readonly float[] _musicWeights = new float[MusicTrackCount];
        private readonly AudioSource[] _loopSources = new AudioSource[LoopCount];
        private readonly float[] _loopTargets = new float[LoopCount];
        private readonly float[] _loopVolumes = new float[LoopCount];

        private int _musicTarget = -1;  // index into MusicTrack, or -1 for silence
        private int _musicCurrent = -1; // the track actually playing: the target, once it has been synthesized
        private float _musicFadeTime = MusicChoice.FadeSeconds;   // seconds the change to the target takes
        private float _musicDuck = 1f;
        private float _musicDuckTarget = 1f;

        /// <summary>True once every clip that is made at the start has been synthesized (or given up on: SynthGuard).</summary>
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

            for (int i = 0; i < _lastPlayedAt.Length; i++)
            {
                _lastPlayedAt[i] = float.NegativeInfinity;
            }
            CreateSources();
            CourseOrigin.Shifted += HandleShifted;
            SecretCode.Changed += PrepareSecretClips;
        }

        // The world moved: a sound with a place in it goes with that place
        private void HandleShifted(Vector3 delta)
        {
            for (int i = 0; i < WorldVoiceCount; i++)
            {
                if (_world[i] != null) _world[i].transform.position += delta;
            }
        }

        private void Start()
        {
            GameSettings.Changed += ApplyVolumes;
            ApplyVolumes();
            ToyAudio.Listen();
            StartCoroutine(GenerateClips());
        }

        private void OnDestroy()
        {
            CourseOrigin.Shifted -= HandleShifted;
            SecretCode.Changed -= PrepareSecretClips;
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

            _voice = CreateSource("Rider Voice", false);
            _voice.priority = VoicePriority;
            _moment = CreateSource("Moment", false);
            _moment.priority = MomentPriority;

            for (int i = 0; i < PitchedVoiceCount; i++)
            {
                _pitched[i] = CreateSource("Pitched SFX " + i, false);
            }

            for (int i = 0; i < WorldVoiceCount; i++)
            {
                _world[i] = CreateSource("World SFX " + i, false);
                ConfigureWorldSource(_world[i], WorldMinDistance, WorldMaxDistance);
            }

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

            // Then what a run needs but cannot make on demand: the beds, the dawn's track (every
            // run starts at dawn) and the riding track, there from 3 km. (A one-shot that is
            // asked for early is simply rendered on the spot.)
            for (int i = 0; i < LoopSounds.Length; i++)
            {
                EnsureClip(LoopSounds[i]);
                yield return null;
                watch.Restart();
            }

            yield return GenerateMusic(MusicTrack.Morning, watch);
            yield return GenerateMusic(MusicTrack.Ride, watch);

            // Every one-shot but the town's, which wait for the rider to reach the town
            // (PrepareTownClips), so a phone that never gets there never pays for them; and the
            // frozen lake's likewise (PrepareLakeClips); nor SecretCode's (PrepareSecretClips), the mini games'
            // (PrepareMiniGameClips) or the ice river's (PrepareIceRiverClips)
            for (int i = 0; i < SoundSynth.Count; i++)
            {
                var id = (SoundId)i;
                if (SoundSynth.IsLoop(id) || TownSounds.IsTownClip(id) || LakeSounds.IsLakeClip(id) || LakeLifeSounds.IsLakeLifeClip(id) || SecretSounds.IsSecretClip(id)
                    || MiniGameClips.IsMiniGameClip(id) || IceRiverSounds.IsIceRiverClip(id)) continue;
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

            // Last the dusk's and the night's tracks, 6 and 10 km into a run at the soonest (and
            // any other track not made yet), in MusicTrack order; then once more, for one that failed.
            // Not the light show's carol: PrepareCarol
            for (int n = 0; n < SynthGuard.MostTries * MusicTrackCount; n++)
            {
                int i = n % MusicTrackCount;
                if (_musicClips[i] == null && !MusicChoice.IsMadeOnTheWay((MusicTrack)i)) yield return GenerateMusic((MusicTrack)i, watch);
            }

            IsFullyGenerated = true;
        }

        private bool OverBudget(Stopwatch watch)
        {
            GameManager gm = GameManager.Instance;
            bool riding = gm != null && gm.CurrentState == GameState.Playing;
            float budget = riding ? SynthBudget.Milliseconds(_generationBudgetMs, Time.unscaledDeltaTime) : _menuGenerationBudgetMs;
            return watch.Elapsed.TotalMilliseconds >= budget;
        }

        private IEnumerator GenerateMusic(MusicTrack track, Stopwatch watch)
        {
            MusicRenderer renderer = null;
            string clipName = "Music_" + track;
            System.Func<bool> work = () =>
            {
                renderer ??= new MusicRenderer(track);
                if (!renderer.Step(4)) return false;
                _musicClips[(int)track] = CreateClip(clipName, renderer.Samples, MusicRenderer.SampleRate);
                return true;
            };

            while (_musicGuard.Run((int)track, clipName, work, out bool finished) && !finished)
            {
                if (OverBudget(watch))
                {
                    yield return null;
                    watch.Restart();
                }
            }

            yield return null;
            watch.Restart();
        }

        /// <summary>
        /// Render the town's clips (the horns, the plows' scrape, the bells) a few milliseconds at a
        /// time, if they are not made yet: called as the rider first rides into a town. One asked
        /// for before then is simply rendered on the spot.
        /// </summary>
        public void PrepareTownClips()
        {
            if (_preparingTown || !isActiveAndEnabled) return;
            if (_clips[(int)SoundId.CarHorn] != null && _clips[(int)SoundId.PlowScrape] != null
                && _clips[(int)SoundId.TownBells] != null) return;

            _preparingTown = true;
            StartCoroutine(GenerateTownClips());
        }

        private bool _preparingTown;

        private IEnumerator GenerateTownClips()
        {
            for (int i = 0; i < SoundSynth.Count; i++)
            {
                var id = (SoundId)i;
                if (!TownSounds.IsTownClip(id) || _clips[i] != null) continue;
                EnsureClip(id);
                yield return null;
            }
            _preparingTown = false;
        }

        /// <summary>
        /// Render the light show's carol a few milliseconds at a time: called on the way down to the show. Until it is done the
        /// music that plays goes on. One that fails is tried again once, like every track.
        /// </summary>
        public void PrepareCarol()
        {
            if (_carolPrepared || !isActiveAndEnabled) return;
            _carolPrepared = true;
            StartCoroutine(GenerateCarol());
        }

        private bool _carolPrepared;

        private IEnumerator GenerateCarol()
        {
            // The rest first: two at once would take twice a frame's share
            while (!IsFullyGenerated) yield return null;

            var watch = new Stopwatch();
            watch.Start();
            for (int n = 0; n < SynthGuard.MostTries && _musicClips[(int)MusicTrack.Carol] == null; n++)
            {
                yield return GenerateMusic(MusicTrack.Carol, watch);
            }
        }

        /// <summary>The same for the frozen lake's clips (LakeSounds): ThinIceWatcher calls it as the rider comes to a lake.</summary>
        public void PrepareLakeClips()
        {
            if (_lakePrepared || !isActiveAndEnabled) return;
            _lakePrepared = true;
            StartCoroutine(GenerateLakeClips());
        }

        private bool _lakePrepared;

        private IEnumerator GenerateLakeClips()
        {
            for (int i = 0; i < SoundSynth.Count; i++)
            {
                var id = (SoundId)i;
                if (!LakeSounds.IsLakeClip(id) || _clips[i] != null) continue;
                EnsureClip(id);
                yield return null;
            }
        }

        /// <summary>
        /// Render the skaters' and the hockey game's clips, one a frame, if they are not made yet: called as the
        /// rider first comes near them. One asked for before then is simply rendered on the spot.
        /// </summary>
        public void PrepareLakeLifeClips()
        {
            if (_preparedLakeLife || !isActiveAndEnabled) return;
            _preparedLakeLife = true;
            StartCoroutine(GenerateLakeLifeClips());
        }

        private bool _preparedLakeLife;

        private IEnumerator GenerateLakeLifeClips()
        {
            for (int i = 0; i < SoundSynth.Count; i++)
            {
                if (!LakeLifeSounds.IsLakeLifeClip((SoundId)i)) continue;
                EnsureClip((SoundId)i);
                yield return null;
            }
        }

        /// <summary>
        /// Render the mini games' clips, one a frame, if they are not made yet: called on the way to the first of them,
        /// or as its card comes up. One asked for before then is simply rendered on the spot.
        /// </summary>
        public void PrepareMiniGameClips()
        {
            if (_preparedMiniGames || !isActiveAndEnabled) return;
            _preparedMiniGames = true;
            StartCoroutine(GenerateClips(MiniGameClips.IsMiniGameClip));
        }

        private bool _preparedMiniGames;

        /// <summary>The same for the ice river's (its icicles and the snow gauntlet's horn), as the rider comes to it.</summary>
        public void PrepareIceRiverClips()
        {
            if (_preparedIceRiver || !isActiveAndEnabled) return;
            _preparedIceRiver = true;
            StartCoroutine(GenerateClips(IceRiverSounds.IsIceRiverClip));
        }

        private bool _preparedIceRiver;

        private IEnumerator GenerateClips(System.Func<SoundId, bool> wanted)
        {
            for (int i = 0; i < SoundSynth.Count; i++)
            {
                if (!wanted((SoundId)i) || _clips[i] != null) continue;
                EnsureClip((SoundId)i);
                yield return null;
            }
        }

        /// <summary>The sleighs' clips, made one a frame as the first of them comes out far ahead of the rider.</summary>
        public void PrepareSleighClips()
        {
            if (_preparedSleighs || !isActiveAndEnabled) return;
            _preparedSleighs = true;
            StartCoroutine(GenerateSleighClips());
        }

        private bool _preparedSleighs;

        private IEnumerator GenerateSleighClips()
        {
            EnsureClip(SoundId.SleighBells);
            yield return null;
            EnsureClip(SoundId.ElkSnort);
            yield return null;
            EnsureClip(SoundId.DogBark);
        }

        // SecretCode has come on: its clips, one a frame. The jingle is asked for at once and made on the spot
        private void PrepareSecretClips()
        {
            if (_preparedSecrets || !SecretCode.On || !isActiveAndEnabled) return;
            _preparedSecrets = true;
            StartCoroutine(GenerateSecretClips());
        }

        private bool _preparedSecrets;

        private IEnumerator GenerateSecretClips()
        {
            for (int i = 0; i < SoundSynth.Count; i++)
            {
                if (!SecretSounds.IsSecretClip((SoundId)i)) continue;
                yield return null;
                EnsureClip((SoundId)i);
            }
        }

        /// <summary>The clip for a sound, synthesizing it now if the background pass hasn't reached it. Null if it cannot be made.</summary>
        public AudioClip EnsureClip(SoundId id)
        {
            int index = (int)id;
            if (index < 0 || index >= _clips.Length) return null;

            if (_clips[index] == null && _clipGuard.Allows(index)) MakeClip(id);
            return _clips[index];
        }

        // Apart from EnsureClip, whose every call would otherwise pay for the closure
        private void MakeClip(SoundId id)
        {
            _clipGuard.Run((int)id, id.ToString(), () =>
            {
                _clips[(int)id] = CreateClip(id.ToString(), SoundSynth.Render(id), SoundSynth.SampleRate);
                return true;
            }, out _);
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
        /// Play a short sound at the listener at a pitch (0.5-2): the coin, combo and score
        /// ladders, a shot with a little variety. Each takes the next of a few sources in turn, so
        /// one pitch never bends another sound; a fifth overlapping sound cuts off the oldest.
        /// </summary>
        public void PlayPitched(SoundId id, float pitch, float volume = 1f)
        {
            AudioClip clip = EnsureClip(id);
            if (clip == null) return;

            AudioSource source = _pitched[_nextPitched];
            _nextPitched = (_nextPitched + 1) % PitchedVoiceCount;
            if (source == null) return;

            source.Stop();
            source.clip = clip;
            source.pitch = Mathf.Clamp(pitch, 0.5f, 2f);
            source.volume = GameSettings.SfxVolume * Mathf.Clamp01(volume);
            source.Play();
        }

        /// <summary>
        /// Say a rider line. One mouth: it cuts off the line before. Played at the outfit's pitch
        /// (0.5-2) on its own source, so it bends nothing else. Returns how many seconds it will be
        /// heard for (0 when it could not play).
        /// </summary>
        public float PlayVoice(SoundId id, float pitch = 1f, float volume = 1f)
        {
            AudioClip clip = EnsureClip(id);
            if (clip == null || _voice == null) return 0f;

            pitch = Mathf.Clamp(pitch, 0.5f, 2f);
            _voice.Stop();
            _voice.clip = clip;
            _voice.pitch = pitch;
            _voice.volume = GameSettings.SfxVolume * Mathf.Clamp01(volume);
            _voice.Play();
            return clip.length / pitch;
        }

        /// <summary>True while the rider is saying something.</summary>
        public bool IsVoicePlaying => _voice != null && _voice.isPlaying;

        /// <summary>Stop the rider mid-line (a new run, the menu, the bottom of a crevasse).</summary>
        public void StopVoice()
        {
            if (_voice != null && _voice.isPlaying) _voice.Stop();
        }

        /// <summary>
        /// A long scripted sound at the listener that the next one replaces: the crevasse fall,
        /// cut dead by the squash at the bottom.
        /// </summary>
        public void PlayMoment(SoundId id, float volume = 1f)
        {
            AudioClip clip = EnsureClip(id);
            if (clip == null || _moment == null) return;

            _moment.Stop();
            _moment.clip = clip;
            _moment.volume = GameSettings.SfxVolume * Mathf.Clamp01(volume);
            _moment.Play();
        }

        public void StopMoment()
        {
            if (_moment != null && _moment.isPlaying) _moment.Stop();
        }

        /// <summary>
        /// A one-off at a point in the world (a balloon popping, a sign being hit, an NPC calling
        /// out): panned, at full volume within minDistance and fading linearly to silence at
        /// maxDistance. The same sound is not restarted within minInterval seconds. Returns a
        /// handle for Follow, or -1 when nothing played.
        /// </summary>
        public int PlayAt(SoundId id, Vector3 position, float volume = 1f, float pitch = 1f,
            float minDistance = WorldMinDistance, float maxDistance = WorldMaxDistance,
            float minInterval = DefaultRepeatGap, int priority = DefaultPriority)
        {
            int index = (int)id;
            if (index < 0 || index >= _lastPlayedAt.Length) return -1;

            float now = Time.unscaledTime;
            if (now - _lastPlayedAt[index] < minInterval) return -1;

            AudioClip clip = EnsureClip(id);
            int slot = TakeWorldVoice();
            if (clip == null || slot < 0) return -1;

            _lastPlayedAt[index] = now;
            AudioSource source = _world[slot];
            source.Stop();
            source.transform.position = position;
            source.clip = clip;
            source.pitch = Mathf.Clamp(pitch, 0.5f, 2f);
            source.volume = GameSettings.SfxVolume * Mathf.Clamp01(volume);
            minDistance = Mathf.Max(0.1f, minDistance);
            source.maxDistance = Mathf.Max(minDistance + 1f, maxDistance);
            source.minDistance = minDistance;
            source.priority = Mathf.Clamp(priority, 0, 256);
            source.Play();

            // Kept positive and small enough that serial * count + slot never overflows
            _serial = (_serial + 1) & 0x0FFFFFFF;
            _worldSerial[slot] = _serial;
            _worldStarted[slot] = now;
            _worldFollow[slot] = null;
            return _serial * WorldVoiceCount + slot;
        }

        /// <summary>
        /// Keep a sound started by PlayAt with something that moves (an NPC calling out as it
        /// rides past) until the sound ends or the thing is gone. Does nothing once the sound has
        /// ended or its source has gone to another sound.
        /// </summary>
        public void Follow(int handle, Transform target)
        {
            if (handle < 0 || target == null) return;

            int slot = handle % WorldVoiceCount;
            AudioSource source = _world[slot];
            if (_worldSerial[slot] != handle / WorldVoiceCount || source == null || !source.isPlaying) return;

            _worldFollow[slot] = target;
            _worldOffset[slot] = source.transform.position - target.position;
        }

        // A free world source, else the one that started longest ago
        private int TakeWorldVoice()
        {
            int oldest = -1;
            float oldestStart = float.MaxValue;
            for (int i = 0; i < WorldVoiceCount; i++)
            {
                AudioSource source = _world[i];
                if (source == null) continue;
                if (!source.isPlaying) return i;

                if (_worldStarted[i] < oldestStart)
                {
                    oldestStart = _worldStarted[i];
                    oldest = i;
                }
            }
            return oldest;
        }

        private void UpdateWorldVoices()
        {
            for (int i = 0; i < WorldVoiceCount; i++)
            {
                Transform target = _worldFollow[i];
                if (target == null)
                {
                    // Also lets go of one that has been destroyed
                    _worldFollow[i] = null;
                    continue;
                }

                AudioSource source = _world[i];
                if (source == null || !source.isPlaying || !target.gameObject.activeInHierarchy)
                {
                    _worldFollow[i] = null;
                    continue;
                }
                source.transform.position = target.position + _worldOffset[i];
            }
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

        /// <summary>Which side a loop is heard from, -1 (left) to 1 (right). It stays there until it is set again.</summary>
        public void SetLoopPan(AudioLoop loop, float pan)
        {
            AudioSource source = _loopSources[(int)loop];
            if (source != null) source.panStereo = Mathf.Clamp(pan, -1f, 1f);
        }

        public void SilenceLoops()
        {
            for (int i = 0; i < LoopCount; i++)
            {
                _loopTargets[i] = 0f;
            }
        }

        /// <summary>Crossfade to a music track at the usual pace (_musicCrossfadeTime, 1.5 s).</summary>
        public void PlayMusic(MusicTrack track)
        {
            PlayMusic(track, _musicCrossfadeTime);
        }

        /// <summary>
        /// Crossfade to a music track over fadeSeconds (0 cuts straight to it). Asking for the
        /// track already asked for changes nothing, not even the pace of a fade under way, so it
        /// can be called every frame. Until the track has been synthesized whatever is playing
        /// carries on.
        /// </summary>
        public void PlayMusic(MusicTrack track, float fadeSeconds)
        {
            int index = (int)track;
            if (index < 0 || index >= MusicTrackCount || index == _musicTarget) return;

            _musicTarget = index;
            _musicFadeTime = Mathf.Max(0f, fadeSeconds);
        }

        /// <summary>Fade the music out at the usual pace.</summary>
        public void StopMusic()
        {
            if (_musicTarget < 0) return;

            _musicTarget = -1;
            _musicFadeTime = _musicCrossfadeTime;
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
            UpdateWorldVoices();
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
                else
                {
                    // Silent means 0, so a source started again later never begins at a stale level
                    source.volume = 0f;
                    if (source.isPlaying) source.Stop();
                }
            }
        }

        private void UpdateMusic(float dt)
        {
            float fadeStep = _musicFadeTime > 0f ? dt / _musicFadeTime : 1f;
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
                    source.volume = weight * level * MusicChoice.Gain((MusicTrack)i);
                    if (!source.isPlaying) source.Play();
                }
                else
                {
                    source.volume = 0f;
                    if (source.isPlaying) source.Stop();
                }
            }
        }

        private void ApplyVolumes()
        {
            AudioListener.volume = GameSettings.MasterVolume;

            // The other sources take the volume with each sound they start
            float sfxVolume = GameSettings.SfxVolume;
            if (_sfx != null) _sfx.volume = sfxVolume;
            if (_ui != null) _ui.volume = sfxVolume;
        }

        #endregion
    }
}
