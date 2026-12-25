using System;
using Shredsquatch.Art;

namespace Shredsquatch.MiniGames
{
    /// <summary>
    /// Where everything of the ice fishing is drawn while FishingGame is played, and where it is seen from: the rod
    /// bending over the hole, the float, the shadows under the ice and the fish that comes out. Space: FishingGame's, y 0
    /// the lake's ice. Engine-free, no garbage.
    /// </summary>
    public static class FishingLook
    {
        /// <summary>The ice is swept clear this far round the hole, and the hole itself (m).</summary>
        public const float ClearRadius = 1.22f, HoleRadius = 0.30f;

        /// <summary>How high the clear ice, the shadows in it and the water lie over the lake's ice (m).</summary>
        public const float ClearY = 0.022f, ShadowY = 0.032f, WaterY = 0.040f;

        /// <summary>The rack behind the hole: how high its pole is, how far off, and from one fish to the next (m).</summary>
        public const float RackY = 1.30f, RackZ = 1.72f, RackApart = 0.34f;

        /// <summary>The seat of who fishes.</summary>
        public const float StoolZ = -2.25f;

        /// <summary>The other fish that go round under the ice, the one that comes to the bait not among them.</summary>
        public const int Passers = 2;

        /// <summary>The hand on the rod.</summary>
        public static readonly Vec3 Grip = new Vec3(0.36f, 0.52f, -1.42f);

        public static void Stage(FishingGame game, bool tall, out Vec3 eye, out Vec3 look, out float fieldOfView)
        {
            // On a tall screen a little from the right, or the hand on the rod would not be in the picture
            eye = new Vec3(tall ? 0.10f : 0f, 1.16f, tall ? -2.55f : -2.35f);
            look = new Vec3(tall ? 0.16f : 0f, tall ? 0.42f : 0.46f, 0.35f);
            fieldOfView = tall ? 60f : 54f;
            if (game.Over)
            {
                // The day's catch on its rack
                eye = new Vec3(0f, 1.22f, tall ? -0.75f : -0.95f);
                look = new Vec3(0f, tall ? 0.55f : 0.66f, RackZ);
                fieldOfView = tall ? 60f : 50f;
            }
        }

        // ---- The rod -----------------------------------------------------------------------------

        /// <summary>A place on the rod, t 0 at the grip to 1 at its tip. No game: it leans on its forked stick.</summary>
        public static Vec3 Rod(FishingGame game, float t)
        {
            Vec3 tip = new Vec3(0.02f, 0.62f, -0.02f), bow = new Vec3(0f, 0.10f, 0f);
            Vec3 grip = Grip;
            if (game != null)
            {
                float held = game.Phase == FishingPhase.Reel ? game.Tension : 0f, lift = game.Lift;
                if (game.Phase == FishingPhase.Bite) held = 0.45f * game.Dip;
                if (game.Phase == FishingPhase.Land) lift = Math.Max(lift, 1f - 0.4f * Ease((game.InPhase - 1.2f) / 0.6f));
                float shake = game.Phase == FishingPhase.Reel ? 0.018f * game.Pulls * MathF.Sin(game.Clock * 38f) : 0f;
                // Held up against the fish it bends right over, and its tip goes down and out over the hole
                tip += new Vec3(0.42f * game.Lean + shake, 0.24f * lift - 0.30f * held + 0.6f * shake, -0.10f * lift + 0.04f * held);
                bow += new Vec3(0.24f * game.Lean, 0.12f * lift + 0.26f * held, 0f);
                grip += new Vec3(0.10f * game.Lean, 0.05f * lift + 0.10f * held, 0f);
                if (game.Phase == FishingPhase.Nibble) tip += new Vec3(0f, -0.10f * game.Dip, 0f);
            }
            Vec3 middle = Vec3.Lerp(grip, tip, 0.55f) + bow;
            Vec3 a = Vec3.Lerp(grip, middle, t), b = Vec3.Lerp(middle, tip, t);
            return Vec3.Lerp(a, b, t);
        }

        /// <summary>The way the rod leaves the hand.</summary>
        public static Vec3 RodWay(FishingGame game) => (Rod(game, 0.12f) - Rod(game, 0f)).Normalized();

        /// <summary>
        /// The crank on the reel: its axle, the way it points from there, and its knob with the other hand on it. It goes
        /// round while the line comes in, and backwards when a fish takes some.
        /// </summary>
        public static void Crank(FishingGame game, out Vec3 axle, out Vec3 way, out Vec3 knob)
        {
            Frame(game, out Vec3 right, out Vec3 up, out Vec3 along);
            axle = Rod(game, 0f) + right * FishingArt.Axle.X + up * FishingArt.Axle.Y + along * FishingArt.Axle.Z;
            float turned = -(game.LineAtFirst - game.LineLeft) * 9f;
            way = up * MathF.Cos(turned) + along * -MathF.Sin(turned);
            knob = axle + way * FishingArt.CrankRadius - right * 0.022f;
        }

        /// <summary>The way the crank faces: square to its axle and to the way it points.</summary>
        public static Vec3 CrankFront(FishingGame game)
        {
            Frame(game, out Vec3 right, out _, out _);
            Crank(game, out _, out Vec3 way, out _);
            return Vec3.Cross(right, way);
        }

        private static void Frame(FishingGame game, out Vec3 right, out Vec3 up, out Vec3 along)
        {
            along = RodWay(game);
            right = Vec3.Cross(Vec3.Up, along).Normalized();
            up = Vec3.Cross(along, right);
        }

        /// <summary>The line comes down here: to the float, or to the mouth of the fish that hangs on it.</summary>
        public static Vec3 LineEnd(FishingGame game)
        {
            if (game != null && game.Phase == FishingPhase.Land && game.InPhase < HeldUntil)
            {
                Landed(game, out Vec3 mouth, out _);
                return mouth;
            }
            return Float(game);
        }

        /// <summary>The float in the hole, on its way under with a bite.</summary>
        public static Vec3 Float(FishingGame game)
        {
            float clock = game != null ? game.Clock : 0f, y = WaterY + 0.045f + 0.006f * MathF.Sin(clock * 2.1f);
            if (game == null) return new Vec3(0f, y, 0f);
            float x = 0f, z = 0f;
            y -= 0.13f * game.Dip;
            if (game.Phase == FishingPhase.Jig) y += 0.10f * game.Lift;
            if (game.Phase == FishingPhase.Reel)
            {
                x = 0.18f * game.Swims;
                z = 0.07f;
            }
            return new Vec3(x, y, z);
        }

        /// <summary>Whether the float is seen: not while a fish has it down, nor while one hangs on the line.</summary>
        public static bool HasFloat(FishingGame game)
        {
            return game == null || game.Phase == FishingPhase.Jig || game.Phase == FishingPhase.Nibble || game.Phase == FishingPhase.Bite && game.Dip < 0.9f;
        }

        // ---- Under the ice -----------------------------------------------------------------------

        /// <summary>
        /// The shadow of the fish that comes to the bait: where, the way it swims (radians from +z toward +x) and how
        /// long. False when there is none.
        /// </summary>
        public static bool Shadow(FishingGame game, out Vec3 at, out float yaw, out float length)
        {
            at = default;
            yaw = length = 0f;
            if (game == null || game.Fish == FishingCatch.None || game.Phase == FishingPhase.Land) return false;
            length = 0.9f * FishingKinds.Length(game.Fish, game.Grams);
            // A long one stays further out, so that all of it is seen
            float near = HoleRadius * 0.55f + 0.5f * length, far = ClearRadius * 0.98f, r, turn = game.Round, wag = 0.10f * MathF.Sin(game.Clock * 7f);
            if (game.Phase == FishingPhase.Reel)
            {
                // Off it goes, away from the rod and to the one side and the other, and is drawn in again
                r = near + (ClearRadius * 0.92f - near) * Math.Clamp(game.LineLeft / game.LineAtFirst, 0f, 1.15f);
                turn += Near(0.95f * game.Swims - turn) * Ease(game.InPhase / 0.5f);
                r = near + 0.10f + (r - near - 0.10f) * Ease(game.InPhase / 0.5f);
                yaw = turn + (0.10f + 0.25f * game.Pulls) * MathF.Sin(game.Clock * (9f + 9f * game.Pulls));
            }
            else if (game.Phase == FishingPhase.Jig)
            {
                // Round and round, nearer and nearer
                float interest = Math.Clamp((game.Interest - FishingGame.ShadowFrom) / (1f - FishingGame.ShadowFrom), 0f, 1f);
                r = far + (near + 0.12f - far) * interest;
                yaw = turn + MathF.PI * 0.5f + wag;
            }
            else
            {
                // It turns in, and looks; and comes for the bait with every nibble
                r = near + 0.12f - 0.12f * game.Dip;
                yaw = turn + MathF.PI * (0.5f + 0.5f * (game.Phase == FishingPhase.Bite ? 1f : Ease(game.InPhase / 0.5f))) + wag;
            }
            at = new Vec3(r * MathF.Sin(turn), ShadowY, r * MathF.Cos(turn));
            length *= Shown(at);
            return length > 0.02f;
        }

        // The same turn, the short way round
        private static float Near(float turn) => turn - 2f * MathF.PI * MathF.Round(turn / (2f * MathF.PI));

        /// <summary>One of those that only pass by.</summary>
        public static void Passer(float clock, int i, out Vec3 at, out float yaw, out float length)
        {
            float way = i % 2 == 0 ? 1f : -1f, turn = way * clock * (0.42f + 0.13f * i) + i * 2.4f;
            float r = 0.82f + 0.22f * MathF.Sin(clock * 0.37f + i * 1.9f);
            at = new Vec3(r * MathF.Sin(turn), ShadowY - 0.004f, r * MathF.Cos(turn));
            yaw = turn + way * MathF.PI * 0.5f + 0.12f * MathF.Sin(clock * 6f + i);
            length = (0.20f + 0.05f * i) * Shown(at);
        }

        // Under the snow round the clear ice nothing is seen: a shadow sinks away before it gets there
        private static float Shown(Vec3 at)
        {
            float r = MathF.Sqrt(at.X * at.X + at.Z * at.Z);
            return Math.Clamp((ClearRadius + 0.10f - r) / 0.16f, 0f, 1f);
        }

        // ---- Out of the water --------------------------------------------------------------------

        // Out of the hole, up on the line, and over to the rack (s)
        private const float UpSeconds = 0.34f, HeldUntil = 1.18f;

        /// <summary>The fish just landed: its mouth, and the lean of its body to the side as it wriggles (radians). It hangs, its side to who fishes.</summary>
        public static void Landed(FishingGame game, out Vec3 mouth, out float sway)
        {
            float t = game.InPhase, length = FishingKinds.Length(game.Fish, game.Grams), up = Ease(t / UpSeconds);
            var held = new Vec3(0f, 0.30f + length, -0.35f);
            mouth = Vec3.Lerp(new Vec3(0f, -0.05f, 0f), held, up) + new Vec3(0f, 0.16f * MathF.Sin(MathF.PI * Math.Clamp(t / UpSeconds, 0f, 1f)), 0f);
            float quiet = 1f - 0.75f * Ease(t / FishingGame.LandSeconds);
            sway = 0.30f * quiet * MathF.Sin(t * 17f);
            if (t <= HeldUntil) return;

            float over = Ease((t - HeldUntil) / (FishingGame.LandSeconds - HeldUntil));
            Vec3 to = game.LastHangs >= 0 ? Hangs(game.LastHangs) : new Vec3(1.15f, 0.30f, 0.45f);
            mouth = Vec3.Lerp(held, to, over) + new Vec3(0f, 0.35f * MathF.Sin(MathF.PI * over), 0f);
        }

        /// <summary>The mouth of the i-th fish on the rack: from the middle outward, by turns.</summary>
        public static Vec3 Hangs(int i)
        {
            // 2, 3, 1, 4, 0, 5
            int place = FishingGame.MostShown / 2 - 1 + (i % 2 == 0 ? -(i / 2) : i / 2 + 1);
            return new Vec3((place - 0.5f * (FishingGame.MostShown - 1)) * RackApart, RackY - 0.05f, RackZ - 0.03f);
        }

        /// <summary>The mark over the hole when there is a bite: it jumps up, and hangs there.</summary>
        public static Vec3 Bang(FishingGame game)
        {
            float t = game.InPhase, up = Ease(t / 0.12f);
            return new Vec3(-0.34f, 0.20f + 0.16f * up + 0.02f * MathF.Sin(t * 16f), 0f);
        }

        /// <summary>Drops thrown up as something comes out of the hole: 1 at once, 0 when they are down again.</summary>
        public static float Splash(FishingGame game)
        {
            if (game == null || game.Phase != FishingPhase.Land || game.InPhase > 0.7f) return 0f;
            return Math.Max(0.001f, game.InPhase / 0.7f);
        }

        /// <summary>...and how wide and how high they are thrown then: up and down again.</summary>
        public static void SplashSize(float splash, out float wide, out float high)
        {
            wide = 0.25f + 0.75f * splash;
            high = 0.02f + 0.72f * 4f * splash * (1f - splash);
        }

        private static float Ease(float t)
        {
            t = Math.Clamp(t, 0f, 1f);
            return t * t * (3f - 2f * t);
        }
    }
}
