using System;
using System.Collections.Generic;
using Shredsquatch.Art;

namespace Shredsquatch.Wildlife
{
    /// <summary>
    /// Where a bird sits on a tree: its body's centre, in the tree model's own space (metres
    /// from the foot of the trunk, before the tree is scaled and turned), and the way it faces
    /// (radians about +Y from +Z, in the same space).
    /// </summary>
    public struct BirdPerchSpot
    {
        public float X, Y, Z;
        public float Yaw;

        public BirdPerchSpot(float x, float y, float z, float yaw)
        {
            X = x;
            Y = y;
            Z = z;
            Yaw = yaw;
        }
    }

    /// <summary>
    /// The places on a tree's crown where birds can sit, shaped like the tree the Art kit
    /// builds: the snowy tops of a pine's middle tiers of boughs, the snow on a
    /// blue spruce's boughs and a ponderosa's tufts, the upper sides of a birch's
    /// bare branches and the snow in their forks, a dead snag's limbs and broken top. Other
    /// trees (no art) are taken as a plain cone of the given height. Every spot is out on the
    /// crown, where the bird can be seen.
    /// </summary>
    public static class BirdPerch
    {
        /// <summary>Most spots a crown offers.</summary>
        public const int MaxCandidates = 128;

        /// <summary>Birds on one tree keep at least this far apart, metres (centre to centre).</summary>
        public const float MinSpacing = 0.3f;

        /// <summary>The middle of the crown, as fractions of the tree's height: birds sit in this band.</summary>
        public const float BandLow = 0.3f;
        public const float BandHigh = 0.97f;

        // A pine's tiers, as ArtLibrary builds them (its own numbers, which the tests hold it to)
        private const int PineVariants = ArtLibrary.TieredPines;
        private const float TierOverlap = 0.56f;
        private const float SnowFrom = ArtLibrary.PineSnowLine;
        private static readonly float[] PineRows = { SnowFrom + 0.01f, SnowFrom + 0.02f };
        private const int ConeAngles = 12;
        private static readonly float[] ConeRows = { 0.5f, 0.62f, 0.74f, 0.86f };

        // How far up a tall tree's second tier the birds sit
        private static readonly float[] TallRows = { 0.06f, 0.2f, 0.36f };

        // A birch's or snag's faces no steeper than this (the up part of their normal) take a
        // bird; its centre keeps Clearance from every face of the tree (its own face is
        // PerchHeight times at least MinUp below it), so none is sat inside a fork or a limb;
        // and seats closer than Distinct are one seat (a lump's faces all meet at its top)
        private const float MinUp = 0.6f;
        private const float Clearance = BirdRig.PerchHeight * MinUp * 0.9f;
        private const float Distinct = 0.1f;

        // A face this long runs along a limb, and a bird sits across it, as birds grip a branch
        private const float LimbFace = 0.2f;

        // Where on a face a bird may sit: its middle, and toward each of its corners (the
        // weights of its three corners, in threes), so a long limb offers a row of seats
        private static readonly float[] SeatWeights =
        {
            1f / 3f, 1f / 3f, 1f / 3f,
            2f / 3f, 1f / 6f, 1f / 6f,
            1f / 6f, 2f / 3f, 1f / 6f,
            1f / 6f, 1f / 6f, 2f / 3f
        };

        // How strongly a flock prefers the side of the tree facing the rider (against a 0..1 random)
        private const float PreferToward = 0.8f;
        private const float FacingJitter = 0.6f;

        #region Pines

        /// <summary>The height of pine variant (the tip of its leader), metres before the tree's scale.</summary>
        public static float PineHeight(int variant)
        {
            variant = Wrap(variant, ArtLibrary.VariantCount(ArtKind.Pine));
            if (variant == ArtLibrary.BlueSprucePine) return ArtLibrary.BlueSpruceHeight;
            if (variant == ArtLibrary.PonderosaPine) return ArtLibrary.PonderosaHeight;

            var random = new ArtRandom(101 + variant * 17);
            return 7.6f + 0.45f * variant + random.Range(-0.3f, 0.3f);
        }

        /// <summary>
        /// How tall the Art kit's tree of kind and variant is, metres before the tree's scale
        /// (0: not a tree the kit builds).
        /// </summary>
        public static float TreeHeight(ArtKind kind, int variant)
        {
            switch (kind)
            {
                case ArtKind.Pine: return PineHeight(variant);
                case ArtKind.Birch: return 5.6f + 0.5f * Wrap(variant, 3);
                case ArtKind.DeadTree: return 3.5f + 0.4f * Wrap(variant, 3);
                default: return 0f;
            }
        }

        /// <summary>How many tiers of boughs pine variant has (one of the art kit's TieredPines, as below).</summary>
        public static int PineTiers(int variant)
        {
            return 5 + Wrap(variant, PineVariants) % 3;
        }

        /// <summary>
        /// One tier of pine variant: how high its rim of boughs is (before the tree's lean),
        /// how far out it reaches, and how tall its cone is.
        /// </summary>
        public static void PineTier(int variant, int tier, out float baseY, out float radius, out float tierHeight)
        {
            PineTier(variant, tier, out baseY, out radius, out tierHeight, out _, out _);
        }

        /// <summary>... and how far it is turned about Y and tilted about Z, degrees (each tier is its own).</summary>
        public static void PineTier(int variant, int tier, out float baseY, out float radius, out float tierHeight,
            out float turn, out float tilt)
        {
            variant = Wrap(variant, PineVariants);
            var random = new ArtRandom(101 + variant * 17);
            float height = 7.6f + 0.45f * variant + random.Range(-0.3f, 0.3f);
            float spread = variant % 3 == 1 ? 2.05f : (variant % 3 == 2 ? 1.45f : 1.75f);
            int tiers = PineTiers(variant);
            random.Range(-2.5f, 2.5f);                                  // the lean

            float crownBase = height * 0.15f;
            float crown = height * 0.93f - crownBase;
            float spacing = crown / (tiers - 1 + 1f / TierOverlap);
            tierHeight = spacing / TierOverlap;

            radius = 0f;
            turn = 0f;
            tilt = 0f;
            for (int i = 0; i <= tier && i < tiers; i++)
            {
                float t = (float)i / (tiers - 1);
                radius = spread * (1f - 0.74f * t) * random.Range(0.94f, 1.06f);
                turn = random.Range(0f, 360f);
                tilt = random.Range(-3f, 3f);
            }
            baseY = crownBase + tier * spacing;
        }

        /// <summary>How many sides pine variant's tiers have.</summary>
        public static int PineSides(int variant)
        {
            return 7 + Wrap(variant, PineVariants) % 3;
        }

        /// <summary>The lean of pine variant, degrees about Z (the whole tree tips over by it).</summary>
        public static float PineLean(int variant)
        {
            variant = Wrap(variant, PineVariants);
            var random = new ArtRandom(101 + variant * 17);
            random.Range(-0.3f, 0.3f);
            return random.Range(-2.5f, 2.5f);
        }

        // On the snow of the middle tiers: one row of birds on the ridges where the faces of a
        // tier meet, one a little higher in the middle of the faces, each sat on the snow. The
        // snow starts half way up a tier, close under the boughs of the tier above, so a seat is
        // kept only where the bird has room under them (as on a birch, Clearance from every face)
        private static int PineSpots(int variant, BirdPerchSpot[] output)
        {
            ArtModel model = ArtLibrary.Build(ArtKind.Pine, variant);
            float height = PineHeight(variant);
            int tiers = PineTiers(variant);
            int sides = PineSides(variant);
            float lean = PineLean(variant) * (MathF.PI / 180f);
            float step = 2f * MathF.PI / sides;
            float faceIn = MathF.Cos(0.5f * step);

            // Not the top tier: it is so slender that the tier below it still reaches round it
            int count = 0;
            for (int tier = 0; tier < tiers - 1; tier++)
            {
                PineTier(variant, tier, out float baseY, out float radius, out float tierHeight, out float turn, out float tilt);
                if (baseY < height * BandLow || baseY > height * 0.8f) continue;

                // The snow on the tier: from its snow line up its cone to its top
                float top = radius * 0.3f;
                float snowBase = (radius + (top - radius) * SnowFrom) * 1.07f + 0.03f;
                float snowTop = top * 1.07f + 0.03f;
                float snowRise = tierHeight * (1f - SnowFrom);

                for (int row = 0; row < PineRows.Length; row++)
                {
                    // Ridges are as far out as the cone goes; the middle of a face is a little in
                    float shrink = row == 0 ? 1f : faceIn;
                    float s = PineRows[row];
                    float r = (snowBase + (snowTop - snowBase) * (s - SnowFrom) * tierHeight / snowRise) * shrink;

                    // Out from the snow, square to its slope, by the bird's own height
                    float normalR = snowRise;
                    float normalY = (snowBase - snowTop) * shrink;
                    float normalLength = MathF.Sqrt(normalR * normalR + normalY * normalY);
                    r += normalR / normalLength * BirdRig.PerchHeight;
                    float y = s * tierHeight + normalY / normalLength * BirdRig.PerchHeight;

                    for (int k = 0; k < sides && count < output.Length; k++)
                    {
                        float angle = (k + 0.5f * row) * step;
                        BirdPerchSpot spot = OnPine(MathF.Sin(angle) * r, y, MathF.Cos(angle) * r, baseY, turn, tilt, lean);
                        if (!Clear(model, new Vec3(spot.X, spot.Y, spot.Z), Clearance)) continue;
                        output[count++] = spot;
                    }
                }
            }
            return count;
        }

        // A point of a tier (in the tier's own frame) where the model puts it: tilted about Z,
        // turned about Y, raised to the tier, and the whole tree leant about its foot
        private static BirdPerchSpot OnPine(float x, float y, float z, float baseY, float turn, float tilt, float lean)
        {
            Tip(ref x, ref y, tilt * (MathF.PI / 180f));

            float angle = turn * (MathF.PI / 180f);
            float c = MathF.Cos(angle);
            float s = MathF.Sin(angle);
            float turnedX = c * x + s * z;
            float turnedZ = c * z - s * x;
            float yaw = MathF.Atan2(turnedX, turnedZ);

            y += baseY;
            Tip(ref turnedX, ref y, lean);
            return new BirdPerchSpot(turnedX, y, turnedZ, yaw);
        }

        // About Z, the way ModelBuilder.RotateZ turns: x toward y
        private static void Tip(ref float x, ref float y, float radians)
        {
            float c = MathF.Cos(radians);
            float s = MathF.Sin(radians);
            float tippedX = c * x - s * y;
            y = s * x + c * y;
            x = tippedX;
        }

        // How far in along a bough's snow the birds sit
        private static readonly float[] BoughRows = { 0.22f, 0.62f };

        // On a blue spruce: along the ridges of the snow on its boughs. Each load is two triangles that meet
        // in its ridge (EvergreenArt), so the ridge is the two corners they share
        private static int BoughSpots(int variant, BirdPerchSpot[] output)
        {
            ArtModel model = ArtLibrary.Build(ArtKind.Pine, variant);
            float height = PineHeight(variant);
            int count = 0;
            for (int p = 0; p < model.Parts.Count; p++)
            {
                ArtPart part = model.Parts[p];
                if (part.Name != "snow") continue;

                for (int i = 0; i + 5 < part.Vertices.Count; i += 6)
                {
                    Vec3 outer = default, inner = default;
                    int shared = 0;
                    for (int k = 0; k < 3; k++)
                    {
                        Vec3 corner = part.Vertices[i + k];
                        for (int n = 3; n < 6; n++)
                        {
                            if ((part.Vertices[i + n] - corner).Length > 1e-4f) continue;
                            if (shared++ == 0) outer = corner;
                            else inner = corner;
                            break;
                        }
                    }
                    if (shared != 2) continue;
                    if (outer.Y > inner.Y) (outer, inner) = (inner, outer);

                    Vec3 up = (part.Normals[i] + part.Normals[i + 3]).Normalized();
                    for (int row = 0; row < BoughRows.Length && count < output.Length; row++)
                    {
                        Vec3 at = Vec3.Lerp(outer, inner, BoughRows[row]) + up * BirdRig.PerchHeight;
                        if (at.Y < height * BandLow || at.Y > height * BandHigh || !Clear(model, at, Clearance)) continue;
                        output[count++] = new BirdPerchSpot(at.X, at.Y, at.Z, MathF.Atan2(at.X, at.Z));
                    }
                }
            }
            return count;
        }

        #endregion

        #region Other trees

        // Birches and snags: the upper faces of their branches, limbs and snow lumps, and a
        // snag's broken top; and the snow on a ponderosa's tufts
        private static int ModelSpots(ArtKind kind, int variant, BirdPerchSpot[] output)
        {
            ArtModel model = ArtLibrary.Build(kind, variant);
            if (!model.Bounds(out _, out Vec3 max) || max.Y <= 0f) return 0;
            float height = max.Y;

            var found = new List<BirdPerchSpot>();
            for (int p = 0; p < model.Parts.Count; p++)
            {
                ArtPart part = model.Parts[p];
                if (part.Name != "snow" && part.Name != "branch" && part.Name != "wood") continue;

                for (int i = 0; i + 2 < part.Vertices.Count; i += 3)
                {
                    if (part.Normals[i].Y < MinUp) continue;
                    Vec3 a = part.Vertices[i], b = part.Vertices[i + 1], c = part.Vertices[i + 2];

                    for (int w = 0; w + 2 < SeatWeights.Length; w += 3)
                    {
                        Vec3 seat = a * SeatWeights[w] + b * SeatWeights[w + 1] + c * SeatWeights[w + 2];
                        if (seat.Y < height * BandLow || seat.Y > height * BandHigh) continue;

                        var at = new Vec3(seat.X, seat.Y + BirdRig.PerchHeight, seat.Z);
                        if (Taken(found, at, Distinct) || !Clear(model, at, Clearance)) continue;
                        found.Add(new BirdPerchSpot(at.X, at.Y, at.Z, Facing(a, b, c, at, found.Count)));
                    }
                }
            }

            // Evenly through them if there are more than fit
            int count = found.Count < output.Length ? found.Count : output.Length;
            for (int i = 0; i < count; i++)
            {
                output[i] = found[(int)((long)i * found.Count / count)];
            }
            return count;
        }

        // Which way a bird sat at on face abc looks: square to the limb if the face runs along
        // one (this way or that, by turn), else out from the tree
        private static float Facing(Vec3 a, Vec3 b, Vec3 c, Vec3 at, int turn)
        {
            Vec3 along = Longest(a, b, c);
            float flat = MathF.Sqrt(along.X * along.X + along.Z * along.Z);
            if (along.Length >= LimbFace && flat > 1e-3f)
            {
                float sign = (turn & 1) == 0 ? 1f : -1f;
                return MathF.Atan2(along.Z * sign, -along.X * sign);
            }
            return at.X * at.X + at.Z * at.Z > 1e-6f ? MathF.Atan2(at.X, at.Z) : 0f;
        }

        // The longest edge of triangle abc
        private static Vec3 Longest(Vec3 a, Vec3 b, Vec3 c)
        {
            Vec3 ab = b - a, bc = c - b, ca = a - c;
            float lab = Vec3.Dot(ab, ab), lbc = Vec3.Dot(bc, bc), lca = Vec3.Dot(ca, ca);
            if (lab >= lbc && lab >= lca) return ab;
            return lbc >= lca ? bc : ca;
        }

        // Whether a seat already found is within distance of at
        private static bool Taken(List<BirdPerchSpot> found, Vec3 at, float distance)
        {
            for (int i = 0; i < found.Count; i++)
            {
                float dx = found[i].X - at.X;
                float dy = found[i].Y - at.Y;
                float dz = found[i].Z - at.Z;
                if (dx * dx + dy * dy + dz * dz < distance * distance) return true;
            }
            return false;
        }

        /// <summary>Whether no face of model comes within distance of at (the owls ask too).</summary>
        internal static bool Clear(ArtModel model, Vec3 at, float distance)
        {
            float limit = distance * distance;
            for (int p = 0; p < model.Parts.Count; p++)
            {
                List<Vec3> vertices = model.Parts[p].Vertices;
                for (int i = 0; i + 2 < vertices.Count; i += 3)
                {
                    Vec3 a = vertices[i], b = vertices[i + 1], c = vertices[i + 2];
                    if (Apart(at.X, a.X, b.X, c.X, distance) || Apart(at.Y, a.Y, b.Y, c.Y, distance)
                        || Apart(at.Z, a.Z, b.Z, c.Z, distance)) continue;

                    Vec3 gap = at - ClosestOnTriangle(at, a, b, c);
                    if (Vec3.Dot(gap, gap) < limit) return false;
                }
            }
            return true;
        }

        // Whether value is more than distance outside the span of a, b and c
        private static bool Apart(float value, float a, float b, float c, float distance)
        {
            return value + distance < MathF.Min(a, MathF.Min(b, c)) || value - distance > MathF.Max(a, MathF.Max(b, c));
        }

        // The point of triangle abc closest to p (Ericson, Real-Time Collision Detection 5.1.5)
        private static Vec3 ClosestOnTriangle(Vec3 p, Vec3 a, Vec3 b, Vec3 c)
        {
            Vec3 ab = b - a, ac = c - a, ap = p - a;
            float d1 = Vec3.Dot(ab, ap), d2 = Vec3.Dot(ac, ap);
            if (d1 <= 0f && d2 <= 0f) return a;

            Vec3 bp = p - b;
            float d3 = Vec3.Dot(ab, bp), d4 = Vec3.Dot(ac, bp);
            if (d3 >= 0f && d4 <= d3) return b;

            float vc = d1 * d4 - d3 * d2;
            if (vc <= 0f && d1 >= 0f && d3 <= 0f) return a + ab * (d1 / (d1 - d3));

            Vec3 cp = p - c;
            float d5 = Vec3.Dot(ab, cp), d6 = Vec3.Dot(ac, cp);
            if (d6 >= 0f && d5 <= d6) return c;

            float vb = d5 * d2 - d1 * d6;
            if (vb <= 0f && d2 >= 0f && d6 <= 0f) return a + ac * (d2 / (d2 - d6));

            float va = d3 * d6 - d5 * d4;
            if (va <= 0f && d4 - d3 >= 0f && d5 - d6 >= 0f) return b + (c - b) * ((d4 - d3) / (d4 - d3 + d5 - d6));

            float denominator = va + vb + vc;
            if (denominator <= 1e-12f) return a;
            return a + ab * (vb / denominator) + ac * (vc / denominator);
        }

        /// <summary>
        /// The spots on a tree with no art (a stand-in, a decorated prop), taken as a plain cone
        /// height metres tall. Returns how many were written.
        /// </summary>
        public static int ConeCandidates(float height, BirdPerchSpot[] output)
        {
            if (height <= 0.5f) height = 0.5f;

            int count = 0;
            for (int row = 0; row < ConeRows.Length; row++)
            {
                float f = ConeRows[row];
                float r = 0.3f * height * (0.97f - f) + 0.12f + BirdRig.PerchHeight;
                float y = height * f + BirdRig.PerchHeight;
                for (int k = 0; k < ConeAngles && count < output.Length; k++)
                {
                    float angle = (k + 0.5f * row) * (2f * MathF.PI / ConeAngles);
                    output[count++] = new BirdPerchSpot(MathF.Sin(angle) * r, y, MathF.Cos(angle) * r, angle);
                }
            }
            return count;
        }

        /// <summary>
        /// The spots on one of the tree line's glade trees height metres tall, round its second tier
        /// (light: as the Low quality level draws it). Returns how many were written.
        /// </summary>
        public static int TallCandidates(float height, bool light, BirdPerchSpot[] output)
        {
            TreeLineArt.GladeSecondTier(height, light, out float baseY, out float apex, out float radius);
            int count = 0;
            for (int row = 0; row < TallRows.Length; row++)
            {
                // A little inside the round cone: the tier's faces are flat between its ridges
                float f = TallRows[row];
                float r = radius * (1f - f) * 0.94f;
                float y = baseY + apex * f + BirdRig.PerchHeight;
                for (int k = 0; k < ConeAngles && count < output.Length; k++)
                {
                    float angle = (k + 0.5f * row) * (2f * MathF.PI / ConeAngles);
                    output[count++] = new BirdPerchSpot(MathF.Sin(angle) * r, y, MathF.Cos(angle) * r, angle);
                }
            }
            return count;
        }

        #endregion

        /// <summary>
        /// Every spot on the crown of a tree of kind and variant (Pine, Birch or DeadTree; any
        /// other kind is a cone otherHeight metres tall). Returns how many were written.
        /// </summary>
        public static int Candidates(ArtKind kind, int variant, float otherHeight, BirdPerchSpot[] output)
        {
            switch (kind)
            {
                case ArtKind.Pine:
                    // Two of the pines are not built of plain tiers: birds sit on the snow of the blue
                    // spruce's boughs, and on the flat tops of the ponderosa's tufts
                    variant = Wrap(variant, ArtLibrary.VariantCount(kind));
                    if (variant == ArtLibrary.BlueSprucePine) return BoughSpots(variant, output);
                    return variant == ArtLibrary.PonderosaPine ? ModelSpots(kind, variant, output) : PineSpots(variant, output);
                case ArtKind.Birch:
                case ArtKind.DeadTree: return ModelSpots(kind, variant, output);
                default: return ConeCandidates(otherHeight, output);
            }
        }

        /// <summary>
        /// Pick count spots for a flock out of candidates, at least MinSpacing apart where the
        /// crown has room, more of them on the side toward (towardX, towardZ) (the way the rider
        /// will see the tree from; any length, none: no side), each bird facing out from the
        /// tree give or take. The same seed gives the same flock. scores and taken are scratch
        /// at least candidateCount long. Returns how many were written to output.
        /// </summary>
        public static int Choose(BirdPerchSpot[] candidates, int candidateCount, int count, int seed,
            float towardX, float towardZ, BirdPerchSpot[] output, float[] scores, bool[] taken)
        {
            if (candidateCount > candidates.Length) candidateCount = candidates.Length;
            if (count > output.Length) count = output.Length;
            if (candidateCount <= 0 || count <= 0) return 0;

            var random = new ArtRandom(seed);
            float towardLength = MathF.Sqrt(towardX * towardX + towardZ * towardZ);
            float tx = towardLength > 1e-4f ? towardX / towardLength : 0f;
            float tz = towardLength > 1e-4f ? towardZ / towardLength : 0f;

            for (int i = 0; i < candidateCount; i++)
            {
                BirdPerchSpot spot = candidates[i];
                float reach = MathF.Sqrt(spot.X * spot.X + spot.Z * spot.Z);
                float facing = reach > 1e-4f ? (spot.X * tx + spot.Z * tz) / reach : 0f;
                scores[i] = random.Next() + PreferToward * facing;
                taken[i] = false;
            }

            int chosen = 0;
            float spacing = MinSpacing;
            while (chosen < count)
            {
                int best = -1;
                for (int i = 0; i < candidateCount; i++)
                {
                    if (taken[i] || (best >= 0 && scores[i] <= scores[best])) continue;
                    if (spacing > 0f && TooClose(candidates[i], output, chosen, spacing)) continue;
                    best = i;
                }

                if (best < 0)
                {
                    // A small crown: let them sit closer, then anywhere left
                    if (spacing <= 0f) break;
                    spacing = spacing > 0.15f ? spacing * 0.5f : 0f;
                    continue;
                }

                taken[best] = true;
                BirdPerchSpot pick = candidates[best];
                pick.Yaw += random.Range(-FacingJitter, FacingJitter);
                output[chosen++] = pick;
            }
            return chosen;
        }

        private static bool TooClose(BirdPerchSpot spot, BirdPerchSpot[] chosen, int count, float spacing)
        {
            for (int i = 0; i < count; i++)
            {
                float dx = spot.X - chosen[i].X;
                float dy = spot.Y - chosen[i].Y;
                float dz = spot.Z - chosen[i].Z;
                if (dx * dx + dy * dy + dz * dz < spacing * spacing) return true;
            }
            return false;
        }

        private static int Wrap(int variant, int count)
        {
            return ((variant % count) + count) % count;
        }
    }
}
