using System;

namespace Shredsquatch.Terrain
{
    /// <summary>What kind of way down a lip of the cliff section a CliffWay is. Append only.</summary>
    public enum CliffWayKind
    {
        /// <summary>A straight, clear stretch of the lip, set back between horns of rock: the whole height in one jump.</summary>
        Jump = 0,

        /// <summary>A gully cut through the cliff: a small step at its head, then steep snow between rock walls.</summary>
        Channel = 1
    }

    /// <summary>
    /// A way down one lip of the cliff section (CliffTerraces.Way): where it is and how high. The snow
    /// below it is kept clear in a lane that runs straight down the fall line from it. v is metres into the section.
    /// </summary>
    public struct CliffWay
    {
        public CliffWayKind Kind;
        public int Cycle, Row, Index;

        /// <summary>Its first and last columns of the snow's 4 m grid.</summary>
        public int First, Last;

        /// <summary>v of the edge a rider leaves: the lip of a jump, the head of a channel.</summary>
        public double Lip;

        /// <summary>v of the cliff's own edge here: Lip, except in a channel, whose floor runs on down to it.</summary>
        public double Edge;

        /// <summary>The cliff's height here, and the step a rider drops at Lip (m).</summary>
        public double Height, Step;

        /// <summary>Course x of its middle: the line of its lane, its markers and its coins.</summary>
        public double X => (First + Last) * 0.5 * CliffTerraces.Cell;

        /// <summary>Course z of the edge a rider leaves, and of the cliff's edge.</summary>
        public double LipZ => CourseMap.SectionStart(CourseSection.Cliffs, Cycle) + Lip;
        public double EdgeZ => CourseMap.SectionStart(CourseSection.Cliffs, Cycle) + Edge;

        /// <summary>How many columns a column stands outside it (0: in it).</summary>
        public int Beside(int column) => Math.Max(0, Math.Max(First - column, column - Last));
    }
}
