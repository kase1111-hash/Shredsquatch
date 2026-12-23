using System;
using Shredsquatch.Art;
using Shredsquatch.Npc;

namespace Shredsquatch.Lake.Curling
{
    /// <summary>
    /// Where everybody and everything stands while a game is played, in the sheet's own space (x across, y up
    /// from the ice, z along it): the stones, the Keeper of the ice, the player's broom, and the camera, which
    /// glides from one view to the next. Engine-free; makes no garbage.
    /// </summary>
    public sealed class CurlingStage
    {
        // The Keeper's throw, in seconds of KeeperReady: down, the stone drawn back, and the push
        private const float DownFrom = 0.35f, DownTo = 0.95f, PushFrom = 1.65f, DrawnBack = 0.55f;

        /// <summary>The stone is this far ahead of the Keeper's feet when the Keeper's hand is on it.</summary>
        public const float StoneAhead = 0.80f;

        // Where the Keeper watches the player throw from, and where everyone looks at the score from
        private static readonly Vec3 BesideThrower = new Vec3(-1.75f, 0f, 8.2f);
        private static readonly Vec3 BesideHouse = new Vec3(-2.95f, 0f, 26.6f);

        /// <summary>Before anyone plays, the Keeper waits this far from the sheet's middle, on the side the riders come down (ApronSide).</summary>
        public const float WaitsX = 3.1f, WaitsZ = 0.6f;

        // The Keeper waves at a rider this near (m)
        private const float WavesWithin = 90f;

        // The card is read from here, on the same side: the Keeper, and the sheet running away behind
        private static readonly Vec3 CardEye = new Vec3(4.9f, 1.7f, -3.2f), CardLook = new Vec3(2.0f, 1.05f, 3.4f);

        // The card lies over the right of a wide picture and the foot of a tall one: the view turns this far (m, where it
        // looks) to have the Keeper beside it or above it
        private const float CardBeside = 1.75f, CardAbove = 1.3f;

        // The camera eases to where it should be: most of the way in this many seconds
        private const float GlideSeconds = 0.28f;

        // ...and never faster than this (m/s)
        private const float FastestGlide = 30f;

        private Vec3 _eye, _look;
        private float _view = 50f;
        private bool _placed;
        private float _broomSwing;
        private float _broomShown;
        private float _drawn;

        /// <summary>Which side of the sheet the mat is on: +1 or -1 (the lake may lie either way round).</summary>
        public int ApronSide = 1;

        // ---- The Keeper

        public Vec3 KeeperAt { get; private set; }

        /// <summary>The way the Keeper faces: radians round from down the sheet, + to the right.</summary>
        public float KeeperYaw { get; private set; }

        /// <summary>0 upright with the broom, 1 down in the lunge with a hand on a stone.</summary>
        public float KeeperLunge { get; private set; }

        /// <summary>0-1: both arms up.</summary>
        public float KeeperCheer { get; private set; }

        /// <summary>0-1: one arm up, waving.</summary>
        public float KeeperWave { get; private set; }

        // ---- The player's things

        /// <summary>Where the stone about to be thrown stands (the Keeper's or the player's), and whether there is one.</summary>
        public Vec3 HeldStone { get; private set; }
        public bool HasHeldStone { get; private set; }

        /// <summary>The broom's head on the ice, how far it leans over (radians), and whether it is out at all.</summary>
        public Vec3 BroomAt { get; private set; }
        public float BroomLean { get; private set; }
        public bool BroomOut => _broomShown > 0.01f;

        // ---- The camera

        public Vec3 Eye => _eye;
        public Vec3 Look => _look;
        public float FieldOfView => _view;

        /// <summary>The next step puts the camera where it belongs without gliding there.</summary>
        public void Cut() => _placed = false;

        /// <summary>Begin the glide from here: where the rider's own view is.</summary>
        public void From(Vec3 eye, Vec3 look, float fieldOfView)
        {
            _eye = eye;
            _look = look;
            _view = fieldOfView;
            _placed = true;
        }

        public void Step(CurlingGame game, float seconds, bool tall)
        {
            PlaceHeldStone(game, seconds);
            PlaceKeeper(game, seconds);
            PlaceBroom(game, seconds);
            PlaceCamera(game, seconds, tall);
        }

        /// <summary>
        /// Nobody plays: the Keeper stands by the sheet on the side the riders come down, turned to the rider, and
        /// waves at one who is near enough to see it.
        /// </summary>
        public void Idle(float riderX, float riderZ, float seconds)
        {
            HasHeldStone = false;
            KeeperAt = new Vec3(ApronSide * WaitsX, 0f, WaitsZ);
            float dx = riderX - KeeperAt.X, dz = riderZ - KeeperAt.Z;
            KeeperYaw = MathF.Atan2(dx, dz);
            KeeperLunge = 0f;
            KeeperCheer = 0f;
            float wave = dx * dx + dz * dz < WavesWithin * WavesWithin ? 1f : 0f;
            KeeperWave = NpcMath.Lerp(KeeperWave, wave, 1f - MathF.Exp(-seconds * 6f));
            _broomShown = 0f;
        }

        private void PlaceHeldStone(CurlingGame game, float seconds)
        {
            HasHeldStone = true;
            switch (game.Phase)
            {
                case CurlingPhase.KeeperReady:
                    HeldStone = new Vec3(0f, 0f, CurlingRink.ReleaseZ - DrawnBack * KeeperDraw(game.InPhase));
                    break;
                case CurlingPhase.Card:
                case CurlingPhase.Aim:
                case CurlingPhase.Weight:
                    // The player's stone is drawn back as the bar fills, like a slingshot
                    float draw = game.Phase == CurlingPhase.Weight ? game.Bar * 0.7f : 0f;
                    _drawn = NpcMath.Lerp(_drawn, draw, 1f - MathF.Exp(-seconds * 18f));
                    HeldStone = new Vec3(-MathF.Sin(game.Aim) * _drawn, 0f, CurlingRink.ReleaseZ - MathF.Cos(game.Aim) * _drawn);
                    break;
                default:
                    HasHeldStone = false;
                    _drawn = 0f;
                    break;
            }
        }

        // 0 with the stone on the line, 1 drawn right back, and forward again to the line as it is let go
        private static float KeeperDraw(float t)
        {
            if (t < DownTo) return 0f;
            if (t < PushFrom) return Ease((t - DownTo) / (PushFrom - DownTo));
            float push = NpcMath.Clamp01((t - PushFrom) / (CurlingGame.KeeperReadySeconds - PushFrom));
            return 1f - push * push;
        }

        private void PlaceKeeper(CurlingGame game, float seconds)
        {
            float cheer = 0f, wave = 0f, lunge = 0f;
            switch (game.Phase)
            {
                case CurlingPhase.KeeperReady:
                    lunge = Ease((game.InPhase - DownFrom) / (DownTo - DownFrom));
                    KeeperAt = new Vec3(-0.10f, 0f, HeldStone.Z - StoneAhead);
                    KeeperYaw = 0f;
                    break;
                case CurlingPhase.KeeperSlide:
                    // On a little way behind the stone, and up again
                    float t = game.InPhase;
                    lunge = 1f - Ease((t - 0.9f) / 0.7f);
                    KeeperAt = new Vec3(-0.10f, 0f, CurlingRink.ReleaseZ - StoneAhead + 0.9f * Ease(t / 1.1f));
                    KeeperYaw = 0f;
                    break;
                case CurlingPhase.Aim:
                case CurlingPhase.Weight:
                case CurlingPhase.Slide:
                    Stand(BesideThrower, 0f, CurlingRink.ReleaseZ);
                    break;
                case CurlingPhase.Settle:
                    // Seen from over the rings, whoever threw: nobody is on the sheet
                    Stand(BesideHouse, 0f, CurlingRink.TeeZ);
                    break;
                case CurlingPhase.Result:
                    Stand(BesideHouse, 0.6f, CurlingRink.TeeZ - 5f);
                    float up = Ease(game.InPhase / 0.4f);
                    // A cheer for whoever won: the Keeper is glad of the company
                    if (game.InPhase < 4f) cheer = up;
                    else wave = 1f;
                    break;
                default:
                    KeeperAt = new Vec3(ApronSide * WaitsX, 0f, WaitsZ);
                    KeeperYaw = MathF.Atan2(ApronSide * (CardEye.X - WaitsX), CardEye.Z - WaitsZ);
                    wave = game.Phase == CurlingPhase.Card && game.InPhase < 2.5f ? 1f : 0f;
                    break;
            }

            KeeperLunge = lunge;
            KeeperCheer = NpcMath.Lerp(KeeperCheer, cheer, 1f - MathF.Exp(-seconds * 10f));
            KeeperWave = NpcMath.Lerp(KeeperWave, wave, 1f - MathF.Exp(-seconds * 8f));
        }

        private void Stand(Vec3 at, float lookX, float lookZ)
        {
            KeeperAt = at;
            KeeperYaw = MathF.Atan2(lookX - at.X, lookZ - at.Z);
        }

        private void PlaceBroom(CurlingGame game, float seconds)
        {
            bool sliding = game.Phase == CurlingPhase.Slide && game.LastStone.State == CurlingStoneState.Moving;
            _broomShown = NpcMath.Lerp(_broomShown, sliding ? 1f : 0f, 1f - MathF.Exp(-seconds * 9f));
            if (!sliding)
            {
                BroomAt = new Vec3(BroomAt.X, 0.35f * (1f - _broomShown), BroomAt.Z);
                return;
            }

            CurlingStone stone = game.LastStone;
            float speed = MathF.Max(stone.Speed, 0.01f);
            float ux = stone.VelocityX / speed, uz = stone.VelocityZ / speed;

            // Held up beside the stone's way until it sweeps, then to and fro across it
            float side = 0.42f, up = 0.22f;
            if (game.Sweeping)
            {
                _broomSwing += seconds * 17f;
                side = 0.24f * MathF.Sin(_broomSwing);
                up = 0f;
            }
            const float ahead = 0.62f;
            var to = new Vec3(stone.X + ux * ahead + uz * side, up, stone.Z + uz * ahead - ux * side);
            float follow = _broomShown < 0.05f ? 1f : 1f - MathF.Exp(-seconds * 30f);
            BroomAt = Vec3.Lerp(BroomAt, to, follow);
            BroomLean = 0.5f - 0.35f * (BroomAt.X - stone.X);
        }

        private void PlaceCamera(CurlingGame game, float seconds, bool tall)
        {
            Vec3 eye, look;
            float view = tall ? 62f : 48f;
            float glide = GlideSeconds;
            CurlingStone last = game.LastStone;
            switch (game.Phase)
            {
                case CurlingPhase.Card:
                    eye = new Vec3(ApronSide * CardEye.X, CardEye.Y, CardEye.Z);
                    look = new Vec3(ApronSide * CardLook.X, CardLook.Y, CardLook.Z);
                    if (tall)
                    {
                        look = new Vec3(look.X, look.Y - CardAbove, look.Z);
                    }
                    else
                    {
                        float dx = look.X - eye.X, dz = look.Z - eye.Z, away = MathF.Sqrt(dx * dx + dz * dz);
                        look = new Vec3(look.X + CardBeside * dz / away, look.Y, look.Z - CardBeside * dx / away);
                    }
                    glide = 0.55f;
                    break;
                case CurlingPhase.KeeperReady:
                    // From the side, to see who throws, and in behind the stone as it goes
                    eye = new Vec3(3.3f, 1.35f, 4.9f);
                    look = new Vec3(-0.1f, 0.6f, CurlingRink.ReleaseZ - 0.5f);
                    break;
                case CurlingPhase.KeeperSlide:
                case CurlingPhase.Slide:
                case CurlingPhase.Settle:
                    // Along behind the stone, and up over the rings as it comes to them
                    OverRings(tall, out eye, out look);
                    glide = 0.4f;
                    float near = last.InPlay ? Ease((last.Z - (CurlingRink.TeeZ - 5f)) / 5f) : 1f;
                    if (near < 1f)
                    {
                        var behind = new Vec3(last.X * 0.5f, 2.3f, last.Z - 4.2f);
                        eye = Vec3.Lerp(behind, eye, near);
                        look = Vec3.Lerp(new Vec3(last.X, 0f, last.Z + 1.5f), look, near);
                        glide = 0.2f;
                    }
                    break;
                case CurlingPhase.Result:
                    eye = tall ? new Vec3(1.8f, 5.2f, 17.6f) : new Vec3(2.6f, 4.0f, 20.2f);
                    look = tall ? new Vec3(-0.6f, 0.2f, 26.4f) : new Vec3(-0.7f, -0.3f, 26.2f);
                    glide = 0.5f;
                    break;
                default:
                    // Behind the stone, which stands clear of the button; the way it points swings the view with it
                    float turn = MathF.Sin(game.Aim);
                    eye = new Vec3(-turn * 5.2f, 3.0f, CurlingRink.ReleaseZ - 5.2f);
                    look = new Vec3(turn * 2.2f, 0f, CurlingRink.ReleaseZ + 2.2f);
                    break;
            }

            if (!_placed)
            {
                From(eye, look, view);
                return;
            }
            float share = 1f - MathF.Exp(-seconds / glide), far = (eye - _eye).Length;
            // Back down the whole sheet in a swoop, not a jerk
            if (far * share > FastestGlide * seconds) share = FastestGlide * seconds / far;
            _eye = Vec3.Lerp(_eye, eye, share);
            _look = Vec3.Lerp(_look, look, share);
            _view = NpcMath.Lerp(_view, view, share);
        }

        private static void OverRings(bool tall, out Vec3 eye, out Vec3 look)
        {
            eye = tall ? new Vec3(0f, 9.4f, CurlingRink.TeeZ - 5.4f) : new Vec3(0f, 6.4f, CurlingRink.TeeZ - 5.2f);
            look = new Vec3(0f, 0f, CurlingRink.TeeZ - (tall ? 0.2f : 0.9f));
        }

        private static float Ease(float t)
        {
            t = NpcMath.Clamp01(t);
            return t * t * (3f - 2f * t);
        }
    }
}
