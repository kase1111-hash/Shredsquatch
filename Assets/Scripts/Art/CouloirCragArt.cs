using System;
using System.Collections.Generic;
using Shredsquatch.Terrain;

namespace Shredsquatch.Art
{
    /// <summary>
    /// The couloir's upper rock: the faces above the ledges and the fins along the ridges, only ever seen
    /// from the floor far below. A strip of broken facets instead of RockFaceArt's blocks and beds, for a
    /// quarter of its triangles: a lower band that stands out, snow on its shoulder, an upper band set back,
    /// and the snow on top, or a ragged row of rock teeth standing through it. Adds to a face as built, in
    /// parts of RockFaceArt's names. Every vertex hangs on the wall and the place down the course, so the
    /// strips two chunks draw of one wall share their seam.
    /// </summary>
    public static class CouloirCragArt
    {
        /// <summary>The facets stand out of the face's line by at most this much (m), and never back behind it.</summary>
        public const float Relief = 1.8f;

        /// <summary>The teeth of a fin stand at most this high (m) over its snow.</summary>
        public const float Teeth = 2.6f;

        public const int SaltCouloirCrag = 317;

        private const float Sink = 1f;              // the rock reaches this far under the snow at its foot
        private const float CapThickness = 0.6f;
        private const float ToothBack = 2.2f;       // a tooth leans back into the snow over this far (m)

        private struct Column
        {
            public Vec3 Foot, Shoulder, Step, Top, Edge, Back, Tooth, Heel;
            public Vec3 Up;
        }

        /// <summary>
        /// Adds the strip along spec's line. wall tells walls apart, so no two are alike; teeth breaks the
        /// edge; spec.Light leaves the shoulder and the snow's own edge out.
        /// </summary>
        public static void Add(RockFaceSpec spec, int wall, bool teeth, RockFaceArt.Built into)
        {
            if (spec == null || into == null || into.Model == null || spec.Line.Count < 2) return;
            ArtPart rock = Part(into.Model, RockFaceArt.RockPart, spec.Rock, 0.1f);
            ArtPart dark = Part(into.Model, RockFaceArt.DarkPart, spec.Rock.Scaled(0.7f), 0.1f);
            ArtPart snow = Part(into.Model, GroundScatter.SnowPart, new ArtColor(0.95f, 0.97f, 1.00f), 0.3f);

            for (int i = 0; i + 1 < spec.Line.Count; i++)
            {
                if (!spec.Line[i].Draw) continue;
                Column a = At(spec, i, wall, teeth), b = At(spec, i + 1, wall, teeth);
                Vec3 outward = Out(spec, i, i + 1);

                // One panel in five is of the darker rock
                ArtPart face = Pick(spec, i, wall, 5) < 0.2 ? dark : rock;
                if (spec.Light)
                {
                    Quad(face, a.Foot, b.Foot, teeth ? b.Top : b.Edge, teeth ? a.Top : a.Edge, outward);
                }
                else
                {
                    Quad(rock, a.Foot, b.Foot, b.Shoulder, a.Shoulder, outward);
                    Quad(face, a.Step, b.Step, b.Top, a.Top, outward);
                    Quad(snow, a.Shoulder, b.Shoulder, b.Step, a.Step, Vec3.Up);
                }

                Smooth(snow, a.Back, a.Edge, b.Edge, a.Up, a.Up, b.Up);
                Smooth(snow, a.Back, b.Edge, b.Back, a.Up, b.Up, b.Up);
                if (teeth)
                {
                    Quad(rock, a.Top, b.Top, b.Tooth, a.Tooth, outward);
                    Quad(dark, a.Heel, b.Heel, b.Tooth, a.Tooth, outward * -1f + Vec3.Up);
                }
                else if (!spec.Light)
                {
                    Quad(snow, a.Top, b.Top, b.Edge, a.Edge, outward);
                }

                Face(null, into.Cap, a.Back, a.Edge, b.Edge, Vec3.Up);
                Face(null, into.Cap, a.Back, b.Edge, b.Back, Vec3.Up);
            }
        }

        private static ArtPart Part(ArtModel model, string name, ArtColor color, float smoothness)
        {
            for (int i = 0; i < model.Parts.Count; i++)
            {
                if (model.Parts[i].Name == name) return model.Parts[i];
            }
            var part = new ArtPart { Name = name, Color = color, Smoothness = smoothness, Texture = name == GroundScatter.SnowPart ? ArtTexture.None : ArtTexture.Rock };
            model.Parts.Add(part);
            return part;
        }

        private static Column At(RockFaceSpec spec, int i, int wall, bool teeth)
        {
            RockFaceSpec.Point p = spec.Line[i];
            bool tip = i == 0 && spec.ClosedStart, tail = i == spec.Line.Count - 1 && spec.ClosedEnd;

            // Where a ridge comes to a point its two sides meet: the same corner for both
            Vec3 way = tip ? new Vec3(0f, 0f, -1f) : (tail ? new Vec3(0f, 0f, 1f) : Out(spec, Math.Max(0, i - 1), Math.Min(spec.Line.Count - 1, i + 1)));
            float low = tip || tail ? 0.6f : Relief * (0.35f + 0.65f * (float)Pick(spec, i, wall, 0));
            float high = tip || tail ? 0.3f : Relief * 0.5f * (float)Pick(spec, i, wall, 1);
            float share = 0.35f + 0.35f * (float)Pick(spec, i, wall, 2);
            float height = Math.Max(0.5f, p.LipY - p.FootY);

            Vec3 On(float depth, float y) => new Vec3(p.X + way.X * depth, y, p.Z + way.Z * depth);
            var c = new Column
            {
                Foot = On(low, p.FootY - Sink),
                Shoulder = On(low * 0.85f, p.FootY + share * height),
                Step = On(high * 0.6f, p.FootY + share * height + 0.5f),
                Top = On(high, p.LipY - CapThickness),
                Edge = On(high, p.LipY),
                Back = new Vec3(p.BackX, p.BackY, p.BackZ)
            };

            Vec3 side = c.Back - c.Edge;
            float run = MathF.Sqrt(side.X * side.X + side.Z * side.Z);
            c.Up = run > 0.5f ? new Vec3(-side.X * side.Y / (run * run), 1f, -side.Z * side.Y / (run * run)).Normalized() : Vec3.Up;
            if (teeth)
            {
                double bite = Pick(spec, i, wall, 3);
                float tall = tip || tail ? 0f : Teeth * (float)(bite * bite);
                c.Tooth = On(high * 0.7f, p.LipY + tall);
                float back = run > 0.1f ? Math.Min(1f, ToothBack / run) : 0f;
                c.Heel = c.Edge + side * back + Vec3.Up * -0.1f;
            }
            return c;
        }

        private static double Pick(RockFaceSpec spec, int i, int wall, int use)
        {
            int z = (int)Math.Round((spec.OriginZ + spec.Line[i].Z) * 2);
            return TerrainFeatures.U01(spec.Seed, unchecked(wall * 8 + use), z, SaltCouloirCrag);
        }

        // Straight out of the wall between two of its points
        private static Vec3 Out(RockFaceSpec spec, int i, int j)
        {
            float turn = spec.Flip ? 1f : -1f;
            float dx = spec.Line[j].X - spec.Line[i].X, dz = spec.Line[j].Z - spec.Line[i].Z;
            return new Vec3(turn * dz, 0f, -turn * dx).Normalized();
        }

        private static void Quad(ArtPart part, Vec3 a, Vec3 b, Vec3 c, Vec3 d, Vec3 outward)
        {
            Face(part, null, a, b, c, outward);
            Face(part, null, a, c, d, outward);
        }

        private static void Face(ArtPart part, List<Vec3> solid, Vec3 a, Vec3 b, Vec3 c, Vec3 outward)
        {
            Vec3 normal = Vec3.Cross(b - a, c - a);
            if (normal.Length < 1e-4f) return;
            bool flip = Vec3.Dot(normal, outward) < 0f;
            normal = normal.Normalized() * (flip ? -1f : 1f);
            Vec3 second = flip ? c : b, third = flip ? b : c;
            if (part != null)
            {
                part.Vertices.Add(a);
                part.Vertices.Add(second);
                part.Vertices.Add(third);
                for (int k = 0; k < 3; k++) part.Normals.Add(normal);
            }
            if (solid != null)
            {
                solid.Add(a);
                solid.Add(second);
                solid.Add(third);
            }
        }

        private static void Smooth(ArtPart part, Vec3 a, Vec3 b, Vec3 c, Vec3 na, Vec3 nb, Vec3 nc)
        {
            Vec3 normal = Vec3.Cross(b - a, c - a);
            if (normal.Length < 1e-4f) return;
            bool flip = normal.Y < 0f;
            part.Vertices.Add(a);
            part.Vertices.Add(flip ? c : b);
            part.Vertices.Add(flip ? b : c);
            part.Normals.Add(na);
            part.Normals.Add(flip ? nc : nb);
            part.Normals.Add(flip ? nb : nc);
        }
    }
}
