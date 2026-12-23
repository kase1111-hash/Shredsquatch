using System;
using Shredsquatch.Art;

namespace Shredsquatch.Wildlife
{
    /// <summary>The rabbit's bones, in the order its mesh is skinned to.</summary>
    public enum RabbitBone
    {
        Body,       // the round rump and haunches; origin at the pelvis
        Chest,      // origin at the waist, reaching forward (+Z)
        Head,       // origin at the neck
        EarL,       // origin at the ear's root, the ear up its +Y, its inside facing +Z
        EarR,
        Forepaws,   // both forelegs as one; origin between the shoulders, hanging down (-Y)
        HindL,      // a long hind foot; origin at the heel, the toes at +Z, the sole down
        HindR,
        Scut        // the white tail; origin at its middle
    }

    /// <summary>
    /// The rabbit's measures, in metres: a toy rabbit twice as big as life and more, with a big
    /// head, long ears and a white tail twice the size, so it reads from the board. RabbitArt
    /// builds to them and RabbitPose moves them; both are drawn Scale times as big.
    /// </summary>
    public static class RabbitRig
    {
        public const int BoneCount = 9;

        /// <summary>Everything below is multiplied by this, model and pose alike.</summary>
        public const float Scale = 1.9f;

        /// <summary>The pelvis over the snow, sitting.</summary>
        public const float PelvisHeight = 0.125f;

        /// <summary>The waist in the body's space, the neck and the shoulders in the chest's, the ears' roots in the head's.</summary>
        public static readonly Vec3 Waist = new Vec3(0f, 0.012f, 0.05f);
        public static readonly Vec3 Neck = new Vec3(0f, 0.05f, 0.155f);
        public static readonly Vec3 Shoulders = new Vec3(0f, -0.02f, 0.11f);
        public static readonly Vec3 Tail = new Vec3(0f, 0.05f, -0.125f);
        public const float EarX = 0.032f;
        public const float EarY = 0.1f;
        public const float EarZ = 0.012f;

        public const float EarLength = 0.23f;
        public const float ForeLength = 0.14f;
        public const float FootLength = 0.15f;

        /// <summary>Each hind foot this far to its side, the forefeet this far.</summary>
        public const float HindX = 0.072f;
        public const float ForeX = 0.034f;

        /// <summary>The trigger capsule that throws hit, along the body, in world metres (generous: it is small and quick).</summary>
        public const float HitCentreY = 0.47f;
        public const float HitRadius = 0.42f;
        public const float HitLength = 1.2f;

        /// <summary>To the tips of its ears, sitting up.</summary>
        public const float Height = 1.27f;

        /// <summary>Its prints in the snow: the small round forefeet and the long hind feet.</summary>
        public const float ForePrintLength = 0.11f;
        public const float ForePrintWidth = 0.08f;
        public const float HindPrintLength = 0.27f;
        public const float HindPrintWidth = 0.11f;

        private static string[] _names;

        /// <summary>The bones' names, for their transforms.</summary>
        public static string[] BoneNames()
        {
            if (_names == null)
            {
                _names = new string[BoneCount];
                for (int i = 0; i < BoneCount; i++) _names[i] = ((RabbitBone)i).ToString();
            }
            return _names;
        }
    }
}
