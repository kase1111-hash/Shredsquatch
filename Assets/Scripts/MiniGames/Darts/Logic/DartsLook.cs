using System;
using Shredsquatch.Art;

namespace Shredsquatch.MiniGames
{
    /// <summary>
    /// Where the darts and the player's hand are drawn while DartsGame is played: in the hand, in the air, in the board.
    /// Space: DartsGame's; a dart is put down by its point and the way it points. Engine-free, no garbage.
    /// </summary>
    public static class DartsLook
    {
        /// <summary>The thrower's eye.</summary>
        public static readonly Vec3 Eye = new Vec3(0f, 1.68f, -0.02f);

        /// <summary>Where the regular's dart leaves the hand (its point).</summary>
        private static readonly Vec3 RegularsHand = new Vec3(0.02f, 1.62f, 0.34f);

        /// <summary>How far before the eye the player's dart is held, and how far right of and below the line to where it points.</summary>
        private const float Before = 0.78f, Right = 0.040f, Below = 0.074f;

        /// <summary>A dart's point goes this far into the board (m).</summary>
        private const float Into = 0.012f;

        /// <summary>The hand goes out after its dart, down, and comes up again with the next one (s).</summary>
        private const float FollowSeconds = 0.22f, AwaySeconds = 0.5f, UpSeconds = 0.28f;

        /// <summary>The place on the board's face that this points at.</summary>
        public static Vec3 OnFace(float x, float y) => new Vec3(x, DartsBoard.MiddleY + y, DartsBoard.FaceZ);

        /// <summary>
        /// A dart in the board: its tail hangs up and out a little, so that the next one's place is seen past it. quiver:
        /// seconds since it struck.
        /// </summary>
        public static void Stuck(in DartsHit hit, float quiver, out Vec3 point, out Vec3 along)
        {
            point = OnFace(hit.X, hit.Y) + new Vec3(0f, 0f, Into);
            float shake = quiver < 0.5f ? 0.09f * (1f - quiver / 0.5f) * MathF.Sin(quiver * 85f) : 0f;
            along = new Vec3(-0.5f * hit.X, -0.17f - 0.4f * hit.Y + shake, 1f).Normalized();
        }

        /// <summary>The player's hand with the dart in it. Off the picture, below, when it holds none.</summary>
        public static void Hand(DartsGame game, out Vec3 point, out Vec3 along, out bool hasDart)
        {
            Vec3 aim = OnFace(game.AimX, game.AimY), way = (aim - Eye).Normalized();
            float before = Before, low = 0f;
            hasDart = false;
            if (game.Aiming)
            {
                hasDart = true;
                // Up it comes; held, it is drawn back to the cheek
                float up = 1f - DartsHand.Ease(game.InPhase / UpSeconds);
                low = 0.20f * up;
                before -= 0.10f * DartsHand.Ease(game.Held / DartsHand.SettleSeconds);
            }
            else
            {
                float since = !game.MyTurn ? 9f : game.Phase == DartsPhase.Flight ? game.InPhase : DartsGame.FlightSeconds + game.InPhase;
                if (game.Phase == DartsPhase.StepUp || game.Phase == DartsPhase.Over) since = 9f;
                before += 0.12f * DartsHand.Ease(since / FollowSeconds) - 0.05f;
                low = 0.32f * DartsHand.Ease((since - 0.12f) / AwaySeconds);
            }
            point = Eye + way * before + new Vec3(Right, -Below - low, 0f);
            along = (aim - point).Normalized();
        }

        /// <summary>The dart in the air.</summary>
        public static void Flying(DartsGame game, out Vec3 point, out Vec3 along)
        {
            Stuck(game.Hit(game.Thrown - 1), 1f, out Vec3 to, out Vec3 last);
            Vec3 from = RegularsHand;
            if (game.MyTurn)
            {
                Vec3 aim = OnFace(game.AimX, game.AimY);
                from = Eye + (aim - Eye).Normalized() * (Before + 0.05f) + new Vec3(Right, -Below, 0f);
            }
            float t = Math.Clamp(game.InPhase / DartsGame.FlightSeconds, 0f, 1f), rise = game.MyTurn ? 0.05f : 0.09f;
            point = Vec3.Lerp(from, to, t) + new Vec3(0f, 4f * rise * t * (1f - t), 0f);
            Vec3 way = to - from + new Vec3(0f, 4f * rise * (1f - 2f * t), 0f);
            along = t > 0.95f ? last : way.Normalized();
        }

        /// <summary>
        /// How big the ring round the place is (m): it draws together as the hand steadies, and shows how far the hand may
        /// still wander from where it is leant.
        /// </summary>
        public static float RingRadius(DartsGame game)
        {
            return 0.013f + game.Level.Wander * 0.62f * DartsHand.Shake(game.Level, game.Held);
        }
    }
}
