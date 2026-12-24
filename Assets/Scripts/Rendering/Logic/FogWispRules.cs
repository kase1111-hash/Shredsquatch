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
        /// <summary>The puffs of a wisp, and how many wisps are drawn at once; fewer on light settings.</summary>
        public const int Puffs = 5, Most = 10, MostLight = 6;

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
            return Smooth((depth - GoneAt) / (ThinFrom - GoneAt)) * (1f - Smooth((depth - sight * (FadeFrom / Far)) / (sight * (1f - FadeFrom / Far))));
        }

        /// <summary>The whole pictures the fog may cover: past it the farthest wisps are left out first.</summary>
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
        /// Draws the wisps standing at spots (world space; the first count, the nearest first) into mesh: the farthest first, as
        /// they lie behind one another, and as many as the picture has room for. amount: the hour's and the
        /// weather's share, 0-1; foot and crest their colours (Foot, Crest). Returns the whole pictures they cover.
        /// </summary>
        public static float Draw(SoftMesh mesh, in SoftEye eye, FogWisp[] spots, int count, float time, float slid, ArtColor foot, ArtColor crest, float amount, float sight, bool light)
        {
            Vec3 ahead = Ahead(eye);
            float room = FillLimit(light), used = 0f;
            for (int i = 0; i < count; i++)
            {
                ref FogWisp spot = ref spots[i];
                float depth = Vec3.Dot(spot.At - eye.Position, ahead);
                spot.Shown = spot.Strength * amount * spot.Fade * Share(depth, sight);
                if (spot.Shown <= 0f) continue;

                // One that hardly fits any more goes gently: thinner the less room would be left beside it, not smaller
                float fill = Fill(eye, spot), left = room - used - fill;
                spot.Shown *= Smooth(left / (0.25f * fill + 1e-4f));
                if (spot.Shown > 0f) used += fill;
            }

            float covered = 0f;
            for (int i = count - 1; i >= 0; i--)
            {
                if (spots[i].Shown < 0.01f) continue;
                covered += Fill(eye, spots[i]);
                Wisp(mesh, eye, ahead, spots[i], time, slid, foot, crest);
            }
            return covered;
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

        private static float Long(int id) => MinLong + (MaxLong - MinLong) * ((id * 37 & 255) / 255f);
        private static float Tall(int id) => MinTall + (MaxTall - MinTall) * ((id * 91 & 255) / 255f);

        // The whole pictures the puffs of a wisp cover
        private static float Fill(in SoftEye eye, in FogWisp spot)
        {
            Vec3 to = spot.At + new Vec3(0f, Tall(spot.Id) * 0.5f, 0f) - eye.Position;
            return Puffs * SnowDustRules.ScreenShare(MathF.Sqrt(Long(spot.Id) * Tall(spot.Id)) * Fills, Vec3.Dot(to, eye.Forward), Vec3.Dot(to, eye.Right), Vec3.Dot(to, eye.Up),
                eye.TanHalfFov, eye.Aspect);
        }

        private static void Wisp(SoftMesh mesh, in SoftEye eye, Vec3 ahead, in FogWisp spot, float time, float slid, ArtColor low, ArtColor crest)
        {
            // Level, and across the view
            var across = new Vec3(ahead.Z, 0f, -ahead.X);
            for (int p = 0; p < Puffs; p++)
            {
                if (!mesh.HasRoom(PuffVertices, PuffIndices)) return;

                int id = spot.Id + p * 7919;
                float through = Fraction(slid / Slide + p * 2 % Puffs / (float)Puffs + (spot.Id & 63) / 63f);
                float x = (through - 0.5f) * Slide, z = (p - (Puffs - 1) * 0.5f) * -Deep;
                Vec3 foot = spot.At + new Vec3(x, spot.RiseX * x + spot.RiseZ * z, z);

                // Measured where the puff itself stands: none of it may be nearer than GoneAt
                float near = Smooth((Vec3.Dot(foot - eye.Position, ahead) - GoneAt) / (ThinFrom - GoneAt));
                float breath = 1f + 0.14f * MathF.Sin(time * 6.2832f / (9f + (id & 7) * 0.85f) + id % 6);
                float alpha = Strength * spot.Shown * near * MathF.Min(1f, 3.2f * MathF.Min(through, 1f - through)) * (0.85f + 0.15f * breath);
                if (alpha < 0.004f) continue;

                float half = 0.5f * Fills * Long(id), tall = Fills * Tall(id) * breath;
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

        /// <summary>1, or less for one that is about to be left out for a nearer one.</summary>
        public float Fade;

        public int Id;

        /// <summary>What FogWispRules.Draw made of it: its share of a full wisp, 0-1.</summary>
        public float Shown;
    }
}
