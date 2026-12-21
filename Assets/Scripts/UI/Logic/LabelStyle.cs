using System;
using Shredsquatch.Core;
using Shredsquatch.UI.Layout;

namespace Shredsquatch.UI
{
    /// <summary>
    /// Colours of the words in the world and of the crosshair, as 0xRRGGBBAA or 0-1 channels.
    /// Toy-box colours: saturated, with dark outlines and darker "extruded" shadows so they read
    /// on white snow by day and on blue-black snow at night.
    /// </summary>
    public static class LabelStyle
    {
        // Points popups, one colour per kind of target
        public const uint SnowmanColor = 0xFF8A1EFF;        // carrot orange
        public const uint WarningSignColor = 0xFFD21FFF;    // sign yellow
        public const uint InfoSignColor = 0x4FC3FFFF;       // sky blue
        public const uint BalloonColor = 0xFF5FB0FF;        // party pink
        public const uint TreeColor = 0x5BE36FFF;           // fairy-light green
        public const uint SasquatchColor = 0x7FE9FFFF;      // ice
        public const uint BearColor = 0xD9A066FF;           // honey
        public const uint MogulColor = 0xB98CFFFF;          // boardroom violet
        public const uint SlalomGateColor = 0x73C7FFFF;     // gate-flag sky blue (0.45, 0.78, 1)

        /// <summary>The popup word over the points ("POP!").</summary>
        public const uint WordColor = UiColors.White;

        // Speech bubbles: a pale fill per mood, dark ink on it
        public const uint ChatterFill = 0xFFF8E8FF;
        public const uint CheerFill = 0xFFF2A8FF;
        public const uint AngryFill = 0xFFD9D2FF;
        public const uint ScaredFill = 0xDDF0FFFF;
        public const uint ChatterInk = 0x1B2430FF;
        public const uint CheerInk = 0x3A2A00FF;
        public const uint AngryInk = 0x5C1010FF;
        public const uint ScaredInk = 0x10305CFF;

        /// <summary>The soft shadow under a bubble.</summary>
        public const uint BubbleShadow = 0x0B14205C;

        /// <summary>Edges paler than this are darkened to show against the bubble's pale fill.</summary>
        public const float MaxEdgeLuminance = 0.6f;

        /// <summary>Crosshairs darker than this are lightened to show against the night.</summary>
        public const float MinReticleLuminance = 0.45f;

        public static uint KindColor(ScoreTargetKind kind)
        {
            return kind switch
            {
                ScoreTargetKind.Snowman => SnowmanColor,
                ScoreTargetKind.WarningSign => WarningSignColor,
                ScoreTargetKind.InfoSign => InfoSignColor,
                ScoreTargetKind.Balloon => BalloonColor,
                ScoreTargetKind.ChristmasTree => TreeColor,
                ScoreTargetKind.Sasquatch => SasquatchColor,
                ScoreTargetKind.Bear => BearColor,
                ScoreTargetKind.Mogul => MogulColor,
                ScoreTargetKind.SlalomGate => SlalomGateColor,
                _ => UiColors.Gold
            };
        }

        /// <summary>The darker colour under a popup's letters, so they look moulded rather than printed.</summary>
        public static uint Extrusion(uint rgba)
        {
            const float shade = 0.42f;
            uint r = (uint)(((rgba >> 24) & 0xFF) * shade);
            uint g = (uint)(((rgba >> 16) & 0xFF) * shade);
            uint b = (uint)(((rgba >> 8) & 0xFF) * shade);
            return (r << 24) | (g << 16) | (b << 8) | 0xFFu;
        }

        public static uint BubbleFill(BubbleMood mood)
        {
            return mood switch
            {
                BubbleMood.Cheer => CheerFill,
                BubbleMood.Angry => AngryFill,
                BubbleMood.Scared => ScaredFill,
                _ => ChatterFill
            };
        }

        public static uint BubbleInk(BubbleMood mood)
        {
            return mood switch
            {
                BubbleMood.Cheer => CheerInk,
                BubbleMood.Angry => AngryInk,
                BubbleMood.Scared => ScaredInk,
                _ => ChatterInk
            };
        }

        /// <summary>Perceived brightness of a colour, 0-1.</summary>
        public static float Luminance(float r, float g, float b)
        {
            return 0.2126f * r + 0.7152f * g + 0.0722f * b;
        }

        /// <summary>
        /// A bubble's edge in the speaker's colour, darkened when that colour is too pale to show
        /// against the fill (a speaker in white would otherwise get no edge at all).
        /// </summary>
        public static void Edge(float r, float g, float b, out float edgeR, out float edgeG, out float edgeB)
        {
            r = Clamp01(r);
            g = Clamp01(g);
            b = Clamp01(b);
            float luminance = Luminance(r, g, b);
            float scale = luminance > MaxEdgeLuminance ? MaxEdgeLuminance / luminance * 0.8f : 1f;
            edgeR = r * scale;
            edgeG = g * scale;
            edgeB = b * scale;
        }

        /// <summary>
        /// The crosshair in the ammunition's colour, lifted toward white when that is too dark to
        /// see at night (black plastic pellets).
        /// </summary>
        public static void Reticle(float r, float g, float b, out float outR, out float outG, out float outB)
        {
            r = Clamp01(r);
            g = Clamp01(g);
            b = Clamp01(b);
            float luminance = Luminance(r, g, b);
            float t = luminance < MinReticleLuminance ? (MinReticleLuminance - luminance) / (1f - luminance) : 0f;
            outR = r + (1f - r) * t;
            outG = g + (1f - g) * t;
            outB = b + (1f - b) * t;
        }

        private static float Clamp01(float value)
        {
            if (!(value > 0f)) return 0f;
            return Math.Min(value, 1f);
        }
    }
}
