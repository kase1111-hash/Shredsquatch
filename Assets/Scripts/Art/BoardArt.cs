using System;

namespace Shredsquatch.Art
{
    /// <summary>
    /// The snowboard: a top and a base that each show one picture, and the edge between them. In the
    /// Board socket's space: the nose along +Z, the top HalfThickness up. For now a plain plank of the
    /// right size.
    /// </summary>
    /// <remarks>
    /// Both pictures lie flat over the board's whole box, BoardWidth by BoardLength, their top at the
    /// nose. On the top u grows towards +X and on the base towards -X, so that each reads the right
    /// way round to somebody who looks at it. What lies outside the outline is cut off by the outline.
    /// </remarks>
    public static class BoardArt
    {
        /// <summary>The parts by name; each wears a material of GearLook's.</summary>
        public const string TopPart = "Top", BasePart = "Base", EdgePart = "Edge";

        public const float HalfLength = RiderProportions.BoardLength * 0.5f;
        public const float HalfThickness = RiderProportions.BoardThickness * 0.5f;

        private const float Half = RiderProportions.BoardWidth * 0.5f;

        // The parts' colours where they are not worn with GearLook's materials
        private static readonly ArtColor FaceColor = new ArtColor(0.1f, 0.1f, 0.15f);
        private static readonly ArtColor EdgeColor = new ArtColor(0.62f, 0.65f, 0.7f);

        /// <summary>Half the board's width at z metres ahead of its middle (0 past its ends).</summary>
        public static float HalfWidth(float z)
        {
            return MathF.Abs(z) <= HalfLength ? Half : 0f;
        }

        /// <summary>How far the board has bent up at z metres ahead of its middle.</summary>
        public static float Kick(float z)
        {
            return 0f;
        }

        /// <summary>Where a point of the top shows its picture.</summary>
        public static Vec2 TopUv(float x, float z)
        {
            return new Vec2(x / RiderProportions.BoardWidth + 0.5f, z / RiderProportions.BoardLength + 0.5f);
        }

        /// <summary>Where a point of the base shows its picture: seen from below, so the other way round.</summary>
        public static Vec2 BaseUv(float x, float z)
        {
            return new Vec2(0.5f - x / RiderProportions.BoardWidth, z / RiderProportions.BoardLength + 0.5f);
        }

        public static ArtModel Build()
        {
            var b = new ModelBuilder("Board");
            Vec3 tl = new Vec3(-Half, HalfThickness, HalfLength), tr = new Vec3(Half, HalfThickness, HalfLength);
            Vec3 bl = new Vec3(-Half, HalfThickness, -HalfLength), br = new Vec3(Half, HalfThickness, -HalfLength);

            b.Paint(TopPart, FaceColor, 0.45f);
            b.Triangle(bl, tl, tr, TopUv(bl.X, bl.Z), TopUv(tl.X, tl.Z), TopUv(tr.X, tr.Z));
            b.Triangle(bl, tr, br, TopUv(bl.X, bl.Z), TopUv(tr.X, tr.Z), TopUv(br.X, br.Z));

            Vec3 down = new Vec3(0f, -2f * HalfThickness, 0f);
            Vec3 utl = tl + down, utr = tr + down, ubl = bl + down, ubr = br + down;
            b.Paint(BasePart, FaceColor, 0.35f);
            b.Triangle(ubl, utr, utl, BaseUv(bl.X, bl.Z), BaseUv(tr.X, tr.Z), BaseUv(tl.X, tl.Z));
            b.Triangle(ubl, ubr, utr, BaseUv(bl.X, bl.Z), BaseUv(br.X, br.Z), BaseUv(tr.X, tr.Z));

            b.Paint(EdgePart, EdgeColor, 0.55f, 0.4f);
            Side(b, tl, tr, utr, utl, new Vec3(0f, 0f, 1f));
            Side(b, bl, br, ubr, ubl, new Vec3(0f, 0f, -1f));
            Side(b, tl, bl, ubl, utl, new Vec3(-1f, 0f, 0f));
            Side(b, tr, br, ubr, utr, new Vec3(1f, 0f, 0f));
            return b.Build();
        }

        private static void Side(ModelBuilder b, Vec3 p0, Vec3 p1, Vec3 p2, Vec3 p3, Vec3 outward)
        {
            b.Triangle(p0, p1, p2, outward);
            b.Triangle(p0, p2, p3, outward);
        }
    }
}
