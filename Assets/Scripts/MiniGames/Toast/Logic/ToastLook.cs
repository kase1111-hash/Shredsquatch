using System;
using Shredsquatch.Art;

namespace Shredsquatch.MiniGames
{
    /// <summary>
    /// Where everything of the toasting is drawn while ToastGame is played, what colour a marshmallow has become, and where
    /// it is seen from. Space: ToastGame's, y 0 the floor. Engine-free, no garbage.
    /// </summary>
    public static class ToastLook
    {
        /// <summary>A marshmallow: half as thick, and as long (m). Big, as at every good fire.</summary>
        public const float Radius = 0.092f, Length = 0.185f;

        /// <summary>Its picture: so many dots round it and along it.</summary>
        public const int Across = 48, Along = 16;

        /// <summary>From the marshmallow's middle back to the hand on the stick (m).</summary>
        public const float StickLength = 0.70f;

        /// <summary>The little table with the plate, and the plate's top (m).</summary>
        public static readonly Vec3 Table = new Vec3(-0.66f, 0f, -0.62f);
        public const float PlateY = 0.655f;

        // The stick comes from the right: its way to the marshmallow, all the way back and in the flames
        private static readonly Vec3 Way = new Vec3(-0.66f, 0.17f, 0.73f).Normalized();
        private static readonly Vec3 Back = new Vec3(0.06f, 0.92f, -0.86f), InFlames = new Vec3(0.02f, 0.84f, -0.30f);

        public static void Stage(ToastGame game, bool tall, out Vec3 eye, out Vec3 look, out float fieldOfView)
        {
            eye = new Vec3(-0.02f, 1.34f, tall ? -1.62f : -1.56f);
            look = new Vec3(0f, tall ? 0.74f : 0.80f, -0.25f);
            fieldOfView = tall ? 60f : 50f;
            if (!game.Over) return;
            // The three of them on their plate
            eye = Table + new Vec3(0.16f, 1.18f, tall ? -0.92f : -0.66f);
            look = Table + new Vec3(0.02f, tall ? 0.56f : 0.62f, 0f);
            fieldOfView = tall ? 58f : 46f;
        }

        /// <summary>The marshmallow's middle, and the way of the stick through it.</summary>
        public static Vec3 Held(ToastGame game, out Vec3 along)
        {
            along = Way;
            if (game == null) return Back;
            Vec3 at = Vec3.Lerp(Back, InFlames, game.Near);
            // The hand is never quite still
            at += new Vec3(0.006f * MathF.Sin(game.Clock * 1.7f), 0.006f * MathF.Sin(game.Clock * 2.6f + 1f), 0f);
            if (game.Phase == ToastPhase.Skewer)
            {
                // Up from below with the fresh one on it
                float up = 1f - Ease(game.InPhase / ToastGame.SkewerSeconds);
                at += new Vec3(0.25f * up, -0.55f * up, -0.25f * up);
            }
            else if (game.Phase == ToastPhase.Away)
            {
                // Over to the plate, and away without it
                float over = Ease((game.InPhase - ShownFor) / OverSeconds), gone = Ease((game.InPhase - ShownFor - OverSeconds) / 0.35f);
                at = Vec3.Lerp(Near(), OnBiscuit(game.Now) + new Vec3(0.02f, 0.10f, 0f), over) + new Vec3(0f, 0.14f * MathF.Sin(MathF.PI * over), 0f);
                at += new Vec3(0.9f * gone, 0.15f * gone, -0.4f * gone);
            }
            else if (game.Over)
            {
                at += new Vec3(1f, 0f, -0.6f);
            }
            return at;
        }

        // Up before the eye first: it is looked at from all sides
        private const float ShownFor = 0.75f, OverSeconds = 0.55f;
        private static Vec3 Near() => new Vec3(0f, 0.98f, -0.80f);

        /// <summary>It is still on the stick (or on the way to its biscuit).</summary>
        public static bool OnStick(ToastGame game) => game.Phase != ToastPhase.Over && (game.Phase != ToastPhase.Away || game.InPhase < ShownFor + OverSeconds);

        /// <summary>How far round it is turned: the stick's own turn, and once round for all to see when it is done.</summary>
        public static float Turned(ToastGame game)
        {
            if (game.Phase != ToastPhase.Away) return game.Angle;
            return game.Angle + 2f * MathF.PI * Ease(game.InPhase / (ShownFor + OverSeconds));
        }

        /// <summary>Square to the stick: the way to the fire, and the way over the top. A side turns from the one to the other and on to who holds it.</summary>
        public static void Frame(Vec3 along, out Vec3 toFire, out Vec3 over)
        {
            var fire = new Vec3(0f, -0.25f, 1f);
            toFire = (fire - along * Vec3.Dot(fire, along)).Normalized();
            over = Vec3.Cross(along, toFire).Normalized();
        }

        /// <summary>The i-th biscuit on the plate.</summary>
        public static Vec3 OnBiscuit(int i) => Table + new Vec3((i - 1) * 0.150f, PlateY + 0.032f, i == 1 ? 0.045f : -0.035f);

        /// <summary>A flame of the hearth's: how high and how wide it is just now, 1 as a rule.</summary>
        public static void Flame(float clock, int i, float crackle, float flare, out float high, out float wide, out float lean)
        {
            float quick = 5.2f + 0.9f * i;
            high = 0.86f + 0.16f * MathF.Sin(clock * quick + i * 1.7f) + 0.10f * MathF.Sin(clock * quick * 2.3f + i);
            // It draws in before it leaps up
            high *= 1f - 0.28f * crackle + 0.95f * flare;
            wide = 1f + 0.06f * MathF.Sin(clock * quick * 1.3f + i * 2.1f) - 0.12f * crackle + 0.30f * flare;
            lean = 7f * MathF.Sin(clock * 2.1f + i * 2.3f);
        }

        /// <summary>The flames that move, before the hearth's own: how many, where the foot of each is, and how high it is (m).</summary>
        public const int Flames = 5;
        public static Vec3 FlameAt(int i, out float high)
        {
            int off = (i + 1) / 2 * (i % 2 == 0 ? 1 : -1);
            high = off == 0 ? 0.92f : Math.Abs(off) == 1 ? 0.76f : 0.58f;
            return new Vec3(off * 0.42f + 0.03f, 0.17f, 0.10f + 0.04f * Math.Abs(off));
        }

        /// <summary>
        /// The i-th marshmallow on its biscuit: its middle, the way it lies, which way its side 0 looks, and how much it is squashed as it
        /// comes down (1 not at all).
        /// </summary>
        public static void Rests(ToastGame game, int i, out Vec3 at, out Vec3 along, out Vec3 side0, out float squash)
        {
            float since = i == game.Now && game.Phase == ToastPhase.Away ? game.InPhase - ShownFor - OverSeconds : 9f;
            squash = 1f - 0.30f * MathF.Exp(-5f * Math.Max(0f, since)) * MathF.Cos(16f * Math.Max(0f, since));
            float yaw = 0.35f - 0.35f * i;
            along = new Vec3(MathF.Sin(yaw), 0f, MathF.Cos(yaw));
            at = OnBiscuit(i) + new Vec3(0f, Radius * squash - 0.006f, 0f);
            side0 = Vec3.Up;
        }

        // ---- Its colour --------------------------------------------------------------------------

        private static readonly ArtColor Raw = new ArtColor(1.00f, 0.965f, 0.93f), Cream = new ArtColor(1.00f, 0.90f, 0.70f), Gold = new ArtColor(0.95f, 0.70f, 0.30f),
            Amber = new ArtColor(0.80f, 0.46f, 0.15f), Brown = new ArtColor(0.40f, 0.21f, 0.10f), Black = new ArtColor(0.085f, 0.065f, 0.06f);

        /// <summary>What colour a side is that is toasted so much.</summary>
        public static ArtColor Colour(float toasted)
        {
            if (toasted < 0.28f) return Mix(Raw, Cream, toasted / 0.28f);
            if (toasted < 0.55f) return Mix(Cream, Gold, (toasted - 0.28f) / 0.27f);
            if (toasted < 0.82f) return Mix(Gold, Amber, (toasted - 0.55f) / 0.27f);
            if (toasted < 1.02f) return Mix(Amber, Brown, (toasted - 0.82f) / 0.20f);
            return Mix(Brown, Black, (toasted - 1.02f) / 0.22f);
        }

        private static ArtColor Mix(ArtColor a, ArtColor b, float t)
        {
            t = Math.Clamp(t, 0f, 1f);
            return new ArtColor(a.R + (b.R - a.R) * t, a.G + (b.G - a.G) * t, a.B + (b.B - a.B) * t);
        }

        /// <summary>
        /// The i-th one's colour at dot x round it and y along it. Across dots go once round: dot 0 is where side 0 is. The ends,
        /// where the stick goes in and where the tip comes out, stay paler, and it is speckled as toast is.
        /// </summary>
        public static ArtColor Dot(ToastGame game, int i, int x, int y)
        {
            float side = (x + 0.5f) / Across * ToastGame.Sides;
            int below = (int)MathF.Floor(side);
            float t = side - below;
            t = t * t * (3f - 2f * t);
            float at = game.Toasted(i, below) * (1f - t) + game.Toasted(i, below + 1) * t;
            float end = Math.Abs((y + 0.5f) / Along - 0.5f) * 2f;
            at *= 1.04f - 0.22f * end * end * end;
            // The same speckles every time
            uint h = (uint)(x * 73856093) ^ (uint)(y * 19349663) ^ (uint)((i + 1) * 83492791);
            h = (h ^ h >> 13) * 1274126177u;
            // The ends are one row of dots each: speckled, they would be a wheel of rays
            at += ((h >> 16 & 255) / 255f - 0.5f) * 0.16f * Math.Min(1f, at * 2f) * Math.Clamp((1f - end) * 8f, 0f, 1f);
            return Colour(at);
        }

        private static float Ease(float t)
        {
            t = Math.Clamp(t, 0f, 1f);
            return t * t * (3f - 2f * t);
        }
    }
}
