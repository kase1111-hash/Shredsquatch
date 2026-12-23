using System;
using System.Collections.Generic;
using Shredsquatch.Core;

namespace Shredsquatch.Art
{
    // The jackets: a trunk from the hem to the collar, a sleeve to the elbow and one to the wrist
    public static partial class ClothesArt
    {
        // Where the puffer is sewn together, which its cloth is painted by as well (m)
        internal const float TrunkRoll = 0.082f, SleeveRoll = 0.075f, RollsFrom = -0.045f;

        private const int TrunkSides = 22, SleeveSides = 14, RollSides = 20, SleeveRollSides = 12;

        /// <summary>How low a jacket's hem is, in the torso's space (0 is the hips' height).</summary>
        private static float Hem(JacketStyle jacket)
        {
            switch (jacket)
            {
                case JacketStyle.Anorak: return -0.125f;
                case JacketStyle.Puffer: return -0.045f;
                case JacketStyle.Flannel: return -0.07f;
                case JacketStyle.ColorBlock:
                case JacketStyle.Zigzag: return -0.05f;
                default: return -0.03f;
            }
        }

        // How far a jacket stands off the body at a height, without its rolls
        private static float TrunkEase(JacketStyle jacket, bool tucked, float y)
        {
            float ease;
            switch (jacket)
            {
                case JacketStyle.Puffer: ease = Mix(0.034f, 0.03f, Rise(y, 0f, 0.4f)); break;
                case JacketStyle.Anorak: ease = 0.016f + 0.016f * (1f - Rise(y, -0.125f, 0.14f)) + 0.006f * Rise(y, 0.2f, 0.4f); break;
                case JacketStyle.Flannel: ease = 0.018f + 0.006f * (1f - Rise(y, -0.07f, 0.1f)); break;
                // Gathered by the ribbing at the hem, loose above it
                case JacketStyle.Hooded: ease = 0.013f + 0.012f * Rise(y, 0.0f, 0.06f); break;
                case JacketStyle.Varsity: ease = 0.013f + 0.011f * Rise(y, 0.0f, 0.06f); break;
                case JacketStyle.Zigzag: ease = 0.016f + 0.012f * Rise(y, 0.2f, 0.38f); break;
                default: ease = 0.018f; break;
            }

            // In a pair of bibs there is no room to hang
            return tucked ? Mix(MathF.Min(ease, 0.008f), ease, Rise(y, 0.12f, 0.3f)) : ease;
        }

        // A jacket's section at a height: over the hips it is cut wider across, for the thighs under it
        private static BodySection Coat(JacketStyle jacket, bool tucked, float y)
        {
            BodySection s = Loose(y, TrunkEase(jacket, tucked, y));
            float hips = tucked ? 0f : jacket == JacketStyle.Anorak ? 0.014f : jacket == JacketStyle.Flannel || jacket == JacketStyle.ColorBlock || jacket == JacketStyle.Zigzag ? 0.008f : 0f;
            return new BodySection(s.Y, s.A + hips * (1f - Rise(y, 0f, 0.12f)), s.B, s.Cx, s.Cz);
        }

        private static BodyMesh Trunk(JacketStyle jacket, bool tucked)
        {
            var sewn = new Tailor();
            var rings = new List<BodySection>();
            float hem = tucked ? -0.02f : Hem(jacket);

            // The hem is turned in under the jacket
            BodySection low = Coat(jacket, tucked, hem);
            rings.Add(new BodySection(hem + 0.012f, low.A - 0.03f, low.B - 0.03f, low.Cx, low.Cz));
            rings.Add(new BodySection(hem - 0.004f, low.A - 0.006f, low.B - 0.006f, low.Cx, low.Cz));

            if (jacket == JacketStyle.Puffer) Rolls(rings, tucked, hem);
            else
            {
                foreach (float y in new[] { hem + 0.006f, 0.035f, 0.055f, 0.13f, 0.21f, 0.29f, 0.36f, 0.42f, 0.465f, 0.5f })
                {
                    rings.Add(Coat(jacket, tucked, y));
                }
            }
            Collar(jacket, rings);

            // The long one is cut away in front, where the thighs come up in a crouch
            Func<float, float, float> cut = null;
            if (jacket == JacketStyle.Anorak && !tucked) cut = (turn, y) => 0.036f * (1f + MathF.Cos(turn * MathF.PI)) * (1f - Rise(y, -0.125f, 0.09f));
            sewn.Tube(rings, jacket == JacketStyle.Puffer ? RollSides : TrunkSides, ClothArea.Trunk, cut);

            // Under a bib there is no room for a pocket
            switch (jacket)
            {
                case JacketStyle.Anorak:
                    if (tucked) break;
                    FrontPocket(sewn, jacket, tucked, 0.105f, 0.265f, 0.46f, 0.46f, 0.018f, false);
                    PocketFlap(sewn, jacket, tucked, 0f, 0.212f, 0.285f, 0.48f, 0.025f);
                    break;
                case JacketStyle.Flannel:
                    ShirtCollar(sewn);
                    if (tucked) break;
                    PocketFlap(sewn, jacket, tucked, -0.2f, 0.315f, 0.375f, 0.13f, 0.012f);
                    PocketFlap(sewn, jacket, tucked, 0.2f, 0.315f, 0.375f, 0.13f, 0.012f);
                    break;
                case JacketStyle.Hooded:
                    if (!tucked) FrontPocket(sewn, jacket, tucked, 0.055f, 0.2f, 0.46f, 0.27f, 0.016f, true);
                    Hood(sewn);
                    Cords(sewn, jacket);
                    break;
            }
            return sewn.Finish();
        }

        // Fat between two seams, all the way up to the collar
        private static void Rolls(List<BodySection> rings, bool tucked, float hem)
        {
            for (float seam = RollsFrom; seam < 0.5f; seam += TrunkRoll)
            {
                for (int k = 0; k < 3; k++)
                {
                    float t = k == 0 ? 0f : k == 1 ? 0.24f : 0.76f, y = seam + t * TrunkRoll;
                    if (y < hem + 0.004f) continue;     // the lowest roll comes straight out of the hem
                    float fat = k == 0 ? -0.017f : 0f;
                    if (tucked) fat *= Rise(y, 0.1f, 0.25f);
                    rings.Add(Loose(y, TrunkEase(JacketStyle.Puffer, tucked, y) + fat));
                }
            }
        }

        private static void Collar(JacketStyle jacket, List<BodySection> rings)
        {
            switch (jacket)
            {
                case JacketStyle.Puffer:
                    // One more roll, up to the chin
                    Neck(rings, 0.541f, 0.098f, 0.09f);
                    Neck(rings, 0.555f, 0.108f, 0.102f);
                    Neck(rings, 0.59f, 0.108f, 0.104f);
                    Neck(rings, 0.605f, 0.094f, 0.092f);
                    Neck(rings, 0.58f, 0.07f, 0.07f);
                    break;
                case JacketStyle.Varsity:
                case JacketStyle.Hooded:
                    // Round and low
                    Neck(rings, 0.538f, 0.1f, 0.09f);
                    Neck(rings, 0.55f, 0.088f, 0.083f);
                    Neck(rings, 0.578f, 0.086f, 0.082f);
                    Neck(rings, 0.582f, 0.076f, 0.074f);
                    Neck(rings, 0.56f, 0.066f, 0.066f);
                    break;
                case JacketStyle.Flannel:
                    Neck(rings, 0.54f, 0.096f, 0.088f);
                    Neck(rings, 0.575f, 0.084f, 0.08f);
                    Neck(rings, 0.588f, 0.08f, 0.078f);
                    Neck(rings, 0.565f, 0.066f, 0.066f);
                    break;
                default:
                    // Stands up, zipped to the chin
                    Neck(rings, 0.54f, 0.1f, 0.09f);
                    Neck(rings, 0.555f, 0.091f, 0.087f);
                    Neck(rings, 0.6f, 0.096f, 0.094f);
                    Neck(rings, 0.605f, 0.086f, 0.085f);
                    Neck(rings, 0.575f, 0.068f, 0.068f);
                    break;
            }
        }

        private static void Neck(List<BodySection> rings, float y, float a, float b)
        {
            rings.Add(new BodySection(y, a, b, 0f, 0.004f));
        }

        // A pocket across the front, stuffed a little: wide says how far round it goes at its foot and at
        // its top (1 is right round to the back). It wears the trunk's own cloth
        private static void FrontPocket(Tailor sewn, JacketStyle jacket, bool tucked, float low, float high, float wideLow, float wideHigh, float fat, bool trim)
        {
            Func<float, float, Vec3> at = (s, t) =>
            {
                float turn = (s * 2f - 1f) * Mix(wideLow, wideHigh, t) * 0.5f, y = Mix(low, high, t);
                return OnTrunk(jacket, tucked, turn, y, -0.004f + (fat + 0.004f) * Cushion(s, 0.16f) * Cushion(t, 0.22f));
            };
            if (trim) sewn.Patch(8, 4, at, ClothSwatch.Trim);
            else sewn.Patch(8, 4, at, (s, t) => ClothesPaint.Place(ClothArea.Trunk, (s * 2f - 1f) * Mix(wideLow, wideHigh, t) * 0.5f, Mix(low, high, t)));
        }

        // The flap over a pocket, in the trim's colour: a pad with a shallow point in the middle
        private static void PocketFlap(Tailor sewn, JacketStyle jacket, bool tucked, float turn, float low, float high, float wide, float fat)
        {
            int across = wide > 0.2f ? 8 : 6;
            sewn.Patch(across, 4, (s, t) =>
            {
                // Its edges are where the pattern is close, so that its corners are round
                float side = MathF.Sin((s - 0.5f) * MathF.PI), up = 0.5f + 0.5f * MathF.Sin((t - 0.5f) * MathF.PI);
                float foot = low + 0.012f * MathF.Abs(side), round = Cushion(s, 0.17f) * Cushion(t, 0.26f);
                return OnTrunk(jacket, tucked, turn + side * wide * 0.5f, Mix(foot, high, up), -0.005f + (fat + 0.005f) * round);
            }, ClothSwatch.Trim);
        }

        // Turned down over itself all round, with two points in front
        private static void ShirtCollar(Tailor sewn)
        {
            for (int side = -1; side <= 1; side += 2)
            {
                int k = side;
                sewn.Patch(7, 2, (s, t) =>
                {
                    float round = k > 0 ? s : 1f - s;                       // 0 in front, 1 behind
                    float turn = Mix(0.05f, 1f, round) * k, angle = turn * MathF.PI;
                    float point = MathF.Max(0f, 1f - round * 5f);           // the points reach down on the chest
                    float y = Mix(0.535f - 0.045f * point, 0.592f, t), r = t < 0.25f ? 0.124f : t < 0.75f ? 0.107f : 0.08f;
                    return V(MathF.Sin(angle) * r, y - 0.004f * MathF.Cos(angle), 0.004f + MathF.Cos(angle) * (r - 0.004f + 0.012f * point * (1f - t)));
                }, ClothSwatch.Trim);
            }
        }

        // Lying on the shoulders, open to the front: a sack bent round the neck, its point down the back
        private static void Hood(Tailor sewn)
        {
            const int Round = 12, About = 8;
            Func<float, float, Vec3> skin = (s, t) =>
            {
                float side = s * 2f - 1f, back = MathF.Cos(side * MathF.PI * 0.5f);     // 1 behind, 0 at its ends
                float azimuth = MathF.PI + side * 2.35f, about = (t * 2f - 1f) * MathF.PI;
                float across = 0.017f + 0.034f * back, up = 0.02f + 0.045f * back * back;
                float r = 0.1f + 0.028f * back + across * MathF.Cos(about);
                float y = 0.556f - 0.018f * back + up * MathF.Sin(about) - 0.03f * back * back * back * MathF.Max(0f, MathF.Cos(about));
                return V(MathF.Sin(azimuth) * r, y, 0.004f + MathF.Cos(azimuth) * r);
            };
            // Outside in the jacket's colour, and what shows of the inside, up by the neck, in the trim's
            sewn.Patch(Round, About - 3, (s, t) => skin(s, Mix(0.06f, 0.69f, t)), ClothSwatch.Main);
            sewn.Patch(Round, 3, (s, t) => skin(s, Mix(0.69f, 1.06f, t)), ClothSwatch.Trim);
        }

        // Two of them hang down the front
        private static void Cords(Tailor sewn, JacketStyle jacket)
        {
            for (int side = -1; side <= 1; side += 2)
            {
                float turn = side * 0.075f;
                sewn.Patch(2, 3, (s, t) =>
                {
                    float low = side > 0 ? 0.37f : 0.385f;
                    return OnTrunk(jacket, false, turn + (s - 0.5f) * 0.03f * (t < 0.2f ? 1.5f : 1f), Mix(low, 0.53f, t), s > 0.25f && s < 0.75f ? 0.011f : -0.002f);
                }, ClothSwatch.Trim);
            }
        }

        #region Sleeves

        private static float SleeveEase(JacketStyle jacket, float y)
        {
            switch (jacket)
            {
                case JacketStyle.Puffer: return 0.021f;
                case JacketStyle.Anorak: return 0.013f;
                case JacketStyle.Hooded:
                case JacketStyle.Varsity: return 0.014f;
                case JacketStyle.Zigzag: return Mix(0.017f, 0.012f, Rise(y, 0f, 0.3f));
                default: return 0.011f;
            }
        }

        private static float CuffEase(JacketStyle jacket, float y)
        {
            float loose = SleeveEase(jacket, 0.32f);
            switch (jacket)
            {
                // Pulled in by the ribbing
                case JacketStyle.Hooded:
                case JacketStyle.Varsity: return y < 0.2f ? loose + 0.004f * Rise(y, 0.05f, 0.18f) : Mix(loose + 0.004f, 0.012f, Rise(y, 0.225f, 0.25f));
                case JacketStyle.Puffer: return Mix(loose, 0.02f, Rise(y, 0f, 0.3f));
                default: return Mix(loose, 0.016f, Rise(y, 0f, 0.3f));
            }
        }

        private static BodyMesh UpperSleeve(JacketStyle jacket)
        {
            var sewn = new Tailor();
            List<BodySection> rings = jacket == JacketStyle.Puffer
                ? Limb(UpperArmLoft, y => SleeveEase(jacket, y) - Seam(y), true, SleeveRolls(0f, 0.32f))
                : Limb(UpperArmLoft, y => SleeveEase(jacket, y), true, 0f, 0.07f, 0.15f, 0.23f, 0.32f);
            sewn.Tube(rings, jacket == JacketStyle.Puffer ? SleeveRollSides : SleeveSides, ClothArea.Upper);
            return sewn.Finish();
        }

        private static BodyMesh LowerSleeve(JacketStyle jacket)
        {
            var sewn = new Tailor();
            List<BodySection> rings = jacket == JacketStyle.Puffer
                ? Limb(ForearmLoft, y => CuffEase(jacket, y) - Seam(y), false, SleeveRolls(0f, 0.3f))
                : Limb(ForearmLoft, y => CuffEase(jacket, y), false, 0f, 0.07f, 0.15f, 0.22f, 0.25f, 0.302f);
            TurnIn(rings, 0.006f, 0.033f);
            sewn.Tube(rings, jacket == JacketStyle.Puffer ? SleeveRollSides : SleeveSides, ClothArea.Lower);
            return sewn.Finish();
        }

        // How far a quilted sleeve is drawn in at a height: at the seams only
        private static float Seam(float y)
        {
            float t = y / SleeveRoll;
            t -= MathF.Floor(t + 0.5f);
            return MathF.Abs(t) < 0.05f ? 0.012f : 0f;
        }

        private static float[] SleeveRolls(float from, float to)
        {
            var heights = new List<float>();
            for (float seam = from; seam <= to + 0.001f; seam += SleeveRoll)
            {
                heights.Add(seam);
                if (seam + SleeveRoll * 0.25f < to) heights.Add(seam + SleeveRoll * 0.25f);
                if (seam + SleeveRoll * 0.75f < to) heights.Add(seam + SleeveRoll * 0.75f);
            }
            return heights.ToArray();
        }

        #endregion
    }
}
