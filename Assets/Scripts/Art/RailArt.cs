using System;
using Shredsquatch.Tricks;

namespace Shredsquatch.Art
{
    /// <summary>The three rails scattered on the slopes, by their prefabs' names (RailArt.KindOf).</summary>
    public enum RailKind
    {
        /// <summary>Wooden ranch-fence rail.</summary>
        Fence,
        /// <summary>Flat steel bar on A-legs.</summary>
        Metal,
        /// <summary>Fat steel pipe.</summary>
        Pipe
    }

    /// <summary>
    /// A scattered rail's sizes (m): the grind line's horizontal Length, its Top above the snow at
    /// the uphill end, the ride-on ramp's EntryRamp length before it and the PostSpacing of its
    /// supports, and the RailType it grinds as.
    /// </summary>
    public struct RailSpec
    {
        /// <summary>Line length (m).</summary>
        public float Length;
        /// <summary>Line height over the snow at its uphill end (m).</summary>
        public float Top;
        /// <summary>Ride-on ramp length (m).</summary>
        public float EntryRamp;
        /// <summary>Metres between supports.</summary>
        public float PostSpacing;
        /// <summary>The rail type it grinds as.</summary>
        public RailType Type;
    }

    /// <summary>
    /// The scattered rails' models (ArtLibrary's FenceRail, PipeRail and MetalRail are built here at
    /// pitch 0). Each is built pitched to the slope it stands on, with a short packed-snow ramp up to
    /// its uphill end, in a yaw-only frame whose origin is the snow plane under the line's uphill
    /// end. Engine-free.
    /// </summary>
    public static class RailArt
    {
        // ArtLibrary's palette, copied so the models keep their materials
        private static readonly ArtColor Snow = new ArtColor(0.95f, 0.97f, 1.00f);
        private static readonly ArtColor BarkDark = new ArtColor(0.24f, 0.17f, 0.12f);
        private static readonly ArtColor Steel = new ArtColor(0.42f, 0.46f, 0.52f);
        private static readonly ArtColor DarkSteel = new ArtColor(0.20f, 0.23f, 0.27f);
        private static readonly ArtColor Marker = new ArtColor(1.00f, 0.48f, 0.10f);     // park-marker orange
        private static readonly ArtColor Wood = new ArtColor(0.46f, 0.32f, 0.20f);       // the ranch fence's rail wood

        /// <summary>How far posts and legs reach under the snow plane (m): no foot hangs over a dip.</summary>
        public const float Burial = 0.9f;
        /// <summary>The ride-on ramp starts this far over the snow (m).</summary>
        public const float RampLift = 0.05f;
        /// <summary>The ride-on ramp slab's width (m).</summary>
        public const float RampWidth = 1.0f;
        /// <summary>The ride-on ramp slab's thickness under its top face (m).</summary>
        public const float RampThickness = 0.2f;

        /// <summary>The kind's sizes: Fence 12 m (top 1.05 m, ramp 2.5 m, posts every 3 m), Metal 16 m (0.60 m, 2.0 m, legs every 4 m), Pipe 20 m (0.90 m, 2.5 m, legs every 5 m).</summary>
        public static RailSpec Spec(RailKind kind)
        {
            switch (kind)
            {
                case RailKind.Metal:
                    return new RailSpec { Length = 16f, Top = 0.60f, EntryRamp = 2.0f, PostSpacing = 4f, Type = RailType.MetalBarrier };
                case RailKind.Pipe:
                    return new RailSpec { Length = 20f, Top = 0.90f, EntryRamp = 2.5f, PostSpacing = 5f, Type = RailType.PipeRail };
                default:
                    return new RailSpec { Length = 12f, Top = 1.05f, EntryRamp = 2.5f, PostSpacing = 3f, Type = RailType.FenceRail };
            }
        }

        /// <summary>
        /// The rail pitched pitchDeg downhill (+ falls along +Z), in a yaw-only frame whose origin is
        /// the snow plane under the line's uphill end: the line runs y = Top - z tan(pitch) for z in
        /// [0, Length]; the ride-on ramp (part "ramp", packed snow) rises from RampLift over the snow
        /// at z = -EntryRamp to the line at z = 0; posts and legs stand upright (no lean along the
        /// line), from under the line down to Burial under the snow. Nothing stands above the line.
        /// The same build every time for the same arguments.
        /// </summary>
        public static ArtModel Build(RailKind kind, float pitchDeg)
        {
            RailSpec spec = Spec(kind);
            float t = (float)Math.Tan(pitchDeg * Math.PI / 180.0);
            switch (kind)
            {
                case RailKind.Metal: return MetalRail(spec, pitchDeg, t);
                case RailKind.Pipe: return PipeRail(spec, pitchDeg, t);
                default: return FenceRail(spec, pitchDeg, t);
            }
        }

        /// <summary>The model's cache key: "Rail/&lt;kind&gt;/&lt;round(pitch * 2)&gt;".</summary>
        public static string Key(RailKind kind, float pitchDeg)
        {
            return "Rail/" + kind + "/" + (int)Math.Round(pitchDeg * 2f);
        }

        /// <summary>The kind a rail prefab stands for: a name containing "Pipe" is Pipe, "Metal" Metal, anything else (null too) Fence.</summary>
        public static RailKind KindOf(string prefabName)
        {
            if (prefabName == null) return RailKind.Fence;
            if (prefabName.Contains("Pipe")) return RailKind.Pipe;
            if (prefabName.Contains("Metal")) return RailKind.Metal;
            return RailKind.Fence;
        }

        // A ranch-fence rail: a round top rail (the line) and a plank under it on square posts
        private static ArtModel FenceRail(RailSpec spec, float pitch, float t)
        {
            var b = new ModelBuilder("FenceRail");
            float l = spec.Length, top = spec.Top;
            const float r = 0.09f;
            float c0 = top - Drop(r, t);

            b.Paint("rail", Wood).Texture(ArtTexture.Wood);
            b.Tube(new Vec3(0f, c0, 0f), new Vec3(0f, c0 - l * t, l), r, r, 6);
            PitchedBox(b, 0f, l, 0.5f * top + 0.075f, t, pitch, 0.07f, 0.15f);

            int posts = Posts(spec);
            for (int i = 0; i < posts; i++)
            {
                float z = i * spec.PostSpacing;
                b.Paint("post", BarkDark).Texture(ArtTexture.Wood);
                Post(b, z, c0 - z * t, -z * t - Burial, 0.21f);
                if (i == 0 || i == posts - 1)
                {
                    b.Paint("snow", Snow).Push().Translate(0.16f, -z * t + 0.2f, z).Scale(1f, 0.5f, 1f)
                        .Ball(0.24f, 0, 0.12f, 70 + i).Pop();
                }
            }

            Ramp(b, spec, t);
            return b.Build();
        }

        // A fat steel pipe on square legs, with marker-orange ends
        private static ArtModel PipeRail(RailSpec spec, float pitch, float t)
        {
            var b = new ModelBuilder("PipeRail");
            float l = spec.Length, top = spec.Top;
            const float r = 0.225f, cap = 0.4f;
            float c0 = top - Drop(r + 0.002f, t);

            b.Paint("pipe", Steel, 0.55f, 0.4f)
                .Tube(new Vec3(0f, c0 - cap * t, cap), new Vec3(0f, c0 - (l - cap) * t, l - cap), r, r, 10, false, false);
            b.Paint("marker", Marker, Marker.Scaled(0.15f), 0.4f)
                .Tube(new Vec3(0f, c0, 0f), new Vec3(0f, c0 - cap * t, cap), r + 0.002f, r + 0.002f, 10, true, false)
                .Tube(new Vec3(0f, c0 - (l - cap) * t, l - cap), new Vec3(0f, c0 - l * t, l), r + 0.002f, r + 0.002f, 10, false, true);

            int legs = Posts(spec);
            for (int i = 0; i < legs; i++)
            {
                float z = i * spec.PostSpacing;
                b.Paint("leg", DarkSteel, 0.4f, 0.3f);
                Post(b, z, c0 - z * t, -z * t - Burial, 0.21f);
            }

            Ramp(b, spec, t);
            return b.Build();
        }

        // A flat steel bar on A-legs, with marker-orange caps
        private static ArtModel MetalRail(RailSpec spec, float pitch, float t)
        {
            var b = new ModelBuilder("MetalRail");
            float l = spec.Length, top = spec.Top;
            const float cap = 0.3f;

            b.Paint("bar", Steel, 0.6f, 0.5f);
            PitchedBox(b, cap, l - cap, top - cap * t, t, pitch, 0.15f, 0.09f);
            b.Paint("marker", Marker, Marker.Scaled(0.15f), 0.4f);
            PitchedBox(b, 0f, cap, top + 0.002f, t, pitch, 0.154f, 0.094f);
            PitchedBox(b, l - cap, l, top + 0.002f - (l - cap) * t, t, pitch, 0.154f, 0.094f);

            int legs = Posts(spec);
            for (int i = 0; i < legs; i++)
            {
                float z = i * spec.PostSpacing;
                float foot = -z * t - Burial;
                float head = top - 0.09f - z * t;
                b.Paint("leg", DarkSteel, 0.4f, 0.3f);
                b.Tube(new Vec3(-0.3f, foot, z), new Vec3(0f, head, z), 0.045f, 0.045f, 5);
                b.Tube(new Vec3(0.3f, foot, z), new Vec3(0f, head, z), 0.045f, 0.045f, 5);
            }

            Ramp(b, spec, t);
            return b.Build();
        }

        // Supports from end to end, PostSpacing apart (the length is a whole number of spacings)
        private static int Posts(RailSpec spec)
        {
            return (int)Math.Round(spec.Length / spec.PostSpacing) + 1;
        }

        // How far under the line a tube of radius r runs so its top meets the line on a slope t
        private static float Drop(float r, float t)
        {
            return r * (float)Math.Sqrt(1.0 + t * t);
        }

        // An upright square post at z from yBottom to yTop
        private static void Post(ModelBuilder b, float z, float yTop, float yBottom, float size)
        {
            b.Push().Translate(0f, (yTop + yBottom) * 0.5f, z).Box(size, yTop - yBottom, size).Pop();
        }

        // A box whose top face runs from z0 to z1 in plan on the line through (z0, yTop0) falling t a metre
        private static void PitchedBox(ModelBuilder b, float z0, float z1, float yTop0, float t, float pitch,
            float width, float height)
        {
            float run = z1 - z0;
            float slant = run * (float)Math.Sqrt(1.0 + t * t);
            b.Push().Translate(0f, yTop0 - run * 0.5f * t, (z0 + z1) * 0.5f).RotateX(pitch)
                .Translate(0f, -height * 0.5f, 0f).Box(width, height, slant).Pop();
        }

        // The packed-snow ride-on ramp: its top face on the chord from RampLift over the snow at
        // z = -EntryRamp to the line at z = 0
        private static void Ramp(ModelBuilder b, RailSpec spec, float t)
        {
            float e = spec.EntryRamp;
            float y0 = e * t + RampLift, y1 = spec.Top;
            float rise = y1 - y0;
            float slant = (float)Math.Sqrt(e * e + rise * rise);
            float angle = (float)(Math.Atan2(-rise, e) * 180.0 / Math.PI);
            b.Paint("ramp", Snow);
            b.Push().Translate(0f, (y0 + y1) * 0.5f, -e * 0.5f).RotateX(angle)
                .Translate(0f, -RampThickness * 0.5f, 0f).Box(RampWidth, RampThickness, slant).Pop();
        }
    }
}
