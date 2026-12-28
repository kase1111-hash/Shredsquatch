using System;
using Shredsquatch.Art;

namespace Shredsquatch.Rendering
{
    /// <summary>
    /// A few villages far off among the wooded hills, seen only by their lamps at night: handfuls of small warm lights
    /// along a street or two, some brighter than others. They hang with the foothills (SkyFoothills) and slide with them as
    /// the rider crosses the mountain. By day there is nothing to see, and in a storm neither.
    /// </summary>
    public static class SkyVillageLights
    {
        /// <summary>No lamp is lower or higher than this over the slope's horizon (degrees): in the near forest's hills.</summary>
        public const float Lowest = 0.36f, Highest = 1.6f;

        // Where they are (degrees, 0 = downhill), how wide, and how many lamps
        private static readonly float[] Villages =
        {
            -37f, 6.4f, 13f,
            -6f, 3.6f, 7f,
            27f, 7.6f, 15f,
            71f, 5.0f, 9f,
            -112f, 6.0f, 11f,
            152f, 5.0f, 10f
        };

        private const uint Stream = 800u;

        public static int Count
        {
            get
            {
                int lamps = 0;
                for (int i = 2; i < Villages.Length; i += 3) lamps += (int)Villages[i];
                return lamps;
            }
        }

        /// <summary>How bright the lamps are (0-1): lit as the dusk goes, out with the morning, and lost in a storm.</summary>
        public static float Strength(SkyState sky, float clear)
        {
            float t = sky.Night * 1.6f;
            t = t < 0f ? 0f : t > 1f ? 1f : t;
            return t * (clear < 0f ? 0f : clear > 1f ? 1f : clear);
        }

        /// <summary>All the villages' lamps as one mesh, each a warm point in its own small glow.</summary>
        public static SkyMesh Build()
        {
            var specks = new SkySpecks();
            int lamp = 0;
            for (int v = 0; v < Villages.Length; v += 3)
            {
                int count = (int)Villages[v + 2];
                for (int i = 0; i < count; i++, lamp++)
                {
                    // Two streets, one over the other, climbing the hill a little
                    int street = i % 5 < 3 ? 0 : 1;
                    float x = (i + 0.5f) / count * 2f - 1f + 0.10f * SkyHash.Signed(lamp, Stream);
                    float azimuth = Villages[v] + x * Villages[v + 1] * 0.5f * (street == 0 ? 1f : 0.7f);
                    float hill = SkyFoothills.Hill(1, azimuth);
                    float above = hill * (street == 0 ? 0.58f : 0.80f) + 0.07f * x + 0.10f * SkyHash.Signed(lamp, Stream + 1u);
                    above = Math.Max(Lowest, Math.Min(Highest, above));

                    float bright = SkyHash.Unit(lamp, Stream + 2u), warm = SkyHash.Unit(lamp, Stream + 3u);
                    SkyColor color = SkyColor.Lerp(new SkyColor(1f, 0.62f, 0.26f), new SkyColor(1f, 0.88f, 0.62f), warm);
                    Vec3 at = SkyDome.Direction(above, azimuth);
                    specks.AddGlow(at, 0.17f + 0.13f * bright, 0.34f + 0.20f * bright, color);
                    specks.AddSpeck(at, 0.055f + 0.035f * bright, 0.75f + 0.25f * bright, SkyColor.Lerp(color, new SkyColor(1f, 1f, 1f), 0.35f));
                }
            }
            return specks.ToMesh();
        }
    }
}
