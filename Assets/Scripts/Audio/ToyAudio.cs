using UnityEngine;
using Shredsquatch.Audio.Synth;
using Shredsquatch.Toys;

namespace Shredsquatch.Audio
{
    /// <summary>
    /// How the toy-box features make noise. Callers name what happened (a ToyCue, an NPC shout);
    /// this decides which synthesized sound plays and how: at the listener, at a pitch, or at a
    /// point in the world. Safe to call when there is no AudioManager (tests, early boot): it
    /// then does nothing.
    /// </summary>
    public static class ToyAudio
    {
        // NPC voices: babble carries a fair way down the slope but drops first under pressure,
        // and two lines never talk over each other
        private const float ShoutNear = 8f;
        private const float ShoutFar = 90f;
        private const int ShoutPriority = 160;
        private const float ShoutGap = 0.6f;
        private const float ShoutPitchSpread = 0.03f;

        // A shout and the speech bubble raised for it in the same frame are one NPC's line if
        // they are this close (the caller may pass the head rather than the feet)
        private const float SpeakerMatchDistance = 6f;

        private static float _lastShoutTime = float.NegativeInfinity;
        private static bool _listening;
        private static Transform _speaker;
        private static Vector3 _speakerPosition;
        private static int _speakerFrame = -1;
        private static int _shoutHandle = -1;
        private static Vector3 _shoutPosition;
        private static int _shoutFrame = -1;

        // With domain reload off in the editor, statics outlive the play session (ToyEvents
        // drops its listeners at the same point, so listening starts again too)
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            _lastShoutTime = float.NegativeInfinity;
            _listening = false;
            _speaker = null;
            _speakerFrame = -1;
            _shoutHandle = -1;
            _shoutFrame = -1;
        }

        /// <summary>A sound heard as if at the listener (the rider's own throw, a stun, the crevasse fall).</summary>
        public static void Play(ToyCue cue, float volume = 1f)
        {
            AudioManager audio = AudioManager.Instance;
            if (audio == null || !ToySounds.TryGet(cue, out CueSound sound)) return;

            if (IsCrevasseMoment(cue))
            {
                PlayCrevasseMoment(audio, cue, sound, volume);
                return;
            }

            float level = sound.Volume * Mathf.Clamp01(volume);
            if (sound.Varies) audio.PlayPitched(sound.Id, Random.Range(sound.PitchLow, sound.PitchHigh), level);
            else audio.Play(sound.Id, level);
        }

        /// <summary>A sound that comes from a place in the world (a balloon popping, a sign being hit).</summary>
        public static void PlayAt(ToyCue cue, Vector3 position, float volume = 1f)
        {
            AudioManager audio = AudioManager.Instance;
            if (audio == null || !ToySounds.TryGet(cue, out CueSound sound)) return;

            // The rider's own fall is heard from inside it, wherever the caller placed it
            if (IsCrevasseMoment(cue))
            {
                PlayCrevasseMoment(audio, cue, sound, volume);
                return;
            }

            float pitch = sound.Varies ? Random.Range(sound.PitchLow, sound.PitchHigh) : 1f;
            audio.PlayAt(sound.Id, position, sound.Volume * Mathf.Clamp01(volume), pitch, sound.Near, sound.Far, sound.Gap);
        }

        /// <summary>What a throw sounds like where it lands.</summary>
        public static ToyCue HitOf(AmmoKind ammo)
        {
            switch (ammo)
            {
                case AmmoKind.Pellet: return ToyCue.PelletHit;
                case AmmoKind.Banana: return ToyCue.BananaSplat;
                default: return ToyCue.SnowballHit;
            }
        }

        /// <summary>
        /// The voice under an NPC's speech bubble: a burst of babble from where they are.
        /// voice picks which of the NPC voices (any int; it wraps), mood how it is said.
        /// When the NPC also raises ToyEvents.Shout in the same frame, the voice rides along with it.
        /// </summary>
        public static void Shout(Vector3 position, int voice, ShoutMood mood)
        {
            AudioManager audio = AudioManager.Instance;
            if (audio == null) return;

            float now = Time.unscaledTime;
            if (now - _lastShoutTime < ShoutGap) return;

            VoiceClip line = NpcVoices.Line(voice, ToNpcMood(mood));
            float pitch = line.Pitch * Random.Range(1f - ShoutPitchSpread, 1f + ShoutPitchSpread);
            int handle = audio.PlayAt(line.Id, position, ShoutVolume(mood), pitch, ShoutNear, ShoutFar, 0f, ShoutPriority);
            if (handle < 0) return;

            _lastShoutTime = now;
            Listen();

            // The bubble may have been raised first, this frame...
            int frame = Time.frameCount;
            if (_speakerFrame == frame && _speaker != null && IsSameSpeaker(_speakerPosition, position))
            {
                audio.Follow(handle, _speaker);
                _speaker = null;
                return;
            }

            // ... or it may come after this, still this frame
            _shoutHandle = handle;
            _shoutPosition = position;
            _shoutFrame = frame;
        }

        /// <summary>Start listening for speech bubbles, so NPC voices can follow their speakers. Safe to call again.</summary>
        internal static void Listen()
        {
            if (_listening) return;

            ToyEvents.Shouted += HandleShouted;
            _listening = true;
        }

        private static void HandleShouted(ShoutInfo shout)
        {
            if (shout.Speaker == null) return;

            int frame = Time.frameCount;
            Vector3 position = shout.Speaker.position;
            if (_shoutFrame == frame && _shoutHandle >= 0 && IsSameSpeaker(position, _shoutPosition))
            {
                AudioManager audio = AudioManager.Instance;
                if (audio != null) audio.Follow(_shoutHandle, shout.Speaker);
                _shoutHandle = -1;
                return;
            }

            _speaker = shout.Speaker;
            _speakerPosition = position;
            _speakerFrame = frame;
        }

        private static bool IsSameSpeaker(Vector3 speaker, Vector3 shout)
        {
            return (speaker - shout).sqrMagnitude <= SpeakerMatchDistance * SpeakerMatchDistance;
        }

        private static bool IsCrevasseMoment(ToyCue cue)
        {
            return cue == ToyCue.CrevasseFall || cue == ToyCue.CrevasseSquash;
        }

        // The fall plays on a channel the squash then cuts dead; the director adds the scream,
        // cuts the ride's beds and sinks the music, and the squash stops the scream
        private static void PlayCrevasseMoment(AudioManager audio, ToyCue cue, CueSound sound, float volume)
        {
            GameAudioDirector director = GameAudioDirector.Instance;
            if (director != null)
            {
                if (cue == ToyCue.CrevasseFall) director.BeginCrevasseFall();
                else director.CrevasseSquashed();
            }
            audio.PlayMoment(sound.Id, sound.Volume * Mathf.Clamp01(volume));
        }

        private static NpcMood ToNpcMood(ShoutMood mood)
        {
            switch (mood)
            {
                case ShoutMood.Cheer: return NpcMood.Cheer;
                case ShoutMood.Angry: return NpcMood.Angry;
                case ShoutMood.Scared: return NpcMood.Scared;
                default: return NpcMood.Chatter;
            }
        }

        // Babble is a sustained voice, loud for its peak: it sits around the level of the
        // effects, an angry shout above them, chatter below
        private static float ShoutVolume(ShoutMood mood)
        {
            switch (mood)
            {
                case ShoutMood.Angry: return 0.8f;
                case ShoutMood.Cheer:
                case ShoutMood.Scared: return 0.75f;
                default: return 0.7f;
            }
        }
    }
}
