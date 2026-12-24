using System;
using System.Collections.Generic;
using Shredsquatch.Art;
using Shredsquatch.Core;

namespace Shredsquatch.Lake
{
    /// <summary>Things that happen in a game, for the sounds, the sticks and the scoreboard.</summary>
    public enum HockeyMoment
    {
        Pass,
        Catch,
        Shot,
        Save,
        Goal,
        Boards,
        FaceOff,
        Steal,
        /// <summary>The puck off the rider's board.</summary>
        Kick
    }

    public readonly struct HockeyNews
    {
        public readonly HockeyMoment Moment;
        /// <summary>The player it is about, or -1.</summary>
        public readonly int Player;
        /// <summary>The team it is about (a goal: who scored), or -1.</summary>
        public readonly int Team;
        /// <summary>The rider's doing.</summary>
        public readonly bool Rider;

        public HockeyNews(HockeyMoment moment, int player, int team, bool rider = false)
        {
            Moment = moment;
            Player = player;
            Team = team;
            Rider = rider;
        }
    }

    /// <summary>What a player's stick and arms are at.</summary>
    public enum HockeyAct
    {
        Play,
        Pass,
        Shoot,
        /// <summary>A goalie reaching for a shot.</summary>
        Save,
        Cheer,
        Sigh,
        Flee
    }

    /// <summary>One player.</summary>
    public sealed class HockeyPlayer
    {
        public readonly SkateBody Body = new SkateBody();

        /// <summary>0 red, going down the hill; 1 blue, going up it.</summary>
        public int Team;
        public bool Keeper;

        /// <summary>Which of the team: 0 the centre, 1 and 2 the wings, by the sides they like.</summary>
        public int Slot;

        public HockeyAct Act { get; internal set; }

        /// <summary>Seconds into the act.</summary>
        public float ActTime { get; internal set; }

        /// <summary>The way a goalie lunges, -1..1 (to their own right).</summary>
        public float Lunge { get; internal set; }

        /// <summary>They saw the rider coming and make way, only on the step they start to.</summary>
        public bool JustMadeWay { get; internal set; }

        internal float TargetX, TargetZ, TargetPace, Away, NoPuck, Poke;
        internal bool Chases;

        internal void Do(HockeyAct act)
        {
            Act = act;
            ActTime = 0f;
        }
    }

    /// <summary>
    /// A game of hockey that is a game: three (two) a side and a goalie each, a carrier with the puck on the
    /// stick, passes to whoever is free, shots, saves, goals, a cheer and a face-off, over and over. They look
    /// out for the rider, who can go straight through, knock them over, and send the puck off with the board, into
    /// a goal if it goes that way. Seeded and engine-free (HockeyRules has the measures); nothing allocated a step.
    /// </summary>
    public sealed class HockeySim
    {
        /// <summary>The longest step (s): a slower frame is taken in several.</summary>
        public const float LongestStep = 1f / 40f;

        public const float SkatePace = 5.6f, CarryPace = 4.7f, KeeperPace = 3.1f, FleePace = 6.5f;
        public const float PassPace = 11f, ShotPace = 16f;

        /// <summary>A cheer (s), and how long they give each other to line up again after it.</summary>
        public const float CheerSeconds = 3f, LineUpSeconds = 4.5f;

        /// <summary>They keep this far to either side of the rider's line clear (m).</summary>
        public const float LaneEasy = 2.6f, LaneNormal = 1.7f, LaneHard = 1f, LaneExtreme = 0.7f;

        /// <summary>They see the rider this long before (s).</summary>
        public const float SeeLead = 2.4f;

        private const float Reach = 1.05f, SaveReach = 0.45f, KeeperSees = 0.2f, Apart = 1.2f, Friction = 0.55f, WindUp = 0.26f;
        private const float WallX = HockeyRules.HalfWidth - 0.6f, WallZ = HockeyRules.HalfLength - 0.7f;

        private enum Phase { Play, Cheer, LineUp }

        public readonly HockeyPlayer[] Players;

        /// <summary>What happened in the last Step, in order.</summary>
        public readonly List<HockeyNews> News = new List<HockeyNews>(16);

        public float PuckX { get; private set; }
        public float PuckZ { get; private set; }
        public float PuckVX { get; private set; }
        public float PuckVZ { get; private set; }
        public float PuckSpeed => MathF.Sqrt(PuckVX * PuckVX + PuckVZ * PuckVZ);

        /// <summary>Who has it, or -1.</summary>
        public int Carrier { get; private set; }

        /// <summary>In the net, until the next face-off.</summary>
        public bool PuckInNet { get; private set; }

        public int Red { get; private set; }
        public int Blue { get; private set; }

        /// <summary>The team that scored last, while they cheer; else -1.</summary>
        public int Cheering => _phase == Phase.Cheer ? _scorers : -1;

        public bool IsScared { get; private set; }

        private readonly int _perTeam;
        private ArtRandom _random;
        private Phase _phase;
        private float _phaseTime, _hold, _think, _loose, _wind, _shotTo, _pushSide;
        private int _receiver = -1, _scorers = -1, _shooter = -1, _nextShoot = -1;
        private bool _riders, _shot;
        private float _kickAgain, _lastTeam;

        public HockeySim(int seed, bool light)
        {
            _random = new ArtRandom(seed);
            for (int i = 0; i < 4; i++) _random.Next();
            _perTeam = light ? HockeyRules.LightSkaters : HockeyRules.Skaters;
            Players = new HockeyPlayer[(_perTeam + 1) * 2];
            for (int team = 0; team < 2; team++)
            {
                for (int i = 0; i <= _perTeam; i++)
                {
                    Players[team * (_perTeam + 1) + i] = new HockeyPlayer { Team = team, Slot = i, Keeper = i == _perTeam };
                }
            }

            // They have been at it for a while already
            Red = _random.Range(0, 4);
            Blue = _random.Range(0, 4);
            FaceOffPlaces(true);
            _phase = Phase.Play;
            PuckX = _random.Range(-2f, 2f);
            Carrier = -1;
        }

        /// <summary>+1 for the team going down the hill, -1 for the one going up.</summary>
        public static float Forward(int team) => team == 0 ? 1f : -1f;

        /// <summary>One frame.</summary>
        public void Step(float dt, in SkateWorld world)
        {
            News.Clear();
            if (dt <= 0f) return;
            for (int i = 0; i < Players.Length; i++) Players[i].JustMadeWay = false;
            int steps = Math.Max(1, (int)MathF.Ceiling(dt / LongestStep));
            for (int i = 0; i < steps; i++) Advance(dt / steps, world);
        }

        /// <summary>Knocked over by the rider, off at (vx, vz): whoever had the puck loses it.</summary>
        public void Knock(int player, float vx, float vz)
        {
            Players[player].Body.Knock(vx, vz);
            Players[player].Do(HockeyAct.Play);
            Lose(player, vx * 1.2f, vz * 1.2f);
        }

        /// <summary>Nudged by the rider.</summary>
        public void Bump(int player, float ax, float az)
        {
            Players[player].Body.Bump(ax, az);
            Lose(player, ax * 2f, az * 2f);
        }

        /// <summary>
        /// The rider's board from (ax, az) to (bx, bz) this frame, going (vx, vz): sends the puck off when it
        /// comes near it. True when it did.
        /// </summary>
        public bool Kick(float ax, float az, float bx, float bz, float vx, float vz)
        {
            float speed = MathF.Sqrt(vx * vx + vz * vz);
            if (PuckInNet || _phase != Phase.Play || _kickAgain > 0f || speed < 2f) return false;
            float dx = bx - ax, dz = bz - az, step2 = dx * dx + dz * dz;
            float t = step2 > 1e-8f ? SkaterRules.Clamp01(((PuckX - ax) * dx + (PuckZ - az) * dz) / step2) : 1f;
            float x = PuckX - (ax + dx * t), z = PuckZ - (az + dz * t);
            if (x * x + z * z > HockeyRules.KickReach * HockeyRules.KickReach) return false;

            // On with the board, and a little off to the side it was met on
            float off = SkaterRules.Clamp(x * vz - z * vx, -speed, speed) / speed * 0.22f;
            float pace = SkaterRules.Clamp(speed * HockeyRules.KickShare, HockeyRules.KickLeast, HockeyRules.KickMost);
            float ux = vx / speed, uz = vz / speed;
            AimForGoal(ref ux, ref uz, ref off);
            Release((ux + uz * off) * pace, (uz - ux * off) * pace, Carrier);
            _riders = true;
            _kickAgain = 0.5f;
            News.Add(new HockeyNews(HockeyMoment.Kick, -1, -1, true));
            return true;
        }

        // A kick that would go near a goal goes for its mouth: a lucky bounce, up to KickHelp of it
        private void AimForGoal(ref float ux, ref float uz, ref float off)
        {
            float line = uz >= 0f ? HockeyRules.GoalLine : -HockeyRules.GoalLine;
            // Where the goalie of that end is not
            float keeper = Players[uz >= 0f ? 2 * _perTeam + 1 : _perTeam].Body.X;
            float dx = (keeper >= 0f ? -1f : 1f) * (HockeyRules.GoalHalfWidth - 0.3f) - PuckX, dz = line - PuckZ;
            if (Math.Abs(uz) < 0.3f || dz * uz < 3f) return;
            float turn = SkaterRules.Wrap(MathF.Atan2(dx, dz) - MathF.Atan2(ux, uz));
            if (Math.Abs(turn) > HockeyRules.KickHelp) return;
            float a = MathF.Atan2(ux, uz) + turn;
            ux = MathF.Sin(a);
            uz = MathF.Cos(a);
            off *= 0.12f;
        }

        private void Advance(float dt, in SkateWorld world)
        {
            _phaseTime += dt;
            _kickAgain = Math.Max(0f, _kickAgain - dt);
            IsScared = world.Beast && Math.Abs(world.BeastX) < 45f && Math.Abs(world.BeastZ) < 60f;

            _think -= dt;
            if (_think <= 0f)
            {
                _think = 0.18f;
                Think();
            }
            switch (_phase)
            {
                case Phase.Play:
                    if (!IsScared) PlayPuck(dt);
                    break;
                case Phase.Cheer:
                    if (_phaseTime >= CheerSeconds)
                    {
                        SetPhase(Phase.LineUp);
                        for (int i = 0; i < Players.Length; i++) Players[i].Do(HockeyAct.Play);
                        PuckInNet = false;
                        PuckX = PuckZ = PuckVX = PuckVZ = 0f;
                        FaceOffPlaces(false);
                    }
                    break;
                case Phase.LineUp:
                    if (_phaseTime >= LineUpSeconds || (_phaseTime > 1f && AllInPlace())) DropPuck();
                    break;
            }

            for (int i = 0; i < Players.Length; i++) Move(i, dt, world);
            Separate();
            MovePuck(dt);
        }

        private void SetPhase(Phase phase)
        {
            _phase = phase;
            _phaseTime = 0f;
        }

        #region The players

        // Who goes where, a few times a second
        private void Think()
        {
            if (_phase != Phase.Play) return;
            for (int team = 0; team < 2; team++)
            {
                float ahead = Forward(team), ownGoal = -ahead * HockeyRules.GoalLine, theirGoal = -ownGoal;
                bool ours = Carrier >= 0 && Players[Carrier].Team == team;
                bool coming = Carrier < 0 && _receiver >= 0 && Players[_receiver].Team == team;
                int chaser = ours ? -1 : coming ? _receiver : Nearest(team, PuckX + PuckVX * 0.45f, PuckZ + PuckVZ * 0.45f);

                for (int slot = 0; slot < _perTeam; slot++)
                {
                    int i = team * (_perTeam + 1) + slot;
                    HockeyPlayer p = Players[i];
                    p.Chases = i == chaser;
                    p.TargetPace = SkatePace;
                    if (i == Carrier) CarryOn(p, theirGoal, ahead);
                    else if (i == chaser)
                    {
                        // To where it will be
                        float lead = Math.Min(0.6f, Distance(p, PuckX, PuckZ) / 9f);
                        Aim(p, PuckX + PuckVX * lead, PuckZ + PuckVZ * lead);
                    }
                    else if (ours || coming) Support(p, ahead);
                    else Mark(p, slot, ownGoal, chaser);
                }

                Tend(Players[team * (_perTeam + 1) + _perTeam], ownGoal, ahead);
            }
        }

        // The one with the puck: for the goal, swinging out round whoever is in the way
        private void CarryOn(HockeyPlayer p, float theirGoal, float ahead)
        {
            p.TargetPace = CarryPace;
            float x = p.Body.X * 0.55f, z = theirGoal - ahead * 5.5f;
            int near = NearestFoe(p, out float gap);
            if (near >= 0 && gap < 4.5f && (Players[near].Body.Z - p.Body.Z) * ahead > -0.5f)
            {
                float side = p.Body.X - Players[near].Body.X >= 0f ? 1f : -1f;
                if (Math.Abs(p.Body.X + side * 3f) > WallX - 1f) side = -side;
                x = p.Body.X + side * 4f;
                z = p.Body.Z + ahead * 4f;
            }
            Aim(p, x, z);
        }

        // Free for a pass: one up ahead on the far side, one behind on the near
        private void Support(HockeyPlayer p, float ahead)
        {
            float cx = Carrier >= 0 ? Players[Carrier].Body.X : PuckX, cz = Carrier >= 0 ? Players[Carrier].Body.Z : PuckZ;
            bool first = p.Slot == LowestFree(p.Team);
            float side = cx >= 0f ? -1f : 1f;
            float x = first ? side * 6.5f : -side * 4.5f, z = cz + ahead * (first ? 6.5f : -4.5f);
            float most = HockeyRules.GoalLine - 5f;
            z = SkaterRules.Clamp(z, -most, most);
            // Never still
            x += 1.6f * MathF.Sin(_phaseTime * 1.3f + p.Slot * 2f);
            z += 1.2f * MathF.Cos(_phaseTime * 1.7f + p.Slot);
            Aim(p, x, z);
        }

        // Between one of theirs and the goal
        private void Mark(HockeyPlayer p, int slot, float ownGoal, int chaser)
        {
            int nth = chaser >= 0 && slot > Players[chaser].Slot ? slot - 1 : slot, foe = -1;
            for (int i = 0; i < Players.Length; i++)
            {
                if (Players[i].Team == p.Team || Players[i].Keeper || i == Carrier) continue;
                if (nth-- == 0)
                {
                    foe = i;
                    break;
                }
            }
            if (foe < 0)
            {
                Aim(p, PuckX * 0.4f, ownGoal * 0.6f);
                return;
            }
            SkateBody f = Players[foe].Body;
            Aim(p, f.X + (0f - f.X) * 0.25f, f.Z + (ownGoal - f.Z) * 0.25f);
        }

        // The goalie: on the line from the puck to the goal, a step out of it
        private void Tend(HockeyPlayer p, float ownGoal, float ahead)
        {
            float dz = Math.Max(0.5f, Math.Abs(PuckZ - ownGoal)), out1 = 0.75f;
            float x = PuckX * out1 / (dz + out1) * 1.25f;
            // A shot on its way: to where it comes in
            if (_shot && _loose > KeeperSees && Carrier < 0 && PuckVZ * ahead < -4f)
            {
                float t = (ownGoal + ahead * out1 - PuckZ) / PuckVZ;
                if (t > 0f && t < 2f) x = PuckX + PuckVX * t;
            }
            p.TargetPace = KeeperPace;
            Aim(p, SkaterRules.Clamp(x, -0.85f, 0.85f), ownGoal + ahead * out1);
        }

        private void Aim(HockeyPlayer p, float x, float z)
        {
            p.TargetX = SkaterRules.Clamp(x, -WallX + 0.8f, WallX - 0.8f);
            p.TargetZ = SkaterRules.Clamp(z, -WallZ + 1f, WallZ - 1f);
        }

        private void Move(int index, float dt, in SkateWorld world)
        {
            HockeyPlayer p = Players[index];
            SkateBody b = p.Body;
            p.ActTime += dt;
            p.NoPuck = Math.Max(0f, p.NoPuck - dt);
            if (b.StepFall(dt))
            {
                Contain(b, true);
                return;
            }

            float tx = p.TargetX, tz = p.TargetZ, pace = p.TargetPace;
            if (_phase == Phase.Cheer)
            {
                // The ones who scored come together, the others drift
                bool won = p.Team == _scorers;
                pace = won && !p.Keeper ? 3.2f : 1f;
                if (won && !p.Keeper && _shooter >= 0)
                {
                    float a = p.Slot * 2.1f + _phaseTime;
                    tx = Players[_shooter].Body.X + 1.1f * MathF.Cos(a);
                    tz = Players[_shooter].Body.Z + 1.1f * MathF.Sin(a);
                }
            }
            else if (IsScared && !p.Keeper)
            {
                // Off to the side the beast is not on
                if (p.Act != HockeyAct.Flee) p.Do(HockeyAct.Flee);
                float side = b.X >= world.BeastX ? 1f : -1f;
                tx = side * (WallX - 1f - p.Slot);
                tz = b.Z + (b.Z >= world.BeastZ ? 5f : -5f);
                pace = FleePace;
            }
            else if (p.Act == HockeyAct.Flee) p.Do(HockeyAct.Play);

            MakeWay(p, index, dt, world, ref tx, ref tz, ref pace);

            // Skate there, easing up on the way in
            float dx = tx - b.X, dz = tz - b.Z, gap = MathF.Sqrt(dx * dx + dz * dz);
            float want = Math.Min(pace, gap * 2.4f), vx = 0f, vz = 0f;
            if (gap > 0.02f)
            {
                vx = dx / gap * want;
                vz = dz / gap * want;
            }
            float ax = vx - b.VX, az = vz - b.VZ, change = MathF.Sqrt(ax * ax + az * az), most = (p.Keeper ? 16f : 9f) * dt;
            if (change > most)
            {
                ax *= most / change;
                az *= most / change;
            }
            b.VX += ax;
            b.VZ += az;
            float turnBefore = b.Yaw;
            b.X += b.VX * dt;
            b.Z += b.VZ * dt;
            Contain(b, false);
            float speed = b.Speed;
            b.Skated += speed * dt;

            // A goalie faces the puck, and so does anybody who is nearly still
            float face = p.Keeper || speed < 1.4f ? MathF.Atan2(PuckX - b.X, PuckZ - b.Z) : MathF.Atan2(b.VX, b.VZ);
            if (p.Keeper) face = SkaterRules.Wrap((p.Team == 0 ? 0f : MathF.PI) + SkaterRules.Clamp(SkaterRules.Wrap(face - (p.Team == 0 ? 0f : MathF.PI)), -0.9f, 0.9f));
            if ((p.Act == HockeyAct.Shoot || p.Act == HockeyAct.Pass) && p.ActTime < 0.45f) face = _shotTo;
            b.Yaw = SkaterRules.TurnToward(b.Yaw, face, (p.Keeper ? 6f : 7.5f) * dt);
            float rate = SkaterRules.Wrap(b.Yaw - turnBefore) / Math.Max(1e-4f, dt);
            b.Lean = SkaterRules.Toward(b.Lean, p.Keeper ? 0f : SkaterRules.Clamp(MathF.Atan(speed * rate / 9.81f) * 0.8f, -0.42f, 0.42f), dt * 3f);

            if ((p.Act == HockeyAct.Pass || p.Act == HockeyAct.Shoot) && p.ActTime > 0.7f) p.Do(HockeyAct.Play);
            if (p.Act == HockeyAct.Save && p.ActTime > 0.9f) p.Do(HockeyAct.Play);
        }

        private static float LaneOf(Difficulty difficulty)
        {
            switch (difficulty)
            {
                case Difficulty.Easy: return LaneEasy;
                case Difficulty.Hard: return LaneHard;
                case Difficulty.Extreme: return LaneExtreme;
                default: return LaneNormal;
            }
        }

        // Out of the rider's line, to the side they are on already: all but the ones who only have eyes for the puck
        private void MakeWay(HockeyPlayer p, int index, float dt, in SkateWorld world, ref float tx, ref float tz, ref float pace)
        {
            bool kind = world.Towing || world.Difficulty == Difficulty.Easy;
            float half = kind ? LaneEasy : LaneOf(world.Difficulty);
            bool busy = !kind && (index == Carrier || p.Chases);
            if (!world.Riding || p.Keeper || busy || IsScared
                || !SkaterRules.ComingMyWay(world.RiderX - p.Body.X, world.RiderZ - p.Body.Z, world.RiderVX, world.RiderVZ, half, SeeLead, out float miss))
            {
                p.Away = Math.Max(0f, p.Away - dt);
                return;
            }
            if (p.Away <= 0f) p.JustMadeWay = true;
            p.Away = 1f;
            float speed = MathF.Sqrt(world.RiderVX * world.RiderVX + world.RiderVZ * world.RiderVZ);
            float side = miss >= 0f ? 1f : -1f, step = (half + 1.2f - Math.Abs(miss)) * side;
            // No room that way: the other
            float x = p.Body.X + world.RiderVZ / speed * step;
            if (Math.Abs(x) > WallX - 0.5f) step = -(half + 1.2f + Math.Abs(miss)) * side;
            tx = p.Body.X + world.RiderVZ / speed * step * 1.6f;
            tz = p.Body.Z - world.RiderVX / speed * step * 1.6f;
            pace = FleePace;
        }

        private static void Contain(SkateBody b, bool sliding)
        {
            const float x = WallX - 0.3f, z = WallZ;
            if (Math.Abs(b.X) > x)
            {
                b.X = Math.Sign(b.X) * x;
                if (b.VX * b.X > 0f) b.VX *= sliding ? -0.3f : 0f;
            }
            if (Math.Abs(b.Z) > z)
            {
                b.Z = Math.Sign(b.Z) * z;
                if (b.VZ * b.Z > 0f) b.VZ *= sliding ? -0.3f : 0f;
            }

            // Not through a goal
            float past = Math.Abs(b.Z) - HockeyRules.GoalLine;
            if (past > -0.35f && past < HockeyRules.GoalDepth + 0.35f && Math.Abs(b.X) < HockeyRules.GoalHalfWidth + 0.4f)
            {
                float toSide = HockeyRules.GoalHalfWidth + 0.4f - Math.Abs(b.X), toFront = past + 0.35f, toBack = HockeyRules.GoalDepth + 0.35f - past;
                float end = Math.Sign(b.Z);
                if (toFront <= toSide && toFront <= toBack) b.Z = end * (HockeyRules.GoalLine - 0.35f);
                else if (toSide <= toBack) b.X = (b.X >= 0f ? 1f : -1f) * (HockeyRules.GoalHalfWidth + 0.4f);
                else b.Z = end * (HockeyRules.GoalLine + HockeyRules.GoalDepth + 0.35f);
            }
        }

        private void Separate()
        {
            for (int i = 0; i < Players.Length; i++)
            {
                SkateBody a = Players[i].Body;
                for (int j = i + 1; j < Players.Length; j++)
                {
                    SkateBody b = Players[j].Body;
                    float dx = b.X - a.X, dz = b.Z - a.Z, d2 = dx * dx + dz * dz;
                    if (d2 >= Apart * Apart) continue;
                    float d = MathF.Sqrt(d2), push = (Apart - d) * 0.2f;
                    if (d < 1e-3f)
                    {
                        dx = 1f;
                        d = 1f;
                    }
                    float ka = Players[i].Keeper || a.IsDown ? 0f : 1f, kb = Players[j].Keeper || b.IsDown ? 0f : 1f;
                    a.X -= dx / d * push * ka;
                    a.Z -= dz / d * push * ka;
                    b.X += dx / d * push * kb;
                    b.Z += dz / d * push * kb;
                }
            }
        }

        private int Nearest(int team, float x, float z)
        {
            int best = -1;
            float bestAt = float.MaxValue;
            for (int slot = 0; slot < _perTeam; slot++)
            {
                int i = team * (_perTeam + 1) + slot;
                if (!Players[i].Body.InControl) continue;
                float d = Distance(Players[i], x, z) - (Players[i].Chases ? 0.8f : 0f);
                if (d < bestAt)
                {
                    bestAt = d;
                    best = i;
                }
            }
            return best;
        }

        private int NearestFoe(HockeyPlayer p, out float gap)
        {
            int best = -1;
            gap = float.MaxValue;
            for (int i = 0; i < Players.Length; i++)
            {
                if (Players[i].Team == p.Team || Players[i].Keeper || Players[i].Body.IsDown) continue;
                float d = Distance(Players[i], p.Body.X, p.Body.Z);
                if (d < gap)
                {
                    gap = d;
                    best = i;
                }
            }
            return best;
        }

        // The first of a team without the puck
        private int LowestFree(int team)
        {
            for (int slot = 0; slot < _perTeam; slot++)
            {
                int i = team * (_perTeam + 1) + slot;
                if (i != Carrier && i != _receiver) return slot;
            }
            return 0;
        }

        private static float Distance(HockeyPlayer p, float x, float z)
        {
            float dx = p.Body.X - x, dz = p.Body.Z - z;
            return MathF.Sqrt(dx * dx + dz * dz);
        }

        // Round the ring for a face-off; at once, or as somewhere to skate to
        private void FaceOffPlaces(bool now)
        {
            for (int i = 0; i < Players.Length; i++)
            {
                HockeyPlayer p = Players[i];
                float ahead = Forward(p.Team);
                float x = p.Keeper || p.Slot == 0 ? 0f : p.Slot == 1 ? -5f * ahead : 5f * ahead;
                float z = p.Keeper ? -ahead * (HockeyRules.GoalLine - 0.75f) : p.Slot == 0 ? -ahead * 1.15f : -ahead * 3.4f;
                p.TargetX = x;
                p.TargetZ = z;
                p.TargetPace = SkatePace * 0.8f;
                if (now) p.Body.Place(x, z, ahead > 0f ? 0f : MathF.PI);
            }
        }

        private bool AllInPlace()
        {
            for (int i = 0; i < Players.Length; i++)
            {
                if (!Players[i].Body.InControl || Distance(Players[i], Players[i].TargetX, Players[i].TargetZ) > 0.8f) return false;
            }
            return true;
        }

        #endregion

        #region The puck

        private void DropPuck()
        {
            SetPhase(Phase.Play);
            News.Add(new HockeyNews(HockeyMoment.FaceOff, -1, -1));
            PuckX = PuckZ = 0f;
            PuckVX = _random.Range(-3f, 3f);
            PuckVZ = _random.Range(-1.5f, 1.5f);
            Carrier = _receiver = -1;
            _shot = _riders = false;
            _loose = 0f;
            _think = 0f;
        }

        // Carrying, passing and shooting
        private void PlayPuck(float dt)
        {
            if (Carrier < 0)
            {
                // Nobody has found it for a while: anybody may have it
                _loose += dt;
                if (_loose > 1.2f) _receiver = -1;
                return;
            }

            _loose = 0f;
            HockeyPlayer p = Players[Carrier];
            if (!p.Body.InControl)
            {
                Lose(Carrier, p.Body.VX, p.Body.VZ);
                return;
            }

            if (_nextShoot == Carrier)
            {
                _wind -= dt;
                if (_wind <= 0f) Shoot(p);
                return;
            }

            _hold -= dt;
            float ahead = Forward(p.Team), toGoal = (ahead * HockeyRules.GoalLine - p.Body.Z) * ahead;
            float angle = Math.Abs(p.Body.X) / Math.Max(1f, toGoal);
            if (!p.Keeper && toGoal > 2.5f && toGoal < 14f && angle < 1f && (_hold < 1.1f || toGoal < 6f))
            {
                _nextShoot = Carrier;
                _wind = WindUp;
                _shotTo = MathF.Atan2(-p.Body.X, ahead * HockeyRules.GoalLine - p.Body.Z);
                p.Do(HockeyAct.Shoot);
                return;
            }

            // Somebody pokes at it
            int foe = NearestFoe(p, out float gap);
            if (foe >= 0 && gap < 1.35f && Players[foe].NoPuck <= 0f && !p.Keeper)
            {
                p.Poke += dt;
                if (p.Poke > 0.55f)
                {
                    p.Poke = 0f;
                    if (_random.Next() < 0.5f)
                    {
                        News.Add(new HockeyNews(HockeyMoment.Steal, foe, Players[foe].Team));
                        float a = _random.Range(-1.2f, 1.2f) + Players[foe].Body.Yaw;
                        Release(MathF.Sin(a) * 4f, MathF.Cos(a) * 4f, Carrier);
                        return;
                    }
                }
            }
            else p.Poke = 0f;

            if (_hold <= 0f || (gap < 1.7f && _hold < 0.8f)) Pass(p, ahead);
        }

        private void Pass(HockeyPlayer p, float ahead)
        {
            int from = Carrier, best = -1;
            float bestScore = p.Keeper ? -100f : 0.2f;
            for (int slot = 0; slot < _perTeam; slot++)
            {
                int i = p.Team * (_perTeam + 1) + slot;
                if (i == from || !Players[i].Body.InControl) continue;
                float d = Distance(Players[i], p.Body.X, p.Body.Z);
                if (d < 2.5f || d > 20f) continue;
                float score = Math.Min(2.5f, LaneClear(p, i)) + 0.14f * (Players[i].Body.Z - p.Body.Z) * ahead - 0.03f * d + 0.6f * _random.Next();
                if (score > bestScore)
                {
                    bestScore = score;
                    best = i;
                }
            }
            if (best < 0)
            {
                _hold = 0.45f;
                return;
            }

            SkateBody to = Players[best].Body;
            float t = Distance(Players[best], PuckX, PuckZ) / PassPace;
            float x = to.X + to.VX * t * 0.9f + _random.Range(-0.5f, 0.5f), z = to.Z + to.VZ * t * 0.9f + _random.Range(-0.5f, 0.5f);
            x = SkaterRules.Clamp(x, -WallX + 1f, WallX - 1f);
            float dx = x - PuckX, dz = z - PuckZ, gap = Math.Max(0.5f, MathF.Sqrt(dx * dx + dz * dz));
            _shotTo = MathF.Atan2(dx, dz);
            float pace = SkaterRules.Clamp(7.5f + gap * 0.3f, 7.5f, PassPace + 1.5f);
            Release(dx / gap * pace, dz / gap * pace, from);
            _receiver = best;
            p.Do(HockeyAct.Pass);
            News.Add(new HockeyNews(HockeyMoment.Pass, from, p.Team));
        }

        // How far the nearest of theirs is from the line of a pass (m)
        private float LaneClear(HockeyPlayer from, int to)
        {
            SkateBody t = Players[to].Body;
            float dx = t.X - from.Body.X, dz = t.Z - from.Body.Z, d2 = dx * dx + dz * dz, clear = 9f;
            for (int i = 0; i < Players.Length; i++)
            {
                if (Players[i].Team == from.Team) continue;
                float ox = Players[i].Body.X - from.Body.X, oz = Players[i].Body.Z - from.Body.Z;
                float along = SkaterRules.Clamp((ox * dx + oz * dz) / d2, 0.1f, 1f);
                float x = ox - dx * along, z = oz - dz * along;
                clear = Math.Min(clear, MathF.Sqrt(x * x + z * z));
            }
            return clear;
        }

        private void Shoot(HockeyPlayer p)
        {
            int from = Carrier;
            _nextShoot = -1;
            float ahead = Forward(p.Team), goal = ahead * HockeyRules.GoalLine;
            // For a corner, more or less
            float corner = _random.Next() < 0.5f ? -1f : 1f;
            float x = corner * HockeyRules.GoalHalfWidth * _random.Range(0.35f, 1.12f);
            float dx = x - PuckX, dz = goal - PuckZ, gap = Math.Max(0.5f, MathF.Sqrt(dx * dx + dz * dz));
            float pace = ShotPace * _random.Range(0.85f, 1.05f);
            _shooter = from;
            Release(dx / gap * pace, dz / gap * pace, from);
            _shot = true;
            News.Add(new HockeyNews(HockeyMoment.Shot, from, p.Team));
        }

        // Off the stick (or the board): the one who had it leaves it be for a moment
        private void Release(float vx, float vz, int from)
        {
            if (from >= 0) Players[from].NoPuck = 0.55f;
            PuckVX = vx;
            PuckVZ = vz;
            Carrier = _receiver = _nextShoot = -1;
            _shot = _riders = false;
            _loose = 0f;
        }

        private void Lose(int player, float vx, float vz)
        {
            Players[player].NoPuck = 1f;
            if (Carrier != player) return;
            Release(SkaterRules.Clamp(vx, -9f, 9f), SkaterRules.Clamp(vz, -9f, 9f), player);
        }

        /// <summary>Where a player's blade rests on the ice: a stride ahead, on the right.</summary>
        public static void BladeOf(SkateBody b, float ahead, float right, out float x, out float z)
        {
            float s = MathF.Sin(b.Yaw), c = MathF.Cos(b.Yaw);
            x = b.X + s * ahead + c * right;
            z = b.Z + c * ahead - s * right;
        }

        private void MovePuck(float dt)
        {
            if (PuckInNet)
            {
                // It lies in the net
                PuckVX *= 1f - Math.Min(1f, 9f * dt);
                PuckVZ *= 1f - Math.Min(1f, 9f * dt);
                PuckX = SkaterRules.Clamp(PuckX + PuckVX * dt, -HockeyRules.GoalHalfWidth + 0.2f, HockeyRules.GoalHalfWidth - 0.2f);
                float inNet = Math.Min(Math.Abs(PuckZ + PuckVZ * dt), HockeyRules.GoalLine + HockeyRules.GoalDepth - 0.25f);
                PuckZ = Math.Sign(PuckZ) * inNet;
                return;
            }

            if (Carrier >= 0)
            {
                // On the stick, from one side to the other
                HockeyPlayer p = Players[Carrier];
                float side = 0.16f + 0.24f * MathF.Sin(p.Body.Skated * 1.5f + _phaseTime * 2f);
                BladeOf(p.Body, 1.05f, side, out float x, out float z);
                float k = 1f - MathF.Exp(-16f * dt), nx = PuckX + (x - PuckX) * k, nz = PuckZ + (z - PuckZ) * k;
                // On the stick, but never through a goal's back
                KeepOut(PuckX, PuckZ, ref nx, ref nz, out _);
                PuckVX = (nx - PuckX) / dt;
                PuckVZ = (nz - PuckZ) / dt;
                PuckX = nx;
                PuckZ = nz;
                return;
            }

            float speed = PuckSpeed, slow = Math.Max(0f, speed - (Friction + speed * 0.12f) * dt);
            if (speed > 1e-4f)
            {
                PuckVX *= slow / speed;
                PuckVZ *= slow / speed;
            }
            float fromX = PuckX, fromZ = PuckZ, toX = PuckX + PuckVX * dt, toZ = PuckZ + PuckVZ * dt;

            if (_phase == Phase.Play && !IsScared && TryPlay(fromX, fromZ, ref toX, ref toZ)) return;
            if (_phase == Phase.Play && TryGoal(fromX, fromZ, toX, toZ))
            {
                PuckX = toX;
                PuckZ = toZ;
                return;
            }

            if (KeepOut(fromX, fromZ, ref toX, ref toZ, out bool acrossX))
            {
                if (acrossX) PuckVX *= -0.5f;
                else PuckVZ *= -0.5f;
                _shot = false;
            }
            if (Math.Abs(toX) > WallX)
            {
                toX = Math.Sign(toX) * WallX;
                Wall(true, speed);
            }
            if (Math.Abs(toZ) > WallZ)
            {
                toZ = Math.Sign(toZ) * WallZ;
                Wall(false, speed);
            }
            PuckX = toX;
            PuckZ = toZ;
        }

        private void Wall(bool side, float speed)
        {
            if (side)
            {
                PuckVX *= -0.55f;
                PuckVZ *= 0.85f;
            }
            else
            {
                PuckVZ *= -0.5f;
                PuckVX *= 0.85f;
            }
            _shot = false;
            if (speed > 4f) News.Add(new HockeyNews(HockeyMoment.Boards, -1, -1));
        }

        // Somebody's stick, or a goalie, on the puck's way this step
        private bool TryPlay(float fromX, float fromZ, ref float toX, ref float toZ)
        {
            float speed = PuckSpeed;
            for (int k = 0; k < Players.Length; k++)
            {
                // No side is always asked first
                int i = _lastTeam > 0f ? Players.Length - 1 - k : k;
                HockeyPlayer p = Players[i];
                if (!p.Body.InControl || p.NoPuck > 0f || p.Act == HockeyAct.Flee) continue;
                if (p.Keeper)
                {
                    if (TrySave(p, i, fromZ, toX, toZ, speed)) return true;
                    continue;
                }

                // Shots go by them: only what is slow enough, or meant for them
                BladeOf(p.Body, 0.7f, 0f, out float bx, out float bz);
                float dx = toX - bx, dz = toZ - bz;
                if (dx * dx + dz * dz > Reach * Reach) continue;
                if (_shot && !_riders && Players[i].Team == TeamOf(_shooter)) continue;
                float chance = i == _receiver ? 1f : speed > 13f ? 0.15f : speed > 6f ? 0.45f : 0.95f;
                if (_random.Next() >= chance)
                {
                    p.NoPuck = 0.5f;
                    continue;
                }
                Take(i);
                return true;
            }
            return false;
        }

        private int TeamOf(int player) => player >= 0 ? Players[player].Team : -1;

        private bool TrySave(HockeyPlayer p, int index, float fromZ, float toX, float toZ, float speed)
        {
            float ahead = Forward(p.Team), plane = -ahead * (HockeyRules.GoalLine - 0.6f);
            float off = toX - p.Body.X;

            // Something slow in front of the net is simply taken
            if (speed < 6f)
            {
                if (Math.Abs(off) > 1f || Math.Abs(toZ - p.Body.Z) > 1f) return false;
                Take(index);
                _hold = 0.8f;
                return true;
            }

            // Past the goalie's skates on the way in?
            if (PuckVZ * ahead >= 0f || (fromZ - plane) * ahead < 0f || (toZ - plane) * ahead >= 0f) return false;
            if (Math.Abs(toX) > HockeyRules.GoalHalfWidth + 0.6f) return false;
            p.Do(HockeyAct.Save);
            float right = off * MathF.Cos(p.Body.Yaw);
            p.Lunge = SkaterRules.Clamp(right / 0.8f, -1f, 1f);
            // They did not see the rider's coming
            float reach = _riders ? SaveReach * 0.55f : SaveReach;
            if (Math.Abs(off) > reach) return false;

            News.Add(new HockeyNews(HockeyMoment.Save, index, p.Team));
            p.NoPuck = 0.4f;
            float side = _random.Next() < 0.5f ? -1f : 1f, a = side * _random.Range(0.5f, 1.25f), pace = _random.Range(3.5f, 6.5f);
            PuckX = toX;
            PuckZ = plane + ahead * 0.15f;
            PuckVX = MathF.Sin(a) * pace;
            PuckVZ = MathF.Cos(a) * pace * ahead;
            _shot = _riders = false;
            _receiver = -1;
            return true;
        }

        private void Take(int i)
        {
            Carrier = i;
            _receiver = -1;
            _nextShoot = -1;
            _shot = _riders = false;
            _lastTeam = Players[i].Team == 0 ? 1f : -1f;
            Players[i].Poke = 0f;
            _hold = _random.Range(0.9f, 2f);
            News.Add(new HockeyNews(HockeyMoment.Catch, i, Players[i].Team));
        }

        private bool TryGoal(float fromX, float fromZ, float toX, float toZ)
        {
            for (int end = -1; end <= 1; end += 2)
            {
                float line = end * HockeyRules.GoalLine;
                if ((fromZ - line) * end >= 0f || (toZ - line) * end < 0f) continue;
                float t = (line - fromZ) / (toZ - fromZ), x = fromX + (toX - fromX) * t;
                if (Math.Abs(x) > HockeyRules.GoalHalfWidth - 0.06f) return false;

                // Whoever goes that way has scored
                _scorers = end > 0 ? 0 : 1;
                if (_scorers == 0) Red++;
                else Blue++;
                bool rider = _riders;
                if (rider || TeamOf(_shooter) != _scorers) _shooter = _scorers * (_perTeam + 1);
                PuckInNet = true;
                Carrier = _receiver = -1;
                _shot = _riders = false;
                SetPhase(Phase.Cheer);
                for (int i = 0; i < Players.Length; i++)
                {
                    if (Players[i].Body.IsDown) continue;
                    // The rider's goal is everybody's
                    Players[i].Do(rider || Players[i].Team == _scorers ? HockeyAct.Cheer : HockeyAct.Sigh);
                }
                News.Add(new HockeyNews(HockeyMoment.Goal, rider ? -1 : _shooter, _scorers, rider));
                return true;
            }
            return false;
        }

        // Round a goal, not through its sides or its back; true when it was in the way
        private static bool KeepOut(float fromX, float fromZ, ref float x, ref float z, out bool acrossX)
        {
            const float half = HockeyRules.GoalHalfWidth + 0.12f, front = HockeyRules.GoalLine, back = HockeyRules.GoalLine + HockeyRules.GoalDepth + 0.12f;
            acrossX = false;
            float past = Math.Abs(z);
            if (past <= front || past >= back || Math.Abs(x) >= half) return false;
            float end = Math.Sign(z), was = Math.Abs(fromZ);
            if (Math.Abs(fromX) >= half - 1e-3f)
            {
                x = Math.Sign(fromX) * half;
                acrossX = true;
            }
            else z = end * (was >= back - 1e-3f ? back : front);
            return true;
        }

        #endregion
    }
}
