using System;
using Shredsquatch.Art;

namespace Shredsquatch.Rendering
{
    /// <summary>
    /// The stars all over the night sky: many faint ones, some bright, and a few so bright that they shine out in four
    /// points; most white, some a little blue, some a little gold. They stand down to just over the hills, dimmer there. They
    /// come in a few groups, each a mesh of its own, and a group glimmers slowly as one (Twinkle): the groups are mixed all
    /// over the sky, so it is this star and that one which softly comes and goes. Nothing flashes.
    /// The same stars every night. SkyMilkyWay is the band of light across them.
    /// </summary>
    public static class SkyStars
    {
        public const int Groups = 3;

        /// <summary>Stars in all the groups together, and on a phone.</summary>
        public const int Count = 1100, CountLight = 520;

        /// <summary>Degrees above the main slope's horizon under which there are none, and above which they are all as bright as they get.</summary>
        public const float Lowest = 3f, Clear = 11f;

        /// <summary>The share of the stars that shine out in four points.</summary>
        public const float BrightShare = 0.06f;

        /// <summary>How far a group's glimmer takes it down, of its full light.</summary>
        public const float Glimmer = 0.30f;

        private const float Deg = MathF.PI / 180f;

        // How long a group's two swells take, in seconds: slow, and never in step with another's
        private static readonly float[] Slow = { 9.1f, 11.3f, 7.7f }, Quick = { 4.9f, 5.9f, 4.3f };

        /// <summary>How bright a group is right now, of its full light: 1 - Glimmer to 1, softly up and down.</summary>
        public static float Twinkle(int group, double seconds)
        {
            group = ((group % Groups) + Groups) % Groups;
            double swell = 0.6 * Math.Sin(2.0 * Math.PI * (seconds / Slow[group] + 0.31 * group)) + 0.4 * Math.Sin(2.0 * Math.PI * (seconds / Quick[group] + 0.17 * group));
            return 1f - Glimmer * 0.5f * (1f - (float)swell);
        }

        /// <summary>How bright a star looks that many degrees above the main slope's horizon: the haze dims the low ones.</summary>
        public static float Height(float above) => Smooth((above - Lowest) / (Clear - Lowest));

        /// <summary>Degrees a direction stands above the main slope's horizon, where the stars are mostly seen from.</summary>
        public static float Above(Vec3 direction)
        {
            float azimuth = MathF.Atan2(direction.X, direction.Z) / Deg;
            return MathF.Asin(Math.Max(-1f, Math.Min(1f, direction.Y))) / Deg - SkyDome.HorizonTilt(azimuth, SkyModel.MainGrade);
        }

        /// <summary>One group's stars.</summary>
        public static SkyMesh Build(int group, bool light)
        {
            var specks = new SkySpecks();
            int count = light ? CountLight : Count;
            var random = new ArtRandom(7919);
            int star = 0;
            while (star < count)
            {
                // Even over the sphere, as far as it is sky
                float y = -0.25f + 1.25f * random.Next(), azimuth = random.Next() * 2f * MathF.PI;
                float flat = MathF.Sqrt(Math.Max(0f, 1f - y * y));
                var at = new Vec3(MathF.Sin(azimuth) * flat, y, MathF.Cos(azimuth) * flat);
                float above = Above(at);
                if (above < Lowest) continue;

                float rank = random.Next(), tint = random.Next();
                if (star++ % Groups != group) continue;

                float dim = 0.25f + 0.75f * Height(above);
                if (rank > 1f - BrightShare)
                {
                    float size = 0.34f + 0.26f * (rank - 1f + BrightShare) / BrightShare;
                    specks.AddShine(at, size, Math.Min(1f, dim), Tint(tint));
                }
                else
                {
                    float r = rank / (1f - BrightShare);
                    specks.AddSpeck(at, 0.085f + 0.095f * r * r * r, dim * (0.34f + 0.66f * r * r), Tint(tint));
                }
            }
            return specks.ToMesh();
        }

        /// <summary>A star's colour, by a number 0-1: gold to white to blue.</summary>
        public static SkyColor Tint(float t)
        {
            var white = new SkyColor(1f, 1f, 1f);
            return t < 0.22f ? SkyColor.Lerp(new SkyColor(1f, 0.82f, 0.60f), white, t / 0.22f)
                : t > 0.55f ? SkyColor.Lerp(white, new SkyColor(0.68f, 0.80f, 1f), (t - 0.55f) / 0.45f) : white;
        }

        private static float Smooth(float t)
        {
            t = t < 0f ? 0f : (t > 1f ? 1f : t);
            return t * t * (3f - 2f * t);
        }
    }
}
