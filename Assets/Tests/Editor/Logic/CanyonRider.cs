using System;
using System.Collections.Generic;
using Shredsquatch.Art;
using Shredsquatch.Player;
using Shredsquatch.Terrain;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// A rider through a whole canyon at any speed, in the air as on the snow, against the real triangles of its walls and all that stands in it
    /// (CliffRider's capsule) and by the game's own rules for walls (WallRules) and for speed (BoardSpeed). A wipeout
    /// is counted, and the rider gets up a little further down on the floor, as in the game. Everything in the strip's own space: u across, v down.
    /// </summary>
    internal sealed class CanyonRider
    {
        private const float Dt = 1f / 60f;
        private const double Gravity = 20, Stick = 5, Climb = 1;

        private readonly CliffRider _body;
        private readonly CanyonShape.Canyon _canyon;
        private readonly double _middleX, _middleZ;

        public double U, V, Seconds, Slowest, LongestStill;
        public float Kmh, Heading;
        public int Wipeouts;
        public double WipeoutAt;
        public float WipeInto;

        /// <summary>The canyon of a ride with its rock on, and the snow round it as snow gives it at a course (x, z).</summary>
        public CanyonRider(in BigRide ride, Func<double, double, double> snow)
        {
            _canyon = CanyonShape.Of(in ride);
            double x0 = ride.X, z0 = ride.Z;
            RockFaceArt.Built built = Build(in ride, snow, ride.Z - 60, ride.End + 60, false);
            var solid = new List<Vec3>(built.Solid);
            foreach (List<Vec3> more in built.MoreSolids) solid.AddRange(more);
            _body = new CliffRider(solid, built.Cap, (u, v) => snow(x0 + u, z0 + v));
            _middleZ = 0.5 * (CanyonShape.RockFrom + CanyonShape.RockTo);
            _middleX = 0;
        }

        /// <summary>The whole of a canyon's rock from course z minZ to maxZ, in its strip's own space.</summary>
        public static RockFaceArt.Built Build(in BigRide ride, Func<double, double, double> snow, double minZ, double maxZ, bool light)
        {
            var built = new RockFaceArt.Built { Model = new ArtModel { Name = "canyon" } };
            for (int side = -1; side <= 1; side += 2) CanyonFaces.AddTo(built, CanyonFaces.Line(in ride, side, minZ, maxZ, ride.X, ride.Z, snow, light));
            CanyonArt.AddTo(built, in ride, minZ, maxZ, ride.X, ride.Z, snow, light);
            return built;
        }

        /// <summary>
        /// Rides from (u, v) until past the end of the strip, or far out to one side of it: true when the rider got there, false when they covered less than two metres in
        /// four seconds or took longer than seconds. steer: -1 to 1 by the rider as they are.
        /// </summary>
        public bool Rides(double u, double v, float heading, float kmh, Func<CanyonRider, float> steer, double seconds = 240, float fastest = 120f)
        {
            U = u;
            V = v;
            Heading = heading;
            Kmh = kmh;
            Wipeouts = 0;
            Slowest = kmh;
            LongestStill = 0;
            double y = _body.Floor(u, v), rise = 0, stillU = u, stillV = v, still = 0, graze = -10;
            bool air = false;
            for (Seconds = 0; Seconds < seconds; Seconds += Dt)
            {
                if (!air) Heading = Math.Max(-80f, Math.Min(80f, Heading + steer(this) * 100f * Dt));
                double yaw = Heading * Math.PI / 180, fx = Math.Sin(yaw), fz = Math.Cos(yaw);
                float speed = Kmh / 3.6f;
                if (!air)
                {
                    double grade = Math.Max(-0.8, Math.Min(0.8, y - _body.Floor(U + fx, V + fz, y + Climb)));
                    speed = BoardSpeed.Step(speed, BoardSpeed.SlopeAngle((float)grade), 15f, false, 1.5f, false, 0.5f, false, 33f, 1f, Dt, 1f);
                    Kmh = Math.Min(fastest, speed * 3.6f);
                    speed = Kmh / 3.6f;
                }
                U += fx * speed * Dt;
                V += fz * speed * Dt;

                for (int turn = 0; turn < 3; turn++)
                {
                    _body.X = U;
                    _body.Z = V;
                    if (!_body.Touches(y, out double away, out double nx, out double nz)) break;
                    U += nx * away;
                    V += nz * away;
                    float into = WallRules.Into((float)(fx * speed), (float)(fz * speed), (float)nx, (float)nz) * 3.6f;
                    if (WallRules.Crashes(into))
                    {
                        Wipeouts++;
                        WipeoutAt = V;
                        WipeInto = into;
                        V += 3;
                        U = CanyonShape.NearestFloor(in _canyon, U, V, 1.5);
                        Kmh = 14f;
                        Heading = 0f;
                        air = false;
                        y = _body.Floor(U, V, y + Climb);
                        break;
                    }
                    Heading += WallRules.Turn(Heading, (float)nx, (float)nz, (float)(U - _middleX), (float)(V - _middleZ), turn == 0 ? Dt : 0f);
                    if (Seconds - graze < 0.75) continue;
                    graze = Seconds;
                    Kmh = WallRules.SpeedAfter(Kmh, into);
                }

                // On the snow, unless it falls away faster than the board is pulled down after it
                double floor = _body.Floor(U, V, y + Climb), free = y + rise * Dt - Gravity * Dt * Dt;
                if (air ? free > floor : free - Stick * Dt > floor)
                {
                    air = true;
                    rise -= Gravity * Dt;
                    y = free;
                }
                else
                {
                    rise = air ? 0 : Math.Max(-30, Math.Min(12, (floor - y) / Dt));
                    air = false;
                    y = floor;
                }

                if (V > _canyon.Length + 4 || Math.Abs(U) > 2 * _canyon.HalfWidth) return true;
                Slowest = Math.Min(Slowest, Kmh);
                still += Dt;
                if ((U - stillU) * (U - stillU) + (V - stillV) * (V - stillV) >= 4)
                {
                    stillU = U;
                    stillV = V;
                    still = 0;
                }
                LongestStill = Math.Max(LongestStill, still);
                if (still >= 4) return false;
            }
            return false;
        }

        /// <summary>A rider who looks so many metres ahead and steers for the middle of the floor there, past the split rock.</summary>
        public float Follow(double ahead)
        {
            double v = V + ahead, u = CanyonShape.MiddleAt(in _canyon, v), off0 = 0;
            for (double d = 3; d <= ahead; d += 3)
            {
                double middle = CanyonShape.MiddleAt(in _canyon, V + d), clear = CanyonShape.NearestFloor(in _canyon, middle, V + d, 1.6);
                if (Math.Abs(clear - middle) <= off0) continue;
                off0 = Math.Abs(clear - middle);
                u = clear;
                v = V + d;
            }
            ahead = v - V;
            double want = Math.Atan2(u - U, ahead) * 180 / Math.PI, off = want - Heading;
            return (float)Math.Max(-1, Math.Min(1, off / 6));
        }
    }
}
