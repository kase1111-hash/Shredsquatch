using System;

namespace Shredsquatch.MiniGames
{
    public enum PuckState
    {
        /// <summary>Not pushed yet.</summary>
        Waiting,
        OnTable,
        /// <summary>Down in the gutter.</summary>
        Gutter,
        /// <summary>Over the far edge.</summary>
        Fallen,
        /// <summary>Taken off: it never got past the line.</summary>
        Short
    }

    public struct Puck
    {
        public float X, Z, SpeedX, SpeedZ;
        public PuckState State;

        /// <summary>Seconds since it left the wood, for its fall.</summary>
        public float Gone;
    }

    /// <summary>
    /// The pucks on the table: they slide, slow down, knock each other on, and go over the sides or the far edge. The same
    /// for a real push and for one the other side only thinks about. Steps of a fixed length. Engine-free, no garbage.
    /// </summary>
    public sealed class ShuffleSim
    {
        /// <summary>A side's pucks, and all of them.</summary>
        public const int Each = 4, All = 2 * Each;

        /// <summary>What the sand on the wood takes off the speed (m/s²).</summary>
        public const float Drag = 1.0f;

        private const float Bounce = 0.90f, Still = 0.012f;

        public readonly Puck[] Pucks = new Puck[All];

        /// <summary>How fast the hardest knock of the last step was (m/s): 0 without one.</summary>
        public float Knocked { get; private set; }

        /// <summary>The speed it takes to come to rest so far down the table.</summary>
        public static float SpeedFor(float z) => MathF.Sqrt(2f * Drag * Math.Max(0f, z - ShuffleTable.StartZ));

        public void Clear()
        {
            Array.Clear(Pucks, 0, All);
            Knocked = 0f;
        }

        public void CopyFrom(ShuffleSim other)
        {
            Array.Copy(other.Pucks, Pucks, All);
            Knocked = 0f;
        }

        /// <summary>Push puck i from the near end, toward this far to the right at the far edge.</summary>
        public void Push(int i, float aim, float speed)
        {
            float dz = ShuffleTable.Length - ShuffleTable.StartZ, length = MathF.Sqrt(aim * aim + dz * dz);
            Pucks[i] = new Puck { X = 0f, Z = ShuffleTable.StartZ, SpeedX = speed * aim / length, SpeedZ = speed * dz / length, State = PuckState.OnTable };
        }

        public bool Moving
        {
            get
            {
                for (int i = 0; i < All; i++) if (Pucks[i].State == PuckState.OnTable && (Pucks[i].SpeedX != 0f || Pucks[i].SpeedZ != 0f)) return true;
                return false;
            }
        }

        public void Step(float dt)
        {
            Knocked = 0f;
            for (int i = 0; i < All; i++)
            {
                ref Puck p = ref Pucks[i];
                if (p.State == PuckState.Waiting) continue;
                if (p.State != PuckState.OnTable)
                {
                    p.Gone += dt;
                    // In the gutter it goes on for a bit; over the edge it falls on
                    if (p.State == PuckState.Short) continue;
                    p.SpeedZ *= MathF.Max(0f, 1f - 2.2f * dt);
                    p.Z = p.State == PuckState.Gutter ? Math.Min(ShuffleTable.Length - 0.1f, p.Z + p.SpeedZ * dt) : Math.Min(ShuffleTable.Length + 0.16f, p.Z + p.SpeedZ * dt);
                    continue;
                }

                float speed = MathF.Sqrt(p.SpeedX * p.SpeedX + p.SpeedZ * p.SpeedZ);
                if (speed <= Still)
                {
                    p.SpeedX = p.SpeedZ = 0f;
                    continue;
                }
                // Half of what is lost, for the way: so it comes to rest where SpeedFor says, whatever the step
                float after = Math.Max(0f, speed - Drag * dt), way = 0.5f * (speed + after) * dt / speed;
                p.X += p.SpeedX * way;
                p.Z += p.SpeedZ * way;
                p.SpeedX *= after / speed;
                p.SpeedZ *= after / speed;
                if (MathF.Abs(p.X) > ShuffleTable.Half) Leaves(ref p, PuckState.Gutter);
                else if (p.Z > ShuffleTable.Length) Leaves(ref p, PuckState.Fallen);
                else if (p.Z < ShuffleTable.PuckRadius)
                {
                    p.Z = ShuffleTable.PuckRadius;
                    p.SpeedZ = MathF.Abs(p.SpeedZ) * 0.3f;
                }
            }

            const float touch = 2f * ShuffleTable.PuckRadius;
            for (int i = 0; i < All; i++)
            {
                if (Pucks[i].State != PuckState.OnTable) continue;
                for (int k = i + 1; k < All; k++)
                {
                    if (Pucks[k].State != PuckState.OnTable) continue;
                    float dx = Pucks[k].X - Pucks[i].X, dz = Pucks[k].Z - Pucks[i].Z, apart = dx * dx + dz * dz;
                    if (apart >= touch * touch || apart < 1e-9f) continue;
                    apart = MathF.Sqrt(apart);
                    dx /= apart;
                    dz /= apart;
                    float deep = 0.5f * (touch - apart), meets = (Pucks[i].SpeedX - Pucks[k].SpeedX) * dx + (Pucks[i].SpeedZ - Pucks[k].SpeedZ) * dz;
                    Pucks[i].X -= dx * deep;
                    Pucks[i].Z -= dz * deep;
                    Pucks[k].X += dx * deep;
                    Pucks[k].Z += dz * deep;
                    if (meets <= 0f) continue;
                    float push = 0.5f * (1f + Bounce) * meets;
                    Pucks[i].SpeedX -= push * dx;
                    Pucks[i].SpeedZ -= push * dz;
                    Pucks[k].SpeedX += push * dx;
                    Pucks[k].SpeedZ += push * dz;
                    Knocked = Math.Max(Knocked, meets);
                }
            }
        }

        private static void Leaves(ref Puck p, PuckState to)
        {
            p.State = to;
            p.Gone = 0f;
            p.SpeedX = 0f;
        }

        /// <summary>Everything lies still: whatever has not come past the line is taken off.</summary>
        public void TakeShort()
        {
            for (int i = 0; i < All; i++)
            {
                if (Pucks[i].State != PuckState.OnTable || Pucks[i].Z >= ShuffleTable.ShortZ) continue;
                Pucks[i].State = PuckState.Short;
                Pucks[i].Gone = 0f;
            }
        }

        /// <summary>Whose puck i is: the other side begins, then by turns.</summary>
        public static bool IsMine(int i) => (i & 1) == 1;

        public int PointsOf(int i) => Pucks[i].State == PuckState.OnTable ? ShuffleTable.PointsAt(Pucks[i].Z) : 0;

        /// <summary>What a side has on the table.</summary>
        public int Score(bool mine)
        {
            int sum = 0;
            for (int i = mine ? 1 : 0; i < All; i += 2) sum += PointsOf(i);
            return sum;
        }
    }
}
