using System;
using Shredsquatch.Art;

namespace Shredsquatch.MiniGames
{
    /// <summary>
    /// Where the regular is and what they are doing, moment by moment: beside the board while the player throws,
    /// at the line when it is their own turn, glad of a good dart whoever threw it, and waving at riders while nobody plays. Space:
    /// DartsGame's. Engine-free, no garbage.
    /// </summary>
    public sealed class DartsRegular
    {
        /// <summary>Beside the board, out of the player's sight and of the darts' way; and at the line.</summary>
        public const float WaitX = 1.08f, WaitZ = 1.45f, LineX = -0.13f, LineZ = -0.27f;

        /// <summary>From the one to the other within the time a turn takes to begin (m/s, rad/s).</summary>
        private const float WalkSpeed = 2.6f, TurnSpeed = 9f;

        // Facing the room from beside the board: over the thrower's shoulder
        private const float WaitYaw = MathF.PI + 0.55f;

        private DartsStance _stance;
        private float _glad;

        public float X { get; private set; } = WaitX;
        public float Z { get; private set; } = WaitZ;

        /// <summary>Clockwise from the board (radians).</summary>
        public float Yaw { get; private set; } = WaitYaw;

        public float Time { get; private set; }
        public ref readonly DartsStance Stance => ref _stance;

        /// <summary>There is a dart in their hand.</summary>
        public bool HasDart { get; private set; }

        /// <summary>Back beside the board at once: a new lodge.</summary>
        public void Reset()
        {
            X = WaitX;
            Z = WaitZ;
            Yaw = WaitYaw;
            _stance = default;
            _glad = 0f;
        }

        /// <summary>Time goes by; game is the one being played, or null.</summary>
        public void Step(DartsGame game, float seconds)
        {
            if (game != null && game.Hurrying) seconds *= DartsGame.Hurry;
            Time += seconds;

            bool turn = game != null && !game.MyTurn && !game.Over && !(game.Phase == DartsPhase.Total && game.InPhase > 0.45f);
            float dx = (turn ? LineX : WaitX) - X, dz = (turn ? LineZ : WaitZ) - Z, left = MathF.Sqrt(dx * dx + dz * dz);
            bool walks = left > 0.02f;
            float goes = Math.Min(left, WalkSpeed * seconds);
            if (walks)
            {
                X += dx / left * goes;
                Z += dz / left * goes;
            }

            float wants = walks && left > 0.25f ? MathF.Atan2(dx, dz) : turn ? -DartsPose.SideOn : WaitYaw;
            float off = wants - Yaw;
            off -= 2f * MathF.PI * MathF.Round(off / (2f * MathF.PI));
            Yaw += Math.Clamp(off, -TurnSpeed * seconds, TurnSpeed * seconds);

            bool landed = game != null && (game.Phase == DartsPhase.Landed || game.Phase == DartsPhase.Total) && game.InPhase < 0.1f;
            if (landed && game.Hit(game.Thrown - 1).Score >= (game.MyTurn ? DartsBoard.Bullseye : 25)) _glad = 0.8f;
            _glad = Math.Max(0f, _glad - seconds);

            bool atLine = turn && left < 0.12f;
            bool won = game != null && game.Over && game.Result.Outcome == MiniGameOutcome.Lost;
            // Holding out the arm a moment after the dart has gone, then down again; a dart that is worth it is cheered
            bool throws = atLine && _glad <= 0f && (game.Phase == DartsPhase.Aim || game.Phase == DartsPhase.Flight || game.Phase == DartsPhase.StepUp || game.InPhase < 0.18f);
            bool lets = atLine && game.Phase != DartsPhase.Aim && game.Phase != DartsPhase.StepUp;
            Go(ref _stance.Ready, throws || atLine && _glad <= 0f && game.Phase == DartsPhase.Landed ? 1f : 0f, 7f * seconds);
            Go(ref _stance.Out, lets ? 1f : 0f, (lets ? 14f : 6f) * seconds);
            Go(ref _stance.Cheer, _glad > 0f || won ? 1f : 0f, 6f * seconds);
            // Now and then a wave: to riders who go by, and to one who has just played
            bool waves = game == null ? Time % 7f < 2.2f : game.Over && !won;
            Go(ref _stance.Wave, waves ? 1f : 0f, 4f * seconds);
            Go(ref _stance.Walk, walks && left > 0.1f ? 1f : 0f, 8f * seconds);
            Go(ref _stance.LookYaw, turn && !walks ? DartsPose.SideOn : game != null && game.MyTurn && !game.Over ? 0.75f : 0f, 5f * seconds);

            HasDart = turn && game.Thrown < DartsGame.Each && (game.Phase == DartsPhase.StepUp || game.Phase == DartsPhase.Aim || game.Phase == DartsPhase.Landed && game.InPhase > 0.25f);
        }

        private static void Go(ref float value, float to, float step)
        {
            value += Math.Clamp(to - value, -step, step);
        }
    }
}
