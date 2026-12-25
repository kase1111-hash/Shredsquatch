using System;

namespace Shredsquatch.Art
{
    /// <summary>
    /// A right hand closed round something held across its palm: everything past the knuckles rolled over it. For
    /// the body's own mitten and what an outfit has on its hands; the player's gloves have fingers of their own to
    /// bend (GloveArt).
    /// </summary>
    /// <remarks>
    /// In the hand's space (RiderSocket.HandRight) the fingers go up +Y and the palm faces -Z, so what lies
    /// across the palm lies along X, its middle at (HeldY, HeldZ).
    /// </remarks>
    public static class HandGrip
    {
        /// <summary>The middle of what a closed hand is round, up the hand and out from the palm.</summary>
        public const float HeldY = 0.034f, HeldZ = -0.045f;

        // Where the hand begins to bend. Below it is the arm's round end, which has to stay inside the glove
        private const float Knuckles = 0.022f;
        private const float Radius = 0.036f;        // of the roll, to the middle of the hand
        private const float Thin = 0.55f;           // the fingers, of the open hand's thickness: held hard they flatten

        // An open hand's thumb is a lump on the palm here. It is under what is held, and does not roll
        private const float ThumbWide = 0.02f, ThumbTop = 0.034f, ThumbOut = -0.028f;

        /// <summary>A corner of the open hand, where it is with the hand closed, and which way it faces there.</summary>
        public static void Roll(ref Vec3 at, ref Vec3 normal)
        {
            if (at.Y <= Knuckles) return;
            float share = Math.Min(1f, (at.Y - Knuckles) / 0.03f);
            float z = at.Z * (1f + (Thin - 1f) * share * share * (3f - 2f * share));
            float turn = (at.Y - Knuckles) / Radius, sin = MathF.Sin(turn), cos = MathF.Cos(turn);
            at = new Vec3(at.X, Knuckles + (Radius + z) * sin, (Radius + z) * cos - Radius);
            normal = new Vec3(normal.X, normal.Y * cos + normal.Z * sin, normal.Z * cos - normal.Y * sin);
        }

        /// <summary>The same of a whole model worn on the hand: its fingers, claws or knuckles go over with it.</summary>
        public static ArtModel Close(ArtModel open)
        {
            foreach (ArtPart part in open.Parts)
            {
                for (int i = 0; i + 2 < part.Vertices.Count; i += 3)
                {
                    // By the triangle, so that nothing of the thumb goes with the fingers
                    if (IsThumb(part.Vertices[i]) && IsThumb(part.Vertices[i + 1]) && IsThumb(part.Vertices[i + 2])) continue;
                    for (int corner = i; corner < i + 3; corner++)
                    {
                        Vec3 at = part.Vertices[corner], normal = part.Normals[corner];
                        Roll(ref at, ref normal);
                        part.Vertices[corner] = at;
                        part.Normals[corner] = normal;
                    }
                }
            }
            return open;
        }

        private static bool IsThumb(Vec3 v) => MathF.Abs(v.X) < ThumbWide && v.Z < ThumbOut && v.Y < ThumbTop + 0.012f;
    }
}
