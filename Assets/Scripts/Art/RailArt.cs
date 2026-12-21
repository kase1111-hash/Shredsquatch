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
    /// The scattered rails' models (ArtLibrary's FenceRail, PipeRail and MetalRail are built here).
    /// Workstream D owns this file: until it lands, Build returns the level rails of before
    /// (fence 6 m at 0.8 m, pipe 10 m at 0.6 m, metal 8 m at 0.5 m) whatever the pitch, Spec returns
    /// an empty spec, Key returns "Rail/kind/pitch" and KindOf reads the name.
    /// </summary>
    public static class RailArt
    {
        // ArtLibrary's palette, copied so the models stay as they were
        private static readonly ArtColor Snow = new ArtColor(0.95f, 0.97f, 1.00f);
        private static readonly ArtColor BarkDark = new ArtColor(0.24f, 0.17f, 0.12f);
        private static readonly ArtColor Steel = new ArtColor(0.42f, 0.46f, 0.52f);
        private static readonly ArtColor DarkSteel = new ArtColor(0.20f, 0.23f, 0.27f);
        private static readonly ArtColor Marker = new ArtColor(1.00f, 0.48f, 0.10f);     // park-marker orange

        /// <summary>The kind's sizes: Fence 12 m (top 1.05 m, ramp 2.5 m), Metal 16 m (0.60 m, 2.0 m), Pipe 20 m (0.90 m, 2.5 m). Stub: an empty spec.</summary>
        public static RailSpec Spec(RailKind kind)
        {
            return default;
        }

        /// <summary>
        /// The rail pitched pitchDeg downhill (+ falls along +Z), in a yaw-only frame whose origin is
        /// the snow plane under the line's uphill end: the line runs y = Top - z tan(pitch) for z in
        /// [0, Length]; the ride-on ramp (part "ramp", packed snow) rises from 0.05 m over the snow at
        /// z = -EntryRamp to the line at z = 0; posts and legs are vertical, from the line down to
        /// 0.9 m under the snow. The same build every time for the same arguments. Stub: the level
        /// rail of before, centred on the origin.
        /// </summary>
        public static ArtModel Build(RailKind kind, float pitchDeg)
        {
            switch (kind)
            {
                case RailKind.Metal: return MetalRail();
                case RailKind.Pipe: return PipeRail();
                default: return FenceRail();
            }
        }

        /// <summary>The model's cache key: "Rail/&lt;kind&gt;/&lt;round(pitch * 2)&gt;".</summary>
        public static string Key(RailKind kind, float pitchDeg)
        {
            return "Rail/" + kind + "/" + (int)System.Math.Round(pitchDeg * 2f);
        }

        /// <summary>The kind a rail prefab stands for: a name containing "Pipe" is Pipe, "Metal" Metal, anything else (null too) Fence.</summary>
        public static RailKind KindOf(string prefabName)
        {
            if (prefabName == null) return RailKind.Fence;
            if (prefabName.Contains("Pipe")) return RailKind.Pipe;
            if (prefabName.Contains("Metal")) return RailKind.Metal;
            return RailKind.Fence;
        }

        // A length of ranch fence, 6 m along Z with its top rail at 0.8 m (the grind line)
        private static ArtModel FenceRail()
        {
            var b = new ModelBuilder("FenceRail");
            ArtColor wood = new ArtColor(0.46f, 0.32f, 0.20f);

            b.Paint("rail", wood).Tube(new Vec3(0f, 0.8f, -3f), new Vec3(0f, 0.8f, 3f), 0.06f, 0.055f, 6);
            b.Push().Translate(0f, 0.42f, 0f).Box(0.045f, 0.10f, 5.6f).Pop();

            for (int i = -1; i <= 1; i++)
            {
                float z = i * 2.5f;
                b.Paint("post", BarkDark).Push().Translate(0f, 0.38f, z).Box(0.14f, 0.76f, 0.14f).Pop();
                if (i != 0) b.Paint("snow", Snow).Push().Translate(0.11f, 0.2f, z).Scale(1f, 0.5f, 1f).Ball(0.16f, 0, 0.12f, 70 + i).Pop();
            }
            return b.Build();
        }

        // A fat steel pipe on two legs: 10 m long at 0.6 m, with marker-orange ends
        private static ArtModel PipeRail()
        {
            var b = new ModelBuilder("PipeRail");

            b.Paint("pipe", Steel, 0.55f, 0.4f).Tube(new Vec3(0f, 0.6f, -4.6f), new Vec3(0f, 0.6f, 4.6f), 0.15f, 0.15f, 10, false, false);
            b.Paint("marker", Marker, Marker.Scaled(0.15f), 0.4f)
                .Tube(new Vec3(0f, 0.6f, -5f), new Vec3(0f, 0.6f, -4.6f), 0.152f, 0.152f, 10, true, false)
                .Tube(new Vec3(0f, 0.6f, 4.6f), new Vec3(0f, 0.6f, 5f), 0.152f, 0.152f, 10, false, true);

            for (int side = -1; side <= 1; side += 2)
            {
                float z = side * 4f;
                b.Paint("leg", DarkSteel, 0.4f, 0.3f);
                b.Push().Translate(0f, 0.24f, z).Box(0.14f, 0.48f, 0.14f).Pop();
                b.Push().Translate(0f, 0.02f, z).Box(0.6f, 0.04f, 0.3f).Pop();
            }
            return b.Build();
        }

        // A flat steel bar on three legs: 8 m long at 0.5 m
        private static ArtModel MetalRail()
        {
            var b = new ModelBuilder("MetalRail");

            b.Paint("bar", Steel, 0.6f, 0.5f).Push().Translate(0f, 0.5f, 0f).Box(0.1f, 0.06f, 7.4f).Pop();
            b.Paint("marker", Marker, Marker.Scaled(0.15f), 0.4f);
            b.Push().Translate(0f, 0.5f, -3.85f).Box(0.104f, 0.064f, 0.3f).Pop();
            b.Push().Translate(0f, 0.5f, 3.85f).Box(0.104f, 0.064f, 0.3f).Pop();

            for (int i = -1; i <= 1; i++)
            {
                float z = i * 3.4f;
                b.Paint("leg", DarkSteel, 0.4f, 0.3f);
                b.Tube(new Vec3(-0.16f, 0f, z), new Vec3(0f, 0.47f, z), 0.03f, 0.03f, 5);
                b.Tube(new Vec3(0.16f, 0f, z), new Vec3(0f, 0.47f, z), 0.03f, 0.03f, 5);
            }
            return b.Build();
        }
    }
}
