using System;
using Shredsquatch.Art;

namespace Shredsquatch.MiniGames
{
    /// <summary>
    /// Where Granny is and what she is doing, moment by moment: beside the table while the player pushes, round its near end
    /// for a turn of her own, glad of a good push whoever made it, and waving at riders while nobody plays. Space:
    /// ShuffleTable's; Room is the side of the table that is not at the wall. Engine-free, no garbage.
    /// </summary>
    public sealed class ShuffleRival
    {
        /// <summary>Beside the table (to the room's side), and at its end.</summary>
        public const float WaitX = 1.02f, WaitZ = 1.55f, EndZ = -0.36f;

        // Past the corner
        private const float CornerX = 0.80f;

        private const float WalkSpeed = 3.0f, TurnSpeed = 10f;

        private ShuffleStance _stance;
        private float _glad;

        public int Room { get; private set; } = 1;
        public float X { get; private set; } = WaitX;
        public float Z { get; private set; } = WaitZ;

        /// <summary>Clockwise from down the table (radians).</summary>
        public float Yaw { get; private set; }

        public float Time { get; private set; }
        public ref readonly ShuffleStance Stance => ref _stance;

        // Toward the table and a little up to its near end, where whoever plays stands
        private float WaitYaw => Room * (MathF.PI + 0.75f);

        /// <summary>Beside the table at once: another lodge. room: +1 or -1.</summary>
        public void Reset(int room)
        {
            Room = room < 0 ? -1 : 1;
            X = Room * WaitX;
            Z = WaitZ;
            Yaw = WaitYaw;
            _stance = default;
            _glad = 0f;
        }

        /// <summary>Time goes by; game is the one being played, or null.</summary>
        public void Step(ShuffleGame game, float seconds)
        {
            if (game != null && game.Hurrying) seconds *= ShuffleGame.Hurry;
            Time += seconds;

            bool turn = game != null && !game.MyTurn && (game.Phase < ShufflePhase.Slide || game.Phase == ShufflePhase.Slide && game.InPhase < 0.55f);
            // Round the corner, not through the table
            float side = Room * X, toX, toZ;
            if (turn)
            {
                bool round = Z < EndZ + 0.12f;
                toX = round ? 0f : Room * Math.Max(CornerX, Math.Min(WaitX, side));
                toZ = EndZ;
            }
            else
            {
                bool round = side > CornerX - 0.02f;
                toX = round ? Room * WaitX : Room * CornerX;
                toZ = round ? WaitZ : EndZ;
            }
            float dx = toX - X, dz = toZ - Z, left = MathF.Sqrt(dx * dx + dz * dz), goes = Math.Min(left, WalkSpeed * seconds);
            bool walks = left > 0.02f;
            if (walks)
            {
                X += dx / left * goes;
                Z += dz / left * goes;
            }
            bool atEnd = turn && Math.Abs(X) < 0.04f && Z < EndZ + 0.04f;

            float wants = walks && !atEnd ? MathF.Atan2(dx, dz) : turn ? 0f : WaitYaw;
            float off = wants - Yaw;
            off -= 2f * MathF.PI * MathF.Round(off / (2f * MathF.PI));
            Yaw += Math.Clamp(off, -TurnSpeed * seconds, TurnSpeed * seconds);

            bool lies = game != null && game.Phase == ShufflePhase.Rest && game.InPhase < 0.1f;
            if (lies && game.Sim.PointsOf(game.Now) >= 3) _glad = 1.0f;
            _glad = Math.Max(0f, _glad - seconds);

            bool won = game != null && game.Over && game.Result.Outcome == MiniGameOutcome.Lost;
            Go(ref _stance.Ready, atEnd ? 1f : 0f, 6f * seconds);
            Go(ref _stance.Reach, atEnd ? game.Reach : 0f, 9f * seconds);
            Go(ref _stance.Cheer, _glad > 0f && !walks || won ? 1f : 0f, 6f * seconds);
            // Now and then a wave: to riders who go by, and to one who has just played
            bool waves = game == null ? (Time + 3f) % 8f < 2.2f : game.Over && !won;
            Go(ref _stance.Wave, waves ? 1f : 0f, 4f * seconds);
            Go(ref _stance.Walk, walks && left > 0.06f ? 1f : 0f, 9f * seconds);
            // She watches the puck go down the table
            bool slides = game != null && !turn && !walks && (game.Phase == ShufflePhase.Slide || game.Phase == ShufflePhase.Rest);
            Go(ref _stance.LookYaw, slides ? Room * 1.1f : 0f, 5f * seconds);
        }

        /// <summary>Where the puck to be pushed is, in the space of a body of this size: she leans at the table's end, turned along it.</summary>
        public Vec3 Puck(float size) => new Vec3(-X, ShuffleTable.Height + ShuffleTable.PuckHeight, ShuffleTable.StartZ - Z) * (1f / size);

        private static void Go(ref float value, float to, float step) => value += Math.Clamp(to - value, -step, step);
    }
}
