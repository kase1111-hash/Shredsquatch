using System;
using Shredsquatch.Art;
using Shredsquatch.Rendering;

namespace Shredsquatch.Player
{
    // The board on glitter: see TrailPainter and GlitterTrail.
    public sealed partial class TrailPainter
    {
        private void DrawGlitter(SoftMesh mesh, in SoftEye eye)
        {
            GlitterRibbon(mesh);
            LyingGlitter(mesh, eye);
            FlyingGlitter(mesh, eye);
        }

        // Soft on both sides by its picture, and thinner where it is going out
        private void GlitterRibbon(SoftMesh mesh)
        {
            float add = Glow(0f, 0.45f);
            int last = -1;
            for (int i = 0; i < _path.Count; i++)
            {
                ref readonly TrailSample place = ref _path.At(i);
                float left = TrailLooks.Clamp01(1f - place.Age / _look.Seconds);
                if (left > 0f && Skips(i, place)) continue;
                if (!mesh.HasRoom(2, 6)) return;

                float nose = i == 0 && _path.Laying ? 0f : 1f;
                ArtColor color = GlitterTrail.Ribbon(place.Distance);
                float alpha = Glow(GlitterTrail.DayRibbonAlpha, GlitterTrail.RibbonAlpha) * TrailLooks.Smooth(left) * nose;
                Vec3 half = place.Side * (_look.Width * (0.35f + 0.15f * left));
                Vec3 at = place.At + new Vec3(0f, 0.04f, 0f);
                int now = mesh.Add(at - half, color, alpha, SoftAtlas.StreakU, SoftAtlas.StreakV0, add);
                mesh.Add(at + half, color, alpha, SoftAtlas.StreakU, SoftAtlas.StreakV1, add);
                if (last >= 0) mesh.Join(last, now, 2);
                last = place.Starts || left <= 0f ? -1 : now;
                if (left <= 0f && !HasYounger(i, _look.Seconds)) return;
            }
        }

        // Every place has its own few, by its number: they stay where they are, twinkle and go out one by one
        private void LyingGlitter(SoftMesh mesh, in SoftEye eye)
        {
            int most = _light ? GlitterTrail.LightPerPlace : GlitterTrail.PerPlace;
            for (int i = _path.Laying ? 1 : 0; i < _path.Count; i++)
            {
                ref readonly TrailSample place = ref _path.At(i);
                float left = 1f - place.Age / _look.Seconds;
                if (left <= 0f) continue;

                int slot = _path.Slot(i);
                int count = place.Age > GlitterTrail.ThinAfter ? most - 1 : most;
                for (int k = 0; k < count; k++)
                {
                    float across = (2f * TrailLooks.Hash(slot, k, 211) - 1f) * GlitterTrail.Aside * _look.Width;
                    float high = 0.05f + GlitterTrail.High * TrailLooks.Hash(slot, k, 223) * (0.35f + 0.65f * TrailLooks.Smooth(place.Age / 0.5f));
                    Vec3 at = place.At + place.Side * across + new Vec3(0f, high, 0f);
                    float beat = MathF.Sin(place.Age * GlitterTrail.Twinkle * (0.7f + 0.6f * TrailLooks.Hash(slot, k, 227))
                        + 6.283f * TrailLooks.Hash(slot, k, 229));
                    float twinkle = 0.62f + 0.38f * beat;
                    float shown = TrailLooks.Smooth(place.Age / 0.06f) * TrailLooks.Smooth(left * 1.6f);
                    float size = GlitterTrail.Size * (0.6f + 0.8f * TrailLooks.Hash(slot, k, 233));
                    Sparkle(mesh, eye, at, size, twinkle, shown, GlitterTrail.Colour(slot + k), beat > 0.3f, 0.8f * TrailLooks.Hash(slot, k, 239));
                }
            }
        }

        // Its own colour round a white star, so it shows on white snow as well as in the dark; the star only
        // while it is bright, which is what twinkles. By day the snow has more of the colour and less of the star
        private void Sparkle(SoftMesh mesh, in SoftEye eye, Vec3 at, float size, float twinkle, float shown, ArtColor colour, bool star, float turn)
        {
            float wide = size * (0.8f + 0.4f * twinkle) * Glow(1.4f, 1f);
            Sprite(mesh, eye, at, wide, wide, 0f, SoftCell.Dot, colour, colour, 0.95f * twinkle * shown, Glow(0f, 0.6f));
            if (!star) return;
            var white = new ArtColor(1f, 1f, 1f);
            float reach = size * Glow(1.3f, 1.9f) * twinkle;
            Sprite(mesh, eye, at, reach, reach, turn, SoftCell.Glint, white, white, twinkle * shown, Glow(0f, 0.6f));
        }

        private void ThrowGlitter(float dt)
        {
            int capacity = BitCapacity(GlitterTrail.Bits, GlitterTrail.LightBits);
            int due = DueBits(GlitterTrail.BitRate, dt);
            for (int i = 0; i < due; i++)
            {
                float across = Range(-1f, 1f);
                Vec3 at = _frame.At - _frame.Travel * Range(-0.3f, 1.1f) + _frame.Side * (across * 0.5f * _look.Width)
                    + new Vec3(0f, Range(0.05f, 0.25f), 0f);
                Vec3 speed = _frame.Velocity * Range(0.62f, 0.86f) + _frame.Side * (across * 1.1f) + new Vec3(0f, Range(0.6f, 1.9f), 0f);
                Throw(capacity, at, speed, Range(0.35f, 0.7f), Range(0.05f, 0.09f), Range(0f, GlitterTrail.Colours));
            }
        }

        private void FlyingGlitter(SoftMesh mesh, in SoftEye eye)
        {
            if (Bits == 0) return;
            for (int i = 0; i < _bits.Length; i++)
            {
                ref readonly Bit bit = ref _bits[i];
                if (!(bit.Life > 0f)) continue;
                float shown = MathF.Sin(MathF.PI * bit.Age / bit.Life);
                Sparkle(mesh, eye, bit.At, bit.Size, 1f, shown, GlitterTrail.Colour((int)bit.Hue), true, 0.4f * bit.Hue);
            }
        }
    }
}
