using System;
using Shredsquatch.Art;

namespace Shredsquatch.Player
{
    /// <summary>
    /// Where the board has ridden for the last second or so, for the board trails to be drawn along.
    /// The newest place is always the board itself; behind it one is kept every so many metres, further
    /// apart the faster it goes, so a fixed number reaches back far enough at any speed. A jump
    /// breaks the line. Plain arithmetic: nothing is allocated once it is made.
    /// </summary>
    public sealed class TrailPath
    {
        /// <summary>Places kept, the board's own among them.</summary>
        public const int Capacity = 64;

        /// <summary>Metres between two places at a walking pace.</summary>
        public const float MinSpacing = 0.45f;

        // Left between two lines on the trail's own measure, so nothing that runs along it runs on over a jump
        private const float BreakGap = 3f;

        private readonly TrailSample[] _ring = new TrailSample[Capacity];
        private int _newest = -1;
        private bool _laying;           // the newest place is the board's, and moves with it
        private float _distance;

        /// <summary>Places kept now.</summary>
        public int Count { get; private set; }

        /// <summary>The board is on the snow and the newest place goes with it.</summary>
        public bool Laying => _laying;

        /// <summary>The trail's length where it ends now, on the same measure as TrailSample.Distance.</summary>
        public float Distance => _distance;

        /// <summary>The i-th place back: 0 the newest.</summary>
        public ref readonly TrailSample At(int i) => ref _ring[(_newest - i + Capacity) % Capacity];

        /// <summary>The i-th place back's own number, 0 to Capacity - 1: it keeps it as long as it is kept.</summary>
        public int Slot(int i) => (_newest - i + Capacity) % Capacity;

        /// <summary>Metres between places for a board at speed (m/s) whose trail lasts seconds.</summary>
        public static float Spacing(float speed, float seconds)
        {
            return MathF.Max(MinSpacing, MathF.Abs(speed) * seconds / (Capacity - 8));
        }

        /// <summary>Everything gets dt older.</summary>
        public void Step(float dt)
        {
            if (!(dt > 0f)) return;
            for (int i = 0; i < Count; i++) _ring[(_newest - i + Capacity) % Capacity].Age += dt;
        }

        /// <summary>The board is here now, on the snow. Starts a line when none is being laid.</summary>
        public void Lay(Vec3 at, Vec3 side, float spacing)
        {
            if (!_laying)
            {
                if (Count > 0) _distance += BreakGap;
                Push(at, side, true);
                Push(at, side, false);
                _laying = true;
                return;
            }

            ref TrailSample head = ref _ring[_newest];
            Vec3 last = At(1).At;
            float gone = (at - last).Length;
            head.At = at;
            head.Side = side;
            head.Age = 0f;
            head.Distance = At(1).Distance + gone;
            _distance = head.Distance;

            // Far enough: this place stays, and a new one goes on with the board
            if (gone >= spacing) Push(at, side, false);
        }

        /// <summary>The board has left the snow: the line ends where it was.</summary>
        public void Break()
        {
            _laying = false;
        }

        public void Clear()
        {
            Count = 0;
            _newest = -1;
            _laying = false;
            _distance = 0f;
        }

        /// <summary>The world has moved, and every place in it.</summary>
        public void Shift(float dx, float dy, float dz)
        {
            var delta = new Vec3(dx, dy, dz);
            for (int i = 0; i < _ring.Length; i++) _ring[i].At += delta;
        }

        /// <summary>
        /// The place so many metres back from the trail's end, between the two it lies between. False
        /// past the start of the line that end belongs to.
        /// </summary>
        public bool TryAt(float back, out TrailSample sample) => TryAt(back, false, out sample, out _);

        /// <summary>
        /// The same over every line still kept: false only past the oldest place. between: it lies
        /// between two lines, where the board was in the air.
        /// </summary>
        public bool TryAt(float back, out TrailSample sample, out bool between) => TryAt(back, true, out sample, out between);

        private bool TryAt(float back, bool overJumps, out TrailSample sample, out bool between)
        {
            sample = default;
            between = false;
            if (Count == 0) return false;

            float wanted = _distance - MathF.Max(0f, back);
            for (int i = 0; i < Count; i++)
            {
                ref readonly TrailSample here = ref At(i);
                if (here.Distance <= wanted || i == Count - 1 || (here.Starts && !overJumps))
                {
                    sample = here;
                    return here.Distance <= wanted + 1e-3f;
                }

                ref readonly TrailSample older = ref At(i + 1);
                if (older.Distance > wanted) continue;
                float span = here.Distance - older.Distance;
                float t = span > 1e-5f ? (here.Distance - wanted) / span : 0f;
                sample.At = Vec3.Lerp(here.At, older.At, t);
                sample.Side = Vec3.Lerp(here.Side, older.Side, t).Normalized();
                sample.Age = here.Age + (older.Age - here.Age) * t;
                sample.Distance = wanted;
                between = here.Starts;
                return true;
            }
            return false;
        }

        private void Push(Vec3 at, Vec3 side, bool starts)
        {
            _newest = (_newest + 1) % Capacity;
            if (Count < Capacity) Count++;
            _ring[_newest] = new TrailSample { At = at, Side = side, Age = 0f, Distance = _distance, Starts = starts };
        }
    }
}
