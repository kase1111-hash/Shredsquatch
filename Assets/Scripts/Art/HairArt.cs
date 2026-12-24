using System;
using System.Collections.Generic;
using Shredsquatch.Core;

namespace Shredsquatch.Art
{
    /// <summary>
    /// One piece of hair that swings. Its model hangs from its own origin down -Y at rest; Anchor is where that
    /// origin is, from the head's middle for a piece with no Parent, from its parent's origin otherwise.
    /// </summary>
    public sealed class HairStrand
    {
        public readonly string Name;            // of the transform; the ghost's bones are named after it
        public readonly ArtModel Model;
        public readonly Vec3 Anchor;
        public readonly int Parent;             // index in the list, always an earlier one; -1 for the head
        public readonly float Length;           // to where the next piece hangs, or its tip
        public readonly float Stiff;            // 0 hangs down whatever the head does, 1 goes where the head goes

        public HairStrand(string name, ArtModel model, Vec3 anchor, int parent, float length, float stiff = 0f)
        {
            Name = name;
            Model = model;
            Anchor = anchor;
            Parent = parent;
            Length = length;
            Stiff = stiff;
        }
    }

    /// <summary>
    /// The hair the player can pick, on the Head socket under any hat: what lies on the head, and the strands
    /// that swing (Player/HairSwing).
    /// </summary>
    /// <remarks>
    /// Hair is told by its shape alone, as it has one colour: every piece is a bundle of locks, a ridge and a
    /// furrow by turns, and ends in points that are not all as long. A piece that hangs on another comes out
    /// from under the points of the one above, as layers of hair do, so that no joint shows when they bend.
    /// The way out from under the hats: their brims come down to y -0.03 at the back, ear flaps cover the sides
    /// from 60 to 120 degrees off the nose, and the fur hat's flaps leave only a slit at 125 to 150 degrees free
    /// above y -0.1. The pigtails come out there; the other two styles go down inside the flap at the nape.
    /// </remarks>
    public static partial class HairArt
    {
        /// <summary>The parts by name: the hair, and the band that ties it (in the hat trim's colour).</summary>
        public const string HairPart = "Hair", TiePart = "HairTie";

        /// <summary>Most triangles a head of hair may have, its strands included.</summary>
        public const int TriangleBudget = 640;

        /// <summary>Most strands a style may have: the ghost keeps a bone for each.</summary>
        public const int MostStrands = 6;

        private const float Crease = 62f;
        private const float Thick = 0.013f;             // how far hair stands off the head

        // Where the tails are tied: straight behind, and off to either side
        private const float TieY = -0.058f, TieLowY = -0.099f, TieZ = -0.124f;
        private const float SideTurn = 137f, SideY = -0.052f;

        private static readonly IReadOnlyList<HairStrand>[] _made = new IReadOnlyList<HairStrand>[4];
        private static IReadOnlyList<HairStrand> _low;

        /// <summary>What does not swing. OutfitsOwn is none of them: an empty model.</summary>
        public static ArtModel Build(HairStyle style)
        {
            var b = new ModelBuilder("Hair" + style);
            switch (style)
            {
                case HairStyle.Ponytail: SweptBack(b); break;
                case HairStyle.Pigtails: Parted(b); break;
                case HairStyle.Long: Loose(b); break;
            }
            return b.Build();
        }

        /// <summary>
        /// What swings, parents first; empty for a style with nothing loose. The same list every time. The
        /// models are the same under any hat; under the fur hat a ponytail is tied lower, below its flap.
        /// </summary>
        public static IReadOnlyList<HairStrand> Strands(HairStyle style, HatStyle hat = HatStyle.OutfitsOwn)
        {
            int i = (int)style;
            if (i <= 0 || i >= _made.Length) return Array.Empty<HairStrand>();

            if (_made[i] == null)
            {
                switch (style)
                {
                    case HairStyle.Ponytail: _made[i] = Ponytail(); break;
                    case HairStyle.Pigtails: _made[i] = Pigtails(); break;
                    default: _made[i] = Flowing(); break;
                }
            }
            if (style != HairStyle.Ponytail || hat != HatStyle.Trapper) return _made[i];

            if (_low == null)
            {
                var low = new List<HairStrand>(_made[i]);
                HairStrand first = low[0];
                low[0] = new HairStrand(first.Name, first.Model, new Vec3(0f, TieLowY, -0.112f), -1, first.Length, first.Stiff);
                _low = low;
            }
            return _low;
        }

        /// <summary>
        /// What is on the back of an outfit for long hair to lie over: a coat's padding, a hood that is down,
        /// and a load, how far behind the hips' axis it reaches and how high above them. 0 and 0 for no load.
        /// </summary>
        public static void Load(RiderOutfitArt outfit, bool goldSkis, out float padding, out bool hood, out float depth, out float top)
        {
            padding = outfit.TakesClothes && outfit.Clothes.Jacket == JacketStyle.Puffer ? 0.012f : 0f;
            hood = outfit.TakesClothes && outfit.Clothes.Jacket == JacketStyle.Hooded;
            bool pack = outfit.Look == RiderLook.LostHiker;
            depth = goldSkis ? pack ? 0.315f : 0.225f : pack ? 0.255f : 0f;
            top = goldSkis ? 0.52f : pack ? 0.45f : 0f;
        }

        #region On the head

        // The colours they have where GearLook's materials are not worn: its defaults
        private static void Hair(ModelBuilder b) => b.Paint(HairPart, new ArtColor(0.42f, 0.259f, 0.149f), 0.3f).Soft(Crease);

        private static void Tie(ModelBuilder b) => b.Paint(TiePart, new ArtColor(0.95f, 0.95f, 0.92f), 0.2f).Soft(Crease);

        // Combed back from the ears to the tie, the locks lying along the way they are drawn
        private static void SweptBack(ModelBuilder b)
        {
            Hair(b);
            RiderGearArt.Patch(b, 16, 5, (s, t) =>
            {
                float side = s * 2f - 1f, away = MathF.Abs(side), behind = 1f - away * away;
                float y = Mix(Mix(-0.03f, 0.036f, t), Mix(-0.078f, 0.036f, t * t * 0.8f + t * 0.2f), behind * behind);
                bool ridge = ((int)MathF.Round(t * 5f) & 1) == 0;
                float off = Thick * (0.45f + 0.55f * behind) * (ridge ? 1.1f : 0.72f) * RiderGearArt.Cushion(s, 0.1f);
                return RiderGearArt.OnHead(180f - side * 87f, y, t <= 0f ? 0.001f : off);
            });
        }

        // Parted down the middle behind, each half combed to a tie of its own
        private static void Parted(ModelBuilder b)
        {
            Hair(b);
            for (int half = -1; half <= 1; half += 2)
            {
                int k = half;
                RiderGearArt.Patch(b, 9, 5, (s, t) =>
                {
                    float round = k > 0 ? s : 1f - s;                       // 0 by the ear, 1 at the parting
                    float azimuth = Mix(97f, 179f, round), near = MathF.Exp(-(azimuth - SideTurn) * (azimuth - SideTurn) / 700f);
                    float y = Mix(Mix(-0.062f, 0.036f, t), Mix(SideY - 0.021f, SideY + 0.09f, t), near * 0.8f);
                    bool ridge = ((int)MathF.Round(t * 5f) & 1) == 0;
                    float off = Thick * (0.4f + 0.7f * near) * (ridge ? 1.12f : 0.75f) * RiderGearArt.Cushion(round, 0.16f);
                    if (azimuth < 122f) off = MathF.Min(off, 0.0045f);      // an ear flap lies over it here
                    return RiderGearArt.OnHead(k * azimuth, y, t <= 0f ? 0.001f : off);
                });
            }
        }

        // From behind the ears all the way round and straight down past the neck, where the strands take over
        private static void Loose(ModelBuilder b)
        {
            const int Locks = 9;
            Hair(b);
            RiderGearArt.Patch(b, Locks * 2, 3, (s, t) =>
            {
                float side = s * 2f - 1f, azimuth = 180f - side * 84f;
                bool ridge = ((int)MathF.Round(s * Locks * 2) & 1) == 1;
                float y = Mix(-0.094f + 0.02f * side * side * side * side - (ridge ? 0.006f : 0f), 0.036f, t), held = MathF.Max(y, -0.046f);
                float off = (Thick + 0.002f) * (ridge ? 1.15f : 0.72f) * RiderGearArt.Cushion(s, 0.14f);
                if (azimuth < 121f || azimuth > 239f) off = MathF.Min(off, 0.0045f);
                Vec3 p = RiderGearArt.OnHead(azimuth, held, MathF.Max(off, 0.001f));
                return new Vec3(p.X, p.Y + (y - held), p.Z);                // past the widest of the head it hangs
            });
        }

        #endregion

        #region Tails

        private static IReadOnlyList<HairStrand> Ponytail()
        {
            const int Sides = 12;
            var out1 = new Vec3(0f, -0.075f, -0.05f);

            // Out behind and over, a band round it where it leaves the head
            var root = new ModelBuilder("HairPonytailRoot");
            Hair(root);
            SoftSweep.Draw(root, Sides, Bow(out1, new Vec3(0f, 0.013f, -0.0145f), 0.014f, 0.036f, 0.03f, 0.13f, 4), null, out1 * 1.12f);
            Tie(root);
            Band(root, new Vec3(0f, 0.25f, -1f), 0.004f, 0.019f);

            var middle = new ModelBuilder("HairPonytailMiddle");
            Hair(middle);
            Locks(middle, Sides, 0.03f, 37, new[]
            {
                Down(0.021f, 0f, 0.024f, 0.02f, 0.13f), Down(0f, 0f, 0.0365f, 0.0305f, 0.13f), Down(-0.045f, 0f, 0.039f, 0.031f, 0.14f), Down(-0.08f, 0f, 0.0375f, 0.0295f, 0.15f)
            }, new Vec3(0f, -0.15f, 0f));

            var tip = new ModelBuilder("HairPonytailTip");
            Hair(tip);
            Locks(tip, Sides, 0.045f, 41, new[]
            {
                Down(0.03f, 0f, 0.028f, 0.02f, 0.13f), Down(-0.005f, 0f, 0.0335f, 0.0255f, 0.14f), Down(-0.05f, 0f, 0.029f, 0.022f, 0.17f)
            }, new Vec3(0.004f, -0.115f, 0f));

            return new[]
            {
                new HairStrand("PonytailRoot", root.Build(), new Vec3(0f, TieY, TieZ), -1, out1.Length, 0.42f),
                new HairStrand("PonytailMiddle", middle.Build(), out1, 0, 0.098f, 0.12f),
                new HairStrand("PonytailTip", tip.Build(), new Vec3(0f, -0.098f, 0f), 1, 0.115f)
            };
        }

        private static IReadOnlyList<HairStrand> Pigtails()
        {
            const int Sides = 10;
            var strands = new HairStrand[4];
            for (int half = 0; half < 2; half++)
            {
                int k = half == 0 ? -1 : 1;
                string side = k < 0 ? "Left" : "Right";
                var end = new Vec3(0.078f, -0.045f, -0.03f);

                // Straight out from the head and then down: a mirror image for the other side
                var root = new ModelBuilder("HairPigtailRoot" + side);
                root.Scale(k, 1f, 1f);
                Hair(root);
                SoftSweep.Draw(root, Sides, Bow(end, new Vec3(0.02f, 0.017f, -0.006f), 0.0125f, 0.031f, 0.028f, 0.13f, 4), null, end * 1.12f);
                Tie(root);
                Band(root, new Vec3(0.93f, 0.12f, -0.42f), 0.003f, 0.0165f);

                var tip = new ModelBuilder("HairPigtailTip" + side);
                tip.Scale(k, 1f, 1f);
                Hair(tip);
                Locks(tip, Sides, 0.045f, 43, new[]
                {
                    Down(0.018f, -0.004f, 0.021f, 0.019f, 0.13f), Down(0f, 0f, 0.0315f, 0.0285f, 0.13f), Down(-0.045f, 0.006f, 0.0325f, 0.028f, 0.13f), Down(-0.09f, 0.013f, 0.0235f, 0.02f, 0.16f)
                }, new Vec3(0.03f, -0.148f, 0f));

                Vec3 tie = RiderGearArt.OnHead(SideTurn, SideY, 0.008f);
                strands[half * 2] = new HairStrand("Pigtail" + side + "Root", root.Build(), new Vec3(k * tie.X, tie.Y, tie.Z), -1, end.Length, 0.72f);
                strands[half * 2 + 1] = new HairStrand("Pigtail" + side + "Tip", tip.Build(), new Vec3(k * end.X, end.Y, end.Z), half * 2, 0.148f, 0.16f);
            }
            return strands;
        }

        private static IReadOnlyList<HairStrand> Flowing()
        {
            // Three side by side, as wide together as the back of the head, and three more on their ends
            const float Upper = 0.125f, Wide = 0.061f;
            float[] turns = { 180f, -129f, 129f };
            string[] names = { "Back", "Left", "Right" };
            var strands = new HairStrand[6];
            for (int i = 0; i < 3; i++)
            {
                var upper = new ModelBuilder("HairLongUpper" + names[i]);
                Turned(upper, turns[i]);
                Hair(upper);
                Curtain(upper, new[]
                {
                    new Fall(0.012f, Wide * 0.88f, 0.012f), new Fall(-0.06f, Wide, 0.0185f), new Fall(-0.11f, Wide * 0.98f, 0.0195f)
                }, 0.164f, 31 + i * 5);

                var lower = new ModelBuilder("HairLongLower" + names[i]);
                Turned(lower, turns[i]);
                Hair(lower);
                Curtain(lower, new[]
                {
                    new Fall(0.024f, Wide * 0.88f, 0.0105f), new Fall(-0.03f, Wide * 0.96f, 0.017f), new Fall(-0.102f, Wide * 0.82f, 0.0145f)
                }, 0.17f, 47 + i * 3);

                float angle = turns[i] * MathF.PI / 180f, off = i == 0 ? 0.121f : 0.119f;
                var anchor = new Vec3(MathF.Sin(angle) * off, -0.076f, MathF.Cos(angle) * off);
                strands[i] = new HairStrand("Long" + names[i] + "Upper", upper.Build(), anchor, -1, Upper, 0.12f);
                strands[i + 3] = new HairStrand("Long" + names[i] + "Lower", lower.Build(), new Vec3(0f, -Upper, 0f), i, 0.165f, 0.04f);
            }
            return strands;
        }

        // Its +Z out of the head, its +X along it
        private static void Turned(ModelBuilder b, float azimuth) => b.RotateY(azimuth);

        // One section of a curtain of hair: height, half its width, how far it stands out in its middle
        private readonly struct Fall
        {
            public readonly float Y, Half, Out;

            public Fall(float y, float half, float outward)
            {
                Y = y;
                Half = half;
                Out = outward;
            }

            // The corners of its outer side from one edge to the other: ridge, furrow, ridge
            public Vec3 Corner(int j)
            {
                float side = j / (float)Corners * 2f - 1f, round = MathF.Sqrt(1f - side * side * 0.9f);
                return new Vec3(side * Half, Y, Out * round + ((j & 1) == 1 ? 0.0035f : -0.0035f) * round);
            }

            public Vec3 Back => new Vec3(0f, Y, -0.007f);

            public const int Corners = 10;
        }

        // Locks side by side, flat behind, where no one looks, and each ends in a point of its own about length down
        private static void Curtain(ModelBuilder b, Fall[] falls, float length, int seed)
        {
            var behind = new Vec3(0f, 0f, -1f);
            for (int i = 0; i + 1 < falls.Length; i++)
            {
                Fall over = falls[i], under = falls[i + 1];
                for (int j = 0; j < Fall.Corners; j++)
                {
                    Vec3 a = over.Corner(j), c = over.Corner(j + 1), d = under.Corner(j + 1), e = under.Corner(j);
                    var outward = new Vec3((a.X + c.X) * 4f, 0f, 1f);
                    b.Triangle(a, c, d, outward);
                    b.Triangle(a, d, e, outward);
                }
                Vec3 left = over.Corner(0), right = over.Corner(Fall.Corners), lowLeft = under.Corner(0), lowRight = under.Corner(Fall.Corners);
                b.Triangle(left, over.Back, under.Back, behind);
                b.Triangle(left, under.Back, lowLeft, behind);
                b.Triangle(over.Back, right, lowRight, behind);
                b.Triangle(over.Back, lowRight, under.Back, behind);
            }

            Fall last = falls[falls.Length - 1];
            var random = new ArtRandom(seed);
            for (int j = 0; j < Fall.Corners; j += 2)
            {
                Vec3 before = last.Corner(j), ridge = last.Corner(j + 1), after = last.Corner(j + 2);
                float middle = MathF.Abs(ridge.X) / last.Half;
                var tip = new Vec3(ridge.X * 0.86f, -length + middle * 0.018f + 0.022f * random.Range(0f, 1f), 0.003f);
                b.Triangle(before, ridge, tip, new Vec3(-0.5f, 0f, 1f));
                b.Triangle(ridge, after, tip, new Vec3(0.5f, 0f, 1f));
                b.Triangle(before, after, tip, behind);
            }
        }

        // Rings along a bow from the origin to end, bulging out by lift in its middle, thicker as it goes
        private static SweepRing[] Bow(Vec3 end, Vec3 lift, float from, float a, float b, float flute, int count)
        {
            var rings = new SweepRing[count];
            Vec3 across = Vec3.Cross(end, lift).Normalized();
            for (int i = 0; i < count; i++)
            {
                float t = (float)i / (count - 1), k = t * (2f - t);         // fat already where it is let go
                Vec3 at = end * t + lift * (4f * t * (1f - t)), way = (end + lift * (4f - 8f * t)).Normalized();
                rings[i] = new SweepRing(at, across, Vec3.Cross(across, way), Mix(from, a, k), Mix(from, b, k), Mix(0.05f, flute, t));
            }
            return rings;
        }

        private static SweepRing Down(float y, float x, float a, float b, float flute)
        {
            return new SweepRing(new Vec3(x, y, 0f), new Vec3(1f, 0f, 0f), new Vec3(0f, 0f, 1f), a, b, flute);
        }

        // A band of wool round the root of a tail
        private static void Band(ModelBuilder b, Vec3 along, float from, float radius)
        {
            along = along.Normalized();
            Vec3 across = Vec3.Cross(along, Vec3.Up).Normalized(), outward = Vec3.Cross(across, along);
            SweepRing At(float d, float r) => new SweepRing(along * d, across, outward, r, r);
            SoftSweep.Draw(b, 8, new[] { At(from - 0.004f, radius * 0.6f), At(from, radius), At(from + 0.01f, radius), At(from + 0.014f, radius * 0.6f) });
        }

        // The end of a bundle: from its last ring every lock runs out in a point of its own, no two as far,
        // drawn in towards where the whole of it ends
        private static void Locks(ModelBuilder b, int sides, float ragged, int seed, SweepRing[] rings, Vec3 end)
        {
            SoftSweep.Draw(b, sides, rings, new Vec3(0f, rings[0].Middle.Y + 0.006f, 0f));
            SweepRing last = rings[rings.Length - 1];
            var random = new ArtRandom(seed);
            for (int j = 0; j < sides; j += 2)
            {
                Vec3 ridge = last.Corner(j, sides), before = last.Corner(j + sides - 1, sides), after = last.Corner(j + 1, sides);
                Vec3 tip = Vec3.Lerp(ridge, last.Middle, 0.45f) + (end - last.Middle) - (end - last.Middle).Normalized() * (ragged * random.Range(0f, 1f));
                Vec3 outward = ridge - last.Middle;
                b.Triangle(before, ridge, tip, outward);
                b.Triangle(ridge, after, tip, outward);
            }
        }

        private static float Mix(float a, float b, float t) => RiderGearArt.Blend(a, b, t);

        #endregion
    }
}
