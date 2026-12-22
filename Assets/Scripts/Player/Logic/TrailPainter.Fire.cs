using System;
using Shredsquatch.Art;
using Shredsquatch.Rendering;

namespace Shredsquatch.Player
{
    // The board on fire: see TrailPainter.
    public sealed partial class TrailPainter
    {
        private void DrawFire(SoftMesh mesh, in SoftEye eye)
        {
            // What the flames throw on the snow
            float breath = 1f + 0.06f * MathF.Sin(_time * 31f);
            Carpet(mesh, _look.Width * breath, TrailLooks.ScorchSeconds, 0.035f, TrailLooks.ScorchHot, TrailLooks.ScorchCold,
                TrailLooks.ScorchAlpha, Glow(0f, 0.45f));

            // The curtain on the far side of the line first, then the middle one, then the near one
            ref readonly TrailSample end = ref _path.At(0);
            bool leftFar = _path.Count > 0 && Vec3.Dot(eye.Position - end.At, end.Side) > 0f;
            Curtain(mesh, leftFar ? -1f : 1f, 1f, TrailLooks.FlameAlpha, leftFar ? 1 : 2);
            Curtain(mesh, 0f, 0.8f, 0.6f * TrailLooks.FlameAlpha, 3);
            Curtain(mesh, leftFar ? 1f : -1f, 1f, TrailLooks.FlameAlpha, leftFar ? 2 : 1);

            DrawLicks(mesh, eye);
            DrawEmbers(mesh, eye);
        }

        /// <summary>
        /// A sheet of flame standing along the trail, on its left edge (-1), its middle (0: behind the
        /// board only) or its right edge (1), leaning out and back.
        /// </summary>
        private void Curtain(SoftMesh mesh, float edge, float tall, float alpha, int seed)
        {
            ArtColor middle = SoftMesh.Linear(_look.Color.R, _look.Color.G, _look.Color.B);
            float add = Glow(0.12f, 0.5f);
            float run = _time * TrailLooks.FlameRun / TrailLooks.FlameTile + seed * 0.37f;
            int last = -1;
            for (int i = 0; i < _path.Count; i++)
            {
                ref readonly TrailSample place = ref _path.At(i);
                if (!mesh.HasRoom(3, 12)) return;

                float behind = _path.Distance - place.Distance;
                float left = TrailLooks.Clamp01(1f - place.Age / TrailLooks.FlameSeconds);
                float high = TrailLooks.FlameHeight(behind, place.Age, _time, seed) * tall;

                float a = alpha * TrailLooks.Smooth(left * 1.6f);
                if (i == 0 && _path.Laying) a = 0f;
                if (edge == 0f) a *= TrailLooks.Smooth((behind - 1.1f) / 0.5f);

                Vec3 out_ = place.Side * edge;
                Vec3 back = Vec3.Cross(Vec3.Up, place.Side);        // against the way of travel, level
                Vec3 foot = place.At + out_ * (TrailLooks.EdgeReach * (0.6f + 0.4f * TrailLooks.Smooth(behind / 0.5f)));
                Vec3 rise = new Vec3(0f, high, 0f) + out_ * (high * TrailLooks.FlameOut) + back * (high * TrailLooks.FlameBack);

                float u = place.Distance / TrailLooks.FlameTile + run;
                int now = mesh.Add(foot, TrailLooks.FlameFoot, a, u, 0.004f, add);
                mesh.Add(foot + rise * 0.42f, middle, a * 0.95f, u, SoftAtlas.FlameTop * 0.42f, add);
                mesh.Add(foot + rise, TrailLooks.FlameTip, a * 0.7f, u, SoftAtlas.FlameTop - 0.004f, add);
                if (last >= 0) mesh.Join(last, now, 3);
                last = place.Starts || left <= 0f ? -1 : now;
                if (left <= 0f && !HasYounger(i, TrailLooks.FlameSeconds)) return;
            }
        }

        /// <summary>
        /// Single flames that catch along the board's edges and tail, tear off and stream away behind.
        /// Each place on the board burns one after another, by the clock alone: nothing to remember.
        /// </summary>
        private void DrawLicks(SoftMesh mesh, in SoftEye eye)
        {
            if (!(_lit > 0f)) return;
            ArtColor middle = SoftMesh.Linear(_look.Color.R, _look.Color.G, _look.Color.B);
            float add = Glow(0.10f, 0.45f);
            float speed = _frame.Velocity.Length;
            int count = _light ? TrailLooks.LightLicks : TrailLooks.Licks;
            for (int i = 0; i < count; i++)
            {
                float life = 0.26f + 0.16f * TrailLooks.Hash(i, 0, 51);
                float clock = _time / life + TrailLooks.Hash(i, 0, 52);
                int turn = (int)MathF.Floor(clock);
                float p = clock - turn;

                // A third of them off the tail, the rest along the two edges, more toward the back
                bool tail = i % 3 == 0;
                float along = tail ? 1f : 0.95f - 1.35f * MathF.Pow(TrailLooks.Hash(i, turn, 53), 1.4f);
                float across = tail ? 1.6f * TrailLooks.Hash(i, turn, 54) - 0.8f : (i & 1) == 0 ? -1.05f : 1.05f;

                float size = (0.55f + 0.45f * TrailLooks.Hash(i, turn, 55)) * (tail ? 1.4f : 0.95f) * _lit;
                float high = size * (0.22f + 0.36f * MathF.Sqrt(p));
                float wide = size * (0.15f + 0.05f * p);
                Vec3 at = BoardPoint(along, across)
                    - _frame.Travel * (MathF.Min(speed * 0.24f, 5.5f) * life * p)
                    + _frame.ToEdge * (across * 0.8f * p)
                    + new Vec3(0f, high * 0.86f + 0.5f * p * p, 0f);

                float alpha = 0.9f * _lit * TrailLooks.Smooth(p * 6f) * TrailLooks.Smooth((1f - p) * 1.7f);
                ArtColor foot = ArtColor.Lerp(TrailLooks.FlameFoot, middle, TrailLooks.Smooth(p * 1.5f));
                ArtColor top = ArtColor.Lerp(middle, TrailLooks.FlameTip, TrailLooks.Smooth(p * 1.3f));
                float sway = 0.30f * MathF.Sin(clock * 5f + i) + 0.12f * across;
                Sprite(mesh, eye, at, wide, high, -sway, SoftCell.Tongue, top, foot, alpha, add);
            }
        }

        private void ThrowEmbers(float dt)
        {
            int capacity = BitCapacity(TrailLooks.Embers, TrailLooks.LightEmbers);
            float rate = TrailLooks.EmberRate + (TrailLooks.EmberCarveRate - TrailLooks.EmberRate) * TrailLooks.Clamp01(_frame.Carve);
            int due = DueBits(rate, dt);
            for (int i = 0; i < due; i++)
            {
                float across = Next() < 0.5f ? -1f : 1f;
                Vec3 at = BoardPoint(Range(-0.5f, 1f), across) + new Vec3(0f, Range(0.05f, 0.3f), 0f);
                Vec3 speed = _frame.Velocity * Range(0.72f, 0.88f) + _frame.Side * (across * Range(0.2f, 1.5f))
                    + new Vec3(0f, Range(1.5f, 2.7f), 0f);
                Throw(capacity, at, speed, Range(0.5f, 0.9f), Range(0.014f, 0.026f), Range(0f, 6.28f));
            }
        }

        private void DrawEmbers(SoftMesh mesh, in SoftEye eye)
        {
            if (Bits == 0) return;
            float add = Glow(0.1f, 0.6f);
            for (int i = 0; i < _bits.Length; i++)
            {
                ref readonly Bit bit = ref _bits[i];
                if (!(bit.Life > 0f)) continue;
                float t = bit.Age / bit.Life;
                float wobble = 0.05f * MathF.Sin(bit.Age * 11f + bit.Hue);
                Vec3 at = bit.At + eye.Right * wobble;
                ArtColor color = ArtColor.Lerp(TrailLooks.EmberNew, TrailLooks.EmberOld, t);
                float alpha = TrailLooks.Smooth((1f - t) * 1.6f);

                // A halo round it, so a spark two pixels wide still reads as fire
                Sprite(mesh, eye, at, bit.Size * 3.2f, bit.Size * 3.2f, 0f, SoftCell.Dot, TrailLooks.ScorchHot, TrailLooks.ScorchHot,
                    alpha * 0.4f, add);
                Sprite(mesh, eye, at, bit.Size, bit.Size * 1.7f, wobble * 6f, SoftCell.Dot, color, color, alpha, add);
            }
        }
    }
}
