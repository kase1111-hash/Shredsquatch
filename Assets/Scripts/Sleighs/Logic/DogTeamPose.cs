using System;
using Shredsquatch.Art;

namespace Shredsquatch.Sleighs
{
    /// <summary>
    /// Every bone of a dog team in one list, ready for one skin: each dog's own (DogPose), set where it stands, and after them the lines,
    /// each a bone from one end to the other whose length is Stretch. Measured as the stance is. No engine, and nothing allocated a frame.
    /// </summary>
    public sealed class DogTeamPose
    {
        public readonly int Dogs, Rows;
        public readonly bool Loose;
        public readonly Vec3[] Position, Axis, Front;

        /// <summary>A line's length: how much its bone is drawn out along its axis. 1 for every bone of a dog.</summary>
        public readonly float[] Stretch;

        private readonly DogPose[] _dogs;

        public DogTeamPose(in DogTeamLook look)
        {
            Dogs = look.Dogs;
            Loose = look.Loose;
            Rows = look.Rows;
            int bones = look.BoneCount;
            Position = new Vec3[bones];
            Axis = new Vec3[bones];
            Front = new Vec3[bones];
            Stretch = new float[bones];
            for (int i = 0; i < bones; i++) Stretch[i] = 1f;
            _dogs = new DogPose[Dogs];
            // Never two that lift the same leg at once
            for (int i = 0; i < Dogs; i++) _dogs[i] = new DogPose((i * 0.382f + 0.11f) % 1f) { Curl = look.Coat(i) == DogCoat.Sandy ? 0.25f : 1f };
        }

        public DogPose Dog(int dog) => _dogs[dog];

        /// <summary>The first bone of a dog; its others follow in DogBone order.</summary>
        public static int DogBoneAt(int dog) => dog * DogTeamRig.DogBones;

        /// <summary>The first line of a row (DogTeamRig's order).</summary>
        public int Line(int row) => Dogs * DogTeamRig.DogBones + row * DogTeamRig.LinesPerRow;

        public void Reset()
        {
            for (int i = 0; i < _dogs.Length; i++) _dogs[i].Reset();
        }

        /// <summary>Put every bone where it is now.</summary>
        public void Solve(DogTeamStance stance)
        {
            for (int i = 0; i < Dogs; i++)
            {
                DogPose pose = _dogs[i];
                int first = DogBoneAt(i);
                for (int b = 0; b < DogTeamRig.DogBones; b++)
                {
                    Position[first + b] = stance.Dog[i].Point(pose.Position[b]);
                    Axis[first + b] = stance.Dog[i].Turn(pose.Axis[b]);
                    Front[first + b] = stance.Dog[i].Turn(pose.Front[b]);
                }
            }
            if (Loose) return;

            Vec3 from = stance.Sled.Point(DogTeamRig.Hitch);
            for (int row = 0; row < Rows; row++)
            {
                int line = Line(row), left = 2 * row, right = Math.Min(left + 1, Dogs - 1);
                bool leads = row == Rows - 1;
                Vec3 rear = stance.Row[row].Point(DogTeamRig.RearRing), neck = stance.Row[row].Point(DogTeamRig.NeckRing);
                Vec3 collarLeft = On(left, DogBone.Neck, DogTeamRig.CollarRing), collarRight = On(right, DogBone.Neck, DogTeamRig.CollarRing);
                Tie(line + DogTeamRig.LineToRow, from, rear);
                Tie(line + DogTeamRig.TugLeft, On(left, DogBone.Hips, DogTeamRig.TugRing), rear);
                Tie(line + DogTeamRig.TugLeft + 1, On(right, DogBone.Hips, DogTeamRig.TugRing), rear);
                // The two that lead have no line between them, only one from collar to collar
                Tie(line + DogTeamRig.LineOn, leads ? collarLeft : rear, leads ? collarRight : neck);
                Tie(line + DogTeamRig.NeckLeft, collarLeft, neck);
                Tie(line + DogTeamRig.NeckLeft + 1, collarRight, neck);
                from = neck;
            }
        }

        // A place on one bone of a dog, given in that bone's own space
        private Vec3 On(int dog, DogBone bone, Vec3 own)
        {
            int i = DogBoneAt(dog) + (int)bone;
            return Position[i] + Vec3.Cross(Axis[i], Front[i]) * own.X + Axis[i] * own.Y + Front[i] * own.Z;
        }

        private void Tie(int bone, Vec3 from, Vec3 to)
        {
            Vec3 way = to - from;
            float length = MathF.Max(0.01f, way.Length);
            Vec3 axis = way.Length > 1e-4f ? way * (1f / way.Length) : new Vec3(0f, 0f, 1f);
            Vec3 side = Vec3.Cross(axis, Vec3.Up);
            side = side.Length > 1e-3f ? side.Normalized() : new Vec3(1f, 0f, 0f);
            Position[bone] = from;
            Axis[bone] = axis;
            Front[bone] = Vec3.Cross(side, axis);
            Stretch[bone] = length;
        }
    }
}
