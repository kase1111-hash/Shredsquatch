using System;
using System.Collections.Generic;

namespace Shredsquatch.Art
{
    /// <summary>
    /// The snowboard: a top and a base that each show one picture, and the steel edge between them. In
    /// the Board socket's space: the nose along +Z, the top HalfThickness up. Drawn in at the waist by
    /// its sidecut, widest just before the round nose and tail, which bend up and thin out.
    /// </summary>
    /// <remarks>
    /// Both pictures lie flat over the board's whole box, BoardWidth by BoardLength, their top at the
    /// nose. On the top u grows towards +X and on the base towards -X, so that each reads the right
    /// way round to somebody who looks at it. What lies outside the outline is cut off by the outline.
    /// The top's picture runs on down the sides to the steel, as on a board with a capped core. Between
    /// the bindings and up to where the ends bend, top and base lie where the plain block's did, which
    /// the pose, the tracks and the park's decks count on.
    /// </remarks>
    public static class BoardArt
    {
        /// <summary>The parts by name; each wears a material of GearLook's.</summary>
        public const string TopPart = "Top", BasePart = "Base", EdgePart = "Edge";

        public const float HalfLength = RiderProportions.BoardLength * 0.5f;
        public const float HalfThickness = RiderProportions.BoardThickness * 0.5f;

        // Half the width at the widest places and in the middle, and how far out the widest places are
        private const float TipHalf = RiderProportions.BoardWidth * 0.5f;
        private const float WaistHalf = 0.128f;
        private const float WidestAt = 0.6f;

        // The sidecut is a plain arc this far of the way out, and from there eases into the widest place
        private const float ArcShare = 0.85f;

        // The ends' outline: |x|^p + |z|^p is constant. 2 is round, more is blunter.
        private const float TipPower = 2.25f;

        // The ends leave the snow here and are this much higher at their very tips, and thinner by this
        private const float KickStart = 0.55f;
        private const float KickHeight = 0.06f;
        private const float TipThinner = 0.008f;

        // The side: the top is rounded off at its rim and falls to the steel
        private const float RimRound = 0.003f;
        private const float SideLean = 0.005f;
        private const float SteelHeight = 0.0045f;
        private const float SteelUnder = 0.0035f;

        // Rows along the board: up to the widest place, and then round each end
        private const int FlatRows = 5;
        private const int KickRows = 2;
        private const int TipRows = 9;

        // The parts' colours where they are not worn with GearLook's materials
        private static readonly ArtColor FaceColor = new ArtColor(0.1f, 0.1f, 0.15f);
        private static readonly ArtColor EdgeColor = new ArtColor(0.62f, 0.65f, 0.7f);

        /// <summary>Half the board's width at z metres ahead of its middle (0 past its ends).</summary>
        public static float HalfWidth(float z)
        {
            z = MathF.Abs(z);
            if (z >= HalfLength) return 0f;
            if (z >= WidestAt)
            {
                float t = (z - WidestAt) / (HalfLength - WidestAt);
                return TipHalf * MathF.Pow(1f - MathF.Pow(t, TipPower), 1f / TipPower);
            }

            float s = z / WidestAt;
            float share;
            if (s <= ArcShare)
            {
                share = s * s;
            }
            else
            {
                // From the arc's own height and slope to the full width with no slope left
                float t = (s - ArcShare) / (1f - ArcShare), from = ArcShare * ArcShare, slope = 2f * ArcShare * (1f - ArcShare);
                float t2 = t * t, t3 = t2 * t;
                share = (2f * t3 - 3f * t2 + 1f) * from + (t3 - 2f * t2 + t) * slope + (3f * t2 - 2f * t3);
            }
            return WaistHalf + (TipHalf - WaistHalf) * share;
        }

        /// <summary>How far the board has bent up at z metres ahead of its middle.</summary>
        public static float Kick(float z)
        {
            float t = (MathF.Abs(z) - KickStart) / (HalfLength - KickStart);
            return t <= 0f ? 0f : KickHeight * t * t;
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
            List<Vec2> outline = Outline();

            // The side's profile from the top's rim down and under: how far in from the outline, how high
            Vec3[] rim = Line(outline, SideLean + RimRound, 1f, 0f);
            Vec3[] shoulder = Line(outline, SideLean, 1f, -RimRound);
            Vec3[] steel = Line(outline, 0f, 0f, SteelHeight);
            Vec3[] corner = Line(outline, 0f, 0f, 0f);
            Vec3[] inner = Line(outline, SteelUnder, 0f, 0f);

            var b = new ModelBuilder("Board");
            b.Paint(TopPart, FaceColor, 0.45f).Soft(50f);
            Lid(b, rim, true);
            Side(b, shoulder, rim);
            Side(b, steel, shoulder);

            b.Paint(BasePart, FaceColor, 0.35f).Soft(50f);
            Lid(b, inner, false);

            b.Paint(EdgePart, EdgeColor, 0.55f, 0.4f).Soft(50f);
            ArtSheet.Strip(b, corner, steel, true);
            ArtSheet.Strip(b, inner, corner, true);
            return b.Build();
        }

        // The right half from the tail's tip to the nose's, both tips included, then the left half back
        // again: the way round that runs from left to right for somebody looking at the board's side
        private static List<Vec2> Outline()
        {
            var right = new List<Vec2> { new Vec2(0f, HalfLength) };
            for (int i = 1; i <= TipRows; i++)
            {
                // Even steps round the corner, not along the board, where the tip would be left square
                float a = MathF.PI * 0.5f * (1f - (float)i / TipRows);
                right.Add(new Vec2(TipHalf * MathF.Pow(MathF.Cos(a), 2f / TipPower),
                    WidestAt + (HalfLength - WidestAt) * MathF.Pow(MathF.Sin(a), 2f / TipPower)));
            }
            for (int i = 1; i < KickRows; i++) AddRow(right, WidestAt + (KickStart - 0.05f - WidestAt) * i / KickRows);
            for (int i = 0; i <= FlatRows; i++) AddRow(right, (KickStart - 0.05f) * (1f - (float)i / FlatRows));

            var outline = new List<Vec2>();
            for (int i = 0; i < right.Count; i++) outline.Add(new Vec2(right[i].X, -right[i].Y));
            for (int i = right.Count - 2; i >= 0; i--) outline.Add(right[i]);
            int half = outline.Count;
            for (int i = half - 2; i >= 1; i--) outline.Add(new Vec2(-outline[i].X, outline[i].Y));
            return outline;
        }

        private static void AddRow(List<Vec2> rows, float z) => rows.Add(new Vec2(HalfWidth(z), z));

        // The outline drawn in by so much, at the base's height (0) or the top's (1) and up metres from it
        private static Vec3[] Line(List<Vec2> outline, float drawnIn, float atTop, float up)
        {
            int count = outline.Count;
            var line = new Vec3[count];
            for (int i = 0; i < count; i++)
            {
                Vec2 p = outline[i], before = outline[(i + count - 1) % count], after = outline[(i + 1) % count];
                float dx = after.X - before.X, dz = after.Y - before.Y, length = MathF.Sqrt(dx * dx + dz * dz);
                float x = p.X - drawnIn * dz / length, z = p.Y + drawnIn * dx / length;

                float bent = MathF.Max(0f, (MathF.Abs(z) - KickStart) / (HalfLength - KickStart));
                float thickness = 2f * HalfThickness - TipThinner * bent * (2f - bent);
                line[i] = new Vec3(x, Kick(z) - HalfThickness + thickness * atTop + up, z);
            }
            return line;
        }

        // A face from rim to rim: each row's right point to the left point across from it
        private static void Lid(ModelBuilder b, Vec3[] rim, bool top)
        {
            int count = rim.Length, half = count / 2;
            for (int i = 0; i < half; i++)
            {
                Vec3 r0 = rim[i], r1 = rim[i + 1], l0 = rim[(count - i) % count], l1 = rim[count - i - 1];
                if (top)
                {
                    TopFace(b, l0, l1, r1);
                    TopFace(b, l0, r1, r0);
                }
                else
                {
                    BaseFace(b, l0, r1, l1);
                    BaseFace(b, l0, r0, r1);
                }
            }
        }

        private static void Side(ModelBuilder b, Vec3[] low, Vec3[] high)
        {
            for (int i = 0; i < low.Length; i++)
            {
                int k = (i + 1) % low.Length;
                TopFace(b, low[i], high[i], high[k]);
                TopFace(b, low[i], high[k], low[k]);
            }
        }

        private static void TopFace(ModelBuilder b, Vec3 p, Vec3 q, Vec3 r)
        {
            b.Triangle(p, q, r, TopUv(p.X, p.Z), TopUv(q.X, q.Z), TopUv(r.X, r.Z));
        }

        private static void BaseFace(ModelBuilder b, Vec3 p, Vec3 q, Vec3 r)
        {
            b.Triangle(p, q, r, BaseUv(p.X, p.Z), BaseUv(q.X, q.Z), BaseUv(r.X, r.Z));
        }
    }
}
