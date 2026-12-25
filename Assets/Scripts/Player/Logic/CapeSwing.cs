using System;
using Shredsquatch.Art;

namespace Shredsquatch.Player
{
    /// <summary>
    /// Something a cape must hang behind, as the plane the chain moves in cuts it: a round thing of this
    /// radius at this height and depth, in the torso's own space (+Z ahead of the chest).
    /// </summary>
    public readonly struct CapeStop
    {
        public readonly float Y, Z, Radius;

        public CapeStop(float y, float z, float radius)
        {
            Y = y;
            Z = z;
            Radius = radius;
        }
    }

    /// <summary>
    /// How a cape hangs and blows: a chain of panels from the shoulders, each with an angle back from the
    /// body and one to the side, in degrees and in the torso's own directions. The wind and the cloth's
    /// weight say where each would hang, a spring takes it there, and what is in the way keeps it out:
    /// the body, the legs and the snow are never cut, whatever the wind does.
    /// </summary>
    /// <remarks>
    /// The side swing happens in the cloth's own plane, and that plane then leans back as a whole. So the
    /// plane always holds the shoulders' line, and whether it cuts a leg can be told, exactly, by looking
    /// at the rider from the side. The springs are worked out exactly too, like the hats' (HatSpring).
    /// </remarks>
    public sealed class CapeSwing
    {
        public const int Panels = CapeArt.Joints;

        /// <summary>The furthest a panel goes back from straight down the spine, and to either side.</summary>
        public const float MostBack = 150f, MostAside = 55f;

        /// <summary>How far off a body the chain stays: it is the cloth's inside, the folds are behind it.</summary>
        public const float Clearance = 0.012f;

        /// <summary>At this many metres a second the air pushes the cloth as hard as its weight pulls it.</summary>
        public const float WindSpeed = 15f;

        // The hem is lighter on the air than the shoulders, and slower to follow
        private static readonly float[] Sail = { 0.55f, 0.85f, 1.1f, 1.25f };
        private static readonly float[] Hertz = { 1.8f, 1.55f, 1.35f, 1.2f };

        private const float Damping = 0.5f;             // of critical
        private const float MostBend = 50f;             // between one panel and the next, degrees
        private const float Coupling = 0.55f;           // how much of the shoulders' changes of speed it feels
        private const float KnockReach = 0.45f;         // metres: the lever a knock swings it by
        private const float MostSpin = 540f;            // degrees a second

        private const float WaveMost = 9f;              // degrees at the hem at full speed
        private const float WaveRate = 9f, WaveRateFast = 20f;  // radians a second, in still air and at full speed
        private const float WaveLag = 1.15f;            // radians from one panel to the next: the wave runs down it
        private const float FullSpeed = 30f;            // metres a second

        private static readonly CapeStop[] Spine =
        {
            new CapeStop(0.38f, 0.004f, 0.13f), new CapeStop(0.27f, 0f, 0.128f), new CapeStop(0.16f, 0f, 0.13f),
            new CapeStop(0.05f, -0.004f, 0.138f), new CapeStop(-0.06f, -0.006f, 0.142f), new CapeStop(-0.17f, -0.05f, 0.11f),
            new CapeStop(-0.28f, -0.12f, 0.05f)
        };

        private const float Degrees = 180f / MathF.PI;
        private const float Beyond = 100f;              // a stop further round than this is not in front of the cloth

        private readonly float[] _back = new float[Panels], _aside = new float[Panels];
        private readonly float[] _backSpin = new float[Panels], _asideSpin = new float[Panels];
        private readonly float[] _shownBack = new float[Panels], _shownAside = new float[Panels];
        private readonly CapeStop[] _stops = new CapeStop[40];
        private int _stopCount;
        private Vec3 _snowUp;
        private float _snowHeight;
        private bool _onSnow;
        private float _wave;
        private bool _hung;

        /// <summary>Degrees back from straight down the spine, one a panel from the shoulders.</summary>
        public float Back(int panel) => _shownBack[panel];

        /// <summary>Degrees towards the rider's right.</summary>
        public float Aside(int panel) => _shownAside[panel];

        /// <summary>Forget what was in the way: once a frame, before the new ones.</summary>
        public void ClearStops()
        {
            _stopCount = 0;
            _onSnow = false;
        }

        /// <summary>His own back, from the shoulders down to the ends of a coat's tails.</summary>
        public void AddBack()
        {
            foreach (CapeStop stop in Spine) AddStop(stop);
        }

        public void AddStop(CapeStop stop)
        {
            if (_stopCount < _stops.Length) _stops[_stopCount++] = stop;
        }

        /// <summary>A limb from a to b as stops: as many round things as cover it.</summary>
        public void AddLimb(Vec3 a, Vec3 b, float radius)
        {
            const int Along = 4;
            for (int i = 0; i <= Along; i++)
            {
                Vec3 p = a + (b - a) * ((float)i / Along);
                AddStop(new CapeStop(p.Y, p.Z, radius));
            }
        }

        /// <summary>The snow: which way is up, in the torso's directions, and how high the torso's origin is above it.</summary>
        public void SetSnow(Vec3 up, float height)
        {
            _snowUp = up;
            _snowHeight = height;
            _onSnow = true;
        }

        /// <summary>
        /// One frame. All in the torso's directions: down is the world's, air the wind past the shoulders in
        /// metres a second, knock what the shoulders' own velocity has just changed by. No time moves nothing.
        /// </summary>
        public void Step(Vec3 down, Vec3 air, Vec3 knock, float dt)
        {
            if (!(dt > 0f)) return;

            float fast = MathF.Min(1f, air.Length / FullSpeed);
            _wave = (_wave + dt * (WaveRate + (WaveRateFast - WaveRate) * fast)) % (MathF.PI * 200f);
            Vec3 joint = CapeArt.Joint(0);
            for (int i = 0; i < Panels; i++)
            {
                Hang(down, air, Sail[i], out float toBack, out float toAside);
                if (_hung)
                {
                    _backSpin[i] = Math.Clamp(_backSpin[i] + knock.Z * Coupling / KnockReach * Degrees, -MostSpin, MostSpin);
                    _asideSpin[i] = Math.Clamp(_asideSpin[i] - knock.X * Coupling / KnockReach * Degrees, -MostSpin, MostSpin);
                    Swing(ref _back[i], ref _backSpin[i], toBack, Hertz[i], dt);
                    Swing(ref _aside[i], ref _asideSpin[i], toAside, Hertz[i], dt);
                }
                else
                {
                    _back[i] = toBack;
                    _aside[i] = toAside;
                }

                // Nothing folds sharply, and nothing goes through anything
                if (i > 0)
                {
                    Keep(ref _back[i], ref _backSpin[i], _shownBack[i - 1] - MostBend, _shownBack[i - 1] + MostBend);
                    Keep(ref _aside[i], ref _asideSpin[i], _shownAside[i - 1] - MostBend * 0.5f, _shownAside[i - 1] + MostBend * 0.5f);
                }
                Keep(ref _aside[i], ref _asideSpin[i], -MostAside, MostAside);
                float least = LeastBack(joint);
                Keep(ref _back[i], ref _backSpin[i], least, MathF.Max(least, MostBack));

                float ripple = WaveMost * fast * (i + 1f) / Panels;
                _shownAside[i] = _aside[i] + MathF.Sin(_wave * 0.63f - i * WaveLag) * ripple * 0.35f;
                _shownBack[i] = OverSnow(joint, MathF.Max(least, _back[i] + MathF.Sin(_wave - i * WaveLag) * ripple), least);
                joint += CapeArt.Turned(new Vec3(0f, -CapeArt.PanelLength, 0f), _shownBack[i], _shownAside[i]);
            }
            _hung = true;
        }

        /// <summary>Hanging at rest, with nothing remembered: the next step puts it where it would hang.</summary>
        public void Reset()
        {
            Array.Clear(_back, 0, Panels);
            Array.Clear(_aside, 0, Panels);
            Array.Clear(_backSpin, 0, Panels);
            Array.Clear(_asideSpin, 0, Panels);
            Array.Clear(_shownBack, 0, Panels);
            Array.Clear(_shownAside, 0, Panels);
            _wave = 0f;
            _hung = false;
        }

        /// <summary>Where a panel would hang with nothing in its way, in the wind.</summary>
        public static void Hang(Vec3 down, Vec3 air, float sail, out float back, out float aside)
        {
            float speed = air.Length;
            float push = MathF.Pow(speed / WindSpeed, 1.5f) * sail;
            Vec3 pull = speed > 1e-4f ? down + air * (push / speed) : down;
            float far = pull.Length;
            if (far < 1e-4f)
            {
                back = aside = 0f;
                return;
            }

            aside = Math.Clamp(MathF.Asin(Math.Clamp(pull.X / far, -1f, 1f)) * Degrees, -MostAside, MostAside);
            float y = -pull.Y, z = -pull.Z, plane = MathF.Sqrt(y * y + z * z);

            // Blown dead sideways, or pulled right along the shoulders' line, there is no telling back from
            // front: it hangs down the back then
            back = plane < 0.05f * far ? 0f : MathF.Atan2(z, y) * Degrees;

            // Pulled up in front of him it goes over his head from behind, and pulled at his chest it lies on
            // his back
            if (back < -Beyond) back = MostBack;
            back = Math.Clamp(back, -60f, MostBack);
        }

        // The furthest forward a panel hung from here can lie without touching anything in front of it
        private float LeastBack(Vec3 joint)
        {
            const float Length = CapeArt.PanelLength;
            float least = -60f;
            for (int i = 0; i < _stopCount; i++)
            {
                CapeStop stop = _stops[i];
                float down = joint.Y - stop.Y, behind = joint.Z - stop.Z, r = stop.Radius + Clearance;
                float far = MathF.Sqrt(down * down + behind * behind);
                if (far - r >= Length) continue;

                float at = MathF.Atan2(behind, down) * Degrees;
                if (at > Beyond || at < -170f) continue;            // above the joint, or behind the cloth

                float turn;
                if (far <= r)
                {
                    turn = 90f;                                     // as deep as this it can only leave straight away
                }
                else if (far * far - r * r <= Length * Length)
                {
                    turn = MathF.Asin(r / far) * Degrees;           // lies against it
                }
                else
                {
                    turn = MathF.Acos(Math.Clamp((Length * Length + far * far - r * r) / (2f * Length * far), -1f, 1f)) * Degrees;    // the end rests on it
                }
                least = MathF.Max(least, at + turn);
            }
            return MathF.Min(least, MostBack);
        }

        // Out of the snow by the shorter way that is open, which is nearly always backwards
        private float OverSnow(Vec3 joint, float back, float least)
        {
            if (!_onSnow) return back;

            float across = MathF.Sqrt(_snowUp.Y * _snowUp.Y + _snowUp.Z * _snowUp.Z);
            if (across < 0.1f) return back;             // lying on his side: the snow is no line from here

            float height = _snowHeight + Vec3.Dot(_snowUp, joint) - Clearance, reach = CapeArt.PanelLength * across;
            if (height >= reach) return back;

            float straight = MathF.Atan2(_snowUp.Z, _snowUp.Y) * Degrees;               // back this far a panel points right at the snow
            float open = MathF.Acos(Math.Clamp(height / reach, -1f, 1f)) * Degrees;
            float low = straight - open, high = straight + open;
            if (back <= low || back >= high) return back;
            if (low >= least && back - low < high - back) return low;
            return MathF.Min(high, MostBack);
        }

        private static void Keep(ref float angle, ref float spin, float least, float most)
        {
            if (angle < least)
            {
                angle = least;
                spin = MathF.Max(spin, 0f);
            }
            else if (angle > most)
            {
                angle = most;
                spin = MathF.Min(spin, 0f);
            }
        }

        // The damped swing's own solution, dt later
        private static void Swing(ref float angle, ref float spin, float target, float hertz, float dt)
        {
            float frequency = hertz * 2f * MathF.PI, decay = Damping * frequency, turn = frequency * MathF.Sqrt(1f - Damping * Damping);
            float left = MathF.Exp(-decay * dt), cos = MathF.Cos(turn * dt), sin = MathF.Sin(turn * dt) / turn, off = angle - target;
            angle = target + (off * (cos + decay * sin) + spin * sin) * left;
            spin = (spin * (cos - decay * sin) - off * (frequency * frequency * sin)) * left;
        }
    }
}
