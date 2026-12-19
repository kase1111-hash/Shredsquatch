using Shredsquatch.Audio.Synth;

namespace Shredsquatch.Audio
{
    /// <summary>How an NPC says a line. The same moods as Toys.ShoutMood, which lives with engine types.</summary>
    public enum NpcMood
    {
        Chatter,
        Cheer,
        Angry,
        Scared
    }

    /// <summary>One NPC voice: the low "dude" babble or the high "valley" babble, at a playback pitch.</summary>
    public readonly struct NpcVoice
    {
        public readonly bool High;
        public readonly float Pitch;

        public NpcVoice(bool high, float pitch)
        {
            High = high;
            Pitch = pitch;
        }
    }

    /// <summary>
    /// The other riders' voices. Each NPC has a voice number; it picks one of two babble
    /// voices and a playback pitch (which moves pitch, formants and pace together, the cartoon
    /// way), and the mood picks the clip. Eight voices, then the numbers wrap round.
    /// </summary>
    public static class NpcVoices
    {
        /// <summary>Distinct voices before the numbers wrap round.</summary>
        public const int Count = 8;

        // Low and high alternate; within each family the pitches are two semitones apart
        private static readonly NpcVoice[] Voices =
        {
            new NpcVoice(false, 1.03f),
            new NpcVoice(true, 1.09f),
            new NpcVoice(false, 0.82f),     // the deepest: an old-timer
            new NpcVoice(true, 1.22f),      // the brightest
            new NpcVoice(false, 1.16f),
            new NpcVoice(true, 0.86f),
            new NpcVoice(false, 0.92f),
            new NpcVoice(true, 0.97f)
        };

        /// <summary>The voice for a voice number; any int works (it wraps, negatives too).</summary>
        public static NpcVoice Voice(int voice)
        {
            int index = voice % Count;
            if (index < 0) index += Count;
            return Voices[index];
        }

        /// <summary>The babble clip for a mood in the low or the high voice.</summary>
        public static SoundId Clip(NpcMood mood, bool high)
        {
            switch (mood)
            {
                case NpcMood.Cheer: return high ? SoundId.NpcCheerHigh : SoundId.NpcCheerLow;
                case NpcMood.Angry: return high ? SoundId.NpcAngryHigh : SoundId.NpcAngryLow;
                case NpcMood.Scared: return high ? SoundId.NpcScaredHigh : SoundId.NpcScaredLow;
                default: return high ? SoundId.NpcChatterHigh : SoundId.NpcChatterLow;
            }
        }

        /// <summary>The clip and pitch for an NPC's line.</summary>
        public static VoiceClip Line(int voice, NpcMood mood)
        {
            NpcVoice v = Voice(voice);
            return new VoiceClip(Clip(mood, v.High), v.Pitch);
        }
    }
}
