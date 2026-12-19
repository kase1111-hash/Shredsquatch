using System;
using Shredsquatch.Art;

namespace Shredsquatch.Wildlife
{
    /// <summary>
    /// A bird's three bones and how its wings sit. The body's origin is its centre (+Y up, +Z
    /// forward); each wing's origin is its shoulder, its +Y runs out along the span and its +Z
    /// is the leading edge. Head, beak and tail are rigid in the body. A flock is one skinned
    /// mesh of MaxBirds such birds, bones in bird order (bird i's body is bone i * BonesPerBird).
    /// </summary>
    public static class BirdRig
    {
        public const int Body = 0;
        public const int WingLeft = 1;
        public const int WingRight = 2;
        public const int BonesPerBird = 3;

        /// <summary>Birds in the flock's mesh (a smaller flock folds its spare birds away).</summary>
        public const int MaxBirds = BirdRules.MaxFlock;

        public const int BoneCount = MaxBirds * BonesPerBird;

        /// <summary>The wings' roots on the body, in the body's space (high on the back, a little forward).</summary>
        public static readonly Vec3 ShoulderLeft = new Vec3(-0.05f, 0.035f, 0.02f);
        public static readonly Vec3 ShoulderRight = new Vec3(0.05f, 0.035f, 0.02f);

        /// <summary>How far the body's centre sits above whatever the bird stands on, metres.</summary>
        public const float PerchHeight = 0.07f;

        /// <summary>
        /// A spread wing beating at angle radians above level: the way its span points (its +Y)
        /// in the body's space. Its leading edge stays the body's +Z.
        /// </summary>
        public static Vec3 WingSpan(bool left, float angle)
        {
            float c = MathF.Cos(angle);
            float s = MathF.Sin(angle);
            return new Vec3(left ? -c : c, s, 0f);
        }

        /// <summary>
        /// A folded wing (the bird sitting): laid back along the flank, a little out and down.
        /// span is where the wing's +Y points in the body's space, front its +Z (up the flank).
        /// </summary>
        public static void FoldedWing(bool left, out Vec3 span, out Vec3 front)
        {
            span = new Vec3(left ? -0.12f : 0.12f, -0.2f, -1f).Normalized();

            // Up, made square to the span: the wing's flat face lies against the body's side
            Vec3 up = Vec3.Up;
            front = (up - span * Vec3.Dot(up, span)).Normalized();
        }
    }
}
