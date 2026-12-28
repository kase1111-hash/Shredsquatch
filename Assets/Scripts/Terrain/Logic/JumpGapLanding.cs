using System;

namespace Shredsquatch.Terrain
{
    /// <summary>What a jump gap has on its far side to come down on. What comes after Rail is solid; append only.</summary>
    public enum JumpGapLandingKind : byte
    {
        /// <summary>Nothing but snow.</summary>
        None = 0,

        /// <summary>A rail or a log to grind.</summary>
        Rail = 1,

        /// <summary>A house: come down on its roof, or fly right over it.</summary>
        House = 2,

        /// <summary>A broad table of snow, knee high and a little more.</summary>
        Deck = 3,

        /// <summary>A narrow block with a rail that leads down from its end.</summary>
        Block = 4
    }

    /// <summary>
    /// What stands on the far side of a built ramp (JumpGapLip) to land on. It lies on the ramp's own axis: metres past the lip, metres to
    /// the right of it, heights over the slope. Whoever falls short of it rides up onto it: a solid one has a bank of snow before it, a rail
    /// comes up out of the snow. Engine-free.
    /// </summary>
    public struct JumpGapLanding
    {
        /// <summary>A rail comes up out of the snow over its first so many metres, from this far over it: low enough to be ridden onto.</summary>
        public const double RailFoot = 4, RailFootTop = 0.05;

        /// <summary>A block's rail begins this far before the block ends, this far over its top (m): met without a jump.</summary>
        public const double RailLap = 1, RailLift = 0.08;

        /// <summary>The snow at a deck's sides, and beside the low part of a bank, runs out this far (m).</summary>
        public const double DeckSide = 1.1, BankSide = 0.6;

        public JumpGapLandingKind Kind;

        /// <summary>Where it can be landed on, from and to (m past the lip).</summary>
        public double Near, Far;

        /// <summary>Half the width that is ridden (m).</summary>
        public double Half;

        /// <summary>How long the snow bank before Near is (m); 0 for a rail.</summary>
        public double Bank;

        /// <summary>How far over the slope its line is at Near and at Far (m).</summary>
        public double NearTop, FarTop;

        /// <summary>Where a block's top ends and only its rail goes on; elsewhere Far.</summary>
        public double TopEnd;

        /// <summary>The side with room to pass it: 1 to the right, -1 to the left.</summary>
        public int WaySide;

        public bool Exists => Kind != JumpGapLandingKind.None;

        /// <summary>It has walls, or snow as good as one: a rail is only a rail.</summary>
        public bool IsSolid => Kind > JumpGapLandingKind.Rail;

        /// <summary>Where it begins, its bank with it (m past the lip).</summary>
        public double From => Near - Bank;

        /// <summary>Half of all the ground it takes across (m).</summary>
        public double Wide => Kind == JumpGapLandingKind.Deck ? Half + DeckSide : Half;

        /// <summary>Its top over the slope so far past the lip: up the bank or a rail's foot, along the top, down a block's rail. 0 where it is not.</summary>
        public double TopAt(double along)
        {
            if (!Exists || !(along >= From) || along > Far) return 0;
            if (along < Near) return NearTop * (along - From) / Bank;
            if (Kind == JumpGapLandingKind.Rail)
            {
                double line = Line(along);
                if (along >= Near + RailFoot) return line;
                return RailFootTop + (Line(Near + RailFoot) - RailFootTop) * (along - Near) / RailFoot;
            }
            if (Kind != JumpGapLandingKind.Block) return Line(along);
            return along <= TopEnd ? NearTop : RailAt(along);
        }

        private double Line(double along) => NearTop + (FarTop - NearTop) * (along - Near) / (Far - Near);

        /// <summary>The line of a block's rail over the slope, from RailLap before the end of its top.</summary>
        public double RailAt(double along)
        {
            double from = TopEnd - RailLap;
            return NearTop + RailLift + (FarTop - NearTop - RailLift) * (along - from) / (Far - from);
        }

        /// <summary>True on it, or within room metres of it, seen from above.</summary>
        public bool Covers(double along, double across, double room)
        {
            return Exists && along >= From - room && along <= Far + room && Math.Abs(across) <= Wide + room;
        }
    }
}
