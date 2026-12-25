using Shredsquatch.Art;
using Shredsquatch.Core;
using Shredsquatch.Rendering;

namespace Shredsquatch.Player
{
    /// <summary>
    /// The trail that takes the picked one's place while SecretCode is on: gold, silver and pink sparkles
    /// over a soft ribbon. It is not one of Cosmetics.Trails, so no settings row steps to it, nothing
    /// unlocks it and no save can hold it. TrailPainter draws it.
    /// </summary>
    public static class GlitterTrail
    {
        /// <summary>Its number: well past any trail the settings could ever know.</summary>
        public const BoardTrailType Type = (BoardTrailType)100;

        public const int Colours = 3;
        public const float RibbonAlpha = 0.5f;
        public const float DayRibbonAlpha = 0.72f;  // on snow in the sun it has to be thicker
        public const float RibbonBeat = 5.5f;       // metres of trail for the ribbon to go through its colours once
        public const int PerPlace = 3;              // sparkles lying about every place of the trail
        public const int LightPerPlace = 2;
        public const float ThinAfter = 0.55f;       // seconds: older places have one sparkle fewer
        public const float Aside = 0.62f;           // how far to the side they lie, share of the ribbon's width
        public const float High = 0.34f;            // and how high they float at most, metres
        public const float Size = 0.075f;           // metres, half across
        public const float Twinkle = 9f;            // radians a second
        public const int Bits = 22;                 // loose ones thrown up by the board
        public const int LightBits = 10;
        public const float BitRate = 46f;

        /// <summary>What it is, without a name: nothing ever shows one.</summary>
        public static readonly TrailDefinition Look = new TrailDefinition(Type, "", 0f, 0xFFC94A, 1f, 0.8f, 1.3f);

        // Strong enough to be seen on snow in full sun, the silver a little darker than the snow itself
        private static readonly ArtColor[] s_colours =
        {
            SoftMesh.Linear(1f, 0.70f, 0.10f),
            SoftMesh.Linear(0.58f, 0.66f, 0.82f),
            SoftMesh.Linear(1f, 0.32f, 0.66f)
        };

        /// <summary>One of its colours: gold, silver, pink and round again.</summary>
        public static ArtColor Colour(int i) => s_colours[(i % Colours + Colours) % Colours];

        /// <summary>The ribbon's colour metres along the trail: they run into each other.</summary>
        public static ArtColor Ribbon(float metres)
        {
            float at = metres / RibbonBeat * Colours;
            float whole = System.MathF.Floor(at);
            int i = (int)(whole % Colours);
            return ArtColor.Lerp(Colour(i), Colour(i + 1), TrailLooks.Smooth(at - whole));
        }
    }
}
