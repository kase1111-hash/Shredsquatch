using System;
using Shredsquatch.Art;

namespace Shredsquatch.MiniGames
{
    /// <summary>
    /// Where the pucks are drawn that are not just sliding along, how the way is dotted, and where the shuffleboard is
    /// seen from. Space: ShuffleTable's. Engine-free, no garbage.
    /// </summary>
    public static class ShuffleLook
    {
        /// <summary>The gutter's floor and the tray behind the far edge, under the wood (m).</summary>
        public const float GutterDeep = 0.07f, TrayDeep = 0.26f;

        /// <summary>The gutter's middle.</summary>
        public const float GutterX = 0.408f;

        /// <summary>The pucks to come are piled at the near end: the player's on the right, hers on the left.</summary>
        public const float PileX = 0.255f, PileZ = 0.115f;

        /// <summary>The dots on the way: at the most so many, so far apart (m).</summary>
        public const int Dots = 22;
        private const float DotApart = 0.42f;

        public static void Stage(ShuffleGame game, bool tall, out Vec3 eye, out Vec3 look, out float fieldOfView)
        {
            const float wood = ShuffleTable.Height;
            fieldOfView = tall ? 58f : 42f;
            float down = 0f;
            if (game.Phase == ShufflePhase.Slide)
            {
                // Along with the puck, but it gets away a little
                down = Ease((game.Sim.Pucks[game.Now].Z - 0.8f) / 7.2f);
            }
            else if (game.Phase == ShufflePhase.Rest || game.Over)
            {
                down = 1f;
            }

            if (down <= 0f && !game.MyTurn)
            {
                // Over her shoulder
                eye = new Vec3(0f, 2.45f, tall ? -2.5f : -2.0f);
                look = new Vec3(0f, tall ? 0.5f : 0.75f, 1.6f);
                return;
            }
            Vec3 near = new Vec3(0f, tall ? 2.0f : 1.85f, tall ? -1.15f : -0.95f), nearLook = new Vec3(0f, wood - (tall ? 0.35f : 0.05f), 2.6f);
            Vec3 far = new Vec3(0f, tall ? 2.35f : 2.0f, tall ? 5.7f : 6.0f), farLook = new Vec3(0f, wood - (tall ? 0.12f : 0.02f), 8.05f);
            eye = Vec3.Lerp(near, far, down);
            look = Vec3.Lerp(nearLook, farLook, down);
        }

        /// <summary>Puck i's middle on its underside, how it is turned (radians), and how big it is: 0 for one that is away.</summary>
        public static Vec3 Puck(ShuffleGame game, int i, out float turned, out float size)
        {
            const float wood = ShuffleTable.Height;
            Puck p = game.Sim.Pucks[i];
            size = 1f;
            turned = i * 0.7f;
            float fallen, down;
            switch (p.State)
            {
                case PuckState.Waiting:
                    if (i == game.Now && !game.Over) return new Vec3(0f, wood, ShuffleTable.StartZ + 0.10f * Math.Min(0f, game.Reach));
                    int under = Math.Max(0, ShuffleSim.All - 1 - i) / 2;
                    return new Vec3(ShuffleSim.IsMine(i) ? PileX : -PileX, wood + under * ShuffleTable.PuckHeight, PileZ);
                case PuckState.OnTable:
                    // It turns slowly as it goes
                    turned += p.Z * 0.9f;
                    return new Vec3(p.X, wood, p.Z);
                case PuckState.Gutter:
                    fallen = Ease(p.Gone / 0.16f);
                    turned += p.Z * 0.9f;
                    return new Vec3(p.X + (MathF.Sign(p.X) * GutterX - p.X) * fallen, wood - GutterDeep * fallen, p.Z);
                case PuckState.Fallen:
                    down = Math.Min(TrayDeep, 0.5f * 9.8f * p.Gone * p.Gone);
                    turned += 9f + p.Gone * 3f;
                    // One beside the other in the tray
                    return new Vec3(p.X * (1f - 0.3f * Ease(p.Gone)), wood - down, p.Z);
                default:
                    size = 1f - Ease((p.Gone - 0.45f) / 0.35f);
                    return new Vec3(p.X, wood + 0.10f * Ease(p.Gone / 0.5f), p.Z);
            }
        }

        /// <summary>The same while nobody plays: piled up at the near end, and two that somebody left at the far one.</summary>
        public static Vec3 Resting(int i, out float turned, out float size)
        {
            turned = i * 0.7f;
            size = 1f;
            bool mine = ShuffleSim.IsMine(i);
            if (i >= 6) return new Vec3(mine ? 0.10f : -0.15f, ShuffleTable.Height, mine ? 8.55f : 7.9f);
            return new Vec3(mine ? PileX : -PileX, ShuffleTable.Height + (i / 2) * ShuffleTable.PuckHeight, PileZ);
        }

        /// <summary>How far the way is turned from straight down the table (radians, + to the right).</summary>
        public static float WayTurn(ShuffleGame game) => MathF.Atan2(game.Aim, ShuffleTable.Length - ShuffleTable.StartZ);

        /// <summary>The i-th dot of the way a puck points: false past the end of what is shown.</summary>
        public static bool Dot(ShuffleGame game, int i, out float x, out float z)
        {
            x = z = 0f;
            if (!game.MyTurn || game.Phase > ShufflePhase.Hold) return false;
            // They run along
            z = ShuffleTable.StartZ + ShuffleTable.PuckRadius + 0.06f + (i + game.Clock * 1.4f % 1f) * DotApart;
            float end = Math.Min(ShuffleTable.Length - 0.05f, ShuffleTable.StartZ + game.Level.WayShown);
            if (z > end) return false;
            x = game.Aim * (z - ShuffleTable.StartZ) / (ShuffleTable.Length - ShuffleTable.StartZ);
            return Math.Abs(x) < ShuffleTable.Half - 0.02f;
        }

        internal static float Ease(float t)
        {
            t = Math.Clamp(t, 0f, 1f);
            return t * t * (3f - 2f * t);
        }
    }
}
