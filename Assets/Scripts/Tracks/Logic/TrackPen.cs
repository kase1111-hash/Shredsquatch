using System;

namespace Shredsquatch.Tracks
{
    /// <summary>What a stroke's pen asks for after a move (see TrackPen.Move).</summary>
    public enum PenStep : byte
    {
        /// <summary>Nothing to lay.</summary>
        None,

        /// <summary>A new line starts at this point: remember its cross-section, lay nothing yet.</summary>
        Started,

        /// <summary>Lay a segment to each of the pen's Count sections in turn.</summary>
        Laid,

        /// <summary>The line ends (after a segment to the closing section when Count is 1).</summary>
        Broke,

        /// <summary>
        /// Too far in one step (a teleport): the line ends as for Broke, and a new one starts at
        /// this point. Nothing is laid across the gap.
        /// </summary>
        Restarted
    }

    /// <summary>
    /// When a stroke lays its next cross-section. The owner reports where it is every frame;
    /// the pen lays a section every MaxSpacing metres of travel on a straight, and earlier (from
    /// MinSpacing) where the line bends or the ground under it folds, so a chord never strays
    /// far from the curve or the snow. Losing contact ends the line at the last point that was
    /// on the snow; a step longer than MaxJump is a teleport and lays nothing across it.
    /// Positions are flat (x, z) metres, headings radians about +Y from +Z. Allocates nothing.
    /// </summary>
    public struct TrackPen
    {
        /// <summary>Metres between sections at most bends.</summary>
        public const float MinSpacing = 0.6f;

        /// <summary>Metres between sections on a straight: under the board's 1.5 m, so the newest section is always beneath it.</summary>
        public const float MaxSpacing = 1.4f;

        /// <summary>A bend this sharp since the last section lays one early.</summary>
        public const float TurnDegrees = 4f;

        /// <summary>The ground's normal turning this much since the last section lays one early (convex creases).</summary>
        public const float CreaseDegrees = 3f;

        /// <summary>A step this long in one move is a teleport, never a ride (50 m/s for a third of a second is 16.7 m).</summary>
        public const float MaxJump = 15f;

        /// <summary>A line that loses contact this far past its last section is closed at the last point on the snow.</summary>
        public const float CloseGap = 0.25f;

        private const float DegreesPerRadian = 57.29578f;

        private readonly float _min;
        private readonly float _max;

        private bool _down;
        private float _x, _z, _heading;   // where the owner was at the last move in contact
        private float _sectionHeading;    // the heading at the last section laid (or where the line started)
        private float _since;             // metres travelled since the last section
        private float _distance;          // metres travelled since the line started

        // The sections the last call asks for: along the step from (_fromX, _fromZ) to (_toX, _toZ)
        private int _count;
        private int _spaced;
        private float _fromX, _fromZ, _fromHeading, _fromDistance;
        private float _toX, _toZ, _toHeading;
        private float _length;
        private float _first;

        /// <summary>A pen with its own spacing (an NPC's skis lay sections further apart than the rider's board).</summary>
        public TrackPen(float minSpacing, float maxSpacing)
        {
            this = default;
            _min = minSpacing;
            _max = maxSpacing;
        }

        /// <summary>Metres between sections at bends (MinSpacing unless set).</summary>
        public float Min => _min > 0f ? _min : MinSpacing;

        /// <summary>Metres between sections on a straight (MaxSpacing unless set).</summary>
        public float Max => _max > Min ? _max : Math.Max(MaxSpacing, Min);

        /// <summary>True while a line is being drawn.</summary>
        public bool IsDown => _down;

        /// <summary>Sections the last Move or Lift asks for (see Section).</summary>
        public int Count => _count;

        /// <summary>Metres travelled along the current line (0 when it has just started).</summary>
        public float Distance => _distance;

        /// <summary>
        /// The owner's position this frame, the way it is heading, whether it is on the snow, and
        /// how far (degrees) the ground's normal has turned since the last section.
        /// </summary>
        public PenStep Move(float x, float z, float heading, bool contact, float normalTurnDeg)
        {
            _count = 0;
            _spaced = 0;

            if (!contact)
            {
                if (!_down) return PenStep.None;
                Close();
                _down = false;
                return PenStep.Broke;
            }

            if (!_down)
            {
                Begin(x, z, heading);
                return PenStep.Started;
            }

            float dx = x - _x;
            float dz = z - _z;
            float step = MathF.Sqrt(dx * dx + dz * dz);
            if (step > MaxJump)
            {
                Close();
                Begin(x, z, heading);
                return PenStep.Restarted;
            }

            float min = Min;
            float max = Max;

            _fromX = _x;
            _fromZ = _z;
            _fromHeading = _heading;
            _fromDistance = _distance;
            _toX = x;
            _toZ = z;
            _toHeading = heading;
            _length = step;

            // Sections every max metres of travel along this step
            float first = Math.Max(0f, max - _since);
            int spaced = 0;
            if (step > 0f && step >= first) spaced = 1 + (int)((step - first) / max);
            float lastAt = spaced > 0 ? first + (spaced - 1) * max : 0f;
            float since = spaced > 0 ? step - lastAt : _since + step;
            float sectionHeading = spaced > 0 ? Interpolate(_heading, heading, lastAt / step) : _sectionHeading;

            // A bend or a fold in the ground lays one at this point already
            bool early = false;
            if (since >= min)
            {
                float turned = MathF.Abs(Turn(sectionHeading, heading)) * DegreesPerRadian;
                early = turned >= TurnDegrees || normalTurnDeg >= CreaseDegrees;
            }

            _spaced = spaced;
            _first = first;
            _count = spaced + (early ? 1 : 0);
            _since = early ? 0f : since;
            _sectionHeading = early ? heading : sectionHeading;

            _x = x;
            _z = z;
            _heading = heading;
            _distance += step;
            return _count > 0 ? PenStep.Laid : PenStep.None;
        }

        /// <summary>End the line now (a teleport, a takeoff, hiding): closed at the last point on the snow.</summary>
        public PenStep Lift()
        {
            _count = 0;
            _spaced = 0;
            if (!_down) return PenStep.None;

            Close();
            _down = false;
            return PenStep.Broke;
        }

        /// <summary>Forget the line without closing it (everything was cleared).</summary>
        public void Reset()
        {
            _down = false;
            _count = 0;
            _spaced = 0;
            _since = 0f;
            _distance = 0f;
        }

        /// <summary>
        /// The world the positions are in has moved by (dx, dz): everything the pen remembers of the
        /// line moves with it, so the next Move goes on from the same place in the snow.
        /// </summary>
        public void Shift(float dx, float dz)
        {
            _x += dx;
            _z += dz;
            _fromX += dx;
            _fromZ += dz;
            _toX += dx;
            _toZ += dz;
        }

        /// <summary>
        /// The index-th section the last call asks for: where it goes, the heading there and how
        /// far along the line it is (metres from the line's start).
        /// </summary>
        public void Section(int index, out float x, out float z, out float heading, out float distance)
        {
            float along = index < _spaced ? _first + index * Max : _length;
            if (along > _length) along = _length;
            float t = _length > 0f ? along / _length : 0f;

            x = _fromX + (_toX - _fromX) * t;
            z = _fromZ + (_toZ - _fromZ) * t;
            heading = Interpolate(_fromHeading, _toHeading, t);
            distance = _fromDistance + along;
        }

        private void Begin(float x, float z, float heading)
        {
            _down = true;
            _x = x;
            _z = z;
            _heading = heading;
            _sectionHeading = heading;
            _since = 0f;
            _distance = 0f;
        }

        // A line that went on past its last section ends with one at the last point on the snow
        private void Close()
        {
            if (!_down || _since < CloseGap) return;

            _fromX = _toX = _x;
            _fromZ = _toZ = _z;
            _fromHeading = _toHeading = _heading;
            _fromDistance = _distance;
            _length = 0f;
            _first = 0f;
            _spaced = 1;
            _count = 1;
            _since = 0f;
        }

        /// <summary>The signed turn from heading a to heading b, radians in (-pi, pi].</summary>
        public static float Turn(float a, float b)
        {
            const float twoPi = 2f * MathF.PI;
            float d = (b - a) % twoPi;
            if (d > MathF.PI) d -= twoPi;
            else if (d <= -MathF.PI) d += twoPi;
            return d;
        }

        private static float Interpolate(float a, float b, float t)
        {
            return a + Turn(a, b) * t;
        }
    }
}
