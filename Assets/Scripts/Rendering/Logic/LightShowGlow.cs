using System;
using Shredsquatch.Art;

namespace Shredsquatch.Rendering
{
    /// <summary>
    /// The glow round the light show's bulbs: a soft disc of light turned to the eye round every lamp, and a pool of
    /// it on the snow under it, each as bright as its bulbs are at that moment (LightShowPalette.Level). It only ever adds light, so
    /// the order it is drawn in does not matter. LightShowLamps finds the lamps near and draws all of it
    /// in one mesh. No engine.
    /// </summary>
    public static class LightShowGlow
    {
        /// <summary>The most lamps drawn at once, and on a phone.</summary>
        public const int Lamps = 900, LightLamps = 360;

        /// <summary>The most one lamp takes: a wide one has a second, smaller disc for its heart.</summary>
        public const int Vertices = 8, Indices = 12;

        /// <summary>Lamps wider than this have a heart (m), that wide and with that share of the light.</summary>
        public const float Wide = 1.5f, Heart = 0.45f, HeartShare = 0.6f;

        /// <summary>Pools are not seen from further off than this; a lamp in the air is seen from so far for every metre it is wide (m).</summary>
        public const float PoolReach = 120f, ReachBase = 55f, ReachPerMetre = 45f, MostReach = 260f;

        /// <summary>How strong a small lamp's glow is at its heart at night, and by day against that.</summary>
        public const float Strength = 0.6f, ByDay = 0.12f;
        public const float PoolStrength = 0.4f;

        /// <summary>A pool is drawn this far over the snow (m).</summary>
        public const float Lift = 0.06f;

        /// <summary>The fog between is made up for by no more than this, for the lights one is to steer by.</summary>
        public const float MostThroughFog = 40f;

        /// <summary>
        /// The giant tree is steered by from this far up the hill (m), long before its own lamps are there: its star and FarLamps points of colour on
        /// both its edges, which leave between FarFull and FarGone, where its own lamps have come through the fog.
        /// </summary>
        public const float FarReach = 900f, FarFull = 170f, FarGone = 90f;
        public const int FarLamps = 14;

        /// <summary>Of their light the fog leaves FarShare; to the eye none is smaller than FarSize for every metre it is away, and the star than StarSize.</summary>
        public const float FarShare = 0.45f, FarSize = 0.007f, StarSize = 0.02f;

        /// <summary>
        /// They are drawn no further from the eye than this (m), in the place on the picture where they are: nothing could make them shine through
        /// eight hundred metres of night fog.
        /// </summary>
        public const float FarDrawn = 150f;

        private static readonly ArtColor[] Colors = LinearColors();

        private static ArtColor[] LinearColors()
        {
            var colors = new ArtColor[LightShowPalette.Lights];
            for (int i = 0; i < colors.Length; i++)
            {
                ArtColor c = LightShowPalette.LightColor((ShowLight)i);
                colors[i] = SoftMesh.Linear(c.R, c.G, c.B);
            }
            return colors;
        }

        /// <summary>From how far off a lamp's glow is drawn (m).</summary>
        public static float Reach(in ShowLamp lamp) => lamp.OnSnow ? PoolReach : MathF.Min(MostReach, ReachBase + ReachPerMetre * lamp.Size);

        /// <summary>How much of its light the glow has at that share of its reach: all of it over the nearer two thirds.</summary>
        public static float Fade(float share) => share >= 1f ? 0f : share <= 0.66f ? 1f : (1f - share) / 0.34f;

        /// <summary>How much of the tree's far lights is shown away metres off: none nearer than FarGone, none past FarReach.</summary>
        public static float Far(float away) => MathF.Min(1f, MathF.Max(0f, (away - FarGone) / (FarFull - FarGone))) * MathF.Min(1f, MathF.Max(0f, (FarReach - away) / 150f));

        /// <summary>
        /// One of the tree's far lights, over the tree's foot at foot and away metres off: 0 is the star, then FarLamps of them up its two edges,
        /// as the eye sees it. Drawn on the way there where it is further than FarDrawn, and as much smaller.
        /// </summary>
        public static ShowLamp FarLamp(int i, Vec3 foot, in SoftEye eye, float away)
        {
            ShowLamp lamp = FarLampThere(i, foot, eye.Right, away);
            float nearer = MathF.Min(1f, FarDrawn / away);
            lamp.At = eye.Position + (lamp.At - eye.Position) * nearer;
            lamp.Size *= nearer;
            return lamp;
        }

        private static ShowLamp FarLampThere(int i, Vec3 foot, Vec3 eyeRight, float away)
        {
            if (i == 0)
            {
                return new ShowLamp
                {
                    At = foot + new Vec3(0f, LightShowArt.StarAt, 0f), Size = MathF.Max(5f, away * StarSize),
                    Cell = (byte)LightShowPalette.Cell(ShowLight.Gold, LightShowPalette.Breathe)
                };
            }
            int row = (i - 1) / 2, side = (i & 1) == 0 ? 1 : -1;
            float up = row / (FarLamps * 0.5f);
            return new ShowLamp
            {
                At = foot + new Vec3(0f, 3f + (LightShowArt.StarAt - 6f) * up, 0f) + eyeRight * (side * LightShowArt.TreeReach * (1f - up)), Size = MathF.Max(1.5f, away * FarSize),
                Cell = (byte)LightShowPalette.Cell((ShowLight)((i * 3) % 5), LightShowPalette.Twinkle + i % LightShowPalette.Twinkles)
            };
        }

        /// <summary>The night's share of the glow from the town's glow level (0.25 by day to 1).</summary>
        public static float Night(float glowLevel) => ByDay + (1f - ByDay) * MathF.Min(1f, MathF.Max(0f, (glowLevel - 0.25f) / 0.75f));

        /// <summary>
        /// By how much a light that is to be seen through depth metres of the scene's fog (its density as RenderSettings has it) has to be
        /// brighter for the fog to leave it share of what it would be in clear air. 1 where the fog leaves more than that.
        /// </summary>
        public static float ThroughFog(float density, float depth, float share)
        {
            float thick = density * depth;
            return MathF.Min(MostThroughFog, MathF.Max(1f, share * MathF.Exp(MathF.Min(20f, thick * thick))));
        }

        /// <summary>
        /// The share of every lamp's reach for the next frame, when drawn were drawn at this one and there is room for most: a little less at a time near the
        /// top, a little more well under it, so that lamps far off come and go softly and none near by is ever left out.
        /// </summary>
        public static float NextReach(float reach, int drawn, int most)
        {
            if (drawn >= most) return MathF.Max(0.2f, reach * 0.85f);
            if (drawn > most * 0.94f) return MathF.Max(0.2f, reach * 0.995f);
            return drawn < most * 0.85f ? MathF.Min(1f, reach * 1.004f) : reach;
        }

        /// <summary>
        /// Writes one lamp, its place in the world. level is how brightly its bulb burns, night the share from Night, fade the
        /// share from Fade (or more than 1, through fog).
        /// </summary>
        public static void Draw(SoftMesh mesh, in SoftEye eye, in ShowLamp lamp, float level, float night, float fade)
        {
            if (!(level * night * fade > 0f) || !mesh.HasRoom(Vertices, Indices)) return;

            ArtColor color = Colors[lamp.Cell / LightShowPalette.Turns];
            Vec3 at = lamp.At, right, up;
            float alpha;
            if (lamp.OnSnow)
            {
                // The corners lie on the slope
                right = new Vec3(lamp.Size, lamp.SlopeX * lamp.Size, 0f);
                up = new Vec3(0f, lamp.SlopeZ * lamp.Size, lamp.Size);
                at.Y += Lift;
                alpha = PoolStrength;
            }
            else
            {
                right = eye.Right * lamp.Size;
                up = eye.Up * lamp.Size;
                // A step nearer the eye, so that what the lamp hangs on does not cut its glow in half; from close by a shorter step
                Vec3 to = eye.Position - at;
                float away = to.Length;
                if (away > 0.01f) at += to * (MathF.Min(0.5f * lamp.Size, 0.25f * away) / away);
                // The wide ones are not as strong: it is as much light on more air
                alpha = lamp.Size <= 1f ? Strength : Strength / MathF.Sqrt(lamp.Size);
            }

            // Brighter than white is asked of the colour, for the alpha is no more than all of the picture
            alpha *= level * night;
            if (fade > 1f) color = color.Scaled(fade);
            else alpha *= fade;
            if (lamp.OnSnow || lamp.Size <= Wide)
            {
                Disc(mesh, at, right, up, color, alpha);
                return;
            }
            Disc(mesh, at, right, up, color, alpha * (1f - HeartShare));
            Disc(mesh, at, right * Heart, up * Heart, color, alpha * HeartShare);
        }

        private static void Disc(SoftMesh mesh, Vec3 at, Vec3 right, Vec3 up, ArtColor color, float alpha)
        {
            SoftAtlas.Cell(SoftCell.Dot, out float u0, out float v0, out float u1, out float v1);
            int a = mesh.Add(at - right - up, color, alpha, u0, v0, 1f);
            int b = mesh.Add(at + right - up, color, alpha, u1, v0, 1f);
            int c = mesh.Add(at + right + up, color, alpha, u1, v1, 1f);
            int d = mesh.Add(at - right + up, color, alpha, u0, v1, 1f);
            mesh.Quad(a, b, c, d);
        }
    }
}
