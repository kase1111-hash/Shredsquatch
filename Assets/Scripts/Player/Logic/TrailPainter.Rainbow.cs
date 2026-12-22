using System;
using Shredsquatch.Art;
using Shredsquatch.Rendering;

namespace Shredsquatch.Player
{
    // The board on a rainbow: see TrailPainter.
    public sealed partial class TrailPainter
    {
        // Two points a band, so each keeps its own colour across its middle, and one past each edge for the soft rim
        private const int RibbonAcross = TrailLooks.Bands * 2 + 2;

        private void DrawRainbow(SoftMesh mesh, in SoftEye eye)
        {
            // Its colours on the snow under it, washed out
            float drift = _time / TrailLooks.BandSeconds;
            ArtColor pale = ArtColor.Lerp(TrailLooks.Band(drift + 5f), TrailLooks.Band(drift + 4f), 0.5f);
            Carpet(mesh, TrailLooks.UnderWidth, TrailLooks.UnderSeconds, 0.025f, pale, pale, TrailLooks.UnderAlpha, Glow(0f, 0.4f));

            Ribbon(mesh, drift);
            DrawGlints(mesh, eye);
        }

        private void Ribbon(SoftMesh mesh, float drift)
        {
            float add = Glow(0f, 0.25f);
            float half = _look.Width * 0.5f;
            float sheen = (_time / TrailLooks.SheenSeconds - MathF.Floor(_time / TrailLooks.SheenSeconds)) * 6f - 0.5f;
            int last = -1;
            for (int i = 0; i < _path.Count; i++)
            {
                ref readonly TrailSample place = ref _path.At(i);
                float behind = _path.Distance - place.Distance;
                float left = TrailLooks.Clamp01(1f - place.Age / _look.Seconds);
                if (left > 0f && Skips(i, place)) continue;

                if (!mesh.HasRoom(RibbonAcross, (RibbonAcross - 1) * 6)) return;

                // Rounded off under the nose, and drawn in a little as it goes
                float nose = i == 0 && _path.Laying ? 0f : 1f;
                float wide = half * (0.72f + 0.28f * TrailLooks.Smooth(behind / 0.6f)) * (0.8f + 0.2f * left);
                float rim = TrailLooks.SoftEdge;
                float thick = TrailLooks.Smooth(left * 1.25f) * nose;
                float shine = MathF.Exp(-Square((behind - sheen) / TrailLooks.SheenLength));
                float high = TrailLooks.RibbonHeight(behind, place.Age, _time);
                Vec3 middle = place.At + new Vec3(0f, high, 0f);

                int now = mesh.VertexCount;
                for (int k = 0; k < RibbonAcross; k++)
                {
                    // Points a quarter and three quarters of the way over each band; the first and last out at the rim
                    float band = k == 0 ? 0f : k == RibbonAcross - 1 ? TrailLooks.Bands : (k - 1) * 0.5f + 0.25f;
                    float across = band / TrailLooks.Bands * 2f - 1f;
                    float offset = across * wide + (k == 0 ? -rim : k == RibbonAcross - 1 ? rim : 0f);

                    // The colours drift across, and the ribbon is bent like a shallow gutter turned over
                    ArtColor color = TrailLooks.Band(band + drift);
                    float alpha = TrailLooks.BandThickness(band + drift) * thick;
                    if (k == 0 || k == RibbonAcross - 1) alpha = 0f;
                    color = ArtColor.Lerp(color, new ArtColor(1f, 1f, 1f), 0.42f * shine);
                    alpha += (0.92f - alpha) * 0.35f * shine * (alpha > 0f ? thick : 0f);
                    float crown = high * 0.22f * (1f - across * across);
                    mesh.Add(middle + place.Side * offset + new Vec3(0f, crown, 0f), color, alpha,
                        SoftAtlas.SolidU, SoftAtlas.SolidV, add);
                }
                if (last >= 0) mesh.Join(last, now, RibbonAcross);
                last = place.Starts || left <= 0f ? -1 : now;
                if (left <= 0f && !HasYounger(i, _look.Seconds)) return;
            }
        }

        // Further back, where it is small or behind the camera, every second place will do, then every
        // fourth. Always the same ones: a place keeps its number however many are laid after it
        private bool Skips(int i, in TrailSample place)
        {
            if (i == 0 || place.Starts || place.Age <= 0.3f) return false;
            return (_path.Slot(i) & (place.Age <= 0.8f ? 1 : 3)) != 0;
        }

        private void ThrowGlints(float dt)
        {
            int capacity = BitCapacity(TrailLooks.Glints, TrailLooks.LightGlints);
            int due = DueBits(TrailLooks.GlintRate, dt);
            float drift = _time / TrailLooks.BandSeconds;
            for (int i = 0; i < due; i++)
            {
                float across = Range(-1f, 1f);
                Vec3 at = _frame.At - _frame.Travel * Range(-0.4f, 1.1f) + _frame.Side * (across * 0.62f * _look.Width)
                    + new Vec3(0f, Range(0.08f, 0.3f), 0f);
                Vec3 speed = _frame.Velocity * Range(0.66f, 0.86f) + _frame.Side * (across * 0.7f) + new Vec3(0f, Range(0.3f, 1.2f), 0f);
                Throw(capacity, at, speed, Range(0.3f, 0.6f), Range(0.035f, 0.075f), (across * 0.5f + 0.5f) * TrailLooks.Bands + drift);
            }
        }

        private void DrawGlints(SoftMesh mesh, in SoftEye eye)
        {
            if (Bits == 0) return;
            var white = new ArtColor(1f, 1f, 1f);
            for (int i = 0; i < _bits.Length; i++)
            {
                ref readonly Bit bit = ref _bits[i];
                if (!(bit.Life > 0f)) continue;
                float t = bit.Age / bit.Life;
                float twinkle = MathF.Sin(MathF.PI * t);
                ArtColor hue = TrailLooks.Band(bit.Hue);

                // Its own colour round a white star, so it shows on snow as well as on the ribbon
                Sprite(mesh, eye, bit.At, bit.Size * 1.5f, bit.Size * 1.5f, 0f, SoftCell.Dot, hue, hue, 0.75f * twinkle, Glow(0f, 0.6f));
                Sprite(mesh, eye, bit.At, bit.Size * 1.6f * twinkle, bit.Size * 1.6f * twinkle, 0.3f * bit.Hue, SoftCell.Glint, white, white,
                    twinkle, Glow(0f, 0.5f));
            }
        }

        private static float Square(float x) => x * x;
    }
}
