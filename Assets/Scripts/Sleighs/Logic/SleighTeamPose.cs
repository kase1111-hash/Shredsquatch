using System;
using Shredsquatch.Art;
using Shredsquatch.Wildlife;

namespace Shredsquatch.Sleighs
{
    /// <summary>
    /// Every bone of a sleigh's team in one list, ready for one skin: each reindeer's own (CritterPose, set where it
    /// stands), and after them the pole, the bars, the reins and the traces, each a bone from one end of the line to
    /// the other whose length is Stretch. All in the space the frames given are in. No engine, and nothing allocated a frame.
    /// </summary>
    public sealed class SleighTeamPose
    {
        public readonly int Pairs;
        public readonly Vec3[] Position, Axis, Front;

        /// <summary>A line's length: how much its bone is drawn out along its axis. 1 for every bone of an animal.</summary>
        public readonly float[] Stretch;

        private readonly CritterPose[] _deer;

        public SleighTeamPose(int pairs)
        {
            Pairs = pairs;
            int bones = SleighRig.BoneCount(pairs);
            Position = new Vec3[bones];
            Axis = new Vec3[bones];
            Front = new Vec3[bones];
            Stretch = new float[bones];
            for (int i = 0; i < bones; i++) Stretch[i] = 1f;

            _deer = new CritterPose[pairs * SleighRig.DeerPerPair];
            for (int i = 0; i < _deer.Length; i++) _deer[i] = new CritterPose(CritterKind.Reindeer);
            Reset();
        }

        public int Deer => _deer.Length;

        public CritterPose Pose(int deer) => _deer[deer];

        /// <summary>The first bone of a reindeer; its others follow in CritterBone order.</summary>
        public static int DeerBone(int deer) => deer * CritterRig.BoneCount;

        /// <summary>A pair's first line: the pole, the bar, the reins (left, right), the traces (left, right).</summary>
        public int Link(int pair) => _deer.Length * CritterRig.BoneCount + pair * SleighRig.LinksPerPair;

        /// <summary>Out of step with each other from the start: four that lift the same leg at once are a toy with one motor.</summary>
        public void Reset()
        {
            for (int i = 0; i < _deer.Length; i++)
            {
                _deer[i] = new CritterPose(CritterKind.Reindeer);
                for (int n = 0; n < 6 + i * 5; n++) _deer[i].Step(0.05f, new CritterMotion { Speed = 5f });
            }
        }

        /// <summary>How they go: speed (m/s) and turning (radians a second); look: where they turn their heads, and how much on guard they are.</summary>
        public void Step(float dt, float speed, float turnRate, float lookYaw, float alert)
        {
            for (int i = 0; i < _deer.Length; i++)
            {
                _deer[i].Step(dt, new CritterMotion { Speed = speed, TurnRate = turnRate, LookYaw = lookYaw * (i % 2 == 0 ? 1f : 0.8f), Alert = alert });
            }
        }

        /// <summary>Put every bone where it is now. deer: where each stands; pairs: the middle of each pair.</summary>
        public void Solve(in SleighFrame sleigh, SleighFrame[] deer, SleighFrame[] pairs)
        {
            for (int i = 0; i < _deer.Length; i++)
            {
                CritterPose pose = _deer[i];
                int first = DeerBone(i);
                for (int b = 0; b < CritterRig.BoneCount; b++)
                {
                    Position[first + b] = deer[i].Point(pose.Position[b]);
                    Axis[first + b] = deer[i].Turn(pose.Axis[b]);
                    Front[first + b] = deer[i].Turn(pose.Front[b]);
                }
            }

            for (int p = 0; p < Pairs; p++)
            {
                int link = Link(p);
                Vec3 bar = pairs[p].Point(SleighRig.BarMiddle);
                Line(link, p == 0 ? sleigh.Point(SleighRig.PoleFoot) : pairs[p - 1].Point(SleighRig.BarMiddle), bar);
                Line(link + 1, deer[2 * p].Point(SleighRig.Collar(-1f)), deer[2 * p + 1].Point(SleighRig.Collar(1f)));
                for (int s = 0; s < 2; s++)
                {
                    float side = s == 0 ? -1f : 1f;
                    int me = 2 * p + s;
                    Line(link + 2 + s, p == 0 ? sleigh.Point(SleighRig.Hands(side)) : Bit(me - 2, side), Bit(me, side));
                    Line(link + 4 + s, p == 0 ? sleigh.Point(SleighRig.TraceFoot(side)) : deer[me - 2].Point(SleighRig.Trace(side)), deer[me].Point(SleighRig.Trace(side)));
                }
            }
        }

        private Vec3 Bit(int deer, float side)
        {
            int head = DeerBone(deer) + (int)CritterBone.Head;
            Vec3 own = SleighRig.Bridle(side), up = Axis[head], front = Front[head];
            return Position[head] + Vec3.Cross(up, front) * own.X + up * own.Y + front * own.Z;
        }

        private void Line(int bone, Vec3 from, Vec3 to)
        {
            Vec3 way = to - from;
            float length = MathF.Max(0.01f, way.Length);
            Vec3 axis = way * (1f / length);
            Vec3 side = Vec3.Cross(axis, Vec3.Up);
            side = side.Length > 1e-3f ? side.Normalized() : new Vec3(1f, 0f, 0f);
            Position[bone] = from;
            Axis[bone] = axis;
            Front[bone] = Vec3.Cross(side, axis);
            Stretch[bone] = length;
        }
    }
}
