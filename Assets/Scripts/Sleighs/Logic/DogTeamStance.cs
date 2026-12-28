using System;
using Shredsquatch.Art;

namespace Shredsquatch.Sleighs
{
    /// <summary>
    /// The way a dogsled and its team go, and the snow under it, in the scene's own space (metres). Anything that can say this can be
    /// followed by a team: a line down the course (DogLineTrail), a sled somebody steers (DogBendTrail), or a made-up one in a test.
    /// </summary>
    public interface IDogTrail
    {
        /// <summary>The place so far ahead of the sled's middle, along the way (behind it when below 0), and the way it goes there: radians about up from +z.</summary>
        void Place(float ahead, out float x, out float z, out float heading);

        /// <summary>How high the snow is at a place; false while it is not built.</summary>
        bool Snow(float x, float z, out float height);
    }

    /// <summary>
    /// Where a sled and each of its dogs stand on a trail: the sled on its runners, every dog square to the way at its own place with its
    /// feet on the snow. All of it is measured from the sled's place on the snow (X, Y, Z), so that nothing loses its sharpness far down
    /// the mountain. No engine, and nothing allocated a frame.
    /// </summary>
    public sealed class DogTeamStance
    {
        public readonly int Dogs, Rows;

        private readonly bool _loose;

        /// <summary>In the scene: the snow under the middle of the sled.</summary>
        public float X { get; private set; }
        public float Y { get; private set; }
        public float Z { get; private set; }

        /// <summary>The sled, measured from there.</summary>
        public SleighFrame Sled;

        /// <summary>Each dog, and the middle of each row.</summary>
        public readonly SleighFrame[] Dog, Row;

        /// <summary>loose: dogs with no sled behind them, the first of them at the trail's own place.</summary>
        public DogTeamStance(int dogs, bool loose = false)
        {
            Dogs = dogs;
            _loose = loose;
            Rows = DogTeamRig.Rows(dogs);
            Dog = new SleighFrame[dogs];
            Row = new SleighFrame[Rows];
        }

        /// <summary>Everything where the trail has it now. False, and nothing to go by, while the snow under any of it is missing.</summary>
        public bool Stand(IDogTrail trail)
        {
            trail.Place(0f, out float x, out float z, out float heading);
            if (!trail.Snow(x, z, out float y)) return false;
            X = x;
            Y = y;
            Z = z;
            if (!Foot(trail, x, z, heading, 0f, DogTeamRig.Reach, out Sled)) return false;

            for (int row = 0; row < Rows; row++)
            {
                trail.Place(_loose ? row * DogTeamRig.PairPitch : DogTeamRig.RowAt(row), out x, out z, out heading);
                int left = 2 * row, right = left + 1;
                if (!Foot(trail, x, z, heading, DogTeamRig.SideOf(left, Dogs), DogTeamRig.DogReach, out Dog[left])) return false;
                if (right >= Dogs)
                {
                    Row[row] = Dog[left];
                    continue;
                }
                if (!Foot(trail, x, z, heading, DogTeamRig.SideOf(right, Dogs), DogTeamRig.DogReach, out Dog[right])) return false;
                Row[row] = Between(Dog[left], Dog[right]);
            }
            return true;
        }

        private bool Foot(IDogTrail trail, float x, float z, float heading, float aside, float reach, out SleighFrame frame)
        {
            float sin = MathF.Sin(heading), cos = MathF.Cos(heading);
            x += cos * aside;
            z -= sin * aside;
            float bx = x - sin * reach, bz = z - cos * reach, fx = x + sin * reach, fz = z + cos * reach;
            frame = default;
            if (!trail.Snow(bx, bz, out float back) || !trail.Snow(fx, fz, out float front)) return false;
            frame = SleighFrame.Along(new Vec3(bx - X, back - Y, bz - Z), new Vec3(fx - X, front - Y, fz - Z), 0.5f);
            return true;
        }

        private static SleighFrame Between(in SleighFrame a, in SleighFrame b)
        {
            Vec3 at = (a.At + b.At) * 0.5f, half = (a.Forward + b.Forward) * 0.25f;
            return SleighFrame.Along(at - half, at + half, 0.5f);
        }
    }
}
