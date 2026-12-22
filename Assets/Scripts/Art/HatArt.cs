using System;
using Shredsquatch.Core;

namespace Shredsquatch.Art
{
    /// <summary>
    /// The hats, in the Head socket's space: the middle of the head, facing +Z. A hat is its crown, and
    /// where it has them a pom-pom and two braids, which are models of their own because they swing
    /// (HatBounce). Every part wears one of GearLook's materials: Hat and HatTrim are knit and ribbed in
    /// the two colours the player picks, HatPom is tufted in the second, Shell is the helmet's.
    /// </summary>
    /// <remarks>
    /// In the chase view the back of a hat is some forty pixels wide, so everything that is to say "knit"
    /// there is in the shape: a rolled cuff that stands off the crown, cords round it, a row of points in
    /// the other colour. The stitches are laid by hand (HatArt.Knit.cs), one tile's stitches to so many
    /// sides, so that a cord of the shape is a cord of the picture.
    /// </remarks>
    public static partial class HatArt
    {
        /// <summary>The parts by name.</summary>
        public const string HatPart = "Hat", TrimPart = "HatTrim", ShellPart = "Shell", PomPart = "HatPom";

        /// <summary>Most triangles a hat may have, its pom-pom and braids included.</summary>
        public const int TriangleBudget = 900;

        // Every hat sits a little back on the head: over the goggles in front, over the nape behind
        private const float Tilt = 11f;
        private const float SeatY = 0.004f;
        private const float SeatZ = -0.004f;

        private const float KnitCrease = 70f;

        /// <summary>The hat without what swings on it. OutfitsOwn is none of them: an empty model.</summary>
        public static ArtModel Build(HatStyle style)
        {
            return Build(style, Main, Trim);
        }

        /// <summary>The same in two colours of its own, for whoever does not wear it with GearLook's materials.</summary>
        public static ArtModel Build(HatStyle style, ArtColor main, ArtColor trim)
        {
            var wool = new Wool(new ModelBuilder("Hat" + style), main, trim);
            Seat(wool.B);
            switch (style)
            {
                case HatStyle.Bobble: Bobble(wool); break;
                case HatStyle.EarFlap: EarFlap(wool); break;
                case HatStyle.CuffBeanie: CuffBeanie(wool); break;
                case HatStyle.Slouch: Slouch(wool); break;
                case HatStyle.Striped: Striped(wool); break;
                case HatStyle.Trapper: Trapper(wool); break;
                case HatStyle.Helmet: Helmet(wool); break;
            }
            return wool.B.Build();
        }

        /// <summary>The pom-pom round its own middle; null for a hat without one.</summary>
        public static ArtModel Pom(HatStyle style)
        {
            return Pom(style, Trim);
        }

        /// <summary>The pom-pom in a colour of its own.</summary>
        public static ArtModel Pom(HatStyle style, ArtColor color)
        {
            float radius = PomRadius(style);
            if (radius <= 0f) return null;

            var b = new ModelBuilder("HatPom" + style);
            b.Paint(PomPart, color).Soft(180f).Texture(ArtTexture.Fleece);
            b.Push().RotateX(-Tilt).Scale(1.04f, 0.95f, 1.04f);
            Tufts(b, radius);
            b.Pop();
            ArtModel pom = b.Build();
            foreach (ArtPart part in pom.Parts) HoldNormals(part);
            return pom;
        }

        // Wool is lit as one soft ball: every normal is the mean of all round it. Where that would light a
        // tuft's side from behind, the normal is turned back towards the side it is on.
        private static void HoldNormals(ArtPart part)
        {
            const float Least = 0.55f;
            for (int i = 0; i < part.Vertices.Count; i++)
            {
                int first = i - i % 3;
                Vec3 a = part.Vertices[first];
                Vec3 side = Vec3.Cross(part.Vertices[first + 1] - a, part.Vertices[first + 2] - a).Normalized();
                Vec3 normal = part.Normals[i];
                while (Vec3.Dot(normal, side) < Least) normal = (normal + side * 0.1f).Normalized();
                part.Normals[i] = normal;
            }
        }

        /// <summary>Both braids in one model, hanging from TiesAnchor; null for a hat without them.</summary>
        public static ArtModel Ties(HatStyle style)
        {
            return Ties(style, Main, Trim);
        }

        /// <summary>The braids in two colours of their own.</summary>
        public static ArtModel Ties(HatStyle style, ArtColor main, ArtColor trim)
        {
            if (style != HatStyle.EarFlap) return null;

            var wool = new Wool(new ModelBuilder("HatTies" + style), main, trim);
            for (int side = -1; side <= 1; side += 2) Braid(wool, side);
            return wool.B.Build();
        }

        /// <summary>Whether the hat has a ball on top.</summary>
        public static bool HasPom(HatStyle style) => PomRadius(style) > 0f;

        /// <summary>Whether the hat has braids.</summary>
        public static bool HasTies(HatStyle style) => style == HatStyle.EarFlap;

        /// <summary>Where the pom-pom's middle sits on the hat.</summary>
        public static Vec3 PomAnchor(HatStyle style)
        {
            // Sunk into the crown by a third of itself, so that it can lift without coming off
            float radius = PomRadius(style);
            return Seated(new Vec3(0f, CrownTop(style) + radius * 0.68f, 0f));
        }

        /// <summary>The middle of the line the braids hang from, at the bottom of the ear flaps.</summary>
        public static Vec3 TiesAnchor(HatStyle style)
        {
            return Seated(new Vec3(0f, FlapBottom + 0.006f, FlapZ));
        }

        /// <summary>
        /// The hat with all that hangs on it as one model that does not swing, its parts called "Own" and
        /// their names so that nobody takes them for the player's: an outfit's own hat.
        /// </summary>
        public static ArtModel Whole(string name, HatStyle style, ArtColor main, ArtColor trim)
        {
            var whole = new ArtModel { Name = name };
            AddTo(whole, Build(style, main, trim), Vec3.Zero);
            AddTo(whole, Pom(style, trim), PomAnchor(style));
            AddTo(whole, Ties(style, main, trim), TiesAnchor(style));
            return whole;
        }

        private static void AddTo(ArtModel whole, ArtModel piece, Vec3 at)
        {
            if (piece == null) return;
            foreach (ArtPart part in piece.Parts)
            {
                string name = "Own" + part.Name;
                ArtPart into = whole.Parts.Find(p => p.Name == name);
                if (into == null)
                {
                    into = part.CopyFinish();
                    into.Name = name;
                    whole.Parts.Add(into);
                }
                into.CarryUvs(part, 0, part.Vertices.Count);
                foreach (Vec3 v in part.Vertices) into.Vertices.Add(v + at);
                into.Normals.AddRange(part.Normals);
            }
        }

        private static float PomRadius(HatStyle style)
        {
            switch (style)
            {
                case HatStyle.Bobble: return 0.058f;
                case HatStyle.Striped: return 0.05f;
                case HatStyle.EarFlap: return 0.04f;
                default: return 0f;
            }
        }

        private static ModelBuilder Seat(ModelBuilder b)
        {
            return b.Translate(0f, SeatY, SeatZ).RotateX(-Tilt);
        }

        // A point of the hat's own space (its brim at y 0) in the head's, as Seat puts it there
        private static Vec3 Seated(Vec3 p)
        {
            float cos = MathF.Cos(Tilt * MathF.PI / 180f), sin = MathF.Sin(Tilt * MathF.PI / 180f);
            return new Vec3(p.X, SeatY + p.Y * cos + p.Z * sin, SeatZ - p.Y * sin + p.Z * cos);
        }

        // The first pair of hat colours, for where the model is not worn with GearLook's materials
        private static ArtColor Main => FromHex(Gear.HatColors[0].Main);
        private static ArtColor Trim => FromHex(Gear.HatColors[0].Trim);

        private static ArtColor FromHex(uint rgb)
        {
            CosmeticColor c = CosmeticColor.FromHex(rgb);
            return new ArtColor(c.R, c.G, c.B);
        }
    }
}
