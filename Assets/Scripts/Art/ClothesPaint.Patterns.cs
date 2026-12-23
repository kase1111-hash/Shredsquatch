using System;
using Shredsquatch.Core;

namespace Shredsquatch.Art
{
    // What is on each jacket and each pair of pants. turn is the way round: 0 in front (on an arm the point
    // of the elbow, on a leg the kneecap), -1 and 1 behind. On the left arm the outside is at -0.5 and on
    // the left leg at 0.5; the right ones are their mirror images. y is the height in the socket's space,
    // which on a limb runs down it.
    public static partial class ClothesPaint
    {
        #region Jackets

        private static Cloth JacketCloth(JacketStyle style, ClothArea area, float turn, float y)
        {
            bool trunk = area == ClothArea.Trunk;
            float across = turn * (trunk ? TrunkHalf : ArmHalf);
            // How high it would be with the arms hanging, so that a band goes on from the chest to the sleeves
            float level = trunk ? y : area == ClothArea.Upper ? RiderProportions.ShoulderHeight - y : RiderProportions.ShoulderHeight - RiderProportions.UpperArmLength - y;
            float shade = Folds(turn, y, trunk ? TrunkHalf : ArmHalf, style == JacketStyle.Puffer ? 0.03f : 0.06f);
            switch (style)
            {
                case JacketStyle.Puffer: return Puffer(area, turn, across, y, shade);
                case JacketStyle.Anorak: return Anorak(area, turn, across, y, shade);
                case JacketStyle.ColorBlock: return ColorBlock(area, turn, across, y, shade);
                case JacketStyle.Flannel: return Flannel(area, across, y, shade);
                case JacketStyle.Hooded: return Hooded(area, turn, across, y, shade);
                case JacketStyle.Varsity: return Varsity(area, turn, across, y, shade);
                case JacketStyle.Zigzag: return Zigzag(area, across, y, level, shade);
                default: return new Cloth(0f, 1f);
            }
        }

        private static Cloth Puffer(ClothArea area, float turn, float across, float y, float shade)
        {
            bool trunk = area == ClothArea.Trunk;
            float roll = trunk ? ClothesArt.TrunkRoll : ClothesArt.SleeveRoll;
            float t = (y - (trunk ? ClothesArt.RollsFrom : 0f)) / roll;
            t -= MathF.Floor(t);

            // Dark in the seam, and puckered on either side of it
            float near = MathF.Min(t, 1f - t) * roll;
            float pucker = (Noise(turn, MathF.Floor(y / roll) * 0.3f, trunk ? TrunkHalf : ArmHalf, 0.016f, 5f) - 0.5f) * MathF.Exp(-near / 0.014f);
            shade *= 1.05f - 0.34f * MathF.Exp(-near * near / 0.00006f) + 0.35f * pucker;
            if (!trunk) return new Cloth(area == ClothArea.Lower ? In(0.272f - y) : 0f, shade);

            float zip = Line(across, 0.03f) * In(y - 0.6f);
            shade *= 1f - 0.3f * Line(across, 0.006f);
            return new Cloth(MathF.Max(zip, In(0.533f - y)), shade);
        }

        private static Cloth Anorak(ClothArea area, float turn, float across, float y, float shade)
        {
            if (area == ClothArea.Upper) return new Cloth(0f, shade * (1f - 0.25f * Line(y - 0.03f, 0.005f)));
            if (area == ClothArea.Lower) return new Cloth(In(0.262f - y), shade * (1f - 0.25f * Line(y - 0.262f, 0.006f)));

            // A yoke, a zip half-way down, a cord in the waist and a bound hem
            float yoke = 0.4f - 0.035f * MathF.Cos(turn * 2f * MathF.PI);
            float trim = MathF.Max(In(yoke - y), In(y + 0.098f));
            float half = Line(across, 0.034f) * In(0.31f - y);
            trim = trim * (1f - half);
            shade *= 1f - 0.3f * Line(y - yoke, 0.006f);
            shade *= 1f - 0.45f * Line(across, 0.007f) * In(0.31f - y);

            float waist = y - 0.07f;
            shade *= 1f - 0.2f * MathF.Exp(-waist * waist / 0.00015f) * (0.7f + 0.6f * Noise(turn, 0f, TrunkHalf, 0.02f, 2f));
            // The pocket's edges, in its shadow
            float side = MathF.Abs(turn) - 0.232f;
            shade *= 1f - 0.22f * MathF.Max(Line(side, 0.012f) * Band(y, 0.1f, 0.28f), Line(y - 0.104f, 0.01f) * In(side * TrunkHalf));
            return new Cloth(trim, shade);
        }

        private static Cloth ColorBlock(ClothArea area, float turn, float across, float y, float shade)
        {
            const float Stripe = 0.022f;
            if (area == ClothArea.Upper)
            {
                // The shoulders' colour comes down the sleeve on the same slant
                float cut = y - 0.2f - 0.035f * MathF.Sin(turn * MathF.PI);
                return new Cloth(In(cut), shade * (1f + 0.2f * Band(cut, 0f, Stripe) - 0.2f * Line(cut, 0.005f)));
            }
            if (area == ClothArea.Lower) return new Cloth(In(0.255f - y), shade * (1f - 0.2f * Line(y - 0.255f, 0.005f)));

            float slant = y - 0.29f - 0.085f * MathF.Sin(turn * MathF.PI);
            float block = In(-slant), low = In(y - 0.02f + 0.03f * MathF.Sin(turn * MathF.PI));
            shade *= 1f + 0.2f * Band(slant, -Stripe, 0f) - 0.2f * Line(slant, 0.005f);

            // The zip, with a guard either side of it, and a slanted pocket for each hand
            shade *= 1f - 0.4f * Line(across, 0.008f);
            float pocket = MathF.Abs(across) - 0.125f - (0.13f - y) * 0.35f;
            shade *= 1f - 0.4f * Line(pocket, 0.008f) * Band(y, 0.07f, 0.19f);
            return new Cloth(MathF.Max(block, low), shade);
        }

        private static Cloth Flannel(ClothArea area, float across, float y, float shade)
        {
            bool trunk = area == ClothArea.Trunk;
            Cloth cloth = Checks(OverTheJoint(area, across, y, 0.058f), y, trunk ? TrunkHalf / 5f : ArmHalf / 2f, shade);
            if (!trunk)
            {
                if (area == ClothArea.Lower && y > 0.255f)
                {
                    cloth.Shade *= 0.95f;
                    cloth.Trim = 1f;
                }
                return cloth;
            }

            // Buttoned down the front, over a strip that is sewn on either side
            float strip = MathF.Abs(across) - 0.02f;
            cloth.Shade *= 1f - 0.3f * Line(strip, 0.005f);
            float up = Repeat(y - 0.02f, 0.085f) - 0.0425f, button = MathF.Sqrt(up * up + across * across) - 0.009f;
            cloth.Shade *= 1f + 0.3f * In(button) - 0.25f * Line(button, 0.004f);
            cloth.Trim = Mix(cloth.Trim, 0f, In(button));

            // Pockets on the chest, under their flaps
            float pocket = MathF.Max(MathF.Abs(MathF.Abs(across) - 0.2f * TrunkHalf) - 0.034f, MathF.Abs(y - 0.31f) - 0.05f);
            cloth.Shade *= 1f - 0.3f * Line(pocket, 0.006f);
            return cloth;
        }

        private static Cloth Hooded(ClothArea area, float turn, float across, float y, float shade)
        {
            // Brushed cloth: a little speckled
            shade *= 0.97f + 0.06f * Noise(turn, y, area == ClothArea.Trunk ? TrunkHalf : ArmHalf, 0.007f, 9f);
            if (area == ClothArea.Upper) return new Cloth(0f, shade * (1f - 0.22f * Line(y - 0.025f, 0.006f)));
            if (area == ClothArea.Lower)
            {
                float cuff = In(0.24f - y);
                return new Cloth(cuff, Mix(shade, Ribs(turn, 16), cuff));
            }

            float hem = In(y - 0.03f), neck = In(0.542f - y), rib = MathF.Max(hem, neck);
            // The pocket's shadow round its edges, and the seams where the sleeves are set in
            float wide = Mix(0.23f, 0.135f, Math.Clamp((y - 0.055f) / 0.145f, 0f, 1f)) * TrunkHalf;
            shade *= 1f - 0.25f * MathF.Max(Line(MathF.Abs(across) - wide - 0.004f, 0.012f) * Band(y, 0.05f, 0.205f), Line(y - 0.206f, 0.008f) * In(MathF.Abs(across) - 0.07f));
            return new Cloth(rib, Mix(shade, Ribs(turn, 40), rib));
        }

        private static Cloth Varsity(ClothArea area, float turn, float across, float y, float shade)
        {
            if (area == ClothArea.Upper) return new Cloth(In(0.02f - y), shade * (1f - 0.3f * Line(y - 0.02f, 0.006f)));
            if (area == ClothArea.Lower)
            {
                // The sleeve's colour, then ribbing in the body's with two stripes of the sleeve's
                float cuff = In(0.235f - y), stripes = MathF.Max(Band(y, 0.248f, 0.261f), Band(y, 0.274f, 0.287f));
                return new Cloth(1f - cuff * (1f - stripes), Mix(shade, Ribs(turn, 16), cuff));
            }

            float hem = In(y - 0.04f), neck = In(0.54f - y), rib = MathF.Max(hem, neck);
            float lines = MathF.Max(MathF.Max(Band(y, 0.018f, 0.031f), Band(y, -0.012f, 0.004f)), Band(y, 0.558f, 0.572f));

            // Snaps down the front, and a slanted welt over each pocket
            shade *= 1f - 0.35f * Line(across, 0.006f);
            float up = Repeat(y - 0.045f, 0.09f) - 0.045f, snap = MathF.Sqrt(up * up + (across - 0.014f) * (across - 0.014f)) - 0.0105f;
            float welt = MathF.Max(MathF.Abs(MathF.Abs(across) - 0.13f - (0.14f - y) * 0.4f) - 0.011f, MathF.Abs(y - 0.14f) - 0.052f);
            float trim = MathF.Max(In(snap), In(welt)) * (1f - rib);
            shade *= 1f - 0.2f * Line(welt, 0.005f);
            return new Cloth(MathF.Max(trim, lines * rib), Mix(shade, Ribs(turn, 44), rib));
        }

        private static Cloth Zigzag(ClothArea area, float across, float y, float level, float shade)
        {
            if (area == ClothArea.Lower) return new Cloth(MathF.Max(In(0.27f - y), Band(y, 0.215f, 0.24f)), shade);

            bool trunk = area == ClothArea.Trunk;
            float period = trunk ? TrunkHalf / 5f : ArmHalf / 2f;
            float jag = (Zig(across + (trunk ? period * 0.5f : 0f), period) - 0.5f) * 0.05f, at = level - 0.33f - jag;

            // One broad jagged band, one thin one under it, and the shoulders in the trim's colour above
            float trim = MathF.Max(MathF.Max(In(0.085f - at), Band(at, -0.005f, 0.045f)), Band(at, -0.052f, -0.035f));
            if (!trunk) return new Cloth(trim, shade);

            shade *= 1f - 0.4f * Line(across, 0.008f);
            trim = MathF.Max(trim, Band(y, -0.012f, 0.008f));
            return new Cloth(trim, shade);
        }

        #endregion

        #region Pants

        private static Cloth PantsCloth(PantsStyle style, ClothArea area, float turn, float y)
        {
            bool trunk = area == ClothArea.Trunk, shin = area == ClothArea.Lower;
            float half = trunk ? TrunkHalf : LegHalf, across = turn * half, side = (turn - 0.5f) * half;
            if (turn < -0.5f) side += 2f * half;

            // How far down the leg, from the hip
            float down = trunk ? -y : shin ? y + RiderProportions.ThighLength : y;
            float shade = Folds(turn, y, half, style == PantsStyle.Baggy ? 0.11f : 0.06f);
            // Cloth creases behind the knee
            if (!trunk) shade *= 1f - 0.12f * MathF.Exp(-Square(down - RiderProportions.ThighLength) / 0.0012f) * (0.5f - 0.5f * MathF.Cos(turn * MathF.PI));

            switch (style)
            {
                case PantsStyle.Baggy:
                {
                    // Bound hems and a welt over each pocket; the folds over the boots in their own shadow
                    float welt = trunk ? 0f : MathF.Max(MathF.Abs(side + 0.045f - (y - 0.09f) * 0.4f) - 0.011f, MathF.Abs(y - 0.09f) - 0.06f);
                    float trim = trunk ? 0f : shin ? In(0.325f - y) : In(welt);
                    if (shin && y > 0.19f) shade *= 0.97f + 0.09f * MathF.Sin((y - 0.19f) * 78f);
                    return new Cloth(trim, shade * (1f - 0.2f * Line(side, 0.005f)));
                }
                case PantsStyle.Cargo:
                {
                    // A dart across each knee, a tape where the cloth is drawn in over the boot
                    float knee = shin ? y - 0.03f : area == ClothArea.Upper ? y - 0.36f : 1f, front = In((MathF.Abs(turn) - 0.32f) * half);
                    shade *= 1f - 0.25f * front * Line(knee, 0.006f);
                    float tape = shin ? Band(y, 0.232f, 0.256f) : 0f;
                    float pocket = area == ClothArea.Upper ? MathF.Max(MathF.Abs(side + 0.007f) - 0.05f, MathF.Abs(y - 0.23f) - 0.085f) : 1f;
                    return new Cloth(tape, shade * (1f - 0.25f * Line(pocket, 0.01f)));
                }
                case PantsStyle.Bibs:
                {
                    if (!trunk) return new Cloth(shin ? In(0.328f - y) : 0f, shade * (1f - 0.22f * MathF.Max(Line(side - 0.008f, 0.004f), Line(side + 0.008f, 0.004f))));

                    // Bound along the top of the bib, with a pocket in the middle of it and stitches round the waist
                    float bib = MathF.Max(In(0.348f - y) * In(MathF.Abs(turn) - 0.4f), In(0.298f - y) * In(0.6f - MathF.Abs(turn)));
                    float pocket = MathF.Max(MathF.Abs(across) - 0.05f, MathF.Abs(y - 0.27f) - 0.042f);
                    float zip = Band(y, 0.292f, 0.301f) * In(MathF.Abs(across) - 0.044f);
                    shade *= 1f - 0.25f * MathF.Max(Line(pocket, 0.006f), Line(y - 0.15f, 0.006f));
                    return new Cloth(MathF.Max(bib, zip), shade);
                }
                case PantsStyle.Stripe:
                {
                    // They begin where the leg does, and again below the knee: seat and kneecap stay plain
                    return new Cloth(trunk || shin && y < -0.015f ? 0f : MathF.Max(Line(side - 0.024f, 0.03f), Line(side + 0.024f, 0.03f)), shade);
                }
                case PantsStyle.Knees:
                {
                    // A shield over each knee, and the seat
                    if (trunk)
                    {
                        float seat = 0.62f - MathF.Abs(turn);
                        return new Cloth(In(seat * half) * In(y - 0.03f), shade);
                    }
                    float up = (down - 0.44f) / 0.17f, wide = MathF.Abs(turn) / 0.42f, edge = MathF.Pow(MathF.Abs(up), 3f) + MathF.Pow(wide, 3f);
                    float patch = (MathF.Pow(edge, 1f / 3f) - 1f) * 0.1f;
                    // The seat goes on down the back of the thighs
                    float behind = MathF.Max((0.68f - MathF.Abs(turn)) * half, down - 0.16f - 0.03f * MathF.Cos(turn * 2f * MathF.PI));
                    float stitch = MathF.Max(Line(patch + 0.008f, 0.004f), Line(behind + 0.008f, 0.004f));
                    return new Cloth(MathF.Max(MathF.Max(In(patch), In(behind)), shin ? In(0.335f - y) : 0f), shade * (1f - 0.25f * stitch));
                }
                case PantsStyle.Camo:
                {
                    // Two layers of blobs: some in the trim's colour, some half-way to it, on the pants' own
                    float big = Noise(turn, down * 1.15f, half, 0.062f, 11f) * 0.75f + Noise(turn, down * 1.15f, half, 0.026f, 23f) * 0.25f;
                    float other = Noise(turn, down * 1.15f, half, 0.055f, 41f) * 0.75f + Noise(turn, down * 1.15f, half, 0.024f, 57f) * 0.25f;
                    float blob = Math.Clamp((big - 0.55f) * 40f, 0f, 1f), under = Math.Clamp((other - 0.54f) * 40f, 0f, 1f);
                    return new Cloth(MathF.Max(blob * 0.9f, under * 0.42f), shade);
                }
                case PantsStyle.Plaid:
                {
                    return Checks(OverTheJoint(area, across, y, 0.078f), -down, trunk ? TrunkHalf / 4f : LegHalf / 2f, shade);
                }
                default:
                    return new Cloth(0f, 1f);
            }
        }

        private static float Square(float t) => t * t;

        #endregion
    }
}
