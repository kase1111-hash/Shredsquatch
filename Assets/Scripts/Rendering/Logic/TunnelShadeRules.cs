using System;
using Shredsquatch.Player;

namespace Shredsquatch.Rendering
{
    /// <summary>What a tunnel does to the light of the hour (TunnelShadeRules). Colours are screen values, as SkyModel's.</summary>
    public struct TunnelLook
    {
        /// <summary>What is left of the sun or the moon, 0-1: the sun's shadows end long before a tunnel does.</summary>
        public float Sun;
        /// <summary>The ambient light: the hour's brightness times this, with only a trace of the hour's own colour...</summary>
        public SkyColor Tint;
        /// <summary>...but never under this: the light the tunnel has of its own, so it is hardly darker at night than by day.</summary>
        public SkyColor Least;
        /// <summary>The haze: this much of the hour's own, and Fog on top.</summary>
        public float KeepsFog;
        public SkyColor Fog;
        /// <summary>How far the rider sees in it (m): no less than Near however dark it is outside, no more than Far.</summary>
        public float Near, Far;
        /// <summary>What is left of the snow's sheen, 0-1.</summary>
        public float Sheen;

        public static TunnelLook Lerp(in TunnelLook a, in TunnelLook b, float t) => new TunnelLook
        {
            Sun = a.Sun + (b.Sun - a.Sun) * t,
            Tint = SkyColor.Lerp(a.Tint, b.Tint, t),
            Least = SkyColor.Lerp(a.Least, b.Least, t),
            KeepsFog = a.KeepsFog + (b.KeepsFog - a.KeepsFog) * t,
            Fog = SkyColor.Lerp(a.Fog, b.Fog, t),
            Near = a.Near + (b.Near - a.Near) * t,
            Far = a.Far + (b.Far - a.Far) * t,
            Sheen = a.Sheen + (b.Sheen - a.Sheen) * t
        };
    }

    /// <summary>
    /// The light in a tunnel, engine-free. A roof alone would not make it dark: the ambient light comes through it and
    /// the sun's shadows are only drawn near the rider. So while the rider is in one the sun, the ambient light and
    /// the haze of the whole picture are pulled down to the tunnel's: dim and blue in snow and under ice, dark and warm in a mine.
    /// At night the tunnel's own light takes over, so that nobody rides blind in there.
    /// </summary>
    public static class TunnelShadeRules
    {
        /// <summary>Seconds from daylight to the tunnel's light, and back.</summary>
        public const float EaseSeconds = 0.4f;

        public static TunnelLook Of(UnderKind kind)
        {
            switch (kind)
            {
                case UnderKind.IceTunnel:
                    return new TunnelLook
                    {
                        Sun = 0.18f, Tint = new SkyColor(0.42f, 0.70f, 0.92f), Least = new SkyColor(0.17f, 0.32f, 0.46f),
                        KeepsFog = 0.10f, Fog = new SkyColor(0.08f, 0.26f, 0.40f), Near = 120f, Far = 190f, Sheen = 0.6f
                    };
                case UnderKind.Mine:
                    return new TunnelLook
                    {
                        Sun = 0.03f, Tint = new SkyColor(0.50f, 0.38f, 0.26f), Least = new SkyColor(0.27f, 0.20f, 0.13f),
                        KeepsFog = 0.02f, Fog = new SkyColor(0.09f, 0.06f, 0.04f), Near = 70f, Far = 110f, Sheen = 0.2f
                    };
                default:
                    return new TunnelLook
                    {
                        Sun = 0.08f, Tint = new SkyColor(0.44f, 0.60f, 0.82f), Least = new SkyColor(0.20f, 0.29f, 0.43f),
                        KeepsFog = 0.12f, Fog = new SkyColor(0.11f, 0.21f, 0.34f), Near = 95f, Far = 150f, Sheen = 0.35f
                    };
            }
        }

        // How much of the hour's own colour is left in the ambient light: a sunset would turn a blue tunnel grey
        private const float Hue = 0.25f;

        private static float Dyed(float channel, float grey, float tint, float least) => Math.Max((grey + (channel - grey) * Hue) * tint, least);

        /// <summary>One of the three ambient colours of the hour as it is at a depth of shade (0 outside to 1).</summary>
        public static SkyColor Ambient(SkyColor outside, in TunnelLook look, float depth)
        {
            float grey = 0.3f * outside.R + 0.59f * outside.G + 0.11f * outside.B;
            var inside = new SkyColor(
                Dyed(outside.R, grey, look.Tint.R, look.Least.R),
                Dyed(outside.G, grey, look.Tint.G, look.Least.G),
                Dyed(outside.B, grey, look.Tint.B, look.Least.B));
            return SkyColor.Lerp(outside, inside, depth);
        }

        /// <summary>The haze.</summary>
        public static SkyColor Haze(SkyColor outside, in TunnelLook look, float depth)
        {
            var inside = new SkyColor(
                outside.R * look.KeepsFog + look.Fog.R,
                outside.G * look.KeepsFog + look.Fog.G,
                outside.B * look.KeepsFog + look.Fog.B);
            return SkyColor.Lerp(outside, inside, depth);
        }

        /// <summary>How far the rider sees (m).</summary>
        public static float Sight(float outside, in TunnelLook look, float depth)
        {
            float inside = Math.Max(look.Near, Math.Min(look.Far, outside));
            return outside + (inside - outside) * depth;
        }

        /// <summary>What is left of something (the sun, the sheen) of which a tunnel leaves share.</summary>
        public static float Left(float share, float depth) => 1f + (share - 1f) * depth;
    }

    /// <summary>The shade over the rider from frame to frame: eased in and out, and from one kind of tunnel to another.</summary>
    public sealed class TunnelShade
    {
        private float _share;
        private TunnelLook _look = TunnelShadeRules.Of(UnderKind.SnowTunnel);

        /// <summary>How far the light has gone over to the tunnel's, 0-1.</summary>
        public float Depth { get; private set; }

        /// <summary>The tunnel's light, its last one on the way out.</summary>
        public ref readonly TunnelLook Look => ref _look;

        /// <summary>One frame under kind (None: outside), where shade (0-1) of the tunnel's dark reaches. snap: at once.</summary>
        public void Step(UnderKind kind, float shade, float dt, bool snap)
        {
            float target = kind == UnderKind.None ? 0f : Math.Max(0f, Math.Min(1f, shade));
            if (kind != UnderKind.None)
            {
                TunnelLook look = TunnelShadeRules.Of(kind);
                _look = snap || _share <= 0f ? look
                    : TunnelLook.Lerp(_look, look, 1f - (float)Math.Exp(-Math.Max(0f, dt) / (0.5f * TunnelShadeRules.EaseSeconds)));
            }

            float most = snap ? 1f : Math.Max(0f, dt) / TunnelShadeRules.EaseSeconds;
            _share += Math.Max(-most, Math.Min(most, target - _share));
            Depth = _share * _share * (3f - 2f * _share);
        }
    }
}
