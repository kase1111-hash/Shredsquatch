using System;
using Shredsquatch.Art;
using Shredsquatch.Tracks;

namespace Shredsquatch.Rendering
{
    /// <summary>
    /// The wisps of fog in the mountain's low places (Terrain.FogWispLayout has the places): five long flat puffs each that slide with the
    /// wind and breathe. Thickest at dawn, thin at midday, none in a storm. Fog may never hide what a rider is about
    /// to reach: a wisp thins out from ThinFrom metres ahead and is gone at GoneAt, so nothing nearer than that is ever behind one.
    /// Engine-free; FogWisps is its place in the game.
    /// </summary>
    public static class FogWispRules
    {
        /// <summary>
        /// The puffs of a wisp, and how many wisps are drawn at once: more than ever stand in one picture, so that none has to
        /// give way to another. What they cost is what they cover, and that has its own limit (FillLimit).
        /// </summary>
        public const int Puffs = 5, Most = 32;

        /// <summary>A puff is three rows of two points, so that it can be clear at its foot.</summary>
        public const int PuffVertices = 6, PuffIndices = 12;

        public const int Vertices = Most * Puffs * PuffVertices, Indices = Most * Puffs * PuffIndices;

        /// <summary>A wisp is gone at GoneAt metres in front of the eye and all there from ThinFrom.</summary>
        public const float GoneAt = 7f, ThinFrom = 26f;

        /// <summary>It begins to fade into the distance here and is not there past Far (m)...</summary>
        public const float FadeFrom = 90f, Far = 150f;

        /// <summary>...or past this many times the visibility (where the haze hides half): some of it is still seen there, and at night that is not far.</summary>
        public const float SightShare = 1.5f;

        /// <summary>How thick a puff is at its thickest, 0 to 1.</summary>
        public const float Strength = 0.42f;

        /// <summary>How long and how tall a puff is (m).</summary>
        public const float MinLong = 15f, MaxLong = 23f, MinTall = 2.6f, MaxTall = 3.8f;

        /// <summary>A puff slides this far through its wisp, coming up at one end and going at the other (m).</summary>
        public const float Slide = 40f;

        /// <summary>From one puff to the next, nearer or further off (m): together they lie over the hollow and not in a line.</summary>
        public const float Deep = 4.5f;

        /// <summary>Metres a second it slides in still air, and in a wind at most.</summary>
        public const float SlowSlide = 0.3f, FastSlide = 0.8f;

        /// <summary>Past Most, the farthest thin out over this many metres before a nearer one takes their place.</summary>
        public const float CrowdedOver = 14f;

        /// <summary>No puff reaches further to the side of its wisp's place than this (m).</summary>
        public const float Reach = 35f;

        // Wisps behind one another are together no thicker than this share of one
        private const float Together = 0.95f;

        // How far to either side of its place a wisp is at its thickest, how far there is enough of it to count, and how far up or down (m)
        private const float ThickWide = 5f, ThinWide = 24f, ThinHigh = 8f;

        // This much further off (m) a wisp takes only what the nearer one leaves; side by side they share alike
        private const float GivesWay = 40f;

        // The atlas's puffs fade towards their edges: a quad is this many times as large as the mist seen on it, and the
        // empty rim of the picture is left out (a share of its width)
        private const float Fills = 1.3f, Rim = 0.12f;

        #region How much

        /// <summary>How much fog the hour has, 0-1, by the distance down the mountain (km): most at dawn, least at midday.</summary>
        public static float Hour(float distanceKm)
        {
            float km = DayCycle.DayKmAt(distanceKm);
            const float dawn = 1f, midday = 0.45f, dusk = 0.9f, night = 0.85f;
            if (km < DayCycle.DuskStartKm) return dawn + (midday - dawn) * Smooth((km - 2f) / 1.6f);
            if (km < DayCycle.NightStartKm) return midday + (dusk - midday) * Smooth((km - DayCycle.DuskStartKm) / 1.2f);
            float first = dusk + (night - dusk) * Smooth((km - DayCycle.NightStartKm) / 0.6f);
            return first + (dawn - first) * Smooth((km - (DayCycle.DayKm - 0.6f)) / 0.6f);
        }

        /// <summary>How far off a wisp can be and still be drawn, for how far the rider sees (m).</summary>
        public static float Sight(float visibility) => Math.Min(Far, SightShare * visibility);

        /// <summary>
        /// The share of a wisp that is drawn depth metres in front of the eye: 0 up to GoneAt, all of it from ThinFrom, and
        /// thinning out again up to sight (Sight).
        /// </summary>
        public static float Share(float depth, float sight)
        {
            if (!(depth > GoneAt) || !(depth < sight)) return 0f;
            return There(depth) * (1f - Smooth((depth - sight * (FadeFrom / Far)) / (sight * (1f - FadeFrom / Far))));
        }

        /// <summary>The whole pictures the fog may cover: past it the largest are drawn smaller.</summary>
        public static float FillLimit(bool light) => light ? 0.12f : 0.30f;

        /// <summary>How far the fog has slid on after seconds more in a wind of windX (m/s, + to the right).</summary>
        public static float Slid(float slid, float seconds, float windX)
        {
            if (!(seconds > 0f)) return slid;
            float speed = Math.Min(FastSlide, SlowSlide + 0.06f * Math.Abs(windX));
            return slid + (windX < -0.5f ? -speed : speed) * seconds;
        }

        #endregion

        #region Drawing

        /// <summary>
        /// Puts a wisp in its place among the count nearest ones in near (Most + 1 long, the nearest first) if any of it can be in
        /// the picture. Returns how many there are now. Crowd comes after the last.
        /// </summary>
        public static int Take(FogWisp[] near, int count, in SoftEye eye, float sight, in FogWisp wisp)
        {
            Vec3 ahead = Ahead(eye), to = wisp.At - eye.Position;
            float far = MathF.Sqrt(to.X * to.X + to.Z * to.Z), depth = Vec3.Dot(to, ahead);
            if (!(depth < sight) || !(depth > GoneAt) || !(InPicture(eye, Aside(to, ahead), depth) > 0f)) return count;
            if (count == near.Length && far >= near[count - 1].Far) return count;

            int at = count < near.Length ? count++ : count - 1;
            for (; at > 0 && near[at - 1].Far > far; at--) near[at] = near[at - 1];
            near[at] = wisp;
            near[at].Far = far;
            near[at].Fade = 1f;
            return count;
        }

        /// <summary>Thins out those about to be crowded out of near, which Take has filled. Returns how many are to be drawn.</summary>
        public static int Crowd(FogWisp[] near, int count)
        {
            if (count <= Most) return count;
            for (int i = 0; i < Most; i++) near[i].Fade = Smooth((near[Most].Far - near[i].Far) / CrowdedOver);
            return Most;
        }

        /// <summary>
        /// Draws the wisps standing at spots (world space; the first count, the nearest first) into mesh: the farthest first, as
        /// they lie behind one another. amount: the hour's and the weather's share, 0-1; foot and crest their colours (Foot, Crest).
        /// Returns the whole pictures they cover. How thick and how large each is follows from where they all stand and from
        /// nothing else, without a step anywhere: a wisp that switched on or off would be seen to blink.
        /// </summary>
        public static float Draw(SoftMesh mesh, in SoftEye eye, FogWisp[] spots, int count, float time, float slid, ArtColor foot, ArtColor crest, float amount, float sight, bool light)
        {
            Vec3 ahead = Ahead(eye);
            Thickness(eye, ahead, spots, count, amount, sight);
            Sizes(spots, count, FillLimit(light) * 0.9f);

            float covered = 0f;
            for (int i = count - 1; i >= 0; i--)
            {
                if (spots[i].Shown < 0.01f) continue;
                covered += Fill(eye, ahead, spots[i], spots[i].Size, true);
                Wisp(mesh, eye, ahead, spots[i], time, slid, foot, crest);
            }
            return covered;
        }

        // How thick each is. Those behind one another share what one may have, the nearest first, so that all of them together are
        // still seen through: where they overlap in full their shares add up to no more than Together
        private static void Thickness(in SoftEye eye, Vec3 ahead, FogWisp[] spots, int count, float amount, float sight)
        {
            for (int i = 0; i < count; i++)
            {
                ref FogWisp spot = ref spots[i];
                Vec3 to = spot.At - eye.Position;
                float depth = Vec3.Dot(to, ahead), aside = Aside(to, ahead);
                float share = Share(depth, sight) * InPicture(eye, aside, depth);
                spot.Alone = spot.Strength * amount * spot.Fade * share;
                spot.Shown = spot.Alone;
                if (!(spot.Alone > 0f)) continue;

                spot.Room = share;
                spot.Full = Fill(eye, ahead, spot, 1f, false);
                spot.Near = 1f / depth;
                spot.Right = aside * spot.Near;
                spot.High = to.Y * spot.Near;
            }

            for (int i = 0; i < count; i++)
            {
                if (!(spots[i].Alone > 0f)) continue;
                float before = 0f, beside = spots[i].Alone, depth = 1f / spots[i].Near;
                for (int k = 0; k < count; k++)
                {
                    if (k == i || !(spots[k].Alone > 0f)) continue;
                    float over = spots[k].Alone * Overlap(spots[i], spots[k]), nearer = (depth - 1f / spots[k].Near) / GivesWay;
                    before += over * Smooth(nearer);
                    beside += over * (1f - Smooth(Math.Abs(nearer)));
                }
                spots[i].Shown = spots[i].Alone * MathF.Max(0f, MathF.Min(1f, (Together - before) / beside));
            }
        }

        // How far two wisps stand behind one another, seen from the eye: 1 where a line of sight can go through the thick of both
        private static float Overlap(in FogWisp a, in FogWisp b)
        {
            float near = a.Near + b.Near;
            return Smooth((ThinWide * near - Math.Abs(a.Right - b.Right)) / ((ThinWide - ThickWide) * near))
                * Smooth(1f - Math.Abs(a.High - b.High) / (ThinHigh * near));
        }

        // How large each is. Every wisp may cover as much of the picture as the next, less if there is little of it left to see, and
        // the small ones leave the rest to the large: only near ones are drawn smaller, and none grows in the picture for ever
        private static void Sizes(FogWisp[] spots, int count, float limit)
        {
            float each = 0f;
            for (int pass = 0; pass <= count; pass++)
            {
                float left = limit, rooms = 0f;
                for (int i = 0; i < count; i++)
                {
                    if (!(spots[i].Alone > 0f)) continue;
                    if (pass > 0 && spots[i].Full <= each * spots[i].Room) left -= spots[i].Full;
                    else rooms += spots[i].Room;
                }
                float now = rooms > 0f ? left / rooms : float.MaxValue;
                if (now <= each) break;
                each = now;
            }
            for (int i = 0; i < count; i++)
            {
                float room = each * spots[i].Room;
                spots[i].Size = !(spots[i].Alone > 0f) ? 0f : spots[i].Full <= room ? 1f : MathF.Sqrt(room / spots[i].Full);
            }
        }

        /// <summary>
        /// The colour a wisp has low down: as bright as the snow about it, but the blue of a hollow the sun has not reached, with a
        /// little of the hour's haze. The snow is peach at dawn and pink at dusk: fog of the snow's own colour is seen by nobody.
        /// All colours are linear light.
        /// </summary>
        public static ArtColor Foot(ArtColor haze, ArtColor lit, ArtColor shade) => ArtColor.Lerp(Cool(lit, shade), haze, 0.1f).Scaled(0.84f);

        /// <summary>The colour of its crest: paler, with some of the light on loose snow in it.</summary>
        public static ArtColor Crest(ArtColor lit, ArtColor shade) => ArtColor.Lerp(Cool(lit, shade), DustCloud.Sunny(lit, shade), 0.4f);

        private static ArtColor Cool(ArtColor lit, ArtColor shade)
        {
            // Sunny has the brightness right at every hour, a little over the snow's at night
            ArtColor snow = DustCloud.Sunny(lit, shade);
            float bright = 0.2126f * snow.R + 0.7152f * snow.G + 0.0722f * snow.B;
            return new ArtColor(0.66f * bright, 0.80f * bright, MathF.Min(1f, 1.2f * bright));
        }

        // Straight ahead of the eye over level ground: the way a wisp's distance is measured, so that looking up or down moves none
        private static Vec3 Ahead(in SoftEye eye)
        {
            Vec3 ahead = Vec3.Cross(eye.Right, new Vec3(0f, 1f, 0f));
            return ahead.Length > 1e-3f ? ahead.Normalized() : eye.Forward;
        }

        // Metres to the right of the way ahead
        private static float Aside(Vec3 to, Vec3 ahead) => to.X * ahead.Z - to.Z * ahead.X;

        // 1 for a wisp whose place is between the sides of the picture, 0 for one no puff of which reaches in
        private static float InPicture(in SoftEye eye, float aside, float depth) => Smooth((depth * eye.TanHalfFov * eye.Aspect + Reach - Math.Abs(aside)) / Reach);

        private static float Long(int id) => MinLong + (MaxLong - MinLong) * ((id * 37 & 255) / 255f);
        private static float Tall(int id) => MinTall + (MaxTall - MinTall) * ((id * 91 & 255) / 255f);

        // The whole pictures the puffs of a wisp cover, drawn at size; with what is past the edges, or only what is seen
        private static float Fill(in SoftEye eye, Vec3 ahead, in FogWisp spot, float size, bool seen)
        {
            float sum = 0f;
            for (int p = 0; p < Puffs; p++)
            {
                int id = spot.Id + p * 7919;
                Vec3 to = spot.At + new Vec3(0f, Tall(id) * size * 0.5f, Off(p)) - eye.Position;
                float there = There(Vec3.Dot(to, ahead)), depth = Vec3.Dot(to, eye.Forward);
                if (!(there > 0f) || !(depth > 1f)) continue;
                float wide = Fills * size * MathF.Sqrt(Long(id) * Tall(id) * there);
                if (seen) sum += SnowDustRules.ScreenShare(wide, depth, Vec3.Dot(to, eye.Right), Vec3.Dot(to, eye.Up), eye.TanHalfFov, eye.Aspect);
                else sum += wide * wide / (4f * depth * depth * eye.TanHalfFov * eye.TanHalfFov * eye.Aspect);
            }
            return sum;
        }

        // How much is left of what stands so far ahead: none up to GoneAt. A puff thins by it and covers less, or one just in front of the
        // eye would take up the whole picture for next to nothing
        private static float There(float depth) => Smooth((depth - GoneAt) / (ThinFrom - GoneAt));

        // How far a puff stands from the middle of its wisp, up or down the mountain
        private static float Off(int puff) => (puff - (Puffs - 1) * 0.5f) * -Deep;

        private static void Wisp(SoftMesh mesh, in SoftEye eye, Vec3 ahead, in FogWisp spot, float time, float slid, ArtColor low, ArtColor crest)
        {
            // Level, and across the view
            var across = new Vec3(ahead.Z, 0f, -ahead.X);
            for (int p = 0; p < Puffs; p++)
            {
                if (!mesh.HasRoom(PuffVertices, PuffIndices)) return;

                int id = spot.Id + p * 7919;
                float through = Fraction(slid / Slide + p * 2 % Puffs / (float)Puffs + (spot.Id & 63) / 63f);
                float x = (through - 0.5f) * Slide, z = Off(p);
                Vec3 foot = spot.At + new Vec3(x, spot.RiseX * x + spot.RiseZ * z, z);

                // Measured where the puff itself stands: none of it may be nearer than GoneAt
                float near = There(Vec3.Dot(foot - eye.Position, ahead)), size = spot.Size * MathF.Sqrt(near);
                float breath = 1f + 0.14f * MathF.Sin(time * 6.2832f / (9f + (id & 7) * 0.85f) + id % 6);
                float alpha = Strength * spot.Shown * near * MathF.Min(1f, 3.2f * MathF.Min(through, 1f - through)) * (0.85f + 0.15f * breath);
                if (alpha < 0.004f) continue;

                float half = 0.5f * Fills * Long(id) * size, tall = Fills * Tall(id) * breath * size;
                Vec3 side = across * half;
                side.Y = spot.RiseX * side.X + spot.RiseZ * side.Z;
                SoftAtlas.Cell((SoftCell)(id & 3), out float u0, out float v0, out float u1, out float v1);
                float rim = (u1 - u0) * Rim;
                u0 += rim;
                u1 -= rim;

                int first = mesh.VertexCount;
                for (int row = 0; row < 3; row++)
                {
                    float up = row == 0 ? 0f : row == 1 ? 0.2f : 1f;
                    // Clear where it meets the snow, or it would be cut off there in a hard line
                    float there = row == 0 ? 0f : alpha;
                    // It lies on the snow: its thickest part low down, not halfway up
                    float v = v0 + (v1 - v0) * (row == 0 ? 0.24f : row == 1 ? 0.50f : 0.90f);
                    ArtColor colour = ArtColor.Lerp(low, crest, row == 0 ? 0f : row == 1 ? 0.12f : 1f);
                    Vec3 lift = foot + new Vec3(0f, 0.05f + tall * up, 0f);
                    mesh.Add(lift - side, colour, there, u0, v, 0f);
                    mesh.Add(lift + side, colour, there, u1, v, 0f);
                }
                mesh.Join(first, first + 2, 2);
                mesh.Join(first + 2, first + 4, 2);
            }
        }

        #endregion

        private static float Fraction(float v) => v - MathF.Floor(v);

        private static float Smooth(float t)
        {
            t = t > 0f ? (t < 1f ? t : 1f) : 0f;
            return t * t * (3f - 2f * t);
        }
    }

    /// <summary>One wisp about to be drawn, in the world: where it lies, how the snow runs on from there, how thick it is.</summary>
    public struct FogWisp
    {
        public Vec3 At;
        public float RiseX, RiseZ, Strength;

        /// <summary>1, or less for one that is about to be left out for a nearer one (FogWispRules.Crowd).</summary>
        public float Fade;

        /// <summary>From the eye, over level ground (m); FogWispRules.Take measures it.</summary>
        public float Far;

        public int Id;

        /// <summary>What FogWispRules.Draw made of it: how thick it is, as a share of a full wisp, and how long and tall, 0-1.</summary>
        public float Shown, Size;

        // Draw's own notes: how thick it would be with no other about; the room it asks for and the whole pictures it covers at its
        // full size; one over its distance, and where it stands in the picture
        internal float Alone, Room, Full, Near, Right, High;
    }
}
