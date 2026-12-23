using System;

namespace Shredsquatch.Art
{
    /// <summary>
    /// A split-rail wooden fence, the kind that runs along a meadow, for the open runs: a squared
    /// post every SpanLength metres and two split rails between them, three-sided as split rails
    /// are, with a thin strip of snow along the top rail. The models carry no collider: FenceSolids makes
    /// a fence of them solid.
    ///
    /// Two models, built once and kept, standing on their own origin (the snow at the post's
    /// foot, y up): a span (a post and the rails from it to the next post, along z) and a lone
    /// post (the end of a stretch). GroundItemsLayout copies them into a chunk's model, the span
    /// sheared to run from one post's foot to the next, so the rails follow the snow down the
    /// slope while the posts stay upright. The posts share the bark's material
    /// (MarginWoodArt.BarkColor); the rails are the ranch fence's wood (ArtLibrary).
    /// </summary>
    public static class RailFenceArt
    {
        /// <summary>Part names (the snow is GroundScatter.SnowPart, drawn with the terrain's snow).</summary>
        public const string RailPart = "FenceRail";
        public const string PostPart = MarginWoodArt.BarkPart;

        /// <summary>From one post to the next (m).</summary>
        public const float SpanLength = 3f;

        /// <summary>How high the posts stand and the rails run above the snow (m).</summary>
        public const float PostHeight = 1.1f;
        public const float LowRail = 0.48f;
        public const float HighRail = 0.90f;

        private const float PostWidth = 0.15f;
        private const float PostTopWidth = 0.12f;
        private const float PostFoot = 0.15f;       // how far a post goes down into the snow
        private const float RailRadius = 0.06f;
        private const float RailOverlap = 0.04f;    // the rails run this far into the posts at each end
        private const float SnowWidth = 0.09f;
        private const float SnowHeight = 0.04f;

        private static readonly ArtColor RailColor = new ArtColor(0.46f, 0.32f, 0.20f);
        private static readonly ArtColor SnowColor = new ArtColor(0.95f, 0.97f, 1.00f);

        private static ArtModel _span;
        private static ArtModel _post;

        /// <summary>A post and the two rails from it to the next post SpanLength along z. 28 triangles.</summary>
        public static ArtModel Span()
        {
            ArtModel span = _span;
            if (span == null)
            {
                var b = new ModelBuilder("RailFenceSpan");
                Post(b);

                b.Paint(RailPart, RailColor).Texture(ArtTexture.Wood);
                Rail(b, LowRail);
                Rail(b, HighRail);

                // A strip of snow along the top rail's flat upper face
                float face = HighRail + RailRadius * 0.5f;
                b.Paint(GroundScatter.SnowPart, SnowColor, 0.3f);
                Ridge(b, face - 0.005f, SnowWidth * 0.5f, SnowHeight, PostWidth * 0.5f, SpanLength - PostWidth * 0.5f);

                span = b.Build();
                _span = span;
            }
            return span;
        }

        /// <summary>A post on its own, the last of a stretch. 10 triangles.</summary>
        public static ArtModel LonePost()
        {
            ArtModel post = _post;
            if (post == null)
            {
                var b = new ModelBuilder("RailFencePost");
                Post(b);
                post = b.Build();
                _post = post;
            }
            return post;
        }

        // A squared post, a little narrower at its top, its foot in the snow (no underside: never seen)
        private static void Post(ModelBuilder b)
        {
            b.Paint(PostPart, MarginWoodArt.BarkColor).Texture(ArtTexture.Bark);

            float x = PostWidth * 0.5f, tx = PostTopWidth * 0.5f;
            float y0 = -PostFoot, y1 = PostHeight;
            var b00 = new Vec3(-x, y0, -x);
            var b10 = new Vec3(x, y0, -x);
            var b11 = new Vec3(x, y0, x);
            var b01 = new Vec3(-x, y0, x);
            var t00 = new Vec3(-tx, y1, -tx);
            var t10 = new Vec3(tx, y1, -tx);
            var t11 = new Vec3(tx, y1, tx);
            var t01 = new Vec3(-tx, y1, tx);

            b.Grain(0f, 1f, 0f);
            Quad(b, b00, b10, t10, t00, new Vec3(0f, 0f, -1f));
            Quad(b, b10, b11, t11, t10, new Vec3(1f, 0f, 0f));
            Quad(b, b11, b01, t01, t11, new Vec3(0f, 0f, 1f));
            Quad(b, b01, b00, t00, t01, new Vec3(-1f, 0f, 0f));
            Quad(b, t00, t10, t11, t01, Vec3.Up);
            b.GrainAsDrawn();
        }

        // A three-sided split rail along z at height y: one corner down, so its upper face is flat
        private static void Rail(ModelBuilder b, float y)
        {
            float z0 = -RailOverlap, z1 = SpanLength + RailOverlap;
            float c = MathF.Cos(MathF.PI / 6f) * RailRadius, s = MathF.Sin(MathF.PI / 6f) * RailRadius;
            var down = new Vec3(0f, y - RailRadius, 0f);
            var right = new Vec3(c, y + s, 0f);
            var left = new Vec3(-c, y + s, 0f);
            var along = new Vec3(0f, 0f, z1 - z0);
            var start = new Vec3(0f, 0f, z0);

            b.Grain(0f, 0f, 1f);
            Quad(b, start + left, start + right, start + right + along, start + left + along, Vec3.Up);
            Quad(b, start + right, start + down, start + down + along, start + right + along, new Vec3(1f, -1f, 0f));
            Quad(b, start + down, start + left, start + left + along, start + down + along, new Vec3(-1f, -1f, 0f));
            b.GrainAsDrawn();
        }

        // A low ridge along z, from z0 to z1, on a face at height y
        private static void Ridge(ModelBuilder b, float y, float halfWidth, float height, float z0, float z1)
        {
            var left0 = new Vec3(-halfWidth, y, z0);
            var right0 = new Vec3(halfWidth, y, z0);
            var top0 = new Vec3(0f, y + height, z0);
            var left1 = new Vec3(-halfWidth, y, z1);
            var right1 = new Vec3(halfWidth, y, z1);
            var top1 = new Vec3(0f, y + height, z1);

            Quad(b, left0, top0, top1, left1, new Vec3(-1f, 1f, 0f));
            Quad(b, right0, right1, top1, top0, new Vec3(1f, 1f, 0f));
            b.Triangle(left0, right0, top0, new Vec3(0f, 0f, -1f));
            b.Triangle(left1, right1, top1, new Vec3(0f, 0f, 1f));
        }

        private static void Quad(ModelBuilder b, Vec3 a, Vec3 c1, Vec3 c2, Vec3 d, Vec3 outward)
        {
            b.Triangle(a, c1, c2, outward);
            b.Triangle(a, c2, d, outward);
        }
    }
}
