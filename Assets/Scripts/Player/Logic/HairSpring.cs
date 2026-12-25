using System;
using System.Collections.Generic;
using Shredsquatch.Art;

namespace Shredsquatch.Player
{
    /// <summary>Where a head or a body is in the world, and which way it is turned: its own axes, one long.</summary>
    public readonly struct HairFrame
    {
        public readonly Vec3 Origin, Right, Up, Forward;

        public HairFrame(Vec3 origin, Vec3 right, Vec3 up, Vec3 forward)
        {
            Origin = origin;
            Right = right;
            Up = up;
            Forward = forward;
        }

        public Vec3 Way(Vec3 own) => Right * own.X + Up * own.Y + Forward * own.Z;
        public Vec3 Place(Vec3 own) => Origin + Way(own);
        public Vec3 OwnWay(Vec3 world) => new Vec3(Vec3.Dot(world, Right), Vec3.Dot(world, Up), Vec3.Dot(world, Forward));
        public Vec3 OwnPlace(Vec3 world) => OwnWay(world - Origin);
    }

    /// <summary>A turn, as the four numbers of a quaternion.</summary>
    public readonly struct HairTurn
    {
        public readonly float X, Y, Z, W;

        private HairTurn(float x, float y, float z, float w)
        {
            X = x;
            Y = y;
            Z = z;
            W = w;
        }

        public static readonly HairTurn None = new HairTurn(0f, 0f, 0f, 1f);

        /// <summary>The shortest turn that brings one way (one long) to another.</summary>
        public static HairTurn Between(Vec3 from, Vec3 to)
        {
            Vec3 axis = Vec3.Cross(from, to);
            float w = 1f + Vec3.Dot(from, to);
            if (w < 1e-4f)
            {
                // Right about: any axis square to it does
                axis = Vec3.Cross(from, MathF.Abs(from.X) < 0.9f ? new Vec3(1f, 0f, 0f) : new Vec3(0f, 0f, 1f));
                w = 0f;
            }
            float k = 1f / MathF.Sqrt(axis.X * axis.X + axis.Y * axis.Y + axis.Z * axis.Z + w * w);
            return new HairTurn(axis.X * k, axis.Y * k, axis.Z * k, w * k);
        }

        public Vec3 Apply(Vec3 v)
        {
            Vec3 u = new Vec3(X, Y, Z), t = Vec3.Cross(u, v) * 2f;
            return v + t * W + Vec3.Cross(u, t);
        }

        /// <summary>This turn as seen from inside another: what a child has when both are given from the same place.</summary>
        public HairTurn Within(in HairTurn parent)
        {
            float x = -parent.X, y = -parent.Y, z = -parent.Z, w = parent.W;
            return new HairTurn(w * X + x * W + y * Z - z * Y, w * Y + y * W + z * X - x * Z, w * Z + z * W + x * Y - y * X, w * W - x * X - y * Y - z * Z);
        }
    }

    /// <summary>
    /// A head of hair as strands on springs, each hanging from the end of another or from the head. It hangs
    /// down whichever way the head is held, streams out behind with speed, floats up as the rider falls,
    /// lags in a turn and bobs on a landing, and lies on the shoulders and the back instead of going through
    /// them. No engine here: Player/HairSwing turns the transforms.
    /// </summary>
    /// <remarks>
    /// A strand feels its own root move (HatSpring), so what hangs on another lags behind that one, and a
    /// tail of three pieces cracks like a whip without anything being solved for it. Every sum is exact in
    /// time or made afresh from where things are now, so it looks the same at any frame rate.
    /// </remarks>
    public sealed class HairSpring
    {
        private const float Hertz = 1.7f, Damping = 0.24f, Coupling = 0.9f, MaxSpeed = 2.2f;
        private const float ReachPerLength = 0.95f;     // how far a strand's end can swing off, by its length

        // Hair is lighter than a braid of wool: at so many metres a second the air pushes it as hard as its
        // weight pulls, and it is never pushed more than so many times as hard
        private const float WindSpeed = 15f, WindMost = 2.6f;
        private const float WindSettle = 6f;            // how fast it takes to a new speed, a second
        private const float FlutterRate = 6.5f;         // radians a second in still air
        private const float FlutterMost = 0.13f;        // of a strand's length, at full speed
        private const float FullSpeed = 30f;            // metres a second

        // How far up past level a strand may point, as the head's own up counts it: straight up is through the hat
        private const float Highest = 0.8f;

        private readonly int[] _parent;
        private readonly Vec3[] _anchor, _rest, _out;
        private readonly float[] _length, _stiff;
        private readonly HatSpring[] _springs;
        private readonly Vec3[] _root, _wind;
        private readonly HairTurn[] _turn;
        private float _flutter;
        private float _thick = Thick, _loadDepth, _loadTop;
        private bool _hood;

        public HairSpring(IReadOnlyList<HairStrand> strands)
        {
            int count = strands.Count;
            _parent = new int[count];
            _anchor = new Vec3[count];
            _rest = new Vec3[count];
            _out = new Vec3[count];
            _length = new float[count];
            _stiff = new float[count];
            _springs = new HatSpring[count];
            _root = new Vec3[count];
            _wind = new Vec3[count];
            _turn = new HairTurn[count];
            for (int i = 0; i < count; i++)
            {
                HairStrand strand = strands[i];
                _parent[i] = strand.Parent;
                _anchor[i] = strand.Anchor;
                _length[i] = strand.Length;
                _stiff[i] = strand.Stiff;
                _rest[i] = new Vec3(0f, -1f, 0f);
                _out[i] = strand.Parent < 0 ? new Vec3(strand.Anchor.X, 0f, strand.Anchor.Z).Normalized() : _out[strand.Parent];
                // A piece with another on its end points at that one
                if (strand.Parent >= 0) _rest[strand.Parent] = strand.Anchor.Normalized();
                _springs[i] = new HatSpring(Hertz, Damping, Coupling, MaxSpeed, strand.Length * ReachPerLength);
            }
            Reset();
        }

        public int Count => _parent.Length;

        /// <summary>How a strand is turned from the way it was modelled, in the head's space.</summary>
        public HairTurn Turn(int strand) => _turn[strand];

        /// <summary>The same in its parent's space: what its transform's local rotation is.</summary>
        public HairTurn OwnTurn(int strand)
        {
            int parent = _parent[strand];
            return parent < 0 ? _turn[strand] : _turn[strand].Within(_turn[parent]);
        }

        /// <summary>Where a strand hangs from, in the head's space, as of the last step.</summary>
        public Vec3 Root(int strand) => _root[strand];

        /// <summary>Where a strand ends, in the head's space, as of the last step.</summary>
        public Vec3 End(int strand) => _root[strand] + _turn[strand].Apply(_rest[strand]) * _length[strand];

        /// <summary>
        /// What he has on: how much thicker than most his coat is, a hood that is down, and on his back a load
        /// as far up as top (from the hips) that ends so many metres behind them. 0, 0 is no load.
        /// </summary>
        public void Carry(float padding, bool hood, float depth, float top)
        {
            _thick = Thick + padding;
            _hood = hood;
            _loadDepth = depth;
            _loadTop = top;
        }

        /// <summary>One frame, with the head and the hips where they are drawn. No time moves nothing.</summary>
        public void Step(in HairFrame head, in HairFrame torso, float dt)
        {
            if (!(dt > 0f)) return;

            _flutter += dt * FlutterRate;
            if (_flutter > MathF.PI * 40f) _flutter -= MathF.PI * 40f;
            float settle = 1f - MathF.Exp(-WindSettle * dt);
            for (int i = 0; i < _parent.Length; i++)
            {
                int parent = _parent[i];
                HairTurn held = parent < 0 ? HairTurn.None : _turn[parent];
                Vec3 root = parent < 0 ? _anchor[i] : _root[parent] + held.Apply(_anchor[i]);
                _root[i] = root;
                _springs[i].Step(head.Place(root), dt);
                _wind[i] = Vec3.Lerp(_wind[i], _springs[i].AnchorSpeed, settle);

                Vec3 hang = Hang(_wind[i]), rest = head.Way(held.Apply(_rest[i]));
                Vec3 way = Vec3.Lerp(hang, rest, _stiff[i]).Normalized() + _springs[i].Swing * (1f / _length[i]) + Flutter(i, head);
                Vec3 own = head.OwnWay(way).Normalized();
                own = RoundTheHead(own, _out[i]);
                own = KeepOff(own, root, _length[i], head, torso);
                _turn[i] = HairTurn.Between(_rest[i], own);
            }
        }

        /// <summary>A push to all of it, in metres a second.</summary>
        public void Knock(Vec3 speed)
        {
            for (int i = 0; i < _springs.Length; i++) _springs[i].Knock(speed);
        }

        /// <summary>At rest as it was modelled, with all that went before forgotten.</summary>
        public void Reset()
        {
            for (int i = 0; i < _parent.Length; i++)
            {
                _springs[i].Reset();
                _wind[i] = Vec3.Zero;
                _turn[i] = HairTurn.None;
                _root[i] = _parent[i] < 0 ? _anchor[i] : _root[_parent[i]] + _anchor[i];
            }
            _flutter = 0f;
        }

        // Down, and away from the way it is moving
        private static Vec3 Hang(Vec3 speed)
        {
            var down = new Vec3(0f, -1f, 0f);
            float fast = speed.Length;
            return fast < 1e-4f ? down : (down - speed * (MathF.Min(fast / WindSpeed, WindMost) / fast)).Normalized();
        }

        // Every strand in its own time, and those further from the head more
        private Vec3 Flutter(int i, in HairFrame head)
        {
            float fast = MathF.Min(_wind[i].Length / FullSpeed, 1f);
            if (fast < 0.02f) return Vec3.Zero;

            float most = FlutterMost * fast * (_parent[i] < 0 ? 0.55f : 1f), at = _flutter * 2.4f + i * 1.9f;
            return head.Up * (MathF.Sin(at) * most) + head.Right * (MathF.Sin(at * 0.7f + 1f) * most * 0.8f);
        }

        // The head is in the way of all that would fall through it, from one side to the other or up through the
        // hat: face down the hair stays lying on the back of the head, upside down it stands out round the hat
        private static Vec3 RoundTheHead(Vec3 way, Vec3 outward)
        {
            const float Least = -0.1f;
            float off = Vec3.Dot(way, outward);
            if (off < Least) way = (way + outward * (Least - off) + new Vec3(0f, off - Least, 0f)).Normalized();
            if (way.Y <= Highest) return way;

            float over = (way.Y - Highest) / (1f - Highest);
            Vec3 side = new Vec3(way.X, 0f, way.Z) + outward * (0.5f * over);
            return (side.Normalized() * MathF.Sqrt(1f - Highest * Highest) + new Vec3(0f, Highest, 0f)).Normalized();
        }

        #region What it lies on

        private const float Thick = 0.009f;             // a strand lies this far off, half sunk in the wool

        // The biggest hat and the head in it, in the head's space
        private const float HatY = 0.035f, HatRadius = 0.15f;

        // The body in its biggest coat, in the torso's space: a trunk (an upright capsule, squashed front to
        // back), the shoulders (one lying across), the collar and a hood that is down
        private const float TrunkRadius = 0.196f, TrunkFlat = 0.83f, TrunkLow = -0.12f, TrunkHigh = 0.36f;
        private const float ShoulderY = 0.475f, ShoulderHalf = 0.19f, ShoulderRadius = 0.076f;
        private const float CollarRadius = 0.1f, CollarLow = 0.45f, CollarHigh = 0.535f;
        private const float HoodY = 0.522f, HoodZ = -0.07f, HoodRadius = 0.092f;
        private const float LoadHalf = 0.15f;

        // A strand from root on, turned as little as it takes to bring its middle and its end out of the body
        private Vec3 KeepOff(Vec3 way, Vec3 root, float length, in HairFrame head, in HairFrame torso)
        {
            for (int round = 0; round < 3; round++)
            {
                bool clear = true;
                for (int k = 2; k >= 1; k--)
                {
                    float far = length * k * 0.5f;
                    Vec3 at = root + way * far, off = at - new Vec3(0f, HatY, 0f);
                    float near = off.Length;
                    if (k == 2 && near < HatRadius && near > 1e-4f) at += off * (HatRadius / near - 1f);

                    Vec3 on = torso.OwnPlace(head.Place(at)), outer = Outside(on);
                    Vec3 moved = at + head.OwnWay(torso.Way(outer - on)), want = moved - root;
                    if (want.Length < 1e-4f || (moved - (root + way * far)).Length < 1e-5f) continue;
                    way = want.Normalized();
                    clear = false;
                }
                if (clear) break;
            }
            return way;
        }

        /// <summary>The nearest place to a point (in the torso's space) where hair can be; the point itself outside the body.</summary>
        public Vec3 Outside(Vec3 p)
        {
            // Squashed to a round trunk, pushed, and drawn out again
            Vec3 round = Push(new Vec3(p.X, p.Y, p.Z / TrunkFlat), new Vec3(0f, Math.Clamp(p.Y, TrunkLow, TrunkHigh), 0f), TrunkRadius);
            p = new Vec3(round.X, round.Y, round.Z * TrunkFlat);
            p = Push(p, new Vec3(Math.Clamp(p.X, -ShoulderHalf, ShoulderHalf), ShoulderY, 0f), ShoulderRadius);
            p = Push(p, new Vec3(0f, Math.Clamp(p.Y, CollarLow, CollarHigh), 0.004f), CollarRadius);
            if (_hood) p = Push(p, new Vec3(0f, HoodY, HoodZ), HoodRadius);

            // Out of a load by the nearest way, over it or behind it or round it
            float up = _loadTop + _thick - p.Y, back = p.Z + _loadDepth + _thick, aside = LoadHalf - MathF.Abs(p.X);
            if (_loadDepth <= 0f || up <= 0f || back <= 0f || aside <= 0f || p.Z > 0f) return p;
            if (aside < up && aside < back) return new Vec3(p.X < 0f ? -LoadHalf : LoadHalf, p.Y, p.Z);
            return up < back ? new Vec3(p.X, p.Y + up, p.Z) : new Vec3(p.X, p.Y, p.Z - back);
        }

        private Vec3 Push(Vec3 p, Vec3 from, float radius)
        {
            Vec3 off = p - from;
            float near = off.Length, least = radius + _thick;
            if (near >= least) return p;
            return near > 1e-4f ? from + off * (least / near) : from + new Vec3(0f, 0f, -least);
        }

        #endregion
    }
}
