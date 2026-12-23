using System;
using System.Collections.Generic;
using Shredsquatch.Core;

namespace Shredsquatch.Art
{
    // The snow pants: a leg to the knee, one to the boot (in it or over it), and the seat round the hips
    public static partial class ClothesArt
    {
        private const int LegSides = 16, SeatSides = 20;

        // How the legs of a pair end
        private enum LegEnd
        {
            InTheBoot,      // tapered, down into the shaft
            Bloused,        // the same, with cloth hanging over the shaft's rim
            OverTheBoot     // open, down over the shaft
        }

        private static LegEnd EndOf(PantsStyle pants)
        {
            switch (pants)
            {
                case PantsStyle.Cargo:
                case PantsStyle.Camo: return LegEnd.Bloused;
                case PantsStyle.Stripe: return LegEnd.InTheBoot;
                default: return LegEnd.OverTheBoot;
            }
        }

        private static float ThighEase(PantsStyle pants, float y)
        {
            // Close at the hip, where it goes in under the jacket
            const float Hip = 0.004f;
            switch (pants)
            {
                case PantsStyle.Baggy: return Mix(Hip, 0.037f, Rise(y, 0f, 0.36f));
                case PantsStyle.Cargo: return Mix(Hip, 0.02f, Rise(y, 0f, 0.3f));
                case PantsStyle.Camo: return Mix(Hip, 0.016f, Rise(y, 0f, 0.4f));
                case PantsStyle.Stripe: return Hip;
                default: return Mix(Hip, 0.018f, Rise(y, 0f, 0.4f));
            }
        }

        private static float ShinEase(PantsStyle pants, float y)
        {
            float knee = ThighEase(pants, 0.42f);
            switch (EndOf(pants))
            {
                case LegEnd.InTheBoot: return knee * (1f - Rise(y, 0.15f, 0.3f));
                case LegEnd.Bloused: return y < 0.2f ? knee + 0.006f * Rise(y, 0.05f, 0.18f) : Mix(knee + 0.006f, 0.001f, Rise(y, 0.245f, 0.29f));
                default:
                    // It hangs from the calf, wide enough for the boot's shaft
                    float hem = pants == PantsStyle.Baggy ? 0.06f : pants == PantsStyle.Plaid ? 0.046f : 0.041f;
                    float hang = Mix(knee, hem, Rise(y, 0.04f, 0.32f));

                    // and lies in folds where there is too much of it
                    return pants == PantsStyle.Baggy ? hang + 0.006f * MathF.Sin(MathF.Max(0f, y - 0.19f) * 78f) * Rise(y, 0.19f, 0.23f) : hang;
            }
        }

        private static BodyMesh Thigh(PantsStyle pants)
        {
            var sewn = new Tailor();
            sewn.Tube(Limb(ThighLoft, y => ThighEase(pants, y), true, 0f, 0.1f, 0.2f, 0.3f, 0.42f), LegSides, ClothArea.Upper);
            if (pants == PantsStyle.Cargo) LegPocket(sewn);
            return sewn.Finish();
        }

        private static BodyMesh Shin(PantsStyle pants)
        {
            var sewn = new Tailor();
            LegEnd end = EndOf(pants);
            List<BodySection> rings;
            Func<float, float> ease = y => ShinEase(pants, y);
            if (end == LegEnd.InTheBoot) rings = Limb(ShinLoft, ease, true, 0f, 0.1f, 0.2f, 0.3f, 0.42f);
            else if (end == LegEnd.Bloused) rings = Limb(ShinLoft, ease, true, 0f, 0.09f, 0.18f, 0.235f, 0.262f, 0.29f, 0.42f);
            else
            {
                rings = pants == PantsStyle.Baggy
                    ? Limb(ShinLoft, ease, false, 0f, 0.1f, 0.18f, 0.21f, 0.25f, 0.29f, 0.33f, 0.372f)
                    : Limb(ShinLoft, ease, false, 0f, 0.1f, 0.19f, 0.28f, 0.362f);
                TurnIn(rings, 0.004f, 0.06f);
            }
            sewn.Tube(rings, LegSides, ClothArea.Lower);
            return sewn.Finish();
        }

        // On the outside of the thigh, stuffed, with a flap in the trim's colour. Down the leg is +Y, so the
        // flap is at the lower end of it
        private static void LegPocket(Tailor sewn)
        {
            const float Out = 0.47f, Wide = 0.36f, Top = 0.15f, Foot = 0.31f;
            Func<float, float> ease = y => ThighEase(PantsStyle.Cargo, y);
            sewn.Patch(4, 4, (s, t) => OnLimb(ThighLoft, ease, Out + (s - 0.5f) * Wide, Mix(Top, Foot, t),
                    -0.004f + 0.026f * Cushion(s, 0.2f) * Cushion(t, 0.25f)),
                (s, t) => ClothesPaint.Place(ClothArea.Upper, Out + (s - 0.5f) * Wide, Mix(Top, Foot, t)));
            sewn.Patch(4, 2, (s, t) =>
            {
                float side = MathF.Abs(s * 2f - 1f), off = t <= 0f ? 0.004f : t >= 1f ? 0.012f : 0.028f;
                if (side >= 1f) off = MathF.Min(off, 0.002f);
                return OnLimb(ThighLoft, ease, Out + (s - 0.5f) * (Wide + 0.04f), Mix(Top - 0.008f, Top + 0.055f - 0.012f * side, t <= 0f ? 0f : t >= 1f ? 1f : 0.85f), off);
            }, ClothSwatch.Trim);
        }

        #region Seat

        /// <summary>
        /// What goes round the hips, on the torso's socket: the seat under the jacket's hem, and with the
        /// bibs all of them there is above it, over the jacket. Null for the Classic pants, whose seat comes
        /// with the outfit.
        /// </summary>
        public static ArtModel Seat(RiderClothes clothes)
        {
            if (clothes.Pants == PantsStyle.Classic) return null;

            var sewn = new Tailor();
            if (clothes.Pants == PantsStyle.Bibs) Bibs(sewn, clothes.Jacket);
            else
            {
                float ease = clothes.Pants == PantsStyle.Baggy ? 0.013f : 0.009f;
                sewn.Tube(SeatRings(ease, 0.045f), SeatSides, ClothArea.Trunk);
            }
            return Model("Seat " + clothes, PantsPart, new ArtColor(0.12f, 0.15f, 0.25f), sewn.Finish());
        }

        /// <summary>The seat's name in the mesh cache.</summary>
        public static string SeatKey(RiderClothes clothes)
        {
            // Only the bibs are cut to the jacket they go over
            return "Rider/Clothes/Seat/" + (clothes.Pants == PantsStyle.Bibs ? clothes.ToString() : clothes.Pants.ToString());
        }

        private static List<BodySection> SeatRings(float ease, float top)
        {
            BodySection hips = Loose(0f, ease);
            var rings = new List<BodySection>
            {
                new BodySection(-0.142f, 0f, 0f, hips.Cx, hips.Cz),
                new BodySection(-0.134f, hips.A * 0.5f, hips.B * 0.55f, hips.Cx, hips.Cz),
                new BodySection(-0.105f, hips.A * 0.86f, hips.B * 0.88f, hips.Cx, hips.Cz),
                new BodySection(-0.06f, hips.A, hips.B, hips.Cx, hips.Cz)
            };
            if (top > 0f) rings.Add(Loose(top, ease));
            return rings;
        }

        private static void Bibs(Tailor sewn, JacketStyle jacket)
        {
            const float Waist = 0.17f, Off = 0.007f;
            List<BodySection> rings = SeatRings(0.018f, 0f);
            foreach (float y in new[] { 0f, 0.06f, 0.12f, Waist }) rings.Add(Loose(y, TrunkOver(jacket, y) + Off));
            BodySection top = Loose(Waist, TrunkOver(jacket, Waist));
            rings.Add(new BodySection(Waist + 0.004f, top.A - 0.002f, top.B - 0.002f, top.Cx, top.Cz));
            sewn.Tube(rings, SeatSides, ClothArea.Trunk);

            // Up the chest in front, and in a wedge behind to where the straps meet
            Panel(sewn, jacket, 0f, Waist - 0.01f, 0.37f, 0.36f, 0.24f);
            Panel(sewn, jacket, 1f, Waist - 0.01f, 0.32f, 0.5f, 0.12f);
            for (int side = -1; side <= 1; side += 2) Strap(sewn, jacket, side);
        }

        // How far a tucked-in jacket stands off the body, its rolls and all
        private static float TrunkOver(JacketStyle jacket, float y)
        {
            // The knit one keeps its ribbed hem in them, and its zip stands out a little
            return jacket == JacketStyle.Classic ? (y < 0.065f ? 0.014f : 0.007f) : TrunkEase(jacket, true, y);
        }

        private static Vec3 OverTrunk(JacketStyle jacket, float turn, float y, float off)
        {
            BodySection s = Loose(y, TrunkOver(jacket, y) + off);
            float angle = turn * MathF.PI;
            return V(s.Cx + s.A * MathF.Sin(angle), y, s.Cz + s.B * MathF.Cos(angle));
        }

        private static void Panel(Tailor sewn, JacketStyle jacket, float middle, float low, float high, float wideLow, float wideHigh)
        {
            Func<float, float, float> turnAt = (s, t) => middle + (s - 0.5f) * Mix(wideLow, wideHigh, MathF.Sqrt(t));
            sewn.Patch(6, 5, (s, t) => OverTrunk(jacket, turnAt(s, t), Mix(low, high, t), s <= 0f || s >= 1f || t >= 1f ? -0.002f : 0.008f), (s, t) =>
            {
                // Behind, the cloth's seam runs down the middle: what is past it lies on the picture's other edge
                float turn = turnAt(s, t);
                if (middle > 0.5f && s > 0.5f) turn = 2f - turn;
                return ClothesPaint.Place(ClothArea.Trunk, turn, Mix(low, high, t));
            });
        }

        // From the bib over the shoulder to the middle of the back: from the middle of the chest outwards, to
        // where the jacket ends
        private static void Strap(Tailor sewn, JacketStyle jacket, int side)
        {
            const int Along = 11;
            const float From = -0.32f, To = 3.52f, Half = 0.017f, Middle = 0.4f;
            sewn.Patch(2, Along, (s, t) =>
            {
                float angle = Mix(From, To, t), back = Rise(t, 0.45f, 1f);
                float x = side * Mix(0.083f, 0.03f, back) + (s - 0.5f) * 2f * Half * (t > 0f ? 1f : 1.15f);
                float dy = MathF.Sin(angle), dz = MathF.Cos(angle), near = 0f, far = 0.3f;
                for (int i = 0; i < 14; i++)
                {
                    float r = (near + far) * 0.5f, y = Middle + dy * r;
                    BodySection cut = y < 0.55f ? Loose(y, TrunkOver(jacket, y)) : new BodySection(y, 0f, 0f);
                    float a = cut.A > 0f ? (x - cut.Cx) / cut.A : 2f, b = cut.B > 0f ? (dz * r - cut.Cz) / cut.B : 2f;
                    if (a * a + b * b < 1f) near = r;
                    else far = r;
                }
                float at = near + (s > 0.25f && s < 0.75f ? 0.012f : 0.001f);
                return V(x, Middle + dy * at, dz * at);
            }, ClothSwatch.Trim);
        }

        #endregion
    }
}
