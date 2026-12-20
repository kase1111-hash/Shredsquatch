using System;

namespace Shredsquatch.Wildlife
{
    /// <summary>How a bear chase ended. Add new endings at the end.</summary>
    public enum BearEnd
    {
        None,       // still on (or never started)
        Tagged,     // the rider caught it
        Outran,     // it got further ahead than the rider could see
        TimedOut,   // the chase went on too long
        Passed,     // the rider went by beside it without a tag
        Sasquatch,  // the Sasquatch came close: the bear fled off the line
        EndOfSnow,  // it reached the end of the snow above the glacier
        RunOver     // the run ended (or restarted) mid-chase
    }

    /// <summary>
    /// What the HUD shows of a bear chase, read every frame from WildlifeDirector.Bear. The
    /// default value is "no chase".
    /// </summary>
    public readonly struct BearStatus
    {
        /// <summary>A chase is on: from the moment the bear breaks into a run until it ends.</summary>
        public readonly bool Active;

        /// <summary>Metres from the rider to the bear, across the snow (planar).</summary>
        public readonly float Gap;

        /// <summary>The gap at which it gets away (it depends on the fog).</summary>
        public readonly float EscapeGap;

        /// <summary>The gap at which the rider tags it.</summary>
        public readonly float TagRadius;

        /// <summary>A throw tripped it and it is down for a moment.</summary>
        public readonly bool Stumbling;

        public BearStatus(bool active, float gap, float escapeGap, float tagRadius, bool stumbling)
        {
            Active = active;
            Gap = gap;
            EscapeGap = escapeGap;
            TagRadius = tagRadius;
            Stumbling = stumbling;
        }

        /// <summary>How close the rider is, for a meter: 0 at the escape gap (or beyond), 1 at the tag (fuller means closer).</summary>
        public float Closeness
        {
            get
            {
                float span = EscapeGap - TagRadius;
                if (!Active || span <= 0f) return 0f;
                return Math.Clamp(1f - (Gap - TagRadius) / span, 0f, 1f);
            }
        }
    }
}
