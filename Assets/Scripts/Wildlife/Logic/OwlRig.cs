using System;
using Shredsquatch.Art;

namespace Shredsquatch.Wildlife
{
    /// <summary>The owl's bones, in the order its mesh is skinned to.</summary>
    public enum OwlBone
    {
        Body,       // origin at its middle, +Y up its back to the neck, +Z out of its breast; tail and feet are rigid in it
        Head,       // origin at the middle of the head, the face at +Z
        WingLeft,   // origin at the shoulder, +Y out along the span, +Z the leading edge; its upper side is +X
        WingRight,  // the same, its upper side -X
        Lids        // in the head's space: inside the head while the eyes are open, over them for a blink
    }

    /// <summary>
    /// The owl's measures, in metres: a barrel with a great round head on it and no neck, so it
    /// reads as an owl from the board. OwlArt builds to them and OwlPose moves them; both kinds are
    /// then drawn SizeOf times as big, which is about twice life (the rabbits are too), the snow
    /// owl a little bigger than the brown one.
    /// </summary>
    public static class OwlRig
    {
        public const int BoneCount = 5;

        /// <summary>The body's middle over whatever its feet stand on, sitting.</summary>
        public const float SitHeight = 0.25f;

        /// <summary>From the body's middle to the neck, up the body, and from the neck to the middle of the head.</summary>
        public const float Neck = 0.165f;
        public const float HeadUp = 0.12f;

        /// <summary>The shoulders in the body's space (the left one at -X): high on the back.</summary>
        public const float ShoulderX = 0.125f;
        public const float ShoulderY = 0.13f;
        public const float ShoulderZ = -0.02f;

        /// <summary>A wing's length, shoulder to tip, and how much of it shows folded.</summary>
        public const float WingLength = 0.74f;
        public const float FoldedLength = 0.35f;

        /// <summary>How far the lids come out of the head over the eyes.</summary>
        public const float LidsOut = 0.045f;

        /// <summary>To the top of its head, sitting.</summary>
        public const float Height = 0.68f;

        /// <summary>The trigger that throws hit, in the owl's own metres (generous: it is a small target).</summary>
        public const float HitCentreY = 0.36f;
        public const float HitRadius = 0.36f;
        public const float HitHeight = 0.95f;

        /// <summary>How much bigger than these measures a kind is drawn.</summary>
        public static float SizeOf(OwlKind kind)
        {
            return kind == OwlKind.Snow ? 1.45f : 1.3f;
        }

        /// <summary>
        /// A spread wing angle radians above level, in the body's space: the body lies along the
        /// way it flies then, so its +Y is forward and its back (-Z) is up.
        /// </summary>
        public static void SpreadWing(bool left, float angle, out Vec3 span, out Vec3 front)
        {
            float c = MathF.Cos(angle);
            span = new Vec3(left ? -c : c, 0f, -MathF.Sin(angle));
            front = Vec3.Up;
        }

        /// <summary>A folded wing, in the body's space: hanging down the flank, a little out and back, its edge to the front.</summary>
        public static void FoldedWing(bool left, out Vec3 span, out Vec3 front)
        {
            span = new Vec3(left ? -0.07f : 0.07f, -1f, -0.12f).Normalized();
            front = Square(new Vec3(left ? 0.2f : -0.2f, 0f, 1f), span);
        }

        /// <summary>A wing open of the way (0 folded, 1 spread) between the two.</summary>
        public static void Wing(bool left, float open, float angle, out Vec3 span, out Vec3 front)
        {
            FoldedWing(left, out Vec3 foldedSpan, out Vec3 foldedFront);
            SpreadWing(left, angle, out Vec3 spreadSpan, out Vec3 spreadFront);
            span = Vec3.Lerp(foldedSpan, spreadSpan, open).Normalized();
            front = Square(Vec3.Lerp(foldedFront, spreadFront, open), span);
        }

        // v made square to the unit vector to, and a unit long
        internal static Vec3 Square(Vec3 v, Vec3 to)
        {
            return (v - to * Vec3.Dot(v, to)).Normalized();
        }

        private static string[] _names;

        /// <summary>The bones' names, for their transforms.</summary>
        public static string[] BoneNames()
        {
            if (_names == null)
            {
                _names = new string[BoneCount];
                for (int i = 0; i < BoneCount; i++) _names[i] = ((OwlBone)i).ToString();
            }
            return _names;
        }
    }
}
