using System;
using System.Collections.Generic;
using Shredsquatch.Core;

namespace Shredsquatch.Art
{
    /// <summary>
    /// The shapes of the player's jackets and snow pants (what is on them is ClothesPaint's). A garment
    /// takes the place of the body pieces it covers, so that a coat costs no more to draw than the plain
    /// body does; only the seat of the pants, which goes round the hips under the jacket, is a piece of its
    /// own. The Classic jacket and pants are not here: they are the plain body in knit and weave, as they
    /// have always been (RiderGearArt).
    /// </summary>
    public static partial class ClothesArt
    {
        /// <summary>
        /// The names of the parts whose colours are the player's: GearLook finds their materials by them.
        /// Unlike other parts' they are not in any colour of their own.
        /// </summary>
        public const string JacketPart = "Jacket", JacketTrimPart = "JacketTrim", PantsPart = "Pants";

        /// <summary>Most triangles that jacket and pants may have together, both of every pair and the seat counted.</summary>
        public const int TriangleBudget = 4700;

        private static readonly BodyLoft TrunkLoft = RiderBodyArt.Loft(RiderBodyPiece.Torso);
        private static readonly BodyLoft UpperArmLoft = RiderBodyArt.Loft(RiderBodyPiece.UpperArm);
        private static readonly BodyLoft ForearmLoft = RiderBodyArt.Loft(RiderBodyPiece.Forearm);
        private static readonly BodyLoft ThighLoft = RiderBodyArt.Loft(RiderBodyPiece.Thigh);
        private static readonly BodyLoft ShinLoft = RiderBodyArt.Loft(RiderBodyPiece.Shin);

        /// <summary>What is worn in place of the body's piece on a socket; null where the plain one shows.</summary>
        public static RiderGarment Garment(RiderClothes clothes, RiderSocket socket)
        {
            JacketStyle jacket = clothes.Jacket;
            PantsStyle pants = clothes.Pants;
            bool right = socket == RiderSocket.UpperArmRight || socket == RiderSocket.ForearmRight || socket == RiderSocket.ThighRight || socket == RiderSocket.ShinRight;
            string side = right ? "/Right" : "/Left";
            switch (socket)
            {
                case RiderSocket.Torso:
                    if (jacket == JacketStyle.Classic) return null;
                    bool tucked = clothes.Tucked;
                    return new RiderGarment("Jacket/" + jacket + "/Trunk" + (tucked ? "/Tucked" : string.Empty), () => Trunk(jacket, tucked));
                case RiderSocket.UpperArmLeft:
                case RiderSocket.UpperArmRight:
                    if (jacket == JacketStyle.Classic) return null;
                    return new RiderGarment("Jacket/" + jacket + "/Sleeve" + side, () => Sided(UpperSleeve(jacket), right));
                case RiderSocket.ForearmLeft:
                case RiderSocket.ForearmRight:
                    if (jacket == JacketStyle.Classic) return null;
                    return new RiderGarment("Jacket/" + jacket + "/Cuff" + side, () => Sided(LowerSleeve(jacket), right));
                case RiderSocket.ThighLeft:
                case RiderSocket.ThighRight:
                    if (pants == PantsStyle.Classic) return null;
                    return new RiderGarment("Pants/" + pants + "/Thigh" + side, () => Sided(Thigh(pants), right));
                case RiderSocket.ShinLeft:
                case RiderSocket.ShinRight:
                    if (pants == PantsStyle.Classic) return null;
                    return new RiderGarment("Pants/" + pants + "/Shin" + side, () => Sided(Shin(pants), right));
                default:
                    return null;
            }
        }

        // The left one is sewn, and the right one is its mirror image
        private static BodyMesh Sided(BodyMesh left, bool right) => right ? Tailor.Mirrored(left) : left;

        // A garment as a model of one part, for a socket
        private static ArtModel Model(string name, string part, ArtColor color, BodyMesh mesh)
        {
            var model = new ArtModel { Name = name };
            var sewn = new ArtPart { Name = part, Color = color, Smoothness = 0.2f, CreaseDegrees = 60f };
            for (int i = 0; i < mesh.Triangles.Count; i++)
            {
                int v = mesh.Triangles[i];
                sewn.Vertices.Add(mesh.Vertices[v]);
                sewn.Normals.Add(mesh.Normals[v]);
                sewn.Uvs.Add(mesh.Uvs[v]);
            }
            model.Parts.Add(sewn);
            return model;
        }

        #region Cutting

        // How much narrower a sleeve or a leg is inside the elbow or the knee than what goes on from there (m)
        private const float Under = 0.004f;

        private static Vec3 V(float x, float y, float z) => new Vec3(x, y, z);

        private static float Mix(float a, float b, float t) => a + (b - a) * t;

        // 0 below from, 1 above to, and smooth between them
        private static float Rise(float at, float from, float to)
        {
            float t = Math.Clamp((at - from) / (to - from), 0f, 1f);
            return t * t * (3f - 2f * t);
        }

        // 0 at both ends of 0-1, nearly 1 in between: the soft edge of something stuffed
        private static float Cushion(float t, float edge)
        {
            float k = MathF.Min(1f, MathF.Min(t, 1f - t) / edge);
            return MathF.Sqrt(MathF.Max(0f, 1f - (1f - k) * (1f - k)));
        }

        // The body's own section with cloth this much further out; below the hips it hangs straight down
        private static BodySection Loose(float y, float ease)
        {
            BodySection body = RiderBodyArt.At(TrunkLoft, MathF.Max(y, 0f), 1f);
            return new BodySection(y, body.A + ease, body.B + ease, body.Cx, body.Cz);
        }

        // Round a limb from one joint past the other, a round end at each: ease says how far the cloth is
        // from the body at a height
        private static List<BodySection> Limb(BodyLoft loft, Func<float, float> ease, bool closedEnd, params float[] heights)
        {
            var rings = new List<BodySection>();
            BodySection first = loft.Rings[0], last = loft.Rings[loft.Rings.Length - 1];
            float e = ease(0f), a = first.A + e, deep = loft.StartCap + e, end = last.Y - 0.001f;
            rings.Add(new BodySection(-deep, 0f, 0f, first.Cx, first.Cz));
            rings.Add(new BodySection(-deep * 0.88f, a * 0.47f, a * 0.47f, first.Cx, first.Cz));
            rings.Add(new BodySection(-deep * 0.52f, a * 0.85f, a * 0.85f, first.Cx, first.Cz));
            for (int i = 0; i < heights.Length; i++)
            {
                BodySection body = RiderBodyArt.At(loft, heights[i], 1f);
                // Where the next piece goes on over it, it is the narrower of the two
                float off = ease(heights[i]) - (closedEnd && heights[i] >= end ? Under : 0f);
                rings.Add(new BodySection(heights[i], body.A + off, body.B + off, body.Cx, body.Cz));
            }
            if (!closedEnd) return rings;

            e = ease(last.Y) - Under;
            a = last.A + e;
            deep = loft.EndCap + e;
            rings.Add(new BodySection(last.Y + deep * 0.6f, a * 0.8f, a * 0.8f, last.Cx, last.Cz));
            rings.Add(new BodySection(last.Y + deep, 0f, 0f, last.Cx, last.Cz));
            return rings;
        }

        // Where the cloth's edge is turned in, which closes it: the last ring's, going on the way they went
        private static void TurnIn(List<BodySection> rings, float on, float inner)
        {
            BodySection last = rings[rings.Count - 1];
            rings.Add(new BodySection(last.Y + on, last.A - 0.005f, last.B - 0.005f, last.Cx, last.Cz));
            rings.Add(new BodySection(last.Y - on * 0.5f, inner, inner, last.Cx, last.Cz));
        }

        // A point on a limb's cloth: this far round and this high, off metres out of it
        private static Vec3 OnLimb(BodyLoft loft, Func<float, float> ease, float turn, float y, float off)
        {
            BodySection body = RiderBodyArt.At(loft, y, 1f);
            float angle = turn * MathF.PI, e = ease(y) + off;
            return V(body.Cx + (body.A + e) * MathF.Sin(angle), y, body.Cz + (body.B + e) * MathF.Cos(angle));
        }

        // The same on the trunk of a jacket
        private static Vec3 OnTrunk(JacketStyle jacket, bool tucked, float turn, float y, float off)
        {
            BodySection s = Loose(y, TrunkEase(jacket, tucked, y) + off);
            float angle = turn * MathF.PI;
            return V(s.Cx + s.A * MathF.Sin(angle), y, s.Cz + s.B * MathF.Cos(angle));
        }

        #endregion
    }
}
