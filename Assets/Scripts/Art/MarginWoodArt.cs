using System;

namespace Shredsquatch.Art
{
    /// <summary>
    /// What is left where the run was cut through the forest: tree stumps with a pale cut top
    /// under a cap of snow, and logs lying half sunk in the snow with a strip of snow along their
    /// top. Brown bark and pale cut wood along the margin between a groomed run and its forest.
    ///
    /// Each variant is built once and kept, standing on its own origin (the snow under its
    /// middle, y up): a stump upright, a log lying along z. GroundItemsLayout copies them into a
    /// chunk's model, turned and tilted to the snow, with the box it makes solid (SolidCentre,
    /// SolidHalf: centre and half size in the piece's own space). Bark and cut wood are the tree
    /// art's own colours (ArtLibrary), so they share its materials.
    /// </summary>
    public static class MarginWoodArt
    {
        public const int StumpVariants = 6;
        public const int LogVariants = 6;

        /// <summary>Part names (the snow is GroundScatter.SnowPart, drawn with the terrain's snow).</summary>
        public const string BarkPart = "ItemBark";
        public const string CutPart = "ItemCutWood";

        /// <summary>Bark brown: the tree trunks', and here also the fence posts' and the outcrops' earth.</summary>
        public static readonly ArtColor BarkColor = new ArtColor(0.34f, 0.24f, 0.16f);

        /// <summary>A fresh cut: the tree art's cut wood.</summary>
        public static readonly ArtColor CutColor = new ArtColor(0.78f, 0.62f, 0.42f);

        private static readonly ArtColor SnowColor = new ArtColor(0.95f, 0.97f, 1.00f);

        private const int Sides = 7;
        private const float StumpFlare = 1.12f;     // the base spreads this much wider than the cut
        private const float StumpFoot = 0.12f;      // and runs this far down into the snow
        private const float LogTaper = 0.9f;        // the top end's radius, of the butt's
        private const float LogAxis = 0.8f;         // the axis lies this many radii above the snow
        private const float SnowStrip = 0.05f;      // how high the strip of snow on a log stands
        private const float ColliderSink = 0.3f;    // a box reaches this far down into the snow

        /// <summary>A stump: Radius is how far it reaches across the snow, Top the height of its cut.</summary>
        public sealed class Stump
        {
            public ArtModel Model;
            public float Radius;
            public float Top;
            public Vec3 SolidCentre;
            public Vec3 SolidHalf;
        }

        /// <summary>
        /// A log lying along z: HalfLength and HalfWidth bound it across the snow, Top is how high
        /// its snow stands.
        /// </summary>
        public sealed class Log
        {
            public ArtModel Model;
            public float HalfLength;
            public float HalfWidth;
            public float Top;
            public Vec3 SolidCentre;
            public Vec3 SolidHalf;
        }

        private static Stump[] _stumps;
        private static Log[] _logs;

        /// <summary>Stump variant (wrapped into 0 to StumpVariants - 1), built on first use and kept.</summary>
        public static Stump GetStump(int variant)
        {
            Stump[] stumps = _stumps;
            if (stumps == null)
            {
                stumps = new Stump[StumpVariants];
                for (int i = 0; i < StumpVariants; i++) stumps[i] = BuildStump(i);
                _stumps = stumps;
            }
            return stumps[Wrap(variant, StumpVariants)];
        }

        /// <summary>Log variant (wrapped into 0 to LogVariants - 1), built on first use and kept.</summary>
        public static Log GetLog(int variant)
        {
            Log[] logs = _logs;
            if (logs == null)
            {
                logs = new Log[LogVariants];
                for (int i = 0; i < LogVariants; i++) logs[i] = BuildLog(i);
                _logs = logs;
            }
            return logs[Wrap(variant, LogVariants)];
        }

        private static int Wrap(int variant, int count)
        {
            int index = variant % count;
            return index < 0 ? index + count : index;
        }

        /// <summary>
        /// A seven-sided stump, flared at its foot, with a flat cut top in cut wood and a low,
        /// lumpy cap of snow on it. 39 triangles.
        /// </summary>
        private static Stump BuildStump(int variant)
        {
            var random = new ArtRandom(6007 + variant * 331);
            float radius = 0.26f + 0.14f * ((variant + random.Range(0.1f, 0.9f)) / StumpVariants);
            float top = random.Range(0.35f, 0.65f);
            float start = random.Range(0f, 360f) * (MathF.PI / 180f);

            var b = new ModelBuilder("Stump" + variant);
            var foot = new Vec3[Sides];
            var rim = new Vec3[Sides];
            for (int k = 0; k < Sides; k++)
            {
                float a = start + k * (2f * MathF.PI / Sides);
                float c = MathF.Cos(a), s = MathF.Sin(a);
                foot[k] = new Vec3(c * radius * StumpFlare, -StumpFoot, s * radius * StumpFlare);
                rim[k] = new Vec3(c * radius, top, s * radius);
            }

            b.Paint(BarkPart, BarkColor).Texture(ArtTexture.Bark);
            b.Grain(0f, 1f, 0f);
            Band(b, foot, rim, Vec3.Zero, Vec3.Zero);
            b.GrainAsDrawn();

            b.Paint(CutPart, CutColor);
            Fan(b, rim, Vec3.Up);

            b.Paint(GroundScatter.SnowPart, SnowColor, 0.3f);
            b.Push()
                .Translate(random.Range(-0.04f, 0.04f), top + radius * 0.1f, random.Range(-0.04f, 0.04f))
                .Scale(1f, 0.32f, 1f)
                .Ball(radius * 0.72f, 0, 0.2f, 40 + variant)
                .Pop();

            ArtModel model = b.Build();
            float half = radius * 0.95f;
            return new Stump
            {
                Model = model,
                Radius = Reach(model),
                Top = top,
                SolidCentre = new Vec3(0f, (top - ColliderSink) * 0.5f, 0f),
                SolidHalf = new Vec3(half, (top + ColliderSink) * 0.5f, half)
            };
        }

        /// <summary>
        /// A seven-sided log along z, tapering to its top end, its axis LogAxis radii above the
        /// snow (so its underside is sunk), a flat face on top with a strip of snow along it and
        /// cut-wood ends. 30 triangles.
        /// </summary>
        private static Log BuildLog(int variant)
        {
            var random = new ArtRandom(7013 + variant * 457);
            float length = 2.6f + 1.8f * ((variant + random.Range(0.1f, 0.9f)) / LogVariants);
            float radius = random.Range(0.2f, 0.3f);
            float half = length * 0.5f;
            float axis = radius * LogAxis;

            var b = new ModelBuilder("Log" + variant);
            var butt = new Vec3[Sides];
            var tip = new Vec3[Sides];
            for (int k = 0; k < Sides; k++)
            {
                // A corner straight down, so the top is a flat face
                float a = -MathF.PI * 0.5f + k * (2f * MathF.PI / Sides);
                float c = MathF.Cos(a), s = MathF.Sin(a);
                butt[k] = new Vec3(c * radius, axis + s * radius, -half);
                tip[k] = new Vec3(c * radius * LogTaper, axis + s * radius * LogTaper, half);
            }

            b.Paint(BarkPart, BarkColor).Texture(ArtTexture.Bark);
            b.Grain(0f, 0f, 1f);
            Band(b, butt, tip, new Vec3(0f, axis, -half), new Vec3(0f, axis, half));
            b.GrainAsDrawn();

            b.Paint(CutPart, CutColor);
            Fan(b, butt, new Vec3(0f, 0f, -1f));
            Fan(b, tip, new Vec3(0f, 0f, 1f));

            // The flat top face (between corners 3 and 4) is at sin(64.3 degrees) of the radius
            float face = MathF.Sin(MathF.PI * 0.5f - MathF.PI / Sides);
            float stripFrom = -half * 0.86f, stripTo = half * 0.86f;
            float r0 = radius * (1f + (LogTaper - 1f) * (stripFrom + half) / length);
            float r1 = radius * (1f + (LogTaper - 1f) * (stripTo + half) / length);
            b.Paint(GroundScatter.SnowPart, SnowColor, 0.3f);
            Roof(b, axis + face * r0 - 0.005f, axis + face * r1 - 0.005f, r0 * 0.36f, r1 * 0.36f, stripFrom, stripTo);

            ArtModel model = b.Build();
            model.Bounds(out Vec3 min, out Vec3 max);
            float barkTop = axis + radius;
            return new Log
            {
                Model = model,
                HalfLength = Math.Max(-min.Z, max.Z),
                HalfWidth = Math.Max(-min.X, max.X),
                Top = max.Y,
                SolidCentre = new Vec3(0f, (barkTop - ColliderSink) * 0.5f, 0f),
                SolidHalf = new Vec3(radius * 0.9f, (barkTop + ColliderSink) * 0.5f, half * 0.95f)
            };
        }

        // The sides between two rings of corners (a tube without ends). Each face faces away from
        // the line through the rings' centres, from and to (from == to: the y axis).
        private static void Band(ModelBuilder b, Vec3[] from, Vec3[] to, Vec3 fromCentre, Vec3 toCentre)
        {
            bool upright = fromCentre.X == toCentre.X && fromCentre.Y == toCentre.Y && fromCentre.Z == toCentre.Z;
            for (int k = 0; k < from.Length; k++)
            {
                int n = (k + 1) % from.Length;
                Vec3 mid = (from[k] + from[n] + to[k] + to[n]) * 0.25f;
                Vec3 outward = upright
                    ? new Vec3(mid.X, 0f, mid.Z)
                    : mid - Vec3.Lerp(fromCentre, toCentre, 0.5f);
                b.Triangle(from[k], from[n], to[n], outward);
                b.Triangle(from[k], to[n], to[k], outward);
            }
        }

        // A flat polygon over a ring of corners, facing outward
        private static void Fan(ModelBuilder b, Vec3[] ring, Vec3 outward)
        {
            for (int k = 1; k < ring.Length - 1; k++) b.Triangle(ring[0], ring[k], ring[k + 1], outward);
        }

        // A low ridge of snow along z, from base heights y0 to y1 and half widths w0 to w1
        private static void Roof(ModelBuilder b, float y0, float y1, float w0, float w1, float z0, float z1)
        {
            var left0 = new Vec3(-w0, y0, z0);
            var right0 = new Vec3(w0, y0, z0);
            var ridge0 = new Vec3(0f, y0 + SnowStrip, z0);
            var left1 = new Vec3(-w1, y1, z1);
            var right1 = new Vec3(w1, y1, z1);
            var ridge1 = new Vec3(0f, y1 + SnowStrip, z1);

            b.Triangle(left0, ridge0, ridge1, new Vec3(-1f, 1f, 0f));
            b.Triangle(left0, ridge1, left1, new Vec3(-1f, 1f, 0f));
            b.Triangle(right0, ridge1, ridge0, new Vec3(1f, 1f, 0f));
            b.Triangle(right0, right1, ridge1, new Vec3(1f, 1f, 0f));
            b.Triangle(left0, right0, ridge0, new Vec3(0f, 0f, -1f));
            b.Triangle(left1, right1, ridge1, new Vec3(0f, 0f, 1f));
        }

        // How far a model reaches across the snow from its own origin
        private static float Reach(ArtModel model)
        {
            float reach = 0f;
            for (int p = 0; p < model.Parts.Count; p++)
            {
                var vertices = model.Parts[p].Vertices;
                for (int i = 0; i < vertices.Count; i++)
                {
                    float d = MathF.Sqrt(vertices[i].X * vertices[i].X + vertices[i].Z * vertices[i].Z);
                    if (d > reach) reach = d;
                }
            }
            return reach;
        }
    }
}
