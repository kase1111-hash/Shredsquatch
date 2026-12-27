using System;
using System.Collections.Generic;

namespace Shredsquatch.Art
{
    /// <summary>
    /// What a cliff's rock face is made from (RockFaceArt.Build): a line of points along the edge, each
    /// with the height of the snow above it and at its foot, in the space the face is drawn in (a
    /// chunk's). Terrain.StepOutline fills Line from a wall that steps down on the snow's grid, for a
    /// lip across the slope and for the side walls of a gully alike.
    /// </summary>
    public sealed class RockFaceSpec
    {
        /// <summary>One point of the edge. The rock face stands on this line and leans out of it, never back behind it.</summary>
        public struct Point
        {
            /// <summary>Where the edge stands. In front of every sloping bit of the snow's step, by 0.3 m or more.</summary>
            public float X, Z;

            /// <summary>The height of the high ground carried out to here: the top of the cap.</summary>
            public float LipY;

            /// <summary>The height of the snow at the foot, straight below.</summary>
            public float FootY;

            /// <summary>Where the cap starts, on the snow behind the edge, and its height there.</summary>
            public float BackX, BackY, BackZ;

            /// <summary>How high rock may rise above the snow along the piece that starts here. 0: snow to the edge, ridden over.</summary>
            public float Crest;

            /// <summary>The piece that starts here is in a lane riders use: only low, loose rubble at its foot.</summary>
            public bool Clear;

            /// <summary>Nothing of the wall reaches down past its foot here: there is a way through under it.</summary>
            public bool Over;

            /// <summary>
            /// This model draws the piece from here to the next point. The others are only there so that
            /// the pieces two chunks share meet: give at least two pieces of 4 m past the last one drawn.
            /// </summary>
            public bool Draw;
        }

        /// <summary>
        /// The edge, in order. With Flip off the face looks to the left of the way the line runs (a line
        /// along +x faces +z, one along +z faces -x). Pieces at most about 4 m long; corners may be square.
        /// Two points in the same place carry the cap's back edge from one start to another.
        /// </summary>
        public readonly List<Point> Line = new List<Point>();
        public bool Flip;

        public int Seed;

        /// <summary>
        /// Where the space's origin stands on the course, metres. Every crack and layer is worked out from
        /// the place on the course, so neighbouring chunks agree and nothing repeats.
        /// </summary>
        public double OriginX, OriginY, OriginZ;

        /// <summary>
        /// Metres from one thick layer of rock to the next, the thin one between them included (a face
        /// H high shows H / BandHeight bands). Chunks that share a face must agree on it.
        /// </summary>
        public float BandHeight = 3.2f;

        /// <summary>
        /// Metres across a block of rock. 2 looks best near a lip; a long high wall that must keep to a
        /// chunk's budget takes 4 or more and a BandHeight to match. Set it before StepOutline.Build.
        /// </summary>
        public float BlockWidth = 2f;

        /// <summary>The width blocks are cut to, twice as wide when Light.</summary>
        public float DrawnBlock => Math.Max(0.5f, BlockWidth) * (Light ? 2f : 1f);

        /// <summary>How far (m) the face's buttresses stand out of its line.</summary>
        public float Relief = 1.5f;

        /// <summary>Snow lies on the ledges.</summary>
        public bool SnowLedges = true;

        /// <summary>The share of the usual rubble at the foot, 0 to 1. A long wall with many corners has plenty with less.</summary>
        public float Rubble = 1f;

        /// <summary>The rock's colour; the thin layers, the cracks and the overhangs are a darker one of it.</summary>
        public ArtColor Rock = new ArtColor(0.53f, 0.54f, 0.59f);

        /// <summary>More colours, which the thick layers of rock wear by turns after Rock's: the stripes of a canyon's walls. Null: all of them are Rock's.</summary>
        public ArtColor[] Layers;

        /// <summary>Wider blocks, fewer layers, half the triangles: for phones and the lowest quality.</summary>
        public bool Light;

        /// <summary>The wall ends at the line's first point / last point, rather than going on in the next chunk.</summary>
        public bool ClosedStart, ClosedEnd;

        /// <summary>The snow's height round the foot, for the rubble and the drift; the points' FootY where null.</summary>
        public Func<float, float, float> Ground;

        /// <summary>How much of the usual drift is banked against the foot at a place along it, 0 to 1; all of it where null. At 0 what lies there is gravel instead of snow.</summary>
        public Func<float, float, float> Drift;
    }
}
