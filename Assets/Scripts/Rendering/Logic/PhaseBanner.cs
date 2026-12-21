namespace Shredsquatch.Rendering
{
    /// <summary>One time-of-day banner: the big centre text, the line under it, and how long it stays up.</summary>
    public readonly struct PhaseBanner
    {
        public readonly string Title;
        public readonly string Subtitle;
        public readonly float Seconds;

        public PhaseBanner(string title, string subtitle, float seconds)
        {
            Title = title;
            Subtitle = subtitle;
            Seconds = seconds;
        }
    }
}
