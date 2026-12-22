using System;

namespace Shredsquatch.Art
{
    /// <summary>
    /// How a pattern lies on a solid whose shape is known while it is drawn: boards run the long way of a
    /// post, a rail or a wall, bark runs up its trunk, and a plank narrow enough is one whole board of
    /// the pattern with no joint down its middle. Two solids of one size do not show the same piece of it.
    /// ArtProjection is for everything else, and cannot tell a post from a wall.
    /// </summary>
    internal struct ArtGrain
    {
        /// <summary>A solid up to this wide (metres) is one board; a wider one is several, side by side.</summary>
        public const float OneBoard = 0.3f;

        // A board of the pattern (a share of the tile), and how much of it lies between its two joints
        private const float Board = 1f / ArtTextureArt.Boards;
        private const float Clear = 0.84f;

        private Vec3 _middle, _along, _second, _third;
        private float _halfSecond, _halfThird;      // 0: not known
        private float _shift;
        private int _first;

        /// <summary>
        /// A solid around middle that runs along (any length), its other two directions square to it, their
        /// lengths half its size that way. All in the model's space.
        /// </summary>
        public static ArtGrain Of(Vec3 middle, Vec3 along, Vec3 second, Vec3 third)
        {
            uint hash = Hash(middle);
            return new ArtGrain
            {
                _middle = middle,
                _along = along.Normalized(),
                _second = second.Normalized(),
                _third = third.Normalized(),
                _halfSecond = second.Length,
                _halfThird = third.Length,
                _shift = (hash & 0xFF) / 256f,
                _first = (int)(hash >> 8) % (ArtTextureArt.Boards / 2) * 2 + 1      // a board without a joint
            };
        }

        /// <summary>Only the direction is known: the boards are as wide as they are, and the same all over the model.</summary>
        public static ArtGrain Along(Vec3 direction)
        {
            Vec3 along = direction.Normalized();
            Vec3 second = Vec3.Cross(MathF.Abs(along.Y) < 0.95f ? Vec3.Up : new Vec3(1f, 0f, 0f), along).Normalized();
            return new ArtGrain { _along = along, _second = second, _third = Vec3.Cross(along, second) };
        }

        /// <summary>Where p, on a face that looks along normal, lies in the pattern.</summary>
        public Vec2 At(Vec3 p, Vec3 normal, ArtTexture kind)
        {
            Vec3 d = p - _middle;
            float a = MathF.Abs(Vec3.Dot(normal, _along));
            float b = MathF.Abs(Vec3.Dot(normal, _second)), c = MathF.Abs(Vec3.Dot(normal, _third));
            float metres = ArtTextureArt.Metres(kind);

            // The sawn end shows the same boards end on
            bool overThird = b >= c;
            float run = Vec3.Dot(d, a > b && a > c ? (overThird ? _second : _third) : _along);
            float across = Vec3.Dot(d, overThird ? _third : _second);
            float half = overThird ? _halfThird : _halfSecond;
            return Lay(kind, run / metres + _shift, Across(kind, across, half, metres));
        }

        // The place across the grain: inside one board for a narrow solid, from a joint on for a wide one
        private float Across(ArtTexture kind, float across, float half, float metres)
        {
            if (kind != ArtTexture.Wood || half <= 0f) return across / metres;
            if (half * 2f > OneBoard) return (across + half) / metres + _first * Board;
            float fit = MathF.Min(1f / metres, Board * Clear / (half * 2f));
            return (_first + 0.5f) * Board + across * fit;
        }

        /// <summary>
        /// How a round solid from foot along axis (one metre long), around metres round in all, is laid: where
        /// its foot is along the grain, and the scale round it. The pieces of one long log follow on from each
        /// other, and boards go round a whole number of times, so that they meet where the round closes.
        /// </summary>
        public static void Round(ArtTexture kind, Vec3 foot, Vec3 axis, float around, out float start, out float scale)
        {
            float metres = ArtTextureArt.Metres(kind);
            start = Vec3.Dot(foot, axis) / metres;
            scale = 1f / metres;
            if (kind == ArtTexture.Wood && around > 0f)
            {
                scale = MathF.Max(1f, MathF.Round(around / (metres * Board))) * Board / around;
            }
        }

        /// <summary>A place along and across the grain as the kind's own picture has it: bark runs up its tile, boards across theirs.</summary>
        public static Vec2 Lay(ArtTexture kind, float along, float across)
        {
            return kind == ArtTexture.Bark ? new Vec2(across, along) : new Vec2(along, across);
        }

        /// <summary>True for the patterns that run one way.</summary>
        public static bool Runs(ArtTexture kind) => kind == ArtTexture.Wood || kind == ArtTexture.Bark;

        // The same for the same place to the centimetre
        private static uint Hash(Vec3 p)
        {
            unchecked
            {
                uint h = (uint)((int)MathF.Round(p.X * 100f) * 374761393 + (int)MathF.Round(p.Y * 100f) * 668265263
                    + (int)MathF.Round(p.Z * 100f) * 1274126177);
                h = (h ^ (h >> 13)) * 1274126177u;
                return h ^ (h >> 16);
            }
        }
    }
}
