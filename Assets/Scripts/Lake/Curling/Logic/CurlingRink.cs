using Shredsquatch.Terrain;

namespace Shredsquatch.Lake.Curling
{
    /// <summary>
    /// The curling sheet's measures, in its own space: x across (0 the middle, + the thrower's right), z along
    /// it down the lake from the near end (LakeLayout's area begins at z 0). A real sheet is half as long again;
    /// this one is short, so that a stone gets there before a child looks away.
    /// </summary>
    public static class CurlingRink
    {
        public const float Length = 30f;
        public const float HalfWidth = 2.4f;

        /// <summary>Where a thrower pushes off, where the stone lies while it is aimed and is let go, and the middle of the rings.</summary>
        public const float HackZ = 1.5f;
        public const float ReleaseZ = 4f;
        public const float TeeZ = 26f;

        /// <summary>A stone that comes to rest above this line fell short, and is taken off.</summary>
        public const float ShortZ = 19f;

        /// <summary>A stone wholly past the rings is taken off.</summary>
        public const float OutZ = 28.2f;

        /// <summary>A stone's radius, and how far from the middle it may be: it is out when it touches a side.</summary>
        public const float StoneRadius = 0.22f;
        public const float OutX = HalfWidth - StoneRadius;

        /// <summary>The rings' outer edges, from the outside in, and the little one in the middle.</summary>
        public const float HouseRadius = 1.83f;
        public const float SecondRing = 1.22f;
        public const float ThirdRing = 0.61f;
        public const float Button = 0.17f;

        /// <summary>How far from the middle of the rings a stone still counts: any part of it over the outer ring.</summary>
        public const float CountsWithin = HouseRadius + StoneRadius;

        /// <summary>From the let-go line to the middle of the rings.</summary>
        public const float TeeDistance = TeeZ - ReleaseZ;

        /// <summary>Stones a side.</summary>
        public const int StonesEach = 3;
        public const int Stones = 2 * StonesEach;

        /// <summary>The sheet of a lake, if this snow has lakes: false when its section has none.</summary>
        public static bool TryPlace(int seed, int cycle, int lane, out LakeArea apron, out LakeArea sheet)
        {
            sheet = default;
            return LakeLayout.TryArea(seed, cycle, lane, LakeAreaKind.CurlingApron, 0, out apron)
                && LakeLayout.TryArea(seed, cycle, lane, LakeAreaKind.CurlingSheet, 0, out sheet);
        }
    }

    /// <summary>Whose stone.</summary>
    public enum CurlingSide
    {
        Keeper = 0,
        Player = 1
    }

    /// <summary>One throw: where it points (radians, + to the right), how fast it leaves and which way it curls (-1 left, +1 right).</summary>
    public struct CurlingThrow
    {
        public float Aim;
        public float Speed;
        public int Curl;

        public CurlingThrow(float aim, float speed, int curl)
        {
            Aim = aim;
            Speed = speed;
            Curl = curl;
        }
    }
}
