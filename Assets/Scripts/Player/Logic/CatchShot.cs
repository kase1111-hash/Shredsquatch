using System;
using Shredsquatch.Art;

namespace Shredsquatch.Player
{
    /// <summary>What the shot of a catch has to know about the place.</summary>
    public interface ICatchGround
    {
        /// <summary>The height of the snow or the floor at a spot, for a lens about so high.</summary>
        bool Height(float x, float z, float about, out float y);

        /// <summary>The lowest ceiling over a spot, +infinity under the sky.</summary>
        float Ceiling(Vec3 at);

        /// <summary>Metres a lens gets from one point toward another before something is in the way: all of them when nothing is.</summary>
        float Clear(Vec3 from, Vec3 to);
    }

    /// <summary>
    /// Where the view goes when the Sasquatch has the rider: low, a few metres off its front and to one side, so
    /// that it is about half the picture tall and the rider is in it too. Spots further round are tried when a
    /// tree, the snow or a wall is in the way, and with none of them free it looks on from over the rider.
    /// Degrees are Unity's: yaw to the right from +Z, pitch down. Engine-free.
    /// </summary>
    public static class CatchShot
    {
        /// <summary>
        /// The Sasquatch in metres, any skin: a little under its 3.2 standing, as it soon sits down to its meal, and
        /// how far it reaches to each side.
        /// </summary>
        public const float BeastTall = 2.7f, BeastWide = 0.95f;

        /// <summary>The rider: how tall, and how far to each side with the board.</summary>
        public const float RiderTall = 1.7f, RiderWide = 0.7f;

        /// <summary>Metres from the Sasquatch, on a wide screen and on an upright one, which shows less to the sides.</summary>
        public const float WideBack = 6f, TallBack = 7f;

        /// <summary>Nearer than this a spot does not do, whatever is behind it.</summary>
        public const float LeastBack = 3.2f;

        /// <summary>The lens over the snow, and as little as it may be under a low roof.</summary>
        public const float LensUp = 1.1f, LeastUp = 0.4f;

        /// <summary>The lens under a ceiling.</summary>
        public const float UnderCeiling = 0.35f;

        /// <summary>The share of the picture's height the Sasquatch is given.</summary>
        public const float BeastShare = 0.5f;

        /// <summary>The picture's height in degrees, at the least and at the most.</summary>
        public const float LeastFov = 34f, MostFov = 74f;

        /// <summary>Screens narrower than this for their height are upright ones.</summary>
        public const float UprightBelow = 1f;

        /// <summary>Of half the picture's width, how far out the Sasquatch stands beside the results.</summary>
        public const float AsideAt = 0.8f;

        // Chest height, where a clear line is looked for from
        private const float BeastChest = 1.5f, RiderChest = 1f;

        // Lifts the lens a little where the slope drops away under it, or it would look at the sky
        private const float SlopeLift = 0.35f;

        // Over and past the rider, for want of anything better
        private const float LastBack = 3.4f, LastUp = 3f;

        private const float Margin = 2f;    // degrees kept free to each side
        private const float Deg = 180f / MathF.PI;

        // Degrees off the line from the Sasquatch to the rider, tried in order and to both sides
        private static readonly float[] WideAngles = { 40f, 58f, 24f, 85f, 125f };
        private static readonly float[] TallAngles = { 22f, 36f, 12f, 60f, 110f };

        /// <summary>
        /// The lens's spot. beast and rider: the ground under the one and the feet of the other. side: which side is
        /// tried first, + to the right as the Sasquatch looks at the rider. False when it is the last resort.
        /// </summary>
        public static bool Pick(Vec3 beast, Vec3 rider, float side, float aspect, ICatchGround ground, out Vec3 eye)
        {
            bool upright = aspect < UprightBelow;
            float[] angles = upright ? TallAngles : WideAngles;
            float back = upright ? TallBack : WideBack;
            float way = Bearing(rider - beast, 0f);
            float first = side < 0f ? -1f : 1f;

            // The whole way out first, then as far as there is room for
            for (int pass = 0; pass < 2; pass++)
            {
                for (int i = 0; i < angles.Length * 2; i++)
                {
                    float yaw = way + angles[i / 2] * (i % 2 == 0 ? first : -first);
                    if (Try(beast, rider, yaw, back, pass == 0, ground, out eye)) return true;
                }
            }

            eye = LastResort(beast, rider, way, ground);
            return false;
        }

        private static bool Try(Vec3 beast, Vec3 rider, float yaw, float back, bool whole, ICatchGround ground, out Vec3 eye)
        {
            if (!Stand(beast, yaw, back, ground, out eye)) return false;

            Vec3 chest = beast + Vec3.Up * BeastChest;
            float length = (eye - chest).Length;
            float free = ground.Clear(chest, eye);
            if (free < length - 0.01f)
            {
                if (whole) return false;

                // Pulled in along the same line, and stood on the snow there
                float nearer = back * free / length;
                if (nearer < LeastBack || !Stand(beast, yaw, nearer, ground, out eye)) return false;
                if (ground.Clear(chest, eye) < (eye - chest).Length - 0.01f) return false;
            }

            Vec3 body = rider + Vec3.Up * RiderChest;
            return !whole || ground.Clear(body, eye) >= (eye - body).Length - 0.01f;
        }

        private static bool Stand(Vec3 beast, float yaw, float back, ICatchGround ground, out Vec3 eye)
        {
            float x = beast.X + MathF.Sin(yaw / Deg) * back;
            float z = beast.Z + MathF.Cos(yaw / Deg) * back;
            eye = new Vec3(x, beast.Y + LensUp, z);
            if (!ground.Height(x, z, beast.Y + BeastChest, out float floor)) return false;

            eye.Y = floor + LensUp + SlopeLift * Math.Max(0f, beast.Y - floor);
            eye.Y = Math.Min(eye.Y, ground.Ceiling(eye) - UnderCeiling);
            return eye.Y >= floor + LeastUp;
        }

        private static Vec3 LastResort(Vec3 beast, Vec3 rider, float way, ICatchGround ground)
        {
            Vec3 head = rider + Vec3.Up * RiderTall;
            var eye = new Vec3(rider.X + MathF.Sin(way / Deg) * LastBack, rider.Y + LastUp, rider.Z + MathF.Cos(way / Deg) * LastBack);
            eye.Y = Math.Min(eye.Y, ground.Ceiling(eye) - UnderCeiling);

            float length = (eye - head).Length;
            float free = Math.Max(0.6f, ground.Clear(head, eye));
            return free < length ? head + (eye - head) * (free / length) : eye;
        }

        /// <summary>
        /// Which way to look from the spot, and the picture's height in degrees: the Sasquatch at its share of the
        /// height, wider if the rider would not fit beside it. aside: 0 with both in the middle, up to 1 with the
        /// Sasquatch out at AsideAt, on the side it is on already, where the results leave room for it. tall and wide: what is
        /// to be seen in its place, if it is something else (the mound the avalanche leaves, and who digs there).
        /// </summary>
        public static void Frame(Vec3 eye, Vec3 beast, Vec3 rider, float aspect, float aside, out float yaw, out float pitch, out float fov,
            float beastTall = BeastTall, float beastWide = BeastWide)
        {
            if (!(aspect > 0.1f)) aspect = 0.1f;
            Vec3 toBeast = beast - eye, toRider = rider - eye;
            float beastFar = Math.Max(1f, Flat(toBeast)), riderFar = Math.Max(1f, Flat(toRider));

            // Across: both of them, from edge to edge
            float beastYaw = Bearing(toBeast, 0f);
            float riderYaw = beastYaw + Wrap(Bearing(toRider, beastYaw) - beastYaw);
            float beastHalf = MathF.Atan(beastWide / beastFar) * Deg, riderHalf = MathF.Atan(RiderWide / riderFar) * Deg;
            float left = Math.Min(beastYaw - beastHalf, riderYaw - riderHalf);
            float right = Math.Max(beastYaw + beastHalf, riderYaw + riderHalf);
            float half = Math.Min(80f, (right - left) * 0.5f + Margin);

            // Up and down
            float top = Rise(toBeast.Y + beastTall, beastFar);
            float low = Math.Min(Rise(toBeast.Y, beastFar), Rise(toRider.Y, riderFar));
            float tall = (top - low) * 0.5f + Margin;

            float asked = 2f * MathF.Atan(beastTall * 0.5f / (BeastShare * beastFar)) * Deg;
            float across = 2f * MathF.Atan(MathF.Tan(half / Deg) / aspect) * Deg;
            fov = Math.Clamp(Math.Max(asked, Math.Max(across, tall * 2f)), LeastFov, MostFov);

            // Where not all of it fits, the Sasquatch does
            float halfUp = fov * 0.5f, halfAcross = MathF.Atan(MathF.Tan(halfUp / Deg) * aspect) * Deg;
            yaw = (left + right) * 0.5f;
            if (halfAcross < half)
            {
                float room = Math.Max(0f, halfAcross - beastHalf - Margin);
                yaw = Math.Clamp(yaw, beastYaw - room, beastYaw + room);
            }
            pitch = -(top + low) * 0.5f;
            if (halfUp < tall) pitch = -(top + Margin - halfUp);

            if (aside > 0f)
            {
                float side = Wrap(beastYaw - riderYaw) < 0f ? -1f : 1f;
                float outward = beastYaw - side * MathF.Atan(AsideAt * MathF.Tan(halfAcross / Deg)) * Deg;
                yaw += (outward - yaw) * Math.Min(1f, aside);
            }
            yaw = Wrap(yaw);
        }

        private static float Flat(Vec3 v) => MathF.Sqrt(v.X * v.X + v.Z * v.Z);

        private static float Rise(float up, float far) => MathF.Atan(up / far) * Deg;

        private static float Bearing(Vec3 v, float fallback) => Flat(v) > 0.01f ? MathF.Atan2(v.X, v.Z) * Deg : fallback;

        private static float Wrap(float degrees)
        {
            float wrapped = degrees % 360f;
            return wrapped > 180f ? wrapped - 360f : wrapped < -180f ? wrapped + 360f : wrapped;
        }
    }
}
