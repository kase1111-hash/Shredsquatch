using System;
using Shredsquatch.Art;

namespace Shredsquatch.Terrain
{
    /// <summary>
    /// Fits a scattered rail to the snow under it: the line follows the slope at its Top height
    /// (pitched to the end-to-end chord, quantised to half a degree so models are shared), never
    /// buried by a hump nor floating far over a dip, and its ride-on ramp clears the snow it
    /// crosses. No randomness: the rail's spot and heading come from the generator's stream.
    /// Engine-free.
    /// </summary>
    public static class ScatterRails
    {
        /// <summary>Metres between the snow samples along the rail's axis.</summary>
        public const float SampleStep = 1f;
        /// <summary>The steepest climb (negative pitch) a rail may follow (degrees).</summary>
        public const float MinPitch = -4f;
        /// <summary>The steepest fall a rail may follow (degrees).</summary>
        public const float MaxPitch = 28f;
        /// <summary>The most a line is raised over its end-to-end plane to clear a hump (m).</summary>
        public const float MaxLift = 0.1f;
        /// <summary>The most a line may stand over the snow beyond its Top (m): deeper dips reject it.</summary>
        public const float MaxFloat = 0.5f;
        /// <summary>The steepest the ride-on ramp may rise over the snow (degrees).</summary>
        public const float MaxRampOverSnow = 35f;
        /// <summary>A rail's reservation reaches this far before its ramp and past its end (m).</summary>
        public const float Reach = 4f;
        /// <summary>A rail's reservation reaches this far either side of its axis (m).</summary>
        public const float Across = 2.5f;
        /// <summary>The snow may stand this far above the ramp's top face before it pokes through (m).</summary>
        public const float RampClear = 0.1f;
        /// <summary>The most the ramp's start may stand over the snow (m): a taller step rejects the rail.</summary>
        public const float MaxRampStep = 0.3f;

        /// <summary>The number of snow samples Plan wants: from -EntryRamp every SampleStep to Length or beyond.</summary>
        public static int SampleCount(in RailSpec spec)
        {
            return (int)Math.Ceiling((spec.EntryRamp + spec.Length) / SampleStep - 1e-4) + 1;
        }

        /// <summary>
        /// The rail's plan. snow[k] is the snow height at along = -spec.EntryRamp + k SampleStep
        /// (k = 0..n, the last sample at Length or beyond) on the rail's axis, along measured from
        /// the line's uphill end. Rejects "pitch" outside MinPitch..MaxPitch, "hump" when the snow
        /// rises more than MaxLift over the end-to-end plane, "dip" when the line would stand more
        /// than Top + MaxFloat over the snow, and "ramp" when the snow pokes through the ramp or
        /// the ramp rises more steeply than MaxRampOverSnow
        /// or starts more than MaxRampStep over the snow.
        /// </summary>
        public static RailPlan Plan(in RailSpec spec, float[] snow)
        {
            var plan = new RailPlan();
            float l = spec.Length, e = spec.EntryRamp, top = spec.Top;
            if (snow == null || snow.Length < 2 || l <= 0f) return Rejected(plan, "pitch");

            float hS = Snow(snow, e, 0f);
            float hE = Snow(snow, e, l);
            double raw = Math.Atan2(hS - hE, l) * 180.0 / Math.PI;
            float pitch = (float)(Math.Round(raw * 2.0) * 0.5);
            plan.PitchDeg = pitch;
            if (pitch < MinPitch || pitch > MaxPitch) return Rejected(plan, "pitch");
            float t = (float)Math.Tan(pitch * Math.PI / 180.0);

            // The snow under the line against the plane through the uphill end
            float rise = 0f;
            for (int k = 0; k < snow.Length; k++)
            {
                float s = -e + k * SampleStep;
                if (s < 0f || s > l) continue;
                rise = Math.Max(rise, snow[k] - (hS - s * t));
            }
            rise = Math.Max(rise, hE - (hS - l * t));
            if (rise > MaxLift) return Rejected(plan, "hump");
            float lift = Math.Max(0f, rise);
            plan.Lift = lift;

            float deepest = 0f;
            for (int k = 0; k < snow.Length; k++)
            {
                float s = -e + k * SampleStep;
                if (s < 0f || s > l) continue;
                deepest = Math.Max(deepest, LineY(hS, top, lift, t, s) - snow[k]);
            }
            deepest = Math.Max(deepest, LineY(hS, top, lift, t, l) - hE);
            if (deepest > top + MaxFloat) return Rejected(plan, "dip");

            // The ramp starts where RailArt draws it: RampLift over the line's plane carried back to -EntryRamp
            float lineStart = LineY(hS, top, lift, t, 0f);
            float rampStart = hS + lift + e * t + RailArt.RampLift;
            if (rampStart - snow[0] > MaxRampStep) return Rejected(plan, "ramp");
            if (Math.Atan((top + lift - RailArt.RampLift) / Math.Max(e, 1e-3f)) * 180.0 / Math.PI > MaxRampOverSnow)
            {
                return Rejected(plan, "ramp");
            }
            for (int k = 0; k < snow.Length; k++)
            {
                float s = -e + k * SampleStep;
                if (s >= 0f) break;
                float chord = rampStart + (lineStart - rampStart) * (s + e) / e;
                if (snow[k] - chord > RampClear) return Rejected(plan, "ramp");
            }

            plan.Ok = true;
            plan.LineStartY = lineStart;
            plan.LineEndY = LineY(hS, top, lift, t, l);
            plan.RampStartY = rampStart;
            return plan;
        }

        private static RailPlan Rejected(RailPlan plan, string why)
        {
            plan.Ok = false;
            plan.Reject = why;
            return plan;
        }

        private static float LineY(float hS, float top, float lift, float t, float s)
        {
            return hS + top + lift - s * t;
        }

        // The snow at along (linear between the samples, held beyond the last)
        private static float Snow(float[] snow, float entryRamp, float along)
        {
            float f = (along + entryRamp) / SampleStep;
            if (f <= 0f) return snow[0];
            int i = (int)Math.Floor(f);
            if (i >= snow.Length - 1) return snow[snow.Length - 1];
            float u = f - i;
            return snow[i] + (snow[i + 1] - snow[i]) * u;
        }
    }
}
