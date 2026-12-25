using System;
using Shredsquatch.Terrain;

namespace Shredsquatch.Art
{
    /// <summary>
    /// The ice under the river as two small pictures, each its own colour and, a good deal darker, the light that comes through it
    /// (GlowOver): the vault, which old meltwater has scooped into wide shallow bowls, clear and dark in the middle and milky toward
    /// their rims, and the walls, where the water froze as it fell, in long folds from the ice down to the snow. The vault's
    /// tiles both ways; the walls' runs on along the river and is as high as a wall. The glow is part of the picture, so it needs
    /// no lamp and is the same by day and by night. Engine-free.
    /// </summary>
    public static class IceRiverTile
    {
        /// <summary>The pictures' size (dots), and the ground they cover (m): the vault's both ways, the walls' along the river.</summary>
        public const int Size = 256;
        public const float Metres = 20f, WallMetres = 24f;

        public const float Smoothness = 0.72f;

        /// <summary>How much of the picture's colours is light of its own (linear: an emission colour).</summary>
        public static readonly ArtColor GlowOver = new ArtColor(0.147f, 0.342f, 0.476f);

        private static readonly ArtColor Deep = new ArtColor(0.07f, 0.33f, 0.55f), Body = new ArtColor(0.27f, 0.62f, 0.82f), Milk = new ArtColor(0.66f, 0.89f, 0.98f), Frost = new ArtColor(0.93f, 0.98f, 1.00f);

        public const int SaltIceRiverTile = 670;

        /// <summary>
        /// Paints rows of one of the two into a picture of Size x Size dots, four bytes a dot (display values), the first row at the bottom: a whole one at
        /// once would be felt.
        /// </summary>
        public static void Paint(byte[] picture, bool wall, int fromRow, int rows)
        {
            if (wall) Wall(picture, fromRow, rows);
            else Vault(picture, fromRow, rows);
        }

        private static void Vault(byte[] picture, int fromRow, int rows)
        {
            var bowls = new[] { Middles(4, 5, 1), Middles(9, 11, 2) };
            Fill(picture, fromRow, rows, (u, v) =>
            {
                // Pushed about a little, so that no rim is ruled
                float pu = u + 0.030f * Wave(2 * v + 0.2f) + 0.014f * Wave(5 * v + 2 * u), pv = v + 0.030f * Wave(2 * u + 0.6f) + 0.014f * Wave(4 * u - 3 * v);
                Bowl(pu, pv, 4, 5, bowls[0], out float broad, out float rim, out float lit);
                Bowl(pu, pv, 9, 11, bowls[1], out float small, out float smallRim, out float smallLit);
                float cloud = 0.5f + 0.25f * Wave(u + 2 * v + 0.3f * Wave(2 * u)) + 0.25f * Wave(3 * u - v + 0.7f);

                // Milky toward the rims, and on the side of each bowl that is turned to the light
                float pale = 0.12f + 0.50f * broad * broad + 0.16f * small * small + 0.26f * lit * broad + 0.10f * smallLit * small + 0.18f * (cloud - 0.5f);
                ArtColor c = pale < 0.5f ? ArtColor.Lerp(Deep, Body, Smooth(0f, 0.5f, pale)) : ArtColor.Lerp(Body, Milk, Smooth(0.5f, 1f, pale));
                float edge = 1f - Smooth(0f, 0.10f, rim);
                c = ArtColor.Lerp(c, Milk, 0.45f * edge * (0.4f + 0.6f * cloud));
                return ArtColor.Lerp(c, Frost, Cracks(u, v) + Bubbles(u, v));
            });
        }

        // Along the river across, from the snow at its foot (the bottom) to the ice (the top)
        private static void Wall(byte[] picture, int fromRow, int rows)
        {
            Fill(picture, fromRow, rows, (u, v) =>
            {
                // Folds that hang straight, sway a little and run together, broad ones with narrow ones on them
                float sway = 0.018f * Wave(2 * v * 0.5f + 3 * u) + 0.010f * Wave(1.7f * v + 7 * u);
                float x = u + sway * (1f - v);
                float broad = 0.5f + 0.5f * Wave(5 * x + 0.35f * Wave(2 * x)), fold = 0.5f + 0.5f * Wave(17 * x + 0.8f * Wave(3 * x) + 0.12f * Wave(v)), thread = 0.5f + 0.5f * Wave(43 * x + 1.3f * Wave(5 * x));
                fold = fold * fold;
                float pale = 0.10f + 0.24f * broad + 0.30f * fold + 0.10f * thread;

                // Each layer of ice begins at a height of its own: soft steps across the folds
                float step = v * 5f + 0.8f * broad + 0.5f * Wave(4 * u) + 0.25f * Wave(11 * u + 0.3f);
                step -= MathF.Floor(step);
                pale += 0.13f * (1f - Smooth(0f, 0.35f, step)) * Smooth(0f, 0.05f, step);

                // The light comes in from over it, and there is frost and blown snow at its foot
                pale += 0.20f * Smooth(0.45f, 1f, v) - 0.10f * Smooth(0.10f, 0.35f, v) * (1f - Smooth(0.35f, 0.65f, v));
                ArtColor c = pale < 0.5f ? ArtColor.Lerp(Deep, Body, Smooth(0f, 0.5f, pale)) : ArtColor.Lerp(Body, Milk, Smooth(0.5f, 1f, pale));
                float snow = 1f - Smooth(0.03f, 0.17f, v + 0.05f * Wave(4 * u + 0.2f) + 0.03f * Wave(9 * u) - 0.03f * fold);
                return ArtColor.Lerp(c, Frost, Math.Min(1f, 0.95f * snow + 0.5f * Bubbles(u, v * 0.7f)));
            });
        }

        private static void Fill(byte[] picture, int fromRow, int rows, Func<float, float, ArtColor> at)
        {
            for (int y = Math.Max(0, fromRow); y < Math.Min(Size, fromRow + rows); y++)
            {
                for (int x = 0; x < Size; x++)
                {
                    ArtColor c = at((x + 0.5f) / Size, (y + 0.5f) / Size);
                    int dot = (y * Size + x) * 4;
                    picture[dot] = Byte(c.R);
                    picture[dot + 1] = Byte(c.G);
                    picture[dot + 2] = Byte(c.B);
                    picture[dot + 3] = 255;
                }
            }
        }

        private static byte Byte(float value) => (byte)(Math.Max(0f, Math.Min(1f, value)) * 255f + 0.5f);

        private static float Wave(float turns) => MathF.Sin(2 * MathF.PI * turns);

        // Two long cracks
        private static float Cracks(float u, float v)
        {
            float a = MathF.Abs(Wrap(u - 0.31f - 0.13f * Wave(v) - 0.02f * Wave(6 * v + 0.3f))), b = MathF.Abs(Wrap(v - 0.72f - 0.10f * Wave(u + 0.3f) - 0.015f * Wave(7 * u)));
            return 0.40f * (1f - Smooth(0.001f, 0.006f, a)) + 0.28f * (1f - Smooth(0.001f, 0.005f, b));
        }

        private static float Bubbles(float u, float v)
        {
            float most = 0f;
            for (int i = 0; i < 24; i++)
            {
                float du = Wrap(u - U(1, i, 0)), dv = Wrap(v - U(1, i, 1)), r = 0.003f + 0.006f * U(1, i, 2), away = MathF.Sqrt(du * du + dv * dv) / r;
                if (away < 1f) most = Math.Max(most, 0.30f * (1f - away * away));
            }
            return most;
        }

        private static float U(int a, int b, int c) => (float)TerrainFeatures.U01(a, b, c, SaltIceRiverTile);

        // Where the middles of so many bowls across and up lie, each in its own cell
        private static float[] Middles(int across, int up, int kind)
        {
            var at = new float[across * up * 2];
            for (int j = 0; j < up; j++)
            {
                for (int i = 0; i < across; i++)
                {
                    at[(j * across + i) * 2] = 0.15f + 0.7f * U(kind, i, j);
                    at[(j * across + i) * 2 + 1] = 0.15f + 0.7f * U(kind + 8, i, j);
                }
            }
            return at;
        }

        // How far a place is from the middle of its bowl (0 to 1), from the ridge to the next one, and how much its side there faces the light (0 to 1)
        private static void Bowl(float u, float v, int across, int up, float[] middles, out float away, out float rim, out float lit)
        {
            float x = (u - MathF.Floor(u)) * across, y = (v - MathF.Floor(v)) * up, first = 9f, second = 9f, side = 0f;
            int cx = Math.Min(across - 1, (int)x), cy = Math.Min(up - 1, (int)y);
            for (int j = -1; j <= 1; j++)
            {
                for (int i = -1; i <= 1; i++)
                {
                    int cell = ((cy + j + up) % up * across + (cx + i + across) % across) * 2;
                    float dx = x - (cx + i + middles[cell]), dy = y - (cy + j + middles[cell + 1]), d = MathF.Sqrt(dx * dx + dy * dy);
                    if (d < first)
                    {
                        second = first;
                        first = d;
                        side = d > 1e-4f ? (0.45f * dx + 0.89f * dy) / d : 0f;
                    }
                    else if (d < second) second = d;
                }
            }
            away = Math.Min(1f, first / 0.8f);
            rim = second - first;
            lit = Math.Max(0f, side);
        }

        private static float Wrap(float d) => d - MathF.Floor(d + 0.5f);

        private static float Smooth(float from, float to, float x)
        {
            float t = Math.Max(0f, Math.Min(1f, (x - from) / (to - from)));
            return t * t * (3f - 2f * t);
        }
    }
}
