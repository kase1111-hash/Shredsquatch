using System;
using System.Collections.Generic;
using Shredsquatch.Terrain;

namespace Shredsquatch.Art
{
    /// <summary>The grey dot in the tunnels through the glacier's snow, and the name it lights (SnowTunnelDot): glowing letters that hang across the way, one line over the other. No engine.</summary>
    public static class SnowTunnelNameArt
    {
        /// <summary>The letters' width and height (m), how thick they are, and how high over the snow the two lines stand: over a rider's head, under the vault.</summary>
        public const float Wide = 0.62f, Tall = 1.02f, Thick = 0.095f, LowerAt = 3.05f, UpperAt = 4.5f;

        public static ArtModel Dot()
        {
            var b = new ModelBuilder("SnowTunnelDot");
            var grey = new ArtColor(0.5f, 0.5f, 0.5f);
            return b.Paint("Grey", grey, grey.Scaled(0.5f), 0.1f).Ball(SnowTunnelDot.Radius, 1).Build();
        }

        /// <summary>The name, its middle at x = 0 and the snow under it at y = 0, to be read by whoever comes from -Z.</summary>
        public static ArtModel Name()
        {
            var b = new ModelBuilder("SnowTunnelName");
            b.Paint("Glow", new ArtColor(1f, 1f, 1f), 0.4f);
            Line(b, SnowTunnelDot.First, UpperAt);
            Line(b, SnowTunnelDot.Last, LowerAt);
            return b.Build();
        }

        private static void Line(ModelBuilder b, string line, float foot)
        {
            float x = -0.5f * SnowLetters.WidthOf(line), up = Tall / SnowLetters.Tall;
            var way = new List<Vec2>();
            foreach (char letter in line)
            {
                if (SnowLetters.TryGet(letter, out SnowLetters.Stroke[] strokes))
                {
                    foreach (SnowLetters.Stroke stroke in strokes)
                    {
                        way.Clear();
                        // Straight ones in one piece
                        SnowLetters.Follow(in stroke, stroke.Round ? 0.2f : 10f, way);
                        for (int i = 0; i + 1 < way.Count; i++) b.Tube(At(way[i], x, foot, up), At(way[i + 1], x, foot, up), Thick, Thick, 5);
                    }
                }
                x += SnowLetters.WidthOf(letter) + SnowLetters.Between;
            }
        }

        private static Vec3 At(Vec2 p, float x, float foot, float up) => new Vec3((x + p.X) * Wide, foot + p.Y * up, 0f);

        /// <summary>The colour the name glows in after so many seconds: round and round, never dark.</summary>
        public static ArtColor Glow(float seconds)
        {
            float Part(float shift) => 0.55f + 0.45f * MathF.Sin(2f * MathF.PI * (seconds * 0.55f + shift));
            return new ArtColor(Part(0f), Part(-1f / 3f), Part(1f / 3f));
        }
    }
}
