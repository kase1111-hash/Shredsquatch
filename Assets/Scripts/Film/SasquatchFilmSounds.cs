using UnityEngine;
using Shredsquatch.Audio;
using Shredsquatch.Audio.Synth;
using Shredsquatch.Core;

namespace Shredsquatch.Film
{
    /// <summary>
    /// What the two of them sound like: the air and the snow under the boards (the loops a run has, driven
    /// from GameAudioDirector while the state is Film), hops and landings, the friend's voice in the outfit
    /// it wears, and the Sasquatch's own laugh and howl, made here and gone with the rest of it.
    /// </summary>
    internal sealed class SasquatchFilmSounds
    {
        private const float LaughEvery = 1.55f, FirstLaugh = 0.15f;
        private const float Near = 5f, Far = 60f;

        private readonly AudioSource _big, _hands;      // on it, and wherever hands meet
        private readonly AudioClip _laugh, _howl, _clap;
        private readonly SasquatchFilmAct[] _was = new SasquatchFilmAct[2];
        private float _nextLaugh, _nextGiggle;

        public SasquatchFilmSounds(Transform sasquatch, Transform parent)
        {
            _big = sasquatch.gameObject.AddComponent<AudioSource>();
            AudioManager.ConfigureWorldSource(_big, Near, Far);
            var hands = new GameObject("Hands");
            hands.transform.SetParent(parent, false);
            _hands = hands.AddComponent<AudioSource>();
            AudioManager.ConfigureWorldSource(_hands, Near, Far);
            _laugh = Clip("BigLaugh", SoundSynth.BigLaugh());
            _howl = Clip("HappyHowl", SoundSynth.HappyHowl());
            _clap = Clip("HighFive", SoundSynth.HighFive());
        }

        private static AudioClip Clip(string name, float[] samples)
        {
            AudioClip clip = AudioClip.Create(name, samples.Length, 1, SoundSynth.SampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        /// <summary>Every frame: what either of them has begun to do.</summary>
        public void Step(int who, in SasquatchFilmRider rider)
        {
            bool sasquatch = who == SasquatchFilmRiders.Sasquatch;
            bool fresh = rider.Act != _was[who];
            _was[who] = rider.Act;
            float t = (float)rider.ActTime;
            switch (rider.Act)
            {
                case SasquatchFilmAct.Howl:
                    if (!fresh) return;
                    if (sasquatch) Say(_howl, 1f);
                    else Cheer(RiderLine.BigCheer);
                    return;
                case SasquatchFilmAct.FistPump:
                case SasquatchFilmAct.Wave:
                    if (!fresh) return;
                    if (sasquatch) Say(_laugh, 1.15f);
                    else Cheer(RiderLine.SmallCheer);
                    return;
                case SasquatchFilmAct.Laugh:
                    if (sasquatch)
                    {
                        if (fresh) _nextLaugh = FirstLaugh;
                        if (t < _nextLaugh) return;
                        _nextLaugh = t + LaughEvery;
                        Say(_laugh, Random.Range(0.94f, 1.08f));
                    }
                    else
                    {
                        if (fresh) _nextGiggle = FirstLaugh;
                        if (t < _nextGiggle) return;
                        _nextGiggle = t + LaughEvery * 1.2f;
                        Cheer(RiderLine.SmallCheer);
                    }
                    return;
            }
        }

        public void Clap(Vector3 at)
        {
            _hands.transform.position = at;
            _hands.PlayOneShot(_clap, GameSettings.SfxVolume);
        }

        public void Jump(Vector3 at, bool sasquatch) => Play(SoundId.Jump, at, sasquatch ? 0.8f : 1f, 0.5f);

        public void Land(Vector3 at, bool sasquatch, float airTime)
        {
            if (airTime < 0.18f) return;
            bool hard = sasquatch && airTime > 0.9f;
            Play(hard ? SoundId.LandHard : SoundId.LandSoft, at, sasquatch ? 0.8f : 1f, Mathf.Clamp01(0.3f + 0.45f * airTime));
        }

        public void Fall(Vector3 at, bool sasquatch)
        {
            Play(SoundId.LandHard, at, sasquatch ? 0.7f : 0.95f, 0.8f);
            if (sasquatch) Play(SoundId.SasquatchDazed, at, 1.1f, 0.6f);
            else Cheer(RiderLine.Oof);
        }

        public void Throw(Vector3 at) => Play(SoundId.SnowballThrow, at, 1f, 0.7f);

        public void Burst(Vector3 at) => Play(SoundId.SnowballHit, at, 0.95f, 0.9f);

        private void Say(AudioClip clip, float pitch)
        {
            _big.Stop();
            _big.clip = clip;
            _big.pitch = pitch;
            _big.volume = GameSettings.SfxVolume * 0.85f;
            _big.Play();
        }

        private static void Play(SoundId id, Vector3 at, float pitch, float volume)
        {
            if (AudioManager.Instance != null) AudioManager.Instance.PlayAt(id, at, volume, pitch, Near, Far);
        }

        private static void Cheer(RiderLine line)
        {
            AudioManager audio = AudioManager.Instance;
            GameManager game = GameManager.Instance;
            if (audio == null || game == null || audio.IsVoicePlaying) return;
            VoiceClip clip = RiderVoices.Line(Cosmetics.Resolve(GameSettings.RiderSkin, game.Progress.BestDistance), GameSettings.RiderColor, line);
            if (!clip.IsEmpty) audio.PlayVoice(clip.Id, clip.Pitch, 0.55f);
        }

        /// <summary>The beds under it all: how fast, how hard on the edge, on what, and how far off the camera is.</summary>
        public static void Loops(AudioManager audio, in SasquatchFilmRider rider, bool grounded, bool ice, float away)
        {
            float speed = Mathf.Clamp01((float)rider.Speed / 24f), near = Mathf.Lerp(1f, 0.45f, Mathf.InverseLerp(2f, 16f, away));
            audio.SetLoop(AudioLoop.Wind, Mathf.Lerp(0.05f, 0.45f, speed), Mathf.Lerp(0.75f, 1.2f, speed));
            if (!grounded || rider.Speed < 1.0) return;
            float edge = Mathf.Clamp01(Mathf.Abs((float)rider.Lean) / 40f);
            float bite = (0.12f + 0.2f * speed + 0.35f * edge * edge + (rider.Braking ? 0.3f : 0f)) * near;
            audio.SetLoop(ice ? AudioLoop.Ice : AudioLoop.Snow, bite, 0.8f + 0.3f * speed + 0.1f * edge);
        }

        public void Cut()
        {
            if (_big != null) _big.Stop();
            _was[0] = _was[1] = SasquatchFilmAct.None;
        }

        public void Destroy()
        {
            Object.Destroy(_laugh);
            Object.Destroy(_howl);
            Object.Destroy(_clap);
        }
    }
}
