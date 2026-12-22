using System;

namespace Shredsquatch.Art
{
    /// <summary>
    /// The log ramp, the park's seventh piece (ParkPiece.LogRamp): a snow kicker with five trunks
    /// laid up its deck and a cross log under the lip. ParkFeatureBuilder builds it like any
    /// kicker (the deck is the ridden collider) and lays this model on the deck. The logs are only
    /// looked at: no colliders, and never tagged Rail, which would make a "Log" a grind.
    /// Built in the kicker root's space: origin on the entry edge, +Z up the deck to the lip.
    /// </summary>
    public static class LogRampArt
    {
        public const string Key = "LogRamp/0";

        // The deck, in the kicker tables' terms (ParkFeatureBuilder reads these)
        public const float Width = 4.5f;
        public const float DeckAngle = 18f;
        public const float SlopeLength = 5.5f;
        public const float EntryY = -0.10f;             // as every kicker, the entry edge is buried

        // What the kicker formulas make of them (ParkFeatureBuilder.GetKickerDims), to the
        // millimetre: zLip = L cos a, yLip = EntryY + L sin a, yBottom = -(0.25 zLip + 0.5),
        // flare = (yLip - yBottom) / tan 30, body half width = Width / 2 + flare
        public const float ZLip = 5.231f;
        public const float YLip = 1.600f;
        public const float YBottom = -1.808f;
        public const float Flare = 5.902f;
        public const float BodyHalfWidth = 8.152f;

        // Line spacing: landing room past the lip (a full charge at the gold skis' top speed on the
        // 0.23 grade, 136 km/h, plus the ramp's 5 km/h from a 2.4 m lip flies 98 m, plus 8 m) and
        // the gap to the next piece (as the Medium's)
        public const float After = 106f;
        public const float Gap = 58f;

        public const int Trunks = 5;
        public const float TrunkLength = 6.0f;
        public const float TrunkSpacing = 0.9f;
        public const float TrunkProud = 0.03f;          // how far a trunk's top stands above the deck
        public const float CrossLogRadius = 0.30f;

        private static readonly float[] TrunkRadius = { 0.25f, 0.27f, 0.24f, 0.26f, 0.25f };

        // Palette, as ArtLibrary's fallen log
        private static readonly ArtColor Bark = new ArtColor(0.34f, 0.24f, 0.16f);
        private static readonly ArtColor CutWood = new ArtColor(0.78f, 0.62f, 0.42f);
        private static readonly ArtColor Snow = new ArtColor(0.95f, 0.97f, 1.00f);

        public static ArtModel Build()
        {
            var b = new ModelBuilder("LogRamp");

            float angle = DeckAngle * (MathF.PI / 180f);
            var along = new Vec3(0f, MathF.Sin(angle), MathF.Cos(angle));     // up the deck
            var normal = new Vec3(0f, MathF.Cos(angle), -MathF.Sin(angle));   // out of the deck
            var lip = new Vec3(0f, EntryY + SlopeLength * MathF.Sin(angle), SlopeLength * MathF.Cos(angle));

            // Trunks up the fall line, their tops just proud of the deck, butts buried uphill of the
            // entry and their cut ends at the lip
            for (int k = 0; k < Trunks; k++)
            {
                float r = TrunkRadius[k];
                Vec3 axis = new Vec3((k - (Trunks - 1) * 0.5f) * TrunkSpacing, EntryY, 0f) - normal * (r - TrunkProud);
                Vec3 butt = axis + along * (SlopeLength - TrunkLength);
                Vec3 end = axis + along * SlopeLength;

                b.Paint("bark", Bark).Texture(ArtTexture.Bark).Tube(butt, end, r, r, 8, true, false);
                b.Paint("cut", CutWood).Tube(end, end + along * 0.01f, r, r * 0.86f, 8, false, true);

                // Snow lying along the outer trunks' lower halves
                if (k == 0 || k == Trunks - 1)
                {
                    Vec3 from = axis + along * 0.3f + normal * (r * 0.85f);
                    Vec3 to = axis + along * 2.3f + normal * (r * 0.85f);
                    SnowStrip(b, from, to, r, normal);
                }
            }

            // The cross log under the lip, its top level with the lip, its cut ends either side
            float half = Width * 0.5f + 0.45f;
            var centre = new Vec3(0f, lip.Y - CrossLogRadius, lip.Z + CrossLogRadius);
            var left = centre + new Vec3(-half, 0f, 0f);
            var right = centre + new Vec3(half, 0f, 0f);
            b.Paint("bark", Bark).Texture(ArtTexture.Bark).Tube(left, right, CrossLogRadius, CrossLogRadius, 8, false, false);
            b.Paint("cut", CutWood)
                .Tube(left, left + new Vec3(-0.01f, 0f, 0f), CrossLogRadius, CrossLogRadius * 0.86f, 8, false, true)
                .Tube(right, right + new Vec3(0.01f, 0f, 0f), CrossLogRadius, CrossLogRadius * 0.86f, 8, false, true);
            SnowStrip(b, left + new Vec3(0.3f, CrossLogRadius * 0.85f, 0f), right + new Vec3(-0.3f, CrossLogRadius * 0.85f, 0f),
                CrossLogRadius, Vec3.Up);

            return b.Build();
        }

        // A flattened tube of snow lying along a log of radius r (up is the log's top)
        private static void SnowStrip(ModelBuilder b, Vec3 from, Vec3 to, float r, Vec3 up)
        {
            // Squash a round tube across the log's top: build it in a frame whose Y is up
            Vec3 axis = (to - from).Normalized();
            Vec3 side = Vec3.Cross(up, axis).Normalized();
            Vec3 squashedUp = up * 0.43f;
            Vec3 mid = (from + to) * 0.5f;
            float halfLength = (to - from).Length * 0.5f;

            b.Paint("snow", Snow);
            const int sides = 6;
            for (int i = 0; i < sides; i++)
            {
                float a0 = MathF.PI * 2f * i / sides;
                float a1 = MathF.PI * 2f * (i + 1) / sides;
                Vec3 d0 = (side * MathF.Cos(a0) + squashedUp * MathF.Sin(a0)) * (r * 0.7f);
                Vec3 d1 = (side * MathF.Cos(a1) + squashedUp * MathF.Sin(a1)) * (r * 0.7f);
                Vec3 p0 = mid - axis * halfLength, p1 = mid + axis * halfLength;
                Vec3 outward = d0 + d1;

                b.Triangle(p0 + d0, p1 + d0, p1 + d1, outward);
                b.Triangle(p0 + d0, p1 + d1, p0 + d1, outward);
                b.Triangle(p0, p0 + d0, p0 + d1, axis * -1f);
                b.Triangle(p1, p1 + d0, p1 + d1, axis);
            }
        }
    }
}
