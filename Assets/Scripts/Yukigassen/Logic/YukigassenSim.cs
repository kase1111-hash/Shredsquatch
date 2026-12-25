using System;
using System.Collections.Generic;
using Shredsquatch.Core;
using Shredsquatch.Terrain;

namespace Shredsquatch.Yukigassen
{
    public enum YukigassenPhase
    {
        /// <summary>The rider is not over the start line yet.</summary>
        Waiting = 0,
        Running = 1,
        /// <summary>Over the finish line: it counts.</summary>
        Done = 2,
        /// <summary>Left, or never begun at the start line: it does not.</summary>
        Off = 3
    }

    /// <summary>What a thrower is at.</summary>
    public enum YukigassenAct
    {
        /// <summary>Up behind the wall, a snowball in hand.</summary>
        Ready = 0,
        /// <summary>The arm goes back: this one is about to throw.</summary>
        WindUp = 1,
        /// <summary>The arm has just come over.</summary>
        Follow = 2,
        /// <summary>Down behind the wall, pressing the next one.</summary>
        Pack = 3,
        /// <summary>Nothing left to throw, or nobody to throw it at: up, and watching.</summary>
        Watch = 4,
        /// <summary>Hit: down in the snow, and out of the game.</summary>
        Out = 5
    }

    public struct YukigassenThrower
    {
        public YukigassenAct Act;
        /// <summary>How long at it (s).</summary>
        public float Since;
        public int Balls;
    }

    /// <summary>A snowball of theirs, in the gauntlet's measure: H is over the ice.</summary>
    public struct YukigassenBall
    {
        public bool Live;
        public int From, Side;
        public float U, W, H, VU, VW, VH, Age;
        /// <summary>It has been past the rider, or found them.</summary>
        public bool Judged;
    }

    /// <summary>The rider as the gauntlet sees them.</summary>
    public struct YukigassenRider
    {
        public float U, W, VU, VW;
        /// <summary>How high the board is over the ice (m).</summary>
        public float H;
        /// <summary>On top of the ice, or in the air over it: under it, or off it, there is no game.</summary>
        public bool On;
        /// <summary>Not down after a fall.</summary>
        public bool Vulnerable;
    }

    public enum YukigassenMoment
    {
        Started = 0,
        Thrown = 1,
        /// <summary>One of theirs found the rider (VU: which way it flew).</summary>
        RiderHit = 2,
        /// <summary>One went by within a metre or so.</summary>
        CloseCall = 3,
        /// <summary>One ended on the snow or on a wall.</summary>
        BallEnded = 4,
        /// <summary>The rider rode through a fort's wall (Who: the fort).</summary>
        WallBroken = 5,
        Finished = 6,
        Left = 7
    }

    public struct YukigassenBeat
    {
        public YukigassenMoment Moment;
        /// <summary>The thrower, or the fort (WallBroken); -1 for none.</summary>
        public int Who;
        public float U, W, H, VU, VW, VH;
    }

    /// <summary>
    /// The game itself. Two teams wait behind their walls while the rider comes down the lane between them. Each lets go of a ball
    /// so that it meets the rider a little uphill of them, where the rider will be if they go on as they are: it is aimed
    /// once, as it leaves the hand, and never bends after that, so whoever turns has dodged it. Nobody throws at a back, and never two at
    /// once. What the director shows is all here; it only adds bodies, snow and noise. The same seed and the same ride make the same
    /// game. Nothing allocated once it is made. Engine-free.
    /// </summary>
    public sealed class YukigassenSim
    {
        /// <summary>What a ball falls by (m/s2).</summary>
        public const float Gravity = 12f;

        /// <summary>A ball's middle within this of the rider's across the ice, and between these heights over the board, has found them (m).</summary>
        public const float HitRadius = 0.68f, HitLow = -0.05f, HitHigh = 1.85f;

        /// <summary>Within this it is a close call.</summary>
        public const float CloseRadius = 1.9f;

        /// <summary>After a hit the next one goes through them for this long (s): one bad moment is one hit.</summary>
        public const float AgainSeconds = 0.9f;

        /// <summary>Let go at this height (m), and aimed at this one.</summary>
        public const float HandHeight = 1.85f, AimHeight = 1.05f;

        /// <summary>The ball meets the rider this far uphill of the thrower at the latest, and at the soonest (m).</summary>
        public const float MeetsLeast = 3f, MeetsMost = 26f;

        /// <summary>The first of two is thrown early, to meet a slow rider at this far (m), where there is time for the second.</summary>
        public const float MeetsFar = 44f;

        /// <summary>A ball's flight takes no less and no more than this (s).</summary>
        public const float FlightLeast = 0.65f, FlightMost = 1.3f;

        /// <summary>The arm is over, and they stand up from packing, in this time (s).</summary>
        public const float FollowSeconds = 0.35f, RiseSeconds = 0.3f;

        /// <summary>Off the ice for this long is off the gauntlet (s); and this far back up the hill, or in one step this far off (m).</summary>
        public const float OffSeconds = 1.5f, BackUp = 30f, Teleport = 50f;

        /// <summary>A ball in the air is gone after this (s).</summary>
        public const float BallSeconds = 3f;

        /// <summary>Balls there may be in the air, of all of them together.</summary>
        public const int MostBalls = 12;

        // Riding into a wall: how far from its middle line, and under this height over the ice (m)
        private const float WallReach = 0.7f, WallOver = 0.75f;

        /// <summary>The way out is shown for a ball that will hit within this (s).</summary>
        public const float WarnSeconds = 0.75f;

        public readonly YukigassenThrower[] Throwers = new YukigassenThrower[YukigassenLayout.Spots];
        public readonly YukigassenBall[] Balls = new YukigassenBall[MostBalls];
        public readonly bool[] Broken = new bool[YukigassenLayout.Forts];

        /// <summary>What happened in the last step.</summary>
        public readonly List<YukigassenBeat> Beats = new List<YukigassenBeat>(32);

        public YukigassenLayout Layout { get; private set; }
        public YukigassenLevel Level { get; private set; }
        public YukigassenPhase Phase { get; private set; }

        /// <summary>The rider's hits, and theirs.</summary>
        public YukigassenScore Score { get; private set; }

        /// <summary>Snowballs they have thrown.</summary>
        public int Thrown { get; private set; }

        /// <summary>Which of the places somebody stands at: the first of the ranks.</summary>
        public int Players { get; private set; }

        /// <summary>0 at the start line, 1 at the finish.</summary>
        public float Progress { get; private set; }

        /// <summary>
        /// Which way to go: -1 left, +1 right, when a ball in the air is going to hit them soon if they ride on as they do; else 0.
        /// </summary>
        public int Escape { get; private set; }

        private YukigassenRider _last;
        private bool _hasLast;
        private float _sinceThrow, _sinceHit, _off;

        /// <summary>Somebody stands there in this game.</summary>
        public bool Plays(int spot) => Layout != null && Layout.Spot[spot].Rank < Players;

        /// <summary>A new game on this layout, everybody at their places.</summary>
        public void Begin(YukigassenLayout layout, Difficulty difficulty, bool light)
        {
            Layout = layout;
            Level = YukigassenLevel.For(difficulty);
            Players = Level.Players(light);
            Phase = YukigassenPhase.Waiting;
            Score = default;
            Thrown = 0;
            Progress = 0f;
            Escape = 0;
            _hasLast = false;
            _sinceThrow = _sinceHit = 10f;
            _off = 0f;
            Beats.Clear();
            Array.Clear(Balls, 0, Balls.Length);
            Array.Clear(Broken, 0, Broken.Length);
            for (int i = 0; i < Throwers.Length; i++) Throwers[i] = new YukigassenThrower { Act = YukigassenAct.Ready, Balls = Level.Balls, Since = 1f };
        }

        /// <summary>
        /// One frame. truce: nobody throws, and no game begins (somebody hurt is on the way down). cover: everybody keeps
        /// their heads down, and nobody throws (the Sasquatch is about, or the rider is down in the snow).
        /// </summary>
        public void Step(float dt, in YukigassenRider rider, bool truce, bool cover)
        {
            Beats.Clear();
            Escape = 0;
            if (Layout == null || !(dt > 0f)) return;

            // Put somewhere else: that is no ride
            float du = rider.U - _last.U, dw = rider.W - _last.W;
            if (_hasLast && du * du + dw * dw > Teleport * Teleport)
            {
                _hasLast = false;
                if (Phase == YukigassenPhase.Running) Leave();
            }
            YukigassenRider from = _hasLast ? _last : rider;
            bool had = _hasLast;
            _last = rider;
            _hasLast = true;
            _sinceThrow += dt;
            _sinceHit += dt;

            if (Phase == YukigassenPhase.Waiting && had && rider.On && rider.W >= 0f)
            {
                // Over the line, not in from the side below it
                if (from.W < 0f && !truce) Begin(rider);
                else Phase = YukigassenPhase.Off;
            }
            else if (Phase == YukigassenPhase.Waiting && rider.W > 20f) Phase = YukigassenPhase.Off;

            if (Phase == YukigassenPhase.Running)
            {
                Progress = Math.Max(0f, Math.Min(1f, rider.W / YukigassenLayout.Length));
                _off = rider.On ? 0f : _off + dt;
                if (_off > OffSeconds || rider.W < -BackUp || truce) Leave();
            }

            for (int i = 0; i < Throwers.Length; i++) if (Plays(i)) StepThrower(i, dt, rider, truce || Phase != YukigassenPhase.Running, cover);
            Break(from, rider);
            for (int i = 0; i < Balls.Length; i++) if (Balls[i].Live) StepBall(i, dt, from, rider);

            if (Phase == YukigassenPhase.Running && rider.W >= YukigassenLayout.Length)
            {
                Progress = 1f;
                Phase = YukigassenPhase.Done;
                Add(YukigassenMoment.Finished, -1, rider.U, rider.W, 0f);
            }
        }

        private void Begin(in YukigassenRider rider)
        {
            Phase = YukigassenPhase.Running;
            Add(YukigassenMoment.Started, -1, rider.U, rider.W, 0f);
        }

        /// <summary>The rider is out of it: nothing is paid.</summary>
        public void Leave()
        {
            if (Phase == YukigassenPhase.Running) Add(YukigassenMoment.Left, -1, _last.U, _last.W, 0f);
            if (Phase != YukigassenPhase.Done) Phase = YukigassenPhase.Off;
        }

        #region Them

        private void StepThrower(int i, float dt, in YukigassenRider rider, bool hold, bool cover)
        {
            ref YukigassenThrower t = ref Throwers[i];
            t.Since += dt;
            switch (t.Act)
            {
                case YukigassenAct.Ready:
                    if (hold || cover || t.Balls <= 0 || t.Since < RiseSeconds) return;
                    YukigassenSpot spot = Layout.Spot[i];
                    float gap = spot.W - rider.W;
                    // Too late for one that would still meet them face to face
                    if (gap <= 0f) { Turn(ref t, YukigassenAct.Watch); return; }
                    if (gap <= WindUpAt(rider.VW, t.Balls)) Turn(ref t, YukigassenAct.WindUp);
                    return;

                case YukigassenAct.WindUp:
                    if (cover) { Turn(ref t, YukigassenAct.Pack); return; }
                    if (hold) { Turn(ref t, YukigassenAct.Watch); return; }
                    if (t.Since < Level.WindUp) return;
                    // The arm stays back until it is their turn, or the rider is as good as past
                    if (Meets(Layout.Spot[i].W - rider.W, rider.VW, out _) < MeetsLeast) Turn(ref t, YukigassenAct.Watch);
                    else if (_sinceThrow >= Level.Apart && rider.On && TryThrow(i, rider)) Turn(ref t, YukigassenAct.Follow);
                    return;

                case YukigassenAct.Follow:
                    if (t.Since >= FollowSeconds) Turn(ref t, t.Balls > 0 ? YukigassenAct.Pack : YukigassenAct.Watch);
                    return;

                case YukigassenAct.Pack:
                    if (!cover && t.Since >= Level.Pack) Turn(ref t, YukigassenAct.Ready);
                    return;
            }
        }

        private static void Turn(ref YukigassenThrower t, YukigassenAct act)
        {
            t.Act = act;
            t.Since = 0f;
        }

        // How far off the rider is when the arm goes back, so that the ball still meets them MeetsMost away, whatever their speed; further where
        // another can follow before they are past
        private float WindUpAt(float speed, int balls)
        {
            speed = Math.Max(0f, speed);
            float again = speed * (FollowSeconds + Level.Pack + RiseSeconds + Level.WindUp), meets = balls > 1 && MeetsFar - again > 2f * MeetsLeast ? MeetsFar : MeetsMost;
            return meets + speed * (Level.WindUp + Flight(meets));
        }

        // Longer the further it goes
        private static float Flight(float metres) => Math.Max(FlightLeast, Math.Min(FlightMost, 0.6f + 0.015f * metres));

        /// <summary>How far uphill of the thrower a ball let go now would meet a rider gap metres off who comes at speed, and how long it is in the air.</summary>
        public static float Meets(float gap, float speed, out float flight)
        {
            speed = Math.Max(0f, speed);
            flight = (0.6f + 0.015f * gap) / (1f + 0.015f * speed);
            flight = Math.Max(FlightLeast, Math.Min(FlightMost, flight));
            return gap - speed * flight;
        }

        private bool TryThrow(int i, in YukigassenRider rider)
        {
            int b = 0;
            while (b < Balls.Length && Balls[b].Live) b++;
            if (b == Balls.Length) return false;

            YukigassenSpot spot = Layout.Spot[i];
            Meets(spot.W - rider.W, rider.VW, out float flight);
            double roll = TerrainFeatures.U01(Layout.Seed, i * 8 + Throwers[i].Balls, Layout.Cycle * 97 + Layout.Lane, YukigassenLayout.SaltYukigassenThrow);
            float atU = rider.U + rider.VU * flight * Level.Lead + ((float)roll * 2f - 1f) * Level.Scatter, atW = rider.W + rider.VW * flight;
            // Out of the hand of the side it is thrown from, a little before them
            HandAt(i, out float handU, out float handW);
            Balls[b] = new YukigassenBall
            {
                Live = true, From = i, Side = spot.Side, U = handU, W = handW, H = HandHeight,
                VU = (atU - handU) / flight, VW = (atW - handW) / flight, VH = (AimHeight - HandHeight + 0.5f * Gravity * flight * flight) / flight
            };
            Throwers[i].Balls--;
            Thrown++;
            _sinceThrow = 0f;
            Beats.Add(new YukigassenBeat { Moment = YukigassenMoment.Thrown, Who = i, U = handU, W = handW, H = HandHeight, VU = Balls[b].VU, VW = Balls[b].VW, VH = Balls[b].VH });
            return true;
        }

        /// <summary>Where a ball leaves the thrower's hand.</summary>
        public void HandAt(int i, out float u, out float w)
        {
            YukigassenSpot spot = Layout.Spot[i];
            u = spot.U - spot.Side * 0.35f;
            w = spot.W - 0.45f;
        }

        /// <summary>One of the rider's snowballs found somebody: down they go, and it is counted (Counts). False when they were out already.</summary>
        public bool KnockOut(int i)
        {
            if (i < 0 || i >= Throwers.Length || !Plays(i) || Throwers[i].Act == YukigassenAct.Out) return false;
            Turn(ref Throwers[i], YukigassenAct.Out);
            if (Counts) Score = new YukigassenScore(Score.Landed + 1, Score.Taken);
            return true;
        }

        /// <summary>Nobody of that side is left standing.</summary>
        public bool TeamOut(int side)
        {
            bool any = false;
            for (int i = 0; i < Throwers.Length; i++)
            {
                if (!Plays(i) || Layout.Spot[i].Side != side) continue;
                if (Throwers[i].Act != YukigassenAct.Out) return false;
                any = true;
            }
            return any;
        }

        /// <summary>A hit on them counts: between the lines, and on the way to the start line, for who throws first.</summary>
        public bool Counts => Phase == YukigassenPhase.Running || Phase == YukigassenPhase.Waiting;

        // Through a wall: it falls, and those behind it into the snow. That is no hit of anybody's
        private void Break(in YukigassenRider from, in YukigassenRider to)
        {
            // Over it, or under the ice
            if (!to.On || to.H > WallOver) return;
            for (int f = 0; f < Broken.Length; f++)
            {
                if (Broken[f]) continue;
                YukigassenFort fort = Layout.Fort[f];
                if (fort.W < Math.Min(from.W, to.W) - 3f || fort.W > Math.Max(from.W, to.W) + 3f) continue;
                // Both ends of the step in the fort's own space: did it cross the wall?
                InWall(fort, from.U, from.W, out float ax, out float az);
                InWall(fort, to.U, to.W, out float bx, out float bz);
                float t = Math.Abs(bz - az) > 1e-5f ? Math.Max(0f, Math.Min(1f, -az / (bz - az))) : 1f;
                float x = ax + (bx - ax) * t, z = az + (bz - az) * t;
                if (Math.Abs(x) > YukigassenLayout.WallHalf + 0.3f || Math.Abs(z) > WallReach) continue;
                Broken[f] = true;
                for (int i = 0; i < Throwers.Length; i++)
                {
                    if (Plays(i) && Layout.Spot[i].Fort == f && Throwers[i].Act != YukigassenAct.Out) Turn(ref Throwers[i], YukigassenAct.Out);
                }
                Beats.Add(new YukigassenBeat { Moment = YukigassenMoment.WallBroken, Who = f, U = fort.U, W = fort.W, VU = to.VU, VW = to.VW });
            }
        }

        private static void InWall(in YukigassenFort f, float u, float w, out float x, out float z)
        {
            float cos = MathF.Cos(f.Yaw), sin = MathF.Sin(f.Yaw), du = u - f.U, dw = w - f.W;
            x = du * cos - dw * sin;
            z = du * sin + dw * cos;
        }

        #endregion

        #region Their snowballs

        private void StepBall(int b, float dt, in YukigassenRider from, in YukigassenRider rider)
        {
            ref YukigassenBall ball = ref Balls[b];
            float u = ball.U, w = ball.W, h = ball.H;
            ball.Age += dt;
            ball.U += ball.VU * dt;
            ball.W += ball.VW * dt;
            ball.H += ball.VH * dt - 0.5f * Gravity * dt * dt;
            ball.VH -= Gravity * dt;

            if (!ball.Judged && rider.On) Judge(ref ball, u, w, h, from, rider, dt);
            if (!ball.Live) return;

            bool ended = ball.H <= 0.08f || ball.Age > BallSeconds;
            if (!ended && ball.H < YukigassenLayout.WallHigh) ended = InAWall(ball);
            if (!ended) return;
            ball.Live = false;
            Beats.Add(new YukigassenBeat { Moment = YukigassenMoment.BallEnded, Who = ball.From, U = ball.U, W = ball.W, H = Math.Max(0.05f, ball.H), VU = ball.VU, VW = ball.VW, VH = ball.VH });
        }

        // How near the two came during the step, as if both went straight
        private void Judge(ref YukigassenBall ball, float u, float w, float h, in YukigassenRider from, in YukigassenRider rider, float dt)
        {
            float ax = u - from.U, az = w - from.W, bx = ball.U - rider.U, bz = ball.W - rider.W, dx = bx - ax, dz = bz - az, step2 = dx * dx + dz * dz;
            float t = step2 > 1e-8f ? Math.Max(0f, Math.Min(1f, -(ax * dx + az * dz) / step2)) : 1f;
            float x = ax + dx * t, z = az + dz * t, near2 = x * x + z * z, over = h + (ball.H - h) * t - (from.H + (rider.H - from.H) * t);

            if (near2 < HitRadius * HitRadius && over > HitLow && over < HitHigh && rider.Vulnerable && _sinceHit >= AgainSeconds)
            {
                ball.Judged = true;
                ball.Live = false;
                _sinceHit = 0f;
                if (Phase == YukigassenPhase.Running) Score = new YukigassenScore(Score.Landed, Score.Taken + 1);
                Beats.Add(new YukigassenBeat
                {
                    Moment = YukigassenMoment.RiderHit, Who = ball.From, U = rider.U + x * 0.5f, W = rider.W + z * 0.5f, H = rider.H + Math.Max(0.2f, over),
                    VU = ball.VU, VW = ball.VW, VH = ball.VH
                });
                return;
            }
            // At its nearest within the step, or going away from here on: past them
            if (t < 1f || bx * dx + bz * dz > 0f)
            {
                if (t >= 1f && ball.Age < 0.05f) return;
                ball.Judged = true;
                if (near2 < CloseRadius * CloseRadius && Phase == YukigassenPhase.Running) Add(YukigassenMoment.CloseCall, ball.From, ball.U, ball.W, ball.H);
                return;
            }

            // Still coming: where would it pass if they rode on as they do?
            float ru = ball.VU - rider.VU, rw = ball.VW - rider.VW, r2 = ru * ru + rw * rw;
            if (r2 < 1f) return;
            float when = -(bx * ru + bz * rw) / r2;
            if (when <= 0f || when > WarnSeconds || Phase != YukigassenPhase.Running || !rider.Vulnerable) return;
            float px = bx + ru * when, pz = bz + rw * when;
            // It passes on the right of them: left is the shorter way out
            if (px * px + pz * pz < (HitRadius + 0.25f) * (HitRadius + 0.25f)) Escape = px > 0f ? -1 : 1;
        }

        private bool InAWall(in YukigassenBall ball)
        {
            for (int f = 0; f < Broken.Length; f++)
            {
                if (Broken[f]) continue;
                YukigassenFort fort = Layout.Fort[f];
                if (Math.Abs(fort.W - ball.W) > 3f || Math.Abs(fort.U - ball.U) > 3f) continue;
                InWall(fort, ball.U, ball.W, out float x, out float z);
                if (Math.Abs(x) < YukigassenLayout.WallHalf && Math.Abs(z) < 0.35f) return true;
            }
            return false;
        }

        #endregion

        private void Add(YukigassenMoment moment, int who, float u, float w, float h)
        {
            Beats.Add(new YukigassenBeat { Moment = moment, Who = who, U = u, W = w, H = h });
        }
    }
}
