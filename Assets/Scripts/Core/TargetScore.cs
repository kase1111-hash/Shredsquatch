using UnityEngine;

namespace Shredsquatch.Core
{
    /// <summary>
    /// A target on the slope paid points (GameManager.OnTargetScored): what it was, how much it
    /// paid, where it stands (the points pop up there) and an optional word to show with them.
    /// </summary>
    public readonly struct TargetScore
    {
        public readonly ScoreTargetKind Kind;
        public readonly int Points;

        /// <summary>World position the points pop up from (the top of the target).</summary>
        public readonly Vector3 Position;

        /// <summary>A short word for the popup ("POP!", "TIMBER!"), or null for the points alone.</summary>
        public readonly string Label;

        public TargetScore(ScoreTargetKind kind, int points, Vector3 position, string label)
        {
            Kind = kind;
            Points = points;
            Position = position;
            Label = label;
        }
    }
}
