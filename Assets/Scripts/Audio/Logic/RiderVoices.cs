using Shredsquatch.Audio.Synth;
using Shredsquatch.Core;

namespace Shredsquatch.Audio
{
    /// <summary>
    /// Everything the rider can say. RiderMood decides when; RiderVoices decides how each
    /// outfit says it.
    /// </summary>
    public enum RiderLine
    {
        None,
        SmallCheer,     // a trick landed
        BigCheer,       // a big trick or a long combo landed
        Phew,           // the Sasquatch dazed right behind
        Oof,            // a wipeout
        Gasp,           // the Sasquatch's roar, or its first close approach
        Yelp,           // the Sasquatch right behind
        FallScream      // down a crevasse
    }

    /// <summary>A clip and the playback pitch to say it at. Empty (pitch 0) when there is nothing to say.</summary>
    public readonly struct VoiceClip
    {
        public readonly SoundId Id;
        public readonly float Pitch;

        public VoiceClip(SoundId id, float pitch)
        {
            Id = id;
            Pitch = pitch;
        }

        public bool IsEmpty => Pitch <= 0f;
    }

    /// <summary>
    /// How one outfit sounds. Playback pitch scales the whole voice (pitch, formants and pace
    /// together), so every outfit says the shared lines (gasp, yelp, oof...) at its own pitch
    /// from one clip; some outfits have cheers of their own.
    /// </summary>
    public sealed class RiderVoiceProfile
    {
        public readonly RiderSkinType Skin;

        /// <summary>The outfit's voice: the shared lines play at this pitch.</summary>
        public readonly float Pitch;

        public readonly VoiceClip SmallCheer;
        public readonly VoiceClip BigCheer;

        public RiderVoiceProfile(RiderSkinType skin, float pitch, VoiceClip smallCheer, VoiceClip bigCheer)
        {
            Skin = skin;
            Pitch = pitch;
            SmallCheer = smallCheer;
            BigCheer = bigCheer;
        }

        /// <summary>The clip and pitch for a line in this outfit's voice; empty for None.</summary>
        public VoiceClip Line(RiderLine line)
        {
            switch (line)
            {
                case RiderLine.SmallCheer: return SmallCheer;
                case RiderLine.BigCheer: return BigCheer;
                case RiderLine.Phew: return new VoiceClip(SoundId.Phew, Pitch);
                case RiderLine.Oof: return new VoiceClip(SoundId.Oof, Pitch);
                case RiderLine.Gasp: return new VoiceClip(SoundId.FearGasp, Pitch);
                case RiderLine.Yelp: return new VoiceClip(SoundId.FearYelp, Pitch);
                case RiderLine.FallScream: return new VoiceClip(SoundId.FallScream, Pitch);
                default: return default;
            }
        }
    }

    /// <summary>
    /// The rider's voice for each outfit: Classic neutral, the Toy Soldier gruff ("hup!",
    /// "hoo-ah!") through a toy speaker, the Spiky Merc a heroic "hyah!", the Snow Bunny squeaky,
    /// the Lost Hiker a cheerful yodel, Neon Rad a rising "whooo!", the Yule Grump a low grumble of a
    /// cheer and Scrooge a thin, sharp one. The voices are more than a semitone apart whatever the toy
    /// colour, so the shared lines tell the outfits apart too.
    /// </summary>
    public static class RiderVoices
    {
        /// <summary>Every outfit's voice, in RiderSkinType order (Profiles[(int)skin] is that outfit).</summary>
        public static readonly RiderVoiceProfile[] Profiles =
        {
            new RiderVoiceProfile(RiderSkinType.Classic, 1f,
                new VoiceClip(SoundId.CheerSmall, 1f), new VoiceClip(SoundId.CheerBig, 1f)),

            // Deep and gruff for the shared lines; its own barks are already in a soldier's register
            new RiderVoiceProfile(RiderSkinType.ToySoldier, 0.79f,
                new VoiceClip(SoundId.SoldierHup, 1f), new VoiceClip(SoundId.SoldierHooAh, 1f)),

            new RiderVoiceProfile(RiderSkinType.SpikyMerc, 0.888f,
                new VoiceClip(SoundId.HeroHyah, 1f), new VoiceClip(SoundId.CheerBig, 0.888f)),

            // A squeaky toy for the small cheer, and a high, squeaky voice for everything else
            new RiderVoiceProfile(RiderSkinType.SnowBunny, 1.3f,
                new VoiceClip(SoundId.BunnySqueak, 1f), new VoiceClip(SoundId.CheerBig, 1.3f)),

            new RiderVoiceProfile(RiderSkinType.LostHiker, 1.065f,
                new VoiceClip(SoundId.CheerSmall, 1.065f), new VoiceClip(SoundId.HikerYooHoo, 1f)),

            new RiderVoiceProfile(RiderSkinType.NeonRad, 1.21f,
                new VoiceClip(SoundId.CheerSmall, 1.21f), new VoiceClip(SoundId.NeonWhoo, 1f)),

            // He begrudges every one of them
            new RiderVoiceProfile(RiderSkinType.YuleGrump, 0.942f,
                new VoiceClip(SoundId.CheerSmall, 0.942f), new VoiceClip(SoundId.CheerBig, 0.942f)),

            // Thin and sharp
            new RiderVoiceProfile(RiderSkinType.Scrooge, 1.135f,
                new VoiceClip(SoundId.CheerSmall, 1.135f), new VoiceClip(SoundId.CheerBig, 1.135f))
        };

        // Each plastic gives its soldier a slightly different voice, like rival toy armies
        private static readonly float[] ColorPitches =
        {
            1f,     // green
            0.97f,  // tan
            1.03f,  // blue
            0.94f,  // grey
            1.06f,  // red
            0.91f   // black
        };

        /// <summary>The voice of an outfit; a value that is not an outfit gives the classic one.</summary>
        public static RiderVoiceProfile For(RiderSkinType skin)
        {
            return Profiles[(int)Cosmetics.RiderSkin(skin).Type];
        }

        /// <summary>The pitch a toy colour gives an outfit that uses it (1 for any other value).</summary>
        public static float ColorPitch(ToyColor color)
        {
            int index = (int)color;
            return index >= 0 && index < ColorPitches.Length ? ColorPitches[index] : 1f;
        }

        /// <summary>
        /// The clip and pitch for a line said by the rider in an outfit, with the toy colour's
        /// tweak for outfits that use the colour setting. Empty for None.
        /// </summary>
        public static VoiceClip Line(RiderSkinType skin, ToyColor color, RiderLine line)
        {
            VoiceClip clip = For(skin).Line(line);
            if (clip.IsEmpty || !Cosmetics.RiderSkin(skin).UsesToyColor) return clip;
            return new VoiceClip(clip.Id, clip.Pitch * ColorPitch(Cosmetics.Resolve(color)));
        }
    }
}
