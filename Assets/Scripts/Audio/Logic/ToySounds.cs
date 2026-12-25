using Shredsquatch.Audio.Synth;

namespace Shredsquatch.Audio
{
    /// <summary>How a toy cue sounds: its clip, its level, its pitch spread and, placed in the world, how far it carries.</summary>
    public readonly struct CueSound
    {
        public readonly SoundId Id;
        public readonly float Volume;
        public readonly float PitchLow;
        public readonly float PitchHigh;

        /// <summary>Metres: at full volume within this distance...</summary>
        public readonly float Near;

        /// <summary>... and silent beyond this one.</summary>
        public readonly float Far;

        /// <summary>Seconds: the same cue in the world is not restarted sooner (a volley would stack into one blast).</summary>
        public readonly float Gap;

        public CueSound(SoundId id, float volume, float pitchLow, float pitchHigh, float near, float far, float gap)
        {
            Id = id;
            Volume = volume;
            PitchLow = pitchLow;
            PitchHigh = pitchHigh;
            Near = near;
            Far = far;
            Gap = gap;
        }

        /// <summary>Played at a slightly different pitch each time.</summary>
        public bool Varies => PitchHigh > PitchLow;
    }

    /// <summary>What each ToyCue plays (ToyAudio does the playing).</summary>
    public static class ToySounds
    {
        // In ToyCue order (Sounds[(int)cue] is that cue). Frequent sounds get a little pitch
        // spread so a volley never sounds like one clip on repeat. Metal carries furthest.
        private static readonly CueSound[] Sounds =
        {
            new CueSound(SoundId.SnowballThrow, 0.8f, 0.94f, 1.06f, 4f, 40f, 0.04f),
            new CueSound(SoundId.ToyGunPop, 0.75f, 0.94f, 1.08f, 4f, 50f, 0.03f),
            new CueSound(SoundId.SnowballHit, 0.9f, 0.9f, 1.1f, 6f, 70f, 0.04f),
            new CueSound(SoundId.PelletHit, 0.8f, 0.9f, 1.12f, 5f, 55f, 0.03f),
            new CueSound(SoundId.BalloonPop, 1f, 0.9f, 1.15f, 8f, 90f, 0.04f),
            new CueSound(SoundId.SnowmanTopple, 1f, 0.95f, 1.05f, 8f, 100f, 0.1f),
            new CueSound(SoundId.SignClang, 1f, 0.94f, 1.06f, 8f, 120f, 0.06f),
            new CueSound(SoundId.SignKnock, 1f, 0.93f, 1.07f, 6f, 90f, 0.06f),
            new CueSound(SoundId.LightsOut, 1f, 0.97f, 1.03f, 8f, 100f, 0.1f),
            new CueSound(SoundId.ScorePop, 0.9f, 1f, 1f, 6f, 60f, 0.04f),
            new CueSound(SoundId.SasquatchDazed, 1f, 1f, 1f, 25f, 420f, 0.5f),
            new CueSound(SoundId.NpcWhoosh, 0.9f, 0.9f, 1.1f, 4f, 60f, 0.15f),
            new CueSound(SoundId.CrevasseCreak, 0.9f, 0.95f, 1.05f, 10f, 120f, 0.5f),
            new CueSound(SoundId.CrevasseFall, 1f, 1f, 1f, 6f, 80f, 0.5f),
            new CueSound(SoundId.CrevasseSquash, 1f, 1f, 1f, 6f, 80f, 0.5f),
            new CueSound(SoundId.AimIn, 0.6f, 0.97f, 1.03f, 4f, 30f, 0.04f),
            new CueSound(SoundId.ViewSwitch, 0.6f, 1f, 1f, 4f, 30f, 0.04f),
            new CueSound(SoundId.IceGroan, 0.85f, 0.94f, 1.06f, 10f, 120f, 0.5f),
            new CueSound(SoundId.IceCrack, 0.9f, 0.86f, 1.18f, 8f, 90f, 0.05f),
            new CueSound(SoundId.IceBreak, 1f, 1f, 1f, 10f, 120f, 0.5f),
            new CueSound(SoundId.WaterBob, 0.85f, 1f, 1f, 5f, 40f, 0.3f),
            new CueSound(SoundId.SpringSplash, 0.95f, 0.88f, 1.14f, 8f, 80f, 0.08f),
            new CueSound(SoundId.BananaSplat, 0.95f, 0.9f, 1.12f, 6f, 75f, 0.04f),
            new CueSound(SoundId.PeelSlip, 0.9f, 0.94f, 1.06f, 8f, 90f, 0.1f)
        };

        /// <summary>How many cues have a sound.</summary>
        public static int Count => Sounds.Length;

        /// <summary>The sound for a cue; false for a value that is not a cue.</summary>
        public static bool TryGet(ToyCue cue, out CueSound sound)
        {
            int index = (int)cue;
            if (index < 0 || index >= Sounds.Length)
            {
                sound = default;
                return false;
            }
            sound = Sounds[index];
            return true;
        }
    }
}
