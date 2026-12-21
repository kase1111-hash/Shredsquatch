using System;

namespace Shredsquatch.Rendering
{
    /// <summary>
    /// The ambient light written straight into Unity's ambient probe: one colour from above (the
    /// sky's), one from the side (the equator's) and one from below (the snow's bounce), exactly,
    /// with a smooth curve between them.
    ///
    /// Unity's own trilight mode turns its three colours into the probe through a blur that
    /// mixes them. Measured in 2023.2, a face looking straight up gets 0.543 of the sky colour,
    /// 0.458 of the equator's and none of the ground's, and an upright face 0.771 of the
    /// equator's and 0.115 each of the other two. So the snow's shade, which faces up, came out
    /// lighter and greyer than the sky's blue it was meant to be: by up to 0.11 at dawn. No
    /// trilight colours can undo that blur at dawn and dusk, because the sky's would have to be
    /// negative. Hence the probe, written from the three colours directly.
    ///
    /// The probe is Unity's SphericalHarmonicsL2: nine numbers per colour channel. Its Evaluate,
    /// which is what the shaders' SampleSH gives a surface, is, for a unit normal (x, y, z),
    /// c0 + c1 y + c2 z + c3 x + c4 xy + c5 yz + c6 (3z² - 1) + c7 xz + c8 (x² - y²) (measured
    /// in 2023.2; EnvironmentAmbientTests checks it in the editor). A light that depends on the
    /// height of the normal alone, A + B y + C y², is c0 = A + C / 3, c1 = B, c6 = -C / 6,
    /// c8 = -C / 2 and the rest 0, because y² = 1/3 - (3z² - 1) / 6 - (x² - y²) / 2 on the
    /// unit sphere. From above (y = 1) that is A + B + C, from the side (y = 0) A and from below
    /// (y = -1) A - B + C, so A is the side's colour, B half the difference of above and below,
    /// and C their mean less the side's.
    /// </summary>
    public static class AmbientGradient
    {
        /// <summary>Coefficients per colour channel in the probe.</summary>
        public const int Coefficients = 9;

        /// <summary>
        /// One colour channel of the probe (linear light, as the probe holds it) for a light of up
        /// from above, side from every level direction and down from below, into c[0] to c[8].
        /// </summary>
        public static void Channel(float up, float side, float down, float[] c)
        {
            if (c == null) throw new ArgumentNullException(nameof(c));
            if (c.Length < Coefficients) throw new ArgumentException("The probe has nine coefficients per channel.", nameof(c));

            float a = side;
            float b = 0.5f * (up - down);
            float k = 0.5f * (up + down) - side;

            Array.Clear(c, 0, Coefficients);
            c[0] = a + k / 3f;
            c[1] = b;
            c[6] = -k / 6f;
            c[8] = -k / 2f;
        }

        /// <summary>What a probe channel c gives a face whose unit normal is (x, y, z): Unity's Evaluate.</summary>
        public static float Evaluate(float[] c, float x, float y, float z)
        {
            if (c == null) throw new ArgumentNullException(nameof(c));
            if (c.Length < Coefficients) throw new ArgumentException("The probe has nine coefficients per channel.", nameof(c));

            return c[0] + c[1] * y + c[2] * z + c[3] * x + c[4] * x * y + c[5] * y * z
                + c[6] * (3f * z * z - 1f) + c[7] * x * z + c[8] * (x * x - y * y);
        }

        /// <summary>The light on a face whose normal has height y (-1 facing down to 1 facing up).</summary>
        public static float At(float up, float side, float down, float y)
        {
            return side + 0.5f * (up - down) * y + (0.5f * (up + down) - side) * y * y;
        }

        /// <summary>
        /// The least light any face gets, whichever way it faces: the lower of above's and
        /// below's, or, where the curve bends up (their mean above the side's), its lowest point,
        /// which can lie a little under the side's light.
        /// </summary>
        public static float Least(float up, float side, float down)
        {
            float least = Math.Min(up, down);
            float b = 0.5f * (up - down);
            float k = 0.5f * (up + down) - side;
            if (k > 0f)
            {
                float y = -b / (2f * k);
                if (y > -1f && y < 1f) least = Math.Min(least, At(up, side, down, y));
            }
            return least;
        }
    }
}
