using System;
using Shredsquatch.Art;
using Shredsquatch.Rendering;

namespace Shredsquatch.Player
{
    // The board in a thunderstorm: see TrailPainter.
    public sealed partial class TrailPainter
    {
        private const int MostCorners = 34;

        private readonly Vec3[] _corners = new Vec3[MostCorners];
        private readonly float[] _strength = new float[MostCorners];

        private void DrawLightning(SoftMesh mesh, in SoftEye eye)
        {
            // Blue snow under it: on white snow by day a white bolt alone cannot be seen
            Carpet(mesh, TrailLooks.ChargeWidth, TrailLooks.ChargeSeconds, 0.035f, TrailLooks.Charge, TrailLooks.Charge,
                TrailLooks.ChargeAlpha, Glow(0f, 0.35f));
            if (_path.Count == 0) return;

            int strike = TrailLooks.StrikeAt(_time);
            float bright = TrailLooks.StrikeBrightness(strike);

            // Between two strikes the bolt gives a little toward the next
            float through = _time * TrailLooks.StrikesPerSecond - strike;
            float ease = 0.25f * TrailLooks.Smooth(through);

            for (int bolt = 0; bolt < 2; bolt++)
            {
                int corners = Bolt(bolt, strike, ease);
                DrawBolt(mesh, eye, corners, _look.Width, TrailLooks.CoreWidth, bright);
            }

            int forks = _light ? TrailLooks.LightForks : TrailLooks.Forks;
            for (int fork = 0; fork < forks; fork++) DrawFork(mesh, eye, fork, strike, bright);

            DrawSparks(mesh, eye);
        }

        /// <summary>
        /// One of the two bolts that run from the nose along the board's edges and cross behind it: its
        /// corners, on the snow they were struck over, into _corners. Returns how many. It runs on over
        /// a jump, clear where the board was in the air, so a hop does not put out all of it at once.
        /// </summary>
        private int Bolt(int bolt, int strike, float ease)
        {
            float reach = MathF.Max(1f, _frame.Velocity.Length * _look.Seconds);
            float spacing = MathF.Max(TrailLooks.BoltSpacing, reach / (MostCorners - 4));
            float phase = bolt == 0 ? 1f : -1f;

            // Corners keep to their own places along the trail, so the bolt stands still while the
            // board rides away from it; only its end goes with the board
            int number = (int)MathF.Floor(_path.Distance / spacing);
            int count = 0;
            bool jumped = false;
            for (int i = 0; count < MostCorners; i++)
            {
                float behind = i == 0 ? 0f : _path.Distance - (number - i + 1) * spacing;
                if (i > 0 && behind < 0.12f) continue;
                if (!_path.TryAt(behind, out TrailSample place, out bool between)) break;
                if (between)
                {
                    // The corners on both sides of it are clear, and so is what joins them
                    if (count > 0) _strength[count - 1] = 0f;
                    jumped = true;
                    continue;
                }

                float left = 1f - place.Age / _look.Seconds;
                if (left <= 0f) break;

                int corner = number - i + 1;
                TrailLooks.BoltOffset(corner, strike, bolt, out float aside, out float up);
                TrailLooks.BoltOffset(corner, strike + 1, bolt, out float nextAside, out float nextUp);
                aside += (nextAside - aside) * ease;
                up += (nextUp - up) * ease;

                float loose = TrailLooks.Smooth(behind / 0.5f);
                float cross = MathF.Cos(MathF.Max(0f, behind - 1.1f) * 1.5f) * phase * (TrailLooks.EdgeReach + 0.06f) * loose;
                _corners[count] = place.At + place.Side * (cross + aside * TrailLooks.BoltAside * loose * 0.8f)
                    + new Vec3(0f, 0.05f + up * TrailLooks.BoltHigh * loose, 0f);
                _strength[count] = TrailLooks.Smooth(left * 1.5f) * (jumped || (i == 0 && !_path.Laying) ? 0f : 1f);
                jumped = false;
                count++;
            }
            return count;
        }

        /// <summary>The corners in _corners as a white core inside a blue halo, both turned to the eye.</summary>
        private void DrawBolt(SoftMesh mesh, in SoftEye eye, int corners, float halo, float core, float bright)
        {
            Line(mesh, eye, corners, halo * 1.9f, SoftAtlas.StreakU, TrailLooks.Halo, TrailLooks.HaloAlpha * bright, Glow(0f, 0.7f));
            ArtColor white = SoftMesh.Linear(_look.Color.R, _look.Color.G, _look.Color.B);

            // A dark blue rim close round the core keeps it a line on white snow
            Line(mesh, eye, corners, core * 2.6f, SoftAtlas.SolidU, TrailLooks.Halo, 0.75f * bright, Glow(0f, 0.7f));
            Line(mesh, eye, corners, core, SoftAtlas.SolidU, ArtColor.Lerp(white, new ArtColor(1f, 1f, 1f), 0.5f), TrailLooks.CoreAlpha, Glow(0.1f, 0.3f));
        }

        private void Line(SoftMesh mesh, in SoftEye eye, int corners, float width, float u, ArtColor color, float alpha, float add)
        {
            if (corners < 2 || !mesh.HasRoom(corners * 2, (corners - 1) * 6)) return;
            int last = -1;
            for (int i = 0; i < corners; i++)
            {
                Vec3 along = _corners[Math.Min(corners - 1, i + 1)] - _corners[Math.Max(0, i - 1)];
                Vec3 across = Vec3.Cross(along, eye.Position - _corners[i]);
                float length = across.Length;
                across = length > 1e-5f ? across * (1f / length) : eye.Right;

                // Down to a point at both ends
                float taper = i == corners - 1 ? 0.25f : 1f;
                Vec3 half = across * (width * 0.5f * taper);
                int now = mesh.Add(_corners[i] - half, color, alpha * _strength[i], u, SoftAtlas.StreakV0, add);
                mesh.Add(_corners[i] + half, color, alpha * _strength[i], u, SoftAtlas.StreakV1, add);
                if (last >= 0) mesh.Join(last, now, 2);
                last = now;
            }
        }

        // A short branch that jumps from beside the board out to the snow, for a strike or two
        private void DrawFork(SoftMesh mesh, in SoftEye eye, int fork, int strike, float bright)
        {
            if (!(_lit > 0.5f)) return;

            // The odd ones hold for two strikes, so they do not all jump together
            int own = (fork & 1) == 0 ? strike : (strike + fork) / 2;
            float side = (fork + own & 1) == 0 ? -1f : 1f;
            float along = 0.95f - 1.5f * TrailLooks.Hash(fork, own, 61);
            float out_ = 0.55f + 0.65f * TrailLooks.Hash(fork, own, 62);
            float back = 0.2f + 0.8f * TrailLooks.Hash(fork, own, 63);
            float arch = fork % 3 == 2 ? 0.75f : 0.10f + 0.28f * TrailLooks.Hash(fork, own, 64);

            const int corners = 6;
            Vec3 from = BoardPoint(along, side) + new Vec3(0f, 0.06f, 0f);
            Vec3 way = _frame.Side * (side * out_) - _frame.Travel * back;
            for (int i = 0; i < corners; i++)
            {
                float t = i / (corners - 1f);
                float jag = i == 0 ? 0f : 0.13f * (1f - 0.4f * t);
                float a = 2f * TrailLooks.Hash(fork * 8 + i, own, 65) - 1f, b = 2f * TrailLooks.Hash(fork * 8 + i, own, 66) - 1f;
                Vec3 at = from + way * t + _frame.Travel * (a * jag) + _frame.Side * (b * jag * 0.7f);
                at.Y += arch * 4f * t * (1f - t) * (0.8f + 0.2f * b);
                _corners[i] = at;
                _strength[i] = (1f - 0.55f * t) * _lit;
            }
            DrawBolt(mesh, eye, corners, _look.Width * 0.65f, TrailLooks.CoreWidth * 0.62f, bright);
        }

        private void ThrowSparks(float dt)
        {
            int capacity = BitCapacity(TrailLooks.Sparks, TrailLooks.LightSparks);
            int due = DueBits(TrailLooks.SparkRate * (1f + 0.6f * _frame.Carve), dt);
            for (int i = 0; i < due; i++)
            {
                float across = Next() < 0.5f ? -1f : 1f;
                Vec3 at = BoardPoint(Range(-0.6f, 1f), across) + new Vec3(0f, 0.08f, 0f);
                Vec3 speed = _frame.Velocity * Range(0.75f, 0.92f) + _frame.Side * (across * Range(0.6f, 2.4f))
                    + new Vec3(0f, Range(0.9f, 2.4f), 0f);
                Throw(capacity, at, speed, Range(0.22f, 0.42f), Range(0.03f, 0.055f), Range(-0.7f, 0.7f));
            }
        }

        private void DrawSparks(SoftMesh mesh, in SoftEye eye)
        {
            if (Bits == 0) return;
            for (int i = 0; i < _bits.Length; i++)
            {
                ref readonly Bit bit = ref _bits[i];
                if (!(bit.Life > 0f)) continue;
                float t = bit.Age / bit.Life;
                float alpha = TrailLooks.Smooth((1f - t) * 2f);
                float size = bit.Size * (1f - 0.4f * t);
                Sprite(mesh, eye, bit.At, size * 1.5f, size * 1.5f, 0f, SoftCell.Dot, TrailLooks.Halo, TrailLooks.Halo, alpha * 0.6f, Glow(0f, 0.7f));
                Sprite(mesh, eye, bit.At, size, size, bit.Hue + t, SoftCell.Glint, TrailLooks.Spark, TrailLooks.Spark, alpha, Glow(0f, 0.5f));
            }
        }
    }
}
