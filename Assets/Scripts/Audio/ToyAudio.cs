using UnityEngine;
using Shredsquatch.Audio.Synth;
using Shredsquatch.Toys;

namespace Shredsquatch.Audio
{
    /// <summary>
    /// How the toy-box features make noise. Callers name what happened (a ToyCue, an NPC shout);
    /// this decides which synthesized sound plays and how. Safe to call when there is no
    /// AudioManager (tests, early boot): it then does nothing.
    /// </summary>
    public static class ToyAudio
    {
        /// <summary>A sound heard as if at the listener (the rider's own throw, a stun, the crevasse fall).</summary>
        public static void Play(ToyCue cue, float volume = 1f)
        {
            AudioManager audio = AudioManager.Instance;
            if (audio == null) return;
            audio.Play(Fallback(cue), volume);
        }

        /// <summary>A sound that comes from a place in the world (a balloon popping, a sign being hit).</summary>
        public static void PlayAt(ToyCue cue, Vector3 position, float volume = 1f)
        {
            Play(cue, volume);
        }

        /// <summary>
        /// The voice under an NPC's speech bubble: a burst of babble from where they are.
        /// voice picks which of the NPC voices (any int; it wraps), mood how it is said.
        /// </summary>
        public static void Shout(Vector3 position, int voice, ShoutMood mood)
        {
        }

        // Until each cue has a sound of its own, the nearest existing one stands in
        private static SoundId Fallback(ToyCue cue)
        {
            switch (cue)
            {
                case ToyCue.SnowballThrow: return SoundId.GrabStart;
                case ToyCue.PelletShot: return SoundId.UiMove;
                case ToyCue.SnowballHit: return SoundId.LandSoft;
                case ToyCue.PelletHit: return SoundId.UiMove;
                case ToyCue.BalloonPop: return SoundId.Coin;
                case ToyCue.SnowmanTopple: return SoundId.LandHard;
                case ToyCue.SignClang: return SoundId.GrindEnd;
                case ToyCue.SignKnock: return SoundId.LandSoft;
                case ToyCue.LightsOut: return SoundId.PowerupExpire;
                case ToyCue.ScorePop: return SoundId.TrickSmall;
                case ToyCue.SasquatchDazed: return SoundId.SasquatchGrowl;
                case ToyCue.NpcWhoosh: return SoundId.NearMiss;
                case ToyCue.CrevasseCreak: return SoundId.BoulderWarning;
                case ToyCue.CrevasseFall: return SoundId.Crash;
                case ToyCue.CrevasseSquash: return SoundId.BoulderImpact;
                case ToyCue.AimIn: return SoundId.UiMove;
                case ToyCue.ViewSwitch: return SoundId.UiMove;
                default: return SoundId.UiMove;
            }
        }
    }
}
