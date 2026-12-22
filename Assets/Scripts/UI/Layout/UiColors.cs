namespace Shredsquatch.UI.Layout
{
    /// <summary>
    /// The UI palette as 0xRRGGBBAA. Panels are dark and translucent because the world behind
    /// them is almost entirely bright snow.
    /// </summary>
    public static class UiColors
    {
        public const uint White = 0xFFFFFFFF;
        public const uint Dim = 0xC3CFDBFF;           // secondary text
        public const uint Panel = 0x0B1420B3;         // navy, 70%
        public const uint PanelStrong = 0x0B1420E6;   // navy, 90%
        public const uint ScreenDim = 0x0B142099;     // menu backdrop, 60%
        public const uint ScreenDark = 0x0B1420C7;    // game-over backdrop, 78%
        public const uint Track = 0xFFFFFF38;         // empty part of a bar
        public const uint Accent = 0xFF7A1AFF;        // park-marker orange
        public const uint Gold = 0xFFD23CFF;
        public const uint Ice = 0x6FD3FFFF;
        public const uint Safe = 0x4CD964FF;
        public const uint Warning = 0xFFCC00FF;
        public const uint Danger = 0xFF3B30FF;
        public const uint DangerPanel = 0xB3261ED9;
        public const uint DangerZone = 0xFF3B3066;
        public const uint Button = 0x1D2B3DE6;
        public const uint ButtonSelected = 0xFF7A1AFF;
        public const uint Paper = 0xF6F1E3FF;         // a till receipt
        public const uint PaperEdge = 0x1B1712FF;     // the printer's slot it comes out of
        public const uint Ink = 0x2B2620FF;           // what is printed on it
        public const uint Night = 0x0B1420FF;         // the credits' backdrop, nothing showing through
        public const uint Clear = 0x00000000;
        public const uint Glow = 0x6FD3FF40;          // ice, 25%: a soft spotlight
    }
}
