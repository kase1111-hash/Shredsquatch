using System;

namespace Shredsquatch.Art
{
    /// <summary>
    /// The gate over the ramp of a 250 m rail: two tall poles, a board between them that says "250 M"
    /// to a rider coming down, and strings of pennants out to the snow either side. Everything a rider
    /// goes under is well over their head, and none of it is solid. Engine-free.
    /// </summary>
    public static class RailGateArt
    {
        /// <summary>What the board says.</summary>
        public const string Words = "250 M";

        /// <summary>The poles stand this far either side of the line and this high over the snow (m).</summary>
        public const float PoleAcross = 2.3f, PoleHeight = 5.6f;

        /// <summary>The lowest a rider going through finds anything (m over the snow).</summary>
        public const float Headroom = 3.8f;

        private const float Buried = 0.7f, Radius = 0.11f, Cell = 0.17f, BoardHigh = 1.15f, StringReach = 2.6f;

        private static readonly ArtColor Wood = new ArtColor(0.40f, 0.27f, 0.17f);
        private static readonly ArtColor Board = new ArtColor(0.10f, 0.30f, 0.62f);
        private static readonly ArtColor White = new ArtColor(0.97f, 0.97f, 0.95f);
        private static readonly ArtColor Orange = new ArtColor(1.00f, 0.42f, 0.06f);
        private static readonly ArtColor Red = new ArtColor(0.86f, 0.12f, 0.12f);

        /// <summary>
        /// Adds the gate to a model: b's frame has its origin on the snow under the line at the gate and
        /// +Z the way the line runs. snowAt gives the snow's height in that frame at metres across, along.
        /// </summary>
        public static void Add(ModelBuilder b, Func<float, float, float> snowAt, bool light)
        {
            int sides = light ? 5 : 7;
            float left = snowAt(-PoleAcross, 0f), right = snowAt(PoleAcross, 0f);
            float top = Math.Max(left, right) + PoleHeight;
            for (int side = -1; side <= 1; side += 2)
            {
                float x = side * PoleAcross, foot = side < 0 ? left : right;
                b.Paint("RailGateWood", Wood).Texture(ArtTexture.Wood);
                b.Tube(new Vec3(x, foot - Buried, 0f), new Vec3(x, top, 0f), Radius, Radius * 0.8f, sides);
                b.Paint("RailGateOrange", Orange, Orange.Scaled(0.12f));
                b.Push().Translate(x, top + 0.12f, 0f).Ball(0.2f, light ? 0 : 1).Pop();
                b.Tube(new Vec3(x, foot + 1.1f, 0f), new Vec3(x, foot + 1.6f, 0f), Radius * 1.2f, Radius * 1.2f, sides);

                // A string of pennants from the pole's top down and out to a peg in the snow
                float out_ = side * (PoleAcross + StringReach);
                var high = new Vec3(x, top - 0.1f, 0f);
                var low = new Vec3(out_, snowAt(out_, 0f) + 0.9f, 0f);
                b.Tube(new Vec3(out_, low.Y - 1.4f, 0f), new Vec3(out_, low.Y + 0.05f, 0f), 0.05f, 0.05f, 4);
                b.Tube(high, low, 0.025f, 0.025f, 3);
                int flags = light ? 4 : 6;
                for (int i = 0; i < flags; i++)
                {
                    if ((i & 1) == 0) b.Paint("RailGateRed", Red, Red.Scaled(0.12f));
                    else b.Paint("RailGateOrange", Orange, Orange.Scaled(0.12f));
                    Pennant(b, high + (low - high) * ((i + 0.25f) / flags), high + (low - high) * ((i + 0.85f) / flags));
                }
            }

            // The board, lettered on its uphill face, on two short ropes from a bar between the poles
            float middle = top - 0.35f - BoardHigh * 0.5f;
            b.Paint("RailGateWood", Wood).Texture(ArtTexture.Wood);
            b.Tube(new Vec3(-PoleAcross - 0.3f, top - 0.2f, 0f), new Vec3(PoleAcross + 0.3f, top - 0.2f, 0f), Radius * 0.7f, Radius * 0.7f, sides);
            float width = PropArt.TextWidth(Words, Cell) + 0.5f;
            b.Paint("RailGateWhite", White);
            b.Push().Translate(0f, middle, 0f).Box(width, BoardHigh, 0.08f).Pop();
            b.Paint("RailGateBoard", Board);
            b.Push().Translate(0f, middle, 0f).Box(width - 0.14f, BoardHigh - 0.14f, 0.14f).Pop();
            b.Paint("RailGateWhite", White);
            b.Push().Translate(0f, middle, 0f);
            PropArt.BlockText(b, Words, Cell, -0.07f - PropArt.DecalLift);
            b.Pop();
        }

        private static void Pennant(ModelBuilder b, Vec3 from, Vec3 to)
        {
            Vec3 tip = (from + to) * 0.5f + new Vec3(0f, -0.62f, 0f);
            b.Triangle(from, to, tip, new Vec3(0f, 0f, 1f));
            b.Triangle(from, to, tip, new Vec3(0f, 0f, -1f));
        }
    }
}
