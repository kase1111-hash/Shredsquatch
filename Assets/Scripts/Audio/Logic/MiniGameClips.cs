using Shredsquatch.Audio.Synth;

namespace Shredsquatch.Audio
{
    /// <summary>
    /// Which synth clips are heard only in the mini games. As the town's (TownSounds) they are not rendered in the
    /// warm-up but on the way to a game (AudioManager.PrepareMiniGameClips), so whoever plays none never pays for them.
    /// </summary>
    public static class MiniGameClips
    {
        public static bool IsMiniGameClip(SoundId id)
        {
            return id >= SoundId.DartThrow && id <= SoundId.PuckKnock;
        }
    }

    /// <summary>...and which only on the ice river and under it (AudioManager.PrepareIceRiverClips).</summary>
    public static class IceRiverSounds
    {
        public static bool IsIceRiverClip(SoundId id)
        {
            return id == SoundId.IcicleCrack || id == SoundId.IcicleShatter || id == SoundId.GauntletHorn;
        }
    }
}
