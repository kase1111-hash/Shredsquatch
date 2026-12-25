using Shredsquatch.Audio.Synth;

namespace Shredsquatch.MiniGames
{
    /// <summary>What each piece of news sounds like: the director goes down the table and plays every row that is in the news.</summary>
    public static class MiniGameSounds
    {
        public readonly struct Row
        {
            public readonly MiniGameNews News;
            public readonly SoundId Sound;
            public readonly float Volume;

            /// <summary>MiniGameView.Force counts: a gentle one is quieter (VolumeAt).</summary>
            public readonly bool ByForce;

            public Row(MiniGameNews news, SoundId sound, float volume = 1f, bool byForce = false)
            {
                News = news;
                Sound = sound;
                Volume = volume;
                ByForce = byForce;
            }

            public float VolumeAt(float force) => ByForce ? Volume * (0.3f + 0.7f * (force < 0f ? 0f : force > 1f ? 1f : force)) : Volume;
        }

        public static readonly Row[] Table =
        {
            new Row(MiniGameNews.Throw, SoundId.DartThrow, 0.8f),
            new Row(MiniGameNews.Thud, SoundId.DartThud, 1f, true),
            new Row(MiniGameNews.Bullseye, SoundId.TrickBig, 0.8f),
            new Row(MiniGameNews.Bite, SoundId.FishBite),
            new Row(MiniGameNews.Reel, SoundId.ReelClick, 0.6f),
            new Row(MiniGameNews.Splash, SoundId.FishSplash, 1f, true),
            new Row(MiniGameNews.Snap, SoundId.LineSnap),
            new Row(MiniGameNews.Flare, SoundId.ToastFlare),
            new Row(MiniGameNews.Slide, SoundId.PuckSlide, 0.9f, true),
            new Row(MiniGameNews.Knock, SoundId.PuckKnock, 1f, true),
            new Row(MiniGameNews.TooShort, SoundId.UiBack, 0.7f),
            new Row(MiniGameNews.YourTurn, SoundId.UiMove),
            new Row(MiniGameNews.Good, SoundId.TrickSmall, 0.8f),
            new Row(MiniGameNews.Poor, SoundId.UiBack, 0.6f),
            new Row(MiniGameNews.Count, SoundId.UiMove)
        };
    }
}
