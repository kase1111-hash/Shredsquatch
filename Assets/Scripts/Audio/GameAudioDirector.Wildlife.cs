using UnityEngine;
using Shredsquatch.Audio.Synth;
using Shredsquatch.Core;
using Shredsquatch.Wildlife;

namespace Shredsquatch.Audio
{
    // The animals. Every piece of wildlife news gets its call (WildlifeSounds) from where it
    // happened, rolled off like the toy sounds; the chased bear breathes from its roar until the
    // chase ends, on a voice of its own that never takes a world voice from the toys; and a bear
    // tag makes the rider cheer.
    public partial class GameAudioDirector
    {
        // Ambient calls give way first when the platform runs short of voices (NPC babble is 160)
        private const int AnimalPriority = 150;

        private readonly BearPanting _panting = new BearPanting();
        private Transform _bear;              // the chased bear, from its roar until the chase ends
        private Transform _bearMouth;         // where its voice comes from: kept on the bear
        private AudioSource _bearVoice;       // the roar, the stumble, the growl, the huff as it gets away
        private AudioSource _bearBreath;      // its breathing through the chase
        private bool _hearingWildlife;

        // A second call waiting to follow the first: the bull's bugle after its herd's snort
        private bool _extraWaiting;
        private CueSound _extra;
        private float _extraAt;
        private Vector3 _extraPosition;
        private float _extraRestUntil = float.NegativeInfinity;

        private void OnEnable()
        {
            // A duplicate director destroys itself in Awake and must not listen
            if (Instance != this) return;
            HearTown();
            if (_hearingWildlife) return;

            WildlifeEvents.Happened += HandleWildlife;
            CourseOrigin.Shifted += HandleShifted;
            _hearingWildlife = true;
        }

        private void OnDisable()
        {
            StopHearingTown();
            if (!_hearingWildlife) return;

            WildlifeEvents.Happened -= HandleWildlife;
            CourseOrigin.Shifted -= HandleShifted;
            _hearingWildlife = false;
        }

        // The world moved: the call still waiting, and the bear's last words, go with their places
        private void HandleShifted(Vector3 delta)
        {
            _extraPosition += delta;
            if (_bearMouth != null) _bearMouth.position += delta;
        }

        private void HandleWildlife(WildlifeNews news)
        {
            // Only during a run, and nothing reaches the bottom of a crevasse
            if (!IsRiding() || _falling) return;
            if (!WildlifeSounds.TryGet(news.Moment, out AnimalCall call)) return;

            float now = Time.time;
            _panting.Heard(news.Moment, now);

            if (call.OnBear)
            {
                if (news.Moment == WildlifeMoment.BearAppeared) _bear = news.Source;
                SayOnBear(call.Sound, news);
                if (BearPanting.Ends(news.Moment)) _bear = null;
            }
            else
            {
                PlayCall(call.Sound, news.Position, call.Follows ? news.Source : null);
            }

            if (call.HasExtra) MaybeQueueExtra(call, news, now);

            // Nothing else an animal does makes the rider speak
            if (call.Cheers) _mood.BearTagged(now);
        }

        /// <summary>Every frame of a run: the bull's bugle when it is due, and the chased bear's breathing.</summary>
        private void UpdateWildlife(AudioManager audio)
        {
            float now = Time.time;
            if (_extraWaiting && now >= _extraAt)
            {
                _extraWaiting = false;
                if (!_falling) PlayCall(_extra, _extraPosition, null);
            }

            // The breathing follows the bear until the chase ends or the bear is gone (it is
            // pooled: put away, not destroyed)
            if (_bear != null && !BearPanting.StillChased(_bear.gameObject.activeInHierarchy, IsBearChased()))
            {
                _bear = null;
            }
            if (_bear == null || _falling)
            {
                _panting.Stop();
                return;
            }

            if (_bearMouth != null) _bearMouth.position = _bear.position;

            float distance = _physics != null ? Vector3.Distance(_physics.transform.position, _bear.position) : float.NaN;
            if (!_panting.Update(now, distance, out float volume) || !EnsureBearMouth()) return;

            CueSound breath = WildlifeSounds.Panting;
            AudioClip huff = audio.EnsureClip(breath.Id);
            if (huff == null) return;

            _bearMouth.position = _bear.position;
            _bearBreath.pitch = Random.Range(breath.PitchLow, breath.PitchHigh);
            _bearBreath.volume = GameSettings.SfxVolume;
            _bearBreath.PlayOneShot(huff, breath.Volume * volume);
        }

        // Whether the game has a bear chase on, as the HUD's bear meter reads it: a chase that
        // ends with no news (a scripted bear put in the chased one's place) ends here too
        private static bool IsBearChased()
        {
            WildlifeDirector wildlife = WildlifeDirector.Instance;
            return wildlife != null && wildlife.Bear.Active;
        }

        /// <summary>The run is over: the bear's breathing stops (its last words still ring out).</summary>
        private void EndBearChase()
        {
            _bear = null;
            _panting.Stop();
        }

        // A new run, or the menu: no chase, no call waiting, nothing still sounding from the bear
        private void ResetWildlife()
        {
            EndBearChase();
            _extraWaiting = false;
            _extraRestUntil = float.NegativeInfinity;
            if (_bearVoice != null) _bearVoice.Stop();
            if (_bearBreath != null) _bearBreath.Stop();
        }

        // A call from the world voices, at the news, travelling with the animal if it runs
        private static void PlayCall(in CueSound sound, Vector3 position, Transform follow)
        {
            AudioManager audio = AudioManager.Instance;
            if (audio == null) return;

            float pitch = sound.Varies ? Random.Range(sound.PitchLow, sound.PitchHigh) : 1f;
            int handle = audio.PlayAt(sound.Id, position, sound.Volume, pitch, sound.Near, sound.Far, sound.Gap,
                AnimalPriority);
            if (handle >= 0 && follow != null && follow.gameObject.activeInHierarchy) audio.Follow(handle, follow);
        }

        // A call in the chased bear's own voice. A stumble cuts off whatever it was saying, as a
        // bonk on the head cuts off the Sasquatch's snarl
        private void SayOnBear(in CueSound sound, in WildlifeNews news)
        {
            AudioManager audio = AudioManager.Instance;
            if (audio == null || !EnsureBearMouth()) return;

            AudioClip clip = audio.EnsureClip(sound.Id);
            if (clip == null) return;

            _bearMouth.position = news.Position;
            if (news.Moment == WildlifeMoment.BearStumbled)
            {
                _bearVoice.Stop();
                _bearBreath.Stop();
            }

            _bearVoice.minDistance = sound.Near;
            _bearVoice.maxDistance = sound.Far;
            _bearVoice.pitch = sound.Varies ? Random.Range(sound.PitchLow, sound.PitchHigh) : 1f;
            _bearVoice.volume = GameSettings.SfxVolume;
            _bearVoice.PlayOneShot(clip, sound.Volume);
        }

        // The bear's voice and breath: two sources on one child of the director, moved onto the
        // bear while it is chased. Made at its first sound, with no clip, so making them never
        // renders anything
        private bool EnsureBearMouth()
        {
            if (_bearVoice != null && _bearBreath != null) return true;

            if (_bearMouth == null)
            {
                var mouth = new GameObject("Bear Voice");
                mouth.transform.SetParent(transform, false);
                _bearMouth = mouth.transform;
            }

            GameObject host = _bearMouth.gameObject;
            if (_bearVoice == null)
            {
                _bearVoice = host.AddComponent<AudioSource>();
                AudioManager.ConfigureWorldSource(_bearVoice, AudioManager.WorldMinDistance, AudioManager.WorldMaxDistance);
            }
            if (_bearBreath == null)
            {
                CueSound breath = WildlifeSounds.Panting;
                _bearBreath = host.AddComponent<AudioSource>();
                AudioManager.ConfigureWorldSource(_bearBreath, breath.Near, breath.Far);
            }
            return _bearVoice != null && _bearBreath != null;
        }

        // Rare: not while another waits, not again soon, not every time, and only from a bull
        private void MaybeQueueExtra(in AnimalCall call, in WildlifeNews news, float now)
        {
            if (_extraWaiting || now < _extraRestUntil) return;
            if (Random.value >= call.ExtraChance || !CanBugle(news.Source)) return;

            _extraWaiting = true;
            _extra = call.Extra;
            _extraAt = now + call.ExtraDelay;
            _extraPosition = news.Position;
            _extraRestUntil = now + call.ExtraDelay + call.ExtraRest;
        }

        // A herd's news comes from its bull when it has one: a herd of cows has nobody to bugle.
        // Anything that is not an animal's body cannot tell, so it may
        private static bool CanBugle(Transform source)
        {
            CritterBody body = source != null ? source.GetComponent<CritterBody>() : null;
            return body == null || body.Kind == CritterKind.ElkBull;
        }
    }
}
