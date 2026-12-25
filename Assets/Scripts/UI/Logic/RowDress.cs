using Shredsquatch.UI.Layout;

namespace Shredsquatch.UI
{
    /// <summary>
    /// What a menu's rows and panels wear over the flat colour they are laid out in: a slab with round corners, a
    /// line round it, snow along its top and, on the row the cursor is on, hair hanging under it. It all lies on
    /// the node as placed and changes nothing of the layout. Engine-free: UiFactory builds it and UiDress keeps it
    /// at the node's size.
    /// </summary>
    public static class RowDress
    {
        public const uint RimIdle = 0x8FDCFF3D;
        public const uint RimLit = 0xFFE28FFF;
        public const uint RimPanel = 0x8FDCFF4D;
        public const uint SnowTint = 0xF1F8FFFF;
        public const uint HairTint = 0xD66615FF;

        /// <summary>Round the letters of the lit row: white on its orange is hard to read by itself.</summary>
        public const uint LitLabelEdge = 0x5A1E00E6;

        // The desktop's row of 66, which the pictures are drawn for
        private const float DrawnFor = 66f;
        private const float Least = 0.85f;
        private const float Most = 1.65f;
        private const float PanelScale = 1.2f;
        private const float HairSize = 0.85f;
        private const float LeastPanel = 80f;

        /// <summary>
        /// How large the pictures' pixels are on a node this high: a phone's rows are near twice as many units as
        /// a desktop's and its units a third of the size, so snow of one size would be lost there.
        /// </summary>
        public static float Scale(float height, bool panel)
        {
            if (panel) return PanelScale;
            float scale = height / DrawnFor;
            return !(scale > Least) ? Least : scale > Most ? Most : scale;
        }

        /// <summary>A panel that is a thing on the page and not the page's dimmed ground, a strip across it or something coloured.</summary>
        public static bool WearsIt(UiNode node)
        {
            if (node.Kind == UiKind.Button) return true;
            return node.Kind == UiKind.Panel && (node.Color == UiColors.Panel || node.Color == UiColors.PanelStrong)
                && node.AnchorMinX == node.AnchorMaxX && node.H >= LeastPanel;
        }

        /// <summary>Where the snow lies on a node of this size, from its bottom left corner.</summary>
        public static UiRect Snow(float width, float height, float scale)
        {
            float inset = 4f * scale;
            return new UiRect(inset, height - ToySprites.SnowEdge * scale, width - 2f * inset, ToySprites.StripHeight * scale);
        }

        /// <summary>...and the hair: it grows out of the foot of the row's face and hangs over its edge.</summary>
        public static UiRect Hair(float width, float height, float scale)
        {
            float inset = 5f * scale, high = ToySprites.StripHeight * scale * HairSize;
            return new UiRect(inset, 13f * scale - high, width - 2f * inset, high);
        }

        /// <summary>
        /// How long a strip is before it is drawn out to this width: its two ends and as many whole repeats as come
        /// nearest, for a repeat cut off would show as a step in the snow.
        /// </summary>
        public static float StripLength(float width, float scale, int pictureWidth)
        {
            float ends = 2f * ToySprites.StripEnd, turn = pictureWidth - ends;
            int turns = (int)((width / scale - ends) / turn + 0.5f);
            return (ends + turn * (turns < 1 ? 1 : turns)) * scale;
        }

        /// <summary>The hair's own size beside the row's.</summary>
        public static float HairScale(float scale) => scale * HairSize;
    }
}
