using Shredsquatch.Audio.Synth;

namespace Shredsquatch.Audio
{
    /// <summary>
    /// Which synth clips are heard only on the frozen lake. As the town's (TownSounds) they are not rendered in
    /// the warm-up but as the rider first comes to a lake (AudioManager.PrepareLakeClips), so a phone that never
    /// gets there never pays for them.
    /// </summary>
    public static class LakeSounds
    {
        public static bool IsLakeClip(SoundId id)
        {
            return id == SoundId.IceGroan || id == SoundId.IceCrack || id == SoundId.IceBreak || id == SoundId.WaterBob || id == SoundId.SpringSplash;
        }
    }
}
