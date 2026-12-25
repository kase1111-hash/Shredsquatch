using System;
using Shredsquatch.Art;

namespace Shredsquatch.Npc
{
    /// <summary>
    /// The bones of a rider's body, shared by skiers and boarders (each leaves some empty).
    /// Every bone's own +Y runs along it from its joint (the spine, upper arm, thigh...), +Z
    /// is its front; a foot's +Y is the ski or board's up and +Z its toe; a pole's +Y runs
    /// from the tip to the grip, with the grip at the bone's origin. A snowmobile is all on the
    /// Board bone (+Y up, +Z ahead, the snow at its origin); its rider has no poles, so their
    /// bones carry what moves on it: PoleL the flag, PoleR the turning beacon, each from its own foot up +Y.
    /// A sled, a tube and a toboggan are on the Board bone the same way, the toboggan's front passenger with it.
    /// </summary>
    public enum NpcBone
    {
        Torso,
        Head,
        UpperArmL,
        UpperArmR,
        ForearmL,
        ForearmR,
        ThighL,
        ThighR,
        ShinL,
        ShinR,
        FootL,
        FootR,
        PoleL,
        PoleR,
        Board
    }

    /// <summary>
    /// A rider's proportions, metres: toy-like, with a big head and chunky limbs, and the snowmobile's
    /// where its rider touches it. The art and the pose solver both build on these. The rider's own space has +Z along its travel,
    /// +Y up from the snow and the snow at y = 0 under its feet.
    /// </summary>
    public static class NpcRig
    {
        public const int BoneCount = 15;

        /// <summary>Ankle above the snow: a ski or board (DeckHeight) plus the boot's sole.</summary>
        public const float AnkleHeight = 0.13f;
        public const float DeckHeight = 0.03f;

        public const float ThighLength = 0.40f;
        public const float ShinLength = 0.40f;
        public const float HipHalfWidth = 0.10f;

        /// <summary>Pelvis to neck, along the spine.</summary>
        public const float SpineLength = 0.52f;
        public const float ShoulderUp = 0.44f;
        public const float ShoulderHalfWidth = 0.21f;
        public const float UpperArmLength = 0.28f;

        /// <summary>Elbow to the middle of the hand.</summary>
        public const float ForearmLength = 0.28f;

        public const float HeadCentre = 0.17f;
        public const float HeadRadius = 0.155f;

        /// <summary>Grip to tip.</summary>
        public const float PoleLength = 1.15f;

        /// <summary>Each ski's centre line from the rider's middle.</summary>
        public const float SkiSpread = 0.13f;
        public const float SkiLength = 1.66f;

        /// <summary>Each boarder's foot from the middle of the board, along it.</summary>
        public const float StanceHalf = 0.23f;
        public const float BoardLength = 1.5f;
        public const float BoardWidth = 0.27f;

        /// <summary>The highest any part reaches (poles held up in a cheer), for render bounds.</summary>
        public const float Reach = 2.9f;

        /// <summary>
        /// The flat of the skis and of the board runs at least this far ahead of and behind the
        /// rider's middle, whichever ski leads: where they rest on the snow.
        /// </summary>
        public const float GearReach = 0.55f;

        // The patrol's snowmobile, from the snow under its middle

        /// <summary>Its tail and its nose, metres behind and ahead of its middle, and half its width over the skis.</summary>
        public const float SledTail = 1.08f;
        public const float SledNose = 1.35f;
        public const float SledHalfWidth = 0.52f;

        /// <summary>The top of its seat, and where its rider's pelvis is over it.</summary>
        public const float SledSeatHeight = 0.66f;
        public const float SledSeatZ = -0.20f;

        /// <summary>The tops of its running boards, where the boots stand.</summary>
        public const float SledBoardHeight = 0.24f;
        public const float SledBoardX = 0.31f;
        public const float SledBoardZ = 0.16f;

        /// <summary>The grips of its bars.</summary>
        public const float SledGripX = 0.31f;
        public const float SledGripY = 1.06f;
        public const float SledGripZ = 0.27f;

        /// <summary>The feet of the flag's pole and of the beacon's mast, at the tail (the flag's on the left, -X).</summary>
        public const float SledFlagX = -0.17f;
        public const float SledBeaconX = 0.17f;
        public const float SledMastY = 0.70f;
        public const float SledMastZ = -0.98f;

        /// <summary>It rests on the snow by its track and its skis, this far behind and ahead of its middle.</summary>
        public const float SledReach = 0.95f;

        // The sledders' sleds, from the snow under their middles

        /// <summary>The wooden sled: its runners' middles, how far they lie flat either way, its seat and where its rider's pelvis is over it.</summary>
        public const float SledRunnerX = 0.21f;
        public const float SledRunnerReach = 0.46f;
        public const float SledDeck = 0.20f;
        public const float SledDeckZ = -0.20f;

        /// <summary>Its front bar, where the boots push, and where the rope's two ends are held.</summary>
        public const float SledBarX = 0.17f;
        public const float SledBarY = 0.27f;
        public const float SledBarZ = 0.47f;
        public const float SledRopeX = 0.12f;
        public const float SledRopeY = 0.56f;
        public const float SledRopeZ = 0.16f;

        /// <summary>The tube: the middle of its ring from its own, the ring's thickness (radii), and how far out it lies on the snow.</summary>
        public const float TubeRing = 0.40f;
        public const float TubeThick = 0.17f;
        public const float TubeRest = 0.40f;

        /// <summary>The tube's handles, one each side on top of the ring.</summary>
        public const float TubeHandleX = 0.42f;
        public const float TubeHandleY = 0.35f;
        public const float TubeHandleZ = 0.04f;

        /// <summary>The toboggan: half its width, how far it lies flat either way, and its boards' top.</summary>
        public const float TobogganHalfWidth = 0.24f;
        public const float TobogganReach = 0.80f;
        public const float TobogganDeck = 0.06f;

        /// <summary>Where the one at the back sits on it, the child's seat in front, and the rope's two hand holds, one each side of the child.</summary>
        public const float TobogganSeatZ = -0.52f;
        public const float TobogganChildZ = 0.02f;
        public const float TobogganRopeX = 0.25f;
        public const float TobogganRopeY = 0.46f;
        public const float TobogganRopeZ = -0.10f;

        /// <summary>How far ahead of and behind the middle a style's gear rests on the snow.</summary>
        public static float RestReach(NpcStyle style)
        {
            switch (style)
            {
                case NpcStyle.Snowmobile: return SledReach;
                case NpcStyle.Sled: return SledRunnerReach;
                case NpcStyle.Tube: return TubeRest;
                case NpcStyle.Toboggan: return TobogganReach;
                default: return GearReach;
            }
        }

        /// <summary>
        /// The root height (the snow level in the rider's own space) that lays the flat of the
        /// skis or the board on the snow. back, middle and front are the snow heights under its
        /// tail end, its middle and its nose end (RestReach behind, at and ahead of the middle);
        /// climb is how much higher the nose end sits than the middle once the rider is tilted
        /// to the slope. No end sinks into the snow and the lowest touches it. NaN marks snow that
        /// was not found; with none found the answer is fallback.
        /// </summary>
        public static float RestHeight(float back, float middle, float front, float climb, float fallback)
        {
            float rest = float.NegativeInfinity;
            if (!float.IsNaN(back)) rest = Math.Max(rest, back + climb);
            if (!float.IsNaN(middle)) rest = Math.Max(rest, middle);
            if (!float.IsNaN(front)) rest = Math.Max(rest, front - climb);
            return float.IsNegativeInfinity(rest) ? fallback : rest;
        }
    }

    /// <summary>Small vector helpers for the pose solver (the art's Vec3 carries the data).</summary>
    public static class NpcMath
    {
        public static readonly Vec3 Up = new Vec3(0f, 1f, 0f);
        public static readonly Vec3 Forward = new Vec3(0f, 0f, 1f);
        public static readonly Vec3 Right = new Vec3(1f, 0f, 0f);

        public static Vec3 Normalize(Vec3 v, Vec3 fallback)
        {
            float length = v.Length;
            return length > 1e-6f ? v * (1f / length) : fallback;
        }

        /// <summary>Roll about +Z: positive tips +Y toward +X (leaning right).</summary>
        public static Vec3 RollZ(Vec3 v, float angle)
        {
            float c = MathF.Cos(angle);
            float s = MathF.Sin(angle);
            return new Vec3(v.X * c + v.Y * s, v.Y * c - v.X * s, v.Z);
        }

        /// <summary>Pitch about +X: positive tips +Y toward +Z (leaning forward).</summary>
        public static Vec3 PitchX(Vec3 v, float angle)
        {
            float c = MathF.Cos(angle);
            float s = MathF.Sin(angle);
            return new Vec3(v.X, v.Y * c - v.Z * s, v.Y * s + v.Z * c);
        }

        /// <summary>Yaw about +Y: positive turns +Z toward +X (looking right).</summary>
        public static Vec3 YawY(Vec3 v, float angle)
        {
            float c = MathF.Cos(angle);
            float s = MathF.Sin(angle);
            return new Vec3(v.X * c + v.Z * s, v.Y, v.Z * c - v.X * s);
        }

        /// <summary>hint with its part along axis removed, normalised; fallback (made square to axis) when that leaves nothing.</summary>
        public static Vec3 Square(Vec3 hint, Vec3 axis, Vec3 fallback)
        {
            Vec3 v = hint - axis * Vec3.Dot(hint, axis);
            if (v.Length > 1e-4f) return v * (1f / v.Length);

            v = fallback - axis * Vec3.Dot(fallback, axis);
            if (v.Length > 1e-4f) return v * (1f / v.Length);

            // The axis is along the fallback too: any square direction will do
            Vec3 other = MathF.Abs(axis.Y) < 0.9f ? Up : Forward;
            v = other - axis * Vec3.Dot(other, axis);
            return v * (1f / Math.Max(1e-6f, v.Length));
        }

        /// <summary>
        /// Two-bone reach (a leg or an arm): from root toward target with bones of length upper
        /// and lower, the middle joint bending toward hint. end is where the limb reaches
        /// (target, or as near as the bones allow).
        /// </summary>
        public static void TwoBone(Vec3 root, Vec3 target, float upper, float lower, Vec3 hint,
            out Vec3 joint, out Vec3 end)
        {
            Vec3 toTarget = target - root;
            float distance = toTarget.Length;
            Vec3 direction = distance > 1e-6f ? toTarget * (1f / distance) : new Vec3(0f, -1f, 0f);

            float longest = upper + lower - 1e-4f;
            float shortest = MathF.Abs(upper - lower) + 1e-4f;
            if (distance > longest) distance = longest;
            if (distance < shortest) distance = shortest;

            // Law of cosines: how far along the line the joint sits, and how far off it
            float along = (upper * upper - lower * lower + distance * distance) / (2f * distance);
            float off = MathF.Sqrt(Math.Max(0f, upper * upper - along * along));

            Vec3 bend = Square(hint, direction, Forward);
            joint = root + direction * along + bend * off;
            end = root + direction * distance;
        }

        public static Vec3 Lerp(Vec3 a, Vec3 b, float t)
        {
            return a + (b - a) * t;
        }

        public static float Clamp01(float value)
        {
            return value < 0f ? 0f : value > 1f ? 1f : value;
        }

        public static float Lerp(float a, float b, float t)
        {
            return a + (b - a) * t;
        }
    }
}
