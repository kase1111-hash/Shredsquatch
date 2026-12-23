using System;

namespace Shredsquatch.Lake.Curling
{
    public enum CurlingStoneState
    {
        /// <summary>Not thrown yet.</summary>
        Waiting = 0,
        Moving = 1,
        Lying = 2,
        /// <summary>Taken off: short, past the rings or against a side.</summary>
        Out = 3
    }

    /// <summary>One stone on the ice, in the sheet's space.</summary>
    public struct CurlingStone
    {
        public CurlingSide Side;
        public CurlingStoneState State;
        public float X, Z, VelocityX, VelocityZ;

        /// <summary>The way it curls while nothing has touched it (-1, 0, +1), and how far it has turned (radians).</summary>
        public int Curl;
        public float Turned;

        public bool InPlay => State == CurlingStoneState.Moving || State == CurlingStoneState.Lying;

        public float Speed => MathF.Sqrt(VelocityX * VelocityX + VelocityZ * VelocityZ);

        /// <summary>From the middle of the rings to the middle of the stone.</summary>
        public float FromTee
        {
            get
            {
                float dz = Z - CurlingRink.TeeZ;
                return MathF.Sqrt(X * X + dz * dz);
            }
        }
    }

    /// <summary>
    /// The stones on the ice. Ice slows a stone evenly; a turning stone is drawn to one side, more the slower it
    /// goes; sweeping in front of it does less of both; stones that meet share out their speed like the equal
    /// weights they are. Fixed steps of 1/120 s, so the same throw ends at the same place at any frame rate.
    /// </summary>
    public sealed class CurlingSim
    {
        public const float Step = 1f / 120f;
        public const float Friction = 0.6f;

        /// <summary>What sweeping leaves of the friction and of the curl.</summary>
        public const float SweptFriction = 0.85f;
        public const float SweptCurl = 0.5f;

        /// <summary>Of the speed two stones meet with, this much is given back.</summary>
        public const float Bounce = 0.85f;

        /// <summary>A throw is over after this long whatever still moves.</summary>
        public const float MaxSeconds = 14f;

        private const float CurlPull = 0.075f, CurlRest = 0.35f, CurlFade = 2.4f;
        private const float StopSpeed = Friction * Step;
        private const float SpinRate = 1.5f;

        public readonly CurlingStone[] Stones = new CurlingStone[CurlingRink.Stones];

        private float _owed;
        private float _time;

        /// <summary>Stones thrown so far.</summary>
        public int Thrown { get; private set; }

        /// <summary>The stone thrown last, or -1.</summary>
        public int Current => Thrown - 1;

        public bool Moving { get; private set; }

        /// <summary>The hardest knock between two stones since this was last asked (m/s, 0 for none).</summary>
        public float TakeKnock()
        {
            float knock = _knock;
            _knock = 0f;
            return knock;
        }

        private float _knock;

        public void Clear()
        {
            Array.Clear(Stones, 0, Stones.Length);
            Thrown = 0;
            Moving = false;
            _owed = _time = _knock = 0f;
        }

        /// <summary>Let the next stone go from the let-go line.</summary>
        public void Throw(CurlingSide side, CurlingThrow how)
        {
            if (Thrown >= Stones.Length) return;
            Stones[Thrown] = new CurlingStone
            {
                Side = side,
                State = CurlingStoneState.Moving,
                Z = CurlingRink.ReleaseZ,
                VelocityX = how.Speed * MathF.Sin(how.Aim),
                VelocityZ = how.Speed * MathF.Cos(how.Aim),
                Curl = Math.Sign(how.Curl)
            };
            Thrown++;
            Moving = true;
            _owed = _time = _knock = 0f;
        }

        /// <summary>Let time go by. The sweepers sweep in front of the stone thrown last.</summary>
        public void Advance(float seconds, bool swept)
        {
            if (!Moving) return;
            _owed += seconds;
            while (_owed >= Step && Moving)
            {
                _owed -= Step;
                _time += Step;
                StepOnce(swept);
            }
        }

        private void StepOnce(bool swept)
        {
            Moving = false;
            for (int i = 0; i < Thrown; i++)
            {
                if (Stones[i].State != CurlingStoneState.Moving) continue;
                Slide(ref Stones[i], swept && i == Current);
                if (Stones[i].State == CurlingStoneState.Moving) Moving = true;
            }

            for (int i = 0; i < Thrown; i++)
            {
                for (int j = i + 1; j < Thrown; j++) Meet(ref Stones[i], ref Stones[j]);
            }

            if (Moving && _time >= MaxSeconds)
            {
                for (int i = 0; i < Thrown; i++)
                {
                    if (Stones[i].State == CurlingStoneState.Moving) Rest(ref Stones[i]);
                }
                Moving = false;
            }
        }

        private static void Slide(ref CurlingStone stone, bool swept)
        {
            float speed = stone.Speed;
            float slower = speed - Friction * (swept ? SweptFriction : 1f) * Step;
            if (slower <= StopSpeed)
            {
                Rest(ref stone);
                return;
            }

            float ux = stone.VelocityX / speed, uz = stone.VelocityZ / speed;
            float aside = stone.Curl * CurlPull / (CurlRest + speed / CurlFade) * (swept ? SweptCurl : 1f) * Step;
            stone.VelocityX = ux * slower + uz * aside;
            stone.VelocityZ = uz * slower - ux * aside;
            stone.X += stone.VelocityX * Step;
            stone.Z += stone.VelocityZ * Step;
            stone.Turned += stone.Curl * SpinRate * Step * MathF.Min(1f, 0.3f + speed / 3f);

            if (MathF.Abs(stone.X) > CurlingRink.OutX || stone.Z > CurlingRink.OutZ) TakeOff(ref stone);
        }

        private static void Rest(ref CurlingStone stone)
        {
            stone.VelocityX = stone.VelocityZ = 0f;
            stone.State = CurlingStoneState.Lying;
            if (stone.Z < CurlingRink.ShortZ) TakeOff(ref stone);
        }

        private static void TakeOff(ref CurlingStone stone)
        {
            stone.State = CurlingStoneState.Out;
        }

        private void Meet(ref CurlingStone a, ref CurlingStone b)
        {
            if (!a.InPlay || !b.InPlay) return;
            if (a.State != CurlingStoneState.Moving && b.State != CurlingStoneState.Moving) return;

            float dx = b.X - a.X, dz = b.Z - a.Z;
            float squared = dx * dx + dz * dz;
            const float touch = 2f * CurlingRink.StoneRadius;
            if (squared >= touch * touch) return;

            float apart = MathF.Sqrt(squared);
            float nx = apart > 1e-5f ? dx / apart : 0f, nz = apart > 1e-5f ? dz / apart : 1f;

            // Out of each other first, half each
            float overlap = (touch - apart) * 0.5f;
            a.X -= nx * overlap;
            a.Z -= nz * overlap;
            b.X += nx * overlap;
            b.Z += nz * overlap;

            float closing = (a.VelocityX - b.VelocityX) * nx + (a.VelocityZ - b.VelocityZ) * nz;
            if (closing <= 0f) return;

            float given = closing * (1f + Bounce) * 0.5f;
            a.VelocityX -= nx * given;
            a.VelocityZ -= nz * given;
            b.VelocityX += nx * given;
            b.VelocityZ += nz * given;
            a.Curl = b.Curl = 0;
            a.State = b.State = CurlingStoneState.Moving;
            Moving = true;
            if (closing > _knock) _knock = closing;
        }

        /// <summary>The speed that carries a stone this far with nobody sweeping.</summary>
        public static float SpeedFor(float metres) => MathF.Sqrt(2f * Friction * MathF.Max(0f, metres));

        /// <summary>How far a stone at this speed still goes.</summary>
        public static float Reach(float speed, bool swept = false) => speed * speed / (2f * Friction * (swept ? SweptFriction : 1f));

        /// <summary>
        /// How far to the side a stone let go at this speed has been drawn after so many metres of straight
        /// way (always positive: to the side it curls to).
        /// </summary>
        public static float Drift(float speed, float metres)
        {
            var stone = new CurlingStone { State = CurlingStoneState.Moving, VelocityZ = speed, Curl = 1, Z = -metres };
            float x = 0f;
            for (int i = 0; i < (int)(MaxSeconds / Step) && stone.State == CurlingStoneState.Moving && stone.Z < 0f; i++)
            {
                // Out in the open: nothing here takes it off
                float v = stone.Speed, slower = v - Friction * Step;
                if (slower <= StopSpeed) break;
                float ux = stone.VelocityX / v, uz = stone.VelocityZ / v;
                float aside = CurlPull / (CurlRest + v / CurlFade) * Step;
                stone.VelocityX = ux * slower + uz * aside;
                stone.VelocityZ = uz * slower - ux * aside;
                x += stone.VelocityX * Step;
                stone.Z += stone.VelocityZ * Step;
            }
            return x;
        }

        /// <summary>The way a stone must point to come by (x, z) at this speed, curling this way.</summary>
        public static float AimAt(float x, float z, float speed, int curl)
        {
            float ahead = z - CurlingRink.ReleaseZ;
            return MathF.Atan2(x - Math.Sign(curl) * Drift(speed, ahead), ahead);
        }

        /// <summary>Where a stone on its way comes to rest with nobody sweeping and nothing in its way (or leaves the ice).</summary>
        public static void Stop(CurlingStone stone, out float x, out float z)
        {
            for (int i = 0; i < (int)(MaxSeconds / Step) && stone.State == CurlingStoneState.Moving; i++) Slide(ref stone, false);
            x = stone.X;
            z = stone.Z;
        }

        /// <summary>
        /// The way a stone would go with nothing in it: fills xs and zs with points an even distance apart, up
        /// to where it stops or leaves the ice, and says how many.
        /// </summary>
        public static int Path(CurlingThrow how, float apart, float[] xs, float[] zs)
        {
            var stone = new CurlingStone
            {
                State = CurlingStoneState.Moving,
                Z = CurlingRink.ReleaseZ,
                VelocityX = how.Speed * MathF.Sin(how.Aim),
                VelocityZ = how.Speed * MathF.Cos(how.Aim),
                Curl = Math.Sign(how.Curl)
            };
            int count = 0;
            float gone = 0f, next = apart;
            while (stone.State == CurlingStoneState.Moving && count < xs.Length)
            {
                float x = stone.X, z = stone.Z;
                Slide(ref stone, false);
                float dx = stone.X - x, dz = stone.Z - z;
                gone += MathF.Sqrt(dx * dx + dz * dz);
                if (gone < next) continue;
                xs[count] = stone.X;
                zs[count] = stone.Z;
                count++;
                next += apart;
            }
            return count;
        }
    }
}
