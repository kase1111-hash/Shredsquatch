using Shredsquatch.Audio.Synth;

namespace Shredsquatch.Audio
{
    /// <summary>
    /// Which synth clips most players never hear: SecretCode's. As the town's (TownSounds) they are not
    /// rendered in the warm-up, but once it is on, so nobody else pays for them.
    /// </summary>
    public static class SecretSounds
    {
        public static bool IsSecretClip(SoundId id)
        {
            return id == SoundId.SecretJingle || id == SoundId.BananaSplat || id == SoundId.PeelSlip;
        }
    }
}
